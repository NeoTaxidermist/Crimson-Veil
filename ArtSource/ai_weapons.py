# Puts the weapons and props from TRELLIS.2 (ArtSource/ai/<item>_v1.glb) in place of the old ones in a creature's
# fitted file (<Name>AI.blend, made by ai_fit.py / reaper_ai_fit.py) and exports the creature again. Each new item takes
# the old object's place exactly - its name, its origin (the grip the game puts in the fist), its length along the
# old item's main axis and the direction its head points - so the game holds and swings it as before:
#   - the main axis (the haft) and the head's end: principal axes of the vertices; the head is the end with the wider
#     cross-section (blade, hook, ball, skull);
#   - the second axis (the blade's flat): principal axes again, the side the blade/edge reaches further to;
#   - its own texture under the ink: Art/Enemy/<Name><Item>Albedo.png (the level kit picks it by the renderer's name).
#   blender -b --python ArtSource/ai_weapons.py -- Butcher Cleaver=cleaver MeatHook=meathook
#   (Obj=item! turns the item's head round: for an item whose head is its narrow end, e.g. Ent RootSpike=rootspike!)
#   (Obj=item~ turns it half round about its length, its other face out: v0.241.0 the Butcher's ribs, Carcass=ribs~,
#    showed the back TRELLIS made up instead of the ribs of the concept's front view)
import bpy, bmesh, sys, math, json
import numpy as np
from mathutils import Vector, Matrix

ROOT = r"C:\Dev\CrimsonVeil"
args = sys.argv[sys.argv.index("--") + 1:]
NAME = args[0]
ITEMS = dict(a.split("=") for a in args[1:])
TRIS = 12000

bpy.ops.wm.open_mainfile(filepath=ROOT + "\\ArtSource\\" + NAME + "AI.blend")
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
body = bpy.data.objects[NAME]

def pca(p):
    c = p.mean(axis=0); u, s, vt = np.linalg.svd(p - c, full_matrices=False)
    return c, vt, s

def frame(p):
    """centre, main axis (towards the head), second axis (towards the edge), length along the main axis, the extents"""
    c, vt, s = pca(p)
    a = vt[0]; t = (p - c) @ a
    # the head: the end whose last fifth spreads widest across the axis
    def spread(sel): q = p[sel] - c; q = q - np.outer(q @ a, a); return np.linalg.norm(q, axis=1).mean() if len(q) else 0
    lo, hi = np.percentile(t, 20), np.percentile(t, 80)
    if spread(t < lo) > spread(t > hi): a = -a; t = -t
    b = vt[1]; b = b - a * (b @ a); b /= np.linalg.norm(b)
    tb = (p - c) @ b
    if abs(tb.min()) > abs(tb.max()): b = -b
    return c, a, b, t.min(), t.max()

