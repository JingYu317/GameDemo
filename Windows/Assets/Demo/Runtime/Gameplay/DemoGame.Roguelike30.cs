using UnityEngine;

namespace NightShift
{
    // Authored approaches and open-floor waves share the same boss, save and result flow.
    public sealed partial class DemoGame
    {
        private bool roguelikeStageActive;
        private int roguelikeStageNumber;
        private int roguelikeWave; // 1 = Wave 1, 2 = Wave 2, 3 = Boss Fight, 4 = Victory Delay
        private float roguelikeWaveDelay;
        private DemoEnemy roguelikeStageBoss;
        // Death animations may destroy the scene object before the next director tick.
        private EnemyArmor stageBossBody;
        private Approach approach;
        private int peakThreat;
        private bool linePrimed, lineSpent;
        private int flankSize, flankRemaining;
        private float flankAge;
        private DemoEnemy flankLead;

        // An optional job can cut the power before deployment, or overload attackers already out.
        private void CutFlank()
        {
            if(roguelikeWave!=2 || flankSize==0)return;
            if(flankRemaining>0)
            {
                flankRemaining=0;
                Sound?.Play("armor_pulse",.64f);
            }
            else if(flankLead!=null && !flankLead.Body.IsDead)
            {
                Vector3 point=flankLead.transform.position;
                WorkshopVfx.PlayEmpSeismicWave(point,5.5f);
                foreach(var e in Enemies)
                    if(e!=null && !e.Body.IsDead && !e.ForkControlled && e.Body.Role!=EnemyRole.Boss &&
                        (e.transform.position-point).sqrMagnitude<=30.25f) e.Interrupt(2.2f);
            }
            flankSize=0;
            flankLead=null;
        }

        private bool DeployFlank(int alive)
        {
            if(flankRemaining<=0 || roguelikeWave!=2)return false;
            // Never wait for an empty yard. Keep the fighting population below the starting pack.
            if(alive>2 && (waveTwoKills<WaveDividendKills || flankAge<5.5f)) return false;
            int count=flankRemaining;
            flankRemaining=0;
            // Keep the final approach clear on long fights or for players close to defeat.
            if(flankAge>38f || health<=22f || (linePrimed && alive<=4))return false;
            int stage=roguelikeStageNumber;
            string group=stage switch {
                4 or 11 or 18 or 25=>"agaah", // arc flank
                5 or 13 or 17 or 26=>"srgsc", // escort
                6 or 15 or 22 or 30=>"hdhcd", // split pursuit
                7 or 14 or 21 or 28=>"kskgc", // slow wedge
                8 or 12 or 19 or 24=>"dhgad", // skirmishers
                9 or 16 or 23 or 27=>"mcsdg",
                _=>"gshka"
            };
            float bearing=PlantFor(stage).Bearing*Mathf.Deg2Rad;
            float sign=(stage&1)==0?1:-1;
            bool split=group[0]=='h' || group[0]=='d';
            for(int i=0;i<count;i++)
            {
                float side=split && (i&1)==1 ? -sign:sign;
                float angle=bearing+side*(1.22f+i*.28f);
                var unit=SpawnOnRing(PlantRole(group[i]),angle,13.8f+2.6f*(i%2));
                if(unit==null)continue;
                if(flankLead==null)flankLead=unit;
                unit.Interrupt(.64f+.09f*i);
                DemoEffects.CoolingDischarge(unit.Center,unit.transform.right);
            }
            if(flankLead==null)return false;
            Sound?.Play("crane_lock",.64f);
            return true;
        }

        // A successful plant operation carries into the second wave. Killing mobs by itself cannot prime it.
        private void PrimeLine()
        {
            if (roguelikeWave > 2 || linePrimed) return;
            linePrimed = true;
            BattleNote("机关就绪 · 第二波剩四台时放电", 2.2f);
        }

        private static int Threat(DemoEnemy unit)
        {
            if (unit.Elite != EliteVariant.None) return 5;
            return unit.Body.Role switch
            {
                EnemyRole.Carrier or EnemyRole.Shield => 3,
                EnemyRole.Chaser or EnemyRole.CableHound => 1,
                _ => 2
            };
        }

