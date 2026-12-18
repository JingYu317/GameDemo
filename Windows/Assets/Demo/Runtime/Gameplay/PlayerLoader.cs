using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NightShift
{
    internal sealed class PlayerLoader
    {
        internal static readonly Vector3 PressPoint = new Vector3(-7.3f, 0, .25f);
        internal const float DashRecharge = 2.6f;
        private readonly DemoGame game;
        private readonly ForkliftRig rig;
        private readonly LoaderSight sight;
        private readonly Transform pressDie;
        private readonly HashSet<DemoEnemy> rushHits = new HashSet<DemoEnemy>();
        private LoaderFlight flight;
        private Vector3 velocity, thrust, releasePoint, sightDirection = Vector3.forward;
        private Vector3 shownOrigin, shownDirection;
        private float shownRange;
        private bool hasReleaseLine;
        private DemoEnemy forkTarget;
        private float armorFeedback;
        private float dashTime, scoopTime, grabDelay, dashCooldown, lift, kick, pressAge = 2, nextSupply;
        private float choiceDelay, resultHold;
        private int supplySide;
        private string lastResult = "";
        private bool gripArmed, queueRelease, lineUpScoop, railStruck, choiceShown;
        internal bool Mounted { get; private set; }
        internal bool WasDriven { get; private set; }
        internal DemoEnemy Load { get; private set; }
        internal LoaderFit Attachment { get; private set; }
        internal bool PartEarned { get; private set; }
        internal int Throws { get; private set; }
        internal int Contacts { get; private set; }
        internal int BestChain { get; private set; }
        internal int Crushes { get; private set; }
        internal int Rebounds { get; private set; }
        internal int Bursts { get; private set; }
        internal bool Flying => flight != null;
        internal Vector3 Position => rig.Root.position;

        internal void MoveExternal(Vector3 delta)
        {
            Vector3 to = game.MoveBody(Position, delta, .84f, SortingGate.CabClearance);
            rig.Root.position = to;
            if (Mounted && game.Player != null) game.Player.SetPositionAndRotation(to, rig.Root.rotation);
        }
        internal bool HasPress => pressDie != null;
        internal LoaderFlight.AimPath? AimPath { get; private set; }
        internal float DashReady => 1 - dashCooldown / DashRecharge;

        internal PlayerLoader(DemoGame game, Vector3 position, bool yard, LoaderFit attachment, bool earned)
        {
            this.game = game;
            Attachment = attachment; PartEarned = earned;
            rig = DemoVisualFactory.CreateForklift(game.RunWorld, true);
            rig.Root.position = position; rig.Root.localScale = Vector3.one * .83f;
            MachineModels.Install(attachment, rig.Carriage);
            Transform lamps=null;
            if (yard) pressDie = DemoVisualFactory.CreateBalingPress(game.RunWorld,PressPoint,out lamps);
            sight = new LoaderSight(game.RunWorld,lamps);
        }

        internal void Board()
        {
            bool firstRide = !WasDriven;
            Mounted = WasDriven = true;
            rig.Driver.gameObject.SetActive(true);
            game.TakeLoaderSeat(true, Position, rig.Root.rotation);
            game.Sound.Play("forklift_gear",.7f);
            if (firstRide && game.RailPhase==FurnacePhase.Inactive && !game.ForkliftUltActive && !game.IsMainShift) game.ShowHint("铲起后对准敌群，松手甩投。", 3.6f);
            else game.ShowHint("", 0);
        }

        internal void Dismount(bool automatic=false)
        {
            if(game.SeatLocked)return;
            if (!TryFindStep(out Vector3 step) && !automatic)
            {
                game.ShowHint("挪开车，再下车。",2);
                return;
            }
            if(automatic&&!TryFindStep(out step))step=Position;
            if (Load != null) Drop();
            Mounted = false;
            SuspendControls();
            velocity = Vector3.zero; dashTime = 0;
            rig.Stop(); rig.Driver.gameObject.SetActive(false);
            game.TakeLoaderSeat(false, step, rig.Root.rotation);
            game.Sound.Play("reel_in", .46f);
            if (game.YardBoss!=null && game.YardBoss.CanDetach) game.ShowHint("靠近飞轮按 {Salvage} 拆下。",2f);
            else if (game.RailPhase==FurnacePhase.Inactive) game.ShowHint("靠近驾驶位按 {Interact} 上车。",1.8f);
        }

        internal void TeleportAndBoard(Vector3 at, Quaternion facing)
        {
            if (Load != null) Drop();
            velocity = Vector3.zero;
            dashTime = 0f;
            rig.Root.SetPositionAndRotation(at, facing);
            Board();
        }

        internal void SetDropPose(Vector3 groundPos, Quaternion facing, float height, float squashY)
        {
            if (rig.Root == null) return;
            rig.Beacon.Rotate(0,Time.unscaledDeltaTime*1160,0);rig.Root.SetPositionAndRotation(groundPos + Vector3.up * height, facing);
            float xz = 0.83f * (1f + (1f - squashY) * 0.45f);
            rig.Root.localScale = new Vector3(xz, 0.83f * squashY, xz);
        }

        internal void RetireSummoned()
        {
            if (Load != null) Drop();
            Vector3 exitPos = TryFindStep(out Vector3 step) ? step : Position;
            bool wasMounted = Mounted;
            Mounted = false;
            SuspendControls();
            velocity = Vector3.zero;
            dashTime = 0f;
            if (wasMounted)
            {
                rig.Stop();
                rig.Driver.gameObject.SetActive(false);
                game.TakeLoaderSeat(false, exitPos, rig.Root.rotation);
            }
            if (rig.Root != null) rig.Root.gameObject.AddComponent<LoaderRecall>();
            sight?.ClearCargo();
        }

        private bool TryFindStep(out Vector3 step)
        {
            // Check both cab doors, then the rear quarters. Never put the driver beyond cover.
            for (int i = 0; i < 7; i++)
            {
                float yaw = i==6 ? 180f : (i % 2 == 0 ? -1 : 1) * (90 + 28 * (i / 2));
                Vector3 exit = Quaternion.AngleAxis(yaw, Vector3.up) * rig.Root.forward * 1.95f;
                step = game.MoveBody(Position,exit,.4f,SortingGate.FootClearance);
                if ((step-Position-exit).sqrMagnitude < .09f && game.ClearCabDoor(Position,step)) return true;
            }
            step = Position;
            return false;
        }

        internal void SuspendControls()
        {
            gripArmed = queueRelease = lineUpScoop = false; scoopTime = 0;
            AimPath = null;
            hasReleaseLine = false;
            forkTarget = null; sight.Hide();
        }

        private float runOverCooldown;
        private Transform[] discs;
        private void PowerForks(float dt){
            if(discs==null){
                discs=new Transform[2];
                for(int i=0;i<2;i++){
                    var wheel=ShiftWorld.Node(rig.Carriage,"Overdrive cutter",new Vector3(i==0?-.93f:.93f,-.15f,1.88f));
                    discs[i]=wheel;
                    ShiftWorld.Part(wheel,"Hub",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.96f,.06f,.96f),new Color(.16f,.21f,.26f));
                    ShiftWorld.Part(wheel,"Rotor",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.65f,.09f,.65f),DemoGame.Yellow,true);
                    for(int t=0;t<18;t++){
                        Quaternion rot=Quaternion.Euler(0,20*t,0);
                        ShiftWorld.Block(wheel,"Carbide",rot*Vector3.forward*.49f,new Vector3(.11f,.08f,.19f),DemoGame.Energy,true).localRotation=rot*Quaternion.Euler(0,29,0);
                    }
                }
            }
            discs[0].Rotate(0,1150*dt,0);discs[1].Rotate(0,-1150*dt,0);
        }
        internal void Drive(float dt, Vector3 input, Vector3 aim, bool controls, bool overUI)
        {
            AimPath = null;
            input = game.DrivingInput(input);
            aim.y = 0;
            bool warMachine = game.ForkliftUltActive && Load == null && !game.Recovering;
            if (controls)
            {
                if (warMachine)
                    ReadWarMachineInput(aim, input, overUI);
                else
                    ReadForkInput(aim, overUI);
            }
            if (queueRelease && Load != null && !Load.Body.IsDead && hasReleaseLine)
                Throw(shownOrigin, shownDirection, shownRange);
            hasReleaseLine = false;
            Vector3 aimAt = queueRelease ? releasePoint : aim;
            // Cabin follows traction while both turrets keep the independent pointer bearing.
            Vector3 facing = warMachine && input.sqrMagnitude > .05f ? input : aimAt - Position;
            if (facing.sqrMagnitude > .05f) sightDirection = facing.normalized;
            if (lineUpScoop || dashTime > 0 || scoopTime > 0) sightDirection = thrust;
            float oldYaw = rig.Root.eulerAngles.y;
            rig.Root.rotation = Quaternion.RotateTowards(rig.Root.rotation, Quaternion.LookRotation(sightDirection),
                dt * (warMachine ? 680f : Load == null ? 1160f : 980f));
            if (lineUpScoop && Vector3.Dot(rig.Root.forward, thrust) > .82f)
            {
                lineUpScoop = false; scoopTime = .32f; grabDelay = .14f;
                game.Sound.Play("forklift_gear", .56f);
            }

            bool rushing = dashTime > 0, scooping = scoopTime > 0;
            float ocBoost = (game.OverclockActive ? 1.06f : 1f) * game.StyleMoveSpeedMultiplier;
            Vector3 desired = rushing ? thrust * (16.5f * ocBoost) : scooping ? thrust * 13.5f : input * ((warMachine ? 7.4f : Load == null ? 7.2f : 6.0f) * ocBoost);
            bool braking = input.sqrMagnitude < .01f || Vector3.Dot(velocity, desired) < 0f;
            float acceleration = rushing || scooping ? 240f : braking ? 190f : 145f;
            velocity = Vector3.MoveTowards(velocity, desired, dt * acceleration);
            Vector3 from = Position, to = game.MoveBody(from, velocity * dt, .84f, SortingGate.CabClearance);
            Vector3 travel = to - from;
            rig.Root.position = to;
            game.Player.SetPositionAndRotation(to, rig.Root.rotation);
            if(warMachine && game.Boost02(4))PowerForks(dt);
            runOverCooldown-=dt;
            if (rushing) Ram(from, to);
            else if(warMachine&&velocity.sqrMagnitude>12&&runOverCooldown<=0){
                runOverCooldown=.38f;
                rushHits.Clear();thrust=velocity.normalized;Ram(from,to);
            }
            if (!warMachine && Load == null && !Flying && !rushing && (scooping || gripArmed && !lineUpScoop))
                Catch(FirstOnFork(from, to + rig.Root.forward * 2.85f, rig.Root.forward));
            bool missed = scoopTime > 0 && scoopTime <= dt && Load == null;
            dashTime = Mathf.Max(0,dashTime-dt); scoopTime = Mathf.Max(0,scoopTime-dt);
            if (missed && !gripArmed) game.ShowHint("按住左键，开近小机也能铲起。",1.5f);
            if (Load != null && Load.Body.IsDead) Drop();
            lift = Mathf.MoveTowards(lift,Load != null ? 1 : 0,dt*(Load != null ? 9 : 11));
            kick = Mathf.MoveTowards(kick,0,dt*4.1f);
            rig.DrivePose(dt,Vector3.Dot(travel,rig.Root.forward),Mathf.DeltaAngle(oldYaw,rig.Root.eulerAngles.y),lift,kick,rushing || scooping);

            if (Load != null)
            {
                forkTarget = null;
                Vector3 forward = rig.Root.forward;
                Vector3 origin = Tip(forward);
                float up = .31f+lift*1.02f;
                Load.transform.SetPositionAndRotation(origin+Vector3.up*up,
                    rig.Root.rotation*Quaternion.Euler(-20f*lift,14,9f*lift));
                sight.CargoShadow(origin,up);
                float range = Mathf.Clamp((aimAt-Position).magnitude-(origin-Position).magnitude,4.6f,14.5f);
                var path = LoaderFlight.Trace(origin, forward, range, Attachment, HasPress, game.Reflow);
                sight.Show(path);
                if (!game.Recovering) sight.MarkTargets(path, Load, game.Enemies);
                shownOrigin = origin;
                shownDirection = forward;
                shownRange = range;
                hasReleaseLine = !queueRelease && lift >= .36f;
                if (!queueRelease) AimPath = path;
                if (queueRelease && lift >= .43f && Vector3.Dot(forward,sightDirection) >= .995f)
                    Throw(origin,forward,range);
            }
            else
            {
                if (!lineUpScoop && !scooping) queueRelease = false;
                forkTarget = Flying || rushing ? null : FirstOnFork(to,to+rig.Root.forward*5f,rig.Root.forward);
                sight.ShowFork(forkTarget,rig.Root.forward);
            }
        }

        private void ReadWarMachineInput(Vector3 aim, Vector3 moveInput, bool overUI)
        {
            if (overUI) return;
            var mouse = Mouse.current;
            var controls = game.TouchControls;
            if (game.CombatPointer.Held)
            {
                if (game.TryFireForkliftVulcan(Position, aim))
                {
                    kick = Mathf.Max(kick, 0.35f);
                }
            }

            // RMB Click: 180-deg Hydraulic Heavy Cleave Slam
            if (controls.Active ? controls.Pressed(ShiftTouch.Throw) : mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                if (game.TryFireForkliftCleave(Position, aim))
                {
                    kick = 1f;
                }
            }

            // Q Key: 6-Pod (or 12-Pod) Homing Furnace Rocket Barrage
            if (game.CommandPressed(ShiftControl.Salvage))
            {
                if (game.TryFireForkliftRockets(Position, aim))
                {
                    kick = 0.8f;
                }
            }

            // Space: Turbo Afterburner Ram Dash
            if (dashCooldown <= 0f && game.CommandPressed(ShiftControl.Dash))
            {
                Vector3 dir = moveInput.sqrMagnitude > 0.04f ? moveInput.normalized : (aim - Position);
                dir.y = 0f;
                thrust = dir.sqrMagnitude > 0.04f ? dir.normalized : rig.Root.forward;
                dashTime = 0.24f;
                dashCooldown = DashRecharge;
                rushHits.Clear();
                game.Sound.Play("ram_windup", 0.72f);
                game.OnForkliftDashUsed(Position, thrust);
            }
        }

        private void ReadForkInput(Vector3 aim,bool overUI)
        {
            ShiftPointer pointer = game.CombatPointer;
            if (pointer.Canceled) CancelTouchGrip();
            Vector3 bearing = aim-Position;
            Vector3 direction = bearing.sqrMagnitude>.05f ? bearing.normalized : sightDirection;
            if (!overUI && pointer.Pressed && !queueRelease)
            {
                gripArmed = true;
                if (Load==null && !Flying && grabDelay<=0 && dashTime<=0)
                {
                    thrust = direction;
                    lineUpScoop = true;
                }
            }
            if (pointer.Released && gripArmed)
            {
                gripArmed = false;
                if (Load!=null || lineUpScoop || scoopTime>0)
                {
                    releasePoint=aim; queueRelease=true;
                }
            }
            if (game.DashKeyDown && dashCooldown <= 0)
            {
                thrust = direction; dashTime = .34f; dashCooldown = DashRecharge;
                lineUpScoop = false; scoopTime = 0;
                rushHits.Clear(); railStruck = false;
                game.Sound.Play("forklift_drive", .90f);
                DemoEffects.Vent(Position + Vector3.up * .37f, -thrust);
                DemoEffects.Muzzle(Position + Vector3.up * .55f, -thrust, DemoGame.Yellow, 1.15f);
            }
        }

        internal void CancelTouchGrip()
        {
            gripArmed = lineUpScoop = queueRelease = false;
        }

        private Vector3 Tip(Vector3 direction)
        {
            float length = LoaderFlight.Wall(Position,direction,1.72f,out _);
            return Position + direction * Mathf.Max(0,length-.045f);
        }

        private DemoEnemy FirstOnFork(Vector3 from, Vector3 nose, Vector3 direction)
        {
            DemoEnemy first=null;
            float nearest=float.PositiveInfinity;
            foreach (var unit in game.Enemies)
            {
                if (unit==null || unit.Body.IsDead || unit.ForkControlled) continue;
                if (game.IsRecoveryTarget(unit) || game.YardOrder?.IsTarget(unit) == true) continue;
                Vector3 pos=unit.transform.position;
                float along=Vector3.Dot(pos-from,direction);
                if (along < -.18f || along >= nearest || DemoGame.SegmentDistance(pos,from,nose)>1.65f ||
                    Physics.Linecast(from+Vector3.up*.82f,unit.Center,~0,QueryTriggerInteraction.Ignore)) continue;
                nearest=along; first=unit;
            }
            return first;
        }

        internal static bool CanLift(DemoEnemy unit) => unit.Body.Role!=EnemyRole.Boss && unit.Warden == null && !(unit.NightRig != null && unit.NightRig.Anchored) &&
            (unit.Body.Armor<=0 || unit.Body.Role!=EnemyRole.Shield && unit.Body.Role!=EnemyRole.Carrier &&
                unit.Body.Role!=EnemyRole.RailCrab && unit.Body.Role!=EnemyRole.SlagSnail);

        private void Catch(DemoEnemy unit)
        {
            if (unit==null) return;
            scoopTime=0;
            if (!CanLift(unit))
            {
                if (armorFeedback<=0)
                {
                    armorFeedback=.9f;
                    DemoEffects.Impact(unit.Center,-rig.Root.forward,DemoGame.Yellow,.84f);
                    game.Sound.Play("shield",.58f);
                    game.ShowHint(unit.Warden != null ? "炉钳铲不起来，先用两种机关开壳。" :
                        game.Reflow != null ? "先用 {Pulse} 剥掉黄甲。" :
                        unit.IsForklift ? "铁牛铲不动。拿小机撞它。" : "先按 {Dash} 冲掉黄甲。",1.8f);
                }
                return;
            }
            Load=unit; Load.SetForkControlled(true); lift=.12f;
            velocity*=.22f;
            game.Sound.Play("install_rivet",.72f);
            DemoEffects.Unlatch(unit.Center,Position+Vector3.up*.65f); game.LoaderKick(.36f);
        }

        private void Ram(Vector3 from,Vector3 to)
        {
            Vector3 nose = to + thrust * 1.65f;
            float dmgScale = game.ForkliftRamDamageMultiplier;
            foreach (var unit in game.Enemies)
            {
                if (unit == null || unit.Body.IsDead || unit.ForkControlled || rushHits.Contains(unit) ||
                    DemoGame.SegmentDistance(unit.transform.position, from, nose) > 1.45f + unit.HitRadius ||
                    Physics.Linecast(from + Vector3.up * .8f, unit.Center, ~0, QueryTriggerInteraction.Ignore)) continue;
                rushHits.Add(unit);
                dashCooldown = Mathf.Max(0f, dashCooldown - .55f);
                game.RecoveryContact(unit, RecoveryHit.Ram);
                float dmg = (unit.Body.Role == EnemyRole.Boss ? 48f : 145f) * dmgScale;
                game.RamImpact(unit);
                game.HitWithLoader(unit, game.GuardVehicleHit(unit,dmg*(game.ForkliftUltActive&&game.Boost02(4)?2:1)), from, false);
                game.LoaderRamContact(unit, thrust, from);
                game.TriggerFlameScoopBlast(unit.Center);
                WorkshopVfx.PlayEmpSeismicWave(unit.Center, 2.6f);
                DemoEffects.Impact(unit.Center, thrust, DemoGame.Yellow, 1.35f);
                game.LoaderKick(.68f);
            }
            game.RamYardProps(from, nose, thrust);
            if (game.RailPhase != FurnacePhase.Inactive)
                railStruck |= game.LoaderMeetsTrack(from, nose, !railStruck);
        }

        private void Drop()
        {
            Load.transform.position = Tip(rig.Root.forward);
            Load.SetForkControlled(false); Load = null; sight.ClearCargo();
        }

        private void Throw(Vector3 origin,Vector3 forward,float range)
        {
            var unit=Load;
            Load=null; queueRelease=gripArmed=false; sight.Launch();
            flight=new LoaderFlight(game,this,unit,origin,forward,range);
            Throws++; kick=1; grabDelay=.18f;
            game.Sound.Play("wheel_cast",.64f);
            DemoEffects.Muzzle(origin+Vector3.up*1.15f,forward,DemoGame.Yellow,.9f);
            game.LoaderKick(.54f);
        }

        // The test bay starts each round from its painted staging mark.
        internal void StagePracticeLoad(DemoEnemy unit, Vector3 position, Vector3 forward)
        {
            SuspendControls();
            velocity = Vector3.zero;
            sightDirection = forward;
            rig.Root.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
            game.Player.SetPositionAndRotation(position, rig.Root.rotation);
            Catch(unit);
        }

        internal void TickWorld(float dt)
        {
            if (flight != null && flight.Tick(dt)) flight=null;
            armorFeedback=Mathf.Max(0,armorFeedback-dt);
            grabDelay=Mathf.Max(0,grabDelay-dt); dashCooldown=Mathf.Max(0,dashCooldown-dt*game.OverclockCooldownScale);
            choiceDelay=Mathf.Max(0,choiceDelay-dt); resultHold=Mathf.Max(0,resultHold-dt);
            if (pressDie != null && pressAge < 1.01f)
            {
                const float contactTime = .13f;
                float previous = pressAge;
                pressAge = Mathf.Min(1.01f,pressAge+dt);
                float down = 1-Mathf.Pow(1-Mathf.Clamp01(pressAge/contactTime),2);
                float up = Mathf.SmoothStep(0,1,(pressAge-.29f)/.66f);
                pressDie.localPosition=Vector3.up*(2.32f-1.83f*down*(1-up));
                if (previous < contactTime && pressAge >= contactTime) PlayPressImpact();
            }
            if (!Mounted || game.RailPhase!=FurnacePhase.Inactive || game.YardBoss==null || game.YardBoss.Body.IsDead) return;
            nextSupply-=dt;
            if (nextSupply>0) return;
            int fodder=0;
            foreach(var unit in game.Enemies)
                if(unit!=null && !unit.Body.IsDead && !unit.ForkControlled && unit.Body.Role==EnemyRole.Chaser) fodder++;
            if (fodder>=2) { nextSupply=.45f; return; }
            nextSupply=3.2f;
            Vector3 flank=game.Player.position+game.Player.right*(++supplySide%2==0 ? 5.3f : -5.3f)+game.Player.forward*3;
            game.Spawn(EnemyRole.Chaser,game.FindFreePosition(flank,.65f));
        }

        internal void TrackCargo(Vector3 ground,float height) => sight.CargoShadow(ground,height);
        internal void BraceWedge() => kick = Mathf.Max(kick, .64f);

        internal void ScoreContact()
        {
            Contacts++;
            game.LoaderKick(.78f);
            game.PulseOverclockFromBowling();
        }
        internal void ScoreBank() { Rebounds++; }
        internal void ScoreBurst() { Bursts++; }
        internal void Crush()
        {
            Crushes++; pressAge=0;
            if (pressDie == null) PlayPressImpact();
            game.PowerBreakoutPress();
        }

        private void PlayPressImpact()
        {
            DemoEffects.PressStrike(PressPoint,2.6f,false);
            game.Sound.Play("crane_hit",.85f);
            game.LoaderKick(.82f);
        }

        internal void Landed(int directHits, bool crushed, int bankHits, int burstHits)
        {
            sight.ClearCargo();
            game.RecoveryShotSettled();
            game.YardOrder?.Landed(crushed);
            BestChain=Mathf.Max(BestChain,directHits);
            if (directHits == 0 && !crushed && burstHits == 0) return;
            PartEarned = true; choiceDelay=.55f; resultHold=2.2f;
            lastResult = crushed ? "压料命中" : bankHits > 0 ? "折返命中" : burstHits > 0 ? "爆震 ×" + burstHits :
                directHits > 1 ? "连撞 ×" + directHits : "命中";
            bool technicalHit = !game.Recovering && (bankHits > 0 || burstHits >= 2);
            if (crushed || directHits >= 2 || technicalHit)
            {
                if (dashCooldown > 0) game.Sound.Play("dispatch_latch", .60f);
                dashCooldown = 0;
                lastResult += "　冲撞就绪";
            }
        }

        internal bool OpenPartChoice()
        {
            if (!PartEarned || Attachment!=LoaderFit.Stock || choiceShown || choiceDelay>0 || Flying || Load!=null) return false;
            choiceShown=true; return true;
        }

        internal bool Fit(LoaderFit part)
        {
            if (!choiceShown || !PartEarned || Attachment!=LoaderFit.Stock) return false;
            Attachment = part;
            MachineModels.Install(part, rig.Carriage);
            return true;
        }

        internal void WriteHud(DemoHudState state,bool canBoard)
        {
            string fit = Attachment==LoaderFit.Rebound ? "反弹轴" : Attachment==LoaderFit.Burst ? "爆震销" : "标准货叉";
            state.DroveThisStage=WasDriven;
            state.LoaderTag=fit;
            state.LoaderThrows=Throws; state.LoaderChain=BestChain; state.LoaderCrushes=Crushes;
            if (!Mounted)
            {
                if (canBoard&&!game.SeatLocked)
                {
                    if (game.IsSalvagePrompt) state.Hint="按 {Salvage} 拆武器，按 {Interact} 上叉车。";
                    else { state.InteractKey="E"; state.InteractLabel="上叉车"; }
                }
                return;
            }
            state.LoaderDashReady=DashReady;
            state.ActiveModuleTint=Load!=null ? DemoGame.Yellow : DemoGame.Energy;
            bool blockedTarget = forkTarget != null && !CanLift(forkTarget);
            state.LoaderPromptAction = Load != null ? !queueRelease : !Flying && !blockedTarget && !gripArmed;
            state.AimHeld |= Load != null && !queueRelease;
            state.LoaderTool=queueRelease && Load!=null ? "转向甩出" : Load!=null ? (sight.AimingAtPress ? "松开压料" : sight.AimingAtBank ? "松开反弹" : "松开甩出") : Flying ? "甩投中" :
                blockedTarget ? (forkTarget.IsForklift ? "无法铲起" : "黄甲未破") :
                gripArmed ? "货叉已放低" : forkTarget!=null ? "可以铲起" : "按住铲起";
            bool bossActive=game.YardBoss!=null && !game.YardBoss.Body.IsDead;
            if (queueRelease && Load!=null) state.Hint="";
            else if (Load!=null && Throws==0) state.Hint="移鼠标选落点，松开左键。";
            else if (resultHold>0 && !game.Recovering && !game.TrialLiftReady) state.Hint=lastResult;
            else if (gripArmed && Load==null && !Flying && !lineUpScoop && scoopTime<=0 && forkTarget==null)
                state.Hint="保持按住，开近小机。";
            if(!game.SeatLocked){state.InteractKey="E"; state.InteractLabel="下车";}
            switch (game.RailPhase)
            {
                case FurnacePhase.Platform: state.Objective="下车后靠近轨车，按 {Interact} 发车"; break;
                case FurnacePhase.Junction: state.Objective="下车扳道岔  ·  左侧补给 / 右侧放电"; break;
                case FurnacePhase.Departing: state.Objective="对准轨车按 {Dash} 冲撞增压"; break;
                case FurnacePhase.Hauling: state.Objective="护送轨车，沿路可以把敌机甩进挡架"; break;
                case FurnacePhase.Blocked: state.Objective="冲撞挡架，或把敌机甩过去"; break;
                case FurnacePhase.Dock: state.Objective="下车后靠近卸货台，按 {Interact} 卸货"; break;
            }
            if (game.RailPhase==FurnacePhase.Inactive && !game.TrialLiftReady)
            {
                if (!bossActive) state.Objective=Attachment==LoaderFit.Rebound ? "借墙反弹，打第二排" :
                    Attachment==LoaderFit.Burst ? "瞄准敌群中间，让落点爆开" : "把小机甩进敌群或压料机";
                else if (game.YardBoss.ForkliftAction==ForkliftMove.Exposed)
                    state.Objective=game.YardBoss.CanDetach ? "飞轮外露  ·  下车后靠近按 {Salvage}" : "散热口已开  ·  从车尾进攻";
                else state.Objective=game.YardBoss.ForkliftCanParry ? "现在甩出！截停铁牛" : "铲起小机，等铁牛挂挡";
            }
        }
    }
}
