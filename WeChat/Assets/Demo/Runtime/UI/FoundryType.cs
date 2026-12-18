using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace NightShift
{
    internal enum TextSide { Left, Center, Right }

    // TextMesh Pro supplies only glyph metrics and atlas pixels. The overlay positions and draws each glyph.
    internal sealed class FoundryType : IDisposable
    {
        private const char Ellipsis = '…';
        private const int GlyphInset = 5;

        private struct Row
        {
            internal int Start;
            internal int End;
            internal float Width;
            internal bool Truncated;
        }

        private readonly TMP_FontAsset font;
        private readonly FoundryType fallback;
        private readonly FaceInfo face;
        private readonly FoundryDraw draw;
        private readonly List<Row> rows = new List<Row>(6);
        private readonly HashSet<char> missing = new HashSet<char>();
        private readonly StringBuilder atlasRequest = new StringBuilder(96);

        internal FoundryType(FoundryDraw draw, string faceName = "NotoSansSC-Regular", bool display = false, FoundryType fallback = null)
        {
            this.fallback = fallback;
            this.draw = draw;
            Font source = Resources.Load<Font>("NightShift/" + faceName);
            if (source == null) throw new MissingReferenceException("Missing typeface: " + faceName);
            int atlasSize = display ? 1024 : 2048;
            font = TMP_FontAsset.CreateFontAsset(source, display ? 92 : 52, 6, GlyphRenderMode.SDFAA, atlasSize, atlasSize,
                AtlasPopulationMode.Dynamic, true);
            font.name = faceName + " glyph data";
            font.isMultiAtlasTexturesEnabled = true;
            face = font.faceInfo;
            font.TryAddCharacters("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz ×%+-./():，。｜、秒‹›…");
        }

        internal float Measure(string value, float size)
        {
            if (string.IsNullOrEmpty(value)) return 0f;
            if (!Prepare(value)) return fallback.Measure(value, size);
            float advance = 0;
            float longest = 0;
            foreach (char c in value)
            {
                if (c == '\n') { longest = Mathf.Max(longest, advance); advance = 0; }
                else advance += Advance(c);
            }
            return Mathf.Max(longest, advance) * Scale(size);
        }

        internal void Paint(string value, Rect bounds, float size, Color color,
            TextSide side = TextSide.Left, int maxLines = 1, bool heavy = false, bool top = false, string emphasis = null,
            float tracking = 0f, bool shadow = false)
        {
            if (string.IsNullOrEmpty(value) || color.a <= 0 || bounds.width <= 0 || bounds.height <= 0) return;
            if (!Prepare(value))
            {
                fallback.Paint(value, bounds, size, color, side, maxLines, heavy, top, emphasis, tracking, shadow);
                return;
            }
            float scale = Scale(size);
            float rowHeight = size * 1.27f;
            int lineLimit = Mathf.Max(1, Mathf.Min(maxLines, Mathf.FloorToInt(bounds.height / rowHeight + .15f)));
            Wrap(value, bounds.width / scale, lineLimit);
            float glyphCenter = (face.ascentLine + face.descentLine) * .5f * scale;
            float blockHeight = rows.Count * rowHeight;
            float baseline = bounds.y + (top ? 0f : (bounds.height - blockHeight) * .5f) + rowHeight * .5f + glyphCenter;
            int emphasisStart = string.IsNullOrEmpty(emphasis) ? -1 : value.IndexOf(emphasis, StringComparison.Ordinal);
            int emphasisEnd = emphasisStart >= 0 ? emphasisStart + emphasis.Length : -1;
            Color shade = new Color(.03f, .04f, .04f, color.a * .76f);
            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                int count = row.End - row.Start;
                float extra = tracking > 0f && count > 1 ? tracking * (count - 1) : 0f;
                float rest = bounds.width - (row.Width * scale + extra);
                float x = bounds.x + (side == TextSide.Center ? rest * .5f : side == TextSide.Right ? rest : 0f);
                for (int j = row.Start; j < row.End; j++)
                {
                    var glyph = Lookup(value[j]);
                    if (glyph == null) continue;
                    bool bold = heavy || (j >= emphasisStart && j < emphasisEnd);
                    if (shadow) PaintGlyph(glyph, x, baseline + 1.8f, scale, shade, bold);
                    PaintGlyph(glyph, x, baseline, scale, color, bold);
                    x += glyph.metrics.horizontalAdvance * scale + tracking;
                }
                if (row.Truncated)
                {
                    var tail = Lookup(Ellipsis);
                    if (tail != null)
                    {
                        if (shadow) PaintGlyph(tail, x, baseline + 1.8f, scale, shade, heavy);
                        PaintGlyph(tail, x, baseline, scale, color, heavy);
                    }
                }
                baseline += rowHeight;
            }
        }

        // Fit the visible glyphs to the face of a control, including mixed Latin and Chinese.
        internal float Label(string value, Rect bounds, float size, Color color,
            TextSide side = TextSide.Left, bool heavy = false, float tracking = 0f, bool shadow = false)
        {
            if (string.IsNullOrWhiteSpace(value) || color.a <= 0 || bounds.width <= 4 || bounds.height <= 4) return 0f;
            if (!Prepare(value)) return fallback.Label(value, bounds, size, color, side, heavy, tracking, shadow);
            float baseScale = Scale(size);
            float trackUnit = baseScale > 1e-5f ? tracking / baseScale : 0f;
            float advance = 0;
            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
            for (int i = 0; i < value.Length; i++)
            {
                Glyph glyph = Lookup(value[i]);
                if (glyph == null) continue;
                GlyphMetrics metrics = glyph.metrics;
                if (metrics.width > 0 && metrics.height > 0)
                {
                    float left = advance + metrics.horizontalBearingX;
                    minX = Mathf.Min(minX, left);
                    maxX = Mathf.Max(maxX, left + metrics.width);
                    bottom = Mathf.Min(bottom, metrics.horizontalBearingY - metrics.height);
                    top = Mathf.Max(top, metrics.horizontalBearingY);
                }
                advance += metrics.horizontalAdvance + (i + 1 < value.Length ? trackUnit : 0f);
            }

            if (maxX <= minX || top <= bottom) return 0f;
            float scale = Mathf.Min(baseScale, Mathf.Min((bounds.width - 4) / (maxX - minX),
                (bounds.height - 4) / (top - bottom)));
            float width = (maxX - minX) * scale;
            float room = bounds.width - width;
            float x = bounds.x + (side == TextSide.Center ? room * .5f : side == TextSide.Right ? room - 2f : 2f);
            float baseline = bounds.center.y + (bottom + top) * .5f * scale;
            x -= minX * scale;
            Color shade = new Color(.03f, .04f, .04f, color.a * .78f);
            for (int i = 0; i < value.Length; i++)
            {
                Glyph glyph = Lookup(value[i]);
                if (glyph == null) continue;
                if (shadow) PaintGlyph(glyph, x, baseline + 1.8f, scale, shade, heavy);
                PaintGlyph(glyph, x, baseline, scale, color, heavy);
                x += (glyph.metrics.horizontalAdvance + (i + 1 < value.Length ? trackUnit : 0f)) * scale;
            }
            return width;
        }

        private void Wrap(string value, float budget, int lineLimit)
        {
            rows.Clear();
            int start = 0;
            while (start < value.Length && rows.Count < lineLimit)
            {
                int end = start;
                int lastSpace = -1;
                float width = 0;
                float spaceWidth = 0;
                while (end < value.Length && value[end] != '\n')
                {
                    float advance = Advance(value[end]);
                    if (end > start && width + advance > budget) break;
                    if (value[end] == ' ') { lastSpace = end; spaceWidth = width; }
                    end++;
                    width += advance;
                }

                bool hasMore = end < value.Length;
                bool lastRow = rows.Count == lineLimit - 1;
                bool cut = hasMore && lastRow || width > budget;
                int next = end;
                if (cut)
                {
                    float ellipsisWidth = Advance(Ellipsis);
                    while (end > start && width + ellipsisWidth > budget) width -= Advance(value[--end]);
                    width += ellipsisWidth;
                }
                else if (hasMore && value[end] != '\n' && lastSpace > start)
                {
                    end = lastSpace;
                    next = end + 1;
                    width = spaceWidth;
                }
                else if (hasMore && value[end] == '\n') next++;
                rows.Add(new Row { Start = start, End = end, Width = width, Truncated = cut });
                start = next;
                if (lastRow) break;
                while (start < value.Length && value[start] == ' ') start++;
            }
        }

        private float Scale(float size) => size * face.scale / Mathf.Max(1, face.pointSize);

        // The display face is a subset. Measure and draw the entire label with one face.
        private bool Prepare(string value)
        {
            var glyphs = font.characterLookupTable;
            atlasRequest.Clear();
            foreach (char c in value)
            {
                if (c == '\n' || c == '\r' || glyphs.ContainsKey(c)) continue;
                if (missing.Contains(c))
                {
                    if (fallback != null) return false;
                    continue;
                }
                atlasRequest.Append(c);
            }
            if (atlasRequest.Length == 0) return true;
            font.TryAddCharacters(atlasRequest.ToString(), out string unavailable);
            if (unavailable != null)
                foreach (char c in unavailable) missing.Add(c);
            return fallback == null || string.IsNullOrEmpty(unavailable);
        }

        private Glyph Lookup(char c)
        {
            if (c == '\r') return null;
            if (font.characterLookupTable.TryGetValue(c, out TMP_Character letter)) return letter.glyph;
            return font.characterLookupTable.TryGetValue('?', out letter) ? letter.glyph : null;
        }

        private float Advance(char c) => Lookup(c)?.metrics.horizontalAdvance ?? 0f;

        private void PaintGlyph(Glyph glyph, float x, float baseline, float scale, Color color, bool heavy)
        {
            GlyphRect source = glyph.glyphRect;
            if (source.width <= 0 || source.height <= 0) return;
            GlyphMetrics metrics = glyph.metrics;
            Texture2D atlas = font.atlasTextures[glyph.atlasIndex];
            var uv = new Rect((source.x - GlyphInset) / (float)atlas.width,
                (source.y - GlyphInset) / (float)atlas.height,
                (source.width + GlyphInset * 2) / (float)atlas.width,
                (source.height + GlyphInset * 2) / (float)atlas.height);
            var rect = new Rect(x + (metrics.horizontalBearingX - GlyphInset) * scale,
                baseline - (metrics.horizontalBearingY + GlyphInset) * scale,
                (metrics.width + GlyphInset * 2) * scale,
                (metrics.height + GlyphInset * 2) * scale);
            draw.Glyph(atlas, rect, uv, color, heavy ? .082f : .012f);
        }

        public void Dispose()
        {
            foreach (Texture2D atlas in font.atlasTextures)
                if (atlas != null) UnityEngine.Object.Destroy(atlas);
            if (font.material != null) UnityEngine.Object.Destroy(font.material);
            UnityEngine.Object.Destroy(font);
        }
    }
}
