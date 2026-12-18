import bpy
from pathlib import Path
s=bpy.context.scene;c=s.camera
s.objects['Studio'].hide_render=True
c.location=(0,-9,2.78);c.rotation_euler=(1.5707963,0,0);c.data.ortho_scale=1.57
s.render.film_transparent=True;s.render.resolution_x=s.render.resolution_y=768;s.cycles.samples=16
s.render.filepath=str(Path(__file__).resolve().parents[2]/'Assets/Demo/Resources/NightShift/Shear02/HudPortrait.png')
bpy.ops.render.render(write_still=True)
