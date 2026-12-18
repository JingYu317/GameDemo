Shader "NightShift/FoundryFloor"
{
    Properties
    {
        [NoScaleOffset] _FxAtlas("Effect masks", 2D) = "white" {}
        _Tint("Paint color", Color) = (1,.7,.2,1)
        _Shape("Projection shape", Float) = 0
        _Density("Paint coverage", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-7" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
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
                half4 _Tint;
                half _Shape;
                half _Density;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 floor : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(world);
                o.floor = world.xz;
                o.uv = input.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                if (_Shape >= 12)
                {
                    half3 stencil = FoundryInk(_Shape, i.uv);
                    return half4(lerp(_Tint.rgb * .62, _Tint.rgb * 1.15, stencil.g),
                        stencil.r * _Tint.a);
                }

                half3 grain = FoundryInk(11, frac(i.floor * .47));
                half3 chips = FoundryInk(11, frac(i.floor.yx * 2.13));
                half edge;
                half coverage;
                if (_Shape > 1.5)
                {
                    half side = abs(i.uv.x * 2 - 1);
                    edge = smoothstep(.55, .96, side);
                    coverage = smoothstep(0, .045, i.uv.y) * (1 - smoothstep(.968, 1, i.uv.y));
                    coverage *= 1 - smoothstep(.97, 1, side);
                }
                else
                {
                    edge = smoothstep(.67, .97, i.uv.y);
                    coverage = (1 - smoothstep(.976, 1, i.uv.y));
                    if (_Shape > .5)
                        coverage *= smoothstep(0, .045, i.uv.x) * (1 - smoothstep(.955, 1, i.uv.x));
                }
                half ink = (.15 + .12 * grain.r + edge * (.18 + grain.g * .19)) * (.63 + chips.r * .37);
                half3 paint = _Tint.rgb * (.55 + edge * .37 + grain.b * .24);
                return half4(paint, _Tint.a * _Density * coverage * ink);
            }
            ENDHLSL
        }
    }
}
