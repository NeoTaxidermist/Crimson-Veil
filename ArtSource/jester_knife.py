# The Jester's knife from TRELLIS.2 (ArtSource/ai/knife_v1.glb, a kunai: ring, wrapped grip, flat blade) put in place
# of the "Knife" in JesterAI.blend, and the Jester exported again (v0.218.1).
#   blender -b --python ArtSource/jester_knife.py
# ai_weapons.py had brought it in: the generated mesh is a soup of loose triangles, and collapsed as it was (and
# welded where the collapse stopped short) it crumpled into a lump 8 cm thick. Here it is first remeshed into one
# closed skin, then collapsed, its UVs carried over; and it is laid in the knife's own frame: the grip's middle at the origin, the blade along +z, its
# flat across x, 0.5 m long.
import bpy, bmesh, json
import numpy as np
from mathutils import Vector, Matrix

ROOT = r"C:\Dev\CrimsonVeil"
LENGTH = 0.5
TRIS = 9000

bpy.ops.wm.open_mainfile(filepath=ROOT + "\\ArtSource\\JesterAI.blend")
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
old = bpy.data.objects["Knife"]

before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=ROOT + "\\ArtSource\\ai\\knife_v1.glb")
imp = [o for o in bpy.data.objects if o not in before]
src = [o for o in imp if o.type == 'MESH'][0]
bpy.context.view_layer.update()
src.data.transform(src.matrix_world); src.matrix_world = Matrix.Identity(4); src.parent = None
for o in imp:
    if o is not src: bpy.data.objects.remove(o, do_unlink=True)
# (the generated mesh is a soup of loose triangles: collapsed as it is, it crumpled - first remeshed into one closed
# skin, then collapsed, and its UVs carried over from the generated mesh)
low = src.copy(); low.data = src.data.copy(); bpy.context.scene.collection.objects.link(low)
rm = low.modifiers.new("R", 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = 0.0025
with bpy.context.temp_override(object=low, active_object=low):
    bpy.ops.object.modifier_apply(modifier=rm.name)
dm = low.modifiers.new("D", 'DECIMATE'); dm.ratio = min(1.0, TRIS / len(low.data.polygons))
with bpy.context.temp_override(object=low, active_object=low):
    bpy.ops.object.modifier_apply(modifier=dm.name)
if not low.data.uv_layers: low.data.uv_layers.new(name=src.data.uv_layers.active.name)
dt = low.modifiers.new("T", 'DATA_TRANSFER'); dt.object = src
dt.use_loop_data = True; dt.data_types_loops = {'UV'}; dt.loop_mapping = 'POLYINTERP_NEAREST'
dt.layers_uv_select_src = 'ALL'; dt.layers_uv_select_dst = 'NAME'
with bpy.context.temp_override(object=low, active_object=low):
    bpy.ops.object.modifier_apply(modifier=dt.name)
glb_mesh = src.data
bpy.data.objects.remove(src, do_unlink=True)
src = low

# ---- its frame: the glb stands along z (the point down, the ring up), the blade's flat across x
p = np.array([v.co for v in src.data.vertices])
zmin, zmax = p[:, 2].min(), p[:, 2].max()
L = zmax - zmin
n = 20
w = np.zeros(n)
for i in range(n):
    s_ = (p[:, 2] >= zmin + L * i / n) & (p[:, 2] < zmin + L * (i + 1) / n)
    if s_.any(): w[i] = p[s_, 0].max() - p[s_, 0].min()
wmax = w.max()
b = int(np.argmax(w))                                      # the blade at its widest
lo = b + 1
while lo < n - 1 and w[lo] >= 0.55 * wmax: lo += 1           # past the guard: the wrapped grip
hi = lo + 1
while hi < n - 1 and w[hi] <= 0.65 * wmax: hi += 1           # up to the ring
grip_lo = zmin + L * lo / n
grip_hi = zmin + L * hi / n
grip_z = 0.5 * (grip_lo + grip_hi)
print("WIDTHS", [round(float(x), 3) for x in w])
print("GRIP", round(float(grip_lo), 3), round(float(grip_hi), 3), "blade", b, "grip slices", lo, hi)
sel = (p[:, 2] > grip_lo) & (p[:, 2] < grip_hi)
c = Vector((float(np.median(p[sel, 0])), float(np.median(p[sel, 1])), float(grip_z)))
k = LENGTH / L
c = Vector((float(np.median(p[(p[:, 2] > grip_lo) & (p[:, 2] < grip_hi), 0])), float(np.median(p[(p[:, 2] > grip_lo) & (p[:, 2] < grip_hi), 1])), grip_z))
# the point to +z: turned half round about x (z -> -z, y -> -y)
M = Matrix.Diagonal((k, -k, -k, 1.0)) @ Matrix.Translation(-c)
src.data.transform(M)

# ---- texture and the ink / crimson slots, as ai_weapons.py
img = next(nd.image for nd in src.data.materials[0].node_tree.nodes if nd.type == 'TEX_IMAGE' and nd.image is not None)
W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
img.filepath_raw = ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\JesterKnifeAlbedo.png"; img.file_format = 'PNG'; img.save()
uvl = src.data.uv_layers.active.data
slots = []
for f in src.data.polygons:
    u = sum(uvl[l].uv.x for l in f.loop_indices) / f.loop_total; v = sum(uvl[l].uv.y for l in f.loop_indices) / f.loop_total
    r, g, b_ = px[min(H - 1, max(0, int(v * H))), min(W - 1, max(0, int(u * W)))][:3]
    slots.append(1 if (r > 0.16 and r > 3.0 * max(g, b_)) else 0)
mats = [m for m in old.data.materials]
old_mesh = old.data
old.data = src.data
src.data.name = "Knife"
src.data.materials.clear()
for m in mats: src.data.materials.append(m)
ink = next((i for i, m in enumerate(src.data.materials) if m and "Crimson" not in m.name), 0)
cri = next((i for i, m in enumerate(src.data.materials) if m and "Crimson" in m.name), ink)
src.data.polygons.foreach_set("material_index", [cri if s_ else ink for s_ in slots])
bpy.data.objects.remove(src, do_unlink=True)
bpy.data.meshes.remove(old_mesh)
q = np.array([v.co for v in old.data.vertices])
stats = {"tris": sum(len(f.vertices) - 2 for f in old.data.polygons), "crimson": int(sum(slots)),
         "min": [round(float(x), 3) for x in q.min(axis=0)], "max": [round(float(x), 3) for x in q.max(axis=0)],
         "grip": [round(float(grip_lo), 3), round(float(grip_hi), 3)]}

bpy.ops.wm.save_as_mainfile(filepath=ROOT + "\\ArtSource\\JesterAI.blend")
keep = [o for o in bpy.data.objects if o.type == 'MESH' and o.parent == rig and not o.hide_get() and not o.name.endswith("Old")]
sel = [rig] + keep
for o in bpy.context.scene.objects: o.select_set(o in sel)
with bpy.context.temp_override(active_object=rig, selected_objects=sel):
    bpy.ops.export_scene.fbx(filepath=ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\Jester.fbx", use_selection=True,
                             object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                             secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                             bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True, path_mode='STRIP')
stats["exported"] = [o.name for o in sel]
print("RESULT", json.dumps(stats, default=float))
