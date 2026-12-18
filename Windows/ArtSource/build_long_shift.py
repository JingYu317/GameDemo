"""Nine-stop night shift. Meter-space pressings and interchangeable articulated subassemblies."""
from pathlib import Path
from math import sin, cos, tau
import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
import build_machine_set as kit
from build_breaker_yard import pressing, cap, UP, SIDE, FRONT
from build_machine_set import sweep, box, rod, hose, lathe, beam, ring

def strut(start,end,size=.08):
    beam('Blackened web',start,end,size,size*1.35,'Cast',.012)
    mid=tuple(a*.42+b*.58 for a,b in zip(start,end))
    rod('Chromed slide',mid,end,size*.64,'Machined',12)

def flange(at,axis,r):
    ring('Turned bearing',at,axis,r,r*.67,r*.32,'Machined',24)
    cap('Lubricated pivot',at,axis,r*.58,'Copper')

def heron():
    pressing('Folded gearbox',[(-.29,-.49),(-.42,-.10),(-.23,.36),(0,.50),(.23,.36),(.42,-.10),(.29,-.49)],.96,.32,'Ochre')
    for s in (-1,1):
        hip=(s*.26,1.03,-.12); knee=(s*.48,.56,.38); ankle=(s*.51,.12,-.38)
        strut(hip,knee,.105); strut(knee,ankle,.082)
        for p,r in ((hip,.127),(knee,.115),(ankle,.076)): flange(p,(s,0,0),r)
        for dx in (-.10,.11): beam('Splayed toe',ankle,(ankle[0]+dx,.055,.08),.08,.067,'Machined')
    a=(0,1.25,-.24); b=(0,1.72,-.43); c=(0,1.85,.24)
    strut(a,b,.14);strut(b,c,.105)
    hose('Counterbalance line',[(-.12,1.2,-.20),(-.15,1.63,-.54),(-.13,1.86,-.12),(-.09,1.86,.22)],.036,'Copper',8)
    flange(c,SIDE,.135)
    pressing('Counterbalanced skull',[(-.18,-.36),(-.22,-.12),(-.13,.31),(.12,.42),(.24,.05),(.18,-.32)],1.78,.20,'EnamelDark')
    for s in (-1,1):
        x=s*.17
        hose('Exposed neck tendon',[(s*.27,1.06,-.20),(s*.32,1.37,-.34),(x,1.62,-.51),(x,1.79,.15)],.032,'Machined',10)
        rod('Return cylinder',(s*.38,.99,-.18),(s*.49,.62,.21),.061,'Enamel',16)
        for z in (-.31,-.11,.10):
            box('Vented shoulder louvre',(s*.237,1.285,z),(.20,.078,.101),'EnamelDark',.012,roll=s*.15)
        ring('Gimballed optical bezel',(s*.21,1.905,.02),(s,0,0),.117,.075,.049,'Machined',24)
        cap('Amber optic',(s*.24,1.905,.02),(s,0,0),.073,'Heat')
        beam('Crown feeler',(s*.13,1.94,-.25),(s*.25,2.15,-.58),.029,.029,'Copper',.004)
    for x in (-.13,.13):
        box('Stamped chest guard',(x,1.28,-.24),(.20,.084,.28),'Ochre',.014)
        cap('Countersunk fastener',(x,1.323,-.29),UP,.031,'Edge')
    for s in (-1,1): box('Optical witness',(s*.121,1.90,.19),(.028,.060,.18),'Heat',.008)

def shear():
    sweep('Ground cutting edge',[[(-w,-.055,z),(w,-.055,z),(w,.073,z),(-w,.073,z)] for z,w in ((-.14,.108),(.24,.145),(.85,.065),(1.26,.012))],'Edge',.008)
    for z,w in ((.25,.118),(.45,.099),(.65,.077),(.84,.063)):
        box('Sacrificial blade tooth',(w*.80,-.036,z),(.081,.057,.115),'Machined',.008,yaw=.38)
    beam('Heat treated spine',(0,.077,.06),(0,.06,.84),.048,.031,'Oxide',.006)
    for z in (.05,.23,.41): cap('Draw pin',(0,.072,z),UP,.043,'Cast')

def ray():
    for s in (-1,1):
        outline=[(s*x,z) for x,z in ((.09,-.33),(.38,-.72),(.72,-.38),(1.40,-.56),(1.58,-.20),(.99,.25),(.23,.48))]
        pressing('Split optical wing',outline,.10,.13,'EnamelDark')
        for j in range(3):
            x=.24+j*.31; z=.20-j*.11
            pressing('Lapped silver mirror',[(s*x,z),(s*(x+.33),z-.08),(s*(x+.46),z-.22),(s*(x+.11),z-.32)],.231,.043,'Machined' if j%2 else 'Cold')
        beam('Wing spar',(s*.23,.18,.28),(s*1.43,.18,-.22),.060,.048,'Copper')
    lathe('Spun mirror housing',(0,.18,.04),FRONT,[(-.69,.046),(-.39,.16),(.25,.225),(.54,.14)],'Cast',28)
    ring('Projector socket',(0,.18,.58),FRONT,.157,.11,.075,'Machined',24)
    cap('Projector lens',(0,.18,.62),FRONT,.096,'Cold')
    strut((0,.2,-.54),(0,.27,-1.06),.050)
    for s in (-1,1):
        rod('Telescopic optical bench',(s*.24,.205,-.22),(s*1.28,.18,-.45),.045,'Copper',14)
        flange((s*.47,.265,-.15),UP,.077)
        for j in range(4):
            x=.21+j*.245
            box('Mirror keeper',(s*x,.285,-.09-j*.082),(.038,.036,.16),'Ochre',.005,yaw=s*.29)
        beam('Tail vane',(0,.25,-.77),(s*.44,.34,-1.14),.076,.055,'Enamel',.009)
    lathe('Sapphire objective',(0,.18,.626),FRONT,[(0,.103),(.023,.094),(.036,.065)],'Glass',28)
    for j in range(8):
        a=tau*j/8
        cap('Iris locknut',(.151*cos(a),.18+.151*sin(a),.611),FRONT,.018,'Copper')

