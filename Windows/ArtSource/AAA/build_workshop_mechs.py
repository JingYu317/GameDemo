import bpy, bmesh, math, os
from mathutils import Vector

MECH_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Mechs"
WEAP_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Weapons"
PREVIEW_PNG = r"C:\Users\27885\.gemini\antigravity\brain\426e6d6a-e23e-41ef-99f2-3c0369c957e6\scratch\workshop_preview.png"
os.makedirs(MECH_DIR, exist_ok=True)
os.makedirs(WEAP_DIR, exist_ok=True)

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def make_mat(name, color, metallic=0.45, roughness=0.42, emission=None, emit_strength=3.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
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
    if parent is not None:
        e.parent = parent
    return e

def bevel_smooth(obj, width=0.014, segments=2):
    mod = obj.modifiers.new(name="Bevel", type='BEVEL')
    mod.width = width
    mod.segments = segments
    mod.limit_method = 'ANGLE'
    mod.angle_limit = math.radians(28)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in obj.data.polygons:
        p.use_smooth = True

def add_box(name, pos, size, mat, parent=None, rot=(0,0,0), taper_top=1.0, bevel=0.014):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    for v in bm.verts:
        v.co.x *= sx; v.co.y *= sy; v.co.z *= sz
        if v.co.z > 0:
            v.co.x *= taper_top; v.co.y *= taper_top
    bm.to_mesh(mesh); bm.free()
    obj.location = pos
    obj.rotation_euler = tuple(math.radians(a) for a in rot)
    obj.data.materials.append(mat)
    if parent is not None: obj.parent = parent
    if bevel > 0:
        bevel_smooth(obj, width=min(bevel, min(sx, sy, sz) * 0.28), segments=2)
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
    if bevel > 0 and min(radius, depth) > 0.03:
        bevel_smooth(obj, width=min(bevel, radius * 0.2), segments=1)
    return obj

def add_dome(name, pos, radius, mat, parent=None, scale=(1,1,1)):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=12, radius=radius)
    for v in bm.verts:
        v.co.x *= scale[0]; v.co.y *= scale[1]; v.co.z *= scale[2]
    bm.to_mesh(mesh); bm.free()
    obj.location = pos
    obj.data.materials.append(mat)
    if parent is not None: obj.parent = parent
    for p in obj.data.polygons: p.use_smooth = True
    return obj

