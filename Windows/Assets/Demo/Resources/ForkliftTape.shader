Shader "NightShift/ForkliftTape"
{
    Properties { _Lock("Clutch engagement", Range(0,1))=0 _Fan("Sweep", Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
            float _Lock, _Fan;
            CBUFFER_END
            Output vert(Input v) { Output o; o.p=TransformObjectToHClip(v.p.xyz); o.uv=v.uv; return o; }
            half4 frag(Output i):SV_Target
            {
                float x=abs(i.uv.x), y=i.uv.y;
                float rim=max(smoothstep(.91,.96,x),smoothstep(.95,.98,y));
                float notch=lerp(y*6+x*.69-_Lock*2.0,i.uv.x*6-y*.65+_Lock*1.9,_Fan);
                float mark=(1-smoothstep(.07,.105,abs(frac(notch)-.5)))*smoothstep(.03,.15,y);
                float tracks=1-smoothstep(.012,.035,abs(x-.63));
                float hot=smoothstep(.46,.90,_Lock);
                float3 base=lerp(float3(.93,.37,.035),float3(1.0,.09,.024),hot);
                float3 ink=lerp(base,float3(1.0,.80,.40),max(rim*.88,tracks*.43));
                float alpha=.12+hot*.10+max(max(rim*.60,mark*.44),tracks*.39);
                return half4(ink,saturate(alpha));
            }
            ENDHLSL
        }
    }
}
