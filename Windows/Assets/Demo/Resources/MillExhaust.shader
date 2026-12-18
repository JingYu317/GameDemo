Shader "NightShift/Mill Exhaust"
{
    Properties { [NoScaleOffset] _FxAtlas("Effect masks", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+16" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FoundryFxAtlas.hlsl"
            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings v) : SV_Target
            {
                float2 p = 2 * v.uv - 1;
                half density = FoundryInk(8, v.uv).r;
                half edge = 1 - smoothstep(.2, .98, length(p) + (1 - density) * .21);
                return half4(v.color.rgb * (.67h + .33h * density), v.color.a * edge * density);
            }
            ENDHLSL
        }
    }
}
