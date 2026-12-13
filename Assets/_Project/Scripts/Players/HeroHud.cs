using System.Collections.Generic;
using HistoryGame.Abilities;
using HistoryGame.Interactables;
using HistoryGame.Units;
using HistoryGame.CameraRig;
using HistoryGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HistoryGame.Players
{
    /// <summary>
    /// 회색 상자 단계용 화면 표시 (6단계에서 정식 UI로 교체).
    /// - 아래: 플레이어별(1P 왼쪽, 2P 오른쪽) 고른 영웅의 기력과 능력 막대
    /// - 위: 대상 고르기 안내, 짧은 메시지
    /// - 유닛 머리 위: 웅크림·변장·붙잡힘 시간·시전 진행
    /// - 작전 실패 화면 (R: 다시 시작)
    /// </summary>
    public class HeroHud : MonoBehaviour
    {
        [SerializeField, Tooltip("예전 씬 호환용. 이제는 켜져 있는 모든 지휘자(1P·2P)를 자동으로 그린다")]
        MouseUnitCommander commander;

        /// <summary>마우스가 화면 표시 위에 있는가 (그때는 땅 클릭을 무시)</summary>
        public static bool PointerOverHud { get; private set; }

        bool failed;
        string failReason;
        GUIStyle center;
        GUIStyle small;
        GUIStyle big;
        GUIStyle box;
        Rect panelRect;

        string notice;
        float noticeTime;

        void OnEnable()
        {
            Unit.CaptureTimedOut += OnCaptureTimedOut;
            Hero.Notice += OnNotice;
        }

        void OnNotice(Unit unit, string text)
        {
            notice = $"{unit.DisplayName}: {text}";
            noticeTime = Time.unscaledTime;
        }

        void OnDisable()
        {
            Unit.CaptureTimedOut -= OnCaptureTimedOut;
            Hero.Notice -= OnNotice;
            PointerOverHud = false;
            Time.timeScale = 1f;
        }

        void OnCaptureTimedOut(Unit unit) => Fail($"{unit.DisplayName}을(를) 제때 구출하지 못했습니다.");

        void Update()
        {
            if (!failed && AllHeroesCaptured())
                Fail("모든 요원이 붙잡혔습니다.");

            if (failed && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                Time.timeScale = 1f;
                var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
                // 에디터에서는 Build Settings에 없는 시험 씬도 다시 불러올 수 있다
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
                SceneManager.LoadScene(scene.buildIndex);
#endif
            }

            if (Mouse.current != null)
            {
                Vector2 p = Mouse.current.position.ReadValue();
                var guiPoint = new Vector2(p.x, Screen.height - p.y);
                PointerOverHud = panelRect.width > 0f && panelRect.Contains(guiPoint);
            }
        }

        static bool AllHeroesCaptured()
        {
            int heroes = 0;
            foreach (var unit in Unit.All)
            {
                if (unit.GetComponent<Hero>() == null)
                    continue;
                heroes++;
                if (!unit.IsCaptured)
                    return false;
            }
            return heroes > 0;
        }

        void Fail(string reason)
        {
            if (failed)
                return;
            failed = true;
            failReason = reason;
            Time.timeScale = 0f;
        }

        void OnGUI()
        {
            GameFont.Apply();
            EnsureStyles();
            DrawUnitLabels();
            DrawDoorLabels();
            DrawTopMessages();
            DrawHeroPanel();
            if (failed)
                DrawFailScreen();
        }

        // ───────── 그리기 ─────────

        void EnsureStyles()
        {
            if (center != null)
                return;
            center = GameFont.Fix(new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 14 });
            small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 12, wordWrap = true };
            big = new GUIStyle(center) { fontSize = 36 };
            box = new GUIStyle(GUI.skin.box);
        }

        void DrawUnitLabels()
        {
            foreach (var unit in Unit.All)
            {
                if (!SplitScreen.WorldToScreen(unit.transform.position + Vector3.up * 1.4f, out var sp))
                    continue;
                float x = sp.x;
                float y = Screen.height - sp.y;

                string label = null;
                Color color = Color.white;

                if (unit.IsCaptured)
                {
                    label = $"붙잡힘 {Mathf.CeilToInt(unit.CaptureTimeLeft)}초 — 동료가 구출 (오른쪽 클릭 / A)";
                    color = new Color(1f, 0.3f, 0.3f);
                }
                else if (unit.IsCarrying)
                {
                    label = "업는 중";
                    color = new Color(1f, 0.85f, 0.5f);
                }
                else if (unit.IsDisguised)
                {
                    label = "변장";
                    color = new Color(0.5f, 0.8f, 1f);
                }
                else if (unit.IsCrouched)
                {
                    label = unit.InShadow ? "웅크림 · 그림자" : "웅크림";
                    color = unit.InShadow ? new Color(0.6f, 0.6f, 1f) : new Color(0.85f, 0.85f, 0.85f);
                }

                // 덧붙는 상태. 소지품(열쇠·통행증·밀정 수첩)은 각 플레이어 화면의 소지품 칸에 보인다.
                // 기밀문서는 동료도 알아야 하므로 머리 위에도 남긴다.
                string tags = "";
                if (unit.CarriesDocuments) tags += "[문서] ";
                if (unit.SlowedOnIce) tags += "[미끄러움] ";
                if (unit.InSafeZone) tags += "[안전] ";

                var old = GUI.color;
                if (label != null)
                {
                    GUI.color = color;
                    GUI.Label(new Rect(x - 150f, y - 22f, 300f, 20f), label, center);
                }
                if (tags.Length > 0)
                {
                    GUI.color = new Color(1f, 0.95f, 0.6f);
                    GUI.Label(new Rect(x - 150f, y - 40f, 300f, 20f), tags.TrimEnd(), center);
                }

                var hero = unit.GetComponent<Hero>();
                if (hero != null && hero.IsChanneling)
                {
                    const float w = 50f;
                    GUI.color = Color.white;
                    GUI.Label(new Rect(x - 60f, y - 4f, 120f, 18f), hero.ChannelLabel, small);
                    GUI.color = new Color(0f, 0f, 0f, 0.6f);
                    GUI.DrawTexture(new Rect(x - w * 0.5f, y + 14f, w, 5f), Texture2D.whiteTexture);
                    GUI.color = new Color(1f, 0.85f, 0.3f);
                    GUI.DrawTexture(new Rect(x - w * 0.5f, y + 14f, w * hero.ChannelProgress, 5f), Texture2D.whiteTexture);
                }
                GUI.color = old;
            }
        }

        void DrawDoorLabels()
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 0.75f, 0.4f);
            foreach (var door in Door.All)
            {
                if (!door.IsLocked)
                    continue;
                if (!SplitScreen.WorldToScreen(door.transform.position + Vector3.up * 1.4f, out var sp))
                    continue;
                GUI.Label(new Rect(sp.x - 60f, Screen.height - sp.y - 10f, 120f, 20f), "잠긴 문", center);
            }
            GUI.color = old;
        }

        static string Who(UnitCommander c) => $"{c.PlayerIndex + 1}P";

        void DrawTopMessages()
        {
            float y = 10f;

            if (CoopSession.JoinHint != null)
            {
                var o = GUI.color;
                GUI.color = new Color(0.8f, 0.9f, 1f);
                GUI.Label(new Rect(0f, y, Screen.width, 24f), CoopSession.JoinHint, center);
                GUI.color = o;
                y += 26f;
            }

            if (notice != null && Time.unscaledTime - noticeTime < 4f)
            {
                var o = GUI.color;
                GUI.color = new Color(0.7f, 1f, 0.8f);
                GUI.Label(new Rect(0f, y, Screen.width, 24f), notice, center);
                GUI.color = o;
                y += 26f;
            }

            bool several = UnitCommander.All.Count > 1;
            foreach (var c in UnitCommander.All)
            {
                string prefix = several ? $"{Who(c)}: " : "";

                if (c.Targeting != null)
                {
                    string what = c.Targeting.TargetType switch
                    {
                        AbilityTargetType.Enemy => "적",
                        AbilityTargetType.Door => "문",
                        AbilityTargetType.Checkpoint => "검문소 초소",
                        _ => "땅"
                    };
                    string how = c.UsesGamepad
                        ? (c.Targeting.TargetType == AbilityTargetType.Point
                            ? "왼쪽 스틱으로 표적 옮기기, A: 정하기, B: 취소"
                            : "LB·RB로 대상 바꾸기, A: 정하기, B: 취소")
                        : $"{what}을(를) 왼쪽 클릭 — 오른쪽 클릭·Esc: 취소";
                    GUI.Label(new Rect(0f, y, Screen.width, 24f), $"{prefix}[{c.Targeting.DisplayName}] {how}", center);
                    y += 24f;
                }

                string msg = c.Message;
                if (msg != null)
                {
                    var old = GUI.color;
                    GUI.color = new Color(1f, 0.9f, 0.4f);
                    GUI.Label(new Rect(0f, y, Screen.width, 24f), prefix + msg, center);
                    GUI.color = old;
                    y += 24f;
                }
            }
        }

        void DrawHeroPanel()
        {
            panelRect = Rect.zero;
            if (failed)
                return;

            int count = UnitCommander.All.Count;
            foreach (var c in UnitCommander.All)
            {
                // 혼자면 가운데, 둘이면 1P 왼쪽 / 2P 오른쪽
                float anchor = count <= 1 ? 0.5f : (c.PlayerIndex == 0 ? 0.25f : 0.75f);
                var rect = DrawPanelFor(c, anchor, count > 1);

                // 소지품 칸: 능력 판 바로 위 (판이 없으면 화면 아래)
                float itemsBottom = rect.width > 0f ? rect.y - 4f : Screen.height - 40f;
                var items = DrawItemBar(c, Screen.width * anchor, itemsBottom);

                if (!c.UsesGamepad)
                {
                    // 마우스로 누르는 판만 땅 클릭을 막는다
                    if (rect.width > 0f && items.width > 0f) panelRect = Union(rect, items);
                    else if (rect.width > 0f) panelRect = rect;
                    else if (items.width > 0f) panelRect = items;
                }
            }
        }

        static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(
            Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        // ───────── 소지품 칸 ─────────

        struct ItemView
        {
            public string Name;
            public string Detail;
            public Color Color;
        }

        readonly List<ItemView> itemViews = new();

        /// <summary>이 플레이어가 지금 조작하는 유닛의 소지품을 능력 판 위에 칸으로 보여 준다</summary>
        Rect DrawItemBar(UnitCommander c, float centerX, float bottomY)
        {
            var unit = c.Focus;
            if (unit == null)
                return Rect.zero;

            itemViews.Clear();
            if (unit.CarriesDocuments)
                itemViews.Add(new ItemView { Name = "기밀문서", Detail = "전달물", Color = new Color(1f, 0.82f, 0.35f) });
            if (unit.Keys > 0)
                itemViews.Add(new ItemView { Name = "열쇠", Detail = unit.Keys > 1 ? $"× {unit.Keys}" : "잠긴 문", Color = new Color(0.95f, 0.9f, 0.55f) });
            if (unit.HasPass)
            {
                int sec = Mathf.CeilToInt(unit.PassTimeLeft);
                bool low = unit.PassTimeLeft < 10f && Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f; // 곧 끝나면 깜빡임
                itemViews.Add(new ItemView { Name = "통행증", Detail = $"{sec}초", Color = low ? new Color(1f, 0.45f, 0.4f) : new Color(0.55f, 0.95f, 0.6f) });
            }
            if (unit.HasSpyNotebook)
                itemViews.Add(new ItemView { Name = "밀정 수첩", Detail = "증거", Color = new Color(0.8f, 0.65f, 1f) });

            const float slotW = 84f, slotH = 40f, gap = 6f, labelW = 54f, h = slotH + 8f;
            int n = Mathf.Max(1, itemViews.Count);
            float width = labelW + n * (slotW + gap) + gap;
            float x = Mathf.Clamp(centerX - width * 0.5f, 0f, Mathf.Max(0f, Screen.width - width));
            var rect = new Rect(x, bottomY - h, width, h);

            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            GUI.Box(rect, GUIContent.none, box);
            GUI.color = new Color(0.85f, 0.85f, 0.85f);
            GUI.Label(new Rect(rect.x + 4f, rect.y, labelW, h), $"{unit.DisplayName}\n소지품", small);

            if (itemViews.Count == 0)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.45f);
                GUI.Label(new Rect(rect.x + labelW + gap, rect.y + 4f, slotW, slotH), "없음", small);
            }
            for (int i = 0; i < itemViews.Count; i++)
            {
                var item = itemViews[i];
                var slot = new Rect(rect.x + labelW + gap + i * (slotW + gap), rect.y + 4f, slotW, slotH);

                GUI.color = new Color(item.Color.r * 0.35f, item.Color.g * 0.35f, item.Color.b * 0.35f, 0.9f);
                GUI.DrawTexture(slot, Texture2D.whiteTexture);
                GUI.color = item.Color;
                GUI.DrawTexture(new Rect(slot.x, slot.y, 4f, slot.height), Texture2D.whiteTexture); // 왼쪽 색 띠
                GUI.Label(new Rect(slot.x + 6f, slot.y + 2f, slot.width - 8f, 20f), item.Name, center);
                GUI.color = Color.white;
                GUI.Label(new Rect(slot.x + 6f, slot.y + 20f, slot.width - 8f, 18f), item.Detail, small);
            }
            GUI.color = old;
            return rect;
        }

        Rect DrawPanelFor(UnitCommander c, float anchorX, bool compact)
        {
            var hero = c.SingleHero;
            string who = compact ? $"{Who(c)} · " : "";
            string crouchKey = c.UsesGamepad ? "L3" : "C";

            if (hero == null)
            {
                if (c.Selected.Count > 1)
                    GUI.Label(new Rect(Screen.width * anchorX - 250f, Screen.height - 30f, 500f, 24f),
                        $"{who}{c.Selected.Count}명 선택 — 능력은 한 명만 골랐을 때 ({crouchKey}: 웅크리기)", center);
                return Rect.zero;
            }

            float slotW = compact ? 104f : 130f;
            const float slotH = 64f;
            const float pad = 8f;
            int n = hero.Abilities.Count;
            float width = Mathf.Max(260f, n * (slotW + pad) + pad);
            float height = 40f + slotH + pad * 2f;
            float x = Mathf.Clamp(Screen.width * anchorX - width * 0.5f, 0f, Mathf.Max(0f, Screen.width - width));
            var rect = new Rect(x, Screen.height - height - 10f, width, height);

            GUI.Box(rect, GUIContent.none, box);

            // 이름과 기력
            string extra = c.UsesGamepad ? "LB·RB: 유닛 바꾸기, A: 구출" : "";
            GUI.Label(new Rect(rect.x + pad, rect.y + 4f, width - pad * 2f, 18f),
                $"{who}{hero.DisplayName}   ({crouchKey}: 웅크리기) {extra}", center);

            var barBack = new Rect(rect.x + pad, rect.y + 24f, width - pad * 2f, 8f);
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(barBack, Texture2D.whiteTexture);
            GUI.color = new Color(0.35f, 0.75f, 1f);
            GUI.DrawTexture(new Rect(barBack.x, barBack.y, barBack.width * (hero.Energy / hero.MaxEnergy), barBack.height), Texture2D.whiteTexture);
            GUI.color = old;

            // 능력 칸
            for (int i = 0; i < n; i++)
            {
                var ability = hero.Abilities[i];
                var slot = new Rect(rect.x + pad + i * (slotW + pad), rect.y + 40f, slotW, slotH);

                bool usable = ability.CanUse(out string reason);
                bool targeting = c.Targeting == ability;

                string state = targeting ? "대상 고르는 중"
                    : ability.IsActive ? "켜짐 (다시 누르면 끔)"
                    : usable ? $"기력 {ability.CurrentCost:0}"
                    : reason;

                GUI.color = targeting ? new Color(1f, 0.9f, 0.4f)
                    : ability.IsActive ? new Color(0.5f, 0.8f, 1f)
                    : usable ? Color.white
                    : new Color(1f, 1f, 1f, 0.45f);

                string text = $"[{c.AbilityKeyLabel(i)}] {ability.DisplayName}\n{state}";
                if (c.UsesGamepad)
                    GUI.Box(slot, text); // 패드 플레이어의 칸은 마우스로 누르지 않는다
                else if (GUI.Button(slot, text))
                    c.StartAbility(i);
            }
            GUI.color = old;
            return rect;
        }

        void DrawFailScreen()
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.35f, 0.35f);
            GUI.Label(new Rect(0f, Screen.height * 0.4f, Screen.width, 50f), "작전 실패", big);
            GUI.color = Color.white;
            GUI.Label(new Rect(0f, Screen.height * 0.4f + 55f, Screen.width, 24f), failReason, center);
            GUI.Label(new Rect(0f, Screen.height * 0.4f + 85f, Screen.width, 24f), "R: 다시 시작", center);
            GUI.color = old;
        }
    }
}
