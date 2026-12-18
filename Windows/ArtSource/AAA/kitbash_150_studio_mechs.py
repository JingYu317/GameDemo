import bpy, bmesh, math, os, random
from mathutils import Vector

MACH_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\Machines"
CC0_DIR  = r"D:\Game\NightShiftScrapper-Upgrade\ArtSource\AAA\CC0Mechs"
BOSS_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Bosses"
MOB_DIR  = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Mobs"
PREVIEW  = r"C:\Users\27885\.gemini\antigravity\brain\426e6d6a-e23e-41ef-99f2-3c0369c957e6\scratch\kitbash_preview.png"
os.makedirs(BOSS_DIR, exist_ok=True)
os.makedirs(MOB_DIR, exist_ok=True)

# 30 Bright Sunlit Heavy-Industry Stage Palettes (zero dark gloomy mud!)
STAGE_PALETTES = [
    ((0.84,0.40,0.22),(0.34,0.48,0.50),(0.96,0.74,0.20),(1.00,0.36,0.16)),
    ((0.32,0.58,0.56),(0.28,0.34,0.38),(0.96,0.76,0.22),(0.20,0.96,1.00)),
    ((0.90,0.66,0.20),(0.30,0.36,0.40),(0.98,0.82,0.26),(1.00,0.70,0.16)),
    ((0.38,0.54,0.68),(0.26,0.32,0.38),(0.96,0.68,0.20),(0.24,0.88,1.00)),
    ((0.84,0.30,0.26),(0.30,0.34,0.38),(0.98,0.72,0.20),(1.00,0.28,0.18)),
    ((0.46,0.62,0.38),(0.30,0.34,0.32),(0.96,0.78,0.22),(0.46,0.98,0.36)),
    ((0.78,0.50,0.28),(0.34,0.32,0.30),(0.98,0.76,0.24),(1.00,0.58,0.16)),
    ((0.40,0.48,0.58),(0.26,0.30,0.36),(0.96,0.68,0.20),(0.32,0.82,1.00)),
    ((0.86,0.44,0.32),(0.34,0.32,0.34),(0.98,0.76,0.22),(1.00,0.42,0.20)),
    ((0.30,0.60,0.50),(0.28,0.36,0.34),(0.96,0.74,0.20),(0.22,0.98,0.78)),
    ((0.72,0.58,0.28),(0.32,0.34,0.32),(0.98,0.80,0.24),(1.00,0.78,0.20)),
    ((0.54,0.62,0.66),(0.28,0.34,0.38),(0.96,0.70,0.20),(0.32,0.94,1.00)),
    ((0.32,0.52,0.76),(0.26,0.32,0.38),(0.96,0.74,0.22),(0.24,0.90,1.00)),
    ((0.90,0.52,0.20),(0.32,0.30,0.32),(0.98,0.78,0.22),(1.00,0.50,0.14)),
    ((0.28,0.64,0.66),(0.26,0.34,0.38),(0.94,0.74,0.22),(0.20,0.98,0.94)),
    ((0.64,0.54,0.46),(0.32,0.32,0.32),(0.96,0.72,0.20),(1.00,0.62,0.18)),
    ((0.86,0.42,0.18),(0.30,0.30,0.34),(0.98,0.78,0.22),(1.00,0.46,0.12)),
    ((0.44,0.60,0.42),(0.28,0.34,0.32),(0.96,0.76,0.20),(0.54,0.98,0.30)),
    ((0.88,0.34,0.22),(0.32,0.30,0.30),(0.98,0.72,0.18),(1.00,0.36,0.14)),
    ((0.56,0.42,0.68),(0.28,0.28,0.34),(0.96,0.74,0.20),(0.78,0.46,1.00)),
    ((0.78,0.62,0.26),(0.32,0.32,0.34),(0.98,0.78,0.22),(1.00,0.74,0.18)),
    ((0.36,0.54,0.64),(0.28,0.32,0.36),(0.96,0.70,0.18),(0.26,0.92,1.00)),
    ((0.84,0.32,0.34),(0.30,0.30,0.32),(0.98,0.72,0.20),(1.00,0.30,0.26)),
    ((0.56,0.66,0.48),(0.32,0.34,0.32),(0.96,0.76,0.20),(0.38,0.98,0.56)),
    ((0.34,0.48,0.74),(0.26,0.30,0.36),(0.98,0.74,0.20),(0.30,0.84,1.00)),
    ((0.86,0.50,0.24),(0.32,0.32,0.34),(0.98,0.76,0.20),(1.00,0.54,0.16)),
    ((0.66,0.38,0.58),(0.30,0.28,0.32),(0.96,0.72,0.20),(0.94,0.38,0.80)),
    ((0.40,0.62,0.56),(0.28,0.34,0.34),(0.96,0.74,0.20),(0.22,0.98,0.84)),
    ((0.92,0.38,0.18),(0.28,0.28,0.30),(0.98,0.78,0.20),(1.00,0.40,0.12)),
    ((0.32,0.36,0.44),(0.22,0.26,0.32),(0.98,0.76,0.18),(1.00,0.22,0.16)),
]