def build_articulated_workshop_rig(cfg):
    """
    Builds a HIGH-DETAIL, FULLY ARTICULATED Heavy-Industry Factory Workshop Rig!
    Hierarchy matches DemoModelMotion.cs EXACTLY:
      - Body (pivoted at hip/pelvis height so torso bounces/leans/recoils!)
        - LeftArm (pivoted at left shoulder!)
        - RightArm (pivoted at right shoulder!)
      - LeftLeg (pivoted at left hip!)
        - KneeJoint (pivoted at left knee!)
      - RightLeg (pivoted at right hip!)
        - KneeJoint (pivoted at right knee!)
    Blender Z-up, +Y forward -> exports to Unity Y-up, +Z forward.
    """
    M_IRON   = make_mat("IndustrialIron",  (0.18, 0.20, 0.22), metallic=0.78, roughness=0.38)
    M_STEEL  = make_mat("BrushedSteel",    (0.54, 0.58, 0.62), metallic=0.82, roughness=0.32)
    M_CHROME = make_mat("HydraulicChrome", (0.82, 0.86, 0.90), metallic=0.95, roughness=0.16)
    M_RUBBER = make_mat("RubberJoint",     (0.12, 0.13, 0.14), metallic=0.08, roughness=0.75)
    M_PRI    = make_mat("ArmorPrimary",    cfg["pri"],         metallic=0.32, roughness=0.38)
    M_SEC    = make_mat("ArmorSecondary",  cfg["sec"],         metallic=0.42, roughness=0.40)
    M_WARN   = make_mat("SafetyAmber",     cfg["acc"],         metallic=0.38, roughness=0.32)
    M_LAMP   = make_mat("GlowLamp",        cfg["glow"],        metallic=0.05, roughness=0.15, emission=cfg["glow"], emit_strength=4.2)

    S = cfg.get("scale", 1.0)
    heavy = cfg.get("heavy", False)
    pilot = cfg.get("pilot", False)
    wide = 1.24 if heavy else (0.94 if pilot else 1.05)

    hip_z  = 0.88 * S
    knee_z = 0.46 * S
    sh_z   = (1.42 if not pilot else 1.38) * S

    # ==================== 1. ARTICULATED LEGS (LeftLeg / RightLeg + KneeJoint) ====================
    for side in (-1, 1):
        leg_name = "LeftLeg" if side < 0 else "RightLeg"
        lx = side * (0.21 if pilot else 0.28 * wide) * S
        leg = make_empty(leg_name, (lx, 0.0, hip_z))

        # Hip joint & armored hydraulic thigh (local Z from 0 down to -(hip_z - knee_z))
        thigh_len = hip_z - knee_z
        add_cyl("HipBolt",     (0, 0, 0), 0.075*S, 0.20*S, M_IRON, leg, rot=(0,90,0))
        add_box("ThighFrame",  (0, 0, -thigh_len*0.48), (0.14*wide*S, 0.16*S, thigh_len*0.92), M_IRON, leg, bevel=0.01*S)
        add_box("ThighPlate",  (0, 0.03*S, -thigh_len*0.46), (0.20*wide*S, 0.22*S, thigh_len*0.78), M_PRI, leg, taper_top=1.08, bevel=0.016*S)
        add_cyl("ThighPiston", (side*0.10*wide*S, -0.06*S, -thigh_len*0.46), 0.028*S, thigh_len*0.80, M_CHROME, leg)

        # Articulated KneeJoint child (pivoted strictly at knee!)
        knee = make_empty("KneeJoint", (0, 0.02*S, -thigh_len), leg)
        add_cyl("KneePin",    (0, 0, 0), 0.075*S, 0.22*wide*S, M_IRON, knee, rot=(0,90,0))
        add_box("KneePad",    (0, 0.12*S, 0.01*S), (0.18*wide*S, 0.12*S, 0.18*S), M_WARN, knee, rot=(-8,0,0), taper_top=0.82, bevel=0.014*S)

        # Lower Shin + Rear Hydraulic Strut + Heavy Steel-Toed Industrial Boot (reaches Z = -knee_z = ground!)
        add_box("ShinGuard",  (0, 0.02*S, -knee_z*0.44), (0.20*wide*S, 0.22*S, knee_z*0.78), M_SEC, knee, bevel=0.015*S)
        add_cyl("ShinPiston", (0, -0.10*S, -knee_z*0.46), 0.032*S, knee_z*0.76, M_CHROME, knee, rot=(-6,0,0))
        add_box("BootSole",   (0, 0.06*S, -knee_z + 0.06*S), (0.24*wide*S, 0.36*S, 0.12*S), M_IRON, knee, bevel=0.014*S)
        add_box("BootToeCap", (0, 0.18*S, -knee_z + 0.08*S), (0.22*wide*S, 0.18*S, 0.12*S), M_WARN if not pilot else M_STEEL, knee, taper_top=0.80, bevel=0.014*S)

    # ==================== 2. ARTICULATED TORSO (Body) ====================
    body = make_empty("Body", (0.0, 0.0, hip_z))
    # Local Z inside Body is relative to hip_z!
    add_box("PelvisBlock",  (0, 0, 0.02*S), (0.46*wide*S, 0.30*S, 0.18*S), M_IRON, body, bevel=0.014*S)
    add_box("BeltBumper",   (0, 0.15*S, 0.04*S), (0.36*wide*S, 0.08*S, 0.10*S), M_WARN, body, bevel=0.01*S)
    add_box("WaistColumn",  (0, 0, 0.18*S), (0.32*wide*S, 0.24*S, 0.20*S), M_RUBBER, body, bevel=0.01*S)
    for side in (-1, 1):
        add_cyl("WaistRam", (side*0.16*wide*S, 0.06*S, 0.19*S), 0.030*S, 0.20*S, M_CHROME, body)

    # Main Industrial Chassis / Exo-Rig Chest
    chest_z = 0.44 * S
    add_box("ChestChassis", (0, 0.02*S, chest_z), (0.62*wide*S, 0.44*S, 0.40*S), M_PRI, body, taper_top=1.06, bevel=0.022*S)
    add_box("ChestHatch",   (0, 0.23*S, chest_z + 0.01*S), (0.34*wide*S, 0.12*S, 0.28*S), M_SEC, body, rot=(-6,0,0), bevel=0.016*S)
    add_box("HazardBar",    (0, 0.28*S, chest_z - 0.08*S), (0.44*wide*S, 0.06*S, 0.07*S), M_WARN, body, bevel=0.008*S)
    # Glowing Pressure Gauge / Furnace Core Window
    add_cyl("ChestCore",    (0, 0.29*S, chest_z + 0.05*S), (0.085 if heavy else 0.065)*S, 0.04*S, M_LAMP, body, rot=(90,0,0))

    # Safety Roll-Cage Bars (Iconic Aliens Power-Loader / Heavy Workshop Look!)
    if cfg.get("rollcage"):
        for side in (-1, 1):
            add_cyl("CagePostF", (side*0.28*wide*S,  0.22*S, 0.72*S), 0.028*S, 0.56*S, M_WARN, body, rot=(10,0,0))
            add_cyl("CagePostR", (side*0.28*wide*S, -0.18*S, 0.72*S), 0.028*S, 0.56*S, M_WARN, body, rot=(-8,0,0))
            add_cyl("CageTopS",  (side*0.28*wide*S,  0.02*S, 0.98*S), 0.028*S, 0.44*S, M_WARN, body, rot=(90,0,0))
        add_cyl("CageCrossF", (0,  0.19*S, 0.98*S), 0.028*S, 0.58*wide*S, M_WARN, body, rot=(0,90,0))
        add_cyl("CageCrossR", (0, -0.15*S, 0.98*S), 0.028*S, 0.58*wide*S, M_WARN, body, rot=(0,90,0))

    # ==================== 3. INDUSTRIAL HEAD / HELMET / SENSOR TURRET ====================
    head_z = 0.78 * S
    add_cyl("NeckCollar", (0, 0, 0.66*S), 0.10*S, 0.12*S, M_IRON, body)
    if pilot:
        # Rounded Safety-Amber Industrial Engineer Hard-Hat + Polycarbonate Visor + Dual Work-Lamps!
        add_dome("SafetyHelmet", (0, 0, head_z + 0.02*S), 0.19*S, M_WARN, body, scale=(1.02, 1.08, 0.96))
        add_box("HelmetBrim",    (0, 0.14*S, head_z + 0.08*S), (0.28*S, 0.14*S, 0.04*S), M_WARN, body, rot=(-12,0,0), bevel=0.008*S)
        add_box("FaceVisor",     (0, 0.15*S, head_z - 0.02*S), (0.24*S, 0.10*S, 0.13*S), M_IRON, body, bevel=0.014*S)
        add_box("VisorGlow",     (0, 0.19*S, head_z - 0.01*S), (0.18*S, 0.04*S, 0.055*S), M_LAMP, body, bevel=0.005*S)
        for side in (-1, 1):
            add_cyl("Respirator", (side*0.14*S, 0.10*S, head_z - 0.08*S), 0.045*S, 0.08*S, M_STEEL, body, rot=(75, side*25, 0))
            add_cyl("BrowLamp",   (side*0.11*S, 0.16*S, head_z + 0.12*S), 0.028*S, 0.06*S, M_LAMP,  body, rot=(90,0,0))
    else:
        # Heavy Industrial Robot Sensor Pod + Rotating Warning Beacon!
        add_box("SensorPod",   (0, 0.02*S, head_z), (0.30*S, 0.30*S, 0.24*S), M_SEC, body, taper_top=0.88, bevel=0.018*S)
        add_cyl("ScannerLens", (0, 0.17*S, head_z), 0.085*S, 0.06*S, M_LAMP, body, rot=(90,0,0))
        add_cyl("LensBezel",   (0, 0.15*S, head_z), 0.105*S, 0.05*S, M_IRON, body, rot=(90,0,0))
        add_cyl("BeaconBase",  (0, -0.02*S, head_z + 0.14*S), 0.065*S, 0.06*S, M_IRON, body)
        add_cyl("BeaconStrobe",(0, -0.02*S, head_z + 0.21*S), 0.055*S, 0.10*S, M_LAMP, body)

    # ==================== 4. INDUSTRIAL BACKPACK (PRESSURE TANKS / EXHAUST STACKS) ====================
    add_box("BackHousing", (0, -0.26*S, chest_z + 0.02*S), (0.46*wide*S, 0.22*S, 0.36*S), M_IRON, body, bevel=0.016*S)
    for side in (-1, 1):
        add_cyl("AirCylinder", (side*0.14*wide*S, -0.34*S, chest_z + 0.04*S), 0.085*S, 0.42*S, M_WARN if pilot else M_STEEL, body)
        add_cyl("TankValve",   (side*0.14*wide*S, -0.34*S, chest_z + 0.28*S), 0.042*S, 0.08*S, M_CHROME, body)
        if cfg.get("smokestacks"):
            add_cyl("ExhaustStack", (side*0.24*wide*S, -0.28*S, chest_z + 0.42*S), 0.062*S, 0.56*S, M_IRON, body, rot=(-12, 0, 0))
            add_cyl("StackTip",     (side*0.24*wide*S, -0.34*S, chest_z + 0.70*S), 0.074*S, 0.08*S, M_STEEL, body, rot=(-12, 0, 0))

    # Over-the-Shoulder Slag Mortar Hoppers (for Carrier / Boss)
    if cfg.get("mortar_pods"):
        for side in (-1, 1):
            add_box("MortarMount",  (side*0.32*wide*S, -0.04*S, 0.76*S), (0.24*S, 0.42*S, 0.24*S), M_SEC, body, bevel=0.016*S)
            add_cyl("MortarTube",   (side*0.32*wide*S,  0.26*S, 0.86*S), 0.088*S, 0.52*S, M_IRON, body, rot=(68,0,0))
            add_cyl("MortarLip",    (side*0.32*wide*S,  0.48*S, 0.96*S), 0.105*S, 0.09*S, M_WARN, body, rot=(68,0,0))

    # ==================== 5. ARTICULATED ARMS (Body/LeftArm & Body/RightArm) ====================
    arm_local_z = sh_z - hip_z
    for side in (-1, 1):
        arm_name = "LeftArm" if side < 0 else "RightArm"
        ax = side * (0.40 if pilot else 0.46 * wide) * S
        arm = make_empty(arm_name, (ax, 0.02*S, arm_local_z), body)

        # Heavy Bolted Shoulder Guard + Articulated Hydraulic Forearm
        add_cyl("ShoulderHub",   (0, 0, 0), 0.08*S, 0.16*S, M_IRON, arm, rot=(0,90,0))
        add_box("ShoulderGuard", (side*0.04*S, 0, 0.05*S), (0.24*S, 0.28*S, 0.20*S), M_WARN if heavy else M_PRI, arm, rot=(0, side*12, 0), taper_top=0.84, bevel=0.016*S)
        add_box("UpperArm",      (0, 0.02*S, -0.18*S), (0.14*S, 0.16*S, 0.28*S), M_IRON, arm, bevel=0.01*S)
        add_cyl("ElbowPiston",   (side*0.07*S, -0.06*S, -0.22*S), 0.026*S, 0.24*S, M_CHROME, arm, rot=(25,0,0))
        add_box("Forearm",       (0, 0.18*S, -0.32*S), (0.17*S, 0.34*S, 0.17*S), M_PRI, arm, bevel=0.014*S)
        add_box("PowerClamp",    (0, 0.38*S, -0.32*S), (0.14*S, 0.14*S, 0.14*S), M_STEEL, arm, bevel=0.01*S)

        # Specialized Industrial Claw / Saw-Blade Arms (Chaser / Boss)
        if cfg.get("claws"):
            add_box("ClawUpper", (0, 0.56*S, -0.27*S), (0.06*S, 0.28*S, 0.07*S), M_WARN, arm, rot=(14,0,0), bevel=0.008*S)
            add_box("ClawLower", (0, 0.56*S, -0.37*S), (0.06*S, 0.28*S, 0.07*S), M_WARN, arm, rot=(-14,0,0), bevel=0.008*S)
            add_cyl("SawDisc",   (side*0.10*S, 0.42*S, -0.32*S), 0.18*S, 0.03*S, M_CHROME, arm, rot=(0,90,0))

        # Massive Bolted Industrial Blast-Door Shield on LeftArm (Shield / BossShunter)
        if cfg.get("blast_shield") and side == -1:
            add_box("BlastPlate",  (-0.18*S, 0.32*S, -0.22*S), (0.12*S, 0.68*S, 1.05*S), M_STEEL, arm, rot=(0,0,18), bevel=0.02*S)
            add_box("BlastBumperT",(-0.24*S, 0.34*S,  0.14*S), (0.06*S, 0.62*S, 0.10*S), M_WARN,  arm, rot=(0,0,18), bevel=0.008*S)
            add_box("BlastBumperB",(-0.24*S, 0.34*S, -0.54*S), (0.06*S, 0.62*S, 0.10*S), M_WARN,  arm, rot=(0,0,18), bevel=0.008*S)
            add_box("BlastSlit",   (-0.25*S, 0.34*S, -0.02*S), (0.04*S, 0.34*S, 0.06*S), M_LAMP,  arm, rot=(0,0,18), bevel=0.005*S)

        # Integrated Pneumatic Rivet Cannon on RightArm (Gunner)
        if cfg.get("rivet_arm") and side == 1:
            add_box("RivetBody",   (0, 0.52*S, -0.30*S), (0.14*S, 0.48*S, 0.16*S), M_SEC, arm, bevel=0.012*S)
            add_cyl("RivetBarrel", (0, 0.84*S, -0.29*S), 0.042*S, 0.38*S, M_CHROME, arm, rot=(90,0,0))
            add_cyl("RivetGauge",  (0, 0.56*S, -0.20*S), 0.045*S, 0.06*S, M_LAMP, arm)

