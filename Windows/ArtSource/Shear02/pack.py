import bpy,pathlib
s=pathlib.Path(__file__).resolve().parent
u=s.parents[1]/'Assets/Demo/Resources/NightShift/Shear02'
d=s/'Packed';d.mkdir(exist_ok=True)
for src in sorted(u.rglob('*.fbx')):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(src))
 m=bpy.data.materials.new(src.stem);m.use_nodes=True
 nodes=m.node_tree.nodes;link=m.node_tree.links.new
 p=nodes.get('Principled BSDF')
 maps=list(src.parent.glob('*.jpg'))
 for path in maps:
  tex=nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(path))
  if 'nor_' in path.name:
   tex.image.colorspace_settings.name='Non-Color';norm=nodes.new('ShaderNodeNormalMap');link(tex.outputs[0],norm.inputs['Color']);link(norm.outputs[0],p.inputs['Normal'])
  elif 'arm' in path.name:
   tex.image.colorspace_settings.name='Non-Color';link(tex.outputs[0],p.inputs['Roughness']);link(tex.outputs[0],p.inputs['Metallic'])
  else:link(tex.outputs[0],p.inputs['Base Color'])
 for ob in bpy.context.scene.objects:
  if ob.type=='MESH':ob.data.materials.clear();ob.data.materials.append(m)
 dest=d/src.name
 bpy.ops.export_scene.fbx(filepath=str(dest),path_mode='COPY',embed_textures=True,bake_anim=False)
 content=dest.read_bytes()
 print('EMBED',src.name,sum(path.read_bytes() in content for path in maps),flush=True)

