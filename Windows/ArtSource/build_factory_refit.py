"""Meter-scale foundry machinery and animated enemy parts for the campaign."""
from math import cos, sin, tau
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_machine_set as kit
from build_machine_set import beam, bolt, box, hose, lathe, part, ring, rod, sweep

UP, RIGHT, FRONT = (0, 1, 0), (1, 0, 0), (0, 0, 1)


def casting(name, y, widths, depths, material, z=0, bevel=.02):
    profile = ((.72, 1), (1, .68), (1, -.68), (.72, -1),
               (-.72, -1), (-1, -.68), (-1, .68), (-.72, 1))
    sweep(name, [[(x*w, h, z+d*v) for x,v in profile]
                 for h,w,d in zip(y, widths, depths)], material, bevel)


def deck(width, depth):
    casting('Cast foundation', (.02,.10,.24,.28), (width-.08,width,width,width-.095),
            (depth-.08,depth,depth,depth-.095), 'Cast', bevel=.026)
    for x in (-width*.74,width*.74):
        for z in (-depth*.74,depth*.74):
            bolt((x,.28,z), r=.065)


def duct(name, route, radius, material='Cast'):
    hose(name, route, radius, material, sides=12, soft=True)


def radial_fasteners(center, radius, count, axis=FRONT, fastener=.032):
    x,y,z=center
    for i in range(count):
        a = i*tau/count
        offset=(radius*cos(a),radius*sin(a),0) if axis==FRONT else (radius*cos(a),0,radius*sin(a))
        bolt(tuple(c+v for c,v in zip(center,offset)),axis,fastener)


def flange(center, axis, size, material='Machined'):
    ring('Gasket',center,axis,size*.97,size*.61,.072,'Ink',20)
    ring('Pipe flange',center,axis,size,size*.62,.10,material,24)


def louvers(x, y, z, width, count, height=.10):
    box('Blackened vent well',(x,y,z),(width,height*count+.04,.048),'Ink',.02)
    for n in range(count):
        box('Pressed louver',(x,y+(n-(count-1)*.5)*height,z+.029),
            (width-.065,height*.56,.066),'Cast',.009,pitch=-22)


def insulator(x,y,z,length=.64):
    rod('Porcelain core',(x,y,z),(x,y+length,z),.081,'Ceramic',14)
    for i in range(4):
        h = y+.10+i*(length-.18)/4
        lathe('Rain rib',(x,h,z),UP,[(-.026,.082),(-.011,.138),(.024,.117),(.034,.082)],
              'Ceramic',20)
    rod('Copper lug',(x,y+length-.04,z),(x,y+length+.09,z),.075,'Copper',12)


def switchgear():
    deck(1.57,.68)
    box('Welded cabinet',(0,1.24,0),(2.92,2.03,1.08),'EnamelDark',.057)
    box('Folded canopy',(0,2.28,.02),(3.09,.17,1.22),'Cast',.033)
    for i,x in enumerate((-1.0,0,1.0)):
        box('Gasketed door',(x,1.20,.557),(.88,1.74,.10),'Machined',.026)
        box('Recessed terminal block',(x,1.53,.62),(.66,.43,.045),'Ink',.018)
        box('Ceramic voltmeter',(x-.1,1.55,.657),(.24,.18,.045),'Ceramic',.021)
        rod('Isolator handle',(x+.17,1.37,.65),(x+.21,1.63,.70),.047,'Ochre',10)
        louvers(x,.75,.62,.64,5,.073)
        box('Pilot jewel',(x+.19,1.51,.685),(.08,.074,.032),'Heat' if i==1 else 'Cold',.014)
        insulator(x,2.35,-.10,.57)
    duct('Overhead bus bar',[(-1.27,2.85,-.12),(-1.30,3.02,-.04),(1.27,3.02,-.04)],.066,'Copper')


def steam_drum():
    deck(1.65,.90)
    for x in (-.95,.95):
        box('Saddle',(x,.52,0),(.42,.58,1.54),'Cast',.035)
        ring('Expansion strap',(x,1.32,0),RIGHT,.84,.78,.17,'Machined',26)
    lathe('Lagged pressure cylinder',(0,1.32,0),RIGHT,
          [(-1.49,.40),(-1.38,.69),(-1.16,.80),(1.16,.80),(1.38,.69),(1.49,.40)],'Oxide',32)
    for x,z in ((-1.07,.4),(.88,-.39)):
        flange((x,2.00,z),UP,.24)
        duct('Bent steam riser',[(x,2.0,z),(x,2.55,z),(x+.11,2.79,z-.10),
             (x+.34,2.89,z-.33),(x+.34,2.89,z-.96)],.13,'Copper')
    flange((.44,1.53,.77),FRONT,.26)
    rod('Analog steam dial',(.44,1.53,.81),(.44,1.53,.90),.176,'Ceramic',24)
    beam('Pressure needle',(.44,1.53,.904),(.54,1.62,.905),.018,.013,'Pilot',.001)
    radial_fasteners((.44,1.53,.835),.214,6)


