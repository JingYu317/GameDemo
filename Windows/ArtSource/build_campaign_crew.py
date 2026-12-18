"""Hard-surface salvage machines, authored in meters and exported to Unity."""
from math import cos, sin, tau
from pathlib import Path
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_machine_set as kit
from build_machine_set import box, beam, bolt, hose, ring, rod, sweep


UP = (0, 1, 0)
FRONT = (0, 0, 1)


def casting(name, width, length, base, crown, material, nose=.8):
    outline = [(-.5, -.35), (-.39, -.5), (.39, -.5), (.5, -.35),
               (.5, .29), (.33 * nose, .5), (-.33 * nose, .5), (-.5, .29)]
    profiles = ((base, .90), (base + (crown - base) * .20, 1),
                (crown - (crown - base) * .26, 1), (crown, .89))
    return sweep(name, [[(x * width * scale, y, z * length * scale)
                         for x, z in outline] for y, scale in profiles], material, .026)


def axle_wheel(x, z, radius, span=.16):
    side = 1 if x > 0 else -1
    center = (x, radius, z)
    axis = (side, 0, 0)
    ring('Rounded work tire', center, axis, radius, radius * .57, span, 'Rubber', 32)
    ring('Forged hub lip', (x + side * span * .40, radius, z), axis,
         radius * .62, radius * .46, .044, 'Ochre', 24)
    rod('Bearing housing', center, (x + side * (span * .5 + .029), radius, z),
        radius * .44, 'Cast', 20)
    for i in range(10):
        angle = tau * i / 10
        box('Tire cleat', (x, radius + .958 * radius * cos(angle), z + .958 * radius * sin(angle)),
            (span * .93, radius * .14, radius * .31), 'Grip', .009, pitch=angle)
    for i in range(4):
        angle = tau * i / 4
        bolt((x + side * span * .52, radius + radius * .30 * cos(angle),
              z + radius * .30 * sin(angle)), axis, .014)


def tread(x, z, length, radius, width=.26):
    side = 1 if x > 0 else -1
    reach = length / 2 - radius
    # Use straight runs and the two rounded ends of the continuous belt.
    outline = [(radius + radius * cos(i * tau / 16),
                z + d * reach + radius * sin(i * tau / 16))
               for d, indices in ((1, range(9)), (-1, range(8, 17))) for i in indices]
    sweep('Continuous track belt', [[(edge, y, run) for y, run in outline]
                                   for edge in (x - width / 2, x + width / 2)], 'Rubber', .016)
    for pivot in (z - reach, z, z + reach):
        rod('Road wheel', (x + side * width * .39, radius, pivot),
            (x + side * width * .59, radius, pivot), radius * .66, 'Machined', 20)
    for i in range(8):
        run = z + (i / 7 - .5) * 2 * reach
        for y in (radius * .13, radius * 1.90):
            box('Belt shoe', (x, y, run), (width * 1.08, radius * .18, length * .077), 'Cast', .009)


def eye(at, r=.08, lamp='Cold'):
    x, y, z = at
    ring('Sensor shroud', at, FRONT, r, r * .70, r * .74, 'Machined', 24)
    rod('Recessed optical glass', (x, y, z - r * .24), (x, y, z + r * .11), r * .68, lamp, 24)


def piston(a, b, r):
    a, b = Vector(a), Vector(b)
    rod('Hydraulic cylinder', a, a.lerp(b, .65), r, 'Cast', 20)
    rod('Chromed piston rod', a.lerp(b, .55), b, r * .62, 'Machined', 20)
    for t in (.12, .59):
        ring('Cylinder end collar', a.lerp(b, t), b - a, r * 1.07, r * .82, r * .48, 'Ochre', 16)


def vents(x, y, z, count, spacing, height):
    for i in range(count):
        box('Stamped cooling louver', (x + (i - (count - 1) * .5) * spacing, y, z),
            (spacing * .53, height, .042), 'Machined', .006, yaw=.19)


