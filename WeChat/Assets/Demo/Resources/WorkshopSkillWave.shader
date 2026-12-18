Shader "NightShift/WorkshopSkillWave"
{
    Properties
    {
        _Color("Primary Color", Color) = (1, 0.45, 0.1, 1)
        _CoreColor("Core Color", Color) = (1, 0.92, 0.72, 1)
        _Progress("Progress", Range(0, 1)) = 0.0
        _Intensity("HDR Intensity", Float) = 2.8
        _Mode("Effect Mode", Float) = 0.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+40" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _CoreColor;
                half _Progress;
                half _Intensity;
                half _Mode;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.55;
                for (int i = 0; i < 3; i++)
                {
                    v += Noise2D(p) * amp;
                    p = p * 2.13 + float2(13.7, 9.2);
                    amp *= 0.5;
                }
                return v;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 centered = uv * 2.0 - 1.0;
                float r = length(centered);
                float ang = atan2(centered.y, centered.x);
                float t = _Progress;

                // MODE 0: Silky HDR Expanding Shockwave Ring with turbulent trailing plasma
                if (_Mode < 0.5)
                {
                    float waveRadius = lerp(0.08, 0.94, 1.0 - pow(1.0 - t, 2.2));
                    float dist = waveRadius - r;
                    float turb = Fbm(float2(ang * 3.5 + _Time.y * 2.4, r * 7.0 - t * 4.0));
                    float distortedDist = dist + (turb - 0.5) * 0.09;

                    // Razor-bright leading crest + soft wispy plasma wake behind it
                    float crest = exp(-pow(distortedDist * 18.0, 2.0));
                    float trail = smoothstep(0.32, 0.0, distortedDist) * smoothstep(-0.04, 0.02, distortedDist) * (0.35 + 0.65 * turb);
                    float edgeFade = 1.0 - smoothstep(0.86, 1.0, r);
                    float lifeFade = (1.0 - smoothstep(0.55, 1.0, t)) * smoothstep(0.0, 0.06, t);

                    float energy = (crest * 1.35 + trail * 0.65) * edgeFade * lifeFade;
                    half3 col = lerp(_Color.rgb, _CoreColor.rgb, saturate(crest * 1.15));
                    return half4(col * energy * _Intensity, 1.0);
                }

                // MODE 1: Vertical Orbital / Plasma Energy Beam Pillar (scrolls upward fast)
                if (_Mode < 1.5)
                {
                    float edgeX = abs(uv.x * 2.0 - 1.0);
                    float core = pow(saturate(1.0 - edgeX), 3.6);
                    float sheath = pow(saturate(1.0 - edgeX), 1.5);
                    float streaks = Fbm(float2(uv.x * 8.0, uv.y * 4.5 - _Time.y * 9.5));
                    float vFade = smoothstep(0.0, 0.14, uv.y) * (1.0 - smoothstep(0.62, 1.0, uv.y));
                    float lifeFade = 1.0 - smoothstep(0.35, 1.0, t);

                    float energy = (core * 1.45 + sheath * streaks * 0.85) * vFade * lifeFade;
                    half3 col = lerp(_Color.rgb, _CoreColor.rgb, saturate(core * 1.2));
                    return half4(col * energy * _Intensity, 1.0);
                }

                // MODE 2: Holographic Tactical Airdrop Lock-On Reticle (rotating arcs + scan sweep)
                if (_Mode < 2.5)
                {
                    float spin = ang + _Time.y * 2.8;
                    float outerArc = exp(-pow((r - 0.84) * 34.0, 2.0)) * step(0.18, frac(spin * 0.6366 + 0.5));
                    float innerRing = exp(-pow((r - lerp(0.76, 0.28, t)) * 38.0, 2.0));
                    float ticks = exp(-pow((r - 0.64) * 26.0, 2.0)) * smoothstep(0.65, 0.9, sin(ang * 16.0 - _Time.y * 4.0));
                    float cross = (exp(-abs(centered.x) * 42.0) + exp(-abs(centered.y) * 42.0)) * smoothstep(0.12, 0.22, r) * (1.0 - smoothstep(0.45, 0.56, r));
                    float scan = exp(-pow((r - frac(_Time.y * 1.9)) * 18.0, 2.0)) * 0.45 * (1.0 - smoothstep(0.75, 0.95, r));
                    float fill = (1.0 - smoothstep(0.0, 0.85, r)) * 0.14;

                    float mask = (outerArc * 1.2 + innerRing * 1.45 + ticks * 0.85 + cross * 0.9 + scan + fill) * (1.0 - smoothstep(0.92, 1.0, r));
                    half3 col = lerp(_Color.rgb, _CoreColor.rgb, saturate(innerRing + cross));
                    return half4(col * mask * _Intensity, 1.0);
                }

                // MODE 3: Procedural Glowing Molten Magma Fissure Crater (pure crisp fissures, cools down smoothly!)
                float n1 = Fbm(centered * 3.8 + float2(5.2, 8.7));
                float n2 = Noise2D(centered * 11.0 + float2(1.9, 3.4));
                float warpedAng = ang + (n1 - 0.5) * 0.65;
                float spokes = abs(sin(warpedAng * 4.5));
                float cracks = pow(saturate(1.0 - spokes * 4.8), 2.4) * (1.0 - smoothstep(0.25, 0.92, r + (n2 - 0.5) * 0.18));
                float coreMagma = (1.0 - smoothstep(0.04, 0.36, r + (n1 - 0.5) * 0.16)) * (0.55 + 0.45 * n2);
                float heat = 1.0 - t;
                float energy = saturate(cracks * 1.25 + coreMagma * 1.1) * heat * heat;
                half3 col = lerp(_Color.rgb, _CoreColor.rgb, saturate(coreMagma * 0.85 + cracks * 0.45) * heat);
                return half4(col * energy * _Intensity, 1.0);
            }
            ENDHLSL
        }
    }
}
