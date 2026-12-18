from pathlib import Path
import numpy as np, shutil
from PIL import Image,ImageDraw,ImageFilter,ImageFont
base=Path(__file__).resolve().parents[1]
out=base/'assets/textures/vfx'
dest=base/'Windows/Assets/Demo/Resources/NightShift/Flux'
docs=base/'Docs/Flux'
for d in out,dest,docs:d.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(82)
N=512
v,u=(np.indices((N,N))+.5)/N
x,y=u*2-1,v*2-1
r=np.hypot(x,y)
clip=lambda a:np.clip(a,0,1)
def smooth(t):
 t=clip(t);return t*t*(3-2*t)
def noise(n):
 g=rng.normal(size=(n,n))
 def interp(a,b,t):return a+(b-a)*smooth(t%1)
 i,j=(u*n).astype(int),(v*n).astype(int)
 def row(j):return interp(g[j,i],g[j,(i+1)%n],u*n)
 return interp(row(j),row((j+1)%n),v*n)
def fbm():
 z=sum(noise(4<<i)*.61**i for i in range(7))
 return clip(.5+.17*(z-z.mean())/z.std())
def normal(h,s):
 a,b=[(np.roll(h,-1,i)-np.roll(h,1,i))*s for i in [1,0]]
 t=.5/np.sqrt(1+a*a+b*b)
 return .5-a*t,.5+b*t,.5+t
images=[]
def save(name,*layers):
 a=np.stack(layers,-1) if len(layers)>1 else layers[0]
 im=Image.fromarray((clip(a)*255+.5).astype('uint8'))
 path=out/('vfx_'+name+'.png');im.save(path)
 with Image.open(path) as check:
  assert check.size==(512,512);check.load()
 if len(layers)==4:
  assert max(np.max(a[[0,-1],:,-1]),np.max(a[:,[0,-1],-1]))<.004
 if name=='noise_fbm':
  assert np.abs(a[0]-a[-1]).mean()<.02 and np.abs(a[:,0]-a[:,-1]).mean()<.02
 shutil.copyfile(path,dest/path.name)
 images.append((name,im))
f,g,h=fbm(),fbm(),fbm()
save('noise_fbm',f,g,h)
one=np.ones_like(x)
m=smooth((.83-r+.36*(f-.5)+.08*np.sin(x*9+y*3))/.15)*smooth((.99-r)/.09)
save('puddle_mask',m,m,m,m)
ripples=.05*np.sin(134*np.hypot(x+.25,y-.12)+g*4)+.034*np.sin(104*np.hypot(x-.4,y+.35)+f*3)
save('puddle_normal',*normal(ripples+g*.52,4.5))
edge=smooth((1-abs(x))/.16)*smooth((1-abs(y))/.12)
flow=np.asarray(Image.fromarray(f.astype('float32')).resize((2400,N),Image.Resampling.BICUBIC))[:,540:1052]
z=y+.06*np.sin(x*6)+.13*(flow-.5)
s=abs(z)
trail=(np.exp(-s*22)+np.exp(-s*4)*(.45+.4*np.sin(z*79+flow*15)**6)*clip(flow*2))*edge*smooth(u/.52)
save('slash_trail',trail,trail,trail,trail)
beam=np.exp(-abs(y)*9)*.45+np.exp(-(y/.041)**2)
beam*=edge
save('arc_beam',beam,beam,beam,beam)
xx=(u*2)%1*2-1;yy=(v*2)%1*2-1
d=np.hypot(xx,yy)
p=clip(1-d+(.6*f+.4*h-.5)*.74)*smooth((.99-d)/.29)
cloud=clip(.49+.3*f-yy*.23-4*np.gradient(p,axis=0))
save('smoke_puff',cloud,cloud,cloud,smooth(p*1.6))
q=clip(1-x*x);streak=np.exp(-np.abs(y)/(.015+.095*q))*q**1.35*edge
save('spark_streak',streak,streak,streak,streak)
cr=Image.new('L',(1024,1024));draw=ImageDraw.Draw(cr)
def fissure(pos,ang,n,w):
 for i in range(n):
  ang+=rng.uniform(-.45,.45)
  b=pos+np.array([np.cos(ang),np.sin(ang)])*rng.uniform(6,24)
  draw.line([tuple(pos),tuple(b)],255,max(2,int(w*(1-i/n))))
  if w>5 and rng.random()<.24:fissure(b,ang+rng.choice([-1,1])*.84,8,w*.44)
  pos=b
for a in np.arange(0,6.24,.42):fissure(np.array([512,512]),a,rng.integers(17,35),rng.uniform(7,20))
c=np.asarray(cr.resize((512,512),Image.Resampling.LANCZOS).filter(ImageFilter.GaussianBlur(.68)))/255
pit=smooth((.46-r+.33*(h-.5))/.31)
dust=rng.normal(0,.076,r.shape)
depth=clip(c+pit*.7+(g-.5)*.18+dust*.3)
albedo=clip(.52-.43*depth+dust+.22*(f-.5))
save('crack_decal_albedo',albedo,albedo*.962,albedo*.93)
save('crack_decal_normal',*normal(-depth+g*.28+dust*.22,2.1))
save('crack_decal_alpha',clip(c*1.5+pit*.91+clip(.78-r)*f*1.1)*smooth((.99-r)/.22))
sheet=Image.new('RGB',(1500,694),'#111820');draw=ImageDraw.Draw(sheet)
font=ImageFont.truetype('C:/Windows/Fonts/consola.ttf',19)
for i,(name,im) in enumerate(images):
 a,b=300*(i%5)+10,345*(i//5)+10
 im=im.resize((280,280),Image.Resampling.LANCZOS)
 sheet.paste(im,(a,b),im.getchannel('A') if im.mode=='RGBA' else None)
 draw.text((a+6,b+293),name,font=font,fill='#eeddbf')
sheet.save(docs/'maps.png')
print(len(images),'maps verified')