# REAL HAND-SCULPTED STUDIO FBX MODELS (100KB-735KB each!)
BOSS_CHASSIS = [
    ("fbx", os.path.join(MACH_DIR, "CrewShunter.fbx")),
    ("fbx", os.path.join(MACH_DIR, "CrewPump.fbx")),
    ("fbx", os.path.join(MACH_DIR, "CrewHook.fbx")),
    ("fbx", os.path.join(MACH_DIR, "CrewSwitch.fbx")),
    ("fbx", os.path.join(MACH_DIR, "CrewForeman.fbx")),
    ("fbx", os.path.join(MACH_DIR, "FoundryBell.fbx")),
    ("fbx", os.path.join(MACH_DIR, "YardEngine.fbx")),
    ("fbx", os.path.join(MACH_DIR, "HeavySlagCar.fbx")),
    ("fbx", os.path.join(MACH_DIR, "SentinelPod.fbx")),
    ("fbx", os.path.join(MACH_DIR, "LoaderBody.fbx")),
]

MOB_CHASSIS_BY_SLOT = {
    0: [ # Clean Industrial Assault Walkers & Loaders (ZERO bug/snail/moth/spider shells!)
        ("fbx", os.path.join(MACH_DIR, "CrewHauler.fbx")),
        ("fbx", os.path.join(MACH_DIR, "ClampWalker.fbx")),
        ("fbx", os.path.join(MACH_DIR, "CrewForeman.fbx")),
        ("fbx", os.path.join(MACH_DIR, "RailSkate.fbx")),
        ("fbx", os.path.join(MACH_DIR, "CrewRunner.fbx")),
    ],
    1: [ # Clean Fast Industrial Recon & Support Units
        ("fbx", os.path.join(MACH_DIR, "CrewRunner.fbx")),
        ("fbx", os.path.join(MACH_DIR, "RailSkate.fbx")),
        ("fbx", os.path.join(MACH_DIR, "CrewRepair.fbx")),
        ("fbx", os.path.join(MACH_DIR, "PrismRay.fbx")),
        ("fbx", os.path.join(MACH_DIR, "ListeningWheel.fbx")),
    ],
    2: [ # Clean Ranged Industrial Turret Walkers
        ("fbx", os.path.join(MACH_DIR, "CrewGunner.fbx")),
        ("fbx", os.path.join(MACH_DIR, "CrewSwitch.fbx")),
        ("fbx", os.path.join(MACH_DIR, "CrewPump.fbx")),
        ("fbx", os.path.join(MACH_DIR, "ListeningWheel.fbx")),
        ("fbx", os.path.join(MACH_DIR, "PrismRay.fbx")),
    ],
    3: [ # Clean Heavy Shield & Artillery Machines
        ("fbx", os.path.join(MACH_DIR, "CrewShield.fbx")),
        ("fbx", os.path.join(MACH_DIR, "CrewMortar.fbx")),
        ("fbx", os.path.join(MACH_DIR, "CrewHook.fbx")),
        ("fbx", os.path.join(MACH_DIR, "SentinelPod.fbx")),
        ("glb", os.path.join(CC0_DIR,  "mNJ6poH7Cp.glb")),
    ],
}

