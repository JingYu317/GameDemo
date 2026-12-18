Shader "NightShift/ShearProp"
{
 Properties{ _BaseColor("Damage tint",Color)=(0,0,0,1) _SteelMantis("Mantis",Float)=0  _Sensor("Lens",Vector)=(0,0,0,0)  _Flash("Hit",Float)=0  _Robot("Coated",Float)=0 _Charge("Power",Float)=0 _Dye("Paint",Color)=(1,1,1,1)  _Projected("World steel",Float)=0  _Trim("Trim",2D)="white"{} _Arm("AO rough metal",2D)="white"{} _Norm("GL",2D)="gray"{}  _Plate("Tread",2D)="white"{}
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
     TEXTURE2D(_Field); SAMPLER(sampler_Field);
     TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
     half4 _BaseColor;float _SteelMantis,_S02Heat;float4 _Sensor; float _Flash,_Projected,_Robot,_Charge; half4 _Dye; struct App {float4 pos:POSITION;float3 norm:NORMAL;float4 tangent:TANGENT;float4 color:COLOR;float2 uv:TEXCOORD0;};
     struct V {float4 clip:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;float3 n:TEXCOORD2;float4 t:TEXCOORD3;half4 c:COLOR;};
     V Vert(App a){
         V o;
         o.w=TransformObjectToWorld(a.pos.xyz);
         o.clip=TransformWorldToHClip(o.w);
         o.n=TransformObjectToWorldNormal(a.norm);
         o.t=float4(TransformObjectToWorldDir(a.tangent.xyz),a.tangent.w);
         o.c=half4(a.color.rgb,a.color.a);
         o.uv=a.uv;
         return o;
     }
     half4 Frag(V i):SV_Target{

                  if(_Projected>.5){
            float3 an=abs(i.n);
            i.uv=(an.y>max(an.x,an.z)?i.w.xz:(an.x>an.z?i.w.zy:i.w.xy))*.34;
         }
         half4 diffuse=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
         half3 arm=LinearToSRGB(SAMPLE_TEXTURE2D(_Arm,sampler_BaseMap,i.uv).rgb);
         half3 bump=LinearToSRGB(SAMPLE_TEXTURE2D(_Norm,sampler_BaseMap,i.uv).rgb)*2-1;
         float3 n=normalize(i.n*max(.25,bump.z)+(i.t.xyz*bump.x+cross(i.n,i.t.xyz)*i.t.w*bump.y)*lerp(.92,.58,_Robot));
         InputData d=(InputData)0;
         d.positionWS=i.w;d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.w);
         d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
         d.shadowCoord=TransformWorldToShadowCoord(i.w);d.shadowMask=1;
         d.normalWS=n; d.bakedGI=half3(.37,.44,.53)*(.82+.23*n.y);
         SurfaceData f=(SurfaceData)0;
         f.albedo=lerp(diffuse.rgb,dot(diffuse.rgb,half3(.28,.58,.14)).xxx,.43);
         f.alpha=1; f.smoothness=clamp(1-arm.g,.14,.81);f.metallic=saturate(arm.b*.94);f.occlusion=arm.r;f.normalTS=half3(0,0,1);
         if(_Robot>.5){
            half3 grain=SAMPLE_TEXTURE2D(_Trim,sampler_BaseMap,i.uv*3.4).rgb;
            half wear=saturate(dot(grain,half3(.3,.5,.2))*2.6);
            f.albedo=lerp(diffuse.rgb*(.77+wear*.65),grain,.043+.19*smoothstep(.43,.71,grain.r));
            f.metallic=lerp(.29,.76,arm.b);
            f.smoothness=clamp(.89-arm.g*.74+wear*.11,.32,.71);
            half optic=saturate(max(diffuse.r-max(diffuse.g,diffuse.b)*1.6,min(diffuse.b,diffuse.g)-diffuse.r)*1.8-.29);
            float2 lensUV=float2(abs(i.c.x-.5)-_Sensor.x,i.c.y-_Sensor.y);
            lensUV.x*=_Sensor.x>0?1:.36;
            half lens=(1-smoothstep(_Sensor.w*.61,_Sensor.w,length(lensUV)))*step(_Sensor.z,i.c.z);
            f.emission=lens*lerp(half3(.04,2.35,3.95),half3(4.5,.54,.015),saturate(_Charge))*(1+_Charge)+diffuse.rgb*optic*(1.65+_Charge*4.3)+half3(1,.34,.035)*_Charge*.13;
         }else f.albedo*=_Dye.rgb;
         if(_SteelMantis>.5){f.albedo=diffuse.rgb;f.metallic=arm.b;f.smoothness=clamp(1-arm.g,.17,.5+.21*arm.b);if(_SteelMantis>2)f.emission=diffuse.rgb*_SteelMantis;}
         half3 c=UniversalFragmentPBR(d,f).rgb;
         #ifdef _ADDITIONAL_LIGHTS_VERTEX
         c+=VertexLighting(i.w,n)*f.albedo;
         #endif
                  float3 env=reflect(-d.viewDirectionWS,n);
         half top=saturate(dot(n,normalize(float3(-.5,.85,-.33))));
         half edge=saturate(dot(n,normalize(float3(.65,.12,.74))));
         half3 studio=half3(.62,.78,.94)*saturate(env.y*.58+.46)+half3(1,.77,.41)*pow(saturate(env.x*.5+.5),9);
         studio+=min(3,SAMPLE_TEXTURECUBE_LOD(_Shop,sampler_Shop,env,arm.g*6).rgb)*.45;
         c+=arm.r*(f.albedo*(.09+top*.21+edge*.2)+studio*lerp(.032,f.albedo,arm.b)*(.6+f.smoothness));
         half rim=pow(1-saturate(dot(n,d.viewDirectionWS)),3);
         half sheen=pow(saturate(dot(n,normalize(float3(.42,.79,-.46)))),18);
         half key=saturate(dot(n,normalize(float3(-.55,.73,-.39))));
         c*=.72+.44*key;
         c+=(rim*.24+sheen*.14)*half3(.71,.87,1)*arm.r;
         c+=f.albedo*half3(.16,.22,.27);
         float3 bayLeft=i.w-float3(-120.55,2.6,9.38);
         float3 bayRight=i.w-float3(-111.45,2.6,9.38);
         half3 reflectors=half3(.035,.41,.77)*exp2(-.23*dot(bayLeft,bayLeft))+half3(.92,.375,.028)*exp2(-.23*dot(bayRight,bayRight));
         c+=reflectors*(.41+f.albedo+rim)*arm.r*(1-saturate(_Robot));
         // Local specular kick also works on large faces with vertex lighting.
         if(_S02Tint.a>.5){
             for(int j=0;j<12;j++){
                 float3 ray=_S02Flash[j].xyz-i.w;
                 float d2=dot(ray,ray);
                 float envelope=_S02Flash[j].w*saturate(1-d2*.022);
                 float3 L=normalize(ray+.0001);
                 float glossy=pow(saturate(dot(n,normalize(L+d.viewDirectionWS))),19);
                 c+=_S02Tint.rgb*envelope*(.19+2.8*glossy)*saturate(dot(n,L))/(1+.18*d2);
             }
         }
         if(_SteelMantis>.5){
            c+=_BaseColor.rgb*(.77+.35*key);
            float seam=saturate((.8-arm.r)*3.4)+rim*.13;
            if(_S02Heat>=2)c+=half3(2.4,.093,.013)*seam*(.61+.26*sin(_Time.y*9+i.w.y*2));
            if(_SteelMantis>2&&_S02Heat>0)c=lerp(c,_S02Heat<1.5?half3(.18,2,5):_S02Heat<2.5?half3(5,.83,.07):half3(.58,2.8,5),.84);
         }
         c+=half3(.62,.82,1.06)*saturate(_Flash)*(.38+.77*key+rim);return half4(min(c,min(.94+f.emission,4.5))*lerp(_Robot>.5?.8:.62,1,saturate(i.w.y*1.5)),1);
     }
     ENDHLSL
   }
   UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}




