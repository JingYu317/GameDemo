import bpy,struct,json,shutil
from pathlib import Path
from mathutils import Vector
s=Path(__file__).resolve().parent
root=s.parents[2]/'assets/models/cc0_library/env'
u=s.parents[1]/'Assets/Demo/Resources/NightShift/Shear02/PH'
u.mkdir(exist_ok=True)
for k,_,_ in json.loads((root/'manifest.json').read_text()):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 folder=root/k
 bpy.ops.import_scene.gltf(filepath=str(folder/(k+'.glb')))
 bpy.context.view_layer.update()
 items=[x for x in bpy.context.scene.objects if x.type=='MESH' and (k!='industrial_caged_sconce' or x.name.endswith('_a') and 'base' not in x.name)]
 if k=='modular_industrial_pipes_01': items=[x for x in items if x.name.endswith('pipe02')]
 pts=[ob.matrix_world@v.co for ob in items for v in ob.data.vertices]
 a=Vector(map(min,zip(*pts)));b=Vector(map(max,zip(*pts)));base=(a+b)/2;base.z=a.z
 height=b.z-a.z
 print('ASSET',k,len(items),str((b-a)/height),flush=True)
 path=u/k;path.mkdir(exist_ok=True)
 for tex,name in [('diff','Diffuse'),('nor_gl','nor_gl'),('arm','arm')]:
  shutil.copy(sorted((folder/'textures').glob('*_'+tex+'_2k.jpg'),key=lambda p:(len(p.name),p.name))[0],path/(name+'.jpg'))
 with (u/(k+'.bytes')).open('wb') as f:
  n=sum(len(o.data.polygons) for o in items)
  f.write(struct.pack('<i16s3fi',1,b'Body',0,0,0,3*n))
  for ob in items:
   me=ob.data;me.calc_loop_triangles();mat=ob.matrix_world
   rot=mat.to_3x3().inverted().transposed()
   assert len(me.polygons)==len(me.loop_triangles)
   for tri in me.loop_triangles:
    for i in reversed(tri.loops):
     p=(mat@me.vertices[me.loops[i].vertex_index].co-base)/height
     norm=(rot@me.corner_normals[i].vector).normalized()
     f.write(struct.pack('<6f4B2f',-p.x,p.z,-p.y,-norm.x,norm.z,-norm.y,255,255,255,0,*me.uv_layers.active.data[i].uv))



