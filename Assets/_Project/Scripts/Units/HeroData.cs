using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 영웅 한 명의 정보와 수치.
    /// 만들기: Project 창 오른쪽 클릭 → Create → HistoryGame → Hero Data
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Hero Data", fileName = "Hero_")]
    public class HeroData : ScriptableObject
    {
        public string displayName = "요원";

        [Tooltip("역할 (예: 변장 요원)")]
        public string role = "요원";

        [TextArea(3, 6), Tooltip("가상 인물의 사연. 브리핑·역사 노트에 쓴다")]
        public string background;

        [Header("기력")]
        public float maxEnergy = 100f;

        [Tooltip("1초마다 차는 기력")]
        public float energyRegenPerSecond = 4f;

        [Header("이동")]
        public float moveSpeed = 3.5f;

        [Tooltip("포복 이동 속도(m/s). 포복 동작(HG@Crouch_Walk)이 약 0.6m/s에 맞춰져 있어 이보다 빠르면 미끄러져 보인다")]
        public float crouchSpeed = 0.6f;

        [Tooltip("이 인물이 더 쓸 수 있는 이동 지점 종류 (능력·이동 설계 5절). 낮은 담·사다리·밧줄은 모두가 쓰므로 넣지 않아도 된다(TraversalRules.everyoneCan). " +
                 "예: 강태오 = 높은 담·창문·트러스 매달리기 / 윤서진 = 창문 / 도하 = 높은 담·창문·개구멍 / 이말순 = 창문·개구멍")]
        public TraversalKind[] traversals = { };

        [Tooltip("높은 담 아래서 동료를 받쳐 올려 주는 시간(초). 노석주·강태오는 짧게(능력·이동 설계 6절)")]
        public float boostSeconds = 2f;

        [Tooltip("밧줄 걸기를 할 수 있는가 (강태오). 맵에 밧줄 자리(TraversalPoint 6)가 있으면 능력 칸이 저절로 생긴다")]
        public bool canHangRope;

        [Header("소리")]
        [Tooltip("발소리 값 (1 = 보통). 반경 = 기본 반경(StealthRules) × 이 값. 소월·도하는 작게(예: 0.5)")]
        public float footstepLoudness = 1f;

        /// <summary>이 인물이 이 종류의 이동 지점을 쓸 수 있는가 (모두가 쓰는 종류 포함)</summary>
        public bool CanTraverse(TraversalKind kind) =>
            TraversalRules.Current.EveryoneCan(kind) || System.Array.IndexOf(traversals, kind) >= 0;
    }
}
