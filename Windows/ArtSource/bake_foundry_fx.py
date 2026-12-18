"""Bake the original contact, smoke and projection masks for Night Shift."""
from pathlib import Path

import numpy as np
from PIL import Image

SIZE = 128
grid = np.linspace(-1, 1, SIZE)
x, y = np.meshgrid(grid, -grid)
r = np.hypot(x, y)
theta = np.arctan2(y, x)
rng = np.random.default_rng(41708)


def clamp(value):
    return np.clip(value, 0, 1)


def ease(low, high, value):
    t = clamp((value - low) / (high - low))
    return t * t * (3 - 2 * t)


def noise(side, generator=rng):
    cells = (generator.random((side, side)) * 255).astype(np.uint8)
    return np.asarray(Image.fromarray(cells).resize((SIZE, SIZE), Image.Resampling.BICUBIC)) / 255


def lobe(cx, cy, length, width, angle=0):
    dx, dy = x - cx, y - cy
    along = dx * np.cos(angle) + dy * np.sin(angle)
    across = dy * np.cos(angle) - dx * np.sin(angle)
    return np.exp(-2.4 * ((along / length) ** 2 + (across / width) ** 2))


def polygon(points):
    from PIL import ImageDraw
    mask = Image.new("L", (SIZE * 3, SIZE * 3))
    coords = [((px + 1) * (SIZE * 3 - 1) / 2, (1 - py) * (SIZE * 3 - 1) / 2) for px, py in points]
    ImageDraw.Draw(mask).polygon(coords, fill=255)
    return np.asarray(mask.resize((SIZE, SIZE), Image.Resampling.LANCZOS)) / 255


def tile(mask, heat=0., light=1.):
    rgb = np.stack((np.broadcast_to(clamp(mask), x.shape), np.broadcast_to(clamp(heat), x.shape),
                    np.broadcast_to(clamp(light), x.shape)), axis=-1)
    return Image.fromarray(np.uint8(rgb * 255))


grain = .48 * noise(9) + .34 * noise(19) + .18 * noise(67)
border = (1 - ease(.82, .99, np.abs(x))) * (1 - ease(.82, .99, np.abs(y)))
flare = lobe(-.13, .03, .43, .24, .20) + .68 * lobe(.17,.13,.76,.10,.46)
flare += .42 * lobe(.14,-.16,.55,.17,-.55) + .26 * lobe(-.31,-.11,.36,.15,2.6)
spark = lobe(.28,.03,.57,.23,.06) + .42 * lobe(-.15,-.04,.79,.15,.06)
muzzle = lobe(-.21,0,.52,.38) + .71 * lobe(.16,.12,.64,.19,.35) + .38 * lobe(.16,-.13,.43,.20,-.38)
scored = ease(.25,.70, grain) * (.69 + .31 * np.cos(x*63 + y*8 + 3*noise(12)))
tiles = [tile(flare * border * (.72 + .48 * grain), ease(.48,1.22,flare), grain),
         tile(spark*border, ease(.37,1.09,spark), grain),
         tile(muzzle*border*(.65+.56*grain), ease(.5,1.24,muzzle), grain),
         tile(1.,scored,grain)]

# Use the same lobe centers across all smoke frames so the curl rolls instead of boiling.
smoke_centers = [(-.41,.03,.57,.47),(-.15,.26,.64,.58),(.21,.16,.56,.68),(.41,-.14,.53,.32),
                 (-.11,-.29,.70,.38),(-.40,-.27,.48,.34),(.23,-.21,.37,.47)]
for frame in range(4):
    t = frame / 3
    puffs = np.zeros(x.shape)
    for i, (cx, cy, sx, sy) in enumerate(smoke_centers):
        radial = .92 + t * .28
        puffs += lobe(cx * radial + .08*t, cy * radial + .12*t,
                      sx*(.8+.33*t), sy*(.81+.39*t), .15*i + .6*t) * (.55 if i in (0,5) else .79)
    holes = .52 + .83 * np.roll(grain, (frame * 3, -frame * 2), axis=(0,1))
    mask = ease(.045, .85, puffs*holes)*border
    crown = clamp(.57 + y*.27 + .31*grain - puffs*.19)
    tiles.append(tile(mask, crown, puffs*.46))

# The rolled front, a hot vapor envelope and the abrasive swept face carry individual silhouettes.
plume = (.58*lobe(-.50,.02,.61,.51,.21) + .96*lobe(.03,.23,.54,.48,.36)
         + .67*lobe(.56,-.05,.44,.66,-.44) + .34*lobe(.34,-.31,.62,.47,.16))
volt = (.61*lobe(-.58,-.02,.51,.39,.34) + .83*lobe(-.13,.11,.56,.57,-.21)
        + .94*lobe(.37,-.02,.54,.41,.35) + .71*lobe(.72,.21,.29,.39,-.2))
scythe = ease(-.91,-.46,x) * (1-ease(.68,.98,x)) * ease(-.90,-.32,y) * (1-ease(.54,.91,y))
scythe *= .35 + .63 * ease(.23,.75, grain + .14*np.sin(17*y+6*x))
dustmark = ease(.18,.71,grain + .14 * np.sin(9*x+12*y))
tiles += [tile(ease(.05,.82,plume*(.81+.40*grain))*border, ease(.44,1.,plume), grain),
          tile(ease(.08,.84,volt*(.59+.81*grain))*border, ease(.49,.98,volt), grain),
          tile(scythe, ease(-.50,.76,y), grain),
          tile(dustmark, noise(12), grain)]

arrow = polygon([(-.76,-.65),(-.44,-.29),(-.24,-.29),(-.24,.24),(-.55,.24),(0,.79),
                 (.55,.24),(.24,.24),(.24,-.29),(.44,-.29),(.76,-.65),(0,-.44)])
clamp_plates = polygon([(-.91,-.58),(-.60,-.73),(-.60,.37),(-.40,.62),(-.67,.69),(-.91,.39)])
clamp_plates = np.maximum(clamp_plates, clamp_plates[:, ::-1])
anchor = polygon([(0,.76),(.63,.26),(.53,-.40),(0,-.75),(-.60,-.37),(-.64,.28)])
anchor *= .67 + .33 * ease(.32,.63, np.abs(x)+np.abs(y*.79))
vents = ease(.12,.58, .5+.5*np.cos(14*x+5*y)) * border
tiles += [tile(arrow, grain, .78+.22*grain),tile(clamp_plates,grain, .78+.22*grain),
          tile(anchor,grain, .78+.22*grain),tile(vents,grain,plume)]

atlas = Image.new("RGB", (4*SIZE, 4*SIZE))
for index, image in enumerate(tiles):
    atlas.paste(image, ((index % 4)*SIZE, (index // 4)*SIZE))
destination = Path(__file__).resolve().parents[1] / "Assets/Demo/Resources/NightShift/Effects/FoundryFxAtlas.png"
atlas.save(destination, optimize=True)
print(destination, destination.stat().st_size)
