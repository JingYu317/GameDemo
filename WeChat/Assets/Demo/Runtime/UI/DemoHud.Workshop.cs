using System.Globalization;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private enum BenchPage { Inspect, Compare, Installed, Material }

        private const float WorkshopWidth = 576;
        private const string MaterialName = "拆机零件";
        private static readonly Color Copper = Hex(0xC8915B);
        private static readonly Color Deficit = Hex(0xE4A596);
        private static readonly string[] MasteryNotes =
        {
            "连射间隔缩短 22%", "锯片碰墙弹回一次", "电弧额外跳向一台敌机", "爆炸半径扩大 18%"
        };

        private Texture2D materialIcon;
        private BenchPage benchPage, materialReturn;
        private int quotedRank, quotedCost;
        private float installedAt;
        private bool workshopSaveError;
        private bool BenchHasWeapon => tool < 3 || tool == RivetTool;
        private ModuleKind BenchWeapon => tool == RivetTool ? ModuleKind.Rivet : (ModuleKind)(tool + 1);
        private float InstallationAge => Time.unscaledTime - installedAt;
        private float BenchFlash => benchPage == BenchPage.Installed
            ? Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.08f, .55f, InstallationAge)) : 0;

        private void OpenUpgradeBench()
        {
            if (!EquipmentOpen || !BenchHasWeapon || benchPage == BenchPage.Material) return;
            WorkshopProgress progress = state.GearSettings.Workshop;
            quotedCost = progress.Cost(BenchWeapon);
            if (quotedCost == 0) return;
            quotedRank = progress.Rank(BenchWeapon);
            benchPage = BenchPage.Compare;
            workshopSaveError = false;
            MenuCue("dispatch_switch", .50f);
            ResetNavigation("upgrade-cancel");
        }

        private void OpenMaterialsWallet()
        {
            if (!EquipmentOpen || benchPage == BenchPage.Material) return;
            materialReturn = benchPage;
            benchPage = BenchPage.Material;
            ResetInspection();
            ResetNavigation("return-materials");
            MenuCue("dispatch_switch", .48f);
        }

        private bool BackFromWorkshopPage()
        {
            if (benchPage == BenchPage.Inspect) return false;
            bool material = benchPage == BenchPage.Material;
            benchPage = material ? materialReturn : BenchPage.Inspect;
            if (material) ResetInspection();
            ResetNavigation(material ? "parts-wallet" : "gear-upgrade");
            return true;
        }

        internal bool CanInstallUpgrade(ModuleKind weapon, int rank) =>
            EquipmentOpen && benchPage == BenchPage.Compare && BenchHasWeapon &&
            BenchWeapon == weapon && quotedRank == rank;

        internal void UpgradeInstalled()
        {
            installedAt = Time.unscaledTime;
            benchPage = BenchPage.Installed;
            workshopSaveError = false;
            ResetNavigation("upgrade-done");
        }

        internal void WorkshopSaveFailed() => workshopSaveError = true;

        private void WorkshopName(string name) =>
            displayType.Label(name, new Rect(MenuLeft - 3, top + 146, WorkshopWidth - 116, 86), 64, MenuPaper, tracking: 2.0f, shadow: true);

        private void MaterialArt(Rect bounds, float opacity = 1) =>
            draw.ArtRegion(materialIcon, bounds, new Rect(0, 0, 1, 1), Alpha(Color.white, opacity));

        // Frameless floating resource counter (zero rectangular SaaS box!)
        private void PaintMaterialsWallet(int balance)
        {
            var hit = new Rect(left + 1188, top + 50, 296, 56);
            Register("parts-wallet", hit, "@parts-wallet");
            float focus = FocusAmount("parts-wallet");
            draw.Feather(new Rect(hit.x - 24, hit.y - 10, hit.width + 48, hit.height + 20), Alpha(Black, .66f));
            MaterialArt(new Rect(hit.x + 8, hit.center.y - 26, 52, 52));
            displayType.Label(MaterialName, new Rect(hit.x + 68, hit.y - 1, 128, hit.height), 19.5f, MenuMuted, tracking: 1.0f);
            if (benchPage == BenchPage.Installed)
                balance += Mathf.RoundToInt(quotedCost * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .53f, InstallationAge))));
            displayType.Label(balance.ToString(CultureInfo.InvariantCulture), new Rect(hit.xMax - 104, hit.y - 1, 70, hit.height),
                32, MenuAmber, TextSide.Right, tracking: 1.0f, shadow: true);
            Chevron(new Vector2(hit.xMax - 16, hit.center.y - 1), false, focus > 0 ? MenuAmber : MenuMuted);
        }

        private void PaintMaterialDetail(int balance, float x)
        {
            WorkshopName(MaterialName);
            IndustrialRule(x, top + 242, WorkshopWidth, true);
            type.Paint("用于主武器强化升级。", new Rect(x, top + 260, WorkshopWidth, 44), 22, MenuMuted);

            var inventory = new Rect(x, top + 332, 420, 98);
            ConsoleCase(inventory);
            MaterialArt(new Rect(inventory.x + 18, inventory.y + 12, 76, 76));
            displayType.Label("持有", new Rect(inventory.x + 108, inventory.y, 92, inventory.height), 21, MenuMuted, tracking: 1.2f);
            displayType.Label(balance.ToString(CultureInfo.InvariantCulture), new Rect(inventory.x + 210, inventory.y, 162, inventory.height),
                44, MenuAmber, TextSide.Right, shadow: true);
            type.Label("首次通关主线关卡时获得", new Rect(x, top + 458, WorkshopWidth, 40), 20.5f, MenuMuted);
            MenuBack("return-materials", "@bench-back");
        }

        // Open frameless AAA weapon stat editorial layout (ZERO boxed stat card!)
        private void PaintWeaponBench(WorkshopProgress progress, float x)
        {
            ModuleKind weapon = BenchWeapon;
            int rank = progress.Rank(weapon);
            bool maxed = rank == WorkshopProgress.MaxRank;

            float y = top + 320;
            draw.Feather(new Rect(x - 36, y - 24, WorkshopWidth + 72, 232), Alpha(Black, .68f));

            displayType.Label("强化等级", new Rect(x, y + 6, 108, 32), 18.5f, MenuMuted, tracking: 1.2f);
            displayType.Label($"{rank} / {WorkshopProgress.MaxRank}", new Rect(x + 110, y + 2, 114, 38),
                32, MenuPaper, tracking: 1.0f, shadow: true);
            PaintRankRail(new Rect(x + WorkshopWidth - 252, y + 18, 252, 8), rank, rank);

            draw.Fill(new Rect(x, y + 54, WorkshopWidth, 1f), Alpha(MenuPaper, .18f));

            float statW = (WorkshopWidth - 48f) * .5f;
            PaintBenchStat("基础伤害", PlayerLoadout.RankDamage(weapon, rank), new Rect(x, y + 68, statW, 40));
            draw.Fill(new Rect(x + WorkshopWidth * .5f, y + 76, 1.5f, 24), Alpha(MenuPaper, .24f));
            PaintBenchStat("开火热量", PlayerLoadout.RankHeat(weapon, rank), new Rect(x + WorkshopWidth * .5f + 22, y + 68, statW, 40));

            draw.Stroke(new Vector2(x, y + 126), new Vector2(x + 48, y + 126), 2f, maxed ? MenuTeal : MenuAmber);
            type.Label((maxed ? "满级质变已解锁 · " : "满级质变解锁 · ") + MasteryNotes[(int)weapon],
                new Rect(x, y + 136, WorkshopWidth, 34), 19f, maxed ? MenuTeal : MenuPaper);

            var equip = new Rect(x, top + 518, 206, 58);
            bool equipped = state.ReadyWeapon == weapon;
            MenuLatch("gear-equip", equipped ? "已装备" : "装备", $"gear:weapon:{(int)weapon}", equip,
                primary: false, glyph: BenchGlyphs[tool], enabled: !equipped);
            if (!maxed)
                MenuPrimary("gear-upgrade", "强化升级", "@weapon-compare",
                    new Rect(x + 222, equip.y, WorkshopWidth - 222, equip.height), MillGlyph.Equipment);
        }

        private void PaintBenchStat(string label, float value, Rect bounds)
        {
            type.Label(label, new Rect(bounds.x, bounds.y, 112, bounds.height), 19.5f, MenuMuted);
            displayType.Label(Stat(value), new Rect(bounds.x + 108, bounds.y, bounds.width - 108, bounds.height),
                28, MenuPaper, TextSide.Right, tracking: 0.8f, shadow: true);
        }

        private void PaintUpgradeBench(WorkshopProgress progress, float x)
        {
            ModuleKind weapon = BenchWeapon;
            int target = quotedRank + 1;
            bool installed = benchPage == BenchPage.Installed;
            bool affordable = progress.Parts >= quotedCost;
            bool unlock = target == WorkshopProgress.MaxRank;

            WorkshopName(BenchNames[tool]);
            IndustrialRule(x, top + 242, WorkshopWidth, true);
            float flash = BenchFlash;
            if (flash > 0)
                draw.Feather(new Rect(x - 22, top + 245, WorkshopWidth + 44, 140), Alpha(MenuAmber, .36f * flash));

            float cy = top + 266;
            draw.Feather(new Rect(x - 36, cy - 20, WorkshopWidth + 72, 248), Alpha(Black, .72f));

            displayType.Label("强化等级", new Rect(x, cy + 4, 108, 34), 18.5f, MenuMuted, tracking: 1.2f);
            displayType.Label($"{quotedRank}  →  {target}", new Rect(x + 110, cy, 152, 40),
                32, installed ? MenuTeal : MenuPaper, tracking: 1.0f, shadow: true);
            PaintRankRail(new Rect(x + WorkshopWidth - 252, cy + 16, 252, 8), installed ? target : quotedRank, target);
            draw.Fill(new Rect(x, cy + 52, WorkshopWidth, 1f), Alpha(MenuPaper, .18f));

            type.Label(installed ? "升级前" : "当前", new Rect(x + 296, cy + 62, 92, 24), 17f, MenuMuted, TextSide.Right);
            type.Label(installed ? "已升级" : "升级后", new Rect(x + WorkshopWidth - 96, cy + 62, 96, 24), 17f, MenuAmber, TextSide.Right);
            CompareBenchStat("基础伤害", PlayerLoadout.RankDamage(weapon, quotedRank), PlayerLoadout.RankDamage(weapon, target), x, WorkshopWidth, cy + 92);
            CompareBenchStat("开火热量", PlayerLoadout.RankHeat(weapon, quotedRank), PlayerLoadout.RankHeat(weapon, target), x, WorkshopWidth, cy + 124);
            if (unlock)
                type.Label((installed ? "已解锁 · " : "满级解锁 · ") + MasteryNotes[(int)weapon],
                    new Rect(x, cy + 156, WorkshopWidth, 26), 18.5f, MenuAmber);

            float costY = top + 462;
            draw.Fill(new Rect(x, costY - 8, WorkshopWidth, 1f), Alpha(MenuPaper, .18f));
            MaterialArt(new Rect(x, costY + 2, 48, 48));
            displayType.Label(MaterialName, new Rect(x + 58, costY, 136, 52), 19.5f, MenuPaper, tracking: 1.0f);
            displayType.Label($"{(installed ? "已用" : "消耗")} {quotedCost}", new Rect(x + 206, costY, 120, 52), 21, MenuAmber);
            string remaining = installed ? $"剩余 {progress.Parts}" : affordable ? $"持有 {progress.Parts}" : $"还差 {quotedCost - progress.Parts}";
            type.Label(remaining, new Rect(x + WorkshopWidth - 170, costY, 170, 52), 19.5f,
                installed || affordable ? MenuMuted : Deficit, TextSide.Right);

            var secondary = new Rect(x, top + 530, 200, 56);
            var primary = new Rect(x + 222, secondary.y, WorkshopWidth - 222, secondary.height);
            if (installed)
            {
                if (!unlock) MenuLink("upgrade-more", "继续升级", "@weapon-compare", secondary, 21.5f);
                MenuPrimary("upgrade-done", "完成", "@bench-back", primary);
            }
            else
            {
                MenuLink("upgrade-cancel", "取消", "@bench-back", secondary, 21.5f, back: true);
                MenuLatch("upgrade-confirm", "确认升级", $"gear:upgrade:{(int)weapon}:{quotedRank}", primary,
                    true, MillGlyph.Equipment, enabled: affordable);
                if (workshopSaveError)
                    type.Label("保存失败，请重试", new Rect(x + 74, secondary.y, 150, secondary.height), 17, Deficit);
            }
        }

        private void CompareBenchStat(string label, float before, float after, float ix, float iw, float y)
        {
            bool changed = !Mathf.Approximately(before, after);
            type.Label(label, new Rect(ix, y, 224, 30), 19.5f, MenuMuted);
            displayType.Label(Stat(before), new Rect(ix + iw - 246, y, 108, 30), 23.5f, MenuPaper, TextSide.Right);
            displayType.Label(Stat(after), new Rect(ix + iw - 108, y, 108, 30), 23.5f, changed ? MenuTeal : MenuPaper,
                TextSide.Right, shadow: changed);
        }

        // Chunky stamped steel & safety-ochre industrial rank gauge blocks
        private void PaintRankRail(Rect rail, int rank, int target)
        {
            const float gap = 6f;
            float width = (rail.width - gap * (WorkshopProgress.MaxRank - 1)) / WorkshopProgress.MaxRank;
            for (int segment = 1; segment <= WorkshopProgress.MaxRank; segment++)
            {
                var notch = new Rect(rail.x + (segment - 1) * (width + gap), rail.y, width, rail.height);
                bool lit = segment <= rank;
                bool pending = segment == target && !lit;
                draw.Fill(notch, lit ? MenuAmber : pending ? Hex(0x7D5B39) : Hex(0x2D343A));
                if (lit) draw.Fill(new Rect(notch.x, notch.y, notch.width, 2.5f), Hex(0xFCE2A6));
            }
        }

        private void WorkshopRule(float x, float y, float width) =>
            IndustrialRule(x, y, width, false);

        private static string Stat(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        private void PaintMaterialReward(int quantity)
        {
            float arrival = ReceiptNote();
            float x = MenuLeft;
            var reward = new Rect(x, top + 442, 304, 52);
            ConsoleSlice(KeyArt, reward, new Vector2(18, 18), Color.white);
            draw.Fill(new Rect(reward.x + 3, reward.y + 4, 4.5f, reward.height - 12), MenuAmber);
            float flash = 4 * arrival * (1 - arrival);
            if (flash > 0)
                draw.Feather(new Rect(x - 16, reward.y - 11, 160, 72), Alpha(ReceiptWarm, flash * .32f));
            MaterialArt(new Rect(x + 12, reward.center.y - 25, 50, 50));
            displayType.Label(MaterialName, new Rect(x + 70, reward.y - 1, 146, reward.height), 21, MenuPaper, tracking: 1.0f);
            displayType.Label("+" + ReceiptScore(quantity), new Rect(reward.xMax - 80, reward.y - 1, 66, reward.height),
                29, MenuAmber, TextSide.Right, shadow: true);
        }
    }
}
