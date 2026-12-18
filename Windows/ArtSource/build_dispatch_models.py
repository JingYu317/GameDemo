"""Build the editable dispatch set and its Unity meshes with Blender 4.x.

Run Blender in background mode with --python <this file>.
Dimensions are meters. The plan uses x for east and z for north.
"""

from math import cos, radians, sin, tau
from pathlib import Path
from random import Random

import bpy
from mathutils import Matrix, Vector


SOURCE = Path(__file__).resolve().parent
OUTPUT = SOURCE.parent / "Assets/Demo/Resources/NightShift/Dispatch"
OUTPUT.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.unit_settings.system = "METRIC"

PALETTE = {
    "Graphite": ("252b32", .22, .70), "Tread": ("282a2b", .04, .87),
    "Steel": ("727b7c", .40, .47), "Alloy": ("b6b5a5", .54, .40),
    "Enamel": ("137c76", .24, .49), "EnamelDark": ("185450", .24, .61),
    "Safety": ("eaa52f", .18, .55), "Clay": ("983e2d", .23, .58),
    "Grout": ("524f49", .04, .84), "Concrete": ("858279", .03, .83),
    "ConcreteLight": ("979388", .03, .88), "ConcreteDark": ("676963", .08, .81),
    "Scuff": ("77756d", .02, .86), "Stain": ("696b62", .06, .95),
    "WarmLamp": ("ffbd51", .04, .35), "ColdLamp": ("78cbc3", .04, .35),
    "Pilot": ("ed552d", .07, .42), "Heat": ("e67135", .18, .41),
}


def linear(channel):
    return channel / 12.92 if channel < .04045 else ((channel + .055) / 1.055) ** 2.4


def material(name, settings):
    rgb, metal, rough = settings
    rgba = (*(linear(int(rgb[i:i + 2], 16) / 255) for i in (0, 2, 4)), 1)
    mat = bpy.data.materials.new("Dispatch_" + name)
    mat.diffuse_color = rgba
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rough
    if name in {"WarmLamp", "ColdLamp", "Pilot", "Heat"}:
        bsdf.inputs["Emission Color"].default_value = rgba
        bsdf.inputs["Emission Strength"].default_value = 2.0
    return mat


MATS = {name: material(name, settings) for name, settings in PALETTE.items()}
parts = []


def position(xyz):
    x, y, z = xyz
    return Vector((x, -z, y))


def finish(name, mat, bevel):
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(MATS[mat])
    if bevel:
        modifier = obj.modifiers.new("Machined edges", "BEVEL")
        modifier.width = bevel
        modifier.segments = 1
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        normals = obj.modifiers.new("Weighted corners", "WEIGHTED_NORMAL")
        normals.keep_sharp = True
        bpy.ops.object.modifier_apply(modifier=normals.name)
    parts.append(obj)
    return obj


def box(name, at, size, mat, bevel=.025, yaw=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position(at))
    obj = bpy.context.object
    obj.scale = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.rotation_euler.z = radians(-yaw)
    return finish(name, mat, bevel)


def rod(name, start, end, radius, mat, sides=12, bevel=.012):
    a, b = position(start), position(end)
    diff = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=diff.length, location=(a + b) / 2)
    bpy.context.object.rotation_euler = diff.to_track_quat('Z', 'Y').to_euler()
    return finish(name, mat, bevel)


def beam(name, start, end, width, depth, mat, bevel=.018):
    a, b = position(start), position(end)
    diff = b - a
    bpy.ops.mesh.primitive_cube_add(size=1, location=(a + b) / 2)
    obj = bpy.context.object
    obj.scale = (width, depth, diff.length)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.rotation_euler = diff.to_track_quat('Z', 'Y').to_euler()
    return finish(name, mat, bevel)


def pipe(name, points, radius, mat):
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = radius
    curve.bevel_resolution = 1
    path = curve.splines.new('POLY')
    path.points.add(len(points) - 1)
    for knot, point in zip(path.points, points):
        knot.co = (*position(point), 1)
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target='MESH')
    return finish(name, mat, 0)


def stud(x, y, z, r=.060, mat="Alloy"):
    rod("Hex fastener", (x, y, z), (x, y + r * .5, z), r, mat, 6, 0)


