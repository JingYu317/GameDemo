from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import arthro
root=arthro.start('10')
from arthro import *
j=joint('Body_Pod',root,(0,0,.925))
walk(j,[((.617,y,.784),(a,b,1.176),(c,d,.316)) for y,a,b,c,d in [(-.56,1.119,-.971,1.322,-1.416),(-.222,1.685,-.395,2.204,-.601),(.222,1.685,.395,2.204,.601),(.56,1.119,.971,1.322,1.416)]],.116,A)
shell(j,F,[(0,0,.525,.537,.633),(0,0,.711,.891,.913),(0,0,1.045,.872,.973)])
shell(j,A,[(0,0,.819,.79,.959),(0,0,1.067,.875,1.017),(0,0,1.289,.626,.753),(0,0,1.325,.434,.629)])
plate(j,F,(0,-1.011,.906),.364,.207,.153)
eye(j,(0,-1.025,.936),.109)
for h in [.846,1.045]:eye(j,(.217,-1.026,h),.054,E,True)
for x in [.32,.495]:
 a=V((x,-.783,.764));b=V((x+.053,-1.134,.702))
 piston(j,a,b,.075,True);armor(j,W,b,(x-.078,-1.235,.461),.069,.073,.122,.007,True)
vents(j,(.342,-.247,1.317),.119)
for k in range(5):
 a=k*.46
 drum(j,B,(.533*sin(a),-.557*cos(a),1.302),Z,.029,.024,True)
sock(j,'MultiEye',(0,-1.147,.933));sock(j,'Head_Eye',(0,-1.161,.936))
stack(j,(.514,.438,.975),(.57,.561,1.603),.079,True)
ports_main(j,(0,-.969,.87),(.57,.561,1.603))
yaw=joint('Crane_Yaw',j,(0,.367,1.294))
spindle(yaw,(0,.367,1.33),.385,.14)
a=V((0,.37,1.48));b=V((0,.438,2.599));c=V((0,-1.269,2.599))
def truss(base,a,b,count):
 n=X.cross((b-a).normalized())*.101
 for sign in (-1,1):
  off=X*.121+n*sign
  rib(base,A,a+off,b+off,.036,True)
 for k in range(count):
  q=a.lerp(b,k/count);r=a.lerp(b,(k+1)/count)
  s=1 if k%2 else -1
  rib(base,B,q+X*.121+n*s,r+X*.121-n*s,.025,True)
  rib(base,F,q+n*s-X*.123,q+n*s+X*.123,.032)
  tube(base,W,q+n*s+X*.15,q+n*s+X*.175,.026,b=.003,mir=True)
truss(yaw,a,b,5);axle(yaw,a,.161,.194,True)
arm=joint('Crane_Arm',yaw,b)
truss(arm,b,c,8);axle(arm,b,.183,.192,True)
axle(arm,c,.127,.154,True)
piston(arm,(0,.189,1.56),(0,-.06,2.498),.058)
drum(yaw,F,(0,.824,1.496),X,.21,.356)
for k in range(8):
 x=(k-3.5)*.058
 tube(yaw,W,(x,.824,1.496),(x+.032,.824,1.496),.219)
sock(yaw,'Winch_Exhaust',(0,1.045,1.497))
cable(arm,F,[(0,1.026,1.502),(0,.562,2.701),(0,.419,2.757),(0,-1.316,2.738),(0,-1.39,2.591)],.021)
line=joint('Hoist_Line',arm,c)
tube(line,W,c+X*.059,c+X*.059-Z*.456,.021,mir=True)
p=c-Z*.447
claw=joint('Winch_Claw',arm,p)
drum(claw,A,p,Z,.177,.109)
tube(claw,D,p-Z*.068,p-Z*.012,.18)
for k in range(3):
 n=X*cos(2*pi*k/3)+Y*sin(2*pi*k/3)
 t=p+n*.129-Z*.047
 finger=joint('Grab_'+str(k+1),claw,t)
 q=p+n*.326-Z*.228;r=p+n*.24-Z*.454
 drum(finger,B,t,Z.cross(n),.076,.084)
 armor(finger,F,t,q,.067,.081,1)
 armor(finger,W,q,r,.087,.085,.273)
 armor(finger,B,r+Z*.07,r-n*.087,.041,.044,.19)
sock(claw,'Crane_Claw',p-Z*.449);ports('Weapon',claw,p-Z*.432+X*.197)
finish()
