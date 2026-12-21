using System.Collections.Generic;
using HistoryGame.Units;
using UnityEngine;
using UnityEngine.Rendering;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 건물 가림 처리 2단계 A: 영웅 위치와 구멍 수치를 셰이더 전역 값으로 넣는다 (기획 4-2절의 OcclusionTargets).
    /// 씬에 오브젝트를 두지 않는다 — 렌더링이 시작될 때마다(카메라가 둘이어도 한 프레임에 한 번) 저절로 채운다.
    /// 대상: 영웅(Hero)만. 붙잡힌 영웅은 빼고, 기절한 영웅은 넣는다. 최대 4명.
    /// 셰이더: HistoryGame/EnvironmentLit. 수치: OcclusionSettings.
    /// </summary>
    public static class OcclusionGlobals
    {
        const int MaxHeroes = 4;

        static readonly int HeroPosId = Shader.PropertyToID("_OccluderHeroPos");
        static readonly int HeroCountId = Shader.PropertyToID("_OccluderHeroCount");
        static readonly int RadiusId = Shader.PropertyToID("_OccHoleRadius");
        static readonly int SoftId = Shader.PropertyToID("_OccEdgeSoftness");
        static readonly int KeepId = Shader.PropertyToID("_OccMinKeep");
        static readonly int MarginId = Shader.PropertyToID("_OccDepthMargin");
        static readonly int FadeId = Shader.PropertyToID("_OccDepthFade");
        static readonly int DitherId = Shader.PropertyToID("_OccDitherScale");

        static readonly Vector4[] positions = new Vector4[MaxHeroes];
        static int lastFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            RenderPipelineManager.beginContextRendering -= Push;
            RenderPipelineManager.beginContextRendering += Push;
            Application.quitting -= Clear;
            Application.quitting += Clear;
        }

        static void Push(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (lastFrame == Time.frameCount)
                return;
            lastFrame = Time.frameCount;

            var s = OcclusionSettings.Current;
            int n = 0;
            foreach (var unit in Unit.All)
            {
                if (n >= MaxHeroes)
                    break;
                if (unit == null || unit.IsCaptured || unit.GetComponent<Hero>() == null)
                    continue;
                Vector3 p = unit.transform.position;
                // 유닛 루트는 캡슐 가운데(발 + 1m)라서 발 높이로 내린 뒤 가슴 높이를 더한다
                positions[n++] = new Vector4(p.x, p.y - 1f + s.heroPointHeight, p.z, 1f);
            }
            for (int i = n; i < MaxHeroes; i++)
                positions[i] = Vector4.zero;

            Shader.SetGlobalVectorArray(HeroPosId, positions);
            Shader.SetGlobalFloat(HeroCountId, n);
            Shader.SetGlobalFloat(RadiusId, s.holeRadius);
            Shader.SetGlobalFloat(SoftId, s.edgeSoftness);
            Shader.SetGlobalFloat(KeepId, s.minKeep);
            Shader.SetGlobalFloat(MarginId, s.depthMargin);
            Shader.SetGlobalFloat(FadeId, s.depthFade);
            Shader.SetGlobalFloat(DitherId, s.ditherScale);
        }

        // Play를 끝낸 뒤 에디터 화면에 구멍이 남지 않게
        static void Clear()
        {
            Shader.SetGlobalFloat(HeroCountId, 0f);
            RenderPipelineManager.beginContextRendering -= Push;
        }
    }
}
