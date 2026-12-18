Shader "NightShift/Signal02" {
Properties{_Flux("Stage 02",Float)=0 _Pulse("Clock",Vector)=(0,0,0,0)}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8" "RenderType"="Transparent"}
Pass{ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _Pulse;float _Flux;
struct V{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float2 pos:TEXCOORD1;};
V vert(float4 p:POSITION,float2 uv:TEXCOORD0){ V v;v.clip=TransformObjectToHClip(p.xyz);v.pos=TransformObjectToWorld(p.xyz).xz;v.uv=uv;return v; }
half4 frag(V i):SV_Target{
 float2 q=abs(i.uv*2-1);
 float d=_Pulse.y>3.5?i.uv.y:_Pulse.y>2.5?max(i.uv.y,q.x):_Pulse.y>1.5?length(q):max(q.x,q.y);clip(1-d);
 float u=(_Pulse.y<.5||_Pulse.y>2.5)?i.uv.y:d;
 float edge=(1-d)/max(.001,fwidth(d));
 float rim=1-smoothstep(1,4,edge);
 float band=1-smoothstep(.012,.046,abs(u-_Pulse.x));
 float stripe=smoothstep(.34,.46,frac((i.pos.x-i.pos.y)*1.37-_Time.y*1.65));
 float fill=smoothstep(-.018,.018,_Pulse.x-u);
 float power=1.35+.59*sin(20*_Time.y);
 half3 c=lerp(half3(.48,.009,.006),half3(1.46,.107,.012),stripe*.58+fill*.39);
 c+=half3(2.8,.67,.046)*(rim*power+band*.83);
 c+=half3(4,3.9,3.6)*_Pulse.z;
 if(_Flux<.5)return half4(c,saturate(.29+fill*.22+stripe*.18+rim+band*.4+_Pulse.z)*_Pulse.w);
 return half4(half3(1.9,.039,.007),saturate(.15*stripe+rim*.78+band*.09)*_Pulse.w);
}
ENDHLSL
}}}
