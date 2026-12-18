from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import arthro
root=arthro.start('12')
from arthro import *
j=joint('Base_Tracks',root,(0,0,.392))
tracks(j,.641,.951,.262,.229)
hull(j,F,[(0,-1.314,.468,.416,.227),(0,-.726,.441,.62,.285),(0,1.176,.426,.574,.267)])
hull(j,A,[(0,-1.309,.528,.382,.157),(0,-.834,.677,.757,.178),(0,1.276,.674,.715,.136)])
h=joint('Head_Neck',j,(0,-.889,.638))
a=V((0,-.853,.593));b=V((0,-1.818,1.225))
for k in range(6):
 c=a.lerp(b,k*.158)
 drum(h,B if k%2 else F,c,b-a,.364-k*.012,.15)
piston(h,a+X*.32,b+X*.279,.063,True)
hull(h,A,[(0,-2.265,1.128,.281,.189),(0,-1.964,1.203,.395,.303),(0,-1.597,1.232,.323,.226)])
axle(h,(.337,-1.89,1.231),.139,.099,True,B)
vent(h,(0,-2.279,1.128),.219,.123,5,F)
sensors(h,(.171,-1.923,1.439),(.308,-2.172,1.852),.111,E)
sock(h,'Mouth_Steam',(0,-2.361,1.107));ports('Weapon',h,(.161,-2.361,1.121))
p=V((0,.473,1.446));bo=joint('Boiler_Shell',j,(0,.449,.68))
shaft(bo,A,p-X*.747,p+X*.747,.919,[(0,.457),(.06,.749),(.169,.92),(.361,.993),(.5,1),(.639,.993),(.831,.92),(.94,.749),(1,.457)])
tube(bo,B,p-X*.071,p+X*.071,.931,n=64)
for i in range(28):
 n=Y*cos(i*pi/14)+Z*sin(i*pi/14)
 tube(bo,W,p+n*.926,p+n*.954,.034,.026,b=.002)
# raised cast seam, flanged inspection doors and helix
ring(bo,B,p+X*.566,X,.753,.048,True)
ring(bo,F,p+X*.739,X,.445,.054,True)
pts=[]
for i in range(138):
 a=i*.064;r=.787-i*.00376
 x=.568+.216*min(1,(.798-r)/.394)
 pts.append(p+X*x+(Y*cos(a)+Z*sin(a))*r)
path(bo,B,pts,[.043]*len(pts),True)
for i in range(16):
 n=Y*cos(i*pi/8)+Z*sin(i*pi/8)
 q=p+X*.563+n*.751
 tube(bo,W,q,q+X*.066,.026,b=.003,mir=True)
drum(bo,B,p+X*.749,X,.4,.089,True)
ring(bo,C,p+X*.828,X,.317,.039,True)
tube(bo,E,p+X*.842,p+X*.854,.243,mir=True)
for i in range(-2,3):
 q=p+X*.886+Y*i*.093
 rib(bo,F,q-Z*.254,q+Z*.254,.029,True)
ring(bo,F,p+X*.892,X,.249,.027,True)
sock(bo,'Firebox_Side',p+X*.898);sock(bo,'Core',p+X*.897)
for k,x in enumerate([.291,-.291]):
 t=V((x,.885,2.829-.084*k))
 stack(bo,(x,.742,1.993),t,.11)
 sock(bo,'Chimney_'+'LR'[k],t);sock(bo,'Exhaust_0'+str(k+1),t)
cable(bo,B,[(.413,-.196,1.778),(.607,-.442,1.603),(.66,-.524,1.016),(.546,-.778,.737)],.064,True)
cable(bo,F,[(.496,.947,1.403),(.714,1.164,1.038),(.483,1.492,.9),(.414,1.12,.715)],.054,True)
# dial with scale and pointer
d=V((.546,-.079,1.997))
drum(bo,B,d,X,.157,.1,True);tube(bo,S,d+X*.099,d+X*.113,.119,mir=True)
for i in range(11):
 n=Z*cos((i-5)*.427)+Y*sin((i-5)*.427)
 rib(bo,F,d+X*.118+n*.082,d+X*.118+n*.112,.006,True)
rib(bo,R,d+X*.121,d+X*.121+Z*.079-Y*.045,.009,True)
q=V((0,-.049,2.42))
v=joint('Valve_Wheel',bo,q)
tube(v,B,q-Z*.31,q+Z*.031,.053)
ring(v,R,q,Z,.179,.024)
for i in range(3):rib(v,R,q,q+(X*cos(i*pi*2/3)+Y*sin(i*pi*2/3))*.179,.012)
for z in [.297,.437,.576]:
 rib(j,A,(.892,-.611,z),(.892,.633,z),.077,True)
for y in (-.51,.45):
 for k in range(4):rib(j,F,(.977,y+k*.062,.272),(.977,y+k*.062,.59),.014,True)
finish()