def build_crane_drone():
    """Industrial Overhead Maintenance Crane-Drone (articulated under Body so it hovers & tilts!)."""
    M_IRON   = make_mat("IndustrialIron", (0.18, 0.20, 0.22), metallic=0.80, roughness=0.36)
    M_STEEL  = make_mat("BrushedSteel",   (0.56, 0.60, 0.64), metallic=0.82, roughness=0.30)
    M_WARN   = make_mat("SafetyAmber",    (0.92, 0.68, 0.18), metallic=0.38, roughness=0.34)
    M_LAMP   = make_mat("GlowLamp",       (0.20, 0.96, 0.55), metallic=0.05, roughness=0.15, emission=(0.20, 0.96, 0.55), emit_strength=4.2)

    body = make_empty("Body", (0, 0, 1.05))
    add_cyl("DroneDrum",   (0, 0, 0), 0.34, 0.32, M_STEEL, body, segs=12)
    add_cyl("BumperRing",  (0, 0, -0.02), 0.48, 0.08, M_WARN, body, segs=16)
    add_dome("SensorDome", (0, 0.28, -0.02), 0.14, M_LAMP, body)
    add_cyl("TopBeacon",   (0, 0, 0.22), 0.07, 0.12, M_LAMP, body)
    for i in range(4):
        a = math.radians(i * 90 + 45)
        fx, fy = math.sin(a) * 0.52, math.cos(a) * 0.52
        add_box(f"Arm_{i}", (fx*0.65, fy*0.65, 0.04), (0.09, 0.34, 0.08), M_IRON, body, rot=(0,0,-i*90-45), bevel=0.008)
        add_cyl(f"Duct_{i}",(fx, fy, 0.02), 0.17, 0.14, M_IRON, body, segs=14)
        add_cyl(f"Glow_{i}",(fx, fy, -0.06), 0.11, 0.03, M_LAMP, body, segs=12)

