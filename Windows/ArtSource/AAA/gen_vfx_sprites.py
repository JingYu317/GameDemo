import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

VFX_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\VFX"
os.makedirs(VFX_DIR, exist_ok=True)
N = 512
rng = np.random.default_rng(77)

def fbm(size, octaves=(4, 8, 16, 32, 64)):
    acc = np.zeros((size, size), dtype=np.float32)
    amp, tot = 0.5, 0.0
    for o in octaves:
        s = rng.random((o, o), dtype=np.float32)
        im = Image.fromarray((s * 255).astype(np.uint8), mode="L").resize((size, size), Image.BICUBIC)
        acc += (np.asarray(im, dtype=np.float32) / 255.0) * amp
        tot += amp
        amp *= 0.55
    return acc / tot

yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
cx, cy = (xx - N*0.5) / (N*0.5), (yy - N*0.5) / (N*0.5)
rr = np.sqrt(cx*cx + cy*cy)
ang = np.arctan2(cy, cx)
n1 = fbm(N)
n2 = fbm(N, (6, 12, 24, 48))

def save_rgba(name, rgb, alpha):
    arr = np.dstack([np.clip(rgb, 0, 1), np.clip(alpha, 0, 1)])
    Image.fromarray((arr * 255).astype(np.uint8), mode="RGBA").save(os.path.join(VFX_DIR, name))

# 1. Vfx_VortexSpiral.png — Swirling turbulent 5-arm plasma vortex spiral
spiral = np.sin(ang * 5.0 + rr * 14.0 + n1 * 5.5) * 0.5 + 0.5
spiral2 = np.sin(ang * 3.0 - rr * 9.0 + n2 * 4.0) * 0.5 + 0.5
ring_mask = np.exp(-((rr - 0.62) / 0.24)**2) * 0.85 + np.exp(-(rr / 0.34)**2) * 0.65
edge_fade = np.clip((1.0 - rr) * 3.2, 0.0, 1.0)
v_alpha = np.clip((spiral * 0.68 + spiral2 * 0.32) * ring_mask * edge_fade * 1.45, 0.0, 1.0)
v_core = np.clip(v_alpha**1.4, 0.0, 1.0)
v_rgb = np.stack([np.clip(0.85 + v_core*0.15,0,1), np.clip(0.55 + v_core*0.45,0,1), np.clip(0.70 + v_core*0.30,0,1)], axis=-1)
save_rgba("Vfx_VortexSpiral.png", v_rgb, v_alpha)

# 2. Vfx_FireSmoke.png — Volumetric billowing fire/smoke cloud puff for ParticleSystems
puff_mask = np.clip(1.0 - (rr / 0.92)**1.8, 0.0, 1.0)
billow = np.clip((n1 * 0.65 + n2 * 0.45 - 0.18) * 1.65, 0.0, 1.0)
f_alpha = np.clip(puff_mask * billow * 1.4, 0.0, 1.0)
hot = np.clip((1.0 - rr * 1.15) * billow * 1.6, 0.0, 1.0)
f_rgb = np.stack([np.clip(0.7 + hot*0.3,0,1), np.clip(0.45 + hot*0.55,0,1), np.clip(0.45 + hot*0.55,0,1)], axis=-1)
save_rgba("Vfx_FireSmoke.png", f_rgb, f_alpha)

# 3. Vfx_LightningArc.png — Jagged branching high-voltage vertical lightning pillar
bolt = Image.new("L", (N, N), 0)
draw = ImageDraw.Draw(bolt)
def draw_branch(x0, y0, x1, y1, width, depth):
    pts = [(x0, y0)]
    steps = 16
    for i in range(1, steps):
        t = i / steps
        jx = (rng.random() - 0.5) * (62.0 / (depth + 1)) * math.sin(t * math.pi)
        pts.append((x0 + (x1 - x0)*t + jx, y0 + (y1 - y0)*t))
    pts.append((x1, y1))
    draw.line(pts, fill=255, width=width)
    if depth < 2:
        for idx in (4, 8, 11):
            bx, by = pts[idx]
            dir_x = (1 if rng.random() > 0.5 else -1) * rng.uniform(55, 115)
            draw_branch(bx, by, bx + dir_x, min(N-10, by + rng.uniform(70, 140)), max(2, width//2), depth+1)

draw_branch(N*0.5, 14, N*0.5, N-14, 14, 0)
draw_branch(N*0.44, 14, N*0.56, N-14, 8, 1)
glow_l = bolt.filter(ImageFilter.GaussianBlur(radius=14))
core_l = bolt.filter(ImageFilter.GaussianBlur(radius=2.5))
ga = np.asarray(glow_l, dtype=np.float32) / 255.0
ca = np.asarray(core_l, dtype=np.float32) / 255.0
l_alpha = np.clip(ga * 1.45 + ca * 1.2, 0.0, 1.0)
l_rgb = np.stack([np.clip(0.72 + ca*0.28,0,1), np.clip(0.65 + ca*0.35,0,1), np.ones_like(ca)], axis=-1)
save_rgba("Vfx_LightningArc.png", l_rgb, l_alpha)

# 4. Vfx_AcidCrater.png — Bubbling caustic molten-slag hazard pool
pool_edge = np.clip((0.88 - rr + (n1 - 0.5)*0.32) * 5.0, 0.0, 1.0)
bubbles = np.clip(np.sin(n2 * 22.0) * 0.5 + 0.5, 0.0, 1.0)**3
a_alpha = np.clip(pool_edge * (0.62 + bubbles * 0.38) * np.clip((1.0 - rr)*2.5,0,1), 0.0, 1.0)
a_rgb = np.stack([np.clip(0.65 + bubbles*0.35,0,1), np.clip(0.95 + bubbles*0.05,0,1), np.clip(0.25 + bubbles*0.55,0,1)], axis=-1)
save_rgba("Vfx_AcidCrater.png", a_rgb, a_alpha)

# 5. Vfx_FlareStar.png — Sharp AAA impact flare star
star_rays = (np.abs(np.cos(ang * 4.0))**10 * 0.65 + np.abs(np.cos(ang * 2.0 + 0.4))**16 * 0.85)
s_alpha = np.clip(np.exp(-(rr / 0.28)**2) * 1.2 + star_rays * np.exp(-rr * 3.2), 0.0, 1.0)
s_rgb = np.ones((N, N, 3), dtype=np.float32)
save_rgba("Vfx_FlareStar.png", s_rgb, s_alpha)

print("GENERATED 5 VFX SPRITES:", os.listdir(VFX_DIR))
