Shader "NightShift/WorkshopToon"
{
    Properties
    {
        _BaseColor("Paint", Color) = (0.28,0.66,0.60,1)
        _ShadeColor("Shade", Color) = (0.26,0.37,0.47,1)
        _RimColor("Edge tinge", Color) = (0.61,0.78,0.81,1)
        _RimStrength("Edge strength", Range(0, 0.35)) = 0.14
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "WorkshopForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadeColor;
                half4 _RimColor;
                half _RimStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
                float4 shadow : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertex = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertex.positionCS;
                output.positionWS = vertex.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(vertex.positionCS.z);
                output.shadow = GetShadowCoord(vertex);
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                Light key = GetMainLight(input.shadow);
                half3 n = normalize(input.normalWS);
                half incident = saturate(dot(n, key.direction));
                half shade = smoothstep(0.27h, 0.32h, incident);
                half face = smoothstep(0.71h, 0.76h, incident);
                half lightMask = shade * key.shadowAttenuation;
                half3 paint = _BaseColor.rgb * lerp(_ShadeColor.rgb, 0.75h + 0.25h * key.color, lightMask);
                paint *= lerp(0.77h, 1.0h, saturate(input.positionOS.y * 1.5h + 0.14h));
                float grain = frac(dot(floor(input.positionOS * 52.0), float3(.1031, .11369, .13787)));
                paint *= lerp(.88h, 1.0h, smoothstep(.09h, .29h, grain));
                paint += _BaseColor.rgb * key.color * face * key.shadowAttenuation * 0.13h;
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half edge = smoothstep(0.56h, 0.82h, 1.0h - saturate(dot(n, view))) * (0.3h + lightMask * 0.7h);
                paint += _RimColor.rgb * edge * _RimStrength;
                return half4(MixFog(paint, input.fog), 1.0h);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
