"""
Bake 3 sculpted heavy-industry Hextech-style Augment tablet frames (Silver / Gold / Prismatic)
into Assets/Demo/Resources/NightShift/UI/HexAugmentFrames.png (1260 x 600, 3 panels of 420 x 600).
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT_PATH = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\UI\HexAugmentFrames.png"
W, H = 420, 600


def octagon_points(x0, y0, x1, y1, cut_top=28, cut_bot=36):
    """Chamfered industrial monolith silhouette (like TFT Hextech Augment crest)."""
    return [
        (x0 + cut_top, y0),
        (x1 - cut_top, y0),
        (x1, y0 + cut_top),
        (x1, y1 - cut_bot),
        (x1 - cut_bot, y1),
        (x0 + cut_bot, y1),
        (x0, y1 - cut_bot),
        (x0, y0 + cut_top),
    ]


def hex_ring_points(cx, cy, r):
    pts = []
    for i in range(6):
        ang = math.radians(i * 60 - 90)
        pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
    return pts


def bake_tablet(tier: str) -> Image.Image:
    # Palette per tier: Silver (制式), Gold (重工), Prismatic (失控棱彩)
    if tier == "silver":
        bg_top = (28, 36, 40)
        bg_bot = (16, 20, 24)
        bevel_hi = (196, 214, 218)
        bevel_mid = (118, 138, 144)
        bevel_lo = (56, 68, 74)
        accent = (94, 210, 204)
        glow = (82, 198, 196)
    elif tier == "gold":
        bg_top = (42, 34, 24)
        bg_bot = (20, 17, 14)
        bevel_hi = (255, 224, 140)
        bevel_mid = (212, 152, 54)
        bevel_lo = (104, 68, 24)
        accent = (248, 178, 56)
        glow = (255, 162, 46)
    else:  # prismatic
        bg_top = (28, 34, 48)
        bg_bot = (16, 18, 28)
        bevel_hi = (168, 246, 255)
        bevel_mid = (246, 178, 92)
        bevel_lo = (74, 134, 172)
        accent = (106, 236, 255)
        glow = (128, 226, 255)

    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    # 1. Outer drop shadow + soft rarity aura
    aura = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ad = ImageDraw.Draw(aura)
    ad.polygon(octagon_points(18, 26, W - 18, H - 22, 34, 44), fill=(*glow, 70))
    aura = aura.filter(ImageFilter.GaussianBlur(14))
    img = Image.alpha_composite(img, aura)

    # 2. Main sculpted metallic body with vertical brushed gradient + subtle noise
    mask = Image.new("L", (W, H), 0)
    md = ImageDraw.Draw(mask)
    outer_pts = octagon_points(22, 30, W - 22, H - 26, 32, 42)
    md.polygon(outer_pts, fill=255)

    yy = np.linspace(0.0, 1.0, H)[:, None]
    xx = np.linspace(0.0, 1.0, W)[None, :]
    rng = np.random.default_rng(42 if tier == "silver" else (77 if tier == "gold" else 99))
    grain = (rng.normal(0, 3.2, (H, W)) + np.sin(yy * 140.0) * 1.4)

    body = np.zeros((H, W, 4), dtype=np.uint8)
    for c in range(3):
        val = bg_top[c] * (1.0 - yy) + bg_bot[c] * yy
        # Center radial spotlight behind the medallion area (y ~ 0.34)
        dist = np.sqrt((xx - 0.5) ** 2 + ((yy - 0.34) * 1.35) ** 2)
        spot = np.clip(1.0 - dist * 1.75, 0.0, 1.0) ** 2
        val = val + spot * glow[c] * (0.34 if tier != "silver" else 0.22) + grain
        if tier == "prismatic":
            # Subtle iridescent diagonal sheen for Prismatic tier
            sheen = np.sin((xx * 3.8 + yy * 2.4) * math.pi) * 0.5 + 0.5
            val = val + sheen * (16 if c == 2 else (10 if c == 0 else 12)) * spot
        body[:, :, c] = np.clip(val, 0, 255).astype(np.uint8)
    body[:, :, 3] = np.array(mask)
    img = Image.alpha_composite(img, Image.fromarray(body, "RGBA"))

    # 3. Sculpted beveled metallic double-frame + corner armor plates
    frame = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    fd = ImageDraw.Draw(frame)

    # Outer dark chamfer rim
    fd.polygon(outer_pts, outline=(*bevel_lo, 255), width=6)
    # Main bright forged metallic border
    mid_pts = octagon_points(25, 33, W - 25, H - 29, 30, 40)
    fd.polygon(mid_pts, outline=(*bevel_mid, 255), width=3)
    # Top/inner highlight hairline
    hi_pts = octagon_points(28, 36, W - 28, H - 32, 28, 38)
    fd.polygon(hi_pts, outline=(*bevel_hi, 190), width=1)
    # Inner decorative filigree inset
    inner_pts = octagon_points(38, 46, W - 38, H - 42, 22, 30)
    fd.polygon(inner_pts, outline=(*accent, 85), width=1)

    # 4. Top Crown Crest Medallion (TFT Hextech signature crown!)
    cx = W // 2
    crown_pts = [
        (cx - 56, 30),
        (cx - 34, 14),
        (cx + 34, 14),
        (cx + 56, 30),
        (cx + 36, 44),
        (cx - 36, 44),
    ]
    fd.polygon(crown_pts, fill=(*bg_bot, 255), outline=(*bevel_hi, 245), width=2)
    # Glowing rarity gem inside top crown
    gem_pts = [(cx, 19), (cx + 14, 29), (cx, 39), (cx - 14, 29)]
    fd.polygon(gem_pts, fill=(*accent, 255), outline=(255, 255, 255, 220), width=1)

    # 5. Center Hexagonal Forged Medallion Socket for the WorkshopArt illustration
    med_cy = 186
    med_glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    mgd = ImageDraw.Draw(med_glow)
    mgd.ellipse((cx - 102, med_cy - 102, cx + 102, med_cy + 102), fill=(*glow, 88))
    med_glow = med_glow.filter(ImageFilter.GaussianBlur(22))
    img = Image.alpha_composite(img, med_glow)

    hex_outer = hex_ring_points(cx, med_cy, 102)
    hex_inner = hex_ring_points(cx, med_cy, 94)
    fd.polygon(hex_outer, fill=(14, 18, 22, 225), outline=(*bevel_mid, 255), width=3)
    fd.polygon(hex_inner, outline=(*bevel_hi, 165), width=1)

    # 6. Ornate Metallic Divider below Title area (y = 366)
    div_y = 366
    fd.line([(64, div_y), (cx - 16, div_y)], fill=(*bevel_mid, 180), width=2)
    fd.line([(cx + 16, div_y), (W - 64, div_y)], fill=(*bevel_mid, 180), width=2)
    fd.polygon([(cx, div_y - 6), (cx + 8, div_y), (cx, div_y + 6), (cx - 8, div_y)],
               fill=(*accent, 235), outline=(*bevel_hi, 220), width=1)

    # 7. Forged corner rivets
    for rx, ry in [(48, 56), (W - 48, 56), (52, H - 56), (W - 52, H - 56)]:
        fd.ellipse((rx - 4, ry - 4, rx + 4, ry + 4), fill=(*bevel_lo, 255), outline=(*bevel_hi, 200), width=1)

    # 8. Bottom V-accent filigree
    fd.line([(cx - 48, H - 30), (cx, H - 20), (cx + 48, H - 30)], fill=(*accent, 220), width=3)

    img = Image.alpha_composite(img, frame)
    return img


def main():
    atlas = Image.new("RGBA", (W * 3, H), (0, 0, 0, 0))
    for i, tier in enumerate(["silver", "gold", "prismatic"]):
        atlas.paste(bake_tablet(tier), (i * W, 0))
    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    atlas.save(OUT_PATH)
    print(f"Saved {OUT_PATH} ({atlas.size[0]}x{atlas.size[1]}, {os.path.getsize(OUT_PATH)} bytes)")


if __name__ == "__main__":
    main()
