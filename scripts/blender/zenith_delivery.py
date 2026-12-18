from pathlib import Path
import json,zipfile,struct,hashlib,shutil
r=Path(__file__).resolve().parents[2]
out=r/'Docs/Zenith'
logs=(out/'Game/levels.txt').read_text(encoding='utf-8-sig')
assert 'ALL DONE' in logs and 'FAIL' not in logs
page="""<!doctype html><html lang="zh"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>失控车间 · 第六批首领验收</title>
<style>body{background:#10181e;color:#e1ecf2;max-width:1240px;margin:auto;padding:4%;font:16px/1.7 'Microsoft Yahei',sans-serif}a,h2,b{color:#ffc06c}a{margin-right:16px}article{border-top:1px solid #4f6675;margin:3em 0}img{width:100%;display:block}div{display:grid;grid-template-columns:1fr 1fr;gap:14px}td,th{padding:6px 12px;border-bottom:1px solid #364752;text-align:left}table{width:100%;font-variant-numeric:tabular-nums}summary{cursor:pointer;color:#8ed6e5}small{color:#94bed0}details{overflow:auto;margin:1em 0}code{word-break:break-all}@media(max-width:800px){div{display:block}body{font-size:14px}}</style>
<small>失控车间　 /　 首领资产　 /　 第六批</small><h1>终局四首领与全 30 关资产总检</h1>
<p>点击图片查看原图。实机图来自 Windows 测试版，使用练习战直接生成首领并分阶段设定血量。近景使用临时检查镜头，标有“单体检查”的画面仅在截图瞬间隐藏同场杂兵，战斗截图保留游戏视角。旧图取自项目上次测试，动作时刻可能不同。</p>
<p>模型使用刚性父子转轴，Root_Boss 位于地面投影中心。悬高以机身主转轴的静态 Z 值计，旋转部件和尾部可低于该值。实机在三阶段战斗中记录根节点与角色原点距离、关键节点局部转角，每 8 帧计算一次所有网格顶点距地面原点的最小高度。战斗读取由 GLB 转换的网格、材质与节点，复用双武器和排气挂点，其他具名挂点随父级运动，可供扩展。沿用原有 1.42 m 碰撞半径，外伸构件不改变伤害判定。</p>
<p>每件模型均有主装甲、枪灰骨架、金属饰面和发光核心。按几何遮蔽、边缘凸度和噪声生成装甲磨损。核验了静态悬高、网格连通、法线数据、UV、切线和内嵌贴图，未逐帧检测动态穿插。尺寸包含外伸部件。25、27 和 30 悬高按主转轴测量。25 的 Gimbal_Ring 两个父节点保留规格别名，由其下的 Gimbal_Outer 和 Gimbal_Inner 驱动旋转。</p>
<p>实机加载器逐关创建并核对战斗模型，02 走专用分支。总检不涵盖图鉴或未引用的历史资源。</p><a href="inventory.png">30 关总检图</a><a href="inventory.csv">全量清单与哈希</a><a href="clearance.txt">陀螺环净距</a><a href="checks.txt">文件保护与导出核验</a><a href="Game/levels.txt">分阶段实测记录</a><a href="Game/runtime.log">运行日志</a><a href="../../refs/boss_turnarounds/boss_specs.md">建模规格</a><p>"""
items=dict(zip(['25','27','28','30'],['磁星','电弧飞蛾','冰晶王','失控天使']))
files=list((r/'scripts/blender').glob('zenith*.py'))+list((r/'refs/boss_turnarounds').glob('*.md'))+list((r/'refs/boss_turnarounds').glob('*.txt'))
for i,name in items.items():page+=f'<a href="#b{i}">{i} {name}</a>'
for i,name in items.items():
 d=json.loads((out/f'{i}.json').read_text());n=d['nodes']
 assert not d['bad'] and not d['flat'] and d['origin']==[0,0,0] and d['clearance']>-.001
 chains={'25':['Root_Boss Core_Sphere Socket_Core_Eye']+[f'Core_Sphere Gimbal_Ring_{side} Gimbal_{side}' for side in ('Outer','Inner')]+[f'Gimbal_Outer Antenna_{a} Socket_Pole_{a}' for a in ('Top','Bot')]+[f'Core_Sphere Socket_Emitter_{a:02}' for a in range(1,7)],
 '27':['Root_Boss Core_Orb Socket_Eye_Beam']+[f'Core_Orb Orbital_Ring Orbital_Ball_{a:02} Socket_Orbital_{a:02}' for a in range(1,7)]+[f'Core_Orb Wing_Upper_{a} Socket_Wing_Arc_{a}' for a in 'LR']+[f'Core_Orb Wing_Lower_{a}' for a in 'LR'],
 '28':['Root_Boss Pelvis Torso_Cryo Head_Crown','Torso_Cryo Socket_Back_Frost_Vents','Torso_Cryo Socket_Cryo_Chest']+[f'Torso_Cryo Arm_{a} Elbow_{a} Fist_{a} Socket_Gauntlet_{a}' for a in 'LR']+[f'Pelvis Leg_{a} Knee_{a} Foot_{a}' for a in 'LR'],
 '30':['Root_Boss Core_Sphere Socket_Main_Eye','Core_Sphere Halo_Ring Socket_Halo_Center','Core_Sphere Gimbal_Outer','Core_Sphere Gimbal_Inner','Core_Sphere Thruster_Pods']+[f'Core_Sphere Wing_{a} Socket_Wing_Tip_{a}' for a in 'LR']}[i]
 for chain in chains:
  names=chain.split()
  for a,b in zip(names,names[1:]):assert n[b][0]==a,(a,b)
 f=r/'assets/models/bosses'/d['file'];raw=f.read_bytes()
 assert hashlib.sha256(raw).hexdigest()==d['sha256']
 gl=json.loads(raw[20:20+struct.unpack_from('<I',raw,12)[0]])
 assert all('bufferView' in im for im in gl['images'])
 assert logs.count('PASS L'+i+' P')==3
 files.extend([r/f'scripts/blender/build_{f.stem}.py',f,r/f'assets/blend/boss_{i}.blend',r/f'refs/boss_turnarounds/{f.stem}.jpg'])
 old='Finish' if i=='30' else 'Shots'
 shutil.copyfile(r/f'Docs/Plants30/{old}/L{i}-P1.png',out/f'Game/L{i}-Before.png')
 def pic(path,title):
  assert (out/path).exists()
  return f'<section><small>{title}</small><a href="{path}"><img loading="lazy" src="{path}" alt="{title}"></a></section>'
 def shot(k,label):return pic(f'Game/L{i}-{k}.png',label)
 sample=next(x for x in logs.splitlines() if x.startswith('L'+i+' zDatum='))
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
with zipfile.ZipFile(r/'Docs/Zenith06.zip','w') as z:
 for p in files+list(out.rglob('*')):
  if p.is_file() and p.suffix in '.jpg .png .glb .blend .json .txt .py .md .html .csv .log'.split():z.write(p,p.relative_to(r))
with zipfile.ZipFile(r/'Docs/Zenith06.zip') as z:
 assert not z.testzip()
 print('OK',len(z.namelist()),sum(x.file_size for x in z.infolist()))
