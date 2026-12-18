"""Editable hard-surface models and meter-scale FBXs for the NightShift rig and bench.

Run from ArtSource with Blender in background mode. Each collection is exported
from evaluated meshes, leaving the bevels and weighted normals editable.
"""

from math import cos, pi, sin, tau
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parent
OUT = ROOT.parent / 'Assets/Demo/Resources/NightShift/Machines'
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.render.threads_mode = 'FIXED'
scene.render.threads = 3

# Paint names are part of the shared material palette in MachineModels.cs.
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
    'BenchLamp': ('AC7549', .03, .63), 'BenchPlate': ('606665', .62, .53),
    'BenchPanel': ('293537', .32, .76),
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
    if name in {'Heat', 'Cold', 'Pilot', 'BenchLamp'}:
        shader.inputs['Emission Color'].default_value = color
        shader.inputs['Emission Strength'].default_value = .9
    materials[name] = mat

collection = None


def native(point):
    x, y, z = point
    return (-x, -z, y)  # FBX importer mirrors X into Unity's coordinate system.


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
        mod.segments = 3 if bevel > .015 else 2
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
    from mathutils import Matrix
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
    corners = [u * x * width * .5 + v * y * depth * .5 for x, y in ((-1,-1), (1,-1), (1,1), (-1,1))]
    return sweep(name, [[Vector(p) + c for c in corners] for p in (start, end)], mat, bevel)


def hose(name, path, radius, mat, sides=10, soft=False, taper=0):
    points = [Vector(p) for p in path]
    if soft:
        points = [points[0], *points, points[-1]]
        curve = []
        for i in range(1, len(points)-2):
            a, b, c, d = points[i-1:i+3]
            for step in range(5):
                t = step / 5
                curve.append(.5 * (2*b + (-a+c)*t + (2*a-5*b+4*c-d)*t*t + (-a+3*b-3*c+d)*t*t*t))
        points = [*curve, points[-1]]
    loops = []
    for i, p in enumerate(points):
        a = (points[min(i+1, len(points)-1)] - points[max(i-1, 0)]).normalized()
        u = a.cross(Vector((1, 0, 0) if abs(a.x) < .92 else (0, 0, 1))).normalized()
        v = a.cross(u)
        r = radius * (1 - taper * (i / (len(points)-1))**3)
        loops.append([p + r * (u * cos(k * tau / sides) + v * sin(k * tau / sides)) for k in range(sides)])
    return sweep(name, loops, mat, smooth=True)


def bolt(at, axis=(0, 1, 0), r=.042):
    base, normal = Vector(at), Vector(axis)
    rod('Flanged washer', base, base + normal * r * .28, r * 1.36, 'Cast', 16, .004)
    rod('Hex head', base + normal * r * .23, base + normal * r * .83, r, 'Machined', 6, .005)


def plate(name, at, dims, stock='Cast'):
    box(name, at, dims, stock, min(dims) * .22)


