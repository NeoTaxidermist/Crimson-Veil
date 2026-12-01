# Puts the AI base mesh of the Reaper (ArtSource/ai/reaper_v1.glb, TRELLIS.2 from ArtSource/ref/reaper_turnaround.png)
# on his existing rig (Reaper.blend, ReaperRig: 65 bones the game poses by name, the robe's tatters on SpringBones)
# without changing the rig's rest pose - as ArtSource/hero_ai_fit.py did for the hero:
#   1. the mesh is scaled to the old Reaper's height (hem to the top of the cowl) and centred on him;
#   2. the rig is POSED into the mesh's pose: its arms hang out to the sides; the bare bone of the forearm and the hand
#      (pale in the generated texture) is found per side and the arm's bones are turned onto it;
#   3. the old body (robe and bones, deformed into the same pose) hands its bone weights to the new mesh;
#   4. every vertex is taken back through its own weighted bone matrices (inverse skinning): in the rig's rest pose the new
#      mesh stands as the old one did, and every move of the game works on it unchanged.
#   blender -b --python ArtSource/reaper_ai_fit.py
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix

ROOT = r"C:\Dev\CrimsonVeil"
GLB = ROOT + r"\ArtSource\ai\reaper_v1.glb"
TRIS = 100000          # a boss's budget (the hero has 150k)

bpy.ops.wm.open_mainfile(filepath=ROOT + r"\ArtSource\Reaper.blend")
rig = bpy.data.objects["ReaperRig"]
old_robe = bpy.data.objects["Reaper"]
old_bones = bpy.data.objects["ReaperBones"]
scythe = bpy.data.objects["Scythe"]

def bounds(objs):
    ws = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return Vector([min(w[i] for w in ws) for i in range(3)]), Vector([max(w[i] for w in ws) for i in range(3)])
omin, omax = bounds([old_robe, old_bones])

# ---- 1. import, weld, scale to his height, centre on him
before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=GLB)
imported = [o for o in bpy.data.objects if o not in before]
new = [o for o in imported if o.type == 'MESH'][0]
bpy.context.view_layer.update()
mw = new.matrix_world.copy()
for o in imported:
    if o is not new: bpy.data.objects.remove(o, do_unlink=True)
