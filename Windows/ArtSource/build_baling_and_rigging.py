"""Game-resolution press, winch, and impact wall. Coordinates are in Unity meters."""
from math import cos, sin, tau
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_machine_set as kit
from build_machine_set import box, bolt, beam, hose, lathe, ring, rod, sweep

X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)


def winch_foot():
    box('Root casting', (0,.102,0), (1.12,.195,.82), 'Cast', .041)
    box('Service plate', (0,.178,-.043), (1.06,.075,.665), 'EnamelDark', .019)
    for x in (-.463, .463):
        for z in (-.304, .262):
            bolt((x,.208,z), r=.031)
        side = 1 if x > 0 else -1
        sweep('Pillow-block bearing foot',
              [[(x+dx,y,z) for z,y in ((-.27,.18),(.24,.18),(.17,.43),(.083,.58),
                                        (-.106,.58),(-.207,.465))] for dx in (-.075,.075)],
              'Enamel', .018)
        ring('Machined bearing cap', (x+side*.076,.39,0), X, .138,.065,.055,'Machined', 28)
        for a in (.32, 2.42, 4.20):
            bolt((x+side*.109,.39+.099*cos(a),.099*sin(a)),(side,0,0),.018)
    box('Outlet cheek plate', (0,.235,.323), (.53,.115,.122), 'Ochre', .022)
    for x in (-.195,.195):
        box('Roller support', (x,.343,.371), (.083,.21,.12),'Cast',.017)
    for y in (.315,.455):
        rod('Hard chrome guide roller',(-.20,y,.371),(.20,y,.371),.046,'Machined',24,.009)
    box('Status glass', (0,.208,-.375), (.24,.041,.035), 'Cold', .007)
    hose('Motor conduit', [( .43,.26,-.27),(.49,.24,-.32),(.26,.223,-.355),(.18,.226,-.29)],
         .023,'Rubber',8,soft=True)


def winch_reel():
    rod('Drive shaft',(-.584,0,0),(.584,0,0),.064,'Machined',24,.013)
    rod('Cable drum core',(-.284,0,0),(.284,0,0),.212,'Cast',36,.018)
    for side in (-1,1):
        lathe('Pressed drum cheek',(side*.302,0,0),(side,0,0),
              [(-.037,.219),(-.028,.286),(-.009,.310),(.031,.310),(.046,.275),(.051,.201)],
              'Ochre',40)
        ring('Outer abrasion rim',(side*.316,0,0),X,.311,.278,.047,'Machined',36)
        for j in range(5):
            a=j*tau/5
            bolt((side*.354,.169*cos(a),.169*sin(a)),(side,0,0),.023)
    turns = 9
    for index, (radius, material) in enumerate(((.222,'Cast'), (.253,'Machined'))):
        points = []
        for i in range(turns * 28 + 1):
            fraction = i / (turns * 28)
            angle = fraction * turns * tau + index * .7
            points.append((.535*(fraction-.5), radius * cos(angle), radius * sin(angle)))
        hose('Layered stranded cable', points, .027 if index == 0 else .023, material, 8)


def press_frame():
    box('Stress relieved bed',(0,.137,0),(3.79,.275,3.25),'Cast',.054)
    box('Removable anvil',(0,.307,-.01),(2.68,.163,2.82),'BenchPlate',.026)
    for side in (-1,1):
        x = side*1.57
        box('Base sill',(x,.26,0),(.43,.30,2.96),'EnamelDark',.023)
        box('Upper guide',(x,2.766,0),(.48,.25,3.19),'Cast',.028)
        for z in (-1.26,1.26):
            box('Welded box column',(x,1.38,z),(.32,2.76,.34),'Enamel',.035)
            box('Bolt-on foot',(x,.31,z),(.468,.18,.53),'Cast',.027)
            box('Slide collar',(x,2.52,z),(.375,.24,.404),'Machined',.018)
            box('Face cover',(x,1.32,z-.183),(.238,1.49,.065),'EnamelDark',.015)
            box('Safety panel',(x,1.90,z-.221),(.215,.218,.018),'Ochre',.006)
            for y in (.64,1.71,2.36):
                bolt((x,y,z-.218), (0,0,-1), .023)
        for z in (-.97,.97):
            box('Anvil end stop',(x,.398,z),(.176,.105,.29),'Ochre',.019)
        box('Anvil side lamp',(x,.406,0),(.077,.064,1.42),'Cold',.007)
    box('Cylinder beam',(0,2.83,0),(3.40,.33,.73),'Cast',.055)
    box('Cylinder beam face',(0,2.83,-.377),(2.73,.238,.078),'Ochre',.014)
    for x in (-.74,0,.74):
        rod('Hydraulic barrel',(x,2.72,0),(x,3.28,0),.232,'Enamel',32,.028)
        ring('Packing gland',(x,3.224,0),Y,.247,.165,.114,'Machined',36)
        hose('Pressure hose',[(x,3.28,0),(x,3.42,.05),(x,3.43,.34),(x,3.13,.60)],
             .052,'Rubber',10,soft=True)
    for i in range(4):
        z=-1.71-i*.24
        rod('Hardened infeed roller',(-1.13,.226,z),(1.13,.226,z),.092,'Machined',26,.010)
        for x in (-1.08,1.08):
            ring('Roller crown collar',(x,.226,z),X,.102,.069,.054,'Cast',20)


