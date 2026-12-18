"""Bake tactile matte cast-iron, safety-ochre, enamel-teal, and hazard-stripe hardware into ConsoleHardware.png."""

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont


ROOT = Path(__file__).resolve().parents[2]
UI = ROOT / "Assets/Demo/Resources/NightShift/UI"
RNG = np.random.default_rng(73)


def powder_steel(mask, top_rgb, bot_rgb, grain=2.6, brush=1.2, sheen=4.5):
    """Matte powder-coated & brushed industrial steel with subtle top-left directional catchlight."""
    w, h = mask.size
    x = np.linspace(0, 1, w)[None, :]
    y = np.linspace(0, 1, h)[:, None]
    shoulder = sheen * np.exp(-((x - .18 - y * .08) / .26) ** 2)
    rows = RNG.normal(0, brush, (h, 1))
    grit = shoulder + rows + RNG.normal(0, grain, (h, w))
    t = np.clip(y, 0, 1)
    rgb = np.array(top_rgb) + (np.array(bot_rgb) - np.array(top_rgb)) * t[..., None] + grit[..., None]
    art = Image.fromarray(np.uint8(np.clip(rgb, 0, 255)), "RGB").convert("RGBA")
    art.putalpha(mask)
    return art


def silhouette(size, coords):
    mask = Image.new("L", size, 0)
    ImageDraw.Draw(mask).polygon(coords, fill=255)
    return mask


def hex_bolt(draw, x, y, r=5):
    """Crisp recessed industrial hex socket rivet."""
    draw.ellipse((x - r - 1, y - r, x + r + 1, y + r + 2), fill=(11, 13, 15))
    draw.ellipse((x - r, y - r, x + r, y + r), fill=(68, 75, 81))
    draw.arc((x - r, y - r, x + r, y + r), 190, 325, fill=(138, 146, 152), width=1)
    draw.ellipse((x - r + 2, y - r + 2, x + r - 2, y + r - 2), fill=(26, 30, 34))


