# The small creatures that the game moves as rigid parts, not by bones (the crow and the ash moth flap two wings about
# the body's length, the root crawler wiggles nine roots radiating from its knot, the lantern wisp swings and its flame
# breathes): their AI base meshes (TRELLIS.2, ArtSource/ai/<name>_v1.glb) cut into the same parts, each at the old part's
# pivot and in its rest pose, so every move of the game works on them unchanged.
#   blender -b --python ArtSource/ai_parts.py -- crow|moth|crawler|wisp
# Frames: Blender, z up; the parts' pivots are their object origins (exported baked: Unity +y up, the bestiary faces +x).
import bpy, bmesh, sys, math, json
import numpy as np
from mathutils import Vector, Matrix

ROOT = r"C:\Dev\CrimsonVeil"
KIND = sys.argv[sys.argv.index("--") + 1]
CFG = {
    # flyers: the generated sheet shows the bird / moth from below, head up, wings spread to the sides
    "crow": dict(blend="Crow.blend", glb="crow_v1.glb", fbx="Crow", tris=5000, mode="wings", length=0.87),
    "moth": dict(blend="AshMoth.blend", glb="moth_v1.glb", fbx="AshMoth", tris=20000, mode="wings", length=0.69),
    "crawler": dict(blend="RootCrawler.blend", glb="rootcrawler_v1.glb", fbx="RootCrawler", tris=20000, mode="radial", radius=0.95),
    "wisp": dict(blend="LanternWisp.blend", glb="wisp_v1.glb", fbx="LanternWisp", tris=8000, mode="wisp", height=1.41),
}[KIND]

bpy.ops.wm.open_mainfile(filepath=ROOT + "\\ArtSource\\" + CFG["blend"])
old = {o.name: o for o in bpy.data.objects if o.type == 'MESH'}
origin = {n: o.matrix_world.translation.copy() for n, o in old.items()}

# ---- import, weld, decimate
before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=ROOT + "\\ArtSource\\ai\\" + CFG["glb"])
imp = [o for o in bpy.data.objects if o not in before]
src = [o for o in imp if o.type == 'MESH'][0]
bpy.context.view_layer.update()
src.data.transform(src.matrix_world); src.matrix_world = Matrix.Identity(4); src.parent = None
for o in imp:
    if o is not src: bpy.data.objects.remove(o, do_unlink=True)
bm = bmesh.new(); bm.from_mesh(src.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(src.data); bm.free()
# (thin feathers and rags do not collapse below a point: then vertices nearer than a growing distance are welded -
# a vertex clustering - and the collapse runs again)
size = max(Vector(src.dimensions))
for k in range(8):
    tris = sum(len(p.vertices) - 2 for p in src.data.polygons)
    if tris <= CFG["tris"] * 1.05: break
    if k >= 2:
        bm = bmesh.new(); bm.from_mesh(src.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=size * 0.002 * (k - 1))
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=size * 1e-4)
        bm.to_mesh(src.data); bm.free()
        tris = sum(len(p.vertices) - 2 for p in src.data.polygons)
        if tris <= CFG["tris"] * 1.05: break
    dm = src.modifiers.new("Dec", 'DECIMATE'); dm.ratio = min(1.0, CFG["tris"] / tris)
    with bpy.context.temp_override(object=src, active_object=src):
        bpy.ops.object.modifier_apply(modifier=dm.name)