WEAPON_ATTACHMENTS = [
    ("fbx", os.path.join(MACH_DIR, "SawModule.fbx")),
    ("fbx", os.path.join(MACH_DIR, "ArcModule.fbx")),
    ("fbx", os.path.join(MACH_DIR, "GrenadeModule.fbx")),
    ("fbx", os.path.join(MACH_DIR, "FieldRiveter.fbx")),
    ("fbx", os.path.join(MACH_DIR, "ArmorHammer.fbx")),
    ("fbx", os.path.join(MACH_DIR, "EmergencyShield.fbx")),
    ("glb", os.path.join(CC0_DIR,  "ekTQhbJId7.glb")), # CC0 Dual-Gun Turret
    ("glb", os.path.join(CC0_DIR,  "wMb4gh6STL.glb")), # CC0 Twin Autocannon
]

DORSAL_ATTACHMENTS = [
    ("fbx", os.path.join(MACH_DIR, "CoolingCore.fbx")),
    ("fbx", os.path.join(MACH_DIR, "RotatingBeacon.fbx")),
    ("fbx", os.path.join(MACH_DIR, "ReboundSpindle.fbx")),
    ("fbx", os.path.join(MACH_DIR, "ShockPin.fbx")),
    ("fbx", os.path.join(MACH_DIR, "OverheadHammer.fbx")),
    ("fbx", os.path.join(MACH_DIR, "PressureStand.fbx")),
]

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def import_asset(kind, path):
    before = set(bpy.context.scene.objects)
    if kind == "fbx":
        bpy.ops.import_scene.fbx(filepath=path)
    else:
        bpy.ops.import_scene.gltf(filepath=path)
    added = [o for o in (set(bpy.context.scene.objects) - before)]
    meshes = [o for o in added if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes: o.select_set(True)
    if meshes:
        bpy.context.view_layer.objects.active = meshes[0]
        bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    for o in added:
        if o.type != 'MESH':
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes: o.select_set(True)
    if meshes:
        bpy.context.view_layer.objects.active = meshes[0]
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return meshes

def normalize_group(objs, target_h, center_xy=True, plant_z0=True):
    if not objs: return Vector((1,1,1))
    mins = Vector((1e9,1e9,1e9)); maxs = Vector((-1e9,-1e9,-1e9))
    for o in objs:
        for v in o.bound_box:
            w = o.matrix_world @ Vector(v)
            mins.x=min(mins.x,w.x); mins.y=min(mins.y,w.y); mins.z=min(mins.z,w.z)
            maxs.x=max(maxs.x,w.x); maxs.y=max(maxs.y,w.y); maxs.z=max(maxs.z,w.z)
    sz = maxs - mins
    s = target_h / max(0.01, sz.z)
    cx = (mins.x + maxs.x) * 0.5 if center_xy else 0.0
    cy = (mins.y + maxs.y) * 0.5 if center_xy else 0.0
    cz = mins.z if plant_z0 else (mins.z + maxs.z) * 0.5
    for o in objs:
        o.location = ((o.location.x - cx) * s, (o.location.y - cy) * s, (o.location.z - cz) * s)
        o.scale = (o.scale.x * s, o.scale.y * s, o.scale.z * s)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return sz * s

def tint_group(objs, pri, sec, acc, glow):
    m_pri = bpy.data.materials.new("ArmorPrimary")
    m_pri.use_nodes = True; m_pri.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*pri, 1.0)
    m_sec = bpy.data.materials.new("BrushedSteel")
    m_sec.use_nodes = True; m_sec.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*sec, 1.0)
    m_acc = bpy.data.materials.new("SafetyAmber")
    m_acc.use_nodes = True; m_acc.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*acc, 1.0)
    m_glw = bpy.data.materials.new("GlowLamp")
    m_glw.use_nodes = True; m_glw.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*glow, 1.0)
    for idx, o in enumerate(objs):
        if len(o.data.materials) == 0:
            o.data.materials.append(m_pri if idx % 2 == 0 else m_sec)
        else:
            for m_i in range(len(o.data.materials)):
                old = o.data.materials[m_i]
                oname = (old.name.lower() if old else "")
                if any(k in oname for k in ("glow","lamp","eye","emit","energy","warn","light","visor")):
                    o.data.materials[m_i] = m_glw
                elif any(k in oname for k in ("yellow","amber","ochre","gold","brass","hazard","trim")):
                    o.data.materials[m_i] = m_acc
                elif m_i % 3 == 0:
                    o.data.materials[m_i] = m_pri
                else:
                    o.data.materials[m_i] = m_sec