def resonator():
    lathe('Industrial vibro wheel',(0,.52,0),SIDE,[(-.21,.40),(-.17,.50),(.17,.50),(.21,.40)],'Rubber',32)
    for s in (-1,1):
        ring('Steel rim',(s*.20,.52,0),SIDE,.39,.25,.055,'Ochre',28)
        flange((s*.236,.52,0),(s,0,0),.19)
        strut((s*.27,.51,0),(s*.31,1.12,-.12),.11)
    pressing('Acoustic valve block',[(-.33,-.38),(-.44,-.1),(-.29,.39),(.29,.39),(.44,-.1),(.33,-.38)],.95,.31,'Oxide')
    for i in range(5): box('Porcelain vent',((i-2)*.09,1.255,-.04),(.046,.055,.31),'Ceramic',.01)
    flange((0,1.15,.36),FRONT,.12)
    for s in (-1,1):
        for j in range(8):
            a=j*tau/8
            beam('Wheel spoke',(s*.23,.52+.11*cos(a),.11*sin(a)),(s*.23,.52+.34*cos(a+.16),.34*sin(a+.16)),.044,.054,'Cast',.006)
        hose('Screened phono lead',[(s*.10,.40,-.29),(s*.30,.69,-.3),(s*.32,1.19,-.30),(s*.43,1.39,-.04)],.031,'Copper',8)
        beam('Microphone yoke',(s*.29,1.12,.04),(s*.48,1.40,-.1),.095,.09,'EnamelDark',.009)
    ring('Dial bezel',(0,1.15,.397),FRONT,.11,.079,.041,'Machined',22)
    cap('Pilot glass',(0,1.15,.418),FRONT,.078,'Cold')
    beam('Tail skid',(0,.98,-.34),(0,.09,-.62),.11,.09,'Cast')

def dish():
    lathe('Stamped listening diaphragm',(0,0,0),FRONT,[(-.24,.07),(-.17,.19),(-.06,.34),(.085,.44),(.11,.433),(-.017,.323),(-.13,.152)],'Copper',36)
    ring('Insulated rim',(0,0,.091),FRONT,.458,.422,.045,'EnamelDark',32)
    rod('Pickup stalk',(0,0,-.14),(0,0,.12),.032,'Machined',12)
    cap('Carbon pickup',(0,0,.12),FRONT,.061,'Ink')
    for j in range(6):
        a=tau*j/6
        strut((.12*cos(a),.12*sin(a),-.18),(.405*cos(a),.405*sin(a),.039),.022)

def bell():
    lathe('Cast alarm bell',(0,1.54,0),UP,[(-.91,.98),(-.85,1.03),(-.74,.91),(-.32,.69),(.27,.49),(.45,.29),(.52,.16)],'Oxide',48)
    for h,r in ((.70,1.01),(.85,.91),(1.59,.53)):
        ring('Machined sound band',(0,h,0),UP,r+.037,r-.013,.060,'Copper',44)
    for j in range(8):
        a=tau*j/8
        p=(.61*cos(a),1.64,.61*sin(a)); q=(1.04*cos(a),.68,1.04*sin(a))
        strut(p,q,.061);cap('Bell shoe',q,UP,.080,'Machined')
        box('Inscribed aperture',(.71*cos(a),1.14,.71*sin(a)),(.066,.25,.068),'Heat',.008)
    for j in range(6):
        a=tau*j/6+.16
        ring('Forged throat vent',(.667*cos(a),1.19,.667*sin(a)),(cos(a),.32,sin(a)),.095,.064,.041,'Machined',18)
        cap('Hot glass plug',(.674*cos(a),1.19,.674*sin(a)),(cos(a),.32,sin(a)),.060,'Heat')
    for s in (-1,1):
        beam('Crown brace',(s*.33,1.88,-.18),(s*.17,2.10,.01),.10,.076,'Cast',.012)
    for j in range(12):
        a=j*tau/12
        box('Lower sound notch',(.965*cos(a),.72,.965*sin(a)),(.062,.125,.063),'Ochre',.010)
    ring('Lifting shackle',(0,2.12,0),FRONT,.23,.135,.13,'Machined',28)
    lathe('Clapper stem',(0,.52,0),UP,[(-.32,.135),(-.2,.238),(-.08,.22),(.02,.066),(.37,.071)],'Heat',20)

if __name__=='__main__':
    for i,(name,fn) in enumerate([('ShearHeron',heron),('HeronBlade',shear),('PrismRay',ray),('ListeningWheel',resonator),('CopperEar',dish),('FoundryBell',bell)]):
        kit.build_asset(name,fn,((i%4)*3.5,0,(i//4)*3.5),curvature=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(kit.ROOT/'LongShift.blend'),compress=True)
