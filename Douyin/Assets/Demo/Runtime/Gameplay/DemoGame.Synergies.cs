using UnityEngine;

namespace NightShift
{
    public enum IndustrialSynergy
    {
        Furnace = 0, // 熔炉 (FlameScoop + OverloadFuel)
        Arc = 1,     // 电弧 (ChainArc + HighVoltageCharge)
        Missile = 2, // 导弹 (EmpDrop + ColdForge)
        Heavy = 3    // 重装 (TwinHammer + EmergencyRepair)
    }

    public sealed partial class DemoGame
    {
        private float furnaceAuraTimer;
        private int missileShotCounter;

        internal bool NextStageHighRisk => floorDanger;

        internal int SynergyCount(IndustrialSynergy s)
        {
            switch (s)
            {
                case IndustrialSynergy.Furnace:
                    return ModRank(RunModId.FlameScoop) + ModRank(RunModId.OverloadFuel);
                case IndustrialSynergy.Arc:
                    return ModRank(RunModId.ChainArc) + ModRank(RunModId.HighVoltageCharge);
                case IndustrialSynergy.Missile:
                    return ModRank(RunModId.EmpDrop) + ModRank(RunModId.ColdForge);
                default:
                    return ModRank(RunModId.TwinHammer) + ModRank(RunModId.EmergencyRepair);
            }
        }

        internal static string SynergyLabel(IndustrialSynergy s)
        {
            switch (s)
            {
                case IndustrialSynergy.Furnace: return "熔炉";
                case IndustrialSynergy.Arc: return "电弧";
                case IndustrialSynergy.Missile: return "导弹";
                default: return "重装";
            }
        }

        internal static string SynergyEffectSummary(IndustrialSynergy s, int count)
        {
            switch (s)
            {
                case IndustrialSynergy.Furnace:
                    return count >= 4 ? "叉车每 1.15 秒引爆一次火环" : "重铲引爆火焰冲击";
                case IndustrialSynergy.Arc:
                    return count >= 4 ? "每 2 次命中落雷，技能回转加快" : "击杀触发连锁电爆";
                case IndustrialSynergy.Missile:
                    return count >= 4 ? "叉车火箭额外增加 8 发" : "步行射击 8 次追加追踪弹";
                default:
                    return count >= 4 ? "叉车空降追加 3 发落锤" : "承伤降低 18%";
            }
        }

        private void TickSynergies(float dt)
        {
            if (!Playing) return;

            // Furnace 4-piece: Armed Forklift radiates an automatic molten fire-ring every 1.1s!
            if (ForkliftUltActive && loader != null && loader.Mounted && SynergyCount(IndustrialSynergy.Furnace) >= 4)
            {
                furnaceAuraTimer -= dt;
                if (furnaceAuraTimer <= 0f)
                {
                    furnaceAuraTimer = 1.15f;
                    Vector3 pos = loader.Position;
                    WorkshopVfx.PlayDropHammerBlast(pos, 3.2f, false);
                    for (int i = Enemies.Count - 1; i >= 0; i--)
                    {
                        DemoEnemy e = Enemies[i];
                        if (e == null || e.Body.IsDead || e.ForkControlled) continue;
                        if ((e.transform.position - pos).sqrMagnitude <= 4.2f * 4.2f)
                            HitWithLoader(e, 48f, pos, false);
                    }
                }
            }
        }

        private void OnPlayerShotSynergy(Vector3 muzzle, Vector3 direction)
        {
            if (SynergyCount(IndustrialSynergy.Missile) >= 2)
            {
                missileShotCounter++;
                if (missileShotCounter >= 8)
                {
                    missileShotCounter = 0;
                    LaunchRocketBarrage(muzzle + Vector3.up * 0.4f, direction, 1, 52f * OverclockDamageMultiplier);
                }
            }
        }

