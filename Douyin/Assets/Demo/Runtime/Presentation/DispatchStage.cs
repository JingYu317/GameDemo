using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightShift
{
    internal enum DispatchView { None, Hangar, Yard, Bench, ForkFitting }

    // One render camera alternates between the game and the models on this isolated stage.
    internal sealed partial class DispatchStage : IDisposable
    {
        private const int Layer = 29;
        internal static int SalvagePreviewIndex => MachineModels.Bench.Length + 6 + NightMachineRig.Kinds.Length;
        private static readonly Vector3 Center = new Vector3(240, 0, 140);
        private readonly Camera camera;
        private readonly UniversalAdditionalCameraData cameraData;
        private readonly FoundryGrade worldGrade;
        private readonly Transform root;
        private readonly Light key, fill, rim;
        private readonly List<Material> materials = new List<Material>();
        private readonly Transform[] tools = new Transform[SalvagePreviewIndex + 31];
        private readonly Transform[] steam = new Transform[3];
        private readonly Material[] steamLook = new Material[3];
        private VolumeProfile inspectionProfile;
        private Transform yard, hangar, bench, turntable;
        private Mesh platen;
        private ForkliftRig hangarRig;
        private Transform hangarCrane;
        private ParticleSystem hammerSparks;
        private Light hammerFlash;
        private float lastHammerCycle = -1f;
        private float hammerShock;
        private Light furnaceSpill;
        private Light furnaceCoreLight;
        private Light beaconSweep;
        private Light headlampSpot;
        private Material furnaceLook;
        private float hangarClock;
        private float beaconAngle;
        private int selectedTool = -1;
        private float switchedAt;
        private float inspectionAngle;
        private float routeBlend;
        private float grade;
        private bool previousWorkshopShot;
        private int cachedMask;
        private float cachedLens, cachedNear, cachedFar, cachedFogDensity;
        private bool cachedOrtho, cachedFog, cachedSunEnabled;
        private CameraClearFlags cachedClear;
        private AntialiasingMode cachedAA;
        private Color cachedBackground, cachedFogColor;
        private Light cachedSun;

        internal DispatchView Mode { get; private set; }
        internal Transform BenchPart(int index) => tools[index];

        internal DispatchStage(Camera target, Transform owner)
        {
            camera = target;
            cameraData = target.GetUniversalAdditionalCameraData();
            worldGrade = target.GetComponent<FoundryGrade>();
            root = Node(owner, "Dispatch stage", Vector3.zero);
            root.position = Center;
            key = Node(root, "Soft box", Vector3.zero).gameObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = .88f;
            key.shadowBias = .037f;
            key.shadowNormalBias = .25f;
            fill = Spot("Fill");
            rim = Spot("Edge light");
            root.gameObject.SetActive(false);
        }

        internal Vector3 PartAnchor(int index, bool second)
        {
            Vector3 local = index == 9
                ? second ? new Vector3(-.31f, 1.115f, .22f) : new Vector3(.62f, .75f, .20f)
                : second ? new Vector3(-.77f, .76f, -.18f) : new Vector3(.10f, 1.49f, .14f);
            return tools[index].GetChild(0).TransformPoint(local);
        }

        internal void Tick(DispatchView view, bool risky, bool full, int tool, int look, bool motion,
            bool workshopMenu, float inspectionYaw, Vector2 mouse, float installation)
        {
            float now = Time.unscaledTime;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .06f);
            bool cut = Mode != view;
            if (cut) Show(view, now, risky, full, look);
            bool shotCut = cut || view == DispatchView.Yard && recoveryShot != full || previousWorkshopShot != workshopMenu;
            recoveryShot = full;
            previousWorkshopShot = workshopMenu;
            float ease = motion ? 1 - Mathf.Exp(-7.5f * dt) : 1;
            routeBlend = Mathf.Lerp(routeBlend, risky ? 1 : 0, ease);
            grade = Mathf.Lerp(grade, look, 1 - Mathf.Exp(-5.2f * dt));
            Vector3 focus, offset;
            float lens, shift, rise = 0;
            switch (view)
            {
                case DispatchView.Yard:
                    YardShot(full, motion, shotCut, dt, out focus, out offset, out lens, out shift, out rise);
                    break;
                case DispatchView.ForkFitting:
                    PoseForkBench(tool, now, motion, out focus, out offset, out lens, out shift, out rise);
                    break;
                case DispatchView.Bench:
                    if (selectedTool != tool) SwapTool(tool, now);
                    float settle = motion ? 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((now - switchedAt) / .7f)) : 0;
                    inspectionAngle = cut || !motion ? inspectionYaw :
                        Mathf.LerpAngle(inspectionAngle, inspectionYaw, 1f - Mathf.Exp(-26f * dt));
                    turntable.localPosition = Vector3.up * (.565f + .04f * settle);
                    bool material = tool == SalvagePreviewIndex;
                    float angleFromFront = material ? -24f : tool == 3 ? 11f : -9f;
                    turntable.localRotation = Quaternion.Euler(0, angleFromFront - 19f * settle + inspectionAngle, 0);
                    focus = new Vector3(0, workshopMenu ? 1.26f : 1.22f, .04f);
                    offset = material ? new Vector3(3.05f, 4.55f, 6.64f) :
                        workshopMenu ? new Vector3(3.05f, 2.56f, 6.64f) : new Vector3(3.4f, 3.25f, 6.65f);
                    lens = LensForAspect(31.6f);
                    if(tool > SalvagePreviewIndex)
                    {
                        lens=LensForAspect(34.5f);
                        focus.y=1.16f;
                    }
                    shift = tool > SalvagePreviewIndex ? .074f : workshopMenu ? .371f : .39f;
                    rise = tool > SalvagePreviewIndex ? .065f : workshopMenu ? .24f : .12f;
                    key.transform.rotation = Quaternion.Euler(41, 132, 0);
                    key.color = new Color32(255, 224, 178, 255);
                    key.intensity = 1.33f;
                    SetSpot(fill, new Vector3(4.1f, 2.9f, 5.8f), new Vector3(0, 1.35f, 0),
                        13, 55, material ? 10.5f : 15.6f, new Color32(170, 212, 242, 255));
                    SetSpot(rim, new Vector3(-2.7f, 3.52f, -3.65f), new Vector3(.1f, 1.25f, 0),
                        12, 58, material ? 22f : 23.8f, new Color32(255, 166, 86, 255));
                    rim.intensity += installation * 22f;
                    break;
                default:
                    if (workshopMenu) hangarClock += dt;
                    PoseHangar(hangarClock, workshopMenu ? dt : 0f);
                    float drift = motion ? Mathf.Sin(hangarClock * .40f) : 0;
                    Vector2 lean = motion && workshopMenu ? mouse : Vector2.zero;
                    // Opening 2.4s cinematic swoop from dramatic low fork-tip close-up into heroic 3/4 framing.
                    float intro = motion && workshopMenu ? (1f - Between(hangarClock, 0f, 2.4f)) : 0f;
                    focus = Vector3.Lerp(new Vector3(-.12f, workshopMenu ? 1.56f : 1.42f, .38f),
                                         new Vector3(.35f, 1.15f, 1.45f), intro);
                    offset = workshopMenu
                        ? Vector3.Lerp(
                            new Vector3(5.45f + drift * .32f + lean.x * .44f, .44f + drift * .06f - lean.y * .16f, 6.75f - drift * .20f),
                            new Vector3(3.45f, .24f, 5.10f), intro)
                        : new Vector3(6.6f, 1.10f, 8.35f);
                    lens = LensForAspect(workshopMenu ? Mathf.Lerp(36.5f, 41.0f, intro) : 37f);
                    shift = workshopMenu ? Mathf.Lerp(.31f, .22f, intro) : .60f;
                    LightHangar(hangarClock);
                    break;
            }

            Quaternion angle = Quaternion.LookRotation(-offset);
            if (view == DispatchView.Hangar && workshopMenu)
            {
                // Subtle cinematic Dutch roll (-2.2 deg) + brief impact recoil when the background forge hammer strikes.
                float shake = motion && hammerShock > 0f ? Mathf.Sin(hangarClock * 42f) * hammerShock * .65f : 0f;
                angle *= Quaternion.Euler(shake * .4f, 0f, -2.2f + shake);
            }
            float halfHeight = offset.magnitude * Mathf.Tan(lens * .5f * Mathf.Deg2Rad);
            Vector3 point = root.TransformPoint(focus + offset -
                angle * new Vector3(halfHeight * camera.aspect * shift, halfHeight * rise));
            // Snap between sets while preserving the eased movement within each shot.
            float cameraEase = shotCut || !motion ? 1f : 1f - Mathf.Exp(-9.5f * dt);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(camera.transform.position, point, cameraEase),
                Quaternion.Slerp(camera.transform.rotation, angle, cameraEase));
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, lens, cameraEase);
            if (view == DispatchView.Hangar) TickSteam(hangarClock);
            if (view == DispatchView.Yard) PoseYardAir(full);
        }

        private float LensForAspect(float degrees)
        {
            float narrow = Mathf.Max(1f, (16f / 9f) / camera.aspect);
            return 2f * Mathf.Atan(Mathf.Tan(degrees * .5f * Mathf.Deg2Rad) * narrow) * Mathf.Rad2Deg;
        }

        private void Show(DispatchView view, float now, bool risky, bool full, int look)
        {
            HideMenuPanel();
            if (Mode == DispatchView.None)
            {
                cachedMask = camera.cullingMask;
                cachedOrtho = camera.orthographic;
                cachedLens = camera.fieldOfView;
                cachedNear = camera.nearClipPlane;
                cachedFar = camera.farClipPlane;
                cachedClear = camera.clearFlags;
                cachedAA = cameraData.antialiasing;
                cachedBackground = camera.backgroundColor;
                cachedFog = RenderSettings.fog;
                cachedFogColor = RenderSettings.fogColor;
                cachedFogDensity = RenderSettings.fogDensity;
                cachedSun = RenderSettings.sun;
                cachedSunEnabled = cachedSun != null && cachedSun.enabled;
                if (cachedSun != null) cachedSun.enabled = false;
                root.gameObject.SetActive(true);
                RenderSettings.sun = key;
                camera.cullingMask = 1 << Layer;
                camera.orthographic = false;
                camera.nearClipPlane = .16f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                grade = look;
                worldGrade?.SetShowroom(true);
            }
            Mode = view;
            switchedAt = now;
            if (view == DispatchView.Hangar)
            {
                hangarClock = 0;
                lastHammerCycle = -1f;
                hammerShock = 0f;
                if (hammerFlash != null) hammerFlash.intensity = 0f;
                if (hangar != null)
                {
                    foreach (ParticleSystem ps in hangar.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        ps.Clear(true);
                        if (ps.main.loop) ps.Play(true);
                    }
                }
            }
            routeBlend = risky ? 1 : 0;
            camera.farClipPlane = view == DispatchView.Yard ? 95f : 55f;
            bool warmHangar = view == DispatchView.Hangar;
            bool warmYard = view == DispatchView.Yard;
            camera.backgroundColor = warmHangar ? new Color32(58, 54, 72, 255)
                : warmYard ? new Color32(48, 44, 60, 255)
                : new Color32(38, 35, 48, 255);
            RenderSettings.fog = true;
            RenderSettings.fogColor = warmHangar ? new Color32(92, 82, 98, 255)
                : warmYard ? new Color32(76, 68, 84, 255)
                : new Color32(54, 50, 64, 255);
            RenderSettings.fogDensity = warmHangar ? .024f : warmYard ? .020f : .010f;
            if (view == DispatchView.Hangar && hangar == null) BuildHangar();
            if (view == DispatchView.Yard && yard == null) BuildYard();
            if (view == DispatchView.Bench && bench == null) BuildBench();
            if (view == DispatchView.ForkFitting) OpenForkBench(now);
            if (hangar != null) hangar.gameObject.SetActive(view == DispatchView.Hangar);
            if (yard != null) yard.gameObject.SetActive(view == DispatchView.Yard);
            if (bench != null) bench.gameObject.SetActive(view == DispatchView.Bench);
            if (forkBench != null) forkBench.gameObject.SetActive(view == DispatchView.ForkFitting);
        }

        internal void Hide()
        {
            if (Mode == DispatchView.None) return;
            HideMenuPanel();
            Mode = DispatchView.None;
            root.gameObject.SetActive(false);
            RenderSettings.sun = cachedSun;
            if (cachedSun != null) cachedSun.enabled = cachedSunEnabled;
            RenderSettings.fog = cachedFog;
            RenderSettings.fogColor = cachedFogColor;
            RenderSettings.fogDensity = cachedFogDensity;
            if (camera == null) return;
            camera.cullingMask = cachedMask;
            camera.orthographic = cachedOrtho;
            camera.fieldOfView = cachedLens;
            camera.nearClipPlane = cachedNear;
            camera.farClipPlane = cachedFar;
            camera.clearFlags = cachedClear;
            cameraData.antialiasing = cachedAA;
            camera.backgroundColor = cachedBackground;
            worldGrade?.SetShowroom(false);
        }

        private void BuildHangar()
        {
            hangar = Node(root, "Loading bay", Vector3.zero);
            var bayOffset = new Vector3(-4.15f, 0, 0);
            Transform bay = MachineModels.Build("ServiceBay", hangar, bayOffset);
            ApplyAfternoonBayPalette(bay);

            // Bring the warm afternoon yard foliage & orange blossoms naturally along the bay wall verges.
            YardPlanting.Border(hangar, new Vector3(-.65f, 0, -7.42f), Vector3.right, 10.6f, 11, 17);
            YardPlanting.Border(hangar, new Vector3(-13.8f, 0, -7.42f), Vector3.right, 4.3f, 5, 43);

            // High-detail curved-casting 3D industrial megastructures placed cleanly in screen-right (-X) with unobstructed hero framing.
            Transform boiler = MachineModels.Build("HeavySteamBoiler", hangar, new Vector3(-14.4f, 0f, -6.1f));
            boiler.localRotation = Quaternion.Euler(0f, 16f, 0f);
            Transform slagCar = MachineModels.Build("HeavySlagCar", hangar, new Vector3(-7.15f, 0f, 2.35f));
            slagCar.localRotation = Quaternion.Euler(0f, 68f, 0f);

            // Slanted afternoon golden volumetric god-rays cutting diagonally across the loading bay (kept crisp, never washing out press details).
            HangarSunShaft(hangar, new Vector3(-5.2f, 5.8f, -3.5f), 10.0f, 5.4f, Quaternion.Euler(14f, 12f, -24f),
                new Color(1.0f, .76f, .44f), .09f);
            HangarSunShaft(hangar, new Vector3(-2.4f, 5.8f, -4.5f), 9.6f, 5.6f, Quaternion.Euler(16f, 8f, -22f),
                new Color(1.0f, .62f, .34f), .16f);

            // Articulated X-skill heavy gantry drop-hammer press (riveted open-web gantry + guided DropHammerRig-style hammer on triple chromed rams).
            Transform pressRoot = Node(hangar, "Hydraulic Forge Press", new Vector3(-10.15f, 0f, -3.55f));
            pressRoot.localRotation = Quaternion.Euler(0f, 18f, 0f);
            MachineModels.Build("ForgePressFrame", pressRoot, Vector3.zero);
            hangarCrane = MachineModels.Build("ForgeHammerHead", pressRoot, new Vector3(0f, 2.74f, 0f));
            hammerFlash = Node(pressRoot, "Forge hammer impact flash", new Vector3(0f, 1.32f, .42f)).gameObject.AddComponent<Light>();
            hammerFlash.type = LightType.Point;
            hammerFlash.color = new Color32(255, 148, 48, 255);
            hammerFlash.range = 9.5f;
            hammerFlash.intensity = 0f;
            hammerSparks = BuildHammerBurstSparks(pressRoot, new Vector3(0f, 1.20f, .24f));

            // Deep vaulted 3D refractory furnace hearth lighting (rich warm orange-red depth, zero blown-out white & zero KilnCrawler).
            furnaceCoreLight = Node(hangar, "3D Furnace chamber hearth light", bayOffset + new Vector3(-.93f, 2.05f, -9.8f)).gameObject.AddComponent<Light>();
            furnaceCoreLight.type = LightType.Point;
            furnaceCoreLight.color = new Color32(255, 98, 26, 255);
            furnaceCoreLight.range = 13f;
            furnaceCoreLight.intensity = 24f;

            furnaceSpill = Node(hangar, "Light from furnace mouth", Vector3.zero).gameObject.AddComponent<Light>();
            furnaceSpill.type = LightType.Spot;

            Transform tractor = Node(hangar, "Forklift lift axis", Vector3.zero);
            tractor.localRotation = Quaternion.Euler(0, 14, 0);
            hangarRig = DemoVisualFactory.CreateForklift(tractor, operatorCab: true, showcase: true);

            // Real 3D headlamp & fender fog-lamp volumetric beams aligned to the clearance-fixed fender pods.
            for (int side = -1; side <= 1; side += 2)
            {
                HangarSunShaft(hangarRig.Body, new Vector3(side * .68f, 2.15f, .86f), 5.6f, 1.35f,
                    Quaternion.Euler(74f, side * 5f, 0f), new Color(1.0f, .82f, .46f), .18f);
                HangarSunShaft(hangarRig.Body, new Vector3(side * 1.32f, .62f, 1.80f), 3.8f, .95f,
                    Quaternion.Euler(78f, side * 4f, 0f), new Color(1.0f, .78f, .38f), .20f);
            }
            headlampSpot = Node(hangarRig.Body, "Headlamp floor beam", new Vector3(0f, 2.08f, .88f)).gameObject.AddComponent<Light>();
            headlampSpot.type = LightType.Spot;
            headlampSpot.color = new Color32(255, 220, 152, 255);
            headlampSpot.range = 14f;
            headlampSpot.spotAngle = 64f;
            headlampSpot.innerSpotAngle = 32f;
            headlampSpot.intensity = 18f;
            headlampSpot.transform.localRotation = Quaternion.Euler(19f, 0f, 0f);

            // Elevate the caged beacon slightly on the showcase rig so the strobe & sweep cone clear the tall mast cleanly.
            hangarRig.Beacon.localPosition = new Vector3(-.68f, 2.54f, -.56f);
            HangarSunShaft(hangarRig.Beacon, new Vector3(0f, .16f, .18f), 4.8f, 1.25f,
                Quaternion.Euler(82f, 0f, 0f), new Color(1.0f, .66f, .18f), .26f);
            beaconSweep = Node(hangarRig.Beacon, "Warning lamp sweep", new Vector3(0, .23f, 0)).gameObject.AddComponent<Light>();
            beaconSweep.type = LightType.Spot;
            beaconSweep.color = new Color32(255, 190, 86, 255);
            beaconSweep.range = 7.2f;
            beaconSweep.spotAngle = 64;
            beaconSweep.innerSpotAngle = 29;
            beaconSweep.transform.localRotation = Quaternion.Euler(14, 0, 0);

            // Restrained, realistic fine 3D particles: gentle furnace embers inside doorway, sunlit dust, and dual exhaust plumes.
            BuildHangarEmbers(hangar, new Vector3(-5.08f, 1.15f, -7.85f));
            BuildHangarDust(hangar, new Vector3(-1.2f, 2.3f, -1.6f));
            for (int side = -1; side <= 1; side += 2)
                BuildExhaustSteam(hangarRig.Body, new Vector3(side * 1.29f, 2.76f, -1.74f));

            SetLayer(hangar);
        }

        private void HangarSunShaft(Transform parent, Vector3 topCenter, float height, float width, Quaternion tilt, Color tint, float density)
        {
            GameObject volume = GameObject.CreatePrimitive(PrimitiveType.Cube);
            volume.name = "Volumetric light shaft";
            UnityEngine.Object.Destroy(volume.GetComponent<Collider>());
            volume.transform.SetParent(parent, false);
            volume.transform.localPosition = topCenter - tilt * (Vector3.up * (height * .46f));
            volume.transform.localRotation = tilt;
            volume.transform.localScale = new Vector3(width, height, width * .65f);
            var material = new Material(Resources.Load<Shader>("DispatchShaft"));
            material.SetColor("_Tint", tint);
            material.SetFloat("_Density", density);
            materials.Add(material);
            var renderer = volume.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private Material HangarParticleMaterial(float mode, float brightness, bool additive)
        {
            var shader = Resources.Load<Shader>("NightShiftFX");
            var mat = new Material(shader) { name = "HangarFX_" + mode };
            FoundryFxSurface.BindArt(mat);
            mat.SetFloat("_Mode", mode);
            mat.SetFloat("_Brightness", brightness);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.renderQueue = 3000;
            materials.Add(mat);
            return mat;
        }

        private void BuildHangarEmbers(Transform parent, Vector3 origin)
        {
            // Delicate, realistic slow-rising pinpoint embers drifting gently out of the 3D furnace bay (no giant streaks).
            Transform node = Node(parent, "Furnace Fine Embers", origin);
            var ps = node.gameObject.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.35f, .95f);
            main.startSize = new ParticleSystem.MinMaxCurve(.026f, .058f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .78f, .32f, .95f), new Color(1f, .38f, .08f, .85f));
            main.gravityModifier = -.04f;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.rateOverTime = 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(5.2f, 1.6f, 1.4f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-.25f, .35f);
            velocity.y = new ParticleSystem.MinMaxCurve(.35f, .85f);
            velocity.z = new ParticleSystem.MinMaxCurve(.25f, .95f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = .45f;
            noise.frequency = .55f;
            noise.scrollSpeed = .35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, .92f, .64f), 0f), new GradientColorKey(new Color(1f, .48f, .12f), .55f), new GradientColorKey(new Color(.8f, .18f, .04f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.90f, .15f), new GradientAlphaKey(.70f, .70f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = HangarParticleMaterial(0f, 1.95f, true);
        }

        private ParticleSystem BuildHammerBurstSparks(Transform parent, Vector3 origin)
        {
            // Realistic, tight, high-gravity blacksmith forging sparks localized around the glowing billet (zero screen-wide yellow bars!).
            Transform node = Node(parent, "Forge Hammer Fine Sparks", origin);
            var ps = node.gameObject.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .82f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 5.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(.020f, .046f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .92f, .56f, 1f), new Color(1f, .46f, .10f, 1f));
            main.gravityModifier = 2.35f;
            main.maxParticles = 96;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = .36f;
            node.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, .96f, .78f), 0f), new GradientColorKey(new Color(1f, .52f, .12f), .55f), new GradientColorKey(new Color(.75f, .16f, .03f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.85f, .50f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .024f;
            renderer.lengthScale = 1.35f;
            renderer.sharedMaterial = HangarParticleMaterial(7f, 2.8f, true);
            return ps;
        }

        private void BuildHangarDust(Transform parent, Vector3 center)
        {
            Transform node = Node(parent, "Sunlit 3D Dust", center);
            var ps = node.gameObject.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 8.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.05f, .22f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .085f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .88f, .64f, .55f), new Color(1f, .76f, .46f, .35f));
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.rateOverTime = 9f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(9.5f, 4.4f, 6.5f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = .28f;
            noise.frequency = .35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, .9f, .68f), 0f), new GradientColorKey(new Color(1f, .78f, .48f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.62f, .35f), new GradientAlphaKey(.55f, .7f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = HangarParticleMaterial(0f, 1.35f, true);
        }

        private void BuildExhaustSteam(Transform parent, Vector3 tip)
        {
            Transform node = Node(parent, "Diesel Exhaust Plume", tip);
            var ps = node.gameObject.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.75f, 1.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(.18f, .32f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(.76f, .72f, .74f, .24f);
            main.maxParticles = 36;

            var emission = ps.emission;
            emission.rateOverTime = 11f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = .06f;
            node.localRotation = Quaternion.Euler(-76f, 0f, 0f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, .55f), new Keyframe(1f, 2.6f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(.82f, .74f, .72f), 0f), new GradientColorKey(new Color(.68f, .64f, .72f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.26f, .18f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = HangarParticleMaterial(2f, 1.0f, false);
        }

        private void ApplyAfternoonBayPalette(Transform bay)
        {
            var clones = new Dictionary<string, Material>();
            foreach (MeshRenderer renderer in bay.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] slots = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null) continue;
                    string matName = slots[i].name;
                    if (!clones.TryGetValue(matName, out Material tuned))
                    {
                        tuned = TuneAfternoonBayMaterial(slots[i], matName);
                        clones[matName] = tuned;
                    }
                    if (tuned != null)
                    {
                        slots[i] = tuned;
                        changed = true;
                    }
                }
                if (changed) renderer.sharedMaterials = slots;
            }
        }

        private Material TuneAfternoonBayMaterial(Material source, string name)
        {
            Color? baseColor = null;
            Color? emission = null;
            float? smoothness = null;
            switch (name)
            {
                case "Mill_BaySlab":
                    baseColor = new Color32(174, 154, 146, 255);
                    smoothness = .16f;
                    break;
                case "Mill_BaySlabDark":
                    baseColor = new Color32(132, 122, 130, 255);
                    smoothness = .14f;
                    break;
                case "Mill_Slab":
                    baseColor = new Color32(94, 88, 106, 255);
                    break;
                case "Mill_SlabDark":
                    baseColor = new Color32(62, 60, 78, 255);
                    break;
                case "Mill_Cast":
                    // Deeper slate-violet steel backdrop so the sunlit forklift & golden furnace pop dramatically.
                    baseColor = new Color32(68, 72, 92, 255);
                    smoothness = .28f;
                    break;
                case "Mill_Ink":
                    baseColor = new Color32(36, 34, 48, 255);
                    break;
                case "Mill_EnamelDark":
                    baseColor = new Color32(52, 104, 96, 255);
                    break;
                case "Mill_Ochre":
                    baseColor = new Color32(246, 184, 68, 255);
                    break;
                case "Mill_Cold":
                    // Warm afternoon amber bar lamps matching the yard walls.
                    baseColor = new Color32(255, 198, 102, 255);
                    emission = new Color(2.45f, 1.12f, .28f);
                    smoothness = .70f;
                    break;
                default:
                    return null;
            }

            var copy = new Material(source) { name = name + " (Afternoon)" };
            if (baseColor.HasValue) copy.SetColor("_BaseColor", baseColor.Value);
            if (smoothness.HasValue) copy.SetFloat("_Smoothness", smoothness.Value);
            if (emission.HasValue) copy.SetColor("_EmissionColor", emission.Value);
            materials.Add(copy);
            return copy;
        }

        private Material Aperture(Transform parent, Vector3 position, Vector2 size)
        {
            var opening = GameObject.CreatePrimitive(PrimitiveType.Quad);
            opening.name = "Furnace aperture";
            UnityEngine.Object.Destroy(opening.GetComponent<Collider>());
            opening.transform.SetParent(parent, false);
            opening.transform.localPosition = position;
            opening.transform.localScale = new Vector3(size.x, size.y, 1);
            var aperture = new Material(Resources.Load<Shader>("FurnaceAperture"));
            materials.Add(aperture);
            var renderer = opening.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = aperture;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return aperture;
        }

        private void PoseHangar(float clock, float dt)
        {
            // Poised, zero-jitter heavy forklift showcase cycle (16s):
            // smooth rollout -> single clean damped brake dip -> smooth hydraulic lift with cargo & back-tilt lock
            // -> long hero hold -> smooth controlled lower -> steady return to bay.
            const float cycle = 16.0f;
            float time = Mathf.Repeat(clock, cycle);

            float forwardLeg = Between(time, .35f, 2.75f);
            float reverseLeg = Between(time, 11.40f, 14.60f);
            float travel = 1.62f * (forwardLeg - reverseLeg);

            hangarRig.Root.localPosition = Vector3.forward * (travel - 1.38f);
            hangarRig.Root.localRotation = Quaternion.identity;

            for (int i = 0; i < hangarRig.Wheels.Length; i++)
            {
                float radius = i < 2 ? .718f : .614f;
                hangarRig.Wheels[i].localRotation = Quaternion.AngleAxis(travel / radius * Mathf.Rad2Deg, Vector3.right);
            }

            // Smooth hydraulic carriage lift carrying the salvaged core (zero oscillation or jitter).
            float lift = Mathf.Clamp01(Between(time, 3.35f, 5.05f) - Between(time, 9.15f, 10.75f));
            hangarRig.Carriage.localPosition = Vector3.up * (.04f + .64f * lift);

            // Clean mast back-tilt lock when raised, smoothly leveled before lowering.
            float backTilt = -5.4f * (Between(time, 3.95f, 5.25f) - Between(time, 8.65f, 9.95f));
            hangarRig.Mast.localRotation = Quaternion.Euler(backTilt, 0, 0);

            // Smooth, heavy suspension pitch ONLY on actual deceleration/acceleration events (zero idle shaking).
            float launchPitch = -1.15f * Mathf.Sin(Between(time, .35f, 1.45f) * Mathf.PI);
            float brakePitch = 2.35f * DampedImpulse(time - 2.62f, 6.2f, 3.8f);
            float liftWeightPitch = .75f * lift;
            float parkPitch = -1.35f * DampedImpulse(time - 14.42f, 5.8f, 3.8f);
            float brakeSquash = -.018f * Mathf.Sin(Between(time, 2.45f, 3.25f) * Mathf.PI);

            hangarRig.Body.localPosition = new Vector3(0, .77f + brakeSquash, 0);
            hangarRig.Body.localRotation = Quaternion.Euler(launchPitch + brakePitch + liftWeightPitch + parkPitch, 0, 0);

            bool active = (time > .35f && time < 2.75f) || (time > 3.35f && time < 5.25f) ||
                          (time > 8.95f && time < 10.75f) || (time > 11.40f && time < 14.60f);
            beaconAngle = (beaconAngle + dt * (active ? 175f : 95f)) % 360f;
            hangarRig.Beacon.localRotation = Quaternion.Euler(0, beaconAngle, 0);

            // Articulated X-skill heavy gantry press cycle (every 5.5s): hammer rides strictly along guide columns (y = 1.20..2.74, zero clipping or ram poke-through).
            if (hangarCrane != null)
            {
                const float hammerPeriod = 5.5f;
                float cycleIndex = Mathf.Floor((clock + 1.4f) / hammerPeriod);
                float hTime = Mathf.Repeat(clock + 1.4f, hammerPeriod);
                float y;
                if (hTime < 2.2f)
                    y = Mathf.Lerp(1.20f, 2.74f, Between(hTime, .25f, 2.15f));
                else if (hTime < 2.75f)
                    y = 2.74f;
                else if (hTime < 2.98f)
                {
                    float drop = Mathf.InverseLerp(2.75f, 2.98f, hTime);
                    y = Mathf.Lerp(2.74f, 1.20f, drop * drop * drop);
                }
                else
                    y = 1.20f + Mathf.Abs(DampedImpulse(hTime - 2.98f, 24f, 12f)) * .05f;

                hangarCrane.localPosition = new Vector3(0f, y, 0f);
                if (hTime >= 2.98f && cycleIndex > lastHammerCycle)
                {
                    lastHammerCycle = cycleIndex;
                    hammerShock = 1f;
                    if (hammerSparks != null) hammerSparks.Emit(30);
                }
                hammerShock = Mathf.Max(0f, hammerShock - dt * 4.5f);
                if (hammerFlash != null) hammerFlash.intensity = hammerShock * hammerShock * 34f;
            }
        }

        private static float DampedImpulse(float age, float frequency, float damping) =>
            age <= 0f ? 0f : Mathf.Sin(age * frequency) * Mathf.Exp(-age * damping);

        private static float Between(float time, float from, float to) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, time));

        private void LightHangar(float clock)
        {
            float heat = .94f + .045f * Mathf.Sin(clock * 1.8f) + .022f * Mathf.Sin(clock * 4.9f);
            // High-contrast golden-hour raking sunlight for strong visual punch while preserving the warm afternoon palette.
            key.transform.rotation = Quaternion.Euler(30, 124, 0);
            key.color = Color.Lerp(new Color32(255, 206, 136, 255), new Color32(214, 228, 248, 255), grade);
            key.intensity = 2.05f + grade * .14f;
            // Restrained lavender-blue shadow fill so cool shadows stay rich without washing out contrast.
            SetSpot(fill, new Vector3(4.8f, 5.6f, 6.4f), new Vector3(0, 1.15f, .45f), 17, 68, 7.2f,
                Color.Lerp(new Color32(166, 178, 234, 255), new Color32(164, 202, 234, 255), grade));
            // Crisp golden-amber hero rim light sculpting the forklift silhouette & carried core.
            SetSpot(rim, new Vector3(-2.5f, 3.45f, -3.5f), new Vector3(0, 1.72f, .48f), 14, 64,
                22.0f - grade * 4.0f, Color.Lerp(new Color32(255, 184, 96, 255), new Color32(138, 214, 216, 255), grade));
            // Dramatic fiery furnace backlight pouring out from the true 3D chamber onto the concrete & rear tires.
            SetSpot(furnaceSpill, new Vector3(-4.93f, 2.24f, -6.72f), new Vector3(-.48f, 0, -.9f),
                14, 92, Mathf.Lerp(42f * heat, 6.5f, grade), new Color32(255, 118, 42, 255));
            if (furnaceCoreLight != null)
                furnaceCoreLight.intensity = Mathf.Lerp(26f * heat, 8f, grade);
            beaconSweep.intensity = 3.2f;
            if (furnaceLook != null)
            {
                furnaceLook.SetFloat("_Phase", clock);
                furnaceLook.SetFloat("_Cool", grade);
            }
        }

        private Transform HazeSheet(Transform parent, string name, Vector3 pos, Vector2 size,
            float seed, float density, float embers, out Material material)
        {
            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plane.name = name;
            UnityEngine.Object.Destroy(plane.GetComponent<Collider>());
            plane.transform.SetParent(parent, false);
            plane.transform.localPosition = pos;
            plane.transform.localScale = new Vector3(size.x, size.y, 1);
            material = new Material(Resources.Load<Shader>("DispatchHaze"));
            material.SetFloat("_Seed", seed);
            material.SetFloat("_Opacity", density);
            material.SetFloat("_Embers", embers);
            materials.Add(material);
            var renderer = plane.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return plane.transform;
        }

        private void SteamSheet(int index, Vector3 pos, Vector2 size, float density, float embers)
        {
            steam[index] = HazeSheet(hangar, "Furnace exhaust layer " + index, pos, size,
                index * 9.62f + .75f, density, embers, out steamLook[index]);
        }

        private void TickSteam(float clock)
        {
            for (int i = 0; i < steam.Length; i++)
            {
                if (steam[i] == null || steamLook[i] == null) continue;
                steam[i].rotation = camera.transform.rotation;
                steamLook[i].SetFloat("_Phase", clock);
                steamLook[i].SetColor("_Tint", Color.Lerp(new Color(.82f, .52f, .31f), new Color(.48f, .54f, .60f), grade));
            }
        }

        private void BuildBench()
        {
            bench = Node(root, "Inspection bench", Vector3.zero);
            MachineModels.Build("InspectionStand", bench, Vector3.zero);
            turntable = Node(bench, "Turntable", Vector3.up * .565f);
            platen=WorkshopDressing.Platen(bench);
            SetLayer(bench);
            var lens = Node(bench, "Inspection optics", Vector3.zero).gameObject.AddComponent<Volume>();
            lens.gameObject.layer = camera.gameObject.layer;
            lens.isGlobal = true;
            lens.priority = 15;
            inspectionProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            lens.sharedProfile = inspectionProfile;
            var depth = inspectionProfile.Add<DepthOfField>();
            depth.mode.Override(DepthOfFieldMode.Gaussian);
            depth.gaussianStart.Override(9.2f);
            depth.gaussianEnd.Override(12.8f);
            depth.gaussianMaxRadius.Override(1f);
            depth.highQualitySampling.Override(true);
        }

        private void SwapTool(int index, float now)
        {
            if (selectedTool >= 0 && tools[selectedTool] != null)
            {
                tools[selectedTool].gameObject.SetActive(false);
                if (selectedTool > SalvagePreviewIndex)
                {
                    UnityEngine.Object.Destroy(tools[selectedTool].gameObject);
                    tools[selectedTool] = null;
                }
            }
            selectedTool = index;
            switchedAt = now;
            inspectionAngle = 0;
            if (tools[index] == null)
            {
                Transform tool = Node(turntable, "Inspection pivot", Vector3.zero);
                if (index < MachineModels.Bench.Length)
                {
                    Transform model = MachineModels.Build(MachineModels.Bench[index], tool, Vector3.zero);
                    SeatModel(model, index == 8 || index == 10 ? 2.46f : 3.12f);
                }
                else if (index == SalvagePreviewIndex)
                {
                    Transform model = MachineModels.Build("SalvageCoupling", tool, Vector3.zero);
                    SeatAssembly(model);
                }
                else if(index > SalvagePreviewIndex)
                {
                    int number = index - SalvagePreviewIndex;
                    var stand = Node(tool,"Chief",Vector3.zero);
                    FactorySculpt.Build(stand,stand,number,"Boss");
                    SeatAssembly(stand);
                    // Preserve the contact plane after centering. Extra clearance for the two wide horn tips.
                    float framing = number==1 ? .69f : .73f;
                    stand.localScale *= framing;
                    stand.localPosition *= framing;
                }
                else if (index >= MachineModels.Bench.Length + 6)
                {
                    var stand = Node(tool, "Machine cradle", Vector3.zero);
                    var rig = stand.gameObject.AddComponent<NightMachineRig>();
                    rig.Assemble(NightMachineRig.Kinds[index - MachineModels.Bench.Length - 6], Node(stand, "Assembly", Vector3.zero), true);
                    SeatAssembly(stand);
                }
                else
                {
                    int specimen = index - MachineModels.Bench.Length;
                    bool pair = specimen >= BreakerYard.Kinds.Length;
                    for (int i=0; i<(pair ? 2 : 1); i++)
                    {
                        EnemyRole kind = BreakerYard.Kinds[(specimen+i)%BreakerYard.Kinds.Length];
                        Transform stand = Node(tool, kind.ToString(), pair ? new Vector3(i==0 ? -.88f : .88f, 0, i==0 ? .21f : -.21f) : Vector3.zero);
                        var assembly = stand.gameObject.AddComponent<BreakerRig>();
                        assembly.Assemble(kind,Node(stand,"Body",Vector3.zero));
                        assembly.OnBench = true;
                        stand.localRotation=Quaternion.Euler(0,i==0 ? -15 : 21,0);
                        stand.localScale=Vector3.one*(pair ? .79f : kind==EnemyRole.BellowsMoth ? 1.24f : 1.47f);
                    }
                }
                SetLayer(tool);
                tools[index] = tool;
            }
            tools[index].gameObject.SetActive(true);
        }

        private static void SeatAssembly(Transform stand)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (var filter in stand.GetComponentsInChildren<MeshFilter>())
            {
                Bounds box = filter.sharedMesh.bounds;
                Matrix4x4 toSeat = stand.parent.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 side = new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                    Vector3 corner = toSeat.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents,side));
                    if(first) { bounds = new Bounds(corner,Vector3.zero); first = false; }
                    else bounds.Encapsulate(corner);
                }
            }
            float scale = Mathf.Min(3.18f/Mathf.Max(.01f,bounds.size.x,bounds.size.z),1.92f/Mathf.Max(.01f,bounds.size.y));
            stand.localScale *= scale;
            stand.localPosition -= new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
        }

        private static void SeatModel(Transform model, float width)
        {
            var filter = model.GetComponentInChildren<MeshFilter>();
            Bounds source = filter.sharedMesh.bounds;
            Matrix4x4 toSeat = model.parent.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var bounds = new Bounds(toSeat.MultiplyPoint3x4(source.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var side = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                bounds.Encapsulate(toSeat.MultiplyPoint3x4(source.center + Vector3.Scale(source.extents, side)));
            }
            Vector3 seat = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            float fit = Mathf.Min(width / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, .01f),
                2.19f / Mathf.Max(bounds.size.y, .01f));
            model.localScale *= fit;
            model.localPosition -= seat * fit;
        }

        private Light Spot(string name)
        {
            Light light = Node(root, name, Vector3.zero).gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.shadows = LightShadows.None;
            return light;
        }

        private static void SetSpot(Light light, Vector3 from, Vector3 to, float distance, float angle, float intensity, Color color)
        {
            light.transform.localPosition = from;
            light.transform.localRotation = Quaternion.LookRotation(to - from);
            light.range = distance;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * .59f;
            light.intensity = intensity;
            light.color = color;
        }

        private static Transform Node(Transform parent, string name, Vector3 point)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = point;
            child.gameObject.layer = Layer;
            return child;
        }

        private static void SetLayer(Transform item)
        {
            item.gameObject.layer = Layer;
            foreach (Transform child in item) SetLayer(child);
        }

        public void Dispose()
        {
            Hide();
            UnityEngine.Object.Destroy(root.gameObject);
            if (panelMesh != null) UnityEngine.Object.Destroy(panelMesh);
            if (platen != null) UnityEngine.Object.Destroy(platen);
            if (fastenerMesh != null) UnityEngine.Object.Destroy(fastenerMesh);
            foreach (Material material in materials) UnityEngine.Object.Destroy(material);
            if (inspectionProfile == null) return;
            foreach (VolumeComponent effect in inspectionProfile.components) UnityEngine.Object.Destroy(effect);
            UnityEngine.Object.Destroy(inspectionProfile);
        }
    }
}
