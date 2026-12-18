using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    internal enum YardPhase { Load, Offer, Rush, Checkout, Delivered }

    // The first bale is guaranteed pay. Only the named physical contacts can complete an overtime order.
    internal sealed class YardShift
    {
        internal const int BasePay = 100, LatePay = 60, RushPay = 300, BossPay = 200;
        internal static readonly Vector3 StartPoint = At(-7.3f, -7.7f);
        internal static readonly Vector3 Baffle = At(1.8f, 3.05f);
        private static readonly Vector3 FirstFeed = At(-7.3f, -4.0f);
        private readonly DemoGame game;
        private readonly DemoSettings settings;
        private readonly DemoEnemy[] targets = new DemoEnemy[2];
        private readonly Vector3[] sockets = new Vector3[2];
        private DemoEnemy feeder;
        private bool trick;
        private int lastBlast;
        private bool directMark;
        private float missUntil;
        private string miss;
        private float retrySpawn;

        internal YardShift(DemoGame game, DemoSettings settings, bool risky)
        {
            this.game = game;
            this.settings = settings;
            Limit = risky ? 32 : 45;
            Seconds = Limit;
        }

        internal YardPhase Phase { get; private set; }
        internal LoaderFit Fit { get; private set; } = LoaderFit.Stock;
        internal int Limit { get; }
        internal int ContractPay => Limit == 32 ? RushPay + 100 : RushPay;
        private int pattern;
        private int NextPattern(LoaderFit fit) => Mathf.Max(0, fit == LoaderFit.Burst ? settings.YardBurstClears : settings.YardBankClears) % 3;
        internal string LayoutFor(LoaderFit fit)
        {
            int p = NextPattern(fit);
            if (p == 0) return "定点靶";
            if (fit == LoaderFit.Rebound) return p == 1 ? "横移靶" : "纵移靶";
            return p == 1 ? "并行双机" : "交错双机";
        }
        internal float Seconds { get; private set; }
        internal bool RushCleared { get; private set; }
        internal int Pay { get; private set; }
        internal int BossBonus => RushCleared && game.YardBossDefeated ? BossPay : 0;
        internal int Total => Pay + BossBonus;
        internal bool NewBest { get; private set; }
        internal int Best => Fit == LoaderFit.Burst ? settings.YardBurstBest :
            Fit == LoaderFit.Rebound ? settings.YardBankBest : settings.YardBaseBest;
        internal string LastMiss => game.RunElapsed < missUntil ? miss : null;
        internal string Order => Fit == LoaderFit.Stock ? "首捆现结" : Fit == LoaderFit.Burst ? "双机同震" : "借墙回击";
        internal bool Ready => Phase == YardPhase.Checkout;
        internal int TargetCount => Fit == LoaderFit.Burst ? 2 : 1;
        internal DemoEnemy Target(int i) => Alive(targets[i]) ? targets[i] : null;
        internal Vector3 FeedPoint => Alive(feeder) ? feeder.transform.position : FirstFeed;
        internal Vector3 WallAim
        {
            get
            {
                Vector3 from = game.LoaderPosition;
                Vector3 target = Alive(targets[0]) ? targets[0].transform.position : sockets[0];
                float face = Baffle.x - .28f - .44f;
                float dx = 2f * face - target.x - from.x;
                float t = Mathf.Abs(dx) > .01f ? (face - from.x) / dx : .5f;
                Vector3 hit = At(face, Mathf.Clamp(Mathf.Lerp(from.z, target.z, t), Baffle.z - 3.7f, Baffle.z + 3.7f));
                return hit + (hit - from).normalized * .58f;
            }
        }
        internal bool IsTarget(DemoEnemy unit) => Phase == YardPhase.Rush && unit != null &&
            (unit == targets[0] || unit == targets[1]);
        private static bool Alive(DemoEnemy unit) => unit != null && !unit.Body.IsDead;

        internal void Begin() => Supply(FirstFeed);

        private void Supply(Vector3 point)
        {
            var def = EnemyCatalog.Get(EnemyRole.Chaser);
            def.Health = 55;
            def.Armor = 0;
            def.Speed = 0;
            def.Damage = 0;
            feeder = game.Spawn(EnemyRole.Chaser, point, configuration: def);
            if (feeder != null) feeder.Interrupt(300f);
        }

        internal void TakeBase()
        {
            if (Phase != YardPhase.Offer) return;
            Pay = BasePay;
            Phase = YardPhase.Checkout;
        }

        internal void Accept(LoaderFit fit)
        {
            if (Phase != YardPhase.Offer || fit == LoaderFit.Stock) return;
            Fit = fit;
            pattern = NextPattern(fit);
            Phase = YardPhase.Rush;
            if (fit == LoaderFit.Rebound)
            {
                DemoVisualFactory.CreateImpactBaffle(game.RunWorld, Baffle);
                Physics.SyncTransforms();
                sockets[0] = At(-2.05f, 6.2f);
            }
            else
            {
                sockets[0] = At(-2.2f, 4.3f);
                sockets[1] = At(1.55f, 4.45f);
            }
            MaintainTargets();
            Supply(RushFeed());
        }

        private Vector3 RushFeed()
        {
            Vector3 truck = game.LoaderPosition;
            Vector3 destination = Fit == LoaderFit.Rebound ? Baffle : (sockets[0] + sockets[1]) * .5f;
            Vector3 point = truck + (destination - truck).normalized * 2.8f;
            return At(Mathf.Clamp(point.x, -10f, 8f), Mathf.Clamp(point.z, -8.6f, 7.8f));
        }

        private void MaintainTargets()
        {
            for (int i = 0; i < TargetCount; i++)
            {
                if (Alive(targets[i])) continue;
                var kind = Fit == LoaderFit.Rebound ? EnemyRole.SlagSnail : i == 0 ? EnemyRole.RailCrab : EnemyRole.BellowsMoth;
                var def = EnemyCatalog.Get(kind);
                def.Health = 210;
                def.Speed = 0;
                def.Armor = 0;
                def.Damage = 4;
                def.AttackInterval = 4.5f;
                targets[i] = game.Spawn(kind, sockets[i], configuration: def);
                if (targets[i] != null) targets[i].Interrupt(2.8f + i);
            }
        }

        internal void Tick(float dt)
        {
            if (Phase == YardPhase.Rush)
            {
                Seconds = Mathf.Max(0f, Seconds - dt);
                if (pattern > 0) MoveMarkedUnits(dt);
                if (Seconds <= 0f && !game.LoaderShotInFlight)
                {
                    Pay = LatePay;
                    Phase = YardPhase.Checkout;
                    game.Sound.Play("dispatch_latch", .72f);
                    return;
                }
            }
            if (Phase != YardPhase.Load && Phase != YardPhase.Rush && !(Ready && RushCleared && !game.YardBossDefeated)) return;
            retrySpawn -= dt;
            if (retrySpawn > 0f) return;
            retrySpawn = .65f;
            if (Phase == YardPhase.Rush && !game.LoaderShotInFlight) MaintainTargets();
            if (game.ForkLoad == null && !game.LoaderShotInFlight && !Alive(feeder))
                Supply(Phase == YardPhase.Load ? FirstFeed : RushFeed());
        }

        private void MoveMarkedUnits(float dt)
        {
            float phase = (Limit - Seconds) * (pattern == 1 ? .84f : 1.14f);
            for (int i = 0; i < TargetCount; i++)
            {
                var unit = Target(i);
                if (unit == null) continue;
                var axis = Fit == LoaderFit.Rebound && pattern == 1 ? Vector3.right : Vector3.forward;
                float amplitude = Fit == LoaderFit.Burst && pattern == 2 ? 3.35f : 1.35f;
                float wave = Mathf.Sin(phase) * (i == 1 && pattern == 2 ? -1 : 1);
                Vector3 offset = sockets[i] + axis * (amplitude * wave) - unit.transform.position;
                offset.y = 0;
                unit.transform.position = game.MoveBody(unit.transform.position, Vector3.ClampMagnitude(offset, 4f * dt), .46f);
            }
        }

        internal void LaneHit(DemoEnemy unit, bool banked)
        {
            if (Fit != LoaderFit.Rebound || !IsTarget(unit)) return;
            if (banked) trick = true;
            else directMark = true;
        }

        internal void BlastHit(int marked)
        {
            if (Phase != YardPhase.Rush || Fit != LoaderFit.Burst) return;
            lastBlast = marked;
            if (marked == 2) trick = true;
        }

        internal void Landed(bool crushed)
        {
            if (Phase == YardPhase.Load && crushed)
            {
                Phase = YardPhase.Offer;
                game.Sound.Play("dispatch_latch", .8f);
            }
            else if (Phase == YardPhase.Rush && trick)
            {
                RushCleared = true;
                Pay = ContractPay + 2 * Mathf.FloorToInt(Seconds);
                Phase = YardPhase.Checkout;
                game.RewardYardTrick();
            }
            else if (Phase == YardPhase.Rush)
            {
                miss = Fit == LoaderFit.Burst ? "这次震到 " + lastBlast + "/2　再铲一台" :
                    directMark ? "这次是直击　让抛物先撞墙" : "折返线擦空了　再铲一台";
                missUntil = game.RunElapsed + 2.6f;
                directMark = false;
                lastBlast = 0;
            }
        }

        internal void Stamp()
        {
            if (!Ready) return;
            Phase = YardPhase.Delivered;
            NewBest = Total > Best;
            if (NewBest)
            {
                if (Fit == LoaderFit.Burst) settings.YardBurstBest = Total;
                else if (Fit == LoaderFit.Rebound) settings.YardBankBest = Total;
                else settings.YardBaseBest = Total;
            }
            if (RushCleared)
            {
                if (Fit == LoaderFit.Burst) settings.YardBurstClears++;
                else settings.YardBankClears++;
            }
            if (NewBest || RushCleared) settings.Save();
        }
    }
}