def hauler():
    casting('Short welded tug shell', 1.22, 1.34, .20, .69, 'EnamelDark', .73)
    for side in (-1, 1):
        for z in (-.42, .40):
            axle_wheel(.54 * side, z, .24)
        beam('Wrapped bumper', (.38 * side, .34, .61), (.56 * side, .34, .35), .105, .14, 'Machined')
        beam('Rear rack diagonal', (side * .45, .63, -.44), (side * .32, 1.01, .11), .06, .074, 'Ochre')
        box('Tiedown lug', (side * .43, .82, -.25), (.08, .34, .08), 'Ochre', .013)
    box('Forward stout bumper', (0, .34, .69), (.80, .16, .16), 'Cast', .027)
    box('Recessed drive-cage', (0, .74, -.19), (.78, .25, .73), 'Enamel', .046)
    for z in (-.50, .09):
        beam('Rack crossbar', (-.44,.94,z), (.44,.94,z), .062, .072, 'Ochre')
    eye((0, .55, .66), .11)
    vents(0, .45, .687, 7, .064, .06)


def runner():
    casting('Offset aluminum nose', .62, 1.66, .25, .72, 'Oxide', .44)
    for side in (-1, 1):
        axle_wheel(.40 * side, -.34, .345, .18)
        piston((side*.30, .37, -.33), (side*.225, .77, -.02), .057)
        beam('Nose prong', (side*.255, .40, .38), (side*.130, .33, 1.02), .105, .115, 'Machined')
        box('Rear exhaust cap', (side*.215,.53,-.83), (.15,.15,.16), 'Cast', .022)
        bolt((side*.23,.69,-.38), r=.027)
    rod('Nose caster', (-.14,.15,.57), (.14,.15,.57), .144, 'Rubber', 28)
    box('Canopy', (0,.74,-.11), (.34,.15,.45), 'Ink', .035)
    eye((0,.55,.81), .083, 'Pilot')
    box('Remaining battery pilot', (0,.828,-.265), (.143,.021,.05), 'Heat', .006)


def gunner():
    casting('Gun-carriage ring casting', 1.17, 1.14, .42, .76, 'Cast')
    for i in range(3):
        angle = tau * i / 3 + tau / 6
        x, z = sin(angle), cos(angle)
        beam('Folding tripod leg', (x*.29,.56,z*.29), (x*.72,.11,z*.72), .16,.13,'Machined')
        box('Track shoe foot', (x*.73,.096,z*.73), (.24,.155,.26), 'Rubber', .033, yaw=angle)
        piston((x*.32,.53,z*.32), (x*.66,.20,z*.66), .055)
        bolt((x*.52,.54,z*.52), r=.026)
    ring('Traversing race', (0,.78,0), UP, .49, .31, .12, 'Ochre', 30)
    box('Offset receiver', (0,.91,-.075), (.65,.26,.69), 'Enamel', .044)
    for x in (-.16,.16):
        rod('Compression barrel', (x,.90,.20), (x,.90,.87), .057, 'Machined', 20)
        ring('Reinforced exhaust muzzle', (x,.90,.85), FRONT, .085,.043,.18,'Cast',24)
    eye((0,1.025,.25), .073)
    vents(0, .90, -.43, 7, .075, .12)


def shield():
    for x in (-.47,.47):
        tread(x, -.12, 1.31, .23)
    casting('Shield ram chassis', 1.20, 1.35, .27,.66,'EnamelDark')
    sweep('Curved overlapping armor', [[(x, y, z) for x, z in
          ((-.72,.49),(-.58,.64),(-.31,.78),(.31,.78),(.58,.64),(.72,.49),
           (.68,.38),(.28,.62),(-.28,.62),(-.68,.38))]
          for y in (.23,.92)], 'Cast', .039)
    for x, z in ((-.58,.65),(-.29,.79),(0,.81),(.29,.79),(.58,.65)):
        box('Replaceable wear strip', (x,.55,z),(.115,.57,.066),'Ochre',.016)
        bolt((x,.80,z+.035), FRONT, .026)
    box('Armored driver cupola', (0,.79,-.21), (.71,.40,.63),'Enamel',.046)
    eye((0,.98,.13),.101)
    for side in (-1,1):
        piston((side*.47,.48,-.24),(side*.66,.55,.52),.070)


