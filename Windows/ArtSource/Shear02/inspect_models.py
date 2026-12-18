import bpy
from pathlib import Path
for f in Path(__file__).parent.glob('*/fbx.fbx'):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(f))
 print('ASSET',f.parent.name)
 for o in list(bpy.context.scene.objects)[:20]:
    if o.type=='MESH': print('MESH',o.name,tuple(round(v,2) for v in o.dimensions),len(o.data.polygons),[m.name for m in o.data.materials if m])
