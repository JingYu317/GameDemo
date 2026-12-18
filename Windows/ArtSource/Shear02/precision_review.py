from pathlib import Path
import json,shutil,re
from PIL import Image
s=Path(__file__).resolve().parent
p=s.parents[1]
d=p.parent/'Docs/Precision02'
qa=p/'Build/ShearQA'
for i in [1,2]:
 trace='START SHEAR '+(qa/f'path{i}/levels.txt').read_text(encoding='utf-8-sig').split('START SHEAR ')[-1]
 assert 'PASS SHEAR' in trace and 'ORIGINAL Machine_Boss DayRig=false' in trace
 (d/f'route{i}.txt').write_text(trace,encoding='utf-8')
 print(*[line for line in trace.splitlines() if line.startswith(('MESH','EFFECT','ORIGINAL','ORTHO','PASS'))],sep='\n')
assets=json.loads((s/'atlas.json').read_text())
def take(id,label):
 f=qa/'path1'/(id+'.png')
 assert f.stat().st_mtime>=(qa/'path1/01.png').stat().st_mtime
 with Image.open(f) as im:im.verify()
 shutil.copy(f,d)
 return f'<figure><a href="{id}.png" target="_blank"><img loading="lazy" src="{id}.png" alt="{label}"></a><figcaption>{label}</figcaption></figure>'
def group(entries):
 return '<div>'+''.join(take(*row) for row in entries)+'</div>'
page="""<!doctype html><html lang=zh-CN><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1">
<title>剪切车间 · 02 / 实机复核</title>
<style>body{margin:auto;max-width:1500px;background:#111a23;color:#dee8ed;font:16px/1.65 'Microsoft YaHei',sans-serif;padding:3vw}header{font-size:13px;color:#ffca57;letter-spacing:3px}h1{font-size:clamp(36px,6vw,76px);margin:0}h2{border-top:1px solid #3c4d5f;margin-top:44px;padding-top:16px}div{display:grid;gap:20px;grid-template-columns:1fr 1fr}img{width:100%;display:block}figure{margin:0 0 1em}a{color:#6ee6ff}figcaption,p{color:#b8c9d4;margin:8px 0}b{color:#ffc155}td{border-bottom:1px solid #384759;padding:.45em 2em .45em 0}table{width:100%}@media(max-width:730px){div{display:block}}</style>
<header>失控车间　 /　 STAGE 02　 /　 UNITY WINDOWS</header><h1>剪切车间</h1>
<p>正交 55°　·　日间高棚　·　从左向右无缝推进　·　原版关底「断钢螳螂」</p>
<p>点击画面查看原图。特写使用测试版独立取景，战斗帧来自实际运行。为便于对比，六种敌人在测试场内按实机尺寸并排摆放。</p>
<h2>01　地面与地沟</h2>
<p>连续通行面为 7,360 ㎡，不含沟槽。对导出三角网格核验后，内部未配对边为 0。格栅面低于地坪 11 毫米，两侧压条高出地坪 30 毫米。<a href="coverage.txt">几何检查</a>　<a href="meshes.txt">网格与 UV 检查</a></p>"""
page+=group([('floor','装卸区与剪切区交界'),('grate','南侧检修沟与双侧压条')])
page+='<h2>02　设备近景</h2>'
page+=group([('lift','叉车 · 防滚架、门架链条、胎纹'),('coil','钢卷 · 卷绕端面与鞍座'),('roll','输送线 · 滚筒与轴承座'),('pallet','货箱 · 木板、捆带与护角'),('scanner','扫描门 · 灯槽、传感器与管线'),('barrel','油桶 · 加强筋与注油盖')])
page+='<h2>03　六种敌方机体</h2>'
page+=take('lineup','追击 / 突进 / 远程 / 维修 / 护盾 / 精英')
bots=[('Saw','锯片工蜂'),('Dash','后掠突进机'),('Rivet','铆钉工程兵'),('Medic','六足维修机'),('Guard','履带盾卫'),('Crusher','四足液压破拆者')]
page+=group([(k,f'{label}　·　{assets[k][0]} 个分段　·　{assets[k][1]:,} 个三角面') for k,label in bots])
page+=take('original','原版断钢螳螂 · Machine_Boss，无 DayRig 外观组件')
page+='<h2>04　战斗与预警</h2>'
page+=take('duel11','交叉警戒线与铆钉拖尾')
page+=take('fight','Boss 实战画面 · 主相机与 HUD')
page+=group([('steam','蒸汽区预警'),('muzzle','开火瞬间'),('trail','弹芯与拖尾'),('impact','命中火花'),('flash','命中闪白'),('duel3','交叉预警起始阶段')])
page+='<h2>05　Windows 试玩</h2><p>进入 Windows / Build / Precision02，双击 <b>02 剪切车间</b> 快捷方式。</p><p><a href="route1.txt">维修支路线</a>　<a href="route2.txt">直接推进路线</a>　<a href="panorama.png">整关全景</a></p><p>路线验证使用测试版自动行走和快速清怪，未测正常战斗耗时。预警图与命中图为不同战斗时刻。</p></html>'
shutil.copy(qa/'path1/panorama.png',d)
(d/'index.html').write_text(page,encoding='utf8')

