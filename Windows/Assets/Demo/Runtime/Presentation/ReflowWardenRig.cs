using UnityEngine;

namespace NightShift
{
    internal sealed class ReflowWardenRig : MonoBehaviour
    {
        internal Transform Hull, Vent, Ram;
        internal readonly Transform[] Clamps = new Transform[2], Leaves = new Transform[2];
        private float hinge, step;
        internal bool Exposed { get; private set; }
        internal void SetExposed(bool open) => Exposed = open;

        internal void Pose(float dt, float speed, bool open, float load, float recoil)
        {
            Exposed = open;
            hinge = Mathf.MoveTowards(hinge, open ? 1 : 0, dt * (open ? 4.3f : 3.3f));
            step += dt * (2.7f + speed * 2.8f);
            float swing = Mathf.SmoothStep(0, 1, hinge);
            Hull.localPosition = Vector3.up * (.58f + .025f * Mathf.Sin(step) * speed);
            Hull.localRotation = Quaternion.Euler(load * -7f + recoil * 9f, 0, Mathf.Sin(step * .73f) * speed * .9f);
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? -1 : 1;
                Leaves[i].localRotation = Quaternion.Euler(-12f * swing, -sign * 63f * swing, sign * 11f * swing);
                Clamps[i].localRotation = Quaternion.Euler(-9f + 32f * load - recoil * 34f, sign * (7f + 18f * swing), 0);
            }
            Ram.localPosition = new Vector3(0, .41f, .91f + recoil * .54f - load * .22f);
            Vent.localRotation = Quaternion.Euler(0, 0, step * (-7f - swing * 21f));
        }
    }

    public static partial class DemoVisualFactory
    {
        private static void BuildReflowWarden(GameObject machine, Transform hull)
        {
            var rig = machine.AddComponent<ReflowWardenRig>();
            rig.Hull = hull;
            hull.localPosition = Vector3.up * .58f;
            Material steel = PlantFinish("warden casting", 0x779091, .46f, .43f);
            Material enamel = PlantFinish("warden enamel", 0xA84732, .22f, .37f);
            Surface(Part(hull, "Track bridge", "bevel", new Vector3(0, .02f, -.16f), new Vector3(2.76f, .49f, 2.29f), "steel"), steel);
            Surface(Part(hull, "Sand-cast pump case", "coat", new Vector3(0, .74f, -.39f), new Vector3(2.31f, 1.46f, 1.89f), "oxide"), enamel);
            Part(hull, "Lift beam", "bevel", new Vector3(.23f, 1.48f, -.36f), new Vector3(1.81f, .23f, .71f), "steel");
            Part(hull, "Cabinet seam", "bevel", new Vector3(0, 1.08f, -.88f), new Vector3(2.54f, .28f, .83f), "dark");
            Part(hull, "Retaining bolts", "ring", new Vector3(.22f, 1.59f, -.39f), new Vector3(.58f, .13f, .58f), "brass");
            Part(hull, "Sight bar", "bevel", new Vector3(0, 1.18f, .56f), new Vector3(.88f, .12f, .16f), "warning");
            Part(hull, "Recessed core socket", "cylinder", new Vector3(0, .70f, .58f), new Vector3(1.12f, .39f, 1.12f), "dark", new Vector3(90, 0, 0));
            Part(hull, "Copper gasket", "ring", new Vector3(0, .70f, .819f), new Vector3(.94f, .12f, .94f), "brass", new Vector3(90, 0, 0));
            Part(hull, "Exposed hot cell", "cylinder", new Vector3(0, .70f, .804f), new Vector3(.68f, .17f, .68f), "bulb", new Vector3(90, 0, 0));
            rig.Vent = Node(hull, "Running core seal", new Vector3(0, .70f, .899f));
            for (int i = 0; i < 3; i++)
            {
                var strut = Node(rig.Vent, "Separator", Vector3.zero);
                strut.localRotation = Quaternion.Euler(0, 0, 120 * i);
                Part(strut, "Black spoke", "bevel", new Vector3(0, .152f, .029f), new Vector3(.085f, .34f, .048f), "dark");
            }
            rig.Ram = Node(hull, "Reciprocating tooth", new Vector3(0, .41f, .91f));
            Part(rig.Ram, "Anvil wedge", "prow", new Vector3(0, -.16f, .22f), new Vector3(1.18f, .35f, .92f), "brightSteel");
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1;
                Tread(machine.transform, new Vector3(s * 1.34f, .37f, -.16f), 2.59f, .66f);
                Part(hull, "Side tool tin", "bevel", new Vector3(s * 1.10f, .57f, -.78f), new Vector3(.58f, .73f, 1.20f), "steel");
                for (int j = 0; j < 5; j++)
                    Part(hull, "Poured radiator", "bevel", new Vector3(s * 1.405f, .63f, -.29f - j * .20f),
                        new Vector3(.12f, .59f - j * .055f, .094f), j == 4 ? "brass" : "dark");
                rig.Leaves[i] = Node(hull, "Heat shield hinge", new Vector3(s * .82f, .69f, .72f));
                var leaf = Part(rig.Leaves[i], "Heat shield cheek", "prow", new Vector3(-s * .42f, .016f, .21f), new Vector3(.91f, 1.0f, .40f), "oxide");
                Surface(leaf, enamel);
                for (int j = 0; j < 3; j++)
                {
                    Part(rig.Leaves[i], "Brazed reinforcement", "bevel", new Vector3(-s * .42f, .32f - j * .24f, .411f),
                        new Vector3(.58f - j * .055f, .034f, .025f), "steel");
                    Part(rig.Leaves[i], "Cheek rivet", "cylinder", new Vector3(-s * .18f, .32f - j * .25f, .428f),
                        new Vector3(.11f, .054f, .11f), "brass", new Vector3(90, 0, 0));
                }
                var claw = rig.Clamps[i] = Node(hull, "Extractor clamp hinge", new Vector3(s * 1.08f, .53f, .51f));
                Rod(claw, "Clamp piston housing", new Vector3(s * .12f, .28f, -.51f), new Vector3(s * .19f, -.09f, .55f), .29f, "dark");
                Rod(claw, "Polished ram shaft", new Vector3(s * .19f, -.09f, .48f), new Vector3(s * .26f, -.16f, 1.06f), .155f, "brightSteel");
                Part(claw, "Clamp root casting", "bevel", new Vector3(s * .22f, -.13f, .603f), new Vector3(.43f, .47f, .92f), "ochre");
                for (int j = 0; j < 2; j++)
                    Part(claw, "Twin furnace tines", "prow", new Vector3(s * .22f, -.22f + .31f * j, 1.16f), new Vector3(.31f, .18f, j == 0 ? 1.06f : .74f), "steel");
            }
            Part(hull, "Tall exhausted flue", "cylinder", new Vector3(.76f, 1.23f, -1.17f),
                new Vector3(.36f, .90f, .36f), "steel", new Vector3(-13, 0, 8));
            Part(hull, "Flared soot cap", "ring", new Vector3(.85f, 1.70f, -1.25f), new Vector3(.49f, .085f, .49f), "brass");
            Contact(machine.transform, 3.38f, 3.64f);
        }
    }
}
