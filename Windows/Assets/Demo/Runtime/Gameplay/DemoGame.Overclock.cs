using UnityEngine;

namespace NightShift
{
    public enum RunModId
    {
        HighVoltageCharge = 0,
        OverloadFuel = 1,
        FlameScoop = 2,
        TwinHammer = 3,
        ChainArc = 4,
        ColdForge = 5,
        EmergencyRepair = 6,
        EmpDrop = 7
    }

    public readonly struct RunModCard
    {
        public readonly RunModId Id;
        public readonly int Tier; // 0 = Silver, 1 = Gold, 2 = Prismatic
        public readonly string Tag;
        public readonly string Title;
        public readonly string Summary;
        public readonly int NextRank;
        public readonly string Trade;
        public readonly bool Temporary;

        public RunModCard(RunModId id, int tier, string tag, string title, string summary, int nextRank,
            string trade = "", bool temporary = false)
        {
            Id = id;
            Tier = tier;
            Tag = tag;
            Title = title;
            Summary = summary;
            NextRank = nextRank;
            Trade = trade;
            Temporary = temporary;
        }
    }

    public sealed partial class DemoGame
    {
        private const float BaseForkliftDuration = 10f;
        private const float ComboWindowDuration = 4.2f;
        private const float DropTouchdownTime = 0.55f;
        private const float DropCompleteTime = 0.95f;
        private const float ForkliftCleaveCooldownMax = 1.25f;
        private const float ForkliftRocketCooldownMax = 5.2f;
        private static readonly int[] ModKillThresholds = { 16, 38, 68, 105 };
        private float modDraftCooldown;

        private float forkliftCharge;
        private float forkliftTime;
        private float forkliftDurability;
        private bool forkliftSummoned;
        private bool forkliftReadyNotified;
        private int killCombo;
        private float comboWindow;

        // Forklift 4 active weapons state
        private float forkliftVulcanCd;
        private float forkliftCleaveCd;
        private float forkliftRocketCd;
        private int vulcanBarrelIndex;

        // Synergy build counters
        private int orbitalHitCounter;
        private int stormHitCounter;
        private float shoulderMissileTimer;

        // Titanfall-style Forklift Airdrop sequence state
        private bool dropActive;
        private bool dropSlammed;
        private float dropAge;
        private Vector3 dropPos;
        private Quaternion dropRot;
        private GameObject dropBeaconObj;
        private Material dropReticleMat;
        private Material dropBeamMat;
        private float impactFlashAlpha;

        // Roguelike 3-choice mod state
        private int runTotalKills;
        private const int ModLimit = 3;
        private int stageKillDrafts, waveTwoKills;
        private bool floorDraftPending, waveDividend;
        private readonly int[] stageBoosts = new int[8];
        private readonly int[] runModRanks = new int[8];
        private readonly RunModCard[] activeDraft = new RunModCard[3];
        private readonly bool[] activeDraftRerolled = new bool[3];
        private bool hasActiveDraft;

        // Stage reinforcement wave director
        private int reinforcementWavesSpawned;
        private float reinforcementCooldown;
        private bool stageHadCombat;

        internal bool OverclockActive => forkliftTime > 0f;
        internal bool SeatLocked=>dropActive||ForkliftUltActive;
        internal bool ForkliftUltActive => forkliftTime > 0f;
        internal bool ForkliftDropping => dropActive;
        internal bool ForkliftSummonReady => !ForkliftUltActive && !dropActive && forkliftCharge >= 1f;
        internal float ForkliftMaxDuration => Mathf.Min(12,BaseForkliftDuration + ModRank(RunModId.OverloadFuel) + StageBoost(RunModId.OverloadFuel));
        internal float ForkliftMaxDurability => 320f + ModRank(RunModId.OverloadFuel) * 90f;
        internal float ForkliftDurabilityNormalized => ForkliftUltActive
            ? Mathf.Clamp01(forkliftDurability / Mathf.Max(1f, ForkliftMaxDurability))
            : 0f;

        internal float ForkliftCleaveReady => 1f - Mathf.Clamp01(forkliftCleaveCd / ForkliftCleaveCooldownMax);
        internal float ForkliftRocketReady => 1f - Mathf.Clamp01(forkliftRocketCd / ForkliftRocketCooldownMax);

        internal float OverclockNormalized => ForkliftUltActive
            ? Mathf.Clamp01(forkliftTime / Mathf.Max(1f, ForkliftMaxDuration))
            : Mathf.Clamp01(forkliftCharge);

        private int StageBoost(RunModId id) => stageBoosts[(int)id];
        private float StageDamageScale => 1f + StageBoost(RunModId.ChainArc) * .15f;
        internal float OverclockDamageMultiplier => StageDamageScale * (1f + ModRank(RunModId.ColdForge) * 0.18f) * (TacticalFrenzyActive ? 1.25f : 1f)
            * (HasPerk(GateUpgrade.Redline) && Heat.Normalized >= .5f ? 1.6f : 1f);
        internal float OverclockFireScale => Mathf.Pow(.88f, StageBoost(RunModId.ColdForge)) * Mathf.Pow(0.86f, ModRank(RunModId.ColdForge)) * (TacticalFrenzyActive ? 0.62f : 1f);
        internal float OverclockHeatScale => TacticalFrenzyActive ? 0f : Mathf.Max(0.35f, 1f - ModRank(RunModId.ColdForge) * 0.25f);
        internal float OverclockCooldownScale => (1f + .20f * StageBoost(RunModId.TwinHammer)) * (ForkliftUltActive ? 1.35f : 1f) * (1f + ModRank(RunModId.TwinHammer) * 0.25f) * (SynergyCount(IndustrialSynergy.Arc) >= 4 ? 1.45f : 1f);
        internal float ForkliftRamDamageMultiplier => StageDamageScale * (ForkliftUltActive ? 1.35f : 1f) * (1f + ModRank(RunModId.OverloadFuel) * 0.35f);
        internal float ForkliftDamageTakenScale => (ForkliftUltActive || dropActive) ? 0.95f : 1f;

