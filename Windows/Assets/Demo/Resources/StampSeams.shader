Shader "NightShift/StampedDeck"
{
    Properties { _Age("Contact age", Float) = 0 _Hot("Residual heat", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent-8" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Age, _Hot;
            struct Vert { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Vary { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Vary vert(Vert v)
            {
                Vary o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; return o;
            }
            half4 frag(Vary i) : SV_Target
            {
                float localAge = _Age - i.uv.y * .145;
                clip(localAge);
                float side = abs(i.uv.x);
                float edge = 1 - smoothstep(.71, 1, side);
                float core = 1 - smoothstep(.03, .59, side);
                float heat = exp2(-localAge * lerp(7.8, 3.0, _Hot));
                float3 ember = lerp(float3(.91,.62,.25),float3(1.33,.29,.038),_Hot);
                float3 lit = lerp(ember,float3(1.4,1.08,.64),core*heat);
                float3 steel = lerp(float3(.038,.057,.064),float3(.19,.21,.20),smoothstep(.51,.81,i.uv.x));
                float3 result = lerp(steel,lit,heat * (.34 + .66 * core));
                return half4(result,edge * (1-smoothstep(1.8,3.1,_Age)));
            }
            ENDHLSL
        }
    }
}
