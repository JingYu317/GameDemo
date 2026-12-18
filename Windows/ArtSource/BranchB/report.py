from pathlib import Path
import json,shutil,re
B=Path(__file__).resolve().parent
p=B.parents[1]
out=p/'Assets/Demo/Resources/NightShift/BranchB'
docs=p.parent/'Docs/BranchB'
review=p/'Build/BranchQA'
dest=docs/'实机'
dest.mkdir(exist_ok=True)
for i in [1,2]:
    lines=(review/f'test{i}/levels.txt').read_text(encoding='utf-8-sig').splitlines()
    lines=lines[-62:]
    assert len([l for l in lines if l.startswith('PASS')])==32 and lines[-1]=='DONE BRANCH'
    assert len([l for l in lines if l.startswith('NAV') and int(l.split()[2])<=300])==29
    (docs/f'route{i}.txt').write_text('\n'.join(lines),encoding='utf8')
def photo(name,title):
    file=name+'.png'
    shutil.copyfile(review/'test1'/file,dest/file)
    return f'<a href="实机/{file}"><img loading="lazy" src="实机/{file}"><span>{title}</span></a>'
html='''<!doctype html><html lang=zh><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>失控车间 · 方案 B</title>
<style>body{max-width:1440px;margin:auto;padding:4%;background:#0c121a;color:#edf5fa;font:16px/1.7 "Microsoft YaHei",sans-serif}nav{background:#0c121a;position:sticky;top:0;padding:14px 0;border-bottom:1px solid #365163}nav a{margin-right:20px}a{color:#65ebdb;text-decoration:none}h2{scroll-margin:90px;margin-top:56px}p{color:#9fb4c7}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(450px,100%),1fr));gap:14px}section a{background:#17232e;color:#e9edf2}a:hover{color:#fab440}img{width:100%;display:block}span{display:block;padding:12px 18px}small{color:#fab440}</style>
<small>失控车间　/　WINDOWS　/　地图专项</small><h1>方案 B　·　分支车间</h1>
<nav><a href="#s02">02 剪切车间</a><a href="#s11">11 配电间</a><a href="#s30">30 末班发车站</a><a href="concept.png">概念图</a><a href="检测报告.md">检测报告</a></nav>
<p>以下为北门路线的 Unity 验收相机画面。点击查看 2560 × 1440 原图。齿轮代表普通战斗，红三角代表高危机关，交叉扳手代表维修，双刀代表精英或决战。</p>'''
stats=[]
for st,title in [('02','剪切车间'),('11','配电间'),('30','末班发车站')]:
    rooms=json.loads((out/(st+'.json')).read_text())['nodes']
    html+=f'<h2 id="s{st}">{st}　{title}　·　{len(rooms)} 间</h2><p><a href="{st}.svg">查看拓扑路线图 ↗</a></p><section>'
    html+=photo(st+'-01-doors','清场后　/　双门选择')
    for j,r in enumerate(rooms,1):
        shape='方形车间 中央环岛 双车道 四舱联控 转角站台 地沟双桥'.split()[r['shape']]
        room='入口 战斗 机关 维修 精英 整备 首领'.split()[int(r['doors'][0])]
        html+=photo(f'{st}-{j:02}',f'{j:02}　{room}　·　{shape}　/　{r["width"]} × {r["depth"]} m')
        stats.append(json.loads((B/f'{st}_{j:02}'/'density.json').read_text()))
    html+='</section>'
(docs/'验收.html').write_text(html+'</html>',encoding='utf8')
print(len(stats),min(r["triangles"] for r in stats),max(r["triangles"] for r in stats),min(r["uv_per_meter_percentiles"][0] for r in stats),max(r["uv_per_meter_percentiles"][-1] for r in stats))

