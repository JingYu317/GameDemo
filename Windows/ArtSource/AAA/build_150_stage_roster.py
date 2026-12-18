import bpy, bmesh, math, os, random
from mathutils import Vector

BOSS_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Bosses"
MOB_DIR  = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Mobs"
os.makedirs(BOSS_DIR, exist_ok=True)
os.makedirs(MOB_DIR, exist_ok=True)

# 30 Distinct Industrial Stage Palettes (Primary Armor, Secondary Steel, Accent Hazard, HDR Glow)
STAGE_PALETTES = [
    ((0.76,0.30,0.18),(0.22,0.25,0.28),(0.95,0.70,0.16),(1.00,0.32,0.14)), # S01 Foundry Rust
    ((0.28,0.48,0.46),(0.20,0.24,0.26),(0.94,0.72,0.18),(0.18,0.94,1.00)), # S02 Coolant Teal
    ((0.82,0.58,0.16),(0.22,0.22,0.24),(0.96,0.78,0.22),(1.00,0.68,0.14)), # S03 Crane Ochre
    ((0.36,0.44,0.56),(0.18,0.21,0.26),(0.92,0.64,0.18),(0.24,0.84,1.00)), # S04 Cobalt Mill
    ((0.74,0.22,0.22),(0.18,0.19,0.22),(0.96,0.68,0.16),(1.00,0.24,0.16)), # S05 Press Crimson
    ((0.42,0.52,0.34),(0.22,0.25,0.22),(0.92,0.74,0.20),(0.42,0.96,0.32)), # S06 Turbine Olive
    ((0.66,0.42,0.26),(0.24,0.22,0.20),(0.96,0.72,0.22),(1.00,0.54,0.14)), # S07 Copper Smelt
    ((0.32,0.36,0.44),(0.16,0.18,0.22),(0.94,0.62,0.16),(0.32,0.78,1.00)), # S08 Slate Conduit
    ((0.78,0.36,0.28),(0.24,0.22,0.24),(0.96,0.74,0.20),(1.00,0.40,0.18)), # S09 Kiln Terracotta
    ((0.26,0.50,0.42),(0.18,0.24,0.22),(0.95,0.70,0.16),(0.20,0.96,0.74)), # S10 Reflow Jade
    ((0.58,0.46,0.24),(0.22,0.22,0.20),(0.96,0.78,0.20),(1.00,0.76,0.18)), # S11 Brass Switchgear
    ((0.46,0.52,0.56),(0.20,0.24,0.26),(0.94,0.66,0.16),(0.30,0.92,1.00)), # S12 Steam Zinc
    ((0.26,0.42,0.64),(0.18,0.22,0.28),(0.95,0.72,0.18),(0.22,0.88,1.00)), # S13 Battery Volt
    ((0.82,0.44,0.16),(0.22,0.20,0.22),(0.96,0.74,0.18),(1.00,0.48,0.12)), # S14 Hydraulic Forge
    ((0.24,0.54,0.56),(0.18,0.24,0.26),(0.92,0.72,0.20),(0.18,0.96,0.92)), # S15 Pump Cyan
    ((0.52,0.44,0.38),(0.22,0.22,0.22),(0.94,0.68,0.16),(1.00,0.60,0.16)), # S16 Trench Iron
    ((0.76,0.34,0.14),(0.20,0.20,0.24),(0.96,0.76,0.20),(1.00,0.44,0.10)), # S17 Weld Spark
    ((0.36,0.48,0.36),(0.20,0.24,0.22),(0.95,0.74,0.18),(0.52,0.96,0.28)), # S18 Reserve Moss
    ((0.80,0.28,0.18),(0.22,0.20,0.20),(0.96,0.70,0.16),(1.00,0.34,0.12)), # S19 Hot-Part Ember
    ((0.44,0.34,0.56),(0.18,0.18,0.24),(0.95,0.72,0.18),(0.74,0.42,1.00)), # S20 Breaker Violet
    ((0.68,0.52,0.22),(0.22,0.22,0.24),(0.96,0.76,0.20),(1.00,0.72,0.16)), # S21 Sorting Gold
    ((0.30,0.44,0.52),(0.18,0.22,0.26),(0.94,0.68,0.16),(0.24,0.90,1.00)), # S22 Dock Marine
    ((0.74,0.26,0.28),(0.20,0.20,0.22),(0.96,0.70,0.18),(1.00,0.28,0.24)), # S23 Rail Crimson
    ((0.48,0.56,0.42),(0.22,0.24,0.22),(0.94,0.74,0.18),(0.36,0.96,0.54)), # S24 Repair Sage
    ((0.28,0.38,0.62),(0.16,0.20,0.26),(0.96,0.72,0.18),(0.28,0.82,1.00)), # S25 Magnet Indigo
    ((0.78,0.42,0.20),(0.22,0.22,0.24),(0.96,0.74,0.18),(1.00,0.52,0.14)), # S26 Pressure Amber
    ((0.54,0.32,0.48),(0.20,0.18,0.22),(0.95,0.70,0.18),(0.92,0.34,0.78)), # S27 Relay Magenta
    ((0.34,0.52,0.48),(0.18,0.24,0.24),(0.94,0.72,0.18),(0.20,0.96,0.82)), # S28 Cooling Mint
    ((0.84,0.32,0.14),(0.18,0.18,0.20),(0.98,0.76,0.18),(1.00,0.38,0.10)), # S29 Core Molten
    ((0.20,0.22,0.28),(0.12,0.14,0.18),(0.98,0.74,0.16),(1.00,0.18,0.14)), # S30 Final Obsidian
]

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def make_mat(name, color, metallic=0.45, roughness=0.40, emission=None):
    if name in bpy.data.materials: return bpy.data.materials[name]
    m = bpy.data.materials.new(name=name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = 4.2
    return m

def make_empty(name, pos, parent=None):
    e = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(e)
    e.location = pos
    if parent is not None: e.parent = parent
    return e

def add_box(name, pos, size, mat, parent=None, rot=(0,0,0), taper=1.0):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    for v in bm.verts:
        v.co.x *= sx; v.co.y *= sy; v.co.z *= sz
        if v.co.z > 0: v.co.x *= taper; v.co.y *= taper
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(0.015, min(sx,sy,sz)*0.22), segments=1, affect='EDGES')
    bm.to_mesh(mesh); bm.free()
    obj.location = pos
    obj.rotation_euler = tuple(math.radians(a) for a in rot)
    obj.data.materials.append(mat)
    if parent is not None: obj.parent = parent
    return obj

