using UnityEngine;
using UnityEngine.Audio;

namespace HistoryGame.Presentation
{
    /// <summary>
    /// 유닛·능력 효과와 소리 데이터 (③). 판정이 있는 효과의 임시 모양(연막·돌)과 적 소리(호루라기·개 짖기).
    /// 파일: Resources/Presentation/UnitFxData — 메뉴 "HistoryGame/효과/유닛 효과 데이터 만들기·갱신"으로 만든다.
    /// 판정 크기(반경·시간)는 ②의 신호 값을 그대로 쓴다. 여기 값은 모양·소리만 바꾼다 (보이는 것 = 판정).
    /// 색은 연결 규칙 3-1 색 예약표대로 흰·회색·흙색만.
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/효과/유닛 효과 데이터", fileName = "UnitFxData")]
    public class UnitFxData : ScriptableObject
    {
        /// <summary>Resources 안의 경로 (확장자 빼고)</summary>
        public const string ResourcePath = "Presentation/UnitFxData";

        [Header("연막 (VFX_Smoke_Cloud) — 판정: SmokeCloud.Radius·Duration")]
        [Tooltip("②가 그리는 임시 구를 숨기고 이 효과로 바꾼다 (충돌체는 그대로)")]
        public bool hideSmokeSphere = true;
        [Tooltip("판정 반경을 보여 주는 옅은 원기둥 색 (회색)")]
        public Color smokeCylinderColor = new(0.78f, 0.78f, 0.78f, 0.22f);
        [Tooltip("원기둥 높이 = 반경 × 이 값")]
        [Min(0.1f)] public float smokeCylinderHeightScale = 1.2f;
        [Tooltip("연기 입자 색 (회색)")]
        public Color smokeParticleColor = new(0.82f, 0.82f, 0.82f, 0.55f);
        [Tooltip("연기 입자 수 (최대 200)")]
        [Range(10, 200)] public int smokeParticles = 120;
        [Tooltip("연기 입자 크기 = 반경 × 이 값")]
        [Min(0.05f)] public float smokeParticleSizeScale = 0.7f;
        [Tooltip("끝나기 몇 초 전부터 옅어지나")]
        [Min(0.1f)] public float smokeFadeSeconds = 1f;

        [Header("돌 떨어짐 먼지 (VFX_Stone_Land) — 판정: StoneProjectile.Landed 소리 반경은 ②의 흰 고리")]
        public Color stoneDustColor = new(0.55f, 0.48f, 0.40f, 0.7f);
        [Range(4, 60)] public int stoneDustParticles = 18;
        [Min(0.05f)] public float stoneDustSize = 0.35f;
        [Min(0.1f)] public float stoneDustLifetime = 0.7f;
        [Min(1)] public int stoneDustPool = 4;

        [Header("소리")]
        [Tooltip("경보가 새로 시작될 때 발견한 적이 부는 호루라기 (여러 벌 무작위). 동물은 불지 않음")]
        public AudioClip[] whistleClips;
        [Tooltip("같은 적이 다시 불기까지 최소 초")]
        [Min(0f)] public float whistleCooldown = 4f;
        [Range(0f, 1f)] public float whistleVolume = 0.9f;

        [Tooltip("개 짖기 (EnemyController.Barked)")]
        public AudioClip[] barkClips;
        [Range(0f, 1f)] public float barkVolume = 0.85f;

        [Tooltip("돌 떨어지는 소리 (StoneProjectile.Landed)")]
        public AudioClip[] stoneClips;
        [Range(0f, 1f)] public float stoneVolume = 0.7f;

        [Header("소리 공간감 (위에서 약 22m로 내려다봄)")]
        [Range(0f, 1f)] public float spatialBlend = 0.8f;
        [Min(0.1f)] public float minDistance = 8f;
        [Min(1f)] public float maxDistance = 45f;
        [Min(1)] public int audioPool = 8;
        [Tooltip("⑤ 오디오 믹서의 효과음 그룹. 비워 두면 기본 출력")]
        public AudioMixerGroup outputGroup;

        [Header("효과 품질 (⑤ 설정 낮음·보통·높음 = UnitFxDirector.Quality 0·1·2)")]
        [Tooltip("낮음: 입자를 적고 작고 짧게 — 바꾸면 이미 떠 있는 연기도 바로 줄어든다")]
        public FxQualityLevel lowQuality = new(0.35f, 0.6f, 0.6f, 0.75f);
        public FxQualityLevel normalQuality = new(1f, 1f, 1f, 1f);
        [Tooltip("높음: 입자를 더 많이 (200개 이하)")]
        public FxQualityLevel highQuality = new(1.5f, 1.05f, 1.15f, 1f);

        /// <summary>단계 번호(0 낮음 / 1 보통 / 2 높음)의 배율</summary>
        public FxQualityLevel Level(int quality) => quality <= 0 ? lowQuality : quality >= 2 ? highQuality : normalQuality;

        [Header("암호 맞추기 손 소품 (CipherMatch.Started ~ Solved/Cancelled 동안)")]
        [Tooltip("격자판(Prop_CipherGrid) — 격자판을 가진 영웅의 오른손")]
        public GameObject cipherGridPrefab;
        [Tooltip("암호문 편지(Prop_CipherLetter) — 문서를 가진 영웅의 왼손")]
        public GameObject cipherLetterPrefab;
        [Tooltip("손 뼈 기준 위치 (m)")]
        public Vector3 handPropOffset = new(0f, 0.08f, 0.04f);
        [Tooltip("손 뼈 기준 회전 (도)")]
        public Vector3 handPropEuler = new(-70f, 0f, 0f);
        [Tooltip("3D 모델이 없는 캡슐일 때 몸 중심에서 띄울 위치 (m)")]
        public Vector3 capsulePropOffset = new(0.3f, 1.1f, 0.35f);

        [Header("손등불 (철교 등불 보초) — 보이기만, 시야 판정은 ②")]
        [Tooltip("Prop_HandLantern (손잡이 위 끝이 기준점)")]
        public GameObject lanternPrefab;
        [Tooltip("이 EnemyData 이름을 가진 적에게 손등불을 쥐여 준다")]
        public string lanternEnemyData = "Enemy_BridgeLantern";
        [Tooltip("손 뼈에서 손잡이까지 아래로 (m)")]
        public float lanternHandDrop = 0.04f;
        [Tooltip("3D 모델이 없을 때 몸 기준 위치 (왼쪽 앞, m)")]
        public Vector3 lanternCapsuleOffset = new(-0.3f, 0.85f, 0.15f);
        public bool lanternLight = true;
        [Tooltip("등불 주황 (색 예약표: 등불·굴뚝에만)")]
        public Color lanternLightColor = new(1f, 0.72f, 0.4f);
        [Min(0f)] public float lanternLightIntensity = 1.2f;
        [Min(0.5f)] public float lanternLightRange = 4f;
    }
}
