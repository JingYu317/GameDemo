import bpy as b, math, sys, os
from pathlib import Path
from mathutils import Vector
from math import pi,sin,cos
base=Path(__file__).resolve().parents[2]
out=base/'assets/models/props';out.mkdir(exist_ok=True,parents=True)
docs=base/'Docs/Ports';docs.mkdir(exist_ok=True,parents=True)
ops=b.ops
sc=b.context.scene
ops.object.select_all(action='SELECT');ops.object.delete()
sc.render.engine='CYCLES';sc.cycles.samples=1;sc.render.bake.margin=3
try:
 prefs=b.context.preferences.addons['cycles'].preferences
 prefs.compute_device_type='OPTIX';prefs.get_devices()
 for d in prefs.devices:d.use=d.type=='OPTIX'
 if any(d.use for d in prefs.devices):sc.cycles.device='GPU'
except Exception as err:print(err)
floor='floor' in sys.argv
name='spawn_hatch_floor' if floor else 'spawn_gate_wall'
groups={};pivots={};mats={}
def part(label,p=(0,0,0)):
 global group
 group=label;groups[label]=[];pivots[label]=p
def mat(k):
 if k not in mats:mats[k]=b.data.materials.new(k)
 return mats[k]
def finish(o,k,w):
 o.data.materials.append(mat(k))
 for f in getattr(o.data,'polygons',[]):f.use_smooth=True
 if w:
  m=o.modifiers.new('Fillet','BEVEL');m.width=w;m.segments=3;m.harden_normals=True
  m=o.modifiers.new('Weighted','WEIGHTED_NORMAL');m.keep_sharp=True
 groups[group].append(o)
 return o
def box(p,s,k='steel',w=.012,a=0):
 ops.mesh.primitive_cube_add(size=1,location=p)
 o=b.context.object
 for v in o.data.vertices:v.co=Vector([v.co[i]*s[i] for i in range(3)])
 o.rotation_euler.y=a
 return finish(o,k,w)
def cyl(p,r,l,k='trim',axis=2,n=32):
 ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=l,location=p)
 o=b.context.object
 if axis!=2:o.rotation_euler[1-axis]=pi/2
 return finish(o,k,min(.006,r*.15,l*.2))
def pipe(pts,r,k='trim'):
 c=b.data.curves.new('Conduit','CURVE');c.dimensions='3D';c.bevel_depth=r;c.bevel_resolution=6;c.use_fill_caps=True
 sp=c.splines.new('BEZIER');sp.bezier_points.add(len(pts)-1)
 for p,v in zip(sp.bezier_points,pts):p.co=v;p.handle_left_type=p.handle_right_type='AUTO'
 o=b.data.objects.new('Cable',c);sc.collection.objects.link(o);finish(o,k,0)
def bolt(x,y,z,axis=1):
 cyl((x,y,z),.039,.015,'iron',axis)
 cyl((x,y-.014 if axis==1 else y,z+.014 if axis==2 else z),.027,.027,'trim',axis,24)
