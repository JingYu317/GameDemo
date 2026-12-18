Shader "NightShift/Dispatch Work Light"
{
    Properties
    {
        [HDR] _Tint("Scattered light", Color) = (.46,.62,.66,1)
        _Density("Mist density", Range(0, 1)) = .22
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Pass
        {
            Cull Front
            ZWrite Off
            ZTest Always
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Density;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position);
                output.clip = TransformWorldToHClip(output.world);
                return output;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 cameraWorld = GetCameraPositionWS();
                float3 ray = normalize(i.world - cameraWorld);
                float3 origin = TransformWorldToObject(cameraWorld);
                float3 direction = TransformWorldToObjectDir(ray, false);
                float3 invDirection = rcp(direction + 0.000001);
                float3 a = (-.5 - origin) * invDirection;
                float3 b = (.5 - origin) * invDirection;
                float3 nearBox = min(a, b);
                float3 farBox = max(a, b);
                float entry = max(0, max(nearBox.x, max(nearBox.y, nearBox.z)));
                float exitBox = min(farBox.x, min(farBox.y, farBox.z));
                float2 uv = GetNormalizedScreenSpaceUV(i.clip);
                float eyeDepth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float exitScene = eyeDepth / max(.02, dot(ray, -UNITY_MATRIX_V[2].xyz));
                float interval = min(exitBox, exitScene) - entry;
                if (interval <= 0) return 0;

                float stepSize = interval / 8;
                float accumulation = 0;
                [unroll] for (int stepIndex = 0; stepIndex < 8; stepIndex++)
                {
                    float3 meter = origin + direction * (entry + (stepIndex + .5) * stepSize);
                    float height = saturate(.5 - meter.y);
                    float2 radius = lerp(float2(.061, .025), float2(.49, .34), height);
                    float2 profile = meter.xz / radius;
                    float core = saturate(1 - dot(profile, profile));
                    float fade = smoothstep(0, .025, height) * (1 - smoothstep(.52, .99, height));
                    accumulation += core * core * fade;
                }

                half density = 1 - exp(-accumulation * stepSize * _Density);
                return half4(_Tint.rgb * density, density * .76);
            }
            ENDHLSL
        }
    }
}
