from pathlib import Path
import bpy,bmesh
p=Path(__file__).resolve().parents[2]
for key in ['hero_forklift','lobby_hangar']:
 bpy.ops.wm.open_mainfile(filepath=str(p/f'assets/blend/{key}.blend'))
 bpy.ops.object.select_all(action='DESELECT')
 root=bpy.data.objects['Origin'];root.select_set(True)
 for o in root.children_recursive:
  o.select_set(True)
  if o.type!='MESH':continue
  assert o.data.uv_layers
  bm=bmesh.new();bm.from_mesh(o.data)
  print(o.name,len(bm.verts),sum(not e.is_manifold or not e.is_contiguous for e in bm.edges),sum(f.calc_area()<1e-12 for f in bm.faces),flush=True)
  bm.free()
  o.modifiers.new('Triangles','TRIANGULATE').keep_custom_normals=True
 bpy.ops.export_scene.gltf(filepath=str(p/'assets/models/lobby'/(key+'.glb')),use_selection=True,export_format='GLB',export_apply=True,export_yup=True,export_tangents=True)
