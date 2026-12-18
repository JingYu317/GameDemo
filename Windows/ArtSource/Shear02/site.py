# Civil works only. All workshop props come from downloaded FBX files.
from pathlib import Path
import json
src=Path(__file__).resolve().parent
dst=src.parents[1]/'Assets/Demo/Resources/NightShift/Shear02'
shared=dst.parent/'SortingA'
P={'rooms':[],'color':'897651','floor':'535d68'}
SNUM=2
s=(src.parent/'District/level.py').read_text(encoding='utf-8-sig')
exec(s[:s.index('src=ROOT')]+s[s.index('R=P['):s.index('cube=[')]+s[s.index('def stamp'):s.index('def rail')])
# Chamfered section extrusion in plan view, mitred corners and I profiles.
def extrude(poly,z,h,m,b=.018):
 n=len(poly)
 geom([(x,y,v) for v in (z,z+h) for x,y in poly],[tuple(reversed(range(n))),tuple(range(n,n*2))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],m,min(b,h*.28))
def slab(x,y,z,w,d,h,m,c=.048):
 a=w/2;l=d/2;t=min(c,a*.35,l*.35)
 extrude([(x+i,y+j) for i,j in [(-a+t,-l),(a-t,-l),(a,-l+t),(a,l-t),(a-t,l),(-a+t,l),(-a,l-t),(-a,-l+t)]],z,h,m)
def beam(x,y,h,r):
 local(x,y)
 extrude([(u*r,v*r) for u,v in [(-1,-1),(1,-1),(1,-.72),(.21,-.72),(.21,.72),(1,.72),(1,1),(-1,1),(-1,.72),(-.21,.72),(-.21,-.72),(-1,-.72)]],0,h,'rim',.026)
 slab(0,0,0,r*2.4,r*2.4,.29,'ink')
 slab(0,0,h,r*2.26,r*2.25,.18,'gun')
 ao(0,0,r*2.4,r*2.4,.97)
 local(0,0)
def paint(x,y,w,d,m,angle=0):
 local(x,y,0,angle);slab(0,0,.012,w,d,.006,m,.001);local(0,0)
zones=[(-218,-186,12,'01  INBOUND'),(-186,-138,14,'02  SHEAR'),(-138,-94,21,'03  PRESS'),(-94,-46,12,'04  HOT LINE'),(-46,-22,8,'05  SERVICE'),(-22,22,22,'06  FINISH')]
faces02=[]
def pavement(lo,hi,start,end,m):
 faces02.append((lo,hi,start,end,'deck'))
def deck02():
 global group
 group='Perimeter'
 xs=sorted(set(x for a,b,c,d,m in faces02 for x in (a,b)))
 ys=sorted(set(y for a,b,c,d,m in faces02 for y in (c,d)))
 vs,fs,ms=groups[group,0]
 points={}
 def vert(x,y):
  if (x,y) not in points:
   points[x,y]=len(vs);vs.append((x,y,0))
  return points[x,y]
 for a,b,c,d,m in faces02:
  for l,r in zip(xs,xs[1:]):
   for u,v in zip(ys,ys[1:]):
    if a<=l<r<=b and c<=u<v<=d:
     fs.append((vert(l,u),vert(r,u),vert(r,v),vert(l,v)));ms.append(colors[m])

def wall(a,b,y):
 if b<=a:return
 slab((a+b)/2,y+.43,-.32,b-a,.84,5.7,'ink')
 for x in range(a,b,4):
  n=min(b-x,4)
  slab(x+n/2,y+.045,.04,n-.06,.21,4.71,'gun')
  beam(x+.26,y-.17,5.4,.25)
 for h in (1.1,4.32,5.14):slab((a+b)/2,y-.19,h,b-a,.31,.17,'rim')
def rail(a,b,y):
 for z in (.24,.78):slab((a+b)/2,y,z,b-a,.11,.094,'trim')
 for x in range(a,b,2):slab(x+.1,y,0,.12,.16,.86,'gun')
def slot(lo,hi,y):
 slab((hi+lo)/2,y,-1.36,hi-lo,2,.17,'ink')
 for j in [-1,1]:
  slab((hi+lo)/2,y+j*.94,-1.3,hi-lo,.15,1.28,'gun')
  slab((hi+lo)/2,y+j*.99,-.058,hi-lo,.206,.088,'rim',.003)
  slab((hi+lo)/2,y+j*.45,-.92,hi-lo,.29,.27,'rust',.09)
  slab((hi+lo)/2,y+j*.82,-.52,hi-lo,.04,.07,'teal',.01)
 for x in (lo+.055,hi-.055):slab(x,y,-1.31,.11,1.91,1.32,'gun',.003)
 for n in range((hi-lo)*4):slab(lo+.125+n*.25,y,-.107,.085,1.89,.096,'rim',.005)
 for j in (-.62,0,.62):slab((hi+lo)/2,y+j,-.115,hi-lo,.049,.085,'gun')
 for x in range(lo+2,hi,4):pool(x,y,2.7,1.45,True)
