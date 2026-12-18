using UnityEngine;

namespace NightShift
{
    internal sealed partial class DispatchStage
    {
        private const float RecoveryBayX = 18.70f;
        private Light furnaceBounce;
        private Light routeLight;
        private Transform furnaceHaze;
        private Transform recoveryHaze;
        private GameObject furnaceShaft;
        private GameObject recoveryShaft;
        private Material furnaceAir;
        private Material recoveryAir;
        private Material furnaceMouth;
        private bool recoveryShot;
        private float shotClock;

        private void BuildYard()
        {
            yard = Node(root, "Dispatch loading hall", Vector3.zero);
            DispatchModels.Build("DispatchHall", yard, Vector3.zero);
            DispatchModels.Build("DispatchLoadingArch", yard, Vector3.zero);
            DispatchModels.Build("ServicePass", yard, Vector3.zero);
            DispatchModels.Build("Switchyard", yard, Vector3.zero);
            DispatchModels.Build("DispatchKiln", yard, Vector3.zero);

            var loader = Node(yard, "Forklift parked by the service lane", new Vector3(-8.38f, .02f, 2.56f));
            loader.localRotation = Quaternion.Euler(0, 158, 0);
            DemoVisualFactory.CreateForklift(loader, operatorCab: true, showcase: true);

            Vector3 bay = Vector3.right * RecoveryBayX;
            DispatchModels.Build("DispatchRecoveryBay", yard, bay);
            DispatchModels.Build("DispatchReactor", yard, bay + new Vector3(0, 1.01f, 4.33f));

            furnaceMouth = Aperture(yard, new Vector3(0, 1.365f, 4.36f), new Vector2(2.67f, 1.65f));

            furnaceBounce = Node(yard, "Furnace reflected light", Vector3.zero).gameObject.AddComponent<Light>();
            furnaceBounce.type = LightType.Spot;
            routeLight = Node(yard, "Route inspection light", Vector3.zero).gameObject.AddComponent<Light>();
            routeLight.type = LightType.Spot;

            furnaceHaze = HazeSheet(yard, "Hot air at the loading throat", new Vector3(.22f, 2.14f, 4.05f),
                new Vector2(6.8f, 4.6f), 8.33f, .56f, .34f, out furnaceAir);
            recoveryHaze = HazeSheet(yard, "Humid air around the recovery cradle", bay + new Vector3(.33f, 1.61f, 4.27f),
                new Vector2(6.7f, 3.60f), 5.21f, .28f, 0, out recoveryAir);
            furnaceShaft = WorkLightShaft(new Vector3(-1.62f, 6.92f, 2.8f), 6.88f, 4.85f,
                new Color(.96f, .72f, .44f), .14f);
            recoveryShaft = WorkLightShaft(bay + new Vector3(0, 4.89f, 3.78f), 4.54f, 4.95f,
                new Color(.82f, .74f, .54f), .18f);
            BuildEntranceSigns();
            SetLayer(yard);
        }

