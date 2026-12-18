from pathlib import Path
import bpy
p=Path(__file__).resolve().parents[2]
bpy.ops.wm.open_mainfile(filepath=str(p/'assets/blend/hero_forklift.blend'))
sc=bpy.context.scene
for obj in sc.objects:
 if obj.name=='Studio':obj.hide_render=True
sc.cycles.samples=8
sc.render.bake.use_selected_to_active=False
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.mesh.primitive_plane_add(size=1,location=(0,-.5,0))
plane=bpy.context.object;plane.scale=(4,6,1)
m=bpy.data.materials.new('Floor transfer');m.use_nodes=True;plane.data.materials.append(m)
t=m.node_tree;n=t.nodes.new;link=t.links.new
ao=n('ShaderNodeAmbientOcclusion');ao.samples=12;ao.inputs['Distance'].default_value=.88
em=n('ShaderNodeEmission');link(ao.outputs['AO'],em.inputs['Color']);link(em.outputs[0],t.nodes['Material Output'].inputs[0])
im=bpy.data.images.new('Underbody',1024,1536,alpha=False,is_data=True)
tar=n('ShaderNodeTexImage');tar.image=im;t.nodes.active=tar
bpy.ops.object.bake(type='EMIT')
im.filepath_raw=str(p/'Windows/Assets/Demo/Resources/NightShift/Lobby/Underbody.png')
im.file_format='PNG';im.save()
