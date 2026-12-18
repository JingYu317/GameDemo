"""Offline BRDF texture baker. Run with numpy + Pillow before Blender."""
from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np
base=Path(__file__).resolve().parents[2]/'tmp/Lobby/maps'
base.mkdir(exist_ok=True,parents=True)
r=np.random.default_rng(1452)
def noise(k):
 return np.asarray(Image.fromarray(r.standard_normal((k,k)).astype('f')).resize((n,n),Image.Resampling.BICUBIC))
def save(name,a):
 Image.fromarray(np.clip(a,0,255).astype('uint8')).save(base/name,quality=95,subsampling=0)
for key,paint,metal,rough in [('Armor',[50,124,109],.57,.36),('Concrete',[154,148,138],.02,.58),('Wall',[165,162,151],.04,.65),('Rubber',[35,36,38],.008,.71),('Wood',[153,107,68],.03,.68),('Light',[242,237,211],.1,.18),('Pane',[205,227,248],.06,.13),('Green',[56,90,74],.46,.51),('Navy',[36,54,79],.73,.401),('Pearl',[178,211,223],.717,.35),('Copper',[183,83,51],.911,.259),('Gold',[227,150,37],.73,.42),('Red',[156,38,23],.69,.45),('Frame',[46,52,61],.85,.43),('Silver',[189,188,181],.92,.23),('Brass',[190,121,55],.92,.25),('Stripe',[230,164,43],.71,.45),('Heat',[255,114,15],.68,.34),('Horn',[245,131,24],.78,.34),('Ice',[54,194,255],.55,.29),('Lava',[80,22,6],.48,.61),('Edge',[155,138,121],.84,.37)]:
 n=2048 if key in ('Armor','Concrete','Wall') else 1024
 y,x=np.mgrid[:n,:n].astype('f')/n
 f=noise(16); g=noise(80); p=noise(n); grit=noise(n//3)
 mark=Image.new('L',(n,n));pen=ImageDraw.Draw(mark)
 for _ in range(n//2):
  u,v=r.integers(n,size=2);pen.line((u,v,u+r.normal()*n*.021,v+r.normal()*n*.033),int(r.integers(30,210)),1)
 scratch=np.asarray(mark)/255.
 wear=np.clip((grit*.29+f*.44+.61*g+.22*p-1.41)*2+scratch,0,1)
 grain=f*7+g*4+grit*5+p*3
 col=np.float32(paint)+grain[:,:,None]
 if key in ('Crystal','Veins'):
  a=x*4+f*.036;b=y*4+g*.007
  dist=np.stack([np.hypot(a-u,b-v) for u,v in r.uniform(-.25,4.25,(35,2))])
  n1,n2=np.partition(dist,1,axis=0)[:2]
  grain+=np.exp(-abs(n2-n1)*85)*83
  col=np.float32(paint)+grain[:,:,None]+np.argmin(dist,axis=0)[:,:,None]*.764-14
  wear*=.12
 if key in ['16','23']:
  pits=np.clip((f+.53*g+.36*grit-1.16)*3,0,1)
  col=col*(1-pits[:,:,None])+pits[:,:,None]*np.float32([88,55,24]);rough=rough+.23*pits
 if key in ['Concrete','Wall','Rubber','Wood']:
  wear*=.045
  if key=='Wood':col+=np.sin(760*y+f*2)[:,:,None]*10
  if key=='Concrete':
   oil=np.clip((noise(6)+.36*f+.16*g-1.46)*2,0,1)
   track=np.clip((.034-abs(abs((x+.037*y*y)%1-.5)-.157))*90,0,1)*np.clip(noise(7)+.44*g+.6,0,1)*(.67+.33*np.sin(386*y))
   col*=(1-.39*oil-.21*track)[:,:,None];rough=rough-.36*oil-.056*track
 if key=='Stripe':col=np.where(((x+y*.67)*6%1<.5)[:,:,None],col,32+grain[:,:,None])
 if key=='Edge':col=np.where((f+grit*.42>1.44)[:,:,None],np.float32([100,78,61])+grain[:,:,None],col)
 if key=='Heat':
  # Hexagonal facets with amber lens edges, repeated in metre-scale UVs
  u=x*57;v=y*57
  dist=np.minimum(np.hypot((u%1)-.5,v%1.732-.866),np.hypot((u+.5)%1-.5,(v+.866)%1.732-.866))
  intensity=np.clip((.52-dist)*11,.13,1)
  col=np.stack([148*intensity+43,58*intensity**2+6,7+6*intensity],2)+grain[:,:,None]*.46
 if key in ['Brass','Silver']:col+=r.normal(0,9,(n,1,1))
 if key in ['Heat','Ice','Horn']:
  t=np.clip((1-y)*1.2-.1,0,1) if key=='Horn' else .7+g*.07
  if key=='Horn':col=np.stack([35+225*t**.74,10+147*t**1.8,3+26*t**4],2)+grain[:,:,None]*.45
  wear*=.03
 if key=='Lava':
  a=x*7+noise(20)*.15+grit*.018;b=y*7+noise(17)*.14+grit*.025
  d1=np.ones_like(f)*100;d2=d1.copy()
  for i in range(-1,2):
   for j in range(-1,2):
    u=np.floor(a)+i;v=np.floor(b)+j
    dist=np.hypot(a-u-.5-.38*np.sin(u*37+v*15),b-v-.5-.4*np.cos(v*47-u*23))
    d2=np.minimum(d2,np.maximum(d1,dist));d1=np.minimum(d1,dist)
  c=np.exp(-abs(d2-d1)*17)
  col=np.stack([35+195*c+grain,5+87*c*c,2+15*c],2);wear*=.03
 cavity=np.clip(-f*.51-grit*.2-.42,0,.76)
 col*=1-cavity[:,:,None]*.39
 col=col*(1-wear[:,:,None])+wear[:,:,None]*np.float32([204,194,171])
 save(key+'D.jpg',col)
 roughmap=np.clip(rough+.023*g+.017*grit+.019*f-.054*wear,rough-.055,rough+.055)
 save(key+'M.png',np.stack([np.clip(.94+.036*f-.08*wear,.57,1),roughmap,metal+x*0],2)*255)
 if key=="Crystal":save(key+"M.png",np.stack([np.ones_like(x),np.clip(roughmap,.105,.175),metal+x*0],2)*255)
 h=.043*grit+.12*g+wear*.38+.019*p
 dy,dx=np.gradient(h)
 save(key+'N.png',np.stack([.5-dx,.5+dy,np.ones_like(g)],2)*255)
 print(key,flush=True)
