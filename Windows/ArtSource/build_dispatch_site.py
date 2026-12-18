"""Author the meter-scale loading hall and reactor handling bay for DispatchStage.

Blender 4.x: blender --background --python ArtSource/build_dispatch_site.py
"""

from math import sin, cos, tau
from random import Random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
import build_dispatch_models as art
from build_dispatch_models import box, beam, pipe, rod, rim, stud, crate, roller_door


for name, settings in {
    "HallPanel": ("465153", .35, .62),
    "HallOxide": ("62432e", .23, .77),
    "HallFloor": ("6c6860", .04, .73),
    "HallFloorWorn": ("686a62", .05, .74),
    "HallPitch": ("212828", .13, .81),
    "Duct": ("7c8380", .42, .58),
    "Ceramic": ("b5afa0", .12, .62),
    "WorkTube": ("c1e9ea", .08, .30),
    "CoreGlass": ("459c9c", .38, .21),
    "CoreCell": ("81e2de", .10, .32),
}.items():
    art.MATS[name] = art.material(name, settings)


def channel(name, x, z, height, oxide=False):
    box(name + " web", (x, height / 2, z), (.33, height, .34),
        "HallOxide" if oxide else "HallPanel", .023)
    for end in (-.22, .22):
        box(name + " flange", (x, height / 2, z + end), (.56, height, .10), "HallPanel", .015)
    box("Anchor foot", (x, .17, z), (.83, .32, .81), "ConcreteDark", .055)
    box("Base plate", (x, .345, z), (.68, .08, .68), "Graphite", .021)
    for dx in (-.23, .23):
        for dz in (-.22, .22):
            stud(x + dx, .39, z + dz, .048, "Graphite")


def lamp(x, y, z, length, material="WorkTube"):
    box("Porcelain strip housing", (x, y + .07, z), (length + .18, .165, .23), "Graphite", .028)
    box("Prismatic strip diffuser", (x, y, z), (length, .074, .145), material, .018)
    for side in (-1, 1):
        box("Retaining clip", (x + side * length * .43, y + .018, z), (.065, .08, .158), "Steel", .01)


def hall():
    rng = Random(623)
    box("Foundation below expansion joints", (8, -.22, -7), (52, .29, 48), "HallPitch", .045)
    for xi in range(10):
        for zi in range(9):
            x = -13.60 + xi * 4.8
            z = -25.0 + zi * 4.55
            mat = "HallFloorWorn" if rng.random() < .31 else "HallFloor"
            box("Concrete pour", (x, -.064, z), (4.775, .134, 4.527), mat, .008)
    for x in (-.81, .81, 17.89, 19.51):
        box("Embedded rail bed", (x, .011, -10.16), (.27, .024, 23.8), "HallPitch", .004)
        box("Ground steel running surface", (x, .032, -10.16), (.088, .035, 23.8), "Duct", .007)
        for index in range(19):
            box("Rail clip", (x + (.085 if index % 2 else -.085), .044, 1.17 - 1.06 * index),
                (.13, .049, .189), "HallOxide", .013)
    for x, z in ((-3.15, -1.6), (-3.15, -4.1), (2.77, -.3), (14.7, -3.3), (21.1, -.7)):
        box("Run-off drain", (x, .012, z), (.35, .022, 2.28), "HallPitch", .008)
        for i in range(14):
            box("Cast drain slat", (x, .029, z - 1.01 + i * .154), (.31, .029, .088), "Duct", .007)
    for x in (-12.8, -7.8, 7.8, 12.0, 25.1, 31.5):
        channel("Hall column", x, 7.68, 8.25, oxide=True)
        box("Roof spur", (x, 7.94, -.25), (.43, .54, 16.1), "HallPanel", .024)
        box("Roof spur cap", (x, 7.69, -.25), (.635, .126, 16.17), "Graphite", .018)
    for x, width in ((-17.67, 9.4), (-7.4, 9.6), (2.4, 9.94), (11.85, 8.1), (25.09, 7.02), (33.4, 11.72)):
        box("Poured wall plinth", (x, 1.57, 8.42), (width, 3.1, .59), "ConcreteDark", .034)
        box("Corrugated cladding back", (x, 5.34, 8.66), (width, 4.52, .24), "HallPanel", .025)
        for i in range(round(width / .43)):
            box("Sheet metal standing seam", (x - width / 2 + .2 + i * .43, 5.38, 8.48),
                (.105, 4.48, .16), "Graphite" if i % 4 else "HallPanel", .012)
    box("Hall wall curb", (-1.8, .30, 7.98), (35.2, .6, .31), "HallPitch", .033)
    box("Gallery wall curb", (31.7, .30, 7.98), (20.1, .6, .31), "HallPitch", .033)
    box("Recovery opening header", (18.7, 6.79, 8.49), (6.1, 2.78, .34), "HallPanel", .036)
    box("Longitudinal spandrel", (8, 7.58, 8.16), (53.2, .24, .34), "Graphite", .023)
    for x, w in ((-1.8, 35.2), (31.7, 20.1)):
        box("Lower spandrel", (x, 3.23, 8.26), (w, .24, .34), "Graphite", .023)
    for z in (2.9, 7.1):
        box("Overhead bridge steel", (8, 7.27, z), (48, .48, .35), "Graphite", .025)
        box("Overhead bridge lip", (8, 7.08, z), (48.06, .085, .47), "HallPanel", .014)
    for x, w in ((-1.62, 1.8), (4.4, 1.0), (18.78, 2.78), (23.95, 1.0)):
        lamp(x, 6.92, 2.8, w)
    for x, z, count in ((-5.9, 6.94, 5), (8.4, 6.89, 4), (27, 6.92, 4)):
        box("Extractor throat", (x, 4.22, z), (2.68, 1.63, .60), "HallPitch", .045)
        for i in range(count):
            box("Wall extractor louver", (x, 3.61 + 1.18 * i / (count - 1), z - .34),
                (2.49, .108, .21), "Duct", .013)
    for x, z in ((-6.05, -.6), (-5.82, .56), (2.87, -3.85), (12.8, -1.37), (14.04, -.77), (23.4, 1.8), (24.0, 2.66)):
        crate(x, z, rng.uniform(.60, .98), rng.uniform(.34, .70),
              rng.choice(["HallPanel", "EnamelDark", "HallOxide"]))
    for x in (-3.62, 2.66, 15.22, 22.57):
        z = 1.52
        rod("Steel protection bollard", (x, .01, z), (x, .87, z), .097, "HallOxide", 16, .016)
        for y in (.33, .60):
            rod("Old safety band", (x, y, z), (x, y + .123, z), .1015, "Safety", 16, .008)


