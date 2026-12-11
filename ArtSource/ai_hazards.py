# (v0.244.0) Puts a boss's wave hazards from TRELLIS.2 (ArtSource/ai/<item>_v1.glb) into his fitted file
# (<Name>AI.blend) as objects of their own beside him, and exports him again. The game finds them by name, hides them
# and copies them for each blade or stake of a wave (as the Butcher's Carcass). Unlike ai_weapons.py nothing old is
# replaced: each item is new, stands upright as the concept shows it (its face to the front, -y), is scaled to the given
# height and has its origin at the middle of its foot. Run again, an item already there is made anew.
#   blender -b --python ArtSource/ai_hazards.py -- Executioner Guillotine1=guillotine1@w0.84:3000 Stakes1=stakes1@1.6
#   (Obj=item@height[:triangles[:voxels]][:flags], or @w<width> to scale it by its width; triangles 1500 if not given - a
#    wave shows dozens at once, on the phone too. The game scales them again by their bounds, so these are for the
#    file's sake.)
#   flags (v0.249.0, the Reaper's hands and gravestones), each after a colon, in any order:
#     y<degrees>     the item turned about its upright axis first: TRELLIS stood one hand side on and two back to
#                    front (its preview sheet shows which view is the concept's: the second is y-90, the third y180)
#     o              the crimson laid over the skin as a shell of its own (red_shell): what is cut into a stone is
#                    narrower than a face of its skin
#     r<ratio> f<floor>  what counts as crimson: red above <floor> and above <ratio> times the stronger of green and
#                    blue (3.0 and 0.16 if not given: blood on black iron). The red cut into grey stone is duller and
#                    darker: r1.7:f0.1 (measured by Tools/trellis/red_probe.py, which also says where a blot is)
#     z<share>       nothing crimson under that share of the item's height, a guard: the earth and roots a gravestone
#                    was torn out with are a dark reddish brown here and there, and by r1.7:f0.1 four to ten faces of
#                    the generated mesh there count as crimson (z0.36: the lowest of what is cut into the five
#                    stones is at 0.39). On those five none of them reached the skin: with it and without, the same.
#     t<brightness>  the skin's tone: the saved texture made lighter or darker for the skin's mean brightness (by
#                    area, the crimson left out) to be <brightness>, its concept's. TRELLIS gave five stones of one
#                    grey in the concept skins from 0.13 to 0.21 (t0.245 for the stones, t0.26 for the first hand:
#                    Tools/trellis/tone_probe.py measures both; what counts as crimson is still judged on the
#                    texture as generated)
#     b<x>,<y>,<z>,<radius>  a blot painted over: the red within <radius> of the point (shares of the item's box, as
#                    generated, before any turn) becomes the colour of the skin around it (wipe_red)
#     g<share>       (v0.249.1) its ground line: the object's origin at that share of its height, not at its lowest
#                    point. What is under it goes into the floor - the game reads how much from the model
#                    (ExecutionerShapes.Copy, its 'under'). A gravestone torn out with its earth and roots has to
#                    stand on the stone's own foot: driven in by a guessed 15 % the Reaper's five stood on their
#                    earth, the foot in the air (the user: "Ty nahrobky levituji"). Tools/trellis/foot_probe.py
#                    draws each from the front with a tick every 5 % and a line at the share tried.
#   Obj=@g<share> (no item): the object already in the file, only its ground line moved - seconds, not the minutes
#                    of making it again.
#   its own texture under the ink: Art/Enemy/<Name><Obj>Albedo.png (the level kit picks it by the renderer's name)
import bpy, bmesh, sys, json, math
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


def face_colours(me, px):
    """the texture's colour under the middle of each face, and each face's loops (start, count) and all loops' UVs"""
    H, W = px.shape[:2]; n = len(me.polygons)
    ls = np.empty(n, dtype=np.int64); me.polygons.foreach_get("loop_start", ls)
    lt = np.empty(n, dtype=np.int64); me.polygons.foreach_get("loop_total", lt)
    uv = np.empty(len(me.loops) * 2, dtype=np.float64); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    u = np.add.reduceat(uv[:, 0], ls) / lt; v = np.add.reduceat(uv[:, 1], ls) / lt
    return px[np.clip((v * H).astype(int), 0, H - 1), np.clip((u * W).astype(int), 0, W - 1), :3], ls, lt, uv


