using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal sealed partial class FactoryRun
    {
        private const float UseRadius = 1.68f;
        private const float ChargeRadius = 1.86f;
        private static readonly Color Working = new Color(.4f, .93f, .77f, .78f);
        private static readonly Color Waiting = new Color(1f, .62f, .22f, .7f);
        private static readonly Color Stalled = new Color(1f, .29f, .14f, .82f);

        internal readonly FactoryPlan Plan;
        private readonly DemoGame game;
        private readonly Transform world;
        private readonly FactoryHazards hazards;
        private readonly Dictionary<char, Transform> lamps = new Dictionary<char, Transform>();
        private readonly Dictionary<char, BoxCollider> doors;
        private readonly List<DemoEnemy> enemies = new List<DemoEnemy>();
        private readonly GroundOutline highlight;
        private readonly Transform shutter;

        private int index, slips, relay, lastCheckpoint;
        private float time, deadline, hold, health;
        private bool engaged, laterSent, charging, chargeBlocked, express, complete;
        private Vector3 cue;
        private Transform cargo;
        private bool carrying;
        private float cargoTime;

        internal FactoryRun(DemoGame game, FactoryPlan plan)
        {
            this.game = game;
            Plan = plan;
            world = DemoVisualFactory.FactoryFloor(game.RunWorld, plan, out doors);
            hazards = new FactoryHazards(world, plan);
            highlight = new GroundOutline(world, "Machine contact pad", Waiting, .13f);
            shutter = DemoVisualFactory.FreightDoor(world, plan.At('X'));
            DemoVisualFactory.BayMarker(world, plan.At('X'), "Exit sensor", 1.95f);
        }

        internal Vector3 Start => LoaderStage && Fit != LoaderFit.Stock ? launch : Plan.At('S');
        internal bool LoaderStage => Plan.Steps[0].Job == FactoryJob.Fork;
        internal LoaderFit Fit => Plan.Steps[0].Contact == FactoryContact.Burst ? LoaderFit.Burst :
            Plan.Steps[0].Contact == FactoryContact.Bank ? LoaderFit.Rebound : LoaderFit.Stock;
        internal bool Ready => index >= Plan.Steps.Length;
        internal FactoryStep Current => Ready ? null : Plan.Steps[index];
        internal int Step => index;
        internal bool NewTime { get; set; }
        internal float WalkFactor => carrying ? Current.Seconds > 0f ? .80f : .74f : 1f;
        internal bool Mastered => Plan.Medal switch
        {
            FactoryMedal.Clean => hazards.Contacts == 0 && slips == 0,
            FactoryMedal.Intact => slips == 0,
            FactoryMedal.Fast => time <= Plan.Limit,
            FactoryMedal.Express => express && FreightIntact,
            FactoryMedal.Freight => FreightIntact,
            _ => false
        };

        internal Vector3 Guidance => Ready ? Plan.At('X') : cue;
        internal string Marker
        {
            get
            {
                if (Ready) return "出口";
                return Current.Job switch
                {
                    FactoryJob.Breakers => "电闸",
                    FactoryJob.Panel => Plan.Theme == FactoryTheme.Steam ? "阀门" : "开关",
                    FactoryJob.Sync => "接线台",
                    FactoryJob.Carry => carrying ? "送货台" : "取货",
                    FactoryJob.Hold => "供电区",
                    FactoryJob.Press => "压机开关",
                    FactoryJob.Fight => engaged ? "敌机" : "前方",
                    FactoryJob.Escort => cart == null ? "道岔开关" : "货车",
                    FactoryJob.Fork => ForkMarker,
                    FactoryJob.Tow => lastCheckpoint == 1 ? "中转垫" : "收货框",
                    _ => ""
                };
            }
        }

        internal string Objective
        {
            get
            {
                if (Ready) return "从出货门出去";
                switch (Current.Job)
                {
                    case FactoryJob.Breakers: return "选一路断电，从那边过去";
                    case FactoryJob.Panel: return Plan.Theme == FactoryTheme.Steam ? "看准空档，关掉阀门" :
                        Plan.Leg == ShiftLeg.LastDeparture ? "打开信号" : "打开检修门";
                    case FactoryJob.Sync: return relay == 0 ? $"准备好路线，再接 {Current.Sites.Length} 道开关" :
                        $"接通下一道开关　{relay}/{Current.Sites.Length}　{RemainingSeconds(deadline - time)}";
                    case FactoryJob.Carry:
                        if (!carrying) return "先拿货，留意旁边的敌机";
                        return Current.Seconds > 0f ? $"冷箱送到维修台　{RemainingSeconds(cargoTime)}" : "把货送到装卸台";
                    case FactoryJob.Hold:
                        string status = chargeBlocked ? "先把圈里的敌机赶开" : "留在圈里维持供电";
                        if (!chargeBlocked && Plan.Leg == ShiftLeg.PressureLab) status = "守住泄压台";
                        return $"{status}　{Mathf.Min(100, Mathf.FloorToInt(hold / Current.Seconds * 100))}%";
                    case FactoryJob.Press: return PressMessage();
                    case FactoryJob.Fight: return Boss != null ? $"击倒{Boss.MachineName}" :
                        engaged ? $"击退敌机　{Remaining()}" : "进入车间";
                    case FactoryJob.Escort: return EscortMessage();
                    case FactoryJob.Fork: return ForkMessage();
                    case FactoryJob.Tow: return fixture != null && fixture.Body.Armor > 0 ? "先拆铁机的外甲" :
                        lastCheckpoint == 1 && Current.Sites.Length > 2 ? "把铁机拖到中转垫" : "绕开隔墙，把铁机拖进收货框";
                    default: return Plan.Order;
                }
            }
        }

        private static string RemainingSeconds(float seconds) => $"{Mathf.Max(0, Mathf.CeilToInt(seconds))} 秒";

        internal DemoEnemy Boss
        {
            get
            {
                if (Current?.Job != FactoryJob.Fight || !engaged) return null;
                foreach (var enemy in enemies)
                    if (Alive(enemy) && EnemyCatalog.IsStationChief(enemy.Body.Role)) return enemy;
                return null;
            }
        }

        internal void Begin()
        {
            if (LoaderStage && Fit != LoaderFit.Stock)
                DemoVisualFactory.CreateImpactBaffle(world, new Vector3(3.75f, 0, 2.45f));
            Physics.SyncTransforms();
            health = game.Health;
            Enter();
        }

        private void Enter()
        {
            deadline = hold = cargoTime = 0f;
            engaged = laterSent = carrying = charging = chargeBlocked = false;
            relay = 0;
            lastCheckpoint = 1;
            cargo = cart = null;
            highlight.Hide();
            highlight.Colorize(Waiting);
            enemies.Clear();
            if (Ready)
            {
                game.Sound.Play("dispatch_latch", .8f);
                highlight.Circle(Plan.At('X'), 1.24f);
                return;
            }

            var job = Current;
            if (job.Sites.Length > 0) cue = Plan.At(job.Sites[0]);
            switch (job.Job)
            {
                case FactoryJob.Breakers:
                case FactoryJob.Panel:
                case FactoryJob.Sync:
                    foreach (char site in job.Sites) Console(site);
                    break;
                case FactoryJob.Carry:
                    ShiftWorld.Cargo(world, cue, true);
                    ShiftWorld.Cargo(world, Plan.At(job.Sites[1]), true);
                    cargo = MachineModels.Build("CoolingCore", world, cue + Vector3.up * .38f);
                    cargo.localScale = Vector3.one * .49f;
                    break;
                case FactoryJob.Press:
                    PreparePress();
                    break;
                case FactoryJob.Hold:
                    DemoVisualFactory.BayMarker(world, cue, "Charging contact", 1.7f);
                    highlight.Circle(cue, ChargeRadius);
                    break;
                case FactoryJob.Fight:
                    highlight.Circle(cue, ChargeRadius);
                    break;
                case FactoryJob.Escort:
                    PrepareEscort();
                    break;
                case FactoryJob.Fork:
                    PrepareFork();
                    break;
                case FactoryJob.Tow:
                    replacement = 0f;
                    for (int n = 1; n < job.Sites.Length; n++)
                        DemoVisualFactory.BayMarker(world, Plan.At(job.Sites[n]), "Tow receiving cradle", 2.2f);
                    cue = Plan.At(job.Sites[1]);
                    highlight.Circle(cue, 1.95f);
                    SpawnTowTarget();
                    break;
            }
        }

        private void Console(char site)
        {
            lamps[site] = DemoVisualFactory.FactoryConsole(world, Plan.At(site), Plan.Theme == FactoryTheme.Steam);
            On(site, false);
        }

        private void On(char site, bool powered) => lamps[site].gameObject.SetActive(powered);

        private void Advance()
        {
            bool leavingBoss = System.Array.Exists(Current.Crew.Roles, EnemyCatalog.IsStationChief);
            foreach (char key in Current.Doors)
                doors[key].enabled = false;
            if (Current.Doors.Length > 0)
            {
                Physics.SyncTransforms();
                game.RefreshYardNavigation();
                game.Sound.Play("dispatch_latch", .74f);
            }
            else game.Sound.Play("dispatch_switch", .64f);
            if (Current.Repair > 0)
            {
                game.RepairAtFactoryStation(Current.Repair);
                game.ShowHint(Plan.Leg == ShiftLeg.LastDeparture ? "补了耐久，去接最后一辆车。" :
                    "补了耐久，从检修门进下一间。", 3.1f);
            }
            index++;
            Enter();
            if (leavingBoss) game.FactoryBossMusic(false);
        }

        private bool Near(Vector3 point, float distance = UseRadius) =>
            (game.Player.position - point).sqrMagnitude <= (distance + 0.65f) * (distance + 0.65f);

        private int ChoiceNear(string options)
        {
            Vector3 first = Plan.At(options[0]), second = Plan.At(options[1]);
            bool firstNear = Near(first), secondNear = Near(second);
            if (!firstNear) return secondNear ? 1 : -1;
            return !secondNear || (first - game.Player.position).sqrMagnitude <= (second - game.Player.position).sqrMagnitude ? 0 : 1;
        }

        internal string Prompt()
        {
            if (complete) return null;
            if (Ready) return Near(Guidance, 2f) ? "出门" : null;
            if (Current.Job == FactoryJob.Breakers)
            {
                int side = ChoiceNear(Current.Sites);
                return side == 0 ? "断左路的电" : side == 1 ? "断右路的电" : null;
            }
            if (Current.Job == FactoryJob.Escort && cart == null)
            {
                int route = ChoiceNear(Current.Switches);
                return route == 0 ? "走近道" : route == 1 ? "绕开喷口" : null;
            }
            if (Current.Job == FactoryJob.Fork) return CanRestock ? "装下一台" : null;
            if (!Near(Guidance)) return null;
            return Current.Job switch
            {
                FactoryJob.Panel => Plan.Theme == FactoryTheme.Steam ? "关阀" : "扳开关",
                FactoryJob.Sync => relay > 0 ? "接通" : "开始接线",
                FactoryJob.Carry => carrying ? "放进去" : "拿起来",
                FactoryJob.Press when pressAge <= 0f => "启动压机",
                _ => null
            };
        }

        internal Vector3 Controls => Current?.Job switch
        {
            FactoryJob.Fork when CanRestock => launch,
            FactoryJob.Breakers when ChoiceNear(Current.Sites) == 1 => Plan.At(Current.Sites[1]),
            FactoryJob.Escort when cart == null && ChoiceNear(Current.Switches) == 1 => Plan.At(Current.Switches[1]),
            _ => Guidance
        };

        internal bool Use()
        {
            if (Prompt() == null) return false;
            if (Ready) { complete = true; game.FinishExpansion(this); return true; }
            var job = Current;
            switch (job.Job)
            {
                case FactoryJob.Breakers:
                    int side = ChoiceNear(job.Sites);
                    hazards.Isolate(side + 1);
                    On(job.Sites[side], true);
                    Advance();
                    break;
                case FactoryJob.Fork:
                    Restock();
                    break;
                case FactoryJob.Panel:
                    hazards.Isolate(job.Bank);
                    On(job.Sites[0], true);
                    Advance();
                    break;
                case FactoryJob.Sync:
                    UseRelay();
                    break;
                case FactoryJob.Carry:
                    if (carrying)
                    {
                        cargo.SetPositionAndRotation(cue + Vector3.up * .38f, Quaternion.identity);
                        DemoEffects.MetalContact(cue + Vector3.up * .32f, Vector3.up, false);
                        Advance();
                    }
                    else
                    {
                        carrying = true;
                        cargoTime = job.Seconds;
                        cue = Plan.At(job.Sites[1]);
                        Engage(job.Crew);
                        game.Sound.Play("install_rivet", .6f);
                    }
                    break;
                case FactoryJob.Press:
                    pressPrimed = clampTime > 0f && Alive(fixture);
                    if (pressPrimed) fixture.Interrupt(.73f);
                    pressAge = .001f;
                    pressLights.gameObject.SetActive(true);
                    game.Sound.Play("anchor_set", .7f);
                    break;
                case FactoryJob.Escort:
                    express = ChoiceNear(job.Switches) == 0;
                    On(job.Switches[express ? 0 : 1], true);
                    BeginEscort(express ? job.Sites : job.Alternate);
                    break;
            }
            return true;
        }

        private void UseRelay()
        {
            var job = Current;
            // Check the same clock used by Tick, including when a press lands on the deadline.
            if (relay > 0 && time >= deadline) { ResetRelay(); return; }
            if (relay == 0)
            {
                deadline = time + job.Seconds;
                Engage(job.Crew);
            }
            On(job.Sites[relay], true);
            if (++relay == job.Sites.Length) { Advance(); return; }
            cue = Plan.At(job.Sites[relay]);
            game.Sound.Play("dispatch_switch", .63f);
        }

        private void ResetRelay()
        {
            slips++;
            foreach (char site in Current.Sites) On(site, false);
            relay = 0;
            cue = Plan.At(Current.Sites[0]);
            game.ShowHint("接线超时。看好路线，回第一道重来。", 2.5f);
        }

        internal void Tick(float dt)
        {
            if (dt <= 0 || complete) return;
            time += dt;
            hazards.Tick(game, time, fixture);
            if (!game.Playing) return;
            bool damaged = game.Health < health;
            health = game.Health;
            foreach (BoxCollider gate in doors.Values)
                if (!gate.enabled) LiftDoor(gate.transform, dt);

            if (Ready)
            {
                LiftDoor(shutter, dt);
                if ((game.Player.position - Plan.At('X')).sqrMagnitude <= 9.0f)
                {
                    complete = true;
                    game.FinishExpansion(this);
                }
                return;
            }

            var job = Current;
            switch (job.Job)
            {
                case FactoryJob.Breakers:
                    Vector3 first = Plan.At(job.Sites[0]), second = Plan.At(job.Sites[1]);
                    cue = (game.Player.position - first).sqrMagnitude < (game.Player.position - second).sqrMagnitude ? first : second;
                    break;
                case FactoryJob.Panel:
                    if (!engaged && Near(cue, 4.7f)) Engage(job.Crew);
                    break;
                case FactoryJob.Sync:
                    if (relay > 0 && time >= deadline) ResetRelay();
                    break;
                case FactoryJob.Carry:
                    TickCarry(dt, damaged);
                    break;
                case FactoryJob.Hold:
                    TickHold(dt, damaged);
                    break;
                case FactoryJob.Press:
                    TickPress(dt);
                    break;
                case FactoryJob.Fight:
                    TickFight();
                    break;
                case FactoryJob.Escort:
                    if (cart != null) TickEscort(dt);
                    break;
                case FactoryJob.Fork:
                    TickFork();
                    break;
                case FactoryJob.Tow:
                    TickTow(dt);
                    break;
            }
        }

        private static void LiftDoor(Transform panel, float dt)
        {
            Vector3 at = panel.localPosition;
            at.y = Mathf.MoveTowards(at.y, 2.7f, 4.6f * dt);
            panel.localPosition = at;
        }

        private void TickCarry(float dt, bool damaged)
        {
            if (!engaged && Near(cue, 4.1f)) Engage(Current.Crew);
            if (!carrying) return;
            bool cooledBox = Current.Seconds > 0f;
            if (cooledBox)
                cargoTime -= dt * (hazards.LiveAt(game.Player.position) ? 2.1f : 1f);
            bool spoiled = cooledBox && cargoTime <= 0f;
            if (damaged || spoiled)
            {
                slips++;
                carrying = false;
                cue = spoiled ? Plan.At(Current.Sites[0]) : game.Player.position;
                cargo.SetPositionAndRotation(cue + Vector3.up * .38f, Quaternion.identity);
                game.Sound.Play("impact", .56f);
                game.ShowHint(spoiled ? "冷箱过热，回取货台换一块。" : "货掉在脚边。先清出路，再拿起来。", 2.7f);
                return;
            }
            cargo.SetPositionAndRotation(game.Player.position + Vector3.up * .91f - game.Player.forward * .46f, game.Player.rotation);
        }

        private void Engage(FactoryCrew crew)
        {
            if (engaged) return;
            engaged = true;
            PostCrew(crew);
            if (Boss != null) game.FactoryBossMusic(true);
        }

        private void PostCrew(FactoryCrew crew)
        {
            for (int n = 0; n < crew.Roles.Length; n++)
            {
                EnemyRole role = crew.Roles[n];
                var data = EnemyCatalog.Get(role);
                data.Damage *= Plan.Leg >= ShiftLeg.ControlRoom ? .91f : .83f;
                DemoEnemy enemy = game.Spawn(role, Plan.At(crew.Posts[n]), configuration: data);
                if (enemy != null) enemies.Add(enemy);
            }
        }

        private static bool Alive(DemoEnemy enemy) => enemy != null && !enemy.Body.IsDead;

        private int Remaining()
        {
            int count = 0;
            foreach (var enemy in enemies)
                if (Alive(enemy)) count++;
            return count;
        }

        private void PostReinforcements()
        {
            if (laterSent || Current.Later.Roles.Length == 0) return;
            laterSent = true;
            PostCrew(Current.Later);
            game.Sound.Play("warn", .58f);
            game.ShowHint("有新的敌机进场。", 2.1f);
        }

        private void TickFight()
        {
            if (!engaged && Near(cue, 3.75f))
            {
                Engage(Current.Crew);
                highlight.Hide();
            }
            if (!engaged) return;
            if (Remaining() == 0)
            {
                PostReinforcements();
                if (Remaining() == 0) { Advance(); return; }
            }
            foreach (var enemy in enemies)
                if (Alive(enemy)) { cue = enemy.transform.position; break; }
        }

        private void TickHold(float dt, bool damaged)
        {
            if (!engaged && Near(cue, 4.4f)) Engage(Current.Crew);
            bool standing = Near(cue, ChargeRadius);
            chargeBlocked = Contenders(cue, 2.8f) > 0;
            if (standing && !chargeBlocked && !damaged)
            {
                hold += dt;
                charging = true;
                if (hold >= Current.Seconds * .48f) PostReinforcements();
                highlight.Colorize(Working);
            }
            else
            {
                if (charging && hold > .12f) slips++;
                charging = false;
                float retained = laterSent ? Current.Seconds * .32f : 0f;
                hold = Mathf.Max(retained, hold - dt * (chargeBlocked ? 1.15f : .65f) - (damaged ? 1.25f : 0f));
                highlight.Colorize(chargeBlocked ? Stalled : Waiting);
            }
            if (hold < Current.Seconds) return;
            DemoEffects.MetalContact(cue + Vector3.up * .18f, Vector3.up, true);
            Advance();
        }

        private int Contenders(Vector3 point, float distance)
        {
            int count = 0;
            // An enemy left alive in the previous room can follow and interfere.
            foreach (var enemy in game.Enemies)
                if (Alive(enemy) && enemy.CanBlockFactoryWork && enemy != fixture &&
                    (enemy.transform.position - point).sqrMagnitude < distance * distance &&
                    !Physics.Linecast(enemy.Center, point + Vector3.up * .72f, ~0, QueryTriggerInteraction.Ignore))
                    count++;
            return count;
        }
    }
}
