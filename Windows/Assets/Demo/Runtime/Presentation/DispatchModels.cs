using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal static class DispatchModels
    {
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static Shader surface;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach (Material material in Materials.Values)
                if (material != null) Object.Destroy(material);
            Materials.Clear();
            surface = null;
        }

        internal static Transform Build(string name, Transform parent, Vector3 position)
        {
            var source = Resources.Load<GameObject>("NightShift/Dispatch/" + name);
            if (source == null) throw new MissingReferenceException("Missing dispatch model: " + name);
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            GameObject model = Object.Instantiate(source, pivot, false);
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] != null) slots[i] = Finish(slots[i].name);
                renderer.sharedMaterials = slots;
            }
            return pivot;
        }

        private static Material Finish(string name)
        {
            if (Materials.TryGetValue(name, out Material finish)) return finish;
            if (surface == null) surface = Resources.Load<Shader>("DispatchSurface");
            finish = new Material(surface) { name = name };
            (int hex, float metal, float roughness, float emission) = name switch
            {
                "Dispatch_Tread" => (0x242825, .04f, .87f, 0f),
                "Dispatch_Steel" => (0x818A89, .40f, .47f, 0f),
                "Dispatch_Alloy" => (0xCBC8B3, .50f, .40f, 0f),
                "Dispatch_Enamel" => (0x25857C, .23f, .49f, 0f),
                "Dispatch_EnamelDark" => (0x245C54, .24f, .61f, 0f),
                "Dispatch_Safety" => (0xEEB03E, .18f, .55f, 0f),
                "Dispatch_Clay" => (0x9D4530, .23f, .58f, 0f),
                "Dispatch_Grout" => (0x454745, .04f, .84f, 0f),
                "Dispatch_Concrete" => (0x85847B, .03f, .83f, 0f),
                "Dispatch_ConcreteLight" => (0x9A978A, .03f, .88f, 0f),
                "Dispatch_ConcreteDark" => (0x666B64, .08f, .81f, 0f),
                "Dispatch_Scuff" => (0x77756D, .02f, .86f, 0f),
                "Dispatch_Stain" => (0x696B62, .06f, .95f, 0f),
                "Dispatch_WarmLamp" => (0xFFCB76, .04f, .35f, 3.3f),
                "Dispatch_ColdLamp" => (0x89DAD6, .04f, .35f, 2.4f),
                "Dispatch_Pilot" => (0xE95028, .07f, .42f, 1.7f),
                "Dispatch_Heat" => (0xED6D30, .18f, .41f, 2.6f),
                "Dispatch_HallPanel" => (0x465153, .35f, .62f, 0f),
                "Dispatch_HallOxide" => (0x62432E, .23f, .77f, 0f),
                "Dispatch_HallFloor" => (0x6C6860, .04f, .73f, 0f),
                "Dispatch_HallFloorWorn" => (0x686A62, .05f, .74f, 0f),
                "Dispatch_HallPitch" => (0x212828, .13f, .81f, 0f),
                "Dispatch_Duct" => (0x7C8380, .42f, .58f, 0f),
                "Dispatch_Ceramic" => (0xB5AFA0, .12f, .62f, 0f),
                "Dispatch_WorkTube" => (0xC1E9EA, .08f, .30f, 2.9f),
                "Dispatch_CoreGlass" => (0x4E7779, .27f, .21f, 0f),
                "Dispatch_CoreCell" => (0x81E2DE, .10f, .32f, 2.3f),
                _ => (0x343B3D, .19f, .70f, 0f),
            };
            Color color = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            finish.SetColor("_BaseColor", color);
            finish.SetFloat("_Metallic", metal);
            finish.SetFloat("_Smoothness", 1f - roughness);
            finish.SetFloat("_Wear", emission > 0 ? .07f : name == "Dispatch_Enamel" || name == "Dispatch_Safety" ? .37f : .81f);
            if (name == "Dispatch_HallFloor" || name == "Dispatch_HallFloorWorn")
            {
                finish.SetFloat("_Concrete", 1);
                finish.SetFloat("_BayFloor", 1);
            }
            if (name == "Dispatch_CoreGlass")
                finish.SetFloat("_CellGlass", 1);
            if (name == "Dispatch_Duct" || name == "Dispatch_HallPanel")
                finish.SetFloat("_Brushed", .76f);
            if (emission > 0)
            {
                Color glow = name == "Dispatch_Heat" ? new Color(2.16f, .275f, .056f) : color.linear * emission;
                finish.SetColor("_EmissionColor", glow);
            }
            Materials.Add(name, finish);
            return finish;
        }
    }
}