def loader_body():
    box('Welded torsion box', (0, -.025, -.16), (2.48, .52, 3.30), 'Cast', .064)
    box('Steel skid plate', (0, -.305, -.16), (2.32, .18, 2.76), 'Machined', .042)
    # Cast counterweight keeps broad sloped shoulders around the narrow service cover.
    loops = []
    for z, w, bottom, shoulder, crown in ((-1.88, .96, -.07, .47, .77), (-1.69, 1.21, -.12, .69, .96),
                                         (-1.34, 1.27, -.14, .79, 1.031), (-.76, 1.24, -.14, .79, 1.031),
                                         (-.53, 1.07, -.08, .61, .89)):
        loops.append([(x, y, z) for x, y in [(-w*.82, bottom), (w*.82, bottom), (w, bottom+.18), (w, shoulder),
                                           (w*.79, crown), (-w*.79, crown), (-w, shoulder), (-w, bottom+.18)]])
    sweep('Cast counterweight', loops, 'Enamel', .079)
    box('Service hatch gasket', (0, .992, -1.15), (1.57, .105, 1.15), 'Ink', .042)
    box('Stamped service hatch', (0, 1.046, -1.14), (1.50, .119, 1.09), 'EnamelDark', .048)
    box('Recessed radiator mouth', (0, .438, -1.861), (1.42, .40, .14), 'Ink', .053)
    for i in range(12):
        x = (i - 5.5) * .107
        box('Radiator vane', (x, .438, -1.936), (.048, .334, .043), 'Cast', .008, pitch=-.16)
    box('Lower tow bumper', (0, -.152, -1.906), (2.21, .24, .29), 'Cast', .04)
    ring('Rear tow eye', (0, -.13, -2.078), (0, 0, 1), .154, .078, .135, 'Ochre', 28)
    for side in (-1, 1):
        x = side * .99
        beam('ROPS front column', (x, .31, .76), (x*.86, 2.255, .52), .165, .21, 'Cast', .03)
        beam('ROPS rear column', (x, .73, -.84), (x*.86, 2.255, -.90), .157, .18, 'Cast', .025)
        box('Upper longitudinal member', (x*.87, 2.267, -.20), (.208, .143, 1.80), 'Cast', .032)
        box('Roof drip rail', (x*.99, 2.309, -.21), (.047, .068, 1.71), 'Machined', .014)
        box('Door sill', (x, .18, .06), (.21, .187, 1.25), 'Cast', .033)
        box('Cast boarding step', (x*1.20, -.01, .05), (.42, .132, .57), 'Machined', .025)
        for i in range(6):
            box('Step tooth', (x*1.223, .063, -.17 + i*.081), (.24, .021, .031), 'Cast', .006)
        # A true curved fender wraps over the front tire, with a short raised crown.
        fender_loops = []
        for i in range(15):
            a = (20 + 140 * i / 14) * pi / 180
            fy, fz = -.06 + .777*sin(a), 1.12 + .777*cos(a)
            fender_loops.append([(x*1.25 + off, fy + y, fz) for off,y in
                                 ((-.30,-.021), (-.28,.026), (.24,.032), (.30,-.005), (.30,-.052), (-.30,-.052))])
        sweep('Rolled front fender', fender_loops, 'Enamel', .023)
        box('Lamp chassis', (side*.68, 2.135, .61), (.40,.215,.19), 'Cast', .041)
        for i in (-1, 1):
            at = (side*.68 + .093*i, 2.135, .707)
            rod('Lamp bezel', at, (at[0], at[1], .742), .078, 'Machined', 24, .01)
            rod('Worklamp lens', (at[0], at[1], .738), (at[0], at[1], .753), .063, 'Cold', 24, .006)
        box('Rear combination lamp', (side*.985,.54,-1.805), (.226,.146,.133), 'Cast', .023)
        box('Rear lamp lens', (side*.985,.54,-1.877), (.171,.108,.037), 'Pilot', .013)
        box('Outboard service recess', (side*1.256,.42,-1.17), (.045,.37,.68), 'Ink', .014)
        for i in range(7):
            box('Stamped cooling grille', (side*1.286,.42,-1.42+i*.077), (.042,.30,.034), 'Cast', .007, pitch=.19)
        bolt((side*1.218,.63,-.77),(side,0,0),.034)
        bolt((side*1.217,.63,-1.62),(side,0,0),.034)
        plate('Reflective hazard strip', (side*1.257,.17,-1.07), (.024,.072,.43), 'Ochre')
    box('Upper front brow', (0, 2.295, .583), (1.86, .177, .23), 'Ochre', .036)
    box('Rear guard beam', (0, 2.251, -.99), (1.88, .142, .17), 'Cast', .026)
    for i in range(7):
        box('Roof anti-intrusion slat', (0, 2.282, -.87+i*.217), (1.65, .075, .060), 'Cast', .013)
    for x in (-.76,.76):
        for z in (-.74,-.39,.26,.53):
            bolt((x,2.346,z),r=.033)
    box('Cab floor liner', (0, .22, .05), (1.80,.075,1.14), 'Rubber', .026)
    for i in range(7):
        box('Pedal plate grip', (.41,.264,.26+i*.047), (.51,.017,.020), 'Grip', .003)
    box('Seat runners', (0,.545,-.49), (.65,.18,.53), 'Cast', .037)
    box('Seat squab', (0,.672,-.48), (.70,.18,.64), 'Rubber', .081)
    box('Ribbed seatback', (0,.976,-.784), (.69,.55,.23), 'Rubber', .089, pitch=-.17)
    for y in (.85,.96,1.07):
        box('Seat bolster stitching', (0,y,-.665-(y-.85)*.17), (.44,.016,.012), 'Grip', .004)
    beam('Adjustable steering column', (0,.31,.58), (0,1.00,.41), .12,.14,'Cast',.025)
    ring('Steering wheel', (0,1.031,.405), (0,.91,.41), .307,.269,.043,'Rubber',40)
    for i in range(3):
        a = i*tau/3
        beam('Wheel spoke',(0,1.023,.402),(.27*cos(a),1.023-.09*sin(a),.402+.24*sin(a)),.043,.022,'Cast',.005)
    rod('Wheel boss', (0,1.016,.40),(0,1.061,.418),.083,'Machined',24)
    box('Control console', (.55,.78,.46), (.248,.22,.54), 'EnamelDark', .042)
    box('Instrument glass', (.55,.886,.53), (.175,.036,.195), 'Glass', .012)
    for i in range(3):
        z = .16+i*.093
        rod('Hydraulic lever', (.55,.863,z),(.49,1.037,z-.026),.026,'Machined',12,.004)
        rod('Knurled grip', (.49,1.018,z-.024),(.47,1.105,z-.036),.046,'Rubber',16)
    for x in (-.59,.59):
        bolt((x,1.109,-1.52),r=.040)
        bolt((x,1.109,-.74),r=.040)


def wheel():
    lathe('Molded carcass', (0,0,0), (1,0,0), [(-.322,.46),(-.314,.534),(-.289,.599),(-.245,.651),
        (-.181,.688),(-.105,.703),(.105,.703),(.181,.688),(.245,.651),(.289,.599),(.314,.534),(.322,.46),
        (.28,.413),(-.28,.413)], 'Rubber', 64, loop=True)
    for side in (-1,1):
        ring('Mold parting ring', (side*.308,0,0),(1,0,0),.555,.542,.012,'Grip',56)
        ring('Pressed steel rim', (side*.289,0,0),(1,0,0),.469,.387,.087,'Ochre',52)
        lathe('Pressed radial dish', (side*.270,0,0),(side,0,0),
              [(-.055,.395),(-.018,.393),(-.007,.377),(.039,.217),(.061,.202),(.061,.155),(-.071,.156)], 'Cast',48,loop=True)
        rod('Wheel hub', (side*.258,0,0),(side*.382,0,0),.193,'Machined',32,.023)
        rod('Grease cap', (side*.378,0,0),(side*.414,0,0),.122,'Cast',32,.015)
        for i in range(8):
            a = i*tau/8
            bolt((side*.324,.245*cos(a),.245*sin(a)),(side,0,0),.039)
    for i in range(31):
        for side in (-1,1):
            a = (i + side*.14) * tau/31
            dx = side*.130
            box('Chevron traction lug', (dx,.686*cos(a),.686*sin(a)), (.24,.067,.103),
                'Grip', .015, yaw=side*.20, pitch=a)