def build_industrial_weapon(kind):
    """High-detail Heavy-Industry Power Tool Weapons (oriented along +Y -> +Z in Unity)."""
    M_IRON   = make_mat("IndustrialIron",  (0.18, 0.20, 0.23), metallic=0.82, roughness=0.34)
    M_CHROME = make_mat("HydraulicChrome", (0.82, 0.86, 0.90), metallic=0.95, roughness=0.16)
    M_WARN   = make_mat("SafetyAmber",     (0.94, 0.68, 0.16), metallic=0.40, roughness=0.32)
    body_col = (0.34, 0.50, 0.52) if kind=="Rivet" else ((0.82,0.34,0.16) if kind=="Saw" else ((0.22,0.48,0.56) if kind=="Arc" else (0.78,0.56,0.16)))
    M_BODY   = make_mat("ArmorPrimary",    body_col,           metallic=0.38, roughness=0.36)
    glow_col = (0.18, 0.92, 1.0) if kind in ("Rivet", "Arc") else (1.0, 0.48, 0.12)
    M_LAMP   = make_mat("GlowLamp",        glow_col,           metallic=0.05, roughness=0.15, emission=glow_col, emit_strength=4.2)

    if kind == "Rivet":
        add_box("RivetHousing", (0, 0.04, 0.02), (0.24, 0.58, 0.24), M_BODY, taper_top=0.88, bevel=0.016)
        add_cyl("AirTank",      (0, 0.02, -0.14), 0.095, 0.42, M_WARN, rot=(90,0,0))
        add_box("TopRail",      (0, 0.34, 0.10), (0.16, 0.52, 0.10), M_IRON, bevel=0.012)
        add_cyl("StrikerTube",  (0, 0.62, 0.03), 0.052, 0.52, M_CHROME, rot=(90,0,0))
        add_cyl("MuzzleCollar", (0, 0.86, 0.03), 0.078, 0.12, M_WARN, rot=(90,0,0))
        add_box("GaugeStrip",   (0, 0.18, 0.17), (0.10, 0.22, 0.05), M_LAMP, bevel=0.005)
    elif kind == "Saw":
        add_box("MotorBlock",   (0, -0.04, 0.02), (0.34, 0.50, 0.26), M_BODY, bevel=0.018)
        add_box("GuardHood",    (0, 0.22, 0.14), (0.30, 0.48, 0.10), M_WARN, bevel=0.012)
        for side in (-1, 1):
            add_box("DriveRail",(side*0.17, 0.36, 0.02), (0.08, 0.54, 0.13), M_IRON, bevel=0.01)
            add_box("HeatCoil", (side*0.20, 0.32, 0.02), (0.04, 0.32, 0.05), M_LAMP, bevel=0.004)
        add_cyl("ArborHub",     (0, 0.58, 0.02), 0.10, 0.14, M_CHROME)
    elif kind == "Arc":
        add_box("WelderCore",   (0, -0.04, 0.0), (0.34, 0.50, 0.28), M_BODY, bevel=0.018)
        add_cyl("ArcCapacitor", (0, -0.06, 0.18), 0.12, 0.20, M_LAMP)
        for i in range(4):
            add_cyl(f"Coil_{i}",(0, 0.18 + i*0.11, 0.02), 0.15, 0.05, M_WARN if i%2==0 else M_LAMP, rot=(90,0,0))
        for side in (-1, 1):
            add_box("Electrode",(side*0.16, 0.56, 0.02), (0.065, 0.48, 0.10), M_CHROME, rot=(0,0,-side*10), bevel=0.009)
            add_box("TipGlow",  (side*0.13, 0.80, 0.02), (0.045, 0.09, 0.06), M_LAMP, bevel=0.004)
    else:
        add_box("LauncherBody", (0, -0.08, 0.06), (0.34, 0.42, 0.26), M_BODY, bevel=0.018)
        add_cyl("SlagDrum",     (0, 0.12, -0.06), 0.21, 0.32, M_IRON, rot=(90,0,0), segs=12)
        for i in range(6):
            a = math.radians(i * 60)
            add_cyl(f"Tube_{i}",(math.cos(a)*0.11, 0.12, -0.06 + math.sin(a)*0.11), 0.058, 0.34, M_WARN, rot=(90,0,0), segs=10)
        add_cyl("HeavyBarrel",  (0, 0.54, 0.06), 0.115, 0.54, M_CHROME, rot=(90,0,0))
        add_cyl("BlastMuzzle",  (0, 0.80, 0.06), 0.155, 0.11, M_WARN, rot=(90,0,0))
        add_box("Rangefinder",  (0.17, 0.36, 0.14), (0.08, 0.22, 0.08), M_IRON, bevel=0.008)
        add_box("LaserLens",    (0.17, 0.47, 0.14), (0.05, 0.03, 0.05), M_LAMP, bevel=0.004)

