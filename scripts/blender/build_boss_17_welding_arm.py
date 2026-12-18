from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import forge
root=forge.start('17')
from forge import *

def welder(root):
 t=pedestal(root,True)
 a=V((0,-.331,1.583));b=V((0,.565,2.794));c=V((0,-.631,3.63));d=V((0,-1.083,3.27))
 for i,(p,q,r) in enumerate([(a,b,.365),(b,c,.285),(c,d,.198)]):
  t=joint('Arm_Seg'+str(i+1),t,p);link_arm(t,p,q,r)
 j=joint('Torch_Head',t,d)
 axle(j,d,.195,.363,True)
 v=(d-c).normalized()
 for k in (-1,1):
  p=d+X*.217*k
  shaft(j,F,p-v*.218,p+v*.337,.141,[(0,.66),(.11,1),(.71,1),(.75,1.16),(.91,1.16),(1,.68)])
  for l,m in [(.138,S),(.318,B),(.469,S),(.579,B)]:
   tube(j,m,p+v*l,p+v*(l+.146),.114 if l<.4 else .081,.096 if l<.4 else .058)
  shaft(j,'Ice',p+v*.716,p+v*1.107,.047,[(0,1),(.32,.79),(.88,.27),(1,.025)])
  cable(j,B if k==1 else R,[p-v*.124,p-v*.45+Z*.191,c+X*.29*k+Z*.257,c-Y*-.358+X*.186*k],.044)
  sock(j,'Torch_Arc' if k==1 else 'Torch_Flame_Primary',p+v*.72)
 ports('Weapon',j,d+X*.217+v*.72)
 t='Turret_Ring'
 for k in (-1,1):
  p=V((.324*k,.91,1.52))
  shaft(t,R if k<0 else G,p,p+Z*.926,.192,[(0,1),(.77,1),(.88,.89),(.955,.558),(1,.33)])
  tube(t,B,p+Z*.845,p+Z*1.04,.077)
  tube(t,W,p+Z*.34,p+Z*.43,.205)
  tube(t,S,p+Z*.969-X*.14,p+Z*.969+X*.14,.042)
  cable(t,F,[p+X*.076+Z,p+X*.277+Z*.944,p+X*.198+Z*.217,p-Z*.08],.029)
 sock(t,'Gas_Valve',p+Z)

welder(root)
finish()
