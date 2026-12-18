Shader "NightShift/Spark02" {
Properties{_Energy("HDR",Float)=3 _Shape("Shape",Float)=0}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30"}
Pass{ZWrite Off Cull Off Blend SrcAlpha One
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float _Energy,_Shape;
struct V{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
V vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR){ V v;v.clip=TransformObjectToHClip(p.xyz);v.uv=uv*2-1;v.color=c;return v;}
half4 frag(V v):SV_Target{
 half d=_Shape>.5?abs(v.uv.y):length(v.uv);
 half edge=saturate(1-d);
 return half4((v.color.rgb+pow(edge,8)*.64)*_Energy,v.color.a*edge*edge);
}
ENDHLSL
}}}
