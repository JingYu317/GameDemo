from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import forge
root=forge.start('22')
from forge import *

def crusher(root):
 t=joint('Chassis_Body',root,(0,0,1.202))
 tracks(t,1.282,.608,.312,.318,True)
 armor(t,F,(1.18,.193,.427),(1.137,.30,1.69),.18,.369,1,.024,True)
 piston(t,(1.37,.437,.557),(1.37,.519,1.676),.076,True)
 armor(t,A,(0,.406,.384),(0,.46,1.223),.828,.556,.91,.038)
 plate(t,D,(0,.991,.762),.688,.086)
 hull(t,F,[(0,-.292,1.661,.735,.455),(0,.196,1.412,1.086,.72),(0,.967,1.357,.95,.701)])
 hull(t,A,[(0,-.658,2.015,.54,.289),(0,-.323,1.983,.894,.479),(0,.516,1.901,.989,.49),(0,.984,1.756,.661,.413)])
 plate(t,F,(0,-.683,2.128),.496,.104)
 plate(t,E,(0,-.7,2.128),.421,.044)
 for k in range(6):plate(t,W,(0,.993,1.237+k*.115),.453,.036,.091)
 stack(t,(.611,.427,1.748),(.611,.569,2.8),.136,True)
 ports('Smokestack',t,(.611,.569,2.8));sock(t,'Exhaust_01',(.611,.569,2.8));sock(t,'Exhaust_02',(-.611,.569,2.8))
 for k in ('Visor','Head_Eye','Core'):sock(t,k,(0,-.722,2.128))
 a=V((1.174,.292,1.726));b=V((1.221,-1.118,.852))
 arm=pair('Arm_Pivot',t,a);axle(arm,a,.365,.305)
 armor(arm,A,a,b,.228,.237,.91,.034)
 piston(arm,a+X*.224-Z*.164,b+X*.235-Z*.192,.092)
 armor(arm,A,a+Z*.194,a-Y*.432,.32,.342,.93)
 plate(arm,D,(1.174,-.237,1.831),.242,.173,.211)
 axle(arm,b,.336,.295)
 j=joint('Roller_Drum',t,(0,b.y,b.z))
 p=piv[j]
 tube(j,F,p-X*1.25,p+X*1.25,.252)
 tube(j,F,p-X*.98,p+X*.98,.63,n=64)
 for x in [.94,.83]:
  tube(j,B if x<.9 else W,p+X*(x-.038),p+X*(x+.027),.656,mir=True,n=64)
 for k in range(7):
  for i in range(12):
   angle=(i+.5*(k%2))*pi/6;n=Y*sin(angle)+Z*cos(angle);q=p+X*(k-3)*.245+n*.607
   tube(j,B,q,q+n*.076,.101,.091,b=.004)
   armor(j,W,q+n*.036,q+n*.237,.082,.082,.118,.006)
 sock(j,'Roller_Ground',p-Z*.844);ports('Weapon',j,p+X*.653-Y*.844)

crusher(root)
finish()
