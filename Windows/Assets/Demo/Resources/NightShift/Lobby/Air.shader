Shader "NightShift/Lobby/Air"{
 SubShader{
 Tags {"Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline"}
 Pass {
 ZTest Always ZWrite Off Cull Off Blend One OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 float4 vert(float4 p:POSITION):SV_POSITION{return float4(p.xy*2,0,1);}
 float3 pointAt(float2 uv){return ComputeWorldSpacePosition(uv,SampleSceneDepth(uv),UNITY_MATRIX_I_VP);}
 half4 frag(float4 clip:SV_POSITION):SV_Target{
 float2 uv=clip.xy/_ScaledScreenParams.xy;
 float3 world=pointAt(uv);
 float3 v=world-_WorldSpaceCameraPos;float dist=length(v);
 float3 n=normalize(cross(ddy(world),ddx(world)));if(dot(n,v)>0)n=-n;
 float ao=0;
 float2 axis=float2(.872,.489);
 [unroll]for(int k=0;k<24;k++){
 float2 delta=axis*float2(.5625,1)*(.013+.011*k)/max(1,dist);
 float3 d=pointAt(uv+delta)-world;
 float len=max(.0001,length(d));
 ao+=saturate((dot(n,d)-.003)/len-.074)*saturate(1-len*2.3);
 axis=mul(float2x2(-.737,-.676,.676,-.737),axis);
 }
 float haze=0;
 float3 a=_WorldSpaceCameraPos-float3(240,0,140);
 float jitter=frac(52.982*frac(dot(clip.xy,float2(.06711,.005837))));
 [unroll]for(int t=0;t<24;t++){
 float3 p=a+v*((t+jitter)/24);
 float2 w=p.zy+float2(-.46,.948)*(5-p.x);
 float mask=smoothstep(4,4.36,w.y)*(1-smoothstep(5.91,6.23,w.y));
 float rays=0;
 [unroll]for(int j=0;j<4;j++){
    float a=(w.x-1.21-2.47*j)/(.41+.11*j);
    rays+=exp(-a*a);
 }
 haze+=mask*rays*smoothstep(-2,2,p.z);
 }
 haze*=min(dist,21)*.00034;
 return half4(half3(1,.91,.74)*haze,saturate(.094*ao+haze*.63));}
 ENDHLSL
 }
 }
}