def rim(name, at, outer, inner, depth, mat, axis='y', sides=20):
    x, y, z = at
    verts = []
    for offset, radius in [(-depth / 2, outer), (depth / 2, outer),
                           (depth / 2, inner), (-depth / 2, inner)]:
        for i in range(sides):
            a = tau * i / sides
            u, v = cos(a) * radius, sin(a) * radius
            p = (x + u, y + offset, z + v) if axis == 'y' else (x + offset, y + u, z + v)
            verts.append(position(p))
    faces = [(j * sides + i, j * sides + (i + 1) % sides,
              ((j + 1) % 4) * sides + (i + 1) % sides, ((j + 1) % 4) * sides + i)
             for j in range(4) for i in range(sides)]
    if axis == 'y':
        faces = [tuple(reversed(face)) for face in faces]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    return finish(name, mat, 0)


def roller_door(x, z, width, height, depth):
    box("Shutter recess", (x, height * .50, z), (width, height, depth), "Graphite", .07)
    count = round(height / .24)
    for i in range(count):
        box("Rolling shutter slat", (x, .18 + i * height / (count + 1), z - depth * .60),
            (width - .18, .13, .105), "Steel", .013)


def crate(x, z, w=.72, h=.47, mat="EnamelDark", y=0):
    box("Crate body", (x, y + h * .49, z), (w, h, w * .75), mat, .055)
    box("Crate lid", (x, y + h, z), (w * 1.03, .08, w * .77), "Steel", .018)
    for edge in (-.35, .35):
        box("Crate corner strap", (x + w * edge, y + h * .48, z - w * .38),
            (.065, h * .9, .043), "Graphite", .008)


def rail(x, a, b):
    box("Rail foot", (x, .03, (a + b) / 2), (.17, .06, b - a), "Graphite", .012)
    box("Running surface", (x, .085, (a + b) / 2), (.079, .06, b - a), "Steel", .01)


def scuff(name, x, y, z, w, d, rng, mat):
    angle = rng.random() * tau
    points = []
    for i in range(7):
        a = i * tau / 7
        u, v = cos(a) * w * rng.uniform(.43, 1), sin(a) * d * rng.uniform(.42, 1)
        points.append(position((x + u * cos(angle) - v * sin(angle), y, z + u * sin(angle) + v * cos(angle))))
    data = bpy.data.meshes.new(name)
    data.from_pydata(points, [], [tuple(reversed(range(len(points))))])
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    finish(name, mat, 0)


def deck():
    box("Machined plinth", (0, -.57, 0), (18.3, .80, 13.6), "Graphite", .17)
    box("Lower seam", (0, -.79, 0), (18.40, .065, 13.70), "Steel", .025)
    box("Slab mortar", (0, -.12, 0), (18.0, .27, 13.32), "Grout", .13)
    rng = Random(310)
    for ix in range(6):
        for iz in range(4):
            x, z = (ix - 2.5) * 2.96, (iz - 1.5) * 3.27
            mat = rng.choices(["Concrete", "ConcreteLight", "ConcreteDark"], [9, 3, 2])[0]
            box("Precast floor slab", (x, -.035, z), (2.925, .11, 3.227), mat, .021)
    for x in (-8.82, 8.82):
        for z in (-5.5, -2.75, 0, 2.75, 5.5):
            box("Perimeter flange", (x, .10, z), (.23, .17, 2.23), "Steel", .021)
    for i in range(7):
        x = -7.62 + i * 2.54
        box("Hatch latch", (x, -.39, -6.82), (.44, .14, .084), "Steel", .015)
    for x in (-.65, .65):
        rail(x, -6.35, 5.72)
    for i in range(13):
        box("Rail sleeper", (0, .038, -6.20 + .90 * i), (1.88, .064, .164), "Graphite", .015)
    for x in (-7.8, -6.35, 6.60, 7.80):
        for z in (-4.6, -1.4, 2.65):
            box("Recessed runoff grate", (x, .028, z), (.70, .034, .26), "Graphite", .012)
            for j in range(4):
                box("Grate bridge", (x - .24 + j * .16, .05, z), (.033, .026, .24), "Steel", .004)
    for i in range(9):
        box("Entry crossing stripe", (-2.14 + i * .54, .029, -5.75), (.24, .018, .21), "Safety", .003, -32)
    for i in range(40):
        x, z = rng.uniform(-8.5, 8.5), rng.uniform(-6.4, 2.5)
        scuff("Slab spall", x, .024 + i * .00004, z, rng.uniform(.045, .21), rng.uniform(.033, .12), rng, "Scuff")
    for x, z in ((-2.7, -1.9), (-5.5, -2.6), (4.8, -.92), (6.8, .49), (.88, -3.6)):
        scuff("Old oil stain", x, .024, z, .36, .25, rng, "Stain")


