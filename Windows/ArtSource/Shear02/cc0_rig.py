from pack_library import lib,read,Path
import numpy as np,struct
target=Path(__file__).resolve().parents[2]/'Assets/Demo/Resources/NightShift/Shear02/Bots'
roles=dict(Enemy_QuadShell='Saw',Enemy_EyeDrone='Dash',Enemy_Trilobite='Rivet',Mike='Crusher',Leela='Medic',George='Guard')
for p in (lib/'enemies').rglob('*.glb'):
 if p.stem not in roles:continue
 id=roles[p.stem]
 d,data=read(p)
 def get(i):
  a=d['accessors'][i];v=d['bufferViews'][a['bufferView']]
  t=np.dtype({5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']])
  n=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4,MAT4=16)[a['type']]
  return np.ndarray((a['count'],n),dtype=t,buffer=data,offset=v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',t.itemsize*n),t.itemsize)).copy()
 folder=target/id;folder.mkdir(parents=True,exist_ok=True)
 for im in d['images']:
  v=d['bufferViews'][im['bufferView']];start=v.get('byteOffset',0)
  name=im.get('name','')
  key='nor_gl' if 'Normal' in name else 'arm' if 'ORM' in name else 'Diffuse'
  assert im['mimeType']=='image/png'
  (folder/(key+'.png')).write_bytes(data[start:start+v['byteLength']])
 skin,=d['skins'];nodes=d['nodes'];par=[-1]*len(nodes)
 for j,n in enumerate(nodes):
  assert 'matrix' not in n
  for c in n.get('children',[]):par[c]=j
 vertices=[];indices=[];offset=0
 for m in d['meshes']:
  for pr in m['primitives']:
   at=pr['attributes']
   pos,norm,uv,joint,w=[get(at[k]) for k in ('POSITION','NORMAL','TEXCOORD_0','JOINTS_0','WEIGHTS_0')]
   w=w/np.maximum(w.sum(1,keepdims=True),1.e-7)
   assert np.all(w.sum(1)>.99) and joint.max()<len(skin['joints'])
   uv[:,1]=1-uv[:,1]
   vertices.append(np.c_[pos*[-1,1,1],norm*[-1,1,1],uv,joint,w])
   indices.append(get(pr['indices']).astype(int).reshape(-1,3)[:,::-1]+offset);offset+=len(pos)
 reflect=np.array([-1,1,1,1])
 binds=get(skin['inverseBindMatrices']).reshape(-1,4,4)*reflect[:,None]*reflect
 clips={a['name']:a for a in d['animations']}
 actions=['Idle','Run' if 'Run' in clips else 'Idle','Attack' if 'Attack' in clips else 'Punch' if id!='Medic' else 'Shoot']
 print(id,p.stem,offset,len(skin['joints']),actions)
 with (target/(id+'.bytes')).open('wb') as f:
  def dump(a,t='<f4'):
   assert np.isfinite(a).all()
   f.write(np.asarray(a,dtype=t).tobytes())
  def ints(a):dump(a,'<i4')
  ints(len(nodes));ints(par);ints(len(binds));ints(skin['joints']);dump(binds)
  ints(offset);dump(np.vstack(vertices));ints(sum(x.size for x in indices));ints(np.vstack(indices))
  for key in actions:
   anim=clips[key];duration=max(get(sa['input']).max() for sa in anim['samplers'])
   count=int(np.ceil(duration*30))+1
   dump(duration);ints(count)
   times=np.linspace(0,duration,count)
   pose=np.tile([[*n.get('translation',[0]*3),*n.get('rotation',[0,0,0,1]),*n.get('scale',[1]*3)] for n in nodes],(count,1,1)).astype(float)
   for c in anim['channels']:
    sa=anim['samplers'][c['sampler']];t=get(sa['input']).ravel();values=get(sa['output'])
    lo=np.clip(t.searchsorted(times,'right')-1,0,len(t)-1);hi=np.minimum(lo+1,len(t)-1)
    a=values[lo];b=values[hi];path=c['target']['path']
    if path=='rotation':b[(a*b).sum(1)<0]*=-1
    w=np.clip((times-t[lo])/np.maximum(t[hi]-t[lo],1e-7),0,1)[:,None]
    assert sa.get('interpolation','LINEAR') in ('STEP','LINEAR')
    v=a if sa.get('interpolation')=='STEP' else a+(b-a)*w
    if path=='rotation':v/=np.linalg.norm(v,axis=1,keepdims=True)
    start=dict(translation=0,rotation=3,scale=7)[path]
    pose[:,c['target']['node'],start:start+v.shape[1]]=v
   pose[:,:,[0,4,5]]*=-1
   dump(pose)

import inspect_rig

