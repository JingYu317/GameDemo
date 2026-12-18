from pathlib import Path
import json,zipfile,struct,hashlib,shutil
r=Path(__file__).resolve().parents[2]
out=r/'Docs/Arthro'
logs=(out/'Game/levels.txt').read_text(encoding='utf-8-sig')
assert 'ALL DONE' in logs and 'FAIL' not in logs
page="""<!doctype html><html lang="zh"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>失控车间 · 第三批首领验收</title>
<style>body{background:#10181e;color:#e1ecf2;max-width:1240px;margin:auto;padding:4%;font:16px/1.7 'Microsoft Yahei',sans-serif}a,h2,b{color:#ffc06c}a{margin-right:16px}article{border-top:1px solid #4f6675;margin:3em 0}img{width:100%;display:block}div{display:grid;grid-template-columns:1fr 1fr;gap:14px}td,th{padding:6px 12px;border-bottom:1px solid #364752;text-align:left}table{width:100%;font-variant-numeric:tabular-nums}summary{cursor:pointer;color:#8ed6e5}small{color:#94bed0}details{overflow:auto;margin:1em 0}code{word-break:break-all}@media(max-width:800px){div{display:block}body{font-size:14px}}</style>
<small>失控车间　 /　 首领资产　 /　 第三批</small><h1>多足节肢与重型机械</h1>
<p>点击图片查看原图。实机图来自 Windows 测试版，使用练习战直接生成首领并分阶段设定血量。近景使用临时检查镜头，标有“单体检查”的画面仅在截图瞬间隐藏同场杂兵，战斗截图保留游戏视角。旧图取自项目上次测试，动作时刻可能不同。</p>
<p>模型使用刚性父子转轴，六足与八足按 Leg → Shin → Foot 拆分，锅炉蜗牛采用履带底盘。运行日志检验每只首领一个关键动作的局部变换，以及步足挂点相对预期抬脚高度的偏差。战斗读取由 GLB 转换的网格、材质与节点，复用双武器和排气挂点，其他具名挂点随父级运动，可供扩展。沿用原有 1.42 m 碰撞半径，外伸构件不改变伤害判定。</p>
<p>每件模型均有主装甲、枪灰骨架、金属饰面和发光核心。采用纹理磨损、划痕和独立金属边材质。核验了静态接地、网格连通、法线数据、UV、切线和内嵌贴图，未逐帧检测动态穿插。尺寸包含外伸部件。</p>
<a href="checks.txt">文件保护与导出核验</a><a href="Game/levels.txt">分阶段实测记录</a><a href="Game/runtime.log">运行日志</a><a href="../../refs/boss_turnarounds/boss_specs.md">建模规格</a><p>"""
items=dict(zip(['08','10','12','13','20'],['磁轨巨蟹','吊爪蛛王','锅炉蜗牛','断路锹甲','雷暴巨蝎']))
files=list((r/'scripts/blender').glob('arthro*.py'))+list((r/'refs/boss_turnarounds').glob('*.md'))+list((r/'refs/boss_turnarounds').glob('*.txt'))
for i,name in items.items():page+=f'<a href="#b{i}">{i} {name}</a>'
for i,name in items.items():
 d=json.loads((out/f'{i}.json').read_text());n=d['nodes']
 assert not d['bad'] and not d['flat'] and max(map(abs,d['floor'].values()))<.000001
 chains={'08':['Carapace_Base Socket_Coil_Back'],'10':['Body_Pod Crane_Yaw Crane_Arm Winch_Claw Socket_Crane_Claw','Body_Pod Socket_MultiEye','Crane_Yaw Socket_Winch_Exhaust'],'12':['Base_Tracks Head_Neck Socket_Mouth_Steam','Base_Tracks Boiler_Shell Valve_Wheel','Boiler_Shell Socket_Firebox_Side'],'13':['Thorax_Elytra Head_Unit Socket_Mandible_Center','Thorax_Elytra Socket_Elytra_Vents'],'20':['Body_Carapace Tail_Seg1 Tail_Seg2 Tail_Seg3 Tail_Seg4 Tail_Seg5 Tesla_Stinger Socket_Tesla_Tip']}[i]
 for side in 'LR':
  if i!='12':
   for ix in range(1,5 if i=='10' else 4):
    k=side+str(ix)
    chains.append(f'Leg_{k} Shin_{k} Foot_{k} Socket_Foot_{k}')
  if i=='08':chains.extend([f'Carapace_Base Eye_Stalk_{side}',f'Carapace_Base Arm_Railgun_{side} Clamp_{side} Socket_Railgun_Muzzle_{side}'])
  if i=='12':chains.extend([f'Head_Neck Eye_Stalk_{side}',f'Boiler_Shell Socket_Chimney_{side}'])
  if i=='13':chains.append(f'Head_Unit Mandible_{side}')
  if i=='20':chains.append(f'Body_Carapace Pincer_{side} Clamp_{side} Socket_Pincer_Arc_{side}')
 if i=='10':
  for k in range(1,4):chains.append(f'Winch_Claw Grab_{k}')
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
 size=' × '.join(f'{v:.3f}' for v in d['size'])
 sockets=sum(k.startswith('Socket_') for k in n)
 page+=f"""<article id="b{i}"><h2>{i}　{name}</h2><b>{size} m</b>　宽 × 长 × 高　 /　 {d['triangles']:,} 三角面　 /　 {len(n)-sockets} 转轴　 /　 {sockets} 挂点　 /　 {len(gl['images'])} 张内嵌纹理
<p><a href="../../assets/models/bosses/{f.name}">GLB</a><a href="../../assets/blend/boss_{i}.blend">Blender 工程</a><a href="../../scripts/blender/build_{f.stem}.py">生成脚本</a><a href="{i}-compare.jpg">原画对照</a><a href="{i}.json">核验数据</a></p>
<div>{pic(i+'.jpg','Cycles 四视图')}{shot('Isolated','Unity 单体检查')}{shot('Before','原版 · P1')}{shot('P1','本批 · P1')}{shot('P2','本批 · P2')}{shot('P3','本批 · P3')}</div>
<div>{shot('Front','实机正侧面')}{shot('Quarter','实机斜侧面')}</div>
<div>{shot('Opposite','Unity 实机补充角度')}{shot('Profile','Unity 实机侧面')}</div>
<div>{shot('Detail','Unity 实机俯视近景')}{shot('Start','本批 · 开场原视角')}</div>
<details><summary>转轴与 Socket 核查表 · Blender 世界坐标（米）</summary><table><tr><th>节点</th><th>父级</th><th>X</th><th>Y</th><th>Z</th></tr>"""
 for key,(parent,*pos) in sorted(n.items()):page+=f'<tr><td>{key}</td><td>{parent}</td>'+''.join(f'<td>{v:.5f}</td>' for v in pos)+'</tr>'
 page+='</table></details><details><summary>材质与几何验证</summary><table><tr><th>材质</th><th>HDR 增益</th></tr>'
 for m in gl['materials']:page+=f"""<tr><td>{m['name']}</td><td>{m.get('extensions',{}).get('KHR_materials_emissive_strength',{}).get('emissiveStrength',0)}</td></tr>"""
 page+=f"""</table>非流形或方向不连续边 0　零面积面 0　静态足部或履带最大接地误差 {max(map(abs,d['floor'].values())):.2e} m<br>SHA-256　<code>{d['sha256']}</code></details></article>"""
(out/'index.html').write_text(page+'</html>',encoding='utf8')
with zipfile.ZipFile(r/'Docs/Arthro03.zip','w') as z:
 for p in files+list(out.rglob('*')):
  if p.is_file() and p.suffix in '.jpg .png .glb .blend .json .txt .py .md .html .log'.split():z.write(p,p.relative_to(r))
with zipfile.ZipFile(r/'Docs/Arthro03.zip') as z:
 assert not z.testzip()
 print('OK',len(z.namelist()),sum(x.file_size for x in z.infolist()))