img = next(n.image for n in src.data.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE' and n.image is not None)
W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
img.filepath_raw = ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\" + CFG["fbx"] + "Albedo.png"; img.file_format = 'PNG'; img.save()
uvl = src.data.uv_layers.active.data
def rgb(f):
    u = sum(uvl[l].uv.x for l in f.loop_indices) / f.loop_total; v = sum(uvl[l].uv.y for l in f.loop_indices) / f.loop_total
    return px[min(H - 1, max(0, int(v * H))), min(W - 1, max(0, int(u * W)))][:3]
red = np.array([(lambda c: c[0] > 0.16 and c[0] > 3.0 * max(c[1], c[2]))(rgb(f)) for f in src.data.polygons])

co = np.array([v.co for v in src.data.vertices])
fv = [list(f.vertices) for f in src.data.polygons]
fc = np.array([f.center for f in src.data.polygons])
part_of_face = np.full(len(fv), "", dtype=object)
xf = {}                                   # per part: a 4x4 applied to its faces' vertices (to the old frame)

def to_old_frame_flyer(p):
    # generated (x side, y depth - belly towards -y, z head) -> old (x head, y side, z up)
    return np.stack([p[..., 2], p[..., 0], p[..., 1]], axis=-1)

stats = {}
if CFG["mode"] == "wings":
    c2 = to_old_frame_flyer(co)
    s = CFG["length"] / (c2[:, 0].max() - c2[:, 0].min())
    c2 *= s
    body0 = np.abs(c2[:, 1]) < 0.06 * (c2[:, 0].max() - c2[:, 0].min()) / CFG["length"] * CFG["length"] * 1.6
    centre = np.array([(c2[:, 0].max() + c2[:, 0].min()) / 2, np.median(c2[body0, 1]), np.median(c2[body0, 2])])
    c2 -= centre
    ob = old["Body"]; obw = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    halfw = max(abs(min(w.y for w in obw)), abs(max(w.y for w in obw))) * 0.9       # the old body's half width
    for i, f in enumerate(fv):
        y = c2[f, 1].mean()
        part_of_face[i] = "WingL" if y > halfw else "WingR" if y < -halfw else "Body"
    for n, sgn in (("WingL", 1.0), ("WingR", -1.0)):
        o = origin[n]
        # the wing turns up about the body's length (the old wings rest raised; the game beats them down from there)
        R = Matrix.Rotation(math.radians(90 * sgn), 4, 'X')
        hinge = Vector((o.x, sgn * halfw, o.z))
        xf[n] = Matrix.Translation(o) @ R @ Matrix.Translation(-hinge)
    xf["Body"] = Matrix.Identity(4)
    base = c2
    stats["scale"] = round(float(s), 4)
elif CFG["mode"] == "radial":
    c2 = co.copy()
    centre = np.median(c2, axis=0)
    d = np.linalg.norm(c2[:, :2] - centre[:2], axis=1)
    s = CFG["radius"] / np.percentile(d, 99.5)
    c2 = (c2 - centre) * s
    d = np.linalg.norm(c2[:, :2], axis=1)
    body_r = np.percentile(d, 35)
    # legs: what lies beyond the body, sorted by the direction it leaves the body in (the generated legs splay round it)
    ang = np.degrees(np.arctan2(c2[:, 1], c2[:, 0])) % 360
    leg_faces = [i for i, f in enumerate(fv) if d[f].mean() > body_r * 1.25]
    hist, edges = np.histogram([ang[fv[i]].mean() for i in leg_faces], bins=72, range=(0, 360))
    # the legs: angle sectors split at the emptiest directions
    cuts = []
    sm = np.convolve(np.r_[hist[-3:], hist, hist[:3]], np.ones(5) / 5, mode='same')[3:-3]
    for k in range(72):
        if sm[k] <= sm[k - 1] and sm[k] <= sm[(k + 1) % 72] and sm[k] < 0.35 * sm.max(): cuts.append(k * 5 + 2.5)
    merged = []
    for c_ in cuts:
        if not merged or c_ - merged[-1] > 20: merged.append(c_)
    sectors = list(zip(merged, merged[1:] + [merged[0] + 360])) if len(merged) > 1 else [(0, 360)]
    legs = []
    for a0, a1 in sectors:
        idx = [i for i in leg_faces if a0 <= (ang[fv[i]].mean() if ang[fv[i]].mean() >= merged[0] else ang[fv[i]].mean() + 360) < a1]
        if len(idx) > 30: legs.append(idx)
    legs.sort(key=len, reverse=True)
    stats["legs"] = [len(l) for l in legs]
    for i in range(len(fv)): part_of_face[i] = "Knot"
    roots = sorted([n for n in old if n.startswith("Root")], key=lambda n: int(n[4:]))
    # every root gets a leg (round again when there are fewer legs than roots), turned to point up (+z) like the old
    # roots: the game turns each to its own direction round the knot
    extra = []
    for k, n in enumerate(roots):
        leg = legs[k % len(legs)]
        tipdir = c2[[v for i in leg for v in fv[i]]].mean(axis=0); tipdir[2] = 0; tipdir /= max(np.linalg.norm(tipdir), 1e-6)
        R = Vector(tipdir).rotation_difference(Vector((0, 0, 1))).to_matrix().to_4x4()
        xf[n] = Matrix.Translation(origin[n]) @ R
        if k < len(legs):
            for i in leg: part_of_face[i] = n
        else:
            extra.append((n, leg))
    xf["Knot"] = Matrix.Identity(4)
    base = c2
    stats["scale"] = round(float(s), 4)
else:   # wisp
    c2 = co.copy()
    s = CFG["height"] / (c2[:, 2].max() - c2[:, 2].min()); c2 *= s
    flame = [i for i in range(len(fv)) if red[i]]
    stats["flame_faces"] = len(flame)
    fc_ = c2[[v for i in flame for v in fv[i]]].mean(axis=0) if flame else np.array([0, 0, 0.0])
    c2 -= fc_
    lowz = c2[:, 2].min() + 0.38 * (c2[:, 2].max() - c2[:, 2].min())
    for i, f in enumerate(fv):
        part_of_face[i] = "Flame" if red[i] else ("Wisps" if c2[f, 2].mean() < lowz else "Lantern")
    xf = {n: Matrix.Identity(4) for n in ("Flame", "Lantern", "Wisps")}
    base = c2
    stats["scale"] = round(float(s), 4)

# ---- the parts as new objects at the old pivots (vertices stored relative to the pivot), materials Ink / Crimson
uv_src = src.data.uv_layers.active.data
def make(name, faces, M):
    if not faces: return None
    used = sorted({v for i in faces for v in fv[i]}); remap = {v: k for k, v in enumerate(used)}
    piv = origin[name]
    verts = [(M @ Vector(base[v])) - piv for v in used]
    if CFG["mode"] == "radial" and name.startswith("Root"):
        # a root starts at the knot's surface and, turned to its sides by the game (up to Spread + Wiggle = 84 degrees),
        # never reaches 0.25 m towards the stone it crawls on: narrowed across where it would (the generated legs splay)
        z0 = min(v.z for v in verts)
        for v in verts: v.z += 0.08 - z0
        L = math.radians(84.0)
        f = 1.0
        for v in verts:
            if abs(v.x) > 1e-4: f = min(f, (0.22 + v.z * math.cos(L)) / (abs(v.x) * math.sin(L)))
        for v in verts: v.x *= max(0.05, f)
    verts = [tuple(v) for v in verts]
    me = bpy.data.meshes.new(name + "AI"); me.from_pydata(verts, [], [[remap[v] for v in fv[i]] for i in faces])
    uvn = me.uv_layers.new(name="UVMap")
    li = 0
    for i in faces:
        f = src.data.polygons[i]
        for l in f.loop_indices: uvn.data[li].uv = uv_src[l].uv; li += 1
    for mn in ("Ink", "Crimson"):
        me.materials.append(bpy.data.materials.get(mn) or bpy.data.materials.new(mn))
    me.polygons.foreach_set("material_index", [1 if red[i] else 0 for i in faces])
    o = bpy.data.objects.new(name + "_new", me); bpy.context.scene.collection.objects.link(o)
    o.location = piv
    return o

parts = sorted({p for p in part_of_face if p})
if CFG["mode"] == "wisp" and "Flame" not in parts:
    # the generated lantern has no flame of its own colour: the game breathes the "Flame" part - a small crimson flame is
    # made inside the lantern (its box: the generated vertices at the lantern's side, middle height)
    xs = base[:, 0]; zs = base[:, 2]
    side = -1.0 if np.mean(xs < np.percentile(xs, 15)) else 1.0
    lam = base[(xs * side > np.percentile(xs * side, 88)) & (zs > np.percentile(zs, 30)) & (zs < np.percentile(zs, 75))]
    lc = lam.mean(axis=0); lsz = np.ptp(lam, axis=0)
    base = base - lc                                       # the flame at the origin, as the old one
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=1.0, location=(0, 0, 0))
    fl = bpy.context.object; fl.name = "Flame_new"
    r_ = float(min(lsz[0], lsz[1])) * 0.22
    fl.data.transform(Matrix.Diagonal((r_, r_, r_ * 1.9, 1.0)))
    fl.data.materials.append(bpy.data.materials.get("Crimson") or bpy.data.materials.new("Crimson"))
    fl.data.materials.append(bpy.data.materials.get("Crimson"))
    fl.location = origin["Flame"]
    stats["flame_made"] = round(r_, 3)