def export_fbx(path):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        mesh_smooth_type='FACE',
    )
    tris = sum(len(o.data.polygons) for o in bpy.context.scene.objects if o.type == 'MESH')
    print(f"EXPORTED {os.path.basename(path)} | polys={tris} | {os.path.getsize(path)//1024}KB")

WORKSHOP_CONFIGS = [
    ("Workshop_Pilot", {
        "pri": (0.28, 0.42, 0.46), "sec": (0.22, 0.25, 0.28), "acc": (0.94, 0.68, 0.16),
        "glow": (0.20, 0.92, 1.0), "scale": 0.96, "pilot": True
    }),
    ("Workshop_Chaser", {
        "pri": (0.76, 0.30, 0.18), "sec": (0.22, 0.24, 0.27), "acc": (0.95, 0.68, 0.16),
        "glow": (1.0, 0.30, 0.14), "scale": 1.00, "claws": True, "rollcage": True
    }),
    ("Workshop_Gunner", {
        "pri": (0.30, 0.48, 0.46), "sec": (0.24, 0.28, 0.30), "acc": (0.94, 0.70, 0.18),
        "glow": (1.0, 0.72, 0.16), "scale": 1.04, "rivet_arm": True
    }),
    ("Workshop_Shield", {
        "pri": (0.34, 0.42, 0.50), "sec": (0.22, 0.24, 0.28), "acc": (0.95, 0.72, 0.18),
        "glow": (1.0, 0.42, 0.14), "scale": 1.12, "heavy": True, "blast_shield": True, "rollcage": True
    }),
    ("Workshop_Carrier", {
        "pri": (0.78, 0.38, 0.18), "sec": (0.24, 0.26, 0.30), "acc": (0.96, 0.74, 0.20),
        "glow": (1.0, 0.52, 0.12), "scale": 1.14, "heavy": True, "mortar_pods": True, "smokestacks": True
    }),
    ("Workshop_Dasher", {
        "pri": (0.86, 0.62, 0.18), "sec": (0.20, 0.22, 0.26), "acc": (0.95, 0.76, 0.22),
        "glow": (0.18, 0.94, 1.0), "scale": 0.96, "claws": True
    }),
    ("Workshop_BossHeavy", {
        "pri": (0.82, 0.54, 0.16), "sec": (0.20, 0.22, 0.25), "acc": (0.96, 0.72, 0.16),
        "glow": (1.0, 0.26, 0.12), "scale": 1.54, "heavy": True, "rollcage": True, "smokestacks": True, "mortar_pods": True, "claws": True
    }),
    ("Workshop_BossShunter", {
        "pri": (0.26, 0.40, 0.44), "sec": (0.18, 0.20, 0.24), "acc": (0.96, 0.70, 0.16),
        "glow": (1.0, 0.34, 0.12), "scale": 1.62, "heavy": True, "rollcage": True, "smokestacks": True, "blast_shield": True, "claws": True
    }),
]

