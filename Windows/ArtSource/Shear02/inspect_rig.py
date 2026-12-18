from pathlib import Path
import numpy as np
for p in Path(__file__).resolve().parents[2].joinpath('Assets/Demo/Resources/NightShift/Shear02/Bots').glob('*.bytes'):
 if '.bounds.' in p.name:continue
 f=p.open('rb')
 def get(n=1,t='i4'):return np.fromfile(f,t,n)
 def ints():return get(get()[0])
 par=ints();joint=ints();bind=get(16*len(joint),'f4').reshape(-1,4,4).transpose(0,2,1)
 v=get(get()[0]*16,'f4').reshape(-1,16);i=ints()
 dur=get(1,'f4');nf=get()[0]
 pose=get(len(par)*10,'f4').reshape(-1,10)
 def matrix(k):
  if k<0:return np.eye(4)
  x,y,z,w=pose[k,3:7]
  m=np.eye(4);m[:3,:3]=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])*pose[k,7:];m[:3,3]=pose[k,:3]
  return matrix(par[k])@m
 skin=np.stack([matrix(k) for k in joint])@bind
 deform=(skin[v[:,8:12].astype(int)]*v[:,12:,None,None]).sum(1)
 pts=(deform@np.c_[v[:,:3],np.ones(len(v))][:,:,None])[:,:3,0]
 print(p.stem,'rest',np.round(np.percentile(pts,[0,1,50,99,100],axis=0),2))

 p.with_suffix('.bounds.bytes').write_bytes(np.stack([pts.min(0),pts.max(0)]).astype('<f4').tobytes())

 coords=(pts-pts.min(0))/np.ptp(pts,axis=0)
 p.with_suffix('.sensor.bytes').write_bytes(np.round(coords*255).astype('u1').tobytes())
