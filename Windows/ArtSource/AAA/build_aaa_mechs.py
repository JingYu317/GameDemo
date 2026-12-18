"""
Rebuild combat enemy shells (CrawlerShell.fbx, DasherShell.fbx, PatrolCrawler.fbx)
as high-detail beveled industrial combat mechs in Blender 5.2.5 LTS.
"""
import math
import os
import bpy
import bmesh

MACHINES_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\Machines"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, rgba, metallic=0.55, roughness=0.42, emission=None):
    m = bpy.data.materials.new(name=name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission is not None:
            if "Emission Color" in bsdf.inputs:
                bsdf.inputs["Emission Color"].default_value = emission
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = 3.2
    return m


def add_beveled_box(name, loc, scale, rot=(0, 0, 0), mat=None, bevel=0.035):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if mat:
        obj.data.materials.append(mat)
    return obj


def add_cyl(name, loc, radius, depth, rot=(0, 0, 0), segs=18, mat=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=segs, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    if mat:
        obj.data.materials.append(mat)
    return obj


def export_fbx(filename):
    path = os.path.join(MACHINES_DIR, filename)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
    )
    print(f"Exported {path} ({os.path.getsize(path)//1024} KB)")


def build_patrol_crawler():
    clear_scene()
    steel = make_mat("MechSteel", (0.20, 0.24, 0.27, 1.0), 0.72, 0.36)
    teal = make_mat("MechTeal", (0.16, 0.38, 0.38, 1.0), 0.45, 0.42)
    amber = make_mat("MechAmber", (0.88, 0.56, 0.14, 1.0), 0.35, 0.38)
    rubber = make_mat("MechRubber", (0.09, 0.10, 0.11, 1.0), 0.1, 0.75)
    visor = make_mat("MechVisor", (1.0, 0.24, 0.10, 1.0), 0.2, 0.2, (1.0, 0.28, 0.08, 1.0))

    # Armored chassis core + sloped front glacis
    add_beveled_box("ChassisCore", (0, 0, 0.48), (0.82, 0.94, 0.42), mat=steel, bevel=0.04)
    add_beveled_box("FrontGlacis", (0, -0.46, 0.44), (0.72, 0.32, 0.34), rot=(0.35, 0, 0), mat=teal, bevel=0.03)
    add_beveled_box("TurretHead", (0, 0.02, 0.84), (0.64, 0.66, 0.32), mat=teal, bevel=0.04)
    # Glowing crimson optical sensor visor
    add_beveled_box("SensorVisor", (0, -0.32, 0.85), (0.44, 0.09, 0.12), mat=visor, bevel=0.015)
    # Side heavy armored track pods + bogie wheels
    for side in (-1, 1):
        sx = side * 0.50
        add_beveled_box(f"TrackPod_{side}", (sx, 0, 0.28), (0.24, 1.12, 0.36), mat=rubber, bevel=0.05)
        add_beveled_box(f"TrackFender_{side}", (sx, 0, 0.50), (0.28, 1.06, 0.09), mat=amber, bevel=0.02)
        for wy in (-0.36, 0.0, 0.36):
            add_cyl(f"Wheel_{side}_{wy}", (sx + side * 0.08, wy, 0.24), 0.16, 0.12, rot=(0, math.pi / 2, 0), mat=steel)
        # Dual exhaust stacks + cooling fins
        add_cyl(f"Exhaust_{side}", (side * 0.26, 0.42, 0.84), 0.055, 0.46, rot=(-0.22, 0, 0), mat=steel)
        # Shoulder reactive armor plates
        add_beveled_box(f"ShoulderPlate_{side}", (side * 0.40, 0.04, 0.80), (0.14, 0.52, 0.26), rot=(0, side * 0.2, 0), mat=amber, bevel=0.02)
    # Rear heat vent grille
    for vz in (0.68, 0.78, 0.88):
        add_beveled_box(f"Vent_{vz}", (0, 0.38, vz), (0.42, 0.08, 0.04), mat=visor, bevel=0.008)

    export_fbx("PatrolCrawler.fbx")


def build_armored_shell(filename, aggressive=False):
    clear_scene()
    amber = make_mat("ShellAmber", (0.94, 0.62, 0.15, 1.0) if not aggressive else (0.86, 0.26, 0.14, 1.0), 0.48, 0.34)
    steel = make_mat("ShellSteel", (0.24, 0.28, 0.31, 1.0), 0.78, 0.32)
    glow = make_mat("ShellGlow", (1.0, 0.42, 0.12, 1.0), 0.2, 0.2, (1.0, 0.45, 0.12, 1.0))

    # Heavy multi-plate reactive armor carapace (sits over PatrolCrawler)
    add_beveled_box("TopCarapace", (0, 0.04, 1.06), (0.74, 0.72, 0.14), mat=amber, bevel=0.03)
    add_beveled_box("FrontBrow", (0, -0.34, 0.99), (0.68, 0.20, 0.16), rot=(0.45, 0, 0), mat=steel, bevel=0.025)
    for side in (-1, 1):
        add_beveled_box(f"SideReactive_{side}", (side * 0.46, 0.0, 0.72), (0.16, 0.78, 0.34), rot=(0, side * 0.18, 0), mat=amber, bevel=0.025)
        add_beveled_box(f"BoltRib_{side}", (side * 0.52, -0.18, 0.76), (0.08, 0.16, 0.22), mat=steel, bevel=0.015)
        add_beveled_box(f"BoltRibB_{side}", (side * 0.52, 0.18, 0.76), (0.08, 0.16, 0.22), mat=steel, bevel=0.015)
        if aggressive:
            # Swept predator blades/fins for DasherShell
            add_beveled_box(f"Fin_{side}", (side * 0.38, 0.26, 1.16), (0.07, 0.42, 0.24), rot=(-0.45, side * 0.22, 0), mat=amber, bevel=0.012)
    add_beveled_box("CoreVent", (0, 0.34, 1.08), (0.36, 0.10, 0.06), mat=glow, bevel=0.01)

    export_fbx(filename)


def main():
    build_patrol_crawler()
    build_armored_shell("CrawlerShell.fbx", aggressive=False)
    build_armored_shell("DasherShell.fbx", aggressive=True)
    print("ALL HIGH-DETAIL MECH ENEMIES BUILT!")


if __name__ == "__main__":
    main()
