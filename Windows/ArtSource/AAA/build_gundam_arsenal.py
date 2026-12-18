import bpy, bmesh, math, os
from mathutils import Vector, Matrix, Euler

MECH_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Mechs"
WEAP_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Weapons"
PREVIEW_PNG = r"C:\Users\27885\.gemini\antigravity\brain\426e6d6a-e23e-41ef-99f2-3c0369c957e6\scratch\gundam_preview.png"
os.makedirs(MECH_DIR, exist_ok=True)
os.makedirs(WEAP_DIR, exist_ok=True)

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def make_mat(name, color, metallic=0.45, roughness=0.38, emission=None, emit_strength=3.0):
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

def bevel_smooth(obj, width=0.016, segments=2):
    mod = obj.modifiers.new(name="Bevel", type='BEVEL')
    mod.width = width
    mod.segments = segments
    mod.limit_method = 'ANGLE'
    mod.angle_limit = math.radians(28)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in obj.data.polygons:
        p.use_smooth = True

def add_box(name, pos, size, mat, rot=(0,0,0), taper_top=1.0, taper_z_front=0.0, bevel=0.015):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    for v in bm.verts:
        v.co.x *= sx
        v.co.y *= sy
        v.co.z *= sz
        if v.co.z > 0:
            v.co.x *= taper_top
            v.co.y *= taper_top
            v.co.y += taper_z_front
    bm.to_mesh(mesh)
    bm.free()
    obj.location = pos
    obj.rotation_euler = tuple(math.radians(a) for a in rot)
    obj.data.materials.append(mat)
    if bevel > 0:
        bevel_smooth(obj, width=min(bevel, min(sx, sy, sz) * 0.28), segments=2)
    return obj

def add_cyl(name, pos, radius, depth, mat, rot=(0,0,0), segs=16, r2=None, bevel=0.008):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs,
                          radius1=radius, radius2=(r2 if r2 is not None else radius), depth=depth)
    bm.to_mesh(mesh)
    bm.free()
    obj.location = pos
    obj.rotation_euler = tuple(math.radians(a) for a in rot)
    obj.data.materials.append(mat)
    if bevel > 0 and min(radius, depth) > 0.03:
        bevel_smooth(obj, width=min(bevel, radius * 0.2), segments=1)
    return obj

def add_vfin(pos, mat, span=0.42, height=0.22, thick=0.025):
    objs = []
    for side in (-1, 1):
        # Swept Gundam V-fin blade
        o = add_box("VFinBlade", (pos[0] + side * span * 0.45, pos[1] + 0.08, pos[2] + height * 0.4),
                    (span, thick, 0.055), mat, rot=(12, -side * 28, side * 14), taper_top=0.55, bevel=0.006)
        objs.append(o)
    # Center jewel crest
    objs.append(add_box("VFinCrest", (pos[0], pos[1] + 0.11, pos[2] + 0.02), (0.075, 0.06, 0.11), mat, rot=(15,0,0), taper_top=0.65, bevel=0.008))
    return objs

