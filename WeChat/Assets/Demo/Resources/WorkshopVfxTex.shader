Shader "NightShift/WorkshopVfxTex"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("HDR Tint", Color) = (1, 0.3, 0.4, 1)
        _CoreColor ("Core Tint", Color) = (1, 0.9, 0.95, 1)
        _Progress ("Progress", Range(0, 1)) = 0
        _Intensity ("Intensity", Float) = 2.4
        _Spin ("Spin Speed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+25" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _CoreColor;
                float _Progress;
                float _Intensity;
                float _Spin;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv - 0.5;
                float ang = _Progress * _Spin;
                float c = cos(ang), s = sin(ang);
                float2 ruv = float2(p.x * c - p.y * s, p.x * s + p.y * c) + 0.5;

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, ruv);
                float fadeIn = saturate(_Progress * 7.0);
                float fadeOut = pow(saturate(1.0 - _Progress), 1.35);
                float a = tex.a * fadeIn * fadeOut;
                float3 col = lerp(_Color.rgb, _CoreColor.rgb, saturate(tex.r * tex.a * 1.15)) * _Intensity;
                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
}