        private void YardShot(bool full, bool motion, bool cut, float dt, out Vector3 focus, out Vector3 offset,
            out float lens, out float shift, out float rise)
        {
            if (cut) shotClock = 0f;
            if (motion) shotClock += dt;

            // A short dolly move resolves onto the selected entrance. Light follows the route.
            float drift = motion ? Mathf.Sin(shotClock * .35f) : 0;
            float lane = (routeBlend - .5f) * .95f;
            if (full)
            {
                focus = new Vector3(RecoveryBayX + lane * .42f, 2.18f, 3.81f);
                offset = new Vector3(4.10f - routeBlend * 1.15f + drift * .25f, 2.20f + drift * .07f, -13.3f);
                lens = LensForAspect(35.5f);
                shift = .18f - .032f * routeBlend;
                rise = .035f;
            }
            else
            {
                focus = new Vector3(lane * .60f, 2.02f, 3.52f);
                offset = new Vector3(-2.55f + routeBlend * 1.65f + drift * .27f, 2.32f + drift * .08f, -14.8f);
                lens = LensForAspect(35.8f);
                shift = .092f - .022f * routeBlend;
                rise = .018f;
            }

            key.transform.rotation = Quaternion.Euler(full ? 34 : 30, full ? -28 : 32, 0);
            key.color = Color.Lerp(new Color32(255, 208, 148, 255), new Color32(204, 218, 240, 255), grade);
            key.intensity = full ? 1.55f : 1.62f;
            if (full)
            {
                Vector3 bay = Vector3.right * RecoveryBayX;
                SetSpot(fill, bay + new Vector3(2.97f, 5.36f, -.42f), bay + new Vector3(-.14f, 1.55f, 4.36f),
                    16, 58, 20.0f, new Color32(186, 198, 236, 255));
                SetSpot(rim, bay + new Vector3(-1.02f, 4.75f, 8.33f), bay + new Vector3(.4f, .86f, 3.73f),
                    15, 76, 28.0f, new Color32(255, 182, 102, 255));
                SetSpot(routeLight, bay + new Vector3(Mathf.Lerp(-3.65f, 3.26f, routeBlend), 3.86f, 4.84f),
                    bay + new Vector3(Mathf.Lerp(-3.06f, 2.93f, routeBlend), .16f, 2.69f),
                    7.7f, 57, 13.2f, RouteLightColor);
            }
            else
            {
                SetSpot(fill, new Vector3(-2.58f, 5.92f, -2.51f), new Vector3(-.05f, 1.94f, 4.57f),
                    18, 62, 18.5f, new Color32(182, 194, 234, 255));
                SetSpot(rim, new Vector3(4.78f, 5.96f, 4.9f), new Vector3(.3f, 1.87f, 3.18f),
                    13, 53, 24.0f, new Color32(255, 196, 122, 255));
                SetSpot(routeLight, new Vector3(Mathf.Lerp(-4.43f, 5.26f, routeBlend), 3.33f, 2.19f),
                    new Vector3(Mathf.Lerp(-4.73f, 5.13f, routeBlend), .4f, 1.52f), 7.2f, 61, 15.1f, RouteLightColor);
            }

            furnaceBounce.enabled = !full;
            float breath = 1 + .062f * Mathf.Sin(shotClock * 2.4f) + .038f * Mathf.Sin(shotClock * 5.3f);
            SetSpot(furnaceBounce, new Vector3(-.05f, 1.24f, 4.14f), new Vector3(.05f, 0, -.85f),
                11, 103, Mathf.Lerp(42f * breath, 12.8f, grade), new Color32(255, 138, 64, 255));
            furnaceMouth.SetFloat("_Phase", shotClock);
            furnaceMouth.SetFloat("_Cool", grade * .52f);
            LightEntranceSigns(full);
        }

        private GameObject WorkLightShaft(Vector3 lamp, float height, float width, Color tint, float density)
        {
            GameObject volume = GameObject.CreatePrimitive(PrimitiveType.Cube);
            volume.name = "Haze under work light";
            Object.Destroy(volume.GetComponent<Collider>());
            volume.transform.SetParent(yard, false);
            volume.transform.localPosition = lamp - Vector3.up * (height * .5f);
            volume.transform.localScale = new Vector3(width, height, width);
            var material = new Material(Resources.Load<Shader>("DispatchShaft"));
            material.SetColor("_Tint", tint);
            material.SetFloat("_Density", density);
            materials.Add(material);
            var renderer = volume.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return volume;
        }

        private Color RouteLightColor =>
            Color.Lerp(new Color32(255, 213, 157, 255), new Color32(127, 226, 218, 255), routeBlend);

        private void PoseYardAir(bool full)
        {
            furnaceShaft.SetActive(!full);
            recoveryShaft.SetActive(full);
            furnaceHaze.gameObject.SetActive(false);
            recoveryHaze.gameObject.SetActive(false);
        }
    }
}
