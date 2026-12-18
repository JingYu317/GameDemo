Shader "NightShift/StrikeRibbon"
{
    Properties
    {
        [NoScaleOffset] _FxAtlas("Effect masks", 2D) = "white" {}
        _Fade("Fade", Range(0,1)) = 1
        _Phase("Sweep", Range(0,1)) = 1
        _Power("Contact", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-3" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FoundryFxAtlas.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Fade, _Phase, _Power;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Interpolated { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Interpolated Vert(Attributes input)
            {
                Interpolated output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Interpolated input) : SV_Target
            {
                half t = input.uv.x;
                half sweep = smoothstep(0, .17, _Phase - t + .038);
                half3 cut = FoundryInk(10, input.uv);
                half3 grit = FoundryInk(11, float2(frac(t * 2), input.uv.y));
                half tip = smoothstep(.01, .15, t) * (1 - smoothstep(.88, 1, t));
                half intensity = cut.r * (.65 + .35 * grit.r) * tip * sweep * _Fade;
                half3 light = lerp(half3(.60, .24, .063), half3(2.02, 1.39, .77), cut.g * cut.r);
                light *= _Power;
                return half4(light * intensity, .53 * intensity);
            }
            ENDHLSL
        }
    }
}
