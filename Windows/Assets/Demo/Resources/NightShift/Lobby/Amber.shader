Shader "NightShift/Lobby/Amber" {
 Properties{_BaseMap("Paint",2D)="white"{} _Norm("Detail",2D)="bump"{} _Arm("Packed",2D)="white"{} _Body("Body",Float)=0 _Glow("Glow",Float)=0}
 SubShader{
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Pass{
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;};
 V vert(float3 p:POSITION,float3 n:NORMAL){
 V o;o.w=TransformObjectToWorld(p);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(n);return o;}
 half4 frag(V i):SV_Target{
 half3 n=normalize(i.n),v=GetWorldSpaceNormalizeViewDir(i.w);
 half f=pow(1-saturate(dot(n,v)),3);
 half gloss=pow(saturate(dot(reflect(-v,n),normalize(float3(1,.33,-.41)))),22);
 return half4(half3(.97,.232,.016)+f*.62+gloss*1.6,.33+.56*f);}
 ENDHLSL
 }
 }
}
