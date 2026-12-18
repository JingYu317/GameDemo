# Blender 4.3 - meters. XY = Unity XZ. Z = height.
import bpy, math, json, struct, random, collections, numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from math import pi,sin,cos,radians
src=ROOT/f'{SNUM:02}'
shared=ROOT.parents[1]/'Assets/Demo/Resources/NightShift/SortingA'
dst=shared/f'L{SNUM:02}'
dst.mkdir(exist_ok=True)
(dst/'Plan.json').write_bytes((src/'Plan.json').read_bytes())
P=json.loads((dst/'Plan.json').read_text(encoding='utf-8-sig'))
R=P['rooms']
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(290+SNUM)
S=bpy.context.scene
S.unit_settings.system='METRIC'
S.render.engine='BLENDER_EEVEE_NEXT'
# surfaces: hex, metallic fraction. 2 for emissive, 3 for road paint.
pal={
'ink':(0x243040,.60),'black':(0x111925,.34),'gun':(0x526379,.62),'deck':(0x606b80,.28),
'rim':(0x99a4b0,.78),'alu':(0xced4d8,.72),'rust':(0x9c5032,.47),'blue':(0x26587a,.45),
'patrol':(0xe9a32a,.29),'arm':(0xff9214,.36),'signal':(0xcd4834,.32),'aqua':(0x178b87,.42),
'carton':(0x996837,.02),'kraft':(0xbf9565,.02),'tape':(0xedd6aa,.03),'label':(0xf2eadd,0),
'road':(0xbfcfdb,3),'amber':(0xffb74a,2),'warm':(0xffd698,2),'teal':(0x3df7ec,2),'led':(0xff5326,2),
'paint':(0xd99421,3),'guide':(0x59e3d0,3),'void':(0x111623,.05)}
pal['trim']=(int(P['color'],16),.48)
pal['accent']=(int(P['color'],16),2)
pal['deck']=(int(P['floor'],16),.31)
mats=[]
for name,(v,metal) in pal.items():
    ma=bpy.data.materials.new(name)
    col=[((v>>j&255)/255)**2.2 for j in (16,8,0)]
    ma.diffuse_color=(*col,1)
    ma.metallic=metal if metal<=1 else 0
    ma.roughness=.43
    mats.append(ma)
colors={n:i for i,n in enumerate(pal)}
groups=collections.defaultdict(lambda:[[],[],[]]); group='base'
I=Matrix.Identity(3); T=Vector((0,0,0)); A=I
def local(x,y,h=0,deg=0):
    global T,A
    T=Vector((x,y,h));A=Matrix.Rotation(radians(deg),3,'Z')
def geom(v,f,m,b):
    vs,fs,ms=groups[group,round(b,3)]
    ix=len(vs)
    vs.extend([tuple(T+A@Vector(p)) for p in v])
    fs.extend([tuple(i+ix for i in face) for face in f])
    ms.extend([colors[m]]*len(f))
cube=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
def box(x,y,z,w,d,h,m,b=0,angle=0,rot=None):
    C=Vector((x,y,z))
    rot=rot if rot is not None else Matrix.Rotation(radians(angle),3,'Z')
    geom([C+rot@Vector((i*w/2,j*d/2,k*h/2)) for k in (-1,1) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]],cube,m,min(b,.32*min(w,d,h)))
def link(a,b,w,d,m,bevel=.0):
    u,v=Vector(a),Vector(b)
    dv=v-u
    box(*((u+v)*.5),w,d,dv.length,m,bevel,rot=dv.to_track_quat('Z','Y').to_matrix())
def tube(a,b,r,m,n=12):
    u,v=Vector(a),Vector(b);axis=(v-u).normalized()
    flip=Vector((0,0,1)) if abs(axis.z)<.9 else Vector((0,1,0))
    h=axis.cross(flip).normalized()*r;t=axis.cross(h)
    geom([point+h*cos(i*2*pi/n)+t*sin(i*2*pi/n) for point in [u,v] for i in range(n)],
         [tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],m,0)
