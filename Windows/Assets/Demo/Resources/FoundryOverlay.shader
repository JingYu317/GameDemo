Shader "NightShift/Foundry Overlay"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Art or glyph atlas", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float _NightShiftOffscreen;
            struct Attributes
            {
                float3 position : POSITION;
                float4 uv : TEXCOORD0;
                float4 tint : COLOR;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 tint : TEXCOORD1;
                nointerpolation float2 style : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float w = input.position.z;
                output.position = float4(input.position.xy * w, 0.5 * w, w);
                if (_NightShiftOffscreen > .5) output.position.y = -output.position.y;
                output.uv = input.uv.xy;
                output.style = input.uv.zw;
                output.tint = input.tint;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float4 tint = input.tint;
                float4 art = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (input.style.x == 1)
                {
                    float distance = art.a;
                    float edge = 0.50 - input.style.y;
                    float width = clamp(0.65 * fwidth(distance), 0.012, 0.26);
                    tint.a *= smoothstep(edge - width, edge + width, distance);
                    art = 1;
                }
                else if (input.style.x == 2)
                {
                    // Fine grain over a cast-metal gradient. The art and type stay untextured.
                    float grain = frac(52.9829189 * frac(dot(floor(input.position.xy), float2(.06711056, .00583715))));
                    float shoulder = saturate(1 - abs(input.uv.x + input.uv.y * .17 - .19) * 2.0);
                    tint.rgb *= .96 + grain * .055 + shoulder * .07;
                }
                else if (input.style.x == 3)
                {
                    float2 inset = 1 - abs(input.uv * 2 - 1);
                    tint.a *= smoothstep(0.0, .48, inset.x) * smoothstep(0.0, .84, inset.y);
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    tint.rgb = SRGBToLinear(tint.rgb);
                #endif
                return tint * art;
            }
            ENDHLSL
        }
    }
}
