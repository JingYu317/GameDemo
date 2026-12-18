import bpy, bmesh, sys
from pathlib import Path
s=Path(__file__).resolve().parent
root=bpy.data.objects['Steel_Mantis_02']
bpy.ops.object.select_all(action='DESELECT')
root.select_set(True)
bad=missing=0
for ob in root.children_recursive:
 ob.select_set(True)
 if ob.type!='MESH':continue
 ob.modifiers.new('GLB triangles','TRIANGULATE').keep_custom_normals=True
 mesh=ob.data
 bm=bmesh.new();bm.from_mesh(mesh)
 bad+=sum(e.is_manifold and not e.is_contiguous for e in bm.edges)
 missing+=int(not mesh.uv_layers)
 if bm.calc_volume(signed=True)<0:print('inward',ob.name);bad+=1
 bm.free()
print('CHECK normals',bad,'missingUV',missing,'textures',sum(1 for i in bpy.data.images if i.packed_file),flush=True)
assert bad==missing==0
if '--export' in sys.argv:
 bpy.ops.export_scene.gltf(filepath=str(s.parents[2]/'assets/models/boss02/boss_02_steel_mantis.glb'),use_selection=True,export_format='GLB',export_apply=True,export_yup=True,export_tangents=True)

