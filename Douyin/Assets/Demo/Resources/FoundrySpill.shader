Shader "NightShift/Foundry Spill"
{
    Properties
    {
        _Tint("Light", Color) = (1,.36,.08,.5)
        _Power("Reflection strength", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-18" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend One One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Power;
            CBUFFER_END
            struct Varying { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Varying Vert(float3 at : POSITION, float2 uv : TEXCOORD0)
            {
                Varying o;
                o.clip = TransformObjectToHClip(at);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varying i) : SV_Target
            {
                float2 uv = i.uv * 2 - 1;
                float remaining = saturate(1 - dot(uv, uv));
                float striation = sin(uv.x * 38.5 + sin(uv.y * 22.7) + sin(uv.y * 37.8 - uv.x * 11.1));
                return half4(_Tint.rgb * _Tint.a * _Power * remaining * remaining * (.89 + .11 * striation), 0);
            }
            ENDHLSL
        }
    }
}