def loading_arch():
    # Upper ductwork and stage hydraulics frame the existing conveyor mouth.
    for x in (-2.50, 2.5):
        channel("Loading frame", x, 6.26, 6.1, oxide=True)
    box("Loading head", (0, 5.78, 6.22), (5.72, .51, .57), "HallPanel", .046)
    box("Suspended extractor", (0, 4.59, 6.45), (3.27, .35, 1.18), "Duct", .064)
    for x in (-1.87, 1.86):
        pipe("Dust take-off", [(x, 2.37, 5.81), (x, 3.54, 6.07), (x, 4.16, 6.52),
                                (x, 4.57, 6.94), (x, 6.38, 6.94)], .25, "HallOxide")
        rod("Pipe union", (x, 5.02, 6.94), (x, 5.24, 6.94), .32, "Duct", 20, .025)
        rod("Pipe collar", (x, 5.30, 6.94), (x, 5.41, 6.94), .29, "Duct", 20, .019)
    pipe("Steam return header", [(-7.64, 5.13, 6.55), (-6.97, 5.56, 6.97),
                                 (3.45, 5.56, 6.97), (4.1, 5.17, 6.97), (4.1, 2.86, 6.97)],
         .157, "Duct")
    for x in (-6.88, -4.78, .94, 3.14):
        rod("Return coupling", (x, 5.56, 6.97), (x + .23, 5.56, 6.97), .214, "HallOxide", 18, .022)
    for x in (-6.83, 3.58):
        roller_door(x, 6.88, 2.45, 3.14, .22)
        lamp(x, 2.97, 6.48, 1.5)



