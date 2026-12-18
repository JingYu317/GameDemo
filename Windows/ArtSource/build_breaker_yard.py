"""Breaker-yard machines. All coordinates use the game's forward Z and metre scale.
The three service parts export around their working pivots and double as recoverable spares.
"""
from math import cos, sin, tau
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
import build_machine_set as kit
from build_machine_set import beam, box, hose, lathe, ring, rod, sweep

UP, SIDE, FRONT = (0, 1, 0), (1, 0, 0), (0, 0, 1)


def pressing(name, outline, height, depth, paint):
    """Stamped horizontal plate with a rolled shoulder and a flat inspection face."""
    cx = sum(p[0] for p in outline) / len(outline)
    cz = sum(p[1] for p in outline) / len(outline)
    loops = [[(cx+(x-cx)*k, height+d*depth, cz+(z-cz)*k) for x,z in outline]
             for d,k in ((0,.91),(.12,1),(.82,1),(1,.90))]
    sweep(name, loops, paint)


def cap(name, at, axis, radius, paint):
    lathe(name, at, axis, [(0,radius*.93),(.016,radius),(.03,radius*.86)], paint, 12)


def crab():
    hull = [(-.48,-.55),(-.62,-.23),(-.56,.27),(-.31,.50),(.31,.50),(.56,.27),(.62,-.23),(.48,-.55)]
    pressing('Floating cast belly',hull,.28,.32,'Cast')
    pressing('Split ochre carapace',hull,.58,.19,'Ochre')
    for s in (-1,1):
        for z,reach in ((-.40,-.23),(.12,.07)):
            hip=(s*.46,.49,z)
            knee=(s*.80,.37,z+reach)
            ankle=(s*.88,.12,z+reach+.09)
            beam('Forged walking link',hip,knee,.15,.20,'Oxide',.012)
            beam('Return link',knee,ankle,.10,.13,'Machined',.009)
            box('Split skid shoe',ankle,(.20,.12,.30),'Rubber',.012)
            cap('Kingpin oil cap',knee,UP,.074,'Copper')
        ring('Claw pivot bushing',(s*.43,.58,.39),UP,.16,.07,.11,'Machined',20)
        rod('Optical stalk',(s*.22,.73,.15),(s*.27,.89,.23),.055,'Cast',12)
        rod('Amber slit housing',(s*.27,.87,.23),(s*.27,.87,.35),.092,'Ink',18)
        cap('Rangefinder glass',(s*.27,.87,.35),FRONT,.069,'Heat')

    # Bolted-on gearbox and a protected hydraulic circuit can be read from the game camera.
    pressing('Transmission inspection cover',[(-.31,-.42),(.30,-.42),(.36,-.32),(.31,-.08),(-.29,-.08),(-.35,-.17)],.774,.043,'Cast')
    for x in (-.24,-.12,0,.12,.24):
        box('Pressed motor louvre',(x,.823,-.245),(.052,.027,.18),'Machined',.005,pitch=.14)
    for s in (-1,1):
        hose('Braided jaw line',[(s*.34,.77,-.05),(s*.52,.77,.04),(s*.61,.71,.17),(s*.56,.64,.28)],
             .023,'Rubber',8,soft=True)
        rod('Cylinder barrel',(s*.45,.68,-.04),(s*.55,.59,.22),.060,'Cast',16)
        rod('Exposed piston',(s*.55,.59,.22),(s*.48,.56,.35),.032,'Machined',16)
        for x,z in ((s*.43,-.32),(s*.36,.13),(s*.22,-.385)):
            cap('Cover stud',(x,.786,z),UP,.028,'Edge')
        for j in range(3):
            box('Side rub strip',(s*.599,.50,-.25+j*.091),(.041,.095,.053),'Rubber',.006)
    rod('Cross shaft visible between eyes',(-.26,.792,.234),(.26,.792,.234),.050,'Machined',16)
    lathe('Oil filler neck',(0,.76,-.01),UP,[(0,.08),(.032,.082),(.061,.061)],'Ink',16)
    cap('Oil filler',(0,.82,-.01),UP,.055,'Copper')


