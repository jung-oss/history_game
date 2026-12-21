using HistoryGame.Abilities;
using UnityEngine;

namespace HistoryGame.Presentation
{
    /// <summary>
    /// 연막 효과 VFX_Smoke_Cloud (③, 임시 모양). 판정 반경 그대로의 옅은 회색 원기둥 + 그 안을 채우는 연기 입자.
    /// 크기·시간은 ②의 SmokeCloud(Radius·Duration)를 그대로 따른다 — 보이는 것 = 판정.
    /// 연막 오브젝트가 사라지면(또는 Cleared) 입자만 마저 흩어지고 스스로 사라진다.
    /// </summary>
    public class SmokeFx : MonoBehaviour
    {
        SmokeCloud cloud;
        UnitFxData data;
        Material cylinderMaterial;
        ParticleSystem particles;
        float age;
        float duration;
        bool ending;

        float radius;
        float appliedSize = 1f;   // 지금 입자에 걸린 크기 배율 (품질을 바꿀 때 이미 떠 있는 입자를 비율로 줄인다)

        public static SmokeFx Create(SmokeCloud cloud, UnitFxData data, FxQualityLevel level)
        {
            var go = new GameObject("VFX_Smoke_Cloud");
            go.transform.position = cloud.Center;
            var fx = go.AddComponent<SmokeFx>();
            fx.Init(cloud, data, level);
            return fx;
        }

        void Init(SmokeCloud c, UnitFxData d, FxQualityLevel level)
        {
            cloud = c;
            data = d;
            duration = c.Duration;
            float r = c.Radius;
            radius = r;
            float h = r * d.smokeCylinderHeightScale;

            if (d.hideSmokeSphere && c.TryGetComponent<Renderer>(out var sphere))
                sphere.enabled = false;   // 충돌체(시야 막기)는 그대로 둔다

            // 판정 반경 원기둥 (유니티 원기둥은 높이 2, 지름 1)
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "Range";
            Destroy(cyl.GetComponent<Collider>());
            cyl.transform.SetParent(transform, false);
            cyl.transform.localPosition = Vector3.up * (h * 0.5f);
            cyl.transform.localScale = new Vector3(r * 2f, h * 0.5f, r * 2f);
            var cr = cyl.GetComponent<Renderer>();
            cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cr.receiveShadows = false;
            cylinderMaterial = FxShapes.NewTintMaterial(d.smokeCylinderColor);
            cr.sharedMaterial = cylinderMaterial;

            // 연기 입자: 반경 안 원판에서 생겨 천천히 오르며 커졌다 옅어짐
            particles = FxShapes.NewParticleSystem("Puffs", transform);
            particles.transform.localPosition = Vector3.up * 0.2f;
            particles.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // 원판을 땅에 눕힘
            var main = particles.main;
            main.duration = Mathf.Max(0.1f, duration - d.smokeFadeSeconds);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            int count = SetQualityValues(level);
            particles.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(count / 2)) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = r * 0.8f;
            var vel = particles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            // 세 축은 같은 방식(두 값 사이)이어야 한다
            vel.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            var col = particles.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            particles.Play();
        }

        /// <summary>품질에 따라 입자 수·크기·수명·진하기를 정한다. 정한 입자 수를 돌려준다</summary>
        int SetQualityValues(FxQualityLevel level)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(data.smokeParticles * level.count), 10, 200);
            float life = Mathf.Clamp(duration * 0.5f, 1.5f, 4f) * level.lifetime;
            float size = radius * data.smokeParticleSizeScale * level.size;
            var main = particles.main;
            main.maxParticles = count;
            main.startLifetime = life;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size);
            var c = data.smokeParticleColor;
            c.a *= level.alpha;
            main.startColor = c;
            var emission = particles.emission;
            emission.rateOverTime = count / life;
            appliedSize = level.size;
            return count;
        }

        static ParticleSystem.Particle[] buffer;

        /// <summary>⑤ 설정에서 품질을 바꿨을 때: 새로 생기는 입자뿐 아니라 지금 떠 있는 입자도 바로 줄인다</summary>
        public void ApplyQuality(FxQualityLevel level)
        {
            if (particles == null)
                return;
            float oldSize = appliedSize;
            int count = SetQualityValues(level);
            float sizeRatio = level.size / Mathf.Max(0.01f, oldSize);
            float alphaScale = level.alpha;

            int alive = particles.particleCount;
            if (buffer == null || buffer.Length < alive)
                buffer = new ParticleSystem.Particle[Mathf.Max(alive, 200)];
            int n = particles.GetParticles(buffer, alive);
            var baseColor = data.smokeParticleColor;
            for (int i = 0; i < n; i++)
            {
                if (i >= count)
                {
                    buffer[i].remainingLifetime = 0f;   // 새 개수를 넘는 것은 지운다
                    continue;
                }
                buffer[i].startSize *= sizeRatio;
                var c = baseColor;
                c.a *= alphaScale;
                buffer[i].startColor = c;
                if (level.lifetime < 1f)
                    buffer[i].remainingLifetime = Mathf.Min(buffer[i].remainingLifetime,
                        buffer[i].startLifetime * level.lifetime);
            }
            particles.SetParticles(buffer, n);
        }

        /// <summary>②의 Cleared 신호를 받았을 때</summary>
        public void End()
        {
            if (ending)
                return;
            ending = true;
            if (particles != null)
                particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void Update()
        {
            age += Time.deltaTime;
            float left = duration - age;
            if (cylinderMaterial != null)
            {
                var c = data.smokeCylinderColor;
                c.a *= Mathf.Clamp01(left / data.smokeFadeSeconds);
                cylinderMaterial.color = c;
            }
            if (cloud == null || left <= 0f)
                End();
            if (ending && (particles == null || !particles.IsAlive(true)))
                Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (cylinderMaterial != null)
                Destroy(cylinderMaterial);
        }
    }
}
