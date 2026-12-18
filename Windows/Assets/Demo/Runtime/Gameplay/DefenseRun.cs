using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal sealed class DefenseRun
    {
        private static readonly EnemyRole[][] Crews =
        {
            new[] { EnemyRole.Chaser, EnemyRole.Dasher, EnemyRole.Gunner },
            new[] { EnemyRole.Shield, EnemyRole.Chaser, EnemyRole.KilnCrawler, EnemyRole.Repair },
            new[] { EnemyRole.PressForeman, EnemyRole.Chaser, EnemyRole.Dasher },
            new[] { EnemyRole.CableHound, EnemyRole.CableHound, EnemyRole.ArcSpider, EnemyRole.Carrier },
            new[] { EnemyRole.ClampWalker, EnemyRole.RailCrab, EnemyRole.Shield, EnemyRole.Repair, EnemyRole.Gunner },
            new[] { EnemyRole.SwitchWarden, EnemyRole.KilnCrawler, EnemyRole.ArcSpider },
            new[] { EnemyRole.RailCrab, EnemyRole.CableHound, EnemyRole.ClampWalker, EnemyRole.Carrier, EnemyRole.Repair },
            new[] { EnemyRole.Dasher, EnemyRole.SlagSnail, EnemyRole.BellowsMoth, EnemyRole.ArcSpider, EnemyRole.Shield },
            new[] { EnemyRole.NightShunter, EnemyRole.ClampWalker, EnemyRole.Repair, EnemyRole.Chaser }
        };
        private static readonly Vector3[] Entry =
        {
            ShiftWorld.At(-9.4f, 4.6f), ShiftWorld.At(-5f, 9.4f), ShiftWorld.At(0f, 9.9f),
            ShiftWorld.At(5f, 9.1f), ShiftWorld.At(10f, 4.2f), ShiftWorld.At(11.4f, -.3f)
        };
        internal static readonly Vector3 Gate = ShiftWorld.At(0, -6.1f);
        private static readonly Vector3 Repair = Gate + ShiftWorld.At(-3.7f, .25f);
        private static readonly Vector3 Supply = Gate + ShiftWorld.At(3.65f, .25f);

        private readonly DemoGame game;
        private readonly List<DemoEnemy> attackers = new List<DemoEnemy>(6);
        private readonly Transform repairLamp, supplyLamp, shutter;
        private readonly GroundOutline defenseArea;
        private float nextSpawn, nextHit;
        private int sent, score;
        internal float Integrity { get; private set; } = 100f;
        internal int Wave { get; private set; } = 1;
        internal int Cleared { get; private set; }
        internal int Score => score + Mathf.RoundToInt(Integrity) * Cleared;
        internal static int WaveCount => Crews.Length;
        internal bool Closed { get; private set; }
        internal bool Resting { get; private set; }
        internal DemoEnemy Chief
        {
            get
            {
                foreach (DemoEnemy enemy in attackers)
                    if (Alive(enemy) && EnemyCatalog.IsStationChief(enemy.Body.Role)) return enemy;
                return null;
            }
        }

        internal DefenseRun(DemoGame game)
        {
            this.game = game;
            Transform world = game.RunWorld;
            shutter = DemoVisualFactory.FreightDoor(world, Gate + Vector3.back * 1.35f);
            repairLamp = DemoVisualFactory.FactoryConsole(world, Repair, false);
            supplyLamp = DemoVisualFactory.FactoryConsole(world, Supply, true);
            repairLamp.gameObject.SetActive(false);
            supplyLamp.gameObject.SetActive(false);
            defenseArea = new GroundOutline(world, "Cargo gate", DemoGame.Energy, .08f);
            defenseArea.Circle(Gate + Vector3.forward * .6f, 2.35f);
            nextSpawn = 1.18f;
        }

        private static bool Alive(DemoEnemy target) => target != null && !target.Body.IsDead;

        internal static bool AttacksGate(EnemyRole role) =>
            role is EnemyRole.Chaser or EnemyRole.Dasher or EnemyRole.CableHound or EnemyRole.Shield
                or EnemyRole.ClampWalker or EnemyRole.NightShunter;

        private bool CloseTo(Vector3 point, float radius) =>
            (game.Player.position - point).sqrMagnitude <= radius * radius;

        internal Vector3 Controls => CloseTo(Repair, 1.9f) ? Repair : Supply;
        internal string Prompt()
        {
            if (!Resting || Closed) return null;
            if (CloseTo(Repair, 1.9f)) return "修门";
            return CloseTo(Supply, 1.9f) ? "领补给" : null;
        }

        internal bool Use()
        {
            string prompt = Prompt();
            if (prompt == null) return false;
            if (prompt == "修门")
            {
                Integrity = Mathf.Min(100f, Integrity + 33f);
                game.Recharge(10f, 40f);
                DemoEffects.MetalContact(Gate + Vector3.up, Vector3.forward, false);
            }
            else game.DefenseSupply();
            game.Sound.Play("dispatch_latch", .81f);
            Resting = false;
            Wave++;
            sent = 0;
            nextSpawn = 1.01f;
            repairLamp.gameObject.SetActive(false);
            supplyLamp.gameObject.SetActive(false);
            return true;
        }

        internal void Tick(float dt)
        {
            if (Closed || Resting || dt <= 0f) return;
            EnemyRole[] crew = Crews[Wave - 1];
            if (sent < crew.Length)
            {
                nextSpawn -= dt;
                if (nextSpawn <= 0f)
                {
                    EnemyRole role = crew[sent];
                    int lane = (Wave * 2 + sent * 5) % Entry.Length;
                    DemoEnemy unit = game.Spawn(role, Entry[lane]);
                    if (unit != null) attackers.Add(unit);
                    sent++;
                    nextSpawn = .83f;
                }
            }

            int intruders = 0, living = 0;
            float pressure = 0f;
            foreach (DemoEnemy enemy in attackers)
            {
                if (!Alive(enemy)) continue;
                living++;
                if (!AttacksGate(enemy.Body.Role) || !enemy.CanBlockFactoryWork ||
                    (enemy.transform.position - Gate).sqrMagnitude > 2.7f * 2.7f) continue;
                intruders++;
                pressure += EnemyCatalog.IsStationChief(enemy.Body.Role) ? 7f : 3.75f;
            }
            if (intruders > 0)
            {
                Integrity = Mathf.Max(0f, Integrity - pressure * dt);
                nextHit -= dt;
                if (nextHit <= 0f)
                {
                    nextHit = .76f;
                    var contact = Gate + Vector3.up * .8f;
                    DemoEffects.MetalContact(contact, Vector3.forward, true);
                    game.Sound.PlayContact("impact", contact, .67f);
                    defenseArea.Colorize(DemoGame.Danger);
                }
            }
            else defenseArea.Colorize(DemoGame.Energy);
            if (Integrity <= 0f)
            {
                shutter.localRotation = Quaternion.Euler(-14f, 0f, -7f);
                DemoEffects.TankRupture(Gate, 3.4f);
                game.EndDefense(false, "货门被撞开了");
                return;
            }
            if (sent < crew.Length || living > 0) return;
            score += attackers.Count * 100 + 250;
            Cleared = Wave;
            attackers.Clear();
            game.RecordDefense();
            if (Wave == WaveCount) { game.EndDefense(true); return; }
            Resting = true;
            repairLamp.gameObject.SetActive(true);
            supplyLamp.gameObject.SetActive(true);
            game.Sound.Play("objective", .79f);
        }

        internal void Seal() { Closed = true; }
    }
}
