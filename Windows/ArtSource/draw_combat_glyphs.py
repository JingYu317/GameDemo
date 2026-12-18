from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

# Hand-drafted silhouettes for the in-game combat overlay. The warm tint is applied in Unity.
SIZE = 128
DESIGN = 96
COLUMNS = 4
DARK, SIDE, FACE, EDGE = (50, 51, 48), (126, 127, 119), (211, 213, 201), (248, 248, 224)


class Engraving:
    def __init__(self):
        self.layer = Image.new("RGBA", (DESIGN * 4, DESIGN * 4))
        self.pen = ImageDraw.Draw(self.layer)

    @staticmethod
    def xy(points):
        return [(round(x * 4), round(y * 4)) for x, y in points]

    def shape(self, points, fill=FACE):
        self.pen.polygon(self.xy(points), fill=fill)

    def line(self, points, thickness=2, fill=EDGE):
        self.pen.line(self.xy(points), fill=fill, width=round(thickness * 4), joint="curve")

    def circle(self, x, y, radius, fill=FACE):
        self.pen.ellipse((round((x - radius) * 4), round((y - radius) * 4),
                          round((x + radius) * 4), round((y + radius) * 4)), fill=fill)

    def render(self):
        shadow = Image.new("RGBA", self.layer.size, (12, 15, 16))
        shadow.putalpha(self.layer.getchannel("A").filter(ImageFilter.MaxFilter(19)).point(lambda a: a * 8 // 10))
        shadow.alpha_composite(self.layer)
        return shadow.resize((SIZE, SIZE), Image.Resampling.LANCZOS)


def pulse(g):
    g.shape([(48, 40), (62, 46), (47, 78), (37, 85), (28, 81), (28, 74), (39, 59)], SIDE)
    g.line([(46, 57), (36, 78)], 3, FACE)
    g.shape([(18, 26), (25, 16), (55, 16), (69, 22), (79, 20), (84, 26), (84, 45),
             (76, 51), (53, 49), (41, 46), (20, 46), (13, 40), (13, 29)])
    g.shape([(13, 30), (24, 29), (24, 44), (20, 46), (13, 40)], SIDE)
    g.shape([(68, 23), (79, 20), (84, 26), (84, 45), (76, 51), (70, 45)], SIDE)
    g.line([(23, 24), (53, 24), (64, 31)], 3)
    for x in (33, 42, 51):
        g.line([(x, 30), (x - 3, 42)], 2.5, DARK)


def reel(g):
    g.shape([(20, 22), (37, 14), (67, 19), (81, 34), (81, 65), (65, 81), (32, 82),
             (16, 70), (12, 38)], SIDE)
    g.line([(25, 74), (25, 83), (75, 83), (83, 74)], 5, FACE)
    g.circle(48, 46, 29, DARK)
    g.circle(46, 45, 27, FACE)
    g.circle(46, 45, 20, DARK)
    g.circle(46, 45, 16, SIDE)
    g.circle(46, 45, 11, DARK)
    g.circle(46, 45, 6, EDGE)
    g.line([(46, 45), (64, 56), (66, 64), (83, 64)], 4, FACE)
    g.line([(22, 39), (26, 29), (37, 22)], 2.5)


def crane(g):
    g.shape([(19, 22), (31, 12), (65, 12), (77, 22), (77, 43), (69, 51),
             (27, 51), (19, 43)], FACE)
    g.line([(18, 22), (78, 22)], 4, EDGE)
    g.shape([(28, 39), (68, 39), (61, 51), (35, 51)], SIDE)
    for x in (32, 46, 60):
        g.line([(x, 28), (x + 5, 40)], 4, DARK)
    g.line([(50, 51), (50, 66), (40, 74), (35, 83), (44, 89), (57, 86), (64, 75)], 7, FACE)
    g.line([(49, 54), (49, 65), (41, 73)], 2)


def rivet(g):
    g.shape([(19, 33), (56, 32), (65, 36), (79, 36), (85, 40), (85, 49), (63, 49),
             (59, 54), (49, 54), (40, 75), (23, 75), (26, 55), (19, 53), (12, 49), (12, 39)])
    g.shape([(25, 53), (45, 53), (36, 72), (24, 72)], SIDE)
    g.shape([(57, 36), (78, 37), (83, 42), (83, 48), (60, 48)], SIDE)
    g.line([(19, 39), (51, 39), (56, 42)], 3)
    g.line([(29, 58), (38, 58)], 2.5, DARK)
    g.line([(28, 64), (35, 64)], 2.5, DARK)


def saw(g):
    g.shape([(16, 76), (16, 65), (29, 45), (47, 47), (57, 64), (27, 82)], SIDE)
    g.shape([(38, 23), (45, 18), (50, 13), (57, 18), (64, 14), (67, 21), (76, 21),
             (76, 29), (83, 34), (79, 41), (85, 47), (79, 53), (81, 61), (73, 64),
             (71, 72), (63, 70), (58, 76), (52, 71), (44, 75), (41, 67), (33, 66),
             (33, 57), (26, 54), (31, 47), (26, 41), (33, 35), (31, 29)])
    g.circle(55, 45, 22, SIDE)
    g.circle(55, 45, 16, FACE)
    g.circle(55, 45, 7, DARK)
    g.line([(18, 66), (28, 54)], 3)


def arc(g):
    g.shape([(17, 65), (17, 44), (25, 35), (70, 35), (79, 44), (79, 65), (70, 74), (26, 74)], SIDE)
    g.line([(24, 61), (24, 24), (29, 17), (35, 17), (40, 24), (40, 42)], 7, FACE)
    g.line([(72, 61), (72, 24), (67, 17), (61, 17), (56, 24), (56, 42)], 7, FACE)
    g.line([(23, 62), (72, 62)], 5, EDGE)
    g.shape([(48, 25), (58, 25), (49, 39), (60, 39), (42, 57), (47, 44), (39, 44)], EDGE)


def grenade(g):
    g.shape([(21, 38), (38, 23), (59, 23), (76, 38), (77, 61), (61, 75),
             (35, 75), (19, 61)], FACE)
    g.shape([(20, 54), (75, 53), (77, 61), (61, 75), (35, 75), (19, 61)], SIDE)
    g.shape([(33, 39), (41, 33), (57, 33), (65, 39), (65, 57), (57, 64),
             (41, 64), (33, 57)], DARK)
    g.shape([(39, 40), (46, 36), (56, 37), (61, 43), (60, 55), (53, 60), (44, 59), (38, 53)], SIDE)
    g.line([(48, 23), (48, 15), (65, 15), (71, 21)], 5, EDGE)
    g.line([(23, 42), (31, 34)], 2)


def loader(g):
    g.shape([(20, 19), (28, 14), (70, 14), (77, 19), (77, 68), (65, 73),
             (65, 26), (32, 26), (32, 73), (20, 66)], SIDE)
    g.shape([(15, 62), (24, 56), (75, 56), (81, 63), (78, 72), (18, 72)])
    g.shape([(23, 65), (34, 65), (34, 77), (28, 88), (14, 88), (23, 78)])
    g.shape([(60, 65), (71, 65), (71, 77), (65, 88), (51, 88), (60, 78)])
    g.line([(22, 61), (77, 61)], 3)


def main():
    out = Path(__file__).resolve().parents[1] / "Assets/Demo/Resources/NightShift/UI/CombatEngravings.png"
    atlas = Image.new("RGBA", (SIZE * COLUMNS, SIZE * 2))
    for i, draft in enumerate((pulse, reel, crane, rivet, saw, arc, grenade, loader)):
        design = Engraving()
        draft(design)
        atlas.paste(design.render(), ((i % COLUMNS) * SIZE, (i // COLUMNS) * SIZE))
    atlas.save(out, optimize=True)


if __name__ == "__main__":
    main()