def claw():
    # Positive-X side; the mating jaw is mounted opposite on a separate bearing.
    shape=[(-.101,-.09),(.12,-.14),(.27,.04),(.35,.32),(.26,.54),(.00,.69),(-.075,.65),(.09,.44),(.15,.29),(.09,.16),(-.095,.11)]
    pressing('Drop-forged hooked jaw',shape,-.07,.18,'Ochre')
    pressing('Ground cutting face',[(.255,.34),(.249,.55),(.00,.683),(-.066,.65),(.106,.44)],.112,.033,'Edge')
    cap('Jaw spindle',(.01,.115,.015),UP,.098,'Cast')
    cap('Recessed grease plug',(.01,.145,.015),UP,.043,'Copper')

    pressing('Black cheek insert',[(.08,.085),(.165,.14),(.257,.31),(.217,.36),(.137,.29),(.062,.18)],.108,.023,'Cast')
    for x,z in ((.106,.15),(.203,.289)):
        cap('Cheek dowel',(x,.132,z),UP,.025,'Edge')
    for x,z in ((.15,.35),(.10,.455),(.045,.535)):
        box('Hardened bite tooth',(x,.015,z),(.115,.107,.069),'Machined',.008,yaw=.38)


def moth():
    body=[(-.10,-.71),(-.23,-.39),(-.29,.24),(-.17,.52),(0,.60),(.17,.52),(.29,.24),(.23,-.39),(.10,-.71)]
    pressing('Suspended keel',body,-.12,.23,'Cast')
    pressing('Pressed porcelain motor fairing',body,.08,.16,'Ceramic')
    for s in (-1,1):
        x=s*.72
        for z in (-.20,.23):
            beam('Wing carry-through',(s*.16,.02,z),(x,.07,z*.34),.10,.075,'EnamelDark')
        lathe('Rolled duct and bellmouth',(x,.05,.08),UP,
              [(-.106,.365),(-.105,.424),(-.061,.452),(.055,.452),(.106,.465),(.128,.438),(.111,.394),(.073,.373)],
              'Enamel',36,loop=True)
        for j in range(3):
            a=tau*j/3
            beam('Underfan stator',(x,-.018,.08),(x+.39*cos(a),-.018,.08+.39*sin(a)),.044,.033,'Machined',.003)
        beam('Tail boom',(s*.14,.03,-.42),(s*.39,.21,-.78),.09,.07,'Copper',.005)
        box('V-tail vane',(s*.39,.24,-.79),(.14,.052,.28),'Enamel',.008,yaw=-s*.45,roll=s*.41)

        cap('Paired sight glass',(s*.103,.084,.50),FRONT,.062,'Cold')
        hose('Wing loom',[(s*.19,.16,-.18),(s*.31,.16,-.15),(s*.42,.105,-.04),(s*.52,.015,.025)],
             .021,'Copper',8,soft=True)
        for j in range(3):
            a=.45+j*2.094
            tip=(x+.432*cos(a),.176,.08+.432*sin(a))
            box('Duct splice shoe',tip,(.092,.032,.081),'Ceramic',.006,yaw=-a)
            cap('Duct lock screw',(tip[0],tip[1]+.017,tip[2]),UP,.022,'Cast')
        hose('Shock-mounted landing runner',[(s*.18,-.08,.28),(s*.30,-.28,.22),(s*.33,-.34,.11),
                                                (s*.32,-.34,-.31),(s*.25,-.25,-.43),(s*.17,-.07,-.39)],
             .027,'Cast',9)
        for j in range(3):
            box('Alternating battery cooling port',(s*(.165-.012*j),.246,.12+j*.075),(.091,.016,.032),'Ink',.003,yaw=s*-.32)
    pressing('Removable forward hatch',[(-.108,.10),(.108,.10),(.116,.28),(0,.39),(-.116,.28)],.247,.025,'EnamelDark')
    for s in (-1,1):
        cap('Captive hatch bolt',(s*.082,.274,.18),UP,.019,'Machined')
    for j in range(5):
        box('Accordion bellows rib',(0,.238,-.32+.091*j),(.38,.062,.044),'Rubber',.009)
    rod('Signal whip',(.10,.20,-.34),(.155,.46,-.53),.011,'Copper',10,.002)


def impeller():
    # Swept blades have pitch, twist and a widening chord out towards the lip.
    for k in range(7):
        a=k*tau/7
        loops=[]
        for r,lead,w,y in ((.072,0,.25,.012),(.21,.17,.27,.018),(.337,.32,.19,.035)):
            loops.append([(r*cos(a+lead+d), y+h, r*sin(a+lead+d))
                          for d,h in ((-w,-.019),(w,.024),(w,.041),(-w,-.002))])
        sweep('Twisted aluminium impeller blade',loops,'Machined')
    lathe('Enamel spinner',(0,0,0),UP,[(-.028,.074),(0,.091),(.055,.073),(.086,.035)],'Ochre',20)

    cap('Spinner nut',(0,.084,0),UP,.033,'Cast')
    for j in range(3):
        a=j*tau/3+.4
        cap('Spinner rivet',(.057*cos(a),.049,.057*sin(a)),UP,.012,'Edge')