        private bool WaveBroken()
        {
            int alive = 0, pressure = 0;
            bool close = false, elite = false;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e == null || e.Body.IsDead) continue;
                alive++;
                pressure += Threat(e);
                elite |= e.Elite != EliteVariant.None;
                close |= (e.transform.position - Player.position).sqrMagnitude < 100f;
            }
            if(DeployFlank(alive))return false;
            peakThreat = Mathf.Max(pressure, peakThreat);
            if (elite || (floorEvent?.EliteLeft ?? 0) > 0) return false;
            if (alive == 0) return true;

            // Only discharge against the last regular units. Never bypass optional elites or a boss.
            if (roguelikeWave == 2 && linePrimed && !lineSpent && alive <= 4 && waveTwoKills >= WaveDividendKills)
            {
                lineSpent = true;
                Sound.Play("armor_pulse", .86f);
                BattleNote("连锁放电", 1.1f);
                for (int i = Enemies.Count - 1; i >= 0; i--)
                {
                    var e = Enemies[i];
                    if (e == null || e.Body.IsDead || e.ForkControlled) continue;
                    WorkshopVfx.PlayEmpSeismicWave(e.transform.position, 2.1f);
                    if (e.ReceiveHit(260f, e.Center).Killed) RegisterDeath(e, null);
                    else e.Interrupt(2f);
                }
                return false;
            }
            // Stragglers remain in the fight. The director doesn't wait for the player to cross the hall.
            return !close && alive <= 2 && pressure * 4 <= peakThreat;
        }

        private void ResetRoguelikeStage()
        { ClearShell();ResetPress();
            EndSideJob();
            floorEvent?.Release();
            floorEvent = null;
            floorDanger = false;
            lineA = null;
            approach = null;
            peakThreat = 0;
            flankSize=flankRemaining=0;
            flankAge=0;
            flankLead=null;
            linePrimed = lineSpent = false;
            works = null;
            stageBossBody = null;
            ResetBattleFeedback();
            roguelikeStageActive = false;
            roguelikeStageNumber = 1;
            roguelikeWave = 0;
            roguelikeWaveDelay = 0f;
            roguelikeStageBoss = null;
        }

        private void StartRoguelikeStage(ShiftLeg leg, ShiftTicket ticket = null)
        {
            railEntry = null;
            ResetWorld();
            shiftLeg = leg;
            int stageNum = Mathf.Clamp(ShiftRoute.Number(leg), 1, 30);
            CampaignMachineModel.ActiveStageNumber = stageNum;

            // The campaign hall replaces the legacy yard and its collisions.
            if (baseYard != null) baseYard.SetActive(false);
            if (yardLift != null) yardLift.SetActive(false);
            if (trialGate != null) trialGate.SetActive(false);

            
            Player.position = Vector3.zero;
            loader = null; // Each stage starts on foot.

            if (ticket != null) UnpackGear(ticket);
            else EquipReadyGear();

            roguelikeStageActive = true;
            roguelikeStageNumber = stageNum;
            roguelikeWave = 1;
            roguelikeWaveDelay = 0f;
            roguelikeStageBoss = null;

            lineA=new SortLine(this);
            if(stageNum==2)link02=new MachineLink(this);
            if(stageNum!=2&&stageNum>1&&!SortLine.Pilot(stageNum)){
                approach=Approach.Create(this,stageNum);
                if(approach==null)works=new FactoryWorks(this,stageNum);
            }
            yardNavigation = new ShiftNavigation(stageNum==2);
            Physics.SyncTransforms();
            RefreshYardNavigation();
            PlaceCombatCamera();
            BeginBattleFeedback(ticket);
            SetScreen("hud");
            BeginReel(stageNum);
            Sound.Play("dispatch_launch", 0.78f);

            lineA.Pack(0,1);
            UpdateHud();
        }

        private void SpawnRoguelikeWave(int waveIndex)
        {
            peakThreat = 0;
            int count = waveIndex == 1
                ? Mathf.Min(14, 8 + roguelikeStageNumber / 4)
                : Mathf.Min(18, 10 + roguelikeStageNumber / 3);

            if(waveIndex==2)
            {
                flankAge=0;
                flankLead=null;
                flankSize=flankRemaining=roguelikeStageNumber<4 ? 0 : roguelikeStageNumber<11 ? 3 : roguelikeStageNumber<21 ? 4 : 5;
                // Redistribute the first pack. The final district gets two additional units at most.
                count-=flankSize-(roguelikeStageNumber>=21?2:roguelikeStageNumber>=11?1:0);
            }
            var plan = PlantFor(roguelikeStageNumber);
            string squad = waveIndex == 1 ? plan.Front : plan.Rear;
            // Independent seed. A retry retains approach bearings even if the VFX used random numbers.
            var rng = new System.Random(unchecked(shiftSeed ^ (roguelikeStageNumber * 7907 + waveIndex * 113)));
            float heading = plan.Bearing * Mathf.Deg2Rad + (waveIndex == 1 ? 0 : Mathf.PI*.83f);
            int rays = plan.Flanks;
            for (int i = 0; i < count; i++)
            {
                int wing = i % rays;
                float arc = (float)(rng.NextDouble() - .5) * (rays == 1 ? 1.94f : 1.26f);
                float angle = heading + Mathf.PI*2f*wing/rays + arc;
                var role = PlantRole(squad[i % squad.Length]);
                float dist = (role == EnemyRole.Carrier || role == EnemyRole.Gunner ? 16.4f : 12.9f) + 6.1f * (float)rng.NextDouble();
                var variant = floorDanger && waveIndex == 2 && i < 2
                    ? (i == 0 ? EliteVariant.Breacher : EliteVariant.Capacitor) : EliteVariant.None;
                SpawnOnRing(role, angle, dist, variant);
            }
            Sound?.Play("crane_lock", 0.75f);
            if (waveIndex == 2) StartSideJob();
        }

        private void SpawnRoguelikeBoss()
        {
            float ang = PlantFor(roguelikeStageNumber).Bearing * Mathf.Deg2Rad;
            roguelikeStageBoss = lineA!=null ? Spawn(EnemyRole.Boss,lineA.plan.ox.Point) : SpawnOnRing(EnemyRole.Boss,ang,14.5f);
            if (roguelikeStageBoss == null) return; // retry on the next director tick
            stageBossBody = roguelikeStageBoss.Body;
            var bearing = roguelikeStageBoss.transform.position - Player.position;
            ang = Mathf.Atan2(bearing.x,bearing.z);
            int escortCount = roguelikeStageNumber % 10 == 0 ? 3 : roguelikeStageNumber % 5 == 0 ? 2 : 0;
            if(PlantFor(roguelikeStageNumber).Kind==Fixture.Collect)escortCount=3;
            for (int i=0; i<escortCount; i++)
                Spawn(PlantRole(PlantFor(roguelikeStageNumber).Front[i]),ShiftWorld.At(2+i, -5+5*i));
            ResetBossUltimates();
            if(roguelikeStageNumber==2 && lineA!=null){stageBossBody.ConfigureShearDuel();InitSteel(stageBossBody);StartFilm();}
            else if(roguelikeStageNumber!=2)StartPlant();
            approach?.BossArrived();
            works?.BossArrived();
            Sound?.Play("boss_warn", .77f);
            cameraShake = Mathf.Max(cameraShake, 1.1f);
        }

        private void TickRoguelikeStage(float dt)
        {
            if (!roguelikeStageActive || !Playing) return;

            if(lineA!=null) {
                int was=roguelikeWave;
                lineA.Step(dt);
                if(was<3)return;
            }
            floorEvent?.Step();
            if (!Playing) return;
            if (roguelikeWave <= 3 && dt > 0) works?.Step(dt);
            if (!Playing) return;
            if (approach != null && roguelikeWave <= 3)
            {
                bool wasIntro = approach.Intro;
                approach.Step(dt);
                if (wasIntro || !Playing) return;
            }

            if (roguelikeWave == 1 || roguelikeWave == 2)
            {
                if (roguelikeWave==2 && dt>0)flankAge+=dt;
                if (ActiveSideJob != null && dt > 0 && ActiveSideJob.Step(dt)) EndSideJob();
                if (!WaveBroken())
                {
                    roguelikeWaveDelay = 0;
                    return;
                }
                if (!Playing) return;
                roguelikeWaveDelay += dt;
                if (roguelikeWaveDelay < (roguelikeWave == 1 ? .62f : .9f)) return;
                // Never swallow the late draft when a crane shot, reel or another selection delayed it.
                if (roguelikeWave == 2 && (stageKillDrafts == 0 || floorDraftPending))
                {
                    if (!TryOpenEarnedDraft() && CraneAiming)
                        BattleNote("松开落锤，选择强化", .55f);
                    return;
                }
                roguelikeWaveDelay = 0;
                if (++roguelikeWave == 2) SpawnRoguelikeWave(2);
                else
                {
                    EndSideJob();
                    SpawnRoguelikeBoss();
                }
            }
            else if (roguelikeWave == 3)
            {
                if (stageBossBody == null || (roguelikeStageBoss == null && !stageBossBody.IsDead))
                {
                    roguelikeWaveDelay -= dt;
                    if (roguelikeWaveDelay <= 0f)
                    {
                        roguelikeWaveDelay = 1f;
                        SpawnRoguelikeBoss();
                    }
                    return;
                }
                if (stageBossBody.IsDead)
                {
                    sessionClears|=1<<(roguelikeStageNumber-1);ClearShell();
                    roguelikeWave = 4;if(PressRun){Shutdown02=1.2f;invulnerable=2;SalvageBurst(roguelikeStageBoss?roguelikeStageBoss.transform.position:landing,36);}
                    roguelikeWaveDelay = 0f;
                    // Clear stray escorts smoothly on Boss defeat so Victory feels explosive & clean!
                    for (int i = Enemies.Count - 1; i >= 0; i--)
                    {
                        if (Enemies[i] != null && !Enemies[i].Body.IsDead)
                        {
                            Enemies[i].ReceiveHit(99999f, Player != null ? Player.position : Vector3.zero);
                        }
                    }
                    approach?.EndWaves();
                    works?.Stop();
                }
            }
            else if (roguelikeWave == 4)
            {
                roguelikeWaveDelay += dt;
                if (PressRun?Shutdown02<=0:roguelikeWaveDelay >= 1.05f)
                { if(ForkliftUltActive){forkliftTime=0;EndForkliftSummon();}
                    roguelikeStageActive = false;
                    CompleteRoguelikeStage();
                }
            }
        }

        private void CompleteRoguelikeStage()
        {
            if (!Playing) return;
            ShiftLeg nextLeg = ShiftRoute.Next(shiftLeg);
            if (practiceLeg == ShiftLeg.None)
            {
                if (shiftLeg == ShiftLeg.LastDeparture || nextLeg == ShiftLeg.None)
                    CloseShift();
                else
                    SaveStop(nextLeg);
            }
            FinishPractice();
        }

        private void WriteRoguelikeHud()
        {
            if (!roguelikeStageActive || screen != "hud") return;
            int alive = 0;
            for (int i = 0; i < Enemies.Count; i++)
                if (Enemies[i] != null && !Enemies[i].Body.IsDead) alive++;

            BossKit30 kit = CurrentBossKit30;
            if (roguelikeWave <= 2)
            {
                state.Objective = lineA!=null?lineA.Goal(alive):approach != null ? approach.Objective(alive) :
                    $"第 {roguelikeStageNumber:00} 关 · 第 {roguelikeWave}/2 波   剩 {alive} 台";
                if (roguelikeStageNumber!=2 && roguelikeWave == 2 && linePrimed && !lineSpent && alive > 4)
                    state.Objective = $"第 {roguelikeStageNumber:00} 关  ·  再击破 {alive-4} 台放电";
                if (roguelikeWaveDelay > .12f && alive > 0)
                    state.Objective = roguelikeWave == 1 ? "增援接近" : "首领接近";
                int eliteLeft = floorEvent?.EliteLeft ?? 0;
                if (eliteLeft > 0) state.Objective = $"精英挑战  ·  剩 {eliteLeft} 台";
                state.BossName = "";
                state.BossHealthNormalized = 0f;
            }
            else if (roguelikeWave == 3 && roguelikeStageBoss != null && !roguelikeStageBoss.Body.IsDead)
            {
                state.Objective = PressRun&&exposed02>0?"核心裸露  ·  伤害 ×2":FactoryWeak ? "破绽  ·  伤害 +50%" : roguelikeStageNumber==1?"A3  装运区":$"{roguelikeStageNumber:00}  {lineA.plan.theme}";
                state.BossFormLabel = FactoryWeak ? "瘫痪" : FactoryCastName;
                state.BossTell = string.Empty;
                state.BossName = kit.BossTitle;
                state.BossHealthNormalized = roguelikeStageBoss.Body.HealthNormalized;
            }
            else
            {
                state.BossName = string.Empty;
                state.Objective = roguelikeWave == 3 ? "等待首领入场" : $"第 {roguelikeStageNumber:00} 关通过";
            }
            state.CanExtract = false;
            state.HasNextLevel = false;
            state.GateAction = null;
        }
    }
}
