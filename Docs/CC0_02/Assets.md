# 第 02 关 · 剪切车间资产记录

公共库在项目根目录 assets/models/cc0_library，packed.json 记录 GLB 路径、贴图分辨率和 SHA-256。保留 glTF 源件和依赖。Unity 使用转换后的网格、骨骼采样和纹理，不需要联网加载。

## 敌方模型

取自 [Quaternius 模型镜像](https://github.com/agentkaerf/FreeModels)，两个原包的 CC0 1.0 声明保存在 enemies 下的 License.txt 和 License_Standard.txt。

|实机类型|原模型|来源|关节数|
|---|---|---|---:|
|追击|Enemy_QuadShell|Sci-Fi Essentials Kit Standard|28|
|突进|Enemy_EyeDrone|Sci-Fi Essentials Kit Standard|8|
|远程|Enemy_Trilobite|Sci-Fi Essentials Kit Standard|20|
|维修|Leela|Animated Mech Pack|17|
|护盾|George|Animated Mech Pack|47|
|半程精英|Mike|Animated Mech Pack|43|

Stan 仅入库。前三款使用原包颜色、法线与 ORM，后三款为风格化低多边形成品，使用原包颜色加项目 Coat 材质补足磨损、粗糙度、金属度和法线。外观按可用成品适配，追击为四足机，远程为盘甲机器人。Boss 仍使用 Machine_Boss，不挂接换模组件。

## 场景

下列 20 项为 [Poly Haven CC0](https://polyhaven.com/license) 模型。落地道具按局部网格边界设置朝向一致的简化箱体，吊灯、壁灯和高处管线不额外阻挡通行。灯罩玻璃采用合并材质。原有地面、墙体、地沟、卷帘门和压机框架与锤头仍属于项目结构或机关。未找到合适的 CC0 大型龙门冲床。装卸改用运输车、货箱和货架，剪切线改用焊接车、工具车和气瓶。没有保留旧低模叉车、钻床、钢卷和辊道。

- [Barrel_01](https://polyhaven.com/a/Barrel_01)
- [wooden_crate_01](https://polyhaven.com/a/wooden_crate_01)
- [wooden_crate_02](https://polyhaven.com/a/wooden_crate_02)
- [industrial_storage_cart](https://polyhaven.com/a/industrial_storage_cart)
- [old_military_compressor](https://polyhaven.com/a/old_military_compressor)
- [portable_generator](https://polyhaven.com/a/portable_generator)
- [metal_tool_chest](https://polyhaven.com/a/metal_tool_chest)
- [industrial_caged_sconce](https://polyhaven.com/a/industrial_caged_sconce)
- [portable_welding_cart](https://polyhaven.com/a/portable_welding_cart)
- [metal_toolbox](https://polyhaven.com/a/metal_toolbox)
- [steel_frame_shelves_01](https://polyhaven.com/a/steel_frame_shelves_01)
- [hanging_industrial_lamp](https://polyhaven.com/a/hanging_industrial_lamp)
- [power_box_01](https://polyhaven.com/a/power_box_01)
- [utility_box_01](https://polyhaven.com/a/utility_box_01)
- [modular_industrial_pipes_01](https://polyhaven.com/a/modular_industrial_pipes_01)
- [concrete_road_barrier_02](https://polyhaven.com/a/concrete_road_barrier_02)
- [medical_box](https://polyhaven.com/a/medical_box)
- [propane_tank](https://polyhaven.com/a/propane_tank)
- [tool_cart](https://polyhaven.com/a/tool_cart)
- [industrial_wall_lamp](https://polyhaven.com/a/industrial_wall_lamp)

## 验收图与检测范围

[六机近景](lineup.png) · [原俯视角对照](groupTop.png) · [原版 Boss](original.png)

[追击](Saw.png) · [突进](Dash.png) · [远程](Rivet.png) · [维修](Medic.png) · [护盾](Guard.png) · [精英](Crusher.png)

[装卸](01.png) · [剪切线与支路](02.png) · [冲压](PressWide.png) · [管廊](04.png) · [整备](05.png) · [决战厅](06.png)

[主线检测](main.txt) · [支路检测](branch.txt) · [发行版启动](Smoke.log)

截图由同项目 Windows 验收版实时渲染。全家福和单体使用专用近景相机，实机使用原版正交相机。验收脚本用玩家移动输入测试通行，在部分战斗中快速清场，不作为难度、帧率或完整通关时长的实测。贴图检查核验运行时绑定，无法保证所有视角绝无局部穿插。

## 复用

Windows/ArtSource/Shear02 下依次执行 cc0_env.py、cc0_enemy.py、pack_library.py。cc0_import.py 在 Blender 4.3 后台执行，接着用 scan_ph.py --repair 校正网格，再用 cc0_rig.py 生成 Unity 骨骼、动作、边界和传感器数据。公共库用原始文件名存储。其他关卡未接入。
