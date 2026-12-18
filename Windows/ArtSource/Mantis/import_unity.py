from pathlib import Path
import struct,json,io,hashlib
import numpy as np
from PIL import Image
s=Path(__file__).resolve().parent
a=(s.parents[2]/'assets/models/boss02/boss_02_steel_mantis.glb').read_bytes()
u=s.parents[1]/'Assets/Demo/Resources/NightShift/Shear02/MantisRig'
u.mkdir(exist_ok=True)
n=struct.unpack_from('<I',a,12)[0];d=json.loads(a[20:20+n]);buf=a[28+n:]
assert 'uri' not in d['buffers'][0] and len(d['images'])==12
def get(idx):
 ac=d['accessors'][idx];v=d['bufferViews'][ac['bufferView']]
 dim=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4)[ac['type']]
 return np.frombuffer(buf,{5123:'<u2',5125:'<u4',5126:'<f4'}[ac['componentType']],ac['count']*dim,v.get('byteOffset',0)+ac.get('byteOffset',0)).reshape(-1,dim).copy()
print('GLB',hashlib.sha256(a).hexdigest())
for i,m in enumerate(d['materials']):
 path=u/str(i);path.mkdir(exist_ok=True)
 p=m['pbrMetallicRoughness'];print(i,m['name'])
 for key,spec in [('Diffuse',p['baseColorTexture']),('arm',p['metallicRoughnessTexture']),('nor_gl',m['normalTexture'])]:
  im=d['images'][d['textures'][spec['index']]['source']];v=d['bufferViews'][im['bufferView']]
  raw=buf[v['byteOffset']:v['byteOffset']+v['byteLength']]
  t=Image.open(io.BytesIO(raw));t.load();assert t.size==(2048,2048)
  if key=='arm':
   x=np.array(t.convert('RGB'));print('Metal/Rough',x[:,:,2].mean()/255,x[:,:,1].mean()/255)
   x[:,:,0]=255;Image.fromarray(x).save(path/'arm.png')
  else:(path/(key+('.jpg' if t.format=='JPEG' else '.png'))).write_bytes(raw)
nodes=d['nodes'];order=[]
def walk(i,parent):
 j=len(order);order.append((nodes[i],parent))
 for c in nodes[i].get('children',[]):walk(c,j)
walk(d['scenes'][0]['nodes'][0],-1)
assert len(order)==len(nodes)
nv=nt=0
with (u/'Body.bytes').open('wb') as f:
 def write(fmt,*args):f.write(struct.pack('<'+fmt,*args))
 write('i',len(order))
 for o,parent in order:
  assert not {'matrix','scale','rotation'}.intersection(o.keys()),o
  x,y,z=o.get('translation',(0,0,0));write('i32s3f',parent,o['name'].encode(),-x,y,z)
  if 'mesh' not in o:write('i',-1);continue
  pr,=d['meshes'][o['mesh']]['primitives']
  v,n,uv,t=[get(pr['attributes'][k]) for k in ['POSITION','NORMAL','TEXCOORD_0','TANGENT']]
  v[:,0]*=-1;n[:,0]*=-1;uv[:,1]=1-uv[:,1];t[:,0]*=-1
  idx=get(pr['indices']).reshape(-1,3)[:,::-1].astype('<i4')
  data=np.c_[v,n,uv,t].astype('<f4');assert np.isfinite(data).all()
  write('iii',pr['material'],len(v),idx.size);f.write(data.tobytes());f.write(idx.tobytes())
  nv+=len(v);nt+=len(idx)
print('Nodes',len(nodes),'vertices',nv,'triangles',nt)

