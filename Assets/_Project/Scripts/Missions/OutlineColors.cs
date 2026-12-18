using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 인물 테두리 색 데이터 (연결 규칙 3절 "인물 테두리 색", 확정 2026-12-16).
    /// - 아군: 파랑 계열. 1P·2P는 밝기·색조로 나눈다 (Unit.OwnerIndex 0 = 1P, 1 = 2P)
    /// - 적: 경계 단계를 따라감 — 평소 흰 → 의심 노랑 → 수색 주황 → 경보 빨강 (EnemyController.State)
    /// - 색약 모드: 색과 함께 굵기·깜빡임도 단계별로 다르게. 모드를 켜고 끄는 설정 화면은 ⑤가 만들고 SetColorblindMode를 부른다.
    /// 에셋: Assets/_Project/Data/Visual/OutlineColors.asset (메뉴 "HistoryGame/건물 투명화/1단계 - 실루엣 재질·색 데이터 만들기")
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Outline Colors", fileName = "OutlineColors")]
    public class OutlineColors : ScriptableObject
    {
        /// <summary>색약 모드가 바뀜 (⑤ 설정 → 모든 UnitOutline이 다시 칠함)</summary>
        public static event System.Action ModeChanged;

        /// <summary>지금 색약 모드인가</summary>
        public static bool ColorblindMode { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ModeChanged = null;
            ColorblindMode = false;
        }

        /// <summary>⑤ 설정 화면이 부른다</summary>
        public static void SetColorblindMode(bool on)
        {
            if (ColorblindMode == on)
                return;
            ColorblindMode = on;
            ModeChanged?.Invoke();
        }

        [Header("아군 (0 = 1P, 1 = 2P) — 화면 분할선 색과 맞춘다")]
        public OutlineStyle[] heroes =
        {
            new(new Color(0.25f, 0.50f, 1.00f), 0.35f, 2.5f),   // 1P 짙은 파랑
            new(new Color(0.55f, 0.88f, 1.00f), 0.35f, 2.5f),   // 2P 밝은 하늘색
        };

        [Header("아군 — 색약 모드 (1P·2P를 굵기로도 나눔)")]
        public OutlineStyle[] heroesColorblind =
        {
            new(new Color(0.20f, 0.45f, 1.00f), 0.45f, 1.6f),
            new(new Color(0.70f, 0.95f, 1.00f), 0.20f, 3.5f),
        };

        [Header("적 — AlertState 순서: 순찰, 의심, 수색, 경보, 대화 중, 동료 구하기, 기절, 포박")]
        public OutlineStyle[] enemies =
        {
            new(new Color(1.00f, 1.00f, 1.00f, 0.9f), 0f, 3.0f),   // 순찰: 흰
            new(new Color(1.00f, 0.90f, 0.20f), 0f, 2.5f),         // 의심: 노랑
            new(new Color(1.00f, 0.55f, 0.10f), 0f, 2.2f),         // 수색: 주황
            new(new Color(1.00f, 0.15f, 0.10f), 0f, 1.8f),         // 경보: 빨강
            new(new Color(1.00f, 1.00f, 1.00f, 0.9f), 0f, 3.0f),   // 대화 중: 평소와 같음
            new(new Color(1.00f, 0.55f, 0.10f), 0f, 2.2f),         // 동료 구하기: 수색과 같음
            new(new Color(0.60f, 0.60f, 0.60f, 0.5f), 0f, 3.5f),   // 기절: 옅은 회색
            new(new Color(0.60f, 0.60f, 0.60f, 0.5f), 0f, 3.5f),   // 포박: 옅은 회색
        };

        [Header("적 — 색약 모드 (단계가 오를수록 굵어지고, 수색·경보는 깜빡임)")]
        public OutlineStyle[] enemiesColorblind =
        {
            new(new Color(1.00f, 1.00f, 1.00f, 0.9f), 0f, 4.0f),
            new(new Color(1.00f, 0.90f, 0.20f), 0f, 2.8f),
            new(new Color(1.00f, 0.55f, 0.10f), 0f, 2.0f, 1f),
            new(new Color(1.00f, 0.20f, 0.60f), 0.15f, 1.3f, 2f),
            new(new Color(1.00f, 1.00f, 1.00f, 0.9f), 0f, 4.0f),
            new(new Color(1.00f, 0.55f, 0.10f), 0f, 2.0f, 1f),
            new(new Color(0.60f, 0.60f, 0.60f, 0.5f), 0f, 5.0f),
            new(new Color(0.60f, 0.60f, 0.60f, 0.5f), 0f, 5.0f),
        };

        public OutlineStyle Hero(int ownerIndex)
        {
            var set = ColorblindMode ? heroesColorblind : heroes;
            if (set == null || set.Length == 0)
                return new OutlineStyle(Color.cyan, 0.35f, 2.5f);
            return set[Mathf.Clamp(ownerIndex, 0, set.Length - 1)];
        }

        public OutlineStyle Enemy(AlertState state)
        {
            var set = ColorblindMode ? enemiesColorblind : enemies;
            int i = (int)state;
            if (set == null || i < 0 || i >= set.Length)
                return new OutlineStyle(Color.white, 0f, 3f);
            return set[i];
        }

        [ContextMenu("시험: 색약 모드 켜기·끄기 (Play 중)")]
        void ToggleColorblindForTest() => SetColorblindMode(!ColorblindMode);
    }
}