def cell_rack():
    deck(1.44,.76)
    for x in (-1.36,1.36):
        box('Rack upright',(x,1.12,0),(.14,1.84,1.2),'Cast',.023)
    for y in (.32,1.02,1.72):
        box('Steel spill tray',(0,y,.01),(2.64,.11,1.26),'Machined',.021)
        for x in (-.85,0,.85):
            box('Ceramic cell',(x,y+.27,.03),(.69,.44,.81),'Ceramic',.059)
            box('Blackened terminal cover',(x,y+.27,.463),(.54,.23,.082),'Cast',.021)
            for dx in (-.17,.17):
                rod('Recessed terminal',(x+dx,y+.27,.492),(x+dx,y+.27,.543),.060,'Copper',12)
            duct('Jump lead',[(x-.17,y+.27,.54),(x-.095,y+.36,.60),(x+.08,y+.36,.60),(x+.17,y+.27,.54)],.025,'Grip')
            box('Capacity window',(x,y+.15,.484),(.23,.040,.027),'Cold',.008)


def compressor():
    deck(1.50,.95)
    for x in (-.92,.64):
        box('Motor cradle',(x,.43,0),(.54,.37,1.10),'Cast',.049)
    lathe('Centrifugal pump',(-.92,.98,0),RIGHT,
        [(-.57,.31),(-.48,.54),(-.18,.63),(.36,.63),(.49,.52),(.55,.38)],'Enamel',34)
    lathe('Water-cooled drive',(.72,.91,0),RIGHT,
        [(-.75,.33),(-.63,.46),(.41,.46),(.60,.35)],'Cast',26)
    for i in range(7):
        ring('Motor fin',(.24+i*.132,.91,0),RIGHT,.52,.421,.052,'Machined',24)
    duct('Pump return', [(-.99,1.24,.38),(-.99,1.64,.59),(-.99,1.97,.58),
         (-.91,2.12,.43),(-.70,2.17,.22),(.81,2.17,.22),(1.29,2.02,.22)],.15,'Oxide')
    flange((-.99,1.65,.58),UP,.223)
    flange((1.14,2.13,.22),RIGHT,.223)


def forge():
    deck(1.53,.89)
    for x in (-1.18,1.18):
        box('Cast press cheek',(x,1.64,0),(.37,2.77,1.35),'Oxide',.063)
        box('Gib',(x*.81,1.34,.52),(.15,1.7,.15),'Machined',.02)
    box('Bolted crown',(0,2.98,0),(2.89,.48,1.51),'Cast',.064)
    lathe('Hydraulic cylinder',(0,2.90,0),UP,
        [(-.42,.38),(-.31,.48),(.40,.48),(.52,.38)],'Machined',30)
    rod('Pressure ram',(0,1.75,0),(0,2.62,0),.27,'Machined',24)
    box('Upper die',(0,1.57,0),(1.65,.36,1.23),'Ochre',.044)
    box('Tooling bed',(0,.45,.037),(1.85,.316,1.35),'Machined',.043)
    for x in (-.89,.89):
        duct('Hydraulic return',[(x,2.92,.62),(x,3.17,.84),(x,3.32,.87),
             (x*.4,3.41,.87),(x*.4,3.34,.55),(x*.4,3.14,.44)],.047,'Grip')
        bolt((x,3.0,.796),FRONT,.072)
    box('Safety light',(1.19,1.79,.70),(.15,.37,.06),'Heat',.018)