def wipe_red(me, px, at, radius):
    """the red within <radius> of <at> (both in shares of the item's box) painted over in <px> with the colour of the
    skin around it: a blot TRELLIS made of a smudge in the concept, on the back of the Reaper's third hand. Returns
    the faces painted."""
    H, W = px.shape[:2]; n = len(me.polygons)
    co = np.empty(len(me.vertices) * 3, dtype=np.float64); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    lo, hi = co.min(axis=0), co.max(axis=0)
    cen = np.empty(n * 3, dtype=np.float64); me.polygons.foreach_get("center", cen)
    d = np.linalg.norm((cen.reshape(-1, 3) - lo) / (hi - lo) - np.array(at), axis=1)
    c, ls, lt, uv = face_colours(me, px)
    reddish = c[:, 0] > 1.3 * np.maximum(c[:, 1], c[:, 2])
    around = (d < radius * 1.6) & ~reddish
    hit = np.nonzero((d < radius) & reddish)[0]
    if not around.any() or not len(hit): return 0
    paint = c[around].mean(axis=0)
    for i in hit:
        pts = uv[ls[i]:ls[i] + lt[i]] * (W, H)
        m = pts.mean(axis=0)
        # (four texels wider: the blot's rim lies under the edges of the faces beside it - two left a red dot)
        pts = m + (pts - m) * (1.0 + 4.0 / np.maximum(np.linalg.norm(pts - m, axis=1, keepdims=True), 1e-6))
        x0, y0 = np.floor(pts.min(axis=0)).astype(int); x1, y1 = np.ceil(pts.max(axis=0)).astype(int)
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, W - 1), min(y1, H - 1)
        if x1 < x0 or y1 < y0: continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        inside = np.zeros(xs.shape, dtype=bool)
        for k in range(1, len(pts) - 1):
            a, b, e = pts[0], pts[k], pts[k + 1]
            den = (b[1] - e[1]) * (a[0] - e[0]) + (e[0] - b[0]) * (a[1] - e[1])
            if abs(den) < 1e-12: continue
            w0 = ((b[1] - e[1]) * (xs - e[0]) + (e[0] - b[0]) * (ys - e[1])) / den
            w1 = ((e[1] - a[1]) * (xs - e[0]) + (a[0] - e[0]) * (ys - e[1])) / den
            inside |= (w0 >= 0) & (w1 >= 0) & (w0 + w1 <= 1)
        px[y0:y1 + 1, x0:x1 + 1, :3][inside] = paint
    return int(len(hit))


def tone_gain(me, px, target):
    """what the texture is to be multiplied by for the skin's mean brightness (by area, the crimson left out) to be
    <target>"""
    c = face_colours(me, px)[0].astype(np.float64)
    area = np.empty(len(me.polygons), dtype=np.float64); me.polygons.foreach_get("area", area)
    w = area * (c[:, 0] < 1.5 * np.maximum(np.maximum(c[:, 1], c[:, 2]), 1e-4))
    mean = float(((c @ np.array([0.299, 0.587, 0.114])) * w).sum() / max(w.sum(), 1e-9))
    return target / max(mean, 1e-4)


def red_faces(me, px, ratio=3.0, floor=0.16):
    """1 for each face whose texture under its middle is crimson (blood, a red point), else 0: red above <floor> and
    above <ratio> times the stronger of green and blue"""
    c = face_colours(me, px)[0]
    return ((c[:, 0] > floor) & (c[:, 0] > ratio * np.maximum(c[:, 1], c[:, 2]))).astype(np.int64)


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


