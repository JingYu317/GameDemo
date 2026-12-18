using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // Each cast owns its warnings, actors and hit volumes. There is no parallel cooldown
        // for a second copy of a move. Playback uses scaled combat time, including hit stop.
        private enum Signature { None, Ram, Boxing, Sting }
        private Signature signature;
        private bool finisherConnected, ramBlocked;
        private enum FactoryShape { Blast, Lane, Saw, Rush, Volley, Echo, Gravity }

        private struct FactoryZone
        {
            internal FactoryShape Shape;
            internal Vector3 A, B;
            internal float Radius, Warmup, Fire, Life;
            internal bool HasFired,Sector;
            internal int Arc; // bespoke shear presentation per hit volume
            internal Transform Blade;
        }

        private readonly List<FactoryZone> factoryZones = new List<FactoryZone>(12);
        private float factoryClock, factoryCooldown, factoryExposed, factoryRest, factoryDamageLock;
        private float factoryImpactLock;
        private int factorySerial, factoryLastSlot;
        private string factoryAction = "";
        private bool factoryCastLive, factoryBroken;
        private BossSkillKind factoryKind;
        private BossFieldArt factoryArt;

        internal bool FactoryWeak => factoryExposed > 0f;
        internal bool FactoryStunned => steelLock>0 || steelDash>0 || FactoryWeak || factoryCastLive || factoryRest > 0f;
        internal bool FactoryCharging { get; private set; }
        internal string FactoryCastName => factoryCastLive ? factoryAction : "";

        private void StopFactoryCast()
        {
            if(mantisMove!=0 && roguelikeStageBoss && roguelikeStageBoss.Performer)roguelikeStageBoss.Performer.MantisPose(0,0,1);
            if(cargo02)cargo02.gameObject.SetActive(false);
            if(mantisMove!=0)Sound?.ForgeCancel();
            mantisMove=0;
            EndBossCue();
            signature=Signature.None;
            finisherConnected=ramBlocked=false;
            if(roguelikeStageBoss!=null && roguelikeStageBoss.Performer!=null)
                roguelikeStageBoss.Performer.Prepare(0,0,false,false,false);
            if (worldGrade!=null) worldGrade.FocusAttack(0,0);
            if (roguelikeStageBoss!=null && roguelikeStageBoss.CastLight!=null)
            {
                var lamp=roguelikeStageBoss.CastLight;
                var kit=CurrentBossKit30;
                lamp.color=bossPhaseThreeTriggered ? kit.Primary : kit.Secondary;
                lamp.intensity=bossPhaseThreeTriggered ? 8f : 5f;
                lamp.range=bossPhaseThreeTriggered ? 8f : 6f;
            }
            factoryCastLive = false;
            FactoryCharging = false;
            factoryZones.Clear();
            factoryArt?.Hide();
        }

        private void ResetBossUltimates()
        {
            StopFactoryCast();
            RetirePlant();
            ClearSteel();
            Sound?.ClearBossVoices();
            ResetDuel();
            factoryArt?.Release();
            factoryArt = null;
            factoryBroken = false;
            factoryLastSlot = -1;
            factorySerial = 0;
            factoryCooldown = roguelikeStageActive ? 1.32f : 2.1f;
            factoryClock = factoryExposed = factoryRest = factoryDamageLock = factoryImpactLock = 0f;
            bossIntroBannerShown = bossPhaseTwoTriggered = bossPhaseThreeTriggered = false;
            bossBannerTimer = 0f;
        }

        internal void OpenFactoryWeakness(float seconds) => ExposeFactory(seconds, true);

        private void ExposeFactory(float seconds, bool disablePart)
        {
            if (steelLock>0 || seconds <= 0f || roguelikeStageBoss == null || roguelikeStageBoss.Body.IsDead) return;
            if(!FactoryWeak && roguelikeStageNumber==2 && lineA!=null && InDuel(roguelikeStageBoss)){
                Sound?.ForgeHit("Fracture",1);
                Sound?.Play("vent",.76f);
            }
            if(!FactoryWeak && plantFx){
                Sound?.ForgeHit("Fracture",.91f);
                plantFx.Temper(roguelikeStageBoss.transform.position,Vector3.forward,2.6f);
            }
            // A stun during the tell returns the unspent move to the front.
            if(steelBody!=null && mantisMove!=0 && cueBlows==0 && steelIndex>0){
                steelIndex--;
                if(mantisMove==15)stormPriority=true;
            }
            StopFactoryCast();
            recoilAge = -1f;
            factoryBroken |= disablePart;
            followQueued = false;
            openingLength = Mathf.Max(factoryExposed,seconds);
            factoryExposed = Mathf.Max(factoryExposed, seconds);
            factoryCooldown = .72f;
            factoryRest = 0f;
            bossBannerTimer = 0f;
            if(roguelikeStageNumber==2 && lineA!=null && RunWorld.TryGetComponent<ShearFX>(out var shear))
                shear.Spray(roguelikeStageBoss.Center,18);
            else DemoEffects.Impact(roguelikeStageBoss.Center, Vector3.up, Energy, 2.35f);
            Sound?.Play("armor_pulse", .78f);
        }

        private void TickBossUltimates(DemoEnemy boss, float dt, bool phase2, bool phase3)
        {
            if (FactoryWeak)
            {
                factoryExposed = Mathf.Max(0f, factoryExposed - dt);
                if (recoilAge >= 0f)
                {
                    recoilAge += dt;
                    if (recoilAge >= .63f || !FactoryWeak)
                    {
                        recoilAge = -1f;
                        factoryArt?.Hide();
                    }
                    else factoryArt?.Rebound(boss.Center, recoilAge);
                }
                return;
            }

            Vector3 player = DrivingLoader && loader != null ? loader.Position : Player.position;
            player.y = 0f;
            SampleDuelMotion(player, dt);
            var kit = CurrentBossKit30;
            if (!factoryCastLive)
            {
                factoryRest = Mathf.Max(0f, factoryRest - dt);
                factoryCooldown -= dt;
                if (factoryCooldown > 0f || factoryRest > 0f) return;
                if(steelBody==boss.Body){
                    if(!ScheduleSteel(boss,player,dt))return;
                }else{
                float rangeSq = (player - boss.transform.position).sqrMagnitude;
                // Do not fire blind during a chase. If range is held, re-engage with a marked
                // ground attack instead of becoming inert beyond the old 23 metre cutoff.
                bool duel = InDuel(boss);
                if (rangeSq > 23f*23f)
                {
                    pursuitTime += dt;
                    if (!duel || pursuitTime < 1.45f) return;
                }
                bool intercept = duel && rangeSq > 23f*23f;
                pursuitTime = 0;
                int slot = intercept ? 0 : NextDuelMove(phase2, phase3, kit);
                if (intercept) isFollow = followQueued = false;
                factoryLastSlot = slot;
                factorySerial++;
                factoryClock = factoryDamageLock = factoryImpactLock = 0f;
                factoryKind = slot == 2 ? kit.Ult : slot == 1 ? kit.Skill2 : kit.Skill1;
                factoryAction = slot == 2 ? kit.UltName : slot == 1 ? kit.Skill2Name : kit.Skill1Name;
                if (factoryBroken && slot == 0)
                {
                    if (kit.Stage == 2) factoryAction = "单刃回旋";
                    if (kit.Stage == 12) factoryAction = "残余蒸汽";
                }
                bossBannerTimer = 0f;
                evadeScored = false;
                evadeUntil = 0;
                signature=Signature.None;
                finisherConnected=ramBlocked=false;
                if (intercept) InterceptDuel(player, boss.transform.position);
                else if (isFollow) ChainDuel(kit.Stage, boss, player);
                else ExecuteBossKitSkill(boss, factoryKind, kit, player, slot == 2);
                }
                if (factoryZones.Count == 0)
                {
                    // Don't freeze the encounter or silently substitute an unrelated move.
                    Debug.LogError("Boss pattern missing: " + factoryKind);
                    factoryCooldown = 1.5f;
                    return;
                }
                if(signature==Signature.Sting)factoryKind=BossSkillKind.TeslaArcFence;
                factoryCastLive = true;
                if (factoryArt == null) factoryArt = new BossFieldArt(RunWorld,mantisMove!=0,PlantActive);
                BeginBossCue();
            }

            float before = factoryClock;
            factoryClock += dt;
            if(mantisMove!=0) AdvanceMantis(boss,dt);
            TickBossCue();
            factoryImpactLock -= dt;
            factoryDamageLock -= dt;
            FactoryCharging = false;
            factoryArt.Begin();
            bool pending = false, parry = false;
            bool canEvade = InDuel(boss) && elapsed < evadeUntil && !evadeScored;
            bool canParry = InDuel(boss) && !dropActive && !Reeling &&
                pulseAge >= 0f && pulseAge <= ParryTime;
            for (int i = 0; i < factoryZones.Count; i++)
            {
                var z = factoryZones[i];
                float t = factoryClock - z.Fire;
                if (before > z.Fire + z.Life)
                {
                    if(mantisMove==0) factoryArt.Afterglow(z, t - z.Life, kit, factoryKind);
                    if (z.Blade != null && z.Blade.gameObject.activeSelf) z.Blade.gameObject.SetActive(false);
                    continue;
                }
                pending = true;
                if (t < -z.Warmup) continue;
                if (t >= 0f && !z.HasFired)
                {
                    z.HasFired = true;
                    PlayFactoryImpact(z, kit);
                }
                if (z.Shape == FactoryShape.Saw && z.Blade == null)
                    z.Blade = factoryArt.Blade(i);
                factoryZones[i] = z;
                float u = Mathf.Clamp01(t / z.Life);
                float prev = Mathf.Clamp01((before - z.Fire) / z.Life);
                float progress = Mathf.Clamp01(1f + t / z.Warmup);
                Vector3 point = z.A;
                if (z.Shape == FactoryShape.Gravity && t < 0f && t >= .8f - z.Warmup)
                    PullToFactoryWell(z, player, dt);
                bool hit = false, originHit = false;
                if (z.Shape == FactoryShape.Saw || z.Shape == FactoryShape.Rush || z.Shape == FactoryShape.Volley)
                {
                    float k = z.Shape == FactoryShape.Saw ? 4f * u * (1f - u) : u;
                    point = Vector3.Lerp(z.A, z.B, k);
                    if (z.Blade != null)
                    {
                        z.Blade.position = point + Vector3.up * .82f;
                        z.Blade.rotation = Quaternion.Euler(0f, 765f * t, 0f);
                    }
                    if (t >= 0f)
                    {
                        float p = z.Shape == FactoryShape.Saw ? 4f * prev * (1f - prev) : prev;
                        Vector3 from = Vector3.Lerp(z.A, z.B, p);
                        if (z.Shape == FactoryShape.Rush)
                        {
                            FactoryCharging = true;
                            from = boss.transform.position;
                            point = MoveBody(from, point - from, 1.28f);
                            boss.transform.position = point;
                            if (prev < 1f && u >= 1f)
                            {
                                if(signature==Signature.Ram)
                                    ramBlocked=(point-z.A).sqrMagnitude<19.85f*19.85f;
                                if(plantFx)plantFx.Temper(point, boss.transform.forward,2.65f);
                                else DemoEffects.PressStrike(point, 2.1f, true);
                                Sound?.Play("ram_contact", .7f);
                            }
                        }
                        hit = SegmentDistance(player, from, point) <= z.Radius;
                        if (canEvade) originHit = SegmentDistance(duelOrigin, from, point) <= z.Radius;
                    }
                }
                else if (t >= 0)
                {
                    hit = InStationaryZone(z, player, prev, u);
                    if (canEvade && (t <= .14f || z.Shape == FactoryShape.Echo))
                        originHit = InStationaryZone(z, duelOrigin, prev, u);
                }
                if(z.Arc==0 && !(mantisMove!=0 && (z.Shape==FactoryShape.Blast||z.Shape==FactoryShape.Lane))) factoryArt.Paint(z, point, progress, u, t >= 0f, kit,
                    signature==Signature.Boxing ? BossSkillKind.EarthquakeFissure : factoryKind);
                
                if(signature!=Signature.None) factoryArt.SignatureFlight(signature,boss,z,i,t,kit);
                if (t < 0f) continue;
                if(hit && z.Fire>=cueLast-.001f) finisherConnected=true;
                if(factoryDamageLock > 0f) continue;
                if (canEvade && ResolveDuelEvade(hit,originHit))
                {
                    factoryDamageLock = .32f;
                    canEvade = false;
                    continue;
                }
                if (!hit) continue;
                if (canParry) { parry = true; break; }
                factoryDamageLock = .85f; // also cap simultaneous impacts against the vehicle
                float damage = factoryLastSlot == 2 ? 26f : kit.Stage <= 2 ? 16f : 19f;
                if (InDuel(boss)) damage += Mathf.Min(5f, (kit.Stage - 1)*.18f) + (floorDanger ? 2f : 0f);
                float previousHP=health;
                DamagePlayer(damage, point, factoryAction);
                if(mantisMove!=0 && health<previousHP) MantisContact(player);
                else if(plantFx && health<previousHP)plantFx.Spray(player+Vector3.up*.89f,15);
                if (!Playing) break;
            }
            if (pending && !parry && InDuel(boss))
            {
                float gain = Mathf.Clamp01(settings.Shake) * (factoryLastSlot==2 ? 1f : .72f);
                float wind = Mathf.SmoothStep(0,1,Mathf.Clamp01(factoryClock/cueStart)) *
                    (1f-Mathf.SmoothStep(0,1,(factoryClock-cueStart)/.36f));
                float punch = 1f-Mathf.SmoothStep(0,1,(factoryClock-lastClap)/.28f);
                if(worldGrade!=null)worldGrade.FocusAttack(wind*gain,punch*gain);
                if(mantisMove==0 && !(plantFx && kit.Stage==1)) factoryArt.Discharge(boss,kit,factoryClock,cueStart,factoryClock-lastClap,factoryLastSlot,FactoryCharging);
                if ((kit.Stage==20 || mantisMove==12) && signature!=Signature.Sting && factoryKind==BossSkillKind.TeslaArcFence)
                    factoryArt.ConnectCoils(boss, factoryZones, factoryClock);
            }
            factoryArt.End();
            if (parry) { ParryDuel(boss); return; }
            if (pending) return;
            if(InDuel(boss))
            {
                float opening=signature switch {
                    Signature.Ram when ramBlocked => 1.2f,
                    Signature.Boxing when !finisherConnected => 1f,
                    Signature.Sting when !finisherConnected => 1.3f,
                    _ => 0f
                };
                if(opening>0)
                {
                    DemoEffects.CounterBreak(boss.Center,-boss.transform.forward);
                    ExposeFactory(opening,false);
                    return;
                }
            }
            bool coast=signature==Signature.Ram;
            StopFactoryCast();
            if(steelBody==boss.Body){
                factoryCooldown=steelPhase==1?1.8f:steelPhase==2?1.3f:.9f;
                return;
            }
            FinishDuelMove(kit, phase2, phase3);
            if(coast) factoryRest=.45f;
        }

        private const float FactorySafeWidth = 1.7f;
        private static bool FactorySafe(FactoryZone z, Vector3 player) =>
            Mathf.Abs(Vector3.Dot(player - z.A, Vector3.Cross(Vector3.up, z.B))) <= FactorySafeWidth;
        private static float RingAt(FactoryZone z, float u) => Mathf.Lerp(2.8f, z.Radius, u);

        private void PullToFactoryWell(FactoryZone z, Vector3 player, float dt)
        {
            var delta = z.A - player;
            if (delta.sqrMagnitude < 4f || delta.sqrMagnitude > z.Radius * z.Radius || FactorySafe(z, player)) return;
            Vector3 pull = delta.normalized * (dt * 2.6f);
            if (DrivingLoader && loader != null) loader.MoveExternal(pull);
            else Player.position = MoveBody(Player.position, pull, .45f);
        }

        private void PlayFactoryImpact(FactoryZone z, BossKit30 kit)
        {
            if (factoryImpactLock > 0f) return;
            factoryImpactLock = .19f;
            StrikeBossCue(z);
            if(mantisMove!=0){MantisImpact(z);return;}
            if(plantFx)return; // PlantStrike owns the burst, Paint still draws shape-specific attacks.
            if (factoryKind == BossSkillKind.JuggernautBullRush || factoryKind == BossSkillKind.VolumetricLaserGrid ||
                factoryKind == BossSkillKind.PlasmaGatlingFan || factoryKind == BossSkillKind.RailgunSnipeLance)
            {
                DemoEffects.Impact(z.A + Vector3.up * .85f, (z.B - z.A).normalized, kit.Primary, 1.5f);
                return;
            }
            if(signature==Signature.Sting)
            {
                if(z.Shape==FactoryShape.Lane) DemoEffects.PressStrike((z.A+z.B)*.5f,1.5f,true);
                else WorkshopVfx.PlayBossKitSkillVfx(BossSkillKind.TeslaArcFence,z.A,z.A,2.85f,kit);
                return;
            }
            float scale = Mathf.Clamp(z.Radius, 1.9f, 4.4f);
            WorkshopVfx.PlayBossKitSkillVfx(factoryKind, z.A, z.Shape == FactoryShape.Lane ? z.B : z.A, scale, kit);
        }
    }
}
