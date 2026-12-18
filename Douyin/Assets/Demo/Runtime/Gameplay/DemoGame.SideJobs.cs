using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // These jobs don't register enemies, own wave flags or modify the save ticket.
        internal enum SideMode { Relay, Hold, Lure, Hunt }
        internal SideJob ActiveSideJob { get; private set; }

        private void StartSideJob()
        {
            EndSideJob();
            var job = new SideJob(this);
            if (job.Begin()) ActiveSideJob = job;
        }

        private void EndSideJob()
        {
            ActiveSideJob?.Release();
            ActiveSideJob = null;
        }

        internal sealed class SideJob
        {
            private readonly DemoGame game;
            private readonly System.Random random;
            private readonly Vector3[] route = new Vector3[4];
            private readonly float seconds;
            private readonly float radius;
            private readonly string prize;
            private SideBeacon beacon;
            private float held;
            private bool primed;
            private EnemyArmor markedBody;
            private int lastClock = -1, lastCount = -1;
            private bool lastArmed;

            internal SideMode Mode { get; }
            internal Vector3 Target { get; private set; }
            internal int Goal { get; }
            internal int Done { get; private set; }
            internal RunModId Bonus { get; }
            internal DemoEnemy Marked { get; private set; }
            internal float Remaining { get; private set; }
            internal float TimeFraction => Remaining / seconds;
            internal string Caption { get; private set; }
            private Vector3 Carrier => game.DrivingLoader ? game.loader.Position : game.Player.position;

            internal SideJob(DemoGame owner)
            {
                game = owner;
                int stage = owner.roguelikeStageNumber;
                random = new System.Random(unchecked(owner.shiftSeed * 11239 ^ stage * 6871));
                Mode = Deal(owner.shiftSeed, stage);
                Goal = (Mode == SideMode.Hunt || Mode == SideMode.Lure ? 2 : 3) + (game.floorDanger ? 1 : 0);
                radius = Mode switch
                {
                    SideMode.Relay => 1.72f, SideMode.Hold => 2.75f, SideMode.Lure => 3.85f, _ => 1.54f
                };
                seconds = Remaining = (stage < 6 ? 16 : stage < 16 ? 14 : 12) + (game.floorDanger ? 1 : 0);
                // Use active modules only. The first installed slot breaks ties; reserve gear never steals a reward.
                int best = 0;
                var family = IndustrialSynergy.Arc;
                for (int i = 0; i < ActiveSlots; ++i)
                {
                    int id = game.modSlots[i];
                    if (id < 0) continue;
                    int count = game.SynergyCount(modFamily[id]);
                    if (count <= best) continue;
                    best = count;
                    family = modFamily[id];
                }
                (Bonus, prize) = family switch
                {
                    IndustrialSynergy.Furnace => (RunModId.OverloadFuel, "叉车续航 +4秒"),
                    IndustrialSynergy.Heavy => (RunModId.TwinHammer, "技能恢复 +20%"),
                    IndustrialSynergy.Missile => (RunModId.ColdForge, "射击间隔 -12%"),
                    _ => (RunModId.ChainArc, "伤害 +15%")
                };
            }

            // Deal every contract once per four floors, avoiding repeats across block boundaries.
            // Replay from a checkpoint regenerates the same schedule without consuming combat RNG.
            internal static SideMode Deal(int seed, int stage)
            {
                var rng = new System.Random(unchecked(seed * 7757 ^ 0x719cdd));
                int previous = -1;
                int[] bag = { 0, 1, 2, 3 };
                for (int first = 1; ; first += 4)
                {
                    for (int i = 3; i > 0; --i)
                    {
                        int j = rng.Next(i + 1);
                        (bag[i], bag[j]) = (bag[j], bag[i]);
                    }
                    if (previous == bag[0])
                    {
                        int j = rng.Next(1, 4);
                        (bag[0], bag[j]) = (bag[j], bag[0]);
                    }
                    if (stage < first + 4) return (SideMode)bag[stage-first];
                    previous = bag[3];
                }
            }

            internal bool Begin()
            {
                if (Mode == SideMode.Hunt)
                {
                    if (!ChooseTarget()) return false;
                }
                else
                {
                    var origin = Carrier;
                    origin.y = 0;
                    int count = Mode == SideMode.Relay ? Goal : 1;
                    for (int i = 0; i < count; ++i)
                    {
                        if (!FindPoint(origin, i, out route[i])) return false;
                        origin = route[i];
                    }
                    Target = route[0];
                }
                beacon = new SideBeacon(game.RunWorld, Mode, radius);
                Refresh();
                game.Sound?.Play("dispatch_switch", .56f);
                return true;
            }

            private bool FindPoint(Vector3 origin, int step, out Vector3 point)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                for (int i = 0; i < 44; ++i)
                {
                    float heading = angle + i * 2.399963f;
                    float distance = (step == 0 ? 7.8f : 9.35f) + i % 5 - 2;
                    point = origin + At(Mathf.Sin(heading), Mathf.Cos(heading)) * distance;
                    if (Mathf.Abs(point.x) > MegaHalfX - radius || Mathf.Abs(point.z) > MegaHalfZ - radius ||
                        game.works?.Reserved(point) == true) continue;
                    bool clear = true;
                    for (int prior = 0; prior < step; ++prior)
                        if ((route[prior] - point).sqrMagnitude < 5.5f * 5.5f) clear = false;
                    if (!clear) continue;
                    // Keep the equipment and its usable interior off props. Test a straight walking lane.
                    float size = Mathf.Min(radius, 2.6f);
                    if (Physics.CheckBox(point + Vector3.up * .86f, new Vector3(size, .66f, size),
                        Quaternion.identity, -1, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.SphereCast(origin + Vector3.up * .82f, .48f, (point - origin).normalized,
                        out _, distance, -1, QueryTriggerInteraction.Ignore)) continue;
                    return true;
                }
                point = default;
                return false;
            }

            private bool ChooseTarget()
            {
                // Prefer a nearby heavy unit, but never require a specific enemy composition.
                Marked = null;
                float best = float.NegativeInfinity;
                foreach (var enemy in game.Enemies)
                {
                    if (!Eligible(enemy)) continue;
                    Vector3 d = enemy.transform.position - Carrier;
                    float score = Threat(enemy) * 3f - d.magnitude + (float)random.NextDouble()*5;
                    if (score <= best) continue;
                    best = score;
                    Marked = enemy;
                }
                if (Marked == null) return false;
                markedBody = Marked.Body;
                Target = Marked.transform.position;
                return true;
            }

            private static bool Eligible(DemoEnemy enemy) =>
                enemy != null && !enemy.Body.IsDead && !enemy.ForkControlled && enemy.Body.Role != EnemyRole.Boss;

            // True means the director can remove this job. Failure never delays the next wave.
            internal bool Step(float dt)
            {
                Remaining -= dt;
                if (Remaining <= 0) return true;
                Vector3 offset = Carrier - Target;
                offset.y = 0;
                bool inside = offset.sqrMagnitude <= radius * radius;
                switch (Mode)
                {
                    case SideMode.Hold:
                        held = Mathf.Clamp(held + dt * (inside ? 1f : -.68f), 0, Goal);
                        Done = Mathf.FloorToInt(held);
                        break;
                    case SideMode.Lure:
                        int live = 0;
                        Done = 0;
                        foreach (var enemy in game.Enemies)
                        {
                            if (enemy == null || enemy.Body.IsDead || enemy.Body.Role == EnemyRole.Boss) continue;
                            ++live;
                            if ((primed || inside) && !enemy.ForkControlled &&
                                (enemy.transform.position - Target).sqrMagnitude <= radius * radius) Done++;
                        }
                        // A player who clears the pack instead has already waived the bonus.
                        if (live < Goal) return true;
                        if (!primed && inside)
                        {
                            game.Sound?.Play("crane_lock", .62f);
                            primed = true;
                        }
                        break;
                    case SideMode.Relay:
                        if (!inside) break;
                        ++Done;
                        DemoEffects.CoolingDischarge(Target + Vector3.up * .65f, Vector3.right);
                        if (Done < Goal)
                        {
                            game.Sound?.Play("install_rivet", .62f);
                            Target = route[Done];
                        }
                        break;
                    case SideMode.Hunt:
                        if (markedBody.IsDead)
                        {
                            ++Done;
                            if (Done < Goal && !ChooseTarget()) return true;
                        }
                        else if (Marked == null) return true;
                        else Target = Marked.transform.position;
                        break;
                }
                if (Done >= Goal)
                {
                    if (Mode == SideMode.Lure)
                    {
                        WorkshopVfx.PlayEmpSeismicWave(Target, radius);
                        foreach (var enemy in game.Enemies)
                            if (Eligible(enemy) && (enemy.transform.position - Target).sqrMagnitude <= radius * radius)
                                enemy.Interrupt(1.65f);
                    }
                    game.CutFlank();
                    game.stageBoosts[(int)Bonus]++;
                    if (Bonus == RunModId.OverloadFuel && game.ForkliftUltActive)
                        game.forkliftTime = Mathf.Min(game.ForkliftMaxDuration, game.forkliftTime + 4);
                    game.Sound?.Play("install_rivet", .9f);
                    game.BattleNote("本关  ·  " + prize, 2.2f);
                    DemoEffects.CoolingDischarge(game.PlayerCenter, game.Player.right);
                    return true;
                }
                Refresh();
                return false;
            }

            private void Refresh()
            {
                beacon.Draw(Target, seconds - Remaining, Mode == SideMode.Hold ? held / Goal :
                    Mode == SideMode.Lure && primed ? .15f + .85f * Done / Goal : (float)Done / Goal);
                int clock = Mathf.CeilToInt(Remaining);
                if (clock == lastClock && lastCount == Done && lastArmed == primed) return;
                lastClock = clock;
                lastCount = Done;
                lastArmed = primed;
                string action = Mode switch
                {
                    SideMode.Relay => $"收集电池 {Done}/{Goal}",
                    SideMode.Hold => $"守住蓝圈 {Done}/{Goal}秒",
                    SideMode.Lure => primed ? $"引敌入圈 {Done}/{Goal}" : "踩亮陷阱",
                    _ => $"击破蓝标机 {Done}/{Goal}"
                };
                Caption = $"额外  {action}   ·   {prize}   {clock}秒";
            }

            internal void Release() => beacon?.Release();
        }
    }
}

