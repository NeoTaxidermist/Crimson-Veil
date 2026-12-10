# (v0.244.0) Puts a boss's wave hazards from TRELLIS.2 (ArtSource/ai/<item>_v1.glb) into his fitted file
# (<Name>AI.blend) as objects of their own beside him, and exports him again. The game finds them by name, hides them
# and copies them for each blade or stake of a wave (as the Butcher's Carcass). Unlike ai_weapons.py nothing old is
# replaced: each item is new, stands upright as the concept shows it (its face to the front, -y), is scaled to the given
# height and has its origin at the middle of its foot. Run again, an item already there is made anew.
#   blender -b --python ArtSource/ai_hazards.py -- Executioner Guillotine1=guillotine1@w0.84:3000 Stakes1=stakes1@1.6
#   (Obj=item@height[:triangles[:voxels]], or @w<width> to scale it by its width; triangles 1500 if not given - a wave shows
#    dozens at once, on the phone too. The game scales them again by their bounds, so these are for the file's sake.)
#   its own texture under the ink: Art/Enemy/<Name><Obj>Albedo.png (the level kit picks it by the renderer's name)
import bpy, bmesh, sys, json
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

ROOT = r"C:\Dev\CrimsonVeil"
args = sys.argv[sys.argv.index("--") + 1:]
NAME = args[0]
ITEMS = [a.split("=") for a in args[1:]]

bpy.ops.wm.open_mainfile(filepath=ROOT + "\\ArtSource\\" + NAME + "AI.blend")
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
body = bpy.data.objects[NAME]
ink_mat = next(m for m in body.data.materials if m and "Crimson" not in m.name and "Eyes" not in m.name)
crimson_mat = next(m for m in body.data.materials if m and "Crimson" in m.name)


def transfer_uv(low, src):
    """the generated mesh's UVs onto <low> (each corner from the nearest face of the generated mesh)"""
    for l in list(low.data.uv_layers): low.data.uv_layers.remove(l)
    low.data.uv_layers.new(name=src.data.uv_layers.active.name)
    dt = low.modifiers.new("T", 'DATA_TRANSFER'); dt.object = src
    dt.use_loop_data = True; dt.data_types_loops = {'UV'}; dt.loop_mapping = 'POLYINTERP_NEAREST'
    dt.layers_uv_select_src = 'ALL'; dt.layers_uv_select_dst = 'NAME'
    with bpy.context.temp_override(object=low, active_object=low):
        bpy.ops.object.modifier_apply(modifier=dt.name)


def red_faces(me, px):
    """1 for each face whose texture under its middle is crimson (blood, a red point), else 0"""
    H, W = px.shape[:2]; n = len(me.polygons)
    ls = np.empty(n, dtype=np.int64); me.polygons.foreach_get("loop_start", ls)
    lt = np.empty(n, dtype=np.int64); me.polygons.foreach_get("loop_total", lt)
    uv = np.empty(len(me.loops) * 2, dtype=np.float64); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    u = np.add.reduceat(uv[:, 0], ls) / lt; v = np.add.reduceat(uv[:, 1], ls) / lt
    c = px[np.clip((v * H).astype(int), 0, H - 1), np.clip((u * W).astype(int), 0, W - 1), :3]
    return ((c[:, 0] > 0.16) & (c[:, 0] > 3.0 * np.maximum(c[:, 1], c[:, 2]))).astype(np.int64)