def build_gundam_biped(cfg):
    """
    Constructs a Master-Grade Gundam / Armored Core bipedal combat mech in Blender (Z-up, +Y forward).
    All coordinates in meters, feet planted strictly at Z=0.
    """
    M_FRAME  = make_mat("GunmetalFrame",  (0.14, 0.16, 0.19), metallic=0.82, roughness=0.34)
    M_CHROME = make_mat("HydraulicChrome",(0.76, 0.80, 0.85), metallic=0.95, roughness=0.18)
    M_PRI    = make_mat("ArmorPrimary",   cfg["pri"],         metallic=0.35, roughness=0.34)
    M_SEC    = make_mat("ArmorSecondary", cfg["sec"],         metallic=0.48, roughness=0.36)
    M_ACC    = make_mat("ArmorAccent",    cfg["acc"],         metallic=0.62, roughness=0.28)
    M_VISOR  = make_mat("GlowVisor",      cfg["glow"],        metallic=0.10, roughness=0.15, emission=cfg["glow"], emit_strength=4.5)
    M_CORE   = make_mat("GlowCore",       cfg.get("core", cfg["glow"]), metallic=0.10, roughness=0.15, emission=cfg.get("core", cfg["glow"]), emit_strength=4.0)

    S = cfg.get("scale", 1.0)
    heavy = cfg.get("heavy", False)
    wide = 1.18 if heavy else 1.0

    # --- 1. ANKLE, FOOT & LEG ASSEMBLIES (Heroic Wide Combat Stance) ---
    for side in (-1, 1):
        lx = side * 0.28 * wide * S
        # Heavy Gundam Toe + Heel Claws (planted at Z=0)
        add_box("FootSole",   (lx,  0.07*S, 0.06*S), (0.24*wide*S, 0.42*S, 0.12*S), M_SEC,  taper_top=0.86, bevel=0.014*S)
        add_box("FootToe",    (lx,  0.22*S, 0.08*S), (0.21*wide*S, 0.22*S, 0.13*S), M_PRI,  rot=(-10,0,0), taper_top=0.72, bevel=0.014*S)
        add_box("FootHeel",   (lx, -0.14*S, 0.07*S), (0.19*wide*S, 0.18*S, 0.12*S), M_FRAME, bevel=0.012*S)
        add_box("AnkleGuard", (lx,  0.05*S, 0.19*S), (0.25*wide*S, 0.26*S, 0.13*S), M_PRI,  rot=(8,0,0), taper_top=0.84, bevel=0.014*S)
        add_cyl("AnkleJoint", (lx,  0.0*S,  0.18*S), 0.07*S, 0.24*wide*S, M_FRAME, rot=(0,90,0))

        # Lower Leg / Greave + Rear Hydraulic Piston + Calf Thruster
        add_box("ShinFrame",  (lx,  0.0*S,  0.46*S), (0.14*S, 0.16*S, 0.46*S), M_FRAME, rot=(5,0,0), bevel=0.01*S)
        add_box("ShinArmor",  (lx,  0.06*S, 0.48*S), (0.24*wide*S, 0.26*S, 0.44*S), M_PRI,  rot=(6,0,0), taper_top=1.12, bevel=0.018*S)
        add_box("ShinTrim",   (lx,  0.17*S, 0.46*S), (0.11*S, 0.06*S, 0.34*S), M_ACC,  rot=(6,0,0), bevel=0.01*S)
        add_cyl("CalfPiston", (lx, -0.11*S, 0.42*S), 0.032*S, 0.36*S, M_CHROME, rot=(-8,0,0))
        add_box("CalfFlare",  (lx, -0.13*S, 0.50*S), (0.20*wide*S, 0.14*S, 0.26*S), M_SEC,  rot=(-14,0,0), taper_top=0.78, bevel=0.014*S)
        # Side Ankle Vernier
        add_cyl("LegVernier", (lx + side*0.14*wide*S, -0.05*S, 0.48*S), 0.05*S, 0.12*S, M_FRAME, rot=(-30, side*25, 0), r2=0.03*S)

        # Articulated Knee Armor Guard (Iconic Angular Gundam Knee!)
        add_box("KneeArmor",  (lx,  0.17*S, 0.76*S), (0.19*wide*S, 0.15*S, 0.22*S), M_PRI,  rot=(-12,0,0), taper_top=0.72, bevel=0.016*S)
        add_box("KneeVent",   (lx,  0.23*S, 0.77*S), (0.11*S, 0.04*S, 0.09*S), M_ACC,  rot=(-12,0,0), bevel=0.006*S)
        add_cyl("KneeJoint",  (lx,  0.02*S, 0.72*S), 0.085*S, 0.23*wide*S, M_FRAME, rot=(0,90,0))

        # Armored Thigh
        add_box("ThighFrame", (lx, -0.01*S, 0.94*S), (0.15*S, 0.17*S, 0.36*S), M_FRAME, rot=(-6,0,0), bevel=0.01*S)
        add_box("ThighPlate", (lx,  0.02*S, 0.96*S), (0.23*wide*S, 0.26*S, 0.34*S), M_PRI,  rot=(-6,0,0), taper_top=1.08, bevel=0.018*S)
        add_box("ThighSide",  (lx + side*0.12*wide*S, 0.0*S, 0.96*S), (0.06*S, 0.18*S, 0.28*S), M_SEC, rot=(-6,0,0), bevel=0.01*S)

    # --- 2. PELVIS, ARTICULATED SKIRT ARMOR & WAIST HYDRAULICS ---
    add_box("PelvisCore",     (0,  0.02*S, 1.12*S), (0.48*wide*S, 0.30*S, 0.18*S), M_FRAME, bevel=0.014*S)
    add_box("CrotchVGuard",   (0,  0.17*S, 1.12*S), (0.18*S, 0.15*S, 0.24*S), M_SEC,  rot=(10,0,0), taper_top=0.75, bevel=0.015*S)
    add_box("CrotchEmblem",   (0,  0.24*S, 1.13*S), (0.09*S, 0.04*S, 0.10*S), M_ACC,  rot=(10,0,0), bevel=0.008*S)
    for side in (-1, 1):
        # Front & Side Gundam Skirt Plates
        add_box("FrontSkirt", (side*0.21*wide*S,  0.19*S, 1.07*S), (0.20*wide*S, 0.06*S, 0.22*S), M_PRI, rot=(-16, 0, side*12), taper_top=0.88, bevel=0.012*S)
        add_box("SideSkirt",  (side*0.37*wide*S,  0.0*S,  1.08*S), (0.08*S, 0.28*S, 0.24*S), M_PRI, rot=(0, side*16, 0), taper_top=0.85, bevel=0.012*S)
        add_box("RearSkirt",  (side*0.20*wide*S, -0.18*S, 1.08*S), (0.22*wide*S, 0.08*S, 0.24*S), M_SEC, rot=(18, 0, -side*8), bevel=0.012*S)
        # Exposed Waist Hydraulic Pistons
        add_cyl("WaistPiston",(side*0.16*wide*S,  0.06*S, 1.24*S), 0.032*S, 0.18*S, M_CHROME, rot=(0, -side*12, 0))

    # --- 3. CHEST TORSO, COCKPIT HATCH, VENTS & REACTOR CORE ---
    add_box("WaistCore",      (0,  0.0*S,  1.25*S), (0.36*wide*S, 0.26*S, 0.18*S), M_FRAME, bevel=0.012*S)
    add_box("ChestMain",      (0,  0.03*S, 1.47*S), (0.64*wide*S, 0.44*S, 0.34*S), M_SEC,  taper_top=1.10, bevel=0.022*S)
    add_box("CockpitHatch",   (0,  0.24*S, 1.46*S), (0.22*S, 0.16*S, 0.30*S), M_PRI,  rot=(-12,0,0), taper_top=0.82, bevel=0.016*S)
    add_box("ChestCoreGlow",  (0,  0.30*S, 1.48*S), (0.12*S, 0.05*S, 0.09*S), M_CORE, rot=(-12,0,0), bevel=0.008*S)
    add_box("CollarGuard",    (0,  0.02*S, 1.66*S), (0.36*wide*S, 0.32*S, 0.11*S), M_PRI,  taper_top=0.88, bevel=0.014*S)
    for side in (-1, 1):
        # Iconic Gundam Twin Chest Exhaust Vents
        add_box("ChestVentBox",  (side*0.20*wide*S, 0.24*S, 1.47*S), (0.15*S, 0.08*S, 0.14*S), M_ACC, rot=(-8, 0, side*8), bevel=0.01*S)
        add_box("ChestVentSlit", (side*0.20*wide*S, 0.28*S, 1.47*S), (0.11*S, 0.02*S, 0.08*S), M_FRAME, rot=(-8, 0, side*8), bevel=0.004*S)
        add_box("UpperGlacis",   (side*0.21*wide*S, 0.14*S, 1.60*S), (0.18*S, 0.22*S, 0.08*S), M_PRI, rot=(18, 0, side*6), bevel=0.01*S)

    # --- 4. GUNDAM / COMMANDER HEAD ASSEMBLY (V-FIN / MONO-EYE / TACTICAL VISOR) ---
    hz = 1.79 * S
    add_cyl("NeckPost",  (0, 0.01*S, 1.70*S), 0.075*S, 0.12*S, M_FRAME)
    add_box("HeadHelm",  (0, 0.02*S, hz),     (0.24*S, 0.28*S, 0.22*S), M_PRI, taper_top=0.84, bevel=0.016*S)
    add_box("HeadFace",  (0, 0.13*S, hz - 0.03*S), (0.17*S, 0.10*S, 0.11*S), M_SEC, rot=(-8,0,0), bevel=0.01*S)
    add_box("HeadCrest", (0, 0.02*S, hz + 0.12*S), (0.08*S, 0.24*S, 0.08*S), M_PRI, taper_top=0.72, bevel=0.01*S)
    add_box("HeadCamera",(0, 0.14*S, hz + 0.12*S), (0.065*S, 0.04*S, 0.055*S), M_VISOR, bevel=0.005*S)
    # Glowing Visor / Mono-Eye
    if cfg.get("mono_eye"):
        add_box("VisorTrack", (0, 0.14*S, hz + 0.02*S), (0.22*S, 0.06*S, 0.055*S), M_FRAME, bevel=0.006*S)
        add_cyl("MonoEye",    (0, 0.17*S, hz + 0.02*S), 0.038*S, 0.04*S, M_VISOR, rot=(90,0,0), bevel=0.004*S)
    else:
        add_box("VisorGlow",  (0, 0.15*S, hz + 0.015*S), (0.19*S, 0.05*S, 0.052*S), M_VISOR, bevel=0.005*S)
    if cfg.get("vfin"):
        add_vfin((0, 0.08*S, hz + 0.08*S), M_ACC, span=(0.48 if heavy else 0.36)*S, height=(0.22 if heavy else 0.16)*S, thick=0.024*S)
    if cfg.get("antenna"):
        add_cyl("CommAntenna", (0.13*S, -0.02*S, hz + 0.16*S), 0.014*S, 0.28*S, M_ACC, rot=(-16, 12, 0), r2=0.005*S)

    # --- 5. LAYERED PAULDRONS, ARMS & SPECIALIZED GEAR ---
    for side in (-1, 1):
        sx = side * 0.48 * wide * S
        # Shoulder Joint + Multi-Layer Gundam Pauldron
        add_cyl("ShoulderJoint", (side*0.36*wide*S, 0.02*S, 1.54*S), 0.09*S, 0.18*S, M_FRAME, rot=(0,90,0))
        p_w = (0.32 if heavy else 0.25) * S
        p_h = (0.30 if heavy else 0.24) * S
        add_box("PauldronMain",  (sx, 0.02*S, 1.56*S), (p_w, 0.34*S, p_h), M_PRI, rot=(0, side*16, 0), taper_top=0.76, bevel=0.02*S)
        add_box("PauldronTrim",  (sx + side*0.04*S, 0.02*S, 1.66*S), (p_w*0.85, 0.26*S, 0.07*S), M_ACC, rot=(0, side*16, 0), bevel=0.01*S)
        if cfg.get("spikes") and side == -1:
            for sp in (-1, 0, 1):
                add_cyl("ShoulderSpike", (sx - 0.16*S, sp*0.10*S, 1.58*S), 0.042*S, 0.16*S, M_CHROME, rot=(sp*18, -90, 0), r2=0.006*S, bevel=0.0)
        if cfg.get("wing_binders"):
            # Massive Sazabi / Sinanju Winged Shoulder Binders!
            add_box("WingBinder", (sx + side*0.14*S, -0.06*S, 1.66*S), (0.10*S, 0.56*S, 0.42*S), M_PRI, rot=(-14, side*24, side*10), taper_top=0.68, bevel=0.016*S)
            add_box("BinderGlow", (sx + side*0.19*S, -0.04*S, 1.66*S), (0.03*S, 0.32*S, 0.06*S), M_CORE, rot=(-14, side*24, side*10), bevel=0.005*S)

        # Upper Arm + Elbow + Armored Forearm Gauntlet (combat ready forward pose!)
        ax = side * 0.50 * wide * S
        add_box("UpperArm", (ax, 0.04*S, 1.32*S), (0.15*S, 0.16*S, 0.28*S), M_FRAME, rot=(14, 0, 0), bevel=0.01*S)
        add_cyl("Elbow",    (ax, 0.09*S, 1.17*S), 0.068*S, 0.16*S, M_FRAME, rot=(0,90,0))
        # Forearm angled forward ready to fire/strike
        add_box("Forearm",  (ax, 0.24*S, 1.14*S), (0.18*S, 0.34*S, 0.18*S), M_PRI, rot=(-6, 0, -side*8), taper_top=0.90, bevel=0.014*S)
        add_box("Gauntlet", (ax, 0.42*S, 1.14*S), (0.13*S, 0.12*S, 0.13*S), M_FRAME, bevel=0.01*S)

        # Dual Forearm Blades for Chaser / Boss
        if cfg.get("blades"):
            add_box("HeatBladeBase", (ax + side*0.10*S, 0.34*S, 1.15*S), (0.04*S, 0.28*S, 0.10*S), M_SEC, bevel=0.006*S)
            add_box("HeatBladeEdge", (ax + side*0.11*S, 0.58*S, 1.15*S), (0.025*S, 0.42*S, 0.08*S), M_CORE, taper_top=0.35, bevel=0.004*S)

    # Specialized Left-Arm Heavy Tower Shield (for Shield / Boss)
    if cfg.get("tower_shield"):
        sh_x = -0.66 * wide * S
        add_box("ShieldPlate",  (sh_x, 0.44*S, 1.12*S), (0.12*S, 0.66*S, 1.18*S), M_PRI, rot=(0, 0, 18), taper_top=0.88, bevel=0.02*S)
        add_box("ShieldCore",   (sh_x - 0.05*S, 0.46*S, 1.12*S), (0.07*S, 0.42*S, 0.88*S), M_SEC, rot=(0, 0, 18), bevel=0.014*S)
        add_box("ShieldTrim",   (sh_x - 0.08*S, 0.47*S, 1.38*S), (0.04*S, 0.32*S, 0.08*S), M_ACC, rot=(0, 0, 18), bevel=0.006*S)
        add_box("ShieldViewport",(sh_x - 0.08*S, 0.47*S, 1.24*S), (0.04*S, 0.26*S, 0.055*S), M_VISOR, rot=(0, 0, 18), bevel=0.004*S)

    # Specialized Over-The-Shoulder Twin Siege Cannons (for Carrier / Boss)
    if cfg.get("shoulder_cannons"):
        for side in (-1, 1):
            cx = side * 0.30 * wide * S
            add_box("CannonPod",    (cx, -0.08*S, 1.78*S), (0.22*S, 0.46*S, 0.22*S), M_SEC, rot=(-8, 0, 0), bevel=0.016*S)
            add_cyl("CannonBarrel", (cx,  0.38*S, 1.82*S), 0.068*S, 0.68*S, M_FRAME, rot=(82, 0, 0), r2=0.058*S)
            add_cyl("CannonMuzzle", (cx,  0.72*S, 1.86*S), 0.082*S, 0.10*S, M_ACC,   rot=(82, 0, 0))

    # Specialized Integrated Arm Rifle (for Gunner)
    if cfg.get("arm_rifle"):
        rx = 0.50 * wide * S
        add_box("ArmRifleBody",   (rx, 0.58*S, 1.16*S), (0.12*S, 0.56*S, 0.16*S), M_SEC, bevel=0.01*S)
        add_cyl("ArmRifleBarrel", (rx, 0.96*S, 1.18*S), 0.036*S, 0.44*S, M_CHROME, rot=(90,0,0))
        add_box("ArmRifleGlow",   (rx, 0.68*S, 1.24*S), (0.05*S, 0.24*S, 0.04*S), M_VISOR, bevel=0.004*S)

    # --- 6. DORSAL VERNIER THRUSTER BACKPACK & WING BOOSTERS ---
    add_box("BackpackMain", (0, -0.28*S, 1.48*S), (0.48*wide*S, 0.24*S, 0.42*S), M_SEC, taper_top=0.88, bevel=0.018*S)
    for side in (-1, 1):
        # Twin Glowing Vernier Bell Nozzles
        add_cyl("VernierBell", (side*0.15*wide*S, -0.36*S, 1.24*S), 0.085*S, 0.18*S, M_FRAME, rot=(24, side*8, 0), r2=0.048*S)
        add_cyl("VernierGlow", (side*0.15*wide*S, -0.38*S, 1.19*S), 0.055*S, 0.04*S, M_CORE,  rot=(24, side*8, 0))
        # Optional Swept Freedom-Style Aero Wings (Player / Dasher / Boss)
        if cfg.get("aero_wings"):
            add_box("AeroWingUpper", (side*0.46*S, -0.36*S, 1.66*S), (0.64*S, 0.06*S, 0.16*S), M_PRI, rot=(-16, -side*26, -side*22), taper_top=0.55, bevel=0.01*S)
            add_box("AeroWingTrim",  (side*0.42*S, -0.39*S, 1.64*S), (0.48*S, 0.04*S, 0.06*S), M_ACC, rot=(-16, -side*26, -side*22), bevel=0.006*S)
            add_box("AeroWingLower", (side*0.38*S, -0.34*S, 1.44*S), (0.48*S, 0.05*S, 0.12*S), M_SEC, rot=(-12, side*16, -side*18), taper_top=0.60, bevel=0.008*S)
        if cfg.get("fuel_tanks"):
            # Sazabi / Sinanju Propellant Tanks!
            add_cyl("PropTank", (side*0.24*wide*S, -0.52*S, 1.32*S), 0.095*S, 0.68*S, M_PRI, rot=(36, side*12, 0))

