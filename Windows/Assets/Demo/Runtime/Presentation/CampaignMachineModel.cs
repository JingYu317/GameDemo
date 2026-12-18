using UnityEngine;

namespace NightShift
{
    internal static class CampaignMachineModel
    {
        private static Shader dispatchShader;
        private static Shader urpLit;
        internal static int ActiveStageNumber = 1;

        internal static bool Build(string role, Transform root, Transform body)
        {
            int s = Mathf.Clamp(ActiveStageNumber, 1, 30);
            bool boss = role is "Boss" or "PressForeman" or "PumpSentinel" or "SwitchWarden" or "FreightHook" or "NightShunter";
            bool hovering = role == "Repair" || (boss && FactorySculpt.Airborne(s));

            if (!FactorySculpt.Build(body,root,s,role)) return false;
            bool bakedHeight = role=="Boss" && (s is 5 or 7 or 15 or 18 or 21 or 4 or 11 or 16 or 23 or 24 or 25 or 27 or 30);
            body.localPosition = hovering && !bakedHeight ? Vector3.up * (boss ? .46f : .28f) : Vector3.zero;
            body.localRotation = Quaternion.identity;
            if (boss)
            {
                var aura = new GameObject("BossWarningAura");
                aura.transform.SetParent(root, false);
                aura.transform.localPosition = new Vector3(0f, 2.2f, 0.4f);
                var light = aura.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1.0f, 0.22f, 0.12f, 1f);
                light.intensity = 6.2f;
                light.range = 10.5f;
                light.shadows = LightShadows.None;
            }

            DemoVisualFactory.MachineContactShadow(root, boss ? 3.9f : 1.65f, boss ? 3.95f : 1.65f);

            // The tool is already part of this rig. PullModule materialises the detached item.
            root.gameObject.AddComponent<DemoModelMotion>().InitializeFactory(hovering, boss);
            return true;
        }

        internal static void MountArticulatedRig(GameObject prefab, Transform root, float scale)
        {
            GameObject inst = Object.Instantiate(prefab, root);
            inst.transform.localPosition = Vector3.zero;
            // Rotate 180 deg around Y so Blender +Y front strictly faces Unity +Z forward!
            inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            inst.transform.localScale = Vector3.one * scale;
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            UpgradeWorkshopMaterials(inst);

            // Promote articulated joint roots (Body, LeftLeg, RightLeg) directly under root!
            int count = inst.transform.childCount;
            var children = new Transform[count];
            for (int i = 0; i < count; i++) children[i] = inst.transform.GetChild(i);
            for (int i = 0; i < count; i++)
            {
                Transform ch = children[i];
                ch.SetParent(root, worldPositionStays: true);
                if (ch.name == "LeftLeg") ch.name = "_TmpRightLeg";
                else if (ch.name == "RightLeg") ch.name = "LeftLeg";
            }
            Transform tmpLeg = root.Find("_TmpRightLeg");
            if (tmpLeg != null) tmpLeg.name = "RightLeg";
            Object.DestroyImmediate(inst);
        }

        private static Texture2D armorAlbedo;
        private static Texture2D armorNormal;
        private static Texture2D hazardAlbedo;
        private static bool mechTexturesLoaded;

        private static void EnsureMechTextures()
        {
            if (mechTexturesLoaded) return;
            mechTexturesLoaded = true;
            armorAlbedo = Resources.Load<Texture2D>("NightShift/AAA/Mechs/Textures/MechArmor_Albedo");
            armorNormal = Resources.Load<Texture2D>("NightShift/AAA/Mechs/Textures/MechArmor_Normal");
            hazardAlbedo = Resources.Load<Texture2D>("NightShift/AAA/Mechs/Textures/MechHazard_Albedo");
        }

        // Surface settings are purely a function of the source colour and the six material traits.
        // Share the finish across instances and stage prefabs without retaining the source FBX.
        private static readonly System.Collections.Generic.Dictionary<(Color32,int),Material> finishes =
            new System.Collections.Generic.Dictionary<(Color32,int),Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearFinishes() => finishes.Clear();

        internal static void UpgradeWorkshopMaterials(GameObject root)
        {
            if (dispatchShader == null) dispatchShader = Resources.Load<Shader>("DispatchSurface");
            if (urpLit == null) urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader targetShader = dispatchShader != null ? dispatchShader : urpLit;
            if (targetShader == null) return;

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                var mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;
                var upgraded = new Material[mats.Length];
                for (int m = 0; m < mats.Length; m++)
                {
                    Material src = mats[m];
                    string mName = src != null ? src.name : "";
                    Color baseCol = new Color(0.46f, 0.50f, 0.54f, 1f);
                    if (src != null)
                    {
                        if (src.HasProperty("_BaseColor")) baseCol = src.GetColor("_BaseColor");
                        else if (src.HasProperty("_Color")) baseCol = src.GetColor("_Color");
                    }

                    bool isLamp = mName.Contains("Lamp") || mName.Contains("Glow");
                    bool isChrome = mName.Contains("Chrome");
                    bool isIron = mName.Contains("Iron") || mName.Contains("Steel");
                    bool isRubber = mName.Contains("Rubber");
                    bool isAmber = mName.Contains("SafetyAmber");

                    int flags=(isLamp?1:0)|(isChrome?2:0)|(isIron?4:0)|(isRubber?8:0)|(isAmber?16:0)|(targetShader==dispatchShader?32:0);
                    var key=((Color32)baseCol,flags);
                    if(finishes.TryGetValue(key,out var cached) && cached != null)
                    {
                        upgraded[m]=cached;
                        continue;
                    }
                    Material dst = new Material(targetShader);
                    dst.SetColor("_BaseColor", baseCol);
                    if (targetShader == dispatchShader)
                    {
                        dst.SetFloat("_Metallic", isChrome ? 0.86f : (isIron ? 0.64f : (isRubber ? 0.04f : (isLamp ? 0.12f : 0.28f))));
                        dst.SetFloat("_Smoothness", isChrome ? 0.78f : (isLamp ? 0.85f : (isRubber ? 0.14f : (isIron ? 0.56f : 0.48f))));
                        dst.SetFloat("_Wear", isRubber ? 0.22f : (isLamp ? 0.06f : (isAmber ? 0.64f : 0.72f)));
                        dst.SetFloat("_MachineFinish", 1f);
                        dst.SetFloat("_PressedFinish", isLamp ? 0f : 0.92f);
                        dst.SetFloat("_SurfaceGrain", isChrome ? 0.25f : (isLamp ? 0f : 0.68f));
                        dst.SetFloat("_Brushed", (isChrome || isIron) ? 0.85f : 0.22f);
                        dst.SetFloat("_CellGlass", isLamp ? 1f : 0f);
                        dst.SetColor("_EmissionColor", isLamp ? baseCol * 3.1f : Color.black);
                    }
                    else
                    {
                        dst.SetFloat("_Metallic", isChrome ? 0.92f : (isIron ? 0.72f : 0.36f));
                        dst.SetFloat("_Smoothness", isChrome ? 0.84f : 0.62f);
                        dst.EnableKeyword("_EMISSION");
                        dst.SetColor("_EmissionColor", isLamp ? baseCol * 3.1f : Color.black);
                    }
                    finishes[key] = dst;
                    upgraded[m] = dst;
                }
                r.sharedMaterials = upgraded;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }
    }
}
