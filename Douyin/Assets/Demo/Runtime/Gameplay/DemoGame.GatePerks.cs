using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // Permanent save IDs. Each pair belongs to a milestone, safe / elite.
        private enum GateUpgrade
        {
            None = 0, Refuel = 1, ThunderDash = 2, QuickHoist = 3, HotHammer = 4,
            Capacitor = 5, HotLanding = 6, Salvage = 7, Stampede = 8, Insurance = 9, Redline = 10
        }

        private static readonly string[] perkNames = {
            "", "回油", "闪击", "快卷", "火雨", "回收电池", "速攻", "解围", "追击", "保险", "红线"
        };
        private static readonly string[] perkNotes = {
            null, "回油 · 叉车冲锋续1秒，最多3秒", "闪击 · 叉车冲锋时前方落雷",
            "快卷 · 砸中两台，落锤冷却减4秒", "火雨 · 热锤命中追加3枚火箭",
            "回收电池 · 车毁保留50%充能", "速攻 · 叉车落地后速射6秒",
            "解围 · 每击破3台刷新震甲锤", "追击 · 每4连杀追加落锤",
            "保险 · 每关抵挡一次致命伤", "红线 · 半热以上步行伤害+60%"
        };

        private GateUpgrade olderPerk, newerPerk;
        private bool insuranceSpent, hammerChain;
        private float recoveredFuel;

        private GateUpgrade OfferedPerk(bool risk)
        {
            int stage = ShiftRoute.Number(shiftLeg);
            return stage >= 5 && stage <= 25 && stage % 5 == 0
                ? (GateUpgrade)(stage / 5 * 2 - (risk ? 0 : 1)) : GateUpgrade.None;
        }

        internal string GatePerk(bool risk) => perkNotes[(int)OfferedPerk(risk)];

        internal string PerkLoadout()
        {
            if (newerPerk == GateUpgrade.None) return null;
            string latest = perkNames[(int)newerPerk];
            if (olderPerk == GateUpgrade.None) return "在用  " + latest;
            string first = perkNames[(int)olderPerk];
            return screen == "gate_choice" && OfferedPerk(false) != GateUpgrade.None
                ? $"换下 {first}   保留 {latest}" : $"在用  {first} / {latest}";
        }

        private bool HasPerk(GateUpgrade perk) => newerPerk == perk || olderPerk == perk;

        private void RestorePerks(ShiftTicket ticket)
        {
            // A pending gate can contain only choices made before the completed room.
            int completed = ShiftRoute.Number(ticket.Leg) - (ticket.AwaitingGate ? 2 : 1);
            int last = Mathf.Min(10, completed / 5 * 2);
            if (ticket.NewerPerk < 1 || ticket.NewerPerk > last) return;
            newerPerk = (GateUpgrade)ticket.NewerPerk;
            if (ticket.OlderPerk > 0 && (ticket.OlderPerk - 1) / 2 < (ticket.NewerPerk - 1) / 2)
                olderPerk = (GateUpgrade)ticket.OlderPerk;
        }

        private void DashPerk(Vector3 pos, Vector3 direction)
        {
            if (HasPerk(GateUpgrade.Refuel) && recoveredFuel < 3f)
            {
                float seconds = Mathf.Min(1f, Mathf.Min(3f - recoveredFuel, ForkliftMaxDuration - forkliftTime));
                if (seconds > 0f)
                {
                    recoveredFuel += seconds;
                    forkliftTime += seconds;
                    BattleNote("回油 · 叉车续航延长", .8f);
                }
            }
            else if (HasPerk(GateUpgrade.ThunderDash))
                TriggerStormThunderbolt(pos + direction * 3.5f, 88f);
        }

        private void KillPerk(DemoEnemy victim)
        {
            if (HasPerk(GateUpgrade.Salvage) && runTotalKills % 3 == 0)
            {
                if (PulseCooldown > 0) BattleNote("解围 · 震甲锤就绪", .9f);
                PulseCooldown = 0;
            }
            // Guard against recursive group kills resolving the same hammer twice.
            if (!HasPerk(GateUpgrade.Stampede) || killCombo % 4 != 0 || hammerChain || victim == null) return;
            hammerChain = true;
            try { TriggerOrbitalMiniHammer(victim.Center, 160f); }
            finally { hammerChain = false; }
        }

        private bool UseInsurance(float damage)
        {
            if (insuranceSpent || !HasPerk(GateUpgrade.Insurance) || health <= 0 || damage < health) return false;
            insuranceSpent = true;
            health = 25f;
            invulnerable = Mathf.Max(invulnerable, 1.5f);
            DemoEffects.CoolingDischarge(PlayerCenter, Player.right);
            Sound?.Play("shield", .85f);
            BattleNote("保险已触发 · 剩余25生命", 2.2f);
            return true;
        }
    }
}
