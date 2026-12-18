import bpy
import bmesh
import math
import os
import random

OUT_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\VFX\Meshes"
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def export_fbx(obj, name):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    # Add UVs via smart/cylindrical projection so BossSkillArt scrolling veins work cleanly
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=66.0, island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.shade_smooth()
    path = os.path.join(OUT_DIR, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,
        object_types={'MESH'},
        mesh_smooth_type='FACE',
    )
    print(f"Exported {path}")


def join_objects(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    return obj


# 1. Player Rivet Rail-Slug (finned tungsten warhead + flared plasma tail, pointing along +Y in Blender -> +Z in Unity)
def make_player_rivet_slug():
    clear_scene()
    parts = []
    # Nose cone pointing +Y
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.14, radius2=0.02, depth=0.42, location=(0, 0.25, 0), rotation=(-math.pi/2, 0, 0))
    parts.append(bpy.context.active_object)
    # Armored body cylinder
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.12, depth=0.36, location=(0, -0.08, 0), rotation=(math.pi/2, 0, 0))
    parts.append(bpy.context.active_object)
    # 4 stabilizer fins
    for i in range(4):
        ang = i * math.pi / 2 + math.pi / 4
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(math.cos(ang)*0.14, -0.18, math.sin(ang)*0.14))
        fin = bpy.context.active_object
        fin.scale = (0.03, 0.26, 0.14)
        fin.rotation_euler = (0, ang, 0)
        parts.append(fin)
    export_fbx(join_objects(parts, "VfxMesh_PlayerRivetSlug"), "VfxMesh_PlayerRivetSlug")


# 2. Player Arc Bolt (jagged high-voltage spearhead with dual helical coils)
def make_player_arc_bolt():
    clear_scene()
    parts = []
    # Jagged 4-segment lightning spear along +Y
    pts = [(0, -0.35, 0), (0.06, -0.10, 0.04), (-0.05, 0.15, -0.04), (0, 0.45, 0)]
    for i in range(len(pts)-1):
        a, b = pts[i], pts[i+1]
        mid = tuple((a[k]+b[k])*0.5 for k in range(3))
        dx, dy, dz = b[0]-a[0], b[1]-a[1], b[2]-a[2]
        L = math.sqrt(dx*dx + dy*dy + dz*dz)
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.09 if i < 2 else 0.05, depth=L, location=mid)
        seg = bpy.context.active_object
        seg.rotation_euler = (math.pi/2, 0, -math.atan2(dx, dy))
        parts.append(seg)
    # 2 tilted arc rings
    for y_off in (-0.12, 0.14):
        bpy.ops.mesh.primitive_torus_add(major_radius=0.18, minor_radius=0.035, major_segments=12, minor_segments=6, location=(0, y_off, 0), rotation=(math.pi/2 + 0.35, 0, y_off*4))
        parts.append(bpy.context.active_object)
    export_fbx(join_objects(parts, "VfxMesh_PlayerArcBolt"), "VfxMesh_PlayerArcBolt")


# 3. Player Magnetic Flux Orb (faceted octa-core + 2 crossed magnetic rings)
def make_player_mag_orb():
    clear_scene()
    parts = []
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.18, location=(0, 0, 0))
    parts.append(bpy.context.active_object)
    for rot in ((0.6, 0.4, 0), (-0.6, -0.4, 1.1)):
        bpy.ops.mesh.primitive_torus_add(major_radius=0.28, minor_radius=0.04, major_segments=16, minor_segments=6, rotation=rot)
        parts.append(bpy.context.active_object)
    export_fbx(join_objects(parts, "VfxMesh_PlayerMagOrb"), "VfxMesh_PlayerMagOrb")


# 4. Forklift Heavy Autocannon Shell (wide armored tracer shell + plasma shroud)
def make_forklift_shell():
    clear_scene()
    parts = []
    bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.20, radius2=0.03, depth=0.55, location=(0, 0.28, 0), rotation=(-math.pi/2, 0, 0))
    parts.append(bpy.context.active_object)
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.16, depth=0.40, location=(0, -0.12, 0), rotation=(math.pi/2, 0, 0))
    parts.append(bpy.context.active_object)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.22, minor_radius=0.045, major_segments=14, minor_segments=6, location=(0, -0.10, 0), rotation=(math.pi/2, 0, 0))
    parts.append(bpy.context.active_object)
    export_fbx(join_objects(parts, "VfxMesh_ForkliftShell"), "VfxMesh_ForkliftShell")


