# The TRELLIS rat made ready for Meshy's quadruped rig (v0.240.0): nose to glTF +Z (Blender -Y), feet on the floor,
# centred, decimated (24000 for the rig Meshy made, ArtSource/meshy/rat/rig2.glb; at 8000 the fur went to shards);
# exported as GLB with its texture. The rig is then made game-ready by ArtSource/rat_fit.py.
#   blender -b --python ArtSource/rat_prep.py -- ArtSource/ai/rat_v1.glb <out.glb> 24000 <preview.png>
import bpy, sys, math, os
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index("--") + 1:]
src, out, faces, prev = a[0], a[1], int(a[2]), a[3]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in sc.objects if o.type == 'MESH']
assert len(meshes) == 1, [o.name for o in meshes]
ob = meshes[0]
# bake the import's parenting/transforms into the mesh
bpy.ops.object.select_all(action='DESELECT')
ob.select_set(True); bpy.context.view_layer.objects.active = ob
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
for o in list(sc.objects):
    if o is not ob: bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
me = ob.data
# which way the nose points: the far end of the length axis away from the thin tail (the tail is the long thin end)
xs = [v.co.x for v in me.vertices]
lo, hi = min(xs), max(xs)
def thick(x0, x1):
    zs = [v.co.z for v in me.vertices if x0 <= v.co.x <= x1]
    return (max(zs) - min(zs)) if zs else 0.0
L = hi - lo
nose_plus = thick(hi - 0.25 * L, hi) > thick(lo, lo + 0.25 * L)
print("LENGTH", round(L, 3), "nose at", "+x" if nose_plus else "-x")
rot = Matrix.Rotation(math.radians(-90 if nose_plus else 90), 4, 'Z')   # nose -> -Y (glTF +Z)
me.transform(rot)
me.update()
vs = [v.co for v in me.vertices]
mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
me.transform(Matrix.Translation(Vector((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z))))
me.update()
n0 = len(me.polygons)
dec = ob.modifiers.new("Dec", 'DECIMATE')
dec.ratio = min(1.0, faces / max(1, n0))
bpy.ops.object.modifier_apply(modifier=dec.name)
print("FACES", n0, "->", len(ob.data.polygons))
vs = [v.co for v in ob.data.vertices]
mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
print("BOUNDS", [round(c, 3) for c in mn], [round(c, 3) for c in mx])
ob.name = "Rat"; ob.data.name = "Rat"
bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', use_selection=False)
print("EXPORTED", out, os.path.getsize(out))
# a quick look from the side and from the front-three-quarter
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
sc.render.resolution_x = 900; sc.render.resolution_y = 450
sc.world = bpy.data.worlds.new("W"); sc.world.color = (0.75, 0.75, 0.75)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = (mx - mn).length * 1.05
c = (mn + mx) / 2
cam.location = (c.x + 3, c.y, c.z); cam.rotation_euler = (math.radians(90), 0, math.radians(90))
sc.render.filepath = prev
bpy.ops.render.render(write_still=True)
print("PREVIEW", prev)
