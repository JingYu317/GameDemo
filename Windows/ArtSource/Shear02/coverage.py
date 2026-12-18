import numpy as np,struct,pathlib,collections
s=pathlib.Path(__file__).resolve().parent
f=(s.parents[1]/'Assets/Demo/Resources/NightShift/Shear02/Deck.bytes').open('rb')
def num():return struct.unpack('<i',f.read(4))[0]
zones=[(-218,-186,12),(-186,-138,14),(-138,-94,21),(-94,-46,12),(-46,-22,8),(-22,22,22)]
walk=[]
for i in range(num()):
 role,n,ni=num(),num(),num()
 v=np.frombuffer(f.read(n*36),'<f4').reshape(n,9)
 tri=np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3)
 flat=(v[:,1]==0)&(v[:,4]>.999)
 for ids in tri[flat[tri].all(axis=1)]:
  p=v[ids][:,[0,2]]
  if not np.allclose(p*.5,v[ids,6:8]): continue
  if abs(np.linalg.det(p[1:]-p[:1]))>.001:walk.append(p)
edges=collections.Counter()
for t in walk:
 for a,b in zip(t,np.roll(t,-1,axis=0)):edges[tuple(sorted([tuple(a),tuple(b)]))]+=1
area=sum(abs(float(np.linalg.det(t[1:]-t[:1])))*.5 for t in walk)
expected=sum((b-a)*(2*h-2) for a,b,h in zones)+34*12
def inside(x,y):
 if -178<x<-144 and 14<=y<26:return True
 for a,b,h in zones:
  if a<=x<b:
   return abs(y)<h and abs(y-(0 if a==-94 else -h+3))>1
 return False
bad=[]
for e,count in edges.items():
 if count==2:continue
 x,y=np.mean(e,axis=0)
 if all(inside(x+a,y+b) for a in (-.01,.01) for b in (-.01,.01)):bad.append(e)
print('walkable plane triangles',len(walk),'area',area,'expected',expected,'square metres')
print('unpaired edges inside pavement',len(bad),'welded edges',sum(c==2 for c in edges.values()))
print('UV scale 0.5/m; grate cap y=-0.011; edging y=+0.030; deck y=0')
assert abs(area-expected)<.01 and not bad
