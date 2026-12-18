"""Render the two authentic fork parts for the gameplay work orders."""

from pathlib import Path

import bpy
from mathutils import Vector


SOURCE = Path(__file__).resolve().parent
OUTPUT = SOURCE.parent / 'Assets/Demo/Resources/NightShift/Dispatch/Parts'
OUTPUT.mkdir(exist_ok=True)


def aim(obj, point):
    obj.rotation_euler = (Vector(point) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def area(scene, name, at, color, energy, size):
    emitter = bpy.data.lights.new(name, 'AREA')
    emitter.color, emitter.energy, emitter.shape, emitter.size = color, energy, 'DISK', size
    obj = bpy.data.objects.new(name, emitter)
    scene.collection.objects.link(obj)
    obj.location = at
    aim(obj, (0, 0, .7))


def render(name, x, filename, size):
    bpy.ops.wm.open_mainfile(filepath=str(SOURCE / 'DispatchSet.blend'))
    scene = bpy.context.scene
    models = bpy.data.collections[name]
    for collection in scene.collection.children:
        collection.hide_render = collection != models
    for obj in models.objects:
        obj.location -= Vector((x, -1, .58))

    shot = bpy.data.objects.new('Parts camera', bpy.data.cameras.new('Parts camera'))
    scene.collection.objects.link(shot)
    shot.location = (3.15, -5.85, 3.42)
    aim(shot, (.02, -.03, .56 if name == 'ReboundSpindle' else .74))
    shot.data.type = 'ORTHO'
    shot.data.ortho_scale = size
    scene.camera = shot
    area(scene, 'Warm paper softbox', (0, -3.4, 5.1), (1, .84, .68), 585, 4.6)
    area(scene, 'Steel bounce', (3.5, -1, 2.7), (.70, .85, 1), 340, 3.2)
    area(scene, 'White rim', (-2.7, 2.7, 3.4), (.82, .95, 1), 520, 3.0)

    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 20
    scene.cycles.use_denoising = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.resolution_x = 560
    scene.render.resolution_y = 416
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = .48
    scene.render.filepath = str(OUTPUT / filename)
    bpy.ops.render.render(write_still=True)


render('ReboundSpindle', 24, 'ReboundSpindle.png', 3.30)
render('ShockPin', 26, 'BurstPin.png', 2.99)
