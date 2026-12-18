from pathlib import Path
import numpy as np,json,re
from scipy.ndimage import distance_transform_edt,label
src=Path(__file__).resolve().parent
project=src.parents[1]; docs=project.parent/'Docs/分区地编/方案'
cs=project/'Assets/Demo/Runtime/Gameplay'
plans=re.findall(r'new PlantPlan\(Fixture\.(\w+),.*?"(\w+)", "(\w+)", "(.*?)", "(.*?)"',(cs/'DemoGame.FactoryWorks.cs').read_text(encoding='utf8'))
boss=re.findall(r'new BossKit30\(\d+, "(.*?)"',(cs/'DemoGame.Boss30Kits.cs').read_text(encoding='utf8'))
# first hall center Z, two neck centers, second hall center, branch direction, landmark color
design=[
(-4,1,-3,0,1,'ff982c'),(7,3,-4,0,-1,'ff5625'),(-8,-4,4,0,1,'a585ff'),
(6,1,6,3,-1,'58ebff'),(-1,4,-2,1,1,'ffb839'),(-6,-2,5,1,-1,'5cdccc'),
(8,4,0,3,1,'ef8037'),(-7,-3,3,-1,1,'f05a37'),(3,-2,-6,-4,-1,'ffb52a'),
(-6,-1,5,2,1,'699aff'),(7,2,-4,-1,-1,'fb7041'),(-8,-4,2,-1,1,'9a7cff'),
(0,5,-3,1,-1,'ed5f34'),(-4,0,6,3,1,'49dded'),(8,4,-4,0,-1,'8bde4f'),
(-8,-3,5,1,1,'ffad3a'),(5,1,-5,-2,-1,'f2cb33'),(-5,0,-6,-3,1,'ff4a1f'),
(6,2,5,3,-1,'b886ff'),(-9,-4,4,0,-1,'36baff'),(2,-3,4,1,1,'fb8844'),
(9,4,-2,1,-1,'9de425'),(-7,-2,-5,-3,1,'6ddfff'),(7,2,-6,-2,-1,'ba72ff'),
(-4,1,5,3,1,'51da9f'),(6,1,-3,-1,-1,'ffd137'),(-8,-3,5,1,1,'39ecff'),
(6,2,-5,-2,-1,'ff5624'),(-7,-3,4,0,1,'fd654b')]
route=(cs/'ShiftRoute.cs').read_text(encoding='utf8').split("Original =")[1].split("};")[0]
places=dict(re.findall(r'case ShiftLeg[.](\w+): return "(.+?)"',(cs/'DemoGame.Shift.cs').read_text(encoding='utf8')))
names=[places[l] for l in re.findall(r'ShiftLeg[.](\w+)',route)]+re.findall(r'new FactoryPlan[(]ShiftLeg[.]\w+, "(.+?)"',(cs/'FactoryPlan.cs').read_text(encoding='utf8'))
stations=[line.split() for line in (src/'stations.txt').read_text(encoding='utf-8-sig').splitlines() if line.strip()]
assert names[1:]==[v[0] for v in stations],names
def rect(x,y,w,d):return dict(x=x,z=y,w=w,d=d)
def pin(x,y,role=''):return dict(x=x,z=y,role=role)
roles=dict(zip('csgdmrahk','Chaser Shield Gunner Dasher Carrier Repair ArcSpider CableHound KilnCrawler'.split()))
for s,(c,u,v,m,sign,color) in enumerate(design,2):
    kind,f,b,fixture,tip=plans[s-1]
    name,code,color,floor,landmark=stations[s-2]
    w=18+2*(s%3);n=6+2*(s%2);X=-14-n-w;Y=X-6-18
    R=[rect(Y,c-8,18,16),rect(X-6,u-3,6,6),rect(X,m-8,w,16),rect(X+w//2-4,m+(8 if sign>0 else -14),8,6),rect(X+w,v-3,n,6),rect(-14,-12,28,24)]
    work=pin(X+w//2,m+11*sign)
    spawn=pin(Y+3,c)
    pack=[]
    for j,(x,z,seq,count) in enumerate([(Y,c,f,6+s//6),(X,m,b,8+s//5)]):
        for i in range(count):
            px=x+[10,14,12,9,15,11,7,14,7,10,16,13,8,6][i]
            pz=z+[0,4,-4,5,-2,3,-3,-6,2,-6,1,6,-1,6][i]
            pack.append(pin(px,pz,roles[seq[i%len(seq)]]))
    path=[[Y+3,c],[Y+14,u],[X+3,u],[X+w//2,m],[X+w-3,v],[-10,v],[0,0]]
    p=dict(rooms=R,start=spawn,work=work,ox=pin(6,1),packs=pack,split=6+s//6,theme=name,fixture=fixture,code=code,floor=floor,landmark=landmark,kind=kind,boss=boss[s-1],color=color,route=path,sign=sign)
    folder=src/f'{s:02}';folder.mkdir(exist_ok=True)
    # Independent plan rendering for navigation review
    items=[]
    for a in R:
        x,y,w0,d=[a[k] for k in ('x','z','w','d')]
        items.append(f'<rect x="{x}" y="{y}" width="{w0}" height="{d}" fill="#445466" stroke="#{color}" stroke-width=".2"/>')
        for i in range(x+1,x+w0,3):items.append(f'<path d="M{i} {y}v{d}" stroke="#374657" stroke-width=".1"/>')
    for x,y in [*[(t['x'],t['z']) for t in pack],(6,1)]:
        items.append(f'<circle cx="{x}" cy="{y}" r="{1.65 if x==6 else .46}" fill="#fb8652"/>')
    for pts,cl in [(path,'white'),([path[3],[work['x'],work['z']]],'#40ffdb')]:
        items.append('<polyline points="'+' '.join(f'{x},{z}' for x,z in pts)+f'" fill="none" stroke="{cl}" stroke-width=".36" stroke-dasharray="1 .45"/>')
    for x,y in [path[2],path[5]]:items.append(f'<path d="M{x-1} {y-1}l1 1 -1 1" fill="none" stroke="white" stroke-width=".45"/>')
    svg=f'<svg xmlns="http://www.w3.org/2000/svg" width="1440" height="760" viewBox="0 0 1440 760"><rect width="1440" height="760" fill="#101924"/><text x="50" y="62" font-size="32" fill="white" font-family="Microsoft YaHei">{s:02}　{name}　/　{boss[s-1]}</text><g transform="translate(1170 380) scale(16 -16)">{"".join(items)}</g><text x="50" y="720" fill="#cde4ee" font-size="24">白线 主路　　青线 维修支路　　橙点 敌机及首领　　{tip}</text></svg>'
    (docs/f'{s:02}.svg').write_text(svg,encoding='utf8')
    z,x=np.mgrid[-22:22:.2,-69:18:.2]+.1
    ok=np.zeros_like(x,bool)
    for r in R:ok|=(x>=r['x'])&(x<r['x']+r['w'])&(z>=r['z'])&(z<r['z']+r['d'])
    for gates in [(),(1,),(4,),(1,4)]:
        g=ok.copy()
        for k in gates:
            r=R[k];g[abs(x-r['x']-r['w']/2)<.21]=False
        dist=distance_transform_edt(g)*.2
        for radius in [.36,.86,1.4]:
            a,num=label(dist>radius)
            def zone(pt):return a[5*(pt['z']+22),5*(pt['x']+69)]
            L,M,B=map(zone,[spawn,work,p['ox']])
            assert L*M*B and num==len(gates)+1 and (L==M)==(1 not in gates) and (M==B)==(4 not in gates),(s,gates,radius,num)
            assert all(zone(t)==(L if i<p['split'] else M) for i,t in enumerate(pack))
    (folder/'Plan.json').write_text(json.dumps(p,ensure_ascii=False,indent=1),encoding='utf8')
    print(s,'PASS 12',kind)

