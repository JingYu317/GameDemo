Shader "NightShift/Lobby/Clarity" {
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
   half3 c=tap(p),a=tap(p+_Pixel.xy),b=tap(p-_Pixel.xy),d=tap(p+_StepY.xy),e=tap(p-_StepY.xy);
   half3 lo=min(c,min(min(a,b),min(d,e))), hi=max(c,max(max(a,b),max(d,e)));
   half3 amp=sqrt(saturate(min(lo,1-hi)/max(hi,.001)));
   half3 w=-amp/(8-3*.30);
   return half4(clamp((c+w*(a+b+d+e))/(1+4*w),lo-.023,hi+.023),1);
 }
 ENDHLSL
 }
 }
}
