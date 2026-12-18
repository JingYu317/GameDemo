Shader "NightShift/FoundryDischarge"
{
 SubShader {
 Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8"}
 Pass { ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float4 tint:COLOR;};
 V vert(float4 p:POSITION,float4 c:COLOR){
    V o;o.w=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.w);o.tint=c;return o;
 }
 float hash(float2 p){
    float3 v=frac(p.xyx*.1031);v+=dot(v,v.yzx+33.33);return frac((v.x+v.y)*v.z);
 }
 float noise(float2 p){
    float2 b=floor(p),u=frac(p);u=u*u*(3-2*u);
    return lerp(lerp(hash(b),hash(b+float2(1,0)),u.x),lerp(hash(b+float2(0,1)),hash(b+1),u.x),u.y);
 }
 half4 frag(V i):SV_Target{
    float2 uv=i.w.xz+i.w.y*float2(.41,1);
    float n=noise(uv*3-_Time.y*1.8)*.54+noise(uv*8+_Time.y*3)*.32+noise(uv*22)*.14;
    float a=saturate(i.tint.a);
    float3 c=i.tint.rgb;
    float peak=max(c.r,max(c.g,c.b));
    // Keep the edges and the escape channel legible throughout the wind-up.
    if(i.w.y<.125){
       float stripe=smoothstep(.44,.53,frac(dot(uv,float2(.72,.4))-_Time.y*.69));
       float rim=smoothstep(.57,.93,a);
       float gain=lerp(.54+.48*stripe+.45*n,1.28,rim);
       return half4(c*gain,a*lerp(.38+.36*n+.24*stripe,1,rim));
    }
    if(peak<.46)return half4(c*(.74+.5*n),a);
    float3 hue=c/max(.01,peak);
    float e=saturate(.22*peak+.29*a+.83*n-.25);
    float3 glow=lerp(.021*hue,hue*1.65,smoothstep(.18,.77,e));
    glow=lerp(glow,4.7,smoothstep(.9,1,e));
    float erode=smoothstep(.31,.63,n+.48*a);
    return half4(glow,erode*a*(.39+.44*n));
 }
 ENDHLSL
 }
 }
}
