using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal sealed partial class FactoryRun
    {
        private Transform die, pressLights;
        private DemoEnemy fixture;
        private float pressAge, clampTime, replacement;
        private bool wasOnBed, pressed, pressPrimed;
        private const float PressRadius = 1.38f;

        private void PreparePress()
        {
            pressAge = clampTime = replacement = 0f;
            wasOnBed = pressed = pressPrimed = false;
            var job = Current;
            Console(job.Sites[0]);
            Vector3 center = Plan.At(job.Sites[1]);
            die = DemoVisualFactory.CreateBalingPress(world, center - Vector3.up * .39f, out pressLights);
            highlight.Circle(center, PressRadius);
            Physics.SyncTransforms();
            SpawnPressTarget();
        }

        private void SpawnPressTarget()
        {
            replacement = 0;
            wasOnBed = false;
            var data = EnemyCatalog.Get(Current.PressRole);
            data.Health = 175f;
            data.Speed = 2.8f;
            data.Armor = 25f;
            data.AttackRange = 1.2f;
            data.Damage = 10f;
            fixture = game.Spawn(data.Role, Plan.At(Current.Sites[2]), configuration: data);
        }

        private string PressMessage()
        {
            if (pressAge > 0f) return "落锤，离开底板";
            if (clampTime > 0f) return $"按开关落锤　{RemainingSeconds(clampTime)}";
            return "引巡逻机踩上压机底板";
        }

        private void TickPress(float dt)
        {
            Vector3 center = Plan.At(Current.Sites[1]);
            bool onBed = Alive(fixture) && (fixture.transform.position - center).sqrMagnitude <= PressRadius * PressRadius;
            clampTime = Mathf.Max(0f, clampTime - dt);
            if (onBed && !wasOnBed && !pressed && pressAge <= 0f)
            {
                clampTime = Current.Seconds;
                fixture.Interrupt(clampTime);
                game.Sound.Play("anchor_set", .58f);
            }
            wasOnBed = onBed;
            highlight.Colorize(clampTime > 0f ? Working : pressAge > 0f ? Stalled : Waiting);
            pressLights.gameObject.SetActive(clampTime > 0f || pressAge > 0f);
            if (pressAge > 0)
            {
                const float contact = .64f;
                float previous = pressAge;
                pressAge += dt;
                float drop = Mathf.SmoothStep(0, 1, (pressAge - .46f) / .18f);
                float lift = Mathf.SmoothStep(0, 1, (pressAge - .88f) / .54f);
                die.localPosition = Vector3.up * Mathf.Lerp(2.32f, .53f, drop * (1 - lift));
                if (previous < contact && pressAge >= contact)
                {
                    game.FoundryFx.Hammer(center, 2.05f, Plan.Leg == ShiftLeg.PressureLab);
                    game.BayContact(center, true);
                    game.Sound.PlayContact("ram_contact", center + Vector3.up * .34f, .83f);
                    if (Near(center, 1.43f)) game.DamagePlayer(26f, center, "走进了压机");
                    if (pressPrimed && onBed)
                    {
                        game.Hit(fixture, 1100, ModuleKind.Rivet);
                        pressed = true;
                    }
                    else
                    {
                        slips++;
                        game.ShowHint(onBed ? "按早了，等夹住敌机再落锤。" : "砸空了，等底板亮了再按。", 2.1f);
                    }
                }
                if (pressAge >= 1.42f)
                {
                    pressAge = 0;
                    die.localPosition = Vector3.up * 2.32f;
                    if (pressed) { Advance(); return; }
                }
            }
            if (!pressed && !Alive(fixture))
            {
                replacement += dt;
                if (replacement >= 1.25f)
                {
                    slips++;
                    SpawnPressTarget();
                    game.ShowHint("引新敌机踩上底板。", 2.2f);
                }
            }
        }

        private void SpawnTowTarget()
        {
            replacement = 0f;
            var stage = Current.Sites;
            var data = EnemyCatalog.Get(EnemyRole.Chaser);
            data.Name = "待拖铁机";
            data.Speed = 0f;
            data.Armor = lastCheckpoint == 1 ? 42f : 0f;
            data.Health = 185f;
            data.Damage = 0f;
            fixture = game.Spawn(data.Role, Plan.At(stage[lastCheckpoint - 1]), configuration: data);
            if (fixture != null) fixture.Interrupt(3600f);
        }

        private void TickTow(float dt)
        {
            if (!engaged && Near(cue, 5.4f)) Engage(Current.Crew);
            if (Alive(fixture)) return;
            replacement += dt;
            if (replacement < 1.25f) return;
            SpawnTowTarget();
            slips++;
            game.ShowHint("补了一台铁机，回到上一座垫再拖。", 2.5f);
        }

        internal void Towed(DemoEnemy unit, Vector3 anchor)
        {
            if (Current?.Job != FactoryJob.Tow || unit != fixture) return;
            if ((anchor - Guidance).sqrMagnitude > 1.5f * 1.5f ||
                (unit.transform.position - Guidance).sqrMagnitude > 1.92f * 1.92f) return;
            DemoEffects.MetalContact(unit.Center, Vector3.up, true);
            game.Sound.Play("dispatch_latch", .74f);
            unit.Interrupt(3600f);
            if (++lastCheckpoint == Current.Sites.Length) { Advance(); return; }
            cue = Plan.At(Current.Sites[lastCheckpoint]);
            highlight.Circle(cue, 1.95f);
        }

        private Transform cart;
        private string track;
        private int waypoint;
        private float cartIntegrity;
        private bool cartMoving, cartReset, freightDamage;
        private float waitForCart;
        private string cartStatus;

        private bool FreightIntact => !cartReset && !freightDamage;

        private void PrepareEscort()
        {
            var job = Current;
            DemoVisualFactory.FactoryRails(world, Plan, job.Sites);
            if (job.Alternate.Length == 0) { BeginEscort(job.Sites); return; }
            DemoVisualFactory.FactoryRails(world, Plan, job.Alternate);
            Console(job.Switches[0]);
            Console(job.Switches[1]);
            cue = Plan.At(job.Switches[0]);
        }

        private void BeginEscort(string route)
        {
            track = route;
            waypoint = 1;
            lastCheckpoint = 0;
            waitForCart = 0f;
            cartMoving = false;
            cartStatus = "走近货车";
            cartIntegrity = 100f;
            cart = DemoVisualFactory.FactoryCargo(world, Plan.At(route[0]));
            Vector3 direction = Plan.At(track[1]) - cart.position;
            cart.rotation = Quaternion.LookRotation(direction);
            cue = cart.position;
            highlight.Circle(cue, 1.11f);
            foreach (char at in route)
                DemoVisualFactory.BayMarker(world, Plan.At(at), "Transfer car stop", .8f);
            if (Current.Alternate.Length > 0)
                game.ShowHint(express ? "等喷口停下再走。" : "已切到绕行线。", 2.6f);
        }

        private string EscortMessage() => cart == null ? "切道岔，选近道或绕行" :
            $"{cartStatus}　货车 {Mathf.CeilToInt(cartIntegrity)}%";

        private void TickEscort(float dt)
        {
            Vector3 goal = Plan.At(track[waypoint]);
            Vector3 heading = (goal - cart.position).normalized;
            bool nearCart = Near(cart.position, 3.85f);
            if (nearCart && !engaged) Engage(!express && Current.Alternate.Length > 0 ? Current.AlternateCrew : Current.Crew);
            int attackers = Contenders(cart.position, 2.55f);
            bool onVent = hazards.LiveAt(cart.position);
            Vector3 ahead = cart.position + heading * .91f;
            bool hotAhead = hazards.OnGrate(cart.position) ? hazards.LiveAt(ahead) : hazards.WarningAt(ahead);
            waitForCart = Mathf.Max(0f, waitForCart - dt);
            cartIntegrity = Mathf.Max(0f, cartIntegrity - ((attackers > 0 ? 8f + 4.5f * attackers : 0f) +
                (onVent ? 19f : 0f)) * dt);
            if (cartIntegrity <= 0f)
            {
                slips++;
                cartReset = true;
                cartIntegrity = 100f;
                waypoint = lastCheckpoint + 1;
                cue = cart.position = Plan.At(track[lastCheckpoint]);
                cart.rotation = Quaternion.LookRotation(Plan.At(track[waypoint]) - cart.position);
                highlight.Circle(cue, 1.11f);
                game.Sound.Play("impact", .78f);
                game.ShowHint("货车已退回上个停车点。", 2.8f);
                waitForCart = 1.1f;
                return;
            }
            cartMoving = nearCart && attackers == 0 && !onVent && !hotAhead && waitForCart <= 0f;
            cartStatus = attackers > 0 ? "敌机在拆货车" : onVent || hotAhead ? "等喷口停下" : !nearCart ? "走近货车" :
                waitForCart > 0f ? "货车正在重启" : "护送货车";
            highlight.Colorize(attackers > 0 || onVent ? Stalled : cartMoving ? Working : Waiting);
            if (cartMoving)
            {
                cart.rotation = Quaternion.RotateTowards(cart.rotation, Quaternion.LookRotation(heading), 290f * dt);
                cart.position = Vector3.MoveTowards(cart.position, goal, 3.28f * dt);
            }
            cue = cart.position;
            highlight.Circle(cue, 1.11f);
            if ((cue - goal).sqrMagnitude > .0001f) return;
            if (!hazards.OnGrate(cue)) lastCheckpoint = waypoint;
            if (++waypoint < track.Length)
            {
                PostReinforcements();
                game.Sound.Play("dispatch_latch", .5f);
                return;
            }
            freightDamage |= cartIntegrity < 80f;
            DemoEffects.MetalContact(cue + Vector3.up * .22f, Vector3.up, true);
            Advance();
        }

        private DemoEnemy feed, covered;
        private readonly List<DemoEnemy> targets = new List<DemoEnemy>();
        private readonly HashSet<DemoEnemy> hits = new HashSet<DemoEnemy>();
        private Vector3[] targetPositions, targetTravel;
        private GameObject forkCourse;
        private bool screenedHit, roundWon, shotMissed;
        private Vector3 launch, forkOrigin, forkDirection, toe, coveredPosition;
        private float targetsSince;

        private DemoEnemy Dummy(Vector3 position, float health, EnemyRole role = EnemyRole.Chaser)
        {
            var data = EnemyCatalog.Get(role);
            data.Name = "靶机";
            data.Speed = data.Damage = data.Armor = 0;
            data.Health = health;
            var unit = game.Spawn(data.Role, position, configuration: data);
            if (unit != null) unit.Interrupt(3600);
            return unit;
        }

        private void PrepareFork()
        {
            if (forkCourse != null) Object.Destroy(forkCourse);
            forkCourse = new GameObject("Target sled rails");
            forkCourse.transform.SetParent(world, false);
            shotMissed = roundWon = screenedHit = false;
            targetsSince = time;
            bool ram = Current.Contact == FactoryContact.Ram;
            bool bank = Current.Contact == FactoryContact.Bank;
            if (ram)
            {
                targetPositions = new[] { Plan.At(Current.Sites[0]), Plan.At(Current.Sites[1]), Plan.At(Current.Sites[2]) };
                targetTravel = new[] { Vector3.right * 1.64f, Vector3.forward * 1.12f, Vector3.left * 1.52f };
                launch = Plan.At('S');
                cue = targetPositions[0];
            }
            else
            {
                float side = bank && index == 1 ? -1f : 1f;
                forkOrigin = bank ? new Vector3(-1.7f, 0, side > 0f ? -1.9f : 6.8f) :
                    index == 0 ? new Vector3(-3.1f, 0, 1.15f) : new Vector3(-2.75f, 0, 4.93f);
                forkDirection = bank ? new Vector3(.85f, 0, .52f * side).normalized :
                    index == 0 ? new Vector3(.97f, 0, .24f).normalized : new Vector3(.94f, 0, -.34f).normalized;
                float range = bank ? 9f : index == 0 ? 5.55f : 5.3f;
                launch = forkOrigin - forkDirection * 1.675f;
                toe = forkOrigin + forkDirection * range;
                var path = LoaderFlight.Trace(forkOrigin, forkDirection, range, Fit, false);
                if (bank)
                {
                    Vector3 back = (path.End - path.ReturnStart).normalized;
                    targetPositions = new[] { path.ReturnStart + back * 3.1f };
                    targetTravel = new[] { Vector3.Cross(Vector3.up, back) * (2.21f * side) };
                }
                else
                {
                    targetPositions = new[] { path.End + new Vector3(-.12f, 0, -2.08f), path.End + new Vector3(.07f, 0, 2.08f) };
                    targetTravel = new[] { Vector3.back * 1.80f, Vector3.forward * 1.85f };
                    coveredPosition = path.End + new Vector3(2.95f, 0, .13f);
                    covered = Dummy(coveredPosition, 230f, EnemyRole.ClampWalker);
                    DemoVisualFactory.BayMarker(forkCourse.transform, coveredPosition, "Screened target", 1.18f);
                }
                var pad = new FloorStamp(forkCourse.transform, "Fork staging paint", 4);
                pad.Show(launch + Vector3.up * .17f, forkDirection, 2.7f, 2.7f, new Color(.93f, .71f, .38f, .86f));
                cue = launch;
            }
            for (int n = 0; n < targetPositions.Length; n++)
            {
                Vector3 start = ram ? targetPositions[n] - targetTravel[n] : targetPositions[n];
                DemoVisualFactory.FactoryTargetTrack(forkCourse.transform, start, targetPositions[n] + targetTravel[n]);
                targets.Add(SpawnRailTarget(n));
            }
            if (Current.Crew.Roles.Length > 0) Engage(Current.Crew);
        }

        private DemoEnemy SpawnRailTarget(int n)
        {
            EnemyRole rig = Current.Contact switch
            {
                FactoryContact.Ram => n switch { 0 => EnemyRole.CableHound, 1 => EnemyRole.RailCrab, _ => EnemyRole.ClampWalker },
                FactoryContact.Bank => EnemyRole.ArcSpider,
                _ => n == 1 ? EnemyRole.ClampWalker : EnemyRole.KilnCrawler
            };
            var unit = Dummy(TargetAt(n, 0f), 245f, rig);
            if (unit != null) unit.OnFactoryTrack = true;
            return unit;
        }

        // Keep the central window long enough for recognizing it, releasing and watching actual contact.
        private Vector3 TargetAt(int n, float secondsAhead)
        {
            float age = time - targetsSince + secondsAhead;
            if (Current.Contact == FactoryContact.Ram)
                return targetPositions[n] + targetTravel[n] * Mathf.Sin((age + n * .92f) * 1.37f);
            float phase = Mathf.Repeat(age + (Current.Contact == FactoryContact.Burst ? 2.46f : .9f), 4.8f);
            float offset = Mathf.SmoothStep(0, 1, (phase - 1.42f) / .82f) *
                (1f - Mathf.SmoothStep(0, 1, (phase - 3.23f) / .9f));
            return targetPositions[n] + targetTravel[n] * offset;
        }

        internal Vector3 ForecastTarget(DemoEnemy unit, float seconds)
        {
            if (Current?.Job != FactoryJob.Fork) return unit.transform.position;
            int id = targets.IndexOf(unit);
            return id >= 0 && !hits.Contains(unit) ? TargetAt(id, seconds) : unit.transform.position;
        }

        internal DemoEnemy StageForkRound()
        {
            if (Current?.Job != FactoryJob.Fork || Fit == LoaderFit.Stock) return null;
            if (feed != null) RemoveDummy(feed);
            feed = Dummy(forkOrigin, 22f);
            return feed;
        }

        internal Vector3 LaunchPoint => launch;
        internal Vector3 LaunchDirection => forkDirection;
        internal Vector3 TestAim => toe;
        private string ForkMarker => Fit == LoaderFit.Stock ? "靶机" : game.ForkLoad == null ? "装料区" : "";
        private string ForkMessage()
        {
            if (Fit == LoaderFit.Stock)
                return hits.Count == 0 ? "按 {Dash} 撞靶" : $"连撞　{hits.Count}/{targets.Count}　{RemainingSeconds(deadline - time)}";
            if (game.ForkLoad == null)
                return game.LoaderInFlight ? "看实际命中" : "回黄框装下一台";
            return Fit == LoaderFit.Rebound ? $"找活动靶的折返角　{index + 1}/{Plan.Steps.Length}" :
                $"等靶机收拢，一投打中两台　{index + 1}/{Plan.Steps.Length}";
        }

        private bool CanRestock => Fit != LoaderFit.Stock && game.CanStageFork && Near(launch, 2.25f);

        private void Restock()
        {
            ResetTargets();
            game.StageForkRound(this);
            shotMissed = false;
        }

        private void ResetTargets()
        {
            hits.Clear();
            screenedHit = false;
            for (int i = 0; i < targets.Count; i++)
            {
                RemoveDummy(targets[i]);
                targets[i] = SpawnRailTarget(i);
            }
            if (Fit == LoaderFit.Burst)
            {
                RemoveDummy(covered);
                covered = Dummy(coveredPosition, 230f);
            }
        }

        private void TickFork()
        {
            if (roundWon)
            {
                ClearForkTargets();
                Advance();
                if (!Ready)
                    game.ShowHint(Fit == LoaderFit.Stock ? "第二轮有巡逻机，绕开掩体连撞。" :
                        "下一轮换了发射位。去另一边的黄框装料。", 2.8f);
                return;
            }
            bool ram = Fit == LoaderFit.Stock;
            if (ram && hits.Count > 0 && time >= deadline)
            {
                slips++;
                ResetTargets();
                game.ShowHint("连撞超时，靶机已复位。", 2.1f);
            }
            if (!ram && shotMissed) return;
            bool marked = false;
            for (int n = 0; n < targets.Count; n++)
            {
                var unit = targets[n];
                if (hits.Contains(unit)) continue;
                if (!Alive(unit))
                {
                    if (game.LoaderInFlight) continue;
                    RemoveDummy(unit);
                    targets[n] = unit = SpawnRailTarget(n);
                }
                if (unit == null) continue;
                Vector3 next = TargetAt(n, 0f);
                unit.transform.position = next;
                if (!ram || marked) continue;
                marked = true;
                cue = next;
                highlight.Circle(cue, .88f);
            }
        }

        private void ClearForkTargets()
        {
            foreach (var unit in targets) RemoveDummy(unit);
            RemoveDummy(covered);
            covered = null;
            targets.Clear();
            hits.Clear();
        }

        private void RemoveDummy(DemoEnemy unit)
        {
            if (unit == null) return;
            game.Enemies.Remove(unit);
            unit.gameObject.SetActive(false);
            Object.Destroy(unit.gameObject);
        }

        internal bool IsFixture(DemoEnemy unit) => Current?.Job == FactoryJob.Fork && (unit == covered || targets.Contains(unit));

        internal void Contact(DemoEnemy unit, RecoveryHit hit)
        {
            if (Current?.Job != FactoryJob.Fork) return;
            if (unit == covered) screenedHit = true;
            if (!targets.Contains(unit)) return;
            if (Fit == LoaderFit.Stock && hit == RecoveryHit.Ram)
            {
                if (hits.Count == 0) deadline = time + Current.Seconds;
                hits.Add(unit);
                if (hits.Count == targets.Count) roundWon = true;
            }
            else if (Fit == LoaderFit.Rebound && hit == RecoveryHit.Rebound ||
                Fit == LoaderFit.Burst && hit == RecoveryHit.Burst)
                hits.Add(unit);
        }

        internal void ShotSettled()
        {
            if (Current?.Job != FactoryJob.Fork || Fit == LoaderFit.Stock) return;
            roundWon = hits.Count == targets.Count && !screenedHit;
            if (roundWon)
            {
                game.ShowHint(Fit == LoaderFit.Rebound ? "折返命中。" : "两台命中，墙后的靶机没受影响。", 2.3f);
                return;
            }
            slips++;
            shotMissed = true;
            game.ShowHint(screenedHit ? "打到墙后了。回黄框装料，落在墙前再试。" :
                "没全打中。回黄框装料，再看靶机的移动。", 3.1f);
        }
    }
}
