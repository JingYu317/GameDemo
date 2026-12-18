from PIL import Image,ImageDraw,ImageFont
import numpy as np
from pathlib import Path
s=Path(__file__).parent
coat=s.parents[1]/'Assets/Demo/Resources/NightShift/Shear02/Coat'
N=2048
def sample(k):return np.array(Image.open(coat/(k+'.jpg')).convert("RGB").resize((N,N)),dtype=np.float32)
g=sample('Diffuse').mean(2);g=(g-g.mean())/g.std()
rough=sample('arm');n=sample('nor_gl')
rng=np.random.default_rng(22)
scr=Image.new('L',(N,N));dr=ImageDraw.Draw(scr)
for j in range(2600):
 x,y=rng.integers(0,N,2);dx,dy=rng.normal(0,22,2);dr.line((x,y,x+dx,y+dy),int(rng.integers(15,130)),width=1)
scratch=np.asarray(scr)/255
for k,(color,metal,r) in enumerate([((51,83,126),.65,.45),((44,49,58),.85,.4),((193,198,204),.95,.15),((255,55,2),.3,.24)]):
 d=np.array(color)*(1+(.176 if k!=2 else .035)*g[:,:,None])
 if k==2:d+=rng.normal(0,9,(N,1,1))
 if k==0:
  d[:512]=[146,83,47]*(1+.22*g[:512,:,None])
  for x in range(0,1024,128):
   for j in range(128):d[512:1024,x+j]=np.where(((np.arange(512)*.57+j)%128<63)[:,None],[226,164,49],[29,32,40])
  d[512:1024,1024:]=[48,74,106]
 d+=scratch[:,:,None]*155
 if k==0:d[g>2.23]=[164,123,88]
 img=Image.fromarray(d.clip(0,255).astype('uint8'))
 if k==0:
  ImageDraw.Draw(img).text((1536,750),'S-02',font=ImageFont.truetype(str(s.parent/'Shear02/Stencil.ttf'),364),anchor='mm',fill=(245,215,165))
 img.save(s/f'{k}D.jpg',quality=96)
 arm=rough.copy();arm[:,:,0]=np.maximum(arm[:,:,0],186);arm[:,:,1]=np.clip(r*255+g*10-scratch*31,5,245);arm[:,:,2]=metal*255
 Image.fromarray(arm.astype('uint8')).save(s/f'{k}M.png',compress_level=2)
 Image.fromarray((n*.5+np.array([64,64,127])).astype('uint8')).save(s/f'{k}N.png',compress_level=2)