new.parent = None
new.data.transform(mw)
new.matrix_world = Matrix.Identity(4)
bm = bmesh.new(); bm.from_mesh(new.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
bm.to_mesh(new.data); bm.free()
co = np.array([v.co for v in new.data.vertices])
s = (omax.z - omin.z) / (co[:, 2].max() - co[:, 2].min())
new.data.transform(Matrix.Scale(s, 4))
co = np.array([v.co for v in new.data.vertices])
# (centred across on the body's middle - the cowl and the robe - the depth on the old body's)

dx = -float(np.median(co[:, 0]))
dy = float((omin.y + omax.y) / 2 - (co[:, 1].min() + co[:, 1].max()) / 2)
new.data.transform(Matrix.Translation((dx, dy, float(omin.z - co[:, 2].min()))))
new.name = new.data.name = "ReaperAI"

tris = sum(len(p.vertices) - 2 for p in new.data.polygons)
if tris > TRIS:
    dm = new.modifiers.new("Dec", 'DECIMATE'); dm.ratio = TRIS / tris
    with bpy.context.temp_override(object=new, active_object=new):
        bpy.ops.object.modifier_apply(modifier=dm.name)

# ---- the generated texture: per-face colour (pale bone, crimson lining, glowing eyes)
img = None
for n in new.data.materials[0].node_tree.nodes:
    if n.type == 'TEX_IMAGE' and n.image is not None:
        img = n.image; break
W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
img.filepath_raw = ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\ReaperAlbedo.png"; img.file_format = 'PNG'; img.save()
uv = new.data.uv_layers.active.data

def face_rgb(f, uv=None):
    uv = uv or new.data.uv_layers.active.data
    u = sum(uv[li].uv.x for li in f.loop_indices) / f.loop_total; v = sum(uv[li].uv.y for li in f.loop_indices) / f.loop_total
    return px[min(H - 1, max(0, int(v * H))), min(W - 1, max(0, int(u * W)))][:3]

pale_v = np.zeros(len(new.data.vertices), bool)
face_col = []
for f in new.data.polygons:
    r, g, b = face_rgb(f)
    face_col.append((r, g, b))
    if r > 0.32 and g > 0.28 and b > 0.22 and max(r, g, b) - min(r, g, b) < 0.18:
        for i in f.vertices: pale_v[i] = True

# ---- 2. the arms: the bare bone out at each side (pale, beyond the robe's middle, under the shoulders)
co = np.array([v.co for v in new.data.vertices])
shoulder = {s_: rig.matrix_world @ rig.data.bones[f"UpperArm.{s_}"].head_local for s_ in ("L", "R")}
JOINTS = {}
for side, sgn in (("L", 1.0), ("R", -1.0)):
    sel = pale_v & (co[:, 0] * sgn > 0.32) & (co[:, 2] < shoulder[side].z - 0.1) & (co[:, 2] > omin.z + 0.4)
    pts = co[sel]
    if len(pts) < 50:
        raise Exception(f"no bare arm found on side {side}: {len(pts)} pale points")
    # its axis (the main direction of the pale points), its ends along it: the sleeve's mouth (elbow) and the fingertips
    c = pts.mean(axis=0); u_, s_, vt = np.linalg.svd(pts - c); axis = vt[0]
    if axis[2] > 0: axis = -axis                          # pointing down, to the fingers
    t = (pts - c) @ axis
    tip = Vector(c + axis * np.percentile(t, 99))
    # the whole arm is bare bone (from under the cowl to the claws): the elbow is where it bends - the pale points
    # furthest from the straight line shoulder-fingertips, in the middle of the arm; the wrist 70 % down the line
    sh = np.array(shoulder[side]); d = np.array(tip) - sh; L = np.linalg.norm(d); d /= L
    along = (pts - sh) @ d
    off = np.linalg.norm((pts - sh) - np.outer(along, d), axis=1)
    mid = (along > 0.3 * L) & (along < 0.6 * L)
    if mid.sum() > 20:
        far = off[mid] >= np.percentile(off[mid], 90)
        elbow = Vector(pts[mid][far].mean(axis=0))
    else:
        elbow = Vector(sh + d * 0.45 * L)
    wrist = Vector(sh + d * 0.72 * L)
    wrist += (elbow - Vector(sh + d * 0.45 * L)) * 0.3      # a little of the bend carries into the forearm
    JOINTS[side] = {"shoulder": shoulder[side], "elbow": elbow, "wrist": wrist, "tip": tip}

def aim(bone, direction):
    pb = rig.pose.bones[bone]
    bpy.context.view_layer.update()
    head = pb.head.copy()
    rest = pb.bone.matrix_local.copy()
    rest_dir = (pb.bone.tail_local - pb.bone.head_local).normalized()
    q = rest_dir.rotation_difference(Vector(direction).normalized())
    pb.matrix = Matrix.Translation(head) @ (q.to_matrix().to_4x4() @ Matrix(rest.to_3x3()).to_4x4())
    bpy.context.view_layer.update()

rwi = rig.matrix_world.inverted()
for side in ("L", "R"):
    J = {k: rwi @ v for k, v in JOINTS[side].items()}
    aim(f"UpperArm.{side}", J["elbow"] - J["shoulder"])
    aim(f"LowerArm.{side}", J["wrist"] - J["elbow"])
    aim(f"Hand.{side}", J["tip"] - J["wrist"])
bpy.context.view_layer.update()

# ---- 3. bone weights from the old body (robe and bones as one) in the same pose
dg = bpy.context.evaluated_depsgraph_get()
groups = []
for o in (old_robe, old_bones):
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    me.transform(o.matrix_world)
    ob = bpy.data.objects.new("tmp", me)
    bpy.context.scene.collection.objects.link(ob)
    for g in o.vertex_groups: ob.vertex_groups.new(name=g.name)
    for v in o.data.vertices:
        for ge in v.groups: ob.vertex_groups[ge.group].add([v.index], ge.weight, 'REPLACE')
    groups.append(ob)
with bpy.context.temp_override(active_object=groups[0], selected_editable_objects=groups, selected_objects=groups, object=groups[0]):
    bpy.ops.object.join()
posed_old = groups[0]
for g in posed_old.vertex_groups: new.vertex_groups.new(name=g.name)
dt = new.modifiers.new("WT", 'DATA_TRANSFER')
dt.object = posed_old; dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}
dt.vert_mapping = 'POLYINTERP_NEAREST'; dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
with bpy.context.temp_override(object=new, active_object=new):
    bpy.ops.object.modifier_apply(modifier=dt.name)
bpy.data.objects.remove(posed_old, do_unlink=True)

# ---- 3b. the bare forearm and hand belong to the arm alone: weighted afresh along the measured bone (the robe beside
# the hanging hand must not follow the hand, nor the hand the robe)
names = [g.name for g in new.vertex_groups]
segs = {pb.name: (pb.head.copy(), pb.tail.copy()) for pb in rig.pose.bones}

