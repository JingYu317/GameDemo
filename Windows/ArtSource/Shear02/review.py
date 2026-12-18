from pathlib import Path
import numpy as np, shutil,json,re
from PIL import Image
s=Path(__file__).resolve().parent
p=s.parents[1]
d=p.parent/'Docs/Day02'
qa=p/'Build/ShearQA'
for f in 'camera 01 02 03 04 05 06 Saw Rivet Crusher Titan lineup wave elite boss fight panorama branch barrel plaza'.split():
 shutil.copy(qa/'path1'/(f+'.png'),d)
shutil.copy(d.parent/'Shear02/camera.png',d/'before.png')
shutil.copy(p/'Logs/ShearInspection.txt',d);shutil.copy(s/'mesh.txt',d)
for k in [1,2]:
 t=(qa/f'path{k}/levels.txt').read_text(encoding='utf-8-sig').split('START SHEAR ')[-1]
 assert 'PASS SHEAR' in t
 (d/f'path{k}.txt').write_text('START SHEAR '+t,encoding='utf8')
stats=[]
for f in 'before camera 01 02 03 04 05 06 Saw Rivet Crusher Titan fight'.split():
 a=np.asarray(Image.open(d/(f+'.png')).convert('RGB')).astype('float32')
 y=a[:,:,0]*.2126+a[:,:,1]*.7152+a[:,:,2]*.0722
 stats.append(f'| {f} | {y.mean():.1f} | {np.percentile(y,10):.1f} | {100*(y<9).mean():.3f}% | {100*(y>246).mean():.3f}% |')
print(*stats,sep='\n')
e=[l for l in (d/'path1.txt').read_text().splitlines() if l.startswith('MESH')]
assets=json.loads((s/'atlas.json').read_text())
report="""# 02 · 剪切车间 / Windows 测试版渲染体检
## 检查范围
扫描第 02 关资源目录、运行时 RunWorld 下的 MeshFilter 节点和第 02 关专用着色器。检查空网格、空材质、默认材质名、错误或不支持的着色器，以及专用 PBR 纹理槽。inactive 含隐藏的旧外观、未激活的卷帘与预警。otherSlots 含角色、UI 提示、特效及接触阴影等非本关专用 PBR 材质。隐藏节点不参与贴图计数。三帧为不同快照，不可累加。

```
"""+'\n'.join(e)+"""
```

- [Unity 导入记录](ShearInspection.txt)核对 14 个源 FBX，共 48 个网格。逐顶点检查 UV、法线数量、法线长度与 UV 数值。厂房 HDR 导入为 1024 像素每面的反射立方图，运行时检查全局绑定。
- [网格复扫](mesh.txt)逐文件列出分组数、顶点数、非法顶点数、退化整组 UV 数、面方向与平均法线相反的三角形数。扫描含 Deck 原始场景和 Blender 分段件。微小反向面的点积容差为 1e-7。该检查无法排除局部接缝或局部拉伸。
- [FBX 归档](../../Windows/ArtSource/Shear02/Packed)重新导出时内嵌 Diffuse、OpenGL 法线、ARM 三张 JPEG，并对比原图字节。Unity 仍以源 FBX 和单独贴图绑定，ARM 绿通道为粗糙度、蓝通道为金属度。新机甲使用[内嵌贴图的 Blender 源文件](../../Windows/ArtSource/Shear02/Atlas.blend)与分段二进制网格，共用 4K 烤漆贴图和顶点分色。
- 资产来源为 Poly Haven 的 [厂房 HDR](https://polyhaven.com/a/aircraft_workshop_01)、[做旧金属漆](https://polyhaven.com/a/rusty_painted_metal)、[工具柜](https://polyhaven.com/a/metal_tool_chest)、[工具车](https://polyhaven.com/a/tool_cart)、[气瓶](https://polyhaven.com/a/small_lpg_tank)、[工具箱](https://polyhaven.com/a/metal_toolbox)及[上版资产库](../Shear02/assets.md)。
- 主相机保留 55° 正交视角。5500 K 方向光、三色环境光、厂房反射、ACES 与 Bloom 在第 02 关启用。天窗投影使用世界坐标光斑，接触阴影为局部软阴影遮罩。
- [维修支路](path1.txt)与[主路](path2.txt)均使用自动输入行走，使用测试版快速清怪，核验锁区、双波、精英、回复、Boss 及结算。未测正常通关时间和战斗难度。
## 机甲资产
| 资产 | 分段 | 三角形 |
|---|---:|---:|
"""+'\n'.join(f'| {k} | {assets[k][0]} | {assets[k][1]} |' for k in ['Saw','Rivet','Crusher','Titan'])+"""
## 实机成片亮度
全图 sRGB 加权亮度，范围 0 至 255，含 HUD、地图外空间与发光特效。只作明暗筛查，无法判定每个模型的白模或黑模数量，也不等于材质反照率。before、camera 使用相同寻路目标与相机参数。各区及特写为测试版独立取景，相机俯角与主机位相同。

| 画面 | 平均 | P10 | 低于 9 | 高于 246 |
|---|---:|---:|---:|---:|
"""+'\n'.join(stats)
(d/'检查.md').write_text(report,encoding='utf8')
print(*e,sep='\n')
