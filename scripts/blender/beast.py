import bpy,bmesh,sys,math,os,json
from pathlib import Path
from math import sin,cos,pi
from mathutils import Vector as V
from collections import defaultdict
P=Path(__file__).resolve().parents[2]
T=P/'tmp/Beasts'
Z=V((0,0,1));X=V((1,0,0));Y=V((0,1,0))
F='Frame';A='Armor';S='Silver';B='Brass';E='Heat';D='Stripe';W='Edge'
# coordinates authored in metres, nose -Y
def joint(name,parent,pt):
 piv[name]=V(pt);tree[name]=parent
 return name
def sock(j,name,p):return joint('Socket_'+name,j,p)
def add(j,m,v,f,b=.012,mir=False):
 vs,fs=batch[j,m,b,mir];k=len(vs);vs.extend(map(V,v));fs.extend([tuple(k+x for x in face) for face in f])
def loft(j,m,rings,b=.012,mir=False):
 n=len(rings[0]);N=len(rings)
 faces=[tuple(range(n))[::-1],tuple(range(n*(N-1),N*n))]
 for i in range(N-1):
  for k in range(n):
   a=i*n+k;d=i*n+(k+1)%n;faces.append((a,d,d+n,a+n))
 add(j,m,sum(rings,[]),faces,b,mir)
def axes(v):
 w=V(v).normalized();u=(X if abs(w.x)<.87 else Y)
 a=(u-w*u.dot(w)).normalized()
 return a,w.cross(a)
def tube(j,m,p,q,r,r2=None,b=.006,mir=False,n=36):
 p=V(p);q=V(q);u,v=axes(q-p)
 if r2 is None:r2=r
 loft(j,m,[[a+h*(u*cos(i*2*pi/n)+v*sin(i*2*pi/n)) for i in range(n)] for a,h in ((p,r),(q,r2))],b,mir)
def shaft(j,m,p,q,r,profile,mir=False):
 p=V(p);d=V(q)-p;u,v=axes(d)
 loft(j,m,[[p+t*d+s*r*(u*cos(i*pi/20)+v*sin(i*pi/20)) for i in range(40)] for t,s in profile],.003,mir)
def path(j,m,points,radii,mir=False):
 pts=list(map(V,points));rings=[];u=None
 for k,p in enumerate(pts):
  w=(pts[min(len(pts)-1,k+1)]-pts[max(0,k-1)]).normalized()
  if u is None:u,v=axes(w)
  else:u=(u-w*u.dot(w)).normalized();v=w.cross(u)
  rings.append([p+radii[k]*(u*cos(i*pi/18)+v*sin(i*pi/18)) for i in range(36)])
 loft(j,m,rings,.002,mir)
def cable(j,m,pts,r,mir=False):
 c=bpy.data.curves.new('Braided hose','CURVE');c.dimensions='3D';c.resolution_u=6;c.bevel_depth=r;c.bevel_resolution=8;c.use_fill_caps=True
 spline=c.splines.new('BEZIER');spline.bezier_points.add(len(pts)-1)
 for t,p in zip(spline.bezier_points,pts):
  t.co=p;t.handle_left_type=t.handle_right_type='AUTO'
 ob=bpy.data.objects.new('Hose',c);bpy.context.collection.objects.link(ob)
 geo=ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
 bm=bmesh.new();bm.from_mesh(geo)
 bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00001)
 bm.verts.index_update()
 add(j,m,[v.co.copy() for v in bm.verts],[tuple(v.index for v in p.verts) for p in bm.faces],0,mir)
 bm.free()
 bpy.data.objects.remove(ob,do_unlink=True)
def cut(w,h,k=.34):
 return [(-w*(1-k),-h),(w*(1-k),-h),(w,-h*(1-k)),(w,h*(1-k)),(w*(1-k),h),(-w*(1-k),h),(-w,h*(1-k)),(-w,-h*(1-k))]
def hull(j,m,sections,b=.025,mir=False):
 loft(j,m,[[V((x+a,y,z+c)) for a,c in cut(w,h)] for x,y,z,w,h in sections],b,mir)
def panel(j,m,poly,offset,b=.012,mir=False):
 loft(j,m,[list(map(V,poly)),[V(a)+V(offset) for a in poly]],b,mir)
def armor(j,m,p,q,w,d,t=.8,b=.016,mir=False):
 p,q=V(p),V(q);u,v=axes(q-p)
 loft(j,m,[[p+(q-p)*s+(u*x+v*y)*k for x,y in cut(w,d,.39)] for s,k in [(0,.8),(.17,1),(.77,t+.08),(1,t)]],b,mir)
def piston(j,p,q,r,mir=False):
 p=V(p);v=V(q)-p
 for a,h,k,m in [(0,.55,1,F),(.06,.43,1.1,B),(.5,.59,1.13,S),(.59,1,.57,S),(.9,1,.93,F)]:
  tube(j,m,p+a*v,p+h*v,r*k,b=.003,mir=mir)
