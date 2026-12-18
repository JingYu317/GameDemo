import bpy, bmesh, math, os

MECH_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Mechs"
os.makedirs(MECH_DIR, exist_ok=True)

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def make_mat(name, color, metallic=0.45, roughness=0.40, emission=None, emit_strength=3.5):
    if name in bpy.data.materials: return bpy.data.materials[name]
    m = bpy.data.materials.new(name=name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    return m

def make_empty(name, pos, parent=None):
    e = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(e)
    e.location = pos
    if parent is not None: e.parent = parent
    return e

def bevel_smooth(obj, width=0.014, segments=2):
    mod = obj.modifiers.new(name="Bevel", type='BEVEL')
    mod.width = width; mod.segments = segments
    mod.limit_method = 'ANGLE'; mod.angle_limit = math.radians(28)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in obj.data.polygons: p.use_smooth = True

def add_box(name, pos, size, mat, parent=None, rot=(0,0,0), taper_top=1.0, bevel=0.014):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    for v in bm.verts:
        v.co.x *= sx; v.co.y *= sy; v.co.z *= sz
        if v.co.z > 0: v.co.x *= taper_top; v.co.y *= taper_top
    bm.to_mesh(mesh); bm.free()
    obj.location = pos
    obj.rotation_euler = tuple(math.radians(a) for a in rot)
    obj.data.materials.append(mat)
    if parent is not None: obj.parent = parent
    if bevel > 0: bevel_smooth(obj, width=min(bevel, min(sx, sy, sz) * 0.28), segments=2)
    return obj

def add_cyl(name, pos, radius, depth, mat, parent=None, rot=(0,0,0), segs=16, r2=None, bevel=0.007):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs,
                          radius1=radius, radius2=(r2 if r2 is not None else radius), depth=depth)
    bm.to_mesh(mesh); bm.free()
    obj.location = pos
    obj.rotation_euler = tuple(math.radians(a) for a in rot)
    obj.data.materials.append(mat)
    if parent is not None: obj.parent = parent
    if bevel > 0 and min(radius, depth) > 0.03: bevel_smooth(obj, width=min(bevel, radius * 0.2), segments=1)
    return obj

def export_fbx(path):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False,
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
    )
    tris = sum(len(o.data.polygons) for o in bpy.context.scene.objects if o.type == 'MESH')
    print(f"EXPORTED {os.path.basename(path)} | polys={tris} | {os.path.getsize(path)//1024}KB")

# ==================== 1. INDUSTRIAL 4-LEGGED WELDING SPIDER MECH (Dasher) ====================
def build_spider():
    clear_scene()
    M_IRON   = make_mat("IndustrialIron",  (0.18, 0.20, 0.23), 0.80, 0.36)
    M_CHROME = make_mat("HydraulicChrome", (0.82, 0.86, 0.90), 0.95, 0.16)
    M_WARN   = make_mat("SafetyAmber",     (0.95, 0.68, 0.16), 0.40, 0.32)
    M_PRI    = make_mat("ArmorPrimary",    (0.24, 0.44, 0.50), 0.42, 0.36)
    M_LAMP   = make_mat("GlowLamp",        (0.16, 0.94, 1.00), 0.05, 0.15, (0.16, 0.94, 1.00), 4.5)

    body = make_empty("Body", (0, 0, 0.72))
    add_box("SpiderHull",    (0, 0.04, 0.02), (0.68, 0.86, 0.34), M_PRI, body, taper_top=0.76, bevel=0.02)
    add_box("TopCap",        (0, -0.04, 0.22), (0.48, 0.56, 0.12), M_WARN, body, taper_top=0.78, bevel=0.014)
    add_cyl("TriEyeL",       (-0.14, 0.46, 0.02), 0.065, 0.06, M_LAMP, body, rot=(90,0,0))
    add_cyl("TriEyeC",       (0.0,   0.48, 0.06), 0.085, 0.06, M_LAMP, body, rot=(90,0,0))
    add_cyl("TriEyeR",       (0.14,  0.46, 0.02), 0.065, 0.06, M_LAMP, body, rot=(90,0,0))
    add_cyl("RearTurbine",   (0, -0.46, 0.06), 0.16, 0.24, M_IRON, body, rot=(90,0,0))
    add_cyl("TurbineGlow",   (0, -0.58, 0.06), 0.11, 0.04, M_LAMP, body, rot=(90,0,0))
    # Twin front cutter pincers under LeftArm / RightArm
    for side in (-1, 1):
        arm = make_empty("LeftArm" if side < 0 else "RightArm", (side*0.36, 0.36, -0.02), body)
        add_box("PincerBase",  (0, 0.16, 0), (0.12, 0.34, 0.12), M_IRON, arm, rot=(0,0,side*16), bevel=0.01)
        add_box("PincerBlade", (side*-0.04, 0.40, 0), (0.05, 0.32, 0.09), M_CHROME, arm, rot=(0,0,-side*18), taper_top=0.45, bevel=0.005)
    # 4 Splayed Hydraulic Spider Legs grouped into LeftLeg / RightLeg for crisp alternating scuttle!
    for side in (-1, 1):
        leg = make_empty("LeftLeg" if side < 0 else "RightLeg", (side*0.32, 0.0, 0.68))
        for fb in (-1, 1):
            ang = side * (32 if fb > 0 else -32)
            add_box(f"SpiderFemur_{fb}", (side*0.28, fb*0.24, 0.04), (0.48, 0.12, 0.12), M_WARN, leg, rot=(0, -side*18, ang), bevel=0.01)
            add_box(f"SpiderTibia_{fb}", (side*0.54, fb*0.42, -0.32), (0.12, 0.12, 0.72), M_IRON, leg, rot=(fb*14, side*16, 0), bevel=0.01)
            add_cyl(f"SpiderPiston_{fb}",(side*0.44, fb*0.34, -0.20), 0.03, 0.42, M_CHROME, leg, rot=(fb*14, side*28, 0))
    export_fbx(os.path.join(MECH_DIR, "Workshop_Spider.fbx"))

