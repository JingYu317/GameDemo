"""High-detail battle-scarred heavy industrial forklift builder for NightShift (失控车间).

Rebuilds LoaderBody, TractionWheel, LiftUprights, LiftCarriage, and RotatingBeacon
with dense hard-surface mechanical detailing, chamfered armor, load backrest guard,
twin vertical exhaust stacks with heat shields, armored ROPS cage, warm quad headlamps,
12-bolt beadlock wheels, and baked vertex curvature (convex edge / concave cavity)
for chipped-enamel & rust weathering in DispatchSurface.shader.

Run with: D:/Blender/blender.exe -b --python ArtSource/build_heavy_forklift.py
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
    if name in {'Heat', 'Cold', 'Pilot'}:
        shader.inputs['Emission Color'].default_value = color
        shader.inputs['Emission Strength'].default_value = 1.2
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
        mod.segments = 3 if bevel > .014 else 2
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


def box(name, at, dims, mat, bevel=.01, yaw=0, pitch=0, roll=0):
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


def ring(name, at, axis, outer, inner, depth, mat, sides=40):
    half = depth * .5
    r = min(depth * .19, (outer - inner) * .18)
    return lathe(name, at, axis, [(-half, inner + r), (-half, outer - r), (-half + r, outer),
                                  (half - r, outer), (half, outer - r), (half, inner + r),
                                  (half - r, inner), (-half + r, inner)], mat, sides, loop=True)


def beam(name, start, end, width, depth, mat, bevel=.01):
    a = (Vector(end) - Vector(start)).normalized()
    u = a.cross(Vector((0, 0, 1) if abs(a.z) < .85 else (0, 1, 0))).normalized()
    v = a.cross(u)
    corners = [u * x * width * .5 + v * y * depth * .5 for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    return sweep(name, [[Vector(p) + c for c in corners] for p in (start, end)], mat, bevel)


def hose(name, path, radius, mat, sides=12, soft=False, taper=0):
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
        r = radius * (1 - taper * (i / (len(points) - 1)) ** 3)
        loops.append([p + r * (u * cos(k * tau / sides) + v * sin(k * tau / sides)) for k in range(sides)])
    return sweep(name, loops, mat, smooth=True)


def bolt(at, axis=(0, 1, 0), r=.042):
    base, normal = Vector(at), Vector(axis)
    rod('Flanged washer', base, base + normal * r * .28, r * 1.36, 'Cast', 16, .004)
    rod('Hex head', base + normal * r * .23, base + normal * r * .83, r, 'Machined', 6, .005)


def plate(name, at, dims, stock='Cast'):
    box(name, at, dims, stock, min(dims) * .22)


def loader_body():
    # --- Main Heavy Armored Chassis & Belly Skid ---
    box('Welded torsion box', (0, -.025, -.16), (2.48, .54, 3.34), 'Cast', .064)
    box('Steel skid plate', (0, -.310, -.16), (2.34, .18, 2.82), 'Machined', .042)
    # Front armored bumper tucked cleanly behind the vertical fork travel plane (z <= 1.32) and inside the fenders (|x| <= 0.88).
    box('Front impact crossbeam', (0, -.08, 1.24), (1.72, .24, .18), 'Cast', .032)
    for side in (-1, 1):
        box('Bumper hazard cheek', (side * .64, -.08, 1.335), (.28, .18, .04), 'Ochre', .010)
        ring('Front recovery shackle', (side * .36, -.22, 1.33), (0, 0, 1), .095, .050, .072, 'Ochre', 24)
        # Heavy angled side armor skirts with recessed bolt seams
        box('Side armor skirt', (side * 1.28, .02, -.16), (.14, .46, 2.95), 'EnamelDark', .028)
        for z in (-1.32, -.72, .48, 1.05):
            bolt((side * 1.35, .14, z), (side, 0, 0), .030)
            bolt((side * 1.35, -.10, z), (side, 0, 0), .030)

    # --- Sculpted Heavy Cast Counterweight & Engine Deck ---
    loops = []
    for z, w, bottom, shoulder, crown in (
        (-1.94, .98, -.08, .50, .82),
        (-1.74, 1.24, -.12, .74, 1.04),
        (-1.34, 1.31, -.14, .84, 1.12),
        (-.74, 1.26, -.14, .83, 1.08),
        (-.50, 1.09, -.08, .64, .92),
    ):
        loops.append([(x, y, z) for x, y in [
            (-w * .82, bottom), (w * .82, bottom), (w, bottom + .18), (w, shoulder),
            (w * .78, crown), (-w * .78, crown), (-w, shoulder), (-w, bottom + .18),
        ]])
    sweep('Cast counterweight', loops, 'Enamel', .078)

    # Armored stepped engine hood & louvered service hatch
    box('Service hatch gasket', (0, 1.08, -1.16), (1.62, .10, 1.20), 'Ink', .042)
    box('Stamped service hatch', (0, 1.135, -1.16), (1.54, .12, 1.12), 'EnamelDark', .046)
    for i in range(6):
        z = -1.52 + i * .145
        box('Hood louver rib', (0, 1.205, z), (1.08, .042, .055), 'Cast', .009, pitch=-.24)
    # Recessed rear radiator bank
    box('Recessed radiator mouth', (0, .46, -1.91), (1.48, .44, .16), 'Ink', .052)
    for i in range(13):
        x = (i - 6) * .102
        box('Radiator vane', (x, .46, -1.99), (.044, .37, .046), 'Cast', .008, pitch=-.18)
    # Rear bumper, twin tow shackles & brass/copper hydraulic manifold
    box('Lower tow bumper', (0, -.155, -1.96), (2.28, .26, .31), 'Cast', .042)
    ring('Rear tow eye', (0, -.13, -2.14), (0, 0, 1), .165, .082, .145, 'Ochre', 28)

    # --- Twin Heavy Vertical Diesel Exhaust Stacks (Right & Left Rear) ---
    for side in (-1, 1):
        ex = side * 1.16
        ez = -1.54
        # Base manifold elbow & vertical exhaust pipe
        rod('Exhaust lower stack', (ex, .82, ez), (ex, 1.28, ez), .088, 'Oxide', 24, .012)
        rod('Exhaust muffler drum', (ex, 1.24, ez), (ex, 2.28, ez), .118, 'Oxide', 28, .018)
        # Perforated armored heat-shield collar rings around muffler
        for hy in (1.36, 1.62, 1.88, 2.14):
            ring('Heat shield band', (ex, hy, ez), (0, 1, 0), .142, .118, .055, 'Cast', 24)
        for ang_i in range(4):
            ang = ang_i * tau / 4 + pi / 4
            rod('Heat shield strut', (ex + cos(ang) * .134, 1.32, ez + sin(ang) * .134),
                (ex + cos(ang) * .134, 2.20, ez + sin(ang) * .134), .015, 'Machined', 10, .003)
        # Angled exhaust tip pipe curving slightly back-outward
        hose('Exhaust tip bend', [
            (ex, 2.25, ez),
            (ex, 2.52, ez),
            (ex + side * .06, 2.66, ez - .08),
            (ex + side * .13, 2.74, ez - .20),
        ], .074, 'Cast', 18, soft=True)

    # --- Exterior Pressurized Hydraulic Accumulator Tank (Right flank) ---
    rod('Hydraulic accumulator tank', (.92, .72, -1.78), (.92, 1.36, -1.78), .145, 'Copper', 28, .035)
    for ty in (.86, 1.20):
        ring('Tank clamp band', (.92, ty, -1.78), (0, 1, 0), .164, .142, .05, 'Cast', 24)
    hose('Tank braided feed', [(.92, 1.35, -1.78), (.86, 1.44, -1.62), (.74, 1.20, -1.25)], .036, 'Rubber', 12, soft=True)

    # --- Heavy Armored ROPS Roll-Cage, Wide Riveted Fenders & Quad Warm Worklamps ---
    for side in (-1, 1):
        x = side * 1.00
        beam('ROPS front column', (x, .30, .78), (x * .86, 2.29, .54), .178, .225, 'Cast', .030)
        beam('ROPS rear column', (x, .76, -.86), (x * .86, 2.29, -.92), .168, .195, 'Cast', .026)
        # Diagonal reinforcement gusset braces for true heavy-mech feel
        beam('ROPS upper brace', (x * .88, 1.88, .58), (x * .87, 2.24, .16), .11, .11, 'Cast', .018)
        beam('ROPS rear brace', (x * .90, 1.54, -.89), (x * .87, 2.24, -.46), .105, .105, 'Cast', .016)
        # Side grab handle & cab entry bar
        rod('Boarding grab rail', (x * .97, .64, .82), (x * .91, 1.48, .72), .028, 'Ochre', 14, .006)

        box('Upper longitudinal member', (x * .87, 2.30, -.20), (.22, .155, 1.86), 'Cast', .032)
        box('Roof drip rail', (x * 1.00, 2.345, -.20), (.052, .072, 1.76), 'Machined', .014)
        box('Door sill', (x, .18, .06), (.22, .195, 1.28), 'Cast', .034)
        box('Cast boarding step', (x * 1.22, -.01, .05), (.44, .135, .60), 'Machined', .025)
        for i in range(6):
            box('Step tooth', (x * 1.24, .065, -.18 + i * .082), (.26, .022, .032), 'Cast', .006)

        # Armored front fender centered cleanly over tire (|x| in [1.02, 1.62]) — full 11cm clearance from mast & forks!
        fender_loops = []
        for i in range(17):
            a = (18 + 144 * i / 16) * pi / 180
            fy, fz = -.06 + .805 * sin(a), 1.12 + .805 * cos(a)
            fender_loops.append([(side * 1.32 + off, fy + y, fz) for off, y in
                                 ((-.30, -.024), (-.27, .034), (.25, .040), (.30, -.006), (.30, -.060), (-.30, -.060))])
        sweep('Rolled armored fender', fender_loops, 'Enamel', .026)
        for a_deg in (42, 82, 122):
            a = a_deg * pi / 180
            bolt((side * 1.61, -.06 + .80 * sin(a), 1.12 + .80 * cos(a)), (side, 0, 0), .028)

        # Armored fender-mounted fog headlamp pod centered on fender crown (|x| = 1.32, completely clear of forks)
        box('Fender lamp housing', (side * 1.32, .62, 1.62), (.22, .18, .22), 'Cast', .026)
        rod('Fender lamp bezel', (side * 1.32, .62, 1.73), (side * 1.32, .62, 1.77), .070, 'Machined', 24, .009)
        rod('Fender lamp lens', (side * 1.32, .62, 1.76), (side * 1.32, .62, 1.78), .054, 'Heat', 24, .005)

        # Roof-brow twin warm-amber armored floodlamps (replaces cold white tubes!)
        box('Lamp chassis', (side * .68, 2.15, .64), (.46, .23, .22), 'Cast', .040)
        box('Lamp brush guard', (side * .68, 2.26, .74), (.48, .035, .07), 'Ochre', .008)
        for i in (-1, 1):
            at = (side * .68 + .105 * i, 2.15, .75)
            rod('Lamp bezel', at, (at[0], at[1], .79), .084, 'Machined', 24, .010)
            rod('Worklamp lens', (at[0], at[1], .785), (at[0], at[1], .805), .068, 'Heat', 24, .006)

        # Rear combination tail lamp & louvered flank vents
        box('Rear combination lamp', (side * 1.00, .56, -1.86), (.24, .16, .14), 'Cast', .024)
        box('Rear lamp lens', (side * 1.00, .56, -1.94), (.18, .115, .038), 'Pilot', .013)
        box('Outboard service recess', (side * 1.28, .44, -1.17), (.05, .40, .72), 'Ink', .014)
        for i in range(8):
            box('Stamped cooling grille', (side * 1.315, .44, -1.44 + i * .076), (.044, .32, .034), 'Cast', .007, pitch=.19)
        bolt((side * 1.24, .67, -.76), (side, 0, 0), .035)
        bolt((side * 1.24, .67, -1.64), (side, 0, 0), .035)
        plate('Reflective hazard strip', (side * 1.29, .18, -1.07), (.026, .080, .48), 'Ochre')

    # --- Roof Armor Brow, Heavy Overhead Falling-Object Guard & Roof Tool Locker ---
    box('Upper front brow', (0, 2.33, .60), (1.92, .195, .26), 'Ochre', .036)
    box('Rear guard beam', (0, 2.29, -1.01), (1.92, .155, .19), 'Cast', .026)
    for i in range(8):
        box('Roof anti-intrusion slat', (0, 2.315, -.88 + i * .202), (1.68, .080, .062), 'Cast', .013)
    # Compact armored steel tool crate clamped on right rear roof rack (balances left beacon!)
    box('Roof stowage box', (.44, 2.47, -.58), (.68, .24, .46), 'EnamelDark', .026)
    box('Roof box lid', (.44, 2.60, -.58), (.71, .055, .49), 'Cast', .014)
    for lx in (.24, .64):
        box('Roof box clasp', (lx, 2.55, -.34), (.055, .10, .04), 'Ochre', .008)
    for x in (-.78, .78):
        for z in (-.76, -.39, .26, .55):
            bolt((x, 2.385, z), r=.034)

    # --- Detailed Operator Cab Interior ---
    box('Cab floor liner', (0, .22, .05), (1.82, .075, 1.16), 'Rubber', .026)
    for i in range(7):
        box('Pedal plate grip', (.41, .264, .26 + i * .047), (.51, .017, .020), 'Grip', .003)
    box('Seat runners', (0, .545, -.49), (.66, .18, .54), 'Cast', .037)
    box('Seat squab', (0, .675, -.48), (.72, .19, .65), 'Rubber', .082)
    box('Ribbed seatback', (0, .985, -.785), (.71, .58, .24), 'Rubber', .089, pitch=-.17)
    for side in (-1, 1):
        box('Seat side bolster', (side * .36, .92, -.71), (.11, .44, .24), 'Grip', .032, pitch=-.17)
    beam('Adjustable steering column', (0, .31, .58), (0, 1.02, .41), .13, .15, 'Cast', .025)
    ring('Steering wheel', (0, 1.045, .405), (0, .91, .41), .315, .272, .046, 'Rubber', 40)
    for i in range(3):
        a = i * tau / 3
        beam('Wheel spoke', (0, 1.036, .402), (.27 * cos(a), 1.036 - .09 * sin(a), .402 + .24 * sin(a)), .046, .024, 'Cast', .006)
    rod('Wheel boss', (0, 1.025, .40), (0, 1.072, .418), .086, 'Machined', 24)
    box('Control console', (.55, .79, .46), (.26, .24, .56), 'EnamelDark', .042)
    box('Instrument glass', (.55, .905, .53), (.185, .036, .205), 'Glass', .012)
    box('Status gauge bar', (.55, .925, .56), (.14, .016, .04), 'Heat', .004)
    for i in range(3):
        z = .16 + i * .095
        rod('Hydraulic lever', (.55, .88, z), (.49, 1.06, z - .026), .026, 'Machined', 12, .004)
        rod('Knurled grip', (.49, 1.04, z - .024), (.47, 1.13, z - .036), .048, 'Ochre' if i == 0 else 'Rubber', 16)
    for x in (-.60, .60):
        bolt((x, 1.20, -1.52), r=.040)
        bolt((x, 1.20, -.76), r=.040)


def wheel():
    # Beefier off-road foundry traction tire with beadlock rim & 12 perimeter bolts
    lathe('Molded carcass', (0, 0, 0), (1, 0, 0), [
        (-.340, .45), (-.332, .535), (-.304, .608), (-.258, .662),
        (-.190, .698), (-.110, .712), (.110, .712), (.190, .698),
        (.258, .662), (.304, .608), (.332, .535), (.340, .45),
        (.29, .405), (-.29, .405),
    ], 'Rubber', 64, loop=True)
    for side in (-1, 1):
        ring('Sidewall armor ring', (side * .324, 0, 0), (1, 0, 0), .568, .545, .018, 'Grip', 56)
        ring('Heavy beadlock rim', (side * .302, 0, 0), (1, 0, 0), .482, .386, .096, 'Ochre', 52)
        lathe('Deep planetary dish', (side * .280, 0, 0), (side, 0, 0), [
            (-.060, .396), (-.018, .392), (-.005, .372), (.045, .220),
            (.070, .205), (.070, .155), (-.075, .156),
        ], 'Cast', 48, loop=True)
        rod('Planetary hub', (side * .265, 0, 0), (side * .402, 0, 0), .204, 'Machined', 32, .024)
        rod('Hub grease cap', (side * .396, 0, 0), (side * .436, 0, 0), .128, 'Cast', 32, .016)
        for i in range(8):
            a = i * tau / 8
            bolt((side * .340, .248 * cos(a), .248 * sin(a)), (side, 0, 0), .040)
        for i in range(12):
            a = i * tau / 12
            bolt((side * .348, .432 * cos(a), .432 * sin(a)), (side, 0, 0), .022)
    for i in range(34):
        for side in (-1, 1):
            a = (i + side * .16) * tau / 34
            dx = side * .142
            box('Chevron traction lug', (dx, .696 * cos(a), .696 * sin(a)), (.26, .082, .106),
                'Grip', .016, yaw=side * .24, pitch=a)


def upright():
    # Heavy dual-stage industrial mast with triple hydraulic cylinders & side worklamps
    for side in (-1, 1):
        x = side * .84
        box('Mast channel web', (x, 1.12, .18), (.25, 2.86, .152), 'Cast', .024)
        for z in (.035, .325):
            box('Mast channel flange', (x - side * .048, 1.12, z), (.30, 2.86, .148), 'Cast', .018)
        box('Hardened guide track', (x - side * .168, 1.12, .292), (.078, 2.74, .092), 'Machined', .012)
        # Side mast stiffener gussets
        for y in (.35, 1.15, 1.95):
            box('Mast stiffener rib', (x + side * .12, y, .18), (.07, .12, .32), 'Cast', .012)
        # Twin outer lift cylinders + chromed rams
        rod('Hydraulic cylinder', (side * .54, -.075, .365), (side * .54, 1.42, .365), .128, 'Cast', 32, .020)
        rod('Gland nut', (side * .54, 1.38, .365), (side * .54, 1.47, .365), .138, 'Machined', 24, .015)
        rod('Chromed lift ram', (side * .54, 1.45, .365), (side * .54, 2.42, .365), .082, 'Edge', 32, .012)
        # Twin braided hydraulic hoses
        hose('Primary return hose', [
            (side * .96, -.04, -.17), (side * 1.03, .20, -.12), (side * 1.07, .55, -.02),
            (side * 1.07, 1.18, .01), (side * 1.04, 1.82, .03), (side * .97, 2.30, .07),
            (side * .78, 2.40, .18), (side * .56, 2.32, .35),
        ], .038, 'Rubber', 12, soft=True)
        for y in (.48, 1.22, 1.96):
            box('Hose clamp', (side * 1.06, y, .023), (.10, .058, .128), 'Machined', .010)
        # Heavy double-leaf roller chains
        for chain in (-1, 1):
            for i in range(17):
                y = .24 + i * .124
                box('Leaf chain link', (side * .31 + chain * .030, y, .285), (.028, .095, .054),
                    'Machined' if i % 2 else 'Cast', .009)
        for y in (.14, 2.34):
            bolt((x, y, .41), (0, 0, 1), .054)

    # Central free-lift auxiliary ram
    rod('Center auxiliary cylinder', (0, -.04, .24), (0, 1.25, .24), .105, 'Oxide', 28, .016)
    rod('Center chrome ram', (0, 1.22, .24), (0, 2.18, .24), .064, 'Edge', 24, .010)

    box('Mast head crossmember', (0, 2.47, .17), (1.92, .21, .43), 'Cast', .036)
    box('Mast head hazard plate', (0, 2.47, .395), (1.42, .12, .04), 'Ochre', .010)
    box('Mast toe crossmember', (0, -.135, .162), (1.92, .24, .38), 'Cast', .042)
    rod('Sheave pin', (-.48, 2.32, .33), (.48, 2.32, .33), .088, 'Machined', 24, .010)
    for x in (-.30, .30):
        ring('Twin chain sheave', (x, 2.32, .33), (1, 0, 0), .168, .062, .102, 'Cast', 32)


def carriage():
    # Heavy roller carriage strictly within |x| <= 0.91 (11cm clean clearance inside front fenders at |x| >= 1.02!)
    box('Roller carrier', (0, .39, .48), (1.82, .48, .31), 'Cast', .042)
    box('Upper carriage wear bar', (0, .645, .618), (1.76, .080, .115), 'Machined', .012)
    box('Lower carriage wear bar', (0, .195, .598), (1.80, .078, .124), 'Machined', .012)
    for i in range(11):
        box('Fork index tooth', ((i - 5) * .146, .695, .602), (.066, .066, .098), 'Cast', .008)

    # --- Heavy Load Backrest Guard strictly aligned inside fender envelope (|x| <= 0.895) ---
    box('Backrest top rail', (0, 1.44, .56), (1.78, .115, .110), 'Ochre', .018)
    box('Backrest mid tie', (0, 1.06, .56), (1.74, .075, .085), 'Cast', .012)
    for side in (-1, 1):
        box('Backrest outer post', (side * .84, 1.02, .56), (.105, .92, .115), 'Cast', .016)
        beam('Backrest gusset', (side * .80, .68, .56), (side * .56, 1.06, .56), .064, .074, 'Cast', .010)
        bolt((side * .84, 1.44, .62), (0, 0, 1), .030)
    for gx in (-.52, -.26, 0.0, .26, .52):
        box('Backrest guard bar', (gx, 1.04, .56), (.056, .76, .072), 'Cast', .009)

    # --- Forged Thick Tapered Steel Forks at x = ±0.70 (outer edge 0.84, 18cm clear of front fenders!) ---
    for side in (-1, 1):
        x = side * .70
        profile = [
            (.43, .72), (.68, .72), (.76, .565), (.79, -.165), (1.04, -.248),
            (2.44, -.268), (2.92, -.296), (3.04, -.346), (2.96, -.414),
            (.66, -.475), (.51, -.415), (.42, -.268),
        ]
        sweep('One-piece forged fork', [[(x + dx, y, z) for z, y in profile] for dx in (-.140, .140)], 'Machined', .034)
        plate('Repair-painted blade cheek', (x + side * .140, .20, .59), (.026, .73, .34), 'Ochre')
        plate('Fork locking tab', (x, .762, .652), (.228, .096, .155), 'Ochre')
        bolt((x, .820, .658), r=.050)
        ring('Carriage bearing', (x, .452, .354), (1, 0, 0), .162, .082, .122, 'Edge', 32)
        plate('Ground toe wear face', (x, -.290, 2.78), (.236, .022, .36), 'Ochre')
        plate('Fork tip steel bevel', (x, -.300, 2.94), (.222, .018, .12), 'Edge')

    for x in (-.44, -.24, .24, .44):
        plate('Carriage reflector', (x, .435, .648), (.11, .074, .026), 'Ochre')
    for x in (-.16, .16):
        box('Rubber load bumper', (x, .43, .655), (.14, .24, .055), 'Rubber', .014)


def beacon():
    # Die-cast amber strobe beacon inside a 4-post protective wire/steel crash cage
    rod('Die-cast beacon shoe', (0, -.045, 0), (0, .072, 0), .155, 'Cast', 32, .016)
    lathe('Prismatic amber cap', (0, 0, 0), (0, 1, 0), [
        (.060, .122), (.082, .126), (.196, .118), (.226, .092), (.230, .058),
    ], 'Heat', 40)
    for i in range(24):
        a = i * tau / 24
        rod('Fresnel flute', (.124 * cos(a), .088, .124 * sin(a)),
            (.115 * cos(a), .196, .115 * sin(a)), .0065, 'Ochre', 8, .0014)
    ring('Top lens seam', (0, .212, 0), (0, 1, 0), .108, .090, .018, 'Ochre', 36)
    # Armored cage posts & top guard ring
    ring('Beacon cage crown', (0, .248, 0), (0, 1, 0), .156, .134, .022, 'Cast', 28)
    for i in range(4):
        a = i * tau / 4 + pi / 4
        rod('Beacon cage post', (.146 * cos(a), .045, .146 * sin(a)),
            (.145 * cos(a), .252, .145 * sin(a)), .013, 'Cast', 10, .003)


def paint_curvature(mesh, editable_mesh):
    """Record convex edge exposure (R) and concave crevice occlusion (G) in vertex color."""
    finish = mesh.color_attributes.new(name='PartFinish', type='FLOAT_COLOR', domain='CORNER')
    mesh.color_attributes.active_color = finish
    mesh.color_attributes.render_color_index = 0
    editable_mesh.verts.ensure_lookup_table()
    angles = {edge: edge.calc_face_angle_signed(0) for edge in editable_mesh.edges}
    mask = []
    for vertex in editable_mesh.verts:
        turns = [angles[edge] for edge in vertex.link_edges]
        polish = min(1.0, max([0.0, *turns]) * 2.55)
        crease = min(1.0, -min([0.0, *turns]) * 2.85)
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
        print(f'HEAVY FORKLIFT {name}: {len(clones)} parts, {len(joined.data.loop_triangles)} tris, '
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
    build_asset('LoaderBody', loader_body)
    build_asset('TractionWheel', wheel)
    build_asset('LiftUprights', upright)
    build_asset('LiftCarriage', carriage)
    build_asset('RotatingBeacon', beacon)
    print('All heavy forklift assemblies exported cleanly.', flush=True)


if __name__ == '__main__':
    main()