def axle(j,p,r,w,mir=False,col=A):
 for l,h,k,m in [(-.96,.78,1,F),(.64,.95,.91,col),(.93,1,.79,F),(.96,1.07,.67,S),(1.06,1.16,.49,B),(1.15,1.2,.29,F)]:
  tube(j,m,V(p)+X*w*l,V(p)+X*w*h,r*k,b=.005,mir=mir)
 for i in range(6):
  q=V(p)+X*w+(Y*cos(i*pi/3)+Z*sin(i*pi/3))*r*.79
  tube(j,S,q-X*.012,q+X*.012,r*.057,b=.002,mir=mir)
def stack(j,p,q,r,mir=False):
 p=V(p);v=V(q)-p
 shaft(j,F,p,q,r,[(0,1.26),(.13,1.26),(.19,1),(.82,1),(.84,1.15),(.97,1.15),(1,1),(.99,.83),(.68,.83)],mir)
 for i,m in [(.25,B),(.7,S),(.9,B)]:tube(j,m,p+i*v,p+(i+.068)*v,r*(1.16 if i>.8 else 1.05),b=.004,mir=mir)
 tube(j,E,p+.68*v,p+.73*v,r*.805,b=.002,mir=mir)
def fang(j,pts,r,m='Horn',mir=False):
 curve=[];rr=[]
 for i in range(len(pts)-1):
  a,b,c,d=[V(pts[max(0,min(len(pts)-1,k))]) for k in range(i-1,i+3)]
  for l in range(5):
   t=l/5;curve.append(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(-a+3*b-3*c+d))))
   rr.append(r[i]*(1-t)+r[i+1]*t)
 path(j,m,curve+[pts[-1]],rr+[r[-1]],mir)
 a=V(pts[0]);v=(V(pts[1])-a)*1.15
 shaft(j,B,a-v*.43,a+v*.68,r[0],[(0,1.22),(.18,1.32),(.79,1.32),(1,1.06)],mir)
 tube(j,F,a+.26*v,a+.39*v,r[0]*1.37,mir=mir)
