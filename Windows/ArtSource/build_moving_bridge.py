"""Editable bridge platforms and the rail patrol for the Unity scene.

World units are meters. The deck origin and the island origin are on the
walking plane. BridgeLayout.cs owns gameplay; the asset bounds are checked in
the Player against its support and rail dimensions.
"""

from math import tau, cos, sin
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_machine_set as kit
from build_breaker_yard import FRONT, SIDE, UP, cap, pressing
from build_machine_set import beam, bolt, box, hose, lathe, ring, rod, sweep


def bridge_deck():
    box('Welded carrier', (0, -.15, 0), (2.96, .24, 3.30), 'Cast', .032)
    box('Backing plate', (0, -.049, 0), (2.98, .058, 3.42), 'Edge', .013)
    for lane in (-1, 1):
        box('Rolled side web', (lane * 1.388, -.165, 0), (.224, .18, 3.43), 'EnamelDark', .024)
        for z in (-1.38, -.71, 0, .71, 1.38):
            box('Riveted reinforcement', (lane * 1.485, -.169, z), (.027, .145, .21), 'Machined', .008)
        for z in (-.91, .91):
            box('Bogie hanger', (lane * 1.012, -.262, z), (.43, .18, .265), 'Cast', .022)
            lathe('Twin flanged roller', (lane * 1.011, -.266, z), FRONT,
                  [(-.114, .143), (-.101, .169), (-.071, .169), (-.065, .145),
                   (.065, .145), (.071, .169), (.101, .169), (.114, .143)], 'Machined', 20)
            rod('Bogie axle cap', (lane * 1.011, -.266, z + .105),
                (lane * 1.011, -.266, z + .139), .068, 'Ochre', 14, .006)
        box('Recessed wiring race', (lane * 1.483, -.112, 0), (.022, .058, 2.45), 'Ink', .008)

    for row in range(8):
        z = (row - 3.5) * .413
        box('Removable tread plate', (0, -.020, z), (2.72, .044, .397),
            'BenchPlate' if row % 3 else 'Cast', .009)
        for x in (-1.398, 1.398):
            box('Yellow edge panel', (x, -.008, z), (.183, .036, .381),
                'Ochre' if row % 3 != 1 else 'EnamelDark', .008)
            if row % 2 == 0:
                box('Inset keeper', (x, .012, z), (.078, .011, .079), 'Machined', .004)
        for x in (-.84, 0, .84):
            box('Pressed anti-slip rib', (x, .005, z), (.65, .016, .038), 'Edge', .004)

    for side in (-1, 1):
        # The leading edges meet the abutment and the island at y=0.
        sweep('Forged landing ramp', [[(x, -.001, side * 1.960), (x, .007, side * 1.635),
                                       (x, -.114, side * 1.635), (x, -.043, side * 1.960)]
                                      for x in (-1.50, 1.50)], 'Machined', .006)
        for i in range(5):
            box('Landing stripe', ((i - 2) * .545, .009, side * 1.794),
                (.32, .012, .063), 'Ochre', .003, yaw=.28)
    for x in (-1.23, 1.23):
        for z in (-1.22, 1.22):
            box('Recessed fixture', (x, .003, z), (.122, .023, .19), 'Cast', .007)
            box('Berth lamp', (x, .017, z), (.084, .009, .132), 'Cold', .003)


def transfer_island():
    box('Concrete pier', (0, -1.037, 0), (4.86, 1.586, 2.29), 'BaySlabDark', .067)
    box('Cast deck bed', (0, -.238, 0), (5.08, .30, 2.48), 'Cast', .048)
    box('Flush bridgehead', (0, -.064, 0), (5.20, .128, 2.60), 'BenchPlate', .013)
    for side in (-1, 1):
        for j in range(5):
            x = (j - 2) * 1.03
            box('Pier reinforcement plate', (x, -.57, side * 1.173), (.36, .57, .115), 'EnamelDark', .025)
            box('Machined coping', (x, -.014, side * 1.214), (1.01, .043, .156), 'Machined', .006)
        for x in (-1.99, -.87, .87, 1.99):
            box('Guard paint inlay', (x, .006, side * 1.117), (.48, .012, .073), 'Ochre', .005, yaw=side * .24)
        box('Load-spreading shoe', (side * 2.155, -1.58, 0), (.86, .39, 2.21), 'Cast', .053)
        for z in (-.68, .68):
            bolt((side * 2.33, .004, z), r=.038)

    for i in range(5):
        x = (i-2)*.86
        box('Floor slot', (x, .002, 0), (.59, .010, .31), 'Ink', .012)
        for j in range(5):
            box('Drain cover bar', (x+(j-2)*.116, .011, 0), (.065, .024, .285), 'Machined', .006)
    for side in (-1, 1):
        x = side * .86
        for direction in (-1, 1):
            box('Safe landing inlay', (x + direction*.18, .007, side*.88),
                (.44, .012, .097), 'Ceramic', .004, yaw=direction * side * .44)