        internal int ModRank(RunModId id) =>
            modSlots[4] == (int)id || modSlots[5] == (int)id ? 0 : runModRanks[(int)id];

        internal int TotalModsInstalled
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < runModRanks.Length; i++) sum += ModRank((RunModId)i);
                return sum;
            }
        }

        private void ResetOverclock()
        {
            // The entry ticket, never a stale world, restores a campaign build.
            // A side activity entered straight from chapter select must start clean.
            ResetCampaignRunMods();
            forkliftTime = 0f;
            forkliftDurability = 0f;
            forkliftSummoned = false;
            forkliftReadyNotified = false;
            forkliftVulcanCd = 0f;
            forkliftCleaveCd = 0f;
            forkliftRocketCd = 0f;
            vulcanBarrelIndex = 0;
            orbitalHitCounter = 0;
            stormHitCounter = 0;
            shoulderMissileTimer = 2.8f;
            killCombo = 0;
            comboWindow = 0f;
            dropActive = false;
            dropSlammed = false;
            dropAge = 0f;
            impactFlashAlpha = 0f;
            DestroyDropBeacon();
            runTotalKills = 0;
            stageKillDrafts = 0;
            waveTwoKills = missileShotCounter = 0;
            furnaceAuraTimer = 0;
            floorDraftPending = waveDividend = false;
            System.Array.Clear(stageBoosts, 0, stageBoosts.Length);
            hasActiveDraft = false;
            modDraftCooldown = 0f;
            reinforcementWavesSpawned = 0;
            reinforcementCooldown = 4.5f;
            stageHadCombat = false;
            ResetArenaSpice();
            ResetMegaHallAndPuzzle();
        }

        private void ResetCampaignRunMods()
        {
            olderPerk = newerPerk = GateUpgrade.None;
            insuranceSpent = hammerChain = false;
            recoveredFuel = 0;
            forkliftCharge = 0f;
            System.Array.Clear(runModRanks, 0, runModRanks.Length);
            for (int i = 0; i < modSlots.Length; i++) modSlots[i] = -1;
        }

        private void DestroyDropBeacon()
        {
            if (dropBeaconObj != null) { Object.Destroy(dropBeaconObj); dropBeaconObj = null; }
            if (dropReticleMat != null) { Object.Destroy(dropReticleMat); dropReticleMat = null; }
            if (dropBeamMat != null) { Object.Destroy(dropBeamMat); dropBeamMat = null; }
        }

        private void CreateDropBeacon(Vector3 at)
        {
            DestroyDropBeacon();
            dropBeaconObj = WorkshopVfx.CreateAirdropBeacon(at, out dropReticleMat, out dropBeamMat);
        }

        private void TickOverclock(float dt)
        {
            if (impactFlashAlpha > 0f)
                impactFlashAlpha = Mathf.Max(0f, impactFlashAlpha - Time.unscaledDeltaTime * 2.65f);
            if (modDraftCooldown > 0f && Playing && !hasActiveDraft)
                modDraftCooldown = Mathf.Max(0f, modDraftCooldown - dt);

            TickArenaSpice(dt);
            if (!roguelikeStageActive) TickCircuitPuzzle(dt);
            TickSynergies(dt);

            if (comboWindow > 0f)
            {
                comboWindow = Mathf.Max(0f, comboWindow - dt);
                if (comboWindow <= 0f) killCombo = 0;
            }

            forkliftVulcanCd = Mathf.Max(0f, forkliftVulcanCd - dt);
            forkliftCleaveCd = Mathf.Max(0f, forkliftCleaveCd - dt);
            forkliftRocketCd = Mathf.Max(0f, forkliftRocketCd - dt);

            if (dropActive)
            {
                TickForkliftAirdrop(dt);
                return;
            }

            if (TryOpenEarnedDraft()) return;

            // Synergy Build: On-foot shoulder homing missiles when EmpDrop/Missile mod is equipped!
            int missileRank = ModRank(RunModId.EmpDrop);
            if (!ForkliftUltActive && missileRank > 0 && Playing && Player != null && Enemies.Count > 0)
            {
                shoulderMissileTimer -= dt;
                if (shoulderMissileTimer <= 0f)
                {
                    shoulderMissileTimer = Mathf.Max(1.8f, 3.6f - missileRank * 0.55f);
                    LaunchRocketBarrage(Player.position + Vector3.up * 1.5f, Player.forward, 1 + missileRank, 48f * OverclockDamageMultiplier);
                }
            }

            if (ForkliftUltActive)
            {
                if(Time.frameCount%6==0&&DrivingLoader&&ReadMovement().sqrMagnitude>.1f)DemoEffects.Vent(Player.position-Player.forward*1.35f,Vector3.up);
                driveAge+=dt;forkliftTime=Mathf.Max(0,Mathf.Min(12-driveAge,forkliftTime-dt));
                if (forkliftTime <= 0f)
                {
                    EndForkliftSummon();
                }
            }
            else if (ForkliftSummonReady && CanReadInput && CommandPressed(ShiftControl.Summon))
            {
                TrySummonForklift();
            }

            TickStageReinforcements(dt);
        }

        // ==================== FORKLIFT 4 ACTIVE WEAPONS ====================

        /// <summary>Weapon 1 (LMB Hold): Active Twin Vulcan Autocannon aimed directly at cursor.</summary>
        internal bool TryFireForkliftVulcan(Vector3 pos, Vector3 aimPoint)
        {
            if (forkliftVulcanCd > 0f) return false;
            forkliftVulcanCd = 0.115f * OverclockFireScale;

            Vector3 dir = aimPoint - pos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.04f) dir = Player != null ? Player.forward : Vector3.forward;
            dir.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            float side = (vulcanBarrelIndex++ % 2 == 0) ? -0.62f : 0.62f;
            Vector3 muzzle = pos + Vector3.up * 1.55f + dir * 1.25f + right * side;

            int multishot = ModRank(RunModId.ColdForge);
            int shots = multishot > 0 ? 3 : 1;
            float dmg = 20f * ForkliftRamDamageMultiplier * (multishot > 0 ? 0.68f : 1f);

            Sound?.Play("hit_rivet", 0.42f);
            DemoEffects.Muzzle(muzzle, dir, DropHammerRig.Orange, 0.85f);
            cameraShake = Mathf.Max(cameraShake, 0.12f);

            // Each distinct enemy advances the on-hit chains once per burst. Pellet
            // damage stays independent. Local references avoid per-shot allocations.
            DemoEnemy first=null, second=null;
            for (int s = 0; s < shots; s++)
            {
                float spread = shots == 1 ? Random.Range(-1.8f, 1.8f) : Mathf.Lerp(-12f, 12f, s / (float)(shots - 1));
                Vector3 rayDir = Quaternion.Euler(0f, spread, 0f) * dir;
                var struck=FireVulcanRay(muzzle, rayDir, 18.5f, dmg,first,second);
                if(s==0)first=struck;
                if(s==1)second=struck;
            }
            return true;
        }

        private DemoEnemy FireVulcanRay(Vector3 muzzle, Vector3 dir, float range, float dmg,DemoEnemy first,DemoEnemy second)
        {
            // Clip only against walls beyond 1.4m so the forklift chassis/curbs never eat shots at point blank!
            Vector3 end = muzzle + dir * range;
            if (Physics.Raycast(muzzle + dir * 0.9f, dir, out RaycastHit wall, range - 0.9f, -1, QueryTriggerInteraction.Ignore))
            {
                end = wall.point;
            }

            DemoEnemy bestHit = null;
            float bestDist = (end - muzzle).magnitude;
            for (int i = 0; i < Enemies.Count; i++)
            {
                DemoEnemy e = Enemies[i];
                if (e == null || e.Body.IsDead || e.ForkControlled) continue;
                Vector3 toE = e.Center - muzzle;
                float proj = Vector3.Dot(toE, dir);
                if (proj < -0.35f || proj > bestDist + 0.6f) continue;
                Vector3 closest = muzzle + dir * Mathf.Max(0f, proj);
                Vector3 perp = e.Center - closest;
                perp.y = 0f;
                if (perp.magnitude <= e.HitRadius + 0.72f)
                {
                    bestDist = Mathf.Max(0.1f, proj);
                    bestHit = e;
                    end = closest;
                }
            }

            // Fire a real high-velocity 3D physical Forklift autocannon tracer shell (ZERO wavy Beam lines!)
            var shellProfile = new AttackProfile
            {
                Module = ModuleKind.Rivet,
                SourceName = "武装叉车机炮",
                Damage = 0f, // instant hitscan damage handled below for crisp feel
                ProjectileSpeed = 48f,
                Range = Mathf.Max(2.5f, (end - muzzle).magnitude),
                Radius = 0.22f,
                ProjectileCount = 1
            };
            DemoProjectile.Shoot(this, muzzle, dir, shellProfile, hostile: false);
            DemoEffects.Muzzle(muzzle, dir, new Color(0.18f, 0.90f, 1.00f), 1.15f);
            CheckShotHitBarrels(muzzle, end, dmg);
            CheckShotHitCircuitPylons(muzzle, end);

            if (bestHit != null)
            {
                DemoEffects.Impact(end, -dir, DropHammerRig.Orange, 0.9f);
                HitWithLoader(bestHit, GuardVehicleHit(bestHit,dmg), muzzle, false);
                AddStylePoints(1.6f);
                if(bestHit!=first && bestHit!=second)TriggerSynergyOnHit(bestHit, end, dmg);
            }
            return bestHit;
        }

        /// <summary>Weapon 2 (RMB Click): 180-deg Hydraulic Heavy Cleave Slam.</summary>
        internal bool TryFireForkliftCleave(Vector3 pos, Vector3 aimPoint)
        {
            if (forkliftCleaveCd > 0f) return false;
            forkliftCleaveCd = ForkliftCleaveCooldownMax;

            Vector3 dir = aimPoint - pos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.04f) dir = Player != null ? Player.forward : Vector3.forward;
            dir.Normalize();

            Vector3 center = pos + dir * 2.1f;
            float radius = 4.4f + (ModRank(RunModId.FlameScoop) + StageBoost(RunModId.FlameScoop)) * 0.6f;
            float dmg = 72f * ForkliftRamDamageMultiplier;

            WorkshopVfx.PlayDropHammerBlast(center, radius * 0.75f, ModRank(RunModId.FlameScoop) > 0);
            Sound?.Play("ram_contact", 0.92f);
            Sound?.Play("armor_pulse", 0.75f);
            cameraShake = Mathf.Max(cameraShake, 0.65f);
            AddStylePoints(8f);

            DamageBarrelsInRadius(center, radius, dmg);
            if (SynergyCount(IndustrialSynergy.Furnace) >= 2)
                TriggerFlameScoopBlast(center, true);
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                DemoEnemy e = Enemies[i];
                if (e == null || e.Body.IsDead || e.ForkControlled) continue;
                Vector3 delta = e.transform.position - pos;
                delta.y = 0f;
                float dist = delta.magnitude;
                if (dist <= radius + e.HitRadius && (dist < 1.6f || Vector3.Dot(delta.normalized, dir) > -0.15f))
                {
                    HitWithLoader(e, GuardVehicleHit(e,dmg), pos, false);
                    if (!e.Body.IsDead && e.Body.Role != EnemyRole.Boss)
                    {
                        e.PushFromMelee(dist > 0.05f ? delta / dist : dir, 9.5f);
                        e.Interrupt(1.0f);
                    }
                }
            }
            return true;
        }

        /// <summary>The card preview and the live volley share exactly the same count.</summary>
        internal bool TryFireForkliftRockets(Vector3 pos, Vector3 aimPoint)
        {
            if (forkliftRocketCd > 0f) return false;
            forkliftRocketCd = ForkliftRocketCooldownMax;

            Vector3 dir = aimPoint - pos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.04f) dir = Player != null ? Player.forward : Vector3.forward;
            dir.Normalize();

            int count = RocketCount(ModRank(RunModId.EmpDrop), SynergyCount(IndustrialSynergy.Missile));
            float dmg = 42f * ForkliftRamDamageMultiplier;
            LaunchRocketBarrage(pos + Vector3.up * 2.1f, dir, count, dmg);
            cameraShake = Mathf.Max(cameraShake, 0.48f);
            AddStylePoints(12f);
            return true;
        }

        /// <summary>Weapon 4 (Space Dash hook): triggers Orbital Mini-Hammer on dash if modded!</summary>
        internal void OnForkliftDashUsed(Vector3 pos, Vector3 dir)
        {
            StartDuelDodge(pos, true);
            if (ForkliftUltActive) DashPerk(pos, dir);
            AddStylePoints(4f);
            if (ModRank(RunModId.TwinHammer) > 0)
            {
                Vector3 strikePos = pos + dir * 3.8f;
                TriggerOrbitalMiniHammer(strikePos, 90f * ModRank(RunModId.TwinHammer));
            }
        }

        private void TriggerSynergyOnHit(DemoEnemy target, Vector3 at, float baseDamage)
        {
            // Synergy 1: Orbital Mini-Hammer every 6 hits
            int orbitalRank = ModRank(RunModId.TwinHammer);
            if (orbitalRank > 0)
            {
                orbitalHitCounter++;
                if (orbitalHitCounter >= 6)
                {
                    orbitalHitCounter = 0;
                    TriggerOrbitalMiniHammer(at, 52f * orbitalRank);
                }
            }

            // Synergy 2: High-Voltage Storm Thunderbolt every 4 hits (every 2 hits with Arc 4-piece!)
            int stormRank = ModRank(RunModId.ChainArc);
            if (stormRank > 0)
            {
                stormHitCounter++;
                int threshold = SynergyCount(IndustrialSynergy.Arc) >= 4 ? 2 : 4;
                if (stormHitCounter >= threshold)
                {
                    stormHitCounter = 0;
                    TriggerStormThunderbolt(at, 42f * stormRank);
                }
            }
        }

        private void TriggerOrbitalMiniHammer(Vector3 at, float dmg)
        {
            at.y = 0f;
            WorkshopVfx.PlayDropHammerBlast(at, 2.8f, false);
            Sound?.Play("ram_contact", 0.72f);
            cameraShake = Mathf.Max(cameraShake, 0.45f);
            DamageBarrelsInRadius(at, 3.2f, dmg);
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                DemoEnemy e = Enemies[i];
                if (e == null || e.Body.IsDead) continue;
                Vector3 d = e.transform.position - at;
                d.y = 0f;
                if (d.magnitude <= 3.2f) HitWithLoader(e, GuardVehicleHit(e,dmg), at, false);
            }
        }

        private void TriggerStormThunderbolt(Vector3 at, float dmg)
        {
            at.y = 0f;
            WorkshopVfx.PlayEmpSeismicWave(at, 3.4f);
            Sound?.Play("armor_pulse", 0.68f);
            DamageBarrelsInRadius(at, 3.6f, dmg);
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                DemoEnemy e = Enemies[i];
                if (e == null || e.Body.IsDead) continue;
                Vector3 d = e.transform.position - at;
                d.y = 0f;
                if (d.magnitude <= 3.8f)
                {
                    HitWithLoader(e, GuardVehicleHit(e,dmg), at, false);
                    if (!e.Body.IsDead && e.Body.Role != EnemyRole.Boss) e.Interrupt(0.75f);
                }
            }
        }

        // ==================== TITANFALL FORKLIFT AIRDROP ====================

        private void TickForkliftAirdrop(float dt)
        {
            dropAge = SkipFilm ? DropCompleteTime : dropAge + Time.unscaledDeltaTime;

            if (dropAge < DropTouchdownTime)
            {
                float t = Mathf.Clamp01((dropAge-.18f) / (DropTouchdownTime-.18f));
                float height = 19f * (1f - t * t * t);
                loader?.SetDropPose(dropPos, dropRot, height, 1f + 0.14f * t);
                cameraShake = Mathf.Max(cameraShake, Mathf.Lerp(0.45f, 1.05f, t * t));
                if(t>.38f)foreach(int side in new[]{-1,1}){
                    var at=dropPos+dropRot*new Vector3(side*.9f,height+.35f,-1.1f);
                    if(PressRun){FluxFX.Edge(at,at+Vector3.up*4,.12f);continue;}
                    DemoEffects.Vent(at,Vector3.up);var flow=ForgeFlight.Line(2,Color.white,.052f,.084f);flow.SetPosition(0,at);flow.SetPosition(1,at+Vector3.up*4);
                    DemoEffects.MetalContact(at,Vector3.up,false);
                }
                if (dropReticleMat != null) dropReticleMat.SetFloat("_Progress", t);
                if (dropBeamMat != null) dropBeamMat.SetFloat("_Progress", t * 0.35f);
                return;
            }

            if (!dropSlammed)
            {
                dropSlammed = true;
                ExecuteForkliftTouchdownSlam();
            }

            float settleT = Mathf.Clamp01((dropAge - DropTouchdownTime) / (DropCompleteTime - DropTouchdownTime));
            Player.position=Vector3.Lerp(boardFrom,dropPos,settleT)+Vector3.up*(Mathf.Sin(settleT*Mathf.PI)*1.45f);
            float squash = 1f - 0.18f * Mathf.Sin(settleT * Mathf.PI) * (1f - settleT * 0.5f);
            loader?.SetDropPose(dropPos, dropRot, 0f, squash);
            if(settleT>.13f)foreach(int side in new[]{-1,1}){
                var tip=dropPos+dropRot*new Vector3(side*.58f,.31f,1.23f);
                if(PressRun){FluxFX.Edge(tip,tip+dropRot*Vector3.forward*1.47f,.13f);continue;}
                var rail=ForgeFlight.Line(2,new Color(4,1.7f,.08f),.084f,.044f);
                rail.SetPosition(0,tip);rail.SetPosition(1,tip+dropRot*Vector3.forward*1.47f);
            }
            if (dropReticleMat != null) dropReticleMat.SetFloat("_Intensity", Mathf.Lerp(2.6f, 0f, settleT));
            if (dropBeamMat != null) dropBeamMat.SetFloat("_Progress", Mathf.Lerp(0.35f, 1f, settleT));

            if (dropAge >= DropCompleteTime)
            {
                dropActive = false;
                DestroyDropBeacon();
                loader?.SetDropPose(dropPos, dropRot, 0f, 1f);
                if (loader != null && !loader.Mounted)
                {
                    loader.Board();
                }
                driveAge=0;forkliftTime = ForkliftMaxDuration;
                forkliftDurability = ForkliftMaxDurability;
                recoveredFuel = 0;
                if (HasPerk(GateUpgrade.HotLanding)) frenzyBoostTime += 6f;
                forkliftVulcanCd = 0f;
                forkliftCleaveCd = 0f;
                forkliftRocketCd = 0f;

                int repairRank = ModRank(RunModId.EmergencyRepair) + StageBoost(RunModId.EmergencyRepair);
                if (repairRank > 0)
                {
                    health = Mathf.Min(100f, health + repairRank * 15f);
                }

                BattleNote("叉车就位");
            }
        }

        private void ExecuteForkliftTouchdownSlam()
        {
            FluxFX.Landing=PressRun;
            try { RenderAndResolveLanding(); }
            finally { FluxFX.Landing=false; }
        }
        private void RenderAndResolveLanding()
        {
            float shockRadius = 7f + ModRank(RunModId.EmpDrop) * 1.4f;
            float shockDamage = 135f + ModRank(RunModId.OverloadFuel) * 45f;

            freezeUntil = Time.unscaledTime + .08f;Sound.Iron("slam",1);if(PressRun)FluxFX.Blast(dropPos,shockRadius);else ForgeFlight.Blast(dropPos,shockRadius);
            cameraShake = 2.40f;
            impactFlashAlpha = .21f;
            combatCamera?.TitanfallImpact(dropPos, Time.unscaledTime);
            Sound?.Play("ram_contact", 1f);
            Sound?.DuckImpact();
            Sound?.Play("forklift_gear", 1f);
            Sound?.Play("armor_pulse", 0.95f);
            AddStylePoints(18f);

            if(!PressRun)WorkshopVfx.PlayForkliftTouchdown(dropPos, shockRadius * 1.15f, ModRank(RunModId.ChainArc) > 0, PressRun);
            if(!PressRun)WorkshopVfx.PlayDropHammerBlast(dropPos, shockRadius * 0.92f, true);
            if(!PressRun)FoundryFx.Hammer(dropPos, shockRadius, true);
            else FluxFX.Weld(dropPos+Vector3.up*.54f);
            DamageBarrelsInRadius(dropPos, shockRadius, shockDamage);
            OnForkliftDropSynergy(dropPos);

            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                DemoEnemy enemy = Enemies[i];
                if (enemy == null || enemy.Body.IsDead) continue;
                Vector3 delta = enemy.transform.position - dropPos;
                delta.y = 0f;
                float dist = delta.magnitude;
                if (dist <= shockRadius)
                {
                    if(enemy.Body.Role!=EnemyRole.Boss){
                        enemy.ShockCouplings(dropPos);
                        if(enemy.Elite==EliteVariant.None)enemy.LaunchVisual(delta.normalized);
                    }
                    var wreck=enemy.Elite==EliteVariant.None&&enemy.Body.Role!=EnemyRole.Boss?enemy.GetComponentInChildren<SkinnedMeshRenderer>():null;
                    HitWithLoader(enemy, shockDamage, dropPos, false);
                    if(wreck&&enemy.Body.IsDead)ForgeFlight.Wreck(wreck,delta.normalized);
                    if (!enemy.Body.IsDead && enemy.Body.Role != EnemyRole.Boss)
                    {
                        Vector3 push = dist > 0.05f ? delta / dist : Vector3.forward;
                        enemy.PushFromMelee(push, 9.5f);
                        enemy.Interrupt(1.4f);
                    }
                }
            }
        }

        internal void AddForkliftCharge(float baseGain)
        {
            if (ForkliftUltActive || dropActive || baseGain <= 0f) return;
            float mult = (1f + (ModRank(RunModId.HighVoltageCharge) + StageBoost(RunModId.HighVoltageCharge)) * .35f) * (SynergyCount(IndustrialSynergy.Heavy) >= 4 ? 1.40f : 1f);
            forkliftCharge = Mathf.Clamp01(forkliftCharge + baseGain * mult);
            if (forkliftCharge >= 1f && !forkliftReadyNotified)
            {
                forkliftReadyNotified = true;
                Sound?.Play("ram_windup", 0.92f);
                BattleNote(TouchControls.Active ? "点亮起的叉车" : settings.Bindings.Format("按 {Summon} 召唤叉车"), 2.6f);
            }
        }

        // A driver fits closer to a barrier than a loaded cab. Only slide the drop within walking reach.
        private bool FindDropSite(out Vector3 site)
        {
            var from = Player.position;
            site = from;
            if(PressRun&&link02!=null){
                // A dismounted operator boards across the clearance gap. Do not move parked tools.
                for(int i=0;i<24;i++){
                    Vector3 v=Quaternion.Euler(0,30*(i%12),0)*Player.forward*(i<12?3.45f:4.6f);
                    var p=MoveBody(from,v,.86f,SortingGate.FootClearance);
                    if(link02.ClearCab(from))break;
                    if(link02.ClearCab(p)&&!Physics.Linecast(PlayerCenter,p+Vector3.up,-1,QueryTriggerInteraction.Ignore)
                       &&!Physics.CheckSphere(p+Vector3.up*.7f,.86f,-1,QueryTriggerInteraction.Ignore)){
                        site=p;return true;
                    }
                }
            }
            for (int i = 0; i <= 24; i++)
            {
                if (i > 0)
                {
                    float angle = (i-1) * Mathf.PI / 6f;
                    var offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (i <= 12 ? .72f : 1.45f);
                    site = MoveBody(from, offset, .36f, SortingGate.FootClearance);
                }
                if ((!PressRun||link02==null||link02.ClearCab(site))&&!Physics.CheckSphere(site + Vector3.up*.7f, .86f, -1, QueryTriggerInteraction.Ignore))
                    return true;
            }
            return false;
        }

        internal bool TrySummonForklift()
        {
            if (DrivingLoader || Arrival02>=0 || Shutdown02>0 || !Playing || !ForkliftSummonReady || Player == null || CraneAiming || Reeling || pulling)
                return false;

            if (!FindDropSite(out dropPos))
            {
                BattleNote("到空地上召唤叉车");
                return false;
            }
            forkliftCharge = 0f;
            forkliftReadyNotified = false;
            StopShell();salvageCore=null;link02?.Leave(true);
            summonInput = TouchControls.Active ? "touch-summon" : CommandPressed(ShiftControl.Summon) ? settings.Bindings.Format("{Summon}") : "button";
            Sound.Iron("hook",1);Sound.Engine(true);boardFrom=Player.position;
            dropActive = true;
            dropSlammed = false;
            dropAge = 0f;
            dropRot = Player.rotation;
            invulnerable = Mathf.Max(invulnerable, DropCompleteTime + 0.7f);

            if (loader == null)
            {
                loader = new PlayerLoader(this, dropPos + Vector3.up * 19f, false, LoaderFit.Burst, true);
                forkliftSummoned = true;
            }
            else
            {
                forkliftSummoned = false;
                
            }
            loader.SetDropPose(dropPos, dropRot, 19f, 1f);

            if(!PressRun)CreateDropBeacon(dropPos);
            Sound?.Play("ram_windup", 1f);
            Sound?.Play("crane_lock", 0.75f);
            cameraShake = Mathf.Max(cameraShake, 0.35f);
            BattleNote("叉车空降", .85f);
            return true;
        }

        internal bool AbsorbDamageWithForklift(float dmg, Vector3 from)
        {
            if (dropActive) return true; // Invulnerable during orbital drop slam!
            if (!ForkliftUltActive) return UseInsurance(dmg);
            forkliftDurability = Mathf.Max(0f, forkliftDurability - dmg*.12f);
            invulnerable = 0.25f;
            cameraShake = Mathf.Max(cameraShake, 0.32f);
            Vector3 hitPos = loader != null ? loader.Position + Vector3.up * 1.1f : PlayerCenter;
            DemoEffects.Impact(hitPos, (hitPos - from).normalized, Energy, 0.85f);
            Sound?.Play("shield", 0.72f);
            return true;
        }

        private void EndForkliftSummon(string reason = null)
        {
            Sound.Engine(false);Vector3 ejectPos = loader != null ? loader.Position : (Player != null ? Player.position : Vector3.zero);
            WorkshopVfx.PlayForkliftTouchdown(ejectPos, 4.2f, false);
            Sound?.Play("ram_contact", 0.85f);
            cameraShake = Mathf.Max(cameraShake, 0.7f);
            invulnerable = Mathf.Max(invulnerable, .8f);
            ejectAge=.32f;

            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                DemoEnemy enemy = Enemies[i];
                if (enemy == null || enemy.Body.IsDead) continue;
                Vector3 delta = enemy.transform.position - ejectPos;
                delta.y = 0f;
                if (delta.magnitude <= 4.5f)
                {
                    HitWithLoader(enemy, 75f, ejectPos, false);
                }
            }

            if (loader != null)
            {
                if (forkliftSummoned)
                {
                    loader.RetireSummoned();
                    loader = null;
                }
                else if (loader.Mounted)
                {
                    loader.Dismount(true);
                }
            }
            forkliftSummoned = false;
            forkliftCharge = 0f;
            forkliftDurability = 0f;
            forkliftReadyNotified = false;
            ShowHint(reason ?? "燃料耗尽", 2.8f);
        }

        private void TickStageReinforcements(float dt)
        {
            if (roguelikeStageActive || defense != null || recovery != null || Player == null) return;
            if (YardOrder != null && YardOrder.Ready) return;
            if (expansion != null && expansion.Ready) return;

            int alive = 0;
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i] != null && !Enemies[i].Body.IsDead) alive++;
            }

            if (alive > 0) stageHadCombat = true;
            if (!stageHadCombat || reinforcementWavesSpawned >= 9) return;

            if (reinforcementCooldown > 0f)
            {
                reinforcementCooldown -= dt;
                return;
            }

            if (alive <= 6 && runTotalKills >= 2 && runTotalKills < 96)
            {
                SpawnReinforcementSquad(reinforcementWavesSpawned + 1);
                reinforcementWavesSpawned++;
                reinforcementCooldown = 4.2f;
            }
        }

        private void SpawnReinforcementSquad(int waveNumber)
        {
            int count = Mathf.Min(13, 7 + waveNumber);
            EnemyRole[] roles = waveNumber % 3 == 1
                ? new[] { EnemyRole.Chaser, EnemyRole.Dasher, EnemyRole.Gunner, EnemyRole.Chaser, EnemyRole.Shield, EnemyRole.Dasher, EnemyRole.Gunner, EnemyRole.Repair }
                : waveNumber % 3 == 2
                    ? new[] { EnemyRole.Shield, EnemyRole.Gunner, EnemyRole.Carrier, EnemyRole.Chaser, EnemyRole.Dasher, EnemyRole.Shield, EnemyRole.Repair, EnemyRole.Gunner }
                    : new[] { EnemyRole.Carrier, EnemyRole.Shield, EnemyRole.Dasher, EnemyRole.Gunner, EnemyRole.Chaser, EnemyRole.Carrier, EnemyRole.Repair, EnemyRole.Shield, EnemyRole.Dasher };

            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                float angle = (i * (360f / count) + Random.Range(-16f, 16f)) * Mathf.Deg2Rad;
                float dist = Random.Range(15.5f, 24.5f);
                Vector3 candidate = Player.position + new Vector3(Mathf.Sin(angle) * dist, 0f, Mathf.Cos(angle) * dist);
                Vector3 safePos = MoveBody(Player.position, candidate - Player.position, 0.55f, 0.1f);
                if ((safePos - Player.position).sqrMagnitude < 120f) continue;

                Spawn(roles[i % roles.Length], safePos);
                DemoEffects.Beam(safePos + Vector3.up * 12f, safePos + Vector3.up * 0.2f, DropHammerRig.Orange, 0.35f);
                DemoEffects.Explosion(safePos + Vector3.up * 0.3f, 1.4f, DropHammerRig.Orange);
                spawned++;
            }

            if (spawned > 0)
            {
                Sound?.Play("crane_lock", 0.78f);
                ShowHint($"警报：第 {waveNumber} 波重装机群（{spawned} 台）从四周合围！", 2.8f);
            }
        }

        private void RecordOverclockKill(DemoEnemy enemy, ModuleKind? source)
        {
            killCombo++;
            comboWindow = ComboWindowDuration;
            runTotalKills++;
            if (roguelikeStageActive && roguelikeWave == 2) waveTwoKills++;
            KillPerk(enemy);
            AddStylePoints(8.5f + Mathf.Min(6f, killCombo * 1.2f));
            MaybeSpawnTacticalCore(enemy);
            OnEnemyKilledSynergy(enemy);

            if (!ForkliftUltActive && !dropActive)
            {
                bool heavy = enemy != null && (enemy.IsForklift || enemy.Body.Role == EnemyRole.Shield ||
                    enemy.Body.Role == EnemyRole.Carrier || enemy.Body.Role == EnemyRole.Boss);
                // Short opening waves still earn one call. Later waves use regular charge.
                float gain = heavy ? .07f : .032f;
                if ((approach != null || lineA != null) && roguelikeWave == 1)
                    gain = Mathf.Max(gain, 1f / FirstWaveKillQuota);
                AddForkliftCharge(gain);
            }
        }

        internal void OnCraneImpactHit(int hits)
        {
            if (hits <= 0) return;
            if (hits >= 2 && HasPerk(GateUpgrade.QuickHoist))
                CraneCooldown = Mathf.Max(0, CraneCooldown - 4f);
            if (hotCast && HasPerk(GateUpgrade.HotHammer))
                LaunchRocketBarrage(PlayerCenter + Vector3.up, CraneTarget - PlayerCenter, 3, 58);
            AddStylePoints(hits * 6f);
            if (!ForkliftUltActive && !dropActive)
            {
                AddForkliftCharge(0.03f);
            }
        }

        internal void OnWeaponDamageDealt(DemoEnemy primary, float dealt, ModuleKind? source)
        {
            if (dealt <= 0f) return;
            AddStylePoints(dealt * 0.045f);
            if (!ForkliftUltActive && !dropActive && source.HasValue)
            {
                AddForkliftCharge(dealt * 0.0003f);
            }
            if (source.HasValue && primary != null && !primary.Body.IsDead)
            {
                TriggerSynergyOnHit(primary, primary.Center, dealt);
            }
        }

        internal void PulseOverclockFromBowling()
        {
            AddStylePoints(10f);
            if (!ForkliftUltActive&&!dropActive)
            {
                AddForkliftCharge(0.05f);
            }
            if (ModRank(RunModId.FlameScoop) > 0 && loader != null)
            {
                TriggerFlameScoopBlast(loader.Position + Vector3.up * 0.5f);
            }
        }

        internal void TriggerFlameScoopBlast(Vector3 at, bool cleave = false)
        {
            int rank = Mathf.Max(cleave ? 1 : 0, ModRank(RunModId.FlameScoop));
            if (rank <= 0) return;
            float radius = 3.5f + rank * 0.8f;
            float dmg = 60f * rank;
            WorkshopVfx.PlayDropHammerBlast(at, radius * 0.78f, false);
            DamageBarrelsInRadius(at, radius, dmg);
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                DemoEnemy enemy = Enemies[i];
                if (enemy == null || enemy.Body.IsDead || enemy.ForkControlled) continue;
                Vector3 delta = enemy.transform.position - at;
                delta.y = 0f;
                if (delta.magnitude <= radius)
                {
                    HitWithLoader(enemy, GuardVehicleHit(enemy,dmg), at, false);
                }
            }
        }

        private int WaveDividendKills => (Mathf.Min(18, 10 + roguelikeStageNumber / 3) + 1) / 2;
        private int FirstWaveKillQuota => roguelikeStageNumber == 2 ? 5 :
            roguelikeStageNumber == 1 || roguelikeStageNumber == 12 ? 6 : Mathf.Min(14, 8 + roguelikeStageNumber / 4);

        private int NextModKillThreshold()
        {
            if (roguelikeStageActive)
            {
                return stageKillDrafts > 0 || roguelikeWave >= 3 ? -1 : FirstWaveKillQuota;
            }
            if (stageKillDrafts < ModKillThresholds.Length)
                return ModKillThresholds[stageKillDrafts];
            return ModKillThresholds[ModKillThresholds.Length - 1] + (stageKillDrafts - ModKillThresholds.Length + 1) * 35;
        }

        // Finishing the optional station is the only source of a second draft.
        internal void AwardFloorDraft()
        {
            if (roguelikeStageActive && roguelikeWave < 3) floorDraftPending = true;
        }

        private bool TryOpenEarnedDraft()
        {
            if(PressRun)return TryPressDraft();
            if (!Playing || hasActiveDraft || modDraftCooldown > 0f || bossBannerTimer > 0f ||
                CraneAiming || CraneInFlight || Reeling || pulling) return false;
            if (roguelikeStageActive)
            {
                if (roguelikeWave >= 4 || stageBossBody?.IsDead == true) return false;
                if (!waveDividend && roguelikeWave >= 2 && waveTwoKills >= WaveDividendKills)
                    PayWaveDividend();
                if (roguelikeWave >= 3) return false;
                if (floorDraftPending)
                {
                    floorDraftPending = false;
                    BeginDraft(false, 79);
                    return true;
                }
            }
            int threshold = NextModKillThreshold();
            if (threshold < 0 || (runTotalKills < threshold && !(roguelikeStageActive && roguelikeWave == 2)) ||
                (!roguelikeStageActive && elapsed < 14f)) return false;
            stageKillDrafts++;
            OpenRunModDraft(roguelikeStageActive && floorDanger);
            return true;
        }

        private void WriteOverclockHud()
        {
            state.Overclock = OverclockNormalized;
            state.OverclockActive = ForkliftUltActive;
            state.ForkliftDurability = ForkliftDurabilityNormalized;
            state.ForkliftDurabilityValue = Mathf.CeilToInt(forkliftDurability);
            state.ForkliftDurabilityMax = Mathf.CeilToInt(ForkliftMaxDurability);
            state.ForkliftSummonReady = ForkliftSummonReady;
            state.OverclockSeconds = forkliftTime;
            state.KillCombo = killCombo;
            state.RunModDraft = hasActiveDraft ? activeDraft : null;
            state.RunModRerolled = hasActiveDraft ? activeDraftRerolled : null;
            state.ModSlots = hasActiveDraft ? slotLabels : null;
            state.ModSwap = swapSlot;
            state.ModRare = hasActiveDraft && draftRare;
            int threshold = NextModKillThreshold();
            state.NextModKillsRemaining = threshold < 0 ? -1 : Mathf.Max(0, threshold - runTotalKills);
            state.TotalModsInstalled = TotalModsInstalled;
            state.ForkliftCleaveReady = ForkliftCleaveReady;
            state.ForkliftRocketReady = ForkliftRocketReady;
            state.StyleLetter = StyleLetter;
            state.StyleTier = StyleTier;
            state.StyleNormalized = StyleNormalized;
            state.TacticalFrenzyActive = TacticalFrenzyActive;
            state.ImpactFlashAlpha = impactFlashAlpha * settings.Shake;
            state.BossPhaseIndex = bossPhaseThreeTriggered ? 3 : (bossPhaseTwoTriggered ? 2 : 1);
            state.BossFormLabel = bossPhaseThreeTriggered ? "最终形态 · 核心失控"
                : (bossPhaseTwoTriggered ? "第二形态 · 熔炉过载" : "第一形态 · 重装压制");
            state.BossBannerTitle = bossBannerTimer > 0f ? bossBannerTitle : "";
            state.BossBannerSub = bossBannerTimer > 0f ? bossBannerSub : "";
            state.BossBannerAlpha = bossBannerTimer > 0f
                ? Mathf.Clamp01(Mathf.Min((3.2f - bossBannerTimer) / 0.25f, bossBannerTimer / 0.45f))
                : 0f;
            WriteSynergyAndPuzzleHud();
        }
    }
}
