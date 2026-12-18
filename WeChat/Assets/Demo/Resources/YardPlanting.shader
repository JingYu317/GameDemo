Shader "NightShift/Yard Planting"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Leaves"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 paint : TEXCOORD2;
                half fog : TEXCOORD3;
                float4 screen : TEXCOORD4;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings output;
                VertexPositionInputs inputs = GetVertexPositionInputs(position);
                output.position = inputs.positionCS;
                output.world = inputs.positionWS;
                output.normal = TransformObjectToWorldNormal(normal);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    output.paint = color.rgb;
                #else
                    output.paint = SRGBToLinear(color.rgb);
                #endif
                output.fog = ComputeFogFactor(inputs.positionCS.z);
                output.screen = ComputeScreenPos(inputs.positionCS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light sun = GetMainLight(input.screen);
                #else
                    Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                #endif
                half3 normal = NormalizeNormalPerPixel(input.normal);
                half sunlit = saturate(dot(normal, sun.direction) * .76 + .27);
                half3 light = SampleSH(normal) * .76 +
                    sun.color * sunlit * lerp(.26, 1, sun.shadowAttenuation) * sun.distanceAttenuation;
                return half4(MixFog(input.paint * light, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