# ==================== 2. HEAVY TRACKED FOUNDRY SIEGE TANK (Carrier) ====================
def build_tank():
    clear_scene()
    M_IRON   = make_mat("IndustrialIron",  (0.16, 0.18, 0.21), 0.82, 0.36)
    M_STEEL  = make_mat("BrushedSteel",    (0.50, 0.54, 0.58), 0.80, 0.32)
    M_WARN   = make_mat("SafetyAmber",     (0.95, 0.70, 0.16), 0.40, 0.32)
    M_PRI    = make_mat("ArmorPrimary",    (0.76, 0.34, 0.16), 0.36, 0.38)
    M_LAMP   = make_mat("GlowLamp",        (1.00, 0.46, 0.12), 0.05, 0.15, (1.00, 0.46, 0.12), 4.5)

    body = make_empty("Body", (0, 0, 0.62))
    # Dual Heavy Caterpillar Track Pods (planted at Z=0 -> local Z = -0.62)
    for side in (-1, 1):
        tx = side * 0.64
        add_box("TrackPod",   (tx, 0.0, -0.34), (0.38, 1.56, 0.54), M_IRON, body, bevel=0.02)
        add_box("TrackFender",(tx, 0.0, -0.02), (0.44, 1.48, 0.10), M_WARN, body, bevel=0.012)
        for w in (-0.52, -0.18, 0.18, 0.52):
            add_cyl(f"Bogie_{w}", (tx + side*0.18, w, -0.40), 0.16, 0.08, M_STEEL, body, rot=(0,90,0))
    # Sloped Armored Hull + Heavy Twin-Cannon Siege Turret
    add_box("TankHull",      (0, 0.0, 0.02), (1.06, 1.38, 0.44), M_PRI, body, taper_top=0.86, bevel=0.022)
    add_box("TurretBlock",   (0, -0.06, 0.46), (0.88, 0.96, 0.44), M_STEEL, body, taper_top=0.84, bevel=0.022)
    add_box("TurretVisor",   (0, 0.44, 0.48), (0.42, 0.08, 0.12), M_LAMP, body, bevel=0.006)
    add_cyl("Strobe",        (-0.28, -0.26, 0.76), 0.075, 0.14, M_LAMP, body)
    for side in (-1, 1):
        add_cyl("SiegeBarrel",  (side*0.24, 0.84, 0.50), 0.095, 0.98, M_IRON, body, rot=(84,0,0))
        add_cyl("SiegeMuzzle",  (side*0.24, 1.32, 0.56), 0.125, 0.14, M_WARN, body, rot=(84,0,0))
        add_cyl("Exhaust",      (side*0.36, -0.62, 0.46), 0.07, 0.56, M_IRON, body, rot=(-16,0,0))
    export_fbx(os.path.join(MECH_DIR, "Workshop_Tank.fbx"))