def add_cyl(name, pos, r1, depth, mat, parent=None, rot=(0,0,0), segs=12, r2=None):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs,
                          radius1=r1, radius2=(r2 if r2 is not None else r1), depth=depth)
    bm.to_mesh(mesh); bm.free()
    obj.location = pos
    obj.rotation_euler = tuple(math.radians(a) for a in rot)
    obj.data.materials.append(mat)
    if parent is not None: obj.parent = parent
    return obj

def bake_uvs_and_export(path, uv_scale=0.72):
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        if o.type != 'MESH': continue
        me = o.data
        bm = bmesh.new(); bm.from_mesh(me)
        uv = bm.loops.layers.uv.verify()
        mw = o.matrix_world
        m3 = mw.to_3x3()
        for f in bm.faces:
            f.smooth = True
            n = (m3 @ f.normal).normalized()
            ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
            for l in f.loops:
                p = mw @ l.vert.co
                if az >= ax and az >= ay: u, v = p.x * uv_scale, p.y * uv_scale
                elif ax >= ay and ax >= az: u, v = p.y * uv_scale, p.z * uv_scale
                else: u, v = p.x * uv_scale, p.z * uv_scale
                l[uv].uv = (u, v)
        bm.to_mesh(me); bm.free()
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False,
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
    )

def make_palette_mats(stage_idx, shift=0):
    pri, sec, acc, glow = STAGE_PALETTES[(stage_idx + shift) % len(STAGE_PALETTES)]
    return (
        make_mat("IndustrialIron",  (0.17,0.19,0.22), 0.80, 0.36),
        make_mat("BrushedSteel",    (0.52,0.56,0.60), 0.84, 0.30),
        make_mat("HydraulicChrome", (0.84,0.88,0.92), 0.95, 0.16),
        make_mat("ArmorPrimary",    pri,              0.38, 0.36),
        make_mat("ArmorSecondary",  sec,              0.46, 0.38),
        make_mat("SafetyAmber",     acc,              0.40, 0.32),
        make_mat("GlowLamp",        glow,             0.05, 0.15, glow),
    )

