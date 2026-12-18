using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private static string ReflowSkillName(ShiftControl action) => action switch
        {
            ShiftControl.Pulse => "破甲楔",
            ShiftControl.Reel => "磁台",
            _ => "落锤"
        };

        private void PaintReflowSkillName(ShiftControl action, Vector2 origin)
        {
            type.Paint(ReflowSkillName(action), new Rect(origin.x - 32, origin.y - 49, 64, 22),
                16, action == ShiftControl.Reel ? Teal : GaugePaper, TextSide.Center);
        }

        private void PaintReflowMarks(ReflowYard yard)
        {
            if (TargetCamera == null) return;
            if (yard.Ready)
            {
                if (state.GateAction == null) YardMark(ReflowYard.Exit, "出货门", Teal);
                return;
            }
            YardMark(ReflowYard.Intake, inputOwner.ReflowFeedPreview ? "松手投料" : yard.FurnaceReady ? "炉口" : "回火", GaugeAmber, 201);
            YardMark(ReflowYard.Pad, yard.PadLive ? "可接落锤" : "磁台", Teal, 201);
        }

        private void PaintReflowGauge(ReflowYard yard, Rect health)
        {
            var line = new Rect(health.x, health.y + 13, health.width, 25);
            if (yard.Open || yard.Armed != ReflowYard.Tool.None)
            {
                float remaining = yard.Open ? yard.OpenAmount : yard.ArmAmount;
                GaugeRail(new Rect(line.x, line.y, line.width, 2), remaining, yard.Open ? Teal : GaugeAmber);
            }
            PaintTool(ReflowYard.Tool.Furnace, line.x + 5);
            PaintTool(ReflowYard.Tool.Magnet, line.center.x - 33);
            PaintTool(ReflowYard.Tool.Crane, line.xMax - 71);

            void PaintTool(ReflowYard.Tool tool, float x)
            {
                Color tint = (yard.Used & tool) != 0 ? Teal : GaugeMute;
                draw.Diamond(new Vector2(x + 5, line.center.y + 2), 3, tint);
                type.Paint(ReflowYard.Label(tool), new Rect(x + 14, line.y + 3, 57, line.height), 16, tint);
            }
        }
    }
}
