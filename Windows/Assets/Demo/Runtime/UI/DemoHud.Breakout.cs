using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private bool lineHud;

        private bool UsingLineHud => state.Breakout != null && lineHud;

        private void ToggleBreakoutHud()
        {
            for (int index = 0; index < ShiftBindings.Count; index++)
                if (state.Bindings[(ShiftControl)index] == UnityEngine.InputSystem.Key.F6) return;
            lineHud = !lineHud;
            MenuCue("dispatch_switch", .46f);
        }

        private string BreakoutInstruction(BreakoutRun run)
        {
            switch (run.Phase)
            {
                case BreakoutPhase.Latch: return "打断车库锁扣";
                case BreakoutPhase.Press: return state.Driving ? "甩进压料口" : "登上叉车";
                default: return "撤到装卸台";
            }
        }

        private static Color ChargeColor(RailCharge charge) =>
            charge == RailCharge.Live ? Red : charge == RailCharge.Charging ? GaugeAmber : Teal;

        private void PaintBreakoutObjective(BreakoutRun run)
        {
            float x = view.x * .5f;
            bool crossing = run.Phase == BreakoutPhase.Exit;
            Color signal = crossing ? ChargeColor(run.Charge) : GaugeAmber;
            Rect title = PaintMissionHeading(BreakoutInstruction(run), signal, 30, 27);
            int phase = (int)run.Phase;
            for (int step = 0; step < 3; step++)
            {
                Color notch = step == phase ? signal : step < phase ? Teal : Alpha(GaugeMute, .36f);
                draw.Fill(new Rect(x - 20 + step * 15, title.yMax + 7, 10, step == phase ? 2 : 1), notch);
            }
            if (run.Phase == BreakoutPhase.Latch && !lineHud)
                for (int i = 0; i < 2; i++)
                    draw.Diamond(new Vector2(title.xMax + 10 + i * 11, title.center.y), 2.4f,
                        i < run.LatchStrength ? GaugeAmber : Alpha(GaugeMute, .32f));
            if (!crossing) return;

            string charge = run.Charge == RailCharge.Live ? "轨道带电" :
                run.Charge == RailCharge.Charging ? "即将放电" :
                run.Charge == RailCharge.Isolated ? "已断电" : "可以通过";
            float railY = title.yMax + 21;
            draw.Feather(new Rect(x - 110, railY - 7, 220, 48), Alpha(GaugeDark, .93f));
            type.Paint(charge, new Rect(x - 100, railY, 200, 25), 18, signal, TextSide.Center);
            if (run.Charge != RailCharge.Isolated)
                GaugeRail(new Rect(x - 76, railY + 28, 152, 2), run.ChargeFraction, signal);
        }

        private void PaintBreakoutMark(BreakoutRun run)
        {
            var safe = new Rect(47, 154, view.x - 94, view.y - 307);
            if (run.NearIsolator)
            {
                Vector3 lever = TargetCamera.WorldToScreenPoint(BreakoutRun.Isolator + Vector3.up * 1.63f);
                Vector2 above = ToLocal(lever);
                if (lever.z > 0 && safe.Contains(above))
                {
                    draw.Diamond(above, 7, Alpha(GaugeDark, .90f));
                    draw.Diamond(above, 3.5f, Teal);
                    var note = new Rect(above.x - 52, above.y - 37, 104, 25);
                    draw.Feather(note, Alpha(GaugeDark, .78f));
                    type.Paint("断电闸", note, 16, GaugePaper, TextSide.Center);
                }
            }
            Vector3 pixel = TargetCamera.WorldToScreenPoint(run.Waypoint);
            if (pixel.z <= 0) return;
            Vector2 mark = ToLocal(pixel);
            bool edge = !safe.Contains(mark);
            Vector2 clamped = new Vector2(Mathf.Clamp(mark.x, safe.xMin, safe.xMax), Mathf.Clamp(mark.y, safe.yMin, safe.yMax));
            if (!lineHud)
            {
                draw.Diamond(clamped, 9.2f, Alpha(GaugeDark, .94f));
                draw.Diamond(clamped, 5.6f, GaugeAmber);
            }
            else
            {
                draw.Arc(clamped, 13, 4, 15, 330, Alpha(GaugeDark, .92f));
                draw.Arc(clamped, 13, 1.45f, 25, 309, GaugePaper);
                draw.Diamond(clamped, 3.9f, GaugeAmber);
            }
            if (!edge) return;
            Vector2 forward = (mark - clamped).normalized;
            Vector2 across = new Vector2(-forward.y, forward.x);
            Vector2 end = clamped + forward * 19;
            draw.Stroke(end, clamped + forward * 11 + across * 4.8f, 1.6f, GaugeAmber);
            draw.Stroke(end, clamped + forward * 11 - across * 4.8f, 1.6f, GaugeAmber);
        }

        private void PaintBreakoutOutcome(BreakoutRun run)
        {
            float x = left + 111, y = top + 105;
            string title = run.Cleared ? "抢运完成" : "装卸中止";
            ReceiptHeading(title, new Rect(x, y, 754, 116), 88);
            ReceiptDetails();
            type.Paint(ReceiptClock(run.Seconds), new Rect(x, y + 142, 353, 67), 52, MenuPaper);
            if (run.NewBest) ReceiptRecord(new Rect(x, y + 222, 196, 38));
            ReceiptActions();
            ActionPlate("outcome-secondary", "返回主菜单", new Rect(x, top + 752, 276, 65), "workshop", back: true);
            ActionPlate("outcome-primary", "重新抢运", new Rect(left + 1119, top + 748, 317, 70), "retry", true);
        }
    }
}
