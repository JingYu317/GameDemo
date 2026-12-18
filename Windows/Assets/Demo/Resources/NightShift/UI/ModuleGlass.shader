Shader "NightShift/UI/ModuleGlass" {
 SubShader { Tags {"RenderPipeline"="UniversalPipeline"}
 Pass { ZWrite Off ZTest Always Cull Off
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
 float4 _Pixel,_StepY;
 half3 tap(float2 uv){return SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv).rgb;}
 half4 Frag(Varyings i):SV_Target{
   float2 p=i.texcoord;
   float2 s=1.7/_ScreenParams.xy;
   half3 c=4*tap(p)+2*(tap(p+s*float2(1,0))+tap(p-s*float2(1,0))+tap(p+s*float2(0,1))+tap(p-s*float2(0,1)));
   c+=tap(p+s)+tap(p-s)+tap(p+float2(s.x,-s.y))+tap(p+float2(-s.x,s.y));
   return half4(c*(1-.85*dot(p-.5,p-.5))/16,1);
 }
 ENDHLSL
 }
 }
}