def upright():
    for side in (-1,1):
        x = side*.83
        box('Mast channel web', (x,1.075,.18), (.23,2.76,.142), 'Cast', .024)
        for z in (.038,.318):
            box('Mast channel flange', (x-side*.045,1.075,z), (.282,2.76,.14), 'Cast', .018)
        box('Hardened guide track', (x-side*.159,1.08,.284), (.073,2.65,.088), 'Machined', .012)
        rod('Hydraulic cylinder', (side*.535,-.071,.36),(side*.535,1.36,.36),.118,'Cast',32,.019)
        rod('Gland nut', (side*.535,1.32,.36),(side*.535,1.405,.36),.127,'Machined',24,.014)
        rod('Chromed lift ram', (side*.535,1.39,.36),(side*.535,2.32,.36),.076,'Edge',32,.012)
        hose('Return hose',[(side*.94,-.04,-.17),(side*1.00,.18,-.12),(side*1.04,.52,-.02),
                            (side*1.04,1.12,.01),(side*1.02,1.74,.03),(side*.95,2.21,.07),
                            (side*.76,2.31,.17),(side*.55,2.23,.34)],.036,'Rubber',soft=True)
        for y in (.48,1.2,1.91):
            box('Hose clamp', (side*1.03,y,.023), (.093,.053,.121), 'Machined', .009)
        for chain in (-1,1):
            for i in range(16):
                y=.26+i*.123
                box('Leaf chain link',(side*.32+chain*.029,y,.28),(.026,.092,.051),'Machined' if i%2 else 'Cast',.009)
        for y in (.134,2.261):
            bolt((x,y,.396),(0,0,1),.051)
    box('Mast head crossmember',(0,2.38,.17),(1.85,.19,.41),'Cast',.035)
    box('Mast toe crossmember',(0,-.135,.162),(1.88,.22,.36),'Cast',.041)
    rod('Sheave pin',(-.45,2.245,.32),(.45,2.245,.32),.083,'Machined',24,.009)
    for x in (-.29,.29):
        ring('Twin chain sheave',(x,2.245,.32),(1,0,0),.157,.059,.096,'Cast',32)


def carriage():
    box('Roller carrier', (0,.39,.48), (2.13,.44,.297),'Cast',.042)
    box('Upper carriage wear bar',(0,.625,.606),(2.04,.074,.108),'Machined',.012)
    box('Lower carriage wear bar',(0,.20,.589),(2.12,.072,.119),'Machined',.012)
    for i in range(13):
        box('Fork index tooth',((i-6)*.143,.671,.591),(.067,.065,.096),'Cast',.008)
    for side in (-1,1):
        x = side*.89
        # A single profile describes the forging from heel to tapered toe.
        profile = [( .43, .70),(.66,.70),(.73,.556),(.76,-.17),(1.00,-.252),(2.37,-.269),
                   (2.83,-.293),(2.94,-.340),(2.88,-.405),(.66,-.463),(.52,-.405),(.42,-.264)]
        sweep('One-piece forged fork', [[(x+dx,y,z) for z,y in profile] for dx in (-.145,.145)], 'Machined', .034)
        plate('Repair-painted blade cheek',(x+side*.145,.193,.581),(.025,.71,.321),'Ochre')
        plate('Fork locking tab',(x,.739,.639),(.232,.093,.15),'Ochre')
        bolt((x,.795,.646),r=.052)
        ring('Carriage bearing',(x,.449,.354),(1,0,0),.164,.083,.121,'Edge',32)
        plate('Ground toe wear face',(x,-.287,2.718),(.242,.019,.321),'Edge')
    for x in (-.61,-.37,.37,.61):
        plate('Carriage reflector',(x,.432,.634),(.12,.072,.025),'Ochre')


def beacon():
    rod('Die-cast beacon shoe',(0,-.04,0),(0,.066,0),.14,'Cast',32,.016)
    lathe('Prismatic amber cap',(0,0,0),(0,1,0),[(.056,.115),(.075,.118),(.184,.112),(.212,.087),(.215,.056)],'Heat',40)
    for i in range(24):
        a = i*tau/24
        rod('Fresnel flute',(.117*cos(a),.083,.117*sin(a)),(.109*cos(a),.184,.109*sin(a)),.006,'Ochre',8,.0013)
    ring('Top lens seam',(0,.198,0),(0,1,0),.102,.085,.017,'Ochre',36)


def module_saddle(width=1.56, depth=.76):
    box('Bolt-on receiver',(0,.146,0),(width,.19,depth),'Cast',.047)
    box('Isolating gasket',(0,.241,0),(width*.87,.06,depth*.81),'Rubber',.016)
    for x in (-width*.39,width*.39):
        for z in (-depth*.37,depth*.37):
            bolt((x,.242,z),r=.053)


def saw():
    module_saddle(1.57,1.36)
    box('Reduction gearbox',(0,.442,-.56),(1.42,.49,.68),'Enamel',.114)
    rod('Spindle neck',(0,.258,.37),(0,.58,.37),.248,'Cast',36,.032)
    ring('Forged blade blank',(0,.49,.44),(0,1,0),.775,.184,.087,'Machined',64)
    for i in range(26):
        a = i*tau/26
        profile = [(a-.08,.735),(a+.10,.745),(a+.073,.861),(a-.006,.836)]
        sweep('Brazed carbide tooth',[[(r*cos(t),y,.44+r*sin(t)) for t,r in profile] for y in (.435,.550)],'Edge',.009)
    for i in range(7):
        a=(i+.25)*tau/7
        box('Blade expansion kerf',(.63*cos(a),.538,.44+.63*sin(a)),(.128,.012,.027),'Cast',.004,yaw=-a)
    rod('Lock washer',(0,.535,.44),(0,.599,.44),.291,'Cast',36,.018)
    bolt((0,.602,.44),r=.095)
    for s in (-1,1):
        beam('Blade guard cheek',(s*.59,.48,-.70),(s*.76,.57,.27),.16,.27,'Ochre',.037)
        bolt((s*.44,.683,-.57),r=.047)


