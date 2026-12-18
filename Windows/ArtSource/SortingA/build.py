# Blender 4.3 - meters. XY = Unity XZ. Z = height.
import bpy, math, json, struct, random, collections, numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from math import pi,sin,cos,radians
src=Path(__file__).resolve().parent
dst=src.parents[1]/'Assets/Demo/Resources/NightShift/SortingA'
P=json.loads((dst/'Plan.json').read_text(encoding='utf-8-sig'))
R=P['rooms']
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(290)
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
                gap=inside(px+dx*.2,py+dy*.2) or (ox==-55 and axis==2 and -7<py< -1) or (oy==10 and axis==1 and -1<px<4)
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
    for a,b,ang in [(-50,-4,6),(-46,-3,33),(-42,.15,16),(-38,1,0),(-35,1,0),(-31,1,0),(-26,1,-12),(-22,-.8,-25),(-18.83,-2,0),(-15.65,-2,0),(-12.4,-2,0),(-8,-2,0),(-23,5.75,90),(-23,8.32,90)]:
        local(a,b,0,ang)
        m='guide' if ang==90 else 'road'
        for k in [-1,1]:box(-.03,.32*k,.027,1.03,.219,.012,m,0,-k*42)
        for k in range(2):box(-.86-k*.41,0,.02,.275,.075,.015,m)
    local(0,0)
    for a,b,t in [(-50,-6.4,'A1'),(-28.5,1,'A2'),(-4,-2,'A3')]:
        stamp(t,a,b,1.72)
        box(a,b-.87,.02,2.3,.09,.014,'road')
    stamp('SERVICE',-23.5,10.18,.72,0,'guide')
    stamp('03    /    DISPATCH',4,7.3,.83)
    for k in [-1,1]:
        for j in [-1,1]:
            box(1+8*k,6*j,.014,1.45,.11,.012,'paint')
            box(1+8.68*k,5.39*j,.014,.11,1.27,.012,'paint')
deck()
pivots=[];lanes=[]

group='A1 inbound'
baywall(-48.5,10.95,20)
baywall(-61,-2,24,90)
door(-55.85,-4,90,True)
belt(-46,5.55,15)
arm(-46,7.98,-25)
cabinet(-54.32,7.66)
cabinet(-52.85,7.65)
cage(-50,7.5)
cage(-43,8.1)
container(-57,2.42,90,'blue')
container(-57.33,-9.42,90,'rust')
pipe(-49,-14.5,22)
for i in range(5):cage(-53+i*2.42,-10.41)
for k in range(3):cabinet(-37.95+k*1.58,-3.19)

group='A2 divider'
baywall(-32,16.48,12)
baywall(-20,18.72,12)
belt(-31.43,10.47,8)
belt(-34.52,6.64,5.73,90)
belt(-32.31,13.31,5.99)
arm(-36.77,5.53,25)
arm(-28.14,13.87,200)
cabinet(-38.2,8.07)
for i in range(2):cage(-37.53,9.74+i*2.24)
for i in range(4):cage(-37+i*2.48,-6.51)
pipe(-24,-9.38,26)
container(-21,-6.92,0,'blue')
container(-32.6,-12.47,0,'gun')
local(-23.52,16.48)
box(0,0,1.6,6.68,.89,3.2,'aqua',.042)
box(0,-.5,2.1,6.38,.2,1.72,'ink')
box(0,-.72,2.83,5.79,.11,.137,'teal')
box(0,-.92,.98,6.43,1.04,.14,'rim',.03)
for j in range(-2,3):
    box(j*1.12,-.95,.47,1.07,.87,.89,'ink')
    for k in range(3):box(j*1.12,-1.41,.25+.24*k,.97,.083,.193,'aqua')
    box(j*1.12,-.63,2.04,.78,.07,.54,'gun')
    for k in range(4):box(j*1.12-.27+.12*k,-.68,2,.053,.07,.15+.05*k,'teal')