def service():
    for i in range(4):
        z = -.25 + i * 1.11
        box("Cast cover wall", (-6.29, .49, z), (.52, .93, .93), "ConcreteLight", .045)
        box("Wall cap", (-6.29, 1.00, z), (.65, .14, .97), "EnamelDark", .03)
    for x in (-5.94, -2.95):
        for z in (2.4, 4.63):
            box("Canopy pedestal", (x, .17, z), (.55, .31, .52), "ConcreteDark", .04)
            box("Canopy upright", (x, 1.04, z), (.20, 1.87, .23), "Enamel", .028)
            box("Upright boot", (x, .41, z), (.25, .22, .28), "Safety", .018)
    for z in (2.4, 4.63):
        box("Canopy girder", (-4.43, 2.01, z), (3.45, .28, .27), "Steel", .035)
    for i in range(8):
        x = -6.16 + i * .49
        box("Folded canopy panel", (x, 2.18, 3.89), (.465, .10, 2.09), "EnamelDark" if i % 3 else "Enamel", .028)
        box("Panel stiffener", (x - .17, 2.25, 3.89), (.05, .09, 2.15), "Steel", .008)
    box("Inspection lamp", (-4.43, 1.93, 2.38), (1.56, .07, .15), "WarmLamp", .016)
    roller_door(-4.55, 4.92, 2.46, 1.79, .30)
    crate(-7.61, 2.78, 1.01, .70)
    crate(-7.66, 3.78, .91, .78, "Clay")
    crate(-7.89, 3.81, .64, .43, y=.83)
    crate(-3.02, .62, .68, .45, "Steel")
    for x in (-7.65, -6.92, -2.72):
        stud(x, .02, 2.12, .085)


def live_yard():
    box("Substation footing", (5.37, .18, 2.52), (4.28, .34, 3.86), "ConcreteLight", .06)
    box("Transformer tank", (5.26, .99, 2.64), (2.45, 1.54, 1.71), "Clay", .11)
    box("Bolted tank lid", (5.26, 1.80, 2.64), (2.66, .19, 1.86), "EnamelDark", .06)
    for i in range(11):
        x = 4.13 + i * .225
        box("Radiator fin", (x, 1.01, 1.71), (.11, 1.13, .46), "Steel", .018)
    for x in (4.39, 5.27, 6.14):
        rod("Bushing post", (x, 1.82, 2.60), (x, 2.65, 2.60), .108, "Alloy", 12)
        for i in range(4):
            rod("Bushing skirt", (x, 1.98 + i * .14, 2.60), (x, 2.055 + i * .14, 2.60), .195, "ConcreteLight", 12, .008)
        pipe("Tensioned cable", [(x, 2.66, 2.60), (x - .14, 2.79, 3.18), (x - .18, 3.14, 3.92), (x, 3.56, 4.36)], .031, "Graphite")
    for x in (3.60, 7.02):
        box("Switchyard pole", (x, 1.92, 4.39), (.19, 3.49, .22), "Graphite", .035)
        box("Ceramic standoff", (x, 3.60, 4.39), (.32, .18, .31), "Alloy", .022)
    box("Switchyard crossbar", (5.31, 3.48, 4.39), (3.75, .22, .25), "Steel", .026)
    for x in (4.02, 4.86, 5.70, 6.54):
        box("High voltage marker", (x, .69, 1.08), (.32, .13, .061), "Safety", .01, -9)
    box("Inspection diode", (5.26, 1.56, 1.42), (.35, .16, .11), "ColdLamp", .022)
    for x in (6.88, 7.56):
        crate(x, -2.32, .66, .51, "Graphite")
    for x in (7.43, 8.22):
        for z in (4.6, 5.2):
            rod("Oil drum", (x, .06, z), (x, .86, z), .28, "EnamelDark", 14, .018)
            for y in (.17, .75):
                rod("Oil drum band", (x, y, z), (x, y + .065, z), .304, "Steel", 14, .012)


