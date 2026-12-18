import bpy,bmesh,sys,math,os,json
from pathlib import Path
from math import sin,cos,pi
from mathutils import Vector as V
from collections import defaultdict
P=Path(__file__).resolve().parents[2]
T=P/'tmp/Forge'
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
 if key in ('Heat','Horn','Ice','Lava'):
  link(col,bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value={'Horn':3,'Ice':9}.get(key,12)
 return mat

def bake():
 # Mirror complete articulated left-hand groups onto independent right-hand pivots.
 for (j,m,b,mir),(verts,faces) in list(batch.items()):
  if j.endswith('L') and j[:-1]+'R' in tree and not mir:
   batch[j[:-1]+'R',m,b,False]=([mirror(v) for v in verts],[f[::-1] for f in faces])
 pts=[v for geo in batch.values() for v in geo[0]]
 lo=V([min(v[i] for v in pts) for i in range(3)]);hi=V([max(v[i] for v in pts) for i in range(3)])
 width,height={'03':(3.5,3.8),'09':(3.8,4.5),'14':(3.2,3.5),'17':(2.8,4),'22':(3.2,2.8)}[ID]
 scale=V((width/(2*max(abs(lo.x),hi.x)),height/(hi.z-lo.z),height/(hi.z-lo.z)))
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
  camera.ortho_scale=2.34*max(max(abs(p.x),abs(p.y)*1280/1080) for p in projected)
  sc.render.filepath=str(T/f'{ID}_{i}.png')
  bpy.ops.render.render(write_still=True)

G='Gold';R='Red'
def start(code):
 global ID,batch,piv,tree
 assert code in ('03','09','14','17','22')
 ID=code
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.preferences.filepaths.save_version=0
 batch=defaultdict(lambda:([],[]));piv={};tree={}
 return joint('Root_Boss',None,(0,0,0))
def finish(): photos(bake())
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
def tracks(root,x,length,r,w,crusher=False):
 j=pair('Track_Pod',root,(x,0,r+.08))
 z=r+.081
 a=V((x,-length,z));b=V((x,length,z))
 hull(j,F,[(x,-length,z,w*.83,r*.94),(x,length,z,w*.83,r*.94)])
 for i,p in enumerate([a,b]):
  axle(j,p,r*.95,w*.89,col=A)
  for k in range(12):
   n=(Z*cos(k*pi/6)+Y*sin(k*pi/6))
   p1=p+X*w*.82+n*r*.84
   armor(j,W,p1,p1+n*r*.159,.044,.034,1,.005)
 for k in range(3):
  axle(j,(x,(k-1)*length*.53,z-r*.46),r*.515,w*.91,col=F)
 def shoe(p,t,n,d):
  def face(m,q,h,s,l,bevel):
   panel(j,m,[q+X*xx+t*yy for xx,yy in cut(s,l,.23)],n*h,bevel)
  face(F,p-n*.046,.098,w,d*.466,.009)
  face(W,p+n*.05,.029,w*.92,d*.184,.005)
  tube(j,B,p+t*d*.47-X*w*.94,p+t*d*.47+X*w*.94,.027,b=.004)
  for side in (-1,1):
   q=p+side*X*w*.768
   tube(j,F,q+n*.07,q+n*.081,.022,b=.002)
 for sign in (-1,1):
  count=round(length*2/.191);d=2*length/count
  for i in range(count):shoe(V((x,(i+.5)*d-length,z+sign*r)),Y,Z*sign,d)
  count=8
  for i in range(count):
   ang=(i+.5)*pi/count;n=Z*cos(ang)+sign*Y*sin(ang)
   shoe(V((x,length*sign,z))+n*r,sign*Y*cos(ang)-Z*sin(ang),n,pi*r/count)
 if not crusher:
  hull(j,A,[(x,-length-.205,2*z,.94*w,.065),(x,-length+.053,2*z+.092,w*1.05,.092),(x,length,2*z+.09,w,.088),(x,length+.143,2*z,w,.064)])
  plate(j,D,(x,-length-.214,2*z),w*.824,.051)
def pedestal(root,welder=False):
 base=joint('Base_Tracks',root,(0,0,.52))
 tracks(base,1.061 if welder else 1.436,.754 if welder else .952,.331 if welder else .385,.335 if welder else .452)
 hull(base,F,[(0,-1.146,.651,.677,.179),(0,-.659,.528,1.01,.347),(0,.963,.52,1.046,.313)])
 hull(base,A,[(0,-1.18,.678,.638,.166),(0,-.87,.674,.879,.31),(0,.876,.69,.91,.297)])
 plate(base,D,(0,-1.201,.67),.568,.077)
 for x in (.562,.743):bolt(base,(x,-1.222 if x<.6 else -1.057,.765),.043,True)
 for z,m,r in [(.84,F,.929),(.95,B,.898),(1.01,F,.855),(1.117,A,.81)]:tube(base,m,(0,0,z),(0,0,z+.114),r)
 t=joint('Turret_Ring' if welder else 'Turret_Yaw',base,(0,0,1.128))
 tube(t,F,(0,0,1.171),(0,0,1.279),.729)
 hull(t,A,[(0,-.605,1.273,.578,.107),(0,-.344,1.356,.637,.226),(0,.98,1.351,.642,.23)])
 hull(t,F,[(0,.58,1.489,.609,.28),(0,1.21,1.483,.59,.264)])
 for k in range(5):plate(t,W,(0,1.20,1.317+.078*k),.386,.018,.054)
 plate(t,E,(0,-.627,1.294),.175,.029)
 sock(t,'Core',(0,-.64,1.29));sock(t,'Head_Eye',(0,-.63,1.307))
 sock(t,'Exhaust_01',(0,1.285,1.497))
 return t
def link_arm(j,a,b,r):
 v=(b-a).normalized();n=X.cross(v)
 armor(j,A,a,b,r,r*.903,.881,.036)
 armor(j,F,a+v*.136+n*r*.826,b-v*.126+n*r*.743,r*.7,.064,.96)
 for mat,offset,sz in [(F,.883,.615),(D,.92,.448)]:
  panel(j,mat,[a+(b-a)*k+n*h*r+X*r*(offset+.12*(.7-k)) for k,h in [(.18,-sz),(.771,-sz),(.83,0),(.771,sz),(.18,sz),(.122,0)]],(.051,0,0),.013,True)
 axle(j,a,r*1.097,r*1.28,True,G)
 piston(j,a-n*(r+.062)+X*r*.67,b-n*(r+.062)+X*r*.67,.069,True)
 cable(j,F,[a+n*r*.71,a+(b-a)*.25+n*r*1.46,a+(b-a)*.92+n*r*1.37,b+n*r*.68],.042)
