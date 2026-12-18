Shader "NightShift/Foundry Energy"
{
    Properties { [NoScaleOffset] _FxAtlas("Effect masks", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FoundryFxAtlas.hlsl"

            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; float2 style : TEXCOORD1; float4 color : COLOR; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 style : TEXCOORD1; float4 color : COLOR; };

            Varying Vert(Input v)
            {
                Varying o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv;
                o.style = v.style;
                o.color = v.color;
                return o;
            }

            half4 Frag(Varying v) : SV_Target
            {
                if (v.style.x > 2.5)
                {
                    float2 uv = v.uv;
                    half rough = FoundryInk(8, frac(uv * .87 + v.style.y * float2(.34, -.19))).r;
                    half resample = FoundryInk(8, uv.yx).r;
                    float edge = 1 - smoothstep(.29, .99, length(uv * 2 - 1) + (1 - rough) * .24);
                    half density = edge * (.32h + .44h * rough + .24h * resample);
                    half alpha = v.color.a * density * density;
                    if (v.style.x > 3.5)
                        return half4(v.color.rgb * (.58h + rough * .42h) * alpha, alpha);
                    half3 fire = lerp(v.color.rgb, half3(3.3h, 1.97h, .87h), density * .71h);
                    return half4(fire * alpha, alpha * .47h);
                }
                if (v.style.x > 0.5)
                {
                    float y = v.uv.y, phase = v.style.y;
                    float bend = sin(y * 8.4 - phase * 7) * (0.04 + y * .18);
                    float x = abs(v.uv.x * 2 - 1 + bend);
                    float cells = sin(y * 22.4 - phase * 12 + sin(v.uv.x * 13.1 + phase * 7)) *
                        sin(v.uv.x * 19.2 - y * 13.72 + phase * 8.1);
                    float filaments = sin(v.uv.x * 41 + y * 56 + phase * 13);
                    float envelope = smoothstep(0, .10, y) * (1 - smoothstep(.63, 1, y));
                    half3 turbulence = FoundryInk(8, float2(v.uv.x + bend, frac(y * 1.15 - phase * .92)));
                    float alpha = saturate(1.04 - x * (1.18 + y * .83) - y * .39 + cells * .16) * envelope * (.46 + .54 * turbulence.r);
                    if (v.style.x > 1.5)
                    {
                        alpha = alpha * alpha * v.color.a * (.63 + .32 * cells);
                        return half4(v.color.rgb * alpha, alpha);
                    }
                    float heat = saturate(.82 - y * .92 - x * .52 + cells * .20 + filaments * .045);
                    float3 rich = lerp(v.color.rgb * .64, float3(2.94, 1.84, .83), heat);
                    alpha = alpha * alpha * v.color.a * (.78 + .21 * cells);
                    return half4(rich * alpha * 1.21, alpha * .42);
                }
                half3 eddy = FoundryInk(9, float2(v.uv.x, frac(v.uv.y * 1.75 - _Time.y * 1.6)));
                half body = smoothstep(.01, .22, v.uv.y) * (1 - smoothstep(.78, 1, v.uv.y));
                half alpha = v.color.a * body * eddy.r;
                return half4(v.color.rgb * alpha * (.51 + eddy.g * 1.13), saturate(alpha * .56));
            }
            ENDHLSL
        }
    }
}