def arc():
    module_saddle(1.54,1.14)
    box('Potted transformer',(0,.448,-.23),(1.48,.47,.88),'EnamelDark',.088)
    for x in (-.445,.445):
        rod('Insulator core',(x,.49,-.28),(x,.49,.69),.214,'Ceramic',28,.025)
        for j in range(7):
            ring('Insulator shed',(x,.49,-.19+j*.099),(0,0,1),.267,.134,.045,'Ceramic',28)
        rod('Tungsten electrode',(x,.489,.615),(x*.76,.576,1.05),.104,'Machined',24,.015)
        rod('Corona tip',(x*.76,.576,1.037),(x*.68,.617,1.154),.082,'Edge',20,.023)
        hose('Braided feed',[(x,.60,-.63),(x*1.57,.69,-.54),(x*1.87,.86,-.30),(x*1.75,.93,-.04),(x,.83,.02)],.052,'Copper')
    box('Working indicator',(0,.707,-.29),(.31,.063,.31),'Cold',.016)


def grenade():
    module_saddle(1.45,1.29)
    beam('Trunnion cradle',(-.57,.29,-.05),(-.57,.66,.12),.31,.47,'Enamel',.045)
    beam('Trunnion cradle',(.57,.29,-.05),(.57,.66,.12),.31,.47,'Enamel',.045)
    a = Vector((0,.20,1)).normalized()
    at = Vector((0,.66,-.29))
    lathe('Launcher chamber',at,a,[(-.54,.30),(-.47,.395),(.14,.416),(.42,.348),(.88,.328),(1.10,.329),
          (1.16,.295),(1.16,.247),(.85,.246),(.33,.274),(-.42,.276),(-.54,.268)],'Cast',44,loop=True)
    for d,r in ((-.39,.414),(.03,.444),(.44,.365),(1.015,.367)):
        ring('Machined retaining collar',at+a*d,a,r,.254,.113,'Machined',40)
    for x in (-.37,.37):
        plate('Receiver plate',(x,.732,-.39),(.11,.25,.59),'Ochre')
        bolt((x,.861,-.38),r=.049)
    box('Firing witness',(0,.991,-.21),(.28,.074,.177),'Pilot',.016)


def drone():
    outline = [(-.40,-.57),(.40,-.57),(.60,-.37),(.60,.30),(.46,.61),
               (-.46,.61),(-.60,.30),(-.60,-.37)]
    for name, material, bands in (
        ('Cast belly', 'Cast', ((.295,.77),(.36,1.03),(.445,1.0))),
        ('Gasket seam', 'Ink', ((.437,1.0),(.458,1.0))),
        ('Folded upper cowl', 'Enamel', ((.458,1.01),(.567,1.01),(.645,.80),(.674,.69))),
    ):
        sweep(name, [[(x*scale,y,z*scale) for x,z in outline] for y,scale in bands], material, .023)
    box('Ribbed service cover',(0,.665,-.034),(.57,.081,.54),'EnamelDark',.029)
    for i in range(7):
        box('Stiffening rib',((i-3)*.073,.712,-.035),(.025,.028,.37),'Cast',.008)
    box('Recessed ceramic antenna',(.216,.701,-.319),(.24,.038,.15),'Ceramic',.014)
    for side in (-1,1):
        for z in (-.267,.181):
            bolt((side*.343,.650,z),r=.027)
        box('Heat exchanger', (side*.413,.356,-.29),(.30,.151,.34),'Ink',.019)
        for i in range(5):
            box('Cooling fin',(side*.527,.355,-.412+i*.054),(.106,.130,.018),'Machined',.006)
        box('Forked landing skid',(side*.410,.122,-.053),(.150,.096,.76),'Cast',.025)
        beam('Skid upright',(side*.41,.133,.194),(side*.32,.342,.244),.10,.10,'Machined',.018)
        beam('Skid upright',(side*.41,.133,-.305),(side*.32,.342,-.331),.10,.10,'Machined',.018)

    box('Optic hinge',(0,.332,.54),(.532,.269,.31),'Cast',.052)
    rod('Gimbal spindle',(-.283,.324,.579),(.293,.324,.579),.081,'Machined',24,.018)
    lathe('Focus barrel',(.046,.323,.63),(0,0,1),
          [(-.028,.17),(.032,.19),(.103,.179),(.131,.149),(.131,.114),(.025,.107),(-.018,.109)],
          'Cast',44,loop=True)
    ring('Knurled focus rim',(.046,.323,.753),(0,0,1),.160,.118,.061,'Machined',44)
    rod('Coated front element',(.046,.323,.732),(.046,.323,.751),.111,'Glass',44,.010)
    ring('Optic seal',(.046,.323,.754),(0,0,1),.124,.109,.013,'Ink',44)
    rod('Secondary range sensor',(-.227,.472,.544),(-.227,.472,.624),.074,'Cast',28,.011)
    rod('Range sensor window',(-.227,.472,.622),(-.227,.472,.635),.045,'Glass',24,.008)

    for side in (-1,1):
        for end in (-1,1):
            x,z = side*.92,end*.70
            beam('Split rotor arm',(side*.41,.501,end*.32),(x,.506,z),.180,.126,'Cast',.025)
            beam('Arm tension strap',(side*.45,.549,end*.36),(side*.76,.55,end*.571),.107,.024,'Machined',.008)
            hose('Sheathed motor cable',[(side*.44,.444,end*.32),(side*.62,.404,end*.42),(x,.418,z)],.031,'Rubber',12)
            lathe('Rolled duct lip',(x,0,z),(0,1,0),
                  [(.408,.349),(.415,.378),(.469,.414),(.556,.412),(.595,.391),
                   (.595,.356),(.557,.340),(.457,.334),(.414,.344)],'EnamelDark',56,loop=True)
            ring('Machined duct edge',(x,.589,z),(0,1,0),.398,.381,.023,
                 'Ochre' if side > 0 and end > 0 else 'Machined',56)
            rod('Motor housing',(x,.387,z),(x,.547,z),.122,'Cast',28,.018)
            rod('Spindle cap',(x,.531,z),(x,.566,z),.084,'Machined',28,.012)
            for i in range(7):
                a = i*tau/7 + side*.27
                box('Composite rotor blade',(x+.215*cos(a),.523,z+.215*sin(a)),
                    (.235,.036,.092),'Grip',.011,yaw=-a+.32,roll=.18*side)
            for i in range(3):
                a=i*tau/3+end*.83
                beam('Motor strut',(x+.09*cos(a),.423,z+.09*sin(a)),
                     (x+.344*cos(a),.423,z+.344*sin(a)),.046,.045,'Cast',.011)
    for x in (-.407,.407):
        box('Lamp seat',(x,.526,.540),(.163,.095,.051),'Ink',.015)
        box('Navigation lamp',(x,.530,.566),(.105,.034,.013),'Pilot' if x<0 else 'Cold',.005)


