using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal static class BreakoutModels
    {
        private static readonly Dictionary<string, Material> surfaces = new();

        internal static bool Fit(Transform mount, string model, float scale = 1f)
        {
            var source = Resources.Load<GameObject>("NightShift/Breakout/" + model);
            if (source == null) return false;
            GameObject instance = UnityEngine.Object.Instantiate(source, mount, false);
            instance.name = model;
            instance.transform.localScale *= scale;
            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string name = materials[i] == null ? "" : materials[i].name;
                    if (name.StartsWith("Breakout_", StringComparison.Ordinal))
                        materials[i] = Surface(name);
                }
                renderer.sharedMaterials = materials;
            }
            return true;
        }

        private static Material Surface(string name)
        {
            if (surfaces.TryGetValue(name, out var surface) && surface != null) return surface;
            (string color, float glaze, float wear, float glow) = name switch
            {
                "Breakout_Enamel" => ("#288b81", .60f, .76f, 0f),
                "Breakout_Edge" => ("#8db0a2", .71f, .42f, 0f),
                "Breakout_Navy" => ("#323d46", .30f, .62f, 0f),
                "Breakout_Tread" => ("#25282a", .06f, .62f, 0f),
                "Breakout_Steel" => ("#a9b9b4", .79f, .46f, 0f),
                "Breakout_Amber" => ("#d3933b", .45f, .72f, 0f),
                "Breakout_Bone" => ("#e4d6b6", .27f, .58f, 0f),
                "Breakout_Cloth" => ("#454953", .03f, .62f, 0f),
                "Breakout_Visor" => ("#23546b", .95f, .11f, 0f),
                "Breakout_Lamp" => ("#a8f6df", .46f, .1f, .67f),
                "Breakout_Red" => ("#bc5340", .55f, .64f, 0f),
                _ => ("#202a2e", .20f, .65f, 0f)
            };
            ColorUtility.TryParseHtmlString(color, out var tint);
            surface = new Material(Resources.Load<Shader>("YardEnamel")) { name = name };
            surface.SetColor("_BaseColor", tint);
            surface.SetFloat("_Hardness", glaze);
            surface.SetFloat("_Wear", wear);
            surface.SetFloat("_Glow", glow);
            surfaces[name] = surface;
            return surface;
        }
    }
}