def exchanger():
    deck(1.40,.88)
    for side in (-1,1):
        x=side*1.03
        duct('U bend header',[(x,.35,-.57),(x,2.15,-.57),(x,2.50,-.47),(x,2.64,-.20),
             (x,2.64,.26),(x,2.46,.54),(x,2.15,.58),(x,1.17,.58)],.161,'Copper')
        flange((x,1.24,.58),UP,.246)
    for row in range(9):
        y=.44+row*.197
        box('Corrugated heat-exchange pan',(0,y,0),(1.92,.069,1.16),'Cast',.012)
        for z in (-.43,.43):
            beam('Folded lip',(-.93,y,z),(.93,y,z),.052,.051,'Machined',.007)
    box('Upper baffle',(0,2.12,0),(2.14,.191,1.36),'Enamel',.044)
    louvers(0,1.3,.63,1.22,7,.102)


def truss():
    deck(2.04,.72)
    for x in (-1.74,1.74):
        beam('Gusseted upright',(x,.30,0),(x,3.18,0),.21,.35,'Cast',.032)
        beam('Inclined knee',(x,.39,0),(x*.65,1.24,0),.107,.31,'Oxide',.017)
    for y in (2.50,3.13):
        box('Flanged beam',(0,y,0),(4.06,.153,.37),'Ochre',.018)
    for j in range(4):
        x=-1.72+j*.86
        beam('Diagonal web',(x,2.56,0),(x+.86,3.06,0),.094,.29,'Cast',.008)
    box('Trolley saddle',(.46,2.32,0),(.71,.36,.48),'Machined',.053)
    rod('Turned hoist drum',(.17,2.20,0),(.74,2.20,0),.19,'Cast',20)
    duct('Pendant lead',[(.43,2.22,.02),(.43,2.05,.02),(.49,1.58,.048),(.48,1.43,.07)],.029,'Grip')
    box('Pendant control',(.48,1.37,.075),(.11,.22,.095),'Ochre',.022)


def kiln():
    deck(1.57,.98)
    casting('Slag casing',(.24,.41,1.83,2.08),(1.42,1.5,1.5,1.26),(.86,.94,.91,.73),'Oxide',bevel=.04)
    box('Firebox',(0,1.01,.834),(2.66,1.37,.263),'Cast',.063)
    box('Refractory mouth',(0,.98,.987),(1.91,.96,.058),'Ink',.045)
    box('Heated hearth',(0,.69,1.024),(1.85,.211,.054),'Heat',.031)
    for x in (-.74,-.49,-.24,.01,.26,.51,.76):
        beam('Cast grate',(x,.58,1.068),(x,1.39,1.055),.061,.055,'Machined',.011)
    for x in (-.70,.70):
        lathe('Refractory chimney',(x,1.92,-.37),UP,[(0,.29),(.15,.28),(1.38,.226),(1.47,.287),(1.55,.287)],'Cast',24)
        flange((x,2.11,-.37),UP,.33)
    duct('Combustion intake',[(-1.38,.56,-.22),(-1.54,.84,-.22),(-1.61,1.35,-.22),
        (-1.60,1.69,-.19),(-1.28,1.95,-.12)],.111,'Copper')


def wagon():
    deck(1.63,.82)
    for z in (-.58,.58):
        rod('Axle',(-1.47,.25,z),(1.47,.25,z),.071,'Machined',14)
        for x in (-1.36,1.36):
            lathe('Rail flange',(x,.27,z),RIGHT,[(-.095,.247),(-.071,.285),(.01,.248),(.075,.248),(.096,.212)],'Cast',26)
            ring('Hub',(x,.27,z),RIGHT,.13,.061,.22,'Machined',20)
    casting('Slag hopper',(.43,.59,1.35,1.43),(1.09,1.14,1.57,1.53),(.50,.57,.81,.80),'Oxide',bevel=.027)
    casting('Dark slag charge',(1.43,1.46,1.52),(1.43,1.41,1.2),(.74,.69,.61),'Ink',bevel=.018)
    for x in (-1.18,-.65,-.21,.21,.65,1.18):
        beam('Hopper web',(x*.82,.52,.512),(x,1.38,.786),.071,.092,'Cast',.009)
    for x in (-1.05,1.05):
        box('Draw-bar bumper',(x,.44,.865),(.30,.16,.28),'Ochre',.032)


def control_desk():
    deck(1.53,.74)
    box('Cabinet base',(0,.68,0),(2.55,.79,1.13),'Cast',.057)
    box('Instrument fascia',(0,1.27,.05),(2.84,.448,1.24),'EnamelDark',.062,pitch=-13)
    for x in (-.83,0,.83):
        box('Inset CRT rubber trim',(x,1.57,-.03),(.69,.24,.51),'Grip',.04,pitch=-13)
        box('Green instrument glass',(x,1.675,-.04),(.53,.077,.37),'Glass',.035,pitch=-13)
    for x in (-1.04,-.82,-.60,.54,.76,.98):
        rod('Lever stem',(x,1.44,.482),(x,1.61,.489),.032,'Machined',9)
        box('Phenolic lever tip',(x,1.615,.488),(.106,.057,.068),'Ochre',.025)
    louvers(0,.68,.586,1.6,5,.084)


