from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import zenith
root=zenith.start('27')
from zenith import *
j=joint('Core_Orb',root,O);globe(j,.516,B)
q=joint('Orbital_Ring',j,Y*.828)
for m,r,h in [(B,1.198,.026),(I,1.219,.008),(F,1.166,.012)]:ring(q,m,piv[q],Y,r,h)
for i in range(6):
 a=i*pi/3;v=X*cos(a)+Z*sin(a);c=piv[q]+v*1.198;s='%02d'%(i+1)
 b=joint('Orbital_Ball_'+s,q,c)
 shell(b,'Veins',[(c.x,c.y,c.z+.139*sin(t),.139*cos(t),.139*cos(t)) for t in [(k-7)*.218 for k in range(15)]])
 ring(b,B,c,v,.149,.023)
 disc(b,c-Y*.106,-Y,.087,H)
 drum(b,H,c,v,.079,.071)
 sock(b,'Orbital_'+s,c-Y*.149)
for upper in [True,False]:
 a=V((.418,.032,.26 if upper else -.191));name='Wing_Upper' if upper else 'Wing_Lower'
 w=pair(name,j,a);disc(w,a,-Y,.126,H)
 def pt(t,f):
  return a+V(((1.174 if upper else .953)*t,.215*t*t,(.837*t if upper else -.523*t)+(.43 if upper else .26)*sin(t*pi)*f))
 loft(w,'Veins',[[pt(t,k)+Y*y for k,y in [(-1,0),(0,-.035),(1,0),(0,.035)]] for t in [.01,.15,.38,.55,.78,.941,.985]],.001)
 for k in [-1,0,1]:
  path(w,A,[pt(t,k) for t in [.0,.18,.37,.55,.76,.91,1]],[.061,.048,.033,.029,.023,.015,.005])
  cable(w,H,[pt(t,k)-Y*.042 for t in (.143,.316,.438,.71,.896)],.01)
 for k in [1,-1]:
  for t in [.19,.442,.62]:
   cable(w,H,[pt(t,0)-Y*.043,pt(t+.155,k*.272)-Y*.038,pt(t+.086,k*.496)-Y*.031,pt(t+.209,k*.931)-Y*.02],.009)
 if upper:ports('Wing_Arc',name+'_',pt(.99,0))
for i in range(3):
 p=V((.119*i,0,-.453));cable(j,B if i==1 else F,[p,p+V((.081,0,-.29)),p+V((-.05,.038,-.567)),p+V((.062,.077,-.913+i*.117))],.027,i>0)
cable(j,B,[(.141,0,.475),(.233,0,.777),(.37,0,.955)],.02,True)
drum(j,H,(.37,0,.955),Z,.031,.054,True)
core(j,O,-Y*.674,(.192,0,-.477));ports('Weapon','Wing_Upper_',(.57,0,.354));sock(j,'Eye_Beam',-Y*.681)
finish()
