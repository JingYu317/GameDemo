"""Read embedded glTF buffers and repack into the Unity runtime vertex layout."""
from pathlib import Path
import struct,json,io
import numpy as np
from PIL import Image
base=Path(__file__).resolve().parents[2]
for key in ['mech_hydraulic_jack','mech_coolant_pump','mech_arc_welder','spawn_gate_wall','spawn_hatch_floor']:
 dest=base/'Windows/Assets/Demo/Resources/NightShift/Lobby'/key
 dest.mkdir(exist_ok=True,parents=True)
 raw=(base/'assets/models/props'/(key+'.glb')).read_bytes()
 size=struct.unpack_from('<I',raw,12)[0]
 doc=json.loads(raw[20:20+size]);buf=raw[28+size:]
 def read(i):
  v=doc['bufferViews'][i];a=v.get('byteOffset',0)
  return buf[a:a+v['byteLength']]
 def array(i):
  a=doc['accessors'][i]
  return np.frombuffer(read(a['bufferView']),{5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]).reshape(a['count'],-1).copy()
 for m in doc['materials']:
  p=m['pbrMetallicRoughness']
  for name,t in zip(('Diffuse.jpg','arm.png','nor_gl.png'),(p['baseColorTexture'],p['metallicRoughnessTexture'],m['normalTexture'])):
   im=Image.open(io.BytesIO(read(doc['images'][doc['textures'][t['index']]['source']]['bufferView'])))
   assert im.size==(2048,2048)
   if m==doc['materials'][0]:im.convert('RGB').save(dest/name,quality=98,subsampling=0)
 with (dest/'parts.bytes').open('wb') as f:
  f.write(struct.pack('<i',len(doc['nodes'])))
  for o in doc['nodes']:
   assert not {'matrix','scale','rotation'}.intersection(o)
   x,y,z=o.get('translation',[0,0,0]);pr=doc['meshes'][o['mesh']]['primitives'][0]
   v,n,u=[array(pr['attributes'][k]) for k in ['POSITION','NORMAL','TEXCOORD_0']]
   v[:,2]*=-1;n[:,2]*=-1;u[:,1]=1-u[:,1]
   data=np.c_[v,n,u].astype('<f4')
   idx=array(pr['indices']).reshape(-1,3)[:,::-1].astype('<i4')
   assert np.isfinite(data).all() and idx.max()<len(v)
   f.write(struct.pack('<32s3fii',o['name'].encode(),x,y,-z,len(data),idx.size))
   f.write(data.tobytes());f.write(idx.tobytes())
   print(o['name'],(x,y,-z),len(idx),'triangles')