def furnace():
    box("Furnace curb", (0, .16, 5.43), (5.13, .31, 2.27), "ConcreteDark", .07)
    box("Cast furnace casing", (0, 1.47, 5.50), (3.68, 2.69, 1.97), "Graphite", .12)
    for x in (-1.42, 1.42):
        beam("Furnace cheek", (x * 1.22, .33, 4.43), (x, 2.94, 4.69), .49, .58, "Clay", .047)
        box("Bracket", (x, 1.08, 4.33), (.47, .58, .18), "Steel", .047)
    box("Hot throat", (0, 1.17, 4.49), (2.16, 1.51, .23), "Heat", .09)
    for i in range(7):
        box("Furnace guard", ((i - 3) * .29, 1.17, 4.34), (.104, 1.42, .15), "Graphite", .012)
    box("Upper lintel", (0, 2.40, 4.39), (3.31, .52, .38), "Steel", .061)
    box("Conveyor transfer bed", (0, .23, 2.75), (2.21, .34, 2.33), "Graphite", .048)
    for i in range(12):
        z = 1.69 + i * .195
        rod("Conveyor roller", (-.96, .435, z), (.96, .435, z), .073, "Steel", 10, .008)
    for x, h in ((-.98, 4.28), (.87, 3.63)):
        rod("Exhaust stack", (x, 2.70, 5.71), (x, h, 5.71), .34, "Clay", 12, .045)
        rim("Exhaust flange", (x, h, 5.71), .43, .265, .21, "Steel", sides=12)
        rod("Stack shadow", (x, h - .16, 5.71), (x, h - .12, 5.71), .27, "Graphite", 12, 0)
    for x in (-2.21, 2.21):
        for z in (2.87, 5.72):
            box("Crane column", (x, 2.10, z), (.28, 4.13, .30), "Safety", .042)
            box("Column boot", (x, .34, z), (.50, .64, .48), "Graphite", .027)
        beam("Crane longitudinal rail", (x, 4.13, 2.57), (x, 4.13, 6.04), .23, .30, "Safety")
    box("Crown truss", (0, 4.17, 2.86), (4.62, .30, .29), "Safety", .028)
    for side in (-1, 1):
        beam("Truss knee", (side * 2.21, 3.16, 2.86), (side * 1.16, 4.15, 2.86), .13, .14, "Steel")
    box("Crane motor mount", (0, 3.90, 2.86), (.81, .45, .47), "EnamelDark", .061)
    rod("Hoist cable", (0, 3.88, 2.86), (0, 2.91, 2.86), .025, "Graphite", 8, 0)
    box("Hoist hook block", (0, 2.77, 2.86), (.36, .34, .36), "Safety", .06)


