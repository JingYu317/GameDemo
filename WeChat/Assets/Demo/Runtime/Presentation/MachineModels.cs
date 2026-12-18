using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal static class MachineModels
    {
        internal static readonly string[] Bench = {
            "SawModule", "ArcModule", "GrenadeModule", "SentinelPod", "EmergencyShield",
            "CoolingCore", "ArmorHammer", "ReturnWinch", "OverheadHammer", "ReboundSpindle", "ShockPin", "FieldRiveter"
        };

        private static readonly Dictionary<string, Material> Finishes = new Dictionary<string, Material>();
        private static Shader shader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach (Material material in Finishes.Values)
                if (material != null) Object.Destroy(material);
            Finishes.Clear();
            shader = null;
        }

        internal static Transform Build(string name, Transform parent, Vector3 localPosition, bool ironOx = false)
        {
            var mesh = Resources.Load<GameObject>("NightShift/Machines/" + name);
            if (mesh == null) throw new MissingReferenceException("Missing machine assembly: " + name);
            // Keep the FBX importer scale and axis correction under a meter-space mount.
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            var model = Object.Instantiate(mesh, pivot, false);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string nameInFile = slots[i] == null ? "Mill_Cast" : slots[i].name;
                    if (ironOx && nameInFile == "Mill_Enamel") nameInFile = "Mill_Oxide";
                    if (ironOx && nameInFile == "Mill_EnamelDark") nameInFile = "Mill_Cast";
                    slots[i] = Finish(nameInFile);
                }
                renderer.sharedMaterials = slots;
            }
            return pivot;
        }

        internal static Transform Install(LoaderFit fit, Transform carriage)
        {
            if (fit == LoaderFit.Stock) return null;
            bool rebound = fit == LoaderFit.Rebound;
            Transform model = Build(rebound ? "ReboundSpindle" : "ShockPin", carriage, new Vector3(0, .44f, .65f));
            model.localScale = Vector3.one * (rebound ? .67f : .58f);
            return model;
        }

        private static Material Finish(string name)
        {
            if (Finishes.TryGetValue(name, out Material material)) return material;
            if (shader == null) shader = Resources.Load<Shader>("DispatchSurface");
            material = new Material(shader) { name = name };
            (int hex, float metal, float rough, float wear, float glow) = name switch
            {
                "Mill_Machined"   => (0x9BA4A5, .72f, .30f, .65f, 0f),
                "Mill_Edge"       => (0xC2C5BE, .55f, .25f, .40f, 0f),
                "Mill_Enamel"     => (0x2C756A, .23f, .49f, .72f, 0f),
                "Mill_EnamelDark" => (0x345751, .20f, .56f, .57f, 0f),
                "Mill_Rubber"     => (0x2B2C2A, .03f, .89f, .20f, 0f),
                "Mill_Grip"       => (0x3A3B36, .02f, .83f, .21f, 0f),
                "Mill_Twill"      => (0x5E5C4C, .02f, .84f, .27f, 0f),
                "Mill_Leather"    => (0x3C342A, .02f, .75f, .33f, 0f),
                "Mill_Mold"       => (0x232827, .02f, .88f, .19f, 0f),
                "Mill_Visor"      => (0x655747, .39f, .20f, .07f, 0f),
                "Mill_Reflective" => (0xCEC4A0, .12f, .56f, .14f, .03f),
                "Mill_JacketLining" => (0x47483E, .02f, .87f, .24f, 0f),
                "Mill_Webbing"    => (0x4E493C, .02f, .83f, .26f, 0f),
                "Mill_IvoryStitch"=> (0x92907A, .02f, .91f, .13f, 0f),
                "Mill_VentSteel"  => (0x626966, .51f, .59f, .52f, 0f),
                "Mill_TrackShoe"  => (0x737670, .59f, .58f, .56f, 0f),
                "Mill_GateSteel"  => (0x727C79, .57f, .50f, .51f, 0f),
                "Mill_GateEnamel" => (0x3B635B, .27f, .50f, .55f, 0f),
                "Mill_PaintedServo" => (0x35605A, .24f, .48f, .50f, 0f),
                "Mill_ArmorOchre" => (0xBC8939, .18f, .51f, .44f, 0f),
                "Mill_ArmorOxide" => (0x985043, .21f, .54f, .48f, 0f),
                "Mill_WorkLamp"   => (0xDBD6B9, .08f, .30f, .05f, .37f),
                "Mill_Ochre"      => (0xD69A46, .26f, .45f, .64f, 0f),
                "Mill_Oxide"      => (0x985043, .27f, .56f, .76f, 0f),
                "Mill_Copper"     => (0xBC8350, .60f, .44f, .53f, 0f),
                "Mill_Ceramic"    => (0xBBB4A1, .12f, .63f, .30f, 0f),
                "Mill_Glass"      => (0x66888B, .50f, .24f, .18f, 0f),
                "Mill_Heat"       => (0xFFAC47, .10f, .32f, .05f, 3.2f),
                "Mill_Cold"       => (0xA5ECE1, .08f, .30f, .04f, 1.65f),
                "Mill_Pilot"      => (0xE77753, .06f, .32f, .05f, 2.1f),
                "Mill_BenchLamp"  => (0xAC7549, .03f, .63f, .04f, .67f),
                "Mill_BenchPlate" => (0x606665, .62f, .53f, .76f, 0f),
                "Mill_BenchPanel" => (0x293537, .32f, .76f, .82f, 0f),
                "Mill_Ink"        => (0x181C1C, .08f, .71f, .27f, 0f),
                "Mill_BaySlab"    => (0x64635B, .02f, .80f, .84f, 0f),
                "Mill_BaySlabDark"=> (0x50534F, .02f, .84f, .84f, 0f),
                "Mill_Slab"       => (0x595B55, .03f, .73f, .79f, 0f),
                "Mill_SlabDark"   => (0x484C48, .03f, .85f, .72f, 0f),
                _                 => (0x454E50, .46f, .67f, .53f, 0f),
            };
            Color color = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", 1 - rough);
            material.SetFloat("_Wear", wear);
            material.SetFloat("_MachineFinish", 1);
            if (name == "Mill_Twill" || name == "Mill_JacketLining") material.SetFloat("_ThreadWeave", .74f);
            if (name == "Mill_Webbing") material.SetFloat("_ThreadWeave", .92f);
            if (name == "Mill_Leather" || name == "Mill_Mold") material.SetFloat("_SurfaceGrain", .58f);
            if (name == "Mill_Visor") material.SetFloat("_TintedShield", 1);
            if (name == "Mill_ArmorOchre" || name == "Mill_ArmorOxide" || name == "Mill_PaintedServo" || name == "Mill_GateEnamel"
                || name == "Mill_Enamel" || name == "Mill_EnamelDark" || name == "Mill_Ochre" || name == "Mill_Oxide")
                material.SetFloat("_PressedFinish", .94f);
            if (name == "Mill_TrackShoe" || name == "Mill_GateSteel" || name == "Mill_VentSteel"
                || name == "Mill_Cast" || name == "Mill_Machined" || name == "Mill_Edge" || name == "Mill_Copper")
                material.SetFloat("_PressedFinish", .78f);
            if (name == "Mill_BaySlab" || name == "Mill_BaySlabDark") material.SetFloat("_Concrete", 1);
            if (name == "Mill_BenchPlate") material.SetFloat("_Brushed", 1);
            if (glow > 0) material.SetColor("_EmissionColor", color.linear * glow);
            Finishes.Add(name, material);
            return material;
        }
    }
}