def hound():
    casting('Wedge chassis',(.38,.45,.73,.94),(.32,.54,.55,.40),(.72,.76,.79,.65),'Cast',z=-.10)
    box('Back spring bridge',(0,.96,-.25),(.51,.16,.66),'Oxide',.048)
    for x in (-.51,.51):
        for z in (-.52,.44):
            beam('Long shin',(x*.83,.74,z),(x*1.33,.14,z+.19),.113,.123,'Machined',.014)
            beam('Dogleg strut',(x*.73,.49,z-.13),(x*1.28,.32,z+.04),.09,.104,'Oxide',.012)
            box('Grip shoe',(x*1.36,.105,z+.21),(.20,.18,.34),'Grip',.032)
            bolt((x,.625,z),RIGHT,.065)
        duct('Tension spring sleeve',[(x,.65,-.53),(x,.82,-.09),(x,.68,.40)],.039,'Grip')
    box('Night sensor',(0,.74,.668),(.38,.115,.101),'Heat',.025)
    # ---- 精修：表面细节。全部落在机身轮廓内或紧贴表面，不改变外形尺寸、
    # ---- 轴心和可动部件的挂载坐标。
    # 脊背装甲带：沿机背压两道加强筋，破坏大块平面。
    for z in (-.52,-.08,.34):
        box('Dorsal stiffener',(0,.955,z),(.40,.034,.075),'Machined',.012)
    # 侧裙散热格栅：每侧三片百叶，给侧面加层次。
    for side in (-1,1):
        louvers(side*.535,.62,-.18,.52,3,.062)
        # 侧裙铆钉列
        for z in (-.50,-.24,.02,.28):
            bolt((side*.548,.80,z),(side,0,0),.028)
    # 腿部液压油缸：沿长胫走向贴在胫骨上。
    # 长胫从 (x*.83,.74,z) 斜向下到 (x*1.33,.14,z+.19)，取其 20%~60% 一段，
    # 沿同一方向略微外移，避免与胫骨穿插。
    for x in (-.51,.51):
        for z in (-.52,.44):
            hip, knee = (x*.83,.74,z), (x*1.33,.14,z+.19)
            def along(t, out=0.0):
                return tuple(hip[i]+(knee[i]-hip[i])*t for i in range(3))[:2] + \
                       (hip[2]+(knee[2]-hip[2])*t,)
            top = along(.20)
            bottom = along(.60)
            sign = 1 if x > 0 else -1
            top = (top[0]+sign*.045, top[1], top[2])
            bottom = (bottom[0]+sign*.045, bottom[1], bottom[2])
            rod('Shin actuator',top,bottom,.034,'Machined',8)
            mid = along(.40)
            axis = tuple(bottom[i]-top[i] for i in range(3))
            ring('Actuator collar',(mid[0]+sign*.045,mid[1],mid[2]),axis,
                 .050,.030,.028,'Copper',10)
    # 尾部排气管：两根短管，强化“机械犬”轮廓。
    for side in (-1,1):
        rod('Tail exhaust',(side*.16,.90,-.66),(side*.21,1.06,-.80),.048,'Cast',10)
        ring('Exhaust collar',(side*.185,.975,-.725),(side*.05,.16,-.14),.064,.040,.030,'Copper',12)
    # 腹部电池组与线束
    box('Belly cell',(0,.335,-.06),(.46,.11,.58),'EnamelDark',.022)
    duct('Belly conduit',[(-.19,.30,-.34),(0,.27,.02),(.19,.30,.34)],.031,'Rubber')
    # 肩部装甲块：盖在腿部关节上方
    for x in (-.51,.51):
        for z in (-.52,.44):
            box('Shoulder guard',(x*1.02,.69,z-.02),(.19,.15,.25),'Ochre',.026)