def draw_hazard_stripes(img, box, stripe_w=12, dark=(26, 30, 34), ochre=(226, 158, 52)):
    """Paint crisp 45-degree diagonal workshop hazard stripes inside a rectangle."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    strip = Image.new("RGBA", (w, h), (*dark, 255))
    d = ImageDraw.Draw(strip)
    period = stripe_w * 2
    for offset in range(-h - period, w + h + period, period):
        pts = [(offset, h), (offset + stripe_w, h), (offset + stripe_w + h, 0), (offset + h, 0)]
        d.polygon(pts, fill=(*ochre, 255))
    # Subtle industrial paint grain over stripes
    arr = np.array(strip, dtype=np.float32)
    noise = RNG.normal(0, 2.4, (h, w, 1))
    arr[..., :3] = np.clip(arr[..., :3] + noise, 0, 255)
    img.alpha_composite(Image.fromarray(arr.astype(np.uint8), "RGBA"), (x0, y0))


def latch(hot=False):
    """Crisp 45-degree chamfered industrial sheet-metal plate (matte charcoal vs bold safety-ochre stamp)."""
    size = (480, 120)
    # Sharp architectural 45-degree top-right & bottom-left industrial cut (zero bubbly pill curves!)
    shadow_poly = [(4, 8), (456, 8), (476, 28), (476, 114), (24, 114), (4, 94)]
    face_poly = [(4, 5), (456, 5), (476, 25), (476, 106), (24, 106), (4, 86)]

    base = powder_steel(silhouette(size, shadow_poly), (14, 17, 20), (9, 11, 13), grain=1.5, brush=0.6, sheen=0.0)
    if hot:
        face = powder_steel(silhouette(size, face_poly), (235, 168, 58), (206, 138, 39), grain=2.8, brush=1.1, sheen=7.0)
    else:
        face = powder_steel(silhouette(size, face_poly), (39, 45, 50), (26, 30, 35), grain=2.6, brush=1.2, sheen=4.5)
    base.alpha_composite(face)

    d = ImageDraw.Draw(base)
    if hot:
        # Left dark steel anchor stripe for heavy stamped industrial weight
        d.polygon([(4, 5), (17, 5), (17, 106), (24, 106), (4, 86)], fill=(25, 29, 33))
        d.line([(4, 5), (456, 5), (476, 25)], fill=(255, 224, 146), width=2)
        d.line([(476, 25), (476, 106), (24, 106), (4, 86), (4, 5)], fill=(120, 78, 22), width=2)
        # Subtle recessed inner bevel seam
        d.line([(24, 97), (464, 97)], fill=(166, 108, 30), width=2)
    else:
        # Left machined steel vertical status bar + sharp specular catchlight
        d.rectangle((4, 5, 13, 86), fill=(58, 66, 73))
        d.line([(4, 5), (456, 5), (476, 25)], fill=(96, 106, 114), width=2)
        d.line([(476, 25), (476, 106), (24, 106), (4, 86), (4, 5)], fill=(20, 24, 28), width=2)
        d.line([(24, 97), (464, 97)], fill=(48, 55, 61), width=1)
    return base


def keycap():
    """Sharp 45-degree chamfered matte charcoal gunmetal keycap / tag plate."""
    size = (164, 88)
    shadow = [(4, 8), (150, 8), (160, 18), (160, 84), (14, 84), (4, 74)]
    rim = [(4, 5), (150, 5), (160, 15), (160, 77), (14, 77), (4, 67)]
    cap = powder_steel(silhouette(size, shadow), (14, 17, 20), (10, 12, 14), grain=1.4, brush=0.5, sheen=0)
    top = powder_steel(silhouette(size, rim), (46, 53, 59), (28, 33, 38), grain=2.3, brush=1.0, sheen=4.0)
    cap.alpha_composite(top)
    d = ImageDraw.Draw(cap)
    d.line([(4, 5), (150, 5), (160, 15)], fill=(116, 126, 134), width=2)
    d.line([(160, 15), (160, 77), (14, 77), (4, 67), (4, 5)], fill=(24, 28, 32), width=2)
    return cap


def fader():
    """Machined brushed-aluminum fader knob for the 3D physical Settings console."""
    size = (72, 84)
    rim = [(10, 3), (62, 3), (68, 12), (68, 72), (60, 82), (12, 82), (4, 72), (4, 12)]
    cap = powder_steel(silhouette(size, rim), (218, 214, 202), (108, 112, 114), grain=2.0, brush=1.8, sheen=5.0)
    d = ImageDraw.Draw(cap)
    d.line(rim[:4], fill=(246, 240, 224), width=2)
    d.line(rim[3:] + [rim[0]], fill=(44, 49, 53), width=2)
    for y in (28, 42, 56):
        d.line((15, y, 57, y), fill=(48, 53, 57), width=3)
        d.line((16, y + 2, 56, y + 2), fill=(182, 184, 178), width=2)
    return cap


def socket(active=False):
    """Recessed cast-iron ordnance bay slot with sharp 45-degree top-right chamfer."""
    size = (224, 200)
    rim = [(4, 6), (200, 6), (220, 26), (220, 194), (24, 194), (4, 174)]
    well = [(12, 14), (195, 14), (211, 30), (211, 185), (28, 185), (12, 169)]

    art = powder_steel(silhouette(size, rim), (52, 59, 65) if active else (42, 48, 54),
                       (25, 29, 34), grain=2.4, brush=1.0, sheen=3.5)
    inner = powder_steel(silhouette(size, well), (34, 32, 28) if active else (20, 23, 27),
                         (46, 40, 31) if active else (29, 34, 39), grain=2.0, brush=0.8, sheen=2.5)
    art.alpha_composite(inner)
    d = ImageDraw.Draw(art)
    d.line(rim + [rim[0]], fill=(92, 102, 110) if active else (64, 72, 79), width=2)
    if active:
        # Bold stamped safety-ochre crown bar + bottom lock bar
        d.polygon([(4, 6), (200, 6), (220, 26), (210, 26), (194, 14), (4, 14)], fill=(235, 168, 58))
        d.rectangle((24, 186, 220, 194), fill=(235, 168, 58))
        d.line([(4, 6), (200, 6), (220, 26)], fill=(255, 224, 146), width=2)
    return art


def surface():
    """Stamped matte cast-iron machine nameplate / spec panel with recessed hex rivets & ochre top bevel."""
    size = (430, 222)
    rim = [(4, 4), (408, 4), (426, 22), (426, 218), (22, 218), (4, 200)]
    plate = powder_steel(silhouette(size, rim), (33, 38, 43), (22, 26, 30), grain=2.8, brush=1.1, sheen=3.8)
    d = ImageDraw.Draw(plate)
    # Crisp 5px safety-ochre top edge strip & machined steel border
    d.polygon([(4, 4), (408, 4), (414, 10), (4, 10)], fill=(224, 156, 52))
    d.line([(4, 4), (408, 4), (426, 22)], fill=(122, 132, 140), width=2)
    d.line([(426, 22), (426, 218), (22, 218), (4, 200), (4, 4)], fill=(54, 62, 68), width=2)
    for x, y in ((18, 22), (410, 26), (24, 204), (410, 204)):
        hex_bolt(d, x, y, r=4)
    return plate


def rocker():
    """Clean matte charcoal mechanical toggle housing for Settings."""
    size = (184, 80)
    rim = [(4, 12), (14, 4), (170, 4), (180, 12), (180, 68), (170, 76), (14, 76), (4, 68)]
    art = powder_steel(silhouette(size, rim), (52, 59, 65), (30, 35, 40), grain=2.1, brush=0.9, sheen=2.5)
    d = ImageDraw.Draw(art)
    d.rounded_rectangle((12, 13, 171, 65), 8, fill=(14, 17, 20), outline=(78, 86, 92), width=2)
    d.line((24, 66, 158, 66), fill=(104, 112, 118), width=2)
    return art


def hazard_strip():
    """Crisp painted black-and-ochre diagonal workshop hazard stripe bar (480x48)."""
    size = (480, 48)
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    draw_hazard_stripes(img, (0, 0, size[0], size[1]), stripe_w=16, dark=(24, 28, 32), ochre=(228, 160, 52))
    d = ImageDraw.Draw(img)
    d.line((0, 0, size[0], 0), fill=(252, 212, 124), width=2)
    d.line((0, size[1] - 1, size[0], size[1] - 1), fill=(14, 16, 18), width=2)
    return img


def teal_badge():
    """Forklift enamel-teal stamped metal status / category badge (240x88)."""
    size = (240, 88)
    rim = [(4, 4), (224, 4), (236, 16), (236, 84), (16, 84), (4, 72)]
    badge = powder_steel(silhouette(size, rim), (42, 112, 100), (26, 76, 68), grain=2.4, brush=1.0, sheen=5.0)
    d = ImageDraw.Draw(badge)
    d.line([(4, 4), (224, 4), (236, 16)], fill=(112, 184, 170), width=2)
    d.line([(236, 16), (236, 84), (16, 84), (4, 72), (4, 4)], fill=(18, 46, 42), width=2)
    return badge


def wordmark():
    size = (1032, 228)
    ink = Image.new("L", size)
    font = ImageFont.truetype(str(UI.parent / "MillDisplay.ttf"), 217)
    text = "失控车间"
    d = ImageDraw.Draw(ink)
    x0, y0, x1, y1 = d.textbbox((0, 0), text, font=font, stroke_width=1)
    d.text(((size[0] - x1 + x0) // 2 - x0, (size[1] - y1 + y0) // 2 - y0), text,
           fill=255, font=font, stroke_width=1)
    paint = powder_steel(ink, (245, 237, 212), (204, 182, 137), 1.7, .85, 3.0)
    undercoat = Image.new("RGBA", size, (13, 18, 20))
    undercoat.putalpha(ink.filter(ImageFilter.GaussianBlur(1.8)))
    result = Image.new("RGBA", size)
    result.alpha_composite(undercoat, (0, 4))
    result.alpha_composite(paint)
    return result


def main():
    atlas = Image.new("RGBA", (2048, 1024))
    for sprite, position in (
        (latch(False), (8, 8)), (latch(True), (520, 8)),
        (keycap(), (1032, 8)), (fader(), (1544, 8)),
        (socket(False), (8, 264)), (socket(True), (520, 264)),
        (surface(), (1032, 264)), (rocker(), (1544, 264)),
        (hazard_strip(), (1032, 520)), (teal_badge(), (1544, 520)),
        (wordmark(), (8, 776)),
    ):
        atlas.paste(sprite, position)
    out = UI / "ConsoleHardware.png"
    atlas.save(out, optimize=True)
    print("Baked industrial hardware atlas:", out, out.stat().st_size, "bytes")


if __name__ == "__main__":
    main()
