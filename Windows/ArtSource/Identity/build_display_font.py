"""Freeze Noto Serif SC at semibold and subset it to NightShift's display copy."""

from argparse import ArgumentParser
from pathlib import Path

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont


project = Path(__file__).resolve().parents[2]
parser = ArgumentParser(description=__doc__)
parser.add_argument("source", type=Path, help="Noto Serif SC variable TTF or a semibold TTF at weight 600")
args = parser.parse_args()
font = TTFont(args.source)
if "Noto Serif SC" not in font["name"].getDebugName(1):
    parser.error("Expected Noto Serif SC.")
if "fvar" in font:
    instantiateVariableFont(font, {"wght": 600}, inplace=True, updateFontNames=True)
elif font["OS/2"].usWeightClass != 600:
    parser.error("A static font must be weight 600.")

copy = "".join(path.read_text(encoding="utf-8-sig") for path in (project / "Assets/Demo/Runtime").rglob("*.cs"))
codepoints = {ord(ch) for ch in copy if ord(ch) >= 32}
codepoints.update(range(32, 127))
codepoints.update(map(ord, "×%+-./():，。｜、秒‹›…"))
options = subset.Options()
options.name_IDs = [0, 1, 2, 3, 4, 5, 6, 8, 9, 11, 13, 14, 16, 17]
subsetter = subset.Subsetter(options=options)
subsetter.populate(unicodes=codepoints)
subsetter.subset(font)

names = font["name"]
values = {1: "Mill Display", 2: "Regular", 3: "MillDisplay-1", 4: "Mill Display",
          6: "MillDisplay", 16: "Mill Display", 17: "Regular"}
for record in list(names.names):
    if record.nameID in values:
        names.setName(values[record.nameID], record.nameID, record.platformID, record.platEncID, record.langID)
destination = project / "Assets/Demo/Resources/NightShift/MillDisplay.ttf"
font.save(destination)
print(f"{len(font.getBestCmap())} glyph mappings, {destination.stat().st_size} bytes")
