import bpy, os, math
from mathutils import Vector

ROOT = os.path.expanduser("~/workspace/midnight-rush")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ROOT, "project/Assets/Resources/Models/CarPlayer.glb"))

# cat grafit metalik seperti default game
for m in bpy.data.materials:
    if "Paint 1" in m.name and m.use_nodes:
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (0.10, 0.105, 0.13, 1)
            bsdf.inputs["Metallic"].default_value = 0.72
            bsdf.inputs["Roughness"].default_value = 0.22

# decal livery sisi (plane tipis, tekstur sama dgn game)
img = bpy.data.images.load(os.path.join(ROOT, "project/Assets/Resources/Tex/livery0_side.png"))
dmat = bpy.data.materials.new("LiveryDecal"); dmat.use_nodes = True
bsdf = dmat.node_tree.nodes["Principled BSDF"]
tex = dmat.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = img
dmat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
dmat.node_tree.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
bsdf.inputs["Roughness"].default_value = 0.35
dmat.surface_render_method = 'DITHERED' if hasattr(dmat, "surface_render_method") else dmat.blend_method
for sx in (-1, 1):
    bpy.ops.mesh.primitive_plane_add(location=(sx*1.07, 0.1, 0.55),
                                     rotation=(math.radians(90), 0, math.radians(90 if sx > 0 else -90)))
    o = bpy.context.object; o.name = "DecalPreview"
    o.scale = (1.55, 0.36, 1)
    o.data.materials.append(dmat)

sc = bpy.context.scene
sc.render.engine = 'CYCLES'; sc.cycles.samples = 40; sc.cycles.device = 'CPU'
sc.cycles.use_denoising = True
sc.render.resolution_x = 1100; sc.render.resolution_y = 640
sc.view_settings.view_transform = 'AgX'
world = bpy.data.worlds.new("W"); sc.world = world; world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.010, 0.018, 0.05, 1); bg.inputs[1].default_value = 1.3

bpy.ops.mesh.primitive_plane_add(size=44, location=(0, 0, -0.16))
floor = bpy.context.object
fm = bpy.data.materials.new("WetFloor"); fm.use_nodes = True
fb = fm.node_tree.nodes["Principled BSDF"]
fb.inputs["Base Color"].default_value = (0.008, 0.01, 0.018, 1)
fb.inputs["Roughness"].default_value = 0.10
floor.data.materials.append(fm)

def light(name, loc, energy, color, size=7):
    ld = bpy.data.lights.new(name, 'AREA'); ld.energy = energy; ld.color = color
    ld.shape = 'RECTANGLE'; ld.size = size; ld.size_y = size*0.32
    lo = bpy.data.objects.new(name, ld); sc.collection.objects.link(lo)
    lo.location = loc
    lo.rotation_euler = (Vector((0, 0, 0.5)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
light("KeyCyan", (-6, -5, 6), 1000, (0.55, 0.85, 1.0))
light("RimMagenta", (6, 6, 5), 1200, (1.0, 0.35, 0.8))
light("TopWhite", (0, 0, 9), 750, (0.9, 0.95, 1.0), 10)

cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 42
cam = bpy.data.objects.new("Cam", cam_data); sc.collection.objects.link(cam); sc.camera = cam

def shoot(name, loc, target=(0, 0, 0.45)):
    cam.location = loc
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(ROOT, "qc", name)
    bpy.ops.render.render(write_still=True)
    print("RENDERED", name)

shoot("car-final-front34.png", (4.7, -5.3, 1.7))
shoot("car-final-rear34.png", (-4.9, 5.5, 1.9))
shoot("car-final-side.png", (7.4, 0.1, 1.0))
