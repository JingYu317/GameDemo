import bpy, bmesh, math, os
from mathutils import Vector, Matrix

VFX_MESH_DIR = r"D:\Game\NightShiftScrapper-Upgrade\Assets\Demo\Resources\NightShift\VFX\Meshes"
os.makedirs(VFX_MESH_DIR, exist_ok=True)

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def export(name):
    bpy.ops.object.select_all(action='SELECT')
    p = os.path.join(VFX_MESH_DIR, f"{name}.fbx")
    bpy.ops.export_scene.fbx(filepath=p, use_selection=False, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE')
    print(f"EXPORTED {name}.fbx ({os.path.getsize(p)//1024}KB)")

def add_box_uvs(obj):
    me = obj.data
    bm = bmesh.new(); bm.from_mesh(me)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        f.smooth = True
        for l in f.loops:
            p = l.vert.co
            l[uv].uv = (math.atan2(p.y, p.x) / (2*math.pi) + 0.5, p.z * 0.5 + 0.5)
    bm.to_mesh(me); bm.free()

# 1. VfxMesh_IceCrystal — Razor-sharp multi-faceted hexagonal glacial crystal cluster
clear()
for idx, (ox, oy, h, r, rx, ry) in enumerate([
    (0, 0, 2.8, 0.42, 0, 0),
    (0.32, 0.14, 1.9, 0.28, 16, -20),
    (-0.28, 0.18, 1.6, 0.25, -18, 22),
    (0.05, -0.30, 1.4, 0.22, -22, -12),
]):
    mesh = bpy.data.meshes.new(f"Crystal_{idx}")
    obj = bpy.data.objects.new(f"Crystal_{idx}", mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=r, radius2=0.01, depth=h)
    for v in bm.verts: v.co.z += h * 0.5
    bm.to_mesh(mesh); bm.free()
    obj.location = (ox, oy, 0)
    obj.rotation_euler = (math.radians(rx), math.radians(ry), idx * 0.9)
    add_box_uvs(obj)
export("VfxMesh_IceCrystal")

# 2. VfxMesh_EnergySlashArc — Swept Hades/Anime curved crescent energy blade wave!
clear()
mesh = bpy.data.meshes.new("SlashArc")
obj = bpy.data.objects.new("SlashArc", mesh)
bpy.context.collection.objects.link(obj)
bm = bmesh.new()
segs = 24
arc_deg = 135.0
r_in, r_out = 1.15, 2.25
verts_top, verts_bot, verts_in = [], [], []
for i in range(segs + 1):
    t = i / segs
    a = math.radians(-arc_deg * 0.5 + arc_deg * t)
    taper = math.sin(t * math.pi)
    ri = r_in + (r_out - r_in) * (1.0 - taper) * 0.45
    ro = r_out
    h = 0.28 * taper
    ca, sa = math.sin(a), math.cos(a)
    verts_in.append(bm.verts.new((ca * ri, sa * ri, 0.0)))
    verts_top.append(bm.verts.new((ca * ro, sa * ro, h)))
    verts_bot.append(bm.verts.new((ca * ro, sa * ro, -h * 0.4)))
for i in range(segs):
    bm.faces.new((verts_in[i], verts_top[i], verts_top[i+1], verts_in[i+1]))
    bm.faces.new((verts_in[i], verts_in[i+1], verts_bot[i+1], verts_bot[i]))
    bm.faces.new((verts_top[i], verts_bot[i], verts_bot[i+1], verts_top[i+1]))
uv = bm.loops.layers.uv.verify()
for f in bm.faces:
    f.smooth = True
    for l in f.loops:
        p = l.vert.co
        r_norm = (Vector((p.x, p.y)).length - r_in) / max(0.01, r_out - r_in)
        ang_norm = (math.atan2(p.x, p.y) / math.radians(arc_deg)) + 0.5
        l[uv].uv = (ang_norm, r_norm)
bm.to_mesh(mesh); bm.free()
export("VfxMesh_EnergySlashArc")

# 3. VfxMesh_ShockTorus — Smooth hollow 3D energy torus ring!
clear()
bpy.ops.mesh.primitive_torus_add(major_segments=36, minor_segments=12, major_radius=1.0, minor_radius=0.12)
t_obj = bpy.context.active_object
for p in t_obj.data.polygons: p.use_smooth = True
export("VfxMesh_ShockTorus")

# 4. VfxMesh_LightningHelix — Twisted 3D double-helix plasma tornado spiral!
clear()
for strand in range(2):
    mesh = bpy.data.meshes.new(f"Helix_{strand}")
    obj = bpy.data.objects.new(f"Helix_{strand}", mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    steps = 32
    prev_ring = None
    for i in range(steps + 1):
        t = i / steps
        ang = t * math.pi * 4.5 + strand * math.pi
        rad = 0.35 + t * 0.85
        z = t * 6.5
        center = Vector((math.cos(ang) * rad, math.sin(ang) * rad, z))
        thick = 0.09 * math.sin(t * math.pi) + 0.02
        ring = []
        for k in range(6):
            ka = k * math.pi / 3.0
            off = Vector((math.cos(ang)*math.cos(ka)*thick, math.sin(ang)*math.cos(ka)*thick, math.sin(ka)*thick))
            ring.append(bm.verts.new(center + off))
        if prev_ring:
            for k in range(6):
                bm.faces.new((prev_ring[k], prev_ring[(k+1)%6], ring[(k+1)%6], ring[k]))
        prev_ring = ring
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        f.smooth = True
        for l in f.loops:
            l[uv].uv = (l.vert.co.z * 0.25, math.atan2(l.vert.co.y, l.vert.co.x)/(2*math.pi)+0.5)
    bm.to_mesh(mesh); bm.free()
export("VfxMesh_LightningHelix")

# 5. VfxMesh_EnergyDome — Smooth geodesic hemisphere force-field dome!
clear()
bpy.ops.mesh.primitive_uv_sphere_add(segments=28, ring_count=16, radius=1.0)
dome = bpy.context.active_object
bm = bmesh.new(); bm.from_mesh(dome.data)
for v in list(bm.verts):
    if v.co.z < -0.05: bm.verts.remove(v)
for f in bm.faces: f.smooth = True
bm.to_mesh(dome.data); bm.free()
export("VfxMesh_EnergyDome")

# 6. VfxMesh_OrbitalSpear — Sculpted tapered orbital plasma lance with stabilizer fins!
clear()
mesh = bpy.data.meshes.new("Spear")
obj = bpy.data.objects.new("Spear", mesh)
bpy.context.collection.objects.link(obj)
bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.02, radius2=0.22, depth=3.6)
for v in bm.verts: v.co.z += 1.8
bm.to_mesh(mesh); bm.free()
add_box_uvs(obj)
for k in range(4):
    fm = bpy.data.meshes.new(f"Fin_{k}")
    fo = bpy.data.objects.new(f"Fin_{k}", fm)
    bpy.context.collection.objects.link(fo)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 0.05; v.co.y *= 0.45; v.co.z *= 1.2
        if v.co.z < 0: v.co.y *= 0.2
    bm.to_mesh(fm); bm.free()
    a = k * math.pi * 0.5
    fo.location = (math.sin(a)*0.24, math.cos(a)*0.24, 3.1)
    fo.rotation_euler = (0, 0, -a)
    add_box_uvs(fo)
export("VfxMesh_OrbitalSpear")

# 7. VfxMesh_LavaCraterSpike — Jagged volcanic basalt eruption spire!
clear()
mesh = bpy.data.meshes.new("LavaSpike")
obj = bpy.data.objects.new("LavaSpike", mesh)
bpy.context.collection.objects.link(obj)
bm = bmesh.new()
bmesh.ops.create_cone(bm, cap_ends=True, segments=7, radius1=0.55, radius2=0.06, depth=2.6)
for i, v in enumerate(bm.verts):
    v.co.z += 1.3
    v.co.x += math.sin(i * 2.1) * 0.09
    v.co.y += math.cos(i * 1.7) * 0.09
bm.to_mesh(mesh); bm.free()
add_box_uvs(obj)
export("VfxMesh_LavaCraterSpike")
