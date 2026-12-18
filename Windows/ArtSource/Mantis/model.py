import bpy,bmesh,math,sys,os
from math import sin,cos,pi
from mathutils import Vector as V
from pathlib import Path
s=Path(__file__).resolve().parent;base=s.parents[2];out=base/'Docs/SteelMantis'
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
mats=[]
for k,name in enumerate(['Mat_Armor_Blue','Mat_Frame_Gunmetal','Mat_Piston_Chrome','Mat_Emissive_Heat']):
 m=bpy.data.materials.new(name);m.use_nodes=True;mats.append(m)
 tree=m.node_tree;bs=tree.nodes.get("Principled BSDF")
 def add(kind,x,y):
  a=tree.nodes.new('ShaderNode'+kind);a.location=(x,y);return a
 def wire(src,dst):tree.links.new(src,dst)
 for j,letter in enumerate('DMN'):
  tex=add('TexImage',-870,300-j*315);tex.image=bpy.data.images.load(str(s/(str(k)+letter+('.jpg' if j==0 else '.png'))))
  if j:tex.image.colorspace_settings.name='Non-Color'
  if j==0:
   wire(tex.outputs[0],bs.inputs['Base Color'])
   if k==3:wire(tex.outputs[0],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=9
  if j==1:
   sep=add('SeparateColor',-415,0);wire(tex.outputs[0],sep.inputs[0]);wire(sep.outputs[1],bs.inputs['Roughness']);wire(sep.outputs[2],bs.inputs['Metallic'])
  if j==2:
   normal=add('NormalMap',-410,-350);wire(tex.outputs[0],normal.inputs['Color']);wire(normal.outputs[0],bs.inputs['Normal'])
def link(name,data):
 o=bpy.data.objects.new(name,data);sc.collection.objects.link(o);return o
def xyz(p):return V((p[0],-p[1],p[2]))
groups={};pieces=[]
def joint(name,p,parent=None):
 global current
 current=name;groups[name]=(V(p),parent)
def obj(pts,faces,k,b=.012,style='',smooth=False):
 me=bpy.data.meshes.new('Machined');me.from_pydata(list(map(xyz,pts)),[],faces)
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
 o=link('Plate',me)
 for f in me.polygons:f.use_smooth=True
 if b:
  mod=o.modifiers.new('Soft machining','BEVEL');mod.width=b;mod.segments=3;mod.harden_normals=True;mod.angle_limit=.39
  mod=o.modifiers.new('Area weighted','WEIGHTED_NORMAL');mod.keep_sharp=True
 pieces.append((o,current,k,style))
def loft(rings,k=0,b=.019,style=''):
 n=len(rings[0]);q=len(rings)
 obj(sum(rings,[]),[tuple(range(n)),tuple(range(n*(q-1),q*n))]+[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(q-1) for j in range(n)],k,b,style)
def shell(rows,k=0,side=False,b=.019,style=''):
 rings=[]
 for z,x,y,w,d in rows:
  rings.append([(x+w*i,z,y+d*j) if side else (x+w*i,y+d*j,z) for i,j in [(-.64,-1),(.64,-1),(1,-.48),(1,.44),(.58,1),(-.58,1),(-1,.44),(-1,-.48)]])
 loft(rings,k,b,style)
def basis(a,b):
 v=(V(b)-V(a)).normalized();i=v.orthogonal().normalized();return i,v.cross(i)
def lathe(a,b,r,k=1,profile=None,style=''):
 A=V(a);B=V(b);i,j=basis(a,b)
 if profile==None:profile=[(0,.84),(.04,1),(.96,1),(1,.84)]
 loft([[A.lerp(B,t)+(i*cos(l*pi/20)+j*sin(l*pi/20))*r*q for l in range(40)] for t,q in profile],k,0,style)
def hub(p,r,axis=(1,0,0)):
 a=V(axis).normalized();p=V(p);i,j=basis(p,p+a)
 lathe(p-a*r*.81,p+a*r*.81,r,1,[(0,.72),(.05,.94),(.13,1),(.22,1),(.24,.84),(.76,.84),(.78,1),(.93,1),(1,.74)])
 lathe(p+a*r*.8,p+a*r*.95,r*.72,2)
 lathe(p+a*r*.93,p+a*r*1.08,r*.53,0,style='copper')
 lathe(p+a*r*1.07,p+a*r*1.15,r*.33,1)
 for q in range(6):
  t=q*pi/3;u=p+(i*cos(t)+j*sin(t))*r*.615
  lathe(u+a*r*.94,u+a*r*1.02,r*.063,1)
def piston(a,b,r):
 A=V(a);B=V(b)
 lathe(A,B,r*.64,2);lathe(A,A.lerp(B,.59),r,1,[(0,.7),(.07,1),(.78,1),(.82,1.12),(.97,1.12),(1,.83)])
 lathe(A.lerp(B,.48),A.lerp(B,.52),r*1.14,0,style='copper')
def hose(path,r,k=1,style=''):
 cu=bpy.data.curves.new('Fluid line','CURVE');cu.dimensions='3D';cu.resolution_u=8;cu.bevel_depth=r;cu.bevel_resolution=8;cu.use_fill_caps=True
 sp=cu.splines.new('BEZIER');sp.bezier_points.add(len(path)-1)
 for point,p in zip(sp.bezier_points,path):point.co=xyz(p);point.handle_left_type=point.handle_right_type='AUTO'
 pieces.append((link('Conduit',cu),current,k,style))
def plate(p,u,v,style):
 p=V(p);u=V(u);v=V(v);n=u.cross(v).normalized()*.004
 loft([[p+u*i+v*j+n*l for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]] for l in (-1,1)],0,.001,style)