def sample_red(low, tree, red_src, ray=0.0):
    """1 for each face of <low> mostly crimson: seven points over each of its triangles, each as crimson as the generated
    mesh's face nearest it. (Each face by the texture under its middle alone, a large triangle across a blade's bloody
    edge went all ink; found on a finer skin and collapsed after, the iron-capped stakes lost all their red points.)
    With <ray> (a length) each point looks down its face's normal from <ray> above the skin instead and takes the first
    face of the generated mesh it meets within five times that - what is seen there from outside: the face nearest a
    point over a cross cut into a stone or over a skull's eye socket is the grey rim, not the red at the bottom
    (the Reaper's gravestones, v0.249.0). Where the ray meets nothing, the nearest face as before."""
    me = low.data
    w7 = [(1 / 3, 1 / 3, 1 / 3), (2 / 3, 1 / 6, 1 / 6), (1 / 6, 2 / 3, 1 / 6), (1 / 6, 1 / 6, 2 / 3),
          (1 / 6, 5 / 12, 5 / 12), (5 / 12, 1 / 6, 5 / 12), (5 / 12, 5 / 12, 1 / 6)]
    co = [v.co.copy() for v in me.vertices]
    out = np.zeros(len(me.polygons), dtype=np.int64)
    for i, f in enumerate(me.polygons):
        vs = f.vertices; hits = n = 0; nrm = f.normal
        for k in range(1, len(vs) - 1):
            a, b, c = co[vs[0]], co[vs[k]], co[vs[k + 1]]
            for wa, wb, wc in w7:
                p = a * wa + b * wb + c * wc
                h = tree.ray_cast(p + nrm * ray, -nrm, ray * 5.0)[2] if ray > 0.0 else None
                if h is None: h = tree.find_nearest(p)[2]
                n += 1
                if h is not None and red_src[h]: hits += 1
        out[i] = 1 if hits >= 0.4 * n else 0
    return out


def red_shell(low, red, min_faces=4):
    """the crimson faces of <low> (red: 1 per face) as an object of their own, islands under <min_faces> faces left out
    (a stray red texel); None if nothing is left"""
    bm = bmesh.new(); bm.from_mesh(low.data); bm.faces.ensure_lookup_table()
    seen = set(); good = set()
    for f in bm.faces:
        if not red[f.index] or f.index in seen: continue
        stack = [f]; island = []; seen.add(f.index)
        while stack:
            g = stack.pop(); island.append(g.index)
            for e in g.edges:
                for h in e.link_faces:
                    if red[h.index] and h.index not in seen: seen.add(h.index); stack.append(h)
        if len(island) >= min_faces: good.update(island)
    if not good: bm.free(); return None
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in good], context='FACES')
    me = bpy.data.meshes.new("RedShell"); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new("RedShell", me); bpy.context.scene.collection.objects.link(ob)
    return ob


def remesh_lowpoly(src, tris, px, voxels=250, overlay=False, red=(3.0, 0.16), red_above=0.0):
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
    log["mid"] = collapse(tris * (20 if overlay else 10))
    log["islands"], log["specks"] = drop_specks(low)
    sm = src.data
    tree = BVHTree.FromPolygons([v.co for v in sm.vertices], [p.vertices[:] for p in sm.polygons])
    red_src = red_faces(sm, px, *red)
    if red_above > 0.0:
        cz = np.empty(len(sm.polygons) * 3, dtype=np.float64); sm.polygons.foreach_get("center", cz); cz = cz[2::3]
        vz = np.empty(len(sm.vertices) * 3, dtype=np.float64); sm.vertices.foreach_get("co", vz); vz = vz[2::3]
        red_src[cz < vz.min() + red_above * (vz.max() - vz.min())] = 0
    shell = None
    if overlay:
        # (v0.249.0, the Reaper's gravestones) what is cut into a stone - a cross, an hourglass, a skull's eyes - is
        # narrower than a face of the last skin: found there, five faces of a cross were crimson and none of the eyes.
        # Found on a skin twenty times finer instead, and laid over the last one as a shell of its own.
        shell = red_shell(low, sample_red(low, tree, red_src, ray=2.0 * size / voxels))
    collapse(tris)
    slots = sample_red(low, tree, red_src)
    if shell is not None:
        n = sum(len(f.vertices) - 2 for f in shell.data.polygons)
        to = max(40, min(int(n * 0.3), int(tris * 0.2)))
        if n > to:
            dm = shell.modifiers.new("D", 'DECIMATE'); dm.ratio = to / n
            with bpy.context.temp_override(object=shell, active_object=shell):
                bpy.ops.object.modifier_apply(modifier=dm.name)
        # (down onto the last skin and a little off it: collapsed, the skin no longer runs where the finer one did)
        sw = shell.modifiers.new("W", 'SHRINKWRAP'); sw.target = low; sw.wrap_method = 'NEAREST_SURFACEPOINT'
        sw.wrap_mode = 'ABOVE_SURFACE'; sw.offset = size * 0.006
        with bpy.context.temp_override(object=shell, active_object=shell):
            bpy.ops.object.modifier_apply(modifier=sw.name)
        bm = bmesh.new(); bm.from_mesh(low.data); bm.from_mesh(shell.data)
        bm.to_mesh(low.data); bm.free()
        log["shell"] = len(low.data.polygons) - len(slots)
        slots = np.concatenate([slots, np.ones(log["shell"], dtype=np.int64)])
        me = shell.data; bpy.data.objects.remove(shell, do_unlink=True); bpy.data.meshes.remove(me)
    low.data.polygons.foreach_set("material_index", slots)
    transfer_uv(low, src)
    bpy.data.objects.remove(src, do_unlink=True)
    log["seconds"] = round(time.time() - t0, 1)
    print("MADE", json.dumps(log), flush=True)
    return low, log


