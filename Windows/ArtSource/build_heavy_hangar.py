"""Refined realistic heavy-industrial 3D foundry suite for NightShift (失控车间).

Upgrades all non-forklift main menu 3D assets to match the realistic curved-casting,
beveled hard-surface density and baked vertex-curvature quality of the heavy forklift:
- ServiceBay: true 3D vaulted refractory furnace chamber (no blown-out white wall),
  classic spun-enamel circular bell pendant lamps with wire cages, wall-mounted
  large circular industrial exhaust fans, upper catwalk railing, copper steam mains & valves.
- ForgePressFrame + ForgeHammerHead: realistic A-frame swept cast-steel arch press
  with finned cylindrical hydraulic drive cylinder, 16-bolt flange head, tapered
  dovetail hammer die, guided slides & permanently seated chromed piston ram.
- HeavySteamBoiler: refined riveted cylindrical pressure boiler with glass sight-tube,
  brass relief valves, copper arches, manway hatch & pressure gauge.
- HeavySlagCar: authentic steel-mill conical hot-metal ladle car (48-seg lathe vessel,
  trunnion tilt gears, flanged rail wheels, recessed molten iron surface inside rim).

Run with: D:/Blender/blender.exe -b --python ArtSource/build_heavy_hangar.py
"""

from math import cos, pi, sin, tau
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector


ROOT = Path(__file__).resolve().parent
OUT = ROOT.parent / 'Assets/Demo/Resources/NightShift/Machines'
OUT.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.render.threads_mode = 'FIXED'
scene.render.threads = 4

PALETTE = {
    'Cast': ('3F4748', .48, .73), 'Machined': ('9BA4A5', .72, .30),
    'Edge': ('C2C5BE', .55, .25), 'Enamel': ('206B62', .28, .43),
    'EnamelDark': ('294743', .25, .56), 'Rubber': ('252827', .04, .92),
    'Grip': ('343733', .02, .83), 'Ochre': ('CF9136', .28, .45),
    'Oxide': ('985043', .32, .56), 'Copper': ('B77943', .66, .39),
    'Ceramic': ('BBB4A1', .12, .63), 'Glass': ('66888B', .50, .24),
    'Heat': ('FFAC47', .10, .32), 'Cold': ('A5ECE1', .08, .30),
    'Pilot': ('E77753', .06, .32), 'Ink': ('171A1A', .08, .71),
    'Slab': ('5B5B54', .02, .79), 'SlabDark': ('4D524F', .03, .85),
    'BaySlab': ('64635B', .02, .80), 'BaySlabDark': ('50534F', .02, .84),
}

