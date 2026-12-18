"""Resolve GLB primitives into Unity mesh streams. Coordinates follow +Z forward."""
import json,struct,hashlib,io,sys
from pathlib import Path
import numpy as np
from PIL import Image
base=Path(__file__).resolve().parents[2]
u=base/'Windows/Assets/Demo/Resources/NightShift/Lobby'
u.mkdir(exist_ok=True)
for id in ['hero_forklift','lobby_hangar']:
 file=base/f'assets/models/lobby/{id}.glb'
 raw=file.read_bytes();assert raw[:4]==b'glTF'
 n=struct.unpack_from('<I',raw,12)[0];d=json.loads(raw[20:20+n]);buf=raw[28+n:]
 assert 'uri' not in d['buffers'][0] and len(d['images'])==len(d['materials'])*3
 def view(i):
  o=d['bufferViews'][i];start=o.get('byteOffset',0)
  return buf[start:start+o['byteLength']]
 def get(i):
  a=d['accessors'][i]
  x=np.frombuffer(view(a['bufferView']),{5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']],offset=a.get('byteOffset',0))
  return x.reshape(a['count'],-1).copy()
 def tex(t):
  img=d['images'][d['textures'][t['index']]['source']];data=view(img['bufferView'])
  im=Image.open(io.BytesIO(data));im.load();return data,im
 mats=[]
 for m in d['materials']:
  p=m['pbrMetallicRoughness'];strength=m.get('extensions',{}).get('KHR_materials_emissive_strength',{}).get('emissiveStrength',0)
  key=m['name'][4:]
  path=u/key;path.mkdir(exist_ok=True)
  col,img=tex(p['baseColorTexture']);norm,_=tex(m['normalTexture']);arm,packed=tex(p['metallicRoughnessTexture'])
  assert col[:2]==b'\xff\xd8' and norm[:4]==b'\x89PNG'
  (path/'Diffuse.jpg').write_bytes(col);(path/'nor_gl.png').write_bytes(norm)
  px=np.array(packed.convert('RGB'));px[:,:,0]=255;Image.fromarray(px).save(path/'arm.png')
  stats=[float(round(a.mean()/255,3)) for a in (px[:,:,2],px[:,:,1])]

  mats.append((key,strength,*stats))
 nodes=[]
 def visit(idx,parent):
  o=d['nodes'][idx];name=o['name'];k=len(nodes)
  assert not {'matrix','scale','rotation'}.intersection(o),o
  x,y,z=o.get('translation',(0,0,0));parts=[]
  nodes.append((parent,name,(x,y,-z),parts))
  if 'mesh' in o:
   for pr in d['meshes'][o['mesh']]['primitives']:
    v,n,uv,t=[get(pr['attributes'][a]) for a in ('POSITION','NORMAL','TEXCOORD_0','TANGENT')]
    v[:,2]*=-1;n[:,2]*=-1;t[:,2]*=-1;uv[:,1]=1-uv[:,1]
    idxs=get(pr['indices']).reshape(-1,3)[:,::-1].astype('<i4')
    data=np.c_[v,n,uv,t].astype('<f4')
    assert np.isfinite(data).all() and idxs.max()<len(v) and np.min(np.linalg.norm(n,axis=1))>.9
    parts.append((pr['material'],data,idxs))
  for child in o.get('children',[]):visit(child,k)
 visit(d['scenes'][0]['nodes'][0],-1)
 assert len(nodes)==len(d['nodes']) and nodes[0][1]=='Origin'
 if id=='hero_forklift':
  # Preserve the baked UVs; split at the four axle centres and the mast/carriage clearance.
  for k,(parent,label,offset,primitives) in enumerate(nodes[:]):
   if label not in ('Skin_Origin','Skin_Mast'):continue
   pivots=[(side*.739,r,z) for side in (-1,1) for r,z in [(.493,-.867),(.423,.931)]] if label=='Skin_Origin' else [(0,0,0)]
   groups=[[] for _ in pivots]
   kept=[]
   for mat,v,idx in primitives:
    points=v[idx,:3]+offset
    if label=='Skin_Origin':
     masks=[(points[:,:,0].mean(1)*x>0)&(points[:,:,2].mean(1)*z>0) for x,r,z in pivots]
    else:
     # Classify whole welded islands so seams in the UVs do not split the hoses.
     parents={}
     def find(x):
      while parents.setdefault(x,x)!=x:
       parents[x]=parents[parents[x]]
       x=parents[x]
      return x
     ids=np.unique(v[:,:3].round(5),axis=0,return_inverse=True)[1].ravel()
     for a,b,c in ids[idx].tolist():
      parents[find(a)]=parents[find(b)]=find(c)
     comp=np.array([find(i) for i in ids])
     back=np.full(len(v),-10.);top=back.copy()
     np.maximum.at(back,comp,v[:,2]);np.maximum.at(top,comp,v[:,1])
     masks=[((back<-.149)&(top<1.6))[comp[idx[:,0]]]]
     # Mast origin is 1.39 m ahead of the axle frame, 0.45 m high.
    def subset(faces,pivot):
     uniq,inverse=np.unique(faces,return_inverse=True)
     data=v[uniq].copy();data[:,:3]+=np.array(offset)-pivot
     return mat,data,inverse.reshape(-1,3).astype('<i4')
    for a,mask in enumerate(masks):
     if mask.any():groups[a].append(subset(idx[mask],pivots[a]))
    rest=~np.any(masks,axis=0)
    if rest.any():kept.append(subset(idx[rest],offset))
   print(label,offset)
   primitives[:]=kept
   for a,ps in enumerate(groups):
    points=np.vstack([v[:,:3] for _,v,_ in ps])
    print(a,points.min(0),points.max(0))
    nodes.append((parent,'Wheel'+str(a) if label=='Skin_Origin' else 'Lift',pivots[a],ps))
 docpath=base/f'Docs/Lobby/{id}.json';doc=dict(nodes=[q[1] for q in nodes],images=len(d['images']))
 with (u/f'{id}.bytes').open('wb') as f:
  def put(fmt,*a):f.write(struct.pack('<'+fmt,*a))
  put('i',len(mats))
  for key,gain,*_ in mats:put('32sf',key.encode(),gain)
  put('i',len(nodes))
  for parent,name,pos,parts in nodes:
   put('i32s3fi',parent,name.encode(),*pos,len(parts))
   for m,data,idxs in parts:
    put('iii',m,len(data),idxs.size);f.write(data.tobytes());f.write(idxs.tobytes())
 doc.update(file=file.name,sha256=hashlib.sha256(raw).hexdigest(),materials=mats,triangles=sum(len(idx) for _,_,_,ps in nodes for m,v,idx in ps))
 docpath.write_text(json.dumps(doc,indent=2))
 print(id,len(nodes),doc['triangles'],mats)
