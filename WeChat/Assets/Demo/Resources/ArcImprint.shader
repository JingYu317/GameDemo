Shader "NightShift/ArcImprint"
{
    Properties { [NoScaleOffset] _FxAtlas("Effect masks", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-3" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FoundryFxAtlas.hlsl"
            struct In {float3 p:POSITION; float2 uv:TEXCOORD0; half4 c:COLOR;};
            struct Out {float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 c:COLOR;};
            Out Vert(In i) { Out o; o.p=TransformObjectToHClip(i.p); o.uv=i.uv; o.c=i.c; return o; }
            half4 Frag(Out i):SV_Target
            {
                half3 billow = FoundryInk(8, i.uv);
                half3 grain = FoundryInk(11, frac(i.uv * 1.7));
                half2 p = i.uv * 2 - 1;
                half rim = 1 - smoothstep(.49, .97, dot(p, p));
                half intensity = .27 + grain.r * .61;
                half3 surface = i.c.rgb * (.50 + billow.g * .58 + grain.g * .18);
                return half4(surface, i.c.a * rim * billow.r * intensity);
            }
            ENDHLSL
        }
    }
}