# 5. School 0 (Molten Forge): Jagged Volcanic Caldera Crown (horizontal ring of angled obsidian-lava fangs)
def make_molten_fissure_crown():
    clear_scene()
    parts = []
    n = 12
    for i in range(n):
        a = i * (2 * math.pi / n)
        r = 1.65 + (i % 2) * 0.35
        h = 1.4 + (i % 3) * 0.55
        bpy.ops.mesh.primitive_cone_add(
            vertices=5,
            radius1=0.38,
            radius2=0.04,
            depth=h,
            location=(math.cos(a)*r, math.sin(a)*r, h*0.42),
            rotation=(math.sin(a)*0.42, -math.cos(a)*0.42, a)
        )
        parts.append(bpy.context.active_object)
    export_fbx(join_objects(parts, "VfxMesh_MoltenFissureCrown"), "VfxMesh_MoltenFissureCrown")


# 6. School 1 (High-Voltage Arc): 6-Pillar Interlocking Tesla Coil Cage
def make_tesla_coil_cage():
    clear_scene()
    parts = []
    n = 6
    for i in range(n):
        a = i * (2 * math.pi / n)
        r = 1.8
        # Vertical jagged lightning pylon
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.12, depth=3.6, location=(math.cos(a)*r, math.sin(a)*r, 1.8))
        parts.append(bpy.context.active_object)
        # Diagonal arc bar linking to next pylon
        na = ((i + 1) % n) * (2 * math.pi / n)
        mx = (math.cos(a) + math.cos(na)) * r * 0.5
        my = (math.sin(a) + math.sin(na)) * r * 0.5
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.08, depth=2.1, location=(mx, my, 1.2 + (i % 2)*1.1), rotation=(math.pi/2, 0.38, a + math.pi/6))
        parts.append(bpy.context.active_object)
    export_fbx(join_objects(parts, "VfxMesh_TeslaCoilCage"), "VfxMesh_TeslaCoilCage")


# 7. School 2 (Cryo Coolant): 8-Pointed Horizontal Razor Frost Starburst
def make_cryo_glacier_star():
    clear_scene()
    parts = []
    n = 8
    for i in range(n):
        a = i * (2 * math.pi / n)
        length = 2.6 if i % 2 == 0 else 1.75
        bpy.ops.mesh.primitive_cone_add(
            vertices=4,
            radius1=0.34 if i % 2 == 0 else 0.24,
            radius2=0.02,
            depth=length,
            location=(math.cos(a)*(length*0.5), math.sin(a)*(length*0.5), 0.35),
            rotation=(0, math.pi/2, a)
        )
        parts.append(bpy.context.active_object)
    # Central faceted ice prism
    bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.65, radius2=0.05, depth=1.6, location=(0, 0, 0.8))
    parts.append(bpy.context.active_object)
    export_fbx(join_objects(parts, "VfxMesh_CryoGlacierStar"), "VfxMesh_CryoGlacierStar")


# 8. School 3 (Caustic Acid): Erupting Corrosive Geyser Plume + Floating Acid Droplets
def make_acid_geyser_plume():
    clear_scene()
    parts = []
    # Flared boiling splash crown
    n = 10
    for i in range(n):
        a = i * (2 * math.pi / n)
        r = 1.25
        bpy.ops.mesh.primitive_cone_add(
            vertices=7,
            radius1=0.42,
            radius2=0.14,
            depth=2.1,
            location=(math.cos(a)*r, math.sin(a)*r, 0.95),
            rotation=(-math.sin(a)*0.55, math.cos(a)*0.55, a)
        )
        parts.append(bpy.context.active_object)
        # Hovering toxic orb droplets
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.22 + (i % 3)*0.08, location=(math.cos(a)*1.9, math.sin(a)*1.9, 1.8 + (i % 2)*0.7))
        parts.append(bpy.context.active_object)
    export_fbx(join_objects(parts, "VfxMesh_AcidGeyserPlume"), "VfxMesh_AcidGeyserPlume")


