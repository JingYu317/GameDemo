"""
Download CC0 AAA scanned PBR industrial 3D models (FBX + 1k/2k textures) and
2K hangar concrete floor PBR maps from Poly Haven official API into Unity Resources.
"""
import json
import os
import urllib.request

OUT_ROOT = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA"
UA = {"User-Agent": "NightShiftWorkshopAAA/1.0"}

MODELS = [
    "concrete_road_barrier",
    "portable_generator",
    "utility_box_01",
    "Barrel_01",
    "propane_tank",
    "steel_frame_shelves_01",
    "portable_welding_cart",
    "flood_lights",
]


def fetch_json(url):
    req = urllib.request.Request(url, headers=UA)
    with urllib.request.urlopen(req, timeout=25) as r:
        return json.loads(r.read().decode("utf-8"))


def download_file(url, dest):
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    if os.path.exists(dest) and os.path.getsize(dest) > 1024:
        return
    req = urllib.request.Request(url, headers=UA)
    with urllib.request.urlopen(req, timeout=45) as r:
        data = r.read()
    with open(dest, "wb") as f:
        f.write(data)


def fetch_model(name):
    print(f"[Model] Querying {name}...")
    files = fetch_json(f"https://api.polyhaven.com/files/{name}")
    # Prefer FBX (1k textures to keep Unity build crisp and fast)
    fbx_root = files.get("fbx")
    if not fbx_root:
        print(f"  No FBX for {name}, skipping.")
        return
    res = "1k" if "1k" in fbx_root else ("2k" if "2k" in fbx_root else next(iter(fbx_root.keys())))
    entry = fbx_root[res].get("fbx")
    if not entry:
        print(f"  No fbx entry under {res} for {name}")
        return

    model_dir = os.path.join(OUT_ROOT, "Models", name)
    fbx_path = os.path.join(model_dir, f"{name}.fbx")
    download_file(entry["url"], fbx_path)

    # Download included PBR textures into the exact relative paths FBX expects
    includes = entry.get("include", {})
    for rel_path, info in includes.items():
        tex_dest = os.path.join(model_dir, rel_path.replace("/", os.sep))
        download_file(info["url"], tex_dest)
    print(f"  OK: {name}.fbx ({os.path.getsize(fbx_path)//1024} KB) + {len(includes)} textures")


def fetch_floor_texture(name="hangar_concrete_floor"):
    print(f"[Texture] Querying {name}...")
    files = fetch_json(f"https://api.polyhaven.com/files/{name}")
    tex_dir = os.path.join(OUT_ROOT, "Textures", name)
    for map_key, out_name in [("Diffuse", "albedo.jpg"), ("nor_gl", "normal.jpg"), ("Rough", "rough.jpg")]:
        m = files.get(map_key)
        if not m:
            continue
        res = "2k" if "2k" in m else "1k"
        fmt = "jpg" if "jpg" in m[res] else "png"
        url = m[res][fmt]["url"]
        dest = os.path.join(tex_dir, out_name)
        download_file(url, dest)
        print(f"  OK: {name}/{out_name} ({os.path.getsize(dest)//1024} KB)")


def main():
    os.makedirs(OUT_ROOT, exist_ok=True)
    fetch_floor_texture("hangar_concrete_floor")
    for m in MODELS:
        try:
            fetch_model(m)
        except Exception as exc:
            print(f"  WARN {m}: {exc}")
    print("ALL POLY HAVEN AAA ASSETS FETCHED!")


if __name__ == "__main__":
    main()
