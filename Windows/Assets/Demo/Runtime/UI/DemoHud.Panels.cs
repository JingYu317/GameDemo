using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private float fullscreenLever;
        private float damageLever;

        private void PaintPause()
        {
            MenuBackdrop(800, 760, .92f);
            draw.Fill(all, Alpha(MenuDark, .32f));
            if (pendingPause != null)
            {
                PaintConfirmation();
                return;
            }

            float x = MenuLeft;
            const float w = 316f;
            HazardBar(new Rect(x, top + 178, 56, 12), .94f);
            string time = state.Recovery != null ? "剩余 " + TimeLabel(Mathf.CeilToInt(state.Recovery.Seconds)) : TimeLabel(state.Elapsed);
            type.Label(state.ZoneName + "   /   " + time, new Rect(x + 68, top + 168, 320, 32), 19.5f, MenuMuted);

            Heading("暂停", new Rect(x - 2, top + 206, 420, 82), 68);
            IndustrialRule(x, top + 298, w, true);

            PaintFieldGuide(x + w + 92, top + 213);
            MenuPrimary("resume", "继续游戏", "resume", new Rect(x, top + 328, w, 62), MillGlyph.Loader);
            MenuLatch("retry", "重新开始", "@retry", new Rect(x, top + 404, w, 56), false, MillGlyph.Recovery);
            MenuLatch("settings", "设置", "settings", new Rect(x, top + 470, w, 56), false, MillGlyph.Settings);
            MenuLatch("main", "返回主菜单", "@workshop", new Rect(x, top + 550, w, 56), false, MillGlyph.Exit);
        }

        private void PaintConfirmation()
        {
            draw.Fill(all, Alpha(MenuDark, .68f));
            var r = Centered(700, 316);
            draw.Feather(new Rect(r.x - 26, r.y - 24, r.width + 52, r.height + 54), Alpha(Black, .78f));
            ConsoleCase(r);
            float x = r.x + 42;
            float w = r.width - 84;
            bool retry = pendingPause == "retry";
            HazardBar(new Rect(x, r.y + 30, 48, 10), .92f);
            Heading(retry ? "重新开始本关？" : "返回主菜单？", new Rect(x, r.y + 48, w, 58), 38);
            IndustrialRule(x, r.y + 114, w, false);
            string message = state.ShiftLeg != ShiftLeg.None && state.SavedStop != ShiftLeg.None
                ? "进度已保存，下次继续会从本关起点开始。"
                : !retry ? "当前对局进度不会保留。" : state.Recovery != null
                ? "重置计时，从第一批目标重新开始。" : state.IsRailLevel
                ? "从转运站入口重来，保留进站时的装备。" : "回到本关起点，局内改装将重置。";
            type.Paint(message, new Rect(x, r.y + 132, w, 62), 21.5f, MenuMuted, maxLines: 2, top: true);
            MenuLatch("cancel", "取消", "@cancel", new Rect(x, r.yMax - 84, 180, 54), false);
            MenuPrimary("confirm", retry ? "确认重试" : "确认返回", "@confirm",
                new Rect(r.xMax - 42 - 226, r.yMax - 84, 226, 54));
        }


        private void PaintSettings()
        {
            var station = new Rect(MenuLeft - 16, top + 82, 768, 706);
            SettingsSurface(station, DispatchPanel.Settings);
            float x = station.x + 52;
            float y = station.y;
            float width = station.width - 104;
            Heading("设置", new Rect(x, y + 33, width, 58), 48);
            StationSection("音频", x, y + 104, width);
            Fader("master", "主音量", new Rect(x, y + 139, width, 53), state.MasterVolume);
            Fader("music", "音乐", new Rect(x, y + 194, width, 53), state.MusicVolume);
            Fader("sfx", "音效", new Rect(x, y + 249, width, 53), state.SfxVolume);

            StationSection("画面", x, y + 325, width);
            if (TouchLayout)
            {
                SwitchRow("damage", "伤害数字", state.ShowDamage ? "显示" : "隐藏",
                    new Rect(x, y + 373, width, 53), state.ShowDamage, "damage:toggle", ref damageLever);
                Fader("shake", "镜头震动", new Rect(x, y + 452, width, 53), state.Shake);
                draw.Surface = default;
                MenuBack();
                return;
            }
            Rect res = new Rect(x, y + 359, width, 54);
            type.Paint("分辨率", new Rect(x, res.y, 175, res.height), 23, MenuPaper);
            var display = new Rect(res.xMax - 249, res.center.y - 20, 190, 40);
            Readout(state.ResolutionLabel, display, MenuPaper, 23f);
            ResolutionCell("smaller", "@res-prev", new Rect(res.xMax - 309, res.center.y - 23, 50, 46), true);
            ResolutionCell("larger", "@res-next", new Rect(res.xMax - 50, res.center.y - 23, 50, 46), false);
            SwitchRow("fullscreen", "显示模式", state.IsFullscreen ? "全屏" : "窗口",
                new Rect(x, y + 418, width, 53), state.IsFullscreen, "@fullscreen", ref fullscreenLever);
            SwitchRow("damage", "伤害数字", state.ShowDamage ? "显示" : "隐藏",
                new Rect(x, y + 474, width, 53), state.ShowDamage, "damage:toggle", ref damageLever);
            Fader("shake", "镜头震动", new Rect(x, y + 533, width, 53), state.Shake);
            StationCommand("bindings", "键位设置", "controls", new Rect(x, y + 605, 258, 54), MillGlyph.Settings);
            draw.Surface = default;
            MenuBack();
        }

        private void SettingsSurface(Rect station, DispatchPanel panel)
        {
            if (settingsInHangar)
            {
                MenuBackdrop(1063, 712, .32f);
                draw.Surface = dispatch.PanelProjection(panel, station, view, 3.75f, -5f, -2.5f);
            }
            else
            {
                MenuBackdrop(997, 719, .72f);
                draw.Fill(all, Alpha(MenuDark, .25f));
                ConsoleCase(station, .98f);
            }
        }

        private void StationSection(string label, float x, float y, float width)
        {
            displayType.Paint(label, new Rect(x, y, 105, 27), 20, MenuMuted, tracking: 1.4f);
            draw.Fill(new Rect(x + 66, y + 14, width - 66, 1.5f), Alpha(MenuSteel, .64f));
        }

        private void Fader(string id, string label, Rect r, float value)
        {
            value = Mathf.Clamp01(value);
            Rect hit = new Rect(r.x + 163, r.y + 3, r.width - 267, r.height - 6);
            RegisterFader(id, hit, value);
            float focus = FocusAmount(id);
            type.Label(label, new Rect(r.x, r.y, 184, r.height), 23, MenuPaper);
            Readout(Mathf.RoundToInt(value * 100) + "%",
                new Rect(r.xMax - 80, r.center.y - 20, 80, 40), Color.Lerp(MenuPaper, MenuAmber, focus), 23);

            float x = hit.x + 7;
            float y = r.center.y;
            float width = hit.width - 14;
            draw.Fill(new Rect(x - 2, y - 9, width + 4, 18), Alpha(MenuDark, .94f));
            const int divisions = 20;
            float step = width / divisions;
            Color amber = Color.Lerp(Hex(0xC98D32), MenuAmber, focus);
            for (int i = 0; i < divisions; i++)
            {
                float start = x + i * step + 1;
                var cell = new Rect(start, y - 5, step - 2, 10);
                draw.Fill(cell, Hex(0x2F363B));
                float power = Mathf.Clamp01(value * divisions - i);
                draw.Fill(new Rect(start, y - 5, cell.width * power, 10), amber);
                if (i % 5 == 0)
                    draw.Fill(new Rect(start, y + 15, 1.25f, 4), Alpha(MenuMuted, .58f));
            }
            draw.Fill(new Rect(x + width - 1, y + 15, 1.25f, 4), Alpha(MenuMuted, .58f));
            float thumb = x + width * value;
            ConsoleArt(FaderArt, new Rect(thumb - 13, y - 16 + (pressedId == id ? 1 : 0), 26, 32), Color.white);
            MenuFocus(new Rect(hit.x - 9, hit.y + 9, hit.width + 18, hit.height - 18), focus);
        }

        private void Readout(string value, Rect bounds, Color ink, float size)
        {
            draw.Fill(bounds, Hex(0x111518));
            draw.Fill(new Rect(bounds.x, bounds.y, bounds.width, 1.5f), Hex(0x262D33));
            draw.Fill(new Rect(bounds.x, bounds.yMax - 1.3f, bounds.width, 1.3f), Alpha(MenuMuted, .32f));
            type.Label(value, bounds, size, ink, TextSide.Center);
        }

        private void ResolutionCell(string id, string command, Rect r, bool back)
        {
            Register(id, r, command);
            float focus = FocusAmount(id);
            Rect cap = r;
            if (pressedId == id) cap.y += 2;
            ConsoleSlice(KeyArt, cap, new Vector2(18, 18), Color.white);
            Chevron(cap.center + Vector2.down, back, Color.Lerp(MenuMuted, MenuAmber, focus));
            MenuFocus(Inset(cap, 3), focus);
        }

        private void SwitchRow(string id, string label, string status, Rect r, bool enabled, string command, ref float travel)
        {
            Register(id, r, command);
            float focus = FocusAmount(id);
            type.Label(label, new Rect(r.x, r.y, r.width - 160, r.height), 23, MenuPaper);
            type.Label(status, new Rect(r.xMax - 221, r.y, 110, r.height), 23,
                Color.Lerp(MenuMuted, MenuPaper, focus), TextSide.Right);
            var track = new Rect(r.xMax - 92, r.center.y - 20, 92, 40);
            ConsoleArt(RockerArt, track, Color.white);
            travel = Mathf.MoveTowards(travel, enabled ? 1 : 0, Time.unscaledDeltaTime * 10);
            var lever = new Rect(track.x + Mathf.SmoothStep(9f, 46f, travel), track.y + 5, 37, 29);
            ConsoleSlice(KeyArt, lever, new Vector2(18, 18), enabled ? Hex(0xF6D38C) : Color.white);
            Color lamp = enabled ? MenuAmber : MenuSteel;
            draw.Stroke(new Vector2(lever.center.x, lever.y + 8), new Vector2(lever.center.x, lever.yMax - 8), 2.2f, lamp);
            MenuFocus(Inset(track, 3), focus);
        }

        private void PaintBindings()
        {
            var station = new Rect(MenuLeft - 16, top + 130, 827, 623);
            SettingsSurface(station, DispatchPanel.Bindings);
            float x = station.x + 57;
            float y = station.y;
            Heading("键位设置", new Rect(x, y + 42, station.width - 114, 63), 43);
            for (int i = 0; i < ShiftBindings.Count; i++)
            {
                var row = new Rect(x + i / 7 * 370, y + 122 + i % 7 * 48, 343, 44);
                string id = "binding-" + i;
                bool active = capturing == i;
                if (capturing < 0) Register(id, row, "@bind:" + i);
                float focus = active ? 1 : FocusAmount(id);
                type.Label(ShiftBindings.Names[i], new Rect(row.x, row.y, 217, row.height),
                    23, active ? MenuAmber : MenuPaper);
                draw.Stroke(new Vector2(row.x, row.yMax), new Vector2(row.xMax, row.yMax), 1, Alpha(MenuSteel, .61f));
                var cap = new Rect(row.xMax - 103, row.y + 4, 103, row.height - 8);
                KeyTop(active ? "等待按键…" : ShiftBindings.Label(state.Bindings[(ShiftControl)i]),
                    cap, active ? MenuAmber : Color.Lerp(MenuMuted, MenuPaper, focus));
                MenuFocus(Inset(cap, 3), focus);
            }
            string instruction = capturing >= 0 || captureStatus.Length > 0 ? captureStatus :
                state.Bindings.Format("左键开火，右键投掷。武装叉车用右键重铲，{Dash} 冲锋，{Salvage} 发射火箭。");
            type.Paint(instruction, new Rect(x, y + 472, station.width - 114, 55), 20,
                capturing >= 0 ? MenuAmber : MenuMuted, maxLines: 2, top: true);
            if (capturing < 0)
                StationCommand("defaults", "恢复默认键位", "default_keys", new Rect(x, y + 538, 313, 51), MillGlyph.Recovery);
            draw.Surface = default;
            if (capturing >= 0) return;
            MenuBack(label: "返回设置");
        }


        private static WorkshopPiece MarkForChoice(string id)
        {
            switch (id)
            {
                case "loader_rebound": return WorkshopPiece.ReboundSpindle;
                case "loader_burst": return WorkshopPiece.BurstPin;
                case "saw_return": return WorkshopPiece.SawReturn;
                case "saw_bounce": return WorkshopPiece.SawBounce;
                case "saw_split": return WorkshopPiece.SawSplit;
                case "saw_orbit": return WorkshopPiece.SawOrbit;
                case "arc_chain": return WorkshopPiece.ArcChain;
                case "arc_overload": return WorkshopPiece.ArcOverload;
                case "arc_pierce": return WorkshopPiece.ArcPierce;
                case "arc_field": return WorkshopPiece.ArcField;
                case "grenade_sticky": return WorkshopPiece.PodMagnet;
                case "grenade_double": return WorkshopPiece.PodEcho;
                case "grenade_fragments": return WorkshopPiece.PodScatter;
                case "grenade_quickfuse": return WorkshopPiece.PodRelay;
                case "support_drone": return WorkshopPiece.Drone;
                case "support_shield": return WorkshopPiece.Shield;
                case "support_cooler": return WorkshopPiece.Cooler;
                default: return WorkshopPiece.ClawPrint;
            }
        }

        private void PaintOutcome(bool success)
        {
            if (state.Defense != null) { PaintDefenseReceipt(success); return; }
            if (state.ShiftLeg != ShiftLeg.None) { PaintChapterReceipt(success); return; }
            if (state.Breakers != null)
            {
                PaintBreakerReceipt(state.Breakers, success);
                return;
            }
            if (state.YardOrder != null)
            {
                PaintYardOutcome(state.YardOrder, success);
                return;
            }
            if (state.Breakout != null)
            {
                PaintBreakoutOutcome(state.Breakout);
                return;
            }
            if (state.Recovery != null)
            {
                PaintRecoveryOutcome(state.Recovery);
                return;
            }

            ReceiptSubject(success ? "过关" : "挑战失败");
            ReceiptRunDetails(state.Elapsed, null, false);
            float x = MenuLeft;
            string command = !success ? "retry" : state.HasNextLevel ? "next_level" : "workshop";
            string label = !success ? "重试" : state.HasNextLevel ? "下一关" : "返回主菜单";
            ReceiptActions();
            MenuPrimary("outcome-primary", label, command, new Rect(x, top + 500, 320, 64));
            MenuLink("outcome-secondary", command == "workshop" ? "重试" : "返回主菜单",
                command == "workshop" ? "retry" : "workshop", new Rect(x + 366, top + 514, 222, 42));
        }

        private static string FirstLine(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            int end = value.IndexOf('\n');
            return end < 0 ? value : value.Substring(0, end);
        }
    }
}
