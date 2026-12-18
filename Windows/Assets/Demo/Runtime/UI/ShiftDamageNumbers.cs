using System.Globalization;
using UnityEngine;

namespace NightShift
{
    internal sealed class ShiftDamageNumbers
    {
        private const float Duration = .56f;

        private struct Number
        {
            internal string Text;
            internal Vector3 Origin;
            internal Color Tint;
            internal float Life;
        }

        private readonly Number[] slots = new Number[10];
        private int cursor;

        internal void Show(Vector3 point, float amount, Color color)
        {
            if (amount < 1f) return;
            int slot = cursor++ % slots.Length;
            slots[slot] = new Number
            {
                Text = Mathf.RoundToInt(amount).ToString(CultureInfo.InvariantCulture),
                Origin = point + new Vector3((slot % 3 - 1) * .15f, .94f, 0),
                Tint = color,
                Life = Duration
            };
        }

        internal void Tick(float step, bool enabled)
        {
            for (int i = 0; i < slots.Length; i++)
                slots[i].Life = enabled ? Mathf.Max(0, slots[i].Life - step) : 0f;
        }

        internal void Paint(FoundryType type, Camera camera, Rect viewport, float scale)
        {
            foreach (Number entry in slots)
            {
                if (entry.Life <= 0f) continue;
                var pixel = camera.WorldToScreenPoint(entry.Origin + Vector3.up * ((Duration - entry.Life) * 1.4f));
                if (pixel.z < camera.nearClipPlane || !viewport.Contains(pixel)) continue;
                Vector2 local = new Vector2(pixel.x - viewport.xMin, viewport.yMax - pixel.y) / scale;
                float alpha = Mathf.Clamp01(entry.Life / .17f);
                var box = new Rect(local.x - 47, local.y - 22, 94, 44);
                type.Paint(entry.Text, new Rect(box.x + 1, box.y + 2, box.width, box.height), 28,
                    new Color(.03f, .06f, .07f, alpha), TextSide.Center, heavy: true);
                type.Paint(entry.Text, box, 28, FoundryDraw.WithAlpha(entry.Tint, alpha), TextSide.Center, heavy: true);
            }
        }
    }
}
