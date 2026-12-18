"""Bake a tileable mask for trowel passes, bare aggregate and patches of sand."""
from pathlib import Path
import numpy as np
from PIL import Image

SIZE = 512
rng = np.random.default_rng(2810)
v, u = np.mgrid[:SIZE, :SIZE] / SIZE


def grain(columns, rows, x, y):
    grid = rng.random((rows, columns))
    x = (x % 1) * columns
    y = (y % 1) * rows
    xi = x.astype(int)
    yi = y.astype(int)
    fx = x - xi
    fy = y - yi
    fx *= fx * (3 - 2 * fx)
    fy *= fy * (3 - 2 * fy)
    top = (1 - fx) * grid[yi, xi] + fx * grid[yi, (xi + 1) % columns]
    bottom = (1 - fx) * grid[(yi + 1) % rows, xi] + fx * grid[(yi + 1) % rows, (xi + 1) % columns]
    return top * (1 - fy) + bottom * fy


def levels(field, low, high):
    return np.clip((field - low) / (high - low), 0, 1)


sink = grain(5, 6, u, v)
spread = grain(21, 11, u + .036 * sink, v - .05 * sink)
fine = grain(127, 109, u, v)
dust = grain(39, 27, u, v)
passes = grain(43, 12, u + .094 * sink, v + u + spread * .047)
wash = levels(.67 * sink + .26 * spread + .17 * fine, .29, .79)
wear = levels(.56 * passes + .39 * dust + .18 * fine, .39, .82)
aggregate = levels(.77 * fine + .23 * dust, .68, .9)
contrast = .30 + wash * .37 + wear * .21 + aggregate * .12
hue = .10 + wash * .44 + wear * .29 + dust * .17
stencil = .38 + passes * .41 + fine * .21
packed = np.stack((contrast, hue, stencil), axis=2)

root = Path(__file__).resolve().parents[1]
output = root / "Assets/Demo/Resources/ConcretePatina.png"
Image.fromarray(np.rint(packed * 255).astype("uint8")).save(output, optimize=True)
print(output)
