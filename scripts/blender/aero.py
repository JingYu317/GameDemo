import bpy,bmesh,sys,math,os,json
from pathlib import Path
from math import sin,cos,pi
from mathutils import Vector as V
from collections import defaultdict
P=Path(__file__).resolve().parents[2]
T=P/'tmp/Aero'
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
def mirror(v):return V((-v[0],v[1],v[2]))
def material(key):
 tag={'Armor':'Primary','Frame':'Gunmetal','Silver':'Metal','Heat':'Core'}
 name={A:'Mat_Armor_Primary',F:'Mat_Frame_Gunmetal',S:'Mat_Accent_Metal',{'05':'Ice','15':'Ice','21':'Ice'}.get(ID,E):'Mat_Emissive_Core'}.get(key,'Mat_'+key)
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
 if key in ('Heat','Ice','Violet'):
  link(col,bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value={'Heat':8.5,'Ice':9}.get(key,12)
 if key in ('Crystal','Veil'):
  mat.surface_render_method='BLENDED';bs.inputs['Alpha'].default_value=.63 if key=='Crystal' else .43
  bs.inputs['IOR'].default_value=1.31
  if key=='Crystal':
   link(col,bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=.46
 return mat

def bake():
 # Mirror complete articulated left-hand groups onto independent right-hand pivots.
 for (j,m,b,mir),(verts,faces) in list(batch.items()):
  peer=j.replace('_L','_R') if j.endswith('L') or j[-2:-1]=='L' else j
  if peer!=j and peer in tree and not mir:
   batch[peer,m,b,False]=([mirror(v) for v in verts],[f[::-1] for f in faces])
 pts=[v for geo in batch.values() for v in geo[0]]
 lo=V([min(v[i] for v in pts) for i in range(3)]);hi=V([max(v[i] for v in pts) for i in range(3)])
 dim,height={'05':(3.6,2.2),'07':(3.4,2),'15':(4.8,1.8),'18':(3.5,2.1),'21':(5.2,1.8)}[ID]
 scale=(dim+.0098)/(hi.y-lo.y) if ID=='21' else dim/(2*max(abs(lo.x),hi.x))
 # Scale about fuselage datum. Root itself stays on the projected floor.
 def tr(p):return (V(p)-Y*((lo.y+hi.y)*.5+(.0049 if ID=="21" else 0)))*scale+Z*height
 objs={}
 for name,parent in tree.items():
  ob=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(ob)
  ob.empty_display_size=.062;ob.parent=objs.get(parent);ob.location=tr(piv[name])-tr(piv[parent]) if parent and parent!="Root_Boss" else tr(piv[name]) if parent else V((0,0,0));objs[name]=ob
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
   if m in (A,F,'Gold','Brass') and b>.009:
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
   camera.ortho_scale=6.4
   bpy.context.view_layer.objects.active=objs['Root_Boss'];bpy.ops.wm.save_as_mainfile(filepath=str(P/f'assets/blend/boss_{ID}.blend'),compress=True)
  projected=[cam.rotation_euler.to_matrix().transposed()@(v-center) for v in pts]
  camera.ortho_scale=2.22*max(max(abs(p.x),abs(p.y)*1280/1080) for p in projected)
  sc.render.filepath=str(T/f'{ID}_{i}.png')
  bpy.ops.render.render(write_still=True)

G='Gold';R='Red'
def start(code):
 global ID,batch,piv,tree
 assert code in ('05','07','15','18','21')
 ID=code
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.preferences.filepaths.save_version=0
 batch=defaultdict(lambda:([],[]));piv={};tree={}
 return joint('Root_Boss',None,(0,0,0))
def finish():
 objs=bake();surface_wear(objs);photos(objs)
def pair(name,parent,p):
 for s in 'LR':
  j=parent+s if parent.endswith('_') else parent
  joint(name+'_'+s,j,p if s=='L' else mirror(p))
 return name+'_L'
def ports(name,parent,p):
 for s in 'LR':sock(parent+s if parent.endswith('_') else parent,name+'_'+s,p if s=='L' else mirror(p))
def plate(j,m,c,w,h,d=.04,k=.32,mir=False):
 x,y,z=c
 panel(j,m,[(x+a,y,z+b) for a,b in cut(w,h,k)],(0,d,0),min(.012,d*.19),mir)
def bolt(j,c,r=.033,mir=False):
 p=V(c)
 tube(j,F,p+Y*.027,p,r*1.4,b=.003,mir=mir)
 tube(j,S,p,p-Y*.019,r,b=.003,mir=mir)
def vent(j,c,w,h,count=6,fire=E):
 x,y,z=c
 plate(j,F,c,w+.046,h+.041,.11)
 plate(j,fire,(x,y-.009,z),w-.02,h-.016,.02)
 for i in range(count+1):
  dx=(2*i/count-1)*w*.93
  l=h*(.86 if i in (0,count) else 1)
  armor(j,F,(x+dx,y-.05,z-l),(x+dx,y-.05,z+l),.022,.041,1,.007)
 for s in (-1,1):
  plate(j,W,(x,y-.085,z+s*h),w,.027,.081)
  for t in (-1,1):bolt(j,(x+t*w*.85,y-.094,z+s*h),.016)
def ring(j,m,p,axis,r,h,mir=False):
 u,v=axes(axis);p=V(p);n=V(axis).normalized()
 verts=[];faces=[]
 for i in range(48):
  d=u*cos(i*pi/24)+v*sin(i*pi/24)
  for k in range(32):
   verts.append(p+d*(r+h*cos(k*pi/16))+n*h*sin(k*pi/16))
   a=i*32+k;b=i*32+(k+1)%32
   faces.append((a,b,(b+32)%1536,(a+32)%1536))
 add(j,m,verts,faces,0,mir)
def drum(j,m,p,v,r,h,mir=False):
 p=V(p);v=V(v).normalized()
 shaft(j,m,p-v*h,p+v*h,r,[(0,.77),(.13,.96),(.31,1),(.72,1),(.91,.93),(1,.76)],mir)
def shell(j,m,sections,b=.019,mir=False):
 loft(j,m,[[V((x+w*cos(i*pi/8),y+d*sin(i*pi/8),z)) for i in range(16)] for x,y,z,w,d in sections],b,mir)
def eye(j,p,r,light=E,mir=False,v=-Y):
 p=V(p);v=V(v).normalized()
 drum(j,F,p,v,r*1.34,r*.73,mir)
 tube(j,B,p+v*r*.48,p+v*r*.84,r*1.115,mir=mir)
 tube(j,F,p+v*r*.82,p+v*r*.95,r*.96,mir=mir)
 shaft(j,light,p+v*r*.93,p+v*r*1.24,r,[(0,.814),(.56,.716),(.9,.46),(1,.17)],mir)
def rib(j,m,a,b,r,mir=False):
 a,b=V(a),V(b);u,w=axes(b-a)
 loft(j,m,[[p+u*x+w*y for x,y in cut(r,r*.87)] for p in [a,b]],min(.007,r*.25),mir)
def spindle(j,p,r,h,col=B,mir=False):
 p=V(p)
 for offset,scale,m in [(0,1,F),(.71,.94,col),(.94,.77,W),(1.08,.56,F),(1.22,.33,col)]:
  tube(j,m,p+Z*h*(offset-.12 if offset else -1),p+Z*h*(offset+.18 if offset else .66),r*scale,b=.004,mir=mir)
def vents(j,p,w,count=5,mir=True):
 x,y,z=p
 hull(j,F,[(x,y-.162,z,w,.016),(x,y+.162,z,w,.016)],.009,mir)
 for i in range(count):
  yy=y+(i-(count-1)/2)*.283/count
  rib(j,W,(x-w*.86,yy,z+.021),(x+w*.86,yy,z+.021),.014,mir)

I='Ice';N='Navy';Pale='Pearl';K='Crystal';Vellum='Veil'
def core(j,center,eyePos,ex):
 sock(j,'Core',center)
 sock(j,'Head_Eye',eyePos)
 sock(j,'Exhaust_01',ex);sock(j,'Exhaust_02',mirror(ex))
def vane(j,m,sections,b=.009,mir=False):
 # airfoil sections along the span: x, leading edge, trailing edge, camber height, thickness
 rings=[]
 for x,a,z,h,w in sections:
  rings.append([V((x,a+(z-a)*k,h+w*q)) for k,q in [(0,0),(.09,.72),(.31,1),(.65,.73),(.969,.24),(1,-.22),(.48,-.76),(.084,-.63)]])
 loft(j,m,rings,b,mir)
def disc(j,p,d,r,light=I,mir=False):
 p=V(p);d=V(d).normalized()
 drum(j,F,p,d,r,.31*r,mir)
 for k,m,h in [(1,B,.218),(.78,W,.28),(.615,N,.346),(.454,light,.396)]:
  tube(j,m,p+d*r*(h-.128),p+d*r*(h+.079),r*k,b=.003,mir=mir)
def intake(j,p,d,r,color,mir=False):
 p=V(p);d=V(d).normalized()
 # recessed ceramic bell with a raised throat
 shaft(j,N,p-d*r*1.84,p,r,[(0,.712),(.24,.907),(.72,1),(.93,.953),(1,.871),(.994,.754),(.67,.632),(.388,.53)],mir)
 for k,sz,m in [(.83,1.014,color),(.62,1.033,F),(.549,1.043,S)]:
  tube(j,m,p-d*r*(1.84-k),p-d*r*(1.747-k),r*sz,b=.005,mir=mir)
 ring(j,W,p,d,.826*r,.064*r,mir)
 ring(j,I,p-d*.423*r,d,.633*r,.043*r,mir)
 tube(j,I,p-d*r*1.043,p-d*r*.981,r*.428,b=.003,mir=mir)
 u,v=axes(d)
 for i in range(12):
  n=u*cos(i*pi/6)+v*sin(i*pi/6)
  rib(j,W,p+n*.736*r-d*.06*r,p+n*.631*r-d*r*.523,.029*r,mir)
def limb(j,i,a,b,c,trim):
 # right and left insect legs have individually addressable numeric names
 for sign in [1,-1]:
  def pt(v):return V(v) if sign==1 else mirror(v)
  tag=f'{i+(3 if sign<0 else 0):02}'
  a1,b1,c1=map(pt,(a,b,c))
  hip=joint('Leg_'+tag,j,a1);knee=joint('Tibia_'+tag,hip,b1)
  drum(hip,B,a1,Y,.089,.073)
  armor(hip,F,a1,b1,.069,.07,.847,.009)
  piston(hip,a1+Z*.031,b1+Z*.039,.025)
  drum(knee,F,b1,Y,.075,.076)
  disc(knee,b1-Y*.066,-Y,.065,B)
  armor(knee,trim,b1,b1.lerp(c1,.578),.077,.071,.66,.008)
  piston(knee,b1.lerp(c1,.421),c1,.042)
  armor(knee,F,c1+Z*.077,c1+pt((-.047,-.085,-.124)),.046,.041,.158,.005)
def insect(j,sonic):
 for i,(x,y,z) in enumerate([(.502,-.353,-.126),(.892,0,-.091),(.683,.405,-.186)],1):
  limb(j,i,(.241,y*.68,-.119),(x,y,z),(x+.046 if i==1 else x+.17,y*1.527,z-.593),A)
 for upper in (True,False):
  prefix='Wing_Upper' if upper else 'Wing_Lower'
  a=V((.327,-.063,.231) if upper else (.376,.139,.085))
  b=V((1.68,.254,1.316 if sonic else 1.019) if upper else (1.503,.769,.323))
  wing=pair(prefix,j,a)
  drum(wing,F,a,Y,.124,.097);disc(wing,a-Y*.078,-Y,.105,B)
  axis=b-a
  across=V((-axis.z,-.401 if upper else -.753,axis.x*.88 if upper else axis.x*.52)).normalized()
  norm=axis.cross(across).normalized()
  def pt(t,w):return a+axis*t+across*w*(.292 if upper else .177)
  stations=[(.025,.126),(.21,.448),(.474,.934),(.661,.984),(.817,.748),(.949,.33),(1,.024)]
  loft(wing,Vellum,[[pt(t,w*side)+norm*depth for side,depth in [(-1,-.007),(-1,.007),(0,.016),(1,.007),(1,-.007),(0,-.016)]] for t,w in stations],.002)
  for s in [-1,1]:
   path(wing,B,[pt(t,s*w) for t,w in stations],[.049,.038,.021,.018,.013,.011,.006])
  path(wing,A,[pt(.049,0),pt(.32,-.076),pt(.69,.029),pt(.971,.061)],[.052,.033,.012,.005])
  for k in range(3):
   for s in (-1,1):
    rib(wing,W,pt(.22+.178*k,0),pt(.474+.17*k,s*(.908 if k!=2 else .745)),.008)
  if upper:
   piston(wing,pt(.054,.281),pt(.364,.444),.031)
   if sonic:
    center=pt(.579,0)
    drum(wing,N,center,norm,.236,.066)
    for sign in (1,-1):
     n=norm*sign
     shaft(wing,F,center,center+n*.112,.219,[(0,.865),(.733,1),(1,.927),(.897,.768),(.321,.31)])
     ring(wing,B,center+n*.101,n,.202,.018)
     ring(wing,W,center+n*.079,n,.143,.014)
     disc(wing,center+n*.061,n,.084,E)
    ports('Wing_Speaker',prefix+'_',center+norm*.119)
   else:
    intake(wing,a+axis*.155,Y,.087,A)
    ports('Wing_Jet',prefix+'_',a+axis*.155)
def surface_wear(objects):
 # Sample ambient occlusion on the assembled shell and signed convexity at the
 # bevels. Splat the samples into the repeated primary albedo before packing.
 import numpy as np
 from mathutils.bvhtree import BVHTree
 allv=[];faces=[];paint=[]
 for node in objects.values():
  for o in node.children:
   if o.type!='MESH':continue
   geo=o.data;base=len(allv)
   allv.extend([o.matrix_world@v.co for v in geo.vertices])
   faces.extend([tuple(base+i for i in f.vertices) for f in geo.polygons])
   if any(m.name=='Mat_Armor_Primary' for m in geo.materials):paint.append(o)
 tree3=BVHTree.FromPolygons(allv,faces)
 im=next(i for i in bpy.data.images if i.name==ID+'D.jpg')
 w,h=im.size
 pixels=np.empty(w*h*4,dtype='f');im.pixels.foreach_get(pixels)
 rgb=pixels.reshape(h,w,4)[:,:,:3]
 ao=np.zeros((h,w),'f');chip=ao.copy()
 for o in paint:
  g=o.data;uv=g.uv_layers.active.data
  seen=set()
  for f in g.polygons:
   if g.materials[f.material_index].name!='Mat_Armor_Primary':continue
   for li in f.loop_indices:
    idx=g.loops[li].vertex_index
    if idx in seen:continue
    seen.add(idx);v=g.vertices[idx];n=f.normal
    point=o.matrix_world@v.co+n*.002
    u,t=axes(n);val=0
    for vec in [n,n+u,n-u,n+t,n-t]:
     hit=tree3.ray_cast(point,vec.normalized(),.119)[3]
     if hit!=None:val+=.2*(1-hit/.119)
    x,y=uv[li].uv;x=int(x*w)%w;y=int(y*h)%h
    ao[y,x]=max(ao[y,x],val)
    chip[y,x]=min(1,(1-abs(n.dot(v.normal)))*9)*(1-val)
 for field,count in [(ao,10),(chip,4)]:
  for i in range(count):
   field[:]=np.maximum.reduce([field]+[np.roll(field,k,axis=a)*.854 for k in (-1,1) for a in (0,1)])
 rgb*=1-.54*ao[:,:,None]
 mask=np.clip((chip-.286)*1.49,0,1)*np.random.default_rng(88).random((h,w))
 rgb+=mask[:,:,None]*(np.array([.63,.56,.48])-rgb)
 im.pixels.foreach_set(pixels);im.update()
 im.filepath_raw=str(T/(ID+'-worn.jpg'));im.file_format='JPEG';im.save();im.pack()