def build_funnel_drone():
    """Gundam Nu-Style Orbital Fin-Funnel Bit Drone."""
    M_FRAME = make_mat("GunmetalFrame", (0.14, 0.16, 0.19), metallic=0.82, roughness=0.34)
    M_PRI   = make_mat("ArmorPrimary",  (0.86, 0.89, 0.92), metallic=0.35, roughness=0.32)
    M_SEC   = make_mat("ArmorSecondary",(0.18, 0.34, 0.38), metallic=0.52, roughness=0.35)
    M_ACC   = make_mat("ArmorAccent",   (0.95, 0.68, 0.18), metallic=0.68, roughness=0.25)
    M_GLOW  = make_mat("GlowVisor",     (0.16, 0.96, 0.64), metallic=0.10, roughness=0.15, emission=(0.16, 0.96, 0.64), emit_strength=4.5)

    cz = 0.85
    add_cyl("CoreHub",     (0, 0, cz), 0.32, 0.36, M_FRAME, segs=8)
    add_box("TopCap",      (0, 0, cz + 0.22), (0.48, 0.48, 0.14), M_PRI, taper_top=0.65, bevel=0.018)
    add_box("SensorEye",   (0, 0.30, cz), (0.22, 0.08, 0.12), M_GLOW, bevel=0.008)
    add_cyl("HaloRing",    (0, 0, cz - 0.18), 0.46, 0.06, M_ACC, segs=16)
    for i in range(4):
        ang = math.radians(i * 90 + 45)
        fx, fy = math.sin(ang) * 0.56, math.cos(ang) * 0.56
        add_box(f"FunnelWing_{i}", (fx, fy, cz + 0.06), (0.12, 0.38, 0.58), M_PRI, rot=(14, 0, -i*90 - 45), taper_top=0.72, bevel=0.012)
        add_box(f"FunnelTrim_{i}", (fx*1.08, fy*1.08, cz + 0.06), (0.05, 0.22, 0.42), M_SEC, rot=(14, 0, -i*90 - 45), bevel=0.008)
        add_box(f"FunnelGlow_{i}", (fx*0.88, fy*0.88, cz + 0.06), (0.04, 0.12, 0.34), M_GLOW, rot=(14, 0, -i*90 - 45), bevel=0.004)

