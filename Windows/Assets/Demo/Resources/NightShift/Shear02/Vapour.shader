Shader "NightShift/Vapour02" {
SubShader { Tags {"Queue"="Transparent" "RenderPipeline"="UniversalPipeline"} Pass {
Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
V vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR){V o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv;o.color=color;return o;}
float hashCloud(float2 p){return frac(sin(dot(p,float2(37.51,91.13)))*13571.41);}
float cloud(float2 p){
 float2 b=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(hashCloud(b),hashCloud(b+float2(1,0)),f.x),
             lerp(hashCloud(b+float2(0,1)),hashCloud(b+1),f.x),f.y);
}
half4 frag(V i):SV_Target{
 float2 p=i.uv-.5;
 float2 uv=p*4-float2(.28,.64)*_Time.y;
 float n=.56*cloud(uv)+.3*cloud(uv*2.5)+.14*cloud(uv*6);
 float density=1-smoothstep(.07,.48,length(p)+.27*(.5-n));
 return half4(i.color.rgb*(.67+n*.58+p.y*.42),i.color.a*density*(.43+.52*n));
}
ENDHLSL
}}}
