using System.Collections.Generic;
using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    internal enum BreakoutPhase { Latch, Press, Exit, Complete }
    internal enum RailCharge { Idle, Charging, Live, Isolated }

    internal sealed class BreakoutRun
    {
        internal static readonly Vector3 Entry = At(-8.1f, -5.5f);
        internal static readonly Vector3 Latch = At(-6.12f, -5.43f);
        internal static readonly Vector3 Loader = At(-2.48f, -5.43f);
        internal static readonly Vector3 Isolator = At(.23f, 5.27f);
        internal static readonly Vector3 Platform = At(8.94f, 3.81f);
        internal const float RailX = 2.96f;
        internal const float RailHalfWidth = 1.12f;
        private const float QuietTime = 1.66f;
        private const float WarnTime = .63f;
        private const float HotTime = 1.08f;
        private const float Cycle = QuietTime + WarnTime + HotTime;
        private readonly DemoGame game;
        private readonly BreakoutBay bay;
        private readonly HashSet<DemoEnemy> conductorsHit = new();
        private int latchStrength = 2;
        private float doorOpening, exitOpening, voltageTime, nextShock, nextSupply;
        private bool isolated;
        private bool alarmSent;

        internal BreakoutRun(DemoGame game)
        {
            this.game = game;
            bay = DemoVisualFactory.CreateBreakoutBay(game.RunWorld);
        }

        internal BreakoutPhase Phase { get; private set; }
        internal RailCharge Charge { get; private set; }
        internal float ChargeFraction { get; private set; }
        internal int LatchStrength => latchStrength;
        internal bool Cleared => Phase == BreakoutPhase.Complete;
        internal bool Isolated => isolated;
        internal float Seconds { get; private set; }
        internal float BestSeconds { get; private set; }
        internal bool NewBest { get; private set; }
        internal bool CanBoard => doorOpening >= .56f;
        internal Vector3 Waypoint => Phase == BreakoutPhase.Latch ? Latch + Vector3.up * .95f :
            Phase == BreakoutPhase.Press ? (game.DrivingLoader ? PlayerLoader.PressPoint : Loader) + Vector3.up * .6f :
            Platform + Vector3.up * .25f;

        internal void Begin()
        {
            Physics.SyncTransforms();
            Spawn(EnemyRole.Chaser, At(-9.45f, -.8f), 6, 1.55f);
            Spawn(EnemyRole.Chaser, At(-9.66f, -8.05f), 5, 1.42f)?.Interrupt(.60f);
        }

        private DemoEnemy Spawn(EnemyRole role, Vector3 point, float damage, float speed)
        {
            EnemyDefinition config = EnemyCatalog.Get(role);
            config.Damage = damage;
            config.Speed = speed;
            return game.Spawn(role, point, configuration: config);
        }

        internal bool StrikeLatch(Vector3 origin, Vector3 facing, float reach, float cosine, bool heavy)
        {
            Vector3 contact = Latch + Vector3.up * .74f;
            Vector3 offset = contact - origin;
            offset.y = 0;
            if (Phase != BreakoutPhase.Latch || offset.sqrMagnitude > reach * reach ||
                Vector3.Dot(facing, offset.normalized) < cosine ||
                Physics.Linecast(origin, contact, ~0, QueryTriggerInteraction.Ignore)) return false;
            latchStrength = Mathf.Max(0, latchStrength - (heavy ? 2 : 1));
            bool released = latchStrength == 0;
            DemoEffects.MetalContact(contact, offset.normalized, released);
            game.Sound.PlayContact(released ? "breakout_latch" : "yard_hit", contact, 1f);
            game.BreakoutBeat(contact, released, released ? 1.18f : .58f);
            bay.ShowLatch(latchStrength);
            if (!released) return true;

            Phase = BreakoutPhase.Press;
            DemoEffects.Unlatch(contact, origin);
            game.ShowHint("靠近叉车，按 {Interact} 上车。", 3.1f);
            Spawn(EnemyRole.Chaser, At(-2.6f, -1.82f), 7, 1.85f);
            return true;
        }

        internal void PowerPress()
        {
            if (Phase != BreakoutPhase.Press) return;
            Phase = BreakoutPhase.Exit;
            voltageTime = QuietTime;
            Charge = RailCharge.Charging;
            bay.SwitchCharge(Charge);
            game.BreakoutBeat(PlayerLoader.PressPoint + Vector3.up * .81f, true, 1.42f);
            game.Sound.PlayContact("breakout_power", PlayerLoader.PressPoint, 1f);
            game.ShowHint("等轨道放电结束，或下车拉闸。", 3.2f);
            Spawn(EnemyRole.Dasher, At(-.6f, 6.5f), 8, 3.05f)?.Interrupt(.8f);
            Spawn(EnemyRole.Gunner, At(7.5f, 5.6f), 8, 1.1f)?.Interrupt(1.2f);
        }

        internal bool CanIsolate(Vector3 position) =>
            Phase == BreakoutPhase.Exit && !isolated && (position - Isolator).sqrMagnitude < 1.95f * 1.95f &&
            game.ClearCabDoor(Isolator, position);

        internal bool NearIsolator => Phase == BreakoutPhase.Exit && !isolated &&
            game.Player.position.x < RailX - RailHalfWidth &&
            (game.Player.position - Isolator).sqrMagnitude < 6f * 6f;

        internal bool OnGrate(Vector3 point) =>
            Mathf.Abs(point.x - RailX) < 1.37f ||
            point.x > -4.52f && point.x < -.82f && Mathf.Abs(point.z + 5.43f) < 1.29f;

        internal void Tick(float dt, bool use, Vector3 from)
        {
            Seconds += Time.unscaledDeltaTime;
            if (Phase >= BreakoutPhase.Press && doorOpening < 1f)
            {
                doorOpening = Mathf.MoveTowards(doorOpening, 1f, dt * 2.4f);
                bay.OpenCab(doorOpening);
            }
            if (Phase == BreakoutPhase.Press)
            {
                nextSupply -= dt;
                if (nextSupply <= 0f)
                {
                    nextSupply = 2.8f;
                    bool hasCargo = false;
                    foreach (DemoEnemy enemy in game.Enemies)
                        if (enemy != null && !enemy.Body.IsDead && PlayerLoader.CanLift(enemy)) { hasCargo = true; break; }
                    if (!hasCargo) Spawn(EnemyRole.Chaser, At(-2.2f, -1.4f), 7, 2.1f);
                }
            }
            if (Phase != BreakoutPhase.Exit) return;

            if (!alarmSent)
            {
                game.Sound.Play("breakout_alarm", .52f);
                alarmSent = true;
            }
            Vector3 position = game.Player.position;
            if (use && !game.DrivingLoader && CanIsolate(position))
            {
                isolated = true;
                game.Sound.PlayContact("dispatch_latch", Isolator, .98f);
                bay.DropIsolator();
                DemoEffects.MetalContact(Isolator + Vector3.up, Vector3.up, false);
            }
            exitOpening = Mathf.MoveTowards(exitOpening, 1f, dt * 1.6f);
            bay.OpenPlatform(exitOpening);
            voltageTime += dt;
            float phase = voltageTime % Cycle;
            RailCharge charge = isolated ? RailCharge.Isolated : phase < QuietTime ? RailCharge.Idle :
                phase < QuietTime + WarnTime ? RailCharge.Charging : RailCharge.Live;
            if (Charge != charge)
            {
                Charge = charge;
                bay.SwitchCharge(charge);
                if (charge == RailCharge.Live)
                {
                    conductorsHit.Clear();
                    game.Sound.PlayContact("breakout_arc", At(RailX, position.z), .60f);
                }
            }
            bay.PulseRail(charge, voltageTime);
            ChargeFraction = charge == RailCharge.Idle ? phase / QuietTime : charge == RailCharge.Charging ?
                (phase - QuietTime) / WarnTime : charge == RailCharge.Live ? 1f - (phase - QuietTime - WarnTime) / HotTime : 0f;

            nextShock = Mathf.Max(0, nextShock - dt);
            if (charge == RailCharge.Live && nextShock <= 0f &&
                Mathf.Min(from.x, position.x) <= RailX + RailHalfWidth &&
                Mathf.Max(from.x, position.x) >= RailX - RailHalfWidth)
            {
                nextShock = .65f;
                Vector3 contact = At(RailX, position.z) + Vector3.up * .28f;
                DemoEffects.MetalContact(contact, Vector3.up, false);
                game.Sound.PlayContact("breakout_arc", contact, .89f);
                game.DamagePlayer(game.DrivingLoader ? 13f : 24f, contact, "带电轨");
                if (!game.Playing) return;
            }
            if (charge == RailCharge.Live) ShockCrossingMachines();

            if (exitOpening >= .71f && (Platform - position).sqrMagnitude <= 1.96f * 1.96f)
            {
                Phase = BreakoutPhase.Complete;
                game.FinishBreakout();
            }
        }

        internal void Record(float previous)
        {
            NewBest = previous <= 0f || Seconds < previous;
            BestSeconds = NewBest ? Seconds : previous;
        }

        private void ShockCrossingMachines()
        {
            foreach (DemoEnemy unit in game.Enemies)
            {
                if (unit == null || unit.Body.IsDead || unit.ForkControlled ||
                    Mathf.Abs(unit.transform.position.x - RailX) > RailHalfWidth || !conductorsHit.Add(unit))
                    continue;
                Vector3 contact = unit.transform.position + Vector3.up * .28f;
                DemoEffects.MetalContact(contact, Vector3.up, false);
                game.Sound.PlayContact("breakout_arc", contact, .39f);
                game.RailDamage(unit, 15f, contact);
            }
        }
    }
}
