using HistoryGame.Abilities;
using HistoryGame.Enemies;
using HistoryGame.Interactables;
using HistoryGame.Units;
using HistoryGame.CameraRig;
using HistoryGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HistoryGame.Players
{
    /// <summary>
    /// 마우스·키보드 지휘자 (보통 1P).
    /// 왼쪽 클릭: 선택 / 왼쪽 드래그: 상자 선택 / Shift: 추가 선택
    /// 오른쪽 클릭: 이동 (붙잡힌 동료 위면 구출)
    /// 1~5: 영웅 능력 (대상이 필요하면 왼쪽 클릭으로 정하기, 오른쪽 클릭·Esc로 취소)
    /// C: 웅크리기 켜고 끄기
    /// </summary>
    public class MouseUnitCommander : UnitCommander
    {
        [SerializeField] Camera cam;

        [SerializeField, Tooltip("땅으로 인식할 레이어 (Ground)")]
        LayerMask groundMask = ~0;

        [SerializeField, Tooltip("유닛으로 인식할 레이어 (Unit)")]
        LayerMask unitMask = ~0;

        [SerializeField, Tooltip("능력 대상으로 클릭할 수 있는 레이어 (적, 문, 땅). 연막(VisionBlocker)은 빼야 한다")]
        LayerMask interactMask = ~0;

        [SerializeField, Tooltip("이 거리(픽셀)보다 끌면 상자 선택")]
        float dragThreshold = 8f;

        [SerializeField, Tooltip("여러 유닛이 함께 갈 때 서로 간격(m)")]
        float formationSpacing = 1.5f;

        [SerializeField] Color boxFill = new(0.3f, 0.9f, 0.4f, 0.15f);
        [SerializeField] Color boxBorder = new(0.3f, 0.9f, 0.4f, 0.9f);

        Vector2 dragStart;
        Vector2 dragCurrent;
        bool pressing;
        bool dragging;

        public override bool UsesGamepad => false;

        void Awake()
        {
            if (cam == null)
                cam = Camera.main;
        }

        void Update()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse == null || cam == null || Time.timeScale == 0f)
                return;

            CleanSelection();

            Vector2 pos = mouse.position.ReadValue();
            dragCurrent = pos;

            HandleKeys(kb);

            if (HeroHud.PointerOverHud)
            {
                pressing = false;
                dragging = false;
                return;
            }

            if (Targeting != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                    ResolveTarget(pos);
                else if (mouse.rightButton.wasPressedThisFrame)
                    CancelTargeting();
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                dragStart = pos;
                pressing = true;
                dragging = false;
            }

            if (pressing && !dragging && (pos - dragStart).sqrMagnitude > dragThreshold * dragThreshold)
                dragging = true;

            if (pressing && mouse.leftButton.wasReleasedThisFrame)
            {
                bool additive = kb != null && kb.shiftKey.isPressed;
                if (dragging)
                    BoxSelect(dragStart, pos, additive);
                else
                    ClickSelect(pos, additive);

                pressing = false;
                dragging = false;
            }

            if (mouse.rightButton.wasPressedThisFrame)
                IssueRightClick(pos);
        }

        // ───────── 키보드 ─────────

        void HandleKeys(Keyboard kb)
        {
            if (kb == null)
                return;

            if (kb.escapeKey.wasPressedThisFrame)
                CancelTargeting();

            if (kb.digit1Key.wasPressedThisFrame) StartAbility(0);
            if (kb.digit2Key.wasPressedThisFrame) StartAbility(1);
            if (kb.digit3Key.wasPressedThisFrame) StartAbility(2);
            if (kb.digit4Key.wasPressedThisFrame) StartAbility(3);
            if (kb.digit5Key.wasPressedThisFrame) StartAbility(4);

            if (kb.cKey.wasPressedThisFrame)
                ToggleCrouch();

            if (kb.gKey.wasPressedThisFrame)
                DeliveryAction();
        }

        void ResolveTarget(Vector2 screenPos)
        {
            var ability = Targeting;
            var ray = SplitScreen.CameraAt(screenPos).ScreenPointToRay(screenPos);
            AbilityTarget target = default;
            bool found = false;

            switch (ability.TargetType)
            {
                case AbilityTargetType.Point:
                    if (Physics.Raycast(ray, out var groundHit, 500f, groundMask))
                    {
                        target = AbilityTarget.AtPoint(groundHit.point);
                        found = true;
                    }
                    break;

                case AbilityTargetType.Enemy:
                {
                    var enemy = PickUnderCursor<EnemyController>(ray);
                    if (enemy != null)
                    {
                        target = AbilityTarget.OnEnemy(enemy);
                        found = true;
                    }
                    break;
                }

                case AbilityTargetType.Checkpoint:
                {
                    var checkpoint = PickUnderCursor<Checkpoint>(ray);
                    if (checkpoint != null)
                    {
                        target = AbilityTarget.OnCheckpoint(checkpoint);
                        found = true;
                    }
                    break;
                }

                case AbilityTargetType.Door:
                {
                    var door = PickUnderCursor<Door>(ray);
                    if (door != null)
                    {
                        target = AbilityTarget.OnDoor(door);
                        found = true;
                    }
                    break;
                }
            }

            if (!found)
            {
                ShowMessage(ability.TargetType switch
                {
                    AbilityTargetType.Enemy => "적을 클릭하세요",
                    AbilityTargetType.Door => "문을 클릭하세요",
                    AbilityTargetType.Checkpoint => "검문소 초소를 클릭하세요",
                    _ => "땅을 클릭하세요"
                });
                return; // 대상 고르기는 계속
            }

            UseOnTarget(target);
        }

        /// <summary>
        /// 커서 아래에서 T를 가진 가장 가까운 물체. 앞에 다른 물체(쓰러진 적 등)가 가려도 뒤를 찾는다.
        /// 정확히 맞지 않으면 클릭한 땅 지점에서 1.5m 안의 T를 고른다.
        /// </summary>
        T PickUnderCursor<T>(Ray ray, bool allowNearby = true) where T : Component
        {
            var hits = Physics.RaycastAll(ray, 500f, interactMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                var found = h.collider.GetComponentInParent<T>();
                if (found != null)
                    return found;
            }

            if (allowNearby && Physics.Raycast(ray, out var ground, 500f, groundMask))
            {
                T best = null;
                float bestDist = 1.5f;
                foreach (var col in Physics.OverlapSphere(ground.point, 1.5f, interactMask, QueryTriggerInteraction.Ignore))
                {
                    var c = col.GetComponentInParent<T>();
                    if (c == null)
                        continue;
                    float d = Vector3.Distance(ground.point, col.ClosestPoint(ground.point));
                    if (d <= bestDist)
                    {
                        bestDist = d;
                        best = c;
                    }
                }
                return best;
            }
            return null;
        }

        // ───────── 선택 ─────────

        void ClickSelect(Vector2 screenPos, bool additive)
        {
            Unit clicked = null;
            var ray = SplitScreen.CameraAt(screenPos).ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out var hit, 500f, unitMask))
                clicked = hit.collider.GetComponentInParent<Unit>();

            bool mine = clicked != null && clicked.OwnerIndex == playerIndex;

            if (!additive)
                ClearSelection();

            if (!mine)
                return;

            if (additive && clicked.IsSelected)
                Deselect(clicked);
            else
                Select(clicked);
        }

        void BoxSelect(Vector2 a, Vector2 b, bool additive)
        {
            if (!additive)
                ClearSelection();

            var rect = Rect.MinMaxRect(
                Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y),
                Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

            foreach (var unit in Unit.All)
            {
                if (unit.OwnerIndex != playerIndex)
                    continue;

                if (SplitScreen.WorldToScreen(unit.transform.position, out var sp) && rect.Contains(sp))
                    Select(unit);
            }
        }

        // ───────── 이동·구출 ─────────

        void IssueRightClick(Vector2 screenPos)
        {
            if (selected.Count == 0)
                return;

            var ray = SplitScreen.CameraAt(screenPos).ScreenPointToRay(screenPos);

            // 붙잡힌 동료(누구의 유닛이든)를 클릭하면 구출하러 간다
            if (Physics.Raycast(ray, out var unitHit, 500f, unitMask))
            {
                var captive = unitHit.collider.GetComponentInParent<Unit>();
                if (captive != null && captive.IsCaptured)
                {
                    TryRescue(captive);
                    return;
                }
            }

            // 포박한 적을 클릭하면 뒤지러 간다, 잠긴 문은 열쇠로 연다
            var downed = PickUnderCursor<EnemyController>(ray, false);
            if (downed != null && downed.CanBeSearched)
            {
                TrySearch(downed);
                return;
            }
            var door = PickUnderCursor<Door>(ray, false);
            if (door != null && door.IsLocked)
            {
                TryOpenWithKey(door);
                return;
            }

            if (!Physics.Raycast(ray, out var hit, 500f, groundMask))
                return;

            if (Focus != null && !LeashAllows(Focus.transform.position, hit.point))
            {
                ShowMessage(LeashMessage);
                return;
            }

            // 정사각형에 가까운 격자로 목적지 주변에 나눠 세운다
            int count = selected.Count;
            int cols = Mathf.CeilToInt(Mathf.Sqrt(count));
            int rows = Mathf.CeilToInt(count / (float)cols);

            for (int i = 0; i < count; i++)
            {
                int r = i / cols;
                int c = i % cols;
                var offset = new Vector3(
                    (c - (cols - 1) * 0.5f) * formationSpacing,
                    0f,
                    (r - (rows - 1) * 0.5f) * formationSpacing);

                var hero = selected[i].GetComponent<Hero>();
                if (hero != null)
                    hero.CancelActions();
                selected[i].MoveTo(hit.point + offset);
            }
        }

        // 회색 상자 단계용 선택 상자 그리기 (6단계에서 UI로 바꿀 수 있음)
        void OnGUI()
        {
            GameFont.Apply();
            if (!dragging)
                return;

            // Input System 좌표는 아래가 0, GUI 좌표는 위가 0
            float xMin = Mathf.Min(dragStart.x, dragCurrent.x);
            float xMax = Mathf.Max(dragStart.x, dragCurrent.x);
            float yMin = Screen.height - Mathf.Max(dragStart.y, dragCurrent.y);
            float yMax = Screen.height - Mathf.Min(dragStart.y, dragCurrent.y);
            var r = Rect.MinMaxRect(xMin, yMin, xMax, yMax);

            var tex = Texture2D.whiteTexture;
            var old = GUI.color;

            GUI.color = boxFill;
            GUI.DrawTexture(r, tex);

            GUI.color = boxBorder;
            const float t = 2f;
            GUI.DrawTexture(new Rect(r.xMin, r.yMin, r.width, t), tex);
            GUI.DrawTexture(new Rect(r.xMin, r.yMax - t, r.width, t), tex);
            GUI.DrawTexture(new Rect(r.xMin, r.yMin, t, r.height), tex);
            GUI.DrawTexture(new Rect(r.xMax - t, r.yMin, t, r.height), tex);

            GUI.color = old;
        }
    }
}