def shield():
    module_saddle(2.13,.92)
    box('Capacitor case',(0,.438,-.14),(1.13,.50,.80),'EnamelDark',.091)
    for x in (-.78,0,.78):
        at = (x,.626,.236)
        ring('Emitter face',(x,.626,.354),(0,0,1),.385,.245,.16,'Machined',40)
        rod('Insulated emitter cup',at,(x,.626,.358),.271,'Cast',36,.018)
        ring('Ceramic baffle',(x,.626,.412),(0,0,1),.238,.167,.102,'Ceramic',32)
        rod('Polarized quartz',(x,.626,.41),(x,.626,.478),.157,'Cold',32,.022)
        for a in (tau/6,tau/2,5*tau/6):
            bolt((x+.323*cos(a),.626+.323*sin(a),.428),(0,0,1),.034)
    for side in (-1,1):
        beam('Die-cast yoke',(side*1.04,.25,-.19),(side*1.19,.774,.13),.245,.275,'Ochre',.048)
    hose('Insulated bus return',[(-.60,.46,-.45),(-.52,.66,-.61),(0,.84,-.60),(.52,.66,-.61),(.60,.46,-.45)],.056,'Rubber')


def cooler():
    module_saddle(1.84,1.19)
    for x in (-.83,.83):
        box('Cast coolant manifold',(x,.647,.013),(.25,.89,1.13),'Enamel',.062)
    box('Radiator backing',(0,.615,.027),(1.64,.738,.94),'Ink',.028)
    for i in range(15):
        x=(i-7)*.104
        box('Stacked aluminum plate',(x,.64,.133),(.036,.714,1.02),'Machined',.008,pitch=.050*(-1)**i)
    for y in (.353,.907):
        rod('Braze line',(-.87,y,.565),(.87,y,.565),.046,'Copper',24,.006)
    for side in (-1,1):
        x=side*.82
        rod('Hose ferrule',(x,1.069,.20),(x,1.224,.20),.096,'Machined',24,.018)
        hose('Crimped coolant hose',[(x,1.188,.20),(x,1.335,.117),(x*.81,1.364,-.08),(x*.68,1.27,-.30),(x*.60,1.018,-.47)],.067,'Rubber')
    for i in (-1,0,1):
        box('Pressure test plug',(i*.47,1.022,.544),(.127,.118,.168),'Ochre',.020)


def pulse_hammer():
    beam('Reaction handle',(0,.16,-1.01),(0,.48,.22),.278,.285,'Cast',.034)
    beam('Overmold rear grip',(0,.183,-.97),(0,.296,-.59),.331,.335,'Rubber',.048)
    box('Tuned impact casing',(0,.60,.43),(1.21,.79,1.03),'Enamel',.125)
    box('Thermal spine',(0,1.002,.36),(.71,.173,.70),'Cast',.041)
    for x in (-.34,.34):
        box('Isolation edge rail',(x,.822,.54),(.17,.19,.82),'Ochre',.048)
        bolt((x,.924,.24),r=.047)
    for side in (-1,1):
        xx=side*.597
        box('Rubber isolated side cover',(xx,.624,.376),(.072,.450,.674),'Cast',.039)
        for i in (-1,0,1):
            box('Stamped shock baffle',(side*.635,.619+i*.092,.382),(.026,.037,.508),'Machined',.007)
        for z in (.085,.686):
            bolt((side*.634,.801,z),(side,0,0),.027)
    for x in (-.26,0,.26):
        rod('Kinetic piston',(x,.625,.871),(x,.625,1.120),.122,'Machined',32,.018)
        ring('Recoil collar',(x,.625,.922),(0,0,1),.155,.102,.111,'Cast',28)
    box('Replaceable impact shoe',(0,.599,1.147),(1.02,.365,.246),'Machined',.052)
    for x in (-.32,0,.32):
        box('Tungsten pad',(x,.60,1.286),(.213,.271,.068),'Edge',.016)
    box('Charge witness',(0,.978,.811),(.32,.067,.16),'Cold',.019)


