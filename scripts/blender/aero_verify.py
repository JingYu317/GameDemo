import bpy,bmesh,json,sys
from pathlib import Path
import numpy as np
base=Path(__file__).resolve().parents[2]
for code in sys.argv[sys.argv.index('--')+1:]:
 if code=='export':continue
 assert code in ['05','07','15','18','21']
 bpy.ops.wm.open_mainfile(filepath=str(base/f'assets/blend/boss_{code}.blend'))
 bpy.ops.object.select_all(action='DESELECT')
 r=bpy.data.objects['Root_Boss'];r.select_set(True)
 nodes={};feet={};bad=0;count=0;low=np.full(3,np.inf);high=-low;loose=0;flat=0
 for o in r.children_recursive:
  o.select_set(True)
  if o.type!='MESH':
   nodes[o.name]=[o.parent.name,*[round(x,5) for x in o.matrix_world.translation]];continue
  m=o.data
  assert m.uv_layers and all(a.use_nodes for a in m.materials)
  bm=bmesh.new();bm.from_mesh(m)
  n=sum(not e.is_manifold or not e.is_contiguous for e in bm.edges)
  if n:print('TOPO',o.name,n)
  bad+=n
  flat+=sum(f.calc_area()<1e-12 for f in bm.faces)
  bm.free()
  p=np.zeros(len(m.vertices)*3,np.float32);m.vertices.foreach_get('co',p)
  p=p.reshape(-1,3)+np.array(o.matrix_world.translation)
  low=np.minimum(low,p.min(axis=0));high=np.maximum(high,p.max(axis=0))
  if o.parent.name.startswith(('Foot_','Track_Pod_')):feet[o.parent.name]=p[:,2].min()
  count+=len(m.loop_triangles)
  o.modifiers.new('Export triangles','TRIANGULATE').keep_custom_normals=True
 size=high-low
 imgs=[im for im in bpy.data.images if im.source=='FILE' and im.users]
 assert all(im.packed_file for im in imgs)
 print('RESULT',code,size,low,feet,bad,flat,count,len(imgs),flush=True)
 main,height,axis,dim={'05':('Torso_Core',2.2,0,3.6),'07':('Thorax',2,0,3.4),'15':('Body_Fuselage',1.8,0,4.8),'18':('Thorax',2.1,0,3.5),'21':('Body_Hull',1.8,1,5.2)}[code]
 assert r.matrix_world.translation.length<1e-6 and abs(nodes[main][3]-height)<1e-5 and low[2]>0 and abs(size[axis]-dim)<.015
 for key in nodes:
  if '_L' in key and key.replace('_L','_R') in nodes:
   x,y,z=nodes[key][1:];assert np.allclose([-x,y,z],nodes[key.replace('_L','_R')][1:],atol=.00002)
 assert all(n in nodes for n in ['Socket_Head_Eye','Socket_Core','Socket_Weapon_L','Socket_Weapon_R','Socket_Exhaust_01'])
 doc=dict(id=code,size=size.tolist(),height=height,clearance=float(low[2]),origin=list(r.matrix_world.translation),bad=bad,flat=flat,triangles=count,images=len(imgs),nodes=nodes)
 (base/f'Docs/Aero/{code}.json').write_text(json.dumps(doc,indent=2))
 if 'export' in sys.argv:
  assert not bad and not flat
  name=next((base/'refs/boss_turnarounds').glob('boss_'+code+'_*jpg')).stem
  bpy.ops.export_scene.gltf(filepath=str(base/f'assets/models/bosses/{name}.glb'),use_selection=True,export_format='GLB',export_apply=True,export_yup=True,export_tangents=True,export_materials='EXPORT')
