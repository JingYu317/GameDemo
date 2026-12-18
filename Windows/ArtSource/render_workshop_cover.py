"""Light the shipped forklift and service bay for the opening screen.

Run with Blender in background mode followed by `-- OUTPUT [warm|cold] [draft]`.
The editable source assemblies in MillMachines.blend are used as-is.
"""

import sys
from pathlib import Path

import bpy
from mathutils import Vector


source = Path(__file__).resolve().parent
destination, mode, *options = sys.argv[sys.argv.index("--") + 1:]
draft = "draft" in options
cold = mode == "cold"
bpy.ops.wm.open_mainfile(filepath=str(source / "MillMachines.blend"))
scene = bpy.context.scene


def coord(x, height, z):
    return Vector((-x, -z, height))


visible = {
    "LoaderBody", "LiftUprights", "LiftCarriage", "TractionWheel", "RotatingBeacon",
    "Installed wheel previews", "ServiceBay",
}
for group in scene.collection.children:
    show = group.name in visible
    group.hide_render = group.hide_viewport = not show

bay_offset = -4.4
for obj in bpy.data.collections["ServiceBay"].objects:
    obj.location = coord(bay_offset, 0, 0)
    if obj.name.startswith(("Rolling shutter", "Shutter lip", "Weighted shutter")):
        obj.location.z += .65


def surface(mat, size, depth, rough_span, tones=None):
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    base = nodes.get("Principled BSDF")
    position = nodes.new("ShaderNodeNewGeometry").outputs["Position"]
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = size
    noise.inputs["Detail"].default_value = 4.0
    links.new(position, noise.inputs["Vector"])

    variation = nodes.new("ShaderNodeMapRange")
    variation.inputs["To Min"].default_value = rough_span[0]
    variation.inputs["To Max"].default_value = rough_span[1]
    links.new(noise.outputs["Fac"], variation.inputs["Value"])
    links.new(variation.outputs["Result"], base.inputs["Roughness"])

    pits = nodes.new("ShaderNodeTexNoise")
    pits.inputs["Scale"].default_value = 135
    pits.inputs["Detail"].default_value = 2.0
    links.new(position, pits.inputs["Vector"])
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = .32
    bump.inputs["Distance"].default_value = depth
    links.new(pits.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], base.inputs["Normal"])

    if tones is not None:
        dye = nodes.new("ShaderNodeValToRGB")
        for element, color, stop in zip(dye.color_ramp.elements, tones, (.12, .85)):
            element.position = stop
            element.color = (*color, 1)
        links.new(noise.outputs["Fac"], dye.inputs["Fac"])
        links.new(dye.outputs["Color"], base.inputs["Base Color"])


for name, size, depth, gloss, spread in (
    ("Slab", 3.8, .065, (.25, .71), .46), ("SlabDark", 2.5, .067, (.33, .83), .44),
    ("Cast", 8, .025, (.46, .82), .42), ("Machined", 19, .014, (.28, .47), .26),
    ("Enamel", 11, .015, (.28, .53), .47), ("EnamelDark", 19, .024, (.36, .73), .33),
    ("Rubber", 40, .041, (.61, .84), .27), ("Grip", 29, .048, (.72, .95), .26),
    ("Ochre", 16, .025, (.36, .61), .42),
):
    material = bpy.data.materials["Mill_" + name]
    color = material.diffuse_color[:3]
    dark = tuple(ch * (1 - spread) for ch in color)
    light = tuple(ch * (1 + spread) for ch in color)
    surface(material, size, depth, gloss, (dark, light))


def area(name, at, aim, watts, rgb, size, height=None):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = watts
    data.color = rgb
    data.size = size
    if height is not None:
        data.shape = "RECTANGLE"
        data.size_y = height
    ob = bpy.data.objects.new(name, data)
    scene.collection.objects.link(ob)
    ob.location = coord(*at)
    ob.rotation_euler = (coord(*aim) - ob.location).to_track_quat("-Z", "Y").to_euler()
    return ob


area("Long cold canopy", (4.8, 5.50, 2.1), (0, 1.0, .5), 1210 if cold else 860,
     (.63, .84, 1) if cold else (.84, .91, 1), 4.1, .62)
area("Rim through the furnace shutter", (-3.8, 2.34, -5.75), (.05, .8, .7),
     840 if cold else 1740, (1, .42, .16), 4.6, 1.45)
area("Open gable", (-4.6, 7.2, 2.4), (-1, .6, .7), 105, (.53, .72, .94), 6.5)
area("Steel return", (5.3, 2.0, 6.2), (0, .5, 1.9), 170, (.81, .86, 1), 4.5, .4)

