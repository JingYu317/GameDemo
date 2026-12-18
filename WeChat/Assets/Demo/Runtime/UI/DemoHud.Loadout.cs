using System;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private const int ReboundTool = 9;
        private const int BurstTool = 10;

        private static int ForkTool(LoaderFit fit) => fit == LoaderFit.Burst ? BurstTool : ReboundTool;

        private void PaintRecoveryOrder()
        {
            MenuBackdrop(773, 725, .68f);
            float x = MenuLeft;
            MenuSection("限时回收");

            bool burst = state.RecoveryFit == LoaderFit.Burst;
            int toolIndex = ForkTool(state.RecoveryFit);
            Color signal = burst ? MenuAmber : MenuTeal;
            MenuSubject(BenchNames[toolIndex]);
            type.Paint(BenchNotes[toolIndex], new Rect(x, top + 332, 486, 67), 23, MenuMuted, maxLines: 2, top: true,
                emphasis: burst ? "墙能挡住冲击" : "折返一次");

            var station = new Rect(x - 26, top + 392, 510, 347);
            draw.Surface = dispatch.PanelProjection(DispatchPanel.Recovery, station, view, 3.85f, -6f, -4f);
            PaintForkDiagram(new Rect(x, top + 414, 412, 96), state.RecoveryFit, signal);
            MenuChoice("recovery-rebound", "反弹轴", "recovery:rebound", MillGlyph.Spindle,
                new Rect(x, top + 531, 172, 49), !burst, MenuTeal);
            MenuChoice("recovery-burst", "爆震销", "recovery:burst", MillGlyph.Pin,
                new Rect(x + 188, top + 531, 172, 49), burst, MenuAmber);
            int best = state.RecoveryRecords?.For(state.RecoveryFit).Best ?? 0;
            type.Paint(best > 0 ? "最高 " + best.ToString("N0") + " 分" : "连中多台可补时",
                new Rect(x, top + 589, 460, 36), 19, MenuMuted);

            MenuPrimary("recovery-deploy", "开始挑战", "recovery:deploy", new Rect(x, top + 642, 208, 65), MillGlyph.Recovery);
            if (state.RelayAvailable)
            {
                int done = state.RecoveryRecords.RelayClears;
                MenuLink("relay-order", done>0 ? "继续第 "+(done+1)+" 轮" : "连续挑战", "recovery:relay", new Rect(x+225,top+651,236,44));
                if (done>0)
                    MenuLink("relay-cash", "结算 "+state.RecoveryRecords.RelayPot+" 分", "recovery:cash", new Rect(x,top+708,385,41));
                else if (state.RecoveryRecords.RelayBest>0)
                    type.Paint("连单最高签收 "+state.RecoveryRecords.RelayBest,new Rect(x,top+705,400,38),19,MenuMuted);
            }
            else type.Paint(RecoveryRun.StartSeconds + " 秒  ·  " + RecoveryRun.WaveCount + " 批目标",
                new Rect(x + 223, top + 646, 277, 56), 20, MenuMuted);
            draw.Surface = default;
            PartCallout(dispatch.PartAnchor(toolIndex, false), burst ? "撞针" : "压簧", burst, -55);
            PartCallout(dispatch.PartAnchor(toolIndex, true), burst ? "耳座" : "橡胶轮", !burst, -93);
            MenuBack();
        }


        internal bool ForkFittingVisible => CurrentScreen == "upgrade" && state.Choices.Count > 0 &&
            state.Choices[0]?.Id == "loader_rebound";

        private void PaintForkFitting()
        {
            MenuBackdrop(880, 752, .91f);
            bool firstBale = state.YardOrder?.Phase == YardPhase.Offer;
            MenuSection(firstBale ? "选择叉车配件" : "更换叉车配件");
            float x = MenuLeft;
            int selected = CurrentChoice();
            bool burst = selected == 1;
            var option = state.Choices[selected];
            var fit = burst ? LoaderFit.Burst : LoaderFit.Rebound;
            Color signal = burst ? MenuAmber : MenuTeal;

            Heading(option.Title, new Rect(x - 3, top + 187, 470, 96), 73);
            draw.Stroke(new Vector2(x, top + 295), new Vector2(x + 75, top + 295), 2, signal);
            type.Paint(option.Description, new Rect(x, top + 325, 485, 74), 23, MenuPaper,
                maxLines: 2, top: true, emphasis: burst ? "墙面会阻挡" : "折返一次");
            PaintForkDiagram(new Rect(x, top + 417, 386, 97), fit, signal, engraved: true);
            string term = firstBale ? state.YardOrder.LayoutFor(fit) + (burst ? "　一次爆震同时波及两台标记机" : "　让折返的小机撞上标记机")
                : burst ? "爆震波及两台，冲撞就绪" : "折返命中，冲撞就绪";
            type.Paint(term, new Rect(x, top + 526, 519, 34), 21, firstBale ? MenuPaper : MenuMuted);
            if (firstBale)
                type.Paint(state.YardOrder.Limit + " 秒内做成，工钱 " + state.YardOrder.ContractPay + " 起。超时只收 60。",
                    new Rect(x, top + 562, 525, 31), 19, MenuMuted);

            for (int i = 0; i < 2; i++)
            {
                Color rowTint = i == 0 ? MenuTeal : MenuAmber;
                string id = "choice-" + i;
                var row = new Rect(x - 1, top + 617 + i * 67, 389, 55);
                Register(id, row, "@choice:" + i, !choiceSubmitted);
                float focus = FocusAmount(id);
                bool chosen = i == selected;
                if (chosen)
                {
                    draw.Gradient(row, Alpha(rowTint, .19f), Alpha(rowTint, .03f),
                        Alpha(rowTint, .06f), Alpha(rowTint, .10f));
                    var edge = new Vector2(row.x + 1, row.y + 6);
                    draw.Stroke(edge, edge + Vector2.up * (row.height - 12), 2.6f, rowTint);
                }
                draw.Stroke(new Vector2(row.x, row.yMax), new Vector2(row.xMax, row.yMax), 1,
                    Alpha(chosen ? rowTint : MenuSteel, chosen ? .65f : .34f));
                DrawGlyph(i == 0 ? MillGlyph.Spindle : MillGlyph.Pin,
                    new Vector2(row.x + 27, row.center.y), 26, chosen ? rowTint : MenuMuted);
                type.Label(state.Choices[i].Title, new Rect(row.x + 52, row.y, 114, row.height),
                    24, chosen ? MenuPaper : MenuMuted, heavy: chosen);
                if (firstBale)
                    type.Label(i == 0 ? "借墙回击" : "双机同震", new Rect(row.x + 168, row.y, 158, row.height),
                        19, chosen ? rowTint : MenuMuted, TextSide.Right);
                else if (chosen)
                    type.Label("装上", new Rect(row.xMax - 111, row.y, 61, row.height), 19, rowTint, TextSide.Right);
                if (!TouchLayout)
                    KeyTop((i + 1).ToString(), new Rect(row.xMax - 38, row.center.y - 13, 30, 26), chosen ? rowTint : MenuMuted);
                MenuFocus(Inset(row, 3), focus);
            }

            if (firstBale)
                MenuLink("cash-order", "继续交货", "yard:cash", new Rect(x, MenuFooter, 286, 52), 23);
            PartCallout(dispatch.ForkFittingAnchor(burst, false), burst ? "撞针" : "压簧", burst, -64);
            PartCallout(dispatch.ForkFittingAnchor(burst, true), burst ? "耳座" : "橡胶轮", !burst, -61);
        }

        private void PaintUpgrade()
        {
            if (ForkFittingVisible)
            {
                PaintForkFitting();
                return;
            }
            if (state.Choices == null || state.Choices.Count == 0) return;

            draw.Fill(all, Alpha(Black, .72f));
            draw.Feather(new Rect(view.x * .14f, view.y * .10f, view.x * .72f, view.y * .80f), Alpha(MenuAmber, .07f));

            int count = Mathf.Min(3, state.Choices.Count);
            bool support = state.Choices[0] != null && state.Choices[0].Id.StartsWith("support_", StringComparison.Ordinal);
            string heading = support ? "选择辅助装备" : "改装" + state.ModuleName;

            float cardW = 328f;
            float cardH = 468f;
            float gap = 36f;
            float totalW = cardW * count + gap * (count - 1);
            float startX = (view.x - totalW) * .5f;
            float cardY = (view.y - cardH) * .5f + 12f;

            displayType.Label(heading, new Rect(0, cardY - 82f, view.x, 42f), 34f,
                GaugePaper, TextSide.Center, tracking: 2.6f, shadow: true);
            type.Label(support ? "选择一件随行辅助模块  ·  点击或按 1 / 2 / 3 装备" : "选择一项武器核心改装  ·  点击或按 1 / 2 / 3 装上",
                new Rect(0, cardY - 36f, view.x, 22f), 16f, MenuMuted, TextSide.Center);

            for (int i = 0; i < count; i++)
            {
                DemoChoiceData option = state.Choices[i];
                if (option == null) continue;

                string id = "choice-" + i;
                var hitRect = new Rect(startX + i * (cardW + gap), cardY, cardW, cardH);
                Register(id, hitRect, "@choice:" + i, !choiceSubmitted);
                float focus = FocusAmount(id);

                // Visual tier accent: support uses Silver/Gold, weapon mods use Gold/Prismatic
                int tier = support ? (i == 1 ? 1 : 0) : (i == 2 ? 2 : 1);
                Color tierColor = tier == 2 ? Hex(0x74EEFF) : (tier == 1 ? MenuAmber : Hex(0x9ED8D6));
                float lift = focus * 14f;
                var r = new Rect(hitRect.x - focus * 4f, hitRect.y - lift, hitRect.width + focus * 8f, hitRect.height + focus * 8f);

                if (focus > .02f)
                {
                    draw.Feather(new Rect(r.x - 24f, r.y - 20f, r.width + 48f, r.height + 40f), Alpha(tierColor, .34f * focus));
                }

                if (hexAugmentArt != null)
                {
                    float u0 = tier / 3f;
                    draw.ArtRegion(hexAugmentArt, r, new Rect(u0, 0f, 1f / 3f, 1f), Color.white);
                }
                else
                {
                    ConsoleSlice(SurfaceArt, r, new Vector2(24, 24), Color.white);
                }

                // Centered hand-inked WorkshopArt illustration inside the glowing hex medallion
                float medCy = r.y + r.height * 0.31f;
                float artSize = 152f + focus * 10f;
                var artRect = new Rect(r.center.x - artSize * .5f, medCy - artSize * .5f, artSize, artSize);
                draw.Part(WorkshopArt.Get(MarkForChoice(option.Id)), artRect, Color.white);

                // Bold centered title
                displayType.Label(option.Title, new Rect(r.x + 24f, r.y + r.height * 0.525f, r.width - 48f, 36f),
                    24.5f, focus > .05f ? Color.Lerp(GaugePaper, tierColor, .35f) : GaugePaper,
                    TextSide.Center, tracking: 1.2f, shadow: true);

                // Centered description
                type.Paint(option.Description, new Rect(r.x + 34f, r.y + r.height * 0.655f, r.width - 68f, 96f),
                    17f, Alpha(GaugePaper, .92f), TextSide.Center, maxLines: 4, top: true);

                // Bottom tag & shortcut
                string tag = !string.IsNullOrWhiteSpace(option.Tag) && option.Tag != option.Title
                    ? option.Tag
                    : (support ? "辅助模块" : state.ModuleName + "改装");
                type.Label(tag, new Rect(r.x + 24f, r.yMax - 64f, r.width - 48f, 20f), 13.5f, tierColor, TextSide.Center);
                string hintText = focus > .05f ? $"点击或按 [{i + 1}] 装上" : $"[{i + 1}]";
                type.Label(hintText, new Rect(r.x + 24f, r.yMax - 42f, r.width - 48f, 20f), 13.5f,
                    focus > .05f ? GaugePaper : Alpha(MenuMuted, .75f), TextSide.Center);
            }
        }

        private int CurrentChoice()
        {
            string id = pointerMode && hoveredId != null ? hoveredId : focusedId;
            if (id != null && id.StartsWith("choice-", StringComparison.Ordinal) &&
                int.TryParse(id.Substring("choice-".Length), out int index))
                return Mathf.Clamp(index, 0, Mathf.Min(3, state.Choices.Count) - 1);
            return 0;
        }

        private void LoadoutRail(string id, string action, Rect r, WorkshopPiece part, string title, string note,
            Color signal, bool selected, string shortcut = null)
        {
            Register(id, r, action, !choiceSubmitted);
            float focus = FocusAmount(id);
            ConsoleCase(r, selected ? 1f : .85f);
            var socket = new Rect(r.x + 17, r.y + 7, 100, r.height - 14);
            ConsoleArt(selected ? LiveSocketArt : SocketArt, socket, Color.white);
            draw.Part(WorkshopArt.Get(part), Inset(socket, 9), Alpha(Color.white, selected ? 1f : .80f));
            draw.Stroke(new Vector2(r.x + 118, r.y + 12), new Vector2(r.x + 118, r.yMax - 12),
                1, Alpha(selected ? signal : MenuSteel, .48f));
            type.Label(title, new Rect(r.x + 136, r.y + 4, r.width - 280, r.height - 8), 25, selected ? GaugePaper : GaugeMute);
            MenuFocus(Inset(r, 5), focus);

            float end = r.xMax - 29;
            if (!string.IsNullOrEmpty(shortcut))
            {
                var cap = new Rect(end - 33, r.center.y - 13, 33, 26);
                KeyTop(shortcut, cap, selected ? signal : GaugeMute);
                end -= 52;
            }
            else if (selected)
            {
                Checkmark(new Vector2(end, r.center.y), signal);
                end -= 21;
            }

            type.Label(note, new Rect(end - 134, r.y + 4, 134, r.height - 8), 18,
                selected ? signal : GaugeMute, TextSide.Right);
        }

        private void SeatRule(Vector2 leftEdge, string text, Color signal)
        {
            Vector2 p = leftEdge + Vector2.up * 13;
            draw.Diamond(p + Vector2.right * 3.5f, 2.6f, signal);
            type.Paint(text, new Rect(leftEdge.x + 18, leftEdge.y, 490, 29), 20, GaugeMute);
        }

        private void PaintForkDiagram(Rect r, LoaderFit fit, Color signal, bool engraved = false)
        {
            if (engraved)
                draw.Fill(r, Alpha(MenuDark, .52f));
            else
                MeasuredFrame(r, 13);
            for (int i = 1; i < 12; i++)
            {
                float x = r.x + i * r.width / 12f;
                draw.Stroke(new Vector2(x, r.y + 5), new Vector2(x, r.yMax - 5), 1, Alpha(GaugeMetal, .13f));
            }
            for (int i = 1; i < 4; i++)
            {
                float y = r.y + i * r.height / 4f;
                draw.Stroke(new Vector2(r.x + 4, y), new Vector2(r.xMax - 4, y), 1, Alpha(GaugeMetal, .15f));
            }

            float wallX = r.x + r.width * .61f;
            draw.Fill(new Rect(wallX, r.y + 12, 6, r.height - 24), Alpha(GaugeMetal, .81f));
            var launch = new Vector2(r.x + 30, r.yMax - 22);
            var contact = new Vector2(wallX - 1, r.center.y - 3);
            draw.Diamond(launch, 4, GaugePaper);

            if (fit == LoaderFit.Rebound)
            {
                draw.Stroke(launch, contact, 1.7f, Teal);
                Vector2 end = contact + Vector2.Reflect(contact - launch, Vector2.left) * .91f;
                draw.Stroke(contact, end, 2.1f, signal);
                Chevron(end, true, signal);
                draw.Diamond(contact, 4.4f, GaugeAmber);
                return;
            }

            Vector2 center = contact - Vector2.right * 24;
            draw.Stroke(launch, center, 1.7f, Teal);
            const float radius = 42f;
            Vector2 previous = center + Vector2.right * (wallX - center.x);
            for (int i = 1; i <= 36; i++)
            {
                float angle = i * Mathf.PI / 18f;
                var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                point.x = Mathf.Min(point.x, wallX);
                draw.Stroke(previous, point, 1.45f, Alpha(signal, .88f));
                previous = point;
            }
            draw.Diamond(center, 4.5f, signal);
            draw.Diamond(center + new Vector2(-23, -21), 3.5f, signal);
            draw.Diamond(center + new Vector2(37, -8), 3.5f, Alpha(GaugeMute, .46f));
        }

        private void PaintRecoveryClock(RecoveryRun run, int linedUp)
        {
            float x = view.x * .5f;
            var clock = new Rect(x - 48, 27, 96, 34);
            Color danger = run.Seconds <= 12f ? Red : GaugePaper;
            draw.Feather(new Rect(x - 329, 13, 658, 112), Alpha(GaugeDark, .80f));
            type.Paint(TimeLabel(Mathf.CeilToInt(run.Seconds)), clock, 31, danger, TextSide.Center);
            type.Paint((run.Relay ? "第 "+run.OrderNumber+" 单" : "第 "+(run.Wave+1)+" 批") + "  ·  " + (run.WaveSize - run.Targets.Count) + "/" + run.WaveSize,
                new Rect(x - 283, 32, 214, 28), 20, GaugePaper, TextSide.Right);
            type.Paint(run.Score.ToString("N0") + " 分", new Rect(x + 73, 32, 214, 28), 21, GaugeAmber);
            GaugeRail(new Rect(x - 113, 69, 226, 3), Mathf.Clamp01(run.Seconds / run.ClockLimit), danger);
            for (int i = 0; !run.Relay && i < RecoveryRun.WaveCount; i++)
            {
                Color tint = i == run.Wave ? GaugeAmber : i < run.Wave ? Teal : Alpha(GaugeMute, .39f);
                draw.Diamond(new Vector2(x + (i - 1) * 13, 84), 2.9f, tint);
            }
            string feedback = linedUp > 1 ? "可连中 " + linedUp + " 台" : run.Feedback ?? (run.Relay ? run.Trick+"  +160" : null);
            if (feedback != null)
                type.Paint(feedback, new Rect(x - 202, 95, 404, 27), 20, GaugeAmber, TextSide.Center);
        }

        private int PaintRecoveryTargets(RecoveryRun run)
        {
            int linedUp = 0;
            var path = run.AimPath;
            foreach (DemoEnemy unit in run.Targets)
            {
                if (unit == null) continue;
                RecoveryHit? prediction = path?.Predict(unit);
                if (prediction.HasValue) linedUp++;
                Vector3 pixel = TargetCamera.WorldToScreenPoint(unit.Center + Vector3.up * 1.05f);
                Vector2 mark = ToLocal(pixel);
                if (pixel.z <= 0 || !all.Contains(mark) || mark.y < 132) continue;
                draw.Diamond(mark, 6.4f, Alpha(GaugeDark, .91f));
                Color signal = prediction == RecoveryHit.Burst ? GaugeAmber : Teal;
                draw.Diamond(mark, 3.8f, prediction.HasValue ? signal : GaugeAmber);
                if (prediction.HasValue)
                {
                    draw.Arc(mark, 10, 1.5f, -45, 90, signal);
                    draw.Arc(mark, 10, 1.5f, 135, 90, signal);
                }
            }
            return linedUp;
        }

        private void PaintRecoveryOutcome(RecoveryRun run)
        {
            float x = left + 111;
            float y = top + 74;
            Color signal = run.Cleared ? GaugeAmber : Red;
            if (run.Relay)
            {
                ReceiptHeading(run.Cleared ? "挑战完成" : "挑战失败",new Rect(x,y,850,98),80);
                ReceiptDetails();
                SeatRule(new Vector2(x+2,y+133),"第 "+run.OrderNumber+" 单  ·  "+BenchNames[ForkTool(run.Fit)],signal);
                displayType.Paint(ReceiptScore(run.Payout).ToString("N0"),new Rect(x,y+178,640,183),140,GaugePaper);
                if (run.Best > 0)
                    type.Paint("最高 " + run.Best.ToString("N0"),new Rect(x,y+376,420,44),28,GaugeMute);
                if(run.Cleared)
                {
                    string nextPart=run.Fit==LoaderFit.Rebound ? "爆震销" : "反弹轴";
                    type.Paint("下轮配件　"+nextPart+"　保底 "+(run.Payout/2)+" 分",
                        new Rect(x,y+447,690,50),24,GaugeMute);
                }
                ReceiptActions();
                if (run.Cleared)
                {
                    ActionPlate("outcome-secondary","下一轮",new Rect(left+823,top+754,265,68),"recovery:relay");
                    ActionPlate("outcome-primary","结算 "+run.Payout+" 分",new Rect(left+1110,top+754,334,68),"recovery:cash",true);
                }
                else ActionPlate("outcome-primary","重试",new Rect(left+1105,top+754,334,68),"retry",true);
                ActionPlate("recovery-menu","返回主菜单",new Rect(x,top+754,241,68),"workshop",back:true);
                return;
            }
            ReceiptHeading(run.Cleared ? "回收完成" : "回收中止", new Rect(x, y, 785, 98), 80);
            ReceiptDetails();
            SeatRule(new Vector2(x + 2, y + 133), BenchNames[ForkTool(run.Fit)], signal);

            displayType.Paint(ReceiptScore(run.Score).ToString("N0"), new Rect(x, y + 177, 597, 184), 149, GaugePaper);
            string best = "最高 " + run.Best.ToString("N0");
            type.Paint(best, new Rect(x + 4, y + 367, 475, 46), 29, GaugeMute);
            if (run.Cleared)
            {
                ReceiptNote();
                var stamp = new Rect(x + 449, y + 225, 104, 104);
                draw.Feather(new Rect(stamp.x - 14, stamp.y - 12, 134, 130), Alpha(GaugeAmber, .15f));
                MeasuredFrame(stamp, 20);
                displayType.Paint(run.Grade, stamp, 76, signal, TextSide.Center);
            }
            else
            {
                type.Paint(FirstLine(state.RunSummary), new Rect(x + 3, y + 437, 572, 48), 24, GaugeMute);
            }

            if (run.NewBest) ReceiptRecord(new Rect(x + type.Measure(best, 29) + 30, y + 371, 196, 38));
            ReceiptActions();
            ActionPlate("recovery-menu", "返回主菜单", new Rect(x, top + 757, 263, 64), "workshop", back: true);
            ActionPlate("outcome-secondary", "换配件", new Rect(left + 925, top + 757, 234, 64), "recovery:setup");
            ActionPlate("outcome-primary", "重试", new Rect(left + 1192, top + 754, 299, 71), "retry", true);
        }
    }
}