def patrol_chassis():
    pressing('Cast transom', [(-.53,-.98),(-.45,-1.17),(.45,-1.17),(.53,-.98),
                             (.53,.98),(.45,1.17),(-.45,1.17),(-.53,.98)], .24, .24, 'Cast')
    pressing('Reinforced doghouse', [(-.46,-.64),(-.29,-.92),(.32,-.92),(.50,-.60),
                                     (.48,.63),(.20,.89),(-.31,.73),(-.52,.45)], .47, .30, 'Enamel')
    pressing('Removable motor cover', [(-.27,-.63),(.30,-.63),(.36,-.28),(.27,.23),
                                        (-.17,.28),(-.37,-.14)], .748, .10, 'EnamelDark')
    for i in range(6):
        box('Recessed cooling vane', (.018, .848, -.54+i*.116), (.49, .042, .061),
            'Machined', .009, yaw=-.09)

    for side in (-1, 1):
        for z in (-.67, .67):
            box('Axle journal', (side*.548, .27, z), (.22, .19, .22), 'Cast', .031)
            rod('Guided coil spring', (side*.531, .302, z), (side*.531, .453, z), .061, 'Machined', 14, .007)
            for y in (.337, .377, .419):
                ring('Spring winding', (side*.531,y,z), UP, .074,.060,.022,'Edge',16)
            bolt((side*.64,.292,z), (side,0,0), .036)
        beam('Guard sill', (side*.601,.43,-.94),(side*.601,.43,.94), .115,.105,'EnamelDark',.019)
        for z in (-.69,.69):
            box('Reflector seat', (side*.662,.435,z), (.047,.076,.28), 'Ochre', .012)
        box('Recessed motor access surround', (side*.494,.614,-.24), (.069,.193,.57), 'Cast', .015)
        box('Motor service lid', (side*.538,.615,-.24), (.044,.155,.521), 'EnamelDark', .017)
        for z in (-.430,.432):
            box('Forged latch keeper', (side*.565,.632,z*.52-.24), (.041,.069,.048), 'Machined', .008)
        for i in range(4):
            box('Stamped side louvers', (side*.563,.610,-.378+i*.093), (.025,.038,.052), 'Machined', .006, pitch=.28)
        hose('Brake line', [(side*.54,.49,-.60),(side*.57,.52,-.32),(side*.57,.51,.22),
                           (side*.52,.43,.61)], .023, 'Copper', 8, soft=True)

        z=side*1.10
        pressing('Bidirectional guard', [(-.48,z-side*.113),(.47,z-side*.113),
                                         (.51,z+side*.063),(.29,z+side*.23),
                                         (-.29,z+side*.23),(-.52,z+side*.063)], .115,.248,'Ochre')
        for x in (-.24,.24):
            box('Replaceable impact shoe', (x,.225,z+side*.18), (.31,.165,.176),'Ink',.016)
            ring('Lamp bezel', (x,.51,side*.909),(0,0,side),.082,.061,.076,'Machined',20)
            rod('Travel light', (x,.51,side*.934),(x,.51,side*.963),.061,'Cold',20,.008)
        bolt((0,.354,z+side*.08), r=.033)

    box('Scanner foot', (-.099,.798,.49), (.54,.14,.37),'Cast',.035)
    lathe('Scanner collar', (-.12,.85,.49), UP, [(0,.205),(.031,.213),(.087,.193),(.11,.163)], 'Machined', 26)
    pressing('Sensor housing', [(-.37,.382),(.09,.386),(.073,.62),(-.31,.66)], .94,.156,'Ochre')
    box('Dark lens surround', (-.115,1.001,.65), (.339,.106,.062),'Ink',.012)
    box('Scanning lens', (-.115,1.001,.684), (.232,.042,.036),'Pilot',.008)
    beam('Radio mast', (.242,.799,.34),(.285,1.235,.277),.027,.027,'Cast',.006)
    cap('Mast isolator', (.277,1.197,.282), UP, .036,'Ceramic')
    for x in (-.31,.31):
        for z in (-.79,.67):
            bolt((x,.747,z), r=.035)


def patrol_axle():
    rod('Axle shaft', (-.38,0,0),(.38,0,0),.066,'Cast',16)
    for side in (-1, 1):
        x=side*.50
        lathe('Case hardened wheel', (x,0,0),(side,0,0),
              [(-.098,.19),(-.087,.232),(-.063,.232),(-.052,.216),(.057,.215),(.084,.196),(.091,.168)],
              'Machined', 28)
        ring('Painted rim', (side*.585,0,0),(side,0,0),.165,.122,.038,'Ochre',24)
        rod('Bearing dust cap', (side*.565,0,0),(side*.635,0,0),.085,'Cast',22,.010)
        for i in range(5):
            a = i * tau / 5
            bolt((side*.614,.108*cos(a),.108*sin(a)),(side,0,0),.019)


if __name__ == '__main__':
    kit.build_asset('BridgeDeck', bridge_deck, (0,0,0), curvature=True)
    kit.build_asset('BridgeTransfer', transfer_island, (0,0,4.5), curvature=True)
    kit.build_asset('RailSkate', patrol_chassis, (4.8,0,0), curvature=True)
    axles = kit.build_asset('RailSkateAxle', patrol_axle, (4.8,.215,-.67), curvature=True)
    for part in list(axles.objects):
        axle = part.copy()
        axle.location = kit.native((4.8,.215,.67))
        axles.objects.link(axle)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(kit.ROOT / 'MovingBridge.blend'), compress=True)
