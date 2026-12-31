import bpy, os, math, sys
from mathutils import Vector

ROOT = os.path.expanduser("~/workspace/midnight-rush")
SRC = os.path.join(ROOT, "assets-src/CarConcept.glb")
QC = os.path.join(ROOT, "qc")
MODE = sys.argv[sys.argv.index("--")+1] if "--" in sys.argv else "preview"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)

# report
mins = Vector((1e9,)*3); maxs = Vector((-1e9,)*3); tris = 0
for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        tris += sum(len(p.vertices)-2 for p in o.data.polygons)
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mins = Vector(map(min, mins, w)); maxs = Vector(map(max, maxs, w))
print("DIMS", tuple(round(v,3) for v in (maxs-mins)), "min", tuple(round(v,3) for v in mins),
      "max", tuple(round(v,3) for v in maxs), "tris", tris)
for o in bpy.context.scene.objects:
    if o.name.startswith("Wheel") and o.type == 'EMPTY' or o.name in ("WheelFrontL","WheelFrontR","WheelRearL","WheelRearR"):
        print("WHEELNODE", o.name, tuple(round(v,3) for v in o.matrix_world.translation))
for o in bpy.context.scene.objects:
    if 'Wheel' in o.name:
        print("WHEELPART", o.name, o.type, tuple(round(v,3) for v in o.matrix_world.translation),
              tuple(round(v,3) for v in o.dimensions))

def setup_render():
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 48
    sc.cycles.device = 'CPU'
    sc.cycles.use_denoising = True
    sc.render.resolution_x = 1100; sc.render.resolution_y = 640
    sc.view_settings.view_transform = 'AgX'
    world = bpy.data.worlds.new("W"); sc.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.012, 0.02, 0.05, 1); bg.inputs[1].default_value = 1.2
    # wet reflective floor
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
    floor = bpy.context.object; floor.name = "FloorQC"
    m = bpy.data.materials.new("WetFloor"); m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.008, 0.01, 0.016, 1)
    bsdf.inputs["Roughness"].default_value = 0.12
    bsdf.inputs["Metallic"].default_value = 0.0
    floor.data.materials.append(m)
    def light(name, loc, energy, color, size=6):
        ld = bpy.data.lights.new(name, 'AREA'); ld.energy = energy; ld.color = color; ld.shape = 'RECTANGLE'
        ld.size = size; ld.size_y = size*0.35
        lo = bpy.data.objects.new(name, ld); sc.collection.objects.link(lo)
        lo.location = loc
        lo.rotation_euler = (Vector((0,0,0.5)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    light("KeyCyan", (-6, -5, 6), 900, (0.55, 0.85, 1.0))
    light("RimMagenta", (6, 6, 5), 1100, (1.0, 0.35, 0.8))
    light("TopWhite", (0, 0, 9), 700, (0.9, 0.95, 1.0), 9)
    cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 42
    cam = bpy.data.objects.new("Cam", cam_data); sc.collection.objects.link(cam)
    sc.camera = cam
    return cam

def shoot(cam, name, loc, target=(0, 0, 0.45)):
    cam.location = loc
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.render.filepath = os.path.join(QC, name)
    bpy.ops.render.render(write_still=True)
    print("RENDERED", name)

if MODE == "preview":
    cam = setup_render()
    shoot(cam, "car-front34.png", (4.6, -5.2, 1.7))
    shoot(cam, "car-rear34.png", (-4.8, 5.4, 1.8))
    shoot(cam, "car-side.png", (7.2, 0.2, 1.0))
