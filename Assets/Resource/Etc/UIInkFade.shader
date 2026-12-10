// 장면 전환 먹 번짐 (UIInGameFadeInOutPanel) : 덮을 때는 가장자리부터, 걷을 때는 가운데부터 어둠이 번짐. 경계는 여러 겹 노이즈 + 화면 해상도 그대로 부드럽게
// 어둠 색 = Image 색, 경계에 _RimColor 테두리 + 밝은 쪽 은은한 빛
Shader "UI/InkFade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Progress ("Progress", Range(0, 1)) = 0
        _Reveal ("Reveal (0 cover, 1 reveal)", Float) = 0
        _RimColor ("Rim Color", Color) = (0.59, 0.35, 1, 1)
        _NoiseCells ("Noise Cells Across", Float) = 13.5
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
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            float _Progress, _Reveal, _NoiseCells;
            fixed4 _RimColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            // 4겹 : 큰 번짐 + 잔 먹 결
            float fbm(float2 p)
            {
                float v = 0;
                float a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += a * noise(p);
                    p = p * 2.03 + 17.1;
                    a *= 0.5;
                }
                return v;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 size = _ScreenParams.xy;
                float2 p = i.uv * size;
                float2 n = p / size.x * _NoiseCells;
                // 번지는 순서 0~1 : 덮기는 가장자리, 걷기는 가운데(위에서 45%)가 먼저
                float edge = min(min(p.x, size.x - p.x), min(p.y, size.y - p.y)) / (size.x * 0.5);
                float center = length(p - size * float2(0.5, 0.55)) / length(size * float2(0.5, 0.55));
                float order = _Reveal < 0.5 ? 0.32 * fbm(n) + 0.7 * edge : 0.32 * fbm(n + 17.3) + 0.7 * center;
                // 어둠 쪽이 양수
                float d = (_Reveal < 0.5 ? 1 : -1) * (_Progress * 1.02 - order);
                float aa = fwidth(d);
                float dark = smoothstep(-aa, aa, d);
                float rim = dark * (1 - smoothstep(0.02 - aa, 0.02 + aa, d));
                float glow = (1 - dark) * saturate(1 + d / 0.06) * 0.35;
                fixed3 rgb = lerp(lerp(i.color.rgb, _RimColor.rgb, rim * 0.55), _RimColor.rgb, 1 - dark);
                return fixed4(rgb, (dark + glow) * i.color.a);
            }
            ENDCG
        }
    }
}
