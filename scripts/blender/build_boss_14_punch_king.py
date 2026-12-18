from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import forge
root=forge.start('14')
from forge import *

def forge_body(root,ape):
 waist=joint('Pelvis',root,(0,0,1.25 if ape else 1.46))
 core=joint('Torso_Boiler',waist,(0,0,1.78))
 armor(waist,F,(0,0,1.08),(0,0,2.42),.46,.36,1.08)
 hull(waist,A,[(0,-.43,1.38,.31,.17),(0,-.21,1.41,.58,.24),(0,.25,1.43,.51,.2)])
 for k in range(3):plate(waist,W,(0,-.399,1.65+.12*k),.32+.035*k,.046,.16)
 hull(core,F,[(0,-.62,2.43,.48,.41),(0,0,2.49,.84,.63),(0,.58,2.44,.61,.48)])
 hull(core,A,[(0,-.71,2.39,.47,.39),(0,-.44,2.5,.79,.57),(0,.23,2.53,.83,.57),(0,.52,2.53,.72,.52)])
 plate(core,B,(0,-.764,2.33),.46,.326,.15)
 vent(core,(0,-.79,2.33),.381,.257)
 sock(core,'Core',(0,-.84,2.33));sock(core,'Furnace_Chest' if ape else 'Chest_Boiler',(0,-.88,2.33))
 for k in range(3):
  bolt(core,(.535+k*.066,-.65+.065*k,2.48),.026,True)
 tube(core,F,(0,-.28,2.79),(0,-.28,3.072),.48,.453)
 shaft(core,W,(0,-.28,2.99),(0,-.28,3.13),.49,[(0,1),(.47,1.03),(1,.94),(.99,.79),(.1,.78)])
 head=joint('Head_Ape' if ape else 'Head_Visor',core,(0,-.26,3.04))
 hull(head,F,[(0,-.846,3.164,.18,.171),(0,-.52,3.22,.325,.315),(0,-.08,3.19,.27,.26)])
 hull(head,A,[(0,-.843,3.37,.206,.049),(0,-.55,3.414,.33,.169),(0,-.26,3.435,.29,.145),(0,-.062,3.28,.28,.19)])
 plate(head,G if not ape else W,(0,-.857,3.39),.055,.066)
 if ape:
  panel(head,E,[(.028,-.868,3.21),(.206,-.86,3.245),(.226,-.86,3.31),(.029,-.868,3.259)],(0,.047,0),.006,True)
  plate(head,W,(0,-.893,3.096),.216,.094,.102)
  for i in range(5):plate(head,F,((i-2)*.066,-.905,3.10),.019,.048,.023)
 else:
  plate(head,E,(0,-.86,3.249),.237,.041,.05)
  for i in range(5):plate(head,S,((i-2)*.056,-.872,3.11),.012,.072,.039)
 axle(head,(.273,-.483,3.238),.138,.09,True,B)
 sock(head,'Head_Eye',(0,-.9,3.25))
 # stepped pressure vessels and heat shields
 for k in range(5):plate(core,W,(0,.6,2.22+k*.112),.27,.029,.088)
 top=(.44,.59,3.8 if ape else 3.64)
 stack(core,(.44,.55,2.02),top,.132,True)
 shaft(core,B,(.44,.55,2.09),(.44,.57,3.21),.228,[(0,.83),(.1,1),(.88,1),(1,.79)],True)
 for z in (2.23,2.94,3.08):tube(core,F,(.44,.56,z),(.44,.56,z+.063),.238,mir=True)
 cable(core,B,[(.59,-.48,2.72),(.53,-.41,3.12),(.48,.25,3.21),(.44,.51,3.06)],.062,True)
 ports('Chimney' if ape else 'Smokestack',core,top)
 sock(core,'Exhaust_01',top);sock(core,'Exhaust_02',mirror(top))
 if ape:
  off=V((0,-.08,-.048))
  piv[head]+=off;piv['Socket_Head_Eye']+=off
  for (node,_,_,_),geo in batch.items():
   if node==head:geo[0][:]=[v+off for v in geo[0]]
  armor(core,F,(0,.135,2.74),(0,.18,3.425),.448,.35,.637)
  for i in range(3):plate(core,B,(0,.455,3.105+i*.074),.25,.019,.06)
 # shoulder pauldrons, hanging arms or raised guard
 a=V((1.01,0,2.84));b=V((1.36,-.102,1.925) if ape else (1.39,-.19,2.02))
 c=V((1.47,-.665,.699) if ape else (1.01,-.945,2.55))
 arm=pair('Arm',core,a);fore=pair('Forearm','Arm_',b);fist=pair('Fist','Forearm_',c)
 axle(arm,a,.36,.372)
 armor(arm,F,a,b,.283,.252)
 piston(arm,a-Y*.254,b-Y*.271,.086)
 piston(arm,a+X*.14+Y*.16,b+X*.133+Y*.19,.078)
 cable(arm,B,[a+X*.16,a+X*.411-Z*.39,b+X*.264],.053)
 hull(arm,A,[(1.09,-.429,2.976,.278,.196),(1.123,-.18,3.008,.449,.36),(1.113,.19,3.001,.422,.343),(1.04,.405,2.91,.29,.23)])
 plate(arm,D,(1.09,-.449,2.873),.254,.059)
 if ape:
  shaft(arm,A,(1.15,0,3.06),(1.15,0,3.463),.465,[(0,1),(.38,.943),(.68,.8),(.88,.579),(1,.294)])
  tube(arm,W,(1.15,0,3.056),(1.15,0,3.124),.479)
 else:
  armor(arm,G,(1.29,-.391,2.84),(1.29,-.318,3.23),.086,.085,1.03)
 axle(arm,(1.476,0,3.036),.167,.095,col=G)
 for x in (.911,1.268):bolt(arm,(x,-.436,3.056))
 axle(fore,b,.24,.307,col=G)
 v=(c-b).normalized();u,w=axes(v)
 armor(fore,F,b,c,.313,.314)
 armor(fore,A,b+(c-b)*.147,c-v*.135,.393,.385,.9,.03)
 for sign in (-1,1):piston(fore,b+sign*u*.278,c+sign*u*.265,.081)
 shaft(fore,W,c-v*.26,c+v*.045,.391,[(0,.87),(.15,.98),(.42,1),(.49,.9),(.7,.91),(.74,1),(1,1)])
 tube(fore,D,c-v*.493,c-v*.303,.431,.424,b=.009)
 z=c+v*.271
 armor(fist,F,c-v*.023,c+v*.513,.356,.331,.96)
 armor(fist,A,c+v*.047,c+v*.409,.369,.347,1.03)
 for k in range(4):
  p=z+u*(k-1.5)*.169
  armor(fist,W,p+v*.104-w*.105,p+v*.339-w*.105,.078,.166,1,.014)
  armor(fist,F,p+v*.137+w*.154,p+v*.287+w*.154,.078,.128,1)
  tube(fist,B,p+v*.336-w*.135,p+v*.36-w*.135,.038)
 armor(fist,F,z-u*.313-w*.184,z-u*.31+v*.219+w*.047,.127,.159)
 for label in ('Fist' if ape else 'Knuckle','Weapon'):ports(label,'Fist_',z+v*.357)
 hip=V((.423,0,1.335));knee=V((.627,-.126,.776));ankle=V((.683,.035,.273))
 leg=pair('Leg',waist,hip);shin=pair('Shin','Leg_',knee);foot=pair('Foot','Shin_',ankle)
 axle(leg,hip,.238,.252)
 armor(leg,A,hip,knee,.282,.28,.774)
 piston(leg,hip+Y*.223,knee+Y*.189,.066)
 axle(shin,knee,.214,.24,col=B)
 armor(shin,F,knee,ankle,.199,.205)
 armor(shin,A,knee-Z*.122,ankle,.249,.26,1.12)
 plate(shin,G if not ape else A,(.627,-.405,.768),.195,.168,.178)
 for x in (.507,.747):bolt(shin,(x,-.411,.77))
 axle(foot,ankle,.139,.254)
 armor(foot,F,(.683,0,0),(.683,0,.24),.332,.475,.89)
 hull(foot,A,[(.683,-.431,.168,.24,.079),(.683,-.238,.23,.311,.158),(.683,.243,.213,.274,.143)])
 for k in range(3):armor(foot,W,(.683+(k-1)*.189,-.429,.029),(.683+(k-1)*.189,-.36,.197),.089,.093)
 ports('Foot','Foot_',(.683,0,0))


forge_body(root,False)
finish()
