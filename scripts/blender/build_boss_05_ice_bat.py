from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import aero
root=aero.start('05')
from aero import *
j=joint('Torso_Core',root,(0,0,0))
shell(j,N,[(0,.05,-.329,.148,.149),(0,.03,-.183,.269,.27),(0,0,.172,.411,.295),(0,.019,.303,.285,.221)])
hull(j,A,[(0,-.387,.023,.168,.15),(0,-.253,.054,.398,.224),(0,.083,.076,.404,.23),(0,.261,.106,.233,.167)])
disc(j,(0,-.395,.041),-Y,.128,I)
sock(j,'Chest_Cryo',(0,-.446,.041))
intake(j,(.155,.423,.115),Y,.107,A,True)
sock(j,'Thruster_Back',(0,.392,.115))
h=joint('Head_Radar',j,(0,-.127,.279))
hull(h,N,[(0,-.556,.404,.153,.101),(0,-.321,.467,.29,.256),(0,-.026,.452,.236,.201)])
hull(h,A,[(0,-.576,.538,.20,.052),(0,-.365,.593,.325,.158),(0,-.076,.556,.25,.148)])
panel(h,I,[(.026,-.579,.465),(.243,-.515,.524),(.228,-.514,.459),(.041,-.581,.421)],(0,.044,0),.004,True)
for k in range(3):plate(h,S,(0,-.587,.332+k*.032),.078,.008,.061)
axle(h,(.263,-.285,.474),.117,.081,True,Pale)
vane(h,A,[(.166,-.343,-.133,.615,.062),(.365,-.365,-.081,.846,.091),(.439,-.283,-.266,1.164,.009)],.009,True)
armor(h,Pale,(.272,-.339,.727),(.419,-.299,1.097),.058,.038,.148,.006,True)
sock(h,'Head_Eye',(0,-.591,.477));sock(j,'Core',(0,-.431,.041))
for side in [1,-1]:sock(j,'Exhaust_0'+('1' if side>0 else '2'),(.155*side,.42,.115))
a=V((.326,0,.137));b=V((.695,.051,.734));c=V((1.228,.147,1.058))
arm=pair('Wing',j,a);fore=pair('Wing_Fold','Wing_',b);tip=pair('Wing_End','Wing_Fold_',c)
armor(arm,A,a,b,.098,.123,.728)
piston(arm,a-Y*.097,b-Y*.079,.036)
for ob,p,r in [(arm,a,.127),(fore,b,.11),(tip,c,.061)]:
 drum(ob,F,p,Y,r,r*.84);disc(ob,p-Y*r*.73,-Y,r*.83,I)
def web(ob,start,ends):
 for k,pt in enumerate(ends):
  q=V(pt);p=start
  armor(ob,A,p,q,.045,.046,.088,.005)
  if not k:continue
  u=V(ends[k-1]);mid=(q+u)*.5
  mid=mid.lerp(p,.183)+Y*.073
  panel(ob,K,[p.lerp(u,.028),u,mid,q,p.lerp(q,.028)],(0,.024,0),.002)
  rib(ob,Pale,u,mid,.012);rib(ob,Pale,mid,q,.012)
  rib(ob,I,p.lerp(u,.116)-Y*.025,p.lerp(u,.749)-Y*.022,.009)
web(arm,b,[(.297,.02,-.076),(.612,.209,.022),(.951,.221,-.057)])
web(fore,b,[(.951,.221,-.057),(1.224,.276,-.242),(1.72,.235,.304),(1.515,.205,.794),c])
armor(fore,Pale,b,c,.065,.061,.68)
web(tip,c,[(1.515,.205,.794),(1.8,.179,1.235)])
armor(tip,A,c,(1.8,.179,1.235),.055,.055,.1)
ports('Wing_Tip','Wing_End_',(1.8,.179,1.235));ports('Weapon','Wing_Fold_',(1.72,.235,.304))
leg=pair('Talon',j,(.151,0,-.199))
armor(leg,A,(.149,0,-.18),(.293,-.092,-.533),.135,.141,.675)
axle(leg,(.27,-.1,-.526),.079,.078)
piston(leg,(.268,-.098,-.539),(.315,-.067,-.778),.056)
for k in [-1,1]:
 armor(leg,F,(.312,-.079,-.721),(.315+.083*k,-.198,-.928),.041,.058,.183,.006)
tail=joint('Tail_Blade',j,(0,.114,-.247))
piston(tail,(0,.114,-.247),(0,.658,-1.079),.067)
vane(tail,A,[(0,.563,.871,-1.002,.058),(.186,.885,.917,-1.202,.007)],.006,True)
finish()