def forklift():
    box("Box-section chassis", (0, .73, -.23), (2.46, .49, 3.18), "Graphite", .105)
    box("Counterweight", (0, 1.17, -1.20), (2.39, 1.07, 1.22), "Enamel", .21)
    box("Motor cover", (0, 1.62, -1.09), (1.77, .35, 1.04), "EnamelDark", .09)
    for x in (-.69, -.46, -.23, 0, .23, .46, .69):
        box("Counterweight scale rib", (x, 1.29, -1.819), (.094, .55, .065), "Tread", .016)
    box("Raked bumper", (0, .48, -1.80), (2.37, .27, .35), "Steel", .068)
    box("Footwell", (0, .95, .16), (1.91, .15, 1.40), "Steel", .025)
    box("Seat cushion", (.12, 1.30, -.69), (.65, .18, .62), "Tread", .085)
    box("Seat back", (.12, 1.60, -.91), (.65, .56, .18), "Tread", .089)
    beam("Column stem", (0, 1.21, .71), (0, 1.80, .44), .12, .12, "Steel")
    rim("Steering wheel", (0, 1.82, .43), .31, .245, .055, "Tread")
    for side in (-1, 1):
        x = side * .99
        for z in (.83, -.99):
            beam("Raked cab pillar", (x, 1.06, z), (x * .89, 2.96, z * .81), .144, .161, "Steel", .026)
        box("Cab top spine", (x * .88, 3.03, -.09), (.23, .19, 1.93), "Alloy", .033)
        box("Step riser", (side * 1.18, .62, .08), (.25, .12, .64), "Alloy", .022)
        box("Side fender", (side * 1.18, 1.19, .94), (.55, .27, 1.03), "Enamel", .085)
        box("Headlamp recess", (side * .72, 2.89, .86), (.35, .23, .22), "Graphite", .04)
        box("Headlamp lens", (side * .72, 2.89, .981), (.27, .15, .065), "WarmLamp", .021)
        box("Tail lamp", (side * .83, 1.24, -1.83), (.27, .19, .08), "Pilot", .023)
        for z, size in ((.88, .65), (-1.15, .52)):
            wheel = side * 1.24
            y = size + .036
            rod("Rubber tyre", (wheel - .265, y, z), (wheel + .265, y, z), size, "Tread", 24, .052)
            rod("Pressed wheel dish", (wheel + .245 * side, y, z), (wheel + .291 * side, y, z), size * .69, "Safety", 20, .019)
            rod("Grease cap", (wheel + .289 * side, y, z), (wheel + .395 * side, y, z), size * .34, "Steel", 12, .026)
            for i in range(6):
                a = tau * i / 6
                y1, z1 = y + size * .48 * cos(a), z + size * .48 * sin(a)
                rod("Wheel nut", (wheel + .28 * side, y1, z1), (wheel + .336 * side, y1, z1), .047, "Alloy", 6, .006)
            for i in range(16):
                a = tau * (i + .5) / 16
                obj = box("Siped tread block", (wheel, y + cos(a) * size * .99, z + sin(a) * size * .99),
                          (.48, .068, .166), "Tread", .019)
                obj.rotation_euler.x = a
        box("Lift mast", (side * .69, 1.56, 1.25), (.28, 2.67, .36), "Graphite", .042)
        rod("Chromed ram", (side * .51, .56, 1.40), (side * .51, 2.78, 1.40), .072, "Alloy", 12)
        pipe("Lift return hose", [(side * .96, .88, .99), (side * .97, 1.44, 1.18), (side * .90, 2.47, 1.21),
                                 (side * .77, 2.91, 1.26), (side * .60, 2.89, 1.38)], .038, "Tread")
    for i in range(5):
        box("Overhead guard slat", (0, 3.03, -.84 + i * .37), (1.75, .108, .15), "Steel", .021)
    box("Lift mast crown", (0, 2.90, 1.25), (1.85, .24, .39), "Safety", .045)
    rod("Beacon base", (-.62, 3.09, -.47), (-.62, 3.19, -.47), .174, "Graphite", 14)
    rod("Beacon lens", (-.62, 3.19, -.47), (-.62, 3.36, -.47), .133, "WarmLamp", 14, .048)


def carriage():
    box("Carriage web", (0, .93, 1.66), (1.98, .51, .31), "Graphite", .062)
    box("Crossbar paint", (0, 1.13, 1.84), (1.87, .125, .063), "Safety", .019)
    for x in (-.68, .68):
        box("Fork back", (x, .64, 1.91), (.32, .93, .25), "Safety", .048)
        box("Forged fork", (x, .24, 2.55), (.32, .20, 1.56), "Steel", .044)
        beam("Polished toe", (x, .24, 3.15), (x, .20, 3.72), .29, .125, "Alloy", .029)
        for y in (.82, 1.05):
            rod("Carriage pin", (x, y, 1.94), (x, y, 2.005), .061, "Alloy", 8, .008)
    for i in range(5):
        stripe = box("Carriage warning cut", (-.48 + i * .24, .98, 1.83), (.10, .22, .035), "Alloy", .005)
        stripe.rotation_euler.y = -.50