def hound_head():
    casting('Split cutter jaws',(-.20,-.10,.085,.169),(.25,.32,.325,.205),(.37,.45,.43,.35),'Oxide',bevel=.014)
    for x in (-.17,.17):
        box('Chamfered tooth',(x,-.151,.428),(.134,.127,.183),'Machined',.03)
        rod('Jaw pivot',(x*.64,0,-.26),(x*1.82,0,-.26),.084,'Cast',14)
    # ---- 精修：颚部细节。颚是可动部件，这里只加随颚一起动的零件。
    # 切割齿条：上下颚之间加一排细齿，读得出“剪咬”用途。
    for i in range(5):
        x = -.13 + i*.065
        box('Cutter tooth',(x,-.105,.512),(.040,.058,.074),'Machined',.008)
    # 颚侧护板与铆钉
    for side in (-1,1):
        box('Jaw cheek plate',(side*.243,-.012,.118),(.030,.30,.25),'Ochre',.014)
        for z in (-.02,.25):
            bolt((side*.258,-.012,z),(side,0,0),.026)
    # 颚根液压杆
    rod('Jaw ram',(0,-.20,-.18),(0,-.06,.16),.042,'Machined',8)
    ring('Ram collar',(0,-.13,-.01),(0,.14,.34),.058,.036,.030,'Copper',12)



def crawler():
    casting('Tracked cradle',(.19,.24,.48,.59),(.65,.78,.78,.60),(.83,.92,.93,.76),'Cast')
    for x in (-.66,.66):
        box('Continuous tread casing',(x,.284,0),(.32,.47,1.84),'Grip',.045)
        for j in range(8):
            z=-.76+.216*j
            box('Forged track bar',(x,.525,z),(.40,.084,.120),'Machined',.014)
        for z in (-.64,.64):
            ring('Sprocket',(x*1.22,.281,z),RIGHT,.222,.139,.09,'Copper',18)
    lathe('Firebrick housing',(0,.91,-.15),UP,[(-.42,.42),(-.27,.63),(.44,.52),(.55,.45)],'Oxide',24)
    for x in (-.39,.39):
        flange((x,1.37,-.27),UP,.163)
        duct('Ceramic exhaust',[(x,1.36,-.27),(x,1.67,-.27),(x,1.80,-.36)],.091,'Ceramic')


def kiln_mouth():
    flange((0,0,.23),FRONT,.448)
    lathe('Ceramic fire nozzle',(0,0,0),FRONT,[(-.24,.223),(-.13,.331),(.26,.392),(.32,.34)],'Cast',26)
    ring('White enamel lining',(0,0,.32),FRONT,.334,.274,.075,'Ceramic',26)
    rod('Radiant chamber',(0,0,.284),(0,0,.319),.27,'Heat',24)
    for i in range(5):
        x=(i-2)*.106
        beam('Mouth grate',(x,-.20,.373),(x,.20,.373),.035,.039,'Machined',.005)


def spider():
    casting('Dielectric body',(.56,.68,.94,1.12),(.40,.65,.61,.39),(.48,.51,.54,.36),'EnamelDark')
    for side in (-1,1):
        for row in range(3):
            z=(row-1)*.42
            hip=(side*.48,.87,z)
            knee=(side*(.91+(.09 if row==1 else 0)),.63,z*1.25)
            tip=(side*1.04,.091,z*1.5)
            beam('Boxed insect linkage',hip,knee,.125,.112,'Machined',.018)
            beam('Hooked foot',knee,tip,.085,.091,'Cast',.011)
            rod('Six-axis bearings',(knee[0],knee[1],knee[2]-.09),(knee[0],knee[1],knee[2]+.09),.072,'Copper',12)
    for x in (-.24,.24):
        insulator(x,1.04,-.19,.5)
    box('Arc core',(0,.78,.519),(.43,.12,.084),'Cold',.025)


def spider_array():
    flange((0,0,0),UP,.228)
    beam('Emitter crossbar',(-.51,.09,.04),(.51,.09,.04),.107,.134,'Machined',.018)
    for x in (-.43,.43):
        rod('Arc electrode',(x,.095,.04),(x,.09,.42),.069,'Copper',14)
        ring('Isolation collar',(x,.09,.27),FRONT,.111,.061,.084,'Ceramic',16)
        rod('Arc throat',(x,.09,.40),(x,.09,.467),.064,'Cold',14)