def press_die():
    box('Cast slide',(0,.018,0),(2.65,.414,2.28),'Cast',.057)
    box('Jaw holder',(0,-.189,0),(2.55,.17,2.10),'Oxide',.025)
    for i in (-1,0,1):
        x=i*.74
        beam('Anvil blade',(x,-.34,-.95),(x,-.34,.95),.40,.154,'Machined',.025)
        for z in (-.65,0,.65):
            tooth=[(-.198, -.393),(.198,-.393),(.142,-.463),(-.151,-.463)]
            sweep('Replaceable cutter tooth',
                  [[(x+dx,y,z+dz) for dx,y in tooth] for dz in (-.26,.26)],
                  'Edge', .011)
    for x in (-1.17,1.17):
        for z in (-.92,.92):
            bolt((x,.218,z),r=.053)


def press_rams():
    for x in (-.74,0,.74):
        rod('Hard chrome ram',(x,0,0),(x,1,0),.105,'Machined',28,.012)


def impact_baffle():
    box('Welded core', (.035,.80,0), (.43,1.52,8.15), 'Cast', .039)
    box('Bright running cap', (0,1.62,0), (.65,.16,8.21), 'Machined', .026)
    box('Lower toe rail', (0,.185,0), (.65,.29,8.19), 'EnamelDark', .026)
    box('Replaceable impact rail', (-.234,.83,0), (.092,.255,8.10), 'BenchPlate', .013)
    for panel in range(6):
        z = (panel - 2.5) * 1.352
        box('Formed face panel', (-.204,.94,z), (.095,1.16,1.318), 'Enamel', .018)
        box('Amber caution plate', (-.263,1.278,z+.12), (.030,.117,.573), 'Ochre',
            .007, pitch=.29)
        for sign in (-1,1):
            bolt((-.241,1.415,z+sign*.527), (-1,0,0), .027)
            bolt((-.258,.83,z+sign*.502), (-1,0,0), .028)
        box('Bolted base plate', (.01,.081,z+.65), (.755,.095,.234), 'Cast', .017)
        for x in (-.292,.292):
            bolt((x,.127,z+.65), r=.035)
        brace = [(.23,.19),(.36,.19),(.29,.48),(.24,1.15)]
        sweep('Welded rear stiffener',
              [[(x,y,z+dz) for x,y in brace] for dz in (.545,.612)], 'Cast', .008)
    for side in (-1,1):
        z = side * 4.058
        box('End cheek', (0,.79,z), (.612,1.52,.084), 'Cast', .024)
        box('End reflector', (-.286,1.383,z), (.044,.13,.084), 'Ochre', .006)


if __name__ == '__main__':
    kit.build_asset('RiggingWinch',winch_foot,(-3.0,0,0),curvature=True)
    kit.build_asset('RiggingReel',winch_reel,(-3.0,.39,0),curvature=True)
    kit.build_asset('BalingFrame',press_frame,(1.3,0,0),curvature=True)
    kit.build_asset('BalingDie',press_die,(1.3,2.32,0),curvature=True)
    kit.build_asset('BalingRams',press_rams,(1.3,4.4,0),curvature=True)
    kit.build_asset('ImpactBaffle',impact_baffle,(4.75,0,0),curvature=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(kit.ROOT / 'BalingAndRigging.blend'),compress=True)