pool(0,-2.13,4.36,3.2,True)
cabinet(-27.66,11,90)
cabinet(-28.1,9.76)
cabinet(-19.14,9.81)
for i in range(3):cage(-18.15,11.7+i*2.04)
group='A3 transfer'
container(-15,6,90,'blue')
container(-12.6,6,90,'rust')
cabinet(-15.43,2.17)
cabinet(-13.73,2.17)
cabinet(-12,2.17)
baywall(1,17.5,28)
door(1.26,11.46,0,False)
container(-6,12.16,0,'blue')
container(9,12.4,0,'rust')
for i in [-1,1]:cage(1.26+i*4.5,14.41)
belt(1,14.56,6)
arm(8.25,14.96,177)
for i in [-1,1]:
    container(15.26,i*7.45,90,'blue')
    if i==1:
        for k in range(4):cage(-9.54+k*2.65,-11.5)
    pipe(17.96,0,32,90) if i==1 else pipe(.88,-14.65,34)
container(5,-12.43,0,'blue')
container(11,-12.43,0,'rust')
# Distant racks and retaining walls fill sight lines at the extreme edges.
for j in range(-7,4):
    group='Lower return %d'%j
    local(8*j,0)
    box(0,-19,-2.1,7.92,3.8,2.45,'ink',.07)
    for k in range(-2,3):
        box(1.42*k,-19,-.84,1.19,2.8,.23,'gun')
        for t in range(-3,4):box(1.42*k,-19+t*.32,-.71,1.01,.18,.05,'ink')
    pool(0,-17,3,1.12)
    box(0,-17,-.98,2,.075,.117,'amber')
    box(0,19,1.88,7.94,3.82,5.12,'ink')
    box(0,19,4.53,7.8,3.68,.19,'gun')
    pipe(8*j,-22,8)
# floor glow targets
local(0,0)
box(14.85,0,-.18,4.1,6.25,.3,"gun")
# Crane runway, hoist trolley, chain, floor loading hatches and retaining berm 
group="Gantry"
local(0,0)
for a in (-9.72,11.94):
    box(a,12.09,3.4,.51,.56,6.8,'gun',.04)
    box(a,12.09,.44,1.08,.9,.87,'ink',.06)
    box(a,11.78,3.55,.24,.12,5.3,'patrol')
    for k in range(4):box(a,11.73,.91+.28*k,.39,.13,.14,'black')
    box(a,12.09,6.51,1.17,.85,.35,'rim')
    link((a,12.09,4.39),(a-1.65*(1 if a>0 else -1),12.09,6.32),.26,.24,'gun')
box(1.11,12.09,6.42,22.42,.55,.66,'patrol',.044)
for k in [-1,1]:box(1.11,12.09,6.42+k*.31,22.64,.81,.074,'ink')
for k in range(-9,12):box(k,11.81,6.42,.056,.035,.54,'gun')
box(-4.67,12.09,6.41,2.8,1.3,.83,'gun',.046)
for a in [-5.16,-4.18]:
    tube((a,11.68,6.42),(a,11.68,3.97),.034,'black')
    box(a,11.38,6.46,.54,.06,.25,'patrol')
box(-4.67,11.68,3.87,1.46,.39,.56,'patrol',.061)
for k in [-1,0,1]:box(-4.67+k*.36,11.462,3.88,.149,.037,.46,'ink',rot=Matrix.Rotation(.4,3,'Y'))
for a,b in [((-4.67,11.68,3.61),(-4.89,11.68,3.25)),((-4.89,11.68,3.25),(-4.67,11.68,3.07)),((-4.67,11.68,3.07),(-4.42,11.68,3.32))]:tube(a,b,.075,'rim')
for k in range(-2,3):
    box(14.97,k*1.04,.05,1.59,.96,.15,'ink')
    for j in range(-2,3):box(14.97,k*1.04+.16*j,.16,1.41,.052,.12,'gun')