def drum(x,y,z,r,h,m,n=16):tube((x,y,z),(x,y,z+h),r,m,n)
def stamp(text,x,y,size,angle=0,col='road',h=.021):
    font=bpy.data.curves.new(text,'FONT');font.body=text;font.size=size;font.extrude=.002
    font.align_x='CENTER';font.align_y='CENTER';font.space_character=1.18
    ob=bpy.data.objects.new(text,font);S.collection.objects.link(ob)
    ob.location=(x,y,h);ob.rotation_euler[2]=radians(angle)
    bpy.context.view_layer.update()
    mesh=bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    geom([ob.matrix_world@v.co for v in mesh.vertices],[tuple(f.vertices) for f in mesh.polygons],col,0)
    bpy.data.objects.remove(ob,do_unlink=True);bpy.data.meshes.remove(mesh)
lamps=[]; footprints=[]
def pool(x,y,r,power,blue=False):
    p=T+A@Vector((x,y,0))
    lamps.append([p.x,p.y,r,power,int(blue)])
def ao(x,y,w,d,strength=.7):
    p=T+A@Vector((x,y,0))
    q=A@Vector((w,d,0))
    footprints.append([p.x,p.y,abs(q.x),abs(q.y),strength])
def rail(x,y,length,deg=0,h=1.05):
    local(x,y,0,deg)
    box(0,0,.095,length,.28,.19,'gun')
    for z in (.48,h):box(0,0,z,length,.074,.075,'patrol',.016)
    n=math.ceil(length/2)
    for j in range(n+1):
        a=length*(j/n-.5)
        box(a,0,h*.5,.085,.085,h,'patrol')
        box(a,0,.22,.155,.155,.38,'ink')
    ao(0,0,length,.32)
def parcel(x,y,z,s=1,ang=0):
    m=random.choice(['kraft','carton'])
    w=.86*s;d=.64*s;h=.56*s
    box(x,y,z+h*.5,w,d,h,m,.022,ang)
    box(x,y,z+h*.5,.12*s,d+.008,h+.008,'tape',0,ang)
    box(x+.19*s,y,z+h+.007,.195*s,.235*s,.009,'label',0,ang)
    box(x+.2*s,y,z+h+.014,.12*s,.07*s,.004,'ink',0,ang)
def cage(x,y,ang=0):
    local(x,y,0,ang);ao(0,0,2.25,1.68)
    box(0,0,.14,2.24,1.64,.19,'gun',.035)
    for i in [-1,1]:
        for j in [-1,1]:
            box(i*1.06,j*.77,.8,.095,.095,1.58,'rim')
            box(i*1.06,j*.77,1.54,.12,.12,.23,'patrol')
        for z in [.37,.86,1.54]:
            box(0,i*.77,z,2.17,.055,.055,'rim')
            box(i*1.06,0,z,.055,1.54,.055,'rim')
        for k in range(-5,6):box(k*.176,i*.77,.925,.019,.019,1.22,'gun')
        for k in range(-3,4):box(i*1.06,k*.195,.925,.019,.019,1.22,'gun')
        for j in [-1,1]:
            parcel(i*.46,j*.35,.24,1,random.uniform(-4,4))
            if random.random()<.82:parcel(i*.46,j*.35,.81,.92,random.uniform(-6,6))
    box(0,-.82,1.18,.58,.04,.32,'ink');box(0,-.85,1.18,.48,.02,.22,'label')
def container(x,y,ang,m):
    local(x,y,0,ang);ao(0,0,5.35,2.6)
    box(0,0,1.29,5.3,2.52,2.58,m,.06)
    for k in range(-9,10):
        box(k*.262,0,2.59,.106,2.33,.065,m)
        for i in [-1,1]:box(k*.262,i*1.265,1.27,.117,.072,2.35,m)
    for i in [-1,1]:
        for j in [-1,1]:
            box(2.61*i,j*1.24,1.29,.135,.135,2.61,'gun')
            box(0,j*1.26,1.31+i*1.24,5.35,.12,.13,'gun')
            box(2.67*i,j*.56,1.29,.04,1.075,2.28,'ink')
            box(2.705*i,j*.56,1.29,.04,.99,2.16,m)
            for t in [-1,1]:box(2.74*i,j*.56+.28*t,1.29,.045,.05,2.22,'rim')
        box(1.84,i*1.315,1.94,.66,.014,.32,'label')
        box(1.84,i*1.33,1.96,.52,.012,.075,'ink')
