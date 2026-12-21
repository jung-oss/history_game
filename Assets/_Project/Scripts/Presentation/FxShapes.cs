using UnityEngine;

namespace HistoryGame.Presentation
{
    /// <summary>
    /// 효과용 공용 재료 (③). 파일 없이 코드로 만든다: 가장자리가 흐린 동그라미 그림, 반투명 재질, 파티클 시스템 틀.
    /// 셰이더는 ②의 연막 구와 같은 "Sprites/Default"(빌드에 늘 들어감, 정점 색 지원).
    /// </summary>
    public static class FxShapes
    {
        static Texture2D softDot;
        static Material particleMaterial;

        /// <summary>가운데가 진하고 가장자리로 갈수록 투명한 동그라미 (64×64)</summary>
        public static Texture2D SoftDot
        {
            get
            {
                if (softDot != null)
                    return softDot;
                const int size = 64;
                softDot = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "FX_SoftDot",
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave,
                };
                var px = new Color32[size * size];
                float c = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * (3f - 2f * a);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                }
                softDot.SetPixels32(px);
                softDot.Apply();
                return softDot;
            }
        }

        /// <summary>반투명 단색 재질 (원기둥 등)</summary>
        public static Material NewTintMaterial(Color color)
        {
            var shader = Shader.Find("Sprites/Default");
            var m = new Material(shader) { color = color, hideFlags = HideFlags.DontSave };
            return m;
        }

        /// <summary>파티클 공용 재질 (흐린 동그라미, 색은 입자 정점 색으로)</summary>
        public static Material ParticleMaterial
        {
            get
            {
                if (particleMaterial != null)
                    return particleMaterial;
                particleMaterial = NewTintMaterial(Color.white);
                particleMaterial.name = "FX_Particle_Soft";
                particleMaterial.mainTexture = SoftDot;
                return particleMaterial;
            }
        }

        /// <summary>기본값을 잡아 둔 파티클 시스템 (멈춘 상태, 세계 좌표, 그림자 없음)</summary>
        public static ParticleSystem NewParticleSystem(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }
    }
}
