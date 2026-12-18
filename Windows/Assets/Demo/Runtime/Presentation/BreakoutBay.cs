using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    internal sealed class BreakoutBay
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private readonly Transform lockBar, cab, platform, isolator;
        private readonly BoxCollider cabBlocker, platformBlocker;
        private readonly Renderer[] lamps;
        private readonly GroundOutline current;
        private Color railTint;

        internal BreakoutBay(Transform lockBar, Transform cab, Transform platform, Transform isolator,
            Renderer[] lamps, GroundOutline current)
        {
            this.lockBar = lockBar;
            this.cab = cab;
            this.platform = platform;
            this.isolator = isolator;
            this.lamps = lamps;
            this.current = current;
            cabBlocker = cab.GetComponentInChildren<BoxCollider>();
            platformBlocker = platform.GetComponentInChildren<BoxCollider>();
            SwitchCharge(RailCharge.Idle);
        }

        internal void ShowLatch(int strength)
        {
            lockBar.localRotation = Quaternion.Euler(strength < 2 ? -16f : 0, 0, strength < 2 ? 8f : 0);
            lockBar.gameObject.SetActive(strength > 0);
        }

        internal void OpenCab(float motion)
        {
            RollDoor(cab, cabBlocker, 2.92f, motion, .56f);
        }

        internal void OpenPlatform(float motion)
        {
            RollDoor(platform, platformBlocker, 2.48f, motion, .69f);
        }

        private static void RollDoor(Transform leaf, BoxCollider blocker, float height, float motion, float clearance)
        {
            float rolled = Mathf.SmoothStep(0f, 1f, motion);
            leaf.localPosition = Vector3.up * (height * rolled);
            leaf.localScale = new Vector3(1, Mathf.Max(.001f, 1 - rolled), 1);
            blocker.enabled = motion < clearance;
            if (motion >= 1f) leaf.gameObject.SetActive(false);
        }

        internal void DropIsolator() => isolator.localRotation = Quaternion.Euler(54f, 0, 0);

        internal void SwitchCharge(RailCharge phase)
        {
            Color color = phase == RailCharge.Live ? new Color(1f, .18f, .09f) :
                phase == RailCharge.Charging ? new Color(1f, .60f, .19f) :
                phase == RailCharge.Isolated ? new Color(.43f, 1f, .71f) : new Color(.27f, .70f, .72f);
            properties.SetColor(BaseColor, color * .79f);
            properties.SetColor(Emission, color * (phase == RailCharge.Live ? 1.35f : .42f));
            foreach (Renderer lamp in lamps) lamp.SetPropertyBlock(properties);
            railTint = color;
            if (phase == RailCharge.Live || phase == RailCharge.Charging)
                PulseRail(phase, 0);
            else current.Hide();
        }

        internal void PulseRail(RailCharge phase, float time)
        {
            if (phase != RailCharge.Live && phase != RailCharge.Charging) return;
            float strength = .66f + .34f * Mathf.Sin(time * (phase == RailCharge.Live ? 8f : 4f));
            railTint.a = (phase == RailCharge.Live ? .73f : .40f) + .18f * strength;
            current.Colorize(railTint);
            current.Lane(At(BreakoutRun.RailX, -9.33f), Vector3.forward, 19.46f, BreakoutRun.RailHalfWidth);
        }
    }

    public static partial class DemoVisualFactory
    {
        internal static BreakoutBay CreateBreakoutBay(Transform parent)
        {
            var root = Node(parent, "EastTransferStation", Vector3.zero);
            Part(root, "Yard apron", "surface", new Vector3(0, -.28f, 0), new Vector3(82, 1, 64), "apron");
            Part(root, "Service deck", "surface", new Vector3(0, .012f, 0), new Vector3(35, 1, 25), "deck");
            // Inner 26m x 20m curbs removed so Breakout bay opens into the full compound!
            Container(root, new Vector3(-15.3f, -.25f, -2.6f), new Vector3(3.2f, 2.85f, 7.6f), "marine", 0f);
            Container(root, new Vector3(4.9f, -.25f, 13.1f), new Vector3(8.5f, 2.8f, 2.6f), "oxide", 0f);
            Container(root, new Vector3(15.1f, -.25f, 4.85f), new Vector3(2.95f, 2.9f, 7.9f), "marine", 0f);
            WorkshopBench(root, new Vector3(-10.9f, 0f, -1.25f), 0f);
            Gantry(root, new Vector3(7.95f, 0f, 8.66f));
            WorkFlood(root, new Vector3(-10.4f, 5.8f, -8.0f), new Vector3(-6.3f, .35f, -3.2f), 55f, 20f, castShadows: true);
            WorkFlood(root, new Vector3(8.55f, 6.2f, 8f), new Vector3(7.7f, .45f, 3.2f), 62f, 20f, castShadows: true);

            var garage = Node(root, "Loader garage", At(-4.45f, -5.43f));
            Transform shutter = MakeTransferDoor(garage, "Service shutter", 3.55f, 2.92f);
            for (int side = -1; side <= 1; side += 2)
            {
                Obstacle(garage, "Guide column", new Vector3(0, 1.48f, side * 2.06f),
                    new Vector3(.67f, 2.96f, .66f), "marine");
                Part(garage, "Shutter motor", "bevel", new Vector3(0, 2.95f, side * 1.76f),
                    new Vector3(.89f, .74f, .44f), "ochre");
                Part(garage, "Horizontal guide", "bevel", new Vector3(1.16f, 2.98f, side * 1.77f),
                    new Vector3(2.43f, .18f, .18f), "brightSteel");
            }
            Part(garage, "Shutter lintel", "bevel", new Vector3(0, 3.09f, 0), new Vector3(.87f, .46f, 4.34f), "marine");
            Part(root, "Loading apron", "cube", new Vector3(-2.65f, .035f, -5.43f),
                new Vector3(3.75f, .027f, 2.43f), "dark");
            for (int rung = 0; rung < 13; rung++)
                Part(root, "Apron bearing rib", "bevel", new Vector3(-4.28f + rung * .28f, .056f, -5.43f),
                    new Vector3(.085f, .021f, 2.27f), "steel");

            Transform lockHousing = Node(root, "Release linkage", BreakoutRun.Latch);
            if (!BreakoutModels.Fit(lockHousing, "LatchStand"))
                Part(lockHousing, "Lock saddle", "bevel", new Vector3(0f, .34f, 0), new Vector3(.39f, .68f, .49f), "dark");
            Transform lockBar = Node(lockHousing, "Shearing pin", Vector3.up * .74f);
            if (!BreakoutModels.Fit(lockBar, "LatchPin"))
                Part(lockBar, "Release bolt", "bevel", Vector3.zero, new Vector3(.62f, .18f, .31f), "yellow");
            Part(root, "Hydraulic feed", "cube", new Vector3(-5.142f, .044f, -5.43f), new Vector3(1.63f, .038f, .13f), "ochre");

            var isolation = Node(root, "Track isolator", BreakoutRun.Isolator);
            if (!BreakoutModels.Fit(isolation, "Isolator"))
                Part(isolation, "Isolator plinth", "bevel", Vector3.up * .11f, new Vector3(.95f, .22f, .92f), "dark");
            Transform lever = Node(isolation, "Breaker handle", new Vector3(-.13f, .92f, .09f));
            Part(lever, "Throw lever", "bevel", new Vector3(0, .23f, .09f), new Vector3(.11f, .44f, .12f), "brightSteel");
            Part(lever, "Insulated grip", "bevel", new Vector3(0, .43f, .09f), new Vector3(.31f, .13f, .13f), "ochre");

            var lamps = new Renderer[11];
            lamps[0] = Part(isolation, "Breaker status", "bevel", new Vector3(-.12f, 1.23f, -.09f),
                new Vector3(.37f, .07f, .15f), "energy").GetComponent<Renderer>();
            var track = Node(root, "Insulated power track", At(BreakoutRun.RailX, .4f));
            Part(track, "Cable trench", "cube", new Vector3(0, .040f, 0), new Vector3(2.38f, .038f, 19.49f), "dark");
            for (int i = 0; i < 30; i++)
            {
                float z = -9.28f + i * .64f;
                Part(track, "Junction grating", "bevel", new Vector3(0, .061f, z), new Vector3(2.37f, .045f, .124f), "steel");
                if (i % 3 != 0) continue;
                float x = (i % 2 == 0 ? -1 : 1) * 1.23f;
                lamps[1 + i / 3] = Part(track, "Status stud", "bevel", new Vector3(x, .075f, z),
                    new Vector3(.31f, .072f, .33f), "energy").GetComponent<Renderer>();
            }
            for (int side = -1; side <= 1; side += 2)
                Part(track, "Copper feed rail", "bevel", new Vector3(.87f * side, .086f, 0),
                    new Vector3(.15f, .07f, 19.43f), "ochre");
            var chargeFootprint = new GroundOutline(track, "Insulated track coverage", DemoGame.Danger, .11f);

            var platform = Node(root, "Loading platform", BreakoutRun.Platform);
            Part(platform, "Loading mat", "cube", new Vector3(0, .04f, 0), new Vector3(4.6f, .05f, 4.7f), "marine");
            var throat = Node(platform, "Platform gate guides", new Vector3(-2.05f, 0, 0));
            Transform eastGate = MakeTransferDoor(throat, "Platform gate", 4.55f, 2.48f);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(platform, "Dock bumper", "bevel", new Vector3(0f, .25f, side * 2.35f), new Vector3(4f, .45f, .26f), "steel");
                Part(throat, "Gate upright", "bevel", new Vector3(0, 1.62f, side * 2.42f), new Vector3(.6f, 3.22f, .40f), "marine");
                Part(platform, "Dock arrival strip", "cube", new Vector3(.46f, .076f, side * 1.86f), new Vector3(2.9f, .03f, .15f), "energy");
            }
            Part(throat, "Dock beam", "bevel", new Vector3(0, 3.21f, 0), new Vector3(.67f, .34f, 5.25f), "marine");
            return new BreakoutBay(lockBar, shutter, eastGate, lever, lamps, chargeFootprint);
        }

        private static Transform MakeTransferDoor(Transform frame, string label, float width, float height)
        {
            Transform door = Node(frame, label, Vector3.zero);
            Obstacle(door, "Sliding backplate", Vector3.up * (height * .5f),
                new Vector3(.29f, height, width), "marine");
            for (int i = 0; i < 6; i++)
                Part(door, "Formed shutter rib", "bevel", new Vector3(-.147f, .25f + i * (height - .35f) / 6f, 0),
                    new Vector3(.16f, .13f, width - .10f), i == 0 ? "ochre" : "brightSteel");
            return door;
        }
    }
}
