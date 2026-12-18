from pathlib import Path
import json,hashlib,html
s=Path(__file__).resolve().parent
p=s.parents[1]
d=p.parent/'Docs/Shear02'
u=p/'Assets/Demo/Resources/NightShift/Shear02'
names={'Barrel_01':'爆炸油桶 · explosive 警示版','old_drill_press':'旧钻压床','drill_press_01':'钻压工位','old_military_compressor':'压缩机组','utility_box_01':'配电箱、维修终端及压机控制点','portable_generator':'发电机','industrial_storage_cart':'装卸运输车','steel_frame_shelves_01':'钢架货架','hanging_industrial_lamp':'吊灯壳体与 SpotLight','modular_industrial_pipes_01':'外露工业管 · pipe02','modular_factory_facade':'墙板与门材质 · trim_01 / garage'}
lines=['# 第 02 关 · 资产核对','外部来源采用 [Poly Haven CC0](https://polyhaven.com/license)。点击资产名查看原始页面。项目原有文件不归入外部授权。','|用途|来源|原始文件|','|---|---|---|']
manifest=[]
for k,v in names.items():
 m=json.loads((s/k/'data.json').read_text())
 f=m['fbx']['2k']['fbx']
 assert (s/k/'fbx.fbx').stat().st_size==f['size']
 lines.append(f'|{v}|[{k}](https://polyhaven.com/a/{k})|[2K FBX]({f["url"]})|')
 for file in (u/k).iterdir():
    if file.suffix not in ('.fbx','.jpg'):continue
    manifest.append(f'{hashlib.sha256(file.read_bytes()).hexdigest()}  {file}')
lines+=['','## 材质与实现','运行资源位于 Windows/Assets/Demo/Resources/NightShift/Shear02。场景道具使用 Diffuse、nor_gl、ARM 三张贴图，ARM 的 RGB 分别是环境遮蔽、粗糙度和金属度。每个 FBX 以渲染边界底面定位，按外包络简化碰撞。吊灯和墙面附属管线不单独阻挡玩家。','建筑采用截面挤出、两段倒角、加权法线。手工编排的地面网格沿用 BranchB/Plate、SortingA/MillScale 和 Surface，墙体混合 modular_factory_facade 的 trim_01 组。卷帘门采用折板截面和 garage 组。北侧管线取自模块库；灯罩配局部聚光灯。第 02 关相机单独启用 ShearRenderer 的屏幕空间环境遮蔽，配合局部遮蔽烘焙、定向投影、旋转警灯和蒸汽。','Boss 压机框架与锤头使用项目原有 ForgePressFrame 和 ForgeHammerHead，重新绑定 garage 材质。普通工位使用钻压床，未引入精确的液压剪板机、叉车或集装箱。装卸区以货架、运输车、发电机代替。没有使用 Imagen 2.6。','本次仅替换地图道具。角色、敌人、技能、掉落及提示特效仍用原有资源。危险范围红框与箭头属于引导图形。未逐三角形验证全部 FBX 的接触面和穿插。','[运行资源 SHA-256 清单](manifest.txt) · [制作前模型盘点及新获取的 FBX 路径](models.txt)']
(d/'assets.md').write_text('\n'.join(lines),encoding='utf8')
(d/'manifest.txt').write_text('\n'.join(manifest),encoding='utf8')

