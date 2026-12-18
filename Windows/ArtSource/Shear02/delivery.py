from pathlib import Path
import json,base64,shutil,re
s=Path(__file__).resolve().parent
p=s.parents[1]
d=p.parent/'Docs/Shear02'
q=p/'Build/ShearQA'
for i in [1,2]:
    lines=(q/f'path{i}/levels.txt').read_text(encoding='utf-8-sig').split('START SHEAR ')[-1]
    assert 'PASS SHEAR gate_choice' in lines and 'FAIL' not in lines
    (d/f'route{i}.txt').write_text('START SHEAR '+lines,encoding='utf8')
    print(i,lines.count("NAV walk"),lines.splitlines()[1])
for f in (q/'path1').glob('*.png'):shutil.copyfile(f,d/f.name)
encoded=base64.b64encode((d/'panorama.png').read_bytes()).decode()
items=['<svg xmlns="http://www.w3.org/2000/svg" width="3840" height="1330" viewBox="0 0 3840 1330"><rect width="3840" height="1330" fill="#0b1017"/><g font-family="Microsoft YaHei, sans-serif" fill="#ebf2fc">','<text x="110" y="96" font-size="56" font-weight="bold">02　剪切车间　 /　连续厂房</text><text x="3720" y="92" text-anchor="end" font-size="32">240 m　·　正交 55°　·　北 ↑</text>',f'<image x="0" y="238" width="3840" height="870" href="data:image/png;base64,{encoded}"/>']
def X(x):return 1920+15*(x+98)
def Y(z):return 673-15*.819152*(z-2)
zones=[(-218,-186,'01　装卸入口'),(-186,-138,'02　剪切主线'),(-138,-94,'03　冲压广场'),(-94,-46,'04　跨沟双车道'),(-46,-22,'05　整备'),(-22,22,'06　首领厅')]
for i,(a,b,title) in enumerate(zones):
    x=X(a)
    items.append(f'<path d="M{x} 180V1112" stroke="#bbc4d4" stroke-width="2" opacity=".47" stroke-dasharray="8 14"/><text text-anchor="middle" x="{X((a+b)/2)}" y="199" font-size="36">{title}　{b-a} m</text>')
def path(points,c):
    items.append('<polyline points="'+' '.join(f'{X(x)},{Y(y)}' for x,y in points)+f'" fill="none" stroke="{c}" stroke-width="9" stroke-linejoin="round" stroke-dasharray="25 12"/>')
path([(-214,0),(-94,0),(-87,5),(-53,5),(-46,0),(-14,0),(0,-5),(6,0)],'#f6cf7f')
path([(-173,0),(-173,20),(-149,20),(-149,0)],'#58ffdd')
for x,z,c,label in [(-214,0,'#ffce77','起点'),(-161,20,'#62ffdf','维修支路'),(-34,2,'#65ffdd','回复'),(6,0,'#ffb069','Boss')]:
    items.append(f'<circle cx="{X(x)}" cy="{Y(z)}" r="17" fill="{c}"/><text x="{X(x)}" y="{Y(z)-36}" fill="{c}" font-size="33" font-weight="bold" stroke="#0a0e14" stroke-width="8" paint-order="stroke" text-anchor="middle">{label}</text>')
for x,label in [(-138,'后闸'),(-94,'前闸'),(-22,'气密门')]:
    items.append(f'<path d="M{X(x)} 551V848" stroke="#ff764f" stroke-width="9"/><text x="{X(x)}" y="924" fill="#ff987a" font-size="32" text-anchor="middle">{label}</text>')
items.append('<text x="120" y="1190" font-size="37" fill="#ffce77">主线向东　→　双口维修支路可选　→　广场锁区内两波敌群与精英　→　穿过蒸汽带　→　整备与决战</text><text x="120" y="1264" font-size="30" fill="#a1b6ca">底图取自入场时的 Unity 全景相机。橙色竖线标注闸门位置。下方线路为示意，非分场景拼接。</text></g></svg>')
(d/'map.svg').write_text(''.join(items).replace('下方线路','虚线线路'),encoding='utf8')

