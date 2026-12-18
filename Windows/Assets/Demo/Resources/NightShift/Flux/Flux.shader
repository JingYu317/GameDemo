Shader "NightShift/Flux" {
Properties {
_MainTex("Profile",2D)="white"{}
_Noise("Weather",2D)="white"{}
_Bump("Relief",2D)="white"{}
_Mask("Opacity",2D)="white"{}
_Mode("Layer",Float)=0
_Dst("Blend",Float)=1
_Age("Phase",Float)=0
}
SubShader {Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent"}
Pass {
Blend SrcAlpha [_Dst]
Cull Off ZWrite Off Offset -1,-1
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
sampler2D _MainTex,_Noise,_Bump,_Mask;
float _Mode,_Age;
struct V{float4 pos:SV_POSITION; float2 uv:TEXCOORD0;float3 w:TEXCOORD1;};
V vert(float4 p:POSITION,float2 uv:TEXCOORD0){
 V o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv;o.w=TransformObjectToWorld(p.xyz);return o;
}
float2 relief(float2 u){return LinearToSRGB(tex2D(_Bump,u).rgb).xy*2-1;}
half4 frag(V i):SV_Target{
 float2 u=i.uv,q=u*2-1;
 float r=length(q),t=_Time.y,h=_Age;
 float n=sqrt(tex2D(_Noise,u*2.4+float2(t*.13,0)).r);
 float4 a=tex2D(_MainTex,u);
 Light sun=GetMainLight();
 float3 v=GetWorldSpaceNormalizeViewDir(i.w);
 if(_Mode==0){
   float2 d=relief(u*2+t*.052)+relief(u*3-t*.038);
   float3 N=normalize(float3(d.x*.43,1,d.y*.43));
   float f=pow(1-saturate(dot(N,v)),4);
   float rough=.11;
   float g=pow(saturate(dot(N,normalize(v+sun.direction))),2/(rough*rough)-2);
   float3 reflected=SampleSceneColor(GetNormalizedScreenSpaceUV(i.pos)+d*.009+float2(0,.04));
   float caustic=smoothstep(.22,.62,d.x+d.y);
   return half4(float3(.008,.022,.037)+reflected*(.33+f)+float3(.39,.69,.85)*(f+caustic*.21)+g*.9+h*float3(.01,.39,.68)*(.11+caustic*.47)*(.64+.32*sin(t*32)),a.a*.72*smoothstep(.04,.28,a.a+.18*(n-.5)));
 }
 if(_Mode==1){
   float taper=smoothstep(0,.08,min(u.x,1-u.x));
   float jitter=sqrt(tex2D(_Noise,float2(8*u.x+t*1.9,t*.5)).r)-.5;
   a=tex2D(_MainTex,float2(u.x,saturate(u.y+jitter*.24*taper)));
   float k=a.r;
   return half4(lerp(float3(.12,1.35,3),float3(3.5,3.8,4),smoothstep(.09,.6,k)),taper*max(a.a,sqrt(k))*smoothstep(h-.3,h+.13,n+.28));
 }
 if(_Mode==2||_Mode==8){
   n=sqrt(tex2D(_Noise,float2(u.x*4.4-t*2.8,u.y*1.45+t*.4)).r);
   float e=abs(q.y+.11*(n-.5));
   float k=tex2D(_MainTex,u+float2(0,(n-.5)*.12)).r;
   float body=pow(saturate(1-e),1.72);
   float hot=max(k,body);
   float erosion=smoothstep(.02,.34,1-e+n*.55-.32-h*h*1.32);
   float3 c=lerp(float3(1.22,.037,.003),float3(3.2,.32,.012),hot);
   return half4(lerp(c,float3(3.3,1.52,.41),smoothstep(.82,1,hot)),erosion*(hot+.74*n)*(1-h*h)*smoothstep(0,.12,u.x)*smoothstep(0,.05,1-u.x));
 }
 if(_Mode==3)return half4(lerp(float3(4.2,2.15,.74),float3(.64,.028,.002),sqrt(h)),max(a.a,a.r)*(1-h*h));
 if(_Mode==4)return half4((.13+a.r*.6)*float3(1,.89,.77)*(.54+.52*sun.color),a.a*(1-smoothstep(.12,1,h))*.75);
 if(_Mode==5){
   float2 d=relief(u);
   float ao=saturate(.5+dot(d,sun.direction.xz));
   return half4(a.rgb*(.35+ao)+.025*ao,tex2D(_Mask,u).r*(1-smoothstep(.68,1,h)));
 }
 if(_Mode==6){
   float delta=r-.84+(n-.5)*.085;
   float ring=exp(-delta*delta*208);
   return half4(float3(.95,.91,.86),ring*(.41+n*.39)*(1-h)*smoothstep(0,.08,1-r));
 }
 if(_Mode==7)return half4(float3(.22,.19,.16)*(.15+n*.76+tex2D(_Noise,u*5).r)*(.25+.77*abs(dot(normalize(cross(ddy(i.w),ddx(i.w))),sun.direction))),1);
 if(_Mode==9)return half4(4.5,2.8,1.25,pow(saturate(1-r),3)*(1-h)*(n+.6));
 float dist=_Mode==10?abs(q.x):r;
 if(_Mode==11)dist=max(dist,abs(atan2(q.x,q.y+.0001))/1.13446);
 float rim=1-smoothstep(.002,.012,abs(dist-.984));
 float bands=smoothstep(.42,.57,frac(i.w.x*.95+i.w.z*1.34-t*1.56));
 return half4(2.15,.034,.005,saturate(rim*(.78+.19*sin(t*20))+.15*bands)*step(dist,1)*(.72+n*.4));
}
ENDHLSL
}
}
}
