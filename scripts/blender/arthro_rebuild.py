from pathlib import Path
import sys,bpy,runpy,numpy as np
r=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(r/'scripts/blender'))
import arthro
def data():
 out={}
 for o in bpy.data.objects['Root_Boss'].children_recursive:
  if o.type=='MESH':
   a=np.empty(len(o.data.vertices)*3,dtype='f')
   o.data.vertices.foreach_get('co',a)
   out[o.name]=a
  else:out[o.name]=np.array(o.location)
 return out
arthro.photos=lambda objs:None
for code in ('08','10','12','13','20'):
 bpy.ops.wm.open_mainfile(filepath=str(r/f'assets/blend/boss_{code}.blend'))
 old=data()
 runpy.run_path(str(next((r/'scripts/blender').glob(f'build_boss_{code}_*.py'))))
 new=data()
 assert old.keys()==new.keys()
 for k in old:assert np.allclose(old[k],new[k],atol=1e-6),k
 print('VERIFIED',code,flush=True)
