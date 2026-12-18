Shader "NightShift/Contact02"{
SubShader {
Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-300" "RenderType"="Transparent"}
Pass {
ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V {float4 clip:SV_POSITION; float2 uv:TEXCOORD0;};
V vert(float4 p:POSITION,float2 uv:TEXCOORD0){
 V o;o.clip=TransformObjectToHClip(p.xyz);o.uv=uv*2-1;return o;
}
half4 frag(V i):SV_Target {
 float2 d=abs(i.uv);
 half core=1-smoothstep(.28,.74,length(d));
 half shade=1-smoothstep(.37,.98,length((i.uv-float2(.18,.1))*1.11));
 return half4(.009,.021,.042,.41*core+.33*shade);
}
ENDHLSL
}
}
}
