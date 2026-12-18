"""Rasterize the editable SVG identity sources into Unity textures."""

from argparse import ArgumentParser
from pathlib import Path

from playwright.sync_api import sync_playwright


ROOT = Path(__file__).resolve().parent
UI = ROOT.parent / "Assets/Demo/Resources/NightShift/UI"
ASSETS = (
    ("wordmark.svg", UI / "MillWordmark.png", 1926, 618),
    ("mark.svg", UI / "MillMark.png", 256, 256),
    ("symbols.svg", UI / "MillSymbols.png", 768, 288),
    ("app-icon.svg", ROOT.parent / "Assets/Demo/Rendering/MillAppIcon.png", 512, 512),
)

parser = ArgumentParser(description=__doc__)
parser.add_argument("--browser", help="Path to a Chromium browser, if Playwright Chromium is absent")
args = parser.parse_args()

with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=args.browser)
    for name, destination, width, height in ASSETS:
        page = browser.new_page(viewport={"width": width, "height": height})
        source = (ROOT / "Identity" / name).read_text(encoding="utf-8")
        page.set_content("<style>html,body{margin:0}svg{display:block;width:100vw;height:100vh}</style>" + source)
        page.screenshot(path=str(destination), omit_background=True)
        page.close()
    browser.close()
