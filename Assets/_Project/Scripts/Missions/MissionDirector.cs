using System.Collections.Generic;
using HistoryGame.Enemies;
using HistoryGame.Interactables;
using HistoryGame.Players;
using HistoryGame.Units;
using HistoryGame.UI;
using HistoryGame.CameraRig;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HistoryGame.Missions
{
    /// <summary>
    /// MVP 미션 "남은 문서를 옮겨라 (1920년 1월)"의 흐름.
    ///
    /// 1. 작전 브리핑: 시간이 멈춘 채 이야기·조작·참여 상태를 보여 준다. 게임패드 참여도 이때 한다.
    ///    시작: Enter·Space, [작전 시작] 버튼, 또는 참여한 패드의 A
    /// 2. 작전: 목표 3개 (문서 챙기기 → 압록강 건너기 → 진짜 연락원에게 전달)
    ///    성공 = 진짜 연락원이 문서를 받음 (Contact.DocumentsDelivered — 접선 LiaisonCandidate도 같은 신호, 12-18).
    ///    밀정에게 넘기려 하면 경보만 울리고 실패는 아니다 (LiaisonMeeting.SpyHandoverAttempted).
    /// 3. 결과: 걸린 시간·경보·기절·붙잡힘 → 역사 노트 (기록 / 창작 / 오늘과의 연결)
    ///    넘기기: Enter·Space·→·패드 A / 뒤로: Backspace·←·패드 B / R·패드 Start: 다시 하기
    /// 실패 화면(붙잡힘 시간 초과, 모두 붙잡힘)은 HeroHud(⑤)가 그린다.
    ///
    /// 미션 끝 신호 (④ → ⑤, 연결 규칙 4절, 2026-12-16):
    /// 성공·실패가 정해지면 <see cref="Ended"/>를 한 번만 낸다. 저장·결과 화면·다음 미션은 ⑤가 이 신호를 받아 한다.
    /// 브리핑·결과 화면 그리기와 R 다시 하기는 ⑤가 넘겨받을 때까지 지금 모습 그대로 둔다(⑤ 요청함 12-16).
    /// </summary>
    public class MissionDirector : MonoBehaviour
    {
        enum Phase { Briefing, Playing, Result, Failed }

        /// <summary>미션이 끝남 (성공·실패, 이유, 통계). 미션마다 한 번만 온다</summary>
        public static event System.Action<MissionEnd> Ended;

        // 도메인 다시 읽기를 끈 Play 설정에서도 지난 Play의 구독이 남지 않게 비운다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Ended = null;

        [SerializeField] string missionTitle = "남은 문서를 옮겨라";
        [SerializeField] string missionSubtitle = "1920년 1월 · 안동 이륭양행 → 압록강 → 신의주";

        [SerializeField, TextArea(2, 5)]
        string briefing = "안동 교통사무국장 홍성익이 밀정의 밀고로 붙잡혔다. 남은 사람은 연락원 윤서진과 그의 동료 강태오. " +
                          "일본 경찰의 수색이 이륭양행까지 닿기 전에, 남은 기밀문서와 연락망 명단을 압록강 건너 신의주의 연락원에게 넘겨야 한다.";

        [SerializeField, Tooltip("1P 영웅 이름 (브리핑 표시용)")] string hero1Name = "윤서진";
        [SerializeField, Tooltip("2P 영웅 이름 (브리핑 표시용)")] string hero2Name = "강태오";

        [SerializeField] HistoryNoteData historyNote;

        [SerializeField, Tooltip("이 z 좌표를 넘어가면 강을 건넌 것으로 본다")]
        float riverCrossedZ = 12f;

        [SerializeField, Tooltip("켜면 남쪽(−Z)으로 건넌다: z가 riverCrossedZ보다 작아야 건넌 것. 안동(북) → 신의주(남) 맵")]
        bool crossTowardSouth;

        Phase phase = Phase.Briefing;
        bool documentsTaken;
        bool riverCrossed;
        bool ended;
        float elapsed;

        // 결과 통계
        int alarms;
        int knockouts;
        int captures;

        // 결과 화면 페이지: 0 = 결과, 1 = 기록, 2 = 창작, 3 = 오늘과의 연결
        int page;
        Vector2 scroll;

        GUIStyle title, line, big, body, small, centerLine, heading;

        int PageCount => historyNote != null ? 4 : 1;

        void OnEnable()
        {
            DocumentsPickup.PickedUp += OnPickedUp;
            Contact.DocumentsDelivered += OnDelivered;
            EnemyController.AlertStateChanged += OnAlert;
            Unit.Captured += OnCaptured;
            Unit.CaptureTimedOut += OnCaptureTimedOut;
        }

        void OnDisable()
        {
            DocumentsPickup.PickedUp -= OnPickedUp;
            Contact.DocumentsDelivered -= OnDelivered;
            EnemyController.AlertStateChanged -= OnAlert;
            Unit.Captured -= OnCaptured;
            Unit.CaptureTimedOut -= OnCaptureTimedOut;
            Time.timeScale = 1f;
        }

        void Start() => Time.timeScale = 0f; // 브리핑 동안 멈춤

        void OnPickedUp(Unit unit) => documentsTaken = true;
        void OnCaptured(Unit unit) => captures++;

        void OnAlert(EnemyController enemy, AlertState state)
        {
            if (phase != Phase.Playing)
                return;
            if (state == AlertState.Alarm) alarms++;
            if (state == AlertState.Unconscious) knockouts++;
        }

        void OnDelivered(Unit unit)
        {
            if (ended)
                return;
            phase = Phase.Result;
            page = 0;
            Time.timeScale = 0f;
            End(true, MissionEndReason.Delivered, "문서가 신의주의 연락원에게 넘어갔다.");
        }

        void OnCaptureTimedOut(Unit unit)
        {
            if (phase != Phase.Playing)
                return;
            // 실패 화면과 시간 멈춤은 지금 HeroHud가 한다. 여기서는 신호만 낸다
            phase = Phase.Failed;
            End(false, MissionEndReason.HeroNotRescued, $"{unit.DisplayName}을(를) 제때 구출하지 못했습니다.");
        }

        /// <summary>끝 신호를 한 번만 낸다</summary>
        void End(bool success, MissionEndReason reason, string reasonText)
        {
            if (ended)
                return;
            ended = true;
            var result = new MissionEnd(success, reason, reasonText, gameObject.scene.name,
                elapsed, alarms, knockouts, captures, SpyNotebookTaken());
            Debug.Log($"[MissionDirector] 미션 끝: {result}");
            Ended?.Invoke(result);
        }

        void Update()
        {
            switch (phase)
            {
                case Phase.Briefing:
                    if (StartPressed())
                        BeginMission();
                    break;

                case Phase.Playing:
                    elapsed += Time.deltaTime;
                    if (!riverCrossed)
                        riverCrossed = AllHeroesCrossed();
                    if (AllHeroesCaptured())
                    {
                        phase = Phase.Failed;
                        End(false, MissionEndReason.AllHeroesCaptured, "모든 요원이 붙잡혔습니다.");
                    }
                    break;

                case Phase.Result:
                    UpdateResultInput();
                    break;
            }
        }

        void BeginMission()
        {
            phase = Phase.Playing;
            Time.timeScale = 1f;
        }

        // ───────── 입력 ─────────

        static bool StartPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                return true;

            // 이미 참여한 패드의 A (참여한 바로 그 프레임은 제외)
            foreach (var c in UnitCommander.All)
                if (c is GamepadUnitCommander g && g.Device != null && !g.JustAssigned && g.Device.buttonSouth.wasPressedThisFrame)
                    return true;
            return false;
        }

        void UpdateResultInput()
        {
            var kb = Keyboard.current;
            bool next = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame);
            bool prev = kb != null && (kb.backspaceKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame);
            bool restart = kb != null && kb.rKey.wasPressedThisFrame;

            foreach (var pad in Gamepad.all)
            {
                next |= pad.buttonSouth.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame;
                prev |= pad.buttonEast.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame;
                restart |= pad.startButton.wasPressedThisFrame;
            }

            if (restart)
            {
                Restart();
                return;
            }
            if (next && page < PageCount - 1) { page++; scroll = Vector2.zero; }
            if (prev && page > 0) { page--; scroll = Vector2.zero; }
        }

        bool AllHeroesCrossed()
        {
            int heroes = 0;
            foreach (var unit in Unit.All)
            {
                if (unit.GetComponent<Hero>() == null)
                    continue;
                heroes++;
                float z = unit.transform.position.z;
                bool crossed = crossTowardSouth ? z <= riverCrossedZ : z >= riverCrossedZ;
                if (!crossed)
                    return false;
            }
            return heroes > 0;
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

        static bool SpyNotebookTaken()
        {
            foreach (var unit in Unit.All)
                if (unit.HasSpyNotebook)
                    return true;
            return false;
        }

        static void Restart()
        {
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }

        // ───────── 화면 (회색 상자 단계용 IMGUI) ─────────

        void EnsureStyles()
        {
            if (title != null)
                return;
            title = GameFont.Fix(new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15 });
            heading = new GUIStyle(title) { fontSize = 20 };
            line = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            big = GameFont.Fix(new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 34 });
            body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            centerLine = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 15, wordWrap = true };
        }

        void OnGUI()
        {
            GameFont.Apply();
            EnsureStyles();

            switch (phase)
            {
                case Phase.Briefing: DrawBriefing(); break;
                case Phase.Playing: DrawObjectives(); break;
                case Phase.Result: DrawResult(); break;
            }
        }

        // ── 브리핑 ──

        void DrawBriefing()
        {
            Dim(0.75f);
            float w = Mathf.Min(820f, Screen.width - 40f);
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height * 0.12f;

            var old = GUI.color;
            GUI.color = new Color(1f, 0.92f, 0.75f);
            GUI.Label(new Rect(0f, y, Screen.width, 44f), missionTitle, big);
            GUI.color = Color.white;
            GUI.Label(new Rect(0f, y + 46f, Screen.width, 24f), missionSubtitle, centerLine);

            y += 90f;
            GUI.Label(new Rect(x, y, w, 92f), briefing, body);

            y += 100f;
            GUI.Label(new Rect(x, y, w, 22f), "목표", title);
            GUI.Label(new Rect(x, y + 24f, w, 66f),
                $"1. 이륭양행 사무실에서 기밀문서를 챙긴다\n2. 압록강을 건넌다 — {hero1Name}은 철교 검문소(위조 통행증), {hero2Name}는 언 강(뱃사공)\n3. 신의주 화물 열차 앞 연락원 후보 둘 가운데 진짜에게 암구호를 대고 문서를 넘긴다\n   (암구호: 이륭양행 책상의 격자판으로 암호문을 풀거나, 신의주에서 엿듣는다)", line);

            y += 104f;
            GUI.Label(new Rect(x, y, w, 22f), "참여", title);
            GUI.Label(new Rect(x, y + 24f, w, 40f), PlayersStatus(), line);
            if (CoopSession.JoinHint != null)
            {
                GUI.color = new Color(0.8f, 0.9f, 1f);
                GUI.Label(new Rect(x, y + 64f, w, 22f), CoopSession.JoinHint, line);
                GUI.color = Color.white;
            }

            y += 100f;
            GUI.Label(new Rect(x, y, w, 22f), "화면 방식", title);
            if (GUI.Button(new Rect(x, y + 26f, 300f, 30f), CoopScreen.CurrentName))
                CoopSession.ToggleScreenMode();
            GUI.Label(new Rect(x + 312f, y + 30f, w - 312f, 22f), "F2 · 게임패드 Select로 바꾸기 (게임 중에도 가능)", line);

            y += 76f;
            if (GUI.Button(new Rect((Screen.width - 220f) * 0.5f, y, 220f, 40f), "작전 시작"))
                BeginMission();
            GUI.Label(new Rect(0f, y + 46f, Screen.width, 22f), "Enter · Space, 또는 참여한 게임패드의 A", centerLine);
            GUI.color = old;
        }

        string PlayersStatus()
        {
            string p1 = $"1P {hero1Name} (변장 요원): 키보드·마우스";
            string p2 = $"2P {hero2Name} (침투 요원)·뱃사공: 비어 있음";
            foreach (var c in UnitCommander.All)
            {
                string device = c.UsesGamepad ? "게임패드" : "키보드·마우스";
                if (c.PlayerIndex == 0) p1 = $"1P {hero1Name} (변장 요원): {device}";
                else p2 = $"2P {hero2Name} (침투 요원)·뱃사공: {device}";
            }
            return $"{p1}\n{p2}";
        }

        // ── 진행 중 목표 ──

        void DrawObjectives()
        {
            var box = new Rect(10f, 10f, 340f, 92f);
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(20f, 14f, 330f, 22f), $"{missionTitle}   {FormatTime(elapsed)}", title);
            DrawObjective(36f, documentsTaken, "이륭양행 사무실에서 기밀문서 챙기기");
            DrawObjective(56f, riverCrossed, "압록강 건너기 (두 요원 모두)");
            DrawObjective(76f, false, "신의주 진짜 연락원에게 문서 전달 (암구호)");
            GUI.color = old;
        }

        void DrawObjective(float y, bool done, string text)
        {
            GUI.color = done ? new Color(0.6f, 1f, 0.6f) : Color.white;
            GUI.Label(new Rect(20f, y, 330f, 22f), (done ? "[완료] " : "[  ] ") + text, line);
        }

        // ── 결과와 역사 노트 ──

        void DrawResult()
        {
            Dim(0.82f);
            float w = Mathf.Min(860f, Screen.width - 40f);
            float x = (Screen.width - w) * 0.5f;
            float top = Screen.height * 0.08f;
            float bottom = Screen.height - 70f;

            var old = GUI.color;
            switch (page)
            {
                case 0: DrawSummary(x, top, w); break;
                case 1: DrawEntries(x, top, w, bottom, "기록 — 사료로 확인된 사실", NoteKind.Record, new Color(0.75f, 0.9f, 1f)); break;
                case 2: DrawEntries(x, top, w, bottom, "창작 — 게임을 위해 지어낸 것", NoteKind.Fiction, new Color(1f, 0.85f, 0.6f)); break;
                case 3: DrawEntries(x, top, w, bottom, "오늘과의 연결", NoteKind.Today, new Color(0.7f, 1f, 0.7f)); break;
            }

            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            string nav = page < PageCount - 1
                ? $"{page + 1} / {PageCount}    다음: Enter · → · 패드 A    이전: Backspace · ← · 패드 B    다시 하기: R · 패드 Start"
                : $"{page + 1} / {PageCount}    이전: Backspace · ← · 패드 B    다시 하기: R · 패드 Start";
            GUI.Label(new Rect(0f, Screen.height - 50f, Screen.width, 24f), nav, centerLine);
            GUI.color = old;
        }

        void DrawSummary(float x, float y, float w)
        {
            GUI.color = new Color(0.6f, 1f, 0.6f);
            GUI.Label(new Rect(0f, y + 20f, Screen.width, 44f), "작전 성공", big);
            GUI.color = Color.white;
            GUI.Label(new Rect(0f, y + 70f, Screen.width, 24f), "문서가 신의주의 연락원에게 넘어갔다.", centerLine);

            float ty = y + 130f;
            DrawStat(x, w, ref ty, "걸린 시간", FormatTime(elapsed));
            DrawStat(x, w, ref ty, "경보가 울린 횟수", $"{alarms}회");
            DrawStat(x, w, ref ty, "기절시킨 적", $"{knockouts}명");
            DrawStat(x, w, ref ty, "붙잡혔던 횟수", $"{captures}회");
            DrawStat(x, w, ref ty, "밀정 수첩", SpyNotebookTaken() ? "빼앗음" : "못 찾음");

            if (SpyNotebookTaken())
            {
                GUI.color = new Color(1f, 0.85f, 0.6f);
                GUI.Label(new Rect(x, ty + 6f, w, 44f),
                    "밀정의 수첩에는 누구를 밀고했는지 적혀 있었다. 실제로 안동 교통사무국장 홍성익도 밀정의 밀고로 붙잡혔다.", centerLine);
                GUI.color = Color.white;
                ty += 50f;
            }

            if (historyNote != null)
            {
                GUI.color = new Color(1f, 0.92f, 0.75f);
                GUI.Label(new Rect(0f, ty + 30f, Screen.width, 24f),
                    $"역사 노트: {historyNote.title} ({historyNote.period}) — 다음 장에서", centerLine);
            }
        }

        void DrawStat(float x, float w, ref float y, string label, string value)
        {
            GUI.Label(new Rect(x + w * 0.25f, y, w * 0.3f, 26f), label, body);
            GUI.Label(new Rect(x + w * 0.55f, y, w * 0.3f, 26f), value, body);
            y += 30f;
        }

        void DrawEntries(float x, float y, float w, float bottom, string title, NoteKind kind, Color accent)
        {
            GUI.color = accent;
            GUI.Label(new Rect(x, y, w, 30f), title, heading);
            GUI.color = Color.white;

            List<NoteEntry> entries = historyNote.Of(kind);
            var view = new Rect(x, y + 40f, w, bottom - (y + 40f));

            // 항목 높이를 미리 재서 스크롤 영역을 정한다
            float inner = w - 24f;
            float total = 0f;
            foreach (var e in entries)
                total += EntryHeight(e, inner) + 14f;

            scroll = GUI.BeginScrollView(view, scroll, new Rect(0f, 0f, inner, Mathf.Max(total, view.height - 4f)));
            float ey = 0f;
            foreach (var e in entries)
            {
                string text = "• " + e.text;
                float h = body.CalcHeight(new GUIContent(text), inner);
                GUI.Label(new Rect(0f, ey, inner, h), text, body);
                ey += h;

                string src = SourceLine(e);
                if (src != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.6f);
                    float sh = small.CalcHeight(new GUIContent(src), inner - 14f);
                    GUI.Label(new Rect(14f, ey, inner - 14f, sh), src, small);
                    GUI.color = Color.white;
                    ey += sh;
                }
                ey += 14f;
            }
            GUI.EndScrollView();
        }

        float EntryHeight(NoteEntry e, float width)
        {
            float h = body.CalcHeight(new GUIContent("• " + e.text), width);
            string src = SourceLine(e);
            if (src != null)
                h += small.CalcHeight(new GUIContent(src), width - 14f);
            return h;
        }

        static string SourceLine(NoteEntry e)
        {
            if (string.IsNullOrEmpty(e.source))
                return null;
            return string.IsNullOrEmpty(e.url) ? $"출처: {e.source}" : $"출처: {e.source} ({e.url})";
        }

        static void Dim(float alpha)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
