using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    internal sealed class ReflowScene : MonoBehaviour
    {
        private readonly List<Material> owned = new List<Material>();
        internal Transform Door, Tongue, Spool, Shutter, VentFan, CraneTrolley;
        internal Material FurnaceWindow, FurnaceSpill, MagnetSpill, MagnetCopper, FurnaceAir, VentAir, StackAir;
        internal Light Warm, Cool;
        internal readonly Transform[] Electrodes = new Transform[4];

        internal Material Film(string shader)
        {
            var material = new Material(Resources.Load<Shader>(shader));
            owned.Add(material);
            return material;
        }

        internal void Pose(float clock, float furnace, float magnet, float exit, Vector3 cranePoint, bool craneBusy)
        {
            FurnaceWindow.SetFloat("_Phase", clock * (.78f + furnace * .42f));
            FurnaceSpill.SetFloat("_Power", .72f + Mathf.Sin(clock * 3.6f) * .06f + furnace * 1.42f);
            FurnaceAir.SetFloat("_Phase", clock);
            FurnaceAir.SetFloat("_Opacity", .48f + furnace * .42f);
            VentAir.SetFloat("_Phase", clock * .64f);
            StackAir.SetFloat("_Phase", clock * .37f);
            MagnetSpill.SetFloat("_Power", .19f + magnet * 1.85f);
            MagnetCopper.SetColor("_EmissionColor", new Color(.013f, .45f, .49f) * (.13f + magnet * 2.7f));
            Warm.intensity = 13.6f + furnace * 24f + Mathf.Sin(clock * 4f) * .63f;
            Cool.intensity = 4.6f + magnet * 30f;
            Tongue.localRotation = Quaternion.Euler(-3f - furnace * 26f, 0, 0);
            Shutter.localPosition = Vector3.up * (.32f + .74f * furnace);
            Spool.localRotation = Quaternion.Euler(0, (clock * 41f + magnet * 249f) % 360, 0);
            VentFan.localRotation = Quaternion.Euler(0, 0, clock * -104f);
            for (int i = 0; i < Electrodes.Length; i++)
                Electrodes[i].localPosition = Vector3.up * ((.13f + i * .018f) * magnet);
            Door.localPosition = Vector3.up * (exit * 2.85f);
            Vector3 trolley = CraneTrolley.localPosition;
            trolley.x = Mathf.MoveTowards(trolley.x, craneBusy ? Mathf.Clamp(cranePoint.x, -9.8f, 9.8f) : 1.6f, Time.deltaTime * 14f);
            CraneTrolley.localPosition = trolley;
        }

        private void OnDestroy()
        {
            foreach (Material material in owned) if (material != null) Destroy(material);
        }
    }

    public static partial class DemoVisualFactory
    {
        private static Material PlantFinish(string label, int rgb, float metal, float smooth, bool floor = false)
        {
            string key = "Foundry_" + label;
            if (Materials.TryGetValue(key, out var finish) && finish != null) return finish;
            finish = new Material(Resources.Load<Shader>("DispatchSurface")) { name = key };
            finish.SetColor("_BaseColor", Hex(rgb));
            finish.SetFloat("_Metallic", metal);
            finish.SetFloat("_Smoothness", smooth);
            finish.SetFloat("_Wear", floor ? .72f : .95f);
            finish.SetFloat("_Concrete", floor ? 1f : 0f);
            if (floor) BindConcretePatina(finish);
            else finish.SetFloat("_Brushed", .38f);
            Materials[key] = finish;
            return finish;
        }

        private static void BindConcretePatina(Material material)
        {
            material.SetTexture("_ConcretePatina", Resources.Load<Texture2D>("ConcretePatina"));
            material.SetFloat("_PaintedPaving", 1);
        }

        private static void Surface(GameObject part, Material finish) =>
            part.GetComponent<MeshRenderer>().sharedMaterial = finish;

        internal static void FinishMachineBayFloor(GameObject floor, ShiftLeg leg)
        {
            int rgb = leg switch
            {
                ShiftLeg.Shear => 0x676965,
                ShiftLeg.Prism => 0x637879,
                ShiftLeg.Echo => 0x727468,
                ShiftLeg.Bridge => 0x4A5556,
                _ => 0x6D6663
            };
            Surface(floor, PlantFinish(leg + " concrete", rgb, .03f, .23f, true));
        }

        internal static ReflowScene ReflowPlant(Transform parent)
        {
            var scene = Node(parent, "Reclamation shop", Vector3.zero).gameObject.AddComponent<ReflowScene>();
            var beams = Node(scene.transform, "Fixed foundry structures", Vector3.zero);
            var floor = PlantFinish("marked concrete", 0x888376, .04f, .25f, true);
            var darkFloor = PlantFinish("old pours", 0x5F6864, .06f, .38f, true);
            var yardFloor = PlantFinish("outside concrete", 0x3F4646, .02f, .19f, true);
            var iron = PlantFinish("ironwork", 0x596569, .32f, .46f);
            var clay = PlantFinish("furnace clay", 0x9A5639, .14f, .27f);
            Surface(Part(beams, "Footings", "surface", new Vector3(0, -.036f, 0), new Vector3(65, 1, 54), "apron"), yardFloor);
            for (int row = 0; row < 5; row++)
            for (int col = 0; col < 6; col++)
            {
                bool fireChannel = col == 1 && row < 4;
                float x = (col - 2.5f) * 4.59f, z = (row - 2f) * 3.92f;
                var slab = Part(beams, "Concrete pour", "surface", new Vector3(x, -.016f, z),
                    new Vector3(4.55f, 1, 3.88f), "apron");
                Surface(slab, fireChannel || (row + col * 3) % 7 == 0 ? darkFloor : floor);
                for (int k = 0; k < 2; k++)
                    if ((row + 2 * col + k) % 3 == 0)
                        Part(beams, "Pier washer", "cylinder", new Vector3(x + (k == 0 ? -2.05f : 2.03f), -.006f, z + 1.75f),
                            new Vector3(.15f, .017f, .15f), "steel");
            }
            // Inner 27m x 19m confining walls removed so Stage 10 opens seamlessly into the 156m x 116m sunlit compound!
            FormGantry(beams, scene);
            FormFurnace(beams, scene, clay);
            FormMagnet(beams, scene, iron);
            FormServiceLane(beams, scene);
            FormApron(beams, iron);
            FormTransferAnnex(beams, scene, iron, darkFloor);
            beams.gameObject.AddComponent<ShopBatches>().Bake();
            return scene;
        }

        private static void FormGantry(Transform beams, ReflowScene scene)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 11.73f;
                Obstacle(beams, "Crane foot", new Vector3(x, .28f, 6.46f), new Vector3(1.59f, .58f, 1.49f), "soot");
                Part(beams, "Box truss leg", "bevel", new Vector3(x, 2.62f, 6.46f), new Vector3(.69f, 5.28f, .72f), "ochre");
                Part(beams, "Flange facing", "bevel", new Vector3(x, 2.45f, 6.03f), new Vector3(.88f, 3.96f, .13f), "steel");
                Strut(beams, "Hoist gusset", new Vector3(x, 3.81f, 6.46f), new Vector3(x - s * 1.49f, 5.08f, 6.46f), .24f, .37f, "steel");
                for (int i = 0; i < 4; i++)
                    Part(beams, "Foundation bolts", "cylinder", new Vector3(x + (i % 2 - .5f) * .96f, .60f, 6.46f + (i / 2 - .5f) * .84f), new Vector3(.16f, .13f, .16f), "brightSteel");
            }
            Part(beams, "Travel girder", "bevel", new Vector3(0, 5.31f, 6.45f), new Vector3(24.12f, .63f, .67f), "ochre");
            for (int j = 0; j < 11; j++)
            {
                var pt = new Vector3(-10.94f + j * 2.02f, 5.68f + (j % 2) * .82f, 6.5f);
                Strut(beams, "Lattice web", pt, pt + new Vector3(2.02f, (j % 2 == 0 ? .82f : -.82f), 0), .16f, .23f, "oxide");
            }
            Part(beams, "Top flange and conduit", "bevel", new Vector3(0, 6.59f, 6.46f), new Vector3(24, .24f, .65f), "dark");
            var trolley = scene.CraneTrolley = Node(scene.transform, "Travel motor", new Vector3(1.6f, 5.01f, 6.40f));
            Part(trolley, "Motor bed", "bevel", Vector3.zero, new Vector3(1.85f, .43f, 1.24f), "brass");
            Rod(trolley, "Winch spool", new Vector3(-.61f, -.31f, 0), new Vector3(.73f, -.31f, 0), .56f, "brightSteel");
            for (int i = -1; i <= 1; i++)
                Part(trolley, "Flanged roller", "cylinder", new Vector3(i * .45f, -.31f, 0), new Vector3(.68f, .11f, .68f), "dark", new Vector3(0, 0, 90));
            Part(trolley, "Work lamp", "bevel", new Vector3(.63f, -.12f, -.63f), new Vector3(.46f, .21f, .09f), "lamp");
        }

        private static void FormFurnace(Transform beams, ReflowScene scene, Material clay)
        {
            var root = Node(beams, "Reheat furnace", ReflowYard.Intake);
            Surface(Part(root, "Ceramic fired lining", "bevel", new Vector3(0, 1.77f, 2.52f),
                new Vector3(5.87f, 3.58f, 2.16f), "oxide"), clay);
            Obstacle(root, "Furnace block behind feed jaws", new Vector3(0, 1.13f, 2.47f), new Vector3(5.7f, 2.29f, 2.04f), "oxide");
            for (int s = -1; s <= 1; s += 2)
            {
                Part(root, "Rolled mouth jacket", "bevel", new Vector3(s * 2.22f, 1.35f, .99f), new Vector3(1.06f, 2.66f, .84f), "steel");
                for (int j = 0; j < 4; j++)
                    Part(root, "Thermal seam screw", "cylinder", new Vector3(s * 2.19f, .58f + j * .53f, .53f),
                        new Vector3(.22f, .12f, .22f), "brightSteel", new Vector3(90, 0, 0));
                Rod(root, "Water jacket return", new Vector3(s * 2.58f, .57f, .51f), new Vector3(s * 2.58f, 4.04f, .51f), .25f, "brass");
                Part(root, "Intake curb", "bevel", new Vector3(s * 1.78f, .16f, -.25f), new Vector3(.28f, .31f, 1.54f), "ochre");
            }
            Part(root, "Cast crown", "bevel", new Vector3(0, 2.78f, 1.01f), new Vector3(5.11f, .64f, 1.04f), "steel");
            Part(root, "Feed bed", "bevel", new Vector3(0, .08f, .02f), new Vector3(3.6f, .18f, 2.21f), "dark");
            for (int j = 0; j < 5; j++)
                Rod(root, "Tongue rollers", new Vector3(-1.57f, .205f, j * .266f - .67f), new Vector3(1.57f, .205f, j * .266f - .67f), .12f, "brightSteel");
            Part(root, "Fume duct", "cylinder", new Vector3(-.84f, 3.76f, 2.35f), new Vector3(1.6f, 2.29f, 1.6f), "steel");
            for (int j = 0; j < 3; j++)
                Part(root, "Hot duct seal", "cylinder", new Vector3(-.84f, 3.35f + j * .61f, 2.35f), new Vector3(1.77f, .09f, 1.77f), j == 2 ? "ochre" : "dark");
            var aperture = Quad(scene.transform, "Radiant throat", ReflowYard.Intake + new Vector3(0, 1.44f, 1.20f),
                new Vector3(3.46f, 2.43f, 1), Vector3.zero);
            aperture.sharedMaterial = scene.FurnaceWindow = scene.Film("FurnaceAperture");
            var lip = scene.Tongue = Node(scene.transform, "Feed tongue", ReflowYard.Intake + new Vector3(0, .21f, .52f));
            Part(lip, "Intake flap", "bevel", new Vector3(0, 0, -.79f), new Vector3(3.09f, .11f, 1.55f), "steel");
            for (int i = -2; i <= 2; i++)
                Part(lip, "Heat ribs", "bevel", new Vector3(i * .53f, .089f, -.82f), new Vector3(.105f, .071f, 1.14f), "brightSteel");
            var carriage = Node(scene.transform, "Gate runners", ReflowYard.Intake + new Vector3(0, 1.78f, .72f));
            scene.Shutter = Node(carriage, "Refractory overhead segment", Vector3.zero);
            Part(scene.Shutter, "Slide furnace visor", "bevel", Vector3.zero, new Vector3(3.49f, .72f, .31f), "dark");
            for (int s = -1; s <= 1; s += 2)
            {
                Part(scene.Shutter, "Travel warning lamp", "bevel", new Vector3(s * 1.49f, -.20f, -.18f), new Vector3(.27f, .13f, .049f), "bulb");
                float x = ReflowYard.Intake.x + s * 1.48f;
                Part(beams, "Thermal bed expansion strip", "bevel", new Vector3(x, .016f, -1.18f), new Vector3(.075f, .044f, 12.93f), "brass");
                for (int j = 0; j < 8; j++)
                    Part(beams, "Cartridge rail marks", "cube", new Vector3(x + s * .27f, .021f, 3.5f - j * 1.48f),
                        new Vector3(.38f, .018f, .18f), "ochre", new Vector3(0, s * 25, 0));
            }
            scene.Warm = Practical(scene.transform, "Furnace bounce", ReflowYard.Intake + new Vector3(0, 1.84f, -.28f),
                new Color32(255, 130, 58, 255), 11.6f, 18f);
            scene.FurnaceSpill = Spill(scene, "Radiant throat on concrete", ReflowYard.Intake - Vector3.forward * 2.61f,
                new Vector2(8.6f, 11.8f), new Color(1f, .35f, .082f, .28f));
            scene.FurnaceAir = Air(scene, "Furnace vapor", ReflowYard.Intake + new Vector3(-.14f, 3.24f, .78f),
                new Vector2(5.9f, 4.52f), new Vector3(0f, -18f, 0f), new Color(.50f, .21f, .072f), .51f, .54f, 5);
        }

        private static void FormMagnet(Transform beams, ReflowScene scene, Material iron)
        {
            Vector3 socket = ReflowYard.Pad;
            var hub = Node(beams, "Magnetic table", socket);
            var conductor = scene.MagnetCopper = scene.Film("DispatchSurface");
            conductor.SetColor("_BaseColor", Hex(0x498A8A));
            conductor.SetFloat("_Metallic", .25f);
            conductor.SetFloat("_Smoothness", .29f);
            Part(hub, "Insulated recess", "cylinder", new Vector3(0, .017f, 0), new Vector3(4.38f, .075f, 4.38f), "dark");
            Part(hub, "Old cast rim", "ring", new Vector3(0, .044f, 0), new Vector3(4.30f, .063f, 4.30f), "steel");
            Surface(Part(hub, "Conducting rim", "ring", new Vector3(0, .075f, 0), new Vector3(3.25f, .027f, 3.25f), "energy"), conductor);
            for (int j = 0; j < 8; j++)
            {
                var rim = Node(hub, "Table cleat", Quaternion.Euler(0, 45 * j, 0) * Vector3.forward * 1.87f);
                rim.localRotation = Quaternion.Euler(0, 45 * j, 0);
                Part(rim, "Riveted washer", "bevel", new Vector3(0, .095f, 0), new Vector3(.52f, .07f, .29f), "brightSteel");
                Part(rim, "Countersunk head", "cylinder", new Vector3(0, .14f, 0), new Vector3(.12f, .036f, .12f), "soot");
            }
            for (int i = 0; i < scene.Electrodes.Length; i++)
            {
                var carrier = Node(scene.transform, "Floating copper shoe", socket);
                carrier.rotation = Quaternion.Euler(0, 90 * i + 45, 0);
                var tip = scene.Electrodes[i] = Node(carrier, "Copper terminal", Vector3.zero);
                Part(tip, "Bus plate", "bevel", new Vector3(0, .118f, .97f), new Vector3(.66f, .11f, .95f), "brass");
                Surface(Part(tip, "Inspection slit", "bevel", new Vector3(0, .181f, 1.07f), new Vector3(.32f, .045f, .43f), "energy"), conductor);
            }
            var cabinet = Node(beams, "Rectifier cabinet", socket + new Vector3(5.8f, 0, 1.85f));
            Obstacle(cabinet, "Grounded case", new Vector3(0, .79f, 0), new Vector3(2.52f, 1.59f, 2.02f), "marine");
            Surface(Part(cabinet, "Cast cooling lid", "bevel", new Vector3(0, 1.61f, 0), new Vector3(2.79f, .16f, 2.22f), "steel"), iron);
            for (int j = 0; j < 9; j++)
                Part(cabinet, "Deep cooling fin", "bevel", new Vector3((j - 4) * .274f, .79f, -1.02f), new Vector3(.10f, 1.22f, .31f), "brightSteel");
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 at = new Vector3(s * .62f, 1.67f, 0);
                for (int j = 0; j < 4; j++)
                    Part(cabinet, "Ceramic bushing", "cylinder", at + Vector3.up * (.10f + j * .16f), new Vector3(.41f - j * .018f, .11f, .41f - j * .018f), "ivory");
                Rod(cabinet, "Rectifier pole", at, at + Vector3.up * .78f, .18f, "brass");
                var a = socket + new Vector3(1.72f, .07f, s * .56f);
                var bend = socket + new Vector3(5.22f, .08f, s * .56f);
                Rod(beams, "Embedded feeder", a, bend, .105f, "brass");
                Rod(beams, "Feeder towards converter", bend, bend + Vector3.forward * .84f, .105f, "brass");
            }
            scene.Spool = Node(scene.transform, "Flux rotator", socket + Vector3.up * .087f);
            Part(scene.Spool, "Magnet center", "ring", Vector3.zero, new Vector3(1.15f, .10f, 1.15f), "steel");
            Surface(Part(scene.Spool, "Energized bars", "bevel", Vector3.up * .064f, new Vector3(.88f, .04f, .17f), "energy"), conductor);
            scene.Cool = Practical(scene.transform, "Induction deck bounce", socket + Vector3.up * 1.7f,
                new Color32(77, 203, 232, 255), 9.8f, 12f);
            scene.MagnetSpill = Spill(scene, "Flux on concrete", socket, new Vector2(8.1f, 7.5f), new Color(.09f, .60f, 1f, .24f));
        }

        private static void FormServiceLane(Transform beams, ReflowScene scene)
        {
            foreach (Vector3 p in new[] { new Vector3(-10.1f, 0, -.8f), new Vector3(1.8f, 0, 5.67f), new Vector3(9.25f, 0, -4.08f) })
            {
                Obstacle(beams, "Rebar-filled blast barrier", p + Vector3.up * .49f, new Vector3(1.21f, 1.01f, 2.64f), "concrete");
                Part(beams, "Burnished barrier cap", "bevel", p + Vector3.up * 1.021f, new Vector3(1.19f, .109f, 2.59f), "dark");
                for (int j = -1; j <= 1; j++)
                    Part(beams, "Impact chevrons", "cube", p + new Vector3(-.46f + (j + 1) * .43f, .71f, -1.33f),
                        new Vector3(.12f, .29f, .035f), "ochre", new Vector3(0, 0, -36));
            }
            for (int i = 0; i < 7; i++)
            {
                float x = -3.34f + i * 1.23f;
                Part(beams, "Inbound broken paint", "cube", new Vector3(x, .012f, -7.35f),
                    new Vector3(.70f, .018f, .23f), "paint", new Vector3(0, -24, 0));
            }
            var vent = Node(beams, "Main fume extractor", new Vector3(7.25f, 2.70f, 7.82f));
            Part(vent, "Fan seat", "bevel", Vector3.zero, new Vector3(3.67f, 3.57f, 1.01f), "marine");
            Part(vent, "Four-ton collar", "ring", new Vector3(0, 0, -.52f), new Vector3(3.31f, .32f, 3.31f), "steel", new Vector3(90, 0, 0));
            Part(vent, "Black fan well", "cylinder", new Vector3(0, 0, -.508f), new Vector3(2.71f, .082f, 2.71f), "soot", new Vector3(90, 0, 0));
            var blades = scene.VentFan = Node(scene.transform, "Extractor rotor", vent.position + Vector3.back * .68f);
            for (int i = 0; i < 6; i++)
            {
                var blade = Node(blades, "Fan vane " + i, Vector3.zero);
                blade.localRotation = Quaternion.Euler(0, 0, 60 * i);
                Part(blade, "Folded blade", "bevel", new Vector3(-.22f, .71f, .012f), new Vector3(.43f, 1.15f, .09f), "steel", new Vector3(11, 0, -23));
            }
            Rod(blades, "Rotor hub", Vector3.back * .13f, Vector3.forward * .10f, .55f, "brightSteel");
            scene.VentAir = Air(scene, "Fan exhaust", vent.position + new Vector3(-.63f, .2f, -.9f),
                new Vector2(4.73f, 2.2f), new Vector3(0, -17, 11), new Color(.22f, .31f, .31f), .43f, 0, 14);
            var exit = Node(beams, "Freight exit", ReflowYard.Exit + Vector3.forward * 1.2f);
            for (int s = -1; s <= 1; s += 2)
                Part(exit, "Sliding rails", "bevel", new Vector3(s * 1.6f, 1.48f, 0), new Vector3(.37f, 2.97f, .58f), "brightSteel");
            Part(exit, "Winch cover", "bevel", new Vector3(0, 3.0f, 0), new Vector3(3.77f, .36f, .88f), "marine");
            var doorRoot = Node(scene.transform, "Freight gate", exit.position);
            var door = scene.Door = Node(doorRoot, "Retracting steel", Vector3.zero);
            var doorCollider = door.gameObject.AddComponent<BoxCollider>();
            doorCollider.center = Vector3.up * 1.39f;
            doorCollider.size = new Vector3(3.10f, 2.73f, .24f);
            for (int j = 0; j < 8; j++)
                Part(door, "Steel slat", "bevel", new Vector3(0, .28f + j * .32f, 0), new Vector3(3.15f, .288f, .20f), j == 3 ? "ochre" : "steel");

            for (int s = -1; s <= 1; s += 2)
            {
                Obstacle(exit, "Freight ramp side", new Vector3(s * 1.63f, .58f, 2.57f), new Vector3(.31f, 1.20f, 4.68f), "dark");
                Part(exit, "Raised rail", "bevel", new Vector3(s * .92f, .038f, 2.27f), new Vector3(.094f, .065f, 5.44f), "steel");
            }
            Obstacle(exit, "Ramp end", new Vector3(0, .36f, 5.07f), new Vector3(3.16f, .72f, .25f), "dark");
        }

        private static void FormApron(Transform beams, Material iron)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.08f + .49f;
                Part(beams, "Recessed transfer track", "bevel", new Vector3(x, .017f, -.69f),
                    new Vector3(.19f, .040f, 17.22f), "dark");
                Part(beams, "Polished rail lip", "bevel", new Vector3(x, .036f, -.69f),
                    new Vector3(.041f, .021f, 17.14f), "steel");
                for (int k = 0; k < 18; k++)
                {
                    float z = -8.78f + k * .899f;
                    Part(beams, "Cast rail chair", "bevel", new Vector3(x, .025f, z),
                        new Vector3(.39f, .032f, .16f), "soot");
                }
            }
            for (int k = 0; k < 9; k++)
            {
                float x = -12.10f + k * 2.92f;
                var lid = Part(beams, "Apron drainage cover", "bevel", new Vector3(x, .012f, -8.72f),
                    new Vector3(1.03f, .06f, .37f), "steel");
                Surface(lid, iron);
                for (int j = 0; j < 6; j++)
                    Part(beams, "Drain cut", "cube", new Vector3(x + (j - 2.5f) * .146f, .044f, -8.72f),
                        new Vector3(.057f, .006f, .28f), "soot");
            }
            for (int k = 0; k < 12; k++)
            {
                float x = -12.48f + k * 2.23f;
                Part(beams, "Old safety marking", "bevel", new Vector3(x, .011f, -10.12f),
                    new Vector3(1.23f, .022f, .112f), "paint");
                if (k % 3 == 0)
                    Part(beams, "Chipped edge block", "bevel", new Vector3(x, .09f, -10.65f),
                        new Vector3(1.65f, .22f, .48f), "concrete");
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -12.74f + i * 5.25f;
                var box = Node(beams, "Salvage rail pedestal", new Vector3(x, 0, -11.12f));
                Part(box, "Base slab", "bevel", new Vector3(0, .17f, 0), new Vector3(1.91f, .35f, 1.06f), "steel");
                Part(box, "Painted bracket", "bevel", new Vector3(-.35f, .48f, 0), new Vector3(.53f, .57f, .64f), "oxide");
                Rod(box, "Chilled process line", new Vector3(.63f, .37f, .09f), new Vector3(4.56f, .37f, .09f), .24f, "dark");
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 12.31f;
                Part(beams, "Side access trench", "bevel", new Vector3(x, .027f, -.42f),
                    new Vector3(.51f, .025f, 15.24f), "soot");
                for (int slat = 0; slat < 34; slat++)
                    Surface(Part(beams, "Serrated trench grate", "bevel", new Vector3(x, .043f, -7.72f + slat * .44f),
                        new Vector3(.46f, .027f, .29f), "steel"), iron);
            }
        }

        private static void FormTransferAnnex(Transform beams, ReflowScene scene, Material iron, Material concrete)
        {
            // The transfer siding and scrubber are outside the guarded play space.
            Surface(Part(beams, "Transfer siding slab", "surface", new Vector3(-16.44f, -.012f, -2.6f),
                new Vector3(5.7f, 1, 25.9f), "apron"), concrete);
            Surface(Part(beams, "West plant border", "bevel", new Vector3(-19.17f, .22f, -2.6f),
                new Vector3(.36f, .45f, 26.1f), "steel"), iron);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = -16.27f + side * .92f;
                Part(beams, "Outside head rail", "bevel", new Vector3(x, .083f, -2.56f),
                    new Vector3(.119f, .13f, 25.38f), "steel");
            }
            for (int i = 0; i < 22; i++)
                Part(beams, "Siding tie", "bevel", new Vector3(-16.27f, .029f, -14.45f + i * 1.1f),
                    new Vector3(2.53f, .055f, .34f), "dark");
            for (int i = 0; i < 2; i++)
            {
                var skip = Node(beams, "Slag skip", new Vector3(-16.26f, 0, -5.51f + i * 6.76f));
                Part(skip, "Rack and drawbar", "bevel", new Vector3(0, .46f, 0), new Vector3(2.16f, .30f, 4.98f), "soot");
                Part(skip, "Slag floor", "bevel", new Vector3(0, .74f, 0), new Vector3(2.02f, .28f, 4.23f), "dark");
                for (int side = -1; side <= 1; side += 2)
                {
                    Part(skip, "Weathered hopper flank", "bevel", new Vector3(side * 1.02f, 1.11f, 0),
                        new Vector3(.17f, .92f, 4.36f), i == 0 ? "oxide" : "marine", new Vector3(0, 0, side * -12));
                    Part(skip, "End panel", "bevel", new Vector3(0, 1.13f, side * 2.10f),
                        new Vector3(2.07f, .88f, .18f), "steel", new Vector3(side * 12, 0, 0));
                    for (int k = 0; k < 2; k++)
                        Part(skip, "Pressed truck wheel", "cylinder", new Vector3(side * .92f, .30f, (k - .5f) * 2.88f),
                            new Vector3(.49f, .18f, .49f), "steel", new Vector3(0, 0, 90));
                }
                for (int j = 0; j < 12; j++)
                {
                    var chunk = new Vector3(j % 3 * .49f - .49f, j % 3 == 1 ? 1.34f : 1.05f, (j / 3 - 1.5f) * .95f);
                    Part(skip, j % 4 == 0 ? "Scrap bearing" : "Cut scrap", j % 4 == 0 ? "ring" : "bevel", chunk,
                        new Vector3(.66f, .39f, .85f), j % 5 == 0 ? "oxide" : "steel",
                        new Vector3(j * 23 % 58, j * 43 % 72, j * 37 % 62 - 22));
                }
            }
            var duct = Node(beams, "Furnace scrubber", new Vector3(-5.8f, 0, 11.1f));
            Part(duct, "Filter foundation", "bevel", new Vector3(0, .64f, .4f), new Vector3(4.6f, 1.28f, 3.2f), "dark");
            Part(duct, "Insulated plenum", "bevel", new Vector3(0, 2.37f, .65f), new Vector3(3.81f, 2.82f, 2.35f), "oxide");
            Rod(duct, "Furnace outlet", new Vector3(0, 3.92f, -3.03f), new Vector3(0, 3.92f, .55f), 1.34f, "steel");
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 at = new Vector3(side * 1.35f, 2.87f, .70f);
                Rod(duct, "Soot stack", at, at + Vector3.up * (3.04f + side * .35f), 1.15f, "iron");
                Part(duct, "Stack collar", "ring", at + Vector3.up * (3.04f + side * .35f),
                    new Vector3(1.31f, .17f, 1.31f), "steel");
                Strut(duct, "Scrubber brace", at - Vector3.up * 2.1f, at + Vector3.forward * 2.3f, .20f, .25f, "steel");
            }
            scene.StackAir = Air(scene, "Cool exhaust above the stacks", duct.position + new Vector3(.2f, 7.01f, .73f),
                new Vector2(5.15f, 3.1f), new Vector3(0, -27, 13), new Color(.20f, .25f, .25f), .56f, 0, 27);
            for (int i = 0; i < 2; i++)
            {
                var pump = Node(beams, "External pump skid", new Vector3(16.05f, 0, -4.69f + i * 5.23f));
                Surface(Part(pump, "Welded skid", "bevel", new Vector3(0, .19f, 0),
                    new Vector3(3.0f, .38f, 3.57f), "steel"), iron);
                Part(pump, "Motor housing", "cylinder", new Vector3(0, 1.02f, 0),
                    new Vector3(1.51f, 1.78f, 1.51f), "marine", new Vector3(90, 0, 0));
                for (int fin = 0; fin < 6; fin++)
                    Part(pump, "Cooling flange", "ring", new Vector3(0, 1.02f, -.59f + fin * .23f),
                        new Vector3(1.65f, .14f, 1.65f), "steel", new Vector3(90, 0, 0));
                Rod(pump, "Suction pipe", new Vector3(0, 1.02f, .64f), new Vector3(0, 1.02f, 1.78f), .54f, "steel");
                Rod(pump, "Pump riser", new Vector3(0, .19f, 1.58f), new Vector3(0, 1.48f, 1.58f), .59f, "steel");
            }
        }

        private static Light Practical(Transform parent, string name, Vector3 point, Color color, float range, float power)
        {
            var light = Node(parent, name, point).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = power;
            return light;
        }

        private static MeshRenderer Quad(Transform parent, string name, Vector3 p, Vector3 scale, Vector3 rotation)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var collider = panel.GetComponent<Collider>();
            collider.enabled = false; Object.Destroy(collider);
            panel.name = name;
            panel.transform.SetParent(parent, false);
            panel.transform.localPosition = p;
            panel.transform.localScale = scale;
            panel.transform.localRotation = Quaternion.Euler(rotation);
            var renderer = panel.GetComponent<MeshRenderer>();
            renderer.receiveShadows = false;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static Material Spill(ReflowScene scene, string name, Vector3 ground, Vector2 scale, Color color)
        {
            var film = scene.Film("FoundrySpill");
            film.SetColor("_Tint", color);
            Quad(scene.transform, name, ground + Vector3.up * .068f, new Vector3(scale.x, scale.y, 1),
                new Vector3(90, 0, 0)).sharedMaterial = film;
            return film;
        }

        private static Material Air(ReflowScene scene, string name, Vector3 point, Vector2 scale, Vector3 rotation,
            Color color, float opacity, float embers, int seed)
        {
            var film = scene.Film("DispatchHaze");
            film.SetColor("_Tint", color);
            film.SetFloat("_Opacity", opacity);
            film.SetFloat("_Embers", embers);
            film.SetFloat("_Seed", seed);
            Quad(scene.transform, name, point, new Vector3(scale.x, scale.y, 1), rotation).sharedMaterial = film;
            return film;
        }
    }
}
