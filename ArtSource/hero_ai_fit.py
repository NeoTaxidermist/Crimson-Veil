# Puts the AI base mesh of the hero (ArtSource/ai/hero_v1.glb, TRELLIS.2 from ArtSource/ref/hero_turnaround.png) on the
# existing rig (Hero.blend, HeroRig: 237 bones the game poses by name) without changing the rig's rest pose:
#   1. the mesh is scaled to the hero's height and stood on the ground;
#   2. the rig is POSED into the mesh's A-pose (each limb bone turned onto the mesh's limb, joints measured on
#      orthographic renders: see JOINTS);
#   3. the old body, deformed into the same pose, hands its bone weights to the new mesh (nearest surface);
#   4. every vertex is taken back through its own weighted bone matrices (inverse skinning), so in the rig's rest
#      pose the new mesh stands as the old one did and every animation of the game works on it unchanged.
#   exec(open(r"C:\Dev\CrimsonVeil\ArtSource\hero_ai_fit.py").read())
import bpy, bmesh, math
import numpy as np
from mathutils import Vector, Matrix

ROOT = r"C:\Dev\CrimsonVeil"
GLB = ROOT + r"\ArtSource\ai\hero_v1.glb"
HEIGHT = 1.88          # top of the hair, as the old hero (1.90)
LOD0_TRIS = 150000     # Ultra; lower levels are decimated from this in Unity/export
# Joints of the new mesh in its A-pose (rig space: x = his left, z up), measured on front/side renders.
JOINTS = {
    "L": {"shoulder": (0.22, 0.0, 1.48), "elbow": (0.35, 0.03, 1.21), "wrist": (0.412, 0.0, 1.02), "tip": (0.432, -0.03, 0.866),
          "hip": (0.09, 0.0, 0.95), "knee": (0.175, -0.03, 0.52), "ankle": (0.21, 0.02, 0.11)},
}
JOINTS["R"] = {k: (-x, y, z) for k, (x, y, z) in JOINTS["L"].items()}
# the mesh is not mirror-symmetric: his right arm hangs closer to the body (measured separately)
JOINTS["R"].update({"shoulder": (-0.21, 0.0, 1.47), "elbow": (-0.306, 0.03, 1.22), "wrist": (-0.37, 0.0, 1.04), "tip": (-0.39, -0.03, 0.88)})

bpy.ops.wm.open_mainfile(filepath=ROOT + r"\ArtSource\Hero.blend")
rig = bpy.data.objects["HeroRig"]
old = bpy.data.objects["Hero"]

# ---- 1. import, scale, stand on the ground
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
co = np.array([v.co for v in new.data.vertices])
s = HEIGHT / (co[:, 2].max() - co[:, 2].min())
new.data.transform(Matrix.Scale(s, 4))
co = np.array([v.co for v in new.data.vertices])
hips = co[np.abs(co[:, 2] - 0.95) < 0.02]
new.data.transform(Matrix.Translation((-float(hips[:, 0].mean()), 0, -float(co[:, 2].min()))))
new.name = new.data.name = "HeroAI"
# the generated mesh is split along every texture seam: weld it (UVs live per face corner, so the texture stays), else
# every texture island counts as a separate piece of surface
bm = bmesh.new(); bm.from_mesh(new.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
bm.to_mesh(new.data); bm.free()

# ---- decimate to the Ultra budget
tris = sum(len(p.vertices) - 2 for p in new.data.polygons)
if tris > LOD0_TRIS:
    dm = new.modifiers.new("Dec", 'DECIMATE'); dm.ratio = LOD0_TRIS / tris
    bpy.context.view_layer.objects.active = new
    with bpy.context.temp_override(object=new, active_object=new):
        bpy.ops.object.modifier_apply(modifier=dm.name)

# ---- 2. pose the rig into the mesh's A-pose
def aim(bone, target_head_to_tail_dir):
    pb = rig.pose.bones[bone]
    bpy.context.view_layer.update()
    head = pb.head.copy()                         # posed head (parents already aimed)
    rest = pb.bone.matrix_local.copy()
    rest_dir = (pb.bone.tail_local - pb.bone.head_local).normalized()
    q = rest_dir.rotation_difference(Vector(target_head_to_tail_dir).normalized())
    rot = q.to_matrix().to_4x4() @ Matrix(rest.to_3x3()).to_4x4()
    pb.matrix = Matrix.Translation(head) @ rot
    bpy.context.view_layer.update()

for side in ("L", "R"):
    J = {k: Vector(v) for k, v in JOINTS[side].items()}
    aim(f"UpperArm.{side}", J["elbow"] - J["shoulder"])
    aim(f"LowerArm.{side}", J["wrist"] - J["elbow"])
    aim(f"Hand.{side}", J["tip"] - J["wrist"])
    aim(f"UpperLeg.{side}", J["knee"] - J["hip"])
    aim(f"LowerLeg.{side}", J["ankle"] - J["knee"])
bpy.context.view_layer.update()

# ---- 3. bone weights from the old body in the same pose
dg = bpy.context.evaluated_depsgraph_get()
posed_old = bpy.data.objects.new("OldPosed", bpy.data.meshes.new_from_object(old.evaluated_get(dg)))
posed_old.matrix_world = old.matrix_world.copy()
bpy.context.scene.collection.objects.link(posed_old)
for g in old.vertex_groups: posed_old.vertex_groups.new(name=g.name)
# new_from_object keeps no groups: copy them by vertex index (same topology as the old mesh)
for v in old.data.vertices:
    for ge in v.groups:
        posed_old.vertex_groups[ge.group].add([v.index], ge.weight, 'REPLACE')
for g in old.vertex_groups: new.vertex_groups.new(name=g.name)
dt = new.modifiers.new("WT", 'DATA_TRANSFER')
dt.object = posed_old; dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}
dt.vert_mapping = 'POLYINTERP_NEAREST'; dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
bpy.context.view_layer.objects.active = new
with bpy.context.temp_override(object=new, active_object=new):
    bpy.ops.object.modifier_apply(modifier=dt.name)
