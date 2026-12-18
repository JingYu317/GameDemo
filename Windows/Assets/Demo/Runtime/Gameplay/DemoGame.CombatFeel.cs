using UnityEngine;
using UnityEngine.InputSystem;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private const float MeleeReach = 2.35f;
        private const float MeleeHalfAngle = 54f;
        private const float MeleeWindup = .060f;
        private CombatCamera combatCamera;
        private YardProps yardProps;
        private float strikeAt = -1f;
        private float nextMelee;
        private float meleeQueuedUntil;
        private float followupUntil;
        private bool heavySwing;
        private Vector3 strikeBearing;
        private float dodgeQueuedUntil;
        private Vector3 dodgeBearing;
        private float freezeUntil;
        private float slowUntil;
        private float nextBeat;
        private float nextCinematic;
        private float stepDistance;
        private int footfall;
        private const float DodgeSeconds = .18f;
        private const float SkillBuffer = .10f;
        private float queuedPulse, queuedCable, queuedCrane;
        private bool cableReturn;
        private Vector3 dropMove;
        private float dropMoveExpiry;
        private DemoEnemy assistedTarget;
        private float assistUntil;
        private int lastMusicWave;

        private void ForgetCommands()
        {
            queuedPulse = queuedCable = queuedCrane = 0f;
            dodgeQueuedUntil = meleeQueuedUntil = dropMoveExpiry = 0f;
            assistedTarget = null;
        }

        private bool WantsPause => Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonEast.wasPressedThisFrame == true ||
            (TouchControls.Active ? touch.MenuPointer.Valid : hud.PointerBlocksPlay && CombatPointer.Pressed);

        // One intent per command on the combat clock. Hit stop does not consume a window.
        private void QueueSkills(bool controls)
        {
            if (!controls || Reeling)
            {
                queuedPulse = queuedCable = queuedCrane = 0f;
                return;
            }
            float window = SkillBuffer * OverclockCooldownScale;
            if (!CraneAiming && CommandPressed(ShiftControl.Pulse) && PulseCooldown <= window)
                queuedPulse = elapsed + SkillBuffer;
            if (!CraneAiming && CommandPressed(ShiftControl.Reel) && (AnchorSeconds > 0f || ReelCooldown <= window))
            {
                queuedCable = elapsed + SkillBuffer;
                cableReturn = AnchorSeconds > 0f;
            }
            if (CommandPressed(ShiftControl.Crane) && !CraneInFlight && CraneCooldown <= window)
                queuedCrane = elapsed + SkillBuffer;
            if (!CommandHeld(ShiftControl.Crane) || CombatPointer.Canceled) queuedCrane = 0;
            if (cableReturn != (AnchorSeconds > 0f)) queuedCable = 0;
        }

        private bool ConsumeIntent(ref float expiry, float cooldown)
        {
            if (expiry <= 0f || expiry + .0001f < elapsed || cooldown > 0f || dashRemaining > 0f) return false;
            expiry = 0f;
            return true;
        }

        private static float DodgeTravel(float remaining)
        {
            // Integral of a fast-start, decelerating 3 m step. Evaluate both endpoints per tick.
            float t = Mathf.Clamp01(1f - remaining / DodgeSeconds);
            return 3f * t * (1.28f - .28f * t);
        }

        private void TrackDropMovement()
        {
            if (!dropActive || DropCompleteTime - dropAge > .12f) return;
            Vector3 input = ReadMovement();
            if (input.sqrMagnitude < .01f) return;
            dropMove = input;
            dropMoveExpiry = elapsed + .12f;
        }

        internal Vector3 DrivingInput(Vector3 current)
        {
            if (dropMoveExpiry > 0f && elapsed <= dropMoveExpiry && current.sqrMagnitude < .01f)
                current = dropMove;
            dropMoveExpiry = 0f;
            return current;
        }

        private void SteadyTouchAim()
        {
            if (!touch.Active || !touch.Pointer.Held || CraneAiming || throwAiming || ForkLoad != null)
            {
                assistedTarget = null;
                return;
            }
            Vector3 bearing = aim - PlayerCenter;
            bearing.y = 0f;
            if (bearing.sqrMagnitude < .09f) return;
            bearing.Normalize();
            DemoEnemy best = null;
            float bestDot = .9781476f; // cos(12 degrees)
            foreach (var e in Enemies)
            {
                if (e == null || e.Body.IsDead || e.ForkControlled) continue;
                Vector3 delta = e.Center - PlayerCenter;
                delta.y = 0;
                if (delta.sqrMagnitude > 81f || delta.sqrMagnitude < .01f) continue;
                float dot = Vector3.Dot(delta.normalized, bearing);
                bool retained = e == assistedTarget && elapsed < assistUntil;
                if (dot < .9781476f || (!retained && dot < bestDot) ||
                    Physics.Linecast(PlayerCenter, e.Center, -1, QueryTriggerInteraction.Ignore)) continue;
                bestDot = dot;
                best = e;
                if (retained) break;
            }
            if (best != assistedTarget) assistUntil = elapsed + .15f;
            assistedTarget = best;
            if (best == null) return;
            Vector3 target = best.Center;
            target.y = aim.y;
            aim = Vector3.Lerp(aim, target, .72f);
        }

        private static bool StampInReach(Vector3 center, DemoEnemy enemy, float radius)
        {
            Vector3 contact = enemy.transform.position;
            contact.y = center.y;
            return (contact - center).sqrMagnitude <= radius * radius &&
                !Physics.Linecast(center, contact, -1, QueryTriggerInteraction.Ignore);
        }

        private void ResolveStamp(bool second, int contacts, bool shattered)
        {
            bool hit = contacts > 0;
            float radius = HammerRadius(second && hotCast);
            crane.Contact(second, radius, hit);
            Sound.Strike(CraneTarget, second, hit, shattered);
            if (!hit)
            {
                for (int i = 0; i < 3; ++i)
                {
                    Vector3 axis = Quaternion.Euler(0, i * 120f - 18f, 0) * Vector3.forward;
                    DemoEffects.SurfaceScuff(CraneTarget + axis * .92f + Vector3.up * .08f, axis);
                }
                return;
            }
            hud.FlashContact(true, second || shattered);
            // Leave the die readable. Only a real impact throws metal or drives the camera.
            if (settings.Shake > 0f) FoundryFx.Hammer(CraneTarget, radius, second);
            DemoEffects.PressStrike(CraneTarget, radius, second);
            RamContact(CraneTarget, second, shattered);
        }


        private void ResetCombatFeel()
        {
            yardProps = null;
            nextMelee = stepDistance = followupUntil = 0f;
            footfall = 0;
            nextBeat = nextCinematic = 0f;
            lastMusicWave = 0;
            ClearCombatBeat();
        }

        private void ClearCombatBeat()
        {
            freezeUntil = slowUntil = 0f;
            strikeAt = -1f;
            ForgetCommands();
            motion?.EndMelee();
            combatCamera?.CancelContact();
        }

        private void TickCombatTime()
        {
            float now = Time.unscaledTime;
            float recovery = Mathf.Clamp01(1f - (slowUntil - now) / .11f);
            Time.timeScale = now < freezeUntil ? 0f : dropActive&&dropAge<.15f?.18f: PressRun&&Shutdown02>0?.22f: now < slowUntil ? Mathf.SmoothStep(.36f, 1f, recovery) : 1f;
        }

        private void ContactBeat(Vector3 point, bool featureShot, float strength)
        {
            if (!Playing) return;
            cameraShake = Mathf.Max(cameraShake, strength);
            float now = Time.unscaledTime;
            combatCamera.ContactImpulse(point - PlayerCenter, now, strength);
            bool cinematic = featureShot && now >= nextCinematic;
            if (!cinematic && now < nextBeat) return;

            nextBeat = now + .23f;
            freezeUntil = now + (cinematic ? .056f : strength >= 1f ? .045f : .031f);
            slowUntil = freezeUntil;
            if (cinematic)
            {
                slowUntil += .25f;
                nextCinematic = now + 2.4f;
                combatCamera.FrameContact(point, now);
            }
            TickCombatTime();
        }

        private void RamContact(Vector3 point, bool second, bool shattered)
        {
            if (!Playing) return;
            float now = Time.unscaledTime;
            cameraShake = Mathf.Max(cameraShake, second ? 1.72f : 1.44f);
            combatCamera.RamImpact(point, now, second);
            float stop = second && shattered ? .067f : second || shattered ? .050f : .037f;
            freezeUntil = Mathf.Max(freezeUntil, now + stop);
            slowUntil = Mathf.Max(slowUntil, freezeUntil + (second ? .105f : .070f));
            nextCinematic = Mathf.Max(nextCinematic, now + .65f);
            nextBeat = Mathf.Max(nextBeat, now + .29f);
            TickCombatTime();
        }

        private bool ReadMelee(bool controls)
        {
            bool accept = controls && CanReadInput;
            if (accept && CommandPressed(ShiftControl.Melee))
                meleeQueuedUntil = elapsed + .12f;
            if (strikeAt >= 0f)
            {
                var facing = Quaternion.LookRotation(strikeBearing);
                Player.rotation = Quaternion.Slerp(Player.rotation, facing, 1f - Mathf.Exp(-49f * Time.deltaTime));
                if (elapsed >= strikeAt)
                {
                    strikeAt = -1f;
                    ResolveMelee();
                }
                return true;
            }
            if (!accept || meleeQueuedUntil <= elapsed || elapsed < nextMelee || dashRemaining > 0f)
                return false;

            meleeQueuedUntil = 0f;
            heavySwing = elapsed < followupUntil;
            followupUntil = heavySwing ? 0f : elapsed + .71f;
            strikeBearing = aim - PlayerCenter;
            strikeBearing.y = 0f;
            strikeBearing = strikeBearing.sqrMagnitude > .04f ? strikeBearing.normalized : Player.forward;
            strikeAt = elapsed + (heavySwing ? .088f : MeleeWindup);
            nextMelee = elapsed + (heavySwing ? .44f : .32f);
            motion?.BeginMelee();
            Sound.Play("yard_swing", .31f);
            Sound.PlayContact("yard_servo", PlayerCenter, .37f, heavySwing ? .89f : 1.12f);
            return true;
        }

        private void ResolveMelee()
        {
            Vector3 origin = PlayerCenter;
            float facingLimit = Mathf.Cos(MeleeHalfAngle * Mathf.Deg2Rad);
            Vector3 contact = origin + strikeBearing * MeleeReach;
            bool hitMachine = false;
            bool crackedArmor = false;
            float closest = float.PositiveInfinity;
            DemoEffects.MeleeSweep(origin, strikeBearing, MeleeReach, MeleeHalfAngle, heavySwing);
            motion?.MeleeContact();

            // Hits use the same horizontal arc as the swing. Solid cover stops the strike.
            foreach (DemoEnemy enemy in Enemies)
            {
                if (enemy == null || enemy.Body.IsDead || enemy.ForkControlled) continue;
                Vector3 to = enemy.Center - origin;
                to.y = 0f;
                float reach = MeleeReach + Mathf.Min(.40f, enemy.HitRadius * .45f);
                if (to.sqrMagnitude > reach * reach ||
                    Vector3.Dot(strikeBearing, to.normalized) < facingLimit ||
                    Physics.Linecast(origin, enemy.Center, -1, QueryTriggerInteraction.Ignore)) continue;

                float armor = enemy.Body.Armor;
                Vector3 direction = to.normalized;
                Vector3 surface = enemy.Center - direction * Mathf.Min(.45f, enemy.HitRadius);
                RailDamage(enemy, heavySwing ? 42f : 30f, origin);
                bool broke = armor > 0f && enemy.Body.Armor <= 0f;
                crackedArmor |= broke;
                float push = enemy.Body.Armor > 0f ? 3.8f : heavySwing ? 9.2f : 6.6f;
                enemy.PushFromMelee(direction, push);
                DemoEffects.MetalContact(surface, direction, broke || heavySwing);
                hitMachine = true;
                if (to.sqrMagnitude < closest)
                {
                    closest = to.sqrMagnitude;
                    contact = surface;
                }
            }

            bool hitProp = yardProps != null && yardProps.Strike(origin, strikeBearing, MeleeReach, facingLimit, heavySwing ? 6.1f : 4.5f);
            if (breakout != null && breakout.StrikeLatch(origin, strikeBearing, MeleeReach, facingLimit, heavySwing))
                return;
            if (!hitMachine && !hitProp) return;
            hud.FlashContact(hitMachine, crackedArmor || heavySwing);
            if (hitMachine)
            {
                Sound.PlayContact(crackedArmor || heavySwing ? "yard_heavy" : "yard_hit", contact, .96f);
                if (crackedArmor || heavySwing) Sound.PlayContact("yard_grit", contact, .43f);
            }
            ContactBeat(contact, crackedArmor, hitMachine ? (heavySwing ? 1.16f : .86f) : .41f);
        }

        private void ReadDodge(bool overUI)
        {
            if (overUI || !CanReadInput || WantsPause || dropActive || Reeling)
            {
                dodgeQueuedUntil = 0f;
                return;
            }
            if (dashCooldown > .14f || !CommandPressed(ShiftControl.Dash)) return;
            Vector3 movement = ReadMovement();
            dodgeBearing = movement.sqrMagnitude > .01f ? movement.normalized : Player.forward;
            dodgeQueuedUntil = elapsed + .14f;
        }

        private void TryDodge(float dt)
        {
            if (dt <= 0f || dodgeQueuedUntil <= elapsed || dashCooldown > 0f || pulling || strikeAt >= 0f)
                return;
            dodgeQueuedUntil = 0f;
            CancelCraneAim();
            CancelThrowAim();
            StartDuelDodge(Player.position, false);
            dashDirection = dodgeBearing;
            dashRemaining = DodgeSeconds;
            dashCooldown = 1.25f;
            invulnerable = Mathf.Max(invulnerable, .26f);
            Sound.Play("dash", .5f);
        }

        internal void LoaderRamContact(DemoEnemy enemy, Vector3 direction, Vector3 origin)
        {
            enemy.PushFromMelee(direction, 8.6f);
            Vector3 surface = enemy.Center - direction * Mathf.Min(.55f, enemy.HitRadius);
            DemoEffects.MetalContact(surface, direction, heavy: true);
            hud.FlashContact(solidHit: true, heavy: true);
            if (Time.unscaledTime >= nextBeat) Sound.PlayContact("yard_heavy", surface, .99f, .91f);
            ContactBeat(Vector3.Lerp(origin, surface, .78f), featureShot: false, strength: 1.04f);
        }

        internal void RamYardProps(Vector3 start, Vector3 nose, Vector3 direction)
        {
            yardProps?.Ram(start, nose, direction);
        }

        internal void StrikeTankAlong(Vector3 start, Vector3 end) => yardProps?.StrikeTankAlong(start, end);

        internal void ArmYardPressure(Vector3 origin, float radius) => yardProps?.ArmInRadius(origin, radius);

        internal void PressureContact(Vector3 point)
        {
            float proximity = 1f - Mathf.InverseLerp(2.2f, 11f, Vector3.Distance(point, PlayerCenter));
            if (proximity > 0f) LoaderKick(.83f * proximity);
            Sound.PlayContact("explode", point, .94f, .86f);
            Sound.PlayContact("yard_grit", point, .59f, .92f);
        }

        internal void LoaderBurstBeat(Vector3 point, int targets)
        {
            if (targets == 0) return;
            hud.FlashContact(solidHit: true, heavy: targets > 1);
            ContactBeat(point, featureShot: targets > 1, strength: targets > 1 ? 1.09f : .57f);
        }

        internal void BreakoutBeat(Vector3 point, bool featured, float force)
        {
            hud.FlashContact(solidHit: true, heavy: featured);
            if (featured) nextCinematic = 0f;
            ContactBeat(point, featured, force);
        }

        private void Footfalls(Vector3 displacement)
        {
            float distance = displacement.magnitude;
            if (distance <= 0f || distance > .7f) return;
            stepDistance += distance;
            if (stepDistance < .90f) return;
            stepDistance -= .90f;
            bool alternate = (footfall++ & 1) == 0;
            if (breakout != null && breakout.OnGrate(Player.position))
            {
                Sound.PlayContact(alternate ? "breakout_grate_a" : "breakout_grate_b", Player.position, .42f);
                return;
            }
            Sound.Play(alternate ? "yard_step_a" : "yard_step_b", .30f);
            if (breakout != null) DemoEffects.SurfaceScuff(Player.position + Vector3.up * .06f, -displacement.normalized);
        }
    }
}