def build_chassis(archetype, stage_idx, slot_idx, is_boss=False):
    """
    Generates a unique articulated industrial machine from 6 distinct chassis families
    + stage-seeded modular weapons, heads, shields, stacks, claws, tracks, spider legs, or rotors!
    """
    clear_scene()
    rng = random.Random(stage_idx * 1009 + slot_idx * 97 + (7777 if is_boss else 13))
    M_IRON, M_STEEL, M_CHROME, M_PRI, M_SEC, M_WARN, M_LAMP = make_palette_mats(stage_idx, shift=(slot_idx * 3 if not is_boss else 0))

    S = (1.58 + (stage_idx % 4) * 0.06) if is_boss else (0.94 + rng.uniform(-0.04, 0.14))
    wide = (1.18 + rng.uniform(0.0, 0.18)) if is_boss else rng.uniform(0.92, 1.16)

    # ARCHETYPE 0: ARTICULATED BIPEDAL INDUSTRIAL WALKER (with unique head/shoulders/arms/pack)
    if archetype in (0, 3):
        hip_z, knee_z = 0.86 * S, 0.44 * S
        for side in (-1, 1):
            leg = make_empty("LeftLeg" if side < 0 else "RightLeg", (side*0.28*wide*S, 0, hip_z))
            add_box("Thigh", (0, 0, -(hip_z-knee_z)*0.5), (0.20*wide*S, 0.22*S, (hip_z-knee_z)*0.86), M_PRI, leg, taper=1.08)
            add_cyl("LegRam", (side*0.11*wide*S, -0.06*S, -(hip_z-knee_z)*0.5), 0.032*S, (hip_z-knee_z)*0.82, M_CHROME, leg)
            knee = make_empty("KneeJoint", (0, 0.03*S, -(hip_z-knee_z)), leg)
            add_box("KneePad", (0, 0.12*S, 0), (0.19*wide*S, 0.12*S, 0.18*S), M_WARN, knee, taper=0.82)
            add_box("Shin", (0, 0.02*S, -knee_z*0.45), (0.22*wide*S, 0.24*S, knee_z*0.78), M_SEC, knee)
            add_box("Boot", (0, 0.08*S, -knee_z+0.07*S), (0.26*wide*S, 0.40*S, 0.14*S), M_IRON, knee)
            add_box("ToeGuard", (0, 0.22*S, -knee_z+0.08*S), (0.22*wide*S, 0.14*S, 0.11*S), M_WARN, knee, taper=0.78)

        body = make_empty("Body", (0, 0, hip_z))
        add_box("Pelvis", (0, 0, 0.02*S), (0.48*wide*S, 0.32*S, 0.18*S), M_IRON, body)
        add_box("Chest", (0, 0.02*S, 0.46*S), (0.68*wide*S, 0.48*S, 0.44*S), M_PRI, body, taper=rng.uniform(0.88, 1.12))
        add_box("ChestBumper", (0, 0.28*S, 0.38*S), (0.50*wide*S, 0.08*S, 0.10*S), M_WARN, body)
        add_box("CoreLens", (0, 0.29*S, 0.50*S), (0.18*S, 0.06*S, 0.12*S), M_LAMP, body)

        # Unique Head Style (0=Cyclops Floodlight, 1=Twin-Eye Bunker, 2=Dome Turret, 3=Sloped Visor)
        h_style = (stage_idx + slot_idx) % 4
        hz = 0.82 * S
        if h_style == 0:
            add_box("HeadPod", (0, 0.02*S, hz), (0.34*S, 0.34*S, 0.26*S), M_SEC, body, taper=0.86)
            add_cyl("EyeLens", (0, 0.20*S, hz), 0.10*S, 0.06*S, M_LAMP, body, rot=(90,0,0))
        elif h_style == 1:
            add_box("HeadBunker", (0, 0.04*S, hz), (0.44*S, 0.38*S, 0.24*S), M_STEEL, body, taper=0.80)
            add_box("VisorSlit", (0, 0.23*S, hz+0.01*S), (0.32*S, 0.06*S, 0.07*S), M_LAMP, body)
        elif h_style == 2:
            add_cyl("HeadDrum", (0, 0, hz), 0.19*S, 0.28*S, M_PRI, body)
            add_box("DrumVisor", (0, 0.18*S, hz+0.02*S), (0.24*S, 0.06*S, 0.08*S), M_LAMP, body)
        else:
            add_box("HeadWedge", (0, 0.05*S, hz), (0.32*S, 0.42*S, 0.22*S), M_WARN, body, rot=(-10,0,0), taper=0.72)
            add_box("WedgeGlow", (0, 0.24*S, hz), (0.22*S, 0.05*S, 0.07*S), M_LAMP, body)

        # Unique Dorsal Rig (Rollcage / Smokestacks / Twin Mortar Pods / Boiler Tank)
        d_style = (stage_idx + slot_idx * 2) % 4
        if d_style == 0 or is_boss:
            for side in (-1, 1):
                add_cyl("Stack", (side*0.24*wide*S, -0.30*S, 0.86*S), 0.065*S, 0.56*S, M_IRON, body, rot=(-14,0,0))
                add_cyl("Beacon", (side*0.20*S, 0.02*S, 1.04*S), 0.06*S, 0.12*S, M_LAMP, body)
        if d_style == 1 or is_boss:
            for side in (-1, 1):
                add_box("ShoulderPod", (side*0.36*wide*S, -0.04*S, 0.82*S), (0.24*S, 0.44*S, 0.24*S), M_WARN, body)
                add_cyl("PodCannon", (side*0.36*wide*S, 0.34*S, 0.86*S), 0.075*S, 0.58*S, M_IRON, body, rot=(82,0,0))
        if d_style == 2:
            add_cyl("BoilerDrum", (0, -0.34*S, 0.54*S), 0.24*S, 0.62*wide*S, M_STEEL, body, rot=(0,90,0))
        if d_style == 3:
            for side in (-1, 1):
                add_cyl("CageBar", (side*0.30*wide*S, 0.16*S, 0.78*S), 0.03*S, 0.54*S, M_WARN, body)
            add_cyl("CageTop", (0, 0.16*S, 1.04*S), 0.03*S, 0.62*wide*S, M_WARN, body, rot=(0,90,0))

        # Articulated Arms (LeftArm / RightArm) with distinct industrial attachments!
        arm_style = (stage_idx + slot_idx) % 4
        for side in (-1, 1):
            arm = make_empty("LeftArm" if side < 0 else "RightArm", (side*0.48*wide*S, 0.02*S, 0.58*S), body)
            add_box("Pauldron", (side*0.05*S, 0, 0.06*S), (0.26*S, 0.32*S, 0.24*S), M_WARN if is_boss else M_PRI, arm, taper=0.82)
            add_box("Forearm", (0, 0.20*S, -0.30*S), (0.18*S, 0.38*S, 0.18*S), M_STEEL, arm)
            if archetype == 3 and side == -1: # Blast Shield
                add_box("BlastShield", (-0.18*S, 0.36*S, -0.22*S), (0.12*S, 0.70*S, 1.08*S), M_STEEL, arm, rot=(0,0,16))
                add_box("BlastHazard", (-0.24*S, 0.38*S, 0.12*S), (0.06*S, 0.62*S, 0.12*S), M_WARN, arm, rot=(0,0,16))
                add_box("ShieldGlow", (-0.25*S, 0.38*S, -0.04*S), (0.04*S, 0.34*S, 0.06*S), M_LAMP, arm, rot=(0,0,16))
            elif arm_style == 0: # Hydraulic Saw Blade
                add_cyl("ArmSaw", (side*0.08*S, 0.46*S, -0.30*S), 0.22*S, 0.04*S, M_CHROME, arm, rot=(0,90,0))
            elif arm_style == 1: # Heavy Drill Cone
                add_cyl("ArmDrill", (0, 0.58*S, -0.30*S), 0.12*S, 0.44*S, M_CHROME, arm, rot=(90,0,0), r2=0.01*S)
            elif arm_style == 2: # Pneumatic Rivet Cannon
                add_cyl("ArmCannon", (0, 0.62*S, -0.28*S), 0.065*S, 0.52*S, M_IRON, arm, rot=(90,0,0))
                add_cyl("CannonTip", (0, 0.88*S, -0.28*S), 0.085*S, 0.10*S, M_LAMP, arm, rot=(90,0,0))
            else: # Crusher Pincer Jaws
                add_box("JawT", (0, 0.54*S, -0.24*S), (0.08*S, 0.30*S, 0.08*S), M_WARN, arm, rot=(15,0,0))
                add_box("JawB", (0, 0.54*S, -0.36*S), (0.08*S, 0.30*S, 0.08*S), M_WARN, arm, rot=(-15,0,0))

    # ARCHETYPE 1: 4/6-LEGGED INDUSTRIAL ARACHNID / WELDING SPIDER
    elif archetype == 1:
        body = make_empty("Body", (0, 0, 0.72*S))
        add_box("SpiderBody", (0, 0.02*S, 0.04*S), (0.74*wide*S, 0.92*S, 0.38*S), M_PRI, body, taper=0.76)
        add_box("SpiderHood", (0, -0.04*S, 0.26*S), (0.52*S, 0.62*S, 0.14*S), M_WARN, body, taper=0.78)
        for ex in (-0.15, 0.0, 0.15):
            add_cyl("Eye", (ex*S, 0.48*S, 0.06*S), 0.065*S, 0.06*S, M_LAMP, body, rot=(90,0,0))
        if is_boss:
            add_box("SpiderTurret", (0, -0.06*S, 0.46*S), (0.58*S, 0.64*S, 0.30*S), M_STEEL, body, taper=0.84)
            for side in (-1, 1):
                add_cyl("TurretGun", (side*0.18*S, 0.56*S, 0.48*S), 0.075*S, 0.74*S, M_IRON, body, rot=(86,0,0))
        for side in (-1, 1):
            arm = make_empty("LeftArm" if side < 0 else "RightArm", (side*0.38*S, 0.40*S, 0), body)
            add_box("Pincer", (0, 0.28*S, 0), (0.10*S, 0.44*S, 0.12*S), M_CHROME, arm, rot=(0,0,-side*18))
            leg = make_empty("LeftLeg" if side < 0 else "RightLeg", (side*0.34*S, 0, 0.68*S))
            leg_count = 3 if is_boss else 2
            for k in range(leg_count):
                fb = -1.0 + (2.0 * k / max(1, leg_count - 1))
                add_box(f"Femur_{k}", (side*0.30*S, fb*0.30*S, 0.06*S), (0.52*S, 0.12*S, 0.12*S), M_WARN, leg, rot=(0, -side*18, side*fb*28))
                add_box(f"Tibia_{k}", (side*0.58*S, fb*0.48*S, -0.32*S), (0.12*S, 0.12*S, 0.74*S), M_IRON, leg, rot=(fb*14, side*16, 0))

    # ARCHETYPE 2: HEAVY TRACKED FOUNDRY SIEGE TANK / ARTILLERY DREADNOUGHT
    elif archetype == 2:
        body = make_empty("Body", (0, 0, 0.60*S))
        for side in (-1, 1):
            tx = side * 0.64 * wide * S
            add_box("TrackPod", (tx, 0, -0.32*S), (0.38*S, 1.56*S, 0.52*S), M_IRON, body)
            add_box("Fender", (tx, 0, -0.02*S), (0.44*S, 1.48*S, 0.10*S), M_WARN, body)
            for w in (-0.50, 0.0, 0.50):
                add_cyl(f"Wheel_{w}", (tx+side*0.18*S, w*S, -0.38*S), 0.16*S, 0.08*S, M_STEEL, body, rot=(0,90,0))
        add_box("Hull", (0, 0, 0.04*S), (1.08*wide*S, 1.42*S, 0.44*S), M_PRI, body, taper=0.86)
        add_box("Turret", (0, -0.06*S, 0.48*S), (0.90*S, 0.98*S, 0.44*S), M_STEEL, body, taper=0.84)
        add_box("TurretEye", (0, 0.46*S, 0.50*S), (0.44*S, 0.08*S, 0.12*S), M_LAMP, body)
        barrels = 3 if is_boss else (2 if (stage_idx % 2 == 0) else 1)
        for b in range(barrels):
            bx = (b - (barrels - 1) * 0.5) * 0.26 * S
            add_cyl(f"Barrel_{b}", (bx, 0.86*S, 0.52*S), 0.09*S, 0.96*S, M_IRON, body, rot=(84,0,0))
            add_cyl(f"Muzzle_{b}", (bx, 1.34*S, 0.58*S), 0.12*S, 0.14*S, M_WARN, body, rot=(84,0,0))

    # ARCHETYPE 4: HEAVY SAW-DOZER / FURNACE BULLDOZER SHREDDER
    elif archetype == 4:
        body = make_empty("Body", (0, 0, 0.56*S))
        for side in (-1, 1):
            add_box("Track", (side*0.52*wide*S, -0.06*S, -0.26*S), (0.32*S, 1.28*S, 0.48*S), M_IRON, body)
            add_box("Boom", (side*0.54*wide*S, 0.56*S, -0.16*S), (0.14*S, 0.58*S, 0.18*S), M_WARN, body, rot=(-12,0,0))
        add_box("DozerHull", (0, -0.06*S, 0.14*S), (0.86*wide*S, 1.10*S, 0.56*S), M_PRI, body, taper=0.82)
        add_box("SensorBar", (0, 0.50*S, 0.20*S), (0.48*S, 0.10*S, 0.14*S), M_LAMP, body)
        add_cyl("ShredderDrum", (0, 0.86*S, -0.20*S), 0.28*S, 1.18*wide*S, M_CHROME, body, rot=(0,90,0), segs=10)
        add_box("HoodBumper", (0, 0.78*S, 0.08*S), (1.24*wide*S, 0.38*S, 0.12*S), M_WARN, body, rot=(-26,0,0))

    # ARCHETYPE 5: INDUSTRIAL HOVER CRANE-CARRIER / MULTI-ROTOR DRONE BEHEMOTH
    else:
        body = make_empty("Body", (0, 0, (1.28 if is_boss else 1.02)*S))
        add_cyl("CoreHull", (0, 0, 0), (0.46 if is_boss else 0.34)*S, 0.40*S, M_PRI, body, segs=10)
        add_cyl("HazardRing", (0, 0, -0.02*S), (0.64 if is_boss else 0.48)*S, 0.09*S, M_WARN, body, segs=14)
        add_box("FrontLens", (0, (0.44 if is_boss else 0.32)*S, 0), (0.28*S, 0.10*S, 0.16*S), M_LAMP, body)
        rotors = 6 if is_boss else 4
        for i in range(rotors):
            a = math.radians(i * (360.0 / rotors) + 30.0)
            rad = (0.78 if is_boss else 0.54) * S
            fx, fy = math.sin(a) * rad, math.cos(a) * rad
            add_box(f"Strut_{i}", (fx*0.6, fy*0.6, 0.04*S), (0.10*S, rad*0.75, 0.09*S), M_IRON, body, rot=(0,0,-math.degrees(a)))
            add_cyl(f"Duct_{i}", (fx, fy, 0.02*S), 0.18*S, 0.16*S, M_STEEL, body, segs=12)
            add_cyl(f"Jet_{i}", (fx, fy, -0.07*S), 0.12*S, 0.04*S, M_LAMP, body, segs=10)

    out_path = os.path.join(BOSS_DIR, f"Boss_S{stage_idx:02d}.fbx") if is_boss else os.path.join(MOB_DIR, f"Mob_S{stage_idx:02d}_{slot_idx}.fbx")
    bake_uvs_and_export(out_path, uv_scale=(0.58 if is_boss else 0.74))

