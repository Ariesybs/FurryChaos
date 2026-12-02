Shader "UI/StaticBackgroundBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Radius ("Radius", Float) = 1
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        float _Radius;

        half4 Blur(float2 uv, float2 direction)
        {
            float2 offset = direction * _MainTex_TexelSize.xy * _Radius;

            half3 color = tex2D(_MainTex, uv).rgb * 0.227027;
            color += tex2D(_MainTex, uv + offset * 1.384615).rgb * 0.316216;
            color += tex2D(_MainTex, uv - offset * 1.384615).rgb * 0.316216;
            color += tex2D(_MainTex, uv + offset * 3.230769).rgb * 0.070270;
            color += tex2D(_MainTex, uv - offset * 3.230769).rgb * 0.070270;

            return half4(color, 1);
        }

        half4 FragHorizontal(v2f_img input) : SV_Target
        {
            return Blur(input.uv, float2(1, 0));
        }

        half4 FragVertical(v2f_img input) : SV_Target
        {
            return Blur(input.uv, float2(0, 1));
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment FragHorizontal
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment FragVertical
            ENDCG
        }
    }

    Fallback Off
}