bpy.data.objects.remove(posed_old, do_unlink=True)

# ---- 3b. arm weights only inside the arm: in the A-pose the hands hang beside the tunic's skirt, and the nearest old
# surface to a skirt panel was the old hand - raising the arm then dragged a long strip of skirt with it. A vertex may
# keep weights of an arm's bones only within a tube round that arm's posed bones; whatever it loses goes to the
# nearest other bone.
names = [g.name for g in new.vertex_groups]
rwi0 = rig.matrix_world.inverted()

def seg_dist(p, a, b):
    ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (a + ab * t - p).length

def arm_side(n):
    if n.startswith(("UpperArm.", "LowerArm.", "Hand.")): return n[-1]
    if n.startswith(("Finger.", "Thumb.")): return n.split(".")[1]
    return None
segs = {pb.name: (pb.head.copy(), pb.tail.copy()) for pb in rig.pose.bones}
# the tube follows the MEASURED limb of the new mesh (the old finger bones do not lie in the new fingers)
tube = {}
for side in ("L", "R"):
    J = {k: Vector(v) for k, v in JOINTS[side].items()}
    tip = J["tip"] + (J["tip"] - J["wrist"]).normalized() * 0.03
    tube[side] = [(J["shoulder"], J["elbow"], 0.12), (J["elbow"], J["wrist"], 0.10), (J["wrist"], tip, 0.08)]
others = [n for n in segs if arm_side(n) is None and not n.startswith(("Hair.", "Eye.", "Lid.", "Brow.", "Jaw"))]
moved = 0
for v in new.data.vertices:
    p = rwi0 @ v.co
    drop = []
    for ge in v.groups:
        sd = arm_side(names[ge.group])
        if sd and ge.weight > 0 and not any(seg_dist(p, a, b) < r for a, b, r in tube[sd]):
            drop.append(ge.group)
    if not drop: continue
    lost = sum(new.vertex_groups[g].weight(v.index) for g in drop)
    for g in drop: new.vertex_groups[g].remove([v.index])
    best = min(others, key=lambda n: seg_dist(p, *segs[n]))
    new.vertex_groups[best].add([v.index], lost, 'ADD')
    moved += 1

# ---- 3b'. the other way round: the new sleeves are bulkier than the old arms, so the inside of a sleeve was nearest
# the old chest and kept chest weights (the sleeve opened like a bell when the arm rose). Inside the arm's core (past
# the shoulder) a vertex belongs to the arm only: upper arm or forearm, whichever segment is nearer.
core_fixed = 0
for side in ("L", "R"):
    J = {k: Vector(v) for k, v in JOINTS[side].items()}
    ua, la = f"UpperArm.{side}", f"LowerArm.{side}"
    up_len = (J["elbow"] - J["shoulder"]).length
    for v in new.data.vertices:
        p = rwi0 @ v.co
        du = seg_dist(p, J["shoulder"], J["elbow"]); dl = seg_dist(p, J["elbow"], J["wrist"])
        tu = (p - J["shoulder"]).dot((J["elbow"] - J["shoulder"]).normalized()) / up_len
        if not ((du < 0.08 and tu > 0.25) or dl < 0.09):
            continue
        if any(arm_side(names[ge.group]) == side and ge.weight > 0.5 for ge in v.groups):
            continue   # already the arm's
        for ge in list(v.groups):
            if arm_side(names[ge.group]) != side: new.vertex_groups[ge.group].remove([v.index])
        if dl < du:
            k = min(1.0, max(0.0, (p - J["elbow"]).length / 0.06))   # blend across the elbow
            new.vertex_groups[la].add([v.index], k, 'REPLACE'); new.vertex_groups[ua].add([v.index], 1 - k, 'REPLACE')
        else:
            new.vertex_groups[ua].add([v.index], 1.0, 'REPLACE')
        core_fixed += 1

