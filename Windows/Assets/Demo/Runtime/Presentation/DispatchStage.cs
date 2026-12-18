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
        private VolumeProfile inspectionProfile;
        private Transform yard, hangar, bench, turntable;
        private Mesh platen;
        private float hangarClock;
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

        readonly DemoAudio shopSound;
        internal DispatchStage(Camera target, Transform owner, DemoAudio audio)
        {
            shopSound = audio;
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
                    RunArrival(workshopMenu,shotCut);
                    return;
            }

            Quaternion angle = Quaternion.LookRotation(-offset);
            float halfHeight = offset.magnitude * Mathf.Tan(lens * .5f * Mathf.Deg2Rad);
            Vector3 point = root.TransformPoint(focus + offset -
                angle * new Vector3(halfHeight * camera.aspect * shift, halfHeight * rise));
            // Snap between sets while preserving the eased movement within each shot.
            float cameraEase = shotCut || !motion ? 1f : 1f - Mathf.Exp(-9.5f * dt);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(camera.transform.position, point, cameraEase),
                Quaternion.Slerp(camera.transform.rotation, angle, cameraEase));
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, lens, cameraEase);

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
            if(Mode==DispatchView.Hangar)LeaveDay();
            Mode = view;
            switchedAt = now;
            if (view == DispatchView.Hangar)
            {
                hangarClock = 3;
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
            camera.backgroundColor = warmHangar ? new Color32(232, 240, 250, 255)
                : warmYard ? new Color32(48, 44, 60, 255)
                : new Color32(38, 35, 48, 255);
            RenderSettings.fog = true;
            RenderSettings.fogColor = warmHangar ? new Color32(220, 227, 236, 255)
                : warmYard ? new Color32(76, 68, 84, 255)
                : new Color32(54, 50, 64, 255);
            RenderSettings.fogDensity = warmHangar ? 0f : warmYard ? .020f : .010f;
            if(warmHangar){if(hangar==null)BuildHangar();EnterDay();}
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
            if(Mode==DispatchView.Hangar)LeaveDay();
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
            main.startColor = new Color(.80f, .82f, .85f, .118f);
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
            if(dayProfile){
                foreach(var part in dayProfile.components)UnityEngine.Object.Destroy(part);
                UnityEngine.Object.Destroy(dayProfile);
            }
            foreach(var m in lobbyMeshes)UnityEngine.Object.Destroy(m);
            if (platen != null) UnityEngine.Object.Destroy(platen);
            if (fastenerMesh != null) UnityEngine.Object.Destroy(fastenerMesh);
            foreach (Material material in materials) UnityEngine.Object.Destroy(material);
            if (inspectionProfile == null) return;
            foreach (VolumeComponent effect in inspectionProfile.components) UnityEngine.Object.Destroy(effect);
            UnityEngine.Object.Destroy(inspectionProfile);
        }
    }
}
