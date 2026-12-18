"""渲染装备台武器资产为预览图，用于对比精修前后。

用法：
    blender --background --python render_weapons.py -- <输出目录> [资产名...]

复用 build_machine_set 的构建函数和材质，看到的就是导出 FBX 的同一份几何。
"""
from math import radians, sin, cos, tan, atan
from pathlib import Path
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_machine_set as kit

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = Path(argv[0] if argv else ".").resolve()
out.mkdir(parents=True, exist_ok=True)
wanted = argv[1:]
print(f"OUTPUT DIR: {out}")

ASSETS = {
    "SawModule": kit.saw,
    "ArcModule": kit.arc,
    "GrenadeModule": kit.grenade,
    "SentinelPod": kit.drone,
    "EmergencyShield": kit.shield,
    "CoolingCore": kit.cooler,
    "ArmorHammer": kit.pulse_hammer,
    "ReturnWinch": kit.reel,
    "OverheadHammer": kit.drop_hammer,
    "ReboundSpindle": kit.rebound,
    "ShockPin": kit.shock,
}


def reset_scene():
    """清空物体但保留材质。

    build_machine_set 在模块导入时创建好全部 Mill_* 材质，
    read_factory_settings 会让这些引用失效，所以只删物体。
    """
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for block in (bpy.data.meshes, bpy.data.lights, bpy.data.cameras):
        for item in list(block):
            if item.users == 0:
                block.remove(item)
    scene = bpy.data.scenes[0]
    kit.collection = bpy.data.collections.new("PreviewParts")
    scene.collection.children.link(kit.collection)
    return scene


def setup_render(scene):
    scene.unit_settings.system = "METRIC"
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1000
    scene.render.resolution_y = 800
    scene.render.image_settings.file_format = "PNG"
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (.055, .062, .068, 1)
    bg.inputs[1].default_value = 1.0
    scene.world = world


def add_lights(scene):
    key = bpy.data.lights.new("Key", "SUN")
    key.energy = 3.6
    key.angle = radians(12)
    key_obj = bpy.data.objects.new("Key", key)
    key_obj.rotation_euler = (radians(52), radians(8), radians(-38))
    scene.collection.objects.link(key_obj)

    rim = bpy.data.lights.new("Rim", "SUN")
    rim.energy = 1.5
    rim.color = (.62, .82, .92)
    rim_obj = bpy.data.objects.new("Rim", rim)
    rim_obj.rotation_euler = (radians(64), 0, radians(148))
    scene.collection.objects.link(rim_obj)


def add_ground(scene):
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
    ground = bpy.context.object
    mat = bpy.data.materials.new("PreviewGround")
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (.045, .05, .054, 1)
    bsdf.inputs["Roughness"].default_value = .85
    ground.data.materials.append(mat)


def frame_camera(scene, objects, yaw_deg, pitch_deg=18, margin=1.35):
    pts = []
    for obj in objects:
        for corner in obj.bound_box:
            pts.append(obj.matrix_world @ Vector(corner))
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    center = (lo + hi) * .5
    radius = (hi - lo).length * .5

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.lens = 62
    cam_data.sensor_width = 36
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    yaw, pitch = radians(yaw_deg), radians(pitch_deg)
    direction = Vector((sin(yaw) * cos(pitch), -cos(yaw) * cos(pitch), sin(pitch)))
    fov = 2 * atan(18 / cam_data.lens)
    distance = radius * margin / tan(fov / 2)
    cam.location = center + direction * distance
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    return cam


for name, builder in ASSETS.items():
    if wanted and name not in wanted:
        continue
    scene = reset_scene()
    setup_render(scene)
    add_lights(scene)
    add_ground(scene)

    before = set(bpy.data.objects)
    builder()
    objs = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]

    tris = 0
    for o in objs:
        o.data.calc_loop_triangles()
        tris += len(o.data.loop_triangles)

    for tag, yaw in (("front", 32), ("back", 212)):
        cam = frame_camera(scene, objs, yaw)
        scene.render.filepath = str(out / f"{name}_{tag}.png")
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(cam, do_unlink=True)

    print(f"RENDERED {name}: {tris} triangles, {len(objs)} objects")