def snail():
    side=[(-.55,-.65),(-.66,-.36),(-.62,.41),(-.38,.65),(.38,.65),(.62,.41),(.66,-.36),(.55,-.65)]
    pressing('Cinder sled',side,.19,.18,'Cast')
    for s in (-1,1):
        for z in (-.40,.35):
            lathe('Flanged traction wheel',(s*.51,.24,z),SIDE, [(-.105,.193),(-.089,.23),(.089,.23),(.105,.193)],'Rubber',20)
            cap('Wheel boss',(s*.62,.24,z),(s,0,0),.105,'Machined')
    lathe('Refractory drum',(0,.79,-.10),SIDE,[(-.37,.39),(-.34,.47),(-.28,.50),(.28,.50),(.34,.47),(.37,.39)],'Oxide',32)
    for s in (-1,1):
        ring('Expansion band',(s*.26,.79,-.10),SIDE,.526,.474,.065,'Cast',32)
        ring('Access flange',(s*.38,.79,-.10),SIDE,.363,.275,.06,'Copper',28)
        for j in range(6):
            a=j*tau/6
            cap('Service pin',(s*.416,.79+.308*cos(a),-.10+.308*sin(a)),(s,0,0),.030,'Edge')
    for x in (-.15,.13):
        h=1.44+(x+.15)*.42
        rod('Soot-black stack',(x,1.19,-.31),(x,h,-.31),.102,'Cast',18)

        ring('Rain lip',(x,h,-.31),UP,.124,.081,.058,'Machined',18)
        cap('Soot recess',(x,h-.012,-.31),UP,.078,'Ink')
    for j in range(7):
        a=.34+j*.36
        # Spaced sacrificial heat tiles sit above the continuous pressure drum.
        y=.79+.497*cos(a); z=-.10+.497*sin(a)
        box('Segmented slag mantle',(0,y,z),(.43,.056,.14),'Oxide' if j%3 else 'Cast',.010,pitch=a)
        for s in (-1,1):
            x=s*.153
            cap('Tile anchor',(x,.79+.526*cos(a),-.10+.526*sin(a)),(0,cos(a),sin(a)),.026,'Machined')
    for s in (-1,1):
        x=s*.616
        beam('Walking beam undercarriage',(x,.236,-.375),(x,.241,.35),.088,.107,'Cast',.008)
        rod('Track tensioner',(x,.275,-.03),(x,.32,.30),.031,'Machined',12)
        for z in (-.4,.35):
            cap('Tension pivot',(x+s*.04,.248,z),(s,0,0),.048,'Copper')
    pressing('Ceramic snout',[(-.31,.22),(-.40,.50),(-.22,.75),(.22,.75),(.40,.50),(.31,.22)],.36,.28,'Ceramic')
    for x in (-.188,0,.188):
        box('Recessed firebox slot',(x,.533,.715),(.13,.084,.059),'Cast',.009)
        box('Furnace inspection slit',(x,.535,.752),(.085,.024,.012),'Heat',.003)
    hose('Feed pipe',[(-.34,.53,.58),(-.51,.66,.46),(-.52,.83,.32),(-.38,.93,.25)],.038,'Copper',9)


def firewheel():
    # Axial rosette is visible from both flanks; offsets follow the drum's X axis.

    lathe('Refractory inner core',(0,0,0),SIDE,[(-.028,.20),(-.015,.274),(.032,.274),(.047,.202)],'Copper',24)
    ring('Banked fire seen between vanes',(.046,0,0),SIDE,.214,.169,.017,'Heat',32)
    ring('Turned outer collar',(.078,0,0),SIDE,.282,.261,.032,'Machined',32)
    for j in range(6):
        a=j*tau/6
        verts=[]
        for r,lead,w in ((.076,0,.25),(.17,.32,.28),(.266,.51,.18)):
            verts.append([(x,r*cos(a+lead+d),r*sin(a+lead+d)) for x,d in ((.045,-w),(.045,w),(.086,w),(.086,-w))])
        sweep('Spiral refractory vane',verts,'Cast')
    cap('Hub cover',(.084,0,0),SIDE,.079,'Copper')


if __name__ == '__main__':
    entries=[('RailCrab',crab,(0,0,0)),('ShearJaw',claw,(0,0,2)),('BellowsMoth',moth,(3,.9,0)),
             ('DuctImpeller',impeller,(3,0,2)),('SlagSnail',snail,(6,0,0)),('KilnRosette',firewheel,(6,0,2))]
    for name,builder,location in entries:
        kit.build_asset(name,builder,location,curvature=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(kit.ROOT/'BreakerYard.blend'),compress=True)
