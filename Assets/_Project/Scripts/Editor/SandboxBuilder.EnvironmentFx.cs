using HistoryGame.Missions;
using UnityEngine;
using UnityEngine.Rendering;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 환경 효과 (④, MVP 맵 아트 문서 10절, 12-18). "아트 입히기"가 만든다. 모두 판정 없음 → 품질 설정을 따름(EnvironmentFx).
    /// 색 예약표: 흰·회색만, 불빛 주황은 맵에 고정된 등불·굴뚝 불티만. 입자는 효과 하나 200개 이하. 이름 VFX_{대상}_{동작}.
    ///   VFX_Snow_Fall       눈발 — 카메라가 보는 땅 위를 따라감 (안동만)
    ///   VFX_RiverFog_Drift  언 강 위 낮은 안개 — 옅게(판정 없음), 낮음 품질이면 끔 (안동만)
    ///   VFX_Ice_Glint       얼음 반짝임 — 얼음 구역(IceZone_Yalu) 안에만 = 미끄러운 곳 (안동만)
    ///   VFX_Lamp_Glow       등불 빛 무리 — Lamp_ 마다, 낮음 품질이면 끔 (모든 맵)
    ///   VFX_Chimney_Smoke   굴뚝 연기 — Blender 표지 VFX_Chimney_Smoke_* 자리 (모든 맵)
    /// 철교 등불 빛줄기(VFX_BridgeLantern_Beam)는 판정이 있어 ②의 등불 보초 적이 생긴 뒤 그 적의 자식으로 만든다.
    /// 파티클 재질은 URP 기본 파티클 재질(렌더 파이프라인 에셋의 defaultParticleMaterial)을 쓴다.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string EnvFxRootName = "EnvironmentFx";

        /// <summary>안동 1920 전용 (DressMission의 extras)</summary>
        static void BuildAndongEnvironmentFx()
        {
            var root = EnvFxRoot();

            // 눈발: 40×40m 상자에서 천천히 내림
            var snow = NewFx(root, "VFX_Snow_Fall", new Vector3(0f, 14f, 0f), maxParticles: 160, rate: 40f, offOnLow: false, follow: true);
            {
                var main = snow.main;
                main.startLifetime = 8f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
                main.startColor = new Color(1f, 1f, 1f, 0.8f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var shape = snow.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(40f, 0.5f, 40f);
                var vel = snow.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                vel.y = new ParticleSystem.MinMaxCurve(-1.9f, -1.5f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                Fade(snow, 0.1f, 0.85f);
            }

            // 언 강 안개: 바닥에서 1.2m 아래로만, 불투명도 0.25 이하 (판정 없음 → 옅게)
            var fog = NewFx(root, "VFX_RiverFog_Drift", new Vector3(0f, 0.5f, (RiverZMin + RiverZMax) * 0.5f),
                maxParticles: 60, rate: 3f, offOnLow: true, follow: false);
            {
                var main = fog.main;
                main.startLifetime = 16f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(6f, 9f);
                main.startColor = new Color(0.86f, 0.88f, 0.91f, 0.12f);
                main.prewarm = true;
                var shape = fog.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(100f, 0.4f, RiverZMax - RiverZMin - 2f);
                var vel = fog.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
                vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                Fade(fog, 0.3f, 0.7f);
            }

            // 얼음 반짝임: 얼음 구역 안에만, 한 점이 1초 넘게 천천히
            var glint = NewFx(root, "VFX_Ice_Glint", new Vector3((IceXMin + IceXMax) * 0.5f, 0.05f, (RiverZMin + RiverZMax) * 0.5f),
                maxParticles: 30, rate: 5f, offOnLow: false, follow: false);
            {
                var main = glint.main;
                main.startLifetime = 1.6f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
                main.startColor = new Color(1f, 1f, 1f, 0.9f);
                var shape = glint.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(IceXMax - IceXMin - 0.4f, 0.02f, RiverZMax - RiverZMin - 0.4f);
                Fade(glint, 0.45f, 0.55f);
            }
        }

        /// <summary>등불 빛 무리 (Lamp_ 마다, 모든 맵)</summary>
        static void AddLampGlow(Transform lamp, Vector3 center)
        {
            var ps = NewFx(EnvFxRoot(), $"VFX_Lamp_Glow_{lamp.name}", center, maxParticles: 1, rate: 0f, offOnLow: true, follow: false);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1000f;
            main.startSpeed = 0f;
            main.startSize = 1.3f;
            main.startColor = new Color(1f, 0.72f, 0.42f, 0.22f);   // 불빛 주황 — 고정 등불만
            main.prewarm = false;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var shape = ps.shape;
            shape.enabled = false;
        }

        /// <summary>굴뚝 연기 (Blender 표지 VFX_Chimney_Smoke_* 자리, 모든 맵)</summary>
        static void AddChimneySmoke(string name, Vector3 top)
        {
            var ps = NewFx(EnvFxRoot(), name, top, maxParticles: 40, rate: 5f, offOnLow: false, follow: false);
            var main = ps.main;
            main.startLifetime = 4.5f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            main.startSize = 0.45f;
            main.startColor = new Color(0.55f, 0.55f, 0.57f, 0.35f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);          // 위로
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 3.5f));
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);  // 바람에 살짝 밀림
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            Fade(ps, 0.15f, 0.6f);
        }

        static Transform EnvFxRoot()
        {
            var go = GameObject.Find(EnvFxRootName);
            if (go == null)
                go = new GameObject(EnvFxRootName);
            return go.transform;
        }

        static void ClearEnvFx()
        {
            var go = GameObject.Find(EnvFxRootName);
            if (go != null)
                Object.DestroyImmediate(go);
        }

        static ParticleSystem NewFx(Transform root, string name, Vector3 position, int maxParticles, float rate, bool offOnLow, bool follow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.maxParticles = maxParticles;
            main.playOnAwake = true;
            main.loop = true;
            var emission = ps.emission;
            emission.rateOverTime = rate;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var mat = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.defaultParticleMaterial : null;
            if (mat != null)
                renderer.sharedMaterial = mat;

            var fx = go.AddComponent<EnvironmentFx>();
            Edit(fx, so =>
            {
                so.FindProperty("baseMaxParticles").intValue = maxParticles;
                so.FindProperty("baseRate").floatValue = rate;
                so.FindProperty("offOnLow").boolValue = offOnLow;
                so.FindProperty("followCamera").boolValue = follow;
                so.FindProperty("followHeight").floatValue = position.y;
            });
            return ps;
        }

        /// <summary>나타났다 사라지는 투명도 (0 → 1 → 0)</summary>
        static void Fade(ParticleSystem ps, float inEnd, float outStart)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inEnd), new GradientAlphaKey(1f, outStart), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }
    }
}
