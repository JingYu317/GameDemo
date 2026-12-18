from pathlib import Path
import json,numpy as np
from scipy.ndimage import distance_transform_edt,label
folder=Path(__file__).resolve().parents[2]/"Assets/Demo/Resources/NightShift/SortingA"
p=json.loads((folder/'Plan.json').read_text(encoding='utf-8-sig'))
R=p['rooms']
scale=10
z,x=np.mgrid[-18:23:.1,-61:21:.1]+.05
cells=np.zeros(x.shape,bool)
for r in R:
    cells|=(x>=r['x'])&(x<r['x']+r['w'])&(z>=r['z'])&(z<r['z']+r['d'])
def index(pos):return ((pos['z']+18)*scale,(pos['x']+61)*scale)
for radius in [.36,.86,1.4]:
    for unlocked in [-1,0,1,2]:
        ground=cells.copy()
        for k in [0,1]:
            if k==unlocked or unlocked==2:continue
            r=R[[1,4][k]]
            ground[(abs(x-r['x']-r['w']/2)<.2)&(z>=r['z'])&(z<r['z']+r['d'])]=False
        dist=distance_transform_edt(ground)*.1
        a,n=label(dist>radius)
        start,svc,ox=[a[index(p[f])] for f in ['start','work','ox']]
        assert start*svc*ox and n==[2,2,1,3][unlocked]
        assert (start==svc)==(unlocked in [0,2]) and (svc==ox)==(unlocked in [1,2])
        for i,pos in enumerate(p['packs']):
            assert a[index(pos)]==(start if i<6 else svc)
        print(radius,unlocked,n,"PASS")

