Shader "NightShift/Dispatch Surface"
{
    Properties
    {
        _BaseColor("Paint", Color) = (0.5, 0.5, 0.5, 1)
        _Breach("Pressure seal failure", Range(0,1)) = 0
        _Metallic("Metallic", Range(0, 1)) = 0.2
        _Smoothness("Smoothness", Range(0, 1)) = 0.4
        _Wear("Weathering", Range(0, 1)) = 0.6
        _MachineFinish("Object-space finish", Range(0, 1)) = 0
        _SurfaceGrain("Surface grain", Range(0, 1)) = 0
        _Concrete("Poured slab finish", Range(0, 1)) = 0
        _PaintedPaving("Paving patina", Range(0, 1)) = 0
        [NoScaleOffset] _ConcretePatina("Trowel marks and aggregate", 2D) = "gray" {}
        _Brushed("Brushed metal", Range(0, 1)) = 0
        _BayFloor("Machinery aisle", Range(0, 1)) = 0
        _FactoryDeck("Industrial floor panels", Range(0, 1)) = 0
        _DeckSpacing("Panel width and length", Vector) = (4.2, 3.15, 0, 0)
        _CellGlass("Core lens", Range(0, 1)) = 0
        _ThreadWeave("Woven cloth", Range(0, 1)) = 0
        _PressedFinish("Burnished edges and recessed grime", Range(0, 1)) = 0
        _TintedShield("Laminated face shield", Range(0, 1)) = 0
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "DispatchForward"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _EmissionColor;
                half _Breach, _Metallic, _Smoothness, _Wear, _MachineFinish, _SurfaceGrain, _Concrete, _Brushed, _BayFloor, _CellGlass;
                half _ThreadWeave, _PressedFinish, _TintedShield, _FactoryDeck, _PaintedPaving;
                float4 _DeckSpacing;
            CBUFFER_END
            TEXTURE2D(_ConcretePatina);
            SAMPLER(sampler_ConcretePatina);

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
                float4 screen : TEXCOORD3;
                float3 objectPoint : TEXCOORD4;
                half2 stampedWear : TEXCOORD5;
                float3 metricPoint : TEXCOORD6;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                VertexPositionInputs v = GetVertexPositionInputs(position);
                o.clip = v.positionCS;
                o.world = v.positionWS;
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(v.positionCS.z);
                o.screen = ComputeScreenPos(v.positionCS);
                o.objectPoint = position;
                o.stampedWear = color.rg;
                float3 scale = float3(length(TransformObjectToWorldDir(float3(1,0,0), false)),
                    length(TransformObjectToWorldDir(float3(0,1,0), false)),
                    length(TransformObjectToWorldDir(float3(0,0,1), false)));
                o.metricPoint = position * scale;
                return o;
            }

            float Speck(float3 p)
            {
                p = frac(p * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Patina(float3 p)
            {
                float3 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = lerp(Speck(cell), Speck(cell + float3(1,0,0)), f.x);
                float b = lerp(Speck(cell + float3(0,1,0)), Speck(cell + float3(1,1,0)), f.x);
                float c = lerp(Speck(cell + float3(0,0,1)), Speck(cell + float3(1,0,1)), f.x);
                float d = lerp(Speck(cell + float3(0,1,1)), Speck(cell + 1), f.x);
                return lerp(lerp(a, b, f.y), lerp(c, d, f.y), f.z);
            }

            half3 SurfaceNormal(half3 normal, float3 world, float height)
            {
                float3 u = ddx(world), v = ddy(world);
                float3 t = cross(v, normal), b = cross(normal, u);
                float determinant = dot(u, t);
                float3 gradient = sign(determinant) * (ddx(height) * t + ddy(height) * b);
                return normalize(max(abs(determinant), .00000001) * normal - gradient);
            }

            float Twill(float2 uv)
            {
                float2 span = fwidth(uv);
                float resolve = 1 - smoothstep(.37, .95, max(span.x, span.y));
                float warp = 1 - abs(frac(uv.x) * 2 - 1);
                float fill = 1 - abs(frac(uv.y + .37 * floor(uv.x)) * 2 - 1);
                return lerp(.5, saturate(warp * .64 + fill * .36), resolve);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                InputData light = (InputData)0;
                light.positionWS = i.world;
                light.positionCS = i.clip;
                light.normalWS = NormalizeNormalPerPixel(i.normal);
                light.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    light.shadowCoord = i.screen;
                #else
                    light.shadowCoord = TransformWorldToShadowCoord(i.world);
                #endif
                light.bakedGI = SampleSH(light.normalWS);
                light.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                light.shadowMask = 1;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    light.vertexLighting = VertexLighting(i.world, light.normalWS);
                #endif

                float3 samplePos = lerp(i.world, i.objectPoint + float3(19.1, 7.3, 11.5), _MachineFinish);
                float cloud = Patina(samplePos * lerp(1.73, 4.38, _MachineFinish));
                float seep = Patina(samplePos * float3(13, .91, 11) * lerp(1, 1.9, _MachineFinish));
                float pixel = length(fwidth(samplePos)) * 40;
                float tooth = lerp(Patina(samplePos * 42), .5, saturate(pixel));
                half weather = saturate(cloud * .63 + seep * .26 + tooth * .11);
                half rubbed = lerp(1, .52 + weather * .76, _Wear);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = _BaseColor.rgb * rubbed;
                surface.metallic = _Metallic;
                surface.smoothness = saturate(_Smoothness + (weather - .5) * _Wear * .19);
                surface.occlusion = lerp(1, .73 + weather * .27, _Wear);
                if (_MachineFinish > .5)
                {
                    // Oil settles along press seams. Fine marks disappear over a pixel to avoid shimmer.
                    half stained = smoothstep(.45, .82, seep * .59 + cloud * .41);
                    half fleck = smoothstep(.59, .79, tooth) * (1 - stained);
                    surface.albedo *= lerp(1, .55, stained * _Wear);
                    surface.albedo = lerp(surface.albedo, surface.albedo * 1.63 + half3(.014,.013,.011), fleck * _Wear * .55);
                    surface.smoothness = saturate(surface.smoothness + fleck * _Wear * .11 - stained * _Wear * .17);
                    surface.clearCoatMask = (1 - _Metallic) * _Smoothness * .40;
                    surface.clearCoatSmoothness = .56;
                }
                if (_Concrete > .5)
                {
                    // Long scuffs along the aisle and variations between concrete pours.
                    half pour = Patina(samplePos * float3(.83, .91, .77));
                    half oil = smoothstep(.45, .83, Patina(samplePos * float3(2.24, .73, 1.07)) * .59 + pour * .41);
                    half pock = smoothstep(.62, .92, seep * .52 + tooth * .48);
                    surface.albedo = _BaseColor.rgb * (.76 + pour * .31 + tooth * .17) * (1 - oil * .37 - pock * .19);
                    surface.smoothness = .15 + oil * .28;
                    light.normalWS = SurfaceNormal(light.normalWS, i.world, (tooth * .0022 + seep * .0021) * _Wear);
                    surface.clearCoatMask = 0;
                }
                if (_Brushed > .01)
                {
                    float3 polish = i.objectPoint * float3(2.3, 3.3, 89);
                    half grit = lerp(Patina(polish), .5, saturate(length(fwidth(polish)) * .93));
                    half score = smoothstep(.60, .81, grit) * _Brushed;
                    surface.albedo = lerp(surface.albedo, surface.albedo * 1.58 + .009, score);
                    surface.smoothness = saturate(surface.smoothness - score * .25);
                }
                if (_SurfaceGrain > .01)
                {
                    float3 grainUV = samplePos * float3(38, 55, 44);
                    float grain = lerp(Patina(grainUV), .5, saturate(length(fwidth(grainUV)) * .67));
                    light.normalWS = SurfaceNormal(light.normalWS, i.world, (grain + seep * .32) * _SurfaceGrain * .0031);
                    surface.albedo *= lerp(1, .87 + grain * .26, _SurfaceGrain);
                    surface.smoothness = saturate(surface.smoothness - _SurfaceGrain * (.086 - grain * .066));
                }
                if (_ThreadWeave > .01)
                {
                    float3 localNormal = abs(TransformWorldToObjectDir(light.normalWS));
                    half3 plane = localNormal * localNormal;
                    plane /= max(.0001, plane.x + plane.y + plane.z);
                    float3 threads = i.metricPoint * float3(127, 166, 141);
                    float fabric = dot(plane, float3(Twill(threads.yz), Twill(threads.xz), Twill(threads.xy)));
                    half nap = Patina(i.metricPoint * 41 + 17);
                    half folds = Patina(i.metricPoint * float3(9, 22, 10) + 5.5);
                    light.normalWS = SurfaceNormal(light.normalWS, i.world, (fabric + nap * .34) * .0013 * _ThreadWeave);
                    surface.albedo *= (.72 + fabric * .24 + nap * .15 + folds * .13);
                    surface.smoothness *= .72 + fabric * .34;
                    surface.clearCoatMask = 0;
                }
                if (_PressedFinish > .01)
                {
                    float3 scratches = i.metricPoint * float3(108, 55, 92) + 4;
                    half abrasion = lerp(Patina(scratches), .5, saturate(length(fwidth(scratches)) * .62));
                    half blotch = Patina(samplePos * 5.2 + float3(3.1, 1.7, 8.4));
                    half lip = smoothstep(.24, .82, i.stampedWear.r);
                    half chips = smoothstep(.48, .80, abrasion * .68 + cloud * .32);
                    // Broad chipped-paint rust halo along edges, seams, and lower chassis splash zones.
                    half rustPatch = smoothstep(.42, .76, blotch * .58 + seep * .42) * (.18 + lip * .82) * _PressedFinish;
                    half exposed = lip * (.14 + .72 * chips) * _PressedFinish;
                    half creases = smoothstep(.16, .74, i.stampedWear.g) * (.72 + seep * .28) * _PressedFinish;

                    half3 rustTone = half3(.29, .095, .038) * (.72 + cloud * .52);
                    half3 bareSteel = lerp(surface.albedo * .85, half3(.46, .48, .47), .74);
                    // Apply matte burnt rust first, then bright burnished steel along sharpest lips.
                    half paintMask = saturate(1 - _Metallic * 1.15);
                    surface.albedo = lerp(surface.albedo, rustTone, rustPatch * .62 * paintMask);
                    surface.albedo = lerp(surface.albedo, bareSteel, exposed * .82);
                    surface.albedo *= (1 - .44 * creases);
                    surface.metallic = lerp(surface.metallic, .08, rustPatch * .55 * paintMask);
                    surface.metallic = lerp(surface.metallic, .84, exposed * .82);
                    surface.smoothness = saturate(surface.smoothness - rustPatch * .24 * paintMask + lip * _PressedFinish * .11 + exposed * .22 - creases * .26);
                    surface.occlusion *= 1 - creases * .34 - rustPatch * .12;
                }
                if (_TintedShield > .5)
                {
                    half glancing = Pow4(1 - saturate(dot(light.normalWS, light.viewDirectionWS)));
                    half film = saturate(i.metricPoint.y * 5 + .59);
                    surface.albedo *= lerp(half3(.18,.25,.29), half3(.83,.67,.40), film) + glancing * .16;
                    surface.clearCoatMask = .65;
                    surface.clearCoatSmoothness = .86;
                }
                surface.emission = _EmissionColor.rgb;
                if (_BayFloor > .5)
                {
                    float3 aisle = i.world * float3(4.23, 1.24, .38);
                    half tire = smoothstep(.48, .80, Patina(aisle) * .80 + cloud * .20);
                    half damp = smoothstep(.52, .77, Patina(i.world * float3(1.6, 1, .93)) * .82 + seep * .18);
                    light.normalWS = SurfaceNormal(light.normalWS, i.world, .0031 * tooth + .00093 * cloud);
                    surface.albedo *= 1 - tire * .34 - damp * .16;
                    surface.smoothness = lerp(surface.smoothness, .68, damp * .83);
                    surface.clearCoatMask = damp * .41;
                    surface.clearCoatSmoothness = .46;
                }
                if (_FactoryDeck > .5 && light.normalWS.y > .6)
                {
                    float2 tile = (i.world.xz + _DeckSpacing.zw) / _DeckSpacing.xy;
                    float2 inset = frac(tile);
                    float2 border = min(inset, 1 - inset) * _DeckSpacing.xy;
                    float edge = min(border.x, border.y);
                    float antialias = max(.007, fwidth(edge));
                    half recess = 1 - smoothstep(.017, .045 + antialias, edge);
                    half bevel = (1 - smoothstep(.053, .095 + antialias, edge)) * (1 - recess);
                    half patch = Speck(float3(floor(tile), 27.8));
                    half pooling = smoothstep(.53, .81, Patina(i.world * float3(.96,.67,1.45)) * .65 + seep * .35);
                    half grit = .89 + tooth * .21 + seep * .13;
                    surface.albedo = _BaseColor.rgb * (.80 + patch * .22) * grit * (1 - pooling * .22);
                    surface.albedo = lerp(surface.albedo * (1 + bevel * .23), surface.albedo * .37, recess);
                    surface.smoothness = lerp(.19 + patch * .07, .63, pooling * (1 - recess));
                    surface.occlusion = lerp(1, .62, recess);
                    light.normalWS = SurfaceNormal(light.normalWS, i.world, tooth * .0026 + seep * .0029 + bevel * .0024);
                }
                if (_PaintedPaving > .5 && light.normalWS.y > .6)
                {
                    half3 patina = SAMPLE_TEXTURE2D(_ConcretePatina, sampler_ConcretePatina, i.world.xz * .149).rgb;
                    half3 warmSand = half3(1.16, 1.06, .94);
                    half3 slateMottles = half3(.88, .93, 1.03);
                    surface.albedo *= lerp(slateMottles, warmSand, patina.g) * (.80 + patina.r * .35);
                    surface.smoothness = lerp(.15, surface.smoothness, patina.b);
                }
                if (_FactoryDeck > .5 && light.normalWS.y > .6)
                {
                    // The imprint of the loader: two concentric tyre marks wear through the sealant.
                    float2 yard=i.world.xz;
                    float2 bend=frac((yard+float2(7.4,12.6))/23)-.5;
                    float arc=length(bend*23);
                    float tyre=abs(abs(arc-7.28)-1.08);
                    float breakup=smoothstep(.28,.62,cloud*.54+seep*.46);
                    float tracking=(1-smoothstep(.086,.23,tyre))*breakup;
                    float tread=.7+.3*cos(tyre*84);
                    float2 local=frac((yard+_DeckSpacing.zw)/_DeckSpacing.xy);
                    float2 corner=min(local,1-local)*_DeckSpacing.xy;
                    float stud=length(corner-.19);
                    half seal=1-smoothstep(.048,.092,stud);
                    float pools=smoothstep(.48,.69,Patina(float3(yard*.34,18))* .74+seep*.26);
                    float2 stripe=float2(yard.x+.41*yard.y,yard.y-.18*yard.x);
                    float beam=smoothstep(.21,.44,abs(frac(stripe.x*.056)-.5));
                    float bar=1-smoothstep(.02,.064,abs(frac(stripe.y*.17)-.5));
                    float daylight=.46+.39*beam*(1-.48*bar);
                    surface.albedo*=half3(.71,.81,.88)*daylight*(1-.45*tracking*tread)*(1-pools*.41);
                    surface.albedo=lerp(surface.albedo,half3(.034,.041,.045),seal);
                    surface.smoothness=lerp(surface.smoothness,.81,pools*.88);
                    surface.emission+=half3(.038,.062,.084)*pools*beam;
                    surface.metallic=max(surface.metallic,seal*.74);
                }
                if (_CellGlass > .5)
                {
                    float3 viewRay = TransformWorldToObjectDir(-light.viewDirectionWS);
                    float3 localNormal = TransformWorldToObjectDir(light.normalWS);
                    float3 bent = refract(viewRay, localNormal, .74);
                    float3 interior = i.objectPoint + bent * .30;
                    float fluid = Patina(interior * float3(7.2, 5.6, 8.8));
                    float fault = abs(sin(interior.x * 24 + interior.z * 17 + sin(interior.y * 12) * .97));
                    half thread = (1 - smoothstep(.045, .20, fault)) * smoothstep(.29, .81, fluid);
                    half glow = smoothstep(.24, .87, fluid * .82 + cloud * .18);
                    half edge = pow(saturate(1 - dot(light.normalWS, light.viewDirectionWS)), 2.8);
                    surface.albedo = lerp(half3(.019,.072,.082), half3(.11,.32,.34), glow + edge * .19);
                    surface.emission = half3(.014,.21,.234) * (.19 + glow * .91 + thread * .57)
                                     + half3(.06,.18,.20) * edge;
                    surface.smoothness = .77 + edge * .13;
                    surface.clearCoatMask = .64;
                    surface.clearCoatSmoothness = .92;
                }
                if (_MachineFinish > .5 && _Concrete < .5 && _BayFloor < .5 && _FactoryDeck < .5)
                {
                    // Broad cool skylight strip and warm kick in the reflected direction.
                    half3 refl = reflect(-light.viewDirectionWS, light.normalWS);
                    half fresnel = pow(1-saturate(dot(light.normalWS,light.viewDirectionWS)),3);
                    half sunline = smoothstep(.66,.97,dot(refl,normalize(half3(-.62,.55,.54))));
                    half window = 1-smoothstep(.12,.5,abs(refl.y-.46));
                    half gloss = surface.smoothness * (.23 + surface.metallic);
                    surface.emission += gloss * (half3(.16,.24,.36)*window*(.35+fresnel)
                                      + half3(.82,.49,.21)*sunline + half3(.14,.19,.24)*fresnel);
                    if (_Breach > .5)
                    {
                        float vein = abs(Patina(i.metricPoint*5.4 + cloud*.65) - .51);
                        float heat = (1-smoothstep(.006,.048+min(.023,fwidth(vein)),vein))
                            * smoothstep(.33,.69,seep*.47+cloud*.53);
                        surface.albedo *= .60 + .24*weather;
                        surface.emission += half3(3.6,.46,.03)*heat*(.86+.14*sin(_Time.y*13+seep*9));
                    }
                }
                surface.alpha = 1;
                half4 shaded = UniversalFragmentPBR(light, surface);
                shaded.rgb = MixFog(shaded.rgb, i.fog);
                return shaded;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
