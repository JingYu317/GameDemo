"""Fabricate the yard lift gate as separate fixed, sliding and pivoting assemblies."""

from math import radians
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_machine_set as kit
from build_machine_set import beam, bolt, box, hose, ring, rod, sweep
from build_shift_operator import finish
import bpy


def frame():
    box('Welded bridge', (0, 5.10, .025), (4.88, .39, .67), 'GateEnamel', .027)
    box('Bridge access cover', (0, 5.14, -.33), (3.12, .22, .083), 'Cast', .014)
    for x in (-1.39, -1.03, 1.03, 1.39):
        bolt((x, 5.149, -.375), (0, 0, -1), .031)
    box('Recessed signal housing', (0, 5.155, -.389), (1.31, .186, .096), 'Ink', .027)
    box('Underslung inspection fixture', (0, 4.905, -.336), (1.96, .086, .203), 'GateSteel', .015)
    box('Opal inspection diffuser', (0, 4.853, -.349), (1.76, .017, .141), 'Reflective', .005)
    for side in (-1, 1):
        x = side * 2.08
        box('Floor fixing sole', (x, .087, 0), (.65, .15, .81), 'GateSteel', .024)
        for ox in (-.225, .225):
            for z in (-.295, .295):
                ring('Load washer', (x + ox, .163, z), (0, 1, 0), .068, .041, .019, 'Cast', 24)
                bolt((x + ox, .17, z), r=.046)
        # Back and flanges define the open inward-facing run of each guide.
        box('Column web', (x + side * .151, 2.54, 0), (.12, 4.82, .55), 'GateEnamel', .019)
        for z in (-.223, .223):
            box('Formed guide flange', (x, 2.54, z), (.398, 4.82, .123), 'GateSteel', .013)
            box('Replaceable foot guard', (x + side * .045, .46, z * 1.33), (.46, .72, .098), 'GateEnamel', .028)
            box('Pressed amber insert', (x + side * .042, .54, z * 1.57), (.25, .15, .02), 'Oxide', .009)
            beam('Guide wear land', (x - side * .19, .25, z * .73),
                 (x - side * .19, 4.84, z * .73), .046, .046, 'Machined', .009)
        rod('Hydraulic head block', (x, 4.85, 0), (x, 5.19, 0), .147, 'GateSteel', 36, .015)
        ring('Ram wiper flange', (x, 4.865, 0), (0, 1, 0), .16, .064, .074, 'Machined', 36)
        rod('Side pressure can', (x + side * .25, 3.58, .115), (x + side * .25, 4.83, .115),
            .081, 'GateEnamel', 28, .011)
        hose('Pressure hose', [(x + side * .25, 4.76, .11), (x + side * .28, 5.02, .11),
                              (x + side * .09, 5.05, .07), (x, 4.97, .07)], .036, 'Rubber', 12, soft=True)
        box('Threshold cap', (x - side * .08, .028, 0), (.48, .045, 1.32), 'GateSteel', .008)
        for z in (-.68, .68):
            box('Floor keep-clear inlay', (x - side * .93, .027, z), (1.86, .018, .065), 'ArmorOchre', .006)
        for z in (-.96, .96):
            box('Recessed amber pavement reflector', (x - side * .21, .038, z), (.18, .046, .127),
                'ArmorOchre', .011)
            box('Reflector inset', (x - side * .21, .064, z), (.119, .011, .061),
                'Reflective', .005)
    box('Drive-over bottom keeper', (0, .023, 0), (3.7, .035, .44), 'GateSteel', .01)
    for x in (-1.64, -.78, .78, 1.64):
        box('Keeper drainage notch', (x, .045, .115), (.22, .009, .10), 'Ink', .006)

    x, z = -2.12, -.56
    box('Guarded lever pedestal', (x, .545, z - .032), (.36, .98, .34), 'GateEnamel', .028)
    box('Gasketed control casting', (x, 1.065, z), (.47, .343, .44), 'GateSteel', .033)
    box('Lever slot gasket', (x, 1.16, z - .135), (.135, .176, .10), 'Mold', .014)
    for s in (-1, 1):
        box('Lever knuckle guard', (x + s * .135, 1.235, z - .197), (.060, .21, .25), 'GateEnamel', .017)
        bolt((x + s * .161, .982, z - .231), (0, 0, -1), .028)
    hose('Control conduit', [(x - .17, .78, z), (x - .29, .67, z + .21),
                             (x - .31, .79, .04), (x - .21, 1.91, .014)], .034, 'Rubber', 12, soft=True)


