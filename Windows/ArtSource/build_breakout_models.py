"""Build the editable BreakoutKit and export meter-scale meshes for the Unity rigs."""

from math import cos, degrees, radians, sin, tau
from pathlib import Path

import bpy
from mathutils import Matrix, Vector


SOURCE = Path(__file__).resolve().parent
OUTPUT = SOURCE.parent / "Assets/Demo/Resources/NightShift/Breakout"
PALETTE = {
    "Enamel": ("288b81", .35), "Edge": ("8db0a2", .55),
    "Navy": ("323d46", .18), "Graphite": ("202a2e", .34),
    "Tread": ("25282a", .02), "Steel": ("a9b9b4", .65),
    "Amber": ("d3933b", .19), "Bone": ("e4d6b6", .08),
    "Cloth": ("454953", .01), "Visor": ("23546b", .8),
    "Lamp": ("a8f6df", .06), "Red": ("bc5340", .31),
}


def point(xyz):
    x, y, z = xyz
    return Vector((x, -z, y))


def color(hex_code):
    rgb = [int(hex_code[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return (*(v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4 for v in rgb), 1)


def make_material(name, hex_code, metal):
    mat = bpy.data.materials.new("Breakout_" + name)
    mat.diffuse_color = color(hex_code)
    mat.use_nodes = True
    surface = mat.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Base Color"].default_value = mat.diffuse_color
    surface.inputs["Metallic"].default_value = metal
    surface.inputs["Roughness"].default_value = .79 - metal * .52
    if name == "Lamp":
        surface.inputs["Emission Color"].default_value = mat.diffuse_color
        surface.inputs["Emission Strength"].default_value = .8
    return mat


def finish(name, mat, bevel):
    part = bpy.context.object
    part.name = name
    part.data.materials.append(materials[mat])
    if bevel > 0:
        edge = part.modifiers.new("Bevel", "BEVEL")
        edge.width, edge.segments = bevel, 1
        bpy.ops.object.modifier_apply(modifier=edge.name)
        normals = part.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
        normals.keep_sharp = True
        bpy.ops.object.modifier_apply(modifier=normals.name)
    return part


def box(name, at, dims, mat, bevel=.018, roll=0, pitch=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=point(at))
    part = bpy.context.object
    part.scale = (dims[0], dims[2], dims[1])
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    part.rotation_euler = (radians(pitch), radians(-roll), 0)
    return finish(name, mat, bevel)


def rod(name, start, end, radius, mat, sides=12, bevel=.007):
    a, b = point(start), point(end)
    delta = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=delta.length, location=(a + b) / 2)
    bpy.context.object.rotation_euler = delta.to_track_quat("Z", "Y").to_euler()
    return finish(name, mat, bevel)


def tube(name, path, radius, mat):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions, curve.bevel_depth, curve.bevel_resolution = "3D", radius, 1
    spline = curve.splines.new("POLY")
    spline.points.add(len(path) - 1)
    for node, xyz in zip(spline.points, path):
        node.co = (*point(xyz), 1)
    part = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(part)
    bpy.ops.object.select_all(action="DESELECT")
    part.select_set(True)
    bpy.context.view_layer.objects.active = part
    bpy.ops.object.convert(target="MESH")
    return finish(name, mat, 0)


def rings(name, layers, mat, bevel=.012):
    count = len(layers[0])
    vertices = [point(xyz) for layer in layers for xyz in layer]
    faces = [tuple(range(count - 1, -1, -1))]
    for level in range(len(layers) - 1):
        for i in range(count):
            a, b = level * count, (level + 1) * count
            j = (i + 1) % count
            faces.append((a + i, a + j, b + j, b + i))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    part = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(part)
    bpy.context.view_layer.objects.active = part
    part.select_set(True)
    return finish(name, mat, bevel)


def horizontal(cx, cz, layers):
    """Eight-sided castings with independently pitched front/back at each height."""
    profile = [(1, .72), (.78, 1), (-.78, 1), (-1, .72),
               (-1, -.72), (-.78, -1), (.78, -1), (1, -.72)]
    return [[(cx + x * w, y, cz + z * d) for x, z in reversed(profile)] for y, w, d in layers]


def loader():
    rings("Cast iron frame", horizontal(0, -.01, [(-.25, 1.22, 1.66), (-.17, 1.35, 1.80),
                                                  (.22, 1.35, 1.80), (.32, 1.20, 1.68)]), "Graphite", .045)
    rings("Pressed counterweight", horizontal(0, -1.00, [(.23, 1.24, .78), (.40, 1.34, .82),
                                                (1.02, 1.31, .81), (1.26, 1.01, .67)]), "Enamel", .075)
    rings("Hood seal", horizontal(0, -.96, [(1.23, .90, .58), (1.29, .95, .63), (1.32, .89, .58)]), "Navy", .024)
    box("Rear rub bar", (0, -.01, -1.82), (2.40, .22, .22), "Steel", .054)
    box("Louver recess", (0, 1.334, -.96), (1.36, .035, .87), "Graphite", .04)
    for i in range(6):
        z = -1.28 + .128 * i
        box("Air-cooled rib", (0, 1.364, z), (1.22, .043, .075), "Edge", .009, pitch=-13)
    box("Rear lifting eye bridge", (0, .51, -1.90), (.46, .15, .14), "Amber", .04)
    for side in (-1, 1):
        box("Foot well", (side * .83, .35, .32), (.55, .12, 1.23), "Navy", .028)
        for slot in range(5):
            box("Welded step tread", (side * 1.19, .39, -.25 + .152 * slot), (.22, .08, .075), "Steel", .009)
        box("Rear tie-down", (side * .96, .3, -1.84), (.26, .23, .19), "Graphite", .032)
        rod("Tow pin", (side * 1.06, .30, -1.91), (side * .86, .30, -1.91), .051, "Steel", 8)
        tube("Hydraulic return", [(side * .54, .39, -.37), (side * .61, .48, .08), (side * .46, .48, .66),
                                 (side * .55, .42, 1.23)], .041, "Tread")
        rod("Quick-connect", (side * .55, .42, 1.20), (side * .58, .42, 1.39), .069, "Steel", 8)
    box("Operator cushion", (0, .77, -.23), (.72, .22, .56), "Tread", .052)
    box("Operator backrest", (0, 1.04, -.49), (.67, .54, .15), "Graphite", .048, pitch=-12)
    box("Control binnacle", (0, .83, .68), (1.01, .65, .32), "Navy", .065)
    box("Binnacle indicator", (.15, 1.16, .62), (.35, .04, .17), "Lamp", .027)


def wheel():
    rod("Reinforced bead", (-.285, 0, 0), (.285, 0, 0), .685, "Tread", 24, .047)
    for n in range(16):
        angle = tau * n / 16
        for side in (-1, 1):
            a = angle + side * .086
            rib = box("Chevron lug", (side * .157, .688 * cos(a), .688 * sin(a)),
                      (.281, .045, .135), "Tread", .012, pitch=degrees(a))
            rib.rotation_euler.z = radians(side * 22)
    for side in (-1, 1):
        rod("Pressed rim", (side * .27, 0, 0), (side * .323, 0, 0), .464, "Steel", 20, .025)
        rod("Rubbed enamel well", (side * .323, 0, 0), (side * .346, 0, 0), .391, "Amber", 16)
        rod("Drive hub", (side * .347, 0, 0), (side * .390, 0, 0), .205, "Graphite", 12)
        for n in range(6):
            y, z = .286 * cos(n * tau / 6), .286 * sin(n * tau / 6)
            rod("Hub bolt", (side * .346, y, z), (side * .378, y, z), .043, "Steel", 6, .003)


def helmet():
    rings("Composite shell", horizontal(0, -.027, [(-.14, .244, .215), (.017, .324, .278),
          (.108, .312, .269), (.235, .234, .204), (.28, .133, .132)]), "Amber", .021)
    rings("Overhanging brow", horizontal(0, .021, [(.019, .325, .327), (.065, .332, .347),
          (.078, .295, .309)]), "Bone", .012)
    box("Respirator gasket", (0, -.073, .199), (.456, .282, .263), "Graphite", .047)
    visor = [(.206, .045), (-.206, .045), (-.226, .017), (-.189, -.075),
             (-.104, -.116), (.104, -.116), (.189, -.075), (.226, .017)]
    rings("Single curved faceplate", [[(x, y, z + .09 * (1 - abs(x) / .23)) for x, y in visor]
                                    for z in (.231, .267)], "Visor", .009)
    box("Visor reflection ridge", (.063, .018, .344), (.205, .024, .016), "Edge", .008, roll=-8)
    rod("Exhaust canister", (.016, -.154, .237), (.016, -.154, .348), .092, "Navy", 10, .012)
    rod("Exhaust retainer", (.016, -.154, .342), (.016, -.154, .355), .072, "Steel", 10, .005)
    for y in (-.18, -.153, -.126):
        box("Filter slot", (.016, y, .358), (.089, .012, .011), "Graphite", .002)
    box("Lamp cage", (-.198, .131, .222), (.123, .107, .132), "Graphite", .018)
    rod("Headlamp lens", (-.198, .131, .283), (-.198, .131, .307), .044, "Lamp")
    for side in (-1, 1):
        rod("Helmet hinge", (side * .274, -.035, .023), (side * .330, -.035, .023), .067, "Steel", 10)
        box("Shell reinforcement", (side * .176, .200, -.113), (.066, .051, .187), "Bone", .012, pitch=18)


def vest():
    rings("Canvas jacket", horizontal(0, 0, [(-.14, .267, .202), (.07, .285, .221),
          (.39, .362, .237), (.519, .290, .203), (.558, .192, .157)]), "Cloth", .035)
    rings("Ribbed sternum shell", horizontal(0, .172, [(.015, .204, .109), (.125, .243, .127),
          (.343, .292, .127), (.405, .225, .107)]), "Amber", .023)
    for y in (.117, .195, .273):
        box("Overlapping chest rib", (0, y, .294), (.392, .043, .052), "Bone", .012, pitch=-9)
    for side in (-1, 1):
        box("Shoulder harness webbing", (side * .235, .403, .226), (.063, .240, .064), "Graphite", .012, roll=side * -9)
        box("Strap clasp", (side * .242, .349, .264), (.088, .083, .029), "Steel", .010, roll=side * -9)
    box("Service belt", (0, -.053, .007), (.600, .113, .441), "Tread", .029)
    box("Buckle", (0, -.05, .241), (.131, .077, .038), "Steel", .008)
    box("Breather gauge", (-.282, .238, .206), (.13, .22, .102), "Navy", .019)
    box("Gauge glass", (-.282, .258, .262), (.080, .060, .017), "Lamp", .007)


def latch_stand():
    box("Anchor plate", (0, .065, 0), (.87, .13, .70), "Steel", .043)
    rings("Green pedestal", horizontal(0, 0, [(.09, .289, .241), (.67, .225, .194),
          (1.11, .276, .243), (1.19, .239, .185)]), "Enamel", .035)
    box("Impact socket", (.004, .797, -.12), (.577, .41, .207), "Graphite", .043)
    for x in (-.235, .235):
        box("Pin guide", (x, .79, .126), (.131, .394, .255), "Steel", .03)
        rod("Anchor bolt", (x * 1.43, .130, -.228), (x * 1.43, .166, -.228), .068, "Graphite", 6, .005)


def latch_pin():
    rod("Locking bolt", (-.309, 0, 0), (.309, 0, 0), .102, "Steel", 10, .015)
    box("Replaceable impact pad", (0, .014, .053), (.409, .253, .191), "Amber", .042)
    for s in (-1, 1):
        box("Safety stripe", (s * .102, .014, .154), (.055, .173, .019), "Navy", .003, roll=-24)


def isolator():
    box("Floor flange", (0, .055, 0), (.99, .11, .78), "Steel", .035)
    rings("Disconnect pedestal", horizontal(0, 0, [(.095, .315, .256), (.88, .284, .208),
          (1.08, .375, .263), (1.25, .355, .246)]), "Navy", .046)
    box("Disconnect cover", (0, 1.286, 0), (.704, .10, .511), "Amber", .036)
    box("Switch shoe", (0, 1.348, .009), (.427, .043, .348), "Graphite", .027)
    for x in (-.22, .22):
        tube("Insulated feeder", [(x, .22, -.13), (x, .09, -.32), (x * 1.38, .041, -.48),
                                  (x * 1.69, .033, -.61)], .039, "Tread")


def export(name, builder, offset):
    scene = bpy.context.scene
    collection = bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    bpy.context.view_layer.active_layer_collection = bpy.context.view_layer.layer_collection.children[name]
    builder()
    sources = list(collection.objects)
    bpy.ops.object.select_all(action="DESELECT")
    copies = []
    for obj in sources:
        clone = obj.copy()
        clone.data = obj.data.copy()
        scene.collection.objects.link(clone)
        clone.select_set(True)
        copies.append(clone)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.join()
    mesh = bpy.context.object
    mesh.name = name
    scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    # FBX handedness changes X when loaded by Unity.
    mesh.data.transform(Matrix.Diagonal((-1, 1, 1, 1)))
    mesh.data.flip_normals()
    mesh.data.calc_loop_triangles()
    print(f"{name}: {len(mesh.data.loop_triangles)} triangles")
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT / (name + ".fbx")), use_selection=True,
                            object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                            mesh_smooth_type="FACE", bake_anim=False)
    mesh_data = mesh.data
    bpy.data.objects.remove(mesh, do_unlink=True)
    bpy.data.meshes.remove(mesh_data)
    for obj in sources:
        obj.location += point(offset)


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    materials = {name: make_material(name, *values) for name, values in PALETTE.items()}
    exports = [
        ("LoaderShell", loader, (0, .77, 0)),
        ("LoaderWheel", wheel, (1.34, .71, 1.14)),
        ("MechanicVest", vest, (3, .79, 0)),
        ("MechanicHelmet", helmet, (3, 1.44, 0)),
        ("LatchStand", latch_stand, (4.55, 0, 0)),
        ("LatchPin", latch_pin, (4.55, .77, .22)),
        ("Isolator", isolator, (6.1, 0, 0)),
    ]
    for model, make, location in exports:
        export(model, make, location)

    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            view = area.spaces.active
            view.region_3d.view_location = (2.8, 0, .85)
            view.region_3d.view_distance = 10
            view.shading.color_type = "MATERIAL"
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "BreakoutKit.blend"))