def drop_specks(low, share=0.001):
    """the loose specks the remesh made of TRELLIS's stray triangles, gone: each closed, none can be collapsed below a
    few triangles - a thousand of them held the charred stakes at 16 k triangles. Returns (islands, dropped)."""
    me = low.data
    ev = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ev); ev = ev.reshape(-1, 2)
    # (the islands by hooking and shortcutting, all in numpy: a label spread from neighbour to neighbour took minutes on
    # the fine skin's millions of edges)
    lab = np.arange(len(me.vertices))
    while True:
        a = lab[ev[:, 0]]; b = lab[ev[:, 1]]
        diff = a != b
        if not diff.any(): break
        lo, hi = np.minimum(a[diff], b[diff]), np.maximum(a[diff], b[diff])
        np.minimum.at(lab, hi, lo)
        while True:
            jumped = lab[lab]
            if np.array_equal(jumped, lab): break
            lab = jumped
    count = np.bincount(lab)
    keep = count[lab] >= share * count.max()
    gone = np.nonzero(~keep)[0]
    if len(gone):
        bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.verts[i] for i in gone], context='VERTS')
        bm.to_mesh(me); bm.free()
    return int((count > 0).sum()), int(len(np.unique(lab[gone]))) if len(gone) else 0


def sample_red(low, tree, red_src):
    """1 for each face of <low> mostly crimson: seven points over each of its triangles, each as crimson as the generated
    mesh's face nearest it. (Each face by the texture under its middle alone, a large triangle across a blade's bloody
    edge went all ink; found on a finer skin and collapsed after, the iron-capped stakes lost all their red points.)"""
    me = low.data
    w7 = [(1 / 3, 1 / 3, 1 / 3), (2 / 3, 1 / 6, 1 / 6), (1 / 6, 2 / 3, 1 / 6), (1 / 6, 1 / 6, 2 / 3),
          (1 / 6, 5 / 12, 5 / 12), (5 / 12, 1 / 6, 5 / 12), (5 / 12, 5 / 12, 1 / 6)]
    co = [v.co.copy() for v in me.vertices]
    out = np.zeros(len(me.polygons), dtype=np.int64)
    for i, f in enumerate(me.polygons):
        vs = f.vertices; hits = n = 0
        for k in range(1, len(vs) - 1):
            a, b, c = co[vs[0]], co[vs[k]], co[vs[k + 1]]
            for wa, wb, wc in w7:
                h = tree.find_nearest(a * wa + b * wb + c * wc)
                n += 1
                if h[2] is not None and red_src[h[2]]: hits += 1
        out[i] = 1 if hits >= 0.4 * n else 0
    return out


def remesh_lowpoly(src, tris, px, voxels=250):
    """the generated mesh as one closed skin of about <tris> triangles, its UVs (and so its texture) kept
    (as ai_weapons.py: TRELLIS's mesh is a soup of loose triangles, collapsed as it was it crumples). Material 1 on its
    crimson faces (sample_red). <voxels>: the remesh's cells across the item's size (fewer for the stakes: their thin
    splinters held the collapse at 7-13 k triangles)."""
    import time; t0 = time.time()
    size = max(Vector(src.dimensions))
    low = src.copy(); low.data = src.data.copy(); bpy.context.scene.collection.objects.link(low)
    # (welded, and its walls thickened by two cells first: TRELLIS made the barked stakes' trunks and a blade's ring as
    # walls thinner than a cell, and the remesh tore them into hundreds of shreds - only the iron caps were left whole)
    bm = bmesh.new(); bm.from_mesh(low.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=size * 1e-5)
    bm.to_mesh(low.data); bm.free()
    so = low.modifiers.new("S", 'SOLIDIFY'); so.thickness = 2.0 * size / voxels; so.offset = 0.0
    with bpy.context.temp_override(object=low, active_object=low):
        bpy.ops.object.modifier_apply(modifier=so.name)
    rm = low.modifiers.new("R", 'REMESH'); rm.mode = 'VOXEL'; rm.voxel_size = size / voxels
    with bpy.context.temp_override(object=low, active_object=low):
        bpy.ops.object.modifier_apply(modifier=rm.name)
    log = {"fine": len(low.data.polygons)}

    def collapse(to):
        for _ in range(14):
            now = sum(len(f.vertices) - 2 for f in low.data.polygons)
            if now <= to * 1.05: return now
            dm = low.modifiers.new("D", 'DECIMATE'); dm.ratio = max(to / now, 0.25)
            with bpy.context.temp_override(object=low, active_object=low):
                bpy.ops.object.modifier_apply(modifier=dm.name)
            if sum(len(f.vertices) - 2 for f in low.data.polygons) > now * 0.97: return now   # (stalled)
        return sum(len(f.vertices) - 2 for f in low.data.polygons)

    # (the specks dropped on a skin ten times finer than the last, where it is cheap)
    log["mid"] = collapse(tris * 10)
    log["islands"], log["specks"] = drop_specks(low)
    collapse(tris)
    sm = src.data
    tree = BVHTree.FromPolygons([v.co for v in sm.vertices], [p.vertices[:] for p in sm.polygons])
    low.data.polygons.foreach_set("material_index", sample_red(low, tree, red_faces(sm, px)))
    transfer_uv(low, src)
    bpy.data.objects.remove(src, do_unlink=True)
    log["seconds"] = round(time.time() - t0, 1)
    print("MADE", json.dumps(log), flush=True)
    return low, log