        private void OnEnemyKilledSynergy(DemoEnemy enemy)
        {
            if (enemy == null) return;
            // Arc 2-piece: Killing an enemy triggers an electric shock detonation!
            if (SynergyCount(IndustrialSynergy.Arc) >= 2)
            {
                Vector3 pos = enemy.Center;
                WorkshopVfx.PlayEmpSeismicWave(pos, 2.8f);
                for (int i = Enemies.Count - 1; i >= 0; i--)
                {
                    DemoEnemy other = Enemies[i];
                    if (other == null || other == enemy || other.Body.IsDead) continue;
                    if ((other.Center - pos).sqrMagnitude <= 3.6f * 3.6f)
                    {
                        HitWithLoader(other, 34f, pos, false);
                        if (!other.Body.IsDead && other.Body.Role != EnemyRole.Boss) other.Interrupt(0.55f);
                    }
                }
            }
        }

        private void OnForkliftDropSynergy(Vector3 pos)
        {
            // Heavy 4-piece: Forklift touchdown calls down 3 surrounding orbital mini-hammers!
            if (SynergyCount(IndustrialSynergy.Heavy) >= 4)
            {
                for (int i = 0; i < 3; i++)
                {
                    float ang = (i * 120f + 30f) * Mathf.Deg2Rad;
                    Vector3 offset = new Vector3(Mathf.Sin(ang) * 4.5f, 0f, Mathf.Cos(ang) * 4.5f);
                    TriggerOrbitalMiniHammer(pos + offset, 75f);
                }
            }
        }

        // ==================== POST-ROOM 2-GATE ROUTE CHOICE ====================

        internal void PickNextSectorGate(bool highRisk)
        {
            if (screen != "gate_choice" || !OnShift) return;
            ShiftLeg next = ShiftRoute.Next(shiftLeg);
            if (next == ShiftLeg.None) return;
            bool practice = practiceLeg != ShiftLeg.None;
            if (practice != settings.PracticeOnly) return;
            // A gate is consumed exactly once. Risk changes the next room's first offer,
            // not the account balance. Entry charge is a fixed percentage, not a kill.
            ShiftTicket ticket = practice ? GateTicket(next) : settings.Ticket;
            if (ticket == null || !ticket.AwaitingGate || ticket.Leg != next) return;
            float carry = ticket.EntryCharge;
            int oldA = ticket.OlderPerk, oldB = ticket.NewerPerk;
            GateUpgrade upgrade = OfferedPerk(highRisk);
            if (upgrade != GateUpgrade.None)
            {
                ticket.OlderPerk = oldB;
                ticket.NewerPerk = (int)upgrade;
            }
            ticket.FloorDanger = highRisk;
            ticket.AwaitingGate = false;
            if (!highRisk) ticket.EntryCharge = Mathf.Clamp01(carry + .35f);
            if (practice)
            {
                settings.Ticket = ticket;
                practiceLeg = next;
            }
            else if (!settings.TrySave())
            {
                ticket.AwaitingGate = true;
                ticket.EntryCharge = carry;
                ticket.FloorDanger = false;
                ticket.OlderPerk = oldA;
                ticket.NewerPerk = oldB;
                Sound?.Play("shield", .65f);
                UpdateHud();
                return;
            }
            EnterStop(ticket);
        }

        private void WriteSynergyAndPuzzleHud()
        {
            state.SynergyFurnace = Mathf.Min(4, SynergyCount(IndustrialSynergy.Furnace));
            state.SynergyArc = Mathf.Min(4, SynergyCount(IndustrialSynergy.Arc));
            state.SynergyMissile = Mathf.Min(4, SynergyCount(IndustrialSynergy.Missile));
            state.SynergyHeavy = Mathf.Min(4, SynergyCount(IndustrialSynergy.Heavy));
            state.CircuitShieldActive = CircuitShieldActive;
            state.CircuitShorted = CircuitShorted;
            state.CircuitProgress = CircuitProgress;
            state.CircuitNextIndex = circuitNextIndex;
            state.ActiveCircuitNodePos = ActiveCircuitNodePos;
        }
    }
}