def reel():
    module_saddle(1.78,1.29)
    rod('Steel drum',(-.60,.750,0),(.60,.750,0),.395,'Cast',44,.043)
    for x in (-.62,.62):
        ring('Winch flange',(x,.750,0),(1,0,0),.567,.159,.092,'Enamel',48)
        rod('Grease-sealed bearing',(x-.081,.750,0),(x+.081,.750,0),.189,'Machined',32,.016)
        for i in range(6):
            a=i*tau/6
            bolt((x+(.053 if x>0 else -.053),.750+.476*cos(a),.476*sin(a)),(1 if x>0 else -1,0,0),.037)
    path=[(-.54+1.08*i/490,.750+.414*cos(i*tau/35),.414*sin(i*tau/35)) for i in range(491)]
    hose('Wound braided cable',path,.036,'Copper',8)
    box('Guide frame',(0,.339,.69),(1.34,.213,.232),'Cast',.037)
    rod('Fairlead roller',(-.529,.436,.791),(.529,.436,.791),.098,'Machined',32,.016)
    hose('Free cable',[(.10,.34,.22),(.19,.331,.47),(.36,.338,.72),(.51,.465,.90),(.63,.458,1.04)],.045,'Copper')
    for x in (-.78,.78):
        beam('Winch support pedestal',(x,.207,.08),(x,.791,.068),.136,.44,'EnamelDark',.043)
    ring('Cable recovery eye',(.661,.451,1.11),(0,1,0),.127,.068,.116,'Machined',28)


def drop_hammer():
    box('Counterweighted ram block',(0,.501,0),(1.46,.88,.90),'Ochre',.132)
    box('Replaceable strike face',(0,.115,.04),(1.29,.198,.864),'Machined',.054)
    for x in (-.51,0,.51):
        box('Recessed brace bed',(x,.482,.459),(.22,.52,.059),'Cast',.025,roll=-.15)
        beam('Cast striking rib',(x-.055,.304,.497),(x+.055,.663,.499),.069,.089,'Machined',.012)
    box('Upper suspension clevis',(0,.942,0),(.73,.22,.61),'Cast',.053)
    for x in (-.277,.277):
        ring('Hanging eye',(x,1.205,0),(1,0,0),.265,.126,.127,'Cast',36)
    rod('Shackled pin',(-.42,1.20,0),(.42,1.20,0),.117,'Machined',32,.017)
    hose('Forged hook',[(0,1.245,.012),(0,1.38,.025),(0,1.50,.071),(0,1.57,.22),
                       (0,1.57,.37),(0,1.48,.462),(0,1.365,.424),(0,1.334,.314)],.095,'Machined',16,soft=True,taper=.38)
    box('Uncoupled witness',(0,.766,.404),(.19,.13,.075),'Pilot',.022)


def rebound():
    box('Bolt-on crossmember',(0,.17,.31),(2.46,.25,.533),'EnamelDark',.067)
    for x in (-1.10,1.10):
        box('Cast mounting toe',(x,.140,-.111),(.44,.236,.62),'Enamel',.067)
        ring('Bored mounting hole',(x,.146,-.441),(0,1,0),.227,.112,.205,'Enamel',36)
        ring('Washer seat',(x,.25,-.441),(0,1,0),.161,.112,.041,'Machined',36)
        beam('Triangulated load path',(x,.195,-.155),(x,.642,.094),.238,.28,'Enamel',.052)
        ring('Bearing cup',(x,.615,.128),(1,0,0),.326,.130,.243,'Enamel',44)
        ring('Bearing mouth',(x+(.137 if x>0 else -.137),.615,.128),(1,0,0),.230,.128,.064,'Machined',40)
    rod('Ground alloy shaft',(-1.294,.615,.128),(1.294,.615,.128),.125,'Machined',40,.021)
    lathe('Compressed rubber roller',(0,.615,.128),(1,0,0),[(-.795,.346),(-.786,.409),(-.753,.475),(-.686,.516),
          (-.62,.527),(.182,.527),(.245,.505),(.277,.469),(.292,.398),(.292,.202),(-.795,.202)],'Rubber',56,loop=True)
    for i in range(5):
        ring('Roller raised traction rib',(-.625+i*.190,.615,.128),(1,0,0),.538,.498,.048,'Grip',56)
    for x in (-.776,.302,.941):
        ring('Ground thrust washer',(x,.615,.128),(1,0,0),.273,.130,.060,'Machined',36)
    hose('Exposed compression spring',[(.337+.569*i/152,.615+.191*cos(i*tau/27),.128+.191*sin(i*tau/27))
         for i in range(153)],.045,'Ochre',12)


def shock():
    module_saddle(1.85,1.14)
    for x in (-.761,.761):
        ring('Bored saddle ear',(x,.205,-.604),(0,1,0),.222,.111,.192,'Machined',36)
        beam('Forged protection cheek',(x,.303,-.31),(x,.835,.065),.224,.35,'Enamel',.049)
        bolt((x,.865,.064),r=.058)
    rod('Forged ram housing',(0,.234,.05),(0,1.01,.05),.552,'Oxide',48,.059)
    ring('Circumferential cast rib',(0,.628,.05),(0,1,0),.573,.458,.084,'Oxide',44)
    ring('Compression flange',(0,.984,.05),(0,1,0),.624,.314,.152,'Cast',48)
    rod('Steel plunger',(0,.822,.05),(0,1.361,.05),.276,'Machined',44,.036)
    rod('Crown strike cap',(0,1.292,.05),(0,1.488,.05),.422,'Ochre',44,.039)
    ring('Hardened striking annulus',(0,1.471,.05),(0,1,0),.296,.207,.073,'Edge',36)
    for i in range(8):
        a=i*tau/8
        bolt((.494*cos(a),1.063,.05+.494*sin(a)),r=.047)
    for s in (-1,1):
        hose('Isolated return hose',[(s*.39,.34,.366),(s*.68,.40,.56),(s*.75,.58,.61),
                                    (s*.67,.86,.57),(s*.38,.98,.465)],.052,'Rubber')
    box('Armed witness',(0,.686,-.517),(.323,.12,.059),'Pilot',.018)