def mirror(v):return V((-v[0],v[1],v[2]))
def material(key):
 tag={'Armor':'Primary','Frame':'Gunmetal','Silver':'Metal','Heat':'Core'}
 name={A:'Mat_Armor_Primary',F:'Mat_Frame_Gunmetal',S:'Mat_Accent_Metal',E:'Mat_Emissive_Core'}.get(key,'Mat_'+key)
 mat=bpy.data.materials.new(name);mat.use_nodes=True
 nt=mat.node_tree;nd=nt.nodes;link=nt.links.new;bs=nd.get('Principled BSDF')
 def tex(t):
  file=str(T/'maps'/((ID if key==A else key)+t))
  im=bpy.data.images.load(file,check_existing=True)
  if t!='D.jpg':im.colorspace_settings.name='Non-Color'
  if not im.packed_file:im.pack()
  tex=nd.new('ShaderNodeTexImage');tex.image=im;return tex.outputs[0]
 col=tex('D.jpg');link(col,bs.inputs['Base Color'])
 mix=nd.new('ShaderNodeSeparateColor');link(tex('M.png'),mix.inputs[0])
 link(mix.outputs[1],bs.inputs['Roughness']);link(mix.outputs[2],bs.inputs['Metallic'])
 nm=nd.new('ShaderNodeNormalMap');link(tex('N.png'),nm.inputs['Color']);link(nm.outputs[0],bs.inputs['Normal'])
 if key in (E,'Horn','Ice','Lava'):
  link(col,bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value={'Horn':3,'Ice':9}.get(key,12)
 return mat

def legs(body):
 for front in (True,False):
  h,w,y,r,foot={'01':(1.56,.79,.94,.29,.32),'06':(1.48,.84,.97,.32,.36),'19':(1.27,.52,.81,.20,.235),'26':(.85,.85,.7,.26,.3),'29':(1.48,.73,.84,.26,.31)}[ID]
  leg='F' if front else 'B';y*=(-1 if front else 1)
  if not front:h*=.92
  a=V((w,y,h));b=V((w+.105,y+.29 if front else y-.26,h*.55));c=V((w+.16,y-.14 if front else y+.2,foot*.78))
  if ID=='26':a.x+=.145;b.x+=.23;c.x+=.31;b.y=y*1.22;c.y=y*1.38
  if ID=='19':b.y+=.19;c.y+=.09 if front else .15
  if ID=='29':c.y=y*1.43
  for side in 'LR':
   def pt(v):return v if side=='L' else mirror(v)
   tag=leg+side
   hip=joint('Leg_'+tag,body,pt(a-X*.18))
   thigh=joint('Thigh_'+tag,hip,pt(a));shin=joint('Shin_'+tag,thigh,pt(b));toe=joint('Foot_'+tag,shin,pt(c))
   sock(toe,('Hoof_' if ID=='01' else 'Foot_')+tag,pt((c.x,c.y,0)))
   if side=='R':continue
   axle(hip,a-X*.21,r*1.22,.34)
   armor(thigh,F,a,b,r*.78,r*.85)
   axle(thigh,a,r*1.15,r*1.08)
   armor(thigh,A,a+Z*r*.17,b+Z*r*.52,r*.94,r*.83,.68)
   piston(thigh,a-Y*r*.83,b-Y*r*.67,r*.223)
   if front:
    # shoulder shroud, stepped lip and inset warning stripe
    arc=[(a.x-.08,a.y-.42,h+.25),(a.x+.21,a.y-.38,h+.27),(a.x+.36,a.y-.21,h+.21),(a.x+.36,a.y+.22,h+.21),(a.x+.15,a.y+.39,h+.25),(a.x-.08,a.y+.34,h+.3)]
    panel(hip,F,arc,(0,0,-.19),.02)
    panel(hip,A,[(x,y,z+.065) for x,y,z in arc],(0,0,-.18),.023)
    panel(hip,D,[(a.x-.05,a.y-.427,h+.086),(a.x+.215,a.y-.388,h+.106),(a.x+.215,a.y-.388,h+.194),(a.x-.05,a.y-.427,h+.17)],(0,-.012,0),.002)
   axle(shin,b,r*.69,r*.85)
   armor(shin,F,b,c,r*.64,r*.66)
   armor(shin,A,b.lerp(c,.27)-Y*.043,c,r*.79,r*.75,1.05)
   piston(shin,b+Y*r*.63,c+Y*r*.79,r*.2)
   axle(toe,c,r*.51,foot*.88)
   armor(toe,F,(c.x,c.y,.0),(c.x,c.y,c.z+.042),foot,foot*1.12,.76,.011)
   armor(toe,A,(c.x,c.y-.075,.079),(c.x,c.y-.045,c.z+.075),foot*.97,foot,.72,.013)
   for i in [-1,0,1]:
    x=c.x+i*foot*.59
    hull(toe,S if ID!='29' else B,[(x,c.y-.12,.12,foot*.28,.10),(x,c.y-.29,.096,foot*.28,.096),(x+i*.023,c.y-foot*(1.78 if ID in ['19','29'] else 1.4)+abs(i)*.044,.018,foot*(.045 if ID in ['19','29'] else .20),.018)],.007)
   if ID=='01':
    for i in range(6):
     yy=c.y-.25+i*.096
     armor(toe,F,(c.x,yy,0),(c.x,yy,.075),.344,.042,1,.003)
def face(body):
 wolf=ID=='19';dragon=ID=='29';bull=ID=='01';rhino=ID=='06';turtle=ID=='26'
 name={'01':'Head_Bull','06':'Head_Rhino','19':'Neck_Head','29':'Head_Jaw','26':'Head_Neck'}[ID]
 y,z,w={'01':(-1.27,1.55,.53),'06':(-1.26,1.45,.57),'19':(-1.09,1.62,.36),'29':(-1.52,2.23,.43),'26':(-1.36,.77,.45)}[ID]
 def p(x,t,h):return V((w*x,y+w*t,z+w*h))
 head=joint(name,body,p(0,.45,0))
 shaft(head,F,p(0,1.76,-.26),p(0,-.25,0),w,[(i/14,.68+.14*(i%2)) for i in range(15)])
 def mask(j,m,ss,b=.018):
  hull(j,m,[(*p(0,t,h),w*a,w*v) for t,h,a,v in ss],b)
 mask(head,F,[(.78,0,.65,.5),(.13,.02,1,.8),(-.67,-.1,.84,.64),(-1.36,-.47,.53,.43)])
 mask(head,A,[(.6,.21,.89,.58),(.12,.22,1.02,.74),(-.68,.2,.82,.54),(-1.28,-.09,.4,.31)])
 mask(head,F,[(.18,.87,.24,.13),(-.75,.65,.23,.12),(-1.22,.26,.11,.1)])
 mask(head,A,[(.24,.99,.31,.092),(-.73,.76,.29,.11),(-1.31,.25,.095,.095)])
 # cheek and slanted optics
 for m,k,d in [(F,1.23,.023),('Ice' if turtle else E,.78,.045)]:
  pts=[p(x+d,t-d,-.044+v*k) for x,t,v in [(.24,-1.32,-.11),(.78,-.81,.19),(.85,-.67,.10),(.66,-.9,-.15),(.35,-1.24,-.24)]]
  panel(head,m,pts,(.035,-.038,0),.006,True)
 panel(head,A,[p(.74,-.88,-.29),p(.97,-.43,-.07),p(.96,.18,-.42),p(.57,-.72,-.94),p(.54,-1.12,-.57)],(.08,-.018,0),.018,True)
 axle(head,p(.84,.04,-.28),w*.35,w*.225,True)
 for x,t,h in [(.53,-.66,.56),(.76,.16,.76),(.89,-.56,-.41)]:
  v=p(x,t,h);tube(head,S,v-Z*.042,v+Z*.026,.027,mir=True)
 sock(head,'Head_Eye',p(0,-1.24,.06))
 if wolf or dragon:
  mask(head,A,[(-.77,-.26,.66,.32),(-1.55,-.22,.48,.28),(-2.18,-.31,.32,.17)])
  mask(head,F,[(-1.87,-.34,.46,.2),(-2.33,-.42,.38,.18)])
  jaw=joint('Jaw_Lower',head,p(0,-.36,-.64))
  mask(jaw,F,[(-.28,-.63,.67,.32),(-1.35,-1.03,.46,.18),(-2.12,-1.22,.29,.12)])
  mask(jaw,B,[(-.77,-1.0,.51,.1),(-1.79,-1.33,.27,.1)])
  for i in range(6):
   t=-1.02-i*.205
   for j,h,s in [(head,-.49,-1),(jaw,-.68-i*.07,1)]:
    a=p(.46-i*.028,t,h);tube(j,B if dragon else S,a,a+Z*s*(.093 if i%3 else .153),.046,.006,.002,True)
  tube(head,E,p(0,-.69,-.59),p(0,-1.03,-.64),.144,.117,mir=False)
  sock(head,'Mouth_Magma' if dragon else 'Mouth_Flame',p(0,-2.33,-.84))
  if wolf:
   panel(head,A,[p(.32,-.46,.58),p(.98,-.34,.35),p(1.06,.11,1.69)],(0,.126,0),.017,True)
   panel(head,F,[p(.48,-.5,.65),p(.87,-.41,.54),p(.98,-.05,1.39)],(0,.032,0),.006,True)
  else:
   fang(head,[p(.69,.04,.57),p(.92,.33,1.08),p(1.18,.66,1.42),p(1.32,1.21,1.84),p(1.13,1.56,2.23)],[.138,.12,.088,.053,.005],mir=True)
   for k in range(3):
    a=p(.87,.11,.32-k*.37);tube(head,B,a,a+V((.24,.43,.32)),.12,.004,mir=True)
 else:
  mask(head,F,[(-.39,-.48,.79,.37),(-1.22,-.68,.56,.4),(-1.75,-.82,.45,.24)])
  mask(head,A,[(-.95,-.34,.63,.41),(-1.68,-.58,.48,.26)])
  for m,r,t in [(B,.079,-1.71),(F,.057,-1.76)]:tube(head,m,p(.27,-1.54,-.58),p(.27,t,-.59),r,mir=True)
  if bull:
   for i,s in enumerate([1,-1]):
    q=[p(s*x,t,h) for x,t,h in [(.83,-.28,.42),(1.36,-.49,.39),(1.74,-.72,.48),(2,-.96,.68),(2.1,-1.22,1.04),(2.02,-1.39,1.42),(1.94,-1.57,1.79)]]
    side='LR'[i];j=joint('Horn_'+side,head,q[0])
    if not i:fang(j,q,[.166,.161,.146,.122,.092,.052,.004])
    sock(j,'Horn_Tip_'+side,q[-1]);sock(j,'Weapon_'+side,q[-1])
   cable(head,B,[p(-.28,-1.72,-.77),p(-.27,-1.85,-1.18),p(0,-1.88,-1.22),p(.27,-1.85,-1.18),p(.28,-1.72,-.77)],.036)
  if rhino:
   for k in range(2):
    q=[p(0,-1.35+.54*k-t*(1-k*.47),-.21+k*.58+h*(1-k*.61)) for t,h in [(0,0),(.13,.61),(.36,1.12),(.59,1.6),(.71,2.01),(.74,2.48)]]
    fang(head,q,[v*(1-.5*k) for v in [.216,.191,.153,.102,.052,.004]])
    if not k:
     for n in ['Rhino_Horn','Weapon_L','Weapon_R']:sock(head,n,q[-1])
  if rhino or turtle:tube(head,S,p(.77,.09,.37),p(1.16,.49,1.16),.126,.006,mir=True)
 return head
def trunk():
 name={'01':'Body_Chassis','06':'Torso_Hull','19':'Torso_Ribs','26':'Shell_Body','29':'Torso_Furnace'}[ID]
 wolf=ID=='19';dragon=ID=='29';bull=ID=='01';rhino=ID=='06';turtle=ID=='26'
 z,w,l={'01':(1.51,.84,1.41),'06':(1.54,.89,1.53),'19':(1.22,.53,1.05),'26':(.91,1.18,1.39),'29':(1.5,.81,1.32)}[ID]
 h=w*(.47 if turtle else .84)
 j=joint(name,'Root_Boss',(0,0,z))
 def shell(m,ss):
  hull(j,m,[(0,t*l,z+y*h,a*w,b*h) for t,y,a,b in ss])
 shell(F,[(-1.03,0,.44,.56),(-.67,.0,.99,1),(-.12,0,.91,.91),(.46,0,.69,.67),(.8,-.07,.84,.74),(1,-.14,.58,.49)])
 for k in range(7):
  y=(-.37+.115*k)*l
  shaft(j,B if k in [0,6] else F,(0,y,z),(0,y+.105*l,z),(h*.93 if turtle else w)*(.931-.04*k),[(0,.89),(.19,1),(.74,1),(1,.93)])
 cable(j,B,[(w*.86,-.55*l,z+.19),(w*.91,-.16*l,z-.055),(w*.77,.52*l,z+.145),(w*.49,.84*l,z+.18)],.048,True)
 if not turtle:
  for k in range(3):
   y=.06+k*.235
   shell(A,[(y-.14,.53,.49,.17),(y,.68,.72,.22),(y+.19,.61,.69,.19)])
  shell(A,[(.45,.09,.69,.62),(.66,.1,.89,.75),(.96,-.02,.81,.61),(1.04,-.15,.52,.32)])
  shell(A,[(-1,.11,.61,.66),(-.69,.18,.88,.97),(-.32,.12,1,1.05),(-.075,.16,.83,.82)])
  shell(F,[(-.98,.74,.59,.22),(-.7,1.02,.71,.25),(-.32,1.14,.72,.18),(-.24,1.08,.61,.106)])
  if bull:
   cap=joint("ClutchCover","Root_Boss",(0,-.45,2.33))
   for off in [-1,1]:
    panel(cap,A,[(off*x,t,v) for x,t,v in [(.08,-.98,2.43),(.46,-.96,2.44),(.53,-.63,2.534),(.43,-.36,2.49),(.083,-.41,2.55)]],(0,0,-.084),.012)
  shell(A,[(-.94,.89,.57,.17),(-.71,1.21,.68,.17),(-.38,1.31,.64,.128)])
  panel(j,D if bull else F,[(0,-.949*l,z+.80*h),(.47*w,-.949*l,z+.82*h),(.49*w,-.763*l,z+1.32*h),(0,-.763*l,z+1.32*h)],(0,-.023,.011),.005,True)
  for k in range(6):
   y=(-.415+k*.067)*l
   armor(j,F,(.27*w,y,z+1.04*h),(.62*w,y,z+.93*h),.026,.038,b=.005,mir=True)
  for t in [-1,1]:
   axle(j,(.76*w,.69*t*l,z),.31,.22,True)
  for k in range(5):
   y=(-.063+.122*k)*l
   x=w*(.97-k*.026)
   piston(j,(x,y,z-.32*h),(x,y+.04,z+.4*h),.051,True)
   for dz in [-.32,.4]:tube(j,F,(x-.235,y+.019,z+h*dz),(x+.064,y+.019,z+h*dz),.072,mir=True)
  if rhino:
   for k in range(2):
    y=-.52+.68*k
    hull(j,A,[(0,y-.32,z+.45,.75,.24),(0,y-.08,z+.58,.83,.34),(0,y+.45,z+.45,.76,.29)],.033)
    for i in range(5):
     a=(.71,y-.038+i*.083,z+.761-i*.03);armor(j,F,a,V(a)+V((.113,.035,-.242)),.023,.031,1,.004,True)
   sock(j,'Dorsal_Vents',(.62,.24,z+.8))
  if bull or wolf or dragon:
   for k in range(3 if wolf else 1):
    x=.27 if wolf else .392
    v=V((x,(-.63+.28*k)*l if wolf else (.56 if dragon else -.37),z+h*(1.07 if not dragon else .57)-k*.087))
    top=v+V((.064,.164,.34 if wolf else .52))
    stack(j,v,top,.093 if wolf else .149,True)
    if not k:
     sock(j,'Smokestack' if bull else 'Dorsal_Vents',top)
     sock(j,'Exhaust_01',top);sock(j,'Exhaust_02',mirror(top))
   cable(j,B,[(w*.5,-.8*l,z+.7*h),(.75*w,-.57*l,z+.89*h),(.77*w,-.2*l,z+.85*h),(.58*w,.05,z+.65*h)],.053,True)
  if wolf or dragon:
   if wolf:
    a=V((0,-.76,1.49));b=V((0,-1.04,1.62))
    for start,end,r,m in [(0,1,.55,F),(.08,.25,.604,B),(.27,.76,.59,E),(.78,1,.609,B)]:
     tube(j,m,a.lerp(b,start),a.lerp(b,end),r,b=.012)
    for i in range(14):
     d=X*cos(i*pi/7)+V((0,.42,.91))*sin(i*pi/7)
     tube(j,S,a+d*.59,b+d*.59,.036)
 if not any(q.startswith('Socket_Exhaust') for q in tree) and not turtle:
  sock(j,'Exhaust_01',(0,.09,z+h*1.07))
 sock(j,'Core',(0,-l,z-.18))
 if not bull and not rhino and not turtle:
  for side,s in [('L',1),('R',-1)]:sock(j,'Weapon_'+side,(s*w*.24,-l,z-.11))
 legs(j)
 if turtle:carapace(j)
 if dragon:
  wings(j)
  neck=j
  for i,(a,b) in enumerate([((0,-.71,1.52),(0,-1.09,2.01)),((0,-1.09,2.01),(0,-1.51,2.32))]):
   neck=joint('Neck_Seg'+str(i+1),neck,a)
   shaft(neck,F,a,b,.43,[(0,.94),(.18,1.12),(.82,.92),(1,.83)])
   for k in [.16,.61]:
    p=V(a).lerp(V(b),k);v=(V(b)-V(a))*.4
    tube(neck,A,p,p+v,.498,.43)
    tube(neck,B,p,p+v*.19,.51)
    tube(neck,B,p+X*.39,p+V((.67,.27,.39)),.112,.004,mir=True)
  face(neck)
  hull(j,B,[(0,-1.22,1.2,.43,.37),(0,-1.35,1.2,.37,.33)])
  hull(j,F,[(0,-1.34,1.2,.345,.31),(0,-1.389,1.2,.315,.27)])
  # inset furnace on the keel
  for i in range(5):
   x=(i-2)*.115;armor(j,E,(x,-1.397,.989),(x,-1.402,1.39-abs(i-2)*.024),.03,.047,1,.005)
 else:face(j)
 if bull or rhino:
  p=(0,l,z);tail=joint('Tail_Cable' if bull else 'Tail_Whip',j,p)
  cable(tail,F,[p,(0,l+.25,z-.03),(0,l+.42,z-.53),(0,l+.64,z-.83)],.073)
  for i in range(8):
   a=V((0,l+.197+i*.045,z-.015-.09*i))
   tube(tail,B if i==0 else F,a,a+V((0,.041,-.078)),.096,.083)
  for x in [-.078,0,.078]:tube(tail,S,(0,l+.63,z-.82),(x,l+.85,z-1.03),.066,.004)
 else:
  prev=j;n=5 if dragon else 4
  for i in range(n):
   def tip(k):
    t=k/n;return V((0,l*.85+t*(2.23 if dragon else 1.054),z-(.95 if dragon else .57)*sin(t*1.94)))
   a,b=tip(i),tip(i+1);r=(.327 if dragon or turtle else .184)*(1-.106*i)
   tail=joint('Tail_Seg'+str(i+1),prev,a);prev=tail
   tube(tail,F,a,b,r,r*.9)
   armor(tail,A,a.lerp(b,.09),a.lerp(b,.88),r*1.19,r*1.18,.88)
   tube(tail,B,a,a.lerp(b,.12),r*1.075)
   if dragon:tube(tail,B,a+Z*r*.9,a+Z*r*1.97+Y*.21,r*.48,.006)
  if dragon:
   axle(tail,b,.19,.173)
   for v in (X,-X,Z,Y):tube(tail,B,b,b+v*.43,.147,.007)
   sock(tail,'Tail_Smash',b+Y*.43)
  elif wolf:
   stack(tail,b,b+Y*.24,.102);sock(tail,'Tail_Flame',b+Y*.24)
  else:tube(tail,A,b,b+Y*.31,.163,.007)
def carapace(j):
 loft(j,F,[[V((rx*sin(i*pi/24),ry*cos(i*pi/24),z)) for i in range(48)] for z,rx,ry in [(.43,.91,1.14),(.62,1.32,1.49),(.96,1.31,1.43),(1.32,1.12,1.23),(1.56,.82,.90),(1.68,.56,.59)]],.012)
 # polygonal dome with radial courses of overlapping interlocking panels
 for k in range(3):
  n=10 if k<2 else 8
  def loc(t,z,dr=0):
   r=math.sqrt(max(.02,1-((z-.65)/1.26)**2))+dr
   return V((1.43*r*sin(t),1.635*r*cos(t),z))
  z=.68+k*.309
  for i in range(n):
   a=(i+(k%2)*.5)*2*pi/n;u=pi/n
   vs=[loc(a+x*u,z+y) for x,y in [(-.97,.079),(-.97,.245),(0,.39),(.97,.245),(.97,.079),(0,-.073)]]
   panel(j,A,vs,(-.119*sin(a),-.119*cos(a),-.105),.022)
   if not k:
    panel(j,D,[loc(a+x*u,z+y,.008) for x,y in [(-.98,.09),(-.98,.016),(0,-.134),(0,-.06)]],(-.04*sin(a),-.04*cos(a),-.032),.004)
   for x in [-.75,.75]:
    p=loc(a+x*u,z+.155);v=V((p.x,p.y,p.z-.56)).normalized()
    tube(j,S,p-v*.16,p+v*.009,.031,b=.004)
   if i%2 and k==1:
    a0=loc(a,z+.16,-.13);dir=V((sin(a),cos(a),.74)).normalized()
    tube(j,F,a0,a0+dir*.24,.184,.137)
    tube(j,S,a0+dir*.19,a0+dir*.52,.14,.004)
 for s in [-1,1]:
  p=V((s*.74,.68,1.23));q=p+V((s*.31,.32,.52))
  stack(j,p,q,.117)
  sock(j,'Shell_Exhaust_'+('L' if s==1 else 'R'),q);sock(j,'Exhaust_0'+('1' if s==1 else '2'),q)
 turret=joint('Turret_Yaw',j,(0,0,1.52))
 shaft(turret,B,(0,0,1.47),(0,0,1.77),.69,[(0,1),(.44,1),(.68,.84),(1,.68)])
 hull(turret,A,[(0,-.39,1.87,.32,.14),(0,0,1.94,.49,.31),(0,.43,1.89,.42,.245),(0,.58,1.83,.32,.176)])
 axle(turret,(0,0,2),.212,.49)
 barrel=joint('Mortar_Barrel',turret,(0,0,2))
 a=V((0,0,2));v=V((0,-1.08,.36))
 shaft(barrel,F,a,a+v,.234,[(0,1.36),(.29,1.36),(.33,1),(.96,1),(1,.91),(.99,.71),(.43,.71)])
 for t,end,r,m in [(.1,.5,1.22,A),(.49,.57,1.22,B),(.57,.85,1.01,S),(.83,.98,1.16,B)]:
  shaft(barrel,m,a+v*t,a+v*end,.234*r,[(0,.96),(.09,1),(.97,1),(1,.95),(.99,.79),(.02,.79)])
 for n in ['Mortar_Muzzle','Weapon_L','Weapon_R']:sock(barrel,n,a+v)
def wings(j):
 def p(x,z):return V((x,-.16+(x-.47)*.32,z))
 sh=p(.49,1.86);el=p(1.23,3.61);wrist=p(2.16,4.12)
 for s,fn in [('L',lambda v:v),('R',mirror)]:
  a=joint('Wing_'+s,j,fn(sh));b=joint('Wing_Arm_'+s,a,fn(el));c=joint('Wing_Fan_'+s,b,fn(wrist))
  sock(c,'Wing_Tip_'+s,fn(p(3.38,4.36)))
  if s=='R':continue
  for pin,start,end,r in [(a,sh,el,.154),(b,el,wrist,.104),(c,wrist,p(3.02,4.36),.059)]:
   armor(pin,A,start,end,r,r*1.1,.62);piston(pin,start-Y*r,end-Y*r,r*.4)
   tube(pin,B,start-Y*r*1.35,start+Y*r*1.35,r*1.24)
   tube(pin,F,start-Y*r*1.52,start-Y*r*1.32,r*.78)
  tube(c,B,p(2.95,4.32),p(3.38,4.36),.08,.003)
  tube(b,B,el,el+V((-.14,-.08,.39)),.128,.004)
  contour=[(3.34,4.36),(2.99,3.63),(3.24,3.13),(2.69,2.61),(2.53,1.96),(1.87,2.42),(1.54,1.72),(.99,2.16),(.53,1.88)]
  pts=list(map(lambda t:p(*t),contour))
  for i in range(8):
   pin=c if i<2 else b
   base=wrist if i<2 else el
   left,right=pts[i:i+2]
   mid=left.lerp(right,.5).lerp(base,.13)
   panel(pin,'Lava',[base,left,mid,right],(0,.048,0),.006)
   if not i:panel(b,'Lava',[el,wrist,pts[2]],(0,.041,0),.006)
   if i%2==0:
    tube(pin,F,base,left,.081,.019);tube(pin,B,base-Y*.056,left-Y*.027,.033,.009)
    tube(pin,B,left.lerp(base,.13),left+(left-base).normalized()*.18,.06,.003)
   cable(pin,F,[left,mid,right],.021)

def bake():
 # Mirror complete articulated left-hand groups onto independent right-hand pivots.
 for (j,m,b,mir),(verts,faces) in list(batch.items()):
  if j.endswith('L') and j[:-1]+'R' in tree and not mir:
   batch[j[:-1]+'R',m,b,False]=([mirror(v) for v in verts],[f[::-1] for f in faces])
 pts=[v for geo in batch.values() for v in geo[0]]
 lo=V([min(v[i] for v in pts) for i in range(3)]);hi=V([max(v[i] for v in pts) for i in range(3)])
 length,height={'01':(4.5,2.8),'06':(4.6,2.8),'19':(4.2,2.3),'26':(3.8,2.3),'29':(6.5,4.5)}[ID]
 span=hi-lo;scale=V((length/(2*max(abs(lo.x),hi.x)) if ID=='29' else 1,length/span.y if ID!='29' else 1,height/span.z))
 print('Scale',scale,lo,hi,flush=True)
 def tr(p):return V((p.x*scale.x,p.y*scale.y,(p.z-lo.z)*scale.z))
 objs={}
 for name,parent in tree.items():
  ob=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(ob)
  ob.empty_display_size=.062;ob.parent=objs.get(parent);ob.location=tr(piv[name])-tr(piv[parent]) if parent else V((0,0,0));objs[name]=ob
 mats={key:material(key) for key in sorted({k[1] for k in batch}|{W})}
 raw=[]
 for (j,m,b,mir),(verts,faces) in batch.items():
  me=bpy.data.meshes.new(m);origin=tr(piv[j]);me.from_pydata([tr(v)-origin for v in verts],[],faces);me.update()
  bm=bmesh.new();bm.from_mesh(me)

  bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
  for e in bm.edges:e.smooth=e.calc_face_angle(0)<.54
  for f in bm.faces:f.smooth=True
  bm.to_mesh(me);bm.free()
  me.materials.append(mats[m])
  ob=bpy.data.objects.new(j+'_'+m,me);ob.parent=objs[j];bpy.context.collection.objects.link(ob)
  if mir:
   mod=ob.modifiers.new('Paired','MIRROR');mod.mirror_object=objs['Root_Boss'];mod.use_mirror_merge=False
  if b:
   mod=ob.modifiers.new('Machined edge','BEVEL');mod.width=b;mod.segments=3 if m==A else 2;mod.angle_limit=.51
   mod.harden_normals=True
   if m in (A,F) and b>.009:
    me.materials.append(mats[W]);mod.material=1
   mod=ob.modifiers.new('Plate normals','WEIGHTED_NORMAL');mod.keep_sharp=True;mod.weight=65
  raw.append((ob,m,j))
 bpy.context.view_layer.update()
 deps=bpy.context.evaluated_depsgraph_get()
 baked=[]
 for ob,m,j in raw:
  me=bpy.data.meshes.new_from_object(ob.evaluated_get(deps),depsgraph=deps)
  bm=bmesh.new();bm.from_mesh(me)
  if any(e.calc_length()<.000001 for e in bm.edges):
   bmesh.ops.dissolve_degenerate(bm,edges=bm.edges[:],dist=.000001)
   bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(me)
  bm.free()
  uv=me.uv_layers.new(name='Surface')
  for f in me.polygons:
   normal=f.normal;ax=max(range(3),key=lambda k:abs(normal[k]))
   for k in f.loop_indices:
    x,y,z=me.vertices[me.loops[k].vertex_index].co+tr(piv[j])
    u,v=[(y,z),(x,z),(x,y)][ax]
    if m=='Horn':
     h={'01':(1.6,2.5),'06':(1.25,2.95),'29':(2.43,3.27)}[ID]
     u=x*.43+y*.19;v=min(.993,max(.01,(z-h[0])/(h[1]-h[0])))
    elif m=='Lava':u,v=x*.43,z*.43
    else:
     freq=1.12 if m==D else .74
     u*=freq;v*=freq
    uv.data[k].uv=(u,v)
  baked.append((ob,me))
 for ob,me in baked:
  ob.modifiers.clear();ob.data=me
 bpy.context.view_layer.update()
 # One mesh per moving node, retaining normal splits and UV islands
 for name,ob in objs.items():
  meshes=[o for o in ob.children if o.type=='MESH']
  if len(meshes)>1:
   with bpy.context.temp_override(active_object=meshes[0],selected_editable_objects=meshes):
    bpy.ops.object.join()
  if meshes:meshes[0].name='Skin_'+name
 bpy.context.view_layer.update()
 return objs
def photos(objs):
 sc=bpy.context.scene
 sc.render.engine='CYCLES';sc.cycles.samples=10;sc.cycles.denoiser="OPTIX";sc.cycles.use_denoising=True;sc.cycles.max_bounces=3
 prefs=bpy.context.preferences.addons['cycles'].preferences
 try:
  prefs.compute_device_type='OPTIX';prefs.refresh_devices()
  for device in prefs.devices:device.use=device.type=='OPTIX'
  if any(d.use for d in prefs.devices):sc.cycles.device='GPU'
 except:pass
 sc.render.resolution_percentage=100;sc.render.resolution_x=1440;sc.render.resolution_y=1215
 sc.render.image_settings.file_format='PNG';sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
 sc.world=bpy.data.worlds.new('Cool grey');sc.world.use_nodes=True
 bg=sc.world.node_tree.nodes['Background'];bg.inputs[0].default_value=(.65,.72,.82,1);bg.inputs[1].default_value=.74
 def aim(o,p,t):o.location=p;o.rotation_euler=(t-p).to_track_quat('-Z','Y').to_euler()
 pts=[o.matrix_world@V(v) for o in sc.objects if o.type=='MESH' for v in o.bound_box]
 center=V([(min(v[k] for v in pts)+max(v[k] for v in pts))*.5 for k in range(3)])
 for a,watts,d,c in [((-4,-5,7),830,4,(1,.88,.73)),((5,-3,4),560,4,(.72,.84,1)),((0,5,6),1080,3,(1,.87,.71))]:
  lamp=bpy.data.lights.new('Softbox','AREA');lamp.energy=watts;lamp.size=d;lamp.color=c
  o=bpy.data.objects.new('Softbox',lamp);sc.collection.objects.link(o);aim(o,V(a)+center,center)
 mesh=bpy.data.meshes.new('Backdrop');mesh.from_pydata([(-80,-80,0),(80,-80,0),(80,80,0),(-80,80,0)],[],[(0,1,2,3)])
 floor=bpy.data.objects.new('Backdrop',mesh);sc.collection.objects.link(floor);floor.location.z=-.004
 camera=bpy.data.cameras.new('Studio');camera.type='ORTHO';cam=bpy.data.objects.new('Studio',camera);sc.collection.objects.link(cam);sc.camera=cam
 for i,dir in enumerate([(0,-1,0),(1,0,0),(0,1,0),(1,-1,.83)]):
  aim(cam,center+V(dir).normalized()*15,center)
  if not i:
   bpy.context.view_layer.objects.active=objs['Root_Boss'];bpy.ops.wm.save_as_mainfile(filepath=str(P/f'assets/blend/boss_{ID}.blend'),compress=True)
  projected=[cam.rotation_euler.to_matrix().transposed()@(v-center) for v in pts]
  camera.ortho_scale=2.34*max(max(abs(p.x),abs(p.y)*1280/1080) for p in projected)
  sc.render.filepath=str(T/f'{ID}_{i}.png')
  bpy.ops.render.render(write_still=True)
def build(code):
 global ID,batch,piv,tree,E
 ID=code
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.preferences.filepaths.save_version=0
 E='Ice' if ID=='26' else 'Heat'
 batch=defaultdict(lambda:([],[]));piv={};tree={}
 joint('Root_Boss',None,(0,0,0));trunk();objs=bake();photos(objs)