# Generate ALL 30 Unique Stage Bosses + ALL 120 Unique Stage Monsters (4 per stage x 30 stages)!
BOSS_ARCHETYPES = [0, 3, 2, 1, 4, 5]
for stage in range(1, 31):
    # 1 Unique Boss per Stage (30 total)
    boss_arch = BOSS_ARCHETYPES[(stage - 1) % len(BOSS_ARCHETYPES)]
    build_chassis(boss_arch, stage, 9, is_boss=True)

    # 4 Unique Monsters per Stage (120 total)
    # Slot 0: Melee Rusher (alternates Biped Saw/Drill & Saw-Dozer)
    build_chassis(4 if (stage % 2 == 0) else 0, stage, 0, is_boss=False)
    # Slot 1: Fast Flanker / Support (alternates Welding Spider & Multi-Rotor Drone)
    build_chassis(1 if (stage % 2 == 1) else 5, stage, 1, is_boss=False)
    # Slot 2: Ranged Sentry (Biped Cannon / Rail Walker)
    build_chassis(0, stage, 2, is_boss=False)
    # Slot 3: Heavy Juggernaut (alternates Blast-Shield Bulwark & Tracked Siege Tank)
    build_chassis(3 if (stage % 2 == 1) else 2, stage, 3, is_boss=False)

    if stage % 5 == 0:
        print(f"PROGRESS: Generated through Stage {stage:02d} ({stage} Bosses + {stage*4} Mobs)")

print("DONE! Total Bosses:", len(os.listdir(BOSS_DIR)), "| Total Mobs:", len(os.listdir(MOB_DIR)))