def gate():
 part('Channels')
 for s in (-1,1):
  x=1.42*s
  box((x,.87,1.19),(.28,1.84,2.38),'iron')
  for y in (-.085,1.75):box((x,y,1.2),(.36,.105,2.4),'steel')
  box((x,-.15,1.35),(.17,.045,1.6),'trim')
  box((x,-.18,.38),(.39,.29,.76),'iron',.035)
  box((x,-.336,.39),(.32,.038,.56),'stripe')
  for z in (.1,.69,.89,1.58,2.04,2.31):bolt(x,-.36 if z<.76 else -.19,z)
  for y in (.12,.6,1.13,1.68):
   box((1.24*s,y,1.19),(.11,.1,2.33),'iron')
   box((0,y,2.22),(2.5,.1,.11),'iron')
  me=b.data.meshes.new('Gusset')
  me.from_pydata([(x*s,y,z) for y in (-.065,.01) for x,z in ((.79,2.16),(1.23,2.16),(1.23,1.72))],[],[(0,1,2),(5,4,3),(0,3,4,1),(1,4,5,2),(2,5,3,0)])
  if s<0:me.flip_normals()
  joint=b.data.objects.new('Gusset',me);sc.collection.objects.link(joint);finish(joint,'steel',.006)
  for bx,z in [(1.14,2.06),(1.14,1.94)]:bolt(s*bx,-.071,z)
  box((s*1.06,-.083,2.045),(.54,.11,.10),'steel',.014,-s*.77)
  if s==1:
   for z in (.04,2.33):box((0,.9,z),(2.62,1.85,.08),'iron')
  box((s*.82,.9,.089),(.095,1.8,.023),'trim')
  pipe([(x,-.2,.73),(x+s*.11,-.2,.92),(x+s*.11,-.2,2.13),(s*1.25,-.22,2.34),(s*.52,-.25,2.34)],.023)
  for z in (1,1.56,2):cyl((x+s*.11,-.2,z),.031,.035)
  for z in (2.22,2.44):cyl((s*1.13,-.24,z),.12,.047,'iron')
  for j in range(8):
   t=j*pi/4;cyl((s*1.13+.103*cos(t),-.24+.103*sin(t),2.33),.008,.2)
 box((0,-.02,2.28),(3.22,.27,.37),'steel',.028)
 box((0,-.19,2.37),(1.39,.37,.39),'iron',.04)
 box((0,-.399,2.37),(1.22,.07,.30),'steel',.024)
 for i in range(-5,6):box((i*.067,-.45,2.37),(.034,.04,.18),'iron',.006)
 for s in (-1,1):
  cyl((s*.75,-.23,2.35),.15,.25,'trim',0)
  cyl((s*.82,-.23,2.35),.173,.095,'steel',0)
  for z in (2.29,2.45):bolt(s*.52,-.44,z)
 part('Gate_Shutter')
 for j in range(13):
  z=.165+j*.154
  box((0,.054,z),(2.46,.085,.157),'steel')
  box((0,-.006,z),(2.43,.043,.043),'trim',.008)
 box((0,-.01,.137),(2.48,.14,.105),'stripe')
 part('Warning')
 for s in (-1,1):cyl((s*1.13,-.24,2.33),.092,.19,'lamp')
 part('Void')
 box((0,1.784,1.15),(2.5,.04,2.16),'dark')
def hatch():
 part('Casing')
 for s in (-1,1):
  box((s*1.1,0,-.044),(.2,2.4,.15),'steel')
  box((0,s*1.1,-.044),(2,.2,.15),'steel')
  box((s*1.10,0,.033),(.115,1.64,.007),'stripe',.002)
  box((0,s*1.10,.033),(1.63,.115,.007),'stripe',.002)
  box((s*1.045,0,-.96),(.10,2,1.81),'iron')
  box((0,s*1.045,-.96),(2,.10,1.81),'iron')
  for j in (-1,1):
   box((s*1.03,j*1.055,.035),(.286,.225,.012),'iron')
   for h in range(-3,4):box((s*1.03+.037*h,j*1.055,.046),(.016,.2,.016),'trim',.004)
  for y in (-.73,.73):
   bolt(s*1.02,y,.04,2)
   cyl((s*.9,y,-.46),.047,.67,'trim')
   cyl((s*.9,y,-.83),.076,.75,'steel')
  cyl((s*.34,.89,-.99),.03,1.8)
 for j in range(7):cyl((0,.89,-.2-j*.25),.024,.68,'trim',0)
 for s in (-1,1):
  part('Hatch_Door_'+('L' if s<0 else 'R'),(s*.99,0,.022))
  box((s*.503,0,-.04),(.982,1.974,.126),'steel',.015)
  box((s*.50,0,.025),(.806,1.79,.017),'iron',.006)
  for i in range(5):
   for j in range(12):
    o=box((s*(.185+i*.156),-.79+j*.144,.039),(.105,.026,.012),'trim',.004)
    o.rotation_euler.z=(-1)**(i+j)*.8
  for y in (-.57,.57):
   box((s*.871,y,.056),(.254,.152,.046),'steel')
   for j in (-1,0,1):cyl((s*.993,y+j*.109,.062),.064,.099,'trim' if j==0 else 'iron',1)
   bolt(s*.806,y,.081,2)
  for y in (-.947,0,.947):bolt(s*.049,y,.026,2)
 part('Warning')
 for s in (-1,1):box((0,s*1.103,.053),(.34,.055,.026),'lamp')
 part('Void');box((0,0,-1.84),(2.05,2.05,.04),'dark')
tool=next((a for a in sys.argv if a.startswith('mech_')),None)
if tool:
 name=tool
 exec((Path(__file__).with_name('tool_machines.py')).read_text('utf-8-sig'))
 {'mech_hydraulic_jack':jack,'mech_coolant_pump':pump,'mech_arc_welder':welder}[name]()