for i,(a,b,h,name) in enumerate(zones):
 group='Zone'+str(i)
 y=0 if i==3 else -h+3
 pavement(a,b,-h,y-1,'deck')
 pavement(a,b,y+1,h,['deck','gun','deck','gun','deck','deck'][i])
 slot(a,b,y)
 if i==1:
  pavement(-178,-144,14,26,'deck')
  wall(-186,-178,14);wall(-144,-138,14);wall(-178,-144,26)
  slab(-161,14,0,16,1.25,1.14,'gun')
  rail(-169,-153,14)
  stamp('REPAIR  +',-161,19,1.4,col='guide')
  for x in (-173,-149):
   for z in [11,14,17]:
    for j in (-1,1):paint(x+j*.34,z,.9,.17,'guide',-32*j*(1 if x==-173 else -1))
 else:wall(a,b,h)
 rail(a,b,-h-.13)
 slab((a+b)/2,-h-.27,-.73,b-a,.48,.84,'ink')
 for x in range(a+2,b,3):
  for j in (-1,1):paint(x,j*(h-1.12),2,.074,'paint')
 for x in range(a+6,b,10):
  if i!=2:
   for j in (-1,1):paint(x,j*.33,1,.16,'road',-38*j)
  pool(x,h-4,6,1.48,i in (1,3,5))
  pool(x,-h+2,5,1,True)
 # Area markings are sampled from the worn stencil atlas in Site.shader.
 if i==2:
  for x in (-135,-125,-107,-97):
   beam(x,16.81,8.4,.76)
   slab(x,16.81,.16,2.04,2.1,.83,'ink')
   for h0 in (.41,.73,3.87,7.65):slab(x,16.81,h0,1.93,1.93,.114,'patrol')
  for x in (-131,-101):
   slab(x,11.8,0,6.1,.77,.59,'ink')
   slab(x,11.8,.54,6.14,.814,.092,'patrol')
   for off in (-2.83,0,2.83):slab(x+off,11.8,.54,.156,.178,.94,'patrol')
   for z in (.88,1.43):slab(x,11.8,z,5.86,.124,.114,'patrol')
  for x in (-120.55,-111.45):
   slab(x,8.93,.005,3.7,.53,.44,'gun')
   for off in (-1.66,1.66):slab(x+off,8.93,.37,.16,.21,.91,'patrol')
   for z in (.7,1.21):slab(x,8.93,z,3.54,.113,.11,'patrol')
  for h0 in (6.82,8.26):
   slab(-116,17.31,h0,40,.61,.22,'gun')
  for j in range(20):
   x=-135+j*2
   q=1 if j%2 else -1
   poly=[(x-1,7.55-q*.67),(x+1,7.55+q*.67),(x+1,7.71+q*.67),(x-1,7.71-q*.67)]
   geom([(xx,yy,zz) for yy in (17.14,17.42) for xx,zz in poly],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],'rim',.027)
 for j in [-1,1]:
  for x in range(a,b,4):
   local(x+2,j*(h+4))
   slab(0,0,-2.3,3.91,7.4,.86,'ink')
   for t in range(6):slab(0,t*.78-2,-1.41,3.99,.53,.36,'gun',.12)
   local(0,0)
deck02()
group='Perimeter'
for x,lo,hi in [(-218,-12,12),(-186,12,14),(-186,-14,-12),(-178,14,26),(-144,14,26),(-138,14,21),(-138,-21,-14),(-94,12,21),(-94,-21,-12),(-46,8,12),(-46,-12,-8),(-22,8,22),(-22,-22,-8),(22,-22,22)]:
 slab(x,(lo+hi)/2,-.37,.7,hi-lo,1.39,'gun')
 for t in range(lo,hi,2):beam(x,t+.46,1.35,.25)
for x in [-10,10]:
 for z in [-10,10]:beam(x,z,3.12,.92)
for x in [-138,-94,-22]:
 for j in [-1,1]:beam(x, j*(7.6 if x==-22 else 13.48),3.5,.45)
for j in (-1,1):
 for n in range(14):paint(n*.4-2.6,j*2,.18,.38,'paint',34)

for x,z in [(-207,5),(-198,-5),(-174,-6),(-157,7),(-129,-8),(-106,8),(-83,5),(-54,-5),(14,4),(-14,-4)]:
 ao(x,z,.28,.28,.89)
slab(-98,0,-4.6,345,118,.38,'void')
(src/'bake.json').write_text(json.dumps([lamps,footprints]))
(dst/'Rig.json').write_text('{"arms":[],"belts":[]}')
tail=s[s.index('def build():'):s.index('tex=bpy.data.images.load')]
tail=tail.replace('mod.segments=1',"mod.segments=3;mod.harden_normals=True;ob.modifiers.new('Area normals','WEIGHTED_NORMAL')").replace("buf['n']=np.repeat(normals.reshape(-1,3)[:,[0,2,1]],counts,axis=0)","cn=np.empty(len(me.loops)*3,np.float32);me.corner_normals.foreach_get('vector',cn);buf['n']=cn.reshape(-1,3)[:,[0,2,1]]")
exec(tail)
bake=(src.parent/'District/bake.py').read_text()
exec(bake[bake.index('lamps,pads='):].replace('768,384','1536,480').replace('/8-69','/6-226').replace('/8-24','/6-40'))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Structure.blend'),compress=True)





