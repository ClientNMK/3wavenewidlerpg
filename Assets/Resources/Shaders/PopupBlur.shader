// 팝업 뒤 화면 흐림 (PopupManager) : 대각선 4점 평균 (Kawase), 작게 줄이며 여러 번 반복
Shader "Hidden/PopupBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Offset ("Offset (texel)", Float) = 1
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Offset;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 o = _MainTex_TexelSize.xy * _Offset;
                return (tex2D(_MainTex, i.uv + float2(o.x, o.y)) + tex2D(_MainTex, i.uv + float2(-o.x, o.y))
                      + tex2D(_MainTex, i.uv + float2(o.x, -o.y)) + tex2D(_MainTex, i.uv - o)) * 0.25;
            }
            ENDCG
        }
    }
}