stats = {}
for i, (obj_name, spec) in enumerate(ITEMS):
    item, rest = spec.split("@")
    parts = rest.split(":")
    size, tris, voxels = parts + ["", "1500", "250"][len(parts):]
    by_width = size.startswith("w"); size = float(size.lstrip("w")); tris = int(tris); voxels = int(voxels)
    old = bpy.data.objects.get(obj_name)
    if old is not None:
        m = old.data; bpy.data.objects.remove(old, do_unlink=True)
        if m.users == 0: bpy.data.meshes.remove(m)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=ROOT + "\\ArtSource\\ai\\" + item + "_v1.glb")
    imp = [o for o in bpy.data.objects if o not in before]
    src = [o for o in imp if o.type == 'MESH'][0]
    bpy.context.view_layer.update()
    src.data.transform(src.matrix_world); src.matrix_world = Matrix.Identity(4); src.parent = None
    for o in imp:
        if o is not src: bpy.data.objects.remove(o, do_unlink=True)
    # ---- texture (the base colour: the image the material's Base Color is fed by)
    mat = src.data.materials[0]
    bsdf = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    fed = bsdf.inputs["Base Color"].links[0].from_node if bsdf.inputs["Base Color"].links else None
    img = fed.image if fed is not None and fed.type == 'TEX_IMAGE' else \
        next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image is not None)
    W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    img.filepath_raw = ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\" + NAME + obj_name + "Albedo.png"; img.file_format = 'PNG'; img.save()
    src, made = remesh_lowpoly(src, tris, px, voxels)
    p = np.array([v.co for v in src.data.vertices])
    lo, hi = p.min(axis=0), p.max(axis=0)
    k = size / ((hi[0] - lo[0]) if by_width else (hi[2] - lo[2]))
    foot = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]])
    moved = (p - foot) * k
    for j, v in enumerate(src.data.vertices): v.co = Vector(moved[j])
    src.name = obj_name; src.data.name = obj_name
    # (slots: 0 the ink, 1 the crimson - as found on the fine skin)
    slots = np.empty(len(src.data.polygons), dtype=np.int64); src.data.polygons.foreach_get("material_index", slots)
    src.data.materials.clear()
    src.data.materials.append(ink_mat); src.data.materials.append(crimson_mat)
    src.data.polygons.foreach_set("material_index", slots)
    # beside him, out of the way (hidden in the game until a wave copies it)
    src.parent = rig
    src.matrix_parent_inverse = Matrix.Identity(4)
    src.location = (2.4 + 1.3 * i, 0.0, 0.0)
    stats[obj_name] = {"item": item, "tris": sum(len(f.vertices) - 2 for f in src.data.polygons),
                       "size": [round(float(x), 3) for x in (hi - lo) * k], "crimson": int(slots.sum()), **made}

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