for y in [-2.84,2.84]:
    box(14.61,y,.7,2.86,.32,1.34,'gun',.036)
    box(14.61,y,1.41,2.85,.21,.117,'warm')
for y in [-1.91,1.91]:
    box(13.25,y,.71,.42,.41,1.45,'patrol',.045)
    for i in range(3):box(13.25,y,.22+i*.4,.44,.44,.185,'ink')
    box(13.25,y,1.46,.42,.43,.086,'amber')
for x,y,n in [(-49,3.17,11),(-47,-8.21,14),(-27.97,-4.05,8),(-19,8.11,2),(1,-8.9,21),(1,8.92,21)]:
    for i in range(n):
        a=x+i-n*.5+.5
        box(a,y,.019,.105,.41,.011,'paint',0,-38)
        box(a+.292,y,.019,.105,.41,.011,'paint',0,-38)
for x,y,n in [(-47,4.34,16),(-27,-5.31,16),(-7.2,10.51,5),(8.89,10.5,6)]:
    for k in [-1,1]:
        a=x+k*(n*.5-.2)
        box(a,y,.66,.18,.19,1.39,'gun')
        box(a,y,1.34,.36,.31,.31,'amber',.04)
        box(a,y,1.53,.41,.36,.061,'black')
for x,y,n in [(-48.02,9.58,12),(-38.2,14.85,4),(-16,15.67,5),(10.08,16.1,5)]:
    local(x,y)
    for i in range(2):
        tube((-n*.5,0,3.34+i*.44),(n*.5,0,3.34+i*.44),.15,'gun' if i else 'rust')
        for k in [-1,1]:box(k*(n*.5-.14),0,1.94,.17,.42,3.89,'ink')
local(0,0)
pool(13,.1,3.64,1.79)
box(1.52,10.17,.18,5.02,.28,.36,'ink')
for j in range(-5,6):box(1.52+j*.44,10.15,.35,.21,.31,.05,'patrol',0,29)
pool(1.34,9.65,4.5,1.9)
# Fill drop below support pads
box(-32.58,-12.49,-1.38,5.92,2.89,2.76,'ink')
box(-42.53,10.33,-1.45,10.52,3.28,2.84,'ink')
for a,b in [(-50.2,3.55),(-24.5,-4.95),(3.91,-9.98),(8.09,9.96)]:
    pool(a,b,3,.77)

for x,y in [(-49,4),(-47,-9),(-33,5),(-29,-5),(-20,8),(-16,-5),(-5,10),(4,10),(7,-10),(-5,-10)]:
    pool(x,y,4.6,1.49)
    for j in [-1,1]:
        box(x+j*.6,y,.18,1.01,.16,.091,'warm')
# exported meshes are the evaluated Blender objects, with authored UV0 in meters
(src/'bake.json').write_text(json.dumps([lamps,footprints]),encoding='utf-8')
group="Transit"
local(0,0)
parcel(0,0,0,1.08)
(dst/"Rig.json").write_text(json.dumps(dict(arms=[dict(x=x,z=y) for x,y in pivots],belts=[dict(x=x,z=y,span=n) for x,y,n in lanes])))
group="Structural"
# Under-floor supports, covered service walkways, grates and panels
for x,y,w,d in [(-47,7.71,24,7.36),(-55.98,-3.1,5.96,20),(-48,-10.92,17,3.8),(-34.82,11.75,14.2,9.5),(-36.1,5.4,6,2.8),(-23.3,16.51,10,3.1),(-19,13.67,2.83,9.16),(-14,9.6,6,17.2),(-29,-6.92,24,3.75),(-36,-3.48,6,3),(-14,-6.95,6,4),(1,13.74,24,7.46),(1,-11.8,24,3.56),(14.79,0,3.55,23)]:
    box(x,y,-.265,w,d,.48,'ink')
    for k in [-1,1]:box(x,y+k*(d*.5-.06),-.32,w,.085,.37,'gun')
    for j in range(int(w/1.5)):box(x-w/2+j*1.5+.65,y,-.017,1.489,d-.04,.024,'gun')
    for j in range(math.ceil(w/4)):
        for i in [-1,1]:box(x-w/2+j*4+.6,y+i*(d/2-.22),-1.71,.38,.43,3.45,'gun')
