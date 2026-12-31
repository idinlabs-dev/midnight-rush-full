import bpy, os, sys, math
from mathutils import Vector

ROOT = os.path.expanduser("~/workspace/midnight-rush")
argv = sys.argv[sys.argv.index("--")+1:]
RATIO_BODY = float(argv[0]); RATIO_WHEEL = float(argv[1]); TEXMAX = int(argv[2]); OUT = argv[3]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ROOT, "assets-src/CarConcept.glb"))

# hapus emblem logo + plat nomor berlogo
for name in ("License Plate", "InteriorSteeringEmblem"):
    o = bpy.data.objects.get(name)
    if o: bpy.data.objects.remove(o, do_unlink=True)

# dimensi
mins = Vector((1e9,)*3); maxs = Vector((-1e9,)*3)
for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mins = Vector(map(min, mins, w)); maxs = Vector(map(max, maxs, w))
dims = maxs - mins
print("PROC dims", tuple(round(v,3) for v in dims), "min", tuple(round(v,3) for v in mins), "max", tuple(round(v,3) for v in maxs))
# Blender: depan = -Y, belakang = +Y, atas = +Z
rear_y = maxs.y; front_y = mins.y; width = dims.x; height = dims.z

# material karbon dgn tekstur prosedural kita
carbon_img = bpy.data.images.load(os.path.join(ROOT, "project/Assets/Resources/Tex/carbon.png"))
cmat = bpy.data.materials.new("Carbon"); cmat.use_nodes = True
bsdf = cmat.node_tree.nodes["Principled BSDF"]
tex = cmat.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = carbon_img
coord = cmat.node_tree.nodes.new("ShaderNodeTexCoord")
mapping = cmat.node_tree.nodes.new("ShaderNodeMapping")
mapping.inputs["Scale"].default_value = (10, 10, 10)
cmat.node_tree.links.new(coord.outputs["UV"], mapping.inputs["Vector"])
cmat.node_tree.links.new(mapping.outputs["Vector"], tex.inputs["Vector"])
cmat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Metallic"].default_value = 0.55
bsdf.inputs["Roughness"].default_value = 0.42

chrome = bpy.data.materials.new("ChromeExhaust"); chrome.use_nodes = True
cb = chrome.node_tree.nodes["Principled BSDF"]
cb.inputs["Base Color"].default_value = (0.75, 0.78, 0.82, 1)
cb.inputs["Metallic"].default_value = 1.0
cb.inputs["Roughness"].default_value = 0.18

dark = bpy.data.materials.new("ExhaustDark"); dark.use_nodes = True
db = dark.node_tree.nodes["Principled BSDF"]
db.inputs["Base Color"].default_value = (0.01, 0.01, 0.012, 1)
db.inputs["Roughness"].default_value = 0.9

root_obj = None
for o in bpy.context.scene.objects:
    if o.parent is None:
        root_obj = o; break

def add_box(name, loc, scale, rot=(0,0,0), mat=cmat, bevel=0.02):
    bpy.ops.mesh.primitive_cube_add(location=loc, rotation=rot)
    o = bpy.context.object; o.name = name; o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        mod = o.modifiers.new("bev", 'BEVEL'); mod.width = bevel; mod.segments = 3
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.materials.append(mat)
    # UV kubus bawaan cukup untuk karbon
    return o

# spoiler GT: sayap + endplate + pylon
wing_y = rear_y - 0.16; wing_z = height * 0.88
add_box("SpoilerWing", (0, wing_y, wing_z), (width*0.42, 0.16, 0.020),
        rot=(math.radians(-7), 0, 0), bevel=0.015)
for sx in (-1, 1):
    add_box("SpoilerEndplate", (sx*width*0.415, wing_y, wing_z-0.01), (0.014, 0.20, 0.09),
            rot=(math.radians(-7), 0, 0), bevel=0.01)
    add_box("SpoilerPylon", (sx*0.42, wing_y-0.05, wing_z-0.16), (0.030, 0.08, 0.16),
            rot=(math.radians(14), 0, 0), bevel=0.012)

# diffuser belakang + sirip
add_box("RearDiffuser", (0, rear_y-0.30, 0.16), (width*0.36, 0.22, 0.04),
        rot=(math.radians(16), 0, 0), bevel=0.015)
for i, fx in enumerate((-0.55, -0.19, 0.19, 0.55)):
    add_box("DiffuserFin", (fx, rear_y-0.24, 0.14), (0.012, 0.20, 0.08),
            rot=(math.radians(16), 0, 0), bevel=0.006)

# splitter depan
add_box("FrontSplitter", (0, front_y+0.34, 0.09), (width*0.40, 0.20, 0.020),
        rot=(math.radians(3), 0, 0), bevel=0.012)

# knalpot ganda krom (x=+-0.42 cocok dgn api nitro di Unity)
for sx in (-1, 1):
    bpy.ops.mesh.primitive_cylinder_add(radius=0.055, depth=0.22, vertices=24,
        location=(sx*0.42, rear_y-0.02, 0.34), rotation=(math.radians(90), 0, 0))
    o = bpy.context.object; o.name = "ExhaustTip"
    o.data.materials.append(chrome)
    bpy.ops.mesh.primitive_cylinder_add(radius=0.044, depth=0.02, vertices=24,
        location=(sx*0.42, rear_y+0.085, 0.34), rotation=(math.radians(90), 0, 0))
    o = bpy.context.object; o.name = "ExhaustInner"
    o.data.materials.append(dark)

# kecilkan tekstur
for img in bpy.data.images:
    if img.size[0] > TEXMAX or img.size[1] > TEXMAX:
        s = TEXMAX / max(img.size)
        img.scale(int(img.size[0]*s), int(img.size[1]*s))
        print("TEXSCALE", img.name, tuple(img.size))

# decimate
total_before = 0; total_after = 0
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': continue
    tris = sum(len(p.vertices)-2 for p in o.data.polygons)
    total_before += tris
    ratio = RATIO_WHEEL if 'Wheel' in o.name else RATIO_BODY
    if ratio < 0.999 and tris > 400:
        mod = o.modifiers.new("dec", 'DECIMATE')
        mod.ratio = ratio
        mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = o
        try:
            bpy.ops.object.modifier_apply(modifier=mod.name)
        except Exception as e:
            print("DECIMATE_FAIL", o.name, e)
    total_after += sum(len(p.vertices)-2 for p in o.data.polygons)
print(f"PROC tris before={total_before} after={total_after}")

os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB',
    export_apply=True, export_yup=True)
print("PROC_EXPORTED", OUT, os.path.getsize(OUT))
