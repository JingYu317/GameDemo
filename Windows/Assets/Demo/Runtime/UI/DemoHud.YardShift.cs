using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private void PaintYardMarks(YardShift job)
        {
            if (TargetCamera == null || inputOwner == null) return;
            if (job.Ready)
            {
                YardMark(inputOwner.ShippingLift, "交货", GaugeAmber);
                return;
            }
            if (job.Phase != YardPhase.Rush && job.Phase != YardPhase.Load) return;
            if (!state.Driving)
            {
                YardMark(inputOwner.LoaderPosition, "叉车", GaugeAmber);
                return;
            }
            if (inputOwner.ForkLoad == null && !inputOwner.LoaderShotInFlight)
            {
                YardMark(job.FeedPoint, "铲起", GaugeAmber);
                return;
            }
            if (job.Phase == YardPhase.Load)
            {
                YardMark(PlayerLoader.PressPoint, "投料口", Teal);
                return;
            }
            var path = inputOwner.RecoveryAim;
            if (job.Fit == LoaderFit.Rebound && !inputOwner.LoaderShotInFlight)
            {
                bool aligned = path.HasValue && job.Target(0) != null && path.Value.Predict(job.Target(0)) == RecoveryHit.Rebound;
                YardMark(aligned ? path.Value.Turn : job.WallAim, "撞墙点", GaugeAmber);
            }
            for (int i = 0; i < job.TargetCount; i++)
            {
                var unit = job.Target(i);
                if (unit == null) continue;
                bool hit = path.HasValue && (job.Fit == LoaderFit.Burst ? path.Value.BlastReaches(unit) :
                    path.Value.Predict(unit) == RecoveryHit.Rebound);
                string mark = unit.MachineName;
                YardMark(unit.transform.position, hit ? mark + " ✓" : mark, hit ? Teal : GaugePaper);
            }
        }

        private void YardMark(Vector3 point, string caption, Color tint, float topLimit = 161, float rise = 30)
        {
            Vector3 p = TargetCamera.WorldToScreenPoint(point + Vector3.up * .36f);
            if (p.z <= 0) return;
            Vector2 pos = ToLocal(p);
            Vector2 anchor = new Vector2(Mathf.Clamp(pos.x, 76, view.x - 76), Mathf.Clamp(pos.y, topLimit, view.y - 170));
            Vector2 tip = anchor + Vector2.up * -rise;
            draw.Stroke(anchor, tip, 1.5f, tint);
            draw.Diamond(anchor, 5, GaugeDark);
            draw.Diamond(anchor, 3, tint);
            float width = type.Measure(caption, 20) + 28;
            var rect = new Rect(tip.x - width * .5f, tip.y - 27, width, 28);
            draw.Feather(new Rect(rect.x - 11, rect.y - 6, width + 22, 44), Alpha(GaugeDark, .95f));
            type.Paint(caption, rect, 20, tint, TextSide.Center);
            if ((pos - anchor).sqrMagnitude < 1f) return;
            Vector2 direction = (pos - anchor).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x);
            Vector2 head = anchor + direction * 14;
            draw.Stroke(head, anchor + direction * 6 + side * 5, 2, tint);
            draw.Stroke(head, anchor + direction * 6 - side * 5, 2, tint);
        }

        private void PaintYardOutcome(YardShift job, bool success)
        {
            float x = left + 106, y = top + 104;
            ReceiptHeading(success ? "交货完成" : "挑战失败", new Rect(x, y, 725, 110), 85);
            if (success)
            {
                ReceiptDetails();
                type.Paint("得分　" + ReceiptScore(job.Total), new Rect(x, y + 148, 476, 64), 42, GaugePaper);
                if (job.NewBest) ReceiptRecord(new Rect(x, y + 224, 196, 38));
            }
            ReceiptActions();
            ActionPlate("outcome-secondary", "返回主菜单", new Rect(x, top + 747, 256, 63), "workshop", back: true);
            if (!success || state.ShiftLeg == ShiftLeg.None) ActionPlate(success ? "outcome-retry" : "outcome-primary", "重试",
                new Rect(left + (success ? 825 : 1119), top + 747, 253, 65), "retry", !success);
            if (success) ActionPlate("outcome-primary", "下一关", new Rect(left + 1119, top + 744, 316, 70), "next_level", true);
        }
    }
}
