
import bpy, os, sys, json, math
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
jobs = json.loads(args[0])
out_dir = args[1]

for name, glb_path, target_h in jobs:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=glb_path)
    
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    if not meshes:
        print("WARN no meshes in", glb_path)
        continue
    
    # Remove any armature animations/empties that distort rest pose; bake mesh world transforms cleanly
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    for o in list(bpy.context.scene.objects):
        if o.type != 'MESH':
            bpy.data.objects.remove(o, do_unlink=True)
    
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    
    # Compute combined bounds in Blender (Z-up)
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    total_tris = 0
    for o in bpy.context.scene.objects:
        if o.type != 'MESH': continue
        total_tris += len(o.data.polygons)
        for v in o.bound_box:
            w = o.matrix_world @ Vector(v)
            mins.x = min(mins.x, w.x); mins.y = min(mins.y, w.y); mins.z = min(mins.z, w.z)
            maxs.x = max(maxs.x, w.x); maxs.y = max(maxs.y, w.y); maxs.z = max(maxs.z, w.z)
    
    size = maxs - mins
    h = max(0.001, size.z)
    scale = target_h / h
    cx = (mins.x + maxs.x) * 0.5
    cy = (mins.y + maxs.y) * 0.5
    cz = mins.z
    
    for o in bpy.context.scene.objects:
        if o.type != 'MESH': continue
        o.location = (o.location.x - cx, o.location.y - cy, o.location.z - cz)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    for o in bpy.context.scene.objects:
        o.scale = (scale, scale, scale)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    
    # Pack any embedded textures so FBX exports cleanly
    try:
        bpy.ops.file.pack_all()
    except Exception:
        pass
    
    fbx_out = os.path.join(out_dir, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_out,
        use_selection=False,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        path_mode='COPY',
        embed_textures=True,
        mesh_smooth_type='FACE',
    )
    print(f"EXPORTED {name}.fbx | polys={total_tris} | origH={h:.2f} -> {target_h:.2f}m | size={os.path.getsize(fbx_out)//1024}KB")