def cabinet(x,y,ang=0,screen=True):
    local(x,y,0,ang);ao(0,0,1.37,.93)
    box(0,0,1.07,1.32,.88,2.14,'gun',.05)
    box(0,-.45,1.04,1.16,.06,1.86,'ink',.025)
    box(0,-.5,1.51,.87,.07,.55,'aqua' if screen else 'gun',.014)
    for i in range(6):
        box(0,-.504,.31+i*.087,.92,.06,.026,'gun')
        if screen:box(-.17,-.544,1.34+i*.063,.29+.05*(i%3),.007,.017,'teal')
    for i,m in enumerate(['signal','amber','teal']):box(.12+.15*i,-.518,1.012,.082,.04,.095,m)
    box(0,0,2.135,1.39,.94,.09,'rim',.023)
    box(0,0,2.187,.91,.6,.015,'ink')
    for i in range(-3,4):box(i*.112,0,2.2,.055,.55,.03,'gun')
def belt(x,y,n,ang=0):
    local(x,y,0,ang);ao(0,0,n,1.9)
    box(0,0,.83,n,1.68,.27,'ink',.036)
    for i in range(int(n/.24)):
        a=-n*.5+.14+i*.24
        tube((a,-.72,1),(a,.72,1),.104,'rim' if i%3 else 'gun',8)
    for s in [-1,1]:
        box(0,s*.81,1.09,n,.123,.27,'gun',.028)
        box(0,s*.81,1.23,n,.08,.04,'alu')
        for i in range(int(n/1.75)):
            a=-n*.5+.8+i*1.75
            box(a,s*.75,.44,.13,.14,.88,'gun')
            box(a,s*.85,.92,.22,.09,.36,'patrol')
    if ang==0:
        lanes.append([x,y,n])
    else:
        for i in range(int(n/1.72)):
            parcel(-n*.5+.72+i*1.72,0,1.105,1)
def arm(x,y,ang=0):
    global group
    old=group;group="Pivot"+str(len(pivots));pivots.append([x,y])
    local(x,y,0,ang);ao(0,0,2.24,2.24)
    box(0,0,.16,2,2,.32,'gun',.055)
    for r,z,h,m in [(.87,.3,.16,'ink'),(.69,.46,.23,'patrol'),(.59,.69,.2,'black'),(.51,.89,.34,'arm')]:
        drum(0,0,z,r,h,m,24)
    p=[(0,0,1.26),(-.78,0,3.1),(1.42,0,3.47),(1.83,0,2.69)]
    for k,(u,v) in enumerate(zip(p,p[1:])):
        link(u,v,.54-k*.09,.56-k*.13,'arm',.072)
        for j in [-1,1]:
            a=Vector(u)+Vector((.05,.29*j,.08));b=Vector(v)+Vector((.05,.29*j,.08))
            tube(a,b,.065,'ink');tube(a,(a+b)*.5,.09,'rim')
    for k,(a,b,h) in enumerate(p):
        for r,d,m in [(.38,.35,'arm'),(.295,.39,'ink'),(.229,.42,'gun'),(.12,.44,'alu')]:
            tube((a,-d,h),(a,d,h),r*(1-k*.122),m,20)
    drum(1.83,0,2.38,.2,.3,'gun')
    box(1.83,0,2.36,.71,.28,.16,'ink')
    for i in [-1,1]:link((1.83+.32*i,0,2.36),(1.83+.2*i,0,2),.1,.18,'patrol')
    group=old
def baywall(x,y,n,ang=0):
    local(x,y,0,ang)
    ao(0,0,n,.95)
    box(0,.25,3.26,n,.55,7,'ink')
    for k in range(round(n/4)):
        a=(k+.5)*4-n*.5
        box(a,0,2.6,3.88,.24,5.8,'gun',.035)
        box(a,-.14,2.23,3.51,.12,3.68,'ink')
        box(a,-.22,2.15,3.34,.09,3.4,'gun')
        for s in [-1,1]:
            box(a+s*1.82,-.33,3.12,.17,.41,6.7,'ink')
            box(a+s*1.82,-.58,1.05,.14,.11,1.8,'patrol')
        box(a,-.47,4.44,2.39,.44,.39,'black',.06)
        box(a,-.72,4.42,1.97,.095,.146,'warm')
        box(a,-.55,4.24,2,.29,.05,'warm')
        box(a,-.23,5.66,3.4,.15,.98,'black')
        for j in range(5):box(a,-.34,5.3+j*.17,3.33,.09,.06,'gun')
        pool(a,-1.9,3.65,1.25)
    for z in (4.94,6.47):
        tube((-n*.5,-.57,z),(n*.5,-.57,z),.109,'rust' if z>5 else 'rim')
        for k in range(int(n*.5)):
            a=k*2-n*.5
            tube((a,-.57,z),(a+.1,-.57,z),.155,'ink')
