using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal sealed class ReflowYard
    {
        [System.Flags]
        internal enum Tool { None = 0, Furnace = 1, Magnet = 2, Crane = 4 }

        internal static readonly Vector3 Start = ShiftWorld.At(-.7f, -5.7f);
        internal static readonly Vector3 Intake = ShiftWorld.At(-5.8f, 4.7f);
        internal static readonly Vector3 Pad = ShiftWorld.At(5.35f, .86f);
        internal static readonly Vector3 Exit = ShiftWorld.At(9.65f, 6.8f);
        internal const float WedgeTravel = .31f, FurnaceTravel = .57f;
        private const float WedgeWindup = .16f, FurnaceWindup = .63f, MagnetWindup = .26f;
        private const float PadRange = 5.95f, FurnaceLength = 12.2f, FurnaceWidth = 1.53f;
        private const float WedgeWidth = 1.04f, MagnetRelease = .78f, Inactive = -1;
        private readonly DemoGame game;
        private readonly ReflowScene scene;
        private readonly GroundOutline feed, fire, socket, ram, wedge, hatch, crosswind;
        private readonly HashSet<DemoEnemy> fired = new HashSet<DemoEnemy>();
        private readonly HashSet<DemoEnemy> cracked = new HashSet<DemoEnemy>();
        private readonly List<DemoEnemy> latched = new List<DemoEnemy>(5);
        private float MagnetRange => game.LongCable ? PadRange * 1.22f : PadRange;
        private bool cooledByMagnet;
        private readonly DemoEnemy warden;
        private Vector3 wedgeStart, wedgeAxis, ramStart, ramAxis;
        private float clock, wedgeAge = Inactive, wedgeLength, furnaceAge = Inactive, magnetAge = Inactive;
        private float heat, armedTime, openTime, attackRest = 1.25f, wind, rush, recoil, gate, nextSupply = 3.2f;
        private float nextDraft = 9.6f;
        private Tool armed, used, lastPair;
        private bool flameHitPlayer, rushHitPlayer, motorDown, ramBlocked, draftFired, draftHitPlayer;
        private int reinforcements, openingCount;
        private bool secondPhase;

        internal const float RecoveryThreshold = .48f;
        internal bool SecondPhase => secondPhase;

        internal readonly bool Pressure;
        internal bool Ready => motorDown;
        internal bool FurnaceReady => furnaceAge < 0;
        internal bool FurnaceHot => heat > 0;
        internal bool PadLive => magnetAge >= MagnetWindup && magnetAge < 3.45f;
        internal bool Open => openTime > 0;
        internal float OpenAmount => openTime / OpenLength;
        internal float ArmAmount => armedTime / ArmLength;
        internal Tool Armed => armed;
        internal Tool Used => used;
        internal int ToolsUsed => Count(used);
        internal int Openings => openingCount;
        internal float BossHealth => warden == null ? 0 : warden.Body.HealthNormalized;
        internal bool NewTime { get; set; }
        internal string Objective => Ready ? "到出货门交班" : Open ? "护壳打开，打炉芯" :
            Armed != Tool.None ? "换一道机关，趁热开壳" : "用两种机关打中炉钳";
        private float ArmLength => Pressure ? 10.5f : 15f;
        private float OpenLength => Pressure ? 6.4f : 8.0f;
        private Vector3 Player => game.Player.position;
        private bool WardenAlive => warden != null && !warden.Body.IsDead;

        internal ReflowYard(DemoGame owner, bool pressure)
        {
            game = owner;
            Pressure = pressure;
            var world = ShiftWorld.Node(game.RunWorld, "Reflow yard", Vector3.zero);
            scene = DemoVisualFactory.ReflowPlant(world);
            feed = new GroundOutline(world, "Find furnace feed", new Color32(248, 191, 97, 255), .08f);
            fire = new GroundOutline(world, "Furnace blast corridor", DemoGame.Danger, .074f);
            socket = new GroundOutline(world, "Magnet boundary", new Color32(101, 219, 211, 255), .072f);
            ram = new GroundOutline(world, "Charge rail", DemoGame.Danger, .106f);
            wedge = new GroundOutline(world, "Wedge sweep", DemoGame.Yellow, .088f);
            hatch = new GroundOutline(world, "Shipping readiness", DemoGame.Energy, .074f);
            crosswind = new GroundOutline(world, "High-pressure crossdraft", DemoGame.Danger, .078f);
            var rating = EnemyCatalog.Get(EnemyRole.FoundryWarden);
            if (Pressure) rating.Health += 71;
            warden = game.Spawn(EnemyRole.FoundryWarden, ShiftWorld.At(-3.77f, 1.55f), configuration: rating);
            game.Spawn(EnemyRole.Chaser, ShiftWorld.At(-3.80f, -4.12f));
            game.Spawn(EnemyRole.SlagSnail, ShiftWorld.At(4.32f, 3.64f));
            if (Pressure) game.Spawn(EnemyRole.Gunner, ShiftWorld.At(8.65f, 4.35f));
            scene.Pose(0, 0, 0, 0, Vector3.zero, false);
        }

        internal static string Label(Tool tool) => tool switch
        {
            Tool.Furnace => "炉浪",
            Tool.Magnet => "磁台",
            Tool.Crane => "落锤",
            _ => ""
        };

        private static int Count(Tool mask) =>
            ((mask & Tool.Furnace) != 0 ? 1 : 0) + ((mask & Tool.Magnet) != 0 ? 1 : 0) + ((mask & Tool.Crane) != 0 ? 1 : 0);

        internal string Prompt() => Ready && FlatDistance(Player, Exit) < 2.05f ? "交班" : null;

        internal bool Use()
        {
            if (Prompt() == null) return false;
            game.FinishReflow();
            return true;
        }

        internal bool IntakeAlong(Vector3 from, Vector3 direction, float length, out float entry)
        {
            entry = 0;
            if (!FurnaceReady) return false;
            // The open rollers face south. Passing behind the mouth can't feed the furnace.
            float cross = direction.z;
            if (cross < .17f || from.z > Intake.z + .013f) return false;
            entry = Mathf.Max(0, (Intake.z - from.z) / cross);
            return entry <= length && Mathf.Abs(from.x + direction.x * entry - Intake.x) <= 1.31f;
        }

        internal void LoadFurnace()
        {
            if (!FurnaceReady || Ready) return;
            fired.Clear();
            flameHitPlayer = false;
            furnaceAge = 0;
            heat = 8.6f;
            game.Sound.Play("yard_feed", .87f);
            game.ShowHint("炉温已升高。天车下一锤会二次落击。", 2.65f);
        }

        internal void VentHeat() => heat = 0;

        internal bool StartMagnet()
        {
            if (Ready || PadLive || magnetAge >= 0) return false;
            magnetAge = 0;
            cooledByMagnet = false;
            latched.Clear();
            game.Sound.Play("yard_coil", .86f);
            return true;
        }

        internal void BeginWedge(Vector3 aim)
        {
            wedgeAge = 0f;
            cracked.Clear();
            wedgeAxis = aim - Player;
            wedgeAxis.y = 0;
            wedgeAxis = wedgeAxis.sqrMagnitude > .09f ? wedgeAxis.normalized : game.Player.forward;
            wedgeStart = Player + wedgeAxis * LoaderFlight.Wall(Player, wedgeAxis, game.DrivingLoader ? .94f : .46f, out _);
            wedgeLength = LoaderFlight.Wall(wedgeStart, wedgeAxis, 7.65f, out _);
            if (wedgeLength <= .08f) wedgeAge = Inactive;
            game.Sound.Play("crane_lock", .42f);
        }

        internal bool CraneHit(Vector3 point, float radius)
        {
            if (WardenAlive && FlatDistance(point, warden.transform.position) <= radius && Clear(point, warden.Center))
                Overload(Tool.Crane, point);
            return PadLive && FlatDistance(point, Pad) < 2.1f && Clear(point, Pad + Vector3.up * .72f);
        }

        internal void DischargeMagnet()
        {
            if (!PadLive) return;
            magnetAge = 3.45f;
            game.FoundryFx.Coil(Pad, 3.6f, true);
            game.Sound.Play("yard_conjugate", 1f);
            game.ShowHint("磁锤连锁", 1.8f);
            game.LoaderKick(1.48f);
            foreach (var enemy in game.Enemies)
            {
                if (!Active(enemy) || FlatDistance(enemy.transform.position, Pad) > 3.6f || !Clear(Pad, enemy.Center)) continue;
                if (enemy == warden) Overload(Tool.Magnet, Pad);
                game.RailDamage(enemy, 49f, Pad + Vector3.up * .72f);
                if (enemy != warden) enemy.PushFromMelee(enemy.transform.position - Pad, 6.2f);
            }
        }

        internal void Tick(float dt)
        {
            if (dt <= 0) return;
            clock += dt;
            if (!WardenAlive && !motorDown)
            {
                motorDown = true;
                wind = rush = 0;
                ram.Hide(); crosswind.Hide();
                hatch.Circle(Exit, 1.24f);
                game.Sound.Play("dispatch_latch", .90f);
                game.ShowHint("出货门已开。", 2.25f);
                game.ReflowMotorDown();
            }
            TickWedge(dt);
            TickFurnace(dt);
            TickMagnet(dt);
            if (FurnaceReady && !Ready) feed.Circle(Intake, game.ReflowFeedPreview ? 1.26f : .57f);
            else feed.Hide();
            if (Ready) gate = Mathf.MoveTowards(gate, 1, dt * 1.6f);
            else
            {
                heat = Mathf.Max(0, heat - dt);
                armedTime = Mathf.Max(0, armedTime - dt);
                if (armedTime <= 0) armed = Tool.None;
                openTime = Mathf.Max(0, openTime - dt);
                if (!secondPhase && BossHealth <= RecoveryThreshold + .0001f)
                {
                    secondPhase = true;
                    openTime = armedTime = 0;
                    armed = Tool.None;
                    warden.Warden.SetExposed(false);
                    nextDraft = Mathf.Min(nextDraft, 2.25f);
                    game.Sound.PlayContact("unit_kiln", warden.Center, .9f);
                    game.FoundryFx.Breach(warden.transform.position, -warden.transform.forward);
                }
                TickWarden(dt);
                SpawnFuel(dt);
                if (Pressure || secondPhase) TickDraft(dt);
            }
            float firePose = furnaceAge < 0 ? 0 : Mathf.Sin(Mathf.Clamp01(furnaceAge / 1.72f) * Mathf.PI);
            float padPose = magnetAge < 0 ? 0 : Mathf.Clamp01(magnetAge * 5f) * (1f - Mathf.Clamp01((magnetAge - 3.10f) / .58f));
            scene.Pose(clock, firePose, padPose, gate, game.CraneTarget, game.CraneAiming || game.CraneInFlight);
        }

        private void TickWedge(float dt)
        {
            if (wedgeAge < 0) return;
            float past = wedgeAge;
            wedgeAge += dt;
            if (wedgeAge < WedgeWindup)
            {
                wedge.Lane(wedgeStart, wedgeAxis, wedgeLength, WedgeWidth);
                return;
            }
            if (past < WedgeWindup)
            {
                wedge.Hide();
                game.FoundryFx.Wedge(wedgeStart, wedgeAxis, wedgeLength);
                game.Sound.Play("yard_wedge", .91f);
                game.LoaderKick(.58f);
            }
            Vector3 front = wedgeStart + wedgeAxis * (wedgeLength * Mathf.Clamp01((wedgeAge - WedgeWindup) / WedgeTravel));
            foreach (var enemy in game.Enemies)
            {
                if (!Active(enemy) || cracked.Contains(enemy) ||
                    DemoGame.SegmentDistance(enemy.transform.position, wedgeStart, front) > WedgeWidth ||
                    !Clear(wedgeStart, enemy.Center)) continue;
                cracked.Add(enemy);
                bool liftable = PlayerLoader.CanLift(enemy);
                enemy.ShockCouplings(wedgeStart);
                game.RailDamage(enemy, game.StrongPulse ? 44f : 24f, wedgeStart);
                if (!liftable && PlayerLoader.CanLift(enemy) && game.DrivingLoader && !enemy.Body.IsDead)
                    game.ShowHint("黄甲已脱。按住左键铲起，再甩向炉口。", 2.7f);
                if (enemy != warden)
                {
                    if (game.MagneticPulse) game.PullWithPulse(enemy, wedgeStart + wedgeAxis * 2.4f);
                    else enemy.PushFromMelee(wedgeAxis, 4.05f);
                }
            }
            if (wedgeAge >= WedgeWindup + WedgeTravel) wedgeAge = Inactive;
        }

        private void TickFurnace(float dt)
        {
            if (furnaceAge < 0) return;
            float past = furnaceAge;
            furnaceAge += dt;
            Vector3 direction = Vector3.back;
            if (furnaceAge < FurnaceWindup)
            {
                fire.Lane(Intake, direction, FurnaceLength, FurnaceWidth);
                return;
            }
            if (past < FurnaceWindup)
            {
                fire.Hide();
                game.FoundryFx.Furnace(Intake, direction, FurnaceLength, FurnaceWidth);
                game.Sound.Play("yard_furnace", .93f);
            }
            float travel = (furnaceAge - FurnaceWindup) / FurnaceTravel;
            if (travel <= 1.25f || past < FurnaceWindup + FurnaceTravel)
            {
                Vector3 front = Intake + direction * (FurnaceLength * Mathf.Clamp01(travel));
                foreach (var enemy in game.Enemies)
                {
                    if (!Active(enemy) || fired.Contains(enemy) ||
                        !InFront(enemy.transform.position, Intake, front, FurnaceWidth + (enemy == warden ? .31f : 0)) ||
                        !Clear(Intake, enemy.Center)) continue;
                    fired.Add(enemy);
                    if (enemy == warden) Overload(Tool.Furnace, Intake);
                    game.RailDamage(enemy, enemy == warden ? 76f : 88f, Intake);
                }
                if (!flameHitPlayer && InFront(Player, Intake, front, FurnaceWidth) && Clear(Intake, game.PlayerCenter))
                {
                    flameHitPlayer = true;
                    game.DamagePlayer(Pressure ? 16f : 10f, Intake, "回火炉浪");
                }
            }
            if (furnaceAge >= 3.35f) furnaceAge = Inactive;
        }

        private void TickMagnet(float dt)
        {
            if (magnetAge < 0) return;
            float past = magnetAge;
            magnetAge += dt;
            if (magnetAge < MagnetWindup) { socket.Circle(Pad, MagnetRange); return; }
            if (past < MagnetWindup)
            {
                socket.Circle(Pad, 2.18f);
                game.FoundryFx.Coil(Pad, MagnetRange, false);
                foreach (var enemy in game.Enemies)
                {
                    if (!Active(enemy) || (enemy != warden && !enemy.CanBeTowed) ||
                        FlatDistance(enemy.transform.position, Pad) > MagnetRange || !Clear(Pad, enemy.Center)) continue;
                    latched.Add(enemy);
                    game.FoundryFx.Tether(Pad, enemy.transform, enemy == warden);
                    if (enemy != warden) enemy.Interrupt(1.34f);
                    else { wind = rush = 0; ram.Hide(); }
                }
                if (latched.Count > 0) game.ShowHint("用落锤砸亮起的磁台，触发连锁。", 1.9f);
                else game.ShowHint("把敌机引到磁台附近再通电。", 1.9f);
            }
            if (past < MagnetRelease)
            {
                foreach (var enemy in latched)
                {
                    if (!Active(enemy)) continue;
                    Vector3 p = enemy.transform.position;
                    Vector3 remaining = Pad - p;
                    float excess = Mathf.Max(0, remaining.magnitude - (enemy == warden ? .81f : 1.55f));
                    enemy.transform.position = game.MoveBody(p, remaining.normalized * Mathf.Min(excess, dt * 10.7f),
                        enemy == warden ? 1.03f : .42f);
                    if (magnetAge < MagnetRelease || FlatDistance(enemy.transform.position, Pad) > 2.38f) continue;
                    if (!cooledByMagnet && game.CoolingReel)
                    {
                        cooledByMagnet = true;
                        game.CoolFromReel(Pad + Vector3.up * .72f);
                    }
                    if (enemy == warden) Overload(Tool.Magnet, Pad);
                    game.RailDamage(enemy, enemy == warden ? 36 : 22, Pad);
                }
            }
            if (magnetAge >= 3.45f) socket.Hide();
            if (magnetAge >= 3.70f) { magnetAge = Inactive; latched.Clear(); }
        }

        private void Overload(Tool tool, Vector3 at)
        {
            used |= tool;
            if (Open || armed == tool) return;
            recoil = .77f;
            attackRest = Mathf.Max(.65f, attackRest);
            wind = rush = 0;
            ram.Hide();
            if (armed != Tool.None && armedTime > 0)
            {
                Tool pair = armed | tool;
                if (Pressure && pair == lastPair)
                {
                    armed = tool;
                    armedTime = ArmLength;
                    game.ShowHint("炉钳已适应这套连法。加进另一道机关。", 2.4f);
                    return;
                }
                lastPair = pair;
                openTime = OpenLength;
                armed = Tool.None;
                armedTime = 0;
                openingCount++;
                warden.Warden.SetExposed(true);
                game.FoundryFx.Breach(warden.transform.position, warden.transform.forward);
                game.Sound.Play("yard_unseal", .92f);
                game.ReflowContact(warden.Center, 1.35f);
            }
            else
            {
                armed = tool;
                armedTime = ArmLength;
                game.ReflowContact(at, .75f);
            }
        }

        private void TickWarden(float dt)
        {
            if (!WardenAlive) return;
            Vector3 position = warden.transform.position;
            float drive = 0;
            recoil = Mathf.MoveTowards(recoil, 0, dt * 3.2f);
            if (Open || magnetAge >= MagnetWindup && magnetAge <= MagnetRelease && latched.Contains(warden))
            {
                warden.Warden.Pose(dt, 0, Open, .12f, recoil);
                return;
            }
            Vector3 delta = Player - position;
            delta.y = 0;
            if (rush > 0)
            {
                float step = Mathf.Min(rush, dt) * (Pressure || secondPhase ? 14.2f : 12.6f);
                Vector3 next = game.MoveBody(position, ramAxis * step, 1.03f);
                warden.transform.position = next;
                drive = 2.4f;
                if (!rushHitPlayer && DemoGame.SegmentDistance(Player, position, next + ramAxis * 1.12f) < 1.46f &&
                    Clear(position, game.PlayerCenter))
                {
                    rushHitPlayer = true;
                    game.DamagePlayer(Pressure ? 24f : 18f, position, "炉钳冲顶");
                }
                rush = Mathf.Max(0, rush - dt);
                if ((next - position).sqrMagnitude < .04f * step * step) rush = 0;
                if (rush <= 0)
                {
                    game.FoundryFx.Wedge(next - ramAxis * .64f, ramAxis, 1.62f);
                    game.Sound.Play("impact", .74f);
                    recoil = .73f;
                }
            }
            else if (wind > 0)
            {
                wind -= dt;
                if (wind <= 0)
                {
                    ram.Hide();
                    if (!ramBlocked)
                    {
                        rush = .48f;
                        rushHitPlayer = false;
                        game.Sound.Play("yard_wedge", .6f);
                    }
                }
            }
            else
            {
                attackRest -= dt;
                Vector3 steer = game.NavigationPoint(position, Player) - position;
                steer.y = 0;
                if (steer.sqrMagnitude > .01f)
                    warden.transform.rotation = Quaternion.RotateTowards(warden.transform.rotation, Quaternion.LookRotation(steer), dt * 235f);
                if (attackRest <= 0 && delta.sqrMagnitude < 26f && Clear(position, game.PlayerCenter))
                {
                    ramStart = position;
                    ramAxis = delta.sqrMagnitude > .04f ? delta.normalized : warden.transform.forward;
                    float length = LoaderFlight.Wall(ramStart, ramAxis, Pressure ? 7.15f : 6.24f, out _);
                    ramBlocked = length < 1.04f;
                    ram.Lane(ramStart, ramAxis, length, 1.29f);
                    wind = Pressure ? .61f : .84f;
                    attackRest = Pressure ? 2.01f : 2.86f;
                    game.Sound.Play("forklift_gear", .64f);
                }
                else if (delta.sqrMagnitude > 3.8f)
                {
                    drive = Pressure ? 3.97f : 3.43f;
                    warden.transform.position = game.MoveBody(position, steer.normalized * (dt * drive), 1.03f);
                }
            }
            warden.Warden.Pose(dt, drive, false, wind > 0 ? Mathf.Clamp01(1.25f - wind) : 0f, recoil);
        }

        private void SpawnFuel(float dt)
        {
            nextSupply -= dt;
            if (nextSupply > 0) return;
            nextSupply = .65f;
            int fuel = 0;
            foreach (var enemy in game.Enemies)
                if (Active(enemy) && (enemy.Body.Role == EnemyRole.Chaser || enemy.Body.Role == EnemyRole.SlagSnail)) fuel++;
            if (fuel >= 2) return;
            nextSupply = Pressure ? 3.54f : 4.3f;
            Vector3 spot = (++reinforcements & 1) == 0 ? ShiftWorld.At(9.55f, -5.80f) : ShiftWorld.At(-8.81f, 4.72f);
            game.Spawn(reinforcements % 3 == 0 ? EnemyRole.SlagSnail : EnemyRole.Chaser, spot);
        }

        private void TickDraft(float dt)
        {
            nextDraft -= dt;
            Vector3 origin = ShiftWorld.At(8.15f, 5.45f);
            Vector3 direction = new Vector3(-.835f, 0, -.550f);
            if (nextDraft >= .92f) return;
            float length = LoaderFlight.Wall(origin, direction, 11.1f, out _);
            if (nextDraft > 0) crosswind.Lane(origin, direction, length, 1.18f);
            if (nextDraft > 0) return;
            if (!draftFired)
            {
                draftFired = true;
                crosswind.Hide();
                game.FoundryFx.Furnace(origin, direction, length, 1.18f);
                game.Sound.Play("yard_furnace", .63f);
            }
            Vector3 end = origin + direction * (length * Mathf.Clamp01(-nextDraft / FurnaceTravel));
            if (!draftHitPlayer && InFront(Player, origin, end, 1.18f) && Clear(origin, game.PlayerCenter))
            {
                draftHitPlayer = true;
                game.DamagePlayer(13, origin, "过热排风");
            }
            if (nextDraft < -.63f) { nextDraft = 9.15f; draftFired = draftHitPlayer = false; }
        }

        private static bool Active(DemoEnemy enemy) => enemy != null && !enemy.Body.IsDead && !enemy.ForkControlled;
        private static float FlatDistance(Vector3 from, Vector3 to) { from.y = to.y = 0; return Vector3.Distance(from, to); }
        private static bool InFront(Vector3 point, Vector3 start, Vector3 end, float width)
        {
            point.y = 0;
            Vector3 axis = end - start;
            float along = Vector3.Dot(point - start, axis);
            return along >= 0 && along <= axis.sqrMagnitude && axis.sqrMagnitude > .001f &&
                DemoGame.SegmentDistance(point, start, end) <= width;
        }
        private static bool Clear(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from + Vector3.up * .72f, to, ~0, QueryTriggerInteraction.Ignore);
    }
}
