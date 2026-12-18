from pathlib import Path
import sys,json
B=Path(__file__).resolve().parent
D=B.parent/'District'
R=B.parents[1]/'Assets/Demo/Resources/NightShift/BranchB'
docs=B.parents[2]/'Docs/BranchB'
s=(D/'level.py').read_text(encoding='utf-8-sig')
head=s[:s.index('dst=shared')]+s[s.index('P=json.loads'):s.index('stage=SNUM')]
head=head.replace("random.seed(290+SNUM)","random.seed(290+SNUM+idx)").replace('if bvl:', 'if bvl:')
head=head.replace("min(b,.32*min(w,d,h))","min(b or .025,.24*min(w,d,h))").replace("],m,0)","],m,.009)")
tail=s[s.index('def build():'):s.index('# Instance parcels')]
tail=tail.replace("mod.segments=1","mod.segments=2;mod.harden_normals=True;ob.modifiers.new('Area normals','WEIGHTED_NORMAL')").replace("buf['n']=np.repeat(normals.reshape(-1,3)[:,[0,2,1]],counts,axis=0)","cn=np.empty(len(me.loops)*3,np.float32);me.corner_normals.foreach_get('vector',cn);buf['n']=cn.reshape(-1,3)[:,[0,2,1]]")
tail+=s[s.index('bpy.ops.object.camera_add'):].replace('(-21,0,0)','(0,0,0)').replace('scale=83','scale=52')
code=head+"\nstage=SNUM\n"+s[s.index('def unit'):s.index("for script in")]+(D/'stations.py').read_text(encoding='utf-8-sig')+(B/'room.py').read_text(encoding='utf-8-sig')+tail
bake=(D/'bake.py').read_text()
for st in [2,11,30]:
    route=json.loads((docs/f'{st:02}.json').read_text())
    for ix,node in enumerate(route['nodes']):
        key=f'{st:02}_{ix+1:02}'
        src=B/key;dst=R/key
        src.mkdir(exist_ok=True);dst.mkdir(exist_ok=True,parents=True)
        env=dict(exits=len(route['nodes'][ix+1]['doors']) if ix+1<len(route['nodes']) else 0,ROOT=D,SNUM=st,src=src,dst=dst,idx=ix,node=node)
        exec(code.replace("src=ROOT/f'{SNUM:02}'","").replace("(dst/'Plan.json')","(ROOT/f'{SNUM:02}'/'Plan.json')"),env)
        exec(bake[bake.index('lamps,pads='):],env)
        print('DONE',key,flush=True)
    (R/f'{st:02}.json').write_text(json.dumps(route))

