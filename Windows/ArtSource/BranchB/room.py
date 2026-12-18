
W=node['width']//2;H=node['depth']//2;k=node['shape']
group='Floor';walls=[];node['walls']=walls
def bound(x,z,w,d):walls.append(dict(x=x,z=z,w=w,d=d))
def panel(x,z,w,d):
    local(x,z)
    nx=math.ceil(w/3);ny=math.ceil(d/3)
    for a in range(nx):
        for b in range(ny):
            u=(a+.5)*w/nx-w/2;v=(b+.5)*d/ny-d/2
            box(u,v,-.107,w/nx-.018,d/ny-.018,.21,'deck',.013)
            for j in [-1,1]:box(u+j*(w/nx*.5-.14),v+.35*d/ny,.001,.057,.055,.006,'black')
def trench(x,z,w,d,grid):
    local(x,z)
    box(0,0,-1.35,w,d,.24,'ink')
    for j in [-1,1]:
        box(j*(w/2-.08),0,-.64,.16,d,1.25,'gun')
        tube((j*.26*w,-d/2,-.83),(j*.26*w,d/2,-.83),.18,'rust' if j==1 else 'rim')
        box(j*(w/2-.21),0,-.34,.09,d,.1,'teal' if stage!=2 else 'amber')
        box(j*(w/2-.06),0,.012,.12,d,.04,'patrol')
    if grid:
        for l in range(int(d*4)):box(0,-d/2+.13+l*.25,-.047,w,.073,.09,'rim')
        for l in range(int(w*2)):box(-w/2+.25+.5*l,0,-.092,.056,d,.12,'gun')
    else:bound(x,z,w,d)
    for l in range(int(d/4)):pool(0,-d/2+2+l*4,2.5,1.65,stage!=2)
for j in (-1,1):
    panel(j*(W+2)/2,0,W-2,2*H)
    if k==5:
        trench(0,j*(H+12)/2,4,H-12,False)
        trench(0,j*8,4,8,True)
    else:trench(0,j*(H-2),4,4,True)
if k==5:trench(0,0,4,8,False)
else:panel(0,0,4,H*2-8)
group='Structure'
baywall(0,H+4.1,W*2)
boxMat='trim'
local(0,0);box(0,H+2,-.23,W*2,4,.42,'gun')
for x in range(-W+2,W,4):
    local(x,H+3)
    for j in [-1,1]:
        box(j*.29,0,3,.13,.87,6,'rim')
        link((0,0,3),(j*1.94,0,4.94),.19,.29,'gun')
    box(0,0,3,.57,.16,6,'ink')
    for h in (4.88,5.23,5.61):tube((-2,-.54,h),(2,-.54,h),.135,'rust' if h==5.23 else 'black')
    box(0,-.48,3.84,2.67,.32,.14,'warm')
for j in [-1,1]:
    landmark(j*6,H+1.78,idx)
    cabinet(j*11,H+1.6)
    rail(j*W/2,-H-.31,W)
    local(0,0);box(j*W/2,-H-.43,.19,W,.81,.49,'gun')
    bound(0,j*(H+.44),2*W+2,.88)
    if j<0:bound(j*(W+.44),0,.88,H*2)
    for n in range(-H,H,2):
        if j>0 and (exits==2 and abs(n+1)<12 or exits==1 and abs(n+1)<4):continue
        local(j*(W+.48),n+1)
        box(0,0,1,.88,1.96,2,'gun',.06)
        box(0,0,2,.92,1.78,.1,'ink')
        box(0,0,2.1,.14,.95,.06,'warm')
    for v in (-1,1):
        local(j*(W-.6),v*(H-.6))
        box(0,0,1,.95,.95,2,'ink');box(0,0,1.68,1,1,.24,'patrol')
        bound(j*(W-.6),v*(H-.6),1,1)
def base(x,y,w,d,h):
    local(x,y);bound(x,y,w,d);ao(0,0,w+.38,d+.38)
    box(0,0,h/2,w,d,h,'ink',.09)
    box(0,0,h,w-.12,d-.12,.16,'gun',.04)
    for j in range(int(w*2)):
        box(.25+j*.5-w/2,-d/2+.16,h+.09,.26,.29,.018,'patrol',0,35)
    for j in [-1,1]:
        box(j*(w/2-.16),0,h+.11,.12,d-.34,.06,'trim')
        for v in [-1,1]:drum(j*(w/2-.25),v*(d/2-.26),h+.1,.101,.068,'rim',8)
group='Island'
if k==1:
    base(0,0,9,8,.28)
    for j in [-1,1]:
        landmark(j*2.16,0,idx)
        local(j*3,2.57)
        for v in range(3):
            drum(.44*v,0,0,.17,4+v*.39,'rust')
            tube((.44*v,0,4+v*.39),(.44*v,-2,4+v*.39),.17,'gun')
    cabinet(0,-2.91)
elif k==2:
    for j in [-1,1]:
        base(j*6.5,0,5,2,.63)
        local(j*6.5,0);roller(0,0,.91,4.92,12)
        base(-j*10,j*(H-1),5,2,.82)
