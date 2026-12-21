// 건물 가림 처리 2단계 A — 영웅 둘레 투명 구멍 (기획: docs/기획/건물_투명화_기획.md 4절)
// 불투명 + 디더(Bayer 4×4) 버리기. 영웅보다 카메라에 가까운 건물 면만, 영웅 둘레 원 안에서 듬성듬성 그린다.
// 영웅 위치·수치는 전역 값(OcclusionGlobals.cs가 매 프레임 넣음):
//   _OccluderHeroPos[4] (월드, 가슴 높이), _OccluderHeroCount, _OccHoleRadius, _OccEdgeSoftness,
//   _OccMinKeep, _OccDepthMargin, _OccDepthFade, _OccDitherScale
// 그림자 패스는 버리지 않는다 → 건물 그림자(그늘 은신 구역과 맞음)는 그대로.
// 화면 분할: 구멍은 픽셀마다 그 카메라의 뷰 행렬로 계산하므로 카메라가 둘이어도 따로 설정할 것이 없다.
Shader "HistoryGame/EnvironmentLit"
{
    Properties
    {
        _BaseColor ("색", Color) = (0.6, 0.6, 0.6, 1)
        _Smoothness ("매끄러움", Range(0, 1)) = 0.1
        [HDR] _EmissionColor ("빛 (창문 등)", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Smoothness;
            half4 _EmissionColor;
        CBUFFER_END

        // 전역 (머티리얼 값 아님)
        float4 _OccluderHeroPos[4];
        float _OccluderHeroCount;
        float _OccHoleRadius;
        float _OccEdgeSoftness;
        float _OccMinKeep;
        float _OccDepthMargin;
        float _OccDepthFade;
        float _OccDitherScale;

        static const float kBayer4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        float BayerThreshold(float2 pixel)
        {
            float s = max(_OccDitherScale, 1.0);
            uint2 p = (uint2)floor(pixel / s) % 4u;
            return (kBayer4[p.y * 4u + p.x] + 0.5) / 16.0;
        }

        // 이 픽셀을 버릴 비율 (0 = 그대로, 1 - minKeep = 최대)
        float OcclusionCut(float3 positionWS)
        {
            int count = (int)_OccluderHeroCount;
            if (count <= 0)
                return 0;
            float3 posVS = TransformWorldToView(positionWS);
            float pixDepth = max(-posVS.z, 1e-3);
            float cut = 0;
            [unroll]
            for (int i = 0; i < 4; i++)
            {
                if (i >= count)
                    break;
                float3 heroVS = TransformWorldToView(_OccluderHeroPos[i].xyz);
                float heroDepth = -heroVS.z;
                // 영웅보다 depthMargin 넘게 카메라 쪽에 있을 때부터 서서히
                float tDepth = saturate((heroDepth - pixDepth - _OccDepthMargin) / max(_OccDepthFade, 1e-3));
                if (tDepth <= 0)
                    continue;
                // 이 픽셀을 영웅 깊이의 평면으로 옮겨 영웅과의 거리를 m로 잰다
                float2 onPlane = posVS.xy * (heroDepth / pixDepth);
                float dist = distance(onPlane, heroVS.xy);
                float tRadius = 1 - smoothstep(_OccHoleRadius - _OccEdgeSoftness, _OccHoleRadius, dist);
                cut = max(cut, tDepth * tRadius);
            }
            return cut * (1 - _OccMinKeep);
        }

        void OcclusionClip(float3 positionWS, float4 positionCS)
        {
            float cut = OcclusionCut(positionWS);
            if (cut <= 0)
                return;
            clip(BayerThreshold(positionCS.xy) - cut);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(input.normalOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                OcclusionClip(i.positionWS, i.positionCS);

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = normalize(i.normalWS);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = i.fogFactor;
                d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = _BaseColor.rgb;
                s.alpha = 1;
                s.smoothness = _Smoothness;
                s.occlusion = 1;
                s.emission = _EmissionColor.rgb;

                half4 c = UniversalFragmentBlinnPhong(d, s);
                c.rgb = MixFog(c.rgb, d.fogCoord);
                c.a = 1;
                return c;
            }
            ENDHLSL
        }

        // 그림자: 구멍을 뚫지 않는다 (보이는 그늘 = 그늘 은신 판정)
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - posWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, lightDir));
            #if UNITY_REVERSED_Z
                o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return o;
            }

            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        // 깊이: 화면 그리기와 같은 자리를 버린다 (깊이 미리 그리기를 써도 구멍이 맞게)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                return o;
            }

            half frag(Varyings i) : SV_Target
            {
                OcclusionClip(i.positionWS, i.positionCS);
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                OcclusionClip(i.positionWS, i.positionCS);
                return half4(NormalizeNormalPerPixel(i.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