def door(x,y,ang,blue):
    local(x,y,0,ang)
    m='teal' if blue else 'amber'
    box(0,.45,2.49,6.9,.67,5.1,'ink',.06)
    for k in range(22):
        box(0,.04,.21+k*.18,4.97,.15,.167,'aqua' if blue else 'gun',.018)
    for s in [-1,1]:
        box(s*2.83,0,2.4,.63,1.2,4.94,'gun',.06)
        box(s*2.54,-.65,2.03,.137,.1,3.94,m)
        box(s*3.22,-.51,2.64,.12,.35,5.39,'rim')
        for k in range(5):box(s*2.87,-.626,.32+k*.4,.35,.19,.18,'patrol')
    box(0,-.26,4.6,6.37,1.17,.83,'ink',.07)
    box(0,-.88,4.63,3.86,.09,.115,m)
    box(0,0,.09,4.8,.27,.17,m)
    pool(0,-.64,5,3.7,blue)
def pipe(x,y,n,ang=0):
    local(x,y,0,ang);ao(0,0,n,1.6)
    for k in range(3):
        d=(k-1)*.69
        tube((-n/2,d,.28),(n/2,d,.28),.26 if k else .18,'gun' if k else 'rust',16)
        for j in range(int(n/3)):
            p=-n/2+j*3+.02
            tube((p,d,.28),(p+.15,d,.28),.325,'ink',16)
            tube((p+.015,d,.28),(p+.046,d,.28),.332,'rim',16)
def inside(x,y):return any(r['x']<=x<r['x']+r['w'] and r['z']<=y<r['z']+r['d'] for r in R)
def perimeter(x,y,n,ang):
    rail(x,y,n,ang)
    box(0,0,-1.54,n,.35,3.12,'ink')
    for k in range(int(n/2)):
        a=-n*.5+k*2+1
        box(a,0,-1.56,.17,.55,3.11,'gun')
        box(a,.22,-.69,.98,.09,.124,'amber')
        box(a,-.22,-.69,.98,.09,.124,'amber')
        box(a,0,.21,.27,.35,.095,'amber' if k%2 else 'ink')
