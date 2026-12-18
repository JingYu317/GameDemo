from pathlib import Path
import json,zipfile,struct,hashlib,shutil
r=Path(__file__).resolve().parents[2]
out=r/'Docs/Prism'
logs=(out/'Game/levels.txt').read_text(encoding='utf-8-sig')
assert 'ALL DONE' in logs and 'FAIL' not in logs
page="""<!doctype html><html lang="zh"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>失控车间 · 第五批首领验收</title>
<style>body{background:#10181e;color:#e1ecf2;max-width:1240px;margin:auto;padding:4%;font:16px/1.7 'Microsoft Yahei',sans-serif}a,h2,b{color:#ffc06c}a{margin-right:16px}article{border-top:1px solid #4f6675;margin:3em 0}img{width:100%;display:block}div{display:grid;grid-template-columns:1fr 1fr;gap:14px}td,th{padding:6px 12px;border-bottom:1px solid #364752;text-align:left}table{width:100%;font-variant-numeric:tabular-nums}summary{cursor:pointer;color:#8ed6e5}small{color:#94bed0}details{overflow:auto;margin:1em 0}code{word-break:break-all}@media(max-width:800px){div{display:block}body{font-size:14px}}</style>
<small>失控车间　 /　 首领资产　 /　 第五批</small><h1>分节机械兽与多层透光材质</h1>
<p>点击图片查看原图。实机图来自 Windows 测试版，使用练习战直接生成首领并分阶段设定血量。近景使用临时检查镜头，标有“单体检查”的画面仅在截图瞬间隐藏同场杂兵，战斗截图保留游戏视角。旧图取自项目上次测试，动作时刻可能不同。</p>
<p>模型使用刚性父子转轴，Root_Boss 位于地面投影中心。悬高以机身主转轴的静态 Z 值计，旋转部件和尾部可低于该值。实机在三阶段战斗中记录根节点与角色原点距离、关键节点局部转角，每 8 帧计算一次所有网格顶点距地面原点的最小高度。战斗读取由 GLB 转换的网格、材质与节点，复用双武器和排气挂点，其他具名挂点随父级运动，可供扩展。沿用原有 1.42 m 碰撞半径，外伸构件不改变伤害判定。</p>
<p>每件模型均有主装甲、枪灰骨架、金属饰面和发光核心。按几何遮蔽、边缘凸度和噪声生成装甲磨损。核验了静态悬高、网格连通、法线数据、UV、切线和内嵌贴图，未逐帧检测动态穿插。尺寸包含外伸部件。04 按口部、十节关节与放电尾尖折线计长 5.8 m，表内为 S 形静态包围盒。11 和 24 悬高按主转轴测量。</p>
<a href="checks.txt">文件保护与导出核验</a><a href="Game/levels.txt">分阶段实测记录</a><a href="Game/runtime.log">运行日志</a><a href="../../refs/boss_turnarounds/boss_specs.md">建模规格</a><p>"""
items=dict(zip(['04','11','16','23','24'],['高压电鳗','电浆水母','酸液蟾蜍','毒伞','冰凤凰']))
files=list((r/'scripts/blender').glob('prism*.py'))+list((r/'refs/boss_turnarounds').glob('*.md'))+list((r/'refs/boss_turnarounds').glob('*.txt'))
for i,name in items.items():page+=f'<a href="#b{i}">{i} {name}</a>'
for i,name in items.items():
 d=json.loads((out/f'{i}.json').read_text());n=d['nodes']
 assert not d['bad'] and not d['flat'] and d['origin']==[0,0,0] and d['clearance']>-.001
 chains={'04':['Root_Boss '+' '.join(f'Seg_{a:02}' for a in range(1,11))+' Tail_Discharge Socket_Tail_Arc','Seg_01 Head_Crown Head_Jaw Socket_Mouth']+[f'Seg_{a:02} Socket_Tesla_{a:02}' for a in range(1,11)],
 '11':['Root_Boss Dome_Cap Orbital_Ring','Dome_Cap Core_Plasma Socket_Core_Bottom','Dome_Cap Socket_Dome_Top']+[f'Dome_Cap Tentacle_{a} Hose_{a}_1 Hose_{a}_2 Hose_{a}_3 Socket_Tentacle_Tip_{a}' for a in ('01','02','03','04','05','06','07','08')],
 '16':['Root_Boss Body_Torso Jaw_Lower Socket_Mouth_Acid']+[f'Body_Torso Acid_Tank_{a} Socket_Tank_Vent_{a}' for a in 'LR']+[f'Body_Torso Leg_{a} Knee_{a} Foot_{a}' for a in ['FL','FR','BL','BR']],
 '23':['Root_Boss Stem_Filter Cap_Umbrella Socket_Cap_Top','Stem_Filter Socket_Core_Tank']+[f'Cap_Umbrella Socket_Mist_Emitter_{a:02}' for a in range(1,7)]+[f'Stem_Filter Leg_{a:02} Knee_{a:02} Foot_{a:02}' for a in range(1,7)],
 '24':['Root_Boss Torso_Cryo Neck_Head Socket_Beak_Frost','Torso_Cryo Tail_Plumage','Torso_Cryo Socket_Chest_Core']+[f'Torso_Cryo Wing_{a} Socket_Wing_Blade_{a}' for a in 'LR']+[f'Torso_Cryo Talon_{a}' for a in 'LR']}[i]
 for chain in chains:
  names=chain.split()
  for a,b in zip(names,names[1:]):assert n[b][0]==a,(a,b)
 f=r/'assets/models/bosses'/d['file'];raw=f.read_bytes()
 assert hashlib.sha256(raw).hexdigest()==d['sha256']
 gl=json.loads(raw[20:20+struct.unpack_from('<I',raw,12)[0]])
 assert all('bufferView' in im for im in gl['images'])
 assert logs.count('PASS L'+i+' P')==3
 files.extend([r/f'scripts/blender/build_{f.stem}.py',f,r/f'assets/blend/boss_{i}.blend',r/f'refs/boss_turnarounds/{f.stem}.jpg'])
 old='Shots'
 shutil.copyfile(r/f'Docs/Plants30/{old}/L{i}-P1.png',out/f'Game/L{i}-Before.png')
 def pic(path,title):
  assert (out/path).exists()
  return f'<section><small>{title}</small><a href="{path}"><img loading="lazy" src="{path}" alt="{title}"></a></section>'
 def shot(k,label):return pic(f'Game/L{i}-{k}.png',label)
 sample=next(x for x in logs.splitlines() if x.startswith('L'+i+' neutral='))
 assert 'rootDelta=0.00000' in sample
 size=' × '.join(f'{v:.3f}' for v in d['size'])
 sockets=sum(k.startswith('Socket_') for k in n)
 page+=f"""<article id="b{i}"><h2>{i}　{name}</h2><b>{size} m</b>　宽 × 长 × 高　 /　 {d['triangles']:,} 三角面　 /　 {len(n)-sockets} 转轴　 /　 {sockets} 挂点　 /　 {len(gl['images'])} 张内嵌纹理
<p>规格高度或悬高 {d['height']:.2f} m　 /　静态最低点 {d['clearance']:.3f} m　 /　战斗采样最低点 {sample.split("sampledMinY=")[1].split()[0]} m</p>
<small>{sample}</small>
<p><a href="../../assets/models/bosses/{f.name}">GLB</a><a href="../../assets/blend/boss_{i}.blend">Blender 工程</a><a href="../../scripts/blender/build_{f.stem}.py">生成脚本</a><a href="{i}-compare.jpg">原画对照</a><a href="{i}.json">核验数据</a></p>
<div>{pic(i+'.jpg','Cycles 四视图')}{shot('Isolated','Unity 单体检查')}{shot('Before','原版 · P1')}{shot('P1','本批 · P1')}{shot('P2','本批 · P2')}{shot('P3','本批 · P3')}</div>
<div>{shot('Front','实机正侧面')}{shot('Quarter','实机斜侧面')}</div>
<div>{shot('Opposite','Unity 实机补充角度')}{shot('Profile','Unity 实机侧面')}</div>
<div>{shot('Detail','Unity 实机俯视近景')}{shot('Start','本批 · 开场原视角')}</div>
<details><summary>转轴与 Socket 核查表 · Blender 世界坐标（米）</summary><table><tr><th>节点</th><th>父级</th><th>X</th><th>Y</th><th>Z</th></tr>"""
 for key,(parent,*pos) in sorted(n.items()):page+=f'<tr><td>{key}</td><td>{parent}</td>'+''.join(f'<td>{v:.5f}</td>' for v in pos)+'</tr>'
 page+='</table></details><details><summary>材质与几何验证</summary><table><tr><th>材质</th><th>自发光</th><th>不透明度</th><th>金属度均值</th><th>粗糙度均值</th></tr>'
 for m,stats in zip(gl['materials'],d['materials']):
  opacity=m['pbrMetallicRoughness'].get('baseColorFactor',[1]*4)[3]
  if m['name']=='Mat_Crystal':assert abs(opacity-.66)<.001 and .10<=stats[3]<=.18
  page+=f"<tr><td>{m['name']}</td><td>{stats[1]:.2f}</td><td>{opacity:.2f}</td><td>{stats[2]:.3f}</td><td>{stats[3]:.3f}</td></tr>"
 page+=f"""</table>非流形或方向不连续边 0　零面积面 0　根节点 (0, 0, 0)<br>SHA-256　<code>{d['sha256']}</code></details></article>"""
(out/'index.html').write_text(page+'</html>',encoding='utf8')
with zipfile.ZipFile(r/'Docs/Prism05.zip','w') as z:
 for p in files+list(out.rglob('*')):
  if p.is_file() and p.suffix in '.jpg .png .glb .blend .json .txt .py .md .html .log'.split():z.write(p,p.relative_to(r))
with zipfile.ZipFile(r/'Docs/Prism05.zip') as z:
 assert not z.testzip()
 print('OK',len(z.namelist()),sum(x.file_size for x in z.infolist()))
