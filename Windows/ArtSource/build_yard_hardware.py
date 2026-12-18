"""Author the pressure vessel and replacement salvage case in Unity's metre scale."""

from math import cos, radians, sin, tau
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
import build_machine_set as kit
from build_machine_set import beam, bolt, box, hose, lathe, ring, rod, sweep
from build_shift_operator import finish


UP = (0, 1, 0)


def stand():
    for x in (-.41, .41):
        box('Folded skid', (x, .063, 0), (.145, .12, .96), 'GateSteel', .022)
        for z in (-.365, .365):
            box('Cast heel', (x, .151, z), (.205, .13, .198), 'GateEnamel', .026)
            ring('Skid load washer', (x, .215, z), UP, .059, .037, .018, 'Machined', 24)
            bolt((x, .226, z), r=.039)
    for z in (-.29, .29):
        box('Seat crossmember', (0, .16, z), (.77, .13, .15), 'GateEnamel', .019)
    ring('Cast seating collar', (0, .208, 0), UP, .464, .346, .132, 'GateEnamel', 56)
    for j in range(3):
        x = (j-1) * .24
        box('Recessed brass reflector', (x, .128, -.479), (.153, .056, .022), 'ArmorOchre', .006)


def vessel():
    lathe('Drawn vessel with spun shoulders', (0, 0, 0), UP,
          [(.207,.23),(.22,.295),(.247,.354),(.287,.398),(.345,.426),(.402,.438),
           (.788,.438),(.846,.427),(.89,.405),(.934,.369),(.965,.31),(.989,.206),(1,.158)],
          'ArmorOxide', 64)
    ring('Weld bead', (0,.585,0), UP, .451, .433, .022, 'Cast', 64)
    for y in (.382, .799):
        ring('Rolled restraint', (0,y,0), UP, .463, .431, .09, 'ArmorOchre', 64)
        for j in range(6):
            a = j*tau/6 + .5236
            n = (cos(a), 0, sin(a))
            bolt((n[0]*.465, y+.012, n[2]*.465), n, .029)
    for side in (-1, 1):
        x = side*.26
        hose('Protected lifting eye', [(x,.865,-.235),(x,.994,-.208),(x,1.112,-.153),
                                        (x,1.129,.106),(x,1.057,.182),(x,.866,.245)],
             .047, 'GateSteel', 18, soft=True)
        box('Eye gusset', (x,.901,-.231), (.14,.081,.166), 'GateSteel', .014)
        box('Eye gusset', (x,.901,.235), (.14,.081,.166), 'GateSteel', .014)

    gauge_z = -.058
    rod('Cast regulator neck', (0,.966,gauge_z), (0,1.098,gauge_z), .116, 'Cast', 48, .018)
    ring('Machined instrument bezel', (0,1.079,gauge_z), UP, .195, .144, .078, 'Machined', 56)
    rod('Matte dial face', (0,1.084,gauge_z), (0,1.115,gauge_z), .149, 'Ink', 56, .003)
    for j in range(13):
        a = radians(128 - j * 20.8)
        x,z = sin(a),cos(a)
        box('Pressure graduation', (x*.124,1.119,gauge_z+z*.124),
            (.008 if j%3 else .014,.006,.037 if j%3==0 else .022),
            'Reflective' if j < 10 else 'ArmorOchre', .001, yaw=a)
    rod('Relief outlet', (.095,.948,.195), (.095,1.101,.195), .071, 'Copper', 32, .014)
    ring('Relief bore', (.095,1.099,.195), UP, .087, .041, .033, 'Machined', 36)
    hose('Braided signal line', [(-.229,.948,.137),(-.19,1.031,.31),(-.024,1.039,.362),
                                 (.164,.962,.277),(.183,.93,.223)], .024, 'Rubber', 14, soft=True)
    ring('Signal retainer', (-.123,.993,.249), UP, .092, .064, .056, 'Cast', 36)
    for x in (-.128, .128):
        box('Stamped inspection plate', (x,.646,-.419), (.188,.139,.04), 'GateSteel', .011)
        bolt((x-.062,.645,-.444),(0,0,-1),.018)
        bolt((x+.063,.645,-.444),(0,0,-1),.018)
    for j in range(3):
        box('Embossed service mark', ((j-1)*.041,.644,-.450), (.020,.04,.008), 'Reflective', .003)


