using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed class HomingRocket
        {
            public Transform Root;
            public Vector3 Velocity;
            public DemoEnemy Target;
            public float Age;
            public float MaxLife;
            public float Damage;
        }

        private sealed class SlagBarrel
        {
            public Transform Root;
            public Vector3 Position;
            public float Hp;
            public bool Detonated;
            public float FuseDelay;
            public bool Fused;
        }

        private sealed class TacticalCoreDrop
        {
            public Transform Root;
            public Vector3 Position;
            public Transform Choice;
            public int Kind; // 0 = EMP Clear, 1 = Rapid Frenzy 8s, 2 = +35% Forklift Energy & Heal
            public float Age;
        }

        private readonly List<HomingRocket> activeRockets = new List<HomingRocket>(24);
        private readonly List<SlagBarrel> arenaBarrels = new List<SlagBarrel>(12);
        private readonly List<TacticalCoreDrop> coreDrops = new List<TacticalCoreDrop>(8);
        private bool barrelsSpawnedForStage;

        // DMC-style Rampage Rank (0..100+ -> D, C, B, A, S, SS)
        private float styleScore;
        private float styleIdle;
        private float frenzyBoostTime;
        private float duelSeconds;
        private bool offeredChoice;

        // Boss Multi-Phase Overdrive & Morphing Banner state
        private bool bossIntroBannerShown;
        private bool bossPhaseTwoTriggered;
        private bool bossPhaseThreeTriggered;
        private float bossBannerTimer;
        private string bossBannerTitle = "";
        private string bossBannerSub = "";

        internal bool TacticalFrenzyActive => frenzyBoostTime > 0f;
        internal int StyleTier =>
            styleScore >= 92f ? 5 : // SS
            styleScore >= 72f ? 4 : // S
            styleScore >= 52f ? 3 : // A
            styleScore >= 34f ? 2 : // B
            styleScore >= 16f ? 1 : 0; // C / D

        internal string StyleLetter =>
            StyleTier == 5 ? "SS" :
            StyleTier == 4 ? "S" :
            StyleTier == 3 ? "A" :
            StyleTier == 2 ? "B" :
            StyleTier == 1 ? "C" : "D";

        internal float StyleMoveSpeedMultiplier => 1f + StyleTier * 0.04f;
        private static readonly float[] StyleThresholds = { 0f, 16f, 34f, 52f, 72f, 92f, 115f };
        internal float StyleNormalized
        {
            get
            {
                int tier = StyleTier;
                return Mathf.InverseLerp(StyleThresholds[tier], StyleThresholds[tier + 1], styleScore);
            }
        }

        private void ResetArenaSpice()
        {
            for (int i = 0; i < activeRockets.Count; i++)
                if (activeRockets[i].Root != null) Object.Destroy(activeRockets[i].Root.gameObject);
            activeRockets.Clear();

            for (int i = 0; i < arenaBarrels.Count; i++)
                if (arenaBarrels[i].Root != null) Object.Destroy(arenaBarrels[i].Root.gameObject);
            arenaBarrels.Clear();

            for (int i = 0; i < coreDrops.Count; i++)
                if (coreDrops[i].Root != null) Object.Destroy(coreDrops[i].Root.gameObject);
            coreDrops.Clear();
            duelSeconds=nextPairTry=0;
            offeredChoice=false;

            barrelsSpawnedForStage = false;
            styleScore = 0f;
            styleIdle = 0f;
            frenzyBoostTime = 0f;
            bossIntroBannerShown = false;
            bossPhaseTwoTriggered = false;
            bossPhaseThreeTriggered = false;
            bossBannerTimer = 0f;
            bossBannerTitle = "";
            bossBannerSub = "";
            ResetBossUltimates();
        }

        internal void AddStylePoints(float pts)
        {
            if (pts <= 0f) return;
            styleIdle = 0f;
            styleScore = Mathf.Min(115f, styleScore + pts);
        }

        private void TickArenaSpice(float dt)
        {
            if (frenzyBoostTime > 0f)
            {
                frenzyBoostTime = Mathf.Max(0f, frenzyBoostTime - dt);
                Heat.Recover(Heat.Capacity * 0.9f * dt);
            }

            if (styleScore > 0f)
            {
                styleIdle += dt;
                if (styleIdle > 3.2f)
                {
                    styleScore = Mathf.Max(0f, styleScore - dt * (4.5f + StyleTier * 1.8f));
                }
            }

            if (!barrelsSpawnedForStage && Playing && Player != null && Enemies.Count > 0)
            {
                barrelsSpawnedForStage = true;
                if (lineA == null && approach == null) SpawnArenaSlagBarrels();
            }

            TickHomingRockets(dt);
            TickSlagBarrels(dt);
            TickTacticalCores(dt);
            TickBossOverdrive(dt);
        }

        private void TriggerBossPhaseBanner(string title, string sub)
        {
            bossBannerTitle = title;
            bossBannerSub = sub;
            bossBannerTimer = 1.45f;
        }

        private void TickBossOverdrive(float dt)
        {
            if (!Playing || Player == null || dt <= 0f) return;
            bossBannerTimer = Mathf.Max(0f, bossBannerTimer - dt);
            // An escort, disabled forklift or legacy chief must not inherit the campaign cast.
            DemoEnemy boss = roguelikeStageActive ? roguelikeStageBoss : null;
            if (!roguelikeStageActive)
            {
                for (int i = 0; i < Enemies.Count; i++)
                {
                    var e = Enemies[i];
                    if (e == null || e.Body.IsDead) continue;
                    if (e.Body.Role != EnemyRole.Boss && !e.IsForklift && e.Warden == null &&
                        !EnemyCatalog.IsStationChief(e.Body.Role)) continue;
                    boss = e;
                    break;
                }
            }
            if (boss == null || boss.Body.IsDead)
            {
                if (bossIntroBannerShown || factoryCastLive) ResetBossUltimates();
                return;
            }

            BossKit30 kit = CurrentBossKit30;
            if (!bossIntroBannerShown)
            {
                bossIntroBannerShown = true;
                string rank = kit.Stage % 10 == 0 ? "区域首领" : kit.Stage % 5 == 0 ? "精英首领" : "守卫";
                TriggerBossPhaseBanner(kit.BossTitle, rank);
                Sound?.Play("ram_windup", .85f);
            }

            bool steel=steelBody==boss.Body;
            if(steel && TickSteelGate(boss,dt))return;
            float hp = boss.Body.HealthNormalized;
            if(InDuel(boss) && !offeredChoice)
            {
                duelSeconds+=dt;
                if(duelSeconds>=nextPairTry && (duelSeconds>=30f || hp<=2f/3f))
                {
                    offeredChoice=true;
                    OfferCorePair(boss);
                }
            }
            bool phase2 = steel?steelPhase>=2:hp <= 2f / 3f;
            bool phase3 = steel?steelPhase>=3:hp <= 1f / 3f;
            if ((phase2 && !bossPhaseTwoTriggered) || (phase3 && !bossPhaseThreeTriggered))
            {
                // A burst can cross both marks. Keep the current tell and emit only one armour break.
                bossPhaseTwoTriggered = phase2;
                bossPhaseThreeTriggered = phase3;
                if(plantFx && InDuel(boss))PlantPhase(phase3?3:2);
                if (InDuel(boss)) RequestDuelPhase(phase3 ? 2 : 1);
                Transform aura = boss.transform.Find("BossWarningAura");
                if (aura != null && aura.TryGetComponent(out Light light))
                {
                    light.color = phase3 ? kit.Primary : kit.Secondary;
                    light.intensity = phase3 ? 8f : 5f;
                    light.range = phase3 ? 8f : 6f;
                }
                if(!plantFx)DemoEffects.Impact(boss.Center, Vector3.up, kit.Secondary, phase3 ? 2.3f : 1.75f);
                Sound?.Play("armor_pulse", .82f);
                if(kit.Stage==2 && lineA!=null && InDuel(boss))Sound?.Play("breakout_alarm",phase3?.68f:.48f);
                cameraShake = Mathf.Max(cameraShake, phase3 ? .68f : .4f);
                if (!InDuel(boss) && kit.Stage % 5 == 0 && !factoryCastLive)
                    TriggerBossPhaseBanner(phase3 ? kit.UltName : kit.Skill2Name, phase3 ? "最后一段" : "装甲破裂");
            }
            TickBossUltimates(boss, dt, phase2, phase3);
            TickForeguard(boss,dt);
        }

        // ==================== 1. HOMING FURNACE ROCKETS ====================
        internal void LaunchRocketBarrage(Vector3 origin, Vector3 forward, int count, float damage)
        {
            Vector3 flatFwd = forward;
            flatFwd.y = 0f;
            if (flatFwd.sqrMagnitude < 0.01f) flatFwd = Vector3.forward;
            flatFwd.Normalize();

            Sound?.Play("wheel_cast", 0.78f);
            for (int i = 0; i < count; i++)
            {
                float spread = count > 1 ? Mathf.Lerp(-46f, 46f, i / (float)(count - 1)) : 0f;
                Vector3 dir = Quaternion.Euler(0f, spread, 0f) * flatFwd;
                Vector3 launchVel = dir * Random.Range(10f, 13.5f) + Vector3.up * Random.Range(4.5f, 7.2f);

                Transform root = ShiftWorld.Node(RunWorld, "FurnaceRocket", origin + dir * 0.4f);
                ShiftWorld.Block(root, "RocketBody", Vector3.zero, new Vector3(0.16f, 0.16f, 0.52f), new Color32(52, 58, 62, 255));
                ShiftWorld.Block(root, "RocketWarhead", new Vector3(0f, 0f, 0.28f), new Vector3(0.18f, 0.18f, 0.22f), DropHammerRig.Orange, true);
                ShiftWorld.Block(root, "RocketGlow", new Vector3(0f, 0f, -0.30f), new Vector3(0.14f, 0.14f, 0.24f), Yellow, true);
                root.rotation = Quaternion.LookRotation(launchVel.normalized);

                DemoEnemy target = PickRocketTarget(origin, i);
                activeRockets.Add(new HomingRocket
                {
                    Root = root,
                    Velocity = launchVel,
                    Target = target,
                    Age = 0f,
                    MaxLife = 2.4f,
                    Damage = damage
                });
            }
        }

        private DemoEnemy PickRocketTarget(Vector3 from, int salt)
        {
            DemoEnemy best = null;
            float bestScore = float.MaxValue;
            int idx = 0;
            for (int i = 0; i < Enemies.Count; i++)
            {
                DemoEnemy e = Enemies[i];
                if (e == null || e.Body.IsDead || e.ForkControlled) continue;
                float d = (e.Center - from).magnitude;
                if (d > 24f) continue;
                // Slightly diversify targets across barrage rockets so a whole pack gets hit
                float jitter = ((idx + salt) % 3) * 2.2f;
                if (d + jitter < bestScore)
                {
                    bestScore = d + jitter;
                    best = e;
                }
                idx++;
            }
            return best;
        }

        private void TickHomingRockets(float dt)
        {
            for (int i = activeRockets.Count - 1; i >= 0; i--)
            {
                HomingRocket r = activeRockets[i];
                if (r.Root == null) { activeRockets.RemoveAt(i); continue; }
                r.Age += dt;

                if (r.Target == null || r.Target.Body.IsDead)
                    r.Target = PickRocketTarget(r.Root.position, i);

                Vector3 pos = r.Root.position;
                if (r.Age > 0.14f && r.Target != null)
                {
                    Vector3 toTarget = (r.Target.Center - pos).normalized;
                    r.Velocity = Vector3.Slerp(r.Velocity.normalized, toTarget, Mathf.Clamp01(dt * 9.5f)) * 22.5f;
                }
                else
                {
                    r.Velocity += Vector3.down * (9.5f * dt);
                }

                Vector3 next = pos + r.Velocity * dt;
                r.Root.position = next;
                if (r.Velocity.sqrMagnitude > 0.1f)
                    r.Root.rotation = Quaternion.LookRotation(r.Velocity.normalized);

                bool hit = r.Age >= r.MaxLife || next.y <= 0.12f;
                if (!hit && r.Target != null && (r.Target.Center - next).sqrMagnitude <= 1.25f * 1.25f)
                    hit = true;
                if (!hit && Physics.Linecast(pos, next, -1, QueryTriggerInteraction.Ignore))
                    hit = true;

                if (hit)
                {
                    DetonateRocket(next, r.Damage);
                    Object.Destroy(r.Root.gameObject);
                    activeRockets.RemoveAt(i);
                }
            }
        }

        private void DetonateRocket(Vector3 at, float damage)
        {
            at.y = Mathf.Max(0.15f, at.y);
            WorkshopVfx.PlayDropHammerBlast(at, 2.15f, false);
            Sound?.Play("impact", 0.55f);
            cameraShake = Mathf.Max(cameraShake, 0.34f);

            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                DemoEnemy e = Enemies[i];
                if (e == null || e.Body.IsDead) continue;
                Vector3 d = e.transform.position - at;
                d.y = 0f;
                if (d.magnitude <= 3.1f)
                {
                    HitWithLoader(e, GuardVehicleHit(e,damage), at, false);
                }
            }
            DamageBarrelsInRadius(at, 3.3f, damage);
        }

        // ==================== 2. CHAIN-EXPLODING SLAG BARRELS ====================
        private void SpawnArenaSlagBarrels()
        {
            if (Player == null) return;
            int count = 5;
            var props = new System.Random(unchecked(shiftSeed * 271 + roguelikeStageNumber * 59));
            for (int i = 0; i < count; i++)
            {
                float angle = (i * (360f / count) + props.Next(-22,23)) * Mathf.Deg2Rad;
                float dist = 4.8f + 4.4f*(float)props.NextDouble();
                Vector3 raw = Player.position + new Vector3(Mathf.Sin(angle) * dist, 0f, Mathf.Cos(angle) * dist);
                Vector3 safe = MoveBody(Player.position, raw - Player.position, 0.55f, 0.1f);
                if ((safe - Player.position).sqrMagnitude < 10f || works?.Reserved(safe)==true) continue;
                bool crowded = false;
                foreach (var placed in arenaBarrels)
                    if ((safe-placed.Position).sqrMagnitude < 4f) { crowded=true; break; }
                if (crowded) continue;

                Transform root = ShiftWorld.Node(RunWorld, "ExplosiveSlagBarrel", safe);
                // Poly Haven AAA Scanned Explosive Barrel / Propane Tank PBR FBX!
                string barrelModel = (i % 2 == 0) ? "Barrel_01" : "propane_tank";
                Transform aaaBarrel = AaaWorkshopProps.Spawn(root, barrelModel, Vector3.zero,
                    Quaternion.Euler(0f, props.Next(360), 0f), 1.18f, false, 0.48f, 0.42f);
                if (aaaBarrel == null)
                {
                    ShiftWorld.Part(root, "DrumBody", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 0f),
                        new Vector3(0.76f, 0.55f, 0.76f), new Color32(186, 46, 28, 255));
                }

                arenaBarrels.Add(new SlagBarrel
                {
                    Root = root,
                    Position = safe,
                    Hp = 18f
                });
            }
        }

        internal void DamageBarrelsInRadius(Vector3 at, float radius, float dmg)
        {
            float r2 = radius * radius;
            for (int i = 0; i < arenaBarrels.Count; i++)
            {
                SlagBarrel b = arenaBarrels[i];
                if (b.Detonated || b.Fused) continue;
                Vector3 d = b.Position - at;
                d.y = 0f;
                if (d.sqrMagnitude <= r2)
                {
                    b.Hp -= dmg;
                    if (b.Hp <= 0f)
                    {
                        b.Fused = true;
                        b.FuseDelay = 0.08f;
                    }
                }
            }
        }

        internal void CheckShotHitBarrels(Vector3 from, Vector3 to, float dmg)
        { if(PressRun)lineA.Trigger02(from,to,1.15f);
            for (int i = 0; i < arenaBarrels.Count; i++)
            {
                SlagBarrel b = arenaBarrels[i];
                if (b.Detonated || b.Fused) continue;
                if (SegmentDistance(b.Position, from, to) <= 0.85f)
                {
                    b.Hp -= dmg;
                    DemoEffects.Impact(b.Position + Vector3.up * 0.6f, (from - b.Position).normalized, DropHammerRig.Orange, 0.9f);
                    if (b.Hp <= 0f)
                    {
                        b.Fused = true;
                        b.FuseDelay = 0.04f;
                    }
                }
            }
        }

        private void TickSlagBarrels(float dt)
        {
            for (int i = arenaBarrels.Count - 1; i >= 0; i--)
            {
                SlagBarrel b = arenaBarrels[i];
                if (b.Detonated || !b.Fused) continue;
                b.FuseDelay -= dt;
                if (b.FuseDelay <= 0f)
                {
                    b.Detonated = true;if(PressRun)damaged++;
                    Vector3 pos = b.Position;
                    if (b.Root != null) Object.Destroy(b.Root.gameObject);
                    arenaBarrels.RemoveAt(i);

                    WorkshopVfx.PlayDropHammerBlast(pos, 4.4f, true);
                    Sound?.Play("ram_impact", 0.95f);
                    cameraShake = Mathf.Max(cameraShake, 0.85f);
                    AddStylePoints(14f);

                    for (int eIdx = Enemies.Count - 1; eIdx >= 0; eIdx--)
                    {
                        DemoEnemy e = Enemies[eIdx];
                        if (e == null || e.Body.IsDead) continue;
                        Vector3 d = e.transform.position - pos;
                        d.y = 0f;
                        if (d.magnitude <= 5.2f)
                        {
                            HitWithLoader(e, 115f, pos, false);
                            if (!e.Body.IsDead && e.Body.Role != EnemyRole.Boss)
                                e.PushFromMelee(d.sqrMagnitude > 0.04f ? d.normalized : Vector3.forward, 8.2f);
                        }
                    }

                    // Trigger staggered chain detonation on nearby barrels!
                    for (int j = 0; j < arenaBarrels.Count; j++)
                    {
                        SlagBarrel other = arenaBarrels[j];
                        if (!other.Detonated && !other.Fused && (other.Position - pos).sqrMagnitude <= 6.2f * 6.2f)
                        {
                            other.Fused = true;
                            other.FuseDelay = 0.14f;
                        }
                    }
                }
            }
        }

        // ==================== 3. ELITE TACTICAL CORE DROPS ====================
        internal void MaybeSpawnTacticalCore(DemoEnemy enemy)
        {
            if (enemy == null) return;
            bool elite = enemy.IsForklift || enemy.Body.Role == EnemyRole.Shield ||
                enemy.Body.Role == EnemyRole.Carrier || enemy.Body.Role == EnemyRole.Boss;
            if (!elite && Random.value > 0.14f) return;

            PlaceCore(enemy.transform.position,Random.Range(0,3),false);
        }

        private void OfferCorePair(DemoEnemy boss)
        {
            Vector3 from=CueListener;
            from.y=0;
            Vector3 f=boss.transform.position-from;
            f.y=0;
            f=f.sqrMagnitude>.1f ? f.normalized : Vector3.forward;
            // Choose a clear diameter so a single dodge cannot collect both.
            for(int i=0;i<10;i++)
            {
                Vector3 offset=Rotated(f, (i%2==0?1:-1)*(38+13*(i/2)))*5.6f;
                bool clear=true;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 p=from+sign*offset;
                    if(Mathf.Abs(p.x)>WorldHalfX-1.6f || p.z<WorldMinZ+1.6f || p.z>WorldMaxZ-1.6f ||
                        (boss.transform.position-p).sqrMagnitude<10 ||
                        Physics.CheckSphere(p+Vector3.up,.84f,-1,QueryTriggerInteraction.Ignore) ||
                        Physics.SphereCast(from+Vector3.up*.8f,.58f,sign*offset.normalized,out _,5.6f,-1,QueryTriggerInteraction.Ignore))
                    { clear=false;break; }
                }
                if(!clear)continue;
                PlaceCore(from+offset,1,true);
                PlaceCore(from-offset,2,true);
                Sound?.Play("crane_lock",.62f);
                return;
            }
            // Try again after the player leaves a corner.
            offeredChoice=false;
            nextPairTry=duelSeconds+.65f;
        }
        private float nextPairTry;

        private void PlaceCore(Vector3 pos,int kind,bool paired)
        {
            pos.y = 0f;
            Color tint = kind == 0 ? Energy : (kind == 1 ? DropHammerRig.Orange : new Color32(72, 232, 168, 255));

            Transform root = ShiftWorld.Node(RunWorld, "TacticalCoreDrop", pos);
            Transform coreModel = MachineModels.Build("CoolingCore", root, new Vector3(0f, 0.36f, 0f));
            if (coreModel != null) coreModel.localScale = Vector3.one * 0.68f;
            var glowLight = new GameObject("CoreLight");
            glowLight.transform.SetParent(root, false);
            glowLight.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            var pt = glowLight.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = tint;
            pt.intensity = 3.2f;
            pt.range = 3.4f;
            pt.shadows = LightShadows.None;

            Transform choice=null;
            if(paired)
            {
                choice=ShiftWorld.Node(root,"Choice",Vector3.up*1.94f);
                choice.localScale=Vector3.one*1.23f;
                if(kind==2)
                {
                    ShiftWorld.Block(choice,"Aid",Vector3.zero,new Vector3(1.05f,.28f,.12f),tint,true);
                    ShiftWorld.Block(choice,"Aid",Vector3.zero,new Vector3(.28f,1.05f,.11f),tint,true);
                }
                else
                {
                    for(int row=0;row<2;row++)
                        for(int k=-1;k<=1;k+=2)
                            ShiftWorld.Block(choice,"Speed",new Vector3(k*.22f,row*.41f-.19f,0),new Vector3(.64f,.18f,.13f),tint,true)
                                .localRotation=Quaternion.Euler(0,0,-k*33);
                }
                choice.rotation=GameCamera.transform.rotation;
            }
            coreDrops.Add(new TacticalCoreDrop
            {
                Root = root,
                Choice = choice,
                Position = pos,
                Kind = kind,
                Age = 0f
            });
        }

        private void TickTacticalCores(float dt)
        {
            if (Player == null) return;
            Vector3 carrier = DrivingLoader && loader != null ? loader.Position : Player.position;
            for (int i = coreDrops.Count - 1; i >= 0; i--)
            {
                TacticalCoreDrop drop = coreDrops[i];
                if (drop.Root == null) { coreDrops.RemoveAt(i); continue; }
                drop.Age += dt;
                drop.Root.Rotate(0f, 110f * dt, 0f, Space.Self);
                drop.Root.position = drop.Position + Vector3.up * (Mathf.Sin(drop.Age * 4.5f) * 0.14f);

                if(drop.Choice!=null)
                {
                    drop.Choice.rotation=GameCamera.transform.rotation;
                    if(!InDuel(roguelikeStageBoss) || roguelikeStageBoss.Body.IsDead || drop.Age>=12f)
                    {
                        Object.Destroy(drop.Root.gameObject);
                        coreDrops.RemoveAt(i);
                        continue;
                    }
                }
                if ((carrier - drop.Position).sqrMagnitude <= 2.3f * 2.3f)
                {
                    CollectTacticalCore(drop);
                    if(drop.Choice!=null)
                    {
                        for(int j=coreDrops.Count-1;j>=0;j--)
                        {
                            var member=coreDrops[j];
                            if(member.Choice==null)continue;
                            Object.Destroy(member.Root.gameObject);
                            coreDrops.RemoveAt(j);
                        }
                        return;
                    }
                    Object.Destroy(drop.Root.gameObject);
                    coreDrops.RemoveAt(i);
                }
                else if (drop.Age >= 18f)
                {
                    Object.Destroy(drop.Root.gameObject);
                    coreDrops.RemoveAt(i);
                }
            }
        }

        private void CollectTacticalCore(TacticalCoreDrop drop)
        {
            Sound?.Play("install_rivet", 0.92f);
            AddStylePoints(16f);
            if (drop.Kind == 0)
            {
                // Full-area EMP clear wave!
                WorkshopVfx.PlayEmpSeismicWave(drop.Position, 7.8f);
                cameraShake = Mathf.Max(cameraShake, 0.75f);
                for (int i = Enemies.Count - 1; i >= 0; i--)
                {
                    DemoEnemy e = Enemies[i];
                    if (e == null || e.Body.IsDead) continue;
                    if ((e.transform.position - drop.Position).sqrMagnitude <= 8.5f * 8.5f)
                        HitWithLoader(e, 140f, drop.Position, false);
                }
                ShowHint("近距磁暴", 1.1f);
            }
            else if (drop.Kind == 1)
            {
                frenzyBoostTime = 8.0f;
                Heat.Recover(Heat.Capacity);
                ShowHint("极速射击 · 8 秒", 1.1f);
            }
            else
            {
                health = Mathf.Min(100f, health + 30f);
                AddForkliftCharge(0.35f);
                ShowHint("生命 +30   充能 +35%", 1.1f);
            }
        }
    }
}