else:
 (hatch if floor else gate)()
 if floor:
  for s in (-1,1):
   part('Collar'+str(s))
   for z in (-.35,-.95,-1.46):
    for y in (-.94,.94):box((0,y,z),(1.8,.045,.06),'steel') if s==1 else box((y,0,z),(.045,1.8,.06),'steel')
 else:
  part('Motor')
  for s in (-1,1):
   for i in range(7):cyl((s*(.654+.026*i),-.23,2.35),.159,.013,'iron',0)
   for i in range(8):bolt(s*(.87+.067*cos(i*pi/4)),-.36,2.35+.067*sin(i*pi/4))

print('Geometry',name,flush=True)
# Apply machining modifiers, maintain distinct local hinge axes.
import bmesh
from mathutils import Matrix
dg=b.context.evaluated_depsgraph_get()
objects=[]
for label,objs in groups.items():
 bm=bmesh.new()
 for o in objs:
  ev=o.evaluated_get(dg);me=ev.to_mesh();me.transform(o.matrix_world);bm.from_mesh(me);ev.to_mesh_clear()
  o.hide_render=True
 for e in bm.edges:
  if e.calc_face_angle(0)>.73:e.smooth=False
 mesh=b.data.meshes.new(label);bm.to_mesh(mesh);bm.free()
 # bmesh single-material inputs require per-face reassignment
 for k in mats:mesh.materials.append(mats[k])
 idx=0
 for o in objs:
  ev=o.evaluated_get(dg);me=ev.to_mesh();mi=list(mats).index(o.data.materials[0].name)
  for f in range(len(me.polygons)):mesh.polygons[idx+f].material_index=mi
  idx+=len(me.polygons);ev.to_mesh_clear()
 obj=b.data.objects.new(label,mesh);sc.collection.objects.link(obj);objects.append(obj)
for objs in groups.values():
 for o in objs:b.data.objects.remove(o,do_unlink=True)
ops.object.select_all(action='SELECT');b.context.view_layer.objects.active=objects[0]
ops.object.mode_set(mode='EDIT');ops.mesh.select_all(action='SELECT')
ops.uv.smart_project(angle_limit=1.15,island_margin=.002,area_weight=.8,scale_to_bounds=True)
ops.object.mode_set(mode='OBJECT')
targets=[]
for k,m in mats.items():
 m.use_nodes=True;nt=m.node_tree;nt.nodes.clear()
 def node(n):return nt.nodes.new('ShaderNode'+n)
 def feed(sock,val):
  if isinstance(val,b.types.NodeSocket):nt.links.new(val,sock)
  else:sock.default_value=val
 def op(fn,a,c=0):
  n=node('Math');n.operation=fn;feed(n.inputs[0],a);feed(n.inputs[1],c);return n.outputs[0]
 def mix(a,c,t):
  n=node('MixRGB');feed(n.inputs[0],t);feed(n.inputs[1],a);feed(n.inputs[2],c);return n.outputs[0]
 pos=node('NewGeometry').outputs['Position']
 def noise(scale):
  n=node('TexNoise');feed(n.inputs[0],pos);n.inputs['Scale'].default_value=scale;n.inputs['Detail'].default_value=4;return n.outputs[0]
 basecol={'rubber':(.017,.016,.015,1),'orange':(.89,.156,.019,1),'yellow':(.85,.41,.03,1),'water':(.006,.316,.77,1),'blue':(.022,.146,.33,1),'glass':(.08,.46,.64,1),'dial':(.86,.82,.69,1),'red':(.69,.01,.01,1),'copper':(.8,.215,.049,1),'iron':(.047,.057,.062,1),'steel':(.15,.205,.23,1),'trim':(.37,.35,.3,1),'dark':(.0012,.0015,.0021,1),'lamp':(.87,.16,.012,1)}.get(k)
 if k=='stripe':
  v=node('VectorMath');v.operation='DOT_PRODUCT';feed(v.inputs[0],pos);v.inputs[1].default_value=(1,.78,.71)
  stripe=op('GREATER_THAN',op('SINE',op('MULTIPLY',v.outputs['Value'],25)),0)
  basecol=mix((.022,.019,.018,1),(.87,.46,.045,1),stripe)
 fine=noise(143);wide=noise(4)
 chips=op('GREATER_THAN',op('ADD',noise(34),op('MULTIPLY',fine,.49)),.948)
 col=mix(basecol,(.024,.018,.012,1),op('MULTIPLY',wide,.86))
 col=mix(col,(.37,.17,.06,1),chips)
 col=mix(col,(.5,.47,.37,1),op('MULTIPLY',op('GREATER_THAN',fine,.66),.62))
 rough=op('ADD',.19 if k=='trim' else .31,op('MULTIPLY',fine,.39))
 metal=op('ADD',.39 if k=='stripe' else .66,op('MULTIPLY',wide,.28))
 if k in ('rubber','dial','water','glass'):metal=(.02,.02,.02,1);rough=(.84,.84,.84,1) if k=='rubber' else (.29,.29,.29,1)
 if k in ('lamp','dark'):col=basecol;metal=(.08,.08,.08,1)
 emit=node('Emission');output=node('OutputMaterial');feed(output.inputs[0],emit.outputs[0])
 bump=node('Bump');bump.inputs['Strength'].default_value=.45;bump.inputs['Distance'].default_value=.003;feed(bump.inputs['Height'],fine)
 bs=node('BsdfPrincipled');feed(bs.inputs['Normal'],bump.outputs[0])
 target=node('TexImage');nt.nodes.active=target
 targets.append((target,emit,output,bs,[col,rough,metal]))