new = {}
if CFG["mode"] == "wisp" and "Flame" not in parts: new["Flame"] = bpy.data.objects["Flame_new"]
for n in parts:
    new[n] = make(n, [i for i in range(len(fv)) if part_of_face[i] == n], xf[n])
if CFG["mode"] == "radial":
    for n, leg in extra: new[n] = make(n, leg, xf[n])
stats["parts"] = {n: (len(o.data.polygons) if o else 0) for n, o in new.items()}
for n in [n for n in old if n not in new]:
    stats.setdefault("missing", []).append(n)

# ---- swap in, export as the old parts
for n, o in old.items():
    o.name = n + "Old"; o.hide_set(True); o.hide_render = True
for n, o in new.items():
    if o: o.name = n; o.data.name = n
bpy.data.objects.remove(src, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=ROOT + "\\ArtSource\\" + CFG["fbx"] + "AI.blend")
sel = [o for o in new.values() if o]
for o in bpy.context.scene.objects: o.select_set(o in sel)
with bpy.context.temp_override(active_object=sel[0], selected_objects=sel):
    bpy.ops.export_scene.fbx(filepath=ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\" + CFG["fbx"] + ".fbx", use_selection=True,
                             object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                             bake_space_transform=True, mesh_smooth_type='FACE', path_mode='STRIP')
print("RESULT", json.dumps(stats))