def repair():
    casting('Triangular avionics casting', .67,.95,.49,.79,'Ceramic',.57)
    for i in range(3):
        angle = tau * i / 3
        x,z = sin(angle) * .61, cos(angle) * .59
        beam('Twin rib arm', (x*.34,.63,z*.33),(x,.66,z),.109,.067,'Machined')
        ring('Rotor duct', (x,.69,z), UP,.242,.211,.11,'Enamel',30)
        rod('Brushless rotor hub', (x,.638,z),(x,.76,z),.067,'Cast',20)
        for blade in range(3):
            a = blade * tau / 3 + angle
            box('Pitched fan blade', (x+.118*sin(a),.69,z+.118*cos(a)),
                (.056,.023,.184),'Machined',.007,yaw=a,roll=.18)
        box('Wear shoe on duct', (x,.614,z-.200),(.146,.043,.055),'Ochre',.008)
    eye((0,.58,.453),.075)
    ring('Repair charge coil',(0,.451,-.073),UP,.221,.147,.093,'Copper',28)
    rod('Emitter lens',(0,.365,-.073),(0,.44,-.073),.132,'Cold',24)


def mortar():
    for x in (-.48,.48):
        tread(x, 0, 1.55, .236)
    casting('Tracked shell carrier',1.19,1.55,.29,.69,'Oxide')
    ring('Mortar turntable',(0,.69,-.14),UP,.435,.24,.135,'Machined',32)
    a,b = (0,.76,-.36),(0,1.34,.40)
    rod('Recoil chamber',a,b,.23,'Cast',28)
    ring('Heat-stained muzzle',b,Vector(b)-Vector(a),.256,.145,.20,'Copper',28)
    for side in (-1,1):
        piston((side*.29,.70,-.32),(side*.20,1.13,.28),.069)
        box('Bracketed transport shell',(side*.34,.78,-.24),(.15,.19,.61),'Ochre',.024)
        bolt((side*.34,.875,-.27),r=.027)
    eye((0,.55,.76),.088,'Pilot')


def foreman():
    for x in (-.70,.70):
        tread(x,-.08,1.68,.285,.34)
    casting('Press carrier armored bed',1.69,1.86,.37,.79,'Ochre')
    box('Flywheel case',(0,1.11,-.36),(1.16,.68,.76),'Cast',.058)
    ring('Pressed flywheel flange',(0,1.16,-.76),FRONT,.325,.246,.135,'Copper',28)
    for side in (-1,1):
        x=side*.63
        beam('Press column',(x,.66,.67),(x,1.70,.38),.24,.267,'Machined',.025)
        piston((x,1.56,.51),(x,.71,.79),.113)
        bolt((x,1.60,.62),FRONT,.048)
        hose('Pump return hose',[(x,.83,-.21),(x*1.18,1.19,-.12),(x,1.52,.48)],.043,'Rubber',8,True)
    box('Upper ram frame',(0,1.63,.44),(1.49,.24,.54),'Oxide',.055)
    box('Ram strike plate',(0,.71,.85),(1.44,.24,.56),'Machined',.041)
    eye((0,1.265,.076), .127,'Heat')
    vents(0, 1.08, .065, 9, .087, .13)


def pump():
    for side in (-1,1):
        for z in (-.58,.50):
            axle_wheel(side*.69,z,.36,.22)
    casting('Low pump skid',1.40,1.81,.31,.70,'Cast')
    for side in (-1,1):
        x = side*.40
        rod('Pressure shell',(x,.75,-.31),(x,1.36,-.31),.33,'Enamel',32)
        ring('Pressure vessel flange',(x,1.12,-.31),UP,.353,.30,.116,'Machined',32)
        rod('Ribbed vent chimney',(x,1.26,-.31),(x,1.90,-.31),.144,'Copper',26)
        for y in (1.54,1.69,1.85):
            ring('Chimney gasket',(x,y,-.31),UP,.163,.127,.051,'Cast',24)
        hose('External coolant return',[(x,.64,.60),(x*1.57,1.00,.38),(x*1.70,1.33,-.25),
             (x,1.48,-.31)],.079,'Rubber',12,True)
        piston((x,.63,.03),(x,.86,.98),.114)
    box('Shielded pump manifold',(0,.82,.67),(1.14,.39,.45),'Oxide',.054)
    eye((0,.85,.925),.12,'Heat')
    vents(0,.95,.918,9,.094,.10)