def hangar():
    box("Hangar floor", (0, -.26, 0), (38, .45, 24), "Graphite", .14)
    for x in (-6.7, 6.7):
        box("Foundation curb", (x, .19, -4.75), (3.90, .39, 2.18), "Grout", .07)
        box("Overhead gantry pillar", (x, 3.25, -4.75), (.64, 6.40, .71), "Steel", .064)
        box("Hot face flange", (x, 3.30, -4.31), (.30, 6.26, .088), "Clay", .019)
        beam("Derrick knee brace", (x, 4.26, -4.64), (x * .72, 6.14, -4.66), .33, .31, "Graphite")
    box("Gantry crosshead", (0, 6.29, -4.75), (14.70, .72, .62), "Steel", .073)
    for x in (-5.6, 5.6):
        box("Exit frame", (x, 2.52, -8.02), (.37, 4.98, .59), "Steel", .066)
    box("Exit frame header", (0, 5.00, -8.01), (11.56, .55, .60), "Steel", .062)
    box("Retaining wall", (0, 3.85, -8.77), (37.9, 7.71, .63), "Grout", .03)
    box("Open furnace spill", (0, 2.12, -8.40), (8.65, 4.12, .10), "Heat", .047)
    for x in (-3.8, -2.28, -.76, .76, 2.28, 3.8):
        box("Hot door rib", (x, 2.08, -8.20), (.25, 4.17, .51), "Graphite", .037)
    for y in (.35, 3.96):
        box("Door horn", (0, y, -8.02), (8.88, .30, .48), "Graphite", .041)
    for x in (-4.9, -1.54, 1.54, 4.9):
        rail(x, -7.62, 6.68)
    for x in (-6.10, 6.10):
        for j in range(12):
            box("Deck crossing", (x, -.02, -2.69 + .48 * j), (.40, .020, .22), "Safety", .005, 32)
    for x in (-4.55, 4.55, 5.6):
        crate(x, -.94, .93, .72, "EnamelDark")
    for x in (-7.90, 7.20):
        for i in range(9):
            box("Wall cladding seam", (x + i * .79, 3.43, -8.39), (.059, 6.54, .12), "Graphite", .013)
    for x in (-9.4, -6.7, 6.7, 9.4):
        beam("Overhead channel", (x, 5.8, -8.36), (x, 5.8, 4.35), .27, .43, "Graphite")
    pipe("Boiler pipe run", [(6.88, 5.14, -8.23), (6.80, 4.87, -8.23), (6.31, 4.68, -8.23),
                            (3.98, 4.68, -8.23), (3.71, 4.93, -8.23), (3.71, 6.20, -8.23)], .145, "Steel")
    for i in range(5):
        x = 5.47 + i * .25
        box("Vent shutter", (x, 3.98, -8.14), (.10, .86, .33), "Graphite", .02)


def stand():
    box("Worktop below vise", (0, -.32, 0), (10.7, .60, 7.3), "Graphite", .085)
    for i in range(9):
        box("Table grate", (0, -.012, -2.90 + i * .71), (10.43, .10, .65), "Steel", .022)
    box("Cast inspection block", (0, .25, 0), (3.15, .44, 2.72), "EnamelDark", .16)
    box("Jaw top", (0, .49, 0), (2.80, .14, 2.52), "Steel", .075)
    for x in (-1.15, 1.15):
        for z in (-1.06, 1.06):
            stud(x, .56, z, .111)
    rod("Lift screw", (0, .18, -1.34), (0, .18, -2.15), .14, "Steel", 12)
    rod("Lift screw handle", (-.68, .18, -1.98), (.68, .18, -1.98), .051, "Alloy", 12)
    for x in (-2.75, 3.29):
        crate(x, 2.07, .91, .63, "EnamelDark")


def rebound():
    box("Crossmember", (0, .16, .28), (2.52, .25, .57), "Enamel", .068)
    for x in (-1.10, 1.10):
        box("Cast mounting ear", (x, .13, -.12), (.44, .24, .63), "EnamelDark", .085)
        rim("Mounting hole rim", (x, .142, -.46), .223, .111, .182, "Enamel")
        rim("Burnished bolt mouth", (x, .24, -.46), .145, .110, .035, "Alloy")
        beam("Triangular gusset", (x, .21, -.21), (x, .68, .05), .24, .30, "Enamel", .043)
        rim("Bearing cup", (x, .59, .07), .346, .145, .28, "Enamel", 'x')
        rod("Axle cap", (x - .183, .59, .07), (x + .183, .59, .07), .133, "Alloy", 12, .025)
    rod("Ground shaft", (-1.27, .59, .07), (1.27, .59, .07), .115, "Steel", 16)
    rod("Rubber bumper", (-.75, .59, .07), (.30, .59, .07), .52, "Tread", 24, .073)
    for x in (-.55, -.37, -.19, -.01, .17):
        rim("Rubber rib", (x, .59, .07), .533, .482, .066, "Tread", 'x', 24)
    for x in (-.732, .276):
        rod("Roller washer", (x, .59, .07), (x + .053, .59, .07), .321, "Alloy", 18)
    turns = 5.1
    coil = [(.34 + i * .57 / 102, .59 + .18 * cos(i * tau * turns / 102),
             .07 + .18 * sin(i * tau * turns / 102)) for i in range(103)]
    pipe("Exposed return spring", coil, .039, "Safety")