def mirror():
 global current
 current='!'+current
joint('Root_Pelvis',(0,0,.95))
shell([(.64,0,0,.31,.48),(.87,0,0,.57,.62),(1.13,0,0,.53,.59),(1.25,0,0,.4,.41)],1)
for i in range(4):
 z=.98+i*.185;y=.16+i*.136
 shell([(z,0,y,.32,.32),(z+.125,0,y+.066,.44,.39),(z+.17,0,y+.076,.36,.34)],0 if i%2==0 else 1)
joint('Abdomen_Segmented',(0,-.31,1),'Root_Pelvis')
lathe((0,-.29,1.03),(0,-2.37,1.35),.33,1,[(0,.95),(.18,1.34),(.6,1.21),(1,.61)])
for i in range(6):
 y=-.33-i*.307;z=1.02+.056*i;w=[.51,.62,.61,.54,.45,.34][i]
 shell([(y+.08,0,z,w*.81,w*.69),(y-.044,0,z+.026,w*.982,w*.84),(y-.151,0,z+.041,w,w*.9),(y-.297,0,z+.084,w*.89,w*.83)],0,True)
 shell([(y-.25,0,z+.068,w*.947,w*.872),(y-.28,0,z+.078,w*.914,w*.853)],0,True,.005,'copper')
 for j in range(3):
  f=y-.04-j*.058
  lathe((-.149,f,z+w*.85+.007+j*.019),(.149,f,z+w*.85+.007+j*.019),.026,1)
 for side in [-1,1]:
  lathe((side*w*.907,y-.168,z+.076),(side*w*1.014,y-.168,z+.076),.035,2)
for f,r,k in [(-2.16,.29,1),(-2.28,.253,2),(-2.34,.215,1),(-2.385,.153,3)]:
 lathe((0,f,1.32),(0,f-.061,1.32),r,k)
joint('Thorax_Torso',(0,.39,1.45),'Root_Pelvis')
shell([(1.47,0,.45,.26,.28),(1.87,0,.56,.5,.37),(2.35,0,.62,.63,.41),(2.52,0,.62,.39,.3)],1)
shell([(1.71,0,.67,.235,.37),(1.98,0,.73,.537,.49),(2.31,0,.65,.626,.465),(2.44,0,.62,.4,.37)])
plate((0,1.187,2.08),(.19,0,0),(0,-.033,.1),'serial')
lathe((0,.65,2.3),(0,.95,2.8),.239,1)
mirror()
shell([(2.04,.75,.51,.225,.25),(2.27,.74,.53,.335,.409),(2.5,.7,.51,.239,.318),(2.585,.674,.51,.098,.21)])
plate((.744,.925,2.34),(.153,0,0),(0,-.03,.073),'stripe')
for x in [.62,.83]:lathe((x,.879,2.23),(x,.946,2.23),.028,2)
lathe((.69,.93,2.22),(.79,.93,2.22),.018,3)
lathe((.33,-.02,1.83),(.39,.16,2.52),.153,2,[(0,.6),(.06,1),(.11,1.1),(.16,.95),(.84,.95),(.87,1.08),(.94,1.08),(1,.72)])
for z in [1.89,2.384]:lathe((.34+(z-1.89)*.09,(z-1.89)*.26,z),(.34+(z-1.89)*.09,(z-1.89)*.26+.014,z+.047),.173,0,style='copper')
hose([(.38,.16,2.5),(.43,.23,2.71),(.65,.36,2.57),(.86,.41,2.33)],.057,2)
hose([(.32,.12,1.89),(.6,.08,1.67),(.75,.27,1.92),(.78,.5,2.19)],.055)
hose([(.25,.22,1.88),(.44,.02,1.46),(.43,-.29,1.24)],.049,0,'copper')
for i in range(3):
 lathe((.37,.998,1.837+i*.074),(.41,1.108,1.864+i*.074),.022,0,style='copper')
