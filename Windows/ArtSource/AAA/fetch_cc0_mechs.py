import os, json, urllib.request, subprocess

OUT_DIR = r"D:\Game\NightShiftScrapper-Upgrade\ArtSource\AAA\CC0Mechs"
UNITY_MECH_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Mechs"
BLENDER = r"D:\Blender\blender.exe"
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(UNITY_MECH_DIR, exist_ok=True)

with open(r"C:\Users\27885\.gemini\antigravity\brain\426e6d6a-e23e-41ef-99f2-3c0369c957e6\scratch\polypizza_mechs.json", "r", encoding="utf-8") as f:
    items = [x for x in json.load(f) if x.get("cc0")]

downloaded = []
for item in items:
    mid = item["id"]
    url = item["glb"]
    dst = os.path.join(OUT_DIR, f"{mid}.glb")
    if not os.path.exists(dst) or os.path.getsize(dst) < 1000:
        print(f"Downloading {mid} <- {url}")
        req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
        data = urllib.request.urlopen(req, timeout=30).read()
        with open(dst, "wb") as out:
            out.write(data)
    sz = os.path.getsize(dst)
    print(f"  {mid}.glb : {sz//1024} KB")
    downloaded.append((mid, dst, sz))

# Sort by file size descending so richest/highest-detail mechs go to Boss & primary enemies!
downloaded.sort(key=lambda x: x[2], reverse=True)
print("\nRanked by detail (file size):")
for mid, dst, sz in downloaded:
    print(f"  {mid}: {sz//1024} KB")

# Map ONLY verified pure CC0 combat robots, walkers & turrets (zero animal models!)
by_id = {mid: dst for mid, dst, _ in downloaded}
mapping = [
    ("Mech_BossHeavy",   by_id["mWojM4i2IH"], 2.85),  # 694KB Heavy Multi-Legged Combat Mech
    ("Mech_BossShunter", by_id["1gNo5ezvmr"], 3.05),  # 550KB Heavy Bipedal Assault Mech
    ("Mech_Shield",      by_id["lFZfDh2hzP"], 2.10),  # 316KB Armed 2-Legged Combat Robot
    ("Mech_Carrier",     by_id["mNJ6poH7Cp"], 1.95),  # Heavy Cannon Turret Walker
    ("Mech_Gunner",      by_id["UDTM6X1y9a"], 1.95),  # 316KB Shoulder-Armed Assault Robot
    ("Mech_Chaser",      by_id["lF3jeRJwiH"], 1.85),  # 291KB Agile Striker Robot
    ("Mech_Dasher",      by_id["ekTQhbJId7"], 1.65),  # Twin-Gun Rapid Turret Bot
    ("Mech_Repair",      by_id["wMb4gh6STL"], 1.55),  # Twin-Barrel Support Drone
]

blender_script = r'''
import bpy, os, sys, json, math
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
jobs = json.loads(args[0])
out_dir = args[1]

for name, glb_path, target_h in jobs:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=glb_path)
    
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    if not meshes:
        print("WARN no meshes in", glb_path)
        continue
    
    # Remove any armature animations/empties that distort rest pose; bake mesh world transforms cleanly
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    for o in list(bpy.context.scene.objects):
        if o.type != 'MESH':
            bpy.data.objects.remove(o, do_unlink=True)
    
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    
    # Compute combined bounds in Blender (Z-up)
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    total_tris = 0
    for o in bpy.context.scene.objects:
        if o.type != 'MESH': continue
        total_tris += len(o.data.polygons)
        for v in o.bound_box:
            w = o.matrix_world @ Vector(v)
            mins.x = min(mins.x, w.x); mins.y = min(mins.y, w.y); mins.z = min(mins.z, w.z)
            maxs.x = max(maxs.x, w.x); maxs.y = max(maxs.y, w.y); maxs.z = max(maxs.z, w.z)
    
    size = maxs - mins
    h = max(0.001, size.z)
    scale = target_h / h
    cx = (mins.x + maxs.x) * 0.5
    cy = (mins.y + maxs.y) * 0.5
    cz = mins.z
    
    for o in bpy.context.scene.objects:
        if o.type != 'MESH': continue
        o.location = (o.location.x - cx, o.location.y - cy, o.location.z - cz)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    for o in bpy.context.scene.objects:
        o.scale = (scale, scale, scale)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    
    # Pack any embedded textures so FBX exports cleanly
    try:
        bpy.ops.file.pack_all()
    except Exception:
        pass
    
    fbx_out = os.path.join(out_dir, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_out,
        use_selection=False,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        path_mode='COPY',
        embed_textures=True,
        mesh_smooth_type='FACE',
    )
    print(f"EXPORTED {name}.fbx | polys={total_tris} | origH={h:.2f} -> {target_h:.2f}m | size={os.path.getsize(fbx_out)//1024}KB")
'''

script_path = os.path.join(OUT_DIR, "_convert_mechs.py")
with open(script_path, "w", encoding="utf-8") as f:
    f.write(blender_script)

cmd = [BLENDER, "-b", "-P", script_path, "--", json.dumps(mapping), UNITY_MECH_DIR]
res = subprocess.run(cmd, capture_output=True, text=True)
print(res.stdout[-2500:])
if res.returncode != 0:
    print("STDERR:", res.stderr[-1500:])
    raise SystemExit(res.returncode)
