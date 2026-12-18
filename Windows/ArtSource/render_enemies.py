"""渲染 ArtSource 里的敌机资产为预览图，用于对比精修前后。

用法：
    blender --background --python render_enemies.py -- <输出目录> [资产名...]

依赖 build_factory_refit.py 已构建出 FactoryMachines.blend；这里直接按同一套
构建函数重新生成网格并渲染，保证看到的就是导出 FBX 的同一份几何。
"""
from math import radians
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_machine_set as kit
import build_factory_refit as refit

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = Path(argv[0] if argv else ".").resolve()
out.mkdir(parents=True, exist_ok=True)
wanted = argv[1:]
print(f"OUTPUT DIR: {out}")

ASSETS = {
    "CableHound": (refit.hound, refit.hound_head, (0, .63, .62), 25),
    "KilnCrawler": (refit.crawler, refit.kiln_mouth, (0, .91, .66), 17),
    "ArcSpider": (refit.spider, refit.spider_array, (0, 1.07, .39), 32),
    "ClampWalker": (refit.grabber, refit.grapple, (0, .73, .58), -28),
}


def reset_scene():
    """清空物体但保留材质。

    build_machine_set 在模块导入时就创建好了全部 Mill_* 材质，而
    read_factory_settings 会清空 bpy.data 让这些引用失效。所以这里只删物体，
    不重置整个文件。
    """
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)
    for light in list(bpy.data.lights):
        if light.users == 0:
            bpy.data.lights.remove(light)
    for cam in list(bpy.data.cameras):
        if cam.users == 0:
            bpy.data.cameras.remove(cam)
    scene = bpy.data.scenes[0]
    # part() 用模块级 collection 挂物体，这里给一个有效集合。
    kit.collection = bpy.data.collections.new("PreviewParts")
    scene.collection.children.link(kit.collection)
    return scene
    scene.unit_settings.system = "METRIC"
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.film_transparent = False
    scene.render.resolution_x = 1100
    scene.render.resolution_y = 900
    scene.render.image_settings.file_format = "PNG"
    # 中性灰背景，便于看清材质分色
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (.055, .062, .068, 1)
    bg.inputs[1].default_value = 1.0
    scene.world = world
    return scene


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
    bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, 0))
    ground = bpy.context.object
    mat = bpy.data.materials.new("PreviewGround")
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (.045, .05, .054, 1)
    bsdf.inputs["Roughness"].default_value = .85
    ground.data.materials.append(mat)
    return ground


def frame_camera(scene, objects, yaw_deg, pitch_deg=14, margin=1.7):
    """把相机对准一组物体的包围盒。"""
    from mathutils import Vector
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
    direction = Vector((__import__("math").sin(yaw) * __import__("math").cos(pitch),
                        -__import__("math").cos(yaw) * __import__("math").cos(pitch),
                        __import__("math").sin(pitch)))
    fov = 2 * __import__("math").atan(18 / cam_data.lens)
    distance = radius * margin / __import__("math").tan(fov / 2)
    cam.location = center + direction * distance
    look = center - cam.location
    cam.rotation_euler = look.to_track_quat("-Z", "Y").to_euler()
    return cam


def build_asset(name, builder, scene):
    """用 kit 的材质与构建函数生成物体，返回新建的物体列表。"""
    before = set(bpy.data.objects)
    builder()
    return [o for o in bpy.data.objects if o not in before and o.type == "MESH"]


for name, (body_fn, tool_fn, tool_pos, pitch) in ASSETS.items():
    if wanted and name not in wanted:
        continue
    scene = reset_scene()
    add_lights(scene)
    add_ground(scene)

    objs = build_asset(name, body_fn, scene)
    tool_objs = build_asset(name + "_tool", tool_fn, scene)
    # 构建脚本用的是 Unity 风格坐标（y 朝上、z 朝前），part() 里的 native()
    # 会把它转成 Blender 空间 (-x, -z, y)。所以部件偏移也要同样转换，
    # 否则位置会错到别处去。
    for o in tool_objs:
        o.location.x += -tool_pos[0]
        o.location.y += -tool_pos[2]
        o.location.z += tool_pos[1]
    objs += tool_objs

    tris = 0
    for o in objs:
        o.data.calc_loop_triangles()
        tris += len(o.data.loop_triangles)

    # 三视图：正面 3/4、侧面、背面 3/4
    for tag, yaw in (("front", 32), ("side", 90), ("back", 208)):
        cam = frame_camera(scene, objs, yaw)
        scene.render.filepath = str(out / f"{name}_{tag}.png")
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(cam, do_unlink=True)

    print(f"RENDERED {name}: {tris} triangles, {len(objs)} objects")
