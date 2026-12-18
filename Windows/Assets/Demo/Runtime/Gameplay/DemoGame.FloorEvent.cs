using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private FloorEvent floorEvent;
        private bool floorDanger;

        // Both terminals are optional. Unvisited terminals never own enemies or stall the wave.
        private sealed partial class FloorEvent
        {
            private sealed class Terminal
            {
                internal readonly Vector3 Point;
                internal readonly Transform Lights;
                private readonly Transform icon;

                internal Terminal(Transform floor, Vector3 point, bool elite)
                {
                    Point = point;
                    Color tint = elite ? new Color(1.6f,.47f,.06f) : new Color(.08f,1.28f,1.04f);
                    var pad = Node(floor, elite ? "Overload" : "Service", point);
                    Block(pad,"Plinth",Vector3.up*.11f,new Vector3(2.6f,.22f,2.1f),Steel);
                    var box = pad.gameObject.AddComponent<BoxCollider>();
                    box.center = Vector3.up*.83f;
                    box.size = new Vector3(2.58f,1.66f,2.08f);
                    Approach.Fit(elite ? "MillCompressor" : "MillCellRack",pad,Vector3.up*.22f,2.42f,1.99f);
                    Lights = Node(pad,"Powered",Vector3.zero);
                    for (int sign = -1; sign <= 1; sign+=2)
                    {
                        Block(pad,"Casing",new Vector3(sign*1.17f,.8f,0),new Vector3(.24f,1.4f,2.04f),Rubber);
                        Block(Lights,"Beacon",new Vector3(sign*1.17f,1.56f,0),new Vector3(.22f,.14f,1.84f),tint,true);
                        for (int n=-2;n<=2;n++)
                            Block(Lights,"Strip",new Vector3(.62f*n,.066f,sign*1.65f),new Vector3(.26f,.036f,.49f),tint,true)
                                .localRotation=Quaternion.Euler(0,sign*33,0);
                    }
                    icon = Node(Lights,"Signal",Vector3.up*2.7f);
                    icon.localRotation=Quaternion.LookRotation(new Vector3(-9,17.5f,13));
                    if (elite)
                    {
                        for (int row=0;row<2;row++)
                            for (int side=-1;side<=1;side+=2)
                                Block(icon,"Rank",new Vector3(side*.3f,.52f*row-.22f,0),new Vector3(.8f,.22f,.11f),tint,true)
                                    .localRotation=Quaternion.Euler(0,0,-side*32);
                    }
                    else
                    {
                        Block(icon,"Cross",Vector3.zero,new Vector3(1.32f,.42f,.12f),tint,true);
                        Block(icon,"Cross",Vector3.zero,new Vector3(.42f,1.32f,.1f),tint,true);
                    }
                }

                internal void Tick(float now) => icon.localPosition = Vector3.up * (2.76f + Mathf.Sin(now*3f)*.14f);
            }

            private readonly DemoGame game;
            private readonly Terminal supply, elite;
            private readonly EnemyArmor[] targets = new EnemyArmor[3];
            private bool chosen, fighting;
            internal int EliteLeft
            {
                get
                {
                    int left = 0;
                    if (fighting)
                        foreach (var body in targets) if (body != null && !body.IsDead) left++;
                    return left;
                }
            }
            internal Vector3? Supply => !chosen && game.roguelikeWave <= 3 ? supply.Point : (Vector3?)null;
            internal Vector3? Elite => !chosen && game.roguelikeWave < 3 ? elite.Point : (Vector3?)null;
            private float RangeSq(Terminal t) => (game.Player.position - t.Point).sqrMagnitude;
            private Terminal Nearest => Elite.HasValue && RangeSq(elite) < RangeSq(supply) ? elite : supply;

            internal FloorEvent(DemoGame game)
            {
                this.game = game;
                var rng = new System.Random(unchecked(game.shiftSeed * 397 ^ game.roguelikeStageNumber * 7907));
                var root = Node(game.RunWorld,"Floor stations",Vector3.zero);
                // Offset diagonal bays away from the four cardinal cranes and freight containers.
                deck = MarkDeck(root,game.roguelikeStageNumber);
                WorkshopDressing.Install(root,game.roguelikeStageNumber,Pads,out fittings,out transfers);
                int sx = rng.Next(2) == 0 ? 1 : -1;
                int sz = rng.Next(2) == 0 ? 1 : -1;
                supply = new Terminal(root,At(sx*rng.Next(23,31),sz*rng.Next(11,21)),false);
                elite = new Terminal(root,At(-sx*rng.Next(23,34),-sz*rng.Next(13,23)),true);
            }

            internal bool Use()
            {
                if (chosen || game.roguelikeWave > 3) return false;
                var target = Nearest;
                if (RangeSq(target) > 3.35f*3.35f) return false;
                if (target == elite)
                {
                    var roles = new[] { EnemyRole.Dasher, EnemyRole.Gunner, EnemyRole.Shield };
                    for (int i = 0; i < targets.Length; i++)
                    {
                        var unit = game.SpawnOnRing(roles[i],i*2.0944f+1,10+i*1.8f,
                            i == 1 ? EliteVariant.Capacitor : EliteVariant.Breacher);
                        targets[i] = unit?.Body;
                        if (targets[i] != null) fighting = true;
                    }
                    if (!fighting) return false;
                    game.roguelikeWaveDelay = 0;
                    game.BattleNote("击败精英，额外强化一次",2.2f);
                }
                else
                {
                    game.health = Mathf.Min(100,game.health+35);
                    game.Heat.Recover(game.Heat.Capacity);
                    game.AddForkliftCharge(.35f);
                    game.BattleNote("补给已领取");
                }
                chosen = true;
                elite.Lights.gameObject.SetActive(false);
                supply.Lights.gameObject.SetActive(false);
                game.Sound.Play(target == elite ? "crane_lock" : "install_rivet", .9f);
                DemoEffects.MetalContact(target.Point+Vector3.up, Vector3.up, false);
                return true;
            }

            internal void Step()
            {
                CheckBoost();
                if (!chosen)
                {
                    supply.Tick(game.elapsed);
                    if (Elite.HasValue) elite.Tick(game.elapsed);
                    else if (elite.Lights.gameObject.activeSelf) elite.Lights.gameObject.SetActive(false);
                }
                if (!fighting) return;
                if (EliteLeft != 0) return;
                fighting = false;
                game.AwardFloorDraft();
            }

            internal bool Marker(bool mobile, out Vector3 point, out string label)
            {
                var t = Nearest;
                point = t.Point;
                label = null;
                if (chosen || game.roguelikeWave > 3 || RangeSq(t) > 16f*16f) return false;
                if (RangeSq(t) > 3.35f*3.35f)
                    label = t == elite ? "精英挑战" : "补给";
                else
                    label = (mobile ? "点交互" : game.settings.Bindings.Format("按 {Interact}")) +
                        (t == elite ? " 挑战精英" : " 领取补给");
                return true;
            }
        }

        // Search around the player rather than clamping spawns to the nearest wall.
        private DemoEnemy SpawnOnRing(EnemyRole role, float angle, float radius, EliteVariant variant = EliteVariant.None)
        {
            bool boss = role == EnemyRole.Boss;
            float extent = boss ? 1.55f : .86f;
            for (int i = 0; i < 40; i++)
            {
                float a = angle + i * 2.399963f;
                float r = radius + (i % 5 - 2) * .85f;
                Vector3 p = Player.position + At(Mathf.Sin(a)*r,Mathf.Cos(a)*r);
                p.y = 0;
                if (Mathf.Abs(p.x) > WorldHalfX - extent || p.z < WorldMinZ+extent || p.z > WorldMaxZ-extent ||
                    Physics.CheckSphere(p+Vector3.up*extent,extent,-1,QueryTriggerInteraction.Ignore)) continue;
                bool free = true;
                foreach (var e in Enemies)
                {
                    if (e == null || e.Body.IsDead) continue;
                    float clearance = e.Body.Role == EnemyRole.Boss ? 4.5f : 2.35f;
                    if ((p-e.transform.position).sqrMagnitude < clearance*clearance) { free = false; break; }
                }
                if (!free) continue;
                if (i < (boss ? 30 : 8) && Physics.SphereCast(PlayerCenter,.32f,(p-Player.position).normalized,out _,r,-1,QueryTriggerInteraction.Ignore)) continue;
                var enemy = Spawn(role,p,variant);
                if (enemy != null) return enemy;
            }
            return null;
        }
    }
}
