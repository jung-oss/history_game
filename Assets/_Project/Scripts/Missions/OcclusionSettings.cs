using UnityEngine;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 건물 가림 처리 2단계 A — 영웅 둘레 투명 구멍 수치 (기획: 건물_투명화_기획 4-2절).
    /// 에셋: Assets/_Project/Resources/Map/OcclusionSettings.asset (메뉴 "HistoryGame/건물 투명화/2단계 - 설정 데이터·시험 재질 만들기").
    /// 에셋이 없으면 아래 시작값을 쓴다. Play 중에 값을 바꾸면 바로 반영된다.
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Occlusion Settings", fileName = "OcclusionSettings")]
    public class OcclusionSettings : ScriptableObject
    {
        [Tooltip("영웅 거리에서 잰 구멍 반경 (m)")]
        public float holeRadius = 3.5f;

        [Tooltip("가장자리가 부드럽게 이어지는 폭 (m)")]
        public float edgeSoftness = 1.0f;

        [Range(0f, 1f), Tooltip("구멍 가운데에서도 남기는 비율 — 건물 윤곽이 보이게")]
        public float minKeep = 0.25f;

        [Tooltip("영웅보다 이만큼(m) 넘게 카메라 쪽에 있어야 비친다 — 영웅 바로 옆 벽은 그대로")]
        public float depthMargin = 0.6f;

        [Tooltip("깊이 차이에 따라 서서히 비치는 구간 (m)")]
        public float depthFade = 1.5f;

        [Tooltip("구멍 가운데 높이 (발에서 m)")]
        public float heroPointHeight = 1.0f;

        [Min(1f), Tooltip("디더 무늬 한 칸 크기 (화면 픽셀). 4K에서 너무 잘면 2로")]
        public float ditherScale = 1f;

        static OcclusionSettings cached;
        static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cached = null;
            loaded = false;
        }

        /// <summary>Resources/Map/OcclusionSettings, 없으면 시작값</summary>
        public static OcclusionSettings Current
        {
            get
            {
                if (!loaded)
                {
                    cached = Resources.Load<OcclusionSettings>("Map/OcclusionSettings");
                    if (cached == null)
                        cached = CreateInstance<OcclusionSettings>();
                    loaded = true;
                }
                return cached;
            }
        }
    }
}
