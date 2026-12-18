# Ambient shadow and lamp irradiance for the cutaway. Linear RGB, world XZ coordinates.
import json,numpy as np,struct
from pathlib import Path
import sys
src=Path(__file__).resolve().parent/sys.argv[1]
dst=src.parents[2]/'Assets/Demo/Resources/NightShift/SortingA'/('L'+src.name)
lamps,pads=json.loads((src/'bake.json').read_text())
w,h=768,384
y,x=np.mgrid[:h,:w].astype('f')
x=(x+.5)/8-69;y=(y+.5)/8-24
L=np.zeros((h,w,4),'f')
ao=np.ones_like(x)
for a,b,r,i,c in lamps:
    d=((x-a)**2+(y-b)**2)/r**2
    falloff=i*(.44*np.exp(-d*.86)+.7*np.exp(-5*d))
    for k,v in enumerate((.04,.86,.99) if c else (1,.47,.135)):L[:,:,k]+=v*falloff
for a,b,u,v,i in pads:
    d=np.maximum(abs(x-a)-u*.5,0)**2+np.maximum(abs(y-b)-v*.5,0)**2
    ao*=1-i*(.55*np.exp(-d*1.6)+.45*np.exp(-d*25))
L[:,:,3]=ao
out=(np.clip(L/[4,4,4,1],0,1)*255+.5).astype(np.uint8)
with open(dst/'Beam.bytes','wb') as f:
    f.write(struct.pack('<ii',w,h))
    f.write(out.tobytes())
print('Baked',len(lamps),'lamps and',len(pads),'footprints')

