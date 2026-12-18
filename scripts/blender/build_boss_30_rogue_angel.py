from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import zenith
root=zenith.start('30')
from zenith import *
j=joint('Core_Sphere',root,O);globe(j,.737,G);gyros(j,True)
q=joint('Halo_Ring',j,Z*2.287);c=piv[q]
for r,m,z,h in [(.948,G,0,.056),(.887,B,-.027,.041),(.996,H,0,.014),(.811,G,.031,.018)]:
 ring(q,m,c+Z*z,Z,r,h)
for i in range(8):
 v=unit(0,i*pi/4);p=c+v*.934
 drum(q,G,p,Z,.093,.079)
 tube(q,B,p-Z*.157,p+Z*(.396 if i%2==0 else .162),.083,.005)
 disc(q,p+v*.069,v,.058,H)
sock(q,'Halo_Center',c)
a=V((1.549,.341,.769));w=pair('Wing',j,a)
axle(w,a,.192,.152,col=G)
armor(w,B,(1.281,.373,1.142),(1.82,.314,.478),.125,.143)
for i in range(5):
 p=a+V((.073*i,0,.387-.191*i))
 d=V((1.106+.471*sin(i*.78),.081,1.024-.416*i))
 u=Y.cross(d).normalized()
 armor(w,G,p,p+d*.397,.088,.101,.715)
 disc(w,p-Y*.097,-Y,.124,H)
 for off,m,width in [(0,G,.147),(-.031,A,.117),(-.045,H,.032)]:
  loft(w,m,[[p+d*t+Y*(off+v*width*k)+u*x*width*k for x,v in [(1,0),(.5,-.44),(-.38,-.63),(-1,0),(0,.38)]] for t,k in [(.19,.353),(.4,1),(.798,.86),(1,.033)]],.003)
ports('Wing_Tip','Wing_',a+V((1.71,.081,.421)))
t=joint('Thruster_Pods',j,-Z*1.76)
shell(t,B,[(0,0,z,r,r) for z,r in [(-2.27,.211),(-2.146,.357),(-1.846,.453),(-1.77,.196)]])
disc(t,-Z*2.269,-Z,.224,H)
for i in range(4):
 n=unit(0,pi*(.25+i*.5));p=n*.344-Z*1.974
 d=n*.784-Z*.89
 drum(t,G,p,n,.181,.166)
 shaft(t,A,p,p+d,.198,[(0,.49),(.233,1),(.54,.842),(.792,.65),(1,.148)])
 drum(t,B,p+d*.583,d,.179,.066)
 drum(t,H,p+d*.644,d,.14,.026)
for i in range(11):
 n=unit(0,i*2*pi/11);p=n*.265-Z*2.121;q=p+n*.099-Z*(1.019+.29*sin(3*i))
 cable(t,F if i%3 else B,[p,p+n*.155-Z*.348,p-n*.172-Z*.737,q],.029 if i%2 else .041)
 drum(t,G,q,Z,.049,.081);tube(t,H,q-Z*.086,q-Z*.139,.032,.01)
core(j,O,-Y*.95,(.404,.415,-.43));sock(j,'Main_Eye',-Y*.968);ports('Weapon','Wing_',a)
finish()
