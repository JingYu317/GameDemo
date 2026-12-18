Shader "NightShift/Hot Scale"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 tint:COLOR; };
            V vert(float3 p:POSITION,float4 uv:TEXCOORD0,half4 tint:COLOR)
            {
                V o; o.pos=TransformObjectToHClip(p);o.uv=uv;o.tint=tint;return o;
            }
            float hash(float2 p)
            {
                float3 h=frac(p.xyx*float3(.1031,.11369,.13787));
                h+=dot(h,h.yzx+19.19);
                return frac((h.x+h.y)*h.z);
            }
            float noise(float2 p)
            {
                float2 c=floor(p),f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);
            }
            half4 frag(V i):SV_Target
            {
                float2 p=i.uv.xy;
                float r=length(p), t=i.uv.w;
                half4 c=i.tint;
                if(i.uv.z<.5)
                {
                    float band=saturate(1-abs(p.y));
                    float along=saturate(1-p.x*p.x);
                    float hot=band*band*along;
                    return half4(c.rgb*c.a*hot*(.65+2.1*hot),0);
                }
                if(i.uv.z<1.5)
                {
                    float a=atan2(p.y,p.x);
                    float2 d=p/max(.002,r);
                    float n=noise(d*8)+.45*noise(d*23);
                    float teeth=noise(d*38+float2(t*.3,0));
                    float radius=.87-.19*n;
                    float ring=abs(r-radius);
                    float front=exp2(-ring*45)*(.2+teeth)*saturate(1.7-n);
                    float rays=pow(saturate(teeth),5)*smoothstep(.09,.44,r)*(1-smoothstep(radius,.98,r));
                    float sear=exp2(-abs(r-.33)*10)*noise(p*12);
                    float shadow=(1-smoothstep(.06,.76,r+.11*n))*.48;
                    return half4(c.rgb*c.a*(front+2*rays+.45*sear),c.a*shadow);
                }
                if(i.uv.z<2.5)
                {
                    float2 q=p*2.75+float2(t,-1.65*t);
                    float n=noise(q+noise(q*1.7+t)*1.36)*.62+noise(q*3.4)*.28+noise(q*7.6)*.10;
                    float a=smoothstep(.1,.76,n+.39-r*.84)*c.a*(1-smoothstep(.69,1,r));
                    half3 gas=c.rgb*(.44+n)+half3(1.37,.23,.028)*pow(1-t,4);
                    return half4(gas*a,a);
                }
                float fire=exp2(-r*r*12)+.38*exp2(-abs(p.y)*24-abs(p.x)*3);
                return half4(c.rgb*c.a*fire*(1-smoothstep(.72,1,r)),0);
            }
            ENDHLSL
        }
    }
}
