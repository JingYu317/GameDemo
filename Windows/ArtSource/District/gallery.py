from pathlib import Path
import json, re
src=Path(__file__).resolve().parent
docs=src.parents[2]/'Docs/分区地编'
rows=[]
for i in range(2,31):
    n=f'{i:02}'
    p=json.loads((src/n/'Plan.json').read_text(encoding='utf-8-sig'))
    stats=json.loads((src/n/'density.json').read_text())
    u=stats['uv_per_meter_percentiles']
    assert .499<u[0]<=u[4]<.501 and (src/n/'Sector.blend').stat().st_size>100000
    assert (src/n/'Plan.json').read_bytes()==(src.parents[1]/'Assets/Demo/Resources/NightShift/SortingA'/('L'+n)/'Plan.json').read_bytes()
    rows.append(dict(n=n,title=p['theme'],fixture=p['fixture'],landmark=p['landmark'],boss=p['boss'],color=p['color'],a=p['split'],b=len(p['packs'])-p['split'],spur='上' if p['sign']==1 else '下',tri=stats['triangles'],lo=round(1254*u[0],2),hi=round(1254*u[-1],2)))
(docs/'地图验收.html').write_text('''<!doctype html><html lang="zh"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>失控车间 · 分区验收</title>
<style>
*{box-sizing:border-box}body{margin:0 auto;background:#10141a;color:#ecf0f3;font:16px/1.6 "Microsoft YaHei",sans-serif;max-width:1550px;padding:20px 3%}header,nav,footer,.bar{display:flex;align-items:center;gap:14px;flex-wrap:wrap}header,footer{justify-content:space-between}header{border-bottom:1px solid #36434b;padding-bottom:12px}main{display:grid;grid-template-columns:202px 1fr;gap:26px;margin-top:22px}aside{max-height:81vh;overflow:auto;scrollbar-width:thin}button,a{background:none;border:0;font:inherit;color:#a9c0cc;cursor:pointer;text-decoration:none;padding:6px 8px}aside button{width:100%;text-align:left;border-left:3px solid transparent}button:hover,a:hover{color:white;background:#24303a}button.on{color:white;background:#25303a;border-color:var(--t)}em{font:600 15px monospace;color:var(--t);padding-right:10px}h1{font-size:26px;margin:0}p,footer{color:#a9b9c7;font-size:14px}img{width:100%;display:block;object-fit:contain;max-height:63vh}#large{display:block;padding:0;background:#0a0e12;margin:14px 0}nav button.on{box-shadow:inset 0 -2px var(--t)}section{min-width:0}footer{border-top:1px solid #354350;padding-top:8px}strong{color:#66eedc}@media(max-width:820px){main{display:block}aside{display:flex;max-width:100%;margin-bottom:12px}aside button{white-space:nowrap}nav{gap:0}h1{font-size:20px}}
</style>
<header><b>失控车间　 /　分区验收</b><span>Windows　 ·　02 — 30</span><a href="生成记录.md">制作与测试记录 ↗</a></header>
<main><aside id="list"></aside><section>
<div class="bar"><h1 id="title"></h1><span id="boss"></span></div>
<p id="route"></p>
<nav id="tabs"></nav><a id="large" target="_blank"><img id="shot"></a>
<footer><span id="meta"></span><a id="source">Blender 源文件 ↗</a></footer>
<p>点击图片查看原图。左右键切换关卡。主路沿白色箭头推进，青色箭头指向可选维修间。场景特写取自入口设备区。</p>
</section></main>
<script>const data='''+json.dumps(rows,ensure_ascii=False)+''', $=id=>document.getElementById(id);
let k=0,t=4;
function button(parent,label,action){let b=document.createElement("button");b.innerHTML=label;b.onclick=action;$(parent).append(b)}
data.forEach((v,i)=>button("list","<em style='--t:#"+v.color+"'>"+v.n+"</em>"+v.title,()=>{location.hash=v.n}));
["实机全景","中段战斗","首领入场","动线图","场景特写"].forEach((v,i)=>button("tabs",v,()=>{t=i;show()}));
function show(){
k=Math.max(0,data.findIndex(v=>v.n===location.hash.slice(1)));let v=data[k],n=v.n;
document.body.style.setProperty('--t','#'+v.color);
for(let id of ["list","tabs"])Array.from($(id).children).forEach((b,i)=>b.className=(i===(id=="list"?k:t))?"on":"");
$("list").children[k].scrollIntoView({block:"nearest",inline:"nearest"});
$("title").textContent=n+"　"+v.title;$("boss").textContent=v.landmark+"　 ·　机关 "+v.fixture+"　 ·　首领 "+v.boss;
$("route").innerHTML="入口 "+v.a+" 台　→　第一闸　→　作业区 "+v.b+" 台　·　<strong>"+v.spur+"侧维修间</strong>　→　第二闸　→　"+(k===28?"终局":"首领区");
let file=t<3?"实机/"+n+"-"+["map","middle","boss"][t]+".png":t===3?"方案/"+n+".svg":"实机/"+n+"-detail.png";
$("shot").src=$("large").href=file;$("shot").alt=n+v.title;
$("meta").textContent="场景网格 "+v.tri.toLocaleString()+" 三角面　 /　源纹素密度 "+v.lo+" – "+v.hi+" px/m";
$("source").href="../../Windows/ArtSource/District/"+n+"/Sector.blend"}
window.onhashchange=show;window.onkeydown=e=>{if(["ArrowLeft","ArrowRight"].includes(e.key))location.hash=data[(k+(e.key==="ArrowLeft"?28:1))%29].n};show()
</script></html>''',encoding='utf-8')
print(len(rows), min(v["lo"] for v in rows),max(v["hi"] for v in rows))
