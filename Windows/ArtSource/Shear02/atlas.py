from pathlib import Path
import bpy,bmesh,math,struct,json,collections
from math import sin,cos,pi
from mathutils import Vector,Matrix
s=Path(__file__).resolve().parent
u=s.parents[1]/'Assets/Demo/Resources/NightShift/Shear02'
bpy.ops.wm.read_factory_settings(use_empty=True)
pal=dict(D='90623e',T='bf8e57',Y='f6af19',K='223042',B='165bae',W='dceafa',S='99afbf',N='0c1522',A='536375',R='da4522',C='23ffff',F='ff6512',L='fff2bd',G='42ffc5')
mats=[]
maps={}
for name in ('Diffuse','nor_gl','arm'):
 t=bpy.data.images.load(str(u/'Coat'/(name+'.jpg')));t.pack();maps[name]=t
 if name!='Diffuse':t.colorspace_settings.name='Non-Color'
for n,c in pal.items():
 m=bpy.data.materials.new(n);m.use_nodes=True;mats.append(m)
 m.diffuse_color=tuple((int(c[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
 tree=m.node_tree;bs=tree.nodes.get('Principled BSDF')
 def node(id):return tree.nodes.new('ShaderNode'+id)
 def wire(a,b):tree.links.new(a,b)
 def tex(n):
  a=node('TexImage');a.image=maps[n];return a.outputs[0]
 mix=node('MixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.45;mix.inputs[1].default_value=m.diffuse_color
 wire(tex('Diffuse'),mix.inputs[2]);wire(mix.outputs[0],bs.inputs['Base Color'])
 a=node('NormalMap');wire(tex('nor_gl'),a.inputs[1]);wire(a.outputs[0],bs.inputs['Normal'])
 a=node('SeparateColor');wire(tex('arm'),a.inputs[0]);wire(a.outputs[1],bs.inputs['Roughness']);wire(a.outputs[2],bs.inputs['Metallic'])
 if n in 'CFLG':bs.inputs['Emission Color'].default_value=m.diffuse_color;bs.inputs['Emission Strength'].default_value=3
groups={};report={}
def part(key='Body',pivot=(0,0,0)):
 global key0
 key0=key
 if key not in groups:groups[key]=([],[],[],Vector(pivot))
def mesh(pts,fs,m):
 v,f,c,p=groups[key0];o=len(v);v.extend(pts);f.extend([tuple(i+o for i in face) for face in fs]);c.extend([list(pal).index(m)]*len(fs))
def loft(rings,m):
 n=len(rings[0]);last=n*(len(rings)-1)
 mesh(sum(rings,[]),[tuple(range(n-1,-1,-1)),tuple(range(last,last+n))]+[(a+i,a+(i+1)%n,a+n+(i+1)%n,a+i+n) for a in range(0,last,n) for i in range(n)],m)
def hull(x,y,z,w,d,h,m,lean=0,taper=.83,angle=0):
 r=Matrix.Rotation(angle,3,'Z')
 silhouette=[(-.68,-1),(.68,-1),(1,-.54),(1,.68),(.74,1),(-.74,1),(-1,.68),(-1,-.54)]
 loft([[Vector((x,y+lean*q,z+h*q))+r@Vector((i*w*t/2,j*d*t/2,0)) for i,j in silhouette] for q,t in [(-.5,.84),(-.32,1),(.26,1),(.5,taper)]],m)
def axle(a,b,r,m,n=16,profile=None):
 n=max(n,48 if r>.18 else 32);a=Vector(a);b=Vector(b);axis=b-a;R=axis.to_track_quat('Z','Y').to_matrix()
 loft([[a+axis*q+R@Vector((r*t*cos(i*2*pi/n),r*t*sin(i*2*pi/n),0)) for i in range(n)] for q,t in (profile or [(0,.83),(.08,1),(.92,1),(1,.83)])],m)
def piston(a,b,r):
 a=Vector(a);b=Vector(b)
 axle(a,b,r*.6,'S');axle(a,a.lerp(b,.61),r,'K')
 for t in [.11,.51]:axle(a.lerp(b,t),a.lerp(b,t+.061),r*1.15,'Y')
def hose(points,r,m):
 for a,b in zip(points,points[1:]):axle(a,b,r,m,9,[(0,1),(1,1)])
def fan(x,y,z,r):
 axle((x,y,z-.15),(x,y,z),r,'S',24)
 axle((x,y,z),(x,y,z+.023),r*.85,'N',24)
 for j in range(10):
  a=j*pi/5;hull(x+.55*r*cos(a),y+.55*r*sin(a),z+.035,r*.58,r*.16,.049,'A',angle=a+.42)
 axle((x,y,z),(x,y,z+.08),r*.24,'F')
def mark(text,x,y,z,size):
 curve=bpy.data.curves.new(text,'FONT');curve.body=text;curve.align_x='CENTER';curve.align_y='CENTER';curve.size=size;curve.extrude=.003
 ob=bpy.data.objects.new(text,curve);bpy.context.collection.objects.link(ob);bpy.context.view_layer.update()
 me=bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
 mesh([(-v.co.x+x,v.co.y+y,v.co.z+z) for v in me.vertices],[tuple(f.vertices) for f in me.polygons],'W');bpy.data.objects.remove(ob,do_unlink=True)
def teeth(x,y,z,r):
 ring=[]
 for i in range(28):
  for j,t in [(0,.86),(.69,1),(.82,.86)]:
   a=(i+j)*pi/14;ring.append((x+r*t*cos(a),y+r*t*sin(a)))
 loft([[(a,b,z+h) for a,b in ring] for h in (-.027,.027)],'S')
 for k,m in [( .8,'F'),(.71,'A'),(.5,'N'),(.24,'Y')]:
  axle((x,y,z),(x,y,z+.1-.08*k),r*k,m,32)
 for j in range(8):
  a=j*pi/4;u=x+.57*r*cos(a);v=y+.57*r*sin(a);axle((u,v,z+.046),(u,v,z+.07),r*.075,'K',8)
def mech(id):
 part()
 bot=id=='Saw';boss=id=='Titan';blue=id=='Rivet';elite=id=='Crusher'
 paint='B' if blue else 'Y' if not elite else 'R'
 h=.87 if bot else 1.93
 if not bot:
  hull(0,0,1.04,1.26,.91,.56,'K')
  for j in [-1,1]:
   x=.49*j;part('Foot'+str(j),(x,0,1.14))
   hull(x,-.14,.19,.75,1.17,.36,'K');hull(x,-.34,.36,.69,.87,.29,paint,-.14)
   piston((x,.29,.27),(x,.08,1.24),.16)
   hull(x,-.08,.78,.57,.67,.77,'A',-.17)
   hull(x,-.39,.76,.51,.32,.63,'W' if blue else paint,-.15)
   axle((x-.36,-.22,.84),(x+.36,-.22,.84),.184,'S')
   for l in range(3):hull(x,-.58,.63+l*.098,.37,.055,.047,'N')
  part()
 hull(0,0,h,1.69,1.53,1.18 if not bot else .77,'N',-.14)
 hull(0,.04,h+.13,1.82,1.47,.83 if not bot else .68,paint,-.18)
 hull(0,-.21,h+.49,1.16,1.09,.32,'K')
 mark('S-02' if boss else 'H-7' if elite else 'R-4' if blue else '02',0,-.25,h+.67,.34)
 hull(0,-.75,h+.26,1.2,.71,.49,'A',.12)
 hull(0,-.96,h+.29,1.05,.47,.339,'N')
 for j in [-1,1]:
  hull(j*.212,-1.075,h+.39,.38,.25,.124,'C' if not elite else 'F',angle=-j*.18)
  hull(j*.665,-.59,h+.29,.466,.81,.44,paint,.16,angle=j*.26)
  for k in range(4):hull(j*.69,-.63+.11*k,h+.515,.253,.052,.036,'K',angle=j*.19)
  hose([(j*.61,.24,h+.21),(j*.97,.48,h+.16),(j*1.13,.31,h-.15),(j*.88,.09,h-.26)],.059,'K')
  if bot:
   hull(j*.75,.34,h,.62,1.27,.63,'K')
   axle((j*.73,.39,h),(j*.73,1.12,h),.25,'A')
   axle((j*.73,1.1,h),(j*.73,1.24,h),.173,'C')
   piston((j*.35,0,.88),(j*.91,-.73,.49),.126)
   part('Rotor'+str(j),(j*.91,-.73,.45));teeth(j*.91,-.73,.45,.81);part()
   continue
  x=j*1.19
  hull(j*.67,.66,h+.32,.9,.83,1.35,'A')
  for k in range(5):hull(j*.68,.68,h+.06+.153*k,.94,.9,.075,'K')
  part('Fan'+str(j),(j*.67,.66,h+1));fan(j*.67,.66,h+1,.46);part()
  axle((j*.52,0,h),(j*1.51,0,h),.33,'S')
  hull(x,.05,h+.34,1.03,1.38,.83,'W' if blue or j==-1 else paint,.15)
  hull(x,.04,h+.77,.87,1.11,.12,'K')
  for q in range(5):hull(x,-.34+.17*q,h+.85,.59,.083,.085,'A',angle=.14)
  for q in [-1,1]:
   axle((x+q*.33,-.42,h+.68),(x+q*.33,-.42,h+.85),.066,'S',8)
  if boss:
   part('Beacon'+str(j),(x,.28,h+.97));hull(x,.28,h+.97,.67,.21,.216,'F');part()
  for side in [-1,1]:
   for q in [-1,1]:
    axle((x+side*.32,.33*q,h+.76),(x+side*.32,.33*q,h+.866),.054,'S',8)
   hull(x+side*.467,.01,h+.39,.087,.89,.34,'K')
  if elite:
   hull(x,.075,h+.96,1.16,1.25,.26,'R')
   for q in range(5):hull(x,-.26+q*.163,h+1.106,.71,.062,.045,'F' if q%2 else 'K')
  if boss:
   for q in range(4):
    hull(x,-.401+q*.156,h+.916,.68,.054,.052,'Y')
   hose([(x*.9,.17,h+.76),(x*1.44,.19,h+.58),(x*1.48,-.53,1.9),(x*1.36,-.92,1.62)],.075,'S')
  part('Arm'+str(j),(x,0,h))
  piston((x,.17,h),(x*1.24,-.62,1.18),.24)
  hull(x*1.19,-.55,1.39,.71,1.21,.74,'A')
  X=x*1.31
  if blue and j==1:
   axle((X,.06,1.51),(X,-2.06,1.51),.431,'B',20)
   for q in range(6):axle((X,-.89-.16*q,1.51),(X,-.96-.16*q,1.51),.46,'K')
   axle((X,-1.98,1.51),(X,-2.16,1.51),.38,'S')
   hull(X,-2.07,1.77,.34,.24,.16,'F')
   axle((X,-.62,1.91),(X,.51,1.91),.26,'W')
  else:
   hull(X,-1,1.37,.94,1.19,.82,paint,-.23)
   axle((X,-1.38,1.13),(X,-1.38,1.89),.32,'K')
   axle((X,-1.38,1.84),(X,-1.38,1.96),.19,'F')
   for k in [-1,1]:
    long=boss and j==1
    length=2.44 if long else 1.18
    part(('JawR' if j>0 else 'JawL')+str(k),(X,-1.38,1.46))
    pts=[(0,0),(.34,.1),(.67,.39),(.52,.75),(.1,1),(.24,.59),(.16,.37),(0,.2)]
    if k>0:pts.reverse()
    loft([[(X+k*(u*t+.04),-1.38-v*length,1.48+dz) for u,v in pts] for dz,t in [(-.17,.83),(-.11,1),(.11,1),(.19,.76)]],'S' if long else 'A')
    hose([(X+k*.08,-1.57,1.68),(X+k*.25,-1.38-length*.53,1.68),(X+k*.14,-1.38-length*.92,1.68)],.041,'F' if long else 'C')
    piston((X+k*.31,-1,1.75),(X+k*.48,-1.38-length*.39,1.68),.085)
  part()
 if not bot:
  hull(0,-.73,1.65,1.23,.44,.4,'K')
  for k in range(5):hull((k-2)*.21,-.971,1.65,.123,.047,.32,'Y',angle=.3)
  axle((0,-.86,1.87),(0,-1.11,1.87),.197,'C')
  if blue:axle((-1.14,-.39,2.23),(-1.14,-.78,2.23),.27,'L')
def prop(id):
 part()
 if id=='Rack':
  for j in range(-2,3):
   x=j*.84
   hull(x,0,1.49,.86,1.22,2.98,'A')
   hull(x,-.615,1.5,.813,.15,2.84,'B' if j%3 else 'W')
   for k in range(5):hull(x,-.7,2.19+.088*k,.48,.08,.055,'N')
   hull(x-.19,-.719,1.41,.105,.092,.38,'S')
   hull(x+.13,-.69,1.93,.28,.065,.115,'C')
  hull(0,0,3.03,4.26,1.27,.11,'S')
 elif id=='Bench':
  hull(0,0,1.32,5.3,1.94,.26,'S')
  hull(0,.71,2.34,5.44,.29,2.74,'B')
  for j in [-1,1]:
   hull(1.86*j,0,.61,1.48,1.83,1.22,'A')
   for k in range(3):hull(1.86*j,-.93,.33+.33*k,1.04,.09,.078,'Y')
  hull(0,.19,2.31,2.23,.44,1.48,'N',.39)
  for k in range(5):hull(-.24+.06*k,-.19+.067*k,1.91+.22*k,1.17+.19*sin(k),.065,.068,'C')
  for j in [-1,1]:
   for k in range(4):
    x=j*(1.44+k*.28)
    piston((x,.43,1.87+k*.11),(x,.43,3.16),.09)
  hull(0,-.59,1.48,1.76,.56,.095,'K')
  for i in range(7):hull((i-3)*.21,-.62,1.55,.135,.19,.07,'S')
  hull(0,.44,3.71,5.48,.9,.18,'Y')
 elif id=='Blower':
  for j in [-1,1]:
   axle((j*.94,0,.12),(j*.94,0,2.22),.135,'Y')
   hull(j*.94,0,.12,.52,1.6,.24,'K')
  axle((0,-.38,2),(0,.6,2),1.19,'B',36)
  axle((0,-.396,2),(0,-.43,2),1.07,'N',36)
  for j in range(8):
   a=j*pi/4
   axle((.22*cos(a),-.49,2+.22*sin(a)),(.98*cos(a+.21),-.49,2+.98*sin(a+.21)),.165,'S',8)
  axle((0,-.71,2),(0,-.39,2),.288,'Y')
  for j in range(-4,5):
   y=.215*j;span=math.sqrt(1.05-y*y)
   axle((y,-.72,2-span),(y,-.72,2+span),.021,'A',6)
 elif id=='Bin':
  loft([[(x*w,y*d,h) for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]] for w,d,h in [(1.3,.94,0),(1.63,1.17,1.58),(1.67,1.23,1.72),(1.56,1.12,1.72),(1.47,1.02,1.12)]],'B')
  for j in range(26):hull(1.13*sin(j*23),.62*cos(j*7),1.24+j*.019,.81,.33,.13,'A' if j%2 else 'S',angle=j*.39)
  for j in range(-3,4):hull(j*.36,-1.16,1.42,.23,.12,.34,'Y')
 elif id=='Pallet':
  for j in [-1,0,1]:hull(j*.94,0,.15,.28,2.22,.3,'A')
  for j in range(-3,4):hull(0,j*.31,.32,2.57,.306,.16,'T')
  for j in [-1,1]:
   for k in [-1,1]:
    x=j*.581;y=k*.48
    hull(x,y,1.03,1.15,.96,1.28,'T',taper=.97)
    hull(x,y,1.68,.135,.94,.047,'K')
    hull(x+.22,y,1.684,.28,.32,.044,'W')
  for k in range(2):hull(0,0,1.03+k*.38,2.37,1.98,.09,'K')
 elif id=='Scanner':
  for j in [-1,1]:
   hull(j*2.37,0,1.91,.56,1.3,3.82,'B')
   hull(j*2.37,-.67,2.14,.156,.082,2.21,'C')
   hull(j*2.37,0,.38,.88,1.67,.76,'Y')
  hull(0,0,3.91,5.44,1.4,.6,'W')
  hull(0,-.69,3.91,3.8,.16,.18,'C')
  hull(0,-.7,.086,4.15,2.73,.17,'A')
  for j in [-1,1]:hull(j*1.72,-.73,.181,.086,2.44,.038,'Y')
 elif id=='Headers':
  for j in range(4):
   r=[.39,.225,.36,.18][j];z=1.55+j*.81
   axle((-6,0,z),(6,0,z),r,['B','S','Y','B'][j],20)
   for a in [-5,-1.51,4.22]:axle((a-.13,0,z),(a+.13,0,z),r*1.28,'A')
   for k in [-1,1]:hose([(6*k,0,z),((6.51+j*.64)*k,0,z),((6.51+j*.64)*k,0,0)],r,['B','S','Y','B'][j])
  for k in [-1,1]:hull(4.22*k,.28,2.13,.34,.81,4.26,'K')
 elif id=='Coils':
  hull(0,0,.22,6,2.4,.42,'A')
  for i in [-1,0,1]:
   x=1.87*i;r=.85 if i else 1.01
   for j in range(7):
    axle((x,-.96-j*.008,1.29),(x,.94,1.29),r-j*.083,'S' if j%2==0 else 'A',48)
   axle((x,-1.053,1.29),(x,-.98,1.29),.36,'N')
   for j in [-1,1]:axle((x,.48*j,1.29),(x,.48*j+.067,1.29),r+.015,'Y',40)
 elif id=='Lift':
  hull(0,.45,.86,2.21,3,1.23,'Y',.26);hull(0,.19,1.32,1.91,1.83,.28,'K')

  for j in [-1,1]:
   for k in [-1,1]:
    axle((j*.88,k*.97,.51),(j*1.31,k*.97,.51),.51,'K',24)
    axle((j*1.29,k*.97,.51),(j*1.33,k*.97,.51),.276,'S')
    axle((j*.92,k*.96,1.18),(j*.92,k*.96,2.97),.085,'Y',8)
   hull(j*.71,-1.46,1.74,.29,.31,3.46,'A')
   piston((j*.44,-1.4,.21),(j*.44,-1.4,3.15),.14)
   hull(j*.64,-2.37,.26,.27,2.22,.19,'S')
  [hull(q*.921,0,3.02,.33,2.38,.23,'Y') for q in [-1,1]];[hull(0,q*1.061,3.02,2.11,.27,.23,'Y') for q in [-1,1]];[hull(i*.31,0,3.02,.127,2.27,.19,'K') for i in range(-2,3)];hull(0,-1.46,2.99,1.76,.33,.29,'K')
 elif id=='Press':
  hull(0,0,.48,8.71,4,.96,'K');hull(0,0,1.11,7.6,3.89,.44,'S')
  for j in [-1,1]:
   hull(j*3.32,0,3.96,1.28,3.66,6.76,'B')
   for k in [-1,1]:piston((j*2.42,k*1.21,1.23),(j*2.42,k*1.21,6.63),.26)
   hose([(j*3.22,0,7),(j*4.11,.12,6.73),(j*4.41,.14,5.71),(j*4.41,.14,2.17),(j*3.42,.22,1.44)],.16,'K')
   axle((j*1.11,0,3.61),(j*1.11,0,7.66),.674,'S')
  hull(0,0,6.82,8.45,4.14,1.53,'Y')
  hull(0,0,3.46,5,3.27,1.09,'Y')
  for j in range(13):hull((j-6)*.35,-1.65,3.46,.18,.14,.79,'K',.21)
  hull(0,-2.06,6.81,3.6,.11,.18,'C')
  mark('PRESS  02',0,-.74,7.625,.81)
 elif id=='Cooler':
  for j in [-1,1]:
   x=j*1.3
   axle((x,0,0),(x,0,4.57),1.21,'W',32,[(0,.71),(.08,1),(.88,1),(.98,.68),(1,.29)])
   for h in [.48,1,3.41,3.85]:axle((x,0,h),(x,0,h+.19),1.26,'B',32)
   fan(x,0,4.68,.86)
   axle((x,-1,2.62),(x,-1.38,2.62),.44,'K')
   axle((x,-1.37,2.62),(x,-1.41,2.62),.34,'W')
   hose([(x,-1.44,2.62),(x+.19,-1.44,2.8)],.03,'R')
   hose([(x,1,3.31),(x,1.7,3.31),(x,1.7,.2)],.26,'Y')
 elif id=='Aid':
  hull(0,0,1.56,2.37,1.43,3.12,'W',.24)
  hull(0,-.71,1.92,1.99,.28,1.79,'K',.23)
  for w,h in [(.29,1.26),(1.22,.29)]:hull(0,-.9,1.91,w,.23,h,'G')
  hull(0,-.96,1,2.42,.78,.23,'A')
  for i in range(7):hull((i-3)*.23,-1.04,1.14,.16,.16,.07,'C')
 elif id=='Gallery':
  hull(0,0,3,14,2.63,.7,'A')
  for j in [-1,1]:
   hull(5*j,0,1.53,.94,2.17,3.06,'B')
   hull(5*j,0,4.45,3.73,2.22,2.54,'W')
   hull(5*j,-1.05,4.64,3.44,.26,1.34,'K')
   for i in range(5):hull(5*j+(i-2)*.59,-1.22,4.64,.48,.13,1.02,'C')
  for i in range(-7,8):axle((i,-1.19,3.27),(i,-1.19,4.28),.061,'Y',8)
  for z in [3.82,4.27]:axle((-7,-1.19,z),(7,-1.19,z),.058,'Y',8)
 elif id=='Roll':
  for j in [-1,1]:hull(0,j*1.12,.62,7,.24,1.24,'B')
  for i in range(15):axle(((i-7)*.45,-1.17,1.12),((i-7)*.45,1.17,1.12),.211,'S')
 elif id=='Beacon':
  axle((0,0,0),(0,0,1.11),.39,'Y',12,[(0,1),(.12,1),(.17,.72),(.98,.13),(1,.12)])
  axle((0,0,.41),(0,0,.59),.197,'W',12,[(0,1.16),(1,.89)])
 elif id=='Ring':
  for j in range(120):
   t=pi*j/60
   hull(7.9*cos(t),7.9*sin(t),.028,.38 if j%5 else .86,.33,.021,'Y' if j%5 else 'W',angle=t)
  mark('S-02',0,-5,.045,1.82)

def band(x,y,z,r,thick,width,m,axis='Y',n=48):
 def pt(a,d,k):
  v=r+k*thick
  return (x+cos(a)*v,y+d*width,z+sin(a)*v) if axis=='Y' else (x+cos(a)*v,y+sin(a)*v,z+d*width)
 mesh([pt(i*2*pi/n,d,k) for i in range(n) for d,k in [(-.5,0),(-.5,1),(.5,1),(.5,0)]],[(4*i+j,4*i+(j+1)%4,4*((i+1)%n)+(j+1)%4,4*((i+1)%n)+j) for i in range(n) for j in range(4)],m)
def robot(id):
 part()
 if id=='Saw':
  mech(id)
  for i in [-1,1]:
   hull(.72*i,.44,1.23,.41,.95,.16,'Y',.23)
   for k in range(4):hull(.72*i,.18+.14*k,1.32,.31,.073,.05,'K')
  return
 if id=='Dash':
  # Dart chassis with swept rear stabilisers
  loft([[(i*w,y,z+j*h) for i,j in [(-1,0),(-.6,1),(.6,1),(1,0),(.72,-1),(-.72,-1)]] for y,z,w,h in [(-1.71,.6,.065,.07),(-.78,.86,.69,.32),(.41,.89,.74,.47),(1.06,.78,.38,.31)]],'W')
  hull(0,-.14,1.23,.74,1.18,.3,'R',.26)
  hull(0,-.71,1.13,.52,.43,.14,'C')
  for j in [-1,1]:
   piston((j*.34,-.38,.73),(j*1.3,.87,.55),.19)
   hull(j*.92,.43,.94,.48,2.21,.32,'B',angle=-.53*j)
   part('Jet'+str(j),(j*1.19,.94,.7))
   axle((j*1.19,.48,.71),(j*1.19,1.63,.71),.291,'N')
   fan(j*1.19,1.02,1.05,.39);part()
  return
 if id=='Medic':
  axle((0,0,.52),(0,0,1.34),.81,'W',48,[(0,.61),(.26,1),(.71,1),(1,.62)])
  band(0,0,1.17,.72,.087,.13,'G','Z')
  for i in range(6):
   a=pi*i/3+.31;x=cos(a);y=sin(a)
   part('Leg'+str(i),(x*.53,y*.53,.87))
   piston((x*.47,y*.47,.87),(x*1.39,y*1.39,1.18),.145)
   hull(x*1.36,y*1.36,1.18,.47,.57,.41,'B',angle=a)
   axle((x*1.42,y*1.42,1.17),(x*1.87,y*1.87,.03),.171,'K',32,[(0,1),(.3,1),(.97,.19),(1,.14)])
  part()
  for w,d in [(.18,.89),(.89,.18)]:hull(0,0,1.39,w,d,.09,'G')
  axle((0,-.56,.91),(0,-.92,.91),.23,'C')
  return
 if id=='Rivet':
  for j in [-1,1]:
   x=.396*j;part('Foot'+str(j),(x,0,1.45))
   hull(x,-.18,.153,.51,.91,.3,'K')
   piston((x,.14,.21),(x,-.21,.91),.138);piston((x,-.21,.91),(x,.13,1.61),.154)
   hull(x,-.26,.77,.43,.52,.66,'W',-.19)
   axle((x-.29,-.17,.92),(x+.29,-.17,.92),.17,'A')
  part()
  hull(0,0,1.65,.96,.81,.63,'K')
  hull(0,.01,2.27,1.27,1.15,1.16,'B',-.26)
  for k in range(5):hull(0,.37,2.19+.14*k,1.06,.63,.077,'S')
  hull(0,-.26,3.05,.84,.94,.56,'W')
  hull(0,-.68,3.06,.83,.37,.29,'N')
  hull(0,-.829,3.1,.64,.15,.17,'C')
  axle((-.38,.19,2.74),(-.49,.41,3.83),.041,'K')
  for j in [-1,1]:
   x=j*.893;part('Arm'+str(j),(x,0,2.38))
   hull(x,0,2.47,.68,1.11,.94,'W' if j<0 else 'B')
   piston((x,0,2.3),(x,-.65,1.64),.195)
   if j<0:
    hull(x,-.73,1.56,.59,.93,.62,'A')
    axle((x,-.42,2.49),(x,-.62,2.49),.2,'L')
   else:
    axle((x,.31,1.98),(x,-2.87,1.98),.234,'S')
    axle((x,-.49,1.98),(x,-1.94,1.98),.38,'K')
    for k in range(7):band(x,-.66-.183*k,1.98,.36,.048,.1,'B')
    band(x,-2.81,1.98,.21,.085,.24,'K');band(x,-2.93,1.98,.13,.082,.06,'F')
    axle((x+.19,-.55,1.89),(x+.87,-.55,1.89),.52,'Y')
    axle((x+.79,-.55,1.89),(x+.92,-.55,1.89),.38,'K')
    hose([(x,.26,2.43),(x+.69,.31,2.36),(x+.74,-.31,2.11)],.078,'N')
  return
 if id=='Guard':
  # shield carrier on twin crawler tracks
  hull(0,0,.78,2.33,2.65,.82,'A')
  hull(0,-.04,1.43,1.78,1.83,.93,'Y')
  hull(0,-.61,1.91,1.35,.76,.42,'N')
  hull(0,-.96,2.03,1.01,.19,.16,'F')
  fan(0,.49,1.97,.51)
  for j in [-1,1]:
   x=1.19*j
   part('Track'+str(j),(x,0,.54))
   hull(x,0,.59,.726,3.04,1.15,'N')
   for k in range(13):hull(x,(k-6)*.218,1.18,.85,.177,.13,'A')
   for k in range(4):axle((x,-1.02+.68*k,.56),(x+.42*j,-1.02+.68*k,.56),.33,'S')
   part('Arm'+str(j),(j*.71,-1.1,1))
   hull(j*.94,-1.51,1,1.87,.59,1.98,'B',angle=.26*j)
   for k in range(4):hull(j*(.35+.37*k),-1.71+.096*k,1.16,.14,.29,1.58,'Y')
  return
 # siege quadruped
 hull(0,0,1.42,3.18,2.34,1.39,'K')
 hull(0,-.29,2.1,2.94,1.86,.8,'R')
 hull(0,-1.09,2,.99,.77,.68,'N')
 band(0,-1.43,2.08,.25,.08,.25,'S')
 axle((0,-1.36,2.08),(0,-1.61,2.08),.21,'F')
 for j in [-1,1]:
  for k in [-1,1]:
   x=j*1.46;y=k*1.06
   part('Leg'+str((j+1)+(k+1)//2),(x,y,1.4))
   piston((x*.52,y*.48,1.39),(x*1.38,y*1.52,1.39),.25)
   hull(x*1.38,y*1.52,.94,1.06,1.09,1.24,'R',angle=j*k*.33)
   hull(x*1.49,y*1.69,.27,1.11,1.26,.51,'A',angle=j*k*.33)
  part()
  x=.84*j
  hull(x,.59,2.39,1.04,1.29,1.95,'A')
  for k in range(6):
   hull(x,.59,2.49+.165*k,1.19,1.38,.093,'K')
   hull(x,-.068,2.55+.165*k,.81,.14,.075,'F')
  fan(x,.59,3.46,.563)
  hull(x,-.64,2.53,1.14,.93,.31,'Y')
  part('Arm'+str(j),(1.38*j,-.23,2.08))
  piston((1.31*j,-.21,2.13),(1.69*j,-2.3,1.44),.372)
  X=1.61*j
  axle((X,-2.19,1.27),(X,-2.19,2.04),.51,'Y')
  axle((X,-2.19,2.01),(X,-2.19,2.14),.273,'K')
  for k in [-1,1]:
   part(('JawR' if j>0 else 'JawL')+str(k),(X,-2.19,1.63))
   loft([[(X+k*q,-2.19-y,z) for q,y in [(.06,0),(.42,0),(.84,.59),(.76,1.13),(.08,1.72),(.29,.86),(.21,.53)]] for z in [1.32,1.96]],'S')
   hose([(X+k*.32,-2.33,1.98),(X+k*.56,-2.94,1.98),(X+k*.24,-3.68,1.98)],.057,'F')

def refine(id):
 part()
 if id=='Lift':
  # open operator cell, seat, column, controls
  hull(0,.68,1.89,1.34,.26,1.26,'N',.21)
  hull(0,.17,1.51,1.24,1.06,.26,'K')
  axle((0,-.79,1.31),(0,-.53,2.07),.079,'A')
  band(0,-.53,2.08,.293,.047,.077,'N','Z')
  for i in range(3):axle((0,-.53,2.08),(.31*cos(i*2.094),-.53+.31*sin(i*2.094),2.08),.023,'A')
  for j in [-1,1]:
   x=.78*j
   for k in [-1,1]:
    for i in range(28):
     a=i*pi/14;v=Vector((1.117*j,.97*k+.502*cos(a),.514+.502*sin(a)))
     R=Matrix.Rotation(a,3,'X')
     loft([[v+R@Vector((u,t,w+.14*u)) for u,w in [(-.178,-.027),(.178,-.027),(.178,.027),(-.178,.027)]] for t in [-.026,.035]],'N')
    axle((1.31*j,.97*k,.51),(1.37*j,.97*k,.51),.123,'K')
   hose([(x,1.11,1.34),(x,1.14,2.77),(x,.91,2.98),(x,-.88,2.98),(x,-1.09,2.71),(x,-1.09,1.22)],.088,'A')
   hull(x,-1.07,2.84,.49,.38,.35,'K')
   axle((x,-1.18,2.84),(x,-1.32,2.84),.12,'L')
   hull(.599*j,-1.63,1.85,.097,.132,3.32,'S')
   for k in range(17):hull(j*.33,-1.551,.55+k*.145,.093,.146,.123,'K' if k%2 else 'S')
   axle((j*.331,-1.55,.37),(j*.331,-1.55,3.11),.04,'K')
   hull(x,1.88,1.04,.46,.17,.24,'R')
 elif id=='Coils':
  for i in [-1,0,1]:
   x=i*1.87;r=.85 if i else 1.01
   for j in range(11):band(x,-1.037,1.29,.335+j*(r-.348)/11,.019,.041,'S' if j%3 else 'A',n=64)
   for j in [-1,1]:
    hull(x+j*.65,0,.51,.452,2.23,.529,'Y',angle=.08*j)
    for k in range(4):hull(x+j*.65,-.87+.52*k,.772,.32,.18,.062,'K')
 elif id=='Roll':
  for j in [-1,1]:
   hull(0,1.19*j,.93,7.22,.37,.19,'A')
   for k in range(15):
    x=(k-7)*.45
    axle((x,1.16*j,1.12),(x,1.37*j,1.12),.17,'K')
    axle((x,1.35*j,1.12),(x,1.43*j,1.12),.09,'S')
   for x in [-2.87,0,2.87]:hull(x,j*1.21,.39,.36,.55,.78,'S')
  axle((2.03,-1.83,.75),(3.21,-1.83,.75),.417,'B')
  for i in range(6):axle((2.21+.121*i,-1.83,.75),(2.26+.121*i,-1.83,.75),.437,'A')
  hull(3.17,-1.49,.74,.61,.83,.86,'Y')
 elif id=='Pallet':
  for j in [-1,1]:
   for k in [-1,1]:
    hull(j*1.119,k*.939,1.01,.121,.124,1.34,'S')
    for i in range(4):
     x=j*.58+(i-1.5)*.264
     hull(x,k*.48,1.69,.248,.89,.046,'T' if i%2 else 'D')
     hull(x,k*.941,1.03,.242,.069,1.16,'D' if i%3 else 'T')
    hull(j*.58,k*.48,1.733,.093,.947,.044,'N')
    hull(j*.58,k*.981,1.038,.092,.061,1.29,'K')
    hull(j*.81,k*.48,1.727,.23,.29,.028,'W')
 elif id=='Scanner':
  for j in [-1,1]:
   x=j*2.39
   hull(x,.63,1.91,.81,.84,3.88,'A')
   hull(x,-.61,.61,.78,.59,1.21,'Y')
   for k in [-1,1]:hull(x+k*.19,-.71,2.44,.116,.16,2.71,'N')
   hose([(x+.39*j,0,.26),(x+.56*j,0,3.5),(x+.36*j,0,4.1),(x-.57*j,0,4.14)],.071,'K')
   for z in [1.41,3.05]:
    axle((x,-.72,z),(x,-.93,z),.219,'K')
    axle((x,-.9,z),(x,-.96,z),.114,'C')
   for k in range(5):hull(x,-.93,.26+k*.136,.45,.081,.063,'A')
  hull(0,.41,4.2,4.78,.81,.41,'A')
  for i in range(-5,6):hull(i*.31,.44,4.417,.176,.49,.046,'N')
 elif id=='Drum':
  axle((0,0,0),(0,0,1.55),.49,'R',64,[(0,.965),(.02,1),(.98,1),(1,.968)])
  for z in [.041,.47,1.05,1.528]:band(0,0,z,.47,.048,.072,'A','Z',64)
  for j in [-1,1]:
   x=.29*j
   axle((x,0,1.546),(x,0,1.591),.093,'S')
   band(x,0,1.59,.057,.022,.027,'K','Z')
  band(0,0,.76,.488,.01,.23,'Y','Z',64)
  for i in range(14):
   a=i*pi/7
   hull(.499*cos(a),.499*sin(a),.76,.049,.104,.222,'N',angle=a)


def export(id):
 out=open(u/(id+'.bytes'),'wb')
 out.write(struct.pack('<i',len(groups)));count=0
 parent=bpy.data.objects.new(id,None);bpy.context.collection.objects.link(parent)
 for name,(vs,fs,ms,pivot) in groups.items():
  me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update()
  ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob);ob.parent=parent
  for m in mats:me.materials.append(m)
  for f,c in zip(me.polygons,ms):f.material_index=c
  bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
  for f in me.polygons:f.use_smooth=True
  mod=ob.modifiers.new('Milled edge','BEVEL');mod.width=.014;mod.segments=3;mod.harden_normals=True;mod.use_clamp_overlap=False
  mod=ob.modifiers.new('Area weighted','WEIGHTED_NORMAL');mod.keep_sharp=True
  bpy.context.view_layer.update()
  me=bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
  ob.modifiers.clear();ob.data=me
  uv=me.uv_layers.new(name='Steel')
  for f in me.polygons:
   a=f.normal.orthogonal().normalized();b=f.normal.cross(a)
   for idx in f.loop_indices:
    v=me.vertices[me.loops[idx].vertex_index].co
    uv.data[idx].uv=(v.dot(a)*.46,v.dot(b)*.46)
  me.calc_loop_triangles()
  normals=[n.vector.copy() for n in me.corner_normals]
  valid=[t for t in me.loop_triangles if t.area>1e-9]
  out.write(struct.pack('<16s3fi',name.encode(),pivot.x,pivot.z,-pivot.y,len(valid)*3))
  for t in valid:
   c=me.materials[t.material_index];col=tuple(bytes.fromhex(pal[c.name]))+(255 if c.name in 'CFLG' else 0,)
   for j in t.loops:
    pos=me.vertices[me.loops[j].vertex_index].co-pivot;n=normals[j]
    if n.length<.5:n=t.normal
    out.write(struct.pack('<6f4B2f',pos.x,pos.z,-pos.y,n.x,n.z,-n.y,*col,*uv.data[j].uv))
  count+=len(valid)
 parent.location.x=12*len(report)
 report[id]=[len(groups),count];print(id,report[id],flush=True)
 out.close()
for id in ('Saw','Dash','Rivet','Guard','Crusher','Medic','Lift','Coils','Roll','Press','Cooler','Aid','Gallery','Ring','Beacon','Rack','Bench','Blower','Bin','Pallet','Scanner','Headers','Drum'):
 groups={}
 (robot if id in ('Saw','Dash','Rivet','Guard','Crusher','Medic') else prop)(id)
 refine(id)
 export(id)
(s/'atlas.json').write_text(json.dumps(report))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(s/'Precision.blend'),compress=True)



