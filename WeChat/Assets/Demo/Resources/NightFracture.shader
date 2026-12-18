Shader "NightShift/HotFracture"
{
    Properties
    {
        [NoScaleOffset] _FxAtlas("Effect masks", 2D) = "white" {}
        _Age("Age", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FoundryFxAtlas.hlsl"
            float _Age;
            struct Attributes { float3 position : POSITION; float2 uv : TEXCOORD0; float2 film : TEXCOORD1; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 film : TEXCOORD1; half4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position);
                o.uv = v.uv;
                o.film = v.film;
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Age - i.film.x;
                half reveal = smoothstep(0, .10, t);
                half life = 1 - smoothstep(.095, .69, t);
                float2 uv = (i.uv - .5) * lerp(1.39, 1, saturate(t * 2)) + .5;
                half3 ash = FoundryInk(i.film.y, uv);
                half flash = exp(-max(0,t)*9.0);
                half3 color = lerp(i.color.rgb * (.37 + ash.b * .37), i.color.rgb * 1.45 + .09, flash * ash.g);
                return half4(color, reveal * life * ash.r * .79 * i.color.a);
            }
            ENDHLSL
        }
    }
}
