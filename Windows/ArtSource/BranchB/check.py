import json, numpy as np
def label(mask):
    a=np.zeros_like(mask);a[len(a)//2,30]=True
    while True:
        v=(a|np.roll(a,1,0)|np.roll(a,-1,0)|np.roll(a,1,1)|np.roll(a,-1,1))&mask
        if np.array_equal(a,v):return a,1
        a=v
from pathlib import Path
B=Path(__file__).resolve().parent
p=B.parents[1]
out=p/'Assets/Demo/Resources/NightShift/BranchB'
docs=p.parent/'Docs/BranchB'
report=[]
for st in ('02','11','30'):
    rooms=json.loads((out/(st+'.json')).read_text())['nodes']
    assert len(rooms)==(12 if st=='30' else 10)
    assert len(set(r['shape'] for r in rooms))==6
    assert sum(len(r['doors'])==2 for r in rooms)==6
    for i,r in enumerate(rooms):
        w,h=r['width']//2,r['depth']//2
        assert not i or rooms[i-1]['shape']!=r['shape']
        z,x=np.mgrid[-h:h+.01:.1,-w:w+.01:.1]
        exits=[7,-7] if i+1<len(rooms) and len(rooms[i+1]['doors'])==2 else [0]
        for radius in (.36,.86,1.8):
            walk=(abs(x)<=w-radius+.001)&(abs(z)<=h-radius+.001)
            for c in r['walls']:
                walk&=(abs(x-c['x'])>=c['w']/2+radius-.001)|(abs(z-c['z'])>=c['d']/2+radius-.001)
            ids,n=label(walk)
            def area(u,v):return ids[round((v+h)*10),round((u+w)*10)]
            start=area(-w+3,0)
            assert start
            if i<len(rooms)-1:
                for e in exits:assert start==area(w-2,e),(st,i,radius,e)
            if radius<=.86:
                if '3' in r['doors'] or '5' in r['doors']:assert start==area(-9,-5)
                if i==len(rooms)-1:assert start==area(6,1)
                elif '5' not in r['doors']:
                    for j in range(12 if i>=4 else 8):
                        assert start==area(5.9+j//4*3.18,[-8,8,-4,4][j%4]),(st,i,j)
            report.append(f'{st}-{i+1:02} radius {radius} m PASS')
(docs/'grid.txt').write_text('\n'.join(report))
print(len(report),'OK')



