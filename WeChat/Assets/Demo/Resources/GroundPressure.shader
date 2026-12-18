Shader "NightShift/GroundPressure"
{
    Properties { [NoScaleOffset] _FxAtlas("Effect masks", 2D) = "white" {} _EffectForm("Form", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent-4" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FoundryFxAtlas.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _EffectForm;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Interpolated { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Interpolated Vert(Attributes input)
            {
                Interpolated output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Interpolated input) : SV_Target
            {
                half t = input.uv.y;
                float spin = input.uv.x * 6.283185;
                float grainU = frac(input.uv.x * 12 + .13 * sin(spin * 7));
                half3 grain = FoundryInk(11, float2(grainU, t));
                half edge = (1 - smoothstep(.89, 1, t));
                half ends = smoothstep(.02, .24, t) * edge;
                if (_EffectForm > 2.5)
                {
                    half hatch = smoothstep(.40, .66, sin(spin * 20 + t * 13));
                    half warning = (.12 + .31 * grain.r + hatch * .15) * ends;
                    return half4(input.color.rgb * (.58 + .49 * grain.g), input.color.a * warning);
                }

                float rolling = input.uv.x * 8 + .21 * sin(spin * 3) + .12 * sin(spin * 7);
                half3 billow = FoundryInk(8, float2(frac(rolling), t));
                half crest = max(0, billow.r - .13) * smoothstep(.27, .61, t) * edge;
                half wake = ends * (.12 + .37 * grain.r) * (1 - smoothstep(.66, 1, t));
                half hot = billow.g * crest;
                half3 particulate = lerp(half3(.24, .21, .17), input.color.rgb * .44, step(.5, _EffectForm));
                half3 flame = lerp(input.color.rgb * .67, input.color.rgb * 1.88 + .10, hot);
                return half4(lerp(particulate, flame, saturate(crest * 1.6)), input.color.a * saturate(crest + wake));
            }
            ENDHLSL
        }
    }
}