def kiln():
    box("Furnace foundation", (0, .155, 5.29), (5.04, .29, 2.86), "ConcreteDark", .062)
    box("Firebox backplate", (0, 1.66, 5.48), (3.92, 2.78, 1.35), "HallOxide", .138)
    box("Ash cleanout", (0, .35, 4.63), (2.92, .27, 1.10), "Graphite", .045)
    box("Upper refractory course", (0, 2.29, 4.64), (3.13, .37, .88), "Ceramic", .072)
    box("Steel heat shield", (0, 2.63, 4.55), (3.70, .32, .61), "Duct", .077)
    box("Extractor hood", (0, 3.09, 5.01), (3.64, .65, 1.46), "HallPanel", .113)
    box("Hood baffle", (0, 3.31, 4.34), (3.35, .15, .25), "Duct", .034)
    for x in (-1.54, 1.54):
        box("Refractory jamb", (x, 1.39, 4.58), (.47, 2.07, .93), "Ceramic", .059)
        box("Fire door slide", (x * 1.138, 1.55, 4.21), (.30, 2.51, .34), "Graphite", .025)
        box("Worn slide edge", (x * 1.138, 1.60, 4.016), (.094, 2.28, .062), "Duct", .012)
        box("Machine anchor", (x * 1.24, .36, 4.21), (.55, .35, .78), "HallOxide", .055)
        for y in (.49, 1.15, 1.75, 2.31):
            rod("Heat shield stud", (x, y, 4.08), (x, y, 4.018), .049, "Graphite", 6, .009)
        pipe("Oil return", [(x * 1.2,.37,4.55),(x * 1.40,.61,4.67),(x * 1.38,2.71,4.7),
                            (x * 1.15,3.00,4.74)], .077, "HallOxide")
    for x, top in ((-.91, 4.58), (1.02, 4.28)):
        rod("Riser", (x, 3.29, 5.39), (x, top, 5.39), .317, "HallOxide", 24, .042)
        rim("Riser flanged lip", (x, top, 5.39), .425, .270, .173, "Duct", sides=24)
        rod("Riser dark interior", (x, top - .15, 5.39), (x, top - .13, 5.39), .267, "HallPitch", 22, 0)
    for j in range(5):
        x = (j - 2) * .393
        beam("Protective grate", (x, .532, 4.137), (x, 2.23, 4.162), .087, .099, "HallOxide", .012)
    box("Heavy conveyor bed", (0, .198, 2.86), (2.38, .34, 3.07), "HallPanel", .057)
    for i in range(15):
        z = 1.42 + i * .199
        rod("Charge roller", (-1.01, .419, z), (1.01, .419, z), .078, "Duct", 16, .009)
        for x in (-1.047, 1.047):
            rod("Roller bearing", (x - .045, .419, z), (x + .045, .419, z), .065, "HallOxide", 8, .010)
    for i in range(8):
        x = (i - 3.5) * .668
        box("Heat area edge marking", (x, .010, .84), (.385, .004, .16), "Safety", 0, 26)
    lamp(0, 3.02, 4.193, 1.31)



def recovery_bay():
    # Local to this bay; staged on the same floor as the furnace.
    for x in (-2.44, 2.44):
        channel("Isolator column", x, 4.19, 5.8)
        beam("Head brace", (x, 3.93, 4.15), (x * .64, 5.34, 4.15), .30, .32, "Duct", .029)
        box("Column cladding", (x, 1.73, 3.94), (.57, 2.46, .13), "EnamelDark", .032)
        for y in (.70, 2.68, 5.3):
            rod("Column bolt", (x, y, 3.85), (x, y, 3.78), .07, "Alloy", 6, .007)
        for z in (4.57, 5.23, 6.05):
            box("Isolation cage upright", (x, 1.74, z), (.124, 2.37, .145), "Graphite", .01)
        for y in (.61, 2.89):
            box("Isolation cage sill", (x, y, 5.31), (.14, .17, 2.22), "HallOxide", .014)
    for x in (-2.05, 2.05):
        rod("Guide cylinder jacket", (x, 1.76, 3.82), (x, 3.56, 3.82), .164, "Graphite", 20, .035)
        rod("Guide cylinder chrome", (x, 3.40, 3.82), (x, 5.02, 3.82), .101, "Duct", 22, .022)
        for y in (1.93, 3.52):
            rim("Guide seal", (x, y, 3.82), .206, .100, .138, "HallOxide", sides=20)
        pipe("Lift supply", [(x, 1.86, 3.8), (x * 1.21, 1.83, 3.73), (x * 1.39, 2.19, 3.88),
                            (x * 1.39, 3.38, 4.19), (x * 1.20, 3.84, 4.54)], .076, "Graphite")
    box("Crane crosshead", (0, 5.49, 4.2), (5.39, .55, .67), "Duct", .060)
    box("Crosshead flange", (0, 5.17, 4.2), (5.54, .12, .84), "Graphite", .020)
    box("Traveling hoist housing", (0, 4.99, 4.4), (1.77, .45, 1.15), "EnamelDark", .061)
    for x in (-.62, .62):
        rod("Hoist running wheel", (x, 4.96, 3.9), (x, 4.96, 3.79), .19, "Graphite", 18, .022)
    lamp(0, 4.89, 3.78, 1.2)
    box("Isolation well foundation", (0, .21, 4.65), (4.45, .41, 4.32), "ConcreteDark", .12)
    box("Ribbed access ramp", (0, .132, 2.04), (2.22, .21, 1.30), "HallPanel", .036)
    for i in range(8):
        box("Ramp cleat", (0, .256, 1.53 + i * .147), (2.08, .053, .052), "Duct", .007)
    rod("Dock basin", (0, .37, 4.33), (0, .74, 4.33), 1.38, "Graphite", 32, .054)
    rim("Dock retaining ring", (0, .716, 4.33), 1.35, .95, .16, "Duct", sides=32)
    rod("Core support", (0, .68, 4.33), (0, 1.03, 4.33), .71, "HallOxide", 28, .048)
    for i in range(12):
        a = tau * i / 12
        stud(1.16 * cos(a), .812, 4.33 + 1.16 * sin(a), .059, "Steel")
    for x in (-1.86, 1.86):
        box("Coolant regulator", (x, 1.42, 6.1), (.67, 2.21, 1.1), "Duct", .069)
        for i in range(8):
            box("Coolant radiator blade", (x, .58 + i * .24, 5.52), (.61, .068, .233), "HallPitch", .011)
        pipe("Coolant return manifold", [(x, .85, 4.62), (x, 1.10, 5.1), (x, 2.3, 5.38), (x, 2.46, 6.64)], .106, "HallOxide")
    for x in (-3.05, 3.05):
        channel("Service gallery portal", x, 7.83, 5.44)
        box("Gallery wall", (x, 2.35, 12.6), (.31, 4.68, 9.7), "HallPanel", .034)
    box("Lifted shutter head", (0, 4.84, 7.83), (6.36, .79, .46), "Graphite", .054)
    for i in range(5):
        box("Raised shutter slat", (0, 3.88 + i * .146, 7.71), (5.90, .115, .116), "Duct", .013)
    box("Gallery floor", (0, -.09, 12.78), (6.2, .18, 10.2), "HallFloorWorn", .014)
    box("Gallery roof", (0, 5.23, 12.54), (6.4, .33, 9.81), "HallPitch", .037)
    for z in (9.98, 13.09, 16.3):
        lamp(0, 4.98, z, 2.07)
    roller_door(-.68, 17.8, 4.3, 4.6, .24)
    for x, z in ((-2.15, 9.87), (-1.74, 10.12), (1.98, 13.66)):
        crate(x, z, .83, .61, "HallOxide")
    for hand in (-1, 1):
        pipe("Flexible inductive feed", [(hand * .69,.98,4.4), (hand * .83,.56,4.42),
                                        (hand * 1.39,.54,4.55), (hand * 1.66,.50,5.32),
                                        (hand * 1.86,.87,5.67)], .087, "HallPitch")
        for x in (.91, 1.30):
            box("Feed cable clip", (hand * x, .575, 4.53), (.103, .182, .23), "HallOxide", .022)
    rod("Suspension piston", (0, 2.84, 4.33), (0, 4.81, 4.33), .119, "Duct", 20, .018)
    rod("Suspension cylinder", (0, 3.62, 4.33), (0, 4.86, 4.33), .188, "Graphite", 20, .022)
    for x, z in ((-3.42, 2.95), (-3.88, 3.57), (3.53, 3.78), (3.62, 4.81)):
        crate(x, z, .88, .57, "HallPanel")
    lamp(-3.65, 3.98, 5.16, 1.42)
    lamp(3.26, 3.98, 6.23, 1.24)


