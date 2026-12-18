import json,struct,base64,io,hashlib
from urllib.parse import unquote
from pathlib import Path
from PIL import Image
lib=Path(__file__).resolve().parents[3]/'assets/models/cc0_library'
def read(p):
 a=p.read_bytes()
 n=struct.unpack_from('<I',a,12)[0]
 return json.loads(a[20:20+n]),a[28+n:]
def pack(p):
 def fetch(u):return base64.b64decode(u.split(',')[1]) if u.startswith('data:') else (p.parent/unquote(u)).read_bytes()
 d=json.loads(p.read_bytes());b,=d['buffers'];data=bytearray(fetch(b.pop('uri')))
 sizes=[]
 for i in d['images']:
  if 'uri' in i:
   z=fetch(i.pop('uri'));data.extend(bytes(-len(data)%4))
   i.update(mimeType='image/png' if z.startswith(b'\x89PNG') else 'image/jpeg',bufferView=len(d['bufferViews']))
   d['bufferViews'].append(dict(buffer=0,byteOffset=len(data),byteLength=len(z)));data.extend(z)
  v=d['bufferViews'][i['bufferView']];a=v.get('byteOffset',0)
  im=Image.open(io.BytesIO(data[a:a+v['byteLength']]));im.load();sizes.append(im.size)
 b['byteLength']=len(data);data.extend(bytes(-len(data)%4))
 j=json.dumps(d,separators=(',',':')).encode();j+=b' '*(-len(j)%4)
 out=p.with_suffix('.glb')
 out.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(j)+len(data),len(j),b'JSON')+j+struct.pack('<I4s',len(data),b'BIN\0')+data)
 assert read(out)==(d,data)
 print(p.stem,sizes,flush=True)
 return dict(file=out.relative_to(lib).as_posix(),sha256=hashlib.sha256(out.read_bytes()).hexdigest(),textures=sizes)
if __name__=='__main__':
 (lib/'packed.json').write_text(json.dumps([pack(p) for p in lib.rglob('*.gltf')],indent=2))
