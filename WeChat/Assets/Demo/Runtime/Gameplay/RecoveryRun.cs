using System;
using System.Collections.Generic;
using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    [Serializable]
    public sealed class RecoveryRecords
    {
        [Serializable]
        public sealed class Entry
        {
            public int Best;
            public int Started;
            public int Finished;
            public int Cleared;
        }

        public Entry Rebound = new Entry();
        public Entry Burst = new Entry();
        public int RelayClears, RelayPot, RelayBest, RelayDepth;
        public LoaderFit RelayFirst = LoaderFit.Rebound;

        internal void CashRelay(int payout)
        {
            RelayBest = Math.Max(RelayBest, payout);
            RelayDepth = Math.Max(RelayDepth, RelayClears);
            RelayPot = RelayClears = 0;
        }

        internal Entry For(LoaderFit fit) => fit == LoaderFit.Burst ? Burst : Rebound;

        internal void Validate()
        {
            if (Rebound == null) Rebound = new Entry();
            if (Burst == null) Burst = new Entry();
            if (RelayFirst != LoaderFit.Burst) RelayFirst = LoaderFit.Rebound;
            RelayClears = Math.Max(0,RelayClears);
            RelayPot = Math.Max(0,RelayPot);
        }
    }

    internal enum RecoveryHit { Ram, Throw, Rebound, Burst }

    internal sealed class RecoveryRun
    {
        internal const int StartSeconds = 60;
        internal const int MaxSeconds = 75;
        internal const int ChainSeconds = 3;
        internal const int RamPoints = 55;
        internal const int ThrowPoints = 100;
        internal const int BankBonus = 65;
        internal const int BurstBonus = 35;
        internal const int ChainPoints = 55;
        internal const int TimePoints = 6;
        internal static readonly Vector3 StartPoint = At(-3.7f, -7.1f);

        // Positions are fixed so both parts can be compared run to run.
        private static readonly Vector3[][] Waves =
        {
            new[] { At(-3.7f, 1.4f), At(-3.7f, 4.35f) },
            new[] { At(-1.25f, 3.95f), At(1.6f, 2.25f), At(6.15f, 2.55f) },
            new[] { At(-6.4f, 3.35f), At(5.9f, .45f), At(7.15f, 3.3f), At(5.1f, 6.15f) }
        };

        private static readonly Vector3[] Feed = { At(-3.7f, -3.7f), At(.92f, -4.1f), At(-6.8f, .1f), At(8.6f, -.9f) };
        private const int TargetHealth = 68;
        private readonly DemoGame game;
        private readonly RecoveryRecords.Entry record;
        private readonly List<DemoEnemy> targets = new List<DemoEnemy>(4);
        private readonly List<DemoEnemy> ammo = new List<DemoEnemy>(3);
        private int feedIndex;
        private readonly RecoveryRecords relayBook;
        private readonly Dictionary<DemoEnemy, Vector3> anchors = new Dictionary<DemoEnemy, Vector3>();
        private int shotSplash;
        private bool signedTrick;
        internal int OrderNumber { get; }
        internal bool Relay => relayBook != null;
        internal int Carry { get; }
        internal int Payout { get; private set; }
        internal int ClockLimit => Relay ? Math.Max(20, 39-Math.Min(19,OrderNumber*2)) : StartSeconds;
        internal string Trick => Fit==LoaderFit.Rebound ? "借墙命中" : "一震双机";
        private int shotTargets;
        private float supplyIn, nextWaveIn = .75f, messageUntil;
        private string lastAction;

        internal RecoveryRun(DemoGame game, LoaderFit fit, RecoveryRecords.Entry record, RecoveryRecords relay = null)
        {
            this.game = game;
            this.record = record;
            Fit = fit;
            relayBook = relay;
            OrderNumber = relay == null ? 0 : Math.Min(10000000,relay.RelayClears + 1);
            Carry = relay?.RelayPot ?? 0;
            Seconds = ClockLimit;
            if (!Relay) record.Started++;
        }

        internal LoaderFit Fit { get; }
        internal static int WaveCount => Waves.Length;
        internal int Wave { get; private set; }
        internal int Score { get; private set; }
        internal float Seconds { get; private set; }
        internal int WaveSize => Waves[Wave].Length;
        internal IReadOnlyList<DemoEnemy> Targets => targets;
        internal int Hits { get; private set; }
        internal int Rebounds { get; private set; }
        internal int Splash { get; private set; }
        internal int BestShot { get; private set; }
        internal int BonusSeconds { get; private set; }
        internal int TimeScore { get; private set; }
        internal bool Closed { get; private set; }
        internal bool Cleared { get; private set; }
        internal bool NewBest { get; private set; }
        internal int Best => Relay ? relayBook.RelayBest : record.Best;
        internal LoaderFlight.AimPath? AimPath => game.RecoveryAim;
        internal string Feedback => game.RunElapsed < messageUntil ? lastAction : null;
        internal string Grade => !Cleared ? "—" : Score >= 1450 ? "S" : Score >= 1160 ? "A" : Score >= 880 ? "B" : "C";

        internal void Begin()
        {
            OpenWave(Relay ? (OrderNumber-1)%Waves.Length : 0);
            Supply();
            Supply();
        }

        private void OpenWave(int index)
        {
            Wave = index;
            foreach (Vector3 point in Waves[index])
            {
                EnemyDefinition data = EnemyCatalog.Get(EnemyRole.Gunner);
                data.Health = TargetHealth;
                data.Armor = 0;
                data.Speed = 0;
                data.Damage = 5f + index;
                data.AttackInterval = 3.15f - index * .3f;
                DemoEnemy unit = game.Spawn(EnemyRole.Gunner, point, configuration: data);
                if (unit == null) throw new InvalidOperationException("Recovery target obstructed at " + point);
                unit.Interrupt(.9f + (targets.Count % 3) * .37f);
                targets.Add(unit);
                if (Relay) anchors[unit] = unit.transform.position;
            }
            nextWaveIn = .75f;
        }

        private void Supply()
        {
            var data = EnemyCatalog.Get(EnemyRole.Chaser);
            data.Speed = 1.92f;
            data.Damage = 4f;
            data.Health = 42f;
            for (int i = 0; i < Feed.Length; i++)
            {
                Vector3 point = Feed[feedIndex++ % Feed.Length];
                if ((game.Player.position - point).sqrMagnitude < 3.25f) continue;
                DemoEnemy unit = game.Spawn(EnemyRole.Chaser, point, configuration: data);
                if (unit != null)
                {
                    ammo.Add(unit);
                    return;
                }
            }
        }

        internal bool IsTarget(DemoEnemy enemy) => targets.Contains(enemy);

        internal bool Hit(DemoEnemy target, RecoveryHit method)
        {
            if (Closed || !targets.Remove(target)) return false;
            Hits++;
            int points = method == RecoveryHit.Ram ? RamPoints : ThrowPoints;
            if (method != RecoveryHit.Ram) shotTargets++;
            switch (method)
            {
                case RecoveryHit.Rebound:
                    Rebounds++;
                    if (Relay && !signedTrick) { signedTrick=true; points+=160; }
                    points += BankBonus;
                    Publish("折返命中  +" + points);
                    break;
                case RecoveryHit.Burst:
                    Splash++;
                    shotSplash++;
                    points += BurstBonus;
                    Publish("爆震波及  +" + points);
                    break;
                default:
                    Publish(method == RecoveryHit.Ram ? "冲撞  +" + points : "甩投  +" + points);
                    break;
            }

            Score += points;
            return true;
        }

        internal void FinishShot()
        {
            if (Closed) return;
            if (Relay && !signedTrick && shotSplash>=2) { signedTrick=true; Score+=160; }
            shotSplash=0;
            BestShot = Mathf.Max(BestShot, shotTargets);
            if (shotTargets >= 2)
            {
                int bonus = ChainPoints * (shotTargets - 1);
                int seconds = ChainSeconds * (shotTargets - 1);
                float previous = Seconds;
                Seconds = Mathf.Min(MaxSeconds, Seconds + seconds);
                int added = Mathf.CeilToInt(Seconds - previous - .0001f);
                BonusSeconds += added;
                Score += bonus;
                string time = added > 0 ? "  +" + added + " 秒" : "";
                Publish("一投 " + shotTargets + " 台  +" + bonus + time);
                game.Sound.Play("dispatch_latch", .78f);
            }
            shotTargets = 0;
        }

        private void Publish(string message)
        {
            lastAction = message;
            messageUntil = game.RunElapsed + 2.15f;
        }

        internal void Tick(float dt)
        {
            if (Closed) return;
            Seconds = Mathf.Max(0f, Seconds - dt);
            if (Relay && OrderNumber>1 && dt>0)
            {
                float age=game.RunElapsed;
                for(int i=0;i<targets.Count;i++)
                {
                    var target=targets[i];
                    if(target==null || target.ForkControlled) continue;
                    var anchor=anchors[target];
                    float phase=age*(.68f+.07f*Mathf.Min(OrderNumber,8))+anchor.x*.71f;
                    var axis=OrderNumber%3==0 ? Vector3.forward : Vector3.right;
                    var goal=anchor+axis*(Mathf.Sin(phase)*(OrderNumber%3==1 ? 1.65f : .98f));
                    var delta=Vector3.ClampMagnitude(goal-target.transform.position,dt*2.4f);
                    target.transform.position=game.MoveBody(target.transform.position,delta,.48f);
                }
            }
            if (targets.Count == 0 && !game.LoaderShotInFlight)
            {
                if (Relay || Wave + 1 == Waves.Length)
                {
                    game.EndRecovery(true);
                    return;
                }

                nextWaveIn -= dt;
                if (nextWaveIn <= 0 && Seconds > 0)
                {
                    OpenWave(Wave + 1);
                    game.Sound.Play("dispatch_switch", .74f);
                }
            }

            // A shot released before the buzzer can settle, including any time it earns.
            if (Seconds <= 0f && !game.LoaderShotInFlight)
            {
                game.EndRecovery(false);
                return;
            }

            supplyIn -= dt;
            if (supplyIn > 0f || Seconds <= 0f) return;
            supplyIn = .8f;
            int available = 0;
            ammo.RemoveAll(unit => unit == null || unit.Body.IsDead);
            foreach (DemoEnemy unit in ammo)
                if (!unit.ForkControlled) available++;
            if (available < 2 && ammo.Count < 3) Supply();
        }

        internal void Seal(bool cleared)
        {
            if (Closed) return;
            Closed = true;
            Cleared = cleared;
            if (Relay)
            {
                if (cleared)
                {
                    TimeScore = Mathf.FloorToInt(Seconds)*TimePoints;
                    Score += TimeScore;
                    Payout = (int)Math.Min(int.MaxValue,(long)Carry+Score);
                    relayBook.RelayClears = OrderNumber;
                    relayBook.RelayPot = Payout;
                }
                else
                {
                    Payout = Carry/2;
                    NewBest=Payout>relayBook.RelayBest;
                    relayBook.CashRelay(Payout);
                }
                return;
            }
            if (cleared)
            {
                TimeScore = Mathf.FloorToInt(Seconds) * TimePoints;
                record.Cleared++;
            }
            Score += TimeScore;
            record.Finished++;
            NewBest = Score > record.Best;
            if (NewBest) record.Best = Score;
        }
    }
}
