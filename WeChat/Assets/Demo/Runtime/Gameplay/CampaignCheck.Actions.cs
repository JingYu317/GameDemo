#if NIGHTSHIFT_CAMPAIGN_CHECK
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed partial class CampaignCheck
        {
            private bool Negative => FromEnv("NIGHTSHIFT_QA_MISSES", 0) == 1;
            private IEnumerable<DemoEnemy> Crew => game.Enemies.Where(enemy => enemy != Read<DemoEnemy>(Run, "fixture"));
            private static bool Alive(DemoEnemy unit) => unit != null && !unit.Body.IsDead;

            private Vector3 AvoidIncomingGrenade(Vector3 intended)
            {
                if (level != 17) return intended;
                foreach (Transform mark in game.RunWorld)
                {
                    if (mark.name != "IncomingGrenade" || !mark.gameObject.activeSelf) continue;
                    Vector3 impact = mark.position;
                    impact.y = 0f;
                    const float breathingRoom = 2.75f;
                    Vector3 intendedEnd = game.MoveBody(Where, intended * .75f, Radius);
                    if ((intendedEnd - impact).sqrMagnitude > breathingRoom * breathingRoom || !Line(impact, intendedEnd))
                        continue;
                    Vector3 best = intended;
                    float bestDistance = (intendedEnd - impact).sqrMagnitude;
                    for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                    {
                        if (x == 0 && z == 0) continue;
                        Vector3 direction = game.CameraMovement(Vector2.ClampMagnitude(new Vector2(x, z), 1f));
                        Vector3 end = game.MoveBody(Where, direction * .75f, Radius);
                        float distance = (end - impact).sqrMagnitude;
                        if (distance <= bestDistance) continue;
                        best = direction;
                        bestDistance = distance;
                    }
                    return best;
                }
                return intended;
            }

            private IEnumerator Fight(Func<bool> finished, float limit = 65f, Vector3? keepNear = null)
            {
                Vector3 next = Where;
                int closeFrames = 0;
                bool bossSecondPhase = false;
                bool containsChief = phase == FactoryJob.Fight.ToString() &&
                    Run.Plan.Steps[initialStep].Crew.Roles.Any(EnemyCatalog.IsStationChief);
                for (int frame = 0; frame < limit * Hz && !finished() && game.Playing; frame++)
                {
                    DemoEnemy target = Crew.Where(Alive).OrderBy(unit =>
                        (unit.transform.position - Where).sqrMagnitude *
                        (unit.Body.Role == EnemyRole.Repair ? .29f : unit.Body.Health < 30f ? .65f : 1f) *
                        (Line(Where, unit.transform.position) ? 1 : 3)).FirstOrDefault();
                    if (target == null) { Input(Vector3.zero); yield return null; continue; }
                    Vector3 at = target.transform.position;
                    Vector3 offset = at - Where;
                    float range = offset.magnitude;
                    Vector3 toward = offset.normalized;
                    bool sight = Line(Where, at);
                    if (EnemyCatalog.IsStationChief(target.Body.Role) && target.BossPhase == 2 && !bossSecondPhase)
                    {
                        bossSecondPhase = true;
                        Report($"PHASE L{level:D2} {target.MachineName} entered its second phase");
                    }
                    Vector3 move;
                    if (!sight)
                    {
                        if (frame % 11 == 0 || (next - Where).sqrMagnitude < .09f) next = Route(at, 1.9f);
                        move = Steer(next);
                    }
                    else
                    {
                        Vector3 tangent = Vector3.Cross(Vector3.up, toward);
                        if (!Clear(Where, Where + tangent * 1.2f)) tangent = -tangent;
                        float depth = Mathf.Clamp((range - 4.5f) * .72f, -1.4f, 1.6f);
                        move = (tangent * .67f + toward * depth).normalized;
                        if (!Clear(Where, Where + move * .85f)) move = tangent;
                        if (keepNear.HasValue && (Where - keepNear.Value).sqrMagnitude > 4.4f * 4.4f && range < 6.5f)
                            move = (Route(keepNear.Value, 3.6f) - Where).normalized;
                    }
                    bool pulse = closeFrames == 0 && sight && range < 4.1f && game.PulseCooldown <= 0f;
                    bool melee = closeFrames == 0 && sight && range < 2.15f;
                    bool crane = closeFrames == 0 && sight && range < 9f && game.CraneCooldown <= 0f;
                    bool dodge = closeFrames == 0 && sight && range < 3.0f && game.dashCooldown <= 0f;
                    if (dodge) move = Clear(Where, Where - toward * 1.8f) ? -toward : move;
                    ShiftControl? action = pulse ? ShiftControl.Pulse : dodge ? ShiftControl.Dash : crane ? ShiftControl.Crane :
                        melee ? ShiftControl.Melee : game.Heat.Overheated ? ShiftControl.Vent : null;
                    closeFrames = pulse || crane || melee || dodge ? 7 : Mathf.Max(0, closeFrames - 1);
                    Aim(at, sight && range < 11f && !game.Heat.Overheated && !crane);
                    Input(AvoidIncomingGrenade(move), action);
                    yield return null;
                }
                Input(Vector3.zero);
                Aim(Where);
                Need(finished(), "combat and movement completed the objective");
                if (containsChief) Need(bossSecondPhase, "boss finished a real phase transition during combat");
                yield return Wait(3);
            }

            private IEnumerator Sync(FactoryStep step)
            {
                yield return Interact(Run.Plan.At(step.Sites[0]));
                Need(Read<int>(Run, "relay") == 1, "first relay started the window");
                if (Negative && level == 15)
                {
                    yield return Until(() => Read<int>(Run, "relay") == 0, "expired relay resets", step.Seconds + 1f);
                    Need(Run.Step == initialStep, "an expired relay did not open the way");
                    Report("RETRY L15 expired relay returned to first switch");
                    yield return Fight(() => Crew.All(unit => !Alive(unit)));
                    yield return Interact(Run.Plan.At(step.Sites[0]));
                }
                if (level == 15)
                {
                    yield return Walk(FactoryPlan.Tile(6, 4), .6f, waitForGrates: true);
                }
                for (int i = 1; i < step.Sites.Length; i++)
                {
                    Vector3 goal = Run.Plan.At(step.Sites[i]);
                    yield return Walk(goal, 1.47f);
                    Need(Read<int>(Run, "relay") == i && Run.Prompt() != null, "reached the next relay before power drops");
                    yield return KeyInput(ShiftControl.Interact);
                }
            }

            private IEnumerator Carry(FactoryStep step)
            {
                Vector3 source = Run.Plan.At(step.Sites[0]), destination = Run.Plan.At(step.Sites[1]);
                yield return Walk(source, 1.46f, true);
                yield return Until(() => Read<bool>(Run, "engaged"), "carrying route spawns its threats");
                yield return Fight(() => Crew.All(unit => !Alive(unit)));
                if (Negative && level == 16)
                {
                    yield return Interact(source);
                    Need(Read<bool>(Run, "carrying"), "picked up the actual cold box");
                    yield return Until(() => !Read<bool>(Run, "carrying"), "cold box spoils sitting still", step.Seconds + .5f);
                    Need(Run.Step == initialStep && Run.Guidance == source, "cold box returned to its station");
                    Report("RETRY L16 cold box expired and restocked");
                }
                for (int attempt = 0; attempt < 4 && Run.Step == initialStep; attempt++)
                {
                    yield return Interact(Run.Guidance);
                    Need(Read<bool>(Run, "carrying"), "picked cargo up through input");
                    yield return Walk(destination, 1.47f, waitForGrates: true, stop: () => !Read<bool>(Run, "carrying"));
                    if (!Read<bool>(Run, "carrying"))
                    {
                        Report($"RETRY L{level:D2} cargo dropped or expired at {Run.Guidance:F2}");
                        continue;
                    }
                    Need(Run.Prompt() != null, "destination accepts the cargo");
                    yield return KeyInput(ShiftControl.Interact);
                }
            }

            private IEnumerator Hold(Vector3 pad, FactoryStep step)
            {
                if (Negative && level == 18)
                {
                    yield return Walk(pad, .4f);
                    yield return Wait(140);
                    Need(Read<bool>(Run, "chargeBlocked") || Read<float>(Run, "hold") < 1f,
                        "waiting in the circle while contested cannot fill it");
                    Need(Run.Step == initialStep, "idling while contested cannot progress");
                    Report("BLOCK L18 idle charging interrupted by live attackers");
                }
                yield return Walk(pad, 2.7f, true);
                yield return Until(() => Read<bool>(Run, "engaged"), "hold encounter spawns at the station");
                for (int wave = 0; wave < 2 && Run.Step == initialStep; wave++)
                {
                    yield return Fight(() => Run.Step != initialStep || Crew.All(unit => !Alive(unit)), keepNear: pad);
                    if (Run.Step != initialStep) break;
                    yield return Walk(pad, .56f, true);
                    yield return Until(() => Run.Step != initialStep || Crew.Any(Alive), "charged pad or started the second wave", step.Seconds + 3f);
                }
            }

            private IEnumerator Press(Vector3 panel, Vector3 bed, Vector3 spawn)
            {
                if (Negative && level == 14 && initialStep == 0)
                {
                    yield return Walk(panel + Vector3.right * .62f, .41f);
                    yield return Until(() => Read<float>(Run, "clampTime") == 0f, "empty strike tried outside the capture window", 4f);
                    Need(Run.Prompt() != null, "empty press switch is reachable");
                    yield return KeyInput(ShiftControl.Interact);
                    yield return Until(() => Read<float>(Run, "pressAge") == 0f, "empty press rearmed", 7f);
                    Need(Run.Step == initialStep && Read<int>(Run, "slips") > 0, "empty strike did not open gate");
                    Report("RETRY L14 empty strike left gate closed");
                }
                Vector3 lane = (bed - spawn).normalized;
                for (int attempt = 0; attempt < 3 && Read<float>(Run, "clampTime") <= .78f; attempt++)
                {
                    var unit = Read<DemoEnemy>(Run, "fixture");
                    float side = Vector3.Dot(unit.transform.position - bed, lane) > 0 ? -1f : 1f;
                    yield return Walk(bed + lane * (side * 2.3f), .55f, stop: () => Read<float>(Run, "clampTime") > .78f);
                    for (int frame = 0; frame < Hz * 3 && Read<float>(Run, "clampTime") <= .78f; frame++)
                        yield return null;
                }
                Need(Read<float>(Run, "clampTime") > .78f, "live enemy walked onto the press");
                yield return Interact(panel);
                yield return Until(() => Run.Step != initialStep, "press contact struck the actual enemy");
            }

            private IEnumerator Escort()
            {
                var cart = Read<Transform>(Run, "cart");
                yield return Walk(cart.position, 2.45f, true);
                yield return Until(() => Read<bool>(Run, "engaged"), "cart ambush triggered");
                // On the bypass, fight from the north lane instead of orbiting through the near-route grates.
                bool bypass = level == 24 && !Read<bool>(Run, "express");
                if (bypass) yield return Walk(Run.Plan.At('D'), 2.1f, true);
                if (Negative && level == 19)
                {
                    yield return Until(() => Read<float>(Run, "cartIntegrity") < 95f, "nearby enemies damage the cart", 10f);
                    Need(Run.Step == initialStep, "unattended cargo is still blocked");
                    Report("BLOCK L19 nearby enemies damaged the cart and interrupted transport");
                }
                for (int segment = 0; segment < 7 && Run.Step == initialStep; segment++)
                {
                    yield return Fight(() => Run.Step != initialStep || Crew.All(unit => !Alive(unit)), keepNear: cart.position);
                    for (int frame = 0; frame < Hz * 26 && Run.Step == initialStep && Crew.All(unit => !Alive(unit)); frame++)
                    {
                        var hazard = Read<FactoryHazards>(Run, "hazards");
                        Vector3 lateral = cart.right * 1.57f;
                        Vector3 first = cart.position + lateral, second = cart.position - lateral;
                        bool safe(Vector3 point) => !hazard.OnGrate(point) && Line(point, cart.position) &&
                            !Physics.CheckSphere(point + Vector3.up * .72f, Mathf.Max(.48f, Radius + .04f), ~0, QueryTriggerInteraction.Ignore);
                        bool leftClear = safe(first), rightClear = safe(second);
                        Vector3 beside = leftClear && (!rightClear || (Where - first).sqrMagnitude < (Where - second).sqrMagnitude)
                            ? first : rightClear ? second : cart.position;
                        if (bypass) beside = cart.position;
                        bool close = (Where - beside).sqrMagnitude < .74f * .74f && Line(Where, cart.position);
                        Vector3 direction = close ? Vector3.zero : Steer(Route(beside, 1.1f));
                        bool wait = !hazard.LiveAt(Where) && hazard.LiveAt(Where + direction * .62f);
                        Input(wait ? Vector3.zero : direction);
                        yield return null;
                    }
                    Input(Vector3.zero);
                }
                Need(Run.Step != initialStep, $"escorted along {Read<string>(Run, "track")} through stop {Read<int>(Run, "waypoint")} at {cart.position:F2}");
            }

            private IEnumerator Ram()
            {
                var units = Read<List<DemoEnemy>>(Run, "targets");
                var hits = Read<HashSet<DemoEnemy>>(Run, "hits");
                for (int attempt = 0; attempt < 6 && Run.Step == initialStep; attempt++)
                {
                    yield return Until(() => Run.Step != initialStep || game.loader.DashReady >= .9999f,
                        "ram recharge", 6.5f);
                    if (Run.Step != initialStep) yield break;
                    for (int frame = 0; frame < Hz * 10 && game.Playing; frame++)
                    {
                        DemoEnemy target = units.FirstOrDefault(unit => Alive(unit) && !hits.Contains(unit));
                        if (target == null) { yield return null; continue; }
                        Vector3 at = target.transform.position;
                        Aim(at);
                        if ((Where - at).sqrMagnitude < 4.4f * 4.4f && Line(Where, at)) break;
                        Input(Steer(Route(at, 2.6f)));
                        yield return null;
                    }
                    Input(Vector3.zero);
                    int hitCount = hits.Count;
                    yield return KeyInput(ShiftControl.Dash);
                    yield return Until(() => Run.Step != initialStep || hits.Count > hitCount, "actual moving target hit by ram", 2.6f);
                    if (Negative && level == 21 && attempt == 0 && Read<int>(Run, "slips") == 0)
                    {
                        yield return Until(() => hits.Count == 0, "letting the combo expire reset the targets", 13f);
                        Need(Run.Step == initialStep, "one ram cannot clear the stage");
                        Report("RETRY L21 single ram expired; moving targets reset");
                    }
                }
            }

            private IEnumerator Throw(FactoryContact contact)
            {
                if (game.ForkLoad == null)
                {
                    yield return Interact(Run.LaunchPoint);
                    Need(game.ForkLoad != null, "staging supplies another load");
                }
                DemoEnemy[] targets = Read<List<DemoEnemy>>(Run, "targets").ToArray();
                var behindWall = Read<DemoEnemy>(Run, "covered");
                var screenedBody = behindWall == null ? null : behindWall.Body;
                Vector3 point = Run.TestAim;
                yield return Until(() => game.CanReadInput && !game.requireFireRelease, "fork is ready to arm a throw");
                var expected = contact == FactoryContact.Bank ? RecoveryHit.Rebound : RecoveryHit.Burst;
                if (Negative && level == 22 && initialStep == 0)
                {
                    Vector3 miss = Run.LaunchPoint - Run.LaunchDirection * 6f;
                    for (int n = 0; n < 15; n++) { Aim(miss, true, .2f); yield return null; }
                    Aim(miss, false, .2f);
                    yield return Until(() => Read<bool>(Run, "shotMissed"), "wrong angle settled without advancing");
                    Report("RETRY L22 a throw away from the wall failed; restocked normally");
                    yield return Interact(Run.LaunchPoint);
                    targets = Read<List<DemoEnemy>>(Run, "targets").ToArray();
                }
                bool ReadyToThrow()
                {
                    var path = game.loader.AimPath;
                    return path.HasValue && targets.All(unit => Alive(unit) && path.Value.Predict(unit) == expected) &&
                        (behindWall == null || !path.Value.Predict(behindWall).HasValue);
                }
                int confirmedFrames = 0;
                for (int n = 0; n < Hz * 8; n++)
                {
                    Aim(point, true, .2f);
                    yield return null;
                    confirmedFrames = n > 6 && ReadyToThrow() ? confirmedFrames + 1 : 0;
                    if (confirmedFrames >= 3) break;
                }
                Need(confirmedFrames >= 3, $"stable aim predicts the required hits ({game.loader.AimPath?.Start} to {game.loader.AimPath?.End})");
                Aim(point, false, .2f);
                yield return Until(() => Run.Step != initialStep, "actual flight agrees with preview", 3.5f);
                if (screenedBody != null) Need(screenedBody.Health == 230f, "screened target retains all health");
            }

            private IEnumerator Tow(FactoryStep step)
            {
                var unit = Read<DemoEnemy>(Run, "fixture");
                Vector3 firstPad = Run.Plan.At(step.Sites[1]);
                yield return Walk(firstPad, .7f, true);
                yield return Until(() => Read<bool>(Run, "engaged"), "defenders spawned");
                yield return Fight(() => Crew.All(enemy => !Alive(enemy)), keepNear: firstPad);
                yield return Walk(unit.transform.position, 2.05f, true);
                Aim(unit.transform.position);
                yield return Until(() => game.PulseCooldown <= 0f, "pulse is recharged for the draw", 10f);
                yield return KeyInput(ShiftControl.Pulse);
                yield return Until(() => unit.CanBeTowed, "pulse broke the fixture armor");
                for (int n = 1; n < step.Sites.Length; n++)
                {
                    Vector3 pad = Run.Plan.At(step.Sites[n]);
                    yield return Walk(pad, .85f, true);
                    yield return Until(() => game.ReelCooldown <= 0f, "winch recharged", 12f);
                    Aim(unit.transform.position);
                    yield return KeyInput(ShiftControl.Reel);
                    Need(game.AnchorSeconds > 0, "G planted an anchor in the receiving pad");
                    yield return Walk(unit.transform.position, 2.1f);
                    yield return KeyInput(ShiftControl.Reel);
                    int next = n + 1;
                    yield return Until(() => Run.Ready || Read<int>(Run, "lastCheckpoint") >= next,
                        $"winch dragged the same unit to pad {n} at {unit.transform.position:F2}");
                }
            }
        }
    }
}
#endif
