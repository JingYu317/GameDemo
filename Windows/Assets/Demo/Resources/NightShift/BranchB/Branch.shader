Shader "NightShift/BranchB"
{
 Properties{ _Plate("Tread",2D)="white"{}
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
     #pragma fragment Frag
     #pragma target 3.5
     #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
     #pragma multi_compile_fragment _ _SHADOWS_SOFT
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
     TEXTURE2D(_Plate); TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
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
     half4 Frag(V i):SV_Target{
         half4 lightmap=SAMPLE_TEXTURE2D(_Field,sampler_Field,(i.w.xz+float2(69,24))/float2(96,48));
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
         half3 plate=SAMPLE_TEXTURE2D(_Plate,sampler_BaseMap,uvP).rgb;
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
         half3 gloss=SAMPLE_TEXTURE2D(_Field,sampler_Field,(i.w.xz+float2(69,24)+reflect(-eye,n).xz*2.8)/float2(96,48)).rgb;
         InputData d=(InputData)0;
         d.positionWS=i.w;d.viewDirectionWS=eye;d.normalWS=n;
         d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
         d.shadowCoord=TransformWorldToShadowCoord(i.w);d.shadowMask=1;
         d.bakedGI=half3(.18,.28,.43)+pool*.48;
         SurfaceData s=(SurfaceData)0;
         s.albedo=albedo;
         s.alpha=1;s.metallic=metal;s.smoothness=1-rough;s.occlusion=ao;s.normalTS=half3(0,0,1);
         s.emission=(albedo*pool*.51+gloss*(1-rough)*(.18+floorMask*.43)*max(n.y,0)+stripe*tint*.16)*ao;
         half3 c=UniversalFragmentPBR(d,s).rgb;
         half outside=1-saturate(floorMask+.22*stripe);
         c*=lerp(half3(.85,.91,1.0),half3(.57,.62,.72),outside);
         c+=half3(.18,.095,.025)*saturate(1.4*weather+.08)*floorMask*lightmap.r;
         c+=half3(.004,.009,.017)*(1-depth);
         return half4(c*(.24+.76*depth)*(.42+.58*ao),1);
     }
     ENDHLSL
   }
   UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}

