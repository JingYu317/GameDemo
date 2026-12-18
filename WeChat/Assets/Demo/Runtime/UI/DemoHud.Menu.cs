using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private static readonly Color MenuPaper = Hex(0xF2E9D6);
        private static readonly Color MenuMuted = Hex(0xB4BCC0);
        private static readonly Color MenuDark = Hex(0x16191C);
        private static readonly Color StampInk = Hex(0x15181B);
        private static readonly Color MenuAmber = Hex(0xECA63B);
        private static readonly Color MenuTeal = Hex(0x4AB3A2);
        private static readonly Color MenuSteel = Hex(0x555F67);
        private static readonly Color ForgeGold = Hex(0xC9A063);

        // Top-left pixel rectangles baked by ArtSource/Identity/draw_menu_hardware.py.
        private static readonly Rect LatchArt = new Rect(8, 8, 480, 120);
        private static readonly Rect LiveLatchArt = new Rect(520, 8, 480, 120);
        private static readonly Rect KeyArt = new Rect(1032, 8, 164, 88);
        private static readonly Rect FaderArt = new Rect(1544, 8, 72, 84);
        private static readonly Rect SocketArt = new Rect(8, 264, 224, 200);
        private static readonly Rect LiveSocketArt = new Rect(520, 264, 224, 200);
        private static readonly Rect SurfaceArt = new Rect(1032, 264, 430, 222);
        private static readonly Rect RockerArt = new Rect(1544, 264, 184, 80);
        private static readonly Rect HazardArt = new Rect(1032, 520, 480, 48);
        private static readonly Rect TealBadgeArt = new Rect(1544, 520, 240, 88);
        private static readonly Rect WordmarkArt = new Rect(8, 776, 1032, 228);

        private float MenuLeft => left + 105;
        private float MenuFooter => top + 811;

        private void MenuBackdrop(float fadeEnd = 820, float floorAt = 740, float darkness = 1)
        {
            float mid = left + 470;
            float end = left + fadeEnd;
            Color side = Alpha(MenuDark, .84f * darkness);
            draw.Gradient(new Rect(0, 0, mid, view.y), Alpha(MenuDark, .94f * darkness), side, side, Alpha(MenuDark, .94f * darkness));
            draw.Gradient(new Rect(mid, 0, end - mid, view.y), side, Alpha(MenuDark, 0), Alpha(MenuDark, 0), side);
            Color topShadow = Alpha(MenuDark, .56f * darkness);
            draw.Gradient(new Rect(0, 0, view.x, top + 120), topShadow, topShadow, Alpha(MenuDark, 0), Alpha(MenuDark, 0));
            Color bottomShadow = Alpha(MenuDark, .84f * darkness);
            draw.Gradient(new Rect(0, top + floorAt, view.x, view.y - top - floorAt),
                Alpha(MenuDark, 0), Alpha(MenuDark, 0), bottomShadow, bottomShadow);
        }

        private void MainMenuPlate(Rect plate)
        {
            draw.Feather(new Rect(plate.x - 18, plate.y - 12, plate.width + 36, plate.height + 28),
                new Color(.04f, .03f, .05f, .48f));
            draw.Plate(plate, 14f,
                new Color(.12f, .11f, .14f, .82f),
                new Color(.07f, .07f, .09f, .88f),
                Alpha(ForgeGold, .44f));
            Rect inner = Inset(plate, 5f);
            draw.Plate(inner, 10f,
                new Color(.07f, .07f, .09f, .68f),
                new Color(.05f, .05f, .07f, .74f),
                Alpha(Hex(0x7A6F72), .26f));
            Color rivet = Alpha(ForgeGold, .58f);
            draw.Diamond(new Vector2(plate.x + 14, plate.y + 14), 2.5f, rivet);
            draw.Diamond(new Vector2(plate.xMax - 14, plate.y + 14), 2.5f, rivet);
            draw.Diamond(new Vector2(plate.x + 14, plate.yMax - 14), 2.5f, rivet);
            draw.Diamond(new Vector2(plate.xMax - 14, plate.yMax - 14), 2.5f, rivet);
        }

        // True 45-degree painted workshop hazard stripes (crops UV horizontally to preserve exact 45-deg stripe pitch).
        private void HazardBar(Rect bounds, float opacity = 1f)
        {
            float aspect = bounds.width / Mathf.Max(1f, bounds.height);
            float sampleW = Mathf.Clamp(HazardArt.height * aspect, 16f, HazardArt.width);
            var crop = new Rect(HazardArt.x, HazardArt.y, sampleW, HazardArt.height);
            ConsoleArt(crop, bounds, Alpha(Color.white, opacity));
        }

        // Solid machined workshop steel rule with ochre anchor block (zero delicate fantasy hairlines).
        private void IndustrialRule(float x, float y, float width, bool ochreAnchor = true)
        {
            if (ochreAnchor)
            {
                float anchor = Mathf.Min(42f, width * .16f);
                draw.Fill(new Rect(x, y, anchor, 3f), MenuAmber);
                draw.Fill(new Rect(x + anchor + 4f, y + .6f, Mathf.Max(0, width - anchor - 4f), 1.8f), Alpha(MenuSteel, .62f));
            }
            else
            {
                draw.Fill(new Rect(x, y, width, 1.5f), Alpha(MenuSteel, .52f));
            }
        }

        private void TealBadge(Rect bounds, string label, float size = 16.5f)
        {
            ConsoleSlice(TealBadgeArt, bounds, new Vector2(18, 18), Color.white);
            displayType.Label(label, bounds, size, MenuPaper, TextSide.Center, tracking: 1.4f, shadow: true);
        }

        private static Rect ArtUV(Rect pixels)
        {
            const float width = 2048f;
            const float height = 1024f;
            return new Rect(pixels.x / width, (height - pixels.yMax) / height, pixels.width / width, pixels.height / height);
        }

        private void ConsoleArt(Rect pixels, Rect bounds, Color tint)
        {
            draw.ArtRegion(consoleHardware, bounds, ArtUV(pixels), tint);
        }

        private void ConsoleCase(Rect bounds, float opacity = 1)
        {
            ConsoleSlice(SurfaceArt, bounds, new Vector2(34, 34), Alpha(Color.white, opacity));
        }

        private void ConsoleSlice(Rect pixels, Rect bounds, Vector2 border, Color tint)
        {
            var bottomLeft = new Rect(pixels.x, 1024f - pixels.yMax, pixels.width, pixels.height);
            draw.ArtNineSlice(consoleHardware, bounds, bottomLeft, border, tint);
        }

        private void MenuSection(string label)
        {
            float y = top + 56f;
            HazardBar(new Rect(MenuLeft, y + 14, 36, 12), .92f);
            var title = new Rect(MenuLeft + 48, y, 410, 40);
            displayType.Paint(label, title, 25, MenuPaper, shadow: true, tracking: 2.6f);
            float end = title.x + displayType.Measure(label, 25) + Mathf.Max(0, label.Length - 1) * 2.6f + 18;
            draw.Fill(new Rect(end, title.center.y, 120, 2f), Alpha(MenuSteel, .58f));
        }

        private void MenuSubject(string label, float size = 68)
        {
            Heading(label, new Rect(MenuLeft - 3, top + 190, 594, 96), size);
        }

        private void Heading(string label, Rect bounds, float size) =>
            displayType.Paint(label, bounds, size, MenuPaper, shadow: true, tracking: size >= 44 ? 2.2f : 1.4f);

        private void MenuFocus(Rect r, float focus)
        {
            if (focus <= 0) return;
            Color light = Alpha(MenuPaper, focus * .90f);
            float corner = Mathf.Min(13, r.width * .15f);
            var a = new Vector2(r.x, r.y);
            var b = new Vector2(r.xMax, r.yMax);
            draw.Stroke(a + Vector2.up * 8, a, 1.5f, light);
            draw.Stroke(a, a + Vector2.right * corner, 1.5f, light);
            draw.Stroke(b - Vector2.up * 8, b, 1.5f, light);
            draw.Stroke(b, b - Vector2.right * corner, 1.5f, light);
        }

        private void StationCommand(string id, string label, string command, Rect hit, MillGlyph glyph, bool primary = false,
            string status = null)
        {
            Register(id, hit, command);
            float focus = FocusAmount(id);
            bool down = pressedId == id;
            Rect plate = Inset(hit, 2);
            if (down) plate.y += 1.5f;
            Color lamp = primary ? MenuAmber : MenuTeal;
            if (primary || focus > 0)
            {
                draw.Feather(new Rect(plate.x - 23, plate.y - 3, 145, plate.height + 7), Alpha(lamp, .09f + focus * .065f));
                draw.Fill(new Rect(plate.x, plate.y + 13, 2.3f, plate.height - 26), Alpha(lamp, .55f + focus * .45f));
            }
            DrawGlyph(glyph, new Vector2(plate.x + 25, plate.center.y), 24, primary || focus > 0 ? lamp : MenuMuted);
            float statusWidth = status == null ? 0 : 72;
            displayType.Label(label, new Rect(plate.x + 53, plate.y, plate.width - 98 - statusWidth, plate.height), primary ? 27 : 23.5f,
                primary || focus > 0 ? MenuPaper : MenuMuted, tracking: 1.8f, shadow: true);
            if (status != null)
                displayType.Label(status, new Rect(plate.xMax - 102, plate.y, 72, plate.height), 16.5f, MenuMuted,
                    TextSide.Right, tracking: 1.0f, shadow: true);
            Chevron(new Vector2(plate.xMax - 12 + focus * 2, plate.center.y), false, Color.Lerp(MenuSteel, lamp, focus));
            draw.Stroke(new Vector2(plate.x + 17, plate.yMax), new Vector2(plate.xMax, plate.yMax), 1, Alpha(MenuSteel, .55f));
            MenuFocus(new Rect(plate.x + 10, plate.y + 3, plate.width - 11, plate.height - 7), focus);
        }

        private void MenuLink(string id, string label, string command, Rect hit, float size = 21, bool back = false)
        {
            Register(id, hit, command);
            float focus = FocusAmount(id);
            Color ink = Color.Lerp(MenuMuted, MenuPaper, focus);
            float start = hit.x + (back ? 20 : 6);
            float tagWidth = displayType.Label(label, new Rect(start, hit.y, hit.width - 34, hit.height), size, ink,
                tracking: 1.3f, shadow: true);
            Chevron(new Vector2(back ? hit.x + 6 : start + tagWidth + 14, hit.center.y), back,
                focus > 0 ? MenuAmber : MenuMuted);
            if (focus > 0)
                draw.Fill(new Rect(start, hit.yMax - 4, tagWidth, 2f), Alpha(MenuAmber, focus));
        }

        private void MenuBack(string id = "back", string command = "back", string label = "返回")
        {
            float labelWidth = displayType.Measure(label, 21) + Mathf.Max(0, label.Length - 1) * 1.4f;
            var hit = new Rect(MenuLeft, MenuFooter, labelWidth + 80, 42);
            if (TouchLayout)
            {
                MenuLink(id, label, command, hit, 21, back: true);
                return;
            }
            Register(id, hit, command);
            float focus = FocusAmount(id);
            KeyTop(controllerNavigation ? "B" : "Esc", new Rect(hit.x, hit.y + 2, 50, 36), focus > 0 ? MenuAmber : MenuPaper);
            displayType.Label(label, new Rect(hit.x + 62, hit.y, labelWidth + 14, hit.height), 21,
                Color.Lerp(MenuMuted, MenuPaper, .55f + focus * .45f), tracking: 1.4f, shadow: true);
            if (focus > 0)
                draw.Fill(new Rect(hit.x + 62, hit.yMax - 4, labelWidth, 2f), Alpha(MenuAmber, focus));
        }

        // High-contrast heavy-industry stamped sheet-metal button (safety-ochre w/ dark ink for Primary; matte steel w/ ochre bar for Secondary).
        private void MenuPrimary(string id, string label, string command, Rect hit, MillGlyph? glyph = null) =>
            MenuLatch(id, label, command, hit, true, glyph);

        private void MenuLatch(string id, string label, string command, Rect hit, bool primary, MillGlyph? glyph = null, bool enabled = true)
        {
            Register(id, hit, command, enabled);
            float focus = enabled ? FocusAmount(id) : 0f;
            Rect face = hit;
            if (enabled && pressedId == id) face.y += 1.5f;
            float alpha = enabled ? 1f : .48f;

            if (primary)
            {
                Color tint = Color.Lerp(Color.white, Hex(0xFFF6E2), focus);
                ConsoleSlice(LiveLatchArt, face, new Vector2(28, 28), Alpha(tint, alpha));
                float start = face.x + 26;
                if (glyph.HasValue)
                {
                    DrawGlyph(glyph.Value, new Vector2(start + 12, face.center.y - 1), 23, Alpha(StampInk, alpha));
                    start += 34;
                }
                displayType.Label(label, new Rect(start, face.y - 1, face.xMax - start - 34, face.height),
                    24.5f, Alpha(StampInk, alpha), tracking: 2.0f, shadow: false);
                if (enabled)
                    Chevron(new Vector2(face.xMax - 20 + focus * 3, face.center.y - 1), false, Alpha(StampInk, .88f));
                if (focus > 0)
                    draw.Fill(new Rect(face.x + 14, face.yMax - 5, face.width - 28, 2.4f), Alpha(StampInk, focus * .65f));
            }
            else
            {
                Color tint = Color.Lerp(Hex(0xE8ECEF), Color.white, focus);
                ConsoleSlice(LatchArt, face, new Vector2(28, 28), Alpha(tint, alpha));
                if (focus > 0)
                    draw.Fill(new Rect(face.x + 3, face.y + 4, 5.5f, face.height - 14), Alpha(MenuAmber, focus * alpha));
                float start = face.x + 24;
                if (glyph.HasValue)
                {
                    DrawGlyph(glyph.Value, new Vector2(start + 12, face.center.y - 1), 22,
                        Alpha(Color.Lerp(MenuMuted, MenuAmber, focus), alpha));
                    start += 34;
                }
                displayType.Label(label, new Rect(start, face.y - 1, face.xMax - start - 34, face.height),
                    22f, Alpha(Color.Lerp(MenuMuted, MenuPaper, .45f + focus * .55f), alpha), tracking: 1.5f, shadow: true);
                if (enabled)
                    Chevron(new Vector2(face.xMax - 20 + focus * 3, face.center.y - 1), false,
                        Color.Lerp(MenuSteel, MenuAmber, focus));
            }
        }

        private void MenuChoice(string id, string label, string command, MillGlyph glyph, Rect hit, bool active, Color signal)
        {
            Register(id, hit, command);
            float focus = FocusAmount(id);
            ConsoleSlice(active ? LiveLatchArt : LatchArt, hit, new Vector2(24, 24),
                Alpha(Color.white, active ? 1f : .88f + focus * .12f));
            if (!active && focus > 0)
                draw.Fill(new Rect(hit.x + 3, hit.y + 4, 5f, hit.height - 12), Alpha(signal, focus));
            Color ink = active ? StampInk : (focus > 0 ? MenuPaper : MenuMuted);
            var mark = new Vector2(hit.x + 28, hit.center.y - 1);
            DrawGlyph(glyph, mark, 21, active ? StampInk : (focus > 0 ? signal : MenuMuted));
            displayType.Label(label, new Rect(hit.x + 48, hit.y - 1, hit.width - 54, hit.height), 20.5f,
                ink, tracking: 1.0f, shadow: !active);
        }

        private void ActionPlate(string id, string label, Rect bounds, string command, bool primary = false, bool back = false)
        {
            if (primary) MenuPrimary(id, label, command, bounds);
            else MenuLink(id, label, command, bounds, 22, back);
        }
    }
}