elif k==3:
    for j in [-1,1]:
        base(0,j*(H+5)/2,1.6,H-5,1.37)
        base(j*8,0,6,1.75,1.4)
elif k==4:
    base(-W+4,H-4,8,8,1.41)
    base(W-5,-H+1.5,8,3,1.17)
    cage(-W+9,H-2)
    bound(-W+9,H-2,2,2)
else:
    for j in [-1,1]:
        base(j*(W-7),-j*(H-2),3,4,1.04)
        local(j*(W-7),-j*(H-2))
        for q in range(9):box(.28*(q-4),0,1.16,.16,1.25,.07,'rim')
group='Paint';local(0,0)
stamp('SEC-%02d'%stage,-W+6,-5,1.21)
stamp('BAY %02d'%(idx+1),W-6,4,1.13)
stamp(['PRESS LINE','HIGH VOLTAGE','LAST TRAIN'][[2,11,30].index(stage)],-7,H-2,1.09)
for j in [-1,1]:
    for q in range(24):box(-W+2+.25*q,2.2+j*.78,.009,.18,.33,.009,'void',0,15*j)
    for q in range(12):
        x=j*(W-6+random.uniform(-1,1));y=j*(-3+random.uniform(-.6,.6))
        drum(x,y,.005+q*.0004,random.uniform(.13,.53),.004,'black',10)
    for v in (-1,1):pool(j*(W-1),v*7,5,2.6,j<0 or stage==11)
    for q in range(10):box(W-2.1,j*(q+2),.019,.13,.56,.012,'paint')
for j in [-1,1]:
    for v in [-1,1]:
        if exits==0 or exits==1 and j<0:continue
        local(W+.07,(7*j if exits==2 else 0)+4*v)
        box(0,0,1.62,1.04,.66,3.24,'ink',.08)
        drum(-.51,0,.21,.16,2.87,'rim')
        for h in (.45,2.79):drum(-.51,0,h,.23,.31,'patrol')
local(0,0)

group='Sublevel'
local(0,0)
box(0,0,-5,106,84,.8,'void')
for s in [-1,1]:
    local(0,0)
    box(s*(W+8),0,-2.78,15,2*H+18,.49,'ink')
    box(0,s*(H+8),-3,2*W+2,15,.46,'black')
    for i in range(6):
        a=s*(W+6.3+i*.56)
        tube((a,-H-6,-1.57),(a,H+6,-1.57),.24,'rust' if i%3==0 else 'gun')
        z=s*(H+2+i*.59)
        tube((-W-5,z,-1.8),(W+5,z,-1.8),.25,'rust' if i%3==0 else 'gun')
    for x in range(-W,W,4):
        local(x,s*(H+3.5))
        box(0,0,-1.4,.35,5.95,.28,'gun')
        box(0,-s*.81,-1.24,.41,1.4,.1,'teal')
        link((0,0,-1.72),(3.89,3*s,-1.72),.2,.27,'rim')
    for y in range(-H,H,4):
        local(s*(W+7.9),y)
        box(0,0,-1.22,5.51,.44,.42,'gun')
        box(0,0,-.96,2.14,.25,.09,'amber')
        local(s*(W+11),y)
        box(0,0,-.96,2.9,3.82,3.4,'gun',.18)
        for j in range(8):box(0,(j-4)*.38,.77,2.16,.22,.18,'black')
    if s<0:
        for y in range(-H,H,6):
            cabinet(-W-2,y,90)
            local(-W-2,y);box(0,0,-.48,3.3,5.94,.95,'ink')
    for x in range(-W,W,6):
        local(x,s*(H+7.5))
        box(0,0,-1.21,5.83,3.85,2.51,'gun',.16)
        for j in range(9):box(.57*(j-4),0,.08,.35,3,.14,'ink')
local(0,0)
box(W+2.52,0,-.19,5.08,H*2,.35,'gun')
for j in ([-1,1] if exits==2 else [0] if exits==1 else []):
    local(W+2.4,j*7);pool(0,0,4,2.3,True)
    for i in range(9):box(.51*i-2,0,.003,.38,7.36,.024,'ink')
    for u in (-1,1):
        box(0,3.73*u,.48,5,.41,1.03,'gun')
        box(0,3.73*u,1.04,5,.17,.11,'patrol')
        for q in range(5):box(q-2,3.31*u,.024,.5,.16,.019,'teal')
    box(2.49,0,1.14,.49,7.4,2.3,'black')
    for q in range(9):box(2.19,0,.25+.21*q,.17,7.22,.09,'gun')
    box(2.06,0,2.19,.13,4,.11,'warm')
local(0,0)
for z in (-H+2,H-2):box(W+2.32,z,.56,4.68,3.77,1.18,'ink')


exec((ROOT.parent/'BranchB/signature.py').read_text(encoding='utf-8-sig'))
(src/'bake.json').write_text(json.dumps([lamps,footprints]))
(dst/'Rig.json').write_text('{"arms":[],"belts":[]}')