def shock():
    box("Bolt-on saddle", (0, .17, .12), (1.84, .29, 1.13), "EnamelDark", .09)
    for x in (-.76, .76):
        rim("Saddle mounting lug", (x, .21, -.58), .236, .108, .193, "Steel")
        box("Guard cheek", (x, .54, -.01), (.23, .75, .94), "Enamel", .07)
        for z in (-.35, .35):
            stud(x, .925, z, .077)
    rod("Shock housing", (0, .28, .05), (0, 1.11, .05), .57, "Clay", 16, .081)
    rod("Compression flange", (0, .89, .05), (0, 1.04, .05), .635, "Steel", 16, .044)
    rod("Machined plunger", (0, 1.02, .05), (0, 1.32, .05), .30, "Alloy", 14, .046)
    rod("Plunger cap", (0, 1.27, .05), (0, 1.52, .05), .415, "Safety", 10, .06)
    for i in range(8):
        a = i * tau / 8
        x, z = .50 * cos(a), .05 + .50 * sin(a)
        stud(x, 1.049, z, .055)
    pipe("Insulated feed", [(-.63, .40, .48), (-.85, .64, .64), (-.70, .95, .68), (-.40, .91, .62)], .046, "Tread")
    box("Charged witness", (0, .66, -.51), (.36, .15, .075), "Pilot", .023)


def export(name, builder):
    parts.clear()
    builder()
    collection = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    copies = []
    for obj in parts:
        original = list(obj.users_collection)
        collection.objects.link(obj)
        for parent in original:
            parent.objects.unlink(obj)
        copy = obj.copy()
        copy.data = obj.data.copy()
        bpy.context.scene.collection.objects.link(copy)
        copies.append(copy)

    bpy.ops.object.select_all(action='DESELECT')
    for obj in copies:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.join()
    mesh = bpy.context.object
    mesh.name = name
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    # The FBX conversion to Unity's handedness mirrors X. Bake the counterpart only into the export.
    mesh.data.transform(Matrix.Diagonal((-1, 1, 1, 1)))
    mesh.data.flip_normals()
    mesh.data.calc_loop_triangles()
    print(f"{name}: {len(mesh.data.loop_triangles)} triangles")
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT / (name + '.fbx')), use_selection=True,
                            object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                            mesh_smooth_type='FACE', bake_anim=False)
    export_mesh = mesh.data
    bpy.data.objects.remove(mesh, do_unlink=True)
    bpy.data.meshes.remove(export_mesh)
    return collection


def main():
    setups = [
        ('YardDeck', deck, (0, 0)), ('ServicePass', service, (0, 0)),
        ('Switchyard', live_yard, (0, 0)), ('Furnace', furnace, (0, 0)),
        ('NightHangar', hangar, (0, 27)), ('DispatchForklift', forklift, (0, 27)),
        ('DispatchForks', carriage, (0, 27)), ('BenchVise', stand, (25, 2)),
        ('ReboundSpindle', rebound, (24, 1)), ('ShockPin', shock, (26, 1)),
    ]
    for name, builder, (x, z) in setups:
        collection = export(name, builder)
        for obj in collection.objects:
            obj.location += position((x, .58 if name in {'ReboundSpindle', 'ShockPin'} else 0, z))

    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            area.spaces.active.region_3d.view_distance = 33
            area.spaces.active.region_3d.view_location = (0, -7, 0)
            area.spaces.active.shading.color_type = 'MATERIAL'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / 'DispatchSet.blend'))


if __name__ == "__main__":
    main()
