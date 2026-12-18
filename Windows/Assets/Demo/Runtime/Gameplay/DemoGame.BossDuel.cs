using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // Counters operate on the same clock and volumes as the attacks. No proc from
        // ordinary invulnerability, pausing, the summon animation or walking out early.
        private Vector3 duelOrigin, lastDuelTarget, duelVelocity;
        private bool hasDuelSample;
        private void SampleDuelMotion(Vector3 player, float dt)
        {
            if (hasDuelSample && dt > .0001f)
            {
                Vector3 travel = player-lastDuelTarget;
                Vector3 sample = travel.sqrMagnitude < 9 ? Vector3.ClampMagnitude(travel/dt, 8f) : Vector3.zero;
                duelVelocity = Vector3.Lerp(duelVelocity, sample, 1f - Mathf.Exp(-dt * 6f));
            }
            lastDuelTarget = player;
            hasDuelSample = true;
        }
        private float evadeUntil, riposteUntil, openingLength, pursuitTime;
        private bool evadeVehicle, evadeScored, followQueued, isFollow;
        private int phaseRequest, primaryCasts;
        private const float RiposteLength = 2.15f;

        internal bool InDuel(DemoEnemy enemy) =>
            roguelikeStageActive && roguelikeWave == 3 && enemy != null && enemy == roguelikeStageBoss;
        internal float DuelWindup => factoryCastLive && cueBlows == 0 ?
            Mathf.Clamp01(factoryClock / Mathf.Max(.05f, cueStart)) : 0;
        internal float BossHitFactor(DemoEnemy enemy)
        { if(PressRun&&exposed02>0&&enemy==roguelikeStageBoss)return 2f;
            if(InDuel(enemy) && FactoryWeak && ModRank(RunModId.ChainArc)>0) return 1.80f;
            if (InDuel(enemy) && riposteUntil > elapsed) return 1.65f;
            return FactoryWeak ? 1.5f : 1f;
        }

        private Transform foreguard;
        private float guardAge,guardRepair;
        private bool guardActive;
        private void TickForeguard(DemoEnemy boss,float dt)
        {
            bool mounted=InDuel(boss) && DrivingLoader && ForkliftUltActive;
            guardAge=mounted ? guardAge+dt : 0;
            guardRepair=Mathf.Max(0,guardRepair-dt);
            guardActive=guardAge>=1.65f && guardRepair<=0 && !FactoryWeak && riposteUntil<=elapsed;
            if(guardActive && foreguard==null)foreguard=FactorySculpt.Foreguard(boss.transform);
            if(foreguard==null)return;
            if(guardActive!=foreguard.gameObject.activeSelf)foreguard.gameObject.SetActive(guardActive);
            if(guardActive)foreguard.localPosition=Vector3.up*(.38f+.31f*Mathf.SmoothStep(0,1,(guardAge-1.65f)*6f));
        }

        // Only impacts from the summoned vehicle are redirected. Skill counters, environment
        // damage and ordinary on-foot play keep their original damage rules.
        internal float GuardVehicleHit(DemoEnemy target,float damage)
        {
            if(!guardActive || !InDuel(target) || !DrivingLoader || !ForkliftUltActive ||
                FactoryWeak || riposteUntil>elapsed || damage<=0)return damage;
            Vector3 offset=loader.Position-target.transform.position;
            offset.y=0;
            if(Vector3.Dot(offset.normalized,target.transform.forward)>.22f)return damage*.36f;
            guardRepair=3.6f;
            guardActive=false;
            if(foreguard!=null)foreguard.gameObject.SetActive(false);
            riposteUntil=elapsed+RiposteLength;
            Sound?.PlayContact("yard_break",target.Center,.86f);
            DemoEffects.CounterBreak(target.Center,offset.normalized);
            AddStylePoints(12);
            return damage;
        }

        private void ResetDuel()
        {
            if(foreguard!=null)Destroy(foreguard.gameObject);
            foreguard=null;
            guardAge=guardRepair=0;
            guardActive=false;
            evadeUntil = riposteUntil = openingLength = pursuitTime = 0f;
            evadeVehicle = evadeScored = followQueued = isFollow = false;
            primaryCasts = phaseRequest = 0;
            recoilAge = -1f;
            hasDuelSample = false;
            duelVelocity = Vector3.zero;
        }

        internal void DirectBeast(DemoEnemy boss, Vector3 velocity)
        {
            if(boss.Performer==null)return;
            if(steelBody==boss.Body)boss.Performer.DriveForge(mantisFx,mantisMove,steelPhase,steelLock,factoryClock,cueStart);
            Vector3 to=CueListener+Vector3.up*.95f-boss.Center;
            if(factoryCastLive)
            {
                to=lockedFacing;
                if(factoryZones.Count>0 && factoryZones[0].Shape==FactoryShape.Rush)
                    to=factoryZones[0].B-factoryZones[0].A;
            }
            boss.Performer.Direct(to,velocity,FactoryWeak,FactoryCharging);
            // Prepare the next distinct contact (including a third or fourth blow).
            float lead=0f;
            if(factoryCastLive)
            {
                float until=float.MaxValue;
                for(int i=0;i<factoryZones.Count;i++)
                {
                    float t=factoryZones[i].Fire-factoryClock;
                    if(t>0 && t<until)until=t;
                }
                float span=cueBlows==0 ? cueStart : Mathf.Min(.54f,until+factoryClock-lastClap);
                lead=Mathf.SmoothStep(0,1,1-until/Mathf.Max(.05f,span));
            }
            boss.Performer.Prepare(lead, factoryCastLive?cueBlows:0,signature==Signature.Ram,
                signature==Signature.Boxing, signature==Signature.Sting);
        }

        internal Vector3 DuelMovement(DemoEnemy boss, float dt, ref float repath, ref bool detour, ref Vector3 corner)
        {
            if (dt <= 0f) return Vector3.zero;
            if (FactoryStunned)
            {
                // Face the committed direction during the tell; never rotate an active footprint.
                if (factoryCastLive && cueBlows==0 && factoryZones.Count>0)
                {
                    var first=factoryZones[0];
                    Vector3 facing=first.Shape==FactoryShape.Rush ? first.B-first.A : lockedFacing;
                    facing.y=0f;
                    if(facing.sqrMagnitude>.001f) boss.transform.rotation=Quaternion.Slerp(boss.transform.rotation,
                        Quaternion.LookRotation(facing),1f-Mathf.Exp(-13f*dt));
                }
                return Vector3.zero;
            }
            Vector3 at = boss.transform.position;
            Vector3 to = CueListener - at;
            to.y = 0;
            float dist = to.magnitude;
            if (dist < .01f) return Vector3.zero;
            var kit = CurrentBossKit30;
            bool close = kit.Skill1 == BossSkillKind.JuggernautBullRush ||
                         kit.Skill1 == BossSkillKind.HydraulicShockSlam || kit.Skill1 == BossSkillKind.EarthquakeFissure;
            bool ranged = kit.Skill1 == BossSkillKind.RailgunSnipeLance || kit.Skill1 == BossSkillKind.PlasmaGatlingFan;
            float stand = close ? 4.8f : ranged ? 10.8f : 7.8f;
            if ((repath -= dt) <= 0f)
            {
                detour = TryCampaignDetour(at, stand, out corner);
                repath = .14f;
            }
            Vector3 nose = to / dist;
            float chirality = (factorySerial + kit.Stage) % 2 == 0 ? 1 : -1;
            Vector3 turn = detour ? (corner - at).normalized : nose;
            Vector3 drive = detour || dist > stand + 3 ? turn :
                Vector3.ClampMagnitude(nose * Mathf.Clamp((dist - stand)*.64f,-1,1) +
                   Vector3.Cross(Vector3.up,nose) * (close ? .24f : .78f) * chirality, 1);
            if (turn.sqrMagnitude > .01f)
                boss.transform.rotation = Quaternion.RotateTowards(boss.transform.rotation,
                    Quaternion.LookRotation(turn), dt*(close ? 128f : 167f));
            float speed = dist > 19f ? 8.9f : (close ? 5.4f : 4.4f) + (bossPhaseThreeTriggered ? .85f : 0);
            Vector3 next = MoveBody(at, drive * (dt*speed), 1.28f);
            boss.transform.position = next;
            return (next - at) / dt;
        }

        private void RequestDuelPhase(int phase)
        {
            phaseRequest = phase;
            followQueued = false;
            factoryCooldown = Mathf.Min(factoryCooldown, .48f);
        }

        private int NextDuelMove(bool phase2, bool phase3, BossKit30 kit)
        {
            isFollow = followQueued && phaseRequest == 0;
            followQueued = false;
            if (isFollow) return factoryLastSlot;
            primaryCasts++;
            if (phaseRequest > 0)
            {
                int requested = phaseRequest;
                phaseRequest = 0;
                // If the same move just ended, follow it with its companion.
                if (requested != factoryLastSlot || requested == 2) return requested;
            }
            if (factoryLastSlot < 0) return 0;
            if (factoryLastSlot == 1 && phase3) return 2;
            if (factoryLastSlot == 0 && (phase2 || kit.Stage == 1 || primaryCasts >= 2)) return 1;
            return 0;
        }

        private void FinishDuelMove(BossKit30 kit, bool phase2, bool phase3)
        {
            bool campaign = InDuel(roguelikeStageBoss);
            // Actual transitions set the latches. A preview of a single slot never schedules a follow-up.
            followQueued = campaign && phaseRequest == 0 && !isFollow && bossPhaseTwoTriggered &&
                (factoryLastSlot == 2 || (factoryLastSlot == 1 && (kit.Stage >= 5 || floorDanger)));
            if (followQueued)
            {
                factoryRest = .14f;
                factoryCooldown = kit.Stage <= 5 ? .51f : .34f;
                return;
            }
            float reset = kit.Stage <= 2 ? 1.94f : phase3 ? 1.08f : phase2 ? 1.26f : 1.52f;
            factoryRest = isFollow ? .92f : kit.Stage <= 2 ? .68f : .32f;
            factoryCooldown = phaseRequest > 0 ? .48f : reset + (isFollow ? .56f : 0f) + (factoryBroken ? .23f : 0f);
        }

        private void StartDuelDodge(Vector3 at, bool vehicle)
        {
            if (!InDuel(roguelikeStageBoss) || !factoryCastLive) return;
            duelOrigin = at;
            duelOrigin.y = 0;
            evadeVehicle = vehicle;
            evadeUntil = elapsed + (vehicle ? .19f : .20f);
        }

        private static bool InStationaryZone(FactoryZone z, Vector3 player, float prev, float u)
        {
            Vector3 delta = player - z.A;
            if(z.Sector && Vector3.Dot(delta,z.B)<.5f*delta.magnitude)return false;
            if (z.Shape == FactoryShape.Lane)
            {
                Vector3 span = z.B - z.A;
                float along = Vector3.Dot(delta, span);
                return along >= 0 && along <= span.sqrMagnitude && SegmentDistance(player,z.A,z.B) <= z.Radius;
            }
            if (z.Shape == FactoryShape.Echo)
            {
                float d = delta.magnitude;
                return d >= RingAt(z,prev)-.65f && d <= RingAt(z,u)+.65f && !FactorySafe(z,player);
            }
            return delta.sqrMagnitude <= z.Radius*z.Radius &&
                (z.Shape != FactoryShape.Gravity || !FactorySafe(z,player));
        }

        private bool ResolveDuelEvade(bool contact, bool originThreatened)
        {
            if (evadeUntil <= elapsed || evadeVehicle != DrivingLoader || !(contact || originThreatened)) return false;
            // The cab has no generic i-frames. Only an actual boost can cross a damaging volume.
            if (!evadeScored)
            {
                evadeScored = true;
                riposteUntil = elapsed + RiposteLength;
                CraneCooldown = Mathf.Max(0f, CraneCooldown - 3f);
                if(evadeVehicle && ForkliftUltActive && ModRank(RunModId.OverloadFuel)>0)
                    forkliftTime=Mathf.Min(ForkliftMaxDuration,forkliftTime+1.5f);
                AddStylePoints(16f);
                Heat.Recover(Heat.Capacity*.33f);
                if(!evadeVehicle)
                {
                    AddForkliftCharge(ModRank(RunModId.HighVoltageCharge)>0 ? .16f : .08f);
                    dashCooldown=Mathf.Min(dashCooldown,.65f);
                }
                Sound?.PlayContact("yard_break", PlayerCenter, .68f);
                DemoEffects.CoolingDischarge(PlayerCenter, Player.right);
                ContactBeat(PlayerCenter, false, .78f);
                BattleNote(evadeVehicle ? "冲锋反击  ·  落锤快充" : "极限闪避  ·  叉车充能", 1.1f);
            }
            return true;
        }

        private void ParryDuel(DemoEnemy boss)
        {
            Vector3 dir = boss.Center - PlayerCenter;
            DemoEffects.CounterBreak(boss.Center, -dir.normalized);
            DemoEffects.MetalContact(PlayerCenter, dir.normalized, true);
            Sound?.PlayContact("yard_break", boss.Center, .84f);
            ContactBeat(boss.Center, false, 1.08f);
            AddStylePoints(21f);
            PulseCooldown = Mathf.Max(0f, PulseCooldown - 1.5f);
            BattleNote("震反  ·  招式打断", 1.25f);
            // A pulse interrupts this attack only. It must not destroy the stage-specific machinery.
            // Rebound bypasses the opening multiplier, which is reserved for follow-up hits.
            ExposeFactory(1.72f, false);
            Rebound(boss);
        }

        private void WriteDuelHud(bool mobile)
        {
            state.SteelBossId=0;
            state.DuelMeter = 0f;
            state.DuelReward = false;
            if (screen != "hud" || !InDuel(roguelikeStageBoss) || roguelikeStageBoss.Body.IsDead) return;
            if(roguelikeStageNumber==2 && lineA!=null){
                state.SteelBossId=roguelikeStageBoss.GetInstanceID();
                state.SteelArmor=roguelikeStageBoss.Body.ArmorNormalized;
                state.SteelStun=factoryExposed;
                state.SteelMultiplier=BossHitFactor(roguelikeStageBoss);
                state.SteelGuard=guardActive;
                state.SteelCast=FactoryCastName;
                state.SteelWind=DuelWindup;
            }
            if (FactoryWeak || elapsed < riposteUntil)
            {
                bool arc=FactoryWeak && ModRank(RunModId.ChainArc)>0;
                bool boost = !arc && riposteUntil > elapsed;
                state.DuelReward = true;
                state.DuelMeter = boost ? (riposteUntil-elapsed)/RiposteLength :
                    factoryExposed / Mathf.Max(.01f,openingLength);
                state.Objective = arc ? "破绽 +80%" : boost ? "反击 +65%" : "破绽 +50%";
                return;
            }
            if (!factoryCastLive)
            {
                if (followQueued) state.BossFormLabel = "追击";
                else if(guardActive) state.BossFormLabel="绕到侧面";
                return;
            }
            state.DuelMeter = DuelWindup;
            if (factoryDamageLock > 0f) return;
            float incoming = IncomingTime(CueListener);
            if (incoming > 1.15f) return;
            state.DuelMeter = Mathf.Clamp01(1f - incoming/1.15f);
            if (PulseCooldown > 0 || Reeling || CraneAiming || dropActive) return;
            state.DuelReward = incoming <= ParryTime;
            if (state.DuelReward)
                state.Objective = mobile ? "震甲锤反击" : "按 {Pulse} 反击";
            else state.Objective = mobile ? "准备反击" : "迎击  {Pulse}";
        }
    }
}