def switch():
    casting('Substation armored plinth',1.72,1.57,.38,.83,'EnamelDark')
    for side in (-1,1):
        for z in (-.59,.57):
            beam('Splayed grounding leg',(side*.51,.59,z*.64),(side*.91,.15,z),.25,.21,'Cast',.026)
            box('Ground shoe',(side*.91,.09,z),(.35,.18,.36),'Machined',.022)
        box('Segmented bus cage',(side*.61,1.03,-.18),(.26,.83,1.17),'Copper',.022)
        for i in range(6):
            box('Transformer radiator rib',(side*.68,1.04,-.66+i*.182),(.23,.75,.083),'Machined',.016)
    box('Transformer lid',(0,1.44,-.21),(1.40,.19,1.10),'Enamel',.045)
    for x in (-.49,0,.49):
        rod('Ceramic insulator core',(x,1.49,-.24),(x,2.04,-.24),.09,'Ceramic',22)
        for y in (1.60,1.70,1.80,1.90):
            ring('Insulator skirt',(x,y,-.24),UP,.151,.083,.065,'Ceramic',24)
        hose('Flexible insulated jumper',[(x,2.025,-.24),(x,2.095,.09),(x,1.96,.54),
             (x,1.54,.66)],.054,'Rubber',10,True)
    box('Interlock faceplate',(0,1.12,.48),(.87,.46,.25),'Cast',.054)
    eye((0,1.13,.632),.154,'Cold')
    for x in (-.285,.285):
        bolt((x,1.285,.605), FRONT, .03)


def hook():
    for x in (-.72,.72):
        tread(x,-.05,2.05,.27,.30)
    casting('Low reach undercarriage',1.64,1.92,.39,.67,'Cast')
    for side in (-1,1):
        x=side*.61
        beam('Braced gantry upright',(x,.58,-.47),(x,1.93,-.36),.246,.278,'Ochre',.031)
        beam('Dovetail jib arm',(x,1.91,-.37),(x*.75,1.86,.77),.202,.22,'Cast',.031)
        piston((x,.74,-.60),(x*.86,1.82,.39),.074)
        bolt((x,1.88,-.175),FRONT,.039)
    box('Suspended brass hoist',(0,1.80,.67),(1.15,.34,.46),'Copper',.055)
    rod('Winch drum',(-.36,1.70,.72),(.36,1.70,.72),.16,'Machined',28)
    for i in range(5):
        ring('Wound winch cable',(-.235+i*.117,1.70,.72),(1,0,0),.174,.144,.091,'Ink',24)
    rod('Tensioned hook line',(0,.81,.78),(0,1.56,.78),.042,'Machined',16)
    ring('Segmented lifting magnet',(0,.75,.78),UP,.426,.20,.151,'Oxide',32)
    rod('Magnet pole',(0,.645,.78),(0,.80,.78),.23,'Cast',28)
    eye((0,1.79,.911),.12,'Heat')
    vents(0,.61,.942,11,.091,.09)


