Shader "NightShift/ForgeField" {
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8"}
Pass{ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float _S02Heat;
struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float4 tint:COLOR;};
V vert(float4 p:POSITION,float4 c:COLOR){
 V o;o.w=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.w);o.tint=c;return o;
}
float hash21(float2 p){
 float3 k=frac(p.xyx*.1031);k+=dot(k,k.yzx+33.33);return frac((k.x+k.y)*k.z);
}
float cells(float2 p){
 float2 b=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(hash21(b),hash21(b+float2(1,0)),f.x),lerp(hash21(b+float2(0,1)),hash21(b+1),f.x),f.y);
}
half4 frag(V i):SV_Target{
 float2 uv=i.w.xz+i.w.y*float2(.45,1);
 float n=.47*cells(uv*5+_Time.y*2)+.33*cells(uv*2-_Time.y*3)+.2*cells(uv*18);
 float a=i.tint.a;
 float h=saturate(dot(i.tint.rgb,float3(.32,.50,.18))*.61+n*.43+a*.31);
 float3 mid=_S02Heat<1.5?float3(.07,1.54,3.7):_S02Heat<2.5?float3(3.8,.68,.021):float3(.62,.09,3.4);
 float3 edge=_S02Heat<1.5?float3(.01,.04,.11):_S02Heat<2.5?float3(.18,.012,.002):float3(.08,.012,.17);
 float3 c=lerp(.013,edge,smoothstep(.02,.44,h));
 c=lerp(c,mid,smoothstep(.42,.83,h));
 c=lerp(c,_S02Heat>2.5?float3(.13,2.6,4):mid*1.24,smoothstep(.8,.93,h));
 c=lerp(c,5.1,smoothstep(.92,1,h));
 if(i.tint.g>i.tint.r*1.5&&i.tint.g>i.tint.b*.76)c=i.tint.rgb;
 return half4(c,smoothstep(.22,.56,n+a*.82)*saturate(a*1.28));
}
ENDHLSL
}}}