# ---- 3c. the hands: the old fingers do not lie in the new ones, so whatever is past the wrist and out beyond the skirt
# (|x| > HAND_X) is weighted afresh to the hand and finger bones alone, by distance to their posed segments.
HAND_X_SURE, HAND_X_MIN = 0.34, 0.26   # surely the hand / the least a curled fingertip reaches in
hand_fixed = 0
adj = [[] for _ in new.data.vertices]
for e in new.data.edges:
    a, b = e.vertices; adj[a].append(b); adj[b].append(a)
for side, sgn in (("L", 1), ("R", -1)):
    J = {k: Vector(v) for k, v in JOINTS[side].items()}
    axis = (J["tip"] - J["wrist"]); L = axis.length; axis.normalize()
    bones = [n for n in segs if n in (f"Hand.{side}",) or n.startswith((f"Finger.{side}.", f"Thumb.{side}."))]
    # the hand zone, then only what is joined (through the zone) to vertices that are surely the hand: a fingertip curled
    # in towards the skirt stays the hand's, the skirt beside it (a gap away) does not
    zone = set()
    for v in new.data.vertices:
        p = rwi0 @ v.co
        t = (p - J["wrist"]).dot(axis)
        if p.x * sgn >= HAND_X_MIN and -0.01 <= t <= L + 0.05 and (p - (J["wrist"] + axis * t)).length <= 0.12:
            zone.add(v.index)
    seeds = [i for i in zone if (rwi0 @ new.data.vertices[i].co).x * sgn >= HAND_X_SURE]
    hand = set(seeds); stack = list(seeds)
    while stack:
        i = stack.pop()
        for j in adj[i]:
            if j in zone and j not in hand:
                hand.add(j); stack.append(j)
    # The fingers as a hand rig does it: which finger by where the vertex lies ACROSS the palm (between the four finger
    # roots), which joint by how far it lies ALONG the hand (past that finger's knuckle, middle and end joints), so each
    # finger curls whole even though the old bones lie only roughly in the new fingers. The thumb keeps its own bones.
    W = J["wrist"]
    heads = {k: [segs[f"Finger.{side}.{k}.{j}"][0] for j in range(3)] for k in range(4)}
    lat = heads[3][0] - heads[0][0]; lat = (lat - axis * lat.dot(axis)).normalized()
    f_lat = [((heads[k][0] - W).dot(lat)) for k in range(4)]
    f_along = [[(h - W).dot(axis) for h in heads[k]] for k in range(4)]
    thumbs = [f"Thumb.{side}.{j}" for j in range(3)]
    def put(vi, pairs):
        for n, w in pairs:
            if w > 0: new.vertex_groups[n].add([vi], w, 'ADD')
    for vi in hand:
        v = new.data.vertices[vi]
        p = rwi0 @ v.co
        t = (p - W).dot(axis)
        for ge in list(v.groups): new.vertex_groups[ge.group].remove([v.index])
        dth = min((seg_dist(p, *segs[n]), n) for n in thumbs)
        if dth[0] < 0.03:
            put(vi, [(dth[1], 1.0)])
        else:
            l = (p - W).dot(lat)
            k = min(range(4), key=lambda i: abs(l - f_lat[i]))
            a0, a1, a2 = f_along[k]
            names3 = [f"Finger.{side}.{k}.{j}" for j in range(3)]
            def blend(x, at, lo, hi, width=0.012):   # soft step across a joint
                s = min(1.0, max(0.0, (x - (at - width)) / (2 * width)))
                return [(lo, 1 - s), (hi, s)]
            if t < a0:
                sk = min(1.0, max(0.0, (t - (a0 - 0.02)) / 0.02))
                put(vi, [(f"Hand.{side}", 1 - sk * 0.5), (names3[0], sk * 0.5)])
            elif t < a1:
                put(vi, blend(t, a1, names3[0], names3[1]))
            elif t < a2:
                put(vi, blend(t, a2, names3[1], names3[2]))
            else:
                put(vi, [(names3[2], 1.0)])
        if t < 0.03:   # the wrist itself bends with the forearm too
            new.vertex_groups[f"LowerArm.{side}"].add([v.index], 0.5 * (0.03 - t) / 0.03, 'ADD')
        hand_fixed += 1