for i in range(4):
 lathe((.17,.144,1.921+.086*i),(.01,.144,1.921+.086*i),.027,2)
joint('Head_Mantis',(0,.82,2.56),'Thorax_Torso')
shell([(2.5,0,1.13,.085,.18),(2.695,0,1.06,.323,.336),(2.951,0,1,.419,.382),(3.13,0,.94,.253,.298)],1)
shell([(2.741,0,1.35,.046,.096),(2.99,0,1.195,.172,.29),(3.17,0,1.02,.2,.317)])
mirror()
shell([(2.708,.131,1.264,.038,.092),(2.897,.285,1.123,.171,.263),(3.115,.301,1.01,.156,.27),(3.15,.18,.965,.09,.2)])
for k,w in [(1,1.21),(3,1)]:
 y=1.36 if k==3 else 1.32
 shell([(2.79,.16,y,.028*w,.053),(2.91,.269,y,.115*w,.108),(3.013,.337,y-.044,.084*w,.1),(3.045,.36,y-.09,.028,.025)],k,b=.012)
shell([(2.41,.044,1.51,.014,.021),(2.572,.136,1.36,.088,.126),(2.71,.19,1.25,.079,.072)],2)
hose([(.13,1.316,3.04),(.176,1.23,3.248),(.307,1.056,3.397),(.543,.789,3.49)],.022,0,'copper')
for q in range(4):
 lathe((.122,1.265,2.653-q*.041),(.125,1.391,2.653-q*.041),.019,1)
lathe((.13,1.316,3.04),(.17,1.25,3.212),.041,1)
joint('Arm_Scythe_L',(.79,.56,2.17),'Thorax_Torso')
hub((.79,.56,2.17),.236)
shell([(1.57,1.102,1.11,.131,.186),(1.758,1.004,1.01,.183,.246),(2.12,.815,.628,.162,.188)],1)
piston((.861,.842,2.14),(1.159,1.314,1.604),.092)
joint('Forearm_L',(1.121,1.208,1.597),'Arm_Scythe_L')
hub((1.121,1.208,1.597),.194)
shell([(1.58,1.131,1.21,.1,.128),(1.776,1.18,1.36,.173,.186),(2.178,1.351,1.774,.13,.18),(2.235,1.387,1.86,.096,.107)])
piston((1.233,1.41,1.582),(1.514,1.901,2.188),.069)
hose([(1.05,1.143,1.59),(1.068,1.462,1.813),(1.277,1.89,2.245)],.039)
joint('Blade_L',(1.403,1.873,2.201),'Forearm_L')
hub((1.403,1.873,2.201),.213)
shell([(1.346,1.784,2.406,.113,.157),(1.467,1.721,2.292,.164,.233),(2.2,1.52,1.968,.144,.21),(2.48,1.43,1.921,.083,.16),(2.539,1.364,1.859,.055,.07)])
plate((1.642,2.388,1.791),(.088,0,0),(-.072,-.126,.275),'stripe')
for i in range(4):
 z=1.5+i*.184
 lathe((1.835-.055*i,2.30-.083*i,z),(1.862-.055*i,2.30-.083*i,z),.036,2)
def blade(t):return V((1.749+.245*math.sin(t*pi*.89)-.068*t,2.419+.259*math.sin(t*pi*.76),1.51-.81*t))
for k in [1,3]:
 rings=[]
 for i in range(27):
  t=i/26;v=blade(t);width=.012+.158*(1-t*t);depth=.014+.169*(1-t)
  if k==3:v+=V((-.92*width,-.84*depth,-.016));width*=.33;depth*=.38
  rings.append([v+V((x*width,y*depth,0)) for x,y in [(-1,-1),(.26,-.7),(1,.4),(.61,1),(-.45,.65)]])
 loft(rings,k,.004)