def build_weapon(kind):
    """Builds Gundam-Grade Hard-Surface Heavy Weapons oriented along +Y (which exports to +Z in Unity)."""
    M_FRAME  = make_mat("GunmetalFrame",  (0.16, 0.18, 0.22), metallic=0.85, roughness=0.30)
    M_CHROME = make_mat("HydraulicChrome",(0.80, 0.84, 0.88), metallic=0.95, roughness=0.18)
    M_BODY   = make_mat("ArmorPrimary",   (0.86, 0.88, 0.90) if kind=="Rivet" else ((0.22,0.52,0.56) if kind=="Arc" else ((0.88,0.42,0.16) if kind=="Saw" else (0.76,0.58,0.18))), metallic=0.45, roughness=0.34)
    M_ACC    = make_mat("ArmorAccent",    (0.95, 0.68, 0.18), metallic=0.68, roughness=0.26)
    glow_col = (0.18, 0.92, 1.0) if kind in ("Rivet", "Arc") else (1.0, 0.45, 0.12)
    M_GLOW   = make_mat("GlowVisor",      glow_col, metallic=0.1, roughness=0.15, emission=glow_col, emit_strength=4.5)

    if kind == "Rivet":
        # Heavy Beam-Rivet Assault Rail-Rifle
        add_box("Receiver",    (0, 0.05, 0.02), (0.24, 0.62, 0.24), M_BODY, taper_top=0.88, bevel=0.016)
        add_box("UpperShroud", (0, 0.38, 0.08), (0.18, 0.56, 0.11), M_FRAME, bevel=0.012)
        add_cyl("MainBarrel",  (0, 0.62, 0.04), 0.048, 0.52, M_CHROME, rot=(90,0,0))
        add_cyl("MuzzleBrake", (0, 0.88, 0.04), 0.072, 0.14, M_FRAME, rot=(90,0,0))
        add_box("EnergyCell",  (0, 0.16, -0.14), (0.18, 0.24, 0.16), M_ACC, bevel=0.012)
        add_box("HoloScope",   (0, 0.08, 0.20), (0.11, 0.26, 0.11), M_FRAME, bevel=0.01)
        add_box("ScopeLens",   (0, 0.21, 0.20), (0.08, 0.03, 0.07), M_GLOW, bevel=0.004)
        for side in (-1, 1):
            add_box("RailGlow", (side*0.11, 0.36, 0.04), (0.03, 0.38, 0.045), M_GLOW, bevel=0.004)
    elif kind == "Saw":
        # High-Frequency Plasma Saw Launcher
        add_box("MotorCore",   (0, -0.02, 0.02), (0.36, 0.52, 0.28), M_BODY, taper_top=0.86, bevel=0.018)
        for side in (-1, 1):
            add_box("ForkRail", (side*0.18, 0.38, 0.03), (0.09, 0.56, 0.14), M_FRAME, bevel=0.012)
            add_box("CoilGlow", (side*0.21, 0.32, 0.03), (0.04, 0.36, 0.05), M_GLOW, bevel=0.004)
        add_box("TopGuard",    (0, 0.10, 0.18), (0.28, 0.36, 0.07), M_ACC, bevel=0.01)
        add_cyl("SpinHub",     (0, 0.58, 0.03), 0.11, 0.14, M_CHROME)
    elif kind == "Arc":
        # Twin-Prong Tesla Rail-Cannon
        add_box("TeslaBase",   (0, -0.04, 0.0), (0.34, 0.52, 0.28), M_BODY, taper_top=0.88, bevel=0.018)
        add_cyl("Capacitor",   (0, -0.08, 0.18), 0.13, 0.22, M_GLOW)
        for i in range(4):
            add_cyl(f"Coil_{i}", (0, 0.18 + i*0.12, 0.02), 0.16, 0.05, M_ACC if i%2==0 else M_GLOW, rot=(90,0,0))
        for side in (-1, 1):
            add_box("Prong",   (side*0.17, 0.58, 0.02), (0.07, 0.52, 0.11), M_CHROME, rot=(0,0,-side*10), bevel=0.01)
            add_box("ProngTip",(side*0.14, 0.84, 0.02), (0.05, 0.10, 0.07), M_GLOW, bevel=0.005)
    else: # Grenade
        # 6-Chamber Heavy Rotary Siege Launcher
        add_box("LauncherFrame",(0, -0.08, 0.06), (0.34, 0.44, 0.28), M_BODY, bevel=0.018)
        add_cyl("RotaryDrum",   (0, 0.12, -0.06), 0.22, 0.34, M_FRAME, rot=(90,0,0), segs=12)
        for i in range(6):
            a = math.radians(i * 60)
            add_cyl(f"Chamber_{i}", (math.cos(a)*0.12, 0.12, -0.06 + math.sin(a)*0.12), 0.06, 0.36, M_ACC, rot=(90,0,0), segs=10)
        add_cyl("SiegeBarrel",  (0, 0.54, 0.06), 0.12, 0.56, M_CHROME, rot=(90,0,0))
        add_cyl("MuzzleRing",   (0, 0.82, 0.06), 0.16, 0.11, M_ACC, rot=(90,0,0))
        add_box("LaserPod",     (0.18, 0.36, 0.14), (0.08, 0.24, 0.08), M_FRAME, bevel=0.008)
        add_box("LaserEye",     (0.18, 0.48, 0.14), (0.05, 0.03, 0.05), M_GLOW, bevel=0.004)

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

