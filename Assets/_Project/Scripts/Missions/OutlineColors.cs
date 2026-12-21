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

        // rim은 "작을수록 굵다"(셰이더의 지수). 색약 모드는 모든 칸이 평소보다 같거나 굵고,
        // 적은 단계가 오를수록 확실히 굵어지며 안쪽 채움도 진해진다 (12-18 ⑤ 확인 결과로 고침)
        [Header("아군 — 색약 모드 (1P·2P를 굵기·채움으로도 나눔. 둘 다 평소보다 굵게)")]
        public OutlineStyle[] heroesColorblind =
        {
            new(new Color(0.20f, 0.45f, 1.00f), 0.45f, 1.4f),   // 1P: 가장 굵고 진하게
            new(new Color(0.70f, 0.95f, 1.00f), 0.25f, 1.9f),   // 2P: 굵게, 채움은 옅게
        };

        [Header("적 — AlertState 순서: 순찰, 의심, 수색, 경보, 대화 중, 동료 구하기, 기절, 포박, 갇힘")]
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
            new(new Color(0.60f, 0.60f, 0.60f, 0.5f), 0f, 3.5f),   // 갇힘(개집, 동물만): 옅은 회색 (12-18 ②)
        };

        [Header("적 — 색약 모드 (모든 칸이 평소보다 굵음. 단계가 오를수록 더 굵고 진해지며, 수색은 초당 1번·경보는 2번 깜빡임)")]
        public OutlineStyle[] enemiesColorblind =
        {
            new(new Color(1.00f, 1.00f, 1.00f, 0.9f), 0.00f, 2.2f),       // 순찰 (평소 3.0)
            new(new Color(1.00f, 0.90f, 0.20f), 0.05f, 1.6f),             // 의심 (평소 2.5)
            new(new Color(1.00f, 0.55f, 0.10f), 0.12f, 1.1f, 1f),         // 수색 (평소 2.2) + 깜빡임 1
            new(new Color(1.00f, 0.20f, 0.60f), 0.25f, 0.7f, 2f),         // 경보 (평소 1.8) + 깜빡임 2, 자홍
            new(new Color(1.00f, 1.00f, 1.00f, 0.9f), 0.00f, 2.2f),       // 대화 중 = 순찰
            new(new Color(1.00f, 0.55f, 0.10f), 0.12f, 1.1f, 1f),         // 동료 구하기 = 수색
            new(new Color(0.60f, 0.60f, 0.60f, 0.5f), 0.00f, 2.8f),       // 기절 (평소 3.5)
            new(new Color(0.60f, 0.60f, 0.60f, 0.5f), 0.00f, 2.8f),       // 포박
            new(new Color(0.60f, 0.60f, 0.60f, 0.5f), 0.00f, 2.8f),       // 갇힘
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
            if (set == null || set.Length == 0)
                return new OutlineStyle(Color.white, 0f, 3f);
            // 에셋이 새 칸(갇힘 등)보다 짧으면 마지막 칸(쓰러짐 계열 옅은 회색)을 쓴다
            if (i < 0 || i >= set.Length)
                i = set.Length - 1;
            return set[i];
        }

        /// <summary>에셋 값을 코드 기본값으로 되돌린다 (메뉴 "건물 투명화/1단계 - 색 데이터를 기본값으로")</summary>
        public void ResetToCodeDefaults()
        {
            var fresh = CreateInstance<OutlineColors>();
            heroes = fresh.heroes;
            heroesColorblind = fresh.heroesColorblind;
            enemies = fresh.enemies;
            enemiesColorblind = fresh.enemiesColorblind;
            DestroyImmediate(fresh);
            ModeChanged?.Invoke();
        }

        [ContextMenu("시험: 색약 모드 켜기·끄기 (Play 중)")]
        void ToggleColorblindForTest() => SetColorblindMode(!ColorblindMode);
    }
}