images=[]
for j,tag in enumerate(['BaseColor','Roughness','Metallic','Normal']):
 im=b.data.images.new(name+tag,2048,2048,alpha=False);images.append(im)
 if j:im.colorspace_settings.name='Non-Color'
 for target,emit,output,bs,values in targets:
  target.image=im;nt=target.id_data;nt.nodes.active=target
  if j<3:feed(emit.inputs[0],values[j])
  else:feed(output.inputs[0],bs.outputs[0])
 print('BAKE',tag,flush=True);ops.object.bake(type='EMIT' if j<3 else 'NORMAL')
 im.filepath_raw=str(docs/(name+'_'+tag+'.png'));im.file_format='PNG';im.save()
for obj in objects:
 p=Vector(pivots[obj.name]);obj.data.transform(Matrix.Translation(-p));obj.location=p
 obj.data.materials.clear()
 m=b.data.materials.new(name+'_'+obj.name);obj.data.materials.append(m);m.use_nodes=True
 nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
 for i,key in enumerate(['Base Color','Roughness','Metallic','Normal']):
  n=node('TexImage');n.image=images[i];src=n.outputs[0]
  if i==3:
   normal=node('NormalMap');feed(normal.inputs['Color'],src);src=normal.outputs[0]
  feed(bs.inputs[key],src)
 if obj.name=='Tank':bs.inputs['Alpha'].default_value=.34;m.surface_render_method='DITHERED'
 if obj.name=='Warning':
  bs.inputs['Emission Color'].default_value=(1,.12,.006,1);bs.inputs['Emission Strength'].default_value=2
 if obj.name=='Void':
  bs.inputs['Specular IOR Level'].default_value=0
 obj.modifiers.new("Export faces","TRIANGULATE")
 obj.modifiers.new('Normals','WEIGHTED_NORMAL').keep_sharp=True
ops.export_scene.gltf(filepath=str(out/(name+'.glb')),export_format='GLB',export_apply=True,export_tangents=True,use_selection=True)
print('EXPORTED',flush=True)
sc.cycles.samples=9;sc.cycles.use_denoising=True;sc.render.resolution_x=1440;sc.render.resolution_y=1000;sc.render.resolution_percentage=100
sc.world.use_nodes=True;sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.31,.33,.38,1)
target=Vector((0,-.12,.73) if tool else (0,0,-.12) if floor else (0,.35,1.19))
ops.object.camera_add(location=(2.8,-4,4.6) if floor else (2.6,-6,3.6))
cam=sc.camera=b.context.object;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=3.19 if tool else 5.68 if floor else 5.55
for p,c,power in [((-3,-4,5),(1,.84,.66),650),((4,1,4),(.65,.83,1),720),((0,3,6),(1,.93,.82),470)]:
 ops.object.light_add(type='AREA',location=p);o=b.context.object;o.rotation_euler=(target-o.location).to_track_quat('-Z','Y').to_euler();o.data.energy=power;o.data.color=c;o.data.size=3
ops.mesh.primitive_plane_add(size=200,location=(0,0,-2 if floor else -.01))
for state in (['studio'] if tool else ['closed','open']):
 if state=='open':
  if floor:
   for s in [-1,1]:b.data.objects['Hatch_Door_'+('L' if s<0 else 'R')].rotation_euler.y=s*1.48
  else:b.data.objects['Gate_Shutter'].hide_render=True
 sc.render.filepath=str(docs/(name+'_'+state+'.png'));ops.render.render(write_still=True)