stats = {}
for i, (obj_name, spec) in enumerate(ITEMS):
    item, rest = spec.split("@")
    if item == "":
        # (v0.249.1) only the ground line of what is there already
        o = bpy.data.objects[obj_name]
        g = float(next(p[1:] for p in rest.split(":") if p.startswith("g")))
        z = np.array([v.co.z for v in o.data.vertices]); at = z.min() + g * (z.max() - z.min())
        o.data.transform(Matrix.Translation((0.0, 0.0, -at)))
        stats[obj_name] = {"ground": g, "under": round(float(at - z.min()), 3), "tall": round(float(z.max() - z.min()), 3)}
        continue
    parts = rest.split(":")
    nums = [p for p in parts[1:] if p.isdigit()]; flags = [p for p in parts[1:] if p and not p.isdigit()]
    size = parts[0]; tris = int(nums[0]) if nums else 1500; voxels = int(nums[1]) if len(nums) > 1 else 250
    by_width = size.startswith("w"); size = float(size.lstrip("w"))
    flag = lambda letter, default: next((f[1:] for f in flags if f[0] == letter and f != "o"), default)
    overlay = "o" in flags; yaw = float(flag("y", "0")); red = (float(flag("r", "3.0")), float(flag("f", "0.16")))
    blots = [[float(x) for x in f[1:].split(",")] for f in flags if f[0] == "b"]
    red_above = float(flag("z", "0")); tone = float(flag("t", "0")); ground = float(flag("g", "0"))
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
    wiped = sum(wipe_red(src.data, px, b[:3], b[3]) for b in blots)
    gain = tone_gain(src.data, px, tone) if tone > 0.0 else 1.0
    if wiped or gain != 1.0:
        out = px.copy(); out[..., :3] = np.clip(out[..., :3] * gain, 0.0, 1.0)
        img.pixels.foreach_set(out.ravel())
    img.filepath_raw = ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\" + NAME + obj_name + "Albedo.png"; img.file_format = 'PNG'; img.save()
    if yaw: src.data.transform(Matrix.Rotation(math.radians(yaw), 4, 'Z'))
    src, made = remesh_lowpoly(src, tris, px, voxels, overlay=overlay, red=red, red_above=red_above)
    if blots: made["wiped"] = wiped
    if tone > 0.0: made["gain"] = round(gain, 2)
    if ground > 0.0: made["ground"] = ground
    p = np.array([v.co for v in src.data.vertices])
    lo, hi = p.min(axis=0), p.max(axis=0)
    k = size / ((hi[0] - lo[0]) if by_width else (hi[2] - lo[2]))
    foot = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2] + ground * (hi[2] - lo[2])])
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
    stats[obj_name] = {"item": item, "flags": flags, "tris": sum(len(f.vertices) - 2 for f in src.data.polygons),
                       "size": [round(float(x), 3) for x in (hi - lo) * k], "crimson": int(slots.sum()), **made}

# (all his wave models in one row beside him, by name, whichever run made them: made in two runs, the Reaper's
# gravestones stood in his hands)
bpy.context.view_layer.update()
row = sorted((o for o in bpy.data.objects if o.type == 'MESH' and o.parent == rig and o.location.x > 2.0), key=lambda o: o.name)
for k, o in enumerate(row): o.location = (2.4 + 1.3 * k, 0.0, 0.0)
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
