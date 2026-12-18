from pathlib import Path
import numpy as np,struct,io,json,re,hashlib,csv
from PIL import Image,ImageFont,ImageDraw
r=Path(__file__).resolve().parents[2]; out=r/'Docs/Zenith'
names=dict(re.findall(r'\*\*(\d\d) ([^*]+)\*\*',(r/'refs/boss_turnarounds/boss_specs.md').read_text('utf8')))
names['02']='断钢螳螂'
logs=(out/'Game/levels.txt').read_text('utf-8-sig')
seen={i:(root,int(n)) for i,root,n in re.findall(r'ASSET (\d\d) (\w+) (\d+)',logs)}
files=sorted((r/'assets/models').rglob('boss_*.glb'),key=lambda f:f.name)
assert len(files)==len(seen)==30
rows=[];gaps=[]
for index,file in enumerate(files,1):
 i=file.name[5:7];assert int(i)==index
 raw=file.read_bytes();assert raw[:4]==b'glTF' and len(raw)==struct.unpack_from('<I',raw,8)[0]
 n=struct.unpack_from('<I',raw,12)[0];d=json.loads(raw[20:20+n]);buf=raw[28+n:]
 assert len(d['buffers'])==1 and 'uri' not in d['buffers'][0]
 def view(k):
  o=d['bufferViews'][k];a=o.get('byteOffset',0);return buf[a:a+o['byteLength']]
 for img in d['images']:
  assert 'uri' not in img
  im=Image.open(io.BytesIO(view(img['bufferView'])));im.load()
 for mat in d['materials']:
  p=mat['pbrMetallicRoughness']
  for tex in [p['baseColorTexture'],p['metallicRoughnessTexture'],mat['normalTexture']]:
   assert d['textures'][tex['index']]['source']<len(d['images'])
  if 'emissiveTexture' in mat:assert d['textures'][mat['emissiveTexture']['index']]['source']<len(d['images'])
 tris=0;bands={}
 for m in d['meshes']:
  for pr in m['primitives']:
   assert {'NORMAL','TEXCOORD_0','POSITION','TANGENT'}<=pr['attributes'].keys()
   assert pr['material']<len(d['materials'])
   tris+=d['accessors'][pr['indices']]['count']//3
 assert seen[i]==('Boss_S02' if i=='02' else 'Root_Boss',tris)
 if i in ('25','30'):
  def arr(k):
   q=d['accessors'][k]
   return np.frombuffer(view(q['bufferView']),{5123:'<u2',5125:'<u4',5126:'<f4'}[q['componentType']],offset=q.get('byteOffset',0))
  for node in d['nodes']:
   if 'mesh' not in node:continue
   tag=node['name'][5:]
   if tag not in ['Core_Sphere','Gimbal_Inner','Gimbal_Outer','Halo_Ring']:continue
   lo=10;hi=0
   for pr in d['meshes'][node['mesh']]['primitives']:
    v=arr(pr['attributes']['POSITION']).reshape(-1,3).astype(float)
    if tag=='Halo_Ring':v[:,1]+=2.287
    faces=v[arr(pr['indices']).reshape(-1,3)]
    # every triangle lies beyond its minimum projection on the centroid direction
    u=faces.mean(axis=1);u/=np.linalg.norm(u,axis=1)[:,None]
    lo=min(lo,np.einsum('ijk,ik->ij',faces,u).min())
    hi=max(hi,np.linalg.norm(v,axis=1).max())
   bands[tag]=(lo,hi)
  order=['Core_Sphere','Gimbal_Inner','Gimbal_Outer']+(['Halo_Ring'] if i=='30' else [])
  for a,b in zip(order,order[1:]):
   gap=bands[b][0]-bands[a][1]
   print(i,a,b,gap,flush=True)
   assert gap>0
   gaps.append(f'{i}  {a} → {b}   ≥ {int(gap*1000)} mm')
 rows.append([i,names[i],tris,len(d['materials']),len(d['images']),seen[i][1],seen[i][0],file.relative_to(r).as_posix(),hashlib.sha256(raw).hexdigest()])
with (out/'inventory.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.writer(f);w.writerow(['关卡','首领','GLB三角面','材质','内嵌贴图','实机三角面','运行根节点','模型路径','SHA256']);w.writerows(rows)
(out/'clearance.txt').write_text('同心旋转件径向净距下界，使用 GLB 三角形在质心方向的最小投影减去内侧网格最大顶点半径。\n'+'\n'.join(gaps),encoding='utf-8-sig')
print('TOTAL',sum(k[2] for k in rows),sum(k[4] for k in rows))
board=Image.new('RGB',(2160,3040),'#101922');pen=ImageDraw.Draw(board)
def label(x,y,s,sz=34,color='#dbe7e8',bold=False):
 font=ImageFont.truetype('C:/Windows/Fonts/msyh'+('bd' if bold else '')+'.ttc',sz)
 pen.text((x,y),str(s),fill=color,font=font,anchor='lm')
gold='#ffbe56';cyan='#57e2c4'
label(90,108,'失控车间    /    首领资产总检',67,gold,True)
label(1660,108,'30 / 30    通过',46,cyan,True)
label(92,211,f"Windows 战斗加载器实测    ·    {sum(k[4] for k in rows)} 张内嵌纹理解码成功    ·    30 组 GLB 与运行时面数一致",36)
xs=[98,243,642,978,1289,1533,1793]
for x,s in zip(xs,['关卡','首领','GLB 三角面','实机三角面','材质','内嵌图','加载核验']):label(x,331,s,36,gold,True)
for ix,row in enumerate(rows):
 i,name,n,m,t,rt=row[:6];y=420+ix*79
 if ix%2==0:pen.rectangle((72,y-38,2080,y+38),fill='#1a2935')
 for col,(x,s) in enumerate(zip(xs,[i,name,f'{n:,}',f'{rt:,}',m,t,'通过'])):
  label(x,y,s,35,cyan if col==6 else gold if col==0 and i in ['25','27','28','30'] else '#dbe7e8')
label(96,2854,'检查范围    /    战斗首领入口、运行时网格、材质引用、GLB 内嵌底色、法线与金属粗糙度贴图。',32)
label(96,2928,'02 沿用 Boss_S02 专用加载器。金色编号为第六批。各文件路径与 SHA-256 见 inventory.csv。',30,'#90b2c1')
board.save(out/'inventory.png')
