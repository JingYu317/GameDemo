Shader "NightShift/Yard Enamel"
{
    Properties
    {
        _BaseColor("Paint", Color) = (.5, .5, .5, 1)
        _Hardness("Glaze", Range(0, 1)) = .45
        _Wear("Wear", Range(0, 1)) = .55
        _Glow("Glow", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Enamel"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Hardness, _Wear, _Glow;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 surface : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half fog : TEXCOORD3;
                float4 screen : TEXCOORD4;
                half3 pointLight : TEXCOORD5;
            };

            Varyings Vert(float3 local : POSITION, float3 normal : NORMAL)
            {
                VertexPositionInputs pos = GetVertexPositionInputs(local);
                Varyings o;
                o.clip = pos.positionCS;
                o.world = pos.positionWS;
                o.surface = local;
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(pos.positionCS.z);
                o.screen = ComputeScreenPos(pos.positionCS);
                o.pointLight = VertexLighting(o.world, o.normal);
                return o;
            }

            half Coverage(float value, float edge)
            {
                float width = max(.047, fwidth(value) * .8);
                return smoothstep(edge - width, edge + width, value);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light key = GetMainLight(i.screen);
                #else
                    Light key = GetMainLight(TransformWorldToShadowCoord(i.world));
                #endif
                half3 n = NormalizeNormalPerPixel(i.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                half lambert = dot(n, key.direction);
                half form = .28 + .38 * Coverage(lambert, .15) + .33 * Coverage(lambert, .64);
                half3 lit = form * key.color * lerp(.27, 1, key.shadowAttenuation) * key.distanceAttenuation;
                lit += max(half3(.16, .19, .21), SampleSH(n)) * .64;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    lit += i.pointLight * .42;
                #elif defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.world;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light pointLight = GetAdditionalLight(lightIndex, i.world);
                        lit += pointLight.color * pointLight.distanceAttenuation *
                               saturate(dot(n, pointLight.direction)) * .50;
                    LIGHT_LOOP_END
                #endif

                float3 objectPoint = i.surface;
                float brushed = sin(dot(objectPoint, float3(52, 107, 28)) + sin(dot(objectPoint, float3(8, 29, 47)) * .43));
                half sparse = Coverage(brushed, .82) * (1 - saturate(length(fwidth(objectPoint)) * 22));
                half colorFlake = sin(dot(objectPoint, float3(5, 12, -7)) + sin(objectPoint.x * 17)) * .044;
                half3 basePaint = _BaseColor.rgb * (1 + _Wear * (colorFlake - sparse * .21));
                half mirror = saturate(dot(n, SafeNormalize(key.direction + view)));
                half specular = Coverage(mirror, lerp(.94, .989, _Hardness)) * saturate(lambert) * key.shadowAttenuation;
                half rim = Coverage(1 - saturate(dot(n, view)), .64) * (.22 + .78 * saturate(lambert));
                half3 gleam = key.color * specular * _Hardness * .36 + rim * _Hardness * half3(.095, .138, .136);
                return half4(MixFog(basePaint * lit + gleam + _BaseColor.rgb * _Glow, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
