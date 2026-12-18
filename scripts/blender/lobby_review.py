import bpy,math
from pathlib import Path
p=Path(__file__).resolve().parents[2]
bpy.ops.wm.open_mainfile(filepath=str(p/'assets/blend/lobby_hangar.blend'))
sc=bpy.context.scene
with bpy.data.libraries.load(str(p/'assets/blend/hero_forklift.blend')) as (src,dst):
 dst.objects=[n for n in src.objects if n.startswith(('Skin_','Engine','Beacon','Mast','Exhaust','Origin'))]
for o in dst.objects:
 sc.collection.objects.link(o)
 if not o.parent:
  o.location=(.652,0,0);o.rotation_euler.z=math.radians(37)
sc.camera.location.y=-8.05
sc.camera.data.shift_y=.0886
sc.cycles.samples=12
sc.render.filepath=str(p/'Docs/Lobby/assembly.png')
bpy.ops.render.render(write_still=True)