def seg_dist(p, a, b):
    ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (a + ab * t - p).length

arm_fixed = 0
# The arm is chosen by the mesh, not by colour alone: the texture's joints and shadows on the bone are dark, and those
# vertices left to the robe pulled the moving arm into a fan of strands. Seeds are the pale points by the measured bone;
# the arm grows from them along the mesh's edges to everything as near the bone. The claws go with the hand as one:
# the generated fingers don't lie along the rig's finger bones (curled for the grip they streaked).
ed = np.empty(len(new.data.edges) * 2, np.int32); new.data.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
adj = [[] for _ in new.data.vertices]
for a, b in ed.tolist(): adj[a].append(b); adj[b].append(a)
arm_v = np.zeros(len(new.data.vertices), bool)
for side in ("L", "R"):
    J = {k: rwi @ v for k, v in JOINTS[side].items()}
    def chain(p):
        du = seg_dist(p, J["shoulder"], J["elbow"]) if p.z < J["shoulder"].z - 0.12 else 9.0
        return du, seg_dist(p, J["elbow"], J["wrist"]), seg_dist(p, J["wrist"], J["tip"]) * 0.8
    near = {}
    stack = []
    for v in new.data.vertices:
        if pale_v[v.index]:
            d = chain(rwi @ v.co)
            if min(d) <= 0.09: near[v.index] = d; stack.append(v.index)
    while stack:
        i = stack.pop()
        for j in adj[i]:
            if j in near: continue
            d = chain(rwi @ new.data.vertices[j].co)
            if min(d) <= 0.12: near[j] = d; stack.append(j)
    for i, (du, dl, dh) in near.items():
        for ge in list(new.data.vertices[i].groups): new.vertex_groups[ge.group].remove([i])
        bone = f"UpperArm.{side}" if du < min(dl, dh) else f"LowerArm.{side}" if dl < dh else f"Hand.{side}"
        new.vertex_groups[bone].add([i], 1.0, 'REPLACE')
        arm_v[i] = True
        arm_fixed += 1

# ---- 3b2. where the generated arm grew into the robe (the hanging hand fused with the cloth at the hip) the faces
# joining the two stretched into a pale fan as soon as the arm moved: they are cut (as on the hero between finger and
# skirt); at the shoulder, where the arm comes out of the cowl, the seam stays
sh_z = min((rwi @ JOINTS[s_]["shoulder"]).z for s_ in ("L", "R")) - 0.25
bm = bmesh.new(); bm.from_mesh(new.data); bm.faces.ensure_lookup_table()
cut = [f for f in bm.faces if len({bool(arm_v[v.index]) for v in f.verts}) == 2 and min(v.co.z for v in f.verts) < sh_z]
bridges = len(cut)
bmesh.ops.delete(bm, geom=cut, context='FACES_ONLY')
bm.to_mesh(new.data); bm.free()


# ---- 3c. the robe beside the bare arms is not a sleeve (the old model's robe was): the forearm and hand bones let go of
# all cloth (in the game the hands reach out and stretched the robe into a fan), the upper arm keeps only the cloth on
# the shoulder, at most half of it; what they let go goes to the trunk bone nearest
trunk = ("Hips", "Spine", "Chest", "Neck")
robe_freed = 0
for v in new.data.vertices:
    p = rwi @ v.co
    if arm_v[v.index]:
        continue                                    # the bare arm's own, weighted above
    freed = 0.0
    for ge in list(v.groups):
        n = names[ge.group]
        if n.startswith(("LowerArm", "Hand", "Finger", "Thumb")):
            freed += ge.weight; new.vertex_groups[n].remove([v.index])
        elif n.startswith("UpperArm"):
            side = n[-1]
            near = seg_dist(p, rwi @ JOINTS[side]["shoulder"], rwi @ JOINTS[side]["elbow"]) < 0.15 and p.z > (rwi @ JOINTS[side]["elbow"]).z
            keep = min(ge.weight, 0.5) if near else 0.0
            freed += ge.weight - keep
            if keep > 0: new.vertex_groups[n].add([v.index], keep, 'REPLACE')
            else: new.vertex_groups[n].remove([v.index])
    if freed > 1e-4:
        best = min(trunk, key=lambda n: seg_dist(p, *segs[n]))
        g = new.vertex_groups[best]
        try: w0 = g.weight(v.index)
        except RuntimeError: w0 = 0.0
        g.add([v.index], w0 + freed, 'REPLACE')
        robe_freed += 1

