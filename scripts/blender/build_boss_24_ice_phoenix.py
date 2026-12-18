from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import prism
root=prism.start('24')
from prism import *
def plume(j,p,q,w,m=K,mir=False):
 p,q=V(p),V(q);d=q-p;u=Y.cross(d).normalized();v=d.normalized().cross(u)
 def pt(t,a,b):return p+d*t+u*w*a+v*w*b-Y*w*.54*sin(t*pi)
 loft(j,m,[[pt(t,a*k,b*k) for a,b in [(-1,0),(-.28,.32),(.28,.29),(1,0),(.07,-.42)]] for t,k in [(0,.25),(.28,.81),(.61,1),(.786,.566),(1,.053)]],.0015,mir)
 path(j,Pale if m!=K else I,[pt(t,0,-.04) for t in [0,.26,.52,.8]],[w*.141,w*.108,w*.065,w*.012],mir)
j=joint('Torso_Cryo',root,(0,0,0))
shell(j,N,[(0,.165,-.55,.2,.2),(0,0,-.123,.381,.334),(0,-.04,.19,.435,.355),(0,-.068,.373,.245,.169)])
for k in range(3):
 plume(j,(.28,-.162,.279-k*.153),(.037,-.35,-.173-k*.154),.146,A if k!=1 else Pale,True)
disc(j,(0,-.387,.04),-Y,.163,I)
h=joint('Neck_Head',j,(0,-.076,.32))
path(h,F,[(0,-.07,.264),(0,-.034,.568),(0,-.239,.884)],[.214,.148,.174])
for i in range(4):
 drum(h,A,(0,-.089-i*.032,.369+.132*i),Z,.201-.013*i,.061)
 plume(h,(.114,-.055,.35+i*.119),(.226,.279,.48+i*.131),.069,K,True)
hull(h,A,[(0,-.596,.83,.074,.05),(0,-.396,.915,.215,.154),(0,-.201,.973,.194,.186),(0,-.016,.946,.121,.124)])
path(h,Pale,[(0,-.45,.892),(0,-.642,.807),(0,-.687,.703)],[.114,.062,.005])
eye(h,(.139,-.451,.943),.058,I,True,(.76,-.55,.09))
for i in range(3):plume(h,(.054,-.234,1.02),(.068+i*.136,.252,1.644-i*.176),.098,K,True)
a=V((.349,0,.174));b=V((.956,.025,.609));c=V((1.12,.031,.999))
q=pair('Wing',j,a)
for p,t in [(a,b),(b,c)]:
 armor(q,A,p,t,.122,.139);piston(q,p-Z*.113,t-Z*.103,.044);disc(q,p-Y*.126,-Y,.159)
disc(q,c,-Y,.132)
for k in range(3):
 for i in range(10):
  t=i/9;p=a.lerp(c,.08+.885*t)+Y*(.135-k*.107)
  d=V((.832+.51*t,.352,-.548+t*1.324))
  plume(q,p,p+d*(1-.296*k),.112-.014*k,K if k!=2 else A)
ports('Wing_Blade','Wing_',(2.44,.475,1.91));ports('Weapon','Wing_',(2.44,.475,1.91))
q=pair('Talon',j,(.215,.058,-.289))
axle(q,(.236,.054,-.362),.177,.117)
armor(q,A,(.253,.048,-.404),(.353,-.124,-.868),.131,.132,.52)
for i in [-1,0,1]:path(q,S,[(.353,-.124,-.849),(.36+.124*i,-.324,-.912),(.364+.159*i,-.386,-1.071),(.364+.16*i,-.33,-1.131)],[.072,.059,.039,.004])
q=joint('Tail_Plumage',j,(0,.166,-.383))
for i in range(5):
 for k in range(2):
  plume(q,(.064*i,.193-.179*k,-.382),(.186*i,.84+.126*k,-2.536+.212*i+.56*k),.171-.041*k,K if not k else A,i>0)
core(j,(0,-.322,0),(0,-.442,.935),(.22,.206,-.33));sock(h,'Beak_Frost',(0,-.69,.709));sock(j,'Chest_Core',(0,-.452,.04))
finish()