def remesh_lowpoly(src, tris):
    """the generated mesh as one closed skin of about <tris> triangles, its UVs (and so its texture) kept"""
    size = max(Vector(src.dimensions))
    low = src.copy(); low.data = src.data.copy(); bpy.context.scene.collection.objects.link(low)
    rm = low.modifiers.new("R", 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = size / 250.0
    with bpy.context.temp_override(object=low, active_object=low):
        bpy.ops.object.modifier_apply(modifier=rm.name)
    # (collapsed in steps of at most 4:1 - in one step from 1.6 M triangles to 9 k the flail's spiked head came out a
    # faceted block without its spikes)
    for _ in range(12):
        now = sum(len(f.vertices) - 2 for f in low.data.polygons)
        if now <= tris * 1.05: break
        dm = low.modifiers.new("D", 'DECIMATE'); dm.ratio = max(tris / now, 0.25)
        with bpy.context.temp_override(object=low, active_object=low):
            bpy.ops.object.modifier_apply(modifier=dm.name)
    if not low.data.uv_layers: low.data.uv_layers.new(name=src.data.uv_layers.active.name)
    dt = low.modifiers.new("T", 'DATA_TRANSFER'); dt.object = src
    dt.use_loop_data = True; dt.data_types_loops = {'UV'}; dt.loop_mapping = 'POLYINTERP_NEAREST'
    dt.layers_uv_select_src = 'ALL'; dt.layers_uv_select_dst = 'NAME'
    with bpy.context.temp_override(object=low, active_object=low):
        bpy.ops.object.modifier_apply(modifier=dt.name)
    bpy.data.objects.remove(src, do_unlink=True)
    return low

stats = {}
for obj_name, item in ITEMS.items():
    turn = "~" in item; item = item.replace("~", "")
    flip = item.endswith("!"); item = item.rstrip("!")
    old = bpy.data.objects[obj_name]
    ow = np.array([old.matrix_world @ v.co for v in old.data.vertices])
    # where the old item was crimson (a band, an edge): kept if the new texture shows no crimson of its own
    # (from the creature's original file: here the item may already be a new one)
    with bpy.data.libraries.load(ROOT + "\ArtSource\\" + NAME + ".blend") as (lib_from, lib_to):
        lib_to.objects = [obj_name] if obj_name in lib_from.objects else []
    orig = lib_to.objects[0] if lib_to.objects else old
    old_red = np.array([old.matrix_world @ f.center for f in orig.data.polygons   # (its own transform is the one here: the loaded copy has no rig to hang from)
                        if orig.data.materials and f.material_index < len(orig.data.materials)
                        and orig.data.materials[f.material_index] and "Crimson" in orig.data.materials[f.material_index].name])
    if orig is not old: bpy.data.objects.remove(orig, do_unlink=True)
    oc, oa, ob, ot0, ot1 = frame(ow)
    # ---- the new item
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=ROOT + "\\ArtSource\\ai\\" + item + "_v1.glb")
    imp = [o for o in bpy.data.objects if o not in before]
    src = [o for o in imp if o.type == 'MESH'][0]
    bpy.context.view_layer.update()
    src.data.transform(src.matrix_world); src.matrix_world = Matrix.Identity(4); src.parent = None
    for o in imp:
        if o is not src: bpy.data.objects.remove(o, do_unlink=True)
    # (v0.218.2) the generated mesh is a soup of loose triangles: collapsed as it was - and welded where the collapse
    # stopped short - thin blades, a shield's planks and a flail's spikes crumpled into faceted lumps (the Jester's
    # knife 8 cm thick). Remeshed first into one closed skin (voxels 1/250 of its size), then collapsed, and its UVs
    # carried over from the generated mesh.
    src = remesh_lowpoly(src, TRIS)
    nw = np.array([v.co for v in src.data.vertices])
    nc, na, nb, nt0, nt1 = frame(nw)
    if turn:
        # (item~) half round about its length: its second axis, and so its third, the other way
        nb = -nb
    if flip:
        # (item!) its head is the narrow end: the Ent's roots spread at their base and burst up to their tips
        na, nb = -na, -nb; nt0, nt1 = -nt1, -nt0
    # rotation new axes -> old axes, scale by the length along the main axis, the ends where the old ends were
    Rn = np.stack([na, nb, np.cross(na, nb)], axis=1); Ro = np.stack([oa, ob, np.cross(oa, ob)], axis=1)
    R = Ro @ Rn.T
    k = (ot1 - ot0) / (nt1 - nt0)
    moved = ((nw - nc) @ R.T) * k
    # along the axis: the new item's ends on the old ones
    shift = oc + oa * (ot0 - nt0 * k)
    moved = moved + shift
    # ---- texture, slots (ink / the crimson edge), and the old object's mesh replaced (its origin, name, parent kept)
    img = next(n.image for n in src.data.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE' and n.image is not None)
    W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    img.filepath_raw = ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\" + NAME + obj_name + "Albedo.png"; img.file_format = 'PNG'; img.save()
    uvl = src.data.uv_layers.active.data
    slots = []
    for f in src.data.polygons:
        u = sum(uvl[l].uv.x for l in f.loop_indices) / f.loop_total; v = sum(uvl[l].uv.y for l in f.loop_indices) / f.loop_total
        r, g, b_ = px[min(H - 1, max(0, int(v * H))), min(W - 1, max(0, int(u * W)))][:3]
        slots.append(1 if (r > 0.16 and r > 3.0 * max(g, b_)) else 0)
    if sum(slots) < 5 and len(old_red):
        from mathutils.kdtree import KDTree
        kd = KDTree(len(old_red))
        for i_, q in enumerate(old_red): kd.insert(Vector(q), i_)
        kd.balance()
        reach = 0.05 * float(ot1 - ot0)
        for i_, f in enumerate(src.data.polygons):
            c_ = np.mean([moved[v] for v in f.vertices], axis=0)
            if kd.find(Vector(c_))[2] < reach: slots[i_] = 1
    inv = old.matrix_world.inverted()
    for i, v in enumerate(src.data.vertices): v.co = inv @ Vector(moved[i])
    mats = [m for m in old.data.materials]
    old_mesh = old.data
    old.data = src.data
    src.data.name = obj_name
    src.data.materials.clear()
    for m in (mats or [bpy.data.materials.get("Ink"), bpy.data.materials.get("Crimson")]):
        src.data.materials.append(m)
    ink = next((i for i, m in enumerate(src.data.materials) if m and "Crimson" not in m.name), 0)
    cri = next((i for i, m in enumerate(src.data.materials) if m and "Crimson" in m.name), ink)
    src.data.polygons.foreach_set("material_index", [cri if s_ else ink for s_ in slots])
    bpy.data.objects.remove(src, do_unlink=True)
    bpy.data.meshes.remove(old_mesh)
    stats[obj_name] = {"tris": sum(len(p.vertices) - 2 for p in old.data.polygons), "length": round(float(ot1 - ot0), 3),
                       "crimson": int(sum(slots)), "old_crimson": int(len(old_red))}

bpy.ops.wm.save_as_mainfile(filepath=ROOT + "\\ArtSource\\" + NAME + "AI.blend")
keep = [o for o in bpy.data.objects if o.type == 'MESH' and o.parent == rig and not o.hide_get() and not o.name.endswith("Old")]
sel = [rig] + keep
for o in bpy.context.scene.objects: o.select_set(o in sel)
with bpy.context.temp_override(active_object=rig, selected_objects=sel):
    bpy.ops.export_scene.fbx(filepath=ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\" + NAME + ".fbx", use_selection=True,
                             object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                             secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                             bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True, path_mode='STRIP')
stats["exported"] = [o.name for o in sel]
print("RESULT", json.dumps(stats))
