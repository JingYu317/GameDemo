using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public static partial class DemoVisualFactory
    {
        internal static Transform FactoryFloor(Transform parent, FactoryPlan plan, out Dictionary<char, BoxCollider> doors)
        {
            doors = new Dictionary<char, BoxCollider>();
            Transform floor = Node(parent, plan.Leg + " production floor", Vector3.zero);
            var slab = Part(floor, "Oil-stained shop floor", "surface", new Vector3(0, -.47f, 0),
                new Vector3(28.31f, .94f, 19.96f), "apron");
            FactoryDeckFinish(slab, plan);
            FactoryServiceDeck(floor, plan);
            string cover = plan.Theme switch
            {
                FactoryTheme.Steam => "oxide",
                FactoryTheme.Power => "marine",
                FactoryTheme.Rail => "soot",
                _ => "dark"
            };
            for (int z = 0; z < plan.Map.Length; z++)
            {
                for (int x = 0; x < plan.Map[z].Length; x++)
                {
                    char cell = plan.Map[z][x];
                    if (cell >= 'a' && cell <= 'z')
                        doors.Add(cell, FactoryShutter(floor, FactoryPlan.Tile(x, z)));
                    if (cell != '#') continue;
                    int end = x;
                    while (end + 1 < plan.Map[z].Length && plan.Map[z][end + 1] == '#') end++;
                    Vector3 point = (FactoryPlan.Tile(x, z) + FactoryPlan.Tile(end, z)) * .5f;
                    float width = (end - x + 1) * FactoryPlan.Cell + .015f;
                    FactoryBarrier(floor, point, width, FactoryPlan.Cell + .015f, cover);
                    x = end;
                }
            }
            // Outer 28m x 19m cage barriers removed so all Stages 11-30 open seamlessly into the massive 156m x 116m sunlit roguelike arena!
            if (plan.Leg == ShiftLeg.SwitchYard || plan.Leg == ShiftLeg.LastDeparture)
            {
                YardPlanting.Border(floor, new Vector3(-17.65f, .06f, -7f), Vector3.forward, 16f, 9, (int)plan.Leg);
                YardPlanting.Border(floor, new Vector3(6.9f, .05f, -14.75f), Vector3.right, 9f, 5, (int)plan.Leg + 57);
            }

            return floor;
        }

        private static void FactoryServiceDeck(Transform floor, FactoryPlan plan)
        {
            var service = Node(floor, "Service mezzanine and utility trench", Vector3.zero);
            string finish = plan.Theme switch
            {
                FactoryTheme.Power => "marine",
                FactoryTheme.Steam => "oxide",
                FactoryTheme.Rail => "dock",
                _ => "dark"
            };
            Part(service, "Lower foundation", "surface", new Vector3(0, -1.46f, 0),
                new Vector3(52, .66f, 38), "dark");
            Part(service, "Receiving apron", "surface", new Vector3(0, -.31f, -13.15f),
                new Vector3(34.6f, .62f, 4.37f), finish);
            Part(service, "Left maintenance gangway", "surface", new Vector3(-16.19f, -.28f, .57f),
                new Vector3(3.72f, .56f, 22.92f), finish);
            Part(service, "Rear equipment shelf", "surface", new Vector3(.55f, -.32f, 12.0f),
                new Vector3(29.75f, .64f, 3.27f), finish);
            Part(service, "Front apron nose", "bevel", new Vector3(0, -.11f, -15.33f),
                new Vector3(34.6f, .24f, .19f), "steel");
            Part(service, "West kickplate", "bevel", new Vector3(-18.05f, -.11f, .60f),
                new Vector3(.17f, .23f, 22.88f), "steel");
            Part(service, "Trench inboard sill", "bevel", new Vector3(0, -.12f, -10.10f),
                new Vector3(28.20f, .23f, .17f), "brightSteel");

            switch (plan.Theme)
            {
                case FactoryTheme.Steam:
                    Rod(service, "Insulated steam header", new Vector3(-15.4f, -.42f, -10.54f),
                        new Vector3(14.1f, -.42f, -10.54f), .29f, "oxide");
                    Rod(service, "Return line", new Vector3(-17.1f, -.68f, -10.86f),
                        new Vector3(14.1f, -.68f, -10.86f), .14f, "brightSteel");
                    for (int i = -3; i <= 3; i++)
                        Rod(service, "Bolted pipe flange", new Vector3(i * 4.1f - .09f, -.42f, -10.54f),
                            new Vector3(i * 4.1f + .09f, -.42f, -10.54f), .48f, "steel");
                    break;
                case FactoryTheme.Power:
                    Part(service, "Bakelite busway", "bevel", new Vector3(0, -.51f, -10.59f),
                        new Vector3(28.2f, .41f, .45f), "soot");
                    for (int i = -3; i <= 3; i++)
                    {
                        Part(service, "Busway section cover", "bevel", new Vector3(i * 4f, -.28f, -10.59f),
                            new Vector3(3.87f, .09f, .41f), "marine");
                        Part(service, "Ceramic bus joint", "bevel", new Vector3(i * 4f + 1.92f, -.37f, -10.59f),
                            new Vector3(.13f, .24f, .53f), "ivory");
                    }
                    break;
                default:
                    for (int side = -1; side <= 1; side += 2)
                        Part(service, "Recessed carriage rail", "bevel", new Vector3(0, -.52f, -10.60f + side * .20f),
                            new Vector3(29.1f, .16f, .082f), "steel");
                    for (int i = -5; i <= 5; i++)
                        Part(service, "Carriage sleeper", "bevel", new Vector3(i * 2.55f, -.64f, -10.60f),
                            new Vector3(.35f, .18f, .66f), "soot");
                    break;
            }

            for (int i = 0; i < 5; i++)
            {
                float x = -11.6f + 5.8f * i;
                var pier = Node(service, "Pressed-steel service wall", new Vector3(x, 0, 13.7f));
                Part(pier, "Formed wall cassette", "bevel", Vector3.up * 1.58f, new Vector3(5.73f, 3.16f, .55f), "soot");
                Part(pier, "Wall footing", "bevel", new Vector3(0, .30f, -.36f), new Vector3(5.78f, .60f, .56f), finish);
                Part(pier, "Stiffener", "bevel", new Vector3(-2.73f, 1.7f, -.34f), new Vector3(.18f, 3.41f, .37f), "steel");
                Part(pier, "Weather lip", "bevel", new Vector3(0, 3.14f, -.33f), new Vector3(5.62f, .16f, .32f), "dark");
            }
        }

        private static void FactoryDeckFinish(GameObject slab, FactoryPlan plan)
        {
            int color = plan.Leg switch
            {
                ShiftLeg.Distribution => 0x677F77,
                ShiftLeg.SteamHall => 0x6D726D,
                ShiftLeg.BatteryStore => 0x7A8171,
                ShiftLeg.HydraulicPress => 0x86736A,
                ShiftLeg.PumpRoom => 0x5C7776,
                ShiftLeg.ServiceTunnel => 0x68665A,
                ShiftLeg.WeldBay => 0x686A64,
                ShiftLeg.BackupPower => 0x677E7E,
                ShiftLeg.HotFreight => 0x766D58,
                ShiftLeg.BreakerHall => 0x717B72,
                ShiftLeg.RamLane => 0x6D7476,
                ShiftLeg.ReboundLane => 0x616B72,
                ShiftLeg.BlastBay => 0x726B6A,
                ShiftLeg.SwitchYard => 0x727065,
                ShiftLeg.TransferStation => 0x697575,
                ShiftLeg.ControlRoom => 0x68847D,
                ShiftLeg.MaintenanceShed => 0x777564,
                ShiftLeg.MagnetDeck => 0x587578,
                ShiftLeg.PressureLab => 0x71726F,
                _ => 0x65625B
            };
            Material material = PlantFinish(plan.Leg + " deck", color, .035f, .29f);
            BindConcretePatina(material);
            material.SetFloat("_FactoryDeck", 1f);
            material.SetVector("_DeckSpacing", plan.Theme switch
            {
                FactoryTheme.Power => new Vector4(3.15f, 3.15f, 1.575f, 1.575f),
                FactoryTheme.Steam => new Vector4(4.20f, 2.10f, 1.05f, 1.05f),
                FactoryTheme.Rail => new Vector4(2.10f, 4.20f, 1.05f, 1.05f),
                _ => new Vector4(4.20f, 3.15f, 1.05f, 1.575f)
            });
            Surface(slab, material);
        }

        private static void FactoryBarrier(Transform parent, Vector3 center, float width, float depth, string finish)
        {
            Transform body = Node(parent, "Bolted steel bulkhead", center);
            Part(body, "Steel face", "bevel", Vector3.up * .61f, new Vector3(width, 1.22f, depth), finish);
            BoxCollider collider = body.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up * .61f;
            collider.size = new Vector3(width, 1.22f, depth);
            bool broad = width >= depth;
            float length = broad ? width : depth;
            float thickness = broad ? depth : width;
            var face = Node(body, "Pressed casings", Vector3.zero);
            face.localRotation = Quaternion.Euler(0, broad ? 0 : -90, 0);
            if (!broad && center.x > 0) face.localRotation = Quaternion.Euler(0, 90, 0);
            Part(face, "Tie bar", "bevel", new Vector3(0, .24f, -thickness * .49f),
                new Vector3(length, .17f, .13f), "soot");
            int segments = Mathf.Max(1, Mathf.RoundToInt(length / 2.1f));
            float span = length / segments;
            for (int i = 0; i < segments; i++)
            {
                float x = (i + .5f) * span - length * .5f;
                Part(face, "Pressed panel", "bevel", new Vector3(x, .71f, -thickness * .51f),
                    new Vector3(span - .065f, .79f, .095f), i % 4 == 1 ? "dark" : finish);
                Part(face, "Wear strip", "bevel", new Vector3(x, 1.21f, 0),
                    new Vector3(span - .045f, .10f, thickness + .041f), thickness < .6f ? "steel" : finish);
                if (thickness > 1.9f)
                {
                    if (finish == "oxide")
                        Part(face, "Heat exchanger cover", "bevel", new Vector3(x, 1.28f, .09f),
                            new Vector3(span - .34f, .12f, .94f), "brightSteel");
                    else if (finish == "marine")
                        Part(face, "Insulated access flange", "bevel", new Vector3(x, 1.28f, -.39f),
                            new Vector3(span - .32f, .12f, .36f), "joint");
                    else
                        Part(face, "Recessed lifting plate", "bevel", new Vector3(x, 1.26f, .16f),
                            new Vector3(span * .68f, .08f, .61f), "joint");
                }
                if (i % 3 == 0)
                {
                    Part(face, "Recessed reflector", "bevel", new Vector3(x, 1.27f, -thickness * .22f),
                        new Vector3(.22f, .014f, .12f), "ochre");
                    Part(face, "Lifting socket", "bevel", new Vector3(x, .70f, -thickness * .56f),
                        new Vector3(.30f, .18f, .05f), "soot");
                }
            }
        }

        private static BoxCollider FactoryShutter(Transform parent, Vector3 point)
        {
            var frame = Node(parent, "Safety shutter frame", point);
            var panel = Node(frame, "Powered steel slats", Vector3.zero);
            Part(frame, "Winding drum", "bevel", Vector3.up * 2.34f, new Vector3(2.34f, .34f, .59f), "soot");
            for (int i = 0; i < 6; i++)
            {
                Vector3 center = Vector3.up * (.18f + i * .36f);
                Part(panel, "Pressed slat", "bevel", center, new Vector3(2.12f, .35f, .36f), i == 2 ? "ochre" : "marine");
                Part(panel, "Rolled lip", "bevel", center + Vector3.back * .19f, new Vector3(2.08f, .045f, .052f), "steel");
            }
            BoxCollider collider = panel.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up * 1.08f;
            collider.size = new Vector3(2.13f, 2.16f, .42f);
            return collider;
        }

        internal static void FactoryTargetTrack(Transform parent, Vector3 a, Vector3 b)
        {
            float length = (b - a).magnitude;
            var rail = Node(parent, "Target sled track", a);
            rail.rotation = Quaternion.LookRotation(b - a);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(rail, "Slide rail", "bevel", new Vector3(side * .46f, .047f, length * .5f),
                    new Vector3(.085f, .076f, length + .45f), "steel");
                Part(rail, "End stop", "bevel", new Vector3(side * .46f, .09f, length + .16f),
                    new Vector3(.16f, .14f, .19f), "ochre");
            }
            Part(rail, "Timing pad", "bevel", new Vector3(0, .027f, .06f), new Vector3(1.28f, .04f, .54f), "marine");
        }

        internal static Transform FactoryConsole(Transform parent, Vector3 at, bool steam)
        {
            Transform mount = BayMarker(parent, at, "Control plinth", 1.06f);
            Part(mount, "Cast junction box", "bevel", new Vector3(0, .42f, 0), new Vector3(.72f, .44f, .61f), steam ? "oxide" : "marine");
            Part(mount, "Removable faceplate", "bevel", new Vector3(0, .65f, 0), new Vector3(.70f, .06f, .57f), "steel");
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Part(mount, "Faceplate bolt", "cylinder", new Vector3(x * .29f, .69f, z * .22f),
                        new Vector3(.05f, .035f, .05f), "brightSteel");
            if (steam)
            {
                Vector3 hub = new Vector3(.09f, .79f, -.04f);
                Part(mount, "Valve stem", "cylinder", hub - Vector3.up * .08f, new Vector3(.13f, .15f, .13f), "brightSteel");
                Part(mount, "Handwheel", "cylinder", hub, new Vector3(.36f, .065f, .36f), "oxide");
                Part(mount, "Wheel retaining nut", "cylinder", hub + Vector3.up * .032f, new Vector3(.12f, .045f, .12f), "brightSteel");
                Rod(mount, "Supply elbow", new Vector3(-.53f, .32f, 0), new Vector3(-.26f, .32f, 0), .14f, "brightSteel");
            }
            else
            {
                Part(mount, "Switch guard", "bevel", new Vector3(.09f, .69f, -.04f), new Vector3(.34f, .05f, .34f), "soot");
                Rod(mount, "Lever", new Vector3(.09f, .69f, -.05f), new Vector3(.09f, .84f, -.12f), .077f, "brightSteel");
                Part(mount, "Insulated grip", "bevel", new Vector3(.09f, .86f, -.12f), new Vector3(.19f, .077f, .115f), "ochre");
            }
            Part(mount, "Status lamp housing", "bevel", new Vector3(-.19f, .685f, -.065f), new Vector3(.14f, .068f, .23f), "dark");
            return Part(mount, "Run lamp", "bevel", new Vector3(-.19f, .721f, -.065f), new Vector3(.085f, .018f, .17f), "energy").transform;
        }

        internal static Transform FactoryCargo(Transform parent, Vector3 point)
        {
            var cart = Node(parent, "Motorized transfer car", point);
            var body = MachineModels.Build("MillSlagCar", cart, Vector3.zero);
            body.localRotation = Quaternion.Euler(0, 90, 0);
            body.localScale = new Vector3(.54f, .77f, .68f);
            for (int side = -1; side <= 1; side += 2)
                Part(cart, "Running lamp", "bevel", new Vector3(side * .55f, .46f, .58f), new Vector3(.13f, .10f, .12f), "energy");
            return cart;
        }

        internal static void FactoryRails(Transform parent, FactoryPlan plan, string stations)
        {
            for (int i = 1; i < stations.Length; i++)
            {
                Vector3 from = plan.At(stations[i - 1]);
                Vector3 delta = plan.At(stations[i]) - from;
                float length = delta.magnitude;
                Transform bed = Node(parent, "Embedded track", from);
                bed.rotation = Quaternion.LookRotation(delta);
                for (int side = -1; side <= 1; side += 2)
                    Part(bed, "Rail head", "bevel", new Vector3(side * .57f, .052f, length / 2), new Vector3(.105f, .075f, length), "steel");
                for (float dist = .35f; dist < length; dist += 1.15f)
                    Part(bed, "Sleeper", "bevel", new Vector3(0, .024f, dist), new Vector3(1.59f, .046f, .22f), "soot");
            }
        }
    }

    internal sealed class FactoryHazards
    {
        private sealed class Tile
        {
            internal Vector3 Center;
            internal int Bank;
            internal GroundOutline Warning;
        }

        private static readonly Color Rest = new Color(.42f, .34f, .15f, .48f);
        private static readonly Color Warn = new Color(1f, .58f, .16f, .86f);
        private static readonly Color Live = new Color(1f, .29f, .10f, .93f);
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly bool steam;
        private readonly float period, warningStart, liveStart, liveEnd;
        private readonly bool[] isolated = new bool[3];
        private readonly int[] phases = new int[3];
        private bool stoodInDanger;
        internal int Contacts { get; private set; }

        internal FactoryHazards(Transform parent, FactoryPlan plan)
        {
            steam = plan.Theme != FactoryTheme.Power;
            period = plan.Leg == ShiftLeg.SteamHall ? 4.85f : 5.25f;
            warningStart = period * .35f;
            liveStart = warningStart + .82f;
            liveEnd = liveStart + 1.38f;
            for (int z = 0; z < plan.Map.Length; z++)
                for (int x = 0; x < plan.Map[z].Length; x++)
                {
                    char cell = plan.Map[z][x];
                    if (cell != '^' && cell != '~') continue;
                    Vector3 point = FactoryPlan.Tile(x, z);
                    DemoVisualFactory.NightDeck(parent, steam ? "Purge grate" : "Live floor plate", point + Vector3.up * .027f,
                        new Vector3(2.04f, .054f, 2.04f), "dark");
                    for (int i = -2; i <= 2; i++)
                        DemoVisualFactory.NightDeck(parent, "Grate rib", point + new Vector3(i * .32f, .066f, 0),
                            new Vector3(.065f, .035f, 1.76f), "steel");
                    var warning = new GroundOutline(parent, "Facility hazard tile", Rest, .13f);
                    warning.Lane(point - Vector3.forward * 1.01f, Vector3.forward, 2.02f, 1.01f);
                    tiles.Add(new Tile { Center = point, Bank = cell == '^' ? 1 : 2, Warning = warning });
                }
        }

        internal void Isolate(int bank)
        {
            if (bank == 0) return;
            isolated[bank] = true;
            phases[bank] = 0;
            foreach (Tile tile in tiles)
                if (tile.Bank == bank) tile.Warning.Hide();
        }

        internal void Tick(DemoGame game, float time, DemoEnemy mechanismTarget)
        {
            int first = phases[1], second = phases[2];
            for (int bank = 1; bank <= 2; bank++)
            {
                if (isolated[bank]) continue;
                float cycle = Mathf.Repeat(time + (bank - 1) * period * .51f, period);
                phases[bank] = cycle < warningStart ? 0 : cycle < liveStart ? 1 : cycle < liveEnd ? 2 : 0;
            }
            bool standing = false;
            foreach (Tile tile in tiles)
            {
                if (isolated[tile.Bank]) continue;
                int phase = phases[tile.Bank];
                tile.Warning.Colorize(phase == 2 ? Live : phase == 1 ? Warn : Rest);
                if (phase == 2 && (tile.Bank == 1 ? first : second) != 2)
                {
                    if (steam) DemoEffects.TankVent(tile.Center + Vector3.up * .16f, Vector3.up);
                    else DemoEffects.Impact(tile.Center + Vector3.up * .12f, Vector3.up, DemoGame.Energy, .72f);
                    foreach (var enemy in game.Enemies)
                    {
                        if (enemy == null || enemy == mechanismTarget || enemy.Body.IsDead ||
                            enemy.Body.Role == EnemyRole.Boss || enemy.ForkControlled || enemy.OnFactoryTrack ||
                            !Contains(tile.Center, enemy.transform.position)) continue;
                        game.RailDamage(enemy, steam ? 28f : 22f, tile.Center);
                    }
                }
                if (standing || phase != 2 || !Contains(tile.Center, game.Player.position)) continue;
                standing = true;
                game.DamagePlayer(steam ? 13 : 12, tile.Center, steam ? "被蒸汽烫伤" : "踩到带电地板");
            }
            if (standing && !stoodInDanger) Contacts++;
            stoodInDanger = standing;
        }

        internal bool LiveAt(Vector3 point) => AlertAt(point, 2);

        internal bool WarningAt(Vector3 point) => AlertAt(point, 1);

        private bool AlertAt(Vector3 point, int minimumPhase)
        {
            foreach (Tile tile in tiles)
                if (phases[tile.Bank] >= minimumPhase && Contains(tile.Center, point)) return true;
            return false;
        }

        internal bool OnGrate(Vector3 point)
        {
            foreach (Tile tile in tiles)
                if (Contains(tile.Center, point)) return true;
            return false;
        }

        private static bool Contains(Vector3 tile, Vector3 point) =>
            Mathf.Abs(point.x - tile.x) < 1.01f && Mathf.Abs(point.z - tile.z) < 1.01f;
    }
}