# ==================== 1. EXPORT ALL 9 GUNDAM-GRADE MECHS & PLAYER ====================
MECH_CONFIGS = [
    ("Gundam_Player", {
        "pri": (0.91, 0.93, 0.96), "sec": (0.14, 0.26, 0.46), "acc": (0.96, 0.72, 0.16),
        "glow": (0.14, 0.94, 1.0), "core": (0.16, 0.92, 1.0),
        "scale": 0.92, "vfin": True, "aero_wings": True
    }),
    ("Gundam_Chaser", {
        "pri": (0.76, 0.22, 0.18), "sec": (0.20, 0.22, 0.26), "acc": (0.94, 0.58, 0.16),
        "glow": (1.0, 0.22, 0.16), "core": (1.0, 0.46, 0.12),
        "scale": 1.02, "mono_eye": True, "spikes": True, "blades": True
    }),
    ("Gundam_Gunner", {
        "pri": (0.34, 0.44, 0.36), "sec": (0.20, 0.24, 0.26), "acc": (0.92, 0.68, 0.20),
        "glow": (1.0, 0.74, 0.16), "core": (1.0, 0.65, 0.14),
        "scale": 1.06, "antenna": True, "arm_rifle": True
    }),
    ("Gundam_Shield", {
        "pri": (0.26, 0.34, 0.48), "sec": (0.18, 0.20, 0.24), "acc": (0.94, 0.72, 0.20),
        "glow": (1.0, 0.62, 0.14), "core": (0.18, 0.88, 1.0),
        "scale": 1.12, "heavy": True, "tower_shield": True, "vfin": True
    }),
    ("Gundam_Carrier", {
        "pri": (0.82, 0.36, 0.16), "sec": (0.22, 0.24, 0.28), "acc": (0.96, 0.76, 0.22),
        "glow": (1.0, 0.48, 0.12), "core": (1.0, 0.38, 0.10),
        "scale": 1.14, "heavy": True, "shoulder_cannons": True, "antenna": True
    }),
    ("Gundam_Dasher", {
        "pri": (0.22, 0.42, 0.78), "sec": (0.16, 0.18, 0.24), "acc": (0.94, 0.76, 0.22),
        "glow": (0.18, 0.94, 1.0), "core": (0.18, 0.94, 1.0),
        "scale": 0.98, "vfin": True, "aero_wings": True, "blades": True
    }),
    ("Gundam_BossHeavy", {
        "pri": (0.78, 0.14, 0.14), "sec": (0.16, 0.16, 0.20), "acc": (0.98, 0.76, 0.20),
        "glow": (1.0, 0.20, 0.12), "core": (1.0, 0.52, 0.10),
        "scale": 1.52, "heavy": True, "vfin": True, "wing_binders": True, "shoulder_cannons": True, "fuel_tanks": True, "blades": True
    }),
    ("Gundam_BossShunter", {
        "pri": (0.18, 0.22, 0.30), "sec": (0.12, 0.14, 0.18), "acc": (0.98, 0.74, 0.18),
        "glow": (0.16, 0.94, 1.0), "core": (1.0, 0.42, 0.12),
        "scale": 1.60, "heavy": True, "vfin": True, "wing_binders": True, "tower_shield": True, "fuel_tanks": True, "aero_wings": True
    }),
]

