Shader "NightShift/Dispatch Haze"
{
    Properties
    {
        _Tint("Scattered light", Color) = (.34, .16, .08, 1)
        _Phase("Time", Float) = 0
        _Seed("Layer", Float) = 0
        _Opacity("Density", Float) = .25
        _Embers("Embers", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Phase, _Seed, _Opacity, _Embers;
            CBUFFER_END

            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(position);
                o.uv = uv;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 shape = (uv - .5) * float2(2.05, 2.20);
                shape.x -= shape.y * .22;
                float edge = saturate(1 - dot(shape, shape));
                float2 flow = uv * float2(5.1, 3.0) + float2(-_Phase * .125, -_Phase * .22) + _Seed;
                float billows = Noise(flow) * .68 + Noise(flow * 2.71 + 7.15) * .32;
                float veil = edge * edge * smoothstep(.10, .85, billows) * _Opacity;

                float2 cells = uv * float2(15, 10) - float2(_Phase * .42, _Phase * 1.41);
                float2 index = floor(cells);
                float seed = Hash(index + _Seed * 1.7);
                float2 fleck = (frac(cells) - float2(.15 + seed * .70, .15 + Hash(index + 8.2) * .70));
                float ember = smoothstep(.078, .025, length(fleck * float2(1.8, .62))) * step(.60, seed) * edge * _Embers;
                half3 tint = lerp(_Tint.rgb, half3(1.7, .54, .15), saturate(ember * 2));
                return half4(tint, saturate(veil + ember * .74));
            }
            ENDHLSL
        }
    }
}
