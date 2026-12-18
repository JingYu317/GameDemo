# 出怪口资产核查

Blender 5.0.0 · Cycles · 单位 m。GLB 使用内嵌 BaseColor、Normal、Metallic-Roughness 三张图承载四通道。Unity 由 import_ports.py 提取顶点、UV、索引与材质数据，在加载时重算切线。

## spawn_gate_wall.glb

SHA256 `12aaa672c9c4900d7236c6454e65abc6f5bf8f5ad493cdd480d51d993c392d4b`

|节点|三角形|glTF 局部原点|
|---|---:|---|
|Channels|45808|[0, 0, 0]|
|Gate_Shutter|5076|[0, 0, 0]|
|Warning|1016|[0, 0, 0]|
|Void|188|[0, 0, 0]|

已核查每个节点的法线、UV、材质引用、内嵌图像及 2048 × 2048 分辨率。

## spawn_hatch_floor.glb

SHA256 `2c086ea8cd234cd4d104038e86205fcf1537cbaad29852257c4d18761f1e6f51`

|节点|三角形|glTF 局部原点|
|---|---:|---|
|Casing|20460|[0, 0, 0]|
|Hatch_Door_L|19520|[-0.99, 0.022, 0]|
|Hatch_Door_R|19520|[0.99, 0.022, 0]|
|Warning|376|[0, 0, 0]|
|Void|188|[0, 0, 0]|

已核查每个节点的法线、UV、材质引用、内嵌图像及 2048 × 2048 分辨率。
