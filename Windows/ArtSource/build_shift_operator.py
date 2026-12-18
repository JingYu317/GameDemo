"""Build the salvage operator as closed meshes around the in-game motion pivots."""

from math import atan2, cos, pi, radians, sin, tau
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_machine_set as kit
from build_machine_set import beam, bolt, box, hose, lathe, ring, rod, sweep

import bpy


def finish(name, hex_color, metal, roughness):
    color = [int(hex_color[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    color = tuple(v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4 for v in color) + (1,)
    material = bpy.data.materials.new('Mill_' + name)
    material.diffuse_color = color
    material.use_nodes = True
    shader = material.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = color
    shader.inputs['Metallic'].default_value = metal
    shader.inputs['Roughness'].default_value = roughness
    kit.materials[name] = material


def garment(name, sections, material, bevel=.018, tension=0):
    # y, half-width, half-depth, front offset. The fabric relaxes asymmetrically between seams.
    loops = []
    for y, width, depth, offset in sections:
        loop = []
        for i in range(36):
            angle = (i + .5) * tau / 36
            x, z = cos(angle), sin(angle)
            fold = tension * (sin(3 * angle + y * 31) + .37 * sin(7 * angle - y * 19))
            loop.append(((1 if x > 0 else -1) * abs(x)**.73 * width + fold * x, y,
                         offset + (1 if z > 0 else -1) * abs(z)**.78 * depth + fold * z))
        loops.append(loop)
    return sweep(name, loops, material, bevel, smooth=True)


def visor(name, width, depth, low, high, material, seal=0):
    loops = []
    for i in range(29):
        a = (i / 28 - .5) * 2.29
        bend = (1 - cos(a)) * .075
        loops.append([(r * width * sin(a), y + bend, .024 + r * depth * cos(a))
                      for r, y in ((1, low), (1, high), (1 - seal, high), (1 - seal, low))])
    return sweep(name, loops, material, .003, smooth=True)


def chest():
    garment('Tailored canvas work jacket', [(-.19,.24,.155,-.02),(-.149,.286,.196,-.008),
            (-.115,.287,.204,-.006),(-.08,.279,.195,-.009),(-.036,.289,.206,-.013),
            (.026,.273,.194,-.009),(.076,.288,.195,-.008),(.128,.291,.203,-.008),
            (.192,.302,.207,.002),(.252,.332,.220,.002),(.308,.360,.204,-.005),
            (.359,.367,.183,-.017),(.413,.324,.163,-.028),(.461,.237,.141,-.034),
            (.486,.167,.126,-.038)], 'Twill', .008, tension=.009)
    garment('Raised cloth stand collar', [(.449,.180,.128,-.018),(.485,.164,.124,-.021),
            (.516,.147,.115,-.017),(.535,.136,.112,-.014)], 'JacketLining', .007)
    ring('Respirator collar', (0,.485,-.003), (0,1,0), .165,.104,.111,'Mold',32)
    hose('Bound jacket opening',[(0,-.053,.189),(.012,.053,.199),(.006,.177,.215),
         (-.002,.29,.215),(-.018,.387,.175),(-.030,.46,.118)],.019,'JacketLining',10,soft=True)
    hose('Tucked zipper',[(0,-.046,.204),(.014,.060,.218),(.007,.188,.231),
         (.000,.281,.232),(-.016,.368,.199)],.0055,'VentSteel',8,soft=True)
    box('Jacket zipper pull',(-.014,.388,.189),(.024,.052,.017),'VentSteel',.006,roll=.17)
    for side in (-1,1):
        hose('Reinforced raglan seam',[(side*.116,.464,.109),(side*.207,.417,.128),
             (side*.278,.362,.120),(side*.323,.288,.098),(side*.308,.218,.116)],
             .008,'JacketLining',8,soft=True)
        box('Box-pleated canvas pocket',(side*.132,.121,.189),(.126,.136,.066),
            'JacketLining',.020,pitch=-.13,roll=side*.08)
        box('Double folded pocket flap',(side*.135,.178,.219),(.147,.045,.031),
            'Twill',.008,roll=side*.07)
        rod('Press stud',(side*.121,.174,.233),(side*.121,.174,.245),.013,'VentSteel',16,.003)
        hose('Pocket welt',[(side*.076,.080,.227),(side*.129,.065,.233),(side*.19,.081,.213)],
             .0045,'IvoryStitch',8,soft=True)
    garment('Load belt', [(-.141,.285,.214,0),(-.12,.302,.218,0),(-.063,.302,.218,0),(-.048,.28,.204,0)],'Leather', .008)
    box('Belt quick release',(0,-.10,.224),(.151,.076,.054),'Machined',.012)
    box('Buckle void',(0,-.10,.254),(.094,.025,.012),'Ink',.004)
    for side in (-1,1):
        x = side*.22
        sweep('Cut-to-shape harness webbing', [
            [(x + dx,.01,z) for dx,z in ((-.036,.192),(.036,.187),(.036,.219),(-.036,.223))],
            [(x + dx,.256,z) for dx,z in ((-.036,.198),(.036,.178),(.036,.212),(-.036,.232))],
            [(x + dx,.415,z) for dx,z in ((-.036,.094),(.036,.073),(.036,.104),(-.036,.125))],
            [(x + dx,.433,z) for dx,z in ((-.035,-.059),(.035,-.059),(.035,-.087),(-.035,-.087))],
            [(x + dx,.339,z) for dx,z in ((-.035,-.187),(.035,-.163),(.035,-.208),(-.035,-.228))],
        ], 'Webbing', .009, smooth=True)
        for i in range(6):
            box('Harness bar tack',(x + side*.01,.273+i*.012,.215-i*.0055),(.044,.004,.011),
                'IvoryStitch',.0014,roll=side*.06)
        ring('Strap adjuster casting',(x,.202,.229),(0,0,1),.049,.031,.024,'VentSteel',16)
        box('Tool roll',(side*.268,-.127,.012),(.132,.190,.208),'Leather',.023,roll=radians(-side*8))
        box('Pouch flap',(side*.278,-.058,.021),(.136,.05,.199),'JacketLining',.009)
    garment('Staggered back harness pad',[(.026,.233,.047,-.201),(.163,.269,.069,-.204),
            (.349,.238,.057,-.209),(.419,.178,.047,-.184)],'JacketLining',.015)
    box('Back cradle',(0,.211,-.251),(.467,.428,.155),'Cast',.041)
    box('Heatshield enclosure',(0,.218,-.347),(.382,.365,.237),'PaintedServo',.038)
    box('Battery release on top',(0,.423,-.36),(.202,.059,.134),'ArmorOchre',.013)
    for side in (-1,1):
        x = side*.208
        lathe('Drawn air cylinder',(x,.01,-.31),(0,1,0),
              [(0,.047),(.024,.071),(.304,.071),(.354,.058),(.375,.031),(.391,.031)],
              'VentSteel',36)
        ring('Bottle band',(x,.097,-.31),(0,1,0),.081,.070,.045,'Webbing',28)
        ring('Bottle band',(x,.288,-.31),(0,1,0),.081,.070,.045,'Webbing',28)
        bolt((x,.405,-.309),(0,1,0),.022)
        hose('Bottle valve line',[(x,.39,-.31),(x,.444,-.295),(side*.141,.447,-.275),
             (side*.119,.413,-.253)],.012,'Rubber',10,soft=True)
    box('Inset exhaust recess',(0,.278,-.468),(.288,.166,.033),'Ink',.017)
    for i in range(7):
        box('Louver formed lip',((i-3)*.037,.277,-.488),(.016,.133,.023),'VentSteel',.005,roll=.15)
    box('Recessed battery witness',(-.09,.079,-.474),(.067,.021,.020),'Cold',.006)
    hose('Flexible pack feed',[(.165,.071,-.448),(.274,.055,-.418),(.301,.104,-.321),
                              (.302,.191,-.237),(.323,.232,-.146)],.019,'Mold',12,soft=True)


def helmet():
    garment('Neck seal',[(-.223,.111,.114,0),(-.142,.126,.115,-.015),(-.087,.139,.120,-.025)],'Mold',.011)
    garment('Moulded lower guard',[(-.207,.119,.133,.055),(-.187,.179,.175,.052),(-.106,.223,.184,.007),
            (.039,.235,.177,-.017),(.115,.202,.169,-.046)],'Cast',.022)
    garment('Pressed fire helmet',[(-.030,.239,.238,-.032),(.038,.247,.243,-.046),
            (.096,.236,.233,-.049),(.151,.224,.219,-.049),(.193,.193,.191,-.055),
            (.225,.148,.153,-.054),(.251,.085,.114,-.051),(.260,.037,.068,-.049)],'ArmorOchre',.013)
    garment('Rolled brim',[(-.063,.234,.242,.014),(-.049,.249,.269,.012),
            (-.023,.256,.272,.010),(.014,.243,.250,-.008)],'VentSteel',.007)
    visor('Continuous rubber shield seal',.25,.246,-.149,-.031,'Mold',.16)
    visor('Polished amber face shield',.247,.257,-.125,-.041,'Visor',.095)
    visor('Face-shield lip',.248,.259,-.133,-.121,'VentSteel',.065)
    for side in (-1,1):
        rod('Hinge recess',(side*.212,-.066,-.039),(side*.256,-.066,-.039),.075,'Ink',24,.009)
        ring('Shield hinge face',(side*.254,-.066,-.039),(1,0,0),.064,.039,.025,'VentSteel',28)
        bolt((side*.253,-.066,-.039),(side,0,0),.025)
        rod('Filter metal cup',(side*.136,-.158,.161),(side*.163,-.155,.216),.051,'Cast',28,.007)
        ring('Filter front lip',(side*.163,-.155,.218),(side*.46,0,.89),.049,.034,.018,'VentSteel',28)
        for vent in range(4):
            box('Recessed filter slot',(side*.166,-.178+vent*.014,.231),(.049,.006,.015),'Ink',.002,yaw=side*.46)
        for vent in range(3):
            box('Crown vent',(side*(.215-.010*vent),.100+.024*vent,-.126-.013*vent),
                (.026,.017,.092),'Ink',.007,roll=side*.38)
    box('Breather seal',(0,-.163,.212),(.129,.085,.084),'Mold',.024)
    for i in range(3):
        box('Grille fin',(0,-.184+.019*i,.256),(.062,.006,.012),'Machined',.003)
    hose('Double rolled crown rib',[(0,.207,.109),(0,.249,.022),(0,.256,-.104),(0,.220,-.209)],.013,
         'ArmorOchre',12,soft=True)
    box('Lamp hinge shoe',(-.210,.055,.108),(.096,.075,.103),'VentSteel',.016,yaw=-.20)
    rod('Side-mounted lamp casing',(-.222,.06,.142),(-.231,.065,.231),.050,'Cast',32,.012)
    ring('Recessed work lamp bezel',(-.232,.065,.229),(-.11,.06,1),.052,.033,.024,'Machined',32)
    rod('Frosted lamp center',(-.233,.066,.230),(-.234,.066,.241),.031,'WorkLamp',36,.003)
    hose('Chin strap',[(-.214,-.064,-.053),(-.185,-.166,-.047),(-.135,-.203,.025),
                        (0,-.214,.127),(.143,-.187,.013),(.215,-.065,-.048)],.014,'Webbing',10,soft=True)


def sleeve():
    garment('Twill jacket sleeve',[(-.38,.083,.085,.103),(-.323,.103,.102,.079),(-.289,.122,.104,.048),
            (-.259,.121,.111,.034),(-.219,.118,.112,.010),(-.163,.126,.123,-.024),
            (-.112,.131,.128,-.030),(-.076,.134,.137,-.038),(.021,.148,.133,-.020),
            (.080,.089,.092,-.019)],'Twill',.009,tension=.007)
    garment('Quilted shoulder reinforcement',[(-.061,.142,.149,-.032),(-.010,.150,.157,-.033),
            (.052,.158,.148,-.023),(.098,.103,.104,-.013)],'JacketLining',.010,tension=.005)
    hose('Shoulder outer welt',[(-.133,.008,.063),(-.102,.050,.092),(.016,.077,.103),(.114,.039,.061)],
         .008,'IvoryStitch',10,soft=True)
    beam('Shoulder reflector',(-.118,.054,.093),(-.030,.064,.112),.025,.019,'Reflective',.006)
    hose('Sleeve topstitched seam',[(-.092,-.27,.104),(-.108,-.200,.062),(-.122,-.108,.020),(-.141,.016,.018)],
         .006,'JacketLining',8,soft=True)
    garment('Turned cuff',[(-.369,.102,.100,.092),(-.352,.110,.109,.086),
            (-.302,.109,.111,.078),(-.290,.103,.106,.076)],'Leather',.009)
    box('Padded palm',(0,-.382,.130),(.160,.145,.174),'Mold',.034,pitch=radians(22))
    for i in range(4):
        box('Glove knuckle',((i-1.5)*.041,-.405,.192),(.036,.062,.035),'Leather',.009)
    box('Scanner clamp',(0,-.342,.202),(.145,.10,.159),'Cast',.019)
    box('Angled scanner glass',(0,-.285,.236),(.092,.020,.089),'Visor',.011)
    for i in range(2):
        box('Scan witness',(-.027+i*.043,-.271,.232),(.026,.008,.014),'Cold',.003)


def grapple():
    rod('Shoulder drive',(-.14,.004,-.032),(.158,.004,-.032),.171,'Cast',36,.026)
    ring('Shoulder bearing',(.15,.004,-.032),(1,0,0),.182,.087,.076,'Machined',36)
    rod('Outer hub',(.152,.004,-.032),(.207,.004,-.032),.091,'EnamelDark',32,.016)
    for i in range(5):
        a = tau*i/5
        bolt((.191,.133*cos(a),-.032+.133*sin(a)),(1,0,0),.022)
    box('Canted upper guard',(.061,.131,.051),(.291,.122,.298),'PaintedServo',.029,pitch=-.22)
    box('Arm servo casing',(.052,-.096,.250),(.328,.255,.494),'Cast',.046)
    sweep('Folded replaceable servo skin', [
         [(-.077,.047,-.007),(.176,.047,-.007),(.210,.0,-.007),(-.095,.0,-.007)],
         [(-.082,.076,.115),(.187,.076,.115),(.226,-.024,.115),(-.110,-.024,.115)],
         [(-.083,.072,.362),(.187,.072,.362),(.215,-.029,.362),(-.102,-.029,.362)],
         [(-.035,.032,.475),(.157,.032,.475),(.180,-.013,.475),(-.052,-.013,.475)]],
         'PaintedServo',.018)
    box('Recessed charge gauge',(.038,.079,.245),(.123,.017,.164),'Ink',.010)
    for i in range(3):
        box('Charge wafer',(.038,.091,.197+i*.047),(.089,.012,.019),'Cold',.005)
    for x in (-.061,.177):
        for z in (.099,.346):
            bolt((x,.076,z),r=.016)
    for side in (-1,1):
        x=.055+side*.182
        rod('Cylinder barrel',(x,-.12,.038),(x,-.115,.280),.053,'Cast',24,.008)
        rod('Hardened piston',(x,-.114,.252),(x,-.100,.486),.031,'Machined',24,.006)
        ring('Wiper gland',(x,-.114,.283),(0,0,1),.058,.032,.032,'ArmorOchre',28)
        ring('Dirt-excluding seal',(x,-.113,.302),(0,0,1),.046,.031,.015,'Rubber',28)
        for z in (.072,.225):
            ring('Cylindrical retention band',(x,-.118,z),(0,0,1),.061,.050,.024,'VentSteel',24)
        beam('Forked magnet jaw',(.055+side*.124,-.10,.454),(.055+side*.144,-.117,.623),.092,.137,'Machined',.013)
        box('Magnet tooth',(.055+side*.141,-.118,.623),(.083,.124,.067),'Edge',.012)
    hose('Flex conduit',[(-.069,.035,-.079),(-.113,.047,.031),(-.129,.003,.196),(-.111,-.015,.314)],
         .025,'Mold',10,soft=True)
    box('Jaw dielectric',(.056,-.085,.495),(.133,.076,.043),'Ceramic',.013)


def thigh():
    garment('Double knee work trousers',[(-.355,.101,.108,.04),(-.274,.116,.126,.02),(-.218,.111,.121,.008),
            (-.180,.126,.139,-.007),(-.152,.124,.138,-.010),(-.102,.138,.135,-.012),
            (-.050,.147,.142,-.020),(.032,.149,.125,-.024)],'Twill',.009,tension=.008)
    box('Side tool pocket',(.116,-.163,-.019),(.081,.157,.173),'JacketLining',.021,roll=.12)
    box('Pocket retaining flap',(.146,-.104,-.018),(.049,.042,.173),'Twill',.010)
    hose('Outer trousers fell seam',[(.132,.012,.034),(.145,-.074,.027),(.143,-.187,.058),
         (.118,-.291,.083)],.005,'IvoryStitch',8,soft=True)
    beam('Sewn reflective cuff',(-.073,-.267,.124),(.077,-.268,.123),.023,.021,'Reflective',.004)


def boot():
    garment('Bellow and fitted gaiter',[(-.245,.094,.106,-.040),(-.194,.088,.091,-.036),(-.117,.100,.113,-.029),
            (-.053,.112,.105,-.001),(.036,.100,.095,.011)],'Twill',.010)
    sweep('Formed knee skid', [
            [(-.097,-.091,.107),(.097,-.091,.107),(.118,.007,.091),(.064,.086,.074),
             (-.066,.086,.073),(-.117,.007,.091)],
            [(-.075,-.081,.158),(.074,-.080,.158),(.095,.009,.157),(.051,.073,.128),
             (-.051,.073,.128),(-.095,.009,.157)]], 'PaintedServo', .014)
    box('Replaceable knee wear strip',(0,-.028,.166),(.149,.027,.029),'VentSteel',.007,pitch=-.22)
    for side in (-1,1):
        bolt((side*.086,.016,.148),r=.017,axis=(0,0,1))
        hose('Moulded ankle seam',[(side*.091,-.16,-.047),(side*.107,-.23,.013),
             (side*.121,-.27,.106),(side*.106,-.28,.221)],.008,'Leather',9,soft=True)
    garment('Bend at ankle',[(-.251,.122,.170,.021),(-.217,.119,.154,.010),(-.157,.096,.104,-.040)],'Leather',.011)
    tread = [(-.077,-.164),(-.107,-.130),(-.112,-.026),(-.114,.066),(-.128,.146),
             (-.121,.227),(-.080,.276),(-.018,.292),(.053,.281),(.103,.250),
             (.125,.198),(.128,.124),(.111,.037),(.103,-.081),(.095,-.140),(.064,-.163)]
    def sole_section(y, width, length, offset=0):
        return [(x * width,y,z * length + offset) for x,z in tread]
    sweep('Heatproof leather vamp', [sole_section(-.341,.98,1),sole_section(-.311,1,1),
            sole_section(-.271,.90,.88,-.004),sole_section(-.233,.81,.53,-.045),
            sole_section(-.218,.70,.41,-.055)], 'Leather', .010, smooth=True)
    sweep('Heat-welded welt', [sole_section(-.350,1.02,1.004),sole_section(-.326,1.032,1.024),
            sole_section(-.317,1.010,1.014)],'Mold',.007,smooth=True)
    sweep('Moulded outsole', [sole_section(-.370,.97,.982),sole_section(-.348,1.037,1.028),
            sole_section(-.337,1.039,1.025)],'Grip',.007,smooth=True)
    toe = [(-.095,-.312,.177),(-.074,-.283,.171),(0,-.267,.154),
           (.074,-.284,.173),(.096,-.313,.178),(-.095,-.325,.178)]
    sweep('Curved steel toe trim',[toe, [(x*.66,y-.014,z+.091) for x,y,z in toe]],
          'VentSteel',.010,smooth=True)
    for side in (-1,1):
        for i in range(6):
            width = .103 if i < 4 else .119
            box('Recessed outsole lug',(side*width,-.367,-.118+i*.057),(.045,.019,.033),
                'Mold',.005,yaw=side*.31)
        beam('Instep seam binder',(side*.087,-.252,.005),(side*.081,-.264,.124),.025,.031,'JacketLining',.007)
        for index in range(3):
            bolt((side*.070,-.245-index*.010,.025+index*.037),r=.008)
    for index in range(3):
        beam('Enclosed boot crossing',(-.067,-.240-index*.010,.026+index*.037),
             (.067,-.240-index*.010,.048+index*.037),.011,.012,'Webbing',.003)
    box('Sewn rear pull tab',(0,-.223,-.133),(.068,.053,.031),'Webbing',.009)


def field_riveter():
    sweep('Cold-forged riveter casting', [
            [(-.101,-.092,-.23),(.097,-.092,-.23),(.111,.076,-.23),(.056,.120,-.23),(-.080,.101,-.23)],
            [(-.145,-.102,-.12),(.131,-.102,-.12),(.156,.086,-.12),(.088,.137,-.12),(-.101,.124,-.12)],
            [(-.135,-.098,.190),(.127,-.098,.190),(.139,.075,.190),(.063,.124,.190),(-.109,.112,.190)],
            [(-.092,-.081,.275),(.086,-.081,.275),(.092,.068,.275),(.055,.101,.275),(-.068,.095,.275)]],
            'VentSteel',.019)
    for side in (-1,1):
        x = side * .126
        box('Replaceable oxidized side plate',(x,.011,.030),(.034,.149,.252),
            'ArmorOchre',.013,yaw=side*.035)
        box('Recessed slide below plate',(side*.142,.007,.020),(.015,.030,.133),'Ink',.006)
        bolt((side*.148,.047,-.046),(side,0,0),.019)
        bolt((side*.141,.047,.105),(side,0,0),.019)
    rod('Bolt counterbore',(0,0,.214),(0,0,.366),.083,'Cast',36,.014)
    ring('Cylinder tightening nut',(0,0,.338),(0,0,1),.088,.042,.069,'TrackShoe',12)
    rod('Honed guide barrel',(0,0,.325),(0,0,.594),.044,'Machined',32,.009)
    ring('Low-profile muzzle shoulder',(0,0,.583),(0,0,1),.066,.046,.071,'Cast',36)
    ring('Counterbored anvil muzzle',(0,0,.660),(0,0,1),.069,.027,.090,'VentSteel',36)
    ring('Hardened end face',(0,0,.704),(0,0,1),.063,.026,.020,'TrackShoe',36)
    box('Dark bore end',(0,0,.651),(.040,.040,.010),'Ink',.004)
    box('Top keeper housing',(0,.122,-.005),(.107,.048,.143),'Cast',.012)
    box('Twin cylinder witness',(-.010,.151,.036),(.047,.012,.034),'WorkLamp',.004)
    sweep('Rivet cartridge beneath the receiver', [
            [(-.18,-.12,-.162),(-.049,-.12,-.162),(-.046,-.12,.063),(-.168,-.12,.072)],
            [(-.186,-.227,-.177),(-.055,-.227,-.177),(-.057,-.227,.033),(-.171,-.227,.052)],
            [(-.202,-.277,-.222),(-.062,-.277,-.208),(-.065,-.277,.010),(-.184,-.277,.023)]],
          'Cast',.020)
    box('Corrugated cartridge shoe',(-.125,-.264,-.086),(.146,.066,.228),'Leather',.017,pitch=.11)
    for index in range(4):
        box('Grip strip on cartridge',(-.203,-.236,-.147+index*.043),(.023,.048,.021),
            'TrackShoe',.004,roll=.22)
    hose('High-pressure feed return',[(.073,-.082,-.210),(.149,-.109,-.206),(.172,-.145,-.112),
          (.143,-.121,.102),(.124,-.080,.150)],.016,'Rubber',10,soft=True)


TRACK_CENTER = -.505
TRACK_RADIUS = .169
TRACK_SPAN = .348
TRACK_STRAIGHT = 2 * TRACK_SPAN
TRACK_CURVE = pi * TRACK_RADIUS
TRACK_LENGTH = 2 * (TRACK_STRAIGHT + TRACK_CURVE)


def belt_point(distance):
    s = distance % TRACK_LENGTH
    if s < TRACK_STRAIGHT:
        return TRACK_CENTER + TRACK_RADIUS, s - TRACK_SPAN, 1, 0
    s -= TRACK_STRAIGHT
    if s < TRACK_CURVE:
        a = s / TRACK_RADIUS
        return TRACK_CENTER + TRACK_RADIUS * cos(a), TRACK_SPAN + TRACK_RADIUS * sin(a), cos(a), sin(a)
    s -= TRACK_CURVE
    if s < TRACK_STRAIGHT:
        return TRACK_CENTER - TRACK_RADIUS, TRACK_SPAN - s, -1, 0
    a = pi + (s - TRACK_STRAIGHT) / TRACK_RADIUS
    return TRACK_CENTER + TRACK_RADIUS * cos(a), -TRACK_SPAN + TRACK_RADIUS * sin(a), cos(a), sin(a)


def crawler():
    box('Cast bogie web',(0,-.29,-.020),(.70,.29,1.03),'Cast',.034)
    box('Low reduction drive',(0,-.050,-.277),(.558,.242,.51),'PaintedServo',.038)
    box('Two-piece lower sump',(0,-.349,.058),(.554,.157,.68),'VentSteel',.029)
    for direction in (-1,1):
        x = direction * .434
        loops = []
        for k in range(64):
            y, z, ny, nz = belt_point(TRACK_LENGTH * k / 64)
            loops.append([(x + offset, y - .044 * d * ny, z - .044 * d * nz)
                         for offset, d in ((-.111,0),(.111,0),(.111,1),(-.111,1))])
        sweep('Vulcanized continuous track', loops, 'Mold', .012, smooth=True, closed=True)
        for k in range(22):
            y, z, ny, nz = belt_point(TRACK_LENGTH * (k + .15) / 22)
            pitch = atan2(nz, ny)
            box('Pressed replaceable track shoe',(x,y+.005*ny,z+.005*nz),(.239,.043,.078),
                'TrackShoe',.008,pitch=pitch)
            box('Track shoe ground ridge',(x+direction*.023,y+.031*ny,z+.031*nz),
                (.156,.018,.038),'Mold',.005,pitch=pitch,yaw=.24)
        for z in (-.117,.110):
            rod('Carrier roller',(x-direction*.108,-.438,z),(x+direction*.156,-.438,z),.070,'VentSteel',24,.009)
            ring('Sealed roller race',(x+direction*.145,-.438,z),(1,0,0),.072,.045,.025,'Machined',24)
        beam('Spring suspension link',(x+direction*.124,-.451,-.238),
             (x+direction*.124,-.388,.212),.073,.040,'GateSteel',.010)
        for z in (-.203,.204):
            bolt((x+direction*.152,-.433,z),(direction,0,0),.028)
        beam('Shoe debris deflector',(direction*.399,-.274,-.391),
             (direction*.333,-.219,.477),.093,.091,'TrackShoe',.012)
        for i in range(4):
            box('Cooling slot',(direction*.215, .081, -.333+i*.067),(.106,.025,.036),'Ink',.007)
        hose('Traction motor harness',[(direction*.207,-.038,-.501),(direction*.313,-.113,-.435),
             (direction*.288,-.245,-.313),(direction*.256,-.269,-.200)],.022,'Rubber',10,soft=True)
    box('Gasketed sensor channel',(0,-.068,.480),(.532,.177,.303),'VentSteel',.033)
    box('Deep optical package recess',(0,-.072,.633),(.436,.104,.033),'Ink',.014)
    for x in (-.118,.118):
        ring('Optical retaining ring',(x,-.071,.653),(0,0,1),.043,.028,.027,'GateSteel',24)
        rod('Recessed orange collimator',(x,-.071,.649),(x,-.071,.667),.027,'Pilot',28,.004)
    box('Status gauge',(0,-.072,.657),(.077,.026,.015),'Heat',.005)
    for i in range(3):
        x=(i-1)*.205
        beam('Forged ramp tooth',(x,-.36,.433),(x,-.431,.772),.105,.106,'TrackShoe',.013)
        box('Tooth heel keeper',(x,-.304,.484),(.113,.052,.121),'GateSteel',.012,pitch=-.13)
    box('Rear towing eye reinforcement',(0,-.113,-.517),(.243,.121,.114),'Cast',.014)
    ring('Recessed towing eye',(0,-.109,-.588),(0,0,1),.085,.042,.063,'Machined',32)


def tread_hub():
    rod('Forged outer wheel',(0,0,0),(.136,0,0),.119,'VentSteel',36,.014)
    ring('Turned rim',(.117,0,0),(1,0,0),.121,.096,.032,'Machined',36)
    rod('Axle dust cap',(.131,0,0),(.160,0,0),.051,'GateSteel',28,.009)
    for i in range(5):
        a = tau * i / 5
        y, z = .078 * cos(a), .078 * sin(a)
        rod('Flanged hub stud',(.139,y,z),(.151,y,z),.012,'Machined',6,.002)


def crawler_shell(fast):
    w = .354 if fast else .385
    z = .57 if fast else .48
    sweep('Stamped deck armor', [
        [(-w,.70,-z), (w,.70,-z), (w,.70,.30), (.26,.70,.62), (-.26,.70,.62),(-w,.70,.30)],
        [(-w,.81,-z), (w,.81,-z), (w,.86,.19), (.25,.85,.52), (-.25,.85,.52),(-w,.86,.19)],
        [(-.245,1.001,-.399),(.245,1.001,-.399),(.275,1.041,.098),(.18,.957,.366),(-.18,.957,.366),(-.275,1.041,.098)]],
        'ArmorOxide' if fast else 'ArmorOchre', .026)
    box('Recessed cooling field',(0,1.008,-.235),(.329,.034,.297),'Ink',.018)
    for i in range(6):
        box('Pressed engine louver',((i-2.5)*.045,1.026,-.244),(.029,.030,.208),
            'VentSteel',.008,pitch=.045)
    if fast:
        sweep('Counterbalance spine', [[(x,y,p) for p,y in ((-.48,1.018),(-.45,1.313),(-.18,1.12),(.29,1.057),(.30,1.009))]
                for x in (-.067,.067)], 'ArmorOxide', .022)
        for x in (-.16,.16):
            box('Charge strip',(x,1.031,-.228),(.058,.024,.241),'Pilot',.010)
    for side in (-1,1):
        beam('Replaceable shoulder shoe',(side*.333,.807,-.362),(side*.348,.862,.245),.107,.121,'TrackShoe',.014)
        bolt((side*.292,.941,.172),r=.029)
        bolt((side*.276,.96,-.27),r=.029)
        box('Upper hull inspection plug',(side*.255,.974,-.091),(.096,.045,.102),'GateSteel',.014,roll=side*.23)
    beam('Pressed front edge reinforcement',(-.17,.910,.432),(.17,.910,.432),
         .086,.062,'TrackShoe',.012)
    box('Reflective registration strip',(-.15,1.035,.082),(.058,.014,.128),'Reflective',.004,roll=.16)


def main():
    finish('Twill', '5E5C4C', .02, .84)
    finish('Leather', '3C342A', .02, .75)
    finish('Mold', '232827', .02, .88)
    finish('Visor', '655747', .39, .20)
    finish('Reflective', 'CEC4A0', .12, .56)
    finish('JacketLining', '47483E', .02, .87)
    finish('Webbing', '4E493C', .02, .83)
    finish('IvoryStitch', '92907A', .02, .91)
    finish('VentSteel', '626966', .51, .59)
    finish('GateSteel', '727C79', .57, .50)
    finish('PaintedServo', '35605A', .24, .48)
    finish('ArmorOchre', 'BC8939', .18, .51)
    finish('ArmorOxide', '985043', .21, .54)
    finish('TrackShoe', '737670', .59, .58)
    finish('WorkLamp', 'DBD6B9', .08, .30)
    assets = (('OperatorBody', chest, (0,.89,0)), ('OperatorHelmet', helmet, (0,1.54,0)),
              ('OperatorSleeve', sleeve, (-.35,1.23,0)), ('OperatorGrapple', grapple, (.37,1.18,.07)),
              ('OperatorThigh', thigh, (-.167,.831,0)), ('OperatorBoot', boot, (-.167,.442,.04)),
              ('FieldRiveter', field_riveter, (.47,1.07,.58)),
              ('PatrolCrawler', crawler, (-2.3,.70,0)),
              ('CrawlerShell', lambda: crawler_shell(False), (-2.3,0,0)),
              ('DasherShell', lambda: crawler_shell(True), (-3.8,0,0)),
              ('CrawlerHub', tread_hub, (-2.3+.434,.70+TRACK_CENTER,TRACK_SPAN)))
    for name, make, origin in assets:
        group = kit.build_asset(name, make, origin, curvature=True)
        if name == 'OperatorHelmet':
            for original in group.objects:
                original.scale = (.86, .89, .89)
        if name in ('OperatorThigh', 'OperatorBoot'):
            for original in list(group.objects):
                original.scale = (.92, 1, 1.18)
                copy = original.copy()
                copy.location.x -= .334
                group.objects.link(copy)
        if name == 'CrawlerHub':
            for original in list(group.objects):
                for side, end in ((1,-1),(-1,1),(-1,-1)):
                    copy = original.copy()
                    copy.scale.x = side
                    copy.location = kit.native((-2.3 + side*.434, .70 + TRACK_CENTER, end * TRACK_SPAN))
                    group.objects.link(copy)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                area.spaces.active.region_3d.view_distance = 3.1
                area.spaces.active.region_3d.view_location = (0, 0, .9)
                area.spaces.active.shading.color_type = 'MATERIAL'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(kit.ROOT / 'ShiftOperator.blend'), compress=True)


if __name__ == '__main__':
    main()