def shunter():
    for side in (-1,1):
        for z in (-.68,.61):
            axle_wheel(side*.78,z,.395,.25)
    casting('Heavy shunting chassis',1.73,2.21,.43,.99,'Oxide')
    box('Canted machinery cowling',(0,1.15,-.35),(1.28,.58,1.44),'EnamelDark',.081)
    box('Vent recess',(0,1.42,-.56),(1.03,.09,.68),'Ink',.038)
    for i in range(6):
        box('Stamped top radiator grille',(0,1.477,-.82+i*.103),(.96,.033,.054),'Machined',.009)
    for side in (-1,1):
        x=side*.60
        piston((x,.61,.23),(x,.43,1.36),.118)
        beam('Pilot guard diagonal',(side*.71,.68,.73),(side*.78,.40,1.43),.16,.19,'Cast',.022)
        eye((side*.43,.90,1.044),.104,'Heat')
        bolt((side*.57,1.25,.342),FRONT,.048)
        hose('Armored hydraulic return',[(x,.84,1.12),(x*1.26,1.07,.54),(x*1.11,1.13,-.40)],
             .05,'Rubber',10,True)
    sweep('Tapered rail plow', [[(x,y,z) for x,z in ((-.87,1.13),(-.65,1.41),(0,1.59),
        (.65,1.41),(.87,1.13),(.71,1.02),(0,1.36),(-.71,1.02))]
        for y in (.16,.48)],'Machined',.027)
    for x in (-.58,-.31,.31,.58):
        box('Bumper warning inlay',(x,.42,1.47-abs(x)*.16),(.115,.073,.051),'Ochre',.006)
    box('Power pack front face',(0,1.12,.447),(1.16,.28,.14),'Cast',.037)
    eye((0,1.12,.541),.139,'Pilot')


ASSEMBLIES = (
    ('CrewHauler',hauler),('CrewRunner',runner),('CrewGunner',gunner),('CrewShield',shield),
    ('CrewRepair',repair),('CrewMortar',mortar),('CrewForeman',foreman),('CrewPump',pump),
    ('CrewSwitch',switch),('CrewHook',hook),('CrewShunter',shunter),
)


def area_light(name, location, target, power, color, size):
    lamp = bpy.data.lights.new(name, 'AREA')
    lamp.energy, lamp.color, lamp.shape, lamp.size = power, color, 'DISK', size
    obj = bpy.data.objects.new(name, lamp)
    kit.scene.collection.objects.link(obj)
    obj.location = kit.native(location)
    obj.rotation_euler = (Vector(kit.native(target)) - obj.location).to_track_quat('-Z','Y').to_euler()


def main():
    scene = kit.scene
    for index, (name, build) in enumerate(ASSEMBLIES):
        row, column = divmod(index,4)
        center = 1.5 if row < 2 else 1
        kit.build_asset(name, build, ((column-center)*3.2,0,(row-1)*3.45), curvature=True)

    bpy.ops.mesh.primitive_plane_add(size=200)
    floor = bpy.context.object
    floor.name = 'Studio sweep'
    floor.location.z = -.043
    floor.data.materials.append(kit.materials['BenchPanel'])
    scene.world = bpy.data.worlds.new('Cool factory ambient')
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value = (.24,.31,.38,1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value = .42
    area_light('Warm work light',(-3,9,4),(0,0,0),2150,(1,.82,.65),6)
    area_light('Cold warehouse skylight',(5,8,-4),(0,0,0),1700,(.63,.82,1),6)
    area_light('Edge light',(0,5,-8),(0,0,0),1390,(.88,.94,1),4)
    cam_data = bpy.data.cameras.new('Crew overview')
    camera = bpy.data.objects.new('Crew overview', cam_data)
    scene.collection.objects.link(camera)
    camera.location = kit.native((4,19,15))
    camera.rotation_euler = (Vector(kit.native((0,.35,-.03))) - camera.location).to_track_quat('-Z','Y').to_euler()
    cam_data.type, cam_data.ortho_scale = 'ORTHO', 13.5
    scene.camera = camera
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 20
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1550, 1110
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    out = kit.ROOT.parent / 'Previews'
    out.mkdir(exist_ok=True)
    scene.render.filepath = str(out / 'CampaignCrew.png')
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                area.spaces.active.region_3d.view_perspective = 'CAMERA'
                area.spaces.active.shading.color_type = 'MATERIAL'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(kit.ROOT / 'CampaignCrew.blend'), compress=True)
    bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    main()