def grabber():
    casting('Cast swing frame',(.49,.62,.93,1.15),(.40,.65,.62,.48),(.55,.60,.64,.47),'Ochre')
    for side in (-1,1):
        x=side*.73
        beam('Counterbrace',(side*.46,.72,-.14),(x,.38,-.32),.19,.21,'Cast',.018)
        box('Walking shoe',(x,.131,-.14),(.37,.232,.89),'Cast',.039)
        duct('External hydraulic line',[(x,.24,-.35),(x,.62,-.45),(x*.68,1.04,-.43),
             (x*.47,1.29,-.41),(x*.21,1.29,-.34)],.049,'Grip')
    louvers(0,1.00,.592,.51,3,.075)
    box('Triangular eye hood',(0,1.15,.587),(.51,.16,.113),'Cast',.042)
    box('Recessed signal',(0,1.14,.651),(.26,.065,.03),'Pilot',.011)


def grapple():
    rod('Hook winch',(-.38,0,0),(.38,0,0),.192,'Cast',20)
    for i in range(5):
        ring('Wound cable',(-.18+.087*i,0,0),RIGHT,.200,.17,.042,'Copper',18)
    for side in (-1,1):
        x=side*.32
        beam('Hook base',(x,0,.04),(x*1.37,-.052,.54),.118,.133,'Machined',.024)
        beam('Hook tip',(x*1.37,-.052,.54),(x*.59,-.086,.735),.111,.116,'Ochre',.018)


def engine():
    casting('Ballasted locomotive chassis',(.17,.25,.56,.74),(1.03,1.16,1.16,1.06),
            (1.41,1.59,1.6,1.35),'Cast',bevel=.04)
    for side in (-1,1):
        for z in (-1.10,-.29,.55,1.23):
            x=side*.96
            lathe('Flanged wheel',(x,.326,z),RIGHT,[(-.16,.29),(-.13,.36),(.04,.36),(.12,.31),(.17,.27)],'Machined',26)
            rod('Axle cap',(x-side*.17,.326,z),(x+side*.21,.326,z),.115,'Cast',14)
        beam('Equalizer rod',(side*1.16,.32,-1.08),(side*1.16,.32,1.23),.10,.102,'Copper',.017)
    casting('Welded operator annexe',(.68,.77,1.42,1.61),(.94,.98,.92,.81),(.80,.92,.87,.73),
            'Enamel',z=-.37,bevel=.044)
    louvers(0,1.21,.52,1.25,5,.083)
    for x in (-.60,.60):
        box('Shrouded headlight',(x,1.46,.487),(.282,.231,.226),'Cast',.034)
        rod('Pump glass',(x,1.46,.586),(x,1.46,.625),.084,'Heat',22)
        flange((x,1.52,-.67),UP,.17)
        duct('Prime mover exhaust',[(x,1.51,-.67),(x,1.93,-.67),(x,2.15,-.80)],.108,'Machined')
    casting('Counterweighted front blade',(.27,.35,.62,.67),(1.21,1.26,1.15,1.04),
            (.19,.23,.25,.19),'Ochre',z=1.59)
    for x in (-.98,0,.98):
        bolt((x,.49,1.807),FRONT,.057)


def engine_press():
    casting('Ram die',(-.34,-.29,.11,.26),(1.02,1.11,1.096,.80),(.38,.46,.44,.29),'Machined',z=.3,bevel=.032)
    lathe('Actuator', (0,.11,.04),UP,[(.01,.37),(.14,.39),(.54,.29),(.74,.26)],'Cast',28)
    for side in (-1,1):
        x=side*.66
        flange((x,.21,.24),UP,.195)
        rod('Ground hydraulic slide',(x,.224,.24),(x,.60,.24),.115,'Machined',16)
        box('Indicator guard',(x,.054,.731),(.27,.159,.079),'Oxide',.020)


if __name__ == '__main__':
    assemblies = [
        ('MillSwitchgear',switchgear), ('MillSteamDrum',steam_drum), ('MillCellRack',cell_rack),
        ('MillCompressor',compressor), ('MillForge',forge), ('MillExchanger',exchanger),
        ('MillTruss',truss), ('MillKiln',kiln), ('MillSlagCar',wagon), ('MillControlDesk',control_desk),
        ('CableHound',hound), ('HoundJaw',hound_head), ('KilnCrawler',crawler), ('KilnMouth',kiln_mouth),
        ('ArcSpider',spider), ('ArcArray',spider_array), ('ClampWalker',grabber), ('ClampHook',grapple),
        ('YardEngine',engine), ('EnginePress',engine_press)
    ]
    for i,(name,build) in enumerate(assemblies):
        kit.build_asset(name,build,((i%5)*4.7,0,(i//5)*4.4),curvature=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(kit.ROOT/'FactoryMachines.blend'),compress=True)
