from pathlib import Path
import numpy as np
from PIL import Image
rng=np.random.default_rng(118)
p=Path(__file__).resolve().parents[2]/'tmp/Lobby/maps'
def noise(n,k):
 f=Image.fromarray(np.pad(rng.normal(size=(k,k)).astype('f'),2,mode='wrap'))
 return np.asarray(f.resize((n,n),Image.Resampling.BICUBIC,box=(2,2,k+2,k+2)))
def put(name,data):
 Image.fromarray(data.clip(0,255).astype('uint8')).save(p/name,quality=97,subsampling=0)
n=4096
cloud=noise(n,8)*.6+noise(n,21)*.35
grit=noise(n,92)*.46+noise(n,268)*.39+noise(n,920)*.28
sand=rng.normal(size=(n,n)).astype('f')
pit=np.clip((-sand-1.76)*2,0,1)
water=np.clip((noise(n,5)+.35*cloud+.19*grit+.035*sand-.62)*1.9,0,1)
stain=np.clip((noise(n,11)+.44*grit+.1*sand-1.41)*3,0,1)
albedo=cloud*7+grit*9+sand*5-18*water-25*stain-19*pit
put('ConcreteD.jpg',np.stack([albedo+k for k in [135,132,126]],2))
rough=(.636+.056*grit+.045*sand-.42*water-.129*stain).clip(.108,.89)
put('ConcreteM.png',np.stack([255-pit*46,rough*255,3+pit],2))
h=grit*.147+sand*.038-pit*.136
deriv=lambda k:127.5+127.5*(np.roll(h,1,k)-np.roll(h,-1,k))
put('ConcreteN.png',np.stack([deriv(1),255-deriv(0),np.full_like(h,254)],2))
print('4096 roughness',rough.min(),rough.max())
