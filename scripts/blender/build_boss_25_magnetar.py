from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import zenith
root=zenith.start('25')
from zenith import *
j=joint('Core_Sphere',root,O);globe(j,.719,B)
q=gyros(j,False)
for i in range(6):
 a=pi*i/3;v=unit(.72 if i%2==0 else -.72,a)
 p=v*.719
 eye(j,p,.084,H,v=v)
 sock(j,'Emitter_%02d'%(i+1),p+v*.113)
for sign,s in [(1,'Top'),(-1,'Bot')]:
 v=Z*sign;p=v*1.574
 t=joint('Antenna_'+s,q,p)
 shaft(t,B,p,p+v*.813,.113,[(0,1),(.2,.74),(.26,.477),(.79,.214),(.84,.511),(1,.023)])
 drum(t,A,p+v*.454,v,.099,.111)
 drum(t,H,p+v*.46,v,.104,.023)
 sock(t,'Pole_'+s,p+v*.813)
 cable(t,F,[p+X*.434-v*.154,p+X*.398+v*.311,p+X*.215+v*.491,p+v*.456],.019,True)
core(j,O,-Y*.94,(.395,.448,-.39));ports('Weapon',j,(.74,0,0));sock(j,'Core_Eye',-Y*.953)
finish()
