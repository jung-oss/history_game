using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 잠입 판정 수치 — 지금은 발소리. 코드는 이 값만 읽는다.
    /// (능력·이동 설계 12절: 이동 상태별 소리 반경 = 기본 반경 × 인물 발소리 값. 적의 소리 감지와 같은 값)
    ///
    /// 에셋 만들기 (선택): Assets/_Project/Resources 폴더에서 Create → HistoryGame → Stealth Rules, 이름 "StealthRules".
    /// 에셋이 없으면 아래 기본값으로 돈다.
    /// 인물마다 다른 값은 HeroData.footstepLoudness(소월·도하는 작게), 적마다 다른 값은 EnemyData.hearingMultiplier(개는 크게).
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Stealth Rules", fileName = "StealthRules")]
    public class StealthRules : ScriptableObject
    {
        [Header("발소리 반경 (m)")]
        [Tooltip("걸을 때 발소리가 들리는 반지름")]
        public float walkRadius = 6f;

        [Tooltip("포복할 때 발소리가 들리는 반지름 (아주 가까워야 들림)")]
        public float crouchRadius = 1.5f;

        [Tooltip("사람을 업고 있을 때 반경 배율")]
        public float carryingMultiplier = 1.3f;

        [Tooltip("얼음 위에서 반경 배율 (얼음 구역 IceZone)")]
        public float iceMultiplier = 1.5f;

        [Header("발걸음 간격 (m) — 이만큼 움직일 때마다 한 걸음")]
        public float walkStride = 1.4f;
        public float crouchStride = 0.7f;

        [Header("적이 들었을 때")]
        [Tooltip("한 걸음을 들을 때마다 오르는 경계도 (0~1)")]
        public float awarenessPerStep = 0.3f;

        [Tooltip("발소리만으로는 경계도가 이 값을 넘지 않는다 → 소리만으로 경보가 되지 않는다(보여야 경보)")]
        public float awarenessCap = 0.9f;

        [Tooltip("이 높이(m) 넘게 차이 나면 다른 층으로 보고 듣지 못한다")]
        public float maxHeightDifference = 2.5f;

        [Header("판정 표시 (흰 소리 고리)")]
        [Tooltip("발소리 고리를 보여 주는가")]
        public bool showRings = true;

        [Tooltip("한 사람의 발소리 고리는 이 시간(초)에 한 번만 (깜빡임 초당 3번 이하 규칙)")]
        public float ringIntervalSeconds = 1f;

        [Header("개 먹이 (적 유닛 문서 3-2·4절)")]
        [Tooltip("먹이를 던질 수 있는 거리(m)는 Ability_DogFood 데이터의 range. 이 값은 먹이가 개를 끄는 반지름(m)")]
        public float baitLureRadius = 10f;

        [Tooltip("개가 먹이를 먹는 시간(초). 먹는 동안 개는 보지도 듣지도 못한다")]
        public float baitEatSeconds = 8f;

        [Tooltip("아무 개도 오지 않으면 먹이가 이 시간(초) 뒤 사라진다")]
        public float baitLifetimeSeconds = 30f;

        [Tooltip("먹이가 날아가는 시간(초)")]
        public float baitFlightSeconds = 0.6f;

        [Header("개집 가두기")]
        [Tooltip("개집 문 앞 이 거리(m) 안에 영웅이 멈춰 서면 문을 닫기 시작한다")]
        public float kennelDoorRadius = 1.8f;

        [Tooltip("문을 닫는 시간(초). 그동안 움직이면 취소")]
        public float kennelCloseSeconds = 1.2f;

        static StealthRules current;

        /// <summary>지금 쓰는 규칙. Resources/StealthRules 에셋, 없으면 기본값</summary>
        public static StealthRules Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<StealthRules>("StealthRules");
                    if (current == null)
                    {
                        current = CreateInstance<StealthRules>();
                        current.name = "StealthRules (기본값)";
                    }
                }
                return current;
            }
            set => current = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;
    }
}
