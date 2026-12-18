Shader "NightShift/ZenithMembrane"
{
 Properties {
 _BaseMap("Tint",2D)="white"{} _Norm("Normals",2D)="gray"{} _Arm("Packed",2D)="white"{}
 _Opacity("Opacity",Float)=0.63 _Radiance("Core",Float)=0.46 _Flash("Hit",Float)=0
 }
 SubShader{
 Tags{"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Pass{
 Tags{"LightMode"="UniversalForward"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Back
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma target 3.5
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);TEXTURE2D(_Arm);TEXTURE2D(_Norm);SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 float _Opacity,_Radiance,_Flash;
 CBUFFER_END
 struct V{float4 pos:POSITION; float2 uv:TEXCOORD0;float3 normal:NORMAL;float4 tangent:TANGENT;};
 struct O{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float2 uv:TEXCOORD1;half3 n:TEXCOORD2;half4 t:TEXCOORD3;};
 O Vert(V i){
 O o;o.ws=TransformObjectToWorld(i.pos.xyz);o.pos=TransformWorldToHClip(o.ws);
 o.n=TransformObjectToWorldNormal(i.normal);o.t=half4(TransformObjectToWorldDir(i.tangent.xyz),i.tangent.w*GetOddNegativeScale());o.uv=i.uv;return o;}
 half4 Frag(O i):SV_Target{
 half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
 half3 arm=LinearToSRGB(SAMPLE_TEXTURE2D(_Arm,sampler_BaseMap,i.uv).rgb);
 half3 bump=LinearToSRGB(SAMPLE_TEXTURE2D(_Norm,sampler_BaseMap,i.uv).rgb)*2-1;
 half3 n=normalize(i.n*bump.z+i.t.xyz*bump.x+cross(i.n,i.t.xyz)*i.t.w*bump.y);
 half3 v=GetWorldSpaceNormalizeViewDir(i.ws);
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
 half f=pow(1-saturate(dot(n,v)),3);
 half3 reflection=GlossyEnvironmentReflection(reflect(-v,n),arm.g,arm.r);
 half sparkle=pow(saturate(dot(normalize(sun.direction+v),n)),min(180.,2./max(.01,arm.g*arm.g)));
 half3 lit=albedo*(SampleSH(n)*.53+sun.color*sun.shadowAttenuation*(.18+.52*saturate(dot(n,sun.direction)))+_Radiance);
 lit+=GlossyEnvironmentReflection(refract(-v,n,.754),arm.g,arm.r)*.19;
 lit+=reflection*(.14+arm.b*.36+f*.8)+sun.color*sparkle*.52+f*lerp(half3(.37,.27,.11),half3(.19,.79,1),saturate(_Radiance*3));
 return half4(lit+_Flash*.68,saturate(_Opacity+f*.41+sparkle*.1));}
 ENDHLSL
 }
 }
}
