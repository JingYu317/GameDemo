import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

TEX_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Mechs\Textures"
os.makedirs(TEX_DIR, exist_ok=True)
N = 1024

rng = np.random.default_rng(42)

# 1. Generate multi-octave brushed & weathered metal noise
def fbm(size, octaves=(4, 8, 16, 32, 64, 128)):
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 0.5
    tot = 0.0
    for o in octaves:
        small = rng.random((o, o), dtype=np.float32)
        im = Image.fromarray((small * 255).astype(np.uint8), mode="L").resize((size, size), Image.BICUBIC)
        acc += (np.asarray(im, dtype=np.float32) / 255.0) * amp
        tot += amp
        amp *= 0.55
    return acc / tot

noise = fbm(N)
# Horizontal brushed steel streaks
brushed = np.asarray(
    Image.fromarray((rng.random((N, 64)) * 255).astype(np.uint8), mode="L").resize((N, N), Image.BICUBIC),
    dtype=np.float32
) / 255.0

# 2. Height map for riveted heavy-industry steel armor panels (4x4 panel grid + bevel seams + recessed rivets + louvers)
h_img = Image.new("L", (N, N), 185)
d = ImageDraw.Draw(h_img)
step = N // 4
for gx in range(4):
    for gy in range(4):
        x0, y0 = gx * step, gy * step
        x1, y1 = x0 + step - 1, y0 + step - 1
        # Deep recessed panel seam
        d.rectangle([x0, y0, x1, y1], outline=42, width=6)
        # Raised inner bevel lip
        d.rectangle([x0 + 6, y0 + 6, x1 - 6, y1 - 6], outline=228, width=3)
        # Corner & edge rivets (bolted heavy steel!)
        rivet_pts = [
            (x0+22, y0+22), (x1-22, y0+22), (x0+22, y1-22), (x1-22, y1-22),
            (x0+step//2, y0+20), (x0+step//2, y1-20), (x0+20, y0+step//2), (x1-20, y0+step//2)
        ]
        for rx, ry in rivet_pts:
            d.ellipse([rx-7, ry-7, rx+7, ry+7], fill=90)
            d.ellipse([rx-5, ry-5, rx+5, ry+5], fill=248)
        # Add ventilation louver slots on alternating panels
        if (gx + gy) % 2 == 1:
            for k in range(5):
                ly = y0 + 66 + k * 24
                d.rectangle([x0 + 52, ly, x1 - 52, ly + 10], fill=60)
                d.rectangle([x0 + 52, ly + 10, x1 - 52, ly + 13], fill=235)

h_img = h_img.filter(ImageFilter.GaussianBlur(radius=1.1))
height = np.asarray(h_img, dtype=np.float32) / 255.0
height = np.clip(height + (noise - 0.5) * 0.14 + (brushed - 0.5) * 0.05, 0.0, 1.0)

# 3. Convert height map -> crisp tangent-space Normal Map (Unity RGB normal)
gx_arr = np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)
gy_arr = np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)
strength = 6.2
nx = -gx_arr * strength
ny = -gy_arr * strength
nz = np.ones_like(height)
inv_len = 1.0 / np.sqrt(nx*nx + ny*ny + nz*nz)
norm_rgb = np.stack([(nx*inv_len*0.5 + 0.5), (ny*inv_len*0.5 + 0.5), (nz*inv_len*0.5 + 0.5)], axis=-1)
Image.fromarray((np.clip(norm_rgb, 0, 1) * 255).astype(np.uint8), mode="RGB").save(os.path.join(TEX_DIR, "MechArmor_Normal.png"))

# 4. Weathered Painted Metal Albedo (neutral bright value so Unity _BaseColor tints it cleanly for any faction!)
# Seam grime AO + bright chipped edge highlights + subtle oil/dust mottling
seam_ao = np.clip((height - 0.25) / 0.55, 0.42, 1.0)
edge_chip = np.clip((height - 0.84) * 5.0, 0.0, 1.0) * 0.22
grime = 0.86 + (noise - 0.5) * 0.24 + (brushed - 0.5) * 0.08
val = np.clip(seam_ao * grime + edge_chip, 0.25, 1.0)
albedo_rgb = np.stack([val, val * 0.99, val * 0.97], axis=-1)
Image.fromarray((albedo_rgb * 255).astype(np.uint8), mode="RGB").save(os.path.join(TEX_DIR, "MechArmor_Albedo.png"))

# 5. Industrial Safety-Amber & Charcoal Diagonal Hazard-Stripe Albedo (for bumpers, shields & roll-cages!)
haz = np.zeros((N, N, 3), dtype=np.float32)
yy, xx = np.mgrid[0:N, 0:N]
stripe = ((xx + yy) // 72) % 2
amber = np.array([0.96, 0.70, 0.16], dtype=np.float32)
charcoal = np.array([0.16, 0.17, 0.19], dtype=np.float32)
base_haz = np.where(stripe[..., None] == 0, amber, charcoal)
# Add weathered paint chipping & seam AO
haz = np.clip(base_haz * (0.84 + (noise[..., None] - 0.5) * 0.24) * seam_ao[..., None] + edge_chip[..., None] * 0.5, 0.0, 1.0)
Image.fromarray((haz * 255).astype(np.uint8), mode="RGB").save(os.path.join(TEX_DIR, "MechHazard_Albedo.png"))

print("GENERATED 1K PBR TEXTURES:", os.listdir(TEX_DIR))
