from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageColor
import math
dest=Path(__file__).resolve().parents[2]/'Windows/Assets/Demo/Resources/NightShift/UI'
S=3
Y,X=np.ogrid[:520*S,:360*S]
x,y=X/S,Y/S
rng=np.random.default_rng(42)
def rgb(c):return np.array(ImageColor.getrgb('#'+c),float)
def tint(v):return (*np.clip(v,0,255).astype(int),255)
def pts(p):return [(round(a*S),round(b*S)) for a,b in p]
def poly(p,c):d.polygon(pts(p),tint(c))
def line(p,c,w=1):d.line(pts(p),tint(c),round(w*S),joint='curve')
def rim(p,c,w=1):line(p+[p[0]],c,w)
def ring(a,b,r,n=6,ang=0):return [(a+r*math.sin(ang+i*math.tau/n),b-r*math.cos(ang+i*math.tau/n)) for i in range(n)]
def cut(l,t,r,b,k):return [(l+k,t),(r-k,t),(r,t+k),(r,b-k),(r-k,b),(l+k,b),(l,b-k),(l,t+k)]
black=rgb('070C11')
for name,base,hot in [('Tactical','141D22','4FD1C5'),('Gold','221910','F59E0B'),('Rare','161E29','60A5FA')]:
 B,H=rgb(base),rgb(hot)
 M=H*.42+55
 L=H*.64+88
 im=Image.new('RGBA',(360*S,520*S));d=ImageDraw.Draw(im)
 for i,col in enumerate([black,M,H*.29,black,L,H*.36,B]):
  p=cut(3+i*1.25,13+i*1.25,357-i*1.25,512-i*1.25,33-i*.8)
  poly(p,col)
 rim(cut(19,29,341,496,24),H*.37)
 for a in range(-4,5):
  for b in range(-3,4):
   cx=180+31.18*a;cy=150+36*b+18*(a%2)
   rim(ring(cx,cy,18),B+H*.08)
 for side in (1,-1):
  def sidepts(p):return [(180+(a-180)*side,b) for a,b in p]
  for inv in (1,-1):
   def corner(p):return sidepts([(a,b if inv==1 else 525-b) for a,b in p])
   p=corner([(13,91),(13,50),(40,23),(71,23),(71,29),(40,91)])
   poly(p,B+10);rim(p,black,2);line(p[1:4],M)
   for i in range(5):
    a=79+i*10
    poly(corner([(a,27),(a+6,27),(a+12,34),(a+6,34)]),H*(.52 if name=='Gold' else .24))
   for r,c,n in [(8,black,24),(6,M,6),(5,H*.21,6),(3,black,6)]:
    poly(corner(ring(36,47,r,n)),c)
   line(corner([(31,44),(36,41),(41,44)]),L,.8)
  p=sidepts([(6,112),(16,122),(16,360),(6,370)])
  poly(p,black);rim(p,M)
  for j in range(12):
   t=145+j*8
   line(sidepts([(8,t),(14,t+4)]),M*.7,2)
  line(sidepts([(10,264),(10,347)]),H,3)
  line(sidepts([(10,279),(10,332)]),L,1)
 for cy,w,h in [(16,56,14),(507,53,10)]:
  p=[(180-w,cy),(180-w+16,cy-h),(180+w-16,cy-h),(180+w,cy),(180+w-16,cy+h),(180-w+16,cy+h)]
  poly(p,black);rim(p,black,5);rim(p,M,3);line(p[:4],L,1)
  if cy>500:poly([(141,504),(219,504),(211,511),(180,518),(149,511)],H*.74)
 for s in (-1,1):
  line([(180+s*32,7),(180+s*44,16),(180+s*32,25)],H,1.6)
 rim(ring(180,16,10,4),L,1.6);poly(ring(180,16,6,4),H)
 for r,c in [(105,H*.34),(103,B),(96,L),(93,black),(88,M),(87,black)]:poly(ring(180,151,r),c)
 for j in range(6):
  a=math.tau*j/6+math.pi/6
  poly([(180+r*math.sin(a+t),151-r*math.cos(a+t)) for r,t in [(86,-.15),(92,-.09),(92,.09),(86,.15)]],H*.82)
 f=np.asarray(im).copy()
 halo=np.exp(-((x-180)**2+(y-151)**2)/10500)*.29+np.exp(-((x-180)**2+(y-16)**2)/200)*.54
 halo+=np.exp(-((np.abs(x-180)-168)**2/72+(y-305)**2/1000))*.58
 halo+=np.exp(-((x-180)**2/2200+(y-507)**2/110))*.52
 sheen=np.maximum(0,(f[:,:,0]*.4+f[:,:,1]*.6)-50)/150
 noise=rng.normal(size=y.shape)*2+rng.normal(size=halo.shape)
 for i in range(3):
  f[:,:,i]=np.clip(f[:,:,i]+halo*H[i]+(1-y/520)*10+noise*(1+sheen*2)+sheen*65*np.sin((x+y*.45)/30),0,255)
 Image.fromarray(f).save(dest/('Module'+name+'.png'))

