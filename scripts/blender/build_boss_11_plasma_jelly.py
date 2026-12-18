from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import prism
root=prism.start('11')
from prism import *
j=joint('Dome_Cap',root,(0,0,0));bonnet(j,1.02,1.16,H)
q=joint('Orbital_Ring',j,(0,0,0))
for z,m,r in [(0,B,1.17),(-.085,F,1.13),(-.17,A,1.04),(-.234,B,.91)]:drum(q,m,Z*z,Z,r,.051)
for i in range(16):
 n=X*cos(i*pi/8)+Y*sin(i*pi/8)
 disc(q,n*1.13-Z*.06,n,.115,H if i%2 else I)
c=joint('Core_Plasma',j,(0,0,-.34))
p=-Z*.557
shell(c,'Plasma',[(0,0,p.z+.402*sin(t),.398*cos(t),.398*cos(t)) for t in [(i-9)*.166 for i in range(19)]])
for i in range(6):
 cable(c,H if i%2 else I,[p+Z*(t-.5)*.67+(X*cos(t*5+i*1.047)+Y*sin(t*5+i*1.047))*(.19*sin(t*pi)+.041) for t in [k/12 for k in range(13)]],.019)
disc(c,-Z*.916,-Z,.274,H)
for i in range(8):
 a=i*pi/4+pi/8;n=X*cos(a)+Y*sin(a);u=Z.cross(n)
 def pos(t):return n*(.886+.225*sin(5.8*t+i%2*2)*t)+u*.068*sin(7*t)-Z*(.202+(1.71+.26*cos(a*3))*t)
 s='%02d'%(i+1);b=joint('Tentacle_'+s,j,pos(0))
 for k in range(4):
  f=pos(k/4);g=pos((k+1)/4);d=g-f
  if k:b=joint('Hose_'+s+'_'+str(k),b,f)
  shaft(b,N,f-d*.09,g+d*.09,.084,[(0,.91),(.15,1.1),(.46,.91),(.65,1),(.89,.84),(1,.89)])
  for h,m in [(0,B),(.3,A),(.56,S),(.8,A)]:drum(b,m,f+d*h,d,.091,.029)
 drum(b,B,g,d,.103,.084);disc(b,g+d.normalized()*.103,d,.091,H)
 sock(b,'Tentacle_Tip_'+s,g+d.normalized()*.146)
core(j,p,(0,-1.14,.38),(.7,.44,-.18));ports('Weapon',j,(.72,-.67,-.21))
sock(c,'Core_Bottom',-Z*1.04);sock(j,'Dome_Top',Z*1.1)
finish()
