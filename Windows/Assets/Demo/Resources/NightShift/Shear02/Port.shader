Shader "NightShift/Shear02/Port"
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
 if(_Body<0)return half4(.0012,.0015,.0021,1);
 half3 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
 half3 arm=SAMPLE_TEXTURE2D(_Arm,sampler_BaseMap,i.uv).rgb;
 half3 bump=SAMPLE_TEXTURE2D(_Norm,sampler_BaseMap,i.uv).rgb*2-1;
 half3 n=normalize(i.n*bump.z+.59*(i.t.xyz*bump.x+cross(i.n,i.t.xyz)*i.t.w*bump.y));
 Light main=GetMainLight(TransformWorldToShadowCoord(i.w));
 InputData d=(InputData)0;
 d.positionWS=i.w;d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.w);d.normalWS=n;
 d.shadowCoord=TransformWorldToShadowCoord(i.w);d.shadowMask=1;d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
 d.bakedGI=.39*lerp(half3(.384,.407,.467),half3(.84,.945,1.04),n.y*.5+.5);
 SurfaceData f=(SurfaceData)0;
 f.albedo=paint;f.smoothness=clamp(1-arm.g,.12,.89);f.metallic=arm.b;f.occlusion=1;f.alpha=1;f.normalTS=half3(0,0,1);
 half3 c=UniversalFragmentPBR(d,f).rgb;
 float3 v=d.viewDirectionWS;
 float3 ref=reflect(-v,n);
 float env=.21+.43*saturate(ref.y+.43)+1.1*smoothstep(.33,.42,ref.y)*(1-smoothstep(.61,.66,ref.y));
 c+=paint*env*arm.b*(1-arm.g*.54);
 float3 local=mul(unity_WorldToObject,float4(i.w,1)).xyz;
 if(_Body>0)return half4(min(c,.79)+half3(.08,.13,.14)*pow(1-saturate(dot(n,v)),4),1);
 float depth=max(local.z*.68,-local.y*.91);
 float fog=smoothstep(.1,1.22,depth);
 c=lerp(c,half3(.0012,.0015,.0021),fog);
 return half4(c+half3(1,.085,.008)*_Glow,1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