def reactor():
    # Induction collars and the angled glass cube match the in-game core silhouette.
    for y in (.0, 1.48):
        rod("Machined end cap", (0, y - .12, 0), (0, y + .12, 0), .71, "Graphite", 32, .040)
        rim("Induction collar", (0, y, 0), .83, .58, .161, "HallOxide", sides=32)
        rim("Turned shoulder", (0, y + .13, 0), .666, .522, .10, "Duct", sides=32)
        for i in range(9):
            a = tau * i / 9
            stud(.71 * cos(a), y + .091, .71 * sin(a), .038)
    crystal = box("Angled reactor glass", (0, .735, 0), (.975, .975, .975), "CoreGlass", .060, 43)
    crystal.rotation_euler.x = .48
    crystal.rotation_euler.y = .24
    for i in range(3):
        a = tau * i / 3 + .54
        x, z = .61 * cos(a), .61 * sin(a)
        beam("Ceramic rail", (x, .19, z), (x, 1.41, z), .097, .093, "Ceramic", .015)
        rod("Sapphire terminal", (x, 1.18, z), (x, 1.34, z), .059, "CoreCell", 12, .013)
    rod("Hoist coupling", (0, 1.63, 0), (0, 1.89, 0), .28, "Duct", 20, .042)


def main():
    art.export("DispatchHall", hall)
    art.export("DispatchLoadingArch", loading_arch)
    art.export("DispatchKiln", kiln)
    recovery = art.export("DispatchRecoveryBay", recovery_bay)
    core = art.export("DispatchReactor", reactor)
    for obj in recovery.objects:
        obj.location += art.position((18.70, 0, 0))
    for obj in core.objects:
        obj.location += art.position((18.70, 1.01, 4.33))
    bpy = art.bpy
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            view = area.spaces.active
            view.region_3d.view_distance = 38
            view.region_3d.view_location = (9, -4, 1.9)
            view.shading.color_type = "MATERIAL"
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(art.SOURCE / "DispatchSite.blend"))


if __name__ == "__main__":
    main()