for j in range(6):
 v=blade(.115+j*.092)
 shell([(v.z-.14,v.x-.163,v.y-.084,.007,.016),(v.z,v.x-.109,v.y-.05,.056,.082)],0,b=.005)
for j in range(5):
 v=blade(.077+j*.116)
 lathe(v+V((.067,0,0)),v+V((.156*(1-(j*.115)**2),0,0)),.024,0,style='copper')
for front in (1,-1):
 tag='FL' if front>0 else 'BL'
 def leg(n,x,y,z):return (x,y*front,z)
 hip=leg(0,.375,.315,.941);knee=leg(0,1.067,.89,1.303);shin=leg(0,1.337,1.192,.532);foot=leg(0,1.535,1.425,.213)
 joint('Leg_'+tag,hip,'Root_Pelvis')
 hub(hip,.24)
 lathe(hip,knee,.174,1)
 joint('Thigh_'+tag,hip,'Leg_'+tag)
 shell([(hip[1],.409,.95,.16,.16),(.671*front,.791,1.139,.232,.224),(.87*front,1.013,1.292,.18,.181)],0,True)
 piston((.483,.282*front,.773),(1.012,.874*front,1.15),.102)
 joint('Shin_'+tag,knee,'Thigh_'+tag)
 hub(knee,.247)
 shell([(.43,1.382,1.237*front,.09,.117),(.77,1.301,1.088*front,.159,.2),(1.146,1.162,.95*front,.233,.251),(1.303,1.078,.902*front,.158,.148)])
 for j in range(3):
  lathe((1.217+j*.022,.995*front,1.088-j*.063),(1.377+j*.019,.995*front,1.088-j*.063),.024,1)
 piston((.989,.758*front,1.216),(1.453,1.33*front,.238),.092)
 hub(shin,.145)
 lathe(shin,foot,.12,1)
 joint('Foot_'+tag,foot,'Shin_'+tag)
 hub(foot,.147)
 shell([(.018,1.534,1.442*front,.168,.207),(.177,1.534,1.442*front,.19,.239),(.24,1.512,1.456*front,.138,.136)],1)
 for j in (-1,0,1):
  x=1.53+j*.155;y=(1.689-.062*abs(j))*front
  shell([(0,x,y,.069,.204),(.053,x,y,.081,.187),(.17,x-j*.047,y-.129*front,.053,.098)],2,b=.013)
# Apply a median plane mirror before splitting moving halves.
for name,(p,parent) in list(groups.items()):
 if name.endswith('L'):groups[name[:-1]+'R']=(V((-p.x,p.y,p.z)),parent[:-1]+'R' if parent.endswith('L') else parent)
root=link('Steel_Mantis_02',None)
mounts={}
for name,(p,parent) in groups.items():
 o=mounts[name]=link(name,None);o.parent=mounts.get(parent,root);o.location=xyz(p-groups[parent][0]) if parent else xyz(p)
for i,(o,name,k,style) in enumerate(pieces):
 if name.startswith('!') or name.endswith('L'):
  if o.type=='CURVE':
   me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
   bpy.data.objects.remove(o,do_unlink=True);o=link('Tube',me)
   pieces[i]=(o,name,k,style)
  mod=o.modifiers.new('Bilateral symmetry','MIRROR');mod.mirror_object=root;mod.use_mirror_merge=False
