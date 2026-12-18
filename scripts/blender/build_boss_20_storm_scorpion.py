from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import arthro
root=arthro.start('20')
from arthro import *
j=joint('Body_Carapace',root,(0,0,.816))
walk(j,[((.485,y,.669),(a,b,1.015),(c,d,.272)) for y,a,b,c,d in [(-.548,.827,-.808,1.156,-1.132),(0,1.117,0,1.492,0),(.548,.827,.808,1.156,1.132)]],.127,C)
hull(j,F,[(0,-1.159,.696,.342,.177),(0,-.674,.79,.64,.366),(0,.487,.852,.582,.343),(0,.991,.957,.357,.227)])
for k in range(5):
 y=-1.07+.388*k;z=.868+k*.061;w=[.534,.653,.632,.569,.485][k]
 hull(j,A,[(0,y,z,w*.823,.189),(0,y+.165,z+.059,w,.27),(0,y+.372,z+.073,w*.891,.256)])
 hull(j,C,[(0,y+.334,z+.07,w*.94,.269),(0,y+.378,z+.07,w*.89,.271)],.007)
vents(j,(.23,.667,1.427),.121)
for x in [.115,.304]:eye(j,(x,-1.113,.855),.065,I,True)
armor(j,C,(.139,-1.097,.674),(.075,-1.441,.512),.059,.098,.12,.007,True)
sock(j,'Head_Eye',(0,-1.192,.861))
ports_main(j,(0,-1.139,.722),(.232,.697,1.429))
jaws(j,(.483,-.581,.701),(1.086,-1.565,.639),False)
points=list(map(V,[(0,.844,1.039),(0,1.716,1.32),(0,2.046,2.015),(0,1.904,2.605),(0,1.362,2.934),(0,.706,2.874)]))
tail=j
for i,(p,q) in enumerate(zip(points,points[1:])):
 tail=joint('Tail_Seg'+str(i+1),tail,p)
 width=.314-i*.031
 axle(tail,p,width*.812,width*.966,True,C)
 armor(tail,F,p,q,width*.76,width*.738,.726)
 armor(tail,A,p.lerp(q,.139),p.lerp(q,.849),width,width,.811)
 armor(tail,C,p.lerp(q,.65),p.lerp(q,.724),width*.986,width*.979,.961)
 piston(tail,p+X*width*.839,q+X*width*.61,width*.19,True)
 cable(tail,F,[p-X*width*.7,p.lerp(q,.5)-X*width*1.09,q-X*width*.596],.023,True)
p=points[-1];v=V((0,-1,-.329)).normalized()
st=joint('Tesla_Stinger',tail,p)
shaft(st,F,p,p+v*1.087,.214,[(0,.602),(.169,1),(.701,.61),(.942,.36),(1,.125)])
for k in range(4):
 center=p+v*(.184+.203*k);r=.366-k*.057
 ring(st,C,center,v,r,.039)
 ring(st,H,center+v*.037,v,r,.016)
 tube(st,H,center,center+v*.036,r*.61)
 for n in [X,-X,Z,-Z]:rib(st,B,center,center+n*r,.019)
u,w=axes(v)
pts=[p+v*(.086+i*.0058)+(.278-i*.00112)*(u*cos(i*pi/9)+w*sin(i*pi/9)) for i in range(144)]
path(st,C,pts,[.017]*len(pts))
drum(st,H,p+v*1.029,v,.097,.136)
tube(st,I,p+v*1.048,p+v*1.337,.078,.004)
for s in [-1,1]:
 path(st,H,[p+v*m+X*s*x for m,x in [(.384,.314),(.537,.393),(.634,.23),(.745,.284),(.92,.111),(1.037,0)]],[.012]*6)
sock(st,'Tesla_Tip',p+v*1.337)
finish()
