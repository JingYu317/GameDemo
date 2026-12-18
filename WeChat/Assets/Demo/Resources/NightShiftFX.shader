Shader "NightShift/ImpactParticles"
{
    Properties
    {
        [NoScaleOffset] _FxAtlas ("Effect masks", 2D) = "white" {}
        _Mode ("Particle or contact profile", Float) = 0
        _Brightness ("Energy", Float) = 1
        _Tint ("Cable or optical volume", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination Blend", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "IndustrialParticles"
            Blend [_SrcBlend] [_DstBlend]
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FoundryFxAtlas.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
                float _Mode;
                float _Brightness;
                half4 _Tint;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv.xy;
                half4 ink = input.color;
                half shape;
                half3 rgb = ink.rgb;
                if (_Mode < .5)
                {
                    half3 flame = FoundryInk(0, uv);
                    shape = flame.r;
                    rgb = lerp(rgb * .60, min(rgb * 1.22 + .10, 3), flame.g);
                }
                else if (_Mode < 1.5)
                {
                    half ends = smoothstep(0, .12, uv.x) * (1 - smoothstep(.89, 1, uv.x));
                    float drift = uv.x * 3.7 - _Time.y * 3.15;
                    float center = .5 + .19 * sin(drift * 5.51) + .07 * cos(drift * 10.9);
                    half3 lobe = FoundryInk(9, float2(frac(drift), (uv.y - center) * 1.18 + .5));
                    half bleed = (1 - smoothstep(.15, .5, abs(uv.y - .5))) * .085;
                    shape = ends * (lobe.r * .81 + bleed);
                    ink = _Tint;
                    rgb = ink.rgb * (.43 + lobe.g * .91);
                }
                else if (_Mode < 2.5)
                {
                    float age = saturate(input.uv.z) * 2.999;
                    half3 smoke = lerp(FoundryInk(4 + floor(age), uv), FoundryInk(5 + floor(age), uv), frac(age));
                    shape = smoke.r;
                    Light mainLight = GetMainLight();
                    rgb *= (.42 + smoke.g * .70) * (.83 + mainLight.color * .17);
                }
                else if (_Mode < 3.5)
                {
                    shape = 1;
                    Light mainLight = GetMainLight();
                    half facet = .36 + .64 * saturate(dot(normalize(input.normalWS), mainLight.direction));
                    half3 steel = FoundryInk(3, uv);
                    rgb *= facet * (.76 + steel.g * .40);
                }
                else if (_Mode < 4.5)
                {
                    float2 p = uv * 2 - 1;
                    float r = length(p);
                    float angle = atan2(p.y, p.x);
                    half3 roll = FoundryInk(8, float2(frac(angle * .63662 + .5), r));
                    half edge = smoothstep(.28, .77, r) * (1 - smoothstep(.91, 1, r));
                    shape = edge * (.21 + .79 * roll.r);
                    rgb *= .40 + roll.g * .9;
                }
                else if (_Mode < 5.5)
                {
                    float2 p = uv * 2 - 1;
                    return half4(.016, .026, .029, .33 * (1 - smoothstep(.04, .98, dot(p, p))));
                }
                else if (_Mode < 6.5)
                {
                    Light light = GetMainLight();
                    half twist = .5 + .5 * cos((uv.x * 9 + uv.y * 3) * 6.283185);
                    half braid = smoothstep(.11, .8, twist);
                    half n = saturate(dot(normalize(input.normalWS), light.direction));
                    half3 sleeve = lerp(half3(.076, .095, .098), half3(.22,.26,.25), braid);
                    return half4(sleeve * (.62 + n * .88) + _Tint.rgb * (.043 + .12 * braid * n), _Tint.a);
                }
                else
                {
                    half3 hot = FoundryInk(_Mode < 7.5 ? 1 : 2, uv);
                    shape = hot.r;
                    rgb = lerp(rgb * .72, rgb * 1.13 + .12, hot.g);
                }
                return half4(rgb * _Brightness, ink.a * shape);
            }
            ENDHLSL
        }
    }
}