bpy.context.view_layer.update()
dg=bpy.context.evaluated_depsgraph_get()
batches={}
for o,name,k,style in pieces:
 name=name.lstrip('!')
 mesh=bpy.data.meshes.new_from_object(o.evaluated_get(dg))
 bm=bmesh.new();bm.from_mesh(mesh)
 bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000003)
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 for e in bm.edges:e.smooth=e.calc_face_angle(0)<.69
 for f in bm.faces:f.smooth=True
 bm.to_mesh(mesh);bm.free()
 uv=mesh.uv_layers.new()
 for face in mesh.polygons:
  n=face.normal;axis=max(range(3),key=lambda i:abs(n[i]));a,h=[i for i in range(3) if i!=axis]
  if h!=2 and style in ('serial','stripe'):a,h=0,2
  corners=[mesh.vertices[v].co for v in face.vertices]
  def remap(p,a):
   lo=min(v[a] for v in corners);hi=max(v[a] for v in corners)
   return (p[a]-lo)/max(.000001,hi-lo)
  for l,p in zip(face.loop_indices,corners):
   u=.49+(p[a]-face.center[a])*.293+.14*sin(face.center[a]*17)
   v=.25+(p[h]-face.center[h])*.293+.063*cos(face.center[h]*13)
   if style=='copper' or (k==0 and o.name.startswith('Plate') and face.area<.003 and len(face.vertices)==4 and style==''):v=.862+(p[h]-face.center[h])*.07
   u=max(.013,min(.987,u));v=max(.012,min(.486 if v<.71 else .987,v))
   if style in ('serial','stripe') and axis==1 and face.area>.002:u=(.51 if style=='serial' else .01)+.48*remap(p,a);v=.51+.23*remap(p,h)
   uv.data[l].uv=(u,v)
 mesh.update()
 for half in range(2 if name.endswith('L') else 1):
  group=name[:-1]+'R' if half else name
  tmp=bmesh.new();tmp.from_mesh(mesh)
  if name.endswith('L'):bmesh.ops.delete(tmp,geom=[v for v in tmp.verts if (v.co.x>0)==bool(half)],context='VERTS')
  for v in tmp.verts:v.co-=xyz(groups[group][0])
  tmp.to_mesh(mesh2:=bpy.data.meshes.new('section'));tmp.free()
  key=(group,k)
  if key not in batches:batches[key]=bmesh.new()
  batches[key].from_mesh(mesh2)
  bpy.data.meshes.remove(mesh2)
 bpy.data.meshes.remove(mesh);bpy.data.objects.remove(o,do_unlink=True)
for (group,k),bm in batches.items():
 mesh=bpy.data.meshes.new(group);bm.to_mesh(mesh);bm.free()
 mesh.materials.append(mats[k]);o=link(group+'_'+str(k),mesh);o.parent=mounts[group]
 o.modifiers.new('Surface normals','WEIGHTED_NORMAL').keep_sharp=True
# Compress the arm spread about the thorax without scaling rotating joints.
for name,mount in mounts.items():
 factor=.812 if name.startswith(('Arm','Blade','Forearm')) else .955 if name.startswith(('Leg','Thigh','Foot','Shin')) else .92
 mount.location.x*=factor
 for o in mount.children:
  if o.type=='MESH':
   for v in o.data.vertices:v.co.x*=factor
   o.data.update()
print('ASSEMBLY',len(groups),sum(len(o.data.polygons) for o in sc.objects if o.type=='MESH'),flush=True)
bpy.context.view_layer.update()
pts=[o.matrix_world@V(v) for o in sc.objects if o.type=='MESH' for v in o.bound_box]
print('BOUNDS',list(map(min,zip(*pts))),list(map(max,zip(*pts))),flush=True)
bpy.ops.file.pack_all()
sc.world=bpy.data.worlds.new('Softbox');sc.world.use_nodes=True;sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.49,.57,.68,1)
sc.render.engine='CYCLES';sc.cycles.samples=8;sc.cycles.use_denoising=True;sc.render.resolution_x=1536;sc.render.resolution_y=1152;sc.render.resolution_percentage=100
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
def aim(o,loc):
 o.location=loc;o.rotation_euler=(V((0,0,1.57))-V(loc)).to_track_quat('-Z','Y').to_euler()
for pos,power,size in [((-4,-4,7),850,4),((4,-2,4),570,3),((2,4,6),1050,3)]:
 l=bpy.data.lights.new('Strip','AREA');l.energy=power;l.size=size;aim(link('Softbox',l),pos)
cam=sc.camera=link('Review',bpy.data.cameras.new('Ortho'));cam.data.type='ORTHO';cam.data.ortho_scale=5.99
floor=bpy.data.meshes.new('Sweep');floor.from_pydata([(-50,-50,-.002),(50,-50,-.002),(50,50,-.002),(-50,50,-.002)],[],[(0,1,2,3)])
ground=link('Studio',floor);mat=bpy.data.materials.new('Studio');mat.diffuse_color=(.44,.49,.54,1);floor.materials.append(mat)
cam.data.ortho_scale=7.55;aim(cam,(6,-6,6))
bpy.ops.wm.save_as_mainfile(filepath=str(s/'Mantis.blend'),compress=True)
for name,pos in [('threequarter',(6,-6,6)),('front',(0,-10,1.57)),('side',(10,0,1.57)),('back',(0,10,1.57))]:
 cam.data.ortho_scale=7.55 if name=='threequarter' else 5.99;aim(cam,pos);sc.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)

