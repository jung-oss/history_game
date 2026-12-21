using System.Collections.Generic;
using HistoryGame.Abilities;
using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Presentation
{
    /// <summary>
    /// 유닛·능력 효과와 소리를 ②의 신호에 붙이는 곳 (③). 씬에 두지 않는다 — 게임이 시작되면 코드로 하나 생기고
    /// 씬이 바뀌어도 남는다(⑤ 관리자와 같은 방식). 판정은 하지 않고, 신호에 실린 위치·반경·시간을 그대로 보여 준다.
    ///  · SmokeCloud.Spawned/Cleared → 연막 효과 (SmokeFx)
    ///  · StoneProjectile.Landed → 돌 떨어짐 먼지 + 소리
    ///  · EnemyController.AlertChanged (AlarmStarted) → 발견한 적 자리에서 호루라기 (동물 제외)
    ///  · EnemyController.Barked → 개 짖는 소리
    /// 데이터: Resources/Presentation/UnitFxData (없으면 기본값, 소리 없음)
    /// </summary>
    public class UnitFxDirector : MonoBehaviour
    {
        /// <summary>
        /// 효과 품질 단계: 0 낮음 / 1 보통 / 2 높음 (⑤의 GameSettings.effectQuality를 그대로 넣는다).
        /// 바꾸면 이미 떠 있는 연막도 바로 바뀐다.
        /// </summary>
        public static int Quality
        {
            get => quality;
            set
            {
                int v = Mathf.Clamp(value, 0, 2);
                if (v == quality)
                    return;
                quality = v;
                if (Instance != null)
                    Instance.ApplyQuality();
            }
        }
        static int quality = 1;

        /// <summary>예전 자리 (낮음이면 true). Quality를 쓰는 것을 권함</summary>
        public static bool LowQuality
        {
            get => quality == 0;
            set => Quality = value ? 0 : 1;
        }

        public static UnitFxDirector Instance { get; private set; }

        UnitFxData data;
        readonly Dictionary<SmokeCloud, SmokeFx> smokes = new();
        readonly Dictionary<EnemyController, float> lastWhistle = new();
        readonly List<ParticleSystem> dustPool = new();
        readonly List<AudioSource> audioPool = new();
        int nextDust;
        int nextAudio;

        FxQualityLevel Level => data.Level(quality);

        void ApplyQuality()
        {
            var level = Level;
            foreach (var fx in smokes.Values)
                if (fx != null)
                    fx.ApplyQuality(level);
            foreach (var ps in dustPool)
                ApplyDustQuality(ps, level);
        }

        void ApplyDustQuality(ParticleSystem ps, FxQualityLevel level)
        {
            var main = ps.main;
            float life = data.stoneDustLifetime * level.lifetime;
            float size = data.stoneDustSize * level.size;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            var c = data.stoneDustColor;
            c.a *= level.alpha;
            main.startColor = c;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null)
                return;
            var go = new GameObject("[UnitFx]");
            DontDestroyOnLoad(go);
            go.AddComponent<UnitFxDirector>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            data = Resources.Load<UnitFxData>(UnitFxData.ResourcePath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UnitFxData>();
                Debug.Log("[UnitFx] Resources/Presentation/UnitFxData가 없어 기본값으로 시작 (소리 없음). 메뉴 HistoryGame/효과/유닛 효과 데이터 만들기·갱신");
            }
            for (int i = 0; i < data.audioPool; i++)
                audioPool.Add(NewAudioSource(i));
            for (int i = 0; i < data.stoneDustPool; i++)
                dustPool.Add(NewDust(i));
            gameObject.AddComponent<CipherPropsFx>().Init(data);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, _) => scanTimer = 0f;
        }

        void OnEnable()
        {
            SmokeCloud.Spawned += OnSmokeSpawned;
            SmokeCloud.Cleared += OnSmokeCleared;
            StoneProjectile.Landed += OnStoneLanded;
            EnemyController.AlertChanged += OnAlertChanged;
            EnemyController.Barked += OnBarked;
        }

        void OnDisable()
        {
            SmokeCloud.Spawned -= OnSmokeSpawned;
            SmokeCloud.Cleared -= OnSmokeCleared;
            StoneProjectile.Landed -= OnStoneLanded;
            EnemyController.AlertChanged -= OnAlertChanged;
            EnemyController.Barked -= OnBarked;
            if (Instance == this)
                Instance = null;
        }

        // ───────── 연막 ─────────

        void OnSmokeSpawned(SmokeCloud cloud)
        {
            if (cloud == null)
                return;
            smokes[cloud] = SmokeFx.Create(cloud, data, Level);
        }

        void OnSmokeCleared(SmokeCloud cloud)
        {
            if (cloud != null && smokes.TryGetValue(cloud, out var fx))
            {
                if (fx != null)
                    fx.End();
                smokes.Remove(cloud);
            }
        }

        // ───────── 돌 ─────────

        void OnStoneLanded(Vector3 where, float noiseRadius)
        {
            if (dustPool.Count > 0)
            {
                var ps = dustPool[nextDust];
                nextDust = (nextDust + 1) % dustPool.Count;
                ps.transform.position = where + Vector3.up * 0.05f;
                var emitCount = Mathf.Clamp(Mathf.RoundToInt(data.stoneDustParticles * Level.count), 2, 60);
                ps.Emit(emitCount);
            }
            Play(data.stoneClips, where, data.stoneVolume);
        }

        ParticleSystem NewDust(int i)
        {
            var ps = FxShapes.NewParticleSystem($"VFX_Stone_Land_{i}", transform);
            var main = ps.main;
            main.maxParticles = 60;
            main.startLifetime = new ParticleSystem.MinMaxCurve(data.stoneDustLifetime * 0.6f, data.stoneDustLifetime);
            main.startSize = new ParticleSystem.MinMaxCurve(data.stoneDustSize * 0.5f, data.stoneDustSize);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startColor = data.stoneDustColor;
            main.gravityModifier = 0.3f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.15f;
            ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ApplyDustQuality(ps, Level);
            return ps;
        }

        // ───────── 적 소리 ─────────

        void OnAlertChanged(AlertChange change)
        {
            if (!change.AlarmStarted || change.Enemy == null || change.Enemy.IsAnimal)
                return;
            float now = Time.time;
            if (lastWhistle.TryGetValue(change.Enemy, out var t) && now - t < data.whistleCooldown)
                return;
            lastWhistle[change.Enemy] = now;
            Play(data.whistleClips, change.EnemyPosition + Vector3.up * 1.6f, data.whistleVolume);
        }

        void OnBarked(EnemyController dog, Vector3 where, float radius)
        {
            Play(data.barkClips, where + Vector3.up * 0.6f, data.barkVolume);
        }

        // ───────── 소리 재생 (풀) ─────────

        AudioSource NewAudioSource(int i)
        {
            var go = new GameObject($"Sfx_{i}");
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = data.spatialBlend;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = data.minDistance;
            a.maxDistance = data.maxDistance;
            a.dopplerLevel = 0f;
            a.outputAudioMixerGroup = data.outputGroup;
            return a;
        }

        void Play(AudioClip[] clips, Vector3 where, float volume)
        {
            if (clips == null || clips.Length == 0 || audioPool.Count == 0)
                return;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip == null)
                return;
            // 비어 있는 것을 먼저 찾고, 없으면 돌아가며 덮어씀
            AudioSource src = null;
            for (int i = 0; i < audioPool.Count; i++)
            {
                var a = audioPool[(nextAudio + i) % audioPool.Count];
                if (!a.isPlaying)
                {
                    src = a;
                    break;
                }
            }
            src ??= audioPool[nextAudio];
            nextAudio = (audioPool.IndexOf(src) + 1) % audioPool.Count;
            src.transform.position = where;
            src.pitch = Random.Range(0.95f, 1.05f);
            src.clip = clip;
            src.volume = volume;
            src.Play();
        }
    

        // ───────── 손등불 (철교 등불 보초) ─────────

        float scanTimer;
        readonly HashSet<EnemyController> lanterned = new();

        void Update()
        {
            scanTimer -= Time.unscaledDeltaTime;
            if (scanTimer > 0f)
                return;
            scanTimer = 2f;   // 나중에 생기는 보초도 잡도록 2초마다 한 번 살핀다
            if (data.lanternPrefab == null || string.IsNullOrEmpty(data.lanternEnemyData))
                return;
            lanterned.RemoveWhere(e => e == null);
            foreach (var enemy in FindObjectsByType<EnemyController>())
            {
                if (enemy.Data == null || enemy.Data.name != data.lanternEnemyData || lanterned.Contains(enemy))
                    continue;
                HandLanternFx.Attach(enemy, data);
                lanterned.Add(enemy);
            }
        }
    }
}