materials = {}
for name, (hex_color, metallic, roughness) in PALETTE.items():
    srgb = [int(hex_color[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    color = tuple((v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4) for v in srgb) + (1,)
    mat = bpy.data.materials.new('Mill_' + name)
    mat.diffuse_color = color
    mat.use_nodes = True
    shader = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = color
    shader.inputs['Metallic'].default_value = metallic
    shader.inputs['Roughness'].default_value = roughness
    materials[name] = mat

collection = None


def native(point):
    x, y, z = point
    return (-x, -z, y)


def part(name, vertices, faces, material, bevel=0, smooth=False):
    data = bpy.data.meshes.new(name)
    data.from_pydata([native(v) for v in vertices], [], faces)
    data.materials.append(materials[material])
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    for poly in data.polygons:
        poly.use_smooth = smooth or bevel > 0
    if bevel:
        mod = obj.modifiers.new('Machined radius', 'BEVEL')
        mod.width = bevel
        mod.segments = 3 if bevel > .016 else 2
        mod.harden_normals = True
        mod.limit_method = 'ANGLE'
        mod.miter_outer = 'MITER_ARC'
        normals = obj.modifiers.new('Face-weighted normals', 'WEIGHTED_NORMAL')
        normals.mode = 'FACE_AREA'
        normals.keep_sharp = True
    return obj


def sweep(name, loops, material, bevel=0, smooth=False, closed=False):
    sides = len(loops[0])
    vertices = [v for loop in loops for v in loop]
    faces = []
    for layer in range(len(loops) if closed else len(loops) - 1):
        a, b = layer * sides, ((layer + 1) % len(loops)) * sides
        for i in range(sides):
            j = (i + 1) % sides
            faces.append((a + i, a + j, b + j, b + i))
    if not closed:
        faces += [tuple(range(sides)), tuple(range(len(vertices) - sides, len(vertices)))]
    return part(name, vertices, faces, material, bevel, smooth)


def box(name, at, dims, mat, bevel=.014, yaw=0, pitch=0, roll=0):
    rotate = Matrix.Rotation(yaw, 3, 'Y') @ Matrix.Rotation(pitch, 3, 'X') @ Matrix.Rotation(roll, 3, 'Z')
    dx, dy, dz = (v / 2 for v in dims)
    square = [(-dx, -dy), (dx, -dy), (dx, dy), (-dx, dy)]
    return sweep(name, [[Vector(at) + rotate @ Vector((x, y, z)) for x, y in square] for z in (-dz, dz)], mat, bevel)


def lathe(name, at, axis, profile, mat, sides=36, loop=False):
    a = Vector(axis).normalized()
    u = a.cross(Vector((0, 1, 0) if abs(a.y) < .85 else (0, 0, 1))).normalized()
    v = a.cross(u)
    angles = [u * cos(i * tau / sides) + v * sin(i * tau / sides) for i in range(sides)]

    def rim(d, r):
        return [Vector(at) + a * d + radial * r for radial in angles]

    return sweep(name, [rim(d, r) for d, r in profile], mat, smooth=True, closed=loop)


def rod(name, start, end, radius, mat, sides=24, bevel=.012):
    length = (Vector(end) - Vector(start)).length
    b = min(bevel, length * .23, radius * .36)
    if sides <= 8:
        a = (Vector(end) - Vector(start)).normalized()
        u = a.cross(Vector((0, 1, 0) if abs(a.y) < .85 else (0, 0, 1))).normalized()
        v = a.cross(u)
        return sweep(name, [[Vector(p) + radius * (u * cos(j * tau / sides) + v * sin(j * tau / sides))
                             for j in range(sides)] for p in (start, end)], mat, bevel=b)
    return lathe(name, start, Vector(end) - Vector(start),
                 [(0, radius - b), (b, radius), (length - b, radius), (length, radius - b)], mat, sides)


def ring(name, at, axis, outer, inner, depth, mat, sides=36):
    half = depth * .5
    r = min(depth * .19, (outer - inner) * .18)
    return lathe(name, at, axis, [(-half, inner + r), (-half, outer - r), (-half + r, outer),
                                  (half - r, outer), (half, outer - r), (half, inner + r),
                                  (half - r, inner), (-half + r, inner)], mat, sides, loop=True)


def beam(name, start, end, width, depth, mat, bevel=.012):
    a = (Vector(end) - Vector(start)).normalized()
    u = a.cross(Vector((0, 0, 1) if abs(a.z) < .85 else (0, 1, 0))).normalized()
    v = a.cross(u)
    corners = [u * x * width * .5 + v * y * depth * .5 for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    return sweep(name, [[Vector(p) + c for c in corners] for p in (start, end)], mat, bevel)


def hose(name, path, radius, mat, sides=14, soft=False):
    points = [Vector(p) for p in path]
    if soft:
        points = [points[0], *points, points[-1]]
        curve = []
        for i in range(1, len(points) - 2):
            a, b, c, d = points[i - 1:i + 3]
            for step in range(5):
                t = step / 5
                curve.append(.5 * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t +
                                   (-a + 3 * b - 3 * c + d) * t * t * t))
        points = [*curve, points[-1]]
    loops = []
    for i, p in enumerate(points):
        a = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        u = a.cross(Vector((1, 0, 0) if abs(a.x) < .92 else (0, 0, 1))).normalized()
        v = a.cross(u)
        loops.append([p + radius * (u * cos(k * tau / sides) + v * sin(k * tau / sides)) for k in range(sides)])
    return sweep(name, loops, mat, smooth=True)


def bolt(at, axis=(0, 1, 0), r=.040):
    base, normal = Vector(at), Vector(axis)
    rod('Flanged washer', base, base + normal * r * .28, r * 1.35, 'Cast', 12, .004)
    rod('Hex head', base + normal * r * .23, base + normal * r * .82, r, 'Machined', 6, .004)


def valve_wheel(center, axis, radius=.19, mat='Oxide'):
    ring('Valve rim', center, axis, radius, radius * .76, .042, mat, 28)
    a = Vector(axis).normalized()
    u = a.cross(Vector((0, 1, 0) if abs(a.y) < .85 else (0, 0, 1))).normalized()
    v = a.cross(u)
    c = Vector(center)
    rod('Valve stem', c - a * .14, c + a * .06, radius * .20, 'Machined', 14, .005)
    for i in range(4):
        ang = i * tau / 4
        spoke_dir = u * cos(ang) + v * sin(ang)
        rod('Valve spoke', c, c + spoke_dir * (radius * .84), .016, mat, 10, .003)


def dome_pendant_lamp(x, y, z):
    """Authentic spun-enamel industrial bell/dome pendant lamp with cooling fins & glowing bulb."""
    rod('Lamp conduit stem', (x, y + .34, z), (x, y + 2.35, z), .030, 'Cast', 14, .006)
    # Cast finned ballast housing
    lathe('Lamp ballast housing', (x, y, z), (0, 1, 0), [
        (.38, .08), (.36, .14), (.26, .16), (.22, .12), (.16, .15),
    ], 'Cast', 28)
    # Curved spun-enamel bell reflector shade (closed thick shell via loop=True)
    lathe('Spun enamel bell shade', (x, y, z), (0, 1, 0), [
        (.18, .15), (.13, .28), (.03, .42), (-.11, .50), (-.14, .52),
        (-.16, .50), (-.13, .46), (.01, .38), (.11, .24), (.15, .13),
    ], 'EnamelDark', 36, loop=True)
    # Glowing frosted glass diffuser bulb tucked inside the bell
    lathe('Warm diffuser globe', (x, y, z), (0, 1, 0), [
        (.10, .06), (.04, .16), (-.06, .19), (-.15, .16), (-.20, .08), (-.21, .02),
    ], 'Cold', 28)
    # Protective wire cage ring underneath shade
    ring('Shade wire guard', (x, y - .15, z), (0, 1, 0), .49, .45, .024, 'Machined', 32)


def wall_exhaust_fan(cx, cy, cz, radius=.88):
    """Large circular industrial wall exhaust fan with curved shroud, hub & pitched blades."""
    ring('Fan outer cowling', (cx, cy, cz), (0, 0, 1), radius + .10, radius - .02, .36, 'Cast', 40)
    ring('Fan inner trim', (cx, cy, cz + .16), (0, 0, 1), radius + .14, radius + .02, .08, 'Ochre', 40)
    rod('Fan recessed backing', (cx, cy, cz - .24), (cx, cy, cz - .16), radius, 'Ink', 36, .01)
    rod('Fan motor hub', (cx, cy, cz - .18), (cx, cy, cz + .08), radius * .24, 'EnamelDark', 28, .025)
    for i in range(6):
        ang = i * tau / 6 + .25
        # Swept pitched fan blade
        bx = cx + cos(ang) * (radius * .54)
        by = cy + sin(ang) * (radius * .54)
        box('Fan impeller blade', (bx, by, cz - .03), (radius * .68, radius * .24, .035),
            'Machined', .008, pitch=.38, roll=ang)
    for i in range(8):
        a = i * tau / 8
        bolt((cx + (radius + .08) * cos(a), cy + (radius + .08) * sin(a), cz + .20), (0, 0, 1), .030)
    # Safety protective cross-bars over fan face
    for i in range(2):
        a = i * pi / 2 + pi / 4
        beam('Fan safety grille', (cx - cos(a) * radius, cy - sin(a) * radius, cz + .17),
             (cx + cos(a) * radius, cy + sin(a) * radius, cz + .17), .032, .032, 'Cast', .006)


# ==============================================================================
# 1. REFINED 3D SERVICE BAY (Vaulted 3D Furnace, Dome Lamps, Exhaust Fans, Catwalk)
# ==============================================================================
def service_bay():
    # --- Poured Concrete Floor Bays & Heavy Rails ---
    box('Concrete foundation', (0, -.304, -1), (60, .43, 25), 'SlabDark', .03)
    for col in range(-7, 8):
        for row in range(-3, 5):
            box('Poured floor bay', (col * 3.84, -.140, row * 2.70), (3.810, .238, 2.674),
                'BaySlab' if (col + 2 * row) % 5 != 0 else 'BaySlabDark', .016)
    for i in range(7):
        box('Lift aisle stop mark', (2.31 + i * .49, -.018, 2.24), (.28, .008, .12), 'Ochre', .002, yaw=.42)
    for x in (-1.16, 1.16):
        for y, w, h, finish in ((-.008, .25, .058, 'Cast'), (.024, .068, .066, 'Machined'), (.056, .114, .038, 'Cast')):
            box('Rolled guide rail', (x, y, -.40), (w, h, 15.8), finish, .010)
        for i in range(15):
            z = -7.52 + i * .91
            box('Cast rail chair', (x, .003, z), (.40, .058, .23), 'Cast', .016)
            if i < 11:
                for side in (-1, 1):
                    bolt((x + side * .15, .031, z), r=.038)
    for x in (-3.06, 3.06):
        for z in (-6.6, -2.5, 1.4, 5.1):
            box('Drain frame', (x, .005, z), (.44, .082, 1.26), 'Cast', .016)
            box('Drain cavity', (x, .046, z), (.33, .016, 1.12), 'Ink', .008)
            for i in range(10):
                box('Duct grate', (x, .064, z + (i - 4.5) * .111), (.34, .042, .036), 'Machined', .006)

    # --- Architectural Back Wall with Pilasters, Upper Catwalk & Exhaust Fans ---
    box('Wall backing left', (-16.8, 4.9, -8.25), (24.8, 10.0, .48), 'SlabDark', .028)
    box('Wall backing right', (14.8, 4.9, -8.25), (24.5, 10.0, .48), 'SlabDark', .028)
    box('Wall backing header', (-.93, 7.4, -8.25), (7.6, 5.0, .48), 'SlabDark', .028)
    box('Concrete plinth left', (-16.8, .36, -7.86), (24.4, .74, .46), 'Slab', .032)
    box('Concrete plinth right', (14.6, .36, -7.86), (23.8, .74, .46), 'Slab', .032)

    for col_x in (-18.2, -14.2, -10.2, -6.2, 4.2, 8.2, 12.2, 16.2):
        box('Column base plate', (col_x, .10, -7.52), (.72, .20, .74), 'Cast', .022)
        box('Column web', (col_x, 4.5, -7.64), (.26, 8.8, .38), 'Cast', .022)
        box('Column front flange', (col_x, 4.5, -7.42), (.48, 8.8, .09), 'Cast', .016)
        box('Column hazard bumper', (col_x, .78, -7.36), (.42, .86, .08), 'Ochre', .018)
        for bx in (-.22, .22):
            bolt((col_x + bx, .20, -7.24), r=.036)
        mid_x = col_x + 2.0
        if mid_x < -5.2 or mid_x > 3.2:
            box('Bay backing plate', (mid_x, 3.8, -7.98), (3.68, 6.8, .12), 'SlabDark', .016)
            for rib in range(5):
                box('Vertical wall rib', (mid_x + (rib - 2) * .68, 3.8, -7.88), (.085, 6.4, .095), 'Cast', .010)
            for gy in (2.35, 5.15):
                box('Horizontal wall girt', (mid_x, gy, -7.72), (3.72, .22, .22), 'Cast', .018)
            beam('Diagonal wall brace', (col_x + .25, 2.45, -7.70), (col_x + 3.75, 5.05, -7.70), .11, .11, 'Cast', .012)

    # Large circular industrial wall exhaust fans breaking up upper right bay wall (keep screen-left clean behind title)
    wall_exhaust_fan(-8.2, 4.25, -7.68, .86)
    wall_exhaust_fan(-12.2, 4.25, -7.68, .86)

    # Continuous twin heavy copper & iron steam mains with flanged joints & valve wheels
    for x0, x1 in ((-19.5, -5.25), (3.35, 18.0)):
        rod('Upper copper steam main', (x0, 2.95, -7.32), (x1, 2.95, -7.32), .140, 'Copper', 24, .016)
        rod('Lower iron return pipe', (x0, 2.44, -7.36), (x1, 2.44, -7.36), .105, 'Oxide', 20, .014)
        step_x = x0 + 1.8
        while step_x < x1 - .8:
            ring('Pipe flange upper', (step_x, 2.95, -7.32), (1, 0, 0), .200, .138, .08, 'Cast', 22)
            ring('Pipe flange lower', (step_x, 2.44, -7.36), (1, 0, 0), .158, .102, .07, 'Cast', 20)
            box('Pipe wall bracket', (step_x, 2.70, -7.56), (.16, .86, .44), 'Cast', .014)
            step_x += 3.6
    valve_wheel((-8.2, 2.95, -7.08), (0, 0, 1), .22, 'Ochre')
    valve_wheel((-12.2, 2.44, -7.14), (0, 0, 1), .19, 'Oxide')

    # Upper industrial catwalk deck & tubular handrail running across the upper wall
    box('Upper catwalk deck', (-1.0, 5.58, -6.72), (38.0, .24, 1.12), 'Cast', .024)
    box('Catwalk yellow toe board', (-1.0, 5.78, -6.18), (38.0, .18, .05), 'Ochre', .006)
    rod('Catwalk top handrail', (-19.5, 6.52, -6.20), (17.5, 6.52, -6.20), .034, 'Machined', 14, .006)
    rod('Catwalk mid handrail', (-19.5, 6.14, -6.20), (17.5, 6.14, -6.20), .026, 'Cast', 12, .005)
    for rx in range(-18, 18, 3):
        rod('Catwalk stanchion', (rx, 5.66, -6.20), (rx, 6.54, -6.20), .030, 'Cast', 12, .005)

    # --- DEEP 3D VAULTED REFRACTORY FURNACE CHAMBER (Rich dark brick + recessed molten glow — zero blown-out white!) ---
    fcx = -.93
    box('Furnace chamber floor', (fcx, .04, -10.5), (7.8, .28, 6.2), 'SlabDark', .02)
    # Recessed narrow molten iron hearth channel on floor (emits rich warm orange underlight without blinding white)
    box('Furnace molten channel', (fcx, .20, -10.2), (5.2, .12, 2.4), 'Heat', .02)
    # Deep dark firebrick back wall & curved refractory vault ribs (Oxide/Cast, NOT blinding Heat wall!)
    box('Furnace refractory back', (fcx, 2.8, -13.3), (7.8, 6.0, .55), 'Oxide', .03)
    for row_y in (.6, 1.4, 2.2, 3.0):
        box('Refractory brick ledge', (fcx, row_y, -12.95), (6.8, .22, .24), 'Cast', .02)
    for side in (-1, 1):
        box('Furnace side wall', (fcx + side * 3.72, 2.8, -10.5), (.52, 6.0, 6.0), 'Oxide', .03)
        for pz in (-8.5, -10.0, -11.5):
            rod('Furnace cooling riser', (fcx + side * 3.20, .2, pz), (fcx + side * 3.20, 4.7, pz), .17, 'Cast', 20, .018)
            ring('Riser copper collar', (fcx + side * 3.20, 1.9, pz), (0, 1, 0), .23, .17, .14, 'Copper', 20)
    # Curved steel/brick interior arch ribs spanning the furnace ceiling
    for pz in (-8.8, -10.6, -12.2):
        ring('Furnace vault arch', (fcx, 2.2, pz), (0, 0, 1), 3.65, 3.15, .42, 'Cast', 32)
    box('Furnace ceiling slab', (fcx, 5.55, -10.5), (7.8, .55, 6.2), 'Cast', .03)

    # --- Heavy Portal Frame & Articulated Rolling Shutter ---
    for x in (-4.92, 3.05):
        box('Mast footing', (x, .21, -6.78), (.82, .44, .86), 'Slab', .042)
        beam('Portal section web', (x, .35, -6.78), (x, 5.95, -6.78), .30, .40, 'Cast', .028)
        for z in (-7.00, -6.54):
            beam('Portal flange', (x, .35, z), (x, 5.92, z), .58, .11, 'Machined', .016)
        box('Collision post guard', (x, .82, -6.50), (.46, 1.06, .16), 'Ochre', .040)
        beam('Corner gusset', (x, 4.48, -6.72), (x * .76, 5.56, -6.72), .18, .30, 'Cast', .020)
        for y in (1.33, 4.82, 5.34):
            for offset in (-.15, .15):
                bolt((x + offset, y, -6.47), (0, 0, 1), .058)
    box('Portal head beam', (fcx, 5.60, -6.73), (8.68, .56, .52), 'Cast', .042)
    box('Head beam bottom flange', (fcx, 5.30, -6.73), (8.56, .10, .62), 'Machined', .014)
    box('Shutter hood', (fcx, 4.94, -7.19), (7.36, .48, .52), 'EnamelDark', .044)
    rod('Shutter drive motor', (3.28, 4.94, -7.19), (3.88, 4.94, -7.19), .22, 'Enamel', 24, .022)
    for i in range(6):
        y = 3.24 + i * .278
        box('Rolling shutter skin', (fcx, y, -7.19), (6.84, .254, .20), 'EnamelDark', .018, pitch=.055)
        box('Shutter lip', (fcx, y - .114, -7.07), (6.80, .036, .056), 'Cast', .008)
    box('Weighted shutter sill', (fcx, 3.08, -7.13), (6.98, .15, .26), 'Ochre', .024)
    for i in range(5):
        x = -3.96 + i * 1.47
        box('Furnace mouth mullion', (x, 1.50, -7.35), (.105, 2.96, .14), 'Cast', .016)
        box('Recessed hearth grate', (x + .48, .17, -7.35), (.82, .10, .13), 'Heat', .020)

    # --- Authentic Spun-Enamel Circular Bell Industrial Pendant Lamps (Zero blocky bars, clean behind title!) ---
    for lx, lz in ((-1.1, -3.6), (-6.8, -4.4), (-11.4, -4.6)):
        dome_pendant_lamp(lx, 4.42, lz)


# ==============================================================================
# 2. ULTRA-DETAILED X-SKILL HEAVY GANTRY DROP-HAMMER PRESS STATION
#    Faithfully embodies the game's iconic X-skill (DropHammerRig) at AAA hard-surface
#    mechanical density: riveted open-web gantry columns, multi-plate bolted crown,
#    triple overhead cylinders, ochre hazard-striped hammer shoulders, glowing exhaust
#    louvers, triple induction coils with hot seams, milled striking toes & bolted anvil.
# ==============================================================================
def forge_press_frame():
    # --- Multi-Tiered Bolted Cast-Iron Floor Bedplate & Heavy Ribbed Anvil Pedestal ---
    box('Press anchor floor plate', (0, .09, 0), (3.88, .18, 2.04), 'SlabDark', .018)
    box('Press machined bed flange', (0, .24, 0), (3.56, .14, 1.82), 'Cast', .014)
    # Front safety threshold lip with yellow hazard bar & steel tread cleats
    box('Front threshold hazard strip', (0, .24, .95), (2.42, .12, .14), 'Ochre', .010)
    for ti in range(-3, 4):
        box('Threshold tread cleat', (ti * .32, .31, .95), (.12, .025, .10), 'Cast', .004)
    # 8 heavy floor foundation anchor bolts & corner clamping gussets
    for sx in (-1.78, -1.24, 1.24, 1.78):
        for sz in (-.84, .84):
            bolt((sx, .18, sz), r=.044)

    # Stepped bolted cast-steel anvil bolster (crisp beveled hard-surface, NOT a smooth rubber cone!)
    box('Anvil lower bolster', (0, .44, 0), (1.68, .32, 1.38), 'Cast', .016)
    box('Anvil middle pedestal', (0, .70, 0), (1.36, .26, 1.12), 'EnamelDark', .014)
    # 8 radial structural steel gusset ribs bracing the anvil bolster
    for sx in (-1, 1):
        for sz in (-.42, .42):
            beam('Anvil buttress rib X', (sx * .82, .34, sz), (sx * .62, .80, sz), .085, .12, 'Cast', .008)
        for sx2 in (-.48, .48):
            beam('Anvil buttress rib Z', (sx2, .34, sx * .68), (sx2, .80, sx * .50), .12, .085, 'Cast', .008)
    # Precision machined upper anvil die block with recessed T-slots & clamp dogs
    box('Anvil die backing plate', (0, .89, 0), (1.28, .14, 1.04), 'Machined', .012)
    box('Hardened steel anvil die', (0, 1.02, 0), (1.06, .14, .86), 'Cast', .010)
    for sx in (-.56, .56):
        for sz in (-.34, .34):
            box('Die clamp dog', (sx, 1.02, sz), (.16, .10, .14), 'Ochre', .008)
            bolt((sx, 1.07, sz), r=.030)

    # Detailed glowing hot-forged heavy gear rotor blank resting on the anvil die (NOT a smooth yellow pancake!)
    ring('Hot forged gear rim', (0, 1.14, 0), (0, 1, 0), .36, .18, .12, 'Heat', 24)
    ring('Forged dark oxide hub', (0, 1.145, 0), (0, 1, 0), .20, .09, .13, 'Oxide', 20)
    for gi in range(10):
        ang = gi * tau / 10
        gx, gz = cos(ang) * .37, sin(ang) * .37
        box('Hot forged gear tooth', (gx, 1.14, gz), (.095, .105, .075), 'Heat', .006, yaw=-ang)

    # --- Intricate Open-Web Riveted Box-Girder Gantry Columns (Left & Right) ---
    for side in (-1, 1):
        # Tapered inner & outer structural flange columns enclosing a recessed riveted web pocket!
        for fl_z in (-.44, .44):
            beam('Column main corner flange', (side * 1.44, .28, fl_z), (side * 1.24, 4.52, fl_z * .84),
                 .22, .16, 'EnamelDark', .012)
            beam('Column machined edge strip', (side * 1.54, .36, fl_z * .98), (side * 1.34, 4.46, fl_z * .83),
                 .045, .11, 'Machined', .005)
        # Recessed inner structural web plate & outer backplate creating real depth
        beam('Column central steel web', (side * 1.34, .30, 0), (side * 1.18, 4.50, 0), .12, .72, 'Cast', .008)
        beam('Column inner guide backing', (side * 1.10, .34, 0), (side * 1.04, 4.48, 0), .14, .62, 'EnamelDark', .010)
        # 5 horizontal structural stiffener diaphragms + side rivets up the column height!
        for hy, hx, hz in ((.92, 1.40, .86), (1.76, 1.36, .82), (2.60, 1.31, .78), (3.44, 1.27, .74), (4.16, 1.24, .71)):
            box('Column web diaphragm', (side * hx, hy, 0), (.34, .09, hz), 'Cast', .008)
            for sz in (-hz * .44, hz * .44):
                bolt((side * (hx + .13), hy, sz), (side, 0, 0), .028)
                bolt((side * hx, hy, sz * 1.08), (0, 0, 1 if sz > 0 else -1), .026)
        # Heavy lower foot gusset brackets & safety hazard bumper plate
        box('Column bolted foot shoe', (side * 1.44, .40, 0), (.66, .22, 1.12), 'Cast', .014)
        for sz in (-.42, 0, .42):
            bolt((side * 1.66, .51, sz), r=.034)
        box('Column lower hazard bumper', (side * 1.44, .82, .48), (.36, .66, .08), 'Ochre', .010)
        for si in range(-1, 2):
            box('Bumper warning slash', (side * 1.44, .82 + si * .18, .52), (.26, .065, .025), 'Ink', .003, roll=.36)
        # Heavy upper knee gusset plates joining column to gantry crown
        for fz in (-.40, .40):
            beam('Upper crown knee gusset', (side * 1.12, 3.86, fz), (side * .64, 4.48, fz), .12, .12, 'Cast', .008)

        # Precision vertical chromed slide guide column with bolted top & bottom pillow blocks (x = ±0.92)
        rod('Inner slide guide column', (side * .92, .42, 0), (side * .92, 4.50, 0), .082, 'Edge', 24, .010)
        for py in (.54, 4.38):
            box('Guide rail pillow block', (side * .96, py, 0), (.32, .20, .34), 'Machined', .010)
            for sz in (-.11, .11):
                bolt((side * .96, py, sz + (.17 if sz > 0 else -.17)), (0, 0, 1 if sz > 0 else -1), .024)

        # Side hydraulic accumulator bottle + gauge dial + copper piping + multi-spoke valve wheel
        rod('Side accumulator bottle', (side * 1.68, 1.24, .08), (side * 1.68, 2.52, .08), .185, 'Oxide', 28, .042)
        for ry in (1.46, 1.88, 2.30):
            ring('Bottle clamp band', (side * 1.68, ry, .08), (0, 1, 0), .212, .182, .058, 'Cast', 24)
            box('Clamp mounting lug', (side * 1.54, ry, .08), (.18, .065, .16), 'Cast', .006)
        # Crisp pressure gauge cluster mounted above accumulator
        rod('Accumulator pressure gauge', (side * 1.68, 2.74, .22), (side * 1.68, 2.74, .34), .13, 'Machined', 22, .010)
        rod('Gauge ceramic face', (side * 1.68, 2.74, .33), (side * 1.68, 2.74, .355), .098, 'Ceramic', 22, .004)
        box('Gauge needle', (side * 1.68, 2.76, .362), (.018, .072, .010), 'Pilot', .002, roll=-side * .48)
        valve_wheel((side * 1.72, 1.88, .34), (0, 0, 1), .15, 'Ochre')
        # Copper high-pressure hydraulic feed pipes running cleanly up to crown drive manifold
        hose('Press copper hydraulic line', [
            (side * 1.68, 2.52, .08), (side * 1.68, 3.25, -.08),
            (side * 1.58, 4.32, -.12), (side * 1.48, 5.18, -.08), (side * .96, 5.42, -.04),
        ], .052, 'Copper', 16, soft=True)
        for fy in (3.10, 4.10):
            ring('Hydraulic pipe union', (side * 1.64, fy, -.10), (0, 1, 0), .088, .048, .065, 'Machined', 18)

    # --- Crisp Multi-Plate Riveted Box-Girder Gantry Crown Bridge (Zero Blobby Mesh!) ---
    box('Crown lower flange plate', (0, 4.54, 0), (3.32, .16, 1.32), 'Cast', .012)
    box('Crown underside wear plate', (0, 4.44, 0), (2.78, .06, 1.12), 'Machined', .006)
    box('Crown main recessed web', (0, 4.90, 0), (2.96, .58, .98), 'EnamelDark', .012)
    box('Crown upper flange plate', (0, 5.26, 0), (3.40, .16, 1.38), 'Cast', .012)
    box('Crown top hazard trim', (0, 5.36, .66), (3.16, .06, .08), 'Ochre', .006)
    # 6 crisp vertical I-beam stiffener ribs & flange bolts across front & rear of the crown!
    for rx in (-1.36, -.82, -.28, .28, .82, 1.36):
        box('Crown vertical stiffener', (rx, 4.90, 0), (.11, .58, 1.24), 'Cast', .008)
        for fz in (-.62, .62):
            bolt((rx, 4.54, fz + (.05 if fz > 0 else -.05)), (0, 0, 1 if fz > 0 else -1), .030)
            bolt((rx, 5.26, fz + (.07 if fz > 0 else -.07)), (0, 0, 1 if fz > 0 else -1), .030)
    # Central riveted foundry ID plate + twin recessed amber status lamps on crown front
    box('Crown badge backing', (0, 4.90, .54), (.46, .34, .09), 'Ochre', .008)
    box('Crown badge face', (0, 4.90, .58), (.36, .22, .04), 'Ink', .004)
    for sx in (-1.08, 1.08):
        box('Crown work lamp hood', (sx, 4.90, .54), (.22, .20, .14), 'Cast', .008)
        rod('Crown amber lens', (sx, 4.90, .56), (sx, 4.90, .62), .062, 'Heat', 18, .006)

    # --- Heavy Triple-Cylinder Hydraulic & Hoist Sheave Drive Assembly (y = 5.32 .. 6.82) ---
    # Central main finned hydraulic barrel
    box('Main cylinder square plinth', (0, 5.42, 0), (1.16, .18, 1.16), 'Cast', .012)
    for sx in (-.46, .46):
        for sz in (-.46, .46):
            bolt((sx, 5.51, sz), r=.032)
    rod('Main hydraulic barrel', (0, 5.46, 0), (0, 6.62, 0), .44, 'Enamel', 36, .024)
    for fy in (5.66, 5.88, 6.10, 6.32):
        ring('Cylinder cooling fin', (0, fy, 0), (0, 1, 0), .54, .43, .052, 'Cast', 36)
    ring('Cylinder top cap flange', (0, 6.56, 0), (0, 1, 0), .58, .38, .14, 'Machined', 36)
    for i in range(12):
        a = i * tau / 12
        bolt((.49 * cos(a), 6.63, .49 * sin(a)), (0, 1, 0), .028)
    rod('Central pressure dome cap', (0, 6.62, 0), (0, 6.84, 0), .24, 'Cast', 24, .024)
    ring('Lower hydraulic gland seal', (0, 4.38, 0), (0, 1, 0), .44, .22, .20, 'Machined', 32)

    # Twin flanking auxiliary stabilizer cylinders & grooved steel pulley sheaves (x = ±0.78)
    for side in (-1, 1):
        rod('Aux stabilizer cylinder', (side * .78, 5.32, 0), (side * .78, 6.26, 0), .185, 'Cast', 24, .016)
        for fy in (5.56, 5.92):
            ring('Aux cylinder copper band', (side * .78, fy, 0), (0, 1, 0), .215, .180, .055, 'Copper', 24)
        ring('Aux cylinder top flange', (side * .78, 6.24, 0), (0, 1, 0), .24, .12, .08, 'Machined', 24)
        bolt((side * .78, 6.28, 0), r=.042)
        ring('Aux lower gland', (side * .78, 4.40, 0), (0, 1, 0), .15, .075, .14, 'Machined', 20)
        # Grooved overhead hoist sheave bracket mounted on front/rear crown shoulders
        for fz in (-.52, .52):
            box('Sheave cheek bracket', (side * 1.24, 5.56, fz), (.10, .44, .26), 'Cast', .008)
        ring('Grooved steel sheave wheel', (side * 1.24, 5.66, 0), (1, 0, 0), .26, .11, .16, 'Machined', 28)
        rod('Sheave axle pin', (side * 1.12, 5.66, 0), (side * 1.36, 5.66, 0), .058, 'Ochre', 16, .006)
    # Curved top copper crossover hydraulic manifold bridging main & auxiliary cylinders
    hose('Top crossover manifold', [
        (-.78, 6.18, .0), (-.72, 6.72, .0), (0.0, 6.96, .0), (.72, 6.72, .0), (.78, 6.18, .0),
    ], .056, 'Copper', 16, soft=True)


def forge_hammer_head():
    """Iconic X-Skill Heavy Drop-Hammer Head (DropHammerRig silhouette at AAA mechanical fidelity).

    Origin y = 0 sits at the hammer striking face (lowest y = 1.18 strikes hot forged gear; highest y = 3.10).
    """
    # --- 1. Massive Blunted Hardened Steel Striking Die + 6 Milled Impact Toes (y = 0.00 .. 0.34) ---
    box('Ground hardened die edge', (0, .055, 0), (1.34, .11, .94), 'Machined', .010)
    box('Blunted cast steel die', (0, .215, 0), (1.46, .23, 1.04), 'Cast', .016)
    box('Die upper flange rim', (0, .35, 0), (1.36, .06, .96), 'Machined', .008)
    # 6 Milled steel impact toes / claws projecting along front & rear lower lips (iconic DropHammerRig detail!)
    for side_z in (-1, 1):
        for tx in (-.46, 0.0, .46):
            box('Milled striking toe', (tx, .13, side_z * .54), (.22, .18, .12), 'Machined', .008)
            bolt((tx, .15, side_z * .60), (0, 0, side_z), .022)

    # --- 2. Triple Induction Coil Windings + Glowing Hot Seams + 4 Angled Cage Struts (y = 0.36 .. 0.84) ---
    rod('Central induction core', (0, .36, 0), (0, .88, 0), .44, 'Machined', 32, .012)
    for ci in range(3):
        cy = .45 + ci * .14
        ring('Induction winding coil', (0, cy, 0), (0, 1, 0), .58, .43, .068, 'Rubber', 32)
        ring('Superheated hot seam', (0, cy + .056, 0), (0, 1, 0), .56, .45, .034, 'Heat', 32)
    # 4 Heavy angled machined cage struts bracing the striking die to the yellow press shoulders
    for side_x in (-1, 1):
        for side_z in (-1, 1):
            beam('Armored cage strut', (side_x * .62, .32, side_z * .42), (side_x * .72, .88, side_z * .38),
                 .11, .11, 'Machined', .008)
            bolt((side_x * .64, .36, side_z * .48), (0, 0, side_z), .022)

    # --- 3. Iconic Ochre-Yellow Armored Press Shoulders + Hazard Stripes + Glowing Exhaust Louvers (y = 0.84 .. 1.44) ---
    box('Shoulder lower armor chassis', (0, .90, 0), (1.50, .14, 1.04), 'Cast', .012)
    box('Ochre armored press shoulders', (0, 1.15, 0), (1.54, .40, 1.06), 'Ochre', .016)
    box('Shoulder upper armor deck', (0, 1.38, 0), (1.42, .09, .96), 'Cast', .010)
    # 3 Diagonal dark-steel warning slashes across front & back yellow shoulder faces (signature X-skill motif!)
    for side_z in (-1, 1):
        for sx in (-.44, 0.0, .44):
            box('Shoulder warning slash', (sx, 1.19, side_z * .54), (.14, .24, .032), 'Ink', .004, roll=-.38)
        # 3 Recessed Superheated Glowing Orange Exhaust Louvers tucked under the shoulder rim!
        for vx in (-.42, 0.0, .42):
            box('Exhaust louver bezel', (vx, .92, side_z * .53), (.28, .14, .065), 'Cast', .006)
            box('Superheated exhaust vane', (vx, .92, side_z * .555), (.21, .085, .035), 'Heat', .004)
        # Perimeter armor rivets on shoulders
        for bx in (-.68, -.22, .22, .68):
            bolt((bx, 1.33, side_z * .535), (0, 0, side_z), .022)

    # Heavy cast-steel side end caps & upper lifting shackles
    for side in (-1, 1):
        box('Shoulder heavy end cap', (side * .81, 1.14, 0), (.14, .46, .88), 'Cast', .012)
        for fz in (-.30, .30):
            bolt((side * .88, 1.14, fz), (side, 0, 0), .026)
        # Top lifting clevis shackle ears (echoing DropHammerRig hoist shackles)
        box('Shackle clevis bracket', (side * .56, 1.49, 0), (.18, .20, .24), 'Machined', .010)
        rod('Shackle pin', (side * .56, 1.54, -.16), (side * .56, 1.54, .16), .045, 'Copper', 16, .005)

    # --- 4. Precision Slide Guide Bushings Riding on Frame Columns (x = ±0.92) ---
    for side in (-1, 1):
        rod('Slide guide bushing', (side * .92, .72, 0), (side * .92, 1.38, 0), .142, 'Machined', 24, .012)
        box('Bushing bridge web', (side * .82, 1.05, 0), (.22, .56, .24), 'Cast', .008)
        for wy in (.74, 1.36):
            ring('Bushing copper wiper', (side * .92, wy, 0), (0, 1, 0), .162, .132, .048, 'Copper', 24)
        for by in (.88, 1.22):
            bolt((side * .92, by, .14), (0, 0, 1), .022)

    # --- 5. Continuous Telescoping Main & Auxiliary Chromed Piston Rams (Never Detaches!) ---
    ring('Ram main flange boss', (0, 1.44, 0), (0, 1, 0), .38, .22, .16, 'Machined', 28)
    for i in range(8):
        a = i * tau / 8
        bolt((.31 * cos(a), 1.52, .31 * sin(a)), (0, 1, 0), .024)
    rod('Main chromed piston ram', (0, 1.42, 0), (0, 3.72, 0), .22, 'Edge', 32, .014)
    for side in (-1, 1):
        ring('Aux ram collar', (side * .78, 1.42, 0), (0, 1, 0), .14, .075, .10, 'Machined', 20)
        rod('Aux chromed stabilizer rod', (side * .78, 1.42, 0), (side * .78, 3.40, 0), .075, 'Edge', 20, .008)


# ==============================================================================
# 3. HIGH-DETAIL HORIZONTAL HEAVY STEAM BOILER (Curved Riveted Pressure Vessel)
# ==============================================================================
def heavy_steam_boiler():
    for sx in (-1.05, 1.05):
        box('Boiler saddle plinth', (sx, .38, 0), (.56, .76, 1.98), 'Slab', .034)
        box('Boiler saddle cradle', (sx, .86, 0), (.42, .38, 1.88), 'Cast', .024)
    lathe('Pressure boiler drum', (0, 1.72, 0), (1, 0, 0), [
        (-2.12, .06), (-2.04, .46), (-1.88, .80), (-1.62, 1.02), (-1.45, 1.06),
        (1.45, 1.06), (1.62, 1.02), (1.88, .80), (2.04, .46), (2.12, .06),
    ], 'Oxide', 44)
    for sx in (-1.35, -.45, .45, 1.35):
        ring('Boiler belly band', (sx, 1.72, 0), (1, 0, 0), 1.11, 1.04, .12, 'Cast', 40)
        for i in range(12):
            a = i * tau / 12
            bolt((sx, 1.72 + 1.10 * cos(a), 1.10 * sin(a)), (0, cos(a), sin(a)), .026)
    rod('Steam collector dome', (0, 2.68, 0), (0, 3.24, 0), .44, 'EnamelDark', 32, .032)
    ring('Steam dome flange', (0, 3.20, 0), (0, 1, 0), .50, .40, .10, 'Cast', 28)
    for sx in (-.72, .72):
        rod('Safety valve stack', (sx, 2.72, 0), (sx, 3.36, 0), .12, 'Copper', 20, .015)
        ring('Valve cap', (sx, 3.32, 0), (0, 1, 0), .16, .08, .08, 'Ochre', 20)
    for sx in (-1.05, 1.05):
        hose('Copper steam arch', [
            (sx, 2.72, .20), (sx, 3.18, .52), (sx, 2.95, 1.16), (sx, 1.45, 1.24), (sx, .82, 1.05),
        ], .085, 'Copper', 16, soft=True)
    rod('Front manway hatch', (0, 1.72, 1.02), (0, 1.72, 1.22), .42, 'Cast', 28, .026)
    for i in range(8):
        a = i * tau / 8
        bolt((.32 * cos(a), 1.72 + .32 * sin(a), 1.22), (0, 0, 1), .024)
    rod('Pressure gauge housing', (.78, 2.15, 1.04), (.78, 2.15, 1.19), .22, 'Machined', 24, .016)
    rod('Pressure gauge dial', (.78, 2.15, 1.18), (.78, 2.15, 1.21), .17, 'Ceramic', 24, .006)
    box('Gauge needle', (.78, 2.18, 1.22), (.028, .12, .014), 'Pilot', .002, roll=.55)
    valve_wheel((-.76, 1.88, 1.26), (0, 0, 1), .22, 'Ochre')


# ==============================================================================
# 4. AUTHENTIC STEEL-MILL CONICAL HOT-METAL LADLE CAR (Crisp Bogie Suspension + Riveted Deck!)
# ==============================================================================
def heavy_slag_car():
    # Heavy welded flatbed rail chassis with riveted side-sills & twin round spring buffers
    box('Ladle car deck', (0, .56, 0), (2.76, .22, 1.74), 'Cast', .018)
    for sz in (-.88, .88):
        box('Chassis side sill', (0, .56, sz), (2.78, .14, .08), 'EnamelDark', .008)
        for rx in (-1.15, -.68, -.22, .22, .68, 1.15):
            bolt((rx, .56, sz + (.045 if sz > 0 else -.045)), (0, 0, 1 if sz > 0 else -1), .020)
    for sx in (-1.40, 1.40):
        box('End buffer beam', (sx, .54, 0), (.18, .32, 1.78), 'Ochre', .014)
        for sz in (-.56, .56):
            rod('Rail buffer stem', (sx, .54, sz), (sx + (1 if sx > 0 else -1) * .26, .54, sz), .088, 'Machined', 18, .010)
            rod('Rail buffer head', (sx + (1 if sx > 0 else -1) * .24, .54, sz),
                (sx + (1 if sx > 0 else -1) * .32, .54, sz), .155, 'Cast', 24, .016)
            bolt((sx + (1 if sx > 0 else -1) * .10, .64, sz), (1 if sx > 0 else -1, 0, 0), .022)
    # Four flanged cast-steel rail wheels with realistic bolted round journal hubs & coiled spring bogies!
    for sx in (-.88, .88):
        rod('Rail axle', (sx, .34, -.86), (sx, .34, .86), .082, 'Machined', 18, .010)
        for sz in (-.80, .80):
            lathe('Flanged rail wheel', (sx, .34, sz), (0, 0, 1), [
                (-.08, .08), (-.08, .31), (.04, .31), (.05, .36), (.09, .36), (.09, .08),
            ], 'Cast', 32)
            # Crisp circular bolted journal bearing housing (replaces clunky square block!)
            z_out = sz + (.08 if sz > 0 else -.08)
            z_dir = 1 if sz > 0 else -1
            rod('Axle journal drum', (sx, .34, z_out), (sx, .34, z_out + z_dir * .14), .165, 'EnamelDark', 24, .014)
            ring('Journal front flange', (sx, .34, z_out + z_dir * .13), (0, 0, 1), .185, .10, .04, 'Machined', 24)
            rod('Axle end nut', (sx, .34, z_out + z_dir * .14), (sx, .34, z_out + z_dir * .19), .068, 'Cast', 6, .006)
            for bi in range(4):
                ang = bi * tau / 4 + pi / 4
                bolt((sx + .135 * cos(ang), .34 + .135 * sin(ang), z_out + z_dir * .15), (0, 0, z_dir), .016)
    # Bogie suspension side-beam & coiled suspension spring pack on each side
    for sz in (-.94, .94):
        box('Bogie suspension bolster', (0, .40, sz), (1.42, .12, .12), 'Cast', .008)
        for cx in (-.26, .26):
            for cy in (.28, .35, .42):
                ring('Bogie coil spring', (cx, cy, sz), (0, 1, 0), .092, .052, .044, 'Machined', 20)

    # Heavy curved trunnion support pedestals cradling the conical molten-iron ladle
    for sx in (-1.04, 1.04):
        ped_loops = [
            [(sx - .20, .64, -.54), (sx + .20, .64, -.54), (sx + .20, .64, .54), (sx - .20, .64, .54)],
            [(sx - .15, 1.48, -.32), (sx + .15, 1.48, -.32), (sx + .15, 1.48, .32), (sx - .15, 1.48, .32)],
        ]
        sweep('Trunnion pedestal', ped_loops, 'Cast', .016)
        box('Trunnion pedestal rib', (sx, 1.06, 0), (.44, .76, .12), 'EnamelDark', .008)
        rod('Trunnion bearing housing', (sx - .16, 1.54, 0), (sx + .16, 1.54, 0), .24, 'EnamelDark', 28, .018)
        for bi in range(6):
            ang = bi * tau / 6
            bolt((sx + (1 if sx > 0 else -1) * .17, 1.54 + .18 * cos(ang), .18 * sin(ang)), (1 if sx > 0 else -1, 0, 0), .018)
        rod('Ladle trunnion shaft', (sx * .78, 1.54, 0), (sx * 1.24, 1.54, 0), .13, 'Machined', 24, .012)
    # Large external worm-gear tilt handwheel on the +X trunnion
    ring('Tilt gear bull-wheel', (1.20, 1.54, 0), (1, 0, 0), .44, .32, .10, 'Cast', 32)
    valve_wheel((1.30, 1.54, 0), (1, 0, 0), .30, 'Ochre')

    # Authentic 48-sided thick-walled conical cast-steel hot-metal ladle vessel!
    lathe('Conical steel ladle shell', (0, .82, 0), (0, 1, 0), [
        (0.00, .64), (.06, .74), (.52, .84), (1.16, .96), (1.26, 1.04),
        (1.34, 1.04), (1.34, .88), (1.18, .82), (.18, .62), (.14, .10),
    ], 'Oxide', 48)
    # Heavy welded cast-iron stiffening ribs & vertical gusset straps encircling the conical ladle
    for ly, lr in ((.38, .82), (.76, .89), (1.14, .98)):
        ring('Ladle stiffener hoop', (0, .82 + ly, 0), (0, 1, 0), lr + .06, lr - .02, .085, 'Cast', 44)
    for gi in range(8):
        ang = gi * tau / 8 + pi / 8
        beam('Ladle vertical rib', (cos(ang) * .80, 1.16, sin(ang) * .80), (cos(ang) * .99, 2.00, sin(ang) * .99),
             .065, .075, 'Cast', .006)
    # Subtle recessed glowing molten iron pool INSIDE the ladle rim (no fake glowing blocks!)
    rod('Recessed molten iron pool', (0, 1.76, 0), (0, 1.88, 0), .82, 'Heat', 36, .02)


def paint_curvature(mesh, editable_mesh):
    finish = mesh.color_attributes.new(name='PartFinish', type='FLOAT_COLOR', domain='CORNER')
    mesh.color_attributes.active_color = finish
    mesh.color_attributes.render_color_index = 0
    editable_mesh.verts.ensure_lookup_table()
    angles = {edge: edge.calc_face_angle_signed(0) for edge in editable_mesh.edges}
    mask = []
    for vertex in editable_mesh.verts:
        turns = [angles[edge] for edge in vertex.link_edges]
        polish = min(1.0, max([0.0, *turns]) * 2.50)
        crease = min(1.0, -min([0.0, *turns]) * 2.80)
        mask.append((polish, crease, 0.0, 1.0))
    for loop in mesh.loops:
        finish.data[loop.index].color = mask[loop.vertex_index]


def build_asset(name, builder):
    global collection
    collection = bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    builder()
    bpy.context.view_layer.update()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    clones = []
    export = bpy.data.collections.new('FBX export')
    scene.collection.children.link(export)
    try:
        for source in collection.objects:
            evaluated = source.evaluated_get(depsgraph)
            mesh = bpy.data.meshes.new_from_object(evaluated, depsgraph=depsgraph)
            bm = bmesh.new()
            bm.from_mesh(mesh)
            manifold = all(edge.is_manifold for edge in bm.edges)
            volume = bm.calc_volume(signed=True)
            if not manifold or volume <= 0:
                bm.free()
                raise ValueError(f'{name}/{source.name}: open or inverted mesh')
            paint_curvature(mesh, bm)
            bm.free()
            clone = bpy.data.objects.new(source.name, mesh)
            export.objects.link(clone)
            clones.append(clone)
        bpy.ops.object.select_all(action='DESELECT')
        for clone in clones:
            clone.select_set(True)
        bpy.context.view_layer.objects.active = clones[0]
        bpy.ops.object.join()
        joined = bpy.context.object
        joined.name = name
        joined.data.name = name
        joined.data.calc_loop_triangles()
        print(f'REFINED 3D {name}: {len(clones)} parts, {len(joined.data.loop_triangles)} tris, '
              f'{len(joined.data.materials)} materials', flush=True)
        bpy.ops.export_scene.fbx(
            filepath=str(OUT / (name + '.fbx')),
            use_selection=True,
            object_types={'MESH'},
            axis_forward='-Z',
            axis_up='Y',
            mesh_smooth_type='OFF',
            bake_anim=False,
            colors_type='LINEAR',
        )
    finally:
        for obj in list(export.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(export)


def main():
    build_asset('ServiceBay', service_bay)
    build_asset('ForgePressFrame', forge_press_frame)
    build_asset('ForgeHammerHead', forge_hammer_head)
    build_asset('HeavySteamBoiler', heavy_steam_boiler)
    build_asset('HeavySlagCar', heavy_slag_car)
    print('All refined curved-casting 3D hangar assets exported cleanly.', flush=True)


if __name__ == '__main__':
    main()