# ==================== 3. HEAVY SAW-DOZER DEMOLITION CRAWLER (Chaser) ====================
def build_saw_dozer():
    clear_scene()
    M_IRON   = make_mat("IndustrialIron",  (0.18, 0.20, 0.22), 0.80, 0.36)
    M_CHROME = make_mat("HydraulicChrome", (0.82, 0.86, 0.90), 0.95, 0.16)
    M_WARN   = make_mat("SafetyAmber",     (0.96, 0.68, 0.14), 0.40, 0.32)
    M_PRI    = make_mat("ArmorPrimary",    (0.78, 0.26, 0.16), 0.38, 0.36)
    M_LAMP   = make_mat("GlowLamp",        (1.00, 0.26, 0.12), 0.05, 0.15, (1.00, 0.26, 0.12), 4.5)

    body = make_empty("Body", (0, 0, 0.56))
    for side in (-1, 1):
        add_box("TrackUnit", (side*0.50, -0.06, -0.28), (0.30, 1.24, 0.48), M_IRON, body, bevel=0.018)
        add_box("DozerArm",  (side*0.52,  0.54, -0.18), (0.14, 0.56, 0.18), M_WARN, body, rot=(-12,0,0), bevel=0.012)
        add_cyl("DozerRam",  (side*0.44,  0.42,  0.04), 0.042, 0.48, M_CHROME, body, rot=(68,0,0))
    add_box("DozerChassis", (0, -0.06, 0.12), (0.82, 1.06, 0.54), M_PRI, body, taper_top=0.82, bevel=0.022)
    add_box("FrontSensor",  (0,  0.48, 0.18), (0.44, 0.10, 0.14), M_LAMP, body, bevel=0.008)
    add_cyl("TopBeacon",    (0, -0.10, 0.48), 0.08, 0.14, M_LAMP, body)
    # Massive Front Rotary Demolition Shredder Drum + Curved Dozer Shroud!
    add_cyl("ShredderDrum", (0,  0.84, -0.22), 0.26, 1.12, M_CHROME, body, rot=(0,90,0), segs=12)
    add_box("ShredderHood", (0,  0.76,  0.04), (1.18, 0.38, 0.12), M_WARN, body, rot=(-28,0,0), bevel=0.012)
    export_fbx(os.path.join(MECH_DIR, "Workshop_SawRoller.fbx"))