# Camera-facing utility catwalks, structured lights, supports and drums
for x,y,w in [(-44,-12.24,23),(-21,-8.08,18),(1,-13.23,25),(-37.2,-4.47,3.3)]:
    rail(x,y,w)
    for j in range(int(w/2)):
        a=-w/2+j*2+.92
        box(a,0,-1.08,.19,.48,2.18,'gun')
        box(a,-.27,-.41,1.09,.08,.097,'amber')
        box(a,-.27,-1.03,1.38,.09,.78,'ink')
        for i in range(4):box(a,-.35,-.79-i*.14,1.23,.085,.054,'gun')
for x,y in [(-60,4),(-60,1),(-40,8.34),(-14,-7),(-16,-7),(-12,-7),(3.7,12),(11.7,14.75)]:
    local(x,y);ao(0,0,1.48,1.48)
    drum(0,0,0,.71,1.68,'blue')
    for z in [.14,.83,1.56]:drum(0,0,z,.734,.08,'rim')
    drum(0,0,1.7,.46,.123,'ink')
    drum(0,0,1.84,.27,.043,'patrol')
local(0,0)
for j in range(6):
    a=-3.85+j*1.88
    for k in [1,-1]:
        box(a,9.33*k,.01,1.68,.37,.018,'ink')
        for g in range(-4,5):box(a+g*.17,9.33*k,.025,.075,.31,.018,'gun')
for x,y in [(-48,-1),(-31,4.7),(-23,-3),(7,-5)]:
    box(x,y,.005,1.5,1.5,.02,'gun')
    box(x,y,.022,1.36,1.36,.022,'ink')
    for k in range(-5,6): box(x+.113*k,y,.036,.058,1.29,.026,'gun')
# Ground paint, safety dashes and a visible service pad
for k in [-1,1]:
    box(-23,12+k*1.13,.027,2.49,.08,.02,'guide')
    box(-23+k*1.21,12,.027,.08,2.3,.02,'guide')
    for j in range(-4,5):box(-23+.21*j,12+k*.965,.033,.113,.18,.025,'guide',0,23)
    for j in range(-6,7):box(-23+.156*j,12+k*.51,.016,.131,.81,.017,'gun')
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

tex=bpy.data.images.load(str(dst/'MillScale.png'))
# Keep source intact. Derive linear normal RG, roughness B and fine cavity A from the scan.
w,h=tex.size
raw=np.array(tex.pixels[:],np.float32).reshape(h,w,4)
gray=np.power(raw[:,:,:3].mean(2),1/2.2)
def blur(a):return sum(np.roll(a,(j,k),(0,1)) for j in (-1,0,1) for k in (-1,0,1))/9
fine=gray-blur(gray)
normal=np.stack([(np.roll(gray,1,i)-np.roll(gray,-1,i))*1.8 for i in [1,0]]+[np.ones_like(gray)],axis=2)
normal/=np.linalg.norm(normal,axis=2)[:,:,None]
data=np.zeros_like(raw)
data[:,:,:2]=normal[:,:,:2]*.5+.5
data[:,:,2]=np.clip(.48+(gray.mean()-gray)*1.22,.21,.88)
data[:,:,3]=np.clip(.983+fine*1.61,.48,1)
with open(dst/'Surface.bytes','wb') as file:
    file.write(struct.pack('<ii',w,h));file.write((data*255+.5).astype('uint8').tobytes())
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
bpy.ops.wm.save_as_mainfile(filepath=str(src/'SortingA.blend'),compress=True)