def blade():
    box('Main folded door blank', (0, .997, 0), (3.71, 1.954, .23), 'GateSteel', .025)
    for face in (-1, 1):
        z = face * .124
        # Field-replaceable worn plates sit between the visible structural ribs.
        for column in range(4):
            x = (column - 1.5) * .859
            box('Replaceable scuff panel', (x, 1.169, z), (.821, 1.288, .026), 'GateEnamel', .012)
            for ox in (-.348, .348):
                for y in (.617, 1.718):
                    bolt((x + ox, y, z + face * .016), (0, 0, face), .033)
        for y in (.42, 1.85):
            box('Box section rib', (0, y, z), (3.65, .167, .091), 'GateSteel', .022)
        box('Black and yellow wear rail', (0, .184, z), (3.65, .256, .092), 'ArmorOchre', .016)
        for stripe in range(9):
            x = (stripe - 4) * .375
            profile = [(x - .12, .072), (x + .015, .072), (x + .16, .299), (x + .025, .299)]
            sweep('Inlaid diagonal stripe',
                  [[(px, y, face * depth) for px, y in profile] for depth in (.167, .173)],
                  'Ink', .002)
        for x in (-1.685, 1.685):
            box('Bolted guide slider', (x, 1.025, face * .153), (.21, 1.46, .075), 'GateSteel', .018)
            for y in (.625, 1.496):
                bolt((x, y, face * .193), (0, 0, face), .042)
        box('Stamped face plate', (.56, 1.44, face * .151), (.35, .14, .038), 'Machined', .008)
        for index in range(3):
            box('Plate notch', (.48 + .061 * index, 1.44, face * .175), (.025, .052, .008), 'Ink', .002)
    box('Bedded bottom seal', (0, .032, 0), (3.59, .064, .222), 'Mold', .012)
    for side in (-1, 1):
        box('Sliding clevis', (side * 1.939, 1.792, 0), (.328, .164, .212), 'GateSteel', .024)
        ring('Clevis pin head', (side * 2.08, 1.792, -.108), (0, 0, 1), .067, .026, .034, 'Machined', 24)


def lever():
    rod('Sealed lever hinge', (-.106, 0, 0), (.106, 0, 0), .071, 'Cast', 24, .009)
    rod('Forged shank', (0, 0, -.027), (0, .19, -.254), .041, 'Machined', 24, .008)
    rod('Knurled yellow pull handle', (-.109, .197, -.26), (.109, .197, -.26), .065, 'ArmorOchre', 32, .016)
    for x in (-.065, -.033, 0, .033, .065):
        ring('Non-slip lever collar', (x, .197, -.26), (1, 0, 0), .069, .063, .014, 'Rubber', 24)


def signal():
    for x in (-.319, 0, .319):
        box('Prismatic lamp lens', (x, 5.157, -.445), (.251, .071, .031), 'Cold', .018, pitch=radians(-9))
        box('Rear prism', (x, 5.157, .376), (.251, .071, .031), 'Cold', .018, pitch=radians(9))


def ram():
    rod('Hard-chrome piston', (0, 0, 0), (0, 1, 0), .048, 'Machined', 32, .004)


def main():
    finish('GateEnamel', '3B635B', .27, .50)
    finish('GateSteel', '727C79', .57, .50)
    finish('ArmorOchre', 'BC8939', .18, .51)
    finish('Mold', '232827', .02, .88)
    finish('Reflective', 'CEC4A0', .12, .56)
    for name, builder, at in (
            ('SortingGateFrame', frame, (0, 0, 0)),
            ('SortingGateBlade', blade, (0, 0, 0)),
            ('SortingGateLever', lever, (-2.12, 1.13, -.56)),
            ('SortingGateSignal', signal, (0, 0, 0)),
            ('SortingGateRod', ram, (2.08, 1.79, 0))):
        group = kit.build_asset(name, builder, at, curvature=True)
        if name == 'SortingGateRod':
            for original in list(group.objects):
                original.scale.z = 3.15
                twin = original.copy()
                group.objects.link(twin)
                twin.location.x += 4.16
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                area.spaces.active.region_3d.view_distance = 7
                area.spaces.active.region_3d.view_location = (0, 0, 2.2)
                area.spaces.active.shading.color_type = 'MATERIAL'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(kit.ROOT / 'SortingGate.blend'), compress=True)


if __name__ == '__main__':
    main()
