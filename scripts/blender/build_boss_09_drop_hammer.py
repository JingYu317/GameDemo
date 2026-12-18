from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import forge
root=forge.start('09')
from forge import *

def hammer(root):
 t=pedestal(root)
 a=V((0,-.308,1.6));b=V((0,.763,3.05));c=V((0,-1.99,4.179))
 low=joint('Boom_Lower',t,a);up=joint('Boom_Upper',low,b)
 link_arm(low,a,b,.402);link_arm(up,b,c,.309)
 piston(low,(.549,-.561,1.421),(.476,.596,2.985),.1,True)
 axle(up,c,.316,.42,True)
 hull(up,A,[(0,-2.352,3.864,.274,.438),(0,-2.005,3.91,.357,.522),(0,-1.731,3.822,.31,.43)])
 plate(up,D,(0,-2.36,3.711),.259,.109)
 for x in [.15,.227]:bolt(up,(x,-2.381,4.165),.028,True)
 shaft(up,F,(0,-2.02,3.72),(0,-2.02,3.177),.299,[(0,1),(.65,1),(.71,1.145),(1,1.145)])
 j=joint('Hammer_Head',up,(0,-2.02,2.84))
 tube(j,S,(0,-2.02,2.446),(0,-2.02,3.636),.203)
 piston(j,(.32,-2.02,2.716),(.32,-2.02,3.362),.056,True)
 armor(j,F,(0,-2.02,2.067),(0,-2.02,2.831),.611,.558,.871,.043)
 armor(j,W,(0,-2.02,2.017),(0,-2.02,2.181),.585,.538,1)
 plate(j,D,(0,-2.567,2.337),.381,.068,.114)
 plate(j,G,(0,-2.582,2.545),.099,.097,.124)
 for x in (.289,.385):bolt(j,(x,-2.57,2.557),.036,True)
 sock(j,'Hammer_Impact',(0,-2.02,2.017));ports('Weapon',j,(.28,-2.02,2.017))
 sock(up,'Piston_Steam',(0,-2.343,3.261));sock(t,'Engine_Rear',(0,1.23,1.451))
 for i in range(2):
  sleeve=joint('Guide_'+str(i+1),up,(0,-2.02,3.4))
  tube(sleeve,F if i==0 else B,(0,-2.02,2.83-i*.022),(0,-2.02,3.75),.272-i*.034)
  tube(sleeve,W,(0,-2.02,2.82-i*.022),(0,-2.02,2.881-i*.022),.286-i*.036)
 mast=joint('Sensor_Mast',t,(.657,.69,1.567))
 piston(mast,(.674,.69,1.401),(.912,.69,2.893),.105)
 hull(mast,A,[(.912,.441,2.914,.181,.158),(.912,.598,2.954,.283,.227),(.912,.908,2.934,.205,.183)])
 plate(mast,F,(.912,.409,2.914),.166,.091)
 plate(mast,E,(.912,.399,2.914),.089,.046)
 piv['Socket_Head_Eye']=V((.912,.397,2.914));del tree['Socket_Head_Eye'];tree['Socket_Head_Eye']=mast
 cable(mast,F,[(.827,.652,2.854),(.696,.617,2.676),(.581,.786,1.962),(.589,.806,1.51)],.041)

hammer(root)
finish()