def deck():
    global group
    group='Sunken utility run'
    local(0,0)
    box(-22,0,-3.49,138,86,.3,'void')
    for k in range(-7,9):
        y=3*k
        tube((-85,y,-2.93),(44,y,-2.93),.27,'ink')
        tube((-85,y+.66,-3),(44,y+.66,-3),.19,'gun')
    for i,r in enumerate(R):
        x,y,w,d=[r[k] for k in ('x','z','w','d')]
        group='A%d deck'%i
        local(0,0)
        box(x+w/2,y+d/2,-.37,w,d,.52,'ink')
        for a in range(0,w,3):
            for j in range(0,d,3):
                m=min(3,w-a);n=min(3,d-j)
                box(x+a+m/2,y+j+n/2,-.064,m-.018,n-.018,.126,'deck',.016)
                for k in [-1,1]:box(x+a+m/2+k*(m/2-.113),y+j+.12,.001,.061,.053,.005,'ink')
        for axis in range(4):
            u,v=[(1,0),(1,0),(0,1),(0,1)][axis]
            ox,oy=[(x,y),(x,y+d),(x,y),(x+w,y)][axis]
            dx,dy=[(0,-1),(0,1),(-1,0),(1,0)][axis]
            count=w if axis<2 else d
            start=0
            for k in range(count+1):
                px=ox+(k+.5)*u;py=oy+(k+.5)*v
                gap=inside(px+dx*.2,py+dy*.2) or (ox==Y and axis==2 and c-3<py<c+3)
                if k<count and not gap:continue
                if k>start:
                    mid=(k+start)/2
                    perimeter(ox+u*mid+.16*dx,oy+v*mid+.16*dy,k-start,axis//2*90)
                    box(0,-.49*(dy-dx),.004,k-start,.083,.008,'paint')
                    for j in range(k-start):
                        box(j+.5-(k-start)/2,-.68*(dy-dx),.005,.48,.082,.009,'paint')
                start=k+1
        if i in (1,4):
            local(x+w/2,y+d/2)
            for k in [-1,1]:
                box(0,k*2.86,.86,.67,.58,1.72,'ink',.07)
                box(0,k*2.86,1.74,.61,.53,.1,'amber')
                box(0,k*2.86,1.83,.45,.35,.11,'gun')
            box(0,0,.008,1.28,5.47,.015,'ink')
            for j in range(-6,7):box(0,j*.4,.02,.73,.14,.012,'patrol',0,24)
            pool(0,0,3,1.3)
    group='Wayfinding'
    for a,b in zip(P['route'],P['route'][1:]):
        dx,dy=b[0]-a[0],b[1]-a[1]
        for j in range(max(1,round(math.hypot(dx,dy)/4))):
            t=(j+.5)/max(1,round(math.hypot(dx,dy)/4))
            local(a[0]+t*dx,a[1]+t*dy,0,math.degrees(math.atan2(dy,dx)))
            for k in (-1,1):box(0,k*.32,.02,1,.21,.016,'road',0,-k*42)
            box(-.96,0,.018,.55,.085,.011,'road')
    for j in (4,7):
        local(wx,m+sign*j,0,90*sign)
        for k in (-1,1):box(0,k*.32,.02,1,.21,.016,'guide',0,-k*42)
    local(0,0)
    stamp('IN  /  %02d'%stage,Y+5,c-4,1.22)
    stamp('B%02d'%stage,X+5,m-5,1.55)
    stamp('SERVICE',wx,wy-2*sign,.78,0,'guide')
    stamp('%02d   /   '%stage+P['code'],0,10,.91)
    for j in [-1,1]:
        for k in [-1,1]:
            box(wx+j*1.1,wy+k*.73,.012,.11,.78,.018,'guide')
            box(wx+j*.77,wy+k*1.1,.012,.71,.1,.018,'guide')
        for i in range(23):box(i-11,j*11,.02,.16,.51,.018,'paint',0,34)
        for i in range(4):
            box(12.8*j,i*4-6,.018,.19,2.1,.02,'paint')
    for x,y in [(Y+9,c-5),(X+6,m+5),(X+14,m-5),(9,6),(-8,-7)]:
        box(x,y,.014,1.55,1.36,.014,'ink')
        for i in range(-5,6):box(x+i*.13,y,.029,.065,1.23,.021,'gun')
stage=SNUM;kind=P['kind'];sign=P['sign']
Y=R[0]['x'];c=R[0]['z']+8;X=R[2]['x'];m=R[2]['z']+8;wx=P['work']['x'];wy=P['work']['z']
deck()
pivots=[];lanes=[]
def platform(x,y,w,d):
    local(x,y)
    box(0,0,-.39,w,d,.7,'ink')
    for j in range(int(w/2)):box(-w/2+1+j*2,0,-.041,1.97,d-.07,.078,'gun')
    for j in [-1,1]:
        box(0,j*d*.49,-.44,w,.12,.26,'rim')
        for i in range(int(w/3)):box(-w*.5+1.1+i*3,j*d*.45,-1.74,.29,.33,3.33,'gun')
def unit(x,y,i):
    local(x,y);ao(0,0,3.95,3.32)
    box(0,0,.16,4.1,3.36,.35,'ink',.07)
    box(0,0,.345,3.8,3.07,.07,'gun')
    for j in [-1,1]:
        box(j*1.74,-1.55,.4,.35,.31,.2,'patrol')
        box(j*1.32,-1.59,.41,.23,.12,.17,'accent')
    pool(0,-1.75,4,1.65,stage in (5,11,15,20,24,28))
    if stage in (9,14):
        crane=stage in (6,22,27)
        h=4.1+.38*(i%3)
        for j in [-1,1]:
            box(j*1.52,0,h/2,.38,1.69,h,'gun',.064)
            box(j*1.52,-.89,h/2,.19,.16,h-.37,'trim')
            tube((j*.94,0,1),(j*.94,0,h),.088 if crane else .26,'rim')
        box(0,0,h,4.18,1.97,.63,'trim',.07)
        box(0,-1,h,2.3,.11,.13,'accent')
        box(0,0,1.22+.49*(i%3),2.38,1.8,.77,'gun',.08)
        for j in range(-3,4):box(j*.29,-.918,1.22+.49*(i%3),.153,.059,.51,'patrol',rot=Matrix.Rotation(.46,3,'Y'))
        if not crane:drum(0,0,.4,1.24,.43,'black');drum(0,0,.84,1.07,.07,'accent')
    elif stage==4:
        for j in [-1,1]:
            drum(j*.81,0,.41,.76,.71,'ink')
            drum(j*.81,0,1,.42,2.65,'accent')
            for k in range(8):drum(j*.81,0,1.15+k*.31,.61,.185,'trim' if k%2 else 'rust')
            drum(j*.81,0,3.58,.56,.33,'rim')
        box(0,0,4,3.26,.31,.18,'gun')
    else:
        box(0,0,1.46,3.21,2.8,2.12,'trim',.19)
        box(0,-1.35,1.78,2.93,.25,.82,'ink',.078)
        for j in [-1,1]:
            box(j*.74,-1.5,1.77,1.28,.09,.59,'aqua',.023)
            box(j*1.14,-1.46,1.03,.47,.12,.17,'accent')
            box(j*1.34,0,2.56,.14,2.69,.12,'gun')
        for k in range(6):box(0,k*.31-.79,2.56,1.92,.2,.105,'ink')
for script in ('stations.py','markings.py'):
    exec(compile((ROOT/script).read_text(encoding='utf-8-sig'),script,'exec'))
group="Infeed" 
platform(Y-2,c,4,18)
door(Y-.9,c,90,True)
for ix,(x,y,w,d) in enumerate([(Y+9,c,18,16),(wx,m,R[2]['w'],16),(0,0,28,24)]):
    group='Sector'+str(ix)
    edges(x,y,w,d)
    top=y+d/2
    if ix!=1:platform(x,top+3.47,w,7)
    if ix!=1 or sign>0:platform(x,y-d/2-2,w,4)
    if ix==1:
        # leave the service spur clear, including its sight line
        top+=6 if sign>0 else 0
        platform(x,top+3.41,w,7)
        if sign<0:
            for k in [-1,1]:platform(x+6.53*k,y-d/2-3,4.91,6)
    baywall(x,top+6.8,4*(w//4))
    if ix==0:
        if stage in (2,6,8,10,17,19,25,27,28):
            belt(x,top+1.54,15)
            arm(x-1.48,top+3.82,-34)
        else:
            landmark(x-1.24,top+2.33,1)
            pipe(x-1.78,top+5.29,6.42)
        landmark(x+4.3,top+4.12,0)
        cage(x-6.71,top+4.45)
        cabinet(x-4.44,top+4.27)
    elif ix==1:
        for k in [-1,1]:
            landmark(x+k*6.23,y+10.66,stage+k)
            if sign>0:
                platform(x+6.2*k,y+11,4.4,6)
                cage(x+6.25*k,y+15.46)
        if sign>0:
            for k in range(-2,3):cabinet(wx+k*1.48,wy+4.88)
        else:landmark(x,top+3,stage)
        local(0,0);pool(wx,wy,3.43,2.12,True)
    else:
        # Landmark and two service bays. Local coordinates reset before track details.
        for k in (-1,1):
            landmark(10.4*k,15.35,k+stage)
            if (stage+k//2)%3==0:arm(5.55*k,15.51,k*26)
            elif (stage+k//2)%3==1:
                cabinet(6.52*k,15)
                cage(4.46*k,14.71)
                pipe(5.43*k,17.1,4.13)
            else:container(5.29*k,15.52,0,'blue' if sign>0 else 'rust')
        landmark(0,15.23,stage)
        local(0,0)
        if stage in [8,19,24,25,30]:
            for track_y in ([13.78,16.72] if stage==25 else [15.28]):
                for k in (-1,1):box(0,track_y+k*.57,.096,27,.14,.13,'rim')
    bot=y-d/2
    if ix!=1 or sign>0:
        for j in range(int(w/2.6)):
            px=x-w/2+1.47+j*2.58
            if (j+stage)%4==1:
                local(px,bot-1.48)
                for k in (-1,1):
                    drum(k*.48,0,.01,.44,1.12,'rust' if stage%2 else 'blue')
                    for h in (.14,.83,1.09):drum(k*.48,0,h,.465,.058,'rim')
                    drum(k*.48+.19,0,1.13,.091,.043,'ink')
            elif (j+stage)%3:cage(px,bot-1.48)
            else:cabinet(px,bot-1.5,180)
        rail(x,bot-3.12,w)
        pipe(x,bot-4.79,w)
    else:
        for k in [-1,1]:
            cage(x+k*6.51,bot-1.62)
            pipe(x+k*6.69,bot-4.64,4.7)
    local(0,0)
    for j in [-1,1]:
        pool(x+j*5,bot+.22,4,1.1)
        for k in range(2):box(x+j*5+k*.75,bot,.25,.56,.13,.13,'warm')
for a in [R[1],R[4]]:
    x=a['x']+a['w']/2;y=a['z']+3
    for k in [-1,1]:
        platform(x,y+k*6,6,6)
        if k>0:landmark(x,y+5.22,stage)
        else:
            for j in (-1,1):cabinet(x+j*1.32,y-4.43)
            pipe(x,y-7.36,6)
group='Return'
for j in range(5):
    cage(15.57,j*4.45-9.1)
platform(16,0,4,24)
pipe(17.66,0,25,90)
for k in range(-8,3):
    local(k*8,-21)
    box(0,0,-2.25,7.9,4,1.45,'gun')
    for j in range(7):box(j-3,0,-1.51,.77,3.52,.15,'ink')
    box(0,0,-1.39,3,.1,.15,'accent')
local(0,0)
(src/'bake.json').write_text(json.dumps([lamps,footprints]),encoding='utf-8')
group="Transit"
local(0,0)
parcel(0,0,0,1.08)
(dst/"Rig.json").write_text(json.dumps(dict(arms=[dict(x=x,z=y) for x,y in pivots],belts=[dict(x=x,z=y,span=n) for x,y,n in lanes])))
def build():
    batches=[]
    total=0
    metrics=[]
    for (name,bvl),(vs,fs,ms) in groups.items():
        me=bpy.data.meshes.new(name)
        me.from_pydata(vs,[],fs);me.update()
        ob=bpy.data.objects.new(name,me)
        S.collection.objects.link(ob)
        for m in mats:me.materials.append(m)
        me.polygons.foreach_set('material_index',np.array(ms,dtype=np.int32))
        if bvl:
            mod=ob.modifiers.new('Rolled edges','BEVEL');mod.width=bvl;mod.segments=1;mod.use_clamp_overlap=True
            bpy.context.view_layer.update()
            e=ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
            ob.data=bpy.data.meshes.new_from_object(e)
            ob.modifiers.clear()
            bpy.data.meshes.remove(me)
            me=ob.data
        # Flat chart per hard face. Dot products onto an orthonormal basis preserve metric scale even on bevels.
        u=me.uv_layers.new(name='UV0_metre_tiles')
        for f in me.polygons:
            n=f.normal
            ref=Vector((0,1,0)) if abs(n.z)>.75 else Vector((0,0,1))
            side=ref.cross(n).normalized();up=n.cross(side)
            for ix in f.loop_indices:
                pos=me.vertices[me.loops[ix].vertex_index].co
                u.data[ix].uv=(pos.dot(side)/2,pos.dot(up)/2)
        # Export each loop once; reverse triangle winding for Y/Z exchange.
        typ=np.dtype([('pos','<3f'),('n','<3f'),('uv','<2f'),('rgba','4B')])
        buf=np.zeros(len(me.loops),dtype=typ)
        co=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get('co',co)
        vi=np.empty(len(me.loops),np.int32);me.loops.foreach_get('vertex_index',vi)
        buf['pos']=co.reshape(-1,3)[vi][:,[0,2,1]]
        uv=np.empty(len(me.loops)*2,np.float32);u.data.foreach_get('uv',uv);buf['uv']=uv.reshape(-1,2)
        counts=np.empty(len(me.polygons),np.int32);me.polygons.foreach_get('loop_total',counts)
        normals=np.empty(len(me.polygons)*3,np.float32);me.polygons.foreach_get('normal',normals)
        buf['n']=np.repeat(normals.reshape(-1,3)[:,[0,2,1]],counts,axis=0)
        mid=np.empty(len(me.polygons),np.int32);me.polygons.foreach_get('material_index',mid)
        rgba=np.array([[(v>>16)&255,(v>>8)&255,v&255,int(min(1,m)*224) if m<2 else (255 if m==2 else 240)] for v,m in pal.values()],np.uint8)
        buf['rgba']=np.repeat(rgba[mid],counts,axis=0)
        me.calc_loop_triangles()
        ids=np.empty(len(me.loop_triangles)*3,np.int32);me.loop_triangles.foreach_get('loops',ids)
        tri=ids.reshape(-1,3)[:,[0,2,1]]
        vec=buf['pos'][tri];uvs=buf['uv'][tri]
        l=np.linalg.norm(np.roll(vec,-1,axis=1)-vec,axis=2)
        t=np.linalg.norm(np.roll(uvs,-1,axis=1)-uvs,axis=2)
        keep=l>.03
        if keep.any():metrics.extend((t[keep]/l[keep]).tolist())
        batches.append((name.split(' ')[0],buf,tri))
        total+=len(tri)
    with open(dst/'Deck.bytes','wb') as file:
        keys=sorted(set(k for k,_,_ in batches))
        file.write(struct.pack('<i',len(keys)))
        for k in keys:
            file.write(struct.pack('<i',100 if k=="Transit" else (1+int(k[5:]) if k.startswith("Pivot") else 0)))
            buf=[];idx=[];offset=0
            for j,b,t in batches:
                if k!=j:continue
                buf.append(b);idx.append(t+offset);offset+=len(b)
            v=np.concatenate(buf);f=np.concatenate(idx)
            file.write(struct.pack('<ii',len(v),f.size))
            file.write(v.tobytes());file.write(f.tobytes())
    info=dict(triangles=total,batches=len(keys),uv_per_meter_percentiles=np.percentile(metrics,[0,1,50,99,100]).tolist())
    print('DECK',info)
    (src/'density.json').write_text(json.dumps(info))
build()

tex=bpy.data.images.load(str(shared/'MillScale.png'))
for m in mats:
    m.use_nodes=True
    tree=m.node_tree;bs=tree.nodes.get('Principled BSDF')
    color=tuple(m.diffuse_color)
    node=tree.nodes.new('ShaderNodeTexImage');node.image=tex;node.location=(-770,360)
    mul=tree.nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.location=(-420,320)
    mul.inputs[0].default_value=1;mul.inputs[2].default_value=tuple(v*5 for v in color[:3])+(1,)
    tree.links.new(node.outputs[0],mul.inputs[1]);tree.links.new(mul.outputs[0],bs.inputs['Base Color'])
    bs.inputs['Metallic'].default_value=m.metallic;bs.inputs['Roughness'].default_value=.45
    if pal[m.name][1]==2:
        bs.inputs['Emission Color'].default_value=color
        bs.inputs['Emission Strength'].default_value=4
tex.pack()
# Instance parcels in the editable Blender assembly.
master=next(o for o in S.objects if o.name.startswith('Transit'))
for x,y,n in lanes:
    for j in range(int(n/2)):
        item=bpy.data.objects.new("Belt parcel",master.data)
        S.collection.objects.link(item);item.location=(x-n*.5+1.04+j*2,y,1.11)
master.hide_render=True;master.hide_set(True)
bpy.ops.object.camera_add(location=(-3,-52,55))
cam=bpy.context.object;S.camera=cam;cam.rotation_euler=(Vector((-21,0,0))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=83
bpy.ops.object.light_add(type='SUN',location=(0,0,22));bpy.context.object.data.energy=2.3;bpy.context.object.rotation_euler=(.7,-.4,0)
for x,y,r,p,c in lamps:
    bpy.ops.object.light_add(type='POINT',location=(x,y,2.9))
    light=bpy.context.object.data;light.energy=200*p;light.color=(.18,1,.95) if c else (1,.57,.29);light.shadow_soft_size=.65
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Sector.blend'),compress=True)

