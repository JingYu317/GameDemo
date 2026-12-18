Shader "NightShift/Lobby/Daylight"
{
 Properties {
 _Contact("Underbody",2D)="white"{} _BaseMap("Paint",2D)="white"{} _Norm("Detail",2D)="bump"{} _Arm("Packed",2D)="white"{}
 _Glow("Radiance",Float)=0 _Slab("Floor",Float)=0 _Body("Vehicle",Float)=0 _Cull("Cull",Float)=2
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma target 3.5
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_Contact);SAMPLER(sampler_Contact);TEXTURE2D(_BaseMap);TEXTURE2D(_Norm);TEXTURE2D(_Arm);SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 float _Glow,_Slab,_Body;
 float4 _Arrival;
 CBUFFER_END
 struct A{float4 pos:POSITION; float2 uv:TEXCOORD0; float3 n:NORMAL;float4 t:TANGENT;};
 struct V{float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 w:TEXCOORD1;half3 n:TEXCOORD2;half4 t:TEXCOORD3;};
 V Vert(A a){
 V o;o.w=TransformObjectToWorld(a.pos.xyz);o.pos=TransformWorldToHClip(o.w);o.uv=a.uv;
 o.n=TransformObjectToWorldNormal(a.n);o.t=half4(TransformObjectToWorldDir(a.t.xyz),a.t.w*GetOddNegativeScale());return o;}
 float pane(float2 st,float width){
 float2 edge=abs(frac(st)-.5);
 return 1-smoothstep(.441-width,.466+width,max(edge.x,edge.y));}
 half4 Frag(V i):SV_Target{
 half3 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
 half3 arm=SAMPLE_TEXTURE2D(_Arm,sampler_BaseMap,i.uv).rgb;
 half3 bump=SAMPLE_TEXTURE2D(_Norm,sampler_BaseMap,i.uv).rgb*2-1;
 half3 n=normalize(i.n*bump.z+.59*(i.t.xyz*bump.x+cross(i.n,i.t.xyz)*i.t.w*bump.y));
 float3 p=i.w-float3(240,0,140);
 Light main=GetMainLight(TransformWorldToShadowCoord(i.w));
 float3 s=main.direction;
 float3 wall=p+s*((5-p.x)/max(.1,s.x));
 float3 roof=p+s*((7.8-p.y)/max(.1,s.y));
 float window=pane(wall.zy/float2(1.24,1.12),.026)*smoothstep(3.82,4.1,wall.y)*(1-smoothstep(6.13,6.31,wall.y));
 float skylight=pane(roof.xz/float2(1.56,2.41),.04)*smoothstep(6.8,7.5,wall.y);
 float direct=saturate(window+skylight);
 float2 x=p.xz-float2(.652,0);
 float2 local=float2(dot(x,float2(.798636,.601815)),dot(x,float2(-.601815,.798636)));
 if(_Slab>.5){
   float2 delta=abs(local+float2(0,.77))-float2(1.38,2.713);
   float stripe=abs(max(delta.x,delta.y));
   float grit=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv*3.71).g;
   float erosion=saturate(.4+8*(grit-.21)+2.4*(arm.g-.48));
   float mark=(1-smoothstep(.044,.067,stripe+.026*(1-erosion)))*(.18+.77*erosion);
   paint=lerp(paint,float3(.68,.39,.058)*(.6+1.76*grit),mark);
   arm.g=clamp(lerp(arm.g,.51,mark),.38,.75);
 }
 if(_Body>.5 && paint.g>paint.r*1.24 && arm.b>.36){
   float l=dot(paint,half3(.25,.59,.16));
   paint=lerp(paint,float3(.025,.132,.104)*saturate(l*8+.21),.23);
 }
 InputData d=(InputData)0;
 d.positionWS=i.w;d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.w);d.normalWS=n;
 d.shadowCoord=TransformWorldToShadowCoord(i.w);d.shadowMask=1;d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
 d.bakedGI=.6*lerp(half3(.384,.407,.467),half3(.84,.945,1.04),n.y*.5+.5);
 SurfaceData f=(SurfaceData)0;
 f.albedo=paint;f.smoothness=clamp(1-arm.g,.12,.89);f.metallic=arm.b;f.occlusion=1;f.alpha=1;f.normalTS=half3(0,0,1);
 half3 c=UniversalFragmentPBR(d,f).rgb;
 float3 v=d.viewDirectionWS;
 float3 ref=reflect(-v,n);
 float env=.21+.43*saturate(ref.y+.43)+1.1*smoothstep(.33,.42,ref.y)*(1-smoothstep(.61,.66,ref.y));
 c+=paint*env*arm.b*(1-arm.g*.54);
 c+=paint*main.color*saturate(dot(n,s))*main.shadowAttenuation*(.01+direct*1.28);
 c+=main.shadowAttenuation*pow(saturate(dot(normalize(v+s),n)),42)*(.02+.27*arm.b);
 if(_Slab>.5){
  local.y-=_Arrival.x;
  float2 decal=float2(.5+local.x*.25,(local.y+3.5)/6);
  float contact=SAMPLE_TEXTURE2D(_Contact,sampler_Contact,saturate(decal)).r;
  float2 ray=p.zy+ref.zy*max(0,(5-p.x)/max(.01,ref.x));
  float wet=pow(1-arm.g,2);
  float sky=smoothstep(3.14,4.43,ray.y)*(1-smoothstep(5.85,7.39,ray.y))*saturate(ref.x*4);
  float door=exp(-pow(abs(p.x+1.72)*.77,2))*smoothstep(-6,3,p.z);
  c*=.72+.28*direct;
  c+=(sky*(.28+.72*pane(ray/float2(.97,1.18),.19))+door)*(.025+.34*wet);
  contact=lerp(contact,1,_Arrival.y*.83*(1-smoothstep(-2,-1.36,local.y)));
  c*=.044+.956*pow(contact,2.26);
  float luminance=dot(c,half3(.213,.715,.072));
  c/=1+max(0,luminance-.53)*.85;
 }else{
  c*=1-.15*smoothstep(3.6,4.8,p.x);
  float fres=pow(1-saturate(dot(n,v)),3);
  c+=_Body*arm.b*fres*float3(.22,.25,.28)*saturate(dot(n,s)+.31);
 }
 c*=lerp(.74,.89,_Body);
 c+=paint*_Glow;
 float sunCourt=smoothstep(14.96,17.38,p.z);
 c+=sunCourt*(paint*1.18+float3(.165,.143,.105));
 // Separate the dim left service bay from the sunlit vehicle.
 float left=(1-smoothstep(-.48,-.11,p.x/max(.1,p.z+8.05)))*smoothstep(1.15,3.35,p.y);
 float baseShade=lerp(.54,1,smoothstep(0,.84,p.y));
 c*=lerp(baseShade,1,_Slab);
 c=lerp(c,float3(.93,.931,.917),smoothstep(7,30,distance(i.w,_WorldSpaceCameraPos))*.053);
 c*=1-.91*left;
 return half4(c,1);}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