def garage():
    # Recessed rail bed and articulated rolling shutters in the service bay.
    box('Concrete foundation',(0,-.304,-1),(60,.43,23),'SlabDark',.04)
    for col in range(-7,8):
        for row in range(-3,5):
            box('Poured floor bay',(col*3.84,-.140,row*2.70),(3.811,.238,2.676),
                'BaySlab' if (col + 2*row)%5 != 0 else 'BaySlabDark',.016)
    for i in range(7):
        box('Lift aisle painted stop line',(2.31+i*.49,-.019,2.24),(.277,.007,.117),'Ochre',.002,yaw=.42)
    for x in (-1.16,1.16):
        for y,w,h,finish in ((-.008,.245,.057,'Cast'),(.023,.065,.065,'Machined'),(.055,.111,.037,'Cast')):
            box('Rolled guide rail',(x,y,-.40),(w,h,15.7),finish,.010)
        for i in range(15):
            z=-7.52+i*.91
            box('Cast rail chair',(x,.003,z),(.39,.057,.227),'Cast',.017)
            if i<11:
                for side in (-1,1):
                    bolt((x+side*.147,.030,z),r=.040)
    for x in (-3.06,3.06):
        for z in (-6.6,-2.5,1.4,5.1):
            box('Drain frame',(x,.005,z),(.43,.082,1.24),'Cast',.017)
            box('Drain cavity',(x,.047,z),(.326,.015,1.11),'Ink',.008)
            for i in range(10):
                box('Duct grate',(x,.064,z+(i-4.5)*.111),(.336,.042,.035),'Machined',.007)
    box('Masonry backing',(0,4.44,-8.24),(58,9.01,.46),'SlabDark',.030)
    for x in (-20.59,-16.83,-13.06,-9.28,-5.53,-1.8,2.07,5.89,9.61,13.37,17.13,20.89,24.65):
        for y in (1.01,3.34,5.42):
            box('Ribbed wall cassette',(x,y,-7.963),(3.66,2.22,.142),'Cast',.027)
            for rib in range(6):
                box('Pressed stiffener',(x+(rib-2.5)*.55,y,-7.863),(.061,2.12,.071),'SlabDark',.012)
    for x in (-4.92,3.05):
        box('Mast footing',(x,.207,-6.78),(.76,.431,.81),'Slab',.046)
        beam('Portal section web',(x,.351,-6.78),(x,5.89,-6.78),.284,.38,'Cast',.031)
        for z in (-6.99,-6.557):
            beam('Portal flange',(x,.351,z),(x,5.86,z),.559,.101,'Machined',.016)
        box('Collision post guard',(x,.82,-6.528),(.44,1.03,.15),'Ochre',.044)
        beam('Corner gusset',(x,4.48,-6.72),(x*.76,5.54,-6.72),.16,.29,'Cast',.021)
        for y in (1.33,4.82,5.34):
            for offset in (-.14,.14):
                bolt((x+offset,y,-6.496),(0,0,1),.061)
    box('Portal head beam',(-.93,5.55,-6.73),(8.56,.53,.48),'Cast',.045)
    box('Head beam bottom flange',(-.93,5.276,-6.73),(8.47,.091,.58),'Machined',.013)
    box('Shutter hood',(-.93,4.90,-7.192),(7.29,.42,.45),'EnamelDark',.046)
    box('Refractory opening',(-.93,1.55,-7.49),(6.96,3.11,.13),'Ink',.035)
    for i in range(6):
        y=3.20+i*.279
        box('Rolling shutter skin',(-.93,y,-7.19),(6.81,.253,.194),'EnamelDark',.018,pitch=.055)
        box('Shutter lip',(-.93,y-.114,-7.076),(6.77,.033,.053),'Cast',.008)
    box('Weighted shutter sill',(-.93,3.052,-7.135),(6.94,.143,.248),'Cast',.026)
    for i in range(5):
        x=-3.96+i*1.47
        box('Furnace mouth mullion',(x,1.50,-7.35),(.094,2.94,.122),'Cast',.016)
        box('Recessed oven light',(x+.48,.17,-7.352),(.807,.094,.119),'Heat',.021)
    for x in (-4.13,2.33):
        beam('Exhaust pipe hanger',(x,4.98,-6.543),(x,4.43,-7.14),.092,.128,'Cast',.012)
    hose('Upper conduit',[(-5.10,4.59,-7.45),(-4.92,4.35,-7.36),(-4.48,4.28,-7.34),(2.86,4.28,-7.34),
         (3.17,4.37,-7.34),(3.40,4.67,-7.37)],.073,'Cast',16)
    for x,z in ((-3.31,-3.19),(2.74,-4.01),(6.37,-.9)):
        box('Lume sealed housing',(x,4.35,z),(1.91,.17,.25),'Cast',.048)
        box('Lume diffused lens',(x,4.248,z),(1.69,.062,.133),'Cold',.023)


