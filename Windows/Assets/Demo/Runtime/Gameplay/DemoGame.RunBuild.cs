using System;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // Slot order is part of the checkpoint. Slots 4 and 5 are the reserve, oldest first.
        private readonly int[] modSlots = { -1, -1, -1, -1, -1, -1 };
        private readonly string[] slotLabels = new string[6];
        private static readonly string[] modNames = { "蓄能", "油箱", "火铲", "落锤", "雷击", "散射", "维修", "导弹" };
        private static readonly IndustrialSynergy[] modFamily = {
            IndustrialSynergy.Arc, IndustrialSynergy.Furnace, IndustrialSynergy.Furnace, IndustrialSynergy.Heavy,
            IndustrialSynergy.Arc, IndustrialSynergy.Missile, IndustrialSynergy.Heavy, IndustrialSynergy.Missile
        };
        private const int ActiveSlots = 4;
        private int swapSlot, draftSeed;
        private bool draftRare;

        private void RestoreRunBuild(ShiftTicket ticket)
        {
            ResetCampaignRunMods();
            floorDanger = ticket.FloorDanger;
            RestorePerks(ticket);
            forkliftCharge = float.IsNaN(ticket.EntryCharge) ? 0 : Mathf.Clamp01(ticket.EntryCharge);
            if (ticket.BuildSlots?.Length != modSlots.Length || ticket.BuildRanks?.Length != runModRanks.Length) return;
            int next = 0;
            foreach (int id in ticket.BuildSlots)
            {
                if (id < 0 || id >= runModRanks.Length || runModRanks[id] != 0 || ticket.BuildRanks[id] < 1) continue;
                modSlots[next++] = id;
                runModRanks[id] = Mathf.Min(ticket.BuildRanks[id], ModLimit);
            }
        }

        private int RocketCount(int rank, int familyLevel) =>
            6 + rank * 4 + (familyLevel >= 4 ? 8 : 0) + 2 * StageBoost(RunModId.EmpDrop);

        // Second-wave tempo reward. Never pauses combat or asks for input in a boss windup.
        private void PayWaveDividend()
        {
            waveDividend = true;
            int best = -1, level = 0;
            for (int i = 0; i < 4; i++)
            {
                int count = SynergyCount((IndustrialSynergy)i);
                if (count > level) { best = i; level = count; }
            }
            switch (best)
            {
                case (int)IndustrialSynergy.Furnace:
                    if (ForkliftUltActive)
                    {
                        forkliftTime = Mathf.Min(ForkliftMaxDuration, forkliftTime + 4);
                        forkliftCleaveCd = 0;
                        BattleNote("熔炉 · 重铲就绪，补充燃料");
                    }
                    else if (!ForkliftSummonReady)
                    {
                        AddForkliftCharge(.35f);
                        BattleNote("熔炉 · 补充叉车能量");
                    }
                    else
                    {
                        stageBoosts[(int)RunModId.OverloadFuel]++;
                        BattleNote("熔炉 · 叉车时长 +4 秒");
                    }
                    break;
                case (int)IndustrialSynergy.Arc:
                    PulseCooldown = ReelCooldown = 0;
                    Heat.Recover(Heat.Capacity);
                    BattleNote("电弧 · 震甲锤和回拉索就绪");
                    break;
                case (int)IndustrialSynergy.Heavy:
                    CraneCooldown = 0;
                    health = Mathf.Min(100f, health + 15);
                    BattleNote("重装 · 落锤就绪，回复生命");
                    break;
                default:
                    forkliftRocketCd = 0;
                    frenzyBoostTime += 6;
                    BattleNote("导弹 · 火箭就绪，速射 6 秒");
                    break;
            }
            Sound?.Play("install_rivet", .7f);
        }

        internal void OpenRunModDraft(bool forcePrismatic = false) => BeginDraft(forcePrismatic, stageKillDrafts);

        private void BeginDraft(bool rare, int reward)
        {
            if (hasActiveDraft) return;
            draftRare = rare;
            hasActiveDraft = true;
            // Do not draw from Unity's global RNG. Particle counts and previous rerolls
            // must not alter the next offer or make quitting a source of extra rerolls.
            draftSeed = unchecked(shiftSeed * 397 ^ (int)shiftLeg * 7919 ^ reward * 127);
            swapSlot = 0;
            for (int i = 1; i < ActiveSlots; i++)
                if (modSlots[i] >= 0 && runModRanks[modSlots[i]] < runModRanks[modSlots[swapSlot]]) swapSlot = i;
            int excluded = 0;
            for (int slot = 0; slot < activeDraft.Length; slot++)
            {
                int id = ChooseCandidate(slot, excluded, false);
                excluded |= 1 << id;
                activeDraft[slot] = NextCard((RunModId)id);
                // Only three prismatic parts exist. A refresh cannot give another
                // unique prismatic choice, so lock this control, never downgrade.
                activeDraftRerolled[slot] = rare;
            }
            RefreshCards();
            Sound?.Play("dispatch_switch", .8f);
            SetScreen("mod_draft");
        }

        private int ChooseCandidate(int slot, int excluded, bool reroll)
        {
            var rng = new System.Random(unchecked(draftSeed + 997 * slot + (reroll ? 17 : 0)));
            int best = -1, high = int.MinValue;
            for (int i = 0; i < runModRanks.Length; i++)
            {
                if ((excluded & (1 << i)) != 0) continue;
                RunModId id = (RunModId)i;
                bool rare = id == RunModId.ColdForge || id == RunModId.ChainArc || id == RunModId.TwinHammer;
                if (draftRare && !rare) continue;
                bool installed = ModRank(id) > 0;
                bool fresh = runModRanks[i] == 0;
                int score = rng.Next(100);
                switch (slot)
                {
                    // Develop the current setup, open another route, cover a weakness.
                    case 0:
                        if (installed) score += 200;
                        if (SynergyCount(modFamily[i]) > 0) score += 65;
                        break;
                    case 1:
                        if (!installed) score += 120;
                        if (fresh) score += 35;
                        break;
                    default:
                        if (id == RunModId.EmergencyRepair || id == RunModId.HighVoltageCharge ||
                            id == RunModId.OverloadFuel) score += 70;
                        if (SynergyCount(modFamily[i]) == 1 || SynergyCount(modFamily[i]) == 3) score += 50;
                        break;
                }
                if (runModRanks[i] == ModLimit) score -= 95;
                if (score > high) { best = i; high = score; }
            }
            return best;
        }

        internal void RerollRunMod(int slot)
        {
            if (!hasActiveDraft || draftRare || slot < 0 || slot >= activeDraft.Length || activeDraftRerolled[slot]) return;
            int excluded = 0;
            foreach (var card in activeDraft) excluded |= 1 << (int)card.Id;
            int id = ChooseCandidate(slot, excluded, true);
            if (id < 0) return;
            activeDraft[slot] = NextCard((RunModId)id);
            activeDraftRerolled[slot] = true;
            RefreshCards();
            Sound?.Play("dispatch_switch", .65f);
            UpdateHud();
        }

        // Exchange parked parts while the draft is paused. Swapping does not award
        // installation bonuses or change the next card roll. Finalize on card pick.
        private void SelectModSwap(int slot)
        {
            if (!hasActiveDraft || slot < 0 || slot >= modSlots.Length || modSlots[slot] < 0) return;
            if (slot < ActiveSlots) swapSlot = slot;
            else SwapMods(slot);
            RefreshCards();
            Sound?.Play("dispatch_switch", .55f);
            UpdateHud();
        }

        private void SwapMods(int slot)
        {
            int other = modSlots[slot];
            modSlots[slot] = modSlots[swapSlot];
            modSlots[swapSlot] = other;
        }

        private void RefreshCards()
        {
            for (int i = 0; i < modSlots.Length; i++)
            {
                int id = modSlots[i];
                slotLabels[i] = id < 0 ? null : modNames[id] + " " + runModRanks[id];
            }
            bool mustReplace = modSlots[3] >= 0;
            foreach (var card in activeDraft)
                if (ModRank(card.Id) > 0 || runModRanks[(int)card.Id] == ModLimit) mustReplace = false;
            // Never force a discard, even with a deck containing no prismatic parts.
            for (int i = 0; i < activeDraft.Length; i++)
                activeDraft[i] = NextCard(activeDraft[i].Id, mustReplace && i == 2);
        }

        private void InstallRunMod(int id)
        {
            int existing = Array.IndexOf(modSlots, id);
            if (existing >= ActiveSlots) SwapMods(existing);
            if (existing < 0)
            {
                int free = Array.IndexOf(modSlots, -1, 0, ActiveSlots);
                if (free >= 0) modSlots[free] = id;
                else
                {
                    if (modSlots[5] >= 0)
                    {
                        runModRanks[modSlots[4]] = 0;
                        modSlots[4] = modSlots[5];
                        modSlots[5] = -1;
                    }
                    modSlots[modSlots[4] < 0 ? 4 : 5] = modSlots[swapSlot];
                    modSlots[swapSlot] = id;
                }
            }
            runModRanks[id]++;
        }

        internal void PickRunMod(int slot)
        { if(PressRun&&pressChoice!=0){ApplyPress(slot);return;}
            if (!hasActiveDraft || slot < 0 || slot >= activeDraft.Length) return;
            RunModCard chosen = activeDraft[slot];
            if (chosen.Temporary) stageBoosts[(int)chosen.Id]++;
            else InstallRunMod((int)chosen.Id);
            hasActiveDraft = false;
            modDraftCooldown = roguelikeStageActive ? .5f : 28f;
            if (chosen.Id == RunModId.EmergencyRepair) health = Mathf.Min(100f, health + 25f);
            if (ForkliftUltActive)
            {
                if (chosen.Id == RunModId.OverloadFuel) forkliftTime += chosen.Temporary ? 4f : 6f;
                forkliftTime = Mathf.Min(ForkliftMaxDuration, forkliftTime);
                forkliftDurability = Mathf.Min(ForkliftMaxDurability, forkliftDurability);
            }
            Sound?.Play("install_rivet", .9f);
            SetScreen("hud");
            BattleNote(chosen.Temporary ? "本关 · " + chosen.Title : chosen.Title + "  Lv." + chosen.NextRank);
            UpdateHud();
        }

        private RunModCard NextCard(RunModId id, bool keepSlots = false)
        {
            int index = (int)id;
            int next = runModRanks[index] + 1;
            IndustrialSynergy family = modFamily[index];
            string label = SynergyLabel(family);
            int tier = DisplayTier(id);
            if (next > ModLimit || keepSlots)
            {
                string title, effect;
                switch (id)
                {
                    case RunModId.ColdForge: title = "冷锻加速"; effect = "步行武器和机炮\n射击间隔缩短12%"; break;
                    case RunModId.TwinHammer: title = "快速回转"; effect = "技能冷却速度提高20%"; break;
                    case RunModId.ChainArc: title = "电弧增压"; effect = "步行武器和叉车武器\n伤害提高15%"; break;
                    case RunModId.EmpDrop: title = "加挂弹仓"; effect = "叉车每轮多发射2枚火箭"; break;
                    case RunModId.FlameScoop: title = "加宽铲斗"; effect = "重铲范围扩大0.6米"; break;
                    case RunModId.HighVoltageCharge: title = "加速充能"; effect = "额外获得35%的基础充能"; break;
                    case RunModId.EmergencyRepair: title = "紧急检修"; effect = "立即回复25点生命\n叉车落地额外回复15点"; break;
                    default: title = "副油箱"; effect = "每次召唤叉车延长4秒"; break;
                }
                return new RunModCard(id, tier, "本关", title, effect, 0, "不占槽位", true);
            }

            int removed = ModRank(id) == 0 && modSlots[3] >= 0 ? modSlots[swapSlot] : -1;
            int before = SynergyCount(family);
            int after = before + next - ModRank(id);
            if (removed >= 0 && modFamily[removed] == family) after -= runModRanks[removed];
            string trade = removed < 0 ? $"{label}  {Mathf.Min(before,4)} → {Mathf.Min(after,4)}" :
                modNames[removed] + "转备用" + (modSlots[5] >= 0 && runModRanks[index] == 0 ? " · 舍弃" + modNames[modSlots[4]] : "");
            if (removed < 0 && before >= 4) trade = label + "已满";
            string tag = (tier == 2 ? "稀有" : tier == 1 ? "黄金" : "白银") + " · " + label;
            return DescribeModule(id,tier,tag,next,trade,before,after);
        }

        static int DisplayTier(RunModId id) => id == RunModId.ColdForge || id == RunModId.TwinHammer || id == RunModId.ChainArc
                ? 2 : id == RunModId.HighVoltageCharge || id == RunModId.EmergencyRepair ? 0 : 1;

        // Shared presentation for draft previews and the equipped module inspector.
        internal RunModCard InspectModule(int slot)
        {
            int i = modSlots[slot];
            if (i < 0) return default;
            var id = (RunModId)i;
            int n = SynergyCount(modFamily[i]);
            return DescribeModule(id, DisplayTier(id), SynergyLabel(modFamily[i]), runModRanks[i], "", n, n, true);
        }

        internal int ModuleFamily(RunModId id) => (int)modFamily[(int)id];
        internal string ModuleLocation => PressRun ? lineA.Goal(0).Split('·')[0].Trim()+$" · 第 {Mathf.Max(1,roguelikeWave)} 波次" :
            $"第 {Mathf.Max(1,roguelikeWave)} 波次 · {ShiftTicket.Place(shiftLeg)}";

        RunModCard DescribeModule(RunModId id,int tier,string tag,int next,string trade,int before,int after,bool current=false)
        {
            string name, summary;
            switch (id)
            {
                case RunModId.ColdForge:
                    name = "三联散射";
                    summary = $"机炮三联，步行伤害+{18 * next}%\n射击间隔缩短{Mathf.RoundToInt(100 * (1 - Mathf.Pow(.86f, next)))}%";
                    break;
                case RunModId.TwinHammer:
                    name = "轨道落锤";
                    summary = $"每命中6次或冲锋时落锤\n技能冷却速度+{25 * next}%";
                    break;
                case RunModId.ChainArc:
                    name = "高压雷击";
                    summary = $"每命中{(after >= 4 ? 2 : 4)}次落雷，打断小怪\n范围伤害{42 * next}，破绽增伤至80%";
                    break;
                case RunModId.EmpDrop:
                    name = "追踪导弹";
                    summary = current ? $"叉车火箭 {RocketCount(next, after)} 发\n步行时自动追射{1 + next}枚" : $"叉车火箭 {RocketCount(ModRank(id), before)} → {RocketCount(next, after)} 发\n步行时自动追射{1 + next}枚";
                    break;
                case RunModId.FlameScoop:
                    name = "烈焰重铲";
                    summary = $"重铲范围+{.6f * next:0.0}米\n冲撞引爆{60 * next}点范围伤害";
                    break;
                case RunModId.OverloadFuel:
                    name = "超载油箱";
                    summary = $"时长+{6 * next}秒，耐久+{90 * next}\n车伤+{35 * next}%，极限冲锋续1.5秒";
                    break;
                case RunModId.HighVoltageCharge:
                    name = "高压蓄能";
                    summary = $"叉车基础充能提高{35 * next}%\n极限闪避充能翻倍";
                    break;
                default:
                    name = "自动维修";
                    summary = $"立即回复25点生命\n叉车落地回复{15 * next}点";
                    break;
            }
            return new RunModCard(id, tier, tag, name, summary, next, trade);
        }
    }
}