def kitbash_unit(stage, slot, is_boss):
    clear_scene()
    pri, sec, acc, glow = STAGE_PALETTES[(stage - 1 + (0 if is_boss else slot * 2)) % len(STAGE_PALETTES)]
    body = bpy.data.objects.new("Body", None)
    bpy.context.collection.objects.link(body)
    body.location = (0, 0, 0)

    # 1. Import Real Sculpted Chassis Base
    if is_boss:
        ck, cp = BOSS_CHASSIS[(stage - 1) % len(BOSS_CHASSIS)]
        target_h = 2.85 + (stage % 4) * 0.14
    else:
        pool = MOB_CHASSIS_BY_SLOT[slot]
        ck, cp = pool[(stage - 1 + slot) % len(pool)]
        target_h = 1.65 if slot in (0, 1) else (1.85 if slot == 2 else 2.05)

    base_objs = import_asset(ck, cp)
    sz = normalize_group(base_objs, target_h, center_xy=True, plant_z0=True)
    tint_group(base_objs, pri, sec, acc, glow)
    for o in base_objs: o.parent = body

    # 2. Kitbash Real Sculpted Left & Right Side Weapons / Armor Modules (bolted flush to chassis!)
    wk, wp = WEAPON_ATTACHMENTS[(stage * 3 + slot) % len(WEAPON_ATTACHMENTS)]
    w_scale = target_h * (0.34 if is_boss else 0.30)
    arm_x = max(0.42, sz.x * 0.38)
    arm_z = target_h * 0.52
    for side in ((-1, 1) if is_boss else (1,)):
        arm_node = bpy.data.objects.new("LeftArm" if side < 0 else "RightArm", None)
        bpy.context.collection.objects.link(arm_node)
        arm_node.location = (side * arm_x, sz.y * 0.08, arm_z)
        arm_node.parent = body
        w_objs = import_asset(wk, wp)
        normalize_group(w_objs, w_scale, center_xy=True, plant_z0=False)
        tint_group(w_objs, acc, sec, pri, glow)
        for o in w_objs: o.parent = arm_node

    # 3. Kitbash Real Sculpted Dorsal Pack / Turret / Beacon bolted flush on Top!
    dk, dp = DORSAL_ATTACHMENTS[(stage * 2 + slot) % len(DORSAL_ATTACHMENTS)]
    d_objs = import_asset(dk, dp)
    normalize_group(d_objs, target_h * (0.32 if is_boss else 0.25), center_xy=True, plant_z0=True)
    tint_group(d_objs, sec, acc, pri, glow)
    for o in d_objs:
        o.location.z += target_h * 0.78
        o.location.y -= sz.y * 0.06
        o.parent = body

    # 4. Ensure clean world-scale UVs on any mesh lacking UVs, then export FBX!
    bpy.context.view_layer.update()
    uv_scale = 0.58 if is_boss else 0.72
    for o in bpy.context.scene.objects:
        if o.type != 'MESH': continue
        me = o.data
        bm = bmesh.new(); bm.from_mesh(me)
        if not bm.loops.layers.uv:
            uv = bm.loops.layers.uv.new("UVMap")
            mw = o.matrix_world; m3 = mw.to_3x3()
            for f in bm.faces:
                n = (m3 @ f.normal).normalized()
                ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
                for l in f.loops:
                    p = mw @ l.vert.co
                    if az >= ax and az >= ay: u, v = p.x * uv_scale, p.y * uv_scale
                    elif ax >= ay and ax >= az: u, v = p.y * uv_scale, p.z * uv_scale
                    else: u, v = p.x * uv_scale, p.z * uv_scale
                    l[uv].uv = (u, v)
        bm.to_mesh(me); bm.free()

    out_path = os.path.join(BOSS_DIR, f"Boss_S{stage:02d}.fbx") if is_boss else os.path.join(MOB_DIR, f"Mob_S{stage:02d}_{slot}.fbx")
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=out_path, use_selection=False,
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
    )