# ---- 3d. where the generated surface fused a fingertip with the skirt it touched (the AI remesh joins touching
# surfaces), the edge between them stretched into a strip once the arm moved: cut every edge between a vertex of an arm
# and one that belongs to neither that arm nor the body above the waist.
def dominant(v):
    return names[max(v.groups, key=lambda g: g.weight).group] if v.groups else None
UPPER = ("Shoulder.", "UpperChest", "Chest", "Neck", "Head", "Spine")
cut = []   # faces bridging an arm and the lower body (deleted: a few tiny holes where a fingertip touched the skirt)
dom = [dominant(v) for v in new.data.vertices]
for f in new.data.polygons:
    ds = [dom[i] for i in f.vertices]
    arm = any(d and arm_side(d) for d in ds)
    low = any(d and arm_side(d) is None and not d.startswith(UPPER) for d in ds)
    if arm and low:
        cut.append(f.index)
if cut:
    bm = bmesh.new(); bm.from_mesh(new.data); bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in cut], context='FACES_ONLY')
    bm.to_mesh(new.data); bm.free()

# ---- 4. inverse skinning: back into the rig's rest pose
skin = {n: rig.pose.bones[n].matrix @ rig.pose.bones[n].bone.matrix_local.inverted() for n in names if n in rig.pose.bones}
rw, rwi = rig.matrix_world, rig.matrix_world.inverted()
unweighted = 0
for v in new.data.vertices:
    acc = Matrix(((0, 0, 0, 0),) * 4); tot = 0.0
    for ge in v.groups:
        n = names[ge.group]
        if ge.weight > 0 and n in skin:
            acc += skin[n] * ge.weight; tot += ge.weight
    if tot <= 1e-6:
        unweighted += 1; continue
    M = acc * (1.0 / tot)
    v.co = rw @ (M.inverted() @ (rwi @ v.co))
for pb in rig.pose.bones:
    pb.matrix_basis = Matrix.Identity(4)
bpy.context.view_layer.update()

# ---- tidy: tiny loose islands (left over where bridging faces were cut) go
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

# ---- material slots as the old hero (the game and its tests rely on them): 0 ink, 1 crimson, 2 pale (skin),
# chosen per face from the generated texture's colour; the texture itself is kept for the shader's detail
img = None
for n in new.data.materials[0].node_tree.nodes:
    if n.type == 'TEX_IMAGE' and n.image is not None:
        img = n.image; break
W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
img.filepath_raw = ROOT + r"\Assets\_CrimsonVeil\Art\Hero\HeroAlbedo.png"; img.file_format = 'PNG'; img.save()
uv = new.data.uv_layers.active.data
slot = []
for f in new.data.polygons:
    u = sum(uv[li].uv.x for li in f.loop_indices) / f.loop_total; v = sum(uv[li].uv.y for li in f.loop_indices) / f.loop_total
    r, g, b, _ = px[min(H - 1, max(0, int(v * H))), min(W - 1, max(0, int(u * W)))]
    if r > 0.12 and r > 2.2 * g and r > 2.2 * b:
        slot.append(1)                                   # crimson: the scarf, the cord
    elif r > 0.35 and g > 0.22 and b > 0.16 and r > g > b and r - b > 0.12:
        slot.append(2)                                   # skin
    else:
        slot.append(0)
# crimson only where it forms a piece (the scarf, the cord): stray reddish specks on the boots and leather back to ink
edge_faces = {}
for f in new.data.polygons:
    if slot[f.index] != 1: continue
    for ek in f.edge_keys:
        edge_faces.setdefault(ek, []).append(f.index)
nbr = {}
for fs in edge_faces.values():
    for a in fs:
        for b in fs:
            if a != b: nbr.setdefault(a, set()).add(b)
seen = set()
for f in new.data.polygons:
    if slot[f.index] != 1 or f.index in seen: continue
    comp = [f.index]; seen.add(f.index); k = 0
    while k < len(comp):
        for o in nbr.get(comp[k], ()):
            if o not in seen: seen.add(o); comp.append(o)
        k += 1
    if len(comp) < 60:
        for i in comp: slot[i] = 0
