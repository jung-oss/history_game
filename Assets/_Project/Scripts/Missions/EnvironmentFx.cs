using HistoryGame.Game;
using UnityEngine;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 환경 효과 하나 (④, MVP 맵 아트 문서 10절). 파티클 시스템과 같은 오브젝트에 붙는다.
    /// ⑤의 효과 품질(GameSettings.Current.effectQuality)을 따른다 — 시작할 때 한 번, 설정이 바뀌면(GameSettings.Changed) 다시.
    ///   낮음: 입자 절반 (offOnLow면 끔) / 보통: 그대로 / 높음: 1.5배. 어떤 효과도 입자 200개를 넘지 않는다.
    /// 판정이 없는 효과만 이 컴포넌트를 쓴다(눈·안개·반짝임·등불 빛 무리·굴뚝 연기). 판정이 있는 효과는 품질로 끄지 않는다.
    /// 맵 빌더("아트 입히기")가 만들어 붙인다. 손으로 놓지 않는다.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class EnvironmentFx : MonoBehaviour
    {
        [SerializeField, Tooltip("보통 품질의 최대 입자 수")] int baseMaxParticles = 100;
        [SerializeField, Tooltip("보통 품질의 초당 입자 수")] float baseRate = 10f;
        [SerializeField, Tooltip("낮음 품질이면 끈다 (강 안개·등불 빛 무리)")] bool offOnLow;
        [SerializeField, Tooltip("켜면 카메라가 보는 땅 위를 따라간다 (눈)")] bool followCamera;
        [SerializeField, Tooltip("카메라를 따라갈 때의 높이 (m)")] float followHeight = 14f;

        const int MaxParticlesCap = 200;
        ParticleSystem ps;

        void Awake() => ps = GetComponent<ParticleSystem>();

        void OnEnable()
        {
            GameSettings.Changed += OnSettingsChanged;
            Apply(GameSettings.Current.effectQuality);
        }

        void OnDisable() => GameSettings.Changed -= OnSettingsChanged;

        void OnSettingsChanged(SettingsData s) => Apply(s.effectQuality);

        void Apply(EffectQuality quality)
        {
            if (ps == null)
                return;
            if (offOnLow && quality == EffectQuality.Low)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }

            float m = quality switch
            {
                EffectQuality.Low => 0.5f,
                EffectQuality.High => 1.5f,
                _ => 1f,
            };
            var main = ps.main;
            main.maxParticles = Mathf.Clamp(Mathf.RoundToInt(baseMaxParticles * m), 1, MaxParticlesCap);
            var emission = ps.emission;
            if (baseRate > 0f)
                emission.rateOverTime = baseRate * m;
            if (!ps.isPlaying)
                ps.Play(true);
        }

        void LateUpdate()
        {
            if (!followCamera)
                return;
            var cam = Camera.main;
            if (cam == null)
                return;
            // 카메라가 내려다보는 땅(y = 0) 위 지점으로 옮긴다
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Mathf.Abs(ray.direction.y) < 0.01f)
                return;
            float t = -ray.origin.y / ray.direction.y;
            if (t <= 0f)
                return;
            Vector3 p = ray.GetPoint(t);
            transform.position = new Vector3(p.x, followHeight, p.z);
        }
    }
}
