# Front / side / back / three-quarter preview of generated models: blender -b --python Tools/trellis/sheet.py -- name [name ...]
# -> ArtSource\ai\<name>_v1_sheet.png
import bpy, sys, math, os, numpy as np
from mathutils import Vector
AI = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "ArtSource", "ai") + os.sep
names = sys.argv[sys.argv.index("--") + 1:]
for n in names:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    bpy.ops.import_scene.gltf(filepath=AI + n + "_v1.glb")
    meshes = [o for o in sc.objects if o.type == 'MESH']
    bpy.context.view_layer.update()
    ws = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    lo = Vector([min(w[i] for w in ws) for i in range(3)]); hi = Vector([max(w[i] for w in ws) for i in range(3)])
    c = (lo + hi) / 2; size = max(hi - lo)
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
    sc.render.resolution_x = 480; sc.render.resolution_y = 640
    sc.world = bpy.data.worlds.new("W"); sc.world.color = (0.75, 0.75, 0.75)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = size * 1.1
    tiles = []
    for yaw in (0, 90, 180, 35):
        a = math.radians(yaw); r = size * 3
        cam.location = (c.x + r * math.sin(a), c.y - r * math.cos(a), c.z)
        cam.rotation_euler = (math.radians(90), 0, a)
        path = AI + "_tile.png"; sc.render.filepath = path
        bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(path, check_existing=False)
        tiles.append(np.array(im.pixels[:], dtype=np.float32).reshape(im.size[1], im.size[0], 4))
        bpy.data.images.remove(im)
    s = np.concatenate(tiles, axis=1)
    o = bpy.data.images.new("sheet", s.shape[1], s.shape[0]); o.pixels = s.ravel()
    o.filepath_raw = AI + n + "_v1_sheet.png"; o.file_format = 'PNG'; o.save()
    print("SHEET", n, [round(x, 3) for x in (hi - lo)])
import os
if os.path.exists(AI + "_tile.png"): os.remove(AI + "_tile.png")