for name, cfg in MECH_CONFIGS:
    clear_scene()
    build_gundam_biped(cfg)
    export_fbx(os.path.join(MECH_DIR, f"{name}.fbx"))

clear_scene()
build_funnel_drone()
export_fbx(os.path.join(MECH_DIR, "Gundam_Repair.fbx"))

for w in ("Rivet", "Saw", "Arc", "Grenade"):
    clear_scene()
    build_weapon(w)
    export_fbx(os.path.join(WEAP_DIR, f"Weapon_{w}.fbx"))

# ==================== 2. RENDER STUDIO CONTACT SHEET PREVIEW FOR VISUAL VERIFICATION ====================
clear_scene()
showcase = [
    ("Gundam_Player",    -4.8, 0.0),
    ("Gundam_Chaser",    -2.6, 0.0),
    ("Gundam_Gunner",    -0.5, 0.0),
    ("Gundam_Shield",     1.8, 0.0),
    ("Gundam_Carrier",    4.2, 0.0),
    ("Gundam_BossHeavy",  7.4, 0.0),
]
for name, x, y in showcase:
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(MECH_DIR, f"{name}.fbx"))
    for o in set(bpy.context.scene.objects) - before:
        o.location.x += x
        o.location.y += y
        o.rotation_euler.z += math.radians(-22)

