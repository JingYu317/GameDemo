using System;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private static readonly Color Paper = Hex(0xEDE6D4);
        private const int RivetTool = 11;
        private static readonly int[] BenchOrder = { RivetTool, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        private static readonly string[] BenchNames =
        {
            ModuleCatalog.Get(ModuleKind.Saw).Name, ModuleCatalog.Get(ModuleKind.Arc).Name, ModuleCatalog.Get(ModuleKind.Grenade).Name,
            "哨戒无人机", "应急护盾", "冷却器", "震甲锤", "回拉索", "天车落锤", "反弹轴", "爆震销",
            ModuleCatalog.Get(ModuleKind.Rivet).Name
        };
        private static readonly string[] BenchNotes =
        {
            "高速圆锯直线穿透，清扫成排敌机。",
            "高压链式放电，在邻近敌机间连续跳弧。",
            "重型延时爆破弹，落地后范围爆破。",
            "自动索敌巡航，持续压制射程内目标。",
            "抵挡一次伤害，8 秒后自动恢复。",
            "减缓开火积热，移动时持续散热。",
            "近距重击震开装甲，可截停冲锋铁牛。",
            "发射锚索绊住敌机，再次触发拽回破甲目标。",
            "按住瞄准落点，松手天车砸落；热量过半可连砸。",
            "甩出的敌机撞墙后产生二次反弹。",
            FormattableString.Invariant($"敌机落地或撞墙时爆震（半径 {LoaderFlight.BlastRadius:0.0} 米，墙体可阻隔）。"),
            "高射速气动铆枪，适合持续压制单体目标。"
        };
        private static readonly ShiftControl[] BenchKeys = { ShiftControl.Pulse, ShiftControl.Reel, ShiftControl.Crane };
        private static readonly string[,] SkillNames =
        {
            { "震甲锤", "重震锤", "聚怪锤" },
            { "回拉索", "长回拉索", "散热索" },
            { "天车落锤", "重型落锤", "连砸" }
        };
        private static readonly string[,] SkillNotes =
        {
            { "震开装甲，可打断重型铁牛冲刺。", "破甲时追加一击，冷却略长。", "震掉装甲，并将周围轻型敌机拉至身前。" },
            { "发射锚索，再次触发拽回破甲敌机。", "大幅延伸索具射程，收索后冷却更长。", "拽回敌机后立即散热 45%，震甲锤冷却减 3 秒。" },
            { "松手落锤，热量过半时触发二段连砸。", "收束冲击范围，单次落锤威力更高。", "低温也能连砸两次，单锤伤害略低。" }
        };

        private void PaintTitle()
        {
            // Pure live 3D hangar showcase behind a restrained left atmospheric veil (zero static wallpaper).
            Color veil = Alpha(MenuDark, .68f);
            Color veilMid = Alpha(MenuDark, .26f);
            draw.Gradient(new Rect(0, 0, left + 400, view.y), veil, veilMid, veilMid, veil);
            draw.Gradient(new Rect(left + 400, 0, 290, view.y), veilMid, Alpha(MenuDark, 0), Alpha(MenuDark, 0), veilMid);
            draw.Gradient(new Rect(0, 0, view.x, top + 85), Alpha(MenuDark, .38f), Alpha(MenuDark, .38f),
                Alpha(MenuDark, 0), Alpha(MenuDark, 0));
            draw.Gradient(new Rect(0, top + 780, view.x, view.y - top - 780), Alpha(MenuDark, 0), Alpha(MenuDark, 0),
                Alpha(MenuDark, .52f), Alpha(MenuDark, .52f));

            float x = MenuLeft;
            if (titleLogo != null)
            {
                float logoW = 508f;
                float logoH = logoW * titleLogo.height / Mathf.Max(1f, titleLogo.width);
                float logoX = x - 62f;
                float logoY = top + 56f;
                draw.ArtRegion(titleLogo, new Rect(logoX, logoY, logoW, logoH), new Rect(0, 0, 1, 1), Color.white);
            }
            else
            {
                ConsoleArt(WordmarkArt, new Rect(x - 46, top + 161, 579, 129), Color.white);
            }

            var plate = new Rect(x - 11, top + 356, 381, TouchLayout ? 305 : 309);
            MainMenuPlate(plate);

            var row = new Rect(plate.x + 28, plate.y + 25, plate.width - 56, TouchLayout ? 51 : 43);
            bool saved = state.SavedStop != ShiftLeg.None;
            StationCommand("start", saved ? "继续游戏" : "开始游戏", "yard:start", row, MillGlyph.Loader, true,
                saved ? $"第 {ShiftRoute.Number(state.SavedStop)} 关" : null);
            row.y += row.height;
            StationCommand("routes", "选择关卡", "chapters:open", row, MillGlyph.Routes);
            row.y += row.height;
            StationCommand("challenges", "挑战", "challenge:open", row, MillGlyph.Shield);
            row.y += row.height;
            StationCommand("equipment", "装备", "@equipment", row, MillGlyph.Equipment);
            row.y += row.height;
            StationCommand("settings", "设置", "settings", row, MillGlyph.Settings);
            row.y += row.height;
            if (!TouchLayout) StationCommand("quit", "退出游戏", "quit", row, MillGlyph.Exit);
            draw.Surface = default;
        }


        private static readonly MillGlyph[] BenchGlyphs = {
            MillGlyph.Saw, MillGlyph.Arc, MillGlyph.Grenade, MillGlyph.Drone, MillGlyph.Shield, MillGlyph.Cooler,
            MillGlyph.Pulse, MillGlyph.Reel, MillGlyph.Crane, MillGlyph.Spindle, MillGlyph.Pin, MillGlyph.Rivet
        };

        private static readonly string[] BenchSections = { "武器", "辅助装备", "技能", "叉车配件" };

        private static string BenchCategoryLabel(int index)
        {
            if (index == RivetTool || index < 3) return "主武器";
            if (index < 6) return "辅助装备";
            if (index < 9) return "核心技能";
            return "叉车配件";
        }

        private void PaintCabinet()
        {
            dispatch?.HideMenuPanel();
            MenuBackdrop(920, 760, .82f);
            float x = MenuLeft;
            WorkshopProgress progress = state.GearSettings.Workshop;
            MenuSection(benchPage switch
            {
                BenchPage.Compare => "武器升级",
                BenchPage.Installed => "升级完成",
                BenchPage.Material => "材料",
                _ => "装备"
            });
            if (benchPage == BenchPage.Material)
            {
                PaintMaterialDetail(progress.Parts, x);
                return;
            }

            PaintMaterialsWallet(progress.Parts);
            if (benchPage != BenchPage.Inspect)
                PaintUpgradeBench(progress, x);
            else
                PaintBenchItem(progress, x);

            draw.Opacity = benchPage == BenchPage.Inspect ? 1 : .48f;
            PaintBenchRack(x, benchPage == BenchPage.Inspect);
            draw.Opacity = 1;
            if (benchPage == BenchPage.Inspect) MenuBack("close", "@close");
        }

        private void PaintBenchItem(WorkshopProgress progress, float x)
        {
            bool skill = tool >= 6 && tool < 9;
            int variation = skill ? state.GearSettings.SkillChoice(tool - 6) : 0;
            WorkshopName(skill ? SkillNames[tool - 6, variation] : BenchNames[tool]);
            TealBadge(new Rect(x + WorkshopWidth - 108, top + 174, 108, 34), BenchCategoryLabel(tool), 16f);
            IndustrialRule(x, top + 242, WorkshopWidth, true);
            type.Paint(skill ? SkillNotes[tool - 6, variation] : BenchNotes[tool],
                new Rect(x, top + 258, WorkshopWidth, 56), 21.5f, MenuPaper, maxLines: 2, top: true);

            if (skill)
            {
                int skillSlot = tool - 6;
                if (!TouchLayout)
                {
                    type.Label("快捷键", new Rect(x, top + 344, 82, 36), 19.5f, MenuMuted);
                    string bind = ShiftBindings.Label(state.Bindings[BenchKeys[skillSlot]]);
                    KeyTop(bind, new Rect(x + 86, top + 344, 58, 36), MenuAmber);
                }
                displayType.Label("技能分支", new Rect(x, top + 408, 160, 26), 17.5f, MenuMuted, tracking: 1.8f);
                for (int option = 0; option < SkillNames.GetLength(1); option++)
                    MenuChoice("gear-skill-" + option, SkillNames[skillSlot, option], $"gear:skill:{skillSlot}:{option}", BenchGlyphs[tool],
                        new Rect(x + 192 * option, top + 444, 180, 56), variation == option, MenuAmber);
            }
            else if (BenchHasWeapon)
            {
                PaintWeaponBench(progress, x);
            }
            else if (tool < 6)
            {
                int pick = tool - 2;
                bool equipped = (int)state.ReadySupport == pick;
                MenuPrimary("gear-equip", equipped ? "卸下" : "装备", $"gear:support:{(equipped ? 0 : pick)}",
                    new Rect(x, top + 452, 240, 60), BenchGlyphs[tool]);
            }
        }

        private void PaintBenchRack(float x, bool interactive)
        {
            // Full-width matte cast-iron ordnance dock bench with painted hazard edge & baked 45-deg sockets!
            var band = new Rect(0, top + 598, view.x, 188);
            draw.Gradient(band,
                new Color(.102f, .118f, .130f, .94f), new Color(.102f, .118f, .130f, .94f),
                new Color(.070f, .082f, .092f, .97f), new Color(.070f, .082f, .092f, .97f));
            draw.Fill(new Rect(0, band.y, view.x, 3f), Hex(0x3D464E));
            HazardBar(new Rect(x, band.y, 76, 8), .95f);
            draw.Fill(new Rect(0, band.yMax - 2f, view.x, 2f), Hex(0x0D1013));

            const float gap = 26f;
            float totalW = 1384f;
            float slot = (totalW - gap * 3f) / BenchOrder.Length;

            for (int position = 0; position < BenchOrder.Length; position++)
            {
                int index = BenchOrder[position];
                int section = position <= 3 ? 0 : (position - 1) / 3;
                var hit = new Rect(x + slot * position + gap * section, band.y + 42, slot, 128);
                if (position == 0 || (position - 1) % 3 == 0 && position >= 4)
                {
                    displayType.Label(BenchSections[section], new Rect(hit.x + 2, band.y + 13, slot * 2.2f, 24),
                        16.5f, MenuMuted, tracking: 1.6f);
                    if (position != 0)
                        draw.Fill(new Rect(hit.x - gap * .5f, band.y + 18, 1.5f, band.height - 34), Alpha(MenuSteel, .64f));
                }
                string id = "tool-" + index;
                Register(id, hit, "@tool:" + index, interactive);
                float focus = interactive ? FocusAmount(id) : 0f;
                bool chosen = tool == index;
                float dip = pressedId == id ? 1.5f : 0;
                var well = new Rect(hit.x + 2, hit.y + dip, hit.width - 4, 90);
                if (chosen)
                    draw.Feather(new Rect(well.x - 6, well.y - 6, well.width + 12, well.height + 14), Alpha(MenuAmber, .20f));
                ConsoleArt(chosen ? LiveSocketArt : SocketArt, well,
                    Alpha(Color.white, chosen ? 1f : .84f + focus * .16f));

                var image = new Rect(well.center.x - 46, well.y + 8, 92, 74);
                if (index == RivetTool || index <= 2 || (index >= 6 && index <= 8))
                {
                    bool skillTile = index >= 6 && index <= 8;
                    DrawSkillWeaponIcon(skillTile ? index - 6 : index == RivetTool ? 0 : index + 1, skillTile ? 0 : 1,
                        new Rect(image.center.x-33,image.center.y-33,66,66),Alpha(Color.white,chosen ? 1f : .82f + focus*.18f));
                }
                else if (benchIndex != null)
                {
                    var tile = new Rect((index % 6) / 6f, (1 - index / 6) * .5f, 1 / 6f, .5f);
                    draw.ArtRegion(benchIndex, image, tile, Alpha(Color.white, chosen ? 1f : .80f + focus * .20f));
                }
                else DrawGlyph(BenchGlyphs[index], image.center, 44, chosen ? MenuAmber : MenuMuted);
                string caption = index >= 6 && index < 9
                    ? SkillNames[index - 6, state.GearSettings.SkillChoice(index - 6)] : BenchNames[index];
                displayType.Label(caption, new Rect(hit.x, hit.y + 95, hit.width, 30),
                    17.5f, chosen ? MenuAmber : focus > 0 ? MenuPaper : MenuMuted, TextSide.Center, tracking: 0.6f, shadow: chosen);
            }
            draw.Surface = default;
        }


        private void DrawStampEdge(float x, float y, float width)
        {
            const float lip = 29;
            draw.Fill(new Rect(x, y, lip, 2), accent);
            draw.Gradient(new Rect(x + lip, y, width - lip, 1), Alpha(Paper, .37f), Alpha(Paper, .04f),
                Alpha(Paper, .04f), Alpha(Paper, .37f));
        }

        private void KeyTop(string label, Rect r, Color tint)
        {
            ConsoleSlice(KeyArt, r, new Vector2(18, 18), Color.white);
            type.Label(label, new Rect(r.x + 4, r.y - 2, r.width - 8, r.height), 19, tint, TextSide.Center, heavy: true);
        }

        private void Checkmark(Vector2 center, Color tint)
        {
            draw.Stroke(center + new Vector2(-7, 1), center + new Vector2(-2, 6), 2.25f, tint);
            draw.Stroke(center + new Vector2(-2, 6), center + new Vector2(7, -5), 2.25f, tint);
        }

        private void Chevron(Vector2 center, bool back, Color color)
        {
            float sign = back ? -1 : 1;
            draw.Stroke(center + new Vector2(-4 * sign, -6), center + new Vector2(3 * sign, 0), 2.0f, color);
            draw.Stroke(center + new Vector2(3 * sign, 0), center + new Vector2(-4 * sign, 6), 2.0f, color);
        }

        private static Rect Inset(Rect r, float n) => new Rect(r.x + n, r.y + n, r.width - n * 2f, r.height - n * 2f);
        private Rect Centered(float width, float height) => new Rect((view.x - width) * .5f, (view.y - height) * .5f, width, height);
    }
}
