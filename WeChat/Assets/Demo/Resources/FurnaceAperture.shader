Shader "NightShift/Furnace Aperture"
{
    Properties
    {
        _Phase("Heat flow", Float) = 0
        _Cool("Cool light", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Phase, _Cool;
            CBUFFER_END

            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.clip = TransformObjectToHClip(position);
                output.uv = uv;
                return output;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 cell = floor(p), t = frac(p);
                t = t * t * (3 - 2 * t);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), t.x), t.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 flow = uv * float2(7.8, 2.65) - float2(_Phase * .10, _Phase * .71);
                float plume = Noise(flow + float2(Noise(flow * .71 + 2.2) * 1.42, 0));
                float stipple = Noise(flow * 3.1 + 6.22);
                float roll = smoothstep(.18, .88, plume * .83 + stipple * .17 + (1 - uv.y) * .23);
                float aperture = smoothstep(0, .19, uv.x) * smoothstep(0, .24, 1 - uv.x);
                float top = smoothstep(.02, .62, 1 - uv.y);
                half3 wall = lerp(half3(.48, .081, .018), half3(1.02, .25, .058), top);
                half3 fire = wall + half3(1.68, .67, .19) * roll * top * aperture;
                half3 cooled = half3(.089, .128, .148) + (.14 * roll * top * aperture);
                return half4(lerp(fire * (.62 + .38 * aperture), cooled, _Cool), 1);
            }
            ENDHLSL
        }
    }
}
