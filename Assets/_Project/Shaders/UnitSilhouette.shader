// 인물 실루엣·테두리 (건물 가림 처리 1단계 B, 기획: docs/기획/건물_투명화_기획.md 5절)
// URP 렌더러 기능 "Render Objects"의 덮어쓰기 재질로 쓴다.
//  - M_HeroSilhouette : _ZTest = Greater  → 건물에 가려진 부분만 아군 색으로 칠한다
//  - M_EnemyRim       : _ZTest = LessEqual → 보이는 적 몸 가장자리에 경계 단계 색 테두리
// 색·채움·굵기는 인물마다 다르므로 UnitOutline이 MaterialPropertyBlock으로 넣는다(값은 OutlineColors 데이터).
Shader "HistoryGame/UnitSilhouette"
{
    Properties
    {
        _OutlineColor ("색", Color) = (0.3, 0.55, 1, 1)
        _OutlineFill ("안쪽 채움 불투명도", Range(0, 1)) = 0.35
        _OutlineRim ("테두리 굵기 (작을수록 굵음)", Range(0.5, 8)) = 2.5
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("깊이 비교", Float) = 5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Silhouette"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                half _OutlineFill;
                half _OutlineRim;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(pos.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewDirWS);
                // 가장자리(시선과 비스듬한 면)일수록 진하게 → 테두리처럼 보인다
                half rim = pow(1.0h - saturate(dot(n, v)), _OutlineRim);
                half alpha = saturate(_OutlineFill + rim) * _OutlineColor.a;
                return half4(_OutlineColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
