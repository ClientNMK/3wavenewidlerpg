// 대장간 보석 속불 일렁임 (UICraftGemEffect 와 같은 2.4초 반복) : 마름모 안쪽(테이블)만 사인으로 살짝 밀어 문양 불이 흔들림. RawImage 에 씀 (uv 0~1)
Shader "UI/CraftGemShimmer"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Amp ("Amplitude (uv)", Float) = 0.004
        _Table ("Table (rhombus distance)", Float) = 0.34
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float _Amp, _Table;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // 가운데 0, 마름모 테두리 0.5
                float d = abs(i.uv.x - 0.5) + abs(i.uv.y - 0.5);
                float k = saturate((_Table - d) / 0.06);
                float t = _Time.y / 2.4;
                float2 shift = float2(sin(6.2832 * (t * 2 + i.uv.y * 3)), sin(6.2832 * (t + i.uv.x * 2)));
                return tex2D(_MainTex, i.uv + k * _Amp * shift) * i.color;
            }
            ENDCG
        }
    }
}