# ==================== 4. QUAD-ARM HEAVY FOUNDRY COLOSSUS TITAN BOSS ====================
def build_boss_colossus():
    clear_scene()
    M_IRON   = make_mat("IndustrialIron",  (0.15, 0.17, 0.20), 0.84, 0.34)
    M_STEEL  = make_mat("BrushedSteel",    (0.48, 0.52, 0.56), 0.84, 0.30)
    M_CHROME = make_mat("HydraulicChrome", (0.84, 0.88, 0.92), 0.96, 0.15)
    M_WARN   = make_mat("SafetyAmber",     (0.96, 0.66, 0.12), 0.42, 0.30)
    M_PRI    = make_mat("ArmorPrimary",    (0.74, 0.18, 0.14), 0.42, 0.34)
    M_LAMP   = make_mat("GlowLamp",        (1.00, 0.24, 0.08), 0.05, 0.15, (1.00, 0.24, 0.08), 5.0)

    S = 1.68
    hip_z, knee_z = 0.92 * S, 0.48 * S
    # Heavy Titan Articulated Legs
    for side in (-1, 1):
        lx = side * 0.42 * S
        leg = make_empty("LeftLeg" if side < 0 else "RightLeg", (lx, 0, hip_z))
        add_box("TitanThigh", (0, 0, -(hip_z-knee_z)*0.5), (0.30*S, 0.34*S, (hip_z-knee_z)*0.94), M_PRI, leg, bevel=0.02*S)
        add_cyl("TitanRam",   (side*0.18*S, -0.08*S, -(hip_z-knee_z)*0.5), 0.048*S, (hip_z-knee_z)*0.85, M_CHROME, leg)
        knee = make_empty("KneeJoint", (0, 0.04*S, -(hip_z-knee_z)), leg)
        add_box("TitanKnee",  (0, 0.18*S, 0.02*S), (0.28*S, 0.18*S, 0.24*S), M_WARN, knee, bevel=0.018*S)
        add_box("TitanShin",  (0, 0.02*S, -knee_z*0.45), (0.34*S, 0.36*S, knee_z*0.80), M_IRON, knee, bevel=0.02*S)
        add_box("TitanFoot",  (0, 0.10*S, -knee_z + 0.09*S), (0.40*S, 0.56*S, 0.18*S), M_WARN, knee, bevel=0.018*S)

    # Massive Armored Furnace Torso + 4 Smokestacks + Heavy Roll-Cage
    body = make_empty("Body", (0, 0, hip_z))
    add_box("TitanPelvis",   (0, 0, 0.04*S), (0.86*S, 0.52*S, 0.24*S), M_IRON, body, bevel=0.02*S)
    add_box("TitanChest",    (0, 0.04*S, 0.56*S), (1.12*S, 0.78*S, 0.68*S), M_PRI, body, taper_top=1.08, bevel=0.03*S)
    add_box("FurnaceGrille", (0, 0.44*S, 0.54*S), (0.58*S, 0.14*S, 0.42*S), M_IRON, body, bevel=0.016*S)
    add_box("FurnaceGlow",   (0, 0.50*S, 0.54*S), (0.44*S, 0.06*S, 0.26*S), M_LAMP, body, bevel=0.01*S)
    # Armored Command Bunker Head + Twin Crimson Beacons
    add_box("TitanHead",     (0, 0.10*S, 1.04*S), (0.48*S, 0.46*S, 0.32*S), M_STEEL, body, taper_top=0.84, bevel=0.02*S)
    add_box("TitanVisor",    (0, 0.34*S, 1.04*S), (0.36*S, 0.08*S, 0.11*S), M_LAMP, body, bevel=0.008*S)
    for side in (-1, 1):
        add_cyl("BossBeacon",   (side*0.24*S, 0.06*S, 1.26*S), 0.075*S, 0.14*S, M_LAMP, body)
        add_cyl("StackInner",   (side*0.22*S, -0.44*S, 1.02*S), 0.085*S, 0.78*S, M_IRON, body, rot=(-14,0,0))
        add_cyl("StackOuter",   (side*0.44*S, -0.40*S, 0.94*S), 0.075*S, 0.64*S, M_STEEL, body, rot=(-18,side*8,0))
        # Upper Twin Shoulder Siege Rail-Cannons
        add_box("ShoulderPod",  (side*0.64*S, -0.02*S, 0.98*S), (0.34*S, 0.62*S, 0.32*S), M_WARN, body, bevel=0.02*S)
        add_cyl("UpperCannon",  (side*0.64*S,  0.54*S, 1.02*S), 0.11*S, 0.86*S, M_IRON, body, rot=(84,0,0))
        add_cyl("UpperMuzzle",  (side*0.64*S,  0.96*S, 1.06*S), 0.14*S, 0.12*S, M_LAMP, body, rot=(84,0,0))
        # Articulated Lower Heavy Crusher Arms (LeftArm / RightArm)
        arm = make_empty("LeftArm" if side < 0 else "RightArm", (side*0.72*S, 0.06*S, 0.62*S), body)
        add_box("BossPauldron", (side*0.08*S, 0, 0.08*S), (0.38*S, 0.44*S, 0.34*S), M_WARN, arm, bevel=0.022*S)
        add_box("BossForearm",  (0, 0.28*S, -0.36*S), (0.28*S, 0.56*S, 0.28*S), M_STEEL, arm, bevel=0.02*S)
        add_box("CrusherJawT",  (0, 0.72*S, -0.28*S), (0.14*S, 0.42*S, 0.12*S), M_WARN, arm, rot=(16,0,0), bevel=0.01*S)
        add_box("CrusherJawB",  (0, 0.72*S, -0.44*S), (0.14*S, 0.42*S, 0.12*S), M_WARN, arm, rot=(-16,0,0), bevel=0.01*S)
    export_fbx(os.path.join(MECH_DIR, "Workshop_BossColossus.fbx"))

build_spider()
build_tank()
build_saw_dozer()
build_boss_colossus()