for stage in range(1, 31):
    kitbash_unit(stage, 9, True)
    for slot in range(4):
        kitbash_unit(stage, slot, False)
    if stage % 5 == 0:
        print(f"KITBASHED through Stage {stage:02d} ({stage} Bosses + {stage*4} Mobs)")

# Render bright sunlit preview of Stage 1 & Stage 5 Bosses + 4 Mobs!
clear_scene()
samples = [
    (os.path.join(MOB_DIR,  "Mob_S05_0.fbx"), -6.0),
    (os.path.join(MOB_DIR,  "Mob_S05_1.fbx"), -3.6),
    (os.path.join(MOB_DIR,  "Mob_S05_2.fbx"), -1.2),
    (os.path.join(MOB_DIR,  "Mob_S05_3.fbx"),  1.2),
    (os.path.join(BOSS_DIR, "Boss_S05.fbx"),   4.5),
    (os.path.join(BOSS_DIR, "Boss_S01.fbx"),   8.2),
]
for fp, x in samples:
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=fp)
    for o in set(bpy.context.scene.objects) - before:
        if o.parent is None:
            o.location.x += x
            o.rotation_euler.z += math.radians(-20)

bpy.ops.mesh.primitive_plane_add(size=50, location=(1.0, 0, 0))
world = bpy.data.worlds.new("SunWorld"); bpy.context.scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.85, 0.88, 0.94, 1.0)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 1.3
sun_d = bpy.data.lights.new("Sun", type='SUN'); sun_d.energy = 4.5; sun_d.color = (1.0, 0.94, 0.84)
sun_o = bpy.data.objects.new("Sun", sun_d); bpy.context.collection.objects.link(sun_o)
sun_o.rotation_euler = (math.radians(45), math.radians(18), math.radians(-140))
cam_d = bpy.data.cameras.new("Cam"); cam_d.lens = 36
cam_o = bpy.data.objects.new("Cam", cam_d); bpy.context.collection.objects.link(cam_o)
cam_o.location = (1.2, 14.5, 5.2)
cam_o.rotation_euler = (Vector((1.2, 0, 1.4)) - cam_o.location).to_track_quat('-Z', 'Y').to_euler()
bpy.context.scene.camera = cam_o
bpy.context.scene.render.engine = 'BLENDER_EEVEE'
bpy.context.scene.render.resolution_x = 1440; bpy.context.scene.render.resolution_y = 580
bpy.context.scene.render.filepath = PREVIEW
bpy.ops.render.render(write_still=True)
print("ALL 150 STUDIO KITBASH MODELS DONE + PREVIEW SAVED:", PREVIEW)
