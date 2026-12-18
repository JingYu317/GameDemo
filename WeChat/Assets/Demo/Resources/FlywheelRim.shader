Shader "NightShift/FlywheelRim"
{
    Properties { _Return("Reverse cut",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent+12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Return;
            struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(Input i) { Output o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; return o; }
            half4 frag(Output i):SV_Target
            {
                float2 uv=i.uv;
                float tooth=1-smoothstep(.055,.18,uv.x);
                float lip=smoothstep(.56,.80,uv.y)*(1-smoothstep(.91,.99,uv.y));
                float3 brass=float3(1.18,.50,.043), tempered=float3(.16,.96,1.22);
                float3 ink=lerp(lerp(brass,tempered,_Return),float3(1.62,1.50,1.20),max(lip*.93,tooth));
                float opacity=(1-smoothstep(.34,1,uv.x))*(.26+max(lip*.70,tooth*.63));
                return half4(ink,opacity);
            }
            ENDHLSL
        }
    }
}