# Studio floor & 3-point warm sunlight
bpy.ops.mesh.primitive_plane_add(size=40, location=(1.5, 0, 0))
floor_obj = bpy.context.active_object
floor_obj.data.materials.append(make_mat("StudioFloor", (0.28, 0.30, 0.34), metallic=0.1, roughness=0.7))

sun_data = bpy.data.lights.new("Sun", type='SUN')
sun_data.energy = 4.2
sun_data.color = (1.0, 0.92, 0.80)
sun_obj = bpy.data.objects.new("Sun", sun_data)
bpy.context.collection.objects.link(sun_obj)
sun_obj.rotation_euler = (math.radians(48), math.radians(15), math.radians(-35))

fill_data = bpy.data.lights.new("Fill", type='AREA')
fill_data.energy = 180.0
fill_data.size = 10.0
fill_data.color = (0.72, 0.84, 1.0)
fill_obj = bpy.data.objects.new("Fill", fill_data)
bpy.context.collection.objects.link(fill_obj)
fill_obj.location = (-8, 8, 6)
fill_obj.rotation_euler = (math.radians(60), 0, math.radians(-135))

cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 42
cam_obj = bpy.data.objects.new("Cam", cam_data)
bpy.context.collection.objects.link(cam_obj)
cam_obj.location = (1.4, 11.2, 4.6)
direction = Vector((1.4, 0.0, 1.35)) - cam_obj.location
cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
bpy.context.scene.camera = cam_obj

scene = bpy.context.scene
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 1440
scene.render.resolution_y = 640
scene.render.filepath = PREVIEW_PNG
bpy.ops.render.render(write_still=True)
print("PREVIEW RENDERED:", PREVIEW_PNG)
