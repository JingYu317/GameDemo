Shader "NightShift/Mantis02" {
Properties{_Stage("Stage",Float)=1 _Beat("Mode time fade",Vector)=(0,0,0,0)}
SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent"}
Pass{ ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.5
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
float4 _Beat;
float _Stage;
float4 _PlantTone;
float3 ramp(float x){
 float3 base=_Stage<1.5?float3(.008,.024,.105):_Stage<2.5?float3(.17,.009,.002):float3(.068,.002,.125);
 float3 mid=_Stage<1.5?float3(.06,1.9,4.1):_Stage<2.5?float3(4,.71,.024):float3(.63,.081,3.95);
 float3 hot=_Stage<1.5?float3(.7,3.3,5):_Stage<2.5?float3(5,2.2,.14):float3(.13,3.8,5);
 if(_PlantTone.w>0){
   base=lerp(base,_PlantTone.rgb*.05,.53);
   mid=lerp(mid,_PlantTone.rgb*4,.61);
   hot=lerp(hot,_PlantTone.rgb*5,.41);
 }
 float3 c=lerp(float3(.008,.006,.011),base,smoothstep(.04,.3,x));
 c=lerp(c,mid,smoothstep(.22,.68,x));
 c=lerp(c,hot,smoothstep(.63,.84,x));
 return lerp(c,float3(6,6,6),smoothstep(.82,1,x));
}
struct V{float4 p:SV_POSITION;float2 q:TEXCOORD0;float2 w:TEXCOORD1;};
V vert(float4 p:POSITION,float2 uv:TEXCOORD0){
 V v;v.p=TransformObjectToHClip(p.xyz);v.q=(_Beat.x==9||_Beat.x==12)?uv:p.xz*2;v.w=TransformObjectToWorld(p.xyz).xz;return v;
}
float hash(float2 p){float3 x=frac(p.xyx*.1031);x+=dot(x,x.yzx+33.33);return frac((x.x+x.y)*x.z);}
float noise(float2 p){
 float2 f=frac(p),b=floor(p);f=f*f*(3-2*f);
 return lerp(lerp(hash(b),hash(b+float2(1,0)),f.x),lerp(hash(b+float2(0,1)),hash(b+1),f.x),f.y);
}
float ridge(float v,float w){return 1-smoothstep(w*.22,w,abs(v));}
half4 frag(V i):SV_Target{
 float2 q=i.q;
 float r=length(q),a=atan2(q.x,q.y+.00001);
 float m=_Beat.x,t=_Beat.y,fade=_Beat.z,s=_Time.y;
 float grain=noise(i.w*9.1)*.42+noise(i.w*3.2)*.58;
 float turbulence=noise(i.w*4+s*3)*.42+noise(i.w*1.7-s*2)*.58;
 float3 heat=ramp(.64),white=ramp(1);
 float ash=.55*grain+.45*turbulence;
 float dissolve=smoothstep(.16,.43,ash+fade*.74-.5);
 if(m==16){
    float fog=smoothstep(.19,.66,ash+.24*(1-r)-t*.5);
    float front=smoothstep(.07,.37,r)*(1-smoothstep(.4+.42*t,.76+.23*t,r));
    return half4(lerp(float3(.006,.005,.009),float3(.072,.06,.056),turbulence),fog*front*.78);
 }
 if(m==14||m==15){
    float streak=abs(q.x+.41*(noise(float2(i.w.y*3+i.w.x*2,floor(s*25)))-.5));
    float bolt=m==14?ridge(streak,.13):ridge(r-.69+.19*(ash-.5),.11);
    float bed=m==14?ridge(streak,.86):ridge(r,.98);
    float strength=bolt+.65*bed*ash;
    if(_Stage<1.5&&m==14)strength=bed*(.34+.48*turbulence)+.22*bolt;
    float mask=smoothstep(.14,.42,ash+.5-t*.87);
    return half4(ramp(strength),saturate(bolt+bed*.84)*mask);
 }
 if(m<5){
    float d=m==4?max(abs(q.x),abs(q.y)):m==1?max(r,1+abs(q.x)*.5-q.y*.866):r;
    clip(1-d);
    float axis=m==4?q.y*.5+.5:m==2?1-r:r;
    float pulse=.74+.26*sin(31*s);
    float edge=ridge(1-d,max(fwidth(d)*3,.019));
    float teeth=step(.46,frac(a*6.366+s*(m==3?4:1.1)));
    float stripe=smoothstep(.42,.49,frac((i.w.x+i.w.y)*1.24-axis*4+s*2));
    float band=ridge(1-d-.073,.064);
    float loading=ridge(t-axis,.038);
    float track=ridge(d-.827,.007)+ridge(d-.785,.006);
    float arcs=ridge(sin(a*5+s*2)+turbulence*1.1,.09);
    float3 c=lerp(float3(.19,.004,.001),float3(1.15,.071,.003),step(axis,t));
    c*=.7+.55*turbulence;
    c=lerp(c,lerp(float3(.023,.011,.009),float3(.97,.46,.027),stripe),saturate(band*1.8))*(.51+.62*grain);
    c+=float3(2,.095,.016)*pulse*edge+float3(1.5,.59,.051)*(loading+.53*track+teeth*ridge(d-.80,.033)+arcs*.21);
    if(m==1)c+=heat*ridge(abs(q.x)-abs(.55-q.y)*1.22,.028);
    return half4(c,saturate(.19+.12*step(axis,t)+.75*band+edge+loading*.46+track*.48+arcs*.23)*fade*(.68+.36*grain));
 }
 if(m==5||m==6){
    float wave=r-t+.045*(turbulence-.5);
    float rim=ridge(wave,.087),haze=ridge(wave,.19);
    float2 uv=GetNormalizedScreenSpaceUV(i.p);
    float3 scene=SampleSceneColor(uv+normalize(q+.0001)*(.039*haze*(turbulence+.4))*sin(wave*26));
    float3 tint=m==6?float3(.09,2,5.4):heat;
    float glow=ridge(wave,.018)+.41*ridge(wave+.095,.015)+rim*pow(turbulence,2);
    return half4(scene*.81+ramp(glow+ridge(wave,.012)),saturate(haze*1.8)*dissolve);
 }
 if(m==9){
    float u=q.x, y=q.y*2-1;
    float wing=pow(saturate(sin(3.14159*u)),.58);
    float streak=noise(float2(u*17+s*6,y*19))*.58+noise(float2(u*5-s*2,y*5))*.42;
    float bend=y+.065*sin(u*12+s*7)+.12*(streak-.5);
    float width=.09+.68*wing;
    float edge=smoothstep(.02,.41,wing)*smoothstep(.04,.36,wing+streak*.33-abs(y)*.78);
    float core=ridge(bend,width*.14);
    float filament=ridge(bend+.32*wing,.042)+.67*ridge(bend-.19*wing,.028);
    float veil=ridge(bend,width)*(.36+.64*streak);
    float age=_Beat.w==1?0:smoothstep(.067,.154,t);
    float eat=smoothstep(.02,.29,streak+.45*wing+.47*core-.07-.96*age);
    float value=.52*veil+.62*core+.54*filament+.10*streak;
    float smoke=ridge(bend,width*1.36)*(.5+.5*streak);
    return half4(ramp(value),edge*eat*saturate(smoke+core+filament*.64));
 }
 if(m==10){
    float x=abs(q.x)+.19*(turbulence-.5);
    float flicker=ridge(x-.67+.13*sin(9*q.y),.093);
    float energy=ridge(x,.65)*ridge(q.y,.98);
    float edge=smoothstep(.15,.46,ash+energy-.24);
    return half4(ramp(energy*.87+flicker*.77+ridge(x,.23)*.3),edge*saturate(energy*2+flicker*ridge(q.y,.89)));
 }
 float dist=abs(q.x)+.12*(grain-.5);
 if(m==7)dist=abs(abs(q.x)-abs(q.y)*.85)+.13*(grain-.5);
 if(m==8){
    float cracks=abs(sin(a*5+noise(q*6)*3.2+r*6+grain*1.7));
    dist=min(abs(r-.67)+.17*(grain-.5),cracks*.32+abs(r-.53)*.069);
 }
 if(m==13)dist=abs(r-.84)+.068*(grain-.5);
 if(m==11)dist=abs(q.x+.42*(noise(i.w*2.7)-.5))+.13*(grain-.5);
 float width=m==11?.31:.084;
 float outer=1-smoothstep(.69,1,m==11?abs(q.y):r);
 float ember=ridge(dist,width*.32)*fade*fade*smoothstep(.2,.63,grain);
 float soot=ridge(dist,width*(1.15+grain))*outer;
 return half4(ramp(ember*.91),dissolve*soot*saturate(1.39-grain));
}
ENDHLSL
}}}

