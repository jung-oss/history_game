// 동적 화면 분할 합성용 셰이더 (UI RawImage에 쓴다).
// 2P 카메라가 그린 화면(_MainTex)을, 분할선의 2P 쪽 반평면에만 보여 준다.
// _Normal: 화면 가운데를 지나는 분할선의 법선 (화면 비율을 맞춘 좌표, 1P 쪽 → 2P 쪽)
// 분할선은 두 색: 1P 쪽 반은 _LineColor, 2P 쪽 반은 _LineColorB (결정 기록 2026-12-18: 두 사람의 대표 색)
Shader "HistoryGame/SplitScreenMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Normal ("Split Normal", Vector) = (1, 0, 0, 0)
        _Aspect ("Aspect", Float) = 1.7777
        _LineWidth ("Line Width", Float) = 0.004
        _LineColor ("Line Color (1P side)", Color) = (0.25, 0.5, 1, 0.9)
        _LineColorB ("Line Color (2P side)", Color) = (0.55, 0.88, 1, 0.9)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Normal;
            float _Aspect;
            float _LineWidth;
            float4 _LineColor;
            float4 _LineColorB;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv - 0.5;
                p.x *= _Aspect;
                float d = dot(p, normalize(_Normal.xy));

                // 1P 쪽(분할선 너머)은 그리지 않는다 → 아래의 1P 화면이 보인다
                if (d < -_LineWidth)
                    discard;

                fixed4 col = tex2D(_MainTex, i.uv);
                col.a = 1;

                // 분할선: 1P 쪽 반은 1P 색, 2P 쪽 반은 2P 색
                if (abs(d) <= _LineWidth)
                {
                    float4 lineCol = d < 0 ? _LineColor : _LineColorB;
                    col.rgb = lerp(col.rgb, lineCol.rgb, lineCol.a);
                }

                return col;
            }
            ENDCG
        }
    }
}
