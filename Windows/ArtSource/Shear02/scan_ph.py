import numpy as np,struct,pathlib
u=pathlib.Path(__file__).resolve().parents[2]/'Assets/Demo/Resources/NightShift/Shear02'
for f in sorted((u/'PH').glob('*.bytes')):
 if f.stem=='Beam':continue
 import io,sys;data=bytearray(f.read_bytes());b=io.BytesIO(data)
 def num():return struct.unpack('<i',b.read(4))[0]
 count=num();nv=bad=flat=opposite=0
 for i in range(count):
  deck=f.stem=='Deck';b.read(4 if deck else 28)
  n=num();cnt=num() if deck else n
  start=b.tell();b.seek(n*36,1);v=np.frombuffer(data,'<f4',n*9,start).reshape(n,9)
  normal=v[:,3:6];uv=v[:,6:8] if deck else v[:,7:9]
  bad+=np.count_nonzero((np.linalg.norm(normal,axis=1)<.5)|~np.isfinite(uv.sum(1)+v[:,:6].sum(1)))
  tri=(np.frombuffer(data,'<i4',cnt,b.tell()) if deck else np.arange(n)).reshape(-1,3)
  if deck:b.seek(cnt*4,1)
  p=v[tri,:3];cross=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])
  if '--repair' in sys.argv:
   missing=np.linalg.norm(normal,axis=1)<.5
   if missing.any():
    acc=np.zeros_like(normal)
    for idx in tri.T:np.add.at(acc,idx,cross)
    lengths=np.linalg.norm(acc,axis=1);acc[lengths==0]=[0,1,0]
    normal[missing]=(acc/np.maximum(np.linalg.norm(acc,axis=1)[:,None],1e-15))[missing]
   flip=(cross*normal[tri].mean(1)).sum(1)<0
   if deck:tri[flip]=tri[flip,::-1]
   else:
    rows=v.view('u4').reshape(-1,3,9)
    rows[flip]=rows[flip,::-1,:]
  opposite+=np.count_nonzero((cross*normal[tri].mean(1)).sum(1)<-1e-7)
  flat+=int(np.any(np.ptp(uv,axis=0)<.000001))
  nv+=n
 assert not b.read()
 if '--repair' in sys.argv:f.write_bytes(data)
 print(f.stem,count,nv,'invalid',bad,'flatUVsets',flat,'opposed',opposite)



