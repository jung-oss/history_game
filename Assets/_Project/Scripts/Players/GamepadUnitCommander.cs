using System.Collections.Generic;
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
    /// 게임패드 지휘자 (2P, 또는 게임패드를 쓰는 1P). 패드는 CoopSession이 배정한다.
    ///
    /// 왼쪽 스틱: 이동 (카메라 기준) / L3(스틱 누르기): 웅크리기
    /// LB·RB: 내 유닛 바꾸기
    /// X·Y·B·↑·↓: 능력 1~5
    /// A: 가까운 붙잡힌 동료 구출
    ///
    /// 대상 고르기 중: 적·문은 LB·RB(또는 ←·→)로 대상 바꾸기, 땅은 왼쪽 스틱으로 표적 옮기기
    /// A: 정하기 / B: 취소
    /// </summary>
    public class GamepadUnitCommander : UnitCommander
    {
        static readonly string[] Labels = { "X", "Y", "B", "↑", "↓" };

        [SerializeField, Tooltip("적·문 대상을 찾는 거리 = 능력 사거리 + 이 값(m)")]
        float targetSearchExtra = 10f;

        [SerializeField, Tooltip("땅 표적이 움직이는 속도(m/초)")]
        float reticleSpeed = 10f;

        [SerializeField, Tooltip("구출할 동료를 찾는 거리(m)")]
        float rescueSearchRadius = 8f;

        [SerializeField] Color playerColor = new(1f, 0.6f, 0.2f);

        readonly List<Component> candidates = new();
        int candidateIndex;
        Vector3 reticle;
        int assignedFrame = -1;

        /// <summary>배정된 게임패드 (없으면 null)</summary>
        public Gamepad Device { get; private set; }

        public override bool UsesGamepad => true;

        /// <summary>이번 프레임에 막 참여했는가 (참여 버튼이 다른 명령으로 읽히지 않게)</summary>
        public bool JustAssigned => Time.frameCount == assignedFrame;
        public override string AbilityKeyLabel(int index) => index < Labels.Length ? Labels[index] : "";
        /// <summary>이 플레이어의 대표 색 — 인물 테두리 색과 같다 (PlayerColors). 데이터가 없으면 Inspector 값</summary>
        public Color PlayerColor => PlayerColors.TryGet(playerIndex, out var c) ? c : playerColor;

        /// <summary>게임패드를 배정하고 켠다</summary>
        public void Assign(Gamepad pad)
        {
            Device = pad;
            assignedFrame = Time.frameCount;
            enabled = true;
            ShowMessage($"{playerIndex + 1}P 참여 — 게임패드");
        }

        public void Unassign()
        {
            Device = null;
            enabled = false;
        }

        void Update()
        {
            if (Device == null)
                return;

            if (!Device.added)
            {
                // 패드가 빠졌다
                Unassign();
                return;
            }

            if (Time.timeScale == 0f || Time.frameCount == assignedFrame)
                return; // 참여한 순간의 버튼은 무시

            CleanSelection();
            if (Focus == null)
                SelectNext(0);

            var pad = Device;

            if (Targeting != null)
            {
                UpdateTargeting(pad);
                return;
            }

            if (pad.leftShoulder.wasPressedThisFrame) SelectNext(-1);
            if (pad.rightShoulder.wasPressedThisFrame) SelectNext(+1);

            if (pad.buttonWest.wasPressedThisFrame) StartAbility(0);
            if (pad.buttonNorth.wasPressedThisFrame) StartAbility(1);
            if (pad.buttonEast.wasPressedThisFrame) StartAbility(2);
            if (pad.dpad.up.wasPressedThisFrame) StartAbility(3);
            if (pad.dpad.down.wasPressedThisFrame) StartAbility(4);

            if (pad.leftStickButton.wasPressedThisFrame)
                ToggleCrouch();

            if (pad.dpad.left.wasPressedThisFrame)
                DeliveryAction();

            if (pad.buttonSouth.wasPressedThisFrame)
                ContextAction();

            MoveWithStick(pad.leftStick.ReadValue());
        }

        // ───────── 이동·선택 ─────────

        void MoveWithStick(Vector2 stick)
        {
            var unit = Focus;
            if (unit == null || stick.magnitude < 0.2f)
                return;

            var hero = unit.GetComponent<Hero>();
            if (hero != null && hero.IsBusy)
                hero.CancelActions(); // 스틱을 움직이면 하던 일을 멈춘다

            Vector3 dir = CameraRelative(stick);
            Vector3 from = unit.transform.position;
            if (!LeashAllows(from, from + dir))
            {
                unit.Stop();
                ShowMessage(LeashMessage);
                return;
            }
            unit.MoveDirect(dir);
        }

        /// <summary>내 유닛 중 다음(또는 이전) 유닛을 고른다. step 0 = 첫 유닛</summary>
        void SelectNext(int step)
        {
            var mine = new List<Unit>();
            foreach (var u in Unit.All)
                if (u.OwnerIndex == playerIndex)
                    mine.Add(u);
            if (mine.Count == 0)
                return;

            int current = Focus != null ? mine.IndexOf(Focus) : -1;
            int next = current < 0 ? 0 : ((current + step) % mine.Count + mine.Count) % mine.Count;

            ClearSelection();
            Select(mine[next]);
        }

        /// <summary>A 버튼: 가까운 순서로 ① 붙잡힌 동료 구출 ② 포박한 적 뒤지기 ③ 열쇠로 잠긴 문 열기</summary>
        void ContextAction()
        {
            var me = Focus;
            if (me == null)
                return;

            if (RescueNearest(me))
                return;

            // 포박한 적
            EnemyController body = null;
            float bodyDist = rescueSearchRadius;
            foreach (var e in EnemyController.All)
            {
                if (!e.CanBeSearched)
                    continue;
                float d = FlatDistance(e.transform.position, me.transform.position);
                if (d <= bodyDist)
                {
                    bodyDist = d;
                    body = e;
                }
            }
            if (body != null)
            {
                TrySearch(body);
                return;
            }

            // 열쇠로 열 문
            if (me.Keys > 0)
            {
                Door door = null;
                float doorDist = rescueSearchRadius;
                foreach (var d in Door.All)
                {
                    if (!d.IsLocked)
                        continue;
                    float dist = FlatDistance(d.transform.position, me.transform.position);
                    if (dist <= doorDist)
                    {
                        doorDist = dist;
                        door = d;
                    }
                }
                if (door != null)
                {
                    TryOpenWithKey(door);
                    return;
                }
            }

            ShowMessage("A: 가까이 있는 붙잡힌 동료 구출 · 포박한 적 뒤지기 · 열쇠로 문 열기");
        }

        bool RescueNearest(Unit me)
        {

            Unit best = null;
            float bestDist = rescueSearchRadius;
            foreach (var u in Unit.All)
            {
                if (!u.IsCaptured || u == me)
                    continue;
                float d = FlatDistance(u.transform.position, me.transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = u;
                }
            }

            if (best == null)
                return false;
            TryRescue(best);
            return true;
        }

        // ───────── 대상 고르기 ─────────

        protected override void BeginTargeting(HeroAbility ability)
        {
            base.BeginTargeting(ability);
            var hero = SingleHero;
            float range = ability.Data != null ? ability.Data.range : 2f;

            if (ability.TargetType == AbilityTargetType.Point)
            {
                reticle = hero.transform.position + hero.transform.forward * Mathf.Min(4f, range);
                return;
            }

            RefreshCandidates(ability, hero, range + targetSearchExtra);
            if (candidates.Count == 0)
            {
                ShowMessage(ability.TargetType switch
                {
                    AbilityTargetType.Door => "가까이에 열 수 있는 문이 없습니다",
                    AbilityTargetType.Checkpoint => "가까이에 검문소가 없습니다",
                    _ => "가까이에 쓸 수 있는 대상이 없습니다"
                });
                CancelTargeting();
            }
        }

        public override void CancelTargeting()
        {
            base.CancelTargeting();
            candidates.Clear();
            candidateIndex = 0;
        }

        void RefreshCandidates(HeroAbility ability, Hero hero, float radius)
        {
            candidates.Clear();
            candidateIndex = 0;
            Vector3 origin = hero.transform.position;

            if (ability.TargetType == AbilityTargetType.Enemy)
            {
                foreach (var e in EnemyController.All)
                    if (!e.IsCarried && FlatDistance(e.transform.position, origin) <= radius
                        && ability.IsValidTarget(AbilityTarget.OnEnemy(e), out _))
                        candidates.Add(e);
            }
            else if (ability.TargetType == AbilityTargetType.Checkpoint)
            {
                foreach (var cp in Checkpoint.All)
                    if (FlatDistance(cp.transform.position, origin) <= radius
                        && ability.IsValidTarget(AbilityTarget.OnCheckpoint(cp), out _))
                        candidates.Add(cp);
            }
            else if (ability.TargetType == AbilityTargetType.Door)
            {
                foreach (var d in Door.All)
                    if (FlatDistance(d.transform.position, origin) <= radius
                        && ability.IsValidTarget(AbilityTarget.OnDoor(d), out _))
                        candidates.Add(d);
            }

            candidates.Sort((a, b) =>
                FlatDistance(a.transform.position, origin).CompareTo(FlatDistance(b.transform.position, origin)));
        }

        void UpdateTargeting(Gamepad pad)
        {
            var hero = SingleHero;
            var ability = Targeting;
            if (hero == null || ability == null)
            {
                CancelTargeting();
                return;
            }

            if (pad.buttonEast.wasPressedThisFrame)
            {
                CancelTargeting();
                return;
            }

            if (ability.TargetType == AbilityTargetType.Point)
            {
                float range = ability.Data != null ? ability.Data.range : 5f;
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.magnitude > 0.2f)
                    reticle += CameraRelative(stick) * (reticleSpeed * Time.deltaTime);

                // 사거리 안으로
                Vector3 offset = reticle - hero.transform.position;
                offset.y = 0f;
                if (offset.magnitude > range)
                    offset = offset.normalized * range;
                reticle = hero.transform.position + offset;
                reticle.y = hero.transform.position.y - 1f;

                if (pad.buttonSouth.wasPressedThisFrame)
                    UseOnTarget(AbilityTarget.AtPoint(reticle));
                return;
            }

            candidates.RemoveAll(c => c == null);
            if (candidates.Count == 0)
            {
                CancelTargeting();
                return;
            }

            if (pad.leftShoulder.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame)
                candidateIndex = (candidateIndex - 1 + candidates.Count) % candidates.Count;
            if (pad.rightShoulder.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame)
                candidateIndex = (candidateIndex + 1) % candidates.Count;
            candidateIndex = Mathf.Clamp(candidateIndex, 0, candidates.Count - 1);

            if (pad.buttonSouth.wasPressedThisFrame)
            {
                var c = candidates[candidateIndex];
                var target = c switch
                {
                    EnemyController e => AbilityTarget.OnEnemy(e),
                    Checkpoint cp => AbilityTarget.OnCheckpoint(cp),
                    _ => AbilityTarget.OnDoor((Door)c)
                };
                UseOnTarget(target);
            }
        }

        // ───────── 도우미 ─────────

        static Vector3 CameraRelative(Vector2 stick)
        {
            var cam = Camera.main;
            Vector3 forward = cam != null ? cam.transform.forward : Vector3.forward;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();
            return Vector3.ClampMagnitude(forward * stick.y + right * stick.x, 1f);
        }

        // ───────── 표시 (회색 상자 단계용) ─────────

        static GUIStyle markStyle;

        void OnGUI()
        {
            GameFont.Apply();
            if (Device == null)
                return;

            markStyle ??= GameFont.Fix(new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 18
            });

            var old = GUI.color;
            GUI.color = PlayerColor;

            // 내 유닛 머리 위 "2P"
            if (Focus != null)
                DrawMark(Focus.transform.position + Vector3.up * 1.9f, $"{playerIndex + 1}P");

            if (Targeting != null)
            {
                if (Targeting.TargetType == AbilityTargetType.Point)
                {
                    DrawMark(reticle, "◎");
                }
                else if (candidates.Count > 0 && candidateIndex < candidates.Count && candidates[candidateIndex] != null)
                {
                    var c = candidates[candidateIndex];
                    DrawMark(c.transform.position + Vector3.up * 2.3f, "▼");
                }
            }

            GUI.color = old;
        }

        static void DrawMark(Vector3 world, string text)
        {
            if (!SplitScreen.WorldToScreen(world, out var sp))
                return;
            GUI.Label(new Rect(sp.x - 30f, Screen.height - sp.y - 14f, 60f, 28f), text, markStyle);
        }
    }
}
