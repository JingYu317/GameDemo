"""Build the salvage coupling used by the upgrade bench and reward screens."""
from math import cos, pi, sin
from pathlib import Path

import bpy
from mathutils import Vector


ART = Path(__file__).resolve().parent
RESOURCES = ART.parent / 'Assets/Demo/Resources/NightShift'
SEGMENTS = 96


def finish(name, color, metal, roughness, scratches):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    shader = nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Metallic'].default_value = metal
    shader.inputs['Roughness'].default_value = roughness
    if scratches:
        coordinates = nodes.new('ShaderNodeTexCoord')
        scale = nodes.new('ShaderNodeVectorMath')
        scale.operation = 'MULTIPLY'
        scale.inputs[1].default_value = (1.4, 18, 8)
        links.new(coordinates.outputs['Object'], scale.inputs[0])
        noise = nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = 18
        noise.inputs['Detail'].default_value = 2
        links.new(scale.outputs['Vector'], noise.inputs['Vector'])
        bump = nodes.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value = scratches
        bump.inputs['Distance'].default_value = .012
        links.new(noise.outputs['Fac'], bump.inputs['Height'])
        links.new(bump.outputs['Normal'], shader.inputs['Normal'])
    return material


def eased_mesh(obj, material, width):
    obj.data.materials.append(material)
    bevel = obj.modifiers.new('Machined edges', 'BEVEL')
    bevel.width = width
    bevel.segments = 3
    bevel.limit_method = 'ANGLE'
    bevel.harden_normals = True
    normals = obj.modifiers.new('Weighted faces', 'WEIGHTED_NORMAL')
    normals.keep_sharp = True
    return obj


def cylinder(name, at, radius, depth, material, edges=48, width=.012):
    bpy.ops.mesh.primitive_cylinder_add(vertices=edges, radius=radius, depth=depth, location=at)
    obj = bpy.context.object
    obj.name = name
    for face in obj.data.polygons:
        face.use_smooth = len(face.vertices) == 4
    return eased_mesh(obj, material, width)


def plate(name, at, size, material, bevel=.036):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return eased_mesh(obj, material, bevel)


def ring(name, outer, inner, bottom, top, material, bevel):
    """Close all four surfaces of a sleeve around an actual open bore."""
    vertices = []
    for profile, height in ((outer, top), (inner, top), (inner, bottom), (outer, bottom)):
        vertices.extend((*profile(i * 2 * pi / SEGMENTS), height) for i in range(SEGMENTS))
    faces = []
    for band in range(4):
        lower, upper = band * SEGMENTS, ((band + 1) % 4) * SEGMENTS
        for i in range(SEGMENTS):
            following = (i + 1) % SEGMENTS
            faces.append((lower + i, lower + following, upper + following, upper + i))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    for polygon in mesh.polygons:
        polygon.use_smooth = polygon.index // SEGMENTS in (1, 3)
    return eased_mesh(obj, material, bevel)


def round_profile(radius, toothed=False):
    def point(angle):
        keyway = min(abs((angle - .16 + pi / 4) % (pi / 2) - pi / 4), .15)
        offset = .066 * max(0, min(1, (.15 - keyway) / .046)) if toothed else 0
        return .26 + (radius + offset) * cos(angle), (radius + offset) * sin(angle)
    return point


def housing_profile(sx, sy):
    def point(angle):
        x, y = cos(angle), sin(angle)
        return (-.11 + sx * abs(x) ** .48 * (1 if x >= 0 else -1),
                sy * abs(y) ** .52 * (1 if y >= 0 else -1))
    return point


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def softbox(scene, name, at, target, color, watts, size):
    data = bpy.data.lights.new(name, 'AREA')
    data.energy, data.color, data.size = watts, color, size
    lamp = bpy.data.objects.new(name, data)
    scene.collection.objects.link(lamp)
    lamp.location = at
    aim(lamp, target)


bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
iron = finish('Mill_Cast', (.078, .094, .095), .74, .37, .25)
steel = finish('Mill_Machined', (.34, .39, .40), .84, .28, .23)
edge = finish('Mill_Edge', (.51, .56, .54), .80, .26, .17)
copper = finish('Mill_Copper', (.54, .208, .065), .78, .29, .18)
enamel = finish('Mill_Enamel', (.050, .175, .145), .52, .33, .20)
ink = finish('Mill_Ink', (.017, .026, .027), .41, .58, 0)

bore = round_profile(.383, True)
ring('Forged base', housing_profile(1.018, .715), round_profile(.49), -.215, -.090, steel, .034)
ring('Enamel bearing block', housing_profile(1.055, .733), round_profile(.577), -.102, .163, enamel, .032)
ring('Ground crown', housing_profile(1.001, .681), round_profile(.641), .151, .222, iron, .023)
ring('Underside contact sleeve', round_profile(.540), bore, -.228, -.045, steel, .024)
ring('Copper shoulder', round_profile(.672), round_profile(.507), -.060, .241, copper, .024)
ring('Witness groove', round_profile(.633), round_profile(.507), .224, .252, ink, .008)
ring('Copper locking ring', round_profile(.609), round_profile(.485), .238, .319, copper, .016)
ring('Keyed steel socket', round_profile(.487), bore, -.036, .330, edge, .016)

for n, (x, y) in enumerate(((-.855, -.435), (-.855, .436), (.706, -.523), (.706, .523))):
    cylinder('Fastener well', (x, y, .227), .108, .027, ink)
    cylinder('Recessed hex head', (x, y, .247), .070, .045, steel, edges=6, width=.008)
    socket = plate('Driver slot', (x, y, .272), (.074, .017, .010), ink, .003)
    socket.rotation_euler.z = .41 + n * .83

for y in (-.392, .392):
    plate('Clamp shoe', (-1.07, y, -.105), (.334, .310, .204), iron)
    plate('Wear pad', (-1.132, y, -.007), (.219, .200, .067), steel, .017)
plate('Inspection seal recess', (-.79, -.035, .230), (.312, .263, .043), ink, .015)
for i, length in enumerate((.125, .166, .117)):
    stripe = plate('Inlaid lot mark', (-.863 + i * .068, -.035, .257), (.029, length, .010), copper, .003)
    stripe.rotation_euler.z = -.36
for x in (-.68, -.48, -.26, -.05):
    plate('Milled witness notch', (x, -.666, .081), (.050, .102, .051), steel, .011)

meshes = [obj for obj in scene.objects if obj.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for obj in meshes:
    obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(RESOURCES / 'Machines/SalvageCoupling.fbx'), use_selection=True,
                         add_leaf_bones=False, mesh_smooth_type='FACE', bake_anim=False, use_mesh_modifiers=True)

scene.render.engine = 'CYCLES'
scene.cycles.samples = 36
scene.cycles.use_denoising = True
scene.render.threads_mode = 'FIXED'
scene.render.threads = 3
scene.render.resolution_x = scene.render.resolution_y = 384
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'AgX'
scene.view_settings.exposure = .55

target = (-.06, 0, .038)
camera = bpy.data.objects.new('Token camera', bpy.data.cameras.new('Token camera'))
scene.collection.objects.link(camera)
camera.location = (2.45, -4.15, 4.70)
aim(camera, target)
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 2.91
scene.camera = camera
softbox(scene, 'Copper key', (1.7, -2.65, 3.6), target, (1, .80, .62), 440, 2.8)
softbox(scene, 'Steel fill', (-3, -1.1, 2.3), target, (.65, .84, 1), 280, 2.4)
softbox(scene, 'Back edge', (-.3, 2.8, 3.2), target, (1, .91, .74), 630, 2.15)
scene.render.filepath = str(RESOURCES / 'UI/SalvageCoupling.png')
bpy.ops.wm.save_as_mainfile(filepath=str(ART / 'SalvageCoupling.blend'))
bpy.ops.render.render(write_still=True)