# the sash bones swing the crimson cord only: the old, longer sash ends had handed their weights to the tunic beside the
# new cord, which then swung into the floor in a roll (those bones are unposed in the A-pose, so this changes no shape)
cord = set()
for f in new.data.polygons:
    if slot[f.index] == 1: cord.update(f.vertices)
sash = {g.index for g in new.vertex_groups if g.name.startswith("Sash.")}
hips = new.vertex_groups["Hips"]
for v in new.data.vertices:
    if v.index in cord: continue
    lost = 0.0
    for ge in list(v.groups):
        if ge.group in sash:
            lost += ge.weight; new.vertex_groups[ge.group].remove([v.index])
    if lost > 0: hips.add([v.index], lost, 'ADD')
# ... and the cord hangs along the whole chain: the nearer of the two sash chains, by height down its three links
chains = []
for c in (0, 1):
    names_c = [f"Sash.{c}.{k}" for k in range(3)]
    if all(n in rig.data.bones for n in names_c):
        chains.append([(rig.data.bones[n].head_local.copy(), rig.data.bones[n].tail_local.copy(), n) for n in names_c])
pelvis = {"Hips"} | {g.name for g in new.vertex_groups if g.name.startswith(("Sash.", "UpperLeg.", "Cloth.", "Spine"))}
pelvis_ids = {new.vertex_groups[n].index for n in pelvis if n in new.vertex_groups}
top = max(ch[0][0].z for ch in chains)
hang = []
for vi in cord:
    v = new.data.vertices[vi]
    if not v.groups or names[max(v.groups, key=lambda g: g.weight).group] not in pelvis:
        continue   # crimson higher up (the scarf) keeps its weights
    p = rwi0 @ v.co
    if p.z > top + 0.03:
        continue   # the knot at the belt stays with the hips
    hang.append((vi, p))
cord_hung = len(hang)
if hang:
    # its two strands, one per chain (split across at the middle of the cord), each hung along its three links over
    # the cord's own length
    xs = sorted(p.x for _, p in hang); xmid = xs[len(xs) // 2]
    zt = max(p.z for _, p in hang); zb = min(p.z for _, p in hang)
    outer = 0 if chains[0][0][0].x > chains[1][0][0].x else 1
    for vi, p in hang:
        chain = chains[outer] if p.x >= xmid else chains[1 - outer]
        v = new.data.vertices[vi]
        for ge in list(v.groups):
            if ge.group in pelvis_ids: new.vertex_groups[ge.group].remove([v.index])
        f = min(2.0, max(0.0, (zt - p.z) / max(1e-4, zt - zb) * 2.0))
        k = int(min(f, 1.999)); w = f - k
        new.vertex_groups[chain[k][2]].add([vi], 1.0 - w, 'ADD')
        if w > 0: new.vertex_groups[chain[k + 1][2]].add([vi], w, 'ADD')
new.data.materials.clear()
for nm in ("HeroInk", "HeroCrimson", "HeroPale"):
    m = bpy.data.materials.get(nm) or bpy.data.materials.new(nm)
    new.data.materials.append(m)
new.data.polygons.foreach_set("material_index", slot)
counts = [slot.count(i) for i in range(3)]
# the FBX exporter orders a mesh's materials by where each is first used: sort the faces by slot so Unity gets
# ink, crimson, pale in that order (the prefab and the tests read them by index)
bm = bmesh.new(); bm.from_mesh(new.data)
bm.faces.sort(key=lambda f: f.material_index); bm.faces.index_update()
bm.to_mesh(new.data); bm.free()

# ---- bind to the rig in place of the old body
old.hide_set(True); old.hide_render = True; old.name = "HeroOld"; old.data.name = "HeroOld"
new.parent = rig
am = new.modifiers.new("Armature", 'ARMATURE'); am.object = rig
new.name = "Hero"; new.data.name = "Hero"
bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\HeroAI.blend")

# ---- export to the game in place of the old hero (same settings as hero_build.py)
if globals().get("EXPORT", True):
    win = bpy.context.window_manager.windows[0]
    for o in bpy.context.scene.objects:
        o.select_set(o in (rig, new))
    with bpy.context.temp_override(window=win, screen=win.screen, active_object=rig, selected_objects=[rig, new]):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Hero\Hero.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True, path_mode='STRIP')
result = {"tris": sum(len(p.vertices) - 2 for p in new.data.polygons), "verts": len(new.data.vertices), "unweighted": unweighted,
          "scale": round(float(s), 4), "arm_weights_moved": moved, "hand_verts": hand_fixed, "sleeve_core": core_fixed, "edges_cut": len(cut), "loose_removed": len(loose), "slots_ink_crimson_skin": counts, "cord_hung": cord_hung}
