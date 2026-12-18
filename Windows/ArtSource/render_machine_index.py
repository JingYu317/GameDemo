"""Render an equipment strip from the same assemblies imported by the inspection bench."""

from pathlib import Path
import sys
from tempfile import TemporaryDirectory

import bpy
from mathutils import Vector
import numpy as np


ROOT = Path(__file__).resolve().parent
NAMES = (
    'SawModule', 'ArcModule', 'GrenadeModule', 'SentinelPod',
    'EmergencyShield', 'CoolingCore', 'ArmorHammer', 'ReturnWinch',
    'OverheadHammer', 'ReboundSpindle', 'ShockPin',
)
COLUMNS, ROWS = 6, 2
WIDTH, HEIGHT = 192, 144


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def softbox(scene, name, position, color, energy, width):
    data = bpy.data.lights.new(name, 'AREA')
    data.shape = 'DISK'
    data.energy, data.color, data.size = energy, color, width
    lamp = bpy.data.objects.new(name, data)
    scene.collection.objects.link(lamp)
    lamp.location = position
    aim(lamp, (0, 0, 0))


def center_and_frame(camera, collection):
    bpy.context.view_layer.update()
    meshes = [mesh for mesh in collection.objects if mesh.type == 'MESH']
    points = [mesh.matrix_world @ Vector(corner) for mesh in meshes for corner in mesh.bound_box]
    center = Vector([(min(p[axis] for p in points) + max(p[axis] for p in points)) * .5 for axis in range(3)])
    for mesh in meshes:
        mesh.location -= center
    axes = camera.rotation_euler.to_quaternion().inverted()
    projected = [axes @ (point - center) for point in points]
    horizontal = max(p.x for p in projected) - min(p.x for p in projected)
    vertical = max(p.y for p in projected) - min(p.y for p in projected)
    camera.data.ortho_scale = max(horizontal, vertical * WIDTH / HEIGHT) * 1.18


def render_assemblies(source, names, atlas, start=0):
    bpy.ops.wm.open_mainfile(filepath=str(source))
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 20
    scene.cycles.use_denoising = True
    scene.render.threads_mode = 'FIXED'
    scene.render.threads = 3
    scene.render.resolution_x, scene.render.resolution_y = WIDTH, HEIGHT
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = .58

    camera = bpy.data.objects.new('Equipment strip camera', bpy.data.cameras.new('Equipment strip camera'))
    scene.collection.objects.link(camera)
    camera.location = (-3.80, -6.75, 4.35)
    aim(camera, (0, 0, 0))
    camera.data.type = 'ORTHO'
    scene.camera = camera
    softbox(scene, 'Diffuse key', (1.3, -3.2, 4.2), (1, .88, .71), 540, 3.2)
    softbox(scene, 'Cool bounce', (-2.4, -1.9, 2.7), (.57, .78, 1), 320, 2.8)
    softbox(scene, 'Rim', (-1.4, 3.1, 3.9), (1, .73, .45), 640, 2.6)

    with TemporaryDirectory() as scratch:
        for index, name in enumerate(names, start):
            assembly = bpy.data.collections[name]
            for collection in scene.collection.children:
                collection.hide_render = collection != assembly
            center_and_frame(camera, assembly)
            frame = Path(scratch) / (name + '.png')
            scene.render.filepath = str(frame)
            bpy.ops.render.render(write_still=True)
            rendered = bpy.data.images.load(str(frame))
            pixels = np.empty(WIDTH * HEIGHT * 4, dtype=np.float32)
            rendered.pixels.foreach_get(pixels)
            x = (index % COLUMNS) * WIDTH
            y = (ROWS - 1 - index // COLUMNS) * HEIGHT
            atlas[y:y + HEIGHT, x:x + WIDTH] = pixels.reshape(HEIGHT, WIDTH, 4)
            bpy.data.images.remove(rendered)


def main(source, output):
    atlas = np.zeros((ROWS * HEIGHT, COLUMNS * WIDTH, 4), dtype=np.float32)
    render_assemblies(source, NAMES, atlas)
    render_assemblies(ROOT / 'ShiftOperator.blend', ('FieldRiveter',), atlas, len(NAMES))
    image = bpy.data.images.new('Equipment strip', COLUMNS * WIDTH, ROWS * HEIGHT, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.file_format = 'PNG'
    image.filepath_raw = str(output)
    image.save()


if __name__ == '__main__':
    arguments = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    source = Path(arguments[0]) if arguments else ROOT / 'MillMachines.blend'
    output = Path(arguments[1]) if len(arguments) > 1 else ROOT.parent / 'Assets/Demo/Resources/NightShift/UI/BenchIndex.png'
    main(source, output)
