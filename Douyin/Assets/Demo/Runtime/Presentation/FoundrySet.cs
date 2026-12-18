using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    // Model positions are outside the driving lanes and remain independent of collision and navigation.
    internal sealed class FoundrySet : MonoBehaviour
    {
        private enum Machine { Switchgear, Drum, Cells, Pump, Press, Exchanger, Truss, Kiln, Wagon, Desk }

        private static readonly string[] Models =
        {
            "MillSwitchgear", "MillSteamDrum", "MillCellRack", "MillCompressor", "MillForge",
            "MillExchanger", "MillTruss", "MillKiln", "MillSlagCar", "MillControlDesk"
        };

        private enum Air { Dry, Steam, Furnace }

        private readonly struct Install
        {
            internal readonly Machine Model;
            internal readonly float X, Z, Yaw, Scale;
            internal Install(Machine model, float x, float z, float yaw, float scale)
            {
                Model = model; X = x; Z = z; Yaw = yaw; Scale = scale;
            }
        }

        private readonly struct Dressing
        {
            internal readonly Air Atmosphere;
            internal readonly Install[] Machines;
            internal Dressing(Air atmosphere, params Install[] machines)
            {
                Atmosphere = atmosphere;
                Machines = machines;
            }
        }

        private static Install At(Machine model, float x, float z, float yaw = 180, float scale = 1) =>
            new Install(model, x, z, yaw, scale);

        // Ordered by ShiftRoute.Stops. Main mass, working side and silhouette change with the room.
        private static readonly Dressing[] Sites =
        {
            new Dressing(Air.Dry,     At(Machine.Truss,-9,12.4f,161,1.21f), At(Machine.Wagon,-14,6,90), At(Machine.Desk,-5,12.3f)),
            new Dressing(Air.Furnace, At(Machine.Kiln,-8,12.6f,165,1.30f), At(Machine.Wagon,-13.2f,7.9f,71), At(Machine.Truss,7.4f,12.2f)),
            new Dressing(Air.Steam,   At(Machine.Pump,-13.4f,23,110,1.10f), At(Machine.Desk,-7,24.2f), At(Machine.Exchanger,7,23.3f,155)),
            new Dressing(Air.Dry,     At(Machine.Truss,-14,33,158,1.42f), At(Machine.Wagon,-13.2f,27,90), At(Machine.Wagon,6,35,147)),
            new Dressing(Air.Furnace, At(Machine.Press,-7.6f,9.1f,150,1.37f), At(Machine.Press,-11.2f,4.3f,100), At(Machine.Truss,4.0f,9.6f)),
            new Dressing(Air.Dry,     At(Machine.Switchgear,2.1f,9.7f,174,1.23f), At(Machine.Cells,-10.5f,6.5f,90), At(Machine.Desk,-7,10)),
            new Dressing(Air.Dry,     At(Machine.Exchanger,-10.1f,-3.5f,90,1.22f), At(Machine.Exchanger,-10.1f,2.1f,90), At(Machine.Desk,-8,9.4f)),
            new Dressing(Air.Steam,   At(Machine.Truss,-11.4f,1,90,1.27f), At(Machine.Truss,8.0f,8.8f,166), At(Machine.Drum,-8,8.6f)),
            new Dressing(Air.Furnace, At(Machine.Press,-10.6f,4.2f,90,1.42f), At(Machine.Press,3.8f,10.2f), At(Machine.Kiln,-5,9.6f,165,.91f)),
            new Dressing(Air.Furnace, At(Machine.Kiln,-10.8f,5.4f,118,1.19f), At(Machine.Exchanger,2,9.5f,171,.94f), At(Machine.Truss,9,10.5f,155)),
            new Dressing(Air.Dry,     At(Machine.Switchgear,-6.5f,11,180,1.22f), At(Machine.Switchgear,-1,11,180,1.08f), At(Machine.Cells,-15.4f,2.8f,90)),
            new Dressing(Air.Steam,   At(Machine.Drum,-15.6f,-2,90,1.27f), At(Machine.Drum,-15.2f,3.5f,90,1.06f), At(Machine.Exchanger,2,11.2f)),
            new Dressing(Air.Dry,     At(Machine.Cells,-8.3f,10.8f,176,1.28f), At(Machine.Cells,-4,11,180,1.20f), At(Machine.Truss,6.4f,11.4f,166,1.22f)),
            new Dressing(Air.Furnace, At(Machine.Press,-6.4f,11.1f,166,1.40f), At(Machine.Press,3,11.1f,194,1.23f), At(Machine.Drum,-15.4f,2.9f,90)),
            new Dressing(Air.Steam,   At(Machine.Pump,-15.7f,-2,90,1.26f), At(Machine.Pump,-15.5f,3.1f,108), At(Machine.Exchanger,-4,10.8f,180,1.18f)),
            new Dressing(Air.Steam,   At(Machine.Exchanger,-15.5f,-1.4f,90,1.35f), At(Machine.Drum,-4.4f,10.9f,180,.92f), At(Machine.Truss,5.6f,10.7f,173,.90f)),
            new Dressing(Air.Furnace, At(Machine.Truss,-6,10.8f,155,1.35f), At(Machine.Press,-15.3f,4.9f,90,1.19f), At(Machine.Kiln,4.3f,11.3f)),
            new Dressing(Air.Dry,     At(Machine.Switchgear,-5.5f,10.9f,180,1.18f), At(Machine.Pump,4.6f,11.2f,180,1.07f), At(Machine.Cells,-15.3f,-2.6f,90,1.15f)),
            new Dressing(Air.Furnace, At(Machine.Kiln,-7.4f,11.2f,171,1.35f), At(Machine.Wagon,-15.2f,-2.5f,90,.92f), At(Machine.Wagon,3.4f,10.8f,168)),
            new Dressing(Air.Dry,     At(Machine.Switchgear,-15.5f,1.2f,90,1.28f), At(Machine.Switchgear,-5.2f,11.2f,193), At(Machine.Desk,1.8f,10.7f,182,1.16f)),
            new Dressing(Air.Dry,     At(Machine.Truss,-15.6f,0,91,1.17f), At(Machine.Wagon,-5.4f,10.85f,169,1.10f), At(Machine.Desk,4.2f,10.8f)),
            new Dressing(Air.Dry,     At(Machine.Press,-15.4f,2.5f,90,1.18f), At(Machine.Truss,-6.8f,10.9f,164,1.28f), At(Machine.Exchanger,4.6f,10.9f,165,1.02f)),
            new Dressing(Air.Furnace, At(Machine.Kiln,-12,11.1f,151,1.43f), At(Machine.Press,-5.7f,11.1f,179,1.14f), At(Machine.Wagon,1.5f,11.1f)),
            new Dressing(Air.Dry,     At(Machine.Truss,-3.4f,11.2f,167,1.48f), At(Machine.Wagon,-15.3f,-3.3f,90), At(Machine.Wagon,-15.3f,4.5f,90,.89f)),
            new Dressing(Air.Steam,   At(Machine.Truss,-8.7f,11.1f,173,1.35f), At(Machine.Truss,4.8f,11.3f,189,1.10f), At(Machine.Pump,-15.5f,2.8f,91)),
            new Dressing(Air.Dry,     At(Machine.Desk,-5.3f,10.9f,170,1.25f), At(Machine.Desk,-9.0f,10.9f,187), At(Machine.Switchgear,2.4f,10.9f,180,1.25f)),
            new Dressing(Air.Steam,   At(Machine.Pump,-7.2f,11.0f,180,1.24f), At(Machine.Press,2.8f,11,192,1.14f), At(Machine.Wagon,-15.5f,1,90)),
            new Dressing(Air.Dry,     At(Machine.Truss,-6.0f,11.0f,172,1.34f), At(Machine.Truss,-15.8f,2.6f,86,1.16f), At(Machine.Cells,4.2f,11,182)),
            new Dressing(Air.Steam,   At(Machine.Drum,-6.7f,11,164,1.31f), At(Machine.Drum,-11.2f,11.2f,180,1.03f), At(Machine.Exchanger,2.1f,11,176,1.17f)),
            new Dressing(Air.Furnace, At(Machine.Truss,-6.5f,11,166,1.48f), At(Machine.Truss,5.4f,11.2f,193,1.26f), At(Machine.Kiln,-15.5f,4.8f,90,1.19f))
        };

        private ParticleSystem plume;
        private AudioSource ambient;
        private DemoGame owner;
        private Air atmosphere;

        internal static FoundrySet Mount(DemoGame game, ShiftLeg leg)
        {
            int index = ShiftRoute.Number(leg) - 1;
            if (index < 0 || index >= Sites.Length) return null;
            Dressing design = Sites[index];
            var root = ShiftWorld.Node(game.RunWorld, "Foundry scenery", Vector3.zero);
            var set = root.gameObject.AddComponent<FoundrySet>();
            set.owner = game;
            set.atmosphere = design.Atmosphere;
            for (int i = 0; i < design.Machines.Length; i++)
            {
                var part = design.Machines[i];
                float x = part.X, z = part.Z, yaw = part.Yaw;
                if (index >= 10 && i == 0)
                {
                    Vector3 entry = FactoryPlan.For(leg).At('S');
                    x = Mathf.Clamp(entry.x - 4.5f, -14.2f, 11.5f);
                    z = -12.78f;
                    yaw = 155f + (part.Yaw - 165f) * .45f;
                }
                var asset = MachineModels.Build(Models[(int)part.Model], root, new Vector3(x, 0, z));
                asset.localRotation = Quaternion.Euler(0, yaw, 0);
                asset.localScale = Vector3.one * part.Scale;
                if (i == 0) set.LightAndAir(asset, part.Model);
            }
            return set;
        }

        private void LightAndAir(Transform main, Machine model)
        {
            Color warmth = atmosphere == Air.Furnace ? new Color(1f, .36f, .13f) :
                atmosphere == Air.Steam ? new Color(.46f, .76f, .84f) : new Color(.75f, .84f, .77f);
            var lamp = ShiftWorld.Node(main, "Practical key", new Vector3(0, 2.0f, 1.07f)).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = warmth;
            lamp.range = 8.4f;
            lamp.intensity = 3.2f;
            lamp.shadows = LightShadows.None;
            string clip = atmosphere == Air.Furnace ? "bay_furnace" : atmosphere == Air.Steam ? "bay_steam" : "bay_motor";
            ambient = owner.Sound.Ambient(main, clip);
            if (atmosphere == Air.Dry) return;
            float cap = model == Machine.Kiln ? 3.45f : model == Machine.Drum ? 2.85f : 2.65f;
            var outlet = ShiftWorld.Node(main, "Exhaust", new Vector3(.55f, cap, -.38f));
            plume = outlet.gameObject.AddComponent<ParticleSystem>();
            var settings = plume.main;
            settings.loop = true;
            settings.startLifetime = new ParticleSystem.MinMaxCurve(1.15f, 2.7f);
            settings.startSpeed = new ParticleSystem.MinMaxCurve(.32f, .78f);
            settings.startSize = new ParticleSystem.MinMaxCurve(.43f, .86f);
            settings.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            settings.startColor = atmosphere == Air.Furnace ? new Color(.53f,.37f,.29f,.19f) : new Color(.60f,.71f,.71f,.22f);
            settings.simulationSpace = ParticleSystemSimulationSpace.World;
            settings.maxParticles = 16;
            var emission = plume.emission;
            emission.rateOverTime = atmosphere == Air.Furnace ? 3.1f : 5.2f;
            var shape = plume.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = .14f;
            shape.rotation = new Vector3(-80, 0, 0);
            var alpha = plume.colorOverLifetime;
            alpha.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(.06f, 0), new GradientAlphaKey(1, .20f), new GradientAlphaKey(0, 1) });
            alpha.color = fade;
            var growth = plume.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1.55f, AnimationCurve.EaseInOut(0, .30f, 1, 1));
            var renderer = plume.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = FoundryFxSurface.ExhaustMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (renderer.sharedMaterial == null) renderer.enabled = false;
        }

        private void LateUpdate()
        {
            if (ambient == null) return;
            // Keep UI clicks and music audible while the combat view is paused or covered.
            ambient.mute = !owner.Playing || !Application.isFocused && Application.platform != RuntimePlatform.WebGLPlayer;
        }
    }
}
