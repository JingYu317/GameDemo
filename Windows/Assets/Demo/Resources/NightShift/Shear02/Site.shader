Shader "NightShift/Shear02"
{
 Properties{
     _Grime("Surface marks",2D)="white"{}
     _Runway("Work pad",2D)="white"{}
     _Abrasion("Wear",2D)="white"{}
     _PressStencil("Stencil",2D)="black"{} _Trim("Trim",2D)="white"{} _Arm("AO rough metal",2D)="white"{} _Norm("GL",2D)="gray"{}  _Plate("Tread",2D)="white"{}
     _BaseMap("Steel",2D)="white"{}
     _Field("Irradiance and AO",2D)="white"{}
     _Surface("Normal XY roughness cavity",2D)="white"{}
     _Cull("Cull",Float)=2
 }
 SubShader{
   Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
   Pass{
     Tags{"LightMode"="UniversalForward"}
     HLSLPROGRAM
     #pragma vertex Vert
     #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
     #pragma fragment Frag
     #pragma target 3.5
     #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
     #pragma multi_compile_fragment _ _SHADOWS_SOFT
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
     float4 _S02Flash[12]; float4 _S02Tint;
     TEXTURECUBE(_Shop); SAMPLER(sampler_Shop); TEXTURE2D(_Trim);TEXTURE2D(_Norm);TEXTURE2D(_Arm); TEXTURE2D(_Plate); TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
     TEXTURE2D(_Grime); TEXTURE2D(_Runway); TEXTURE2D(_Abrasion); TEXTURE2D(_PressStencil);
     TEXTURE2D(_Field); SAMPLER(sampler_Field);
     TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
     struct App {float4 pos:POSITION;float3 norm:NORMAL;float4 tangent:TANGENT;float4 color:COLOR;float2 uv:TEXCOORD0;};
     struct V {float4 clip:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;float3 n:TEXCOORD2;float4 t:TEXCOORD3;half4 c:COLOR;};
     V Vert(App a){
         V o;
         o.w=TransformObjectToWorld(a.pos.xyz);
         o.clip=TransformWorldToHClip(o.w);
         o.n=TransformObjectToWorldNormal(a.norm);
         o.t=float4(TransformObjectToWorldDir(a.tangent.xyz),a.tangent.w);
         o.c=half4(SRGBToLinear(a.color.rgb),a.color.a);
         o.uv=a.uv;
         return o;
     }
     float4 _PortHoles[12];
     half4 Frag(V i):SV_Target{
         if(i.w.z < -2 && i.w.y<.14){
             [unroll] for(int h=0;h<12;h++){
                 float2 delta=abs(i.w.xz-_PortHoles[h].xy);
                 clip(max(delta.x,delta.y)-1.014);
             }
         }
         // Shared planar mapping across all contiguous walks.
         if(abs(i.w.y)<.0001 && i.n.y>.999) i.uv=i.w.xz*.5;
         half4 lightmap=SAMPLE_TEXTURE2D(_Field,sampler_Field,(i.w.xz+float2(226,40))/float2(256,80));
         half4 surf=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,i.uv);
         half3 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
         half3 slow=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.yx*.227+float2(.137,.54)).rgb;
         half3 tint=i.c.rgb;
         half floorMask=1-smoothstep(.04,.13,abs(i.w.y));
         half stripe=step(.91h,i.c.a);
         if(i.c.a>.98h)return half4(tint*3.5h,1);
         half metal=saturate(i.c.a*1.14h)*(1-stripe);
         float3 bitan=cross(i.n,i.t.xyz)*i.t.w;
         half2 slopes=(surf.rg-.5)*2;
         float3 n=normalize(i.n+1.03*(i.t.xyz*slopes.x+bitan*slopes.y));
         half3 eye=GetWorldSpaceNormalizeViewDir(i.w);
         half weather=clamp((tex.r-.159)*4.9+(slow.r-.159)*3.45,-.49,.69);
                  float2 uvP=abs(frac(i.uv*.25)*2-1);
         half3 plate=SAMPLE_TEXTURE2D_GRAD(_Plate,sampler_BaseMap,uvP,ddx(i.uv)*.5,ddy(i.uv)*.5).rgb;
         half mask=floorMask*step(.98,i.n.y)*(1-stripe);
         half wear=dot(plate,half3(.25,.6,.15));
         tint*=lerp(1,clamp(.52+wear*4,.52,1.45),mask);
         metal=lerp(metal,.42+.25*plate.r,mask);
         n=normalize(n+mask*.12*float3(ddx(wear),0,ddy(wear)));
         half3 albedo=tint*clamp(.91h+weather,.4,1.5);
         half rough=clamp(surf.b+mask*(.08-wear)+.45h*(slow.r-.17h)+stripe*.18h,.19h,.92h);
         half ao=lerp(lightmap.a,1.0,saturate(i.w.y*.64))*surf.a;
         half depth=smoothstep(-3.4,.1,i.w.y);
         half3 pool=lightmap.rgb*4;
         half3 gloss=SAMPLE_TEXTURE2D(_Field,sampler_Field,(i.w.xz+float2(226,40)+reflect(-eye,n).xz*2.8)/float2(256,80)).rgb;
         half3 trimColor=SAMPLE_TEXTURE2D(_Trim,sampler_BaseMap,i.uv).rgb;
         half3 packed=LinearToSRGB(SAMPLE_TEXTURE2D(_Arm,sampler_BaseMap,i.uv).rgb);
         half2 detail=2*LinearToSRGB(SAMPLE_TEXTURE2D(_Norm,sampler_BaseMap,i.uv).rgb).rg-1;
         half wall=(1-floorMask)*(1-stripe);
         albedo=lerp(albedo,albedo*(.55+trimColor*2.8),wall);
         albedo=lerp(albedo,half3(.74,.87,1)*dot(albedo,half3(.28,.58,.14)),.43*(1-stripe));
         rough=lerp(rough,packed.g,wall*.72);
         metal=lerp(metal,packed.b,wall*.64);
         ao*=lerp(1,packed.r,wall);
         n=normalize(n+wall*(i.t.xyz*detail.x+bitan*detail.y));
         InputData d=(InputData)0;
         d.positionWS=i.w;d.viewDirectionWS=eye;d.normalWS=n;
         d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
         d.shadowCoord=TransformWorldToShadowCoord(i.w);d.shadowMask=1;
         d.bakedGI=half3(.37,.44,.53)+pool*.22;
         SurfaceData s=(SurfaceData)0;
         float2 grid=abs(frac((i.w.xz+float2(.32*i.w.z,0))/float2(15,12))-.5);
         half pane=(1-smoothstep(.32,.39,grid.x))*(1-smoothstep(.32,.39,grid.y));
         pane*=smoothstep(.006,.034,grid.x)*smoothstep(.009,.038,grid.y);
         albedo*=lerp(1.22,2.05,mask);
         float2 q=i.w.xz+float2(116,0);
         half press=1-smoothstep(18.35,22,abs(q.x));
         half concrete=(1-step(.001,abs(i.w.y)))*step(.98,i.n.y);
         half grime=SAMPLE_TEXTURE2D(_Grime,sampler_BaseMap,i.w.xz*.089+float2(.23,.61)).r;
         half stain=SAMPLE_TEXTURE2D(_Grime,sampler_BaseMap,i.w.zx*.196+float2(.51,.21)).r;
         half grit=LinearToSRGB(SAMPLE_TEXTURE2D(_Abrasion,sampler_BaseMap,i.w.xz*.26).rgb).g;
         half asphalt=SAMPLE_TEXTURE2D(_Runway,sampler_BaseMap,i.w.xz*.131).r;
         half oil=(1-smoothstep(.076,.218,grime*.8+stain*.2))*concrete;
         half2 wornUv=float2(i.w.x*.33,i.w.z*.06);
         half scratches=SAMPLE_TEXTURE2D(_Grime,sampler_BaseMap,wornUv).r;
         half distress=saturate((stain*.64+grime*.19+scratches*.17-.106)*5.85);
         float dist=max(abs(q.x)-16.6,abs(q.y-.5)-7.31);
         half padZone=smoothstep(-.03,.035,dist)*press*concrete;
         half border=(1-smoothstep(.245,.282,abs(dist)))*press*concrete;
         half caution=smoothstep(.4,.46,frac((q.x+q.y*.91)*1.17));
         half rimPaint=(1-smoothstep(.045,.078,abs(dist+.51)))*press*concrete;
         albedo=lerp(albedo,albedo*half3(.225,.34,.41)+asphalt*half3(.45,.6,.72),padZone*.93);
         rough=lerp(rough,.42+.37*grit,padZone);
         albedo=lerp(albedo,lerp(half3(.026,.036,.049),half3(.64,.33,.032),caution),border*(.25+.60*distress));
         albedo=lerp(albedo,half3(.87,.51,.051),rimPaint*distress);
         albedo*=1-oil*.68;
         rough=lerp(rough,.103+.08*grit,oil);
         metal=lerp(metal,.18,oil);
         float x=i.w.x;
         float zone=step(-186,x)+step(-138,x)+step(-94,x)+step(-46,x)+step(-22,x);
         float cx=x<-186?-210:x<-138?-178:x<-94?-121.2:x<-46?-86:x<-22?-37:-9;
         float2 labelUV=(i.w.xz-float2(cx,zone==2?4.92:zone==4?-2.38:zone==0?-3.59:-4.32))/(zone==2?float2(12,2.05):float2(10,1.64))+.5;
         float2 atlasUV=float2(saturate(labelUV.x),(5-zone+saturate(labelUV.y))/6);
         half label=SAMPLE_TEXTURE2D(_PressStencil,sampler_BaseMap,atlasUV).r*concrete*distress*.60*step(max(abs(labelUV.x-.5),abs(labelUV.y-.5)),.495);
         albedo=lerp(albedo,half3(.52,.54,.51),label);
         metal*=1-label;
         s.albedo=albedo;
         s.alpha=1;s.metallic=metal;s.smoothness=1-rough;s.occlusion=ao;s.normalTS=half3(0,0,1);
         s.emission=(albedo*pool*.24+gloss*(1-rough)*(.18+floorMask*.43)*max(n.y,0)+stripe*tint*.16)*ao;
         half3 c=UniversalFragmentPBR(d,s).rgb;
         // Spot contribution also in forward renderers with per-vertex lights
         #ifdef _ADDITIONAL_LIGHTS_VERTEX
         c+=VertexLighting(i.w,n)*albedo;
         #endif
         half outside=1-saturate(floorMask+.22*stripe);
         c+=ao*min(3,SAMPLE_TEXTURECUBE_LOD(_Shop,sampler_Shop,reflect(-eye,n),rough*6).rgb)*lerp(.03,albedo,metal)*.45;
         c+=albedo*half3(1.1,1.07,.97)*pane*ao*saturate(n.y)*GetMainLight(d.shadowCoord).shadowAttenuation;
         c+=half3(.013,.021,.035)*ao;
         c+=half3(.09,.13,.17)*pow(saturate(dot(n,normalize(float3(.24,.93,-.31)))),28)*floorMask*step(.002,i.w.y)*step(i.w.y,.011);
         c+=oil*half3(.044,.084,.153)*(.42+pane);
         half shade=GetMainLight(d.shadowCoord).shadowAttenuation;
         c*=lerp(.56,1.0,shade);
         float2 slat=float2(q.x-.53*q.y,q.y+.53*q.x);
         half truss=(1-smoothstep(.46,.64,abs(abs(slat.x+3.6)-6.7)))*.44;
         truss+=.31*(1-smoothstep(.08,.21,abs(frac(slat.y*.127)-.5)))*(1-smoothstep(6.24,6.86,abs(slat.x+3.6)));
         c*=1-truss*press*concrete;
         c*=1-.042*press*concrete;
         float3 bayLeft=i.w-float3(-120.55,2.6,9.38);
         float3 bayRight=i.w-float3(-111.45,2.6,9.38);
         half3 reflectors=half3(.035,.41,.77)*exp2(-.23*dot(bayLeft,bayLeft))+half3(.92,.375,.028)*exp2(-.23*dot(bayRight,bayRight));
         c+=reflectors*(.71+oil*.55)*ao;
         float2 pos=i.w.xz;
         if(mask>.5){
             float station=abs(pos.y);
             half rails=(1-smoothstep(.04,.085,abs(station-3.21)))*step(.17,frac(pos.x*.18));
             half bay=(1-smoothstep(.032,.065,abs(station-3.45)));
             half ring=(1-smoothstep(.042,.098,abs(length(pos)-8.72)));
             half pad=smoothstep(-48,-44,pos.x)*(1-smoothstep(-24,-20,pos.x));
             c=lerp(c,c*half3(.73,1.04,1.11)+half3(.038,.05,.047),pad);
             c=lerp(c,half3(.79,.52,.08),saturate((rails*.68+bay*.55)*step(pos.x,-22)*(1-press)+ring*.85));
         }
         c+=half3(.18,.095,.025)*saturate(1.4*weather+.08)*floorMask*lightmap.r;
         // Local specular kick also works on large faces with vertex lighting.
         if(_S02Tint.a>.5){
             for(int j=0;j<12;j++){
                 float3 ray=_S02Flash[j].xyz-i.w;
                 float d2=dot(ray,ray);
                 float envelope=_S02Flash[j].w*saturate(1-d2*.022);
                 float3 L=normalize(ray+.0001);
                 float glossy=pow(saturate(dot(n,normalize(L+eye))),19);
                 c+=_S02Tint.rgb*envelope*(.19+2.8*glossy)*saturate(dot(n,L))/(1+.18*d2);
             }
         }
         c+=half3(.004,.009,.017)*(1-depth);
         return half4(min(.94,c/(1+.69*max(c.r,max(c.g,c.b))))*(.24+.76*depth)*(.42+.58*ao),1);
     }
     ENDHLSL
   }
   UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}