# 9. School 4 (Superheated Steam): 3-Tier Industrial Turbine Cyclone Funnel
def make_steam_turbine_vortex():
    clear_scene()
    parts = []
    for tier in range(3):
        z = 0.55 + tier * 1.15
        rad = 1.15 + tier * 0.65
        blades = 6
        for b in range(blades):
            a = b * (2 * math.pi / blades) + tier * 0.45
            bpy.ops.mesh.primitive_cube_add(size=1.0, location=(math.cos(a)*rad, math.sin(a)*rad, z))
            bl = bpy.context.active_object
            bl.scale = (0.14, 1.05 + tier*0.25, 0.42)
            bl.rotation_euler = (0.28, 0.18, a)
            parts.append(bl)
    export_fbx(join_objects(parts, "VfxMesh_SteamTurbineVortex"), "VfxMesh_SteamTurbineVortex")


# 10. School 5 (Magnetic Gravity): Singularity Core + Orbiting Debris Shards
def make_gravity_blackhole():
    clear_scene()
    parts = []
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.85, location=(0, 0, 1.6))
    parts.append(bpy.context.active_object)
    # 12 orbiting faceted asteroid/scrap shards in tilted orbits
    for i in range(12):
        a = i * (2 * math.pi / 12)
        r = 1.9 + (i % 3) * 0.45
        z = 1.6 + math.sin(a * 2) * 0.85
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.22 + (i % 2)*0.12, location=(math.cos(a)*r, math.sin(a)*r, z))
        sh = bpy.context.active_object
        sh.scale = (1.4, 0.6, 0.9)
        sh.rotation_euler = (a, a*0.5, i)
        parts.append(sh)
    export_fbx(join_objects(parts, "VfxMesh_GravityBlackHole"), "VfxMesh_GravityBlackHole")


# 11. School 6 (Hydraulic Gold-Flame): Octagonal Seismic Anvil Shockwave Stamp
def make_hydraulic_piston_ring():
    clear_scene()
    parts = []
    n = 8
    for i in range(n):
        a = i * (2 * math.pi / n)
        r = 2.0
        # Heavy bevelled anvil block slab around perimeter
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(math.cos(a)*r, math.sin(a)*r, 0.35))
        slab = bpy.context.active_object
        slab.scale = (0.48, 1.25, 0.55)
        slab.rotation_euler = (0, 0.32, a)
        parts.append(slab)
    # Inner piston stamp ring
    bpy.ops.mesh.primitive_torus_add(major_radius=1.1, minor_radius=0.14, major_segments=8, minor_segments=6, location=(0, 0, 0.22))
    parts.append(bpy.context.active_object)
    export_fbx(join_objects(parts, "VfxMesh_HydraulicPistonRing"), "VfxMesh_HydraulicPistonRing")


# 12. School 7 (Crimson Overdrive): Fractured Reactor Core + Radiating Plasma Blades
def make_crimson_reactor_core():
    clear_scene()
    parts = []
    # Fractured core sphere
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.95, location=(0, 0, 1.35))
    parts.append(bpy.context.active_object)
    # 6 sweeping horizontal + diagonal crimson energy fins
    for i in range(6):
        a = i * (2 * math.pi / 6)
        bpy.ops.mesh.primitive_cone_add(
            vertices=4,
            radius1=0.45,
            radius2=0.02,
            depth=2.8,
            location=(math.cos(a)*1.4, math.sin(a)*1.4, 1.35),
            rotation=(0, math.pi/2 - 0.25, a)
        )
        parts.append(bpy.context.active_object)
    export_fbx(join_objects(parts, "VfxMesh_CrimsonReactorCore"), "VfxMesh_CrimsonReactorCore")


if __name__ == "__main__":
    make_player_rivet_slug()
    make_player_arc_bolt()
    make_player_mag_orb()
    make_forklift_shell()
    make_molten_fissure_crown()
    make_tesla_coil_cage()
    make_cryo_glacier_star()
    make_acid_geyser_plume()
    make_steam_turbine_vortex()
    make_gravity_blackhole()
    make_hydraulic_piston_ring()
    make_crimson_reactor_core()
    print("ALL 12 UNIQUE VFX MESHES GENERATED SUCCESSFULLY!")