# ---- 4. inverse skinning: back into the rig's rest pose
skin = {n: rig.pose.bones[n].matrix @ rig.pose.bones[n].bone.matrix_local.inverted() for n in names if n in rig.pose.bones}
rw = rig.matrix_world
unweighted = 0
for v in new.data.vertices:
    acc = Matrix(((0, 0, 0, 0),) * 4); tot = 0.0
    for ge in v.groups:
        n = names[ge.group]
        if ge.weight > 0 and n in skin:
            acc += skin[n] * ge.weight; tot += ge.weight
    if tot <= 1e-6:
        unweighted += 1; continue
    v.co = rw @ ((acc * (1.0 / tot)).inverted() @ (rwi @ v.co))
for pb in rig.pose.bones: pb.matrix_basis = Matrix.Identity(4)
bpy.context.view_layer.update()

# ---- tidy: tiny loose islands go
bm = bmesh.new(); bm.from_mesh(new.data); bm.verts.ensure_lookup_table()
seen = set(); loose = []
for v0 in bm.verts:
    if v0.index in seen: continue
    comp = []; stack = [v0]; seen.add(v0.index)
    while stack:
        v = stack.pop(); comp.append(v)
        for e in v.link_edges:
            o = e.other_vert(v)
            if o.index not in seen: seen.add(o.index); stack.append(o)
    if len(comp) < 40: loose.extend(comp)
bmesh.ops.delete(bm, geom=loose, context='VERTS')
bm.to_mesh(new.data); bm.free()

# ---- material slots as the old Reaper (the level kit maps them by name): 0 ink (the generated texture under it shows
# the bone, the rope, the hourglass), 1 crimson (the lining), 2 eyes (the coals in the sockets glow)
cz = omax.z
slot = []
for f in new.data.polygons:
    r, g, b = face_rgb(f)
    c = f.center
    if r > 0.16 and r > 3.0 * max(g, b):
        slot.append(2 if (c.z > cz - 0.75 and abs(c.x) < 0.2 and r > 0.45) else 1)
    else:
        slot.append(0)
# (the texture's dark cloth has reddish speckle: a crimson face stays crimson only among crimson neighbours - the lining
# is a whole area, the speckle single faces that spotted the cowl red in the game)
bm = bmesh.new(); bm.from_mesh(new.data); bm.faces.ensure_lookup_table()
for _ in range(3):
    nxt = list(slot)
    for f in bm.faces:
        if slot[f.index] == 0: continue
        nb = {o.index for e in f.edges for o in e.link_faces if o.index != f.index}
        if nb and sum(1 for i in nb if slot[i] != 0) < 0.6 * len(nb): nxt[f.index] = 0
    slot = nxt
bm.free()
new.data.materials.clear()
for nm in ("ReaperInk", "ReaperCrimson", "ReaperEyes"):
    new.data.materials.append(bpy.data.materials.get(nm) or bpy.data.materials.new(nm))
new.data.polygons.foreach_set("material_index", slot)
counts = [slot.count(i) for i in range(3)]
bm = bmesh.new(); bm.from_mesh(new.data)
bm.faces.sort(key=lambda f: f.material_index); bm.faces.index_update()
bm.to_mesh(new.data); bm.free()

# ---- bind in place of the old body
for o, nm in ((old_robe, "ReaperOld"), (old_bones, "ReaperBonesOld")):
    o.hide_set(True); o.hide_render = True; o.name = nm; o.data.name = nm
new.parent = rig
new.modifiers.new("Armature", 'ARMATURE').object = rig
new.name = new.data.name = "Reaper"
bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\ReaperAI.blend")

if globals().get("EXPORT", True):
    sel = [rig, new, scythe]
    for o in bpy.context.scene.objects: o.select_set(o in sel)
    win = bpy.context.window_manager.windows[0] if bpy.context.window_manager.windows else None
    ctx = dict(active_object=rig, selected_objects=sel)
    if win: ctx.update(window=win, screen=win.screen)
    with bpy.context.temp_override(**ctx):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\Reaper.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True, path_mode='STRIP')
result = {"tris": sum(len(p.vertices) - 2 for p in new.data.polygons), "verts": len(new.data.vertices), "unweighted": unweighted,
          "scale": round(float(s), 4), "arm_verts": arm_fixed, "robe_freed": robe_freed, "bridges": bridges, "loose": len(loose), "slots_ink_crimson_eyes": counts,
          "joints": {sd: {k: [round(x, 3) for x in v] for k, v in J_.items()} for sd, J_ in JOINTS.items()}}
print("RESULT", result)
