using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private enum MillGlyph
        {
            Pulse, Reel, Crane, Rivet, Saw, Arc, Grenade, Loader,
            Dispatch, Recovery, Routes, Equipment, Settings, Exit, Mission, Risk,
            Service, Drone, Shield, Cooler, Spindle, Pin
        }

        private void DrawGlyph(MillGlyph glyph, Vector2 center, float size, Color tint)
        {
            int tile = (int)glyph;
            const float cols = 8, rows = 3;
            var region = new Rect((tile % 8) / cols, (2 - tile / 8) / rows, 1 / cols, 1 / rows);
            var extent = Vector2.one * size;
            draw.ArtRegion(identitySymbols, new Rect(center - extent * .5f, extent), region, tint);
        }

        private void MeasuredFrame(Rect r, float length = 31)
        {
            Color line = Alpha(Paper, .36f);
            var a = new Vector2(r.x, r.y);
            var b = new Vector2(r.xMax, r.y);
            var c = new Vector2(r.xMax, r.yMax);
            var d = new Vector2(r.x, r.yMax);
            FrameCorner(a, 1, 1, length, line);
            FrameCorner(b, -1, 1, length, line);
            FrameCorner(c, -1, -1, length, line);
            FrameCorner(d, 1, -1, length, line);
        }

        private void FrameCorner(Vector2 origin, float sx, float sy, float length, Color line)
        {
            Vector2 x = Vector2.right * sx;
            Vector2 y = Vector2.up * sy;
            draw.Stroke(origin + x * 9, origin + x * length, 1.3f, line);
            draw.Stroke(origin + y * 9, origin + y * length, 1.3f, line);
            draw.Stroke(origin + x * 9, origin + y * 9, 1.3f, line);
            draw.Diamond(origin + (x + y) * 10, 2.4f, Alpha(line, .46f));
        }

        private void PartCallout(Vector3 position, string label, bool right, float dy)
        {
            Vector3 pixel = TargetCamera.WorldToScreenPoint(position);
            if (pixel.z <= 0) return;
            Vector2 p = ToLocal(pixel);
            float sign = right ? 1 : -1;
            var elbow = p + new Vector2(sign * 42, dy);
            var tip = elbow + Vector2.right * (sign * 23);
            var tag = new Rect(right ? tip.x : tip.x - 112, tip.y - 15, 112, 31);
            if (tag.xMin < left + 555 || tag.xMax > left + 1527 || tag.yMin < top + 52 || tag.yMax > top + 650) return;
            draw.Diamond(p, 3.5f, accent);
            draw.Stroke(p, elbow, 1.25f, Alpha(Paper, .77f));
            draw.Stroke(elbow, tip, 1.25f, Alpha(Paper, .77f));
            draw.Fill(tag, Alpha(MenuDark, .84f));
            type.Label(label, Inset(tag, 6), 18, MenuPaper, TextSide.Center);
        }
    }
}
