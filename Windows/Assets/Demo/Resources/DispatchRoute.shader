Shader "NightShift/Dispatch Route"
{
    Properties
    {
        _Idle("Unselected route", Color) = (.24,.28,.27,1)
        _Signal("Route light", Color) = (1,.64,.23,1)
        _Active("Selected", Range(0,1)) = 0
        _Sweep("Travel", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Idle, _Signal;
                float _Active, _Sweep;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float distance : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 path : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(positionOS);
                o.distance = path.x;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float behind = _Sweep * 1.15 - i.distance;
                half lit = smoothstep(-.045, .015, behind) * _Active;
                half head = (1 - smoothstep(.01, .12, abs(behind))) * _Active;
                return half4(lerp(_Idle.rgb, _Signal.rgb * 1.18, lit) + _Signal.rgb * head * .54, 1);
            }
            ENDHLSL
        }
    }
}
