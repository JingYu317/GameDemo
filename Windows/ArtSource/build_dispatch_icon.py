"""Draw the game's hand-authored fork carriage badge at Windows icon resolution."""

from pathlib import Path

from PIL import Image, ImageDraw


out = Path(__file__).resolve().parents[1] / "Assets/Demo/Rendering/LastShiftIcon.png"
icon = Image.new('RGBA', (512, 512))
draw = ImageDraw.Draw(icon)

plate = [(106, 20), (426, 20), (492, 86), (492, 406),
         (406, 492), (86, 492), (20, 426), (20, 106)]
draw.polygon([(x, y + 7) for x, y in plate], fill='#090d0e')
draw.polygon(plate, fill='#b1a28a')
panel = [(114, 40), (419, 40), (472, 94), (472, 398),
         (398, 471), (94, 471), (40, 418), (40, 114)]
draw.polygon(panel, fill='#252c29')
draw.line([(114, 46), (418, 46), (464, 93)], fill='#646a5c', width=8)
draw.line([(50, 418), (98, 461), (386, 461)], fill='#111819', width=9)

for x in (82, 430):
    for y in (92, 420):
        draw.ellipse((x - 8, y - 8, x + 8, y + 8), fill='#0f1717', outline='#5f645c', width=3)

color = '#e7b260'
highlight = '#f8dfa0'
shade = '#a86928'
draw.polygon([(119, 164), (222, 164), (251, 193), (405, 193), (365, 239),
              (119, 239), (111, 232), (111, 180)], fill=shade)
draw.polygon([(119, 149), (222, 149), (251, 176), (405, 176), (365, 222),
              (119, 222), (111, 214), (111, 165)], fill=color)
draw.line([(128, 158), (214, 158), (244, 185), (389, 185)], fill=highlight, width=8)
draw.polygon([(122, 235), (173, 235), (173, 323), (315, 323), (281, 359),
              (120, 359), (111, 350), (111, 246)], fill=color)
draw.polygon([(210, 235), (259, 235), (259, 280), (367, 280),
              (333, 312), (210, 312)], fill=shade)
draw.polygon([(210, 232), (259, 232), (259, 270), (367, 270),
              (333, 302), (210, 302)], fill=color)
draw.line([(181, 329), (299, 329)], fill=highlight, width=5)
draw.line([(137, 392), (364, 392)], fill='#393f36', width=4)
for i in range(5):
    x = 177 + 21 * i
    draw.line([(x, 401), (x + 9, 388)], fill='#8e7450', width=4)

icon.save(out)