for name, cfg in WORKSHOP_CONFIGS:
    clear_scene()
    build_articulated_workshop_rig(cfg)
    export_fbx(os.path.join(MECH_DIR, f"{name}.fbx"))

clear_scene()
build_crane_drone()
export_fbx(os.path.join(MECH_DIR, "Workshop_Repair.fbx"))

for w in ("Rivet", "Saw", "Arc", "Grenade"):
    clear_scene()
    build_industrial_weapon(w)
    export_fbx(os.path.join(WEAP_DIR, f"Weapon_{w}.fbx"))

# Render BRIGHT sunlit preview PNG of Pilot + Chaser + Gunner + Shield + Carrier + BossHeavy!
clear_scene()
showcase = [
    ("Workshop_Pilot",     -5.2, 0.0),
    ("Workshop_Chaser",    -3.0, 0.0),
    ("Workshop_Gunner",    -0.8, 0.0),
    ("Workshop_Shield",     1.5, 0.0),
    ("Workshop_Carrier",    3.9, 0.0),
    ("Workshop_BossHeavy",  7.0, 0.0),
]
for name, x, y in showcase:
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(MECH_DIR, f"{name}.fbx"))
    roots = [o for o in (set(bpy.context.scene.objects) - before) if o.parent is None]
    for o in roots:
        o.location.x += x
        o.location.y += y
        o.rotation_euler.z += math.radians(-18)