# Emission sits inside the door, with the mullions casting real shadows across it.
bpy.ops.mesh.primitive_plane_add(size=2, location=coord(bay_offset - .93, 1.28, -7.416))
aperture = bpy.context.object
aperture.name = "Recessed firebrick"
aperture.rotation_euler.x = 1.570796
aperture.scale = (3.44, 1.23, 1)
brick = bpy.data.materials.new("Firebrick")
brick.use_nodes = True
nodes = brick.node_tree.nodes
links = brick.node_tree.links
nodes.clear()
shader = nodes.new("ShaderNodeBsdfPrincipled")
links.new(shader.outputs["BSDF"], nodes.new("ShaderNodeOutputMaterial").inputs["Surface"])
shader.inputs["Roughness"].default_value = .84
shader.inputs["Base Color"].default_value = (.21, .067, .039, 1)
shader.inputs["Emission Strength"].default_value = .60 if cold else 1.78
noise = nodes.new("ShaderNodeTexNoise")
noise.inputs["Scale"].default_value = 5.4
noise.inputs["Detail"].default_value = 4
coords = nodes.new("ShaderNodeTexCoord")
links.new(coords.outputs["Generated"], noise.inputs["Vector"])
ember = nodes.new("ShaderNodeValToRGB")
ember.color_ramp.elements[0].position = .20
ember.color_ramp.elements[0].color = (.10, .013, .005, 1)
ember.color_ramp.elements[1].position = .80
ember.color_ramp.elements[1].color = (1, .29, .068, 1)
links.new(noise.outputs["Fac"], ember.inputs["Fac"])
links.new(ember.outputs["Color"], shader.inputs["Emission Color"])
aperture.data.materials.append(brick)

# Physically lit suspended dust, confined to the shop rather than the whole set.
bpy.ops.mesh.primitive_cube_add(size=2, location=coord(-3.35, 1.65, -4.80))
air = bpy.context.object
air.name = "Workshop air"
air.scale = (5.1, 3.14, 1.67)
dust = bpy.data.materials.new("Fine airborne dust")
dust.use_nodes = True
dust.node_tree.nodes.clear()
out = dust.node_tree.nodes.new("ShaderNodeOutputMaterial")
scatter = dust.node_tree.nodes.new("ShaderNodeVolumeScatter")
scatter.inputs["Density"].default_value = .004 if cold else .013
scatter.inputs["Anisotropy"].default_value = .28
dust.node_tree.links.new(scatter.outputs["Volume"], out.inputs["Volume"])
air.data.materials.append(dust)

data = bpy.data.cameras.new("Opening shot")
camera = bpy.data.objects.new(data.name, data)
scene.collection.objects.link(camera)
camera.location = coord(7.35, 1.18, 8.65)
camera.rotation_euler = (coord(.10, 1.62, 1.20) - camera.location).to_track_quat("-Z", "Y").to_euler()
data.lens = 36.5
data.shift_x = -.147
data.shift_y = -.028
data.dof.use_dof = True
data.dof.focus_distance = (coord(.67, 1.35, .70) - camera.location).length
data.dof.aperture_fstop = 3.6
scene.camera = camera

scene.world = bpy.data.worlds.new("Night outside the loading bay")
scene.world.use_nodes = True
nodes = scene.world.node_tree.nodes
nodes.clear()
sky = nodes.new("ShaderNodeBackground")
sky.inputs["Color"].default_value = (.10, .15, .20, 1)
sky.inputs["Strength"].default_value = .18
scene.world.node_tree.links.new(sky.outputs["Background"], nodes.new("ShaderNodeOutputWorld").inputs["Surface"])
scene.view_settings.view_transform = "AgX"
scene.view_settings.look = "AgX - Medium High Contrast"
scene.view_settings.exposure = .12

scene.render.engine = "CYCLES"
accelerator = bpy.context.preferences.addons["cycles"].preferences
try:
    accelerator.compute_device_type = "OPTIX"
    accelerator.refresh_devices()
    for device in accelerator.devices:
        device.use = device.type == "OPTIX"
    scene.cycles.device = "GPU" if any(device.use for device in accelerator.devices) else "CPU"
except (RuntimeError, TypeError):
    scene.cycles.device = "CPU"
scene.cycles.samples = 21 if draft else 48
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 7
scene.cycles.volume_bounces = 1
scene.cycles.adaptive_threshold = .045 if draft else .024
scene.render.resolution_x = 1920
scene.render.resolution_y = 1080
scene.render.resolution_percentage = 48 if draft else 100
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 95
scene.render.filepath = str(Path(destination).resolve())
bpy.ops.render.render(write_still=True)