def pointer():
    sweep('Balanced pressure needle', [[(x,y,z) for x,z in ((-.012,-.049),(-.015,.02),(-.006,.111),(0,.129),(.006,.111),(.015,.02),(.012,-.049))]
                                       for y in (0,.014)], 'Reflective', .002)
    rod('Needle pivot', (0,0,0), (0,.021,0), .028, 'Copper', 32, .004)


def lamp():
    lathe('Domed warning lens', (0,0,0), UP,
          [(0,.061),(.019,.065),(.059,.065),(.085,.055),(.095,.031),(.097,.011)], 'Heat', 40)


def case():
    box('Welded armour box', (0,.407,0), (1.23,.72,1.01), 'GateEnamel', .031)
    box('Folded replaceable lid', (0,.822,0), (1.29,.157,1.086), 'GateSteel', .024)
    box('Rebated lid seal', (0,.742,0), (1.251,.043,1.046), 'Mold', .012)
    for side in (-1, 1):
        x = .48*side
        box('Folding fork runner', (x,.070,0), (.176,.122,1.13), 'Cast', .018)
        for z in (-.441,.441):
            box('Cast corner protection', (side*.589,.41,z), (.15,.665,.168), 'GateSteel', .019)
            bolt((side*.595,.893,z), r=.034)
            bolt((side*.605,.54,z+(.104 if z>0 else -.104)), (0,0,1 if z>0 else -1), .028)
        for end in (-1,1):
            box('Recessed rivet strip', (.355*side,.542,end*.507), (.12,.252,.035), 'Cast', .015)
            bolt((.355*side,.61,end*.534),(0,0,end),.03)
        box('Recessed hand grip', (side*.626,.52,0), (.036,.185,.41), 'Ink', .035)
        hose('Recessed carry bail', [(side*.644,.542,-.142),(side*.664,.451,-.113),
                                    (side*.664,.451,.113),(side*.644,.542,.142)], .025, 'Machined', 14, soft=True)
    for z in (-.513,.514):
        box('Lid hinge plate', (0,.747,z), (.345,.105,.045), 'GateSteel', .014)
        rod('Hinge pin', (-.212,.771,z*1.07), (.212,.771,z*1.07), .035, 'Machined', 24, .007)
    for j in range(3):
        box('Pressed capping rib', ((j-1)*.286,.897,0), (.118,.028,.731), 'GateEnamel', .008)
    box('Recessed inventory plate', (.292,.91,-.208), (.268,.018,.29), 'ArmorOchre', .008)
    for j in range(4):
        box('Plate engraving', (.211+j*.051,.922,-.202), (.023,.006,.126), 'Ink', .001)
    box('Lock guard', (0,.592,-.540), (.262,.164,.116), 'ArmorOchre', .017)
    ring('Lock pin socket', (0,.585,-.610),(0,0,-1), .052,.023,.023,'Cast',28)


def main():
    finish('GateEnamel', '3B635B', .27, .50)
    finish('GateSteel', '727C79', .57, .50)
    finish('ArmorOchre', 'BC8939', .18, .51)
    finish('ArmorOxide', '985043', .21, .54)
    finish('Reflective', 'CEC4A0', .12, .56)
    finish('Mold', '232827', .02, .88)
    for name, builder, at in (
            ('PressureStand', stand, (0,0,0)), ('PressureVessel', vessel, (0,0,0)),
            ('PressureNeedle', pointer, (0,1.124,-.058)), ('PressureLamp', lamp, (-.123,1.022,.249)),
            ('ReinforcedCrate', case, (1.94,0,.05))):
        kit.build_asset(name, builder, at, curvature=True)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                view = area.spaces.active
                view.region_3d.view_distance = 3.9
                view.region_3d.view_location = (.65,0,.57)
                view.shading.color_type = 'MATERIAL'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(kit.ROOT / 'YardHardware.blend'), compress=True)


if __name__ == '__main__':
    main()
