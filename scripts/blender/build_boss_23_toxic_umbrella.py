from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
import prism
root=prism.start('23')
from prism import *
j=joint('Stem_Filter',root,(0,0,-1.45))
shaft(j,F,-Z*1.794,Z*.084,.29,[(0,.88),(.1,1.47),(.27,.84),(.58,.644),(.77,1.17),(.95,1.6),(1,1)])
q=joint('Cap_Umbrella',j,(0,0,0))
bonnet(q,.945,1.6,L)
for z,r,m in [(0,1.595,B),(-.079,1.54,F),(-.16,1.384,A),(-.21,1.206,B)]:drum(q,m,Z*z,Z,r,.052)
for i in range(6):
 s='%02d'%(i+1);a=i*pi/3;n=X*sin(a)-Y*cos(a);u=Z.cross(n)
 p=n*.305-Z*1.345
 tank(j,p,Z*.617,.14)
 cable(j,B,[p+Z*.63,p+Z*.699+n*.16,p+Z*.975+n*.099,p+Z*1.14],.029)
 v=n*1.24-Z*.197
 disc(q,v,-Z,.142,L);sock(q,'Mist_Emitter_'+s,v-Z*.076)
 cable(q,F,[v,v-n*.176-Z*(.48+.246*(i%2)),n*.764-Z*.59,n*.666-Z*.132],.031)
 walker(j,s,n*.33-Z*1.49,n*.963-Z*1.349,n*1.264-Z*1.93,n,.131)
 eye(q,(n*.866+u*.5)*.937+Z*.742,.081,L,v=n*.65+Z*.79)
core(j,-Z*.8,-Y*.47-Z*.594,(.82,.71,-.19));ports('Weapon',q,(.99,-.619,-.244))
sock(q,'Cap_Top',Z*1.034);sock(j,'Core_Tank',-Z*1.066)
finish()
