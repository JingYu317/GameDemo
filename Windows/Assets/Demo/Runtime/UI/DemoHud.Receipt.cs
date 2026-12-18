using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private static readonly Color ReceiptWarm = Hex(0xDA8A47);
        private static readonly Color ReceiptCold = Hex(0x7B9AA3);
        private static readonly Color ReceiptFrost = Hex(0xDFE6E3);
        private bool receiptCuePlayed;

        private bool ReceiptOpen => !EquipmentOpen && (CurrentScreen == "result" || CurrentScreen == "defeat");
        private float ReceiptAge => Time.unscaledTime - openedAt;

        private void PaintReceipt(bool success)
        {
            float shade = ReceiptIn(0, success ? .51f : .37f);
            draw.Fill(all, Alpha(Black, shade * (success ? .23f : .37f)));
            MenuBackdrop(1095, 648, shade * .96f);

            if (!receiptCuePlayed && ReceiptAge >= (success ? .23f : .15f))
            {
                receiptCuePlayed = true;
                MenuCue(success ? "dispatch_latch" : "dispatch_tick", success ? .39f : .36f);
            }

            BrassPanel(new Rect(MenuLeft-34,top+173,770,448),0,true);
            PaintOutcome(success);
            draw.Opacity = 1;
            draw.Surface = default;
        }

        private void ReceiptSubject(string text, float size = 84) =>
            ReceiptHeading(text, new Rect(MenuLeft - 3, top + 213, 690, 116), size);

        private void ReceiptHeading(string text, Rect bounds, float size)
        {
            bool success = CurrentScreen == "result";
            float arrival = ReceiptIn(success ? .12f : .07f, success ? .48f : .38f);
            SlideReceipt(arrival, success ? 33 : 21, bounds.min, .951f);
            Color light = success ? ReceiptWarm : ReceiptCold;
            float reflection = 4f * arrival * (1 - arrival);
            if (reflection > 0)
            {
                // A brief reflection follows the title into the darkened scene.
                var spill = new Rect(bounds.x - 156 + arrival * 168, bounds.center.y - 99, 530, 198);
                draw.Feather(spill, Alpha(light, reflection * (success ? .28f : .16f)));
            }
            displayType.Paint(text, bounds, size, Color.Lerp(light, success ? MenuPaper : ReceiptFrost, arrival));
        }

        private void ReceiptRunDetails(float seconds, string caption, bool record)
        {
            ReceiptDetails();
            float x = MenuLeft;
            if (!string.IsNullOrEmpty(caption))
                type.Paint(caption, new Rect(x, top + 329, 654, 42), 27, MenuMuted);

            float clockTop = top + (string.IsNullOrEmpty(caption) ? 330 : 370);
            const float clockSize = 52;
            type.Paint(ReceiptClock(seconds), new Rect(x, clockTop, 390, 67), clockSize, MenuPaper);
            if (record)
            {
                float recordX = x + type.Measure(TimeLabel(seconds), clockSize) + 28;
                ReceiptRecord(new Rect(recordX, clockTop + 15, 196, 38));
            }
        }

        private void ReceiptRecord(Rect bounds)
        {
            float arrival = ReceiptNote();
            float reflection = 4f * arrival * (1 - arrival);
            if (reflection > 0)
                draw.Feather(new Rect(bounds.x - 26, bounds.y - 10, 165, bounds.height + 20), Alpha(ReceiptWarm, reflection * .25f));
            type.Paint("新纪录", bounds, 23, GaugeAmber);
        }

        private void ReceiptDetails() => SlideReceipt(ReceiptIn(.29f, .62f), 21);

        private float ReceiptNote()
        {
            float arrival = ReceiptIn(.57f, .85f);
            SlideReceipt(arrival, 13);
            return arrival;
        }

        private void ReceiptActions() => SlideReceipt(ReceiptIn(.54f, .88f), 20);

        private float ReceiptIn(float from, float to) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, ReceiptAge));

        private float ReceiptCount => ReceiptIn(.32f, .74f);
        private string ReceiptClock(float seconds) => TimeLabel(seconds * ReceiptCount);
        private int ReceiptScore(int score) => (int)System.Math.Round(score * (double)ReceiptCount);

        private void SlideReceipt(float arrival, float lift, Vector2 pivot = default, float fromScale = 1)
        {
            draw.Opacity = arrival;
            if (arrival >= 1)
            {
                draw.Surface = default;
                return;
            }

            float zoom = Mathf.Lerp(fromScale, 1, arrival);
            Vector2 offset = (1 - zoom) * pivot + Vector2.up * (lift * (1 - arrival));
            Matrix4x4 projection = Matrix4x4.identity;
            projection.m00 = 2 * zoom / view.x;
            projection.m11 = -2 * zoom / view.y;
            projection.m03 = -1 + 2 * offset.x / view.x;
            projection.m13 = 1 - 2 * offset.y / view.y;
            draw.Surface = new SurfaceProjection(projection);
        }
    }
}