def inspection_stand():
    box('Steel inspection worktop',(0,-.312,-.04),(28,.535,16.1),'BaySlabDark',.045)
    box('Anodized set-in pad',(0,-.014,.055),(7.0,.057,5.22),'Ink',.021)
    for x in (-3.35,3.35):
        box('Retainer rail',(x,.017,.055),(.083,.056,5.12),'Cast',.016)
        for z in (-1.9,-.85,.6,1.85):
            bolt((x,.047,z),r=.043)
    lathe('Turntable casting',(0,0,0),(0,1,0),[(.02,1.48),(.08,1.69),(.192,1.72),(.31,1.65),
          (.352,1.53),(.425,1.50),(.456,1.43)],'Cast',64)
    ring('Index drum ring',(0,.395,0),(0,1,0),1.543,1.44,.058,'Machined',64)
    lathe('Machined mounting platen',(0,0,0),(0,1,0),[(.446,1.66),(.475,1.74),(.528,1.740),
          (.558,1.67),(.561,1.62)],'BenchPlate',64)
    for a in range(12):
        t=tau*a/12
        x,z=1.602*cos(t),1.602*sin(t)
        ring('Counterbore seat',(x,.555,z),(0,1,0),.065,.034,.026,'Machined',20)
    for z in (-.64,0,.64):
        box('Platen T-slot',(0,.561,z),(2.68,.009,.039),'Ink',.002)
    for i in range(28):
        angle = i*tau/28
        x,z = sin(angle),cos(angle)
        box('Rotary index mark',(1.672*x,.562,1.672*z),
            (.014,.007,.055 if i % 7 == 0 else .031),
            'Ochre' if i % 7 == 0 else 'Edge',.001,yaw=angle)
    for x in (-1.74,1.74):
        box('Platen clamp', (x,.192,.03),(.410,.27,.39),'Cast',.046)
        bolt((x,.332,.03),r=.068)

    box('Shop wall',(0,2.95,-6.82),(28,6,.31),'SlabDark',.026)
    for col in range(-4,5):
        x = col * 3.03
        box('Pressed wall panel',(x,2.11,-6.64),(2.96,4.16,.15),'BenchPanel',.031)
        box('Wall panel shoulder',(x+1.47,2.06,-6.52),(.098,4.18,.184),'Cast',.018)
        box('Wall kick plate',(x,.224,-6.49),(2.90,.398,.12),'Cast',.022)
    box('Steel conduit tray',(-1.1,2.42,-6.38),(17.2,.116,.142),'Cast',.019)
    box('Frosted window back',(-4.15,1.80,-6.49),(4.12,1.04,.122),'Ink',.026)
    for side in (-1,1):
        box('Service window lens',(-4.15+side*1.02,1.80,-6.412),(1.93,.82,.093),'BenchLamp',.015)
        for i in range(6):
            box('Service window louvre',(-4.15+side*1.02,1.46+i*.137,-6.327),(2.0,.048,.102),'Cast',.012)
    for x in (1.63,4.8):
        box('Hanging task lamp',(x,3.40,-5.48),(2.05,.19,.47),'Cast',.047)
        box('Task lamp diffuser',(x,3.294,-5.41),(1.83,.038,.285),'Cold',.013)


def paint_curvature(mesh, editable_mesh):
    """Record polish on the convex shoulders and grime in creases, in separate channels."""
    finish = mesh.color_attributes.new(name='PartFinish', type='FLOAT_COLOR', domain='CORNER')
    mesh.color_attributes.active_color = finish
    mesh.color_attributes.render_color_index = 0
    editable_mesh.verts.ensure_lookup_table()
    angles = {edge: edge.calc_face_angle_signed(0) for edge in editable_mesh.edges}
    mask = []
    for vertex in editable_mesh.verts:
        turns = [angles[edge] for edge in vertex.link_edges]
        polish = min(1, max([0, *turns]) * 2.35)
        crease = min(1, -min([0, *turns]) * 2.65)
        mask.append((polish, crease, 0, 1))
    for loop in mesh.loops:
        finish.data[loop.index].color = mask[loop.vertex_index]


def build_asset(name, builder, preview_position, *, curvature=False):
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
            # Validate every closed solid independently before joining the render assembly.
            bm = bmesh.new()
            bm.from_mesh(mesh)
            manifold = all(edge.is_manifold for edge in bm.edges)
            volume = bm.calc_volume(signed=True)
            if not manifold or volume <= 0:
                bm.free()
                raise ValueError(f'{name}/{source.name}: open or inverted mesh')
            if curvature:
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
        print(f'ASSEMBLY {name}: {len(clones)} closed parts, {len(joined.data.loop_triangles)} triangles, '
              f'{len(joined.data.materials)} materials', flush=True)
        bpy.ops.export_scene.fbx(filepath=str(OUT / (name + '.fbx')), use_selection=True,
                                 object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                                 mesh_smooth_type='OFF', bake_anim=False, colors_type='LINEAR')
    finally:
        for obj in list(export.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(export)
    for obj in collection.objects:
        obj.location = native(preview_position)
    return collection


def main():
    build_asset('LoaderBody', loader_body, (0,.77,0))
    build_asset('LiftUprights', upright, (0,.69,.94))
    build_asset('LiftCarriage', carriage, (0,.69,.94))
    build_asset('RotatingBeacon', beacon, (-.68,3.15,-.56))
    traction = build_asset('TractionWheel', wheel, (-1.29,.71,1.12))
    wheel_preview = bpy.data.collections.new('Installed wheel previews')
    scene.collection.children.link(wheel_preview)
    for at, scale in (((1.29,.71,1.12),1),((-1.29,.604,-1.12),.855),((1.29,.604,-1.12),.855)):
        for obj in traction.objects:
            copy = obj.copy()
            copy.location = native(at)
            copy.scale = (scale,) * 3
            wheel_preview.objects.link(copy)

    for i, (name, builder) in enumerate((('SawModule',saw),('ArcModule',arc),('GrenadeModule',grenade),
            ('SentinelPod',drone),('EmergencyShield',shield),('CoolingCore',cooler),('ArmorHammer',pulse_hammer),
            ('ReturnWinch',reel),('OverheadHammer',drop_hammer),('ReboundSpindle',rebound),('ShockPin',shock))):
        build_asset(name, builder, (5+3.2*(i%4),0,3.2*(i//4)))

    bay = build_asset('ServiceBay', garage, (0,0,23))
    bay.hide_viewport = True
    stand = build_asset('InspectionStand', inspection_stand, (0,0,13))
    stand.hide_viewport = True

    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                area.spaces.active.clip_end = 120
                area.spaces.active.region_3d.view_distance = 13
                area.spaces.active.region_3d.view_location = (-2.5,0,1.1)
                area.spaces.active.shading.color_type = 'MATERIAL'
    bpy.ops.outliner.orphans_purge(do_local_ids=True, do_linked_ids=False, do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'MillMachines.blend'), compress=True)


if __name__ == '__main__':
    main()
