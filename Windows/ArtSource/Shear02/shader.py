from pathlib import Path
r=Path(__file__).resolve().parents[2]/'Assets/Demo/Resources/NightShift'
u=r/'Shear02'
s=(r/'BranchB/Branch.shader').read_text(encoding='utf-8-sig')
s=s.replace('NightShift/BranchB','NightShift/Shear02').replace('float2(69,24)','float2(226,40)').replace('float2(96,48)','float2(256,80)').replace('Properties{','Properties{ _Trim("Trim",2D)="white"{} _Arm("AO rough metal",2D)="white"{} _Norm("GL",2D)="gray"{} ').replace('TEXTURE2D(_Plate);','TEXTURE2D(_Trim);TEXTURE2D(_Norm);TEXTURE2D(_Arm); TEXTURE2D(_Plate);').replace('#pragma vertex Vert','#pragma vertex Vert\n     #pragma multi_compile _ _ADDITIONAL_LIGHTS')
s=s.replace('InputData d=', '''half3 trimColor=SAMPLE_TEXTURE2D(_Trim,sampler_BaseMap,i.uv).rgb;
         half3 packed=LinearToSRGB(SAMPLE_TEXTURE2D(_Arm,sampler_BaseMap,i.uv).rgb);
         half2 detail=2*LinearToSRGB(SAMPLE_TEXTURE2D(_Norm,sampler_BaseMap,i.uv).rgb).rg-1;
         half wall=(1-floorMask)*(1-stripe);
         albedo=lerp(albedo,albedo*(.55+trimColor*2.8),wall);
         albedo=lerp(albedo,half3(.74,.87,1)*dot(albedo,half3(.28,.58,.14)),.43*(1-stripe));
         rough=lerp(rough,packed.g,wall*.72);
         metal=lerp(metal,packed.b,wall*.64);
         ao*=lerp(1,packed.r,wall);
         n=normalize(n+wall*(i.t.xyz*detail.x+bitan*detail.y));
         InputData d=''')
s=s.replace('half3 c=UniversalFragmentPBR(d,s).rgb;', '''half3 c=UniversalFragmentPBR(d,s).rgb;
         // Spot contribution also in forward renderers with per-vertex lights
         #ifdef _ADDITIONAL_LIGHTS_VERTEX
         c+=VertexLighting(i.w,n)*albedo;
         #endif''').replace('_ADDITIONAL_LIGHTS\n','_ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX\n')
(u/'Site.shader').write_text(s)
p=s[:s.index('         half4 lightmap')].replace('NightShift/Shear02','NightShift/ShearProp')
p+="""
         half4 diffuse=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
         half3 arm=LinearToSRGB(SAMPLE_TEXTURE2D(_Arm,sampler_BaseMap,i.uv).rgb);
         half3 bump=LinearToSRGB(SAMPLE_TEXTURE2D(_Norm,sampler_BaseMap,i.uv).rgb)*2-1;
         float3 n=normalize(i.n*bump.z+i.t.xyz*bump.x+cross(i.n,i.t.xyz)*i.t.w*bump.y);
         InputData d=(InputData)0;
         d.positionWS=i.w;d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.w);
         d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
         d.shadowCoord=TransformWorldToShadowCoord(i.w);d.shadowMask=1;
         d.bakedGI=half3(.36,.44,.52);
         SurfaceData f=(SurfaceData)0;
         f.albedo=lerp(diffuse.rgb,dot(diffuse.rgb,half3(.28,.58,.14)).xxx,.43);
         f.alpha=1; f.smoothness=1-arm.g;f.metallic=arm.b;f.occlusion=arm.r;f.normalTS=half3(0,0,1);
         half3 c=UniversalFragmentPBR(d,f).rgb;
         #ifdef _ADDITIONAL_LIGHTS_VERTEX
         c+=VertexLighting(i.w,n)*f.albedo;
         #endif
         return half4(c*lerp(.55,1,saturate(i.w.y*2.3)),1);
     }
     ENDHLSL
   }
   UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
"""
(u/'Prop.shader').write_text(p)
