import bpy, bmesh, os, glob

DIRS = [
    r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Mechs",
    r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\AAA\Weapons",
]

def apply_triplanar_uvs(obj, uv_scale=0.65):
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv_layer = bm.loops.layers.uv.verify()
    # Use world-space coordinates so panel/rivet scale is 100% uniform across every armor plate!
    mat_w = obj.matrix_world
    for face in bm.faces:
        n = (mat_w.to_3x3() @ face.normal).normalized()
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in face.loops:
            p = mat_w @ loop.vert.co
            if az >= ax and az >= ay:
                u, v = p.x * uv_scale, p.y * uv_scale
            elif ax >= ay and ax >= az:
                u, v = p.y * uv_scale, p.z * uv_scale
            else:
                u, v = p.x * uv_scale, p.z * uv_scale
            loop[uv_layer].uv = (u, v)
    bm.to_mesh(me)
    bm.free()

for d in DIRS:
    for fbx_path in sorted(glob.glob(os.path.join(d, "*.fbx"))):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=fbx_path)
        meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
        scale = 1.15 if "Weapon_" in os.path.basename(fbx_path) else 0.72
        for o in meshes:
            apply_triplanar_uvs(o, uv_scale=scale)
        bpy.ops.object.select_all(action='SELECT')
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=False,
            apply_scale_options='FBX_SCALE_ALL',
            axis_forward='-Z',
            axis_up='Y',
            mesh_smooth_type='FACE',
        )
        print(f"UV-BAKED {os.path.basename(fbx_path)} ({len(meshes)} parts, {os.path.getsize(fbx_path)//1024}KB)")