bpy.ops.mesh.primitive_plane_add(size=50, location=(1.0, 0, 0))
bpy.context.active_object.data.materials.append(make_mat("Concrete", (0.52, 0.50, 0.48), metallic=0.05, roughness=0.75))

world = bpy.data.worlds.new("SunlitWorld")
bpy.context.scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get("Background")
bg.inputs["Color"].default_value = (0.76, 0.80, 0.86, 1.0)
bg.inputs["Strength"].default_value = 1.2

sun_data = bpy.data.lights.new("Sun", type='SUN')
sun_data.energy = 4.5
sun_data.color = (1.0, 0.93, 0.82)
sun_obj = bpy.data.objects.new("Sun", sun_data)
bpy.context.collection.objects.link(sun_obj)
sun_obj.rotation_euler = (math.radians(42), math.radians(15), math.radians(-145))

cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 38
cam_obj = bpy.data.objects.new("Cam", cam_data)
bpy.context.collection.objects.link(cam_obj)
cam_obj.location = (0.9, 12.2, 4.4)
cam_obj.rotation_euler = (Vector((0.9, 0.0, 1.35)) - cam_obj.location).to_track_quat('-Z', 'Y').to_euler()
bpy.context.scene.camera = cam_obj

scene = bpy.context.scene
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 1440
scene.render.resolution_y = 600
scene.render.filepath = PREVIEW_PNG
bpy.ops.render.render(write_still=True)
print("PREVIEW RENDERED:", PREVIEW_PNG)
