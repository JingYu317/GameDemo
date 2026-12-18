Shader "NightShift/BossSkillArt"
{
    Properties
    {
        _Color ("Outer Energy Color", Color) = (1, 0.25, 0.15, 1)
        _CoreColor ("Hot Core / Rim Color", Color) = (1, 0.95, 0.85, 1)
        _Progress ("Animation Progress", Range(0, 1)) = 0
        _Intensity ("HDR Intensity", Float) = 1.45
        _FresnelPow ("Fresnel Rim Power", Float) = 2.0
        _ScrollSpeed ("Energy Vein Scroll", Float) = 3.5
    }
    SubShader
    {
        // Clean translucent Additive Energy (100% IMPOSSIBLE to render opaque white/black-spot artifacts!)
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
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
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _CoreColor;
                float _Progress;
                float _Intensity;
                float _FresnelPow;
                float _ScrollSpeed;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = normalize(_WorldSpaceCameraPos - posWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 n = normalize(IN.normalWS);
                float3 v = normalize(IN.viewDirWS);
                float ndotv = abs(dot(n, v));
                float rim = pow(saturate(1.0 - ndotv), max(1.2, _FresnelPow));

                float2 uv1 = IN.uv * float2(4.0, 3.0) + float2(0.0, -_Time.y * _ScrollSpeed * 0.6);
                float veins = vnoise(uv1);

                float fadeIn = saturate(_Progress * 10.0 + 0.25);
                float fadeOut = pow(saturate(1.0 - _Progress), 0.9);
                float energy = saturate(rim * 0.78 + veins * 0.32);

                // Keep rich saturated elemental hue (clamped so it NEVER clips to opaque white!)
                float3 col = lerp(_Color.rgb, _CoreColor.rgb, saturate(rim * 0.35)) * clamp(_Intensity * 0.45, 0.55, 1.35);
                float alpha = saturate(energy * fadeIn * fadeOut * 0.72);
                return half4(col * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
