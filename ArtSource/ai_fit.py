# Puts an AI base mesh (TRELLIS.2, ArtSource/ai/<name>_v1.glb) on a creature's existing rig without changing the rig's
# rest pose - the general form of ArtSource/reaper_ai_fit.py (and hero_ai_fit.py) for the bosses and enemies:
#   1. the mesh is welded, scaled to the old body's height and centred on the rig's hips (it faces -Y like the rig);
#   2. the rig is POSED into the mesh's pose by measured joints (arms, legs);
#   3. the old body (posed the same way) hands its bone weights to the new mesh; then the limbs are made clean:
#      - an arm is what the mesh holds round the measured arm (grown along its edges from the nearest points), weighted
#        to the upper arm / forearm / hand alone (the hand rigid with its claws: the generated fingers do not lie along
#        the rig's finger bones);
#      - nothing else keeps forearm or hand weights (the old sleeves hung where the new robe and apron are), the upper
#        arm keeps only a little of the shoulder; what they let go goes to the nearest trunk bone;
#      - faces joining an arm to anything below the shoulder (a hand fused with the apron or the robe) are cut;
#      - a leg likewise, round its measured bone, belongs to the thigh / shin only;
#   4. every vertex goes back through its own weighted bone matrices (inverse skinning) into the rig's rest pose;
#   5. material slots "<Name>Ink", "<Name>Crimson", "<Name>Eyes" from the generated texture (the level kit maps them by
#      name; the texture itself shows under the ink as <Name>Albedo.png).
# A creature's script sets CFG (below) and execs this file:
#   blender -b --python ArtSource/butcher_ai_fit.py              (fit and export)
#   blender -b --python ArtSource/butcher_ai_fit.py -- measure   (only step 1, then front/side renders with a 0.1 grid)
import bpy, bmesh, sys, math, json
import numpy as np
from mathutils import Vector, Matrix

ROOT = r"C:\Dev\CrimsonVeil"
C = globals()["CFG"]
NAME = C["name"]                                     # "Butcher": Art/Enemy/Butcher.fbx, materials ButcherInk ...
MEASURE = "measure" in sys.argv
SCRATCH = C.get("scratch", ROOT + r"\ArtSource\ai")

bpy.ops.wm.open_mainfile(filepath=ROOT + "\\ArtSource\\" + C["blend"])
rig = bpy.data.objects[C["rig"]]
olds = [bpy.data.objects[n] for n in C["old"]]       # the old body (and any other skinned parts it is replaced with)

def bounds(objs):
    ws = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return Vector([min(w[i] for w in ws) for i in range(3)]), Vector([max(w[i] for w in ws) for i in range(3)])
omin, omax = bounds(olds)
HEIGHT = C.get("height", omax.z - omin.z)
FOOT = C.get("ground", omin.z)
rwi = rig.matrix_world.inverted()
hips = rig.matrix_world @ rig.data.bones[C.get("hips", "Hips")].head_local

# ---- 1. import, weld, scale, centre
before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=ROOT + "\\ArtSource\\ai\\" + C["glb"])
imported = [o for o in bpy.data.objects if o not in before]
new = [o for o in imported if o.type == 'MESH'][0]
bpy.context.view_layer.update()
mw = new.matrix_world.copy()
for o in imported:
    if o is not new: bpy.data.objects.remove(o, do_unlink=True)
new.parent = None
new.data.transform(mw); new.matrix_world = Matrix.Identity(4)
bm = bmesh.new(); bm.from_mesh(new.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
bm.to_mesh(new.data); bm.free()
co = np.array([v.co for v in new.data.vertices])
s = HEIGHT / (co[:, 2].max() - co[:, 2].min())
new.data.transform(Matrix.Scale(s, 4))
co = np.array([v.co for v in new.data.vertices])
dz = float(FOOT - co[:, 2].min())
co[:, 2] += dz
slab = co[np.abs(co[:, 2] - hips.z) < 0.03 * HEIGHT]                 # the trunk at the hips' height
dx = float(hips.x - (slab[:, 0].min() + slab[:, 0].max()) / 2)
dy = float(hips.y - (slab[:, 1].min() + slab[:, 1].max()) / 2) + C.get("shift_y", 0.0)
new.data.transform(Matrix.Translation((dx, dy, dz)))
new.name = new.data.name = NAME + "AI"
# a creature whose broad side the game must show (the Ent's crown and its nooses): the mesh turned about the hips' upright
# axis after it is measured; the measured joints and points (taken on the unturned renders) turn with it
TURN = Matrix.Translation((hips.x, hips.y, 0)) @ Matrix.Rotation(math.radians(C.get("turn", 0.0)), 4, 'Z') @ Matrix.Translation((-hips.x, -hips.y, 0))
if C.get("turn") and not MEASURE:
    new.data.transform(TURN)
    for sd in ("L", "R"):
        C["joints"][sd] = {k: tuple(TURN @ Vector(v)) for k, v in C["joints"][sd].items()}

if MEASURE:
    sc = bpy.context.scene
    for o in list(sc.objects):
        if o is not new: o.hide_render = True
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'FLAT'; sc.display.shading.color_type = 'TEXTURE'
    sc.render.resolution_x = sc.render.resolution_y = 1000
    sc.world = sc.world or bpy.data.worlds.new("W"); sc.world.color = (0.85, 0.85, 0.85)
    # the grid: thin bars every 0.1 (every 0.5 dark), behind the model in both views
    new.data.update(); bpy.context.view_layer.update()
    lo, hi = bounds([new]); span = max(hi - lo) * 1.1; c = (lo + hi) / 2
    gm = bpy.data.materials.new("Grid"); gm.diffuse_color = (0.55, 0.55, 0.9, 1)
    gm2 = bpy.data.materials.new("Grid5"); gm2.diffuse_color = (0.9, 0.2, 0.2, 1)
    def bars(axis_view):
        k0 = math.floor((c.z - span / 2) * 10); k1 = math.ceil((c.z + span / 2) * 10)
        for k in range(k0, k1 + 1):
            z = k / 10
            bpy.ops.mesh.primitive_cube_add(size=1, location=(c.x, c.y, z) if axis_view == "front" else (c.x, c.y, z))
            b = bpy.context.object; b.scale = (span * 2, 0.002, 0.003 if k % 5 else 0.006) if axis_view == "front" else (0.002, span * 2, 0.003 if k % 5 else 0.006)
            b.location[1 if axis_view == "front" else 0] += span       # behind the model
            b.data.materials.append(gm2 if k % 5 == 0 else gm); b["grid"] = axis_view
        k0 = math.floor((c.x - span / 2) * 10) if axis_view == "front" else math.floor((c.y - span / 2) * 10)
        k1 = math.ceil((c.x + span / 2) * 10) if axis_view == "front" else math.ceil((c.y + span / 2) * 10)
        for k in range(k0, k1 + 1):
            u = k / 10
            loc = (u, c.y + span, c.z) if axis_view == "front" else (c.x + span, u, c.z)
            bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
            b = bpy.context.object; b.scale = ((0.003 if k % 5 else 0.006), 0.002, span * 2) if axis_view == "front" else (0.002, (0.003 if k % 5 else 0.006), span * 2)
            b.data.materials.append(gm2 if k % 5 == 0 else gm); b["grid"] = axis_view
    bars("front"); bars("side")
    sc.display.shading.color_type = 'MATERIAL'
    for m in new.data.materials:
        m.diffuse_color = (0.25, 0.25, 0.25, 1)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = span
    for view, loc, rot in (("front", (c.x, c.y - 20, c.z), (math.radians(90), 0, 0)),
                           ("side", (c.x - 20, c.y, c.z), (math.radians(90), 0, math.radians(-90)))):
        for o in sc.objects:
            if "grid" in o: o.hide_render = o["grid"] != view
        cam.location = loc; cam.rotation_euler = rot
        sc.render.filepath = SCRATCH + "\\" + NAME.lower() + "_measure_" + view + ".png"
        bpy.ops.render.render(write_still=True)
    # the frame of the renders, to read coordinates off them: pixel (px, py) -> world
    print("MEASURE", json.dumps({"centre": [round(c.x, 3), round(c.y, 3), round(c.z, 3)], "span": round(span, 3), "px": 1000,
                                 "scale": round(float(s), 4)}))
    sys.exit(0)

# A crown that the generator made flat (it sees the front only: the Ent's boughs and nooses spread across, not to and
# fro): what lies beyond the trunk and away from the arms, above a height, is copied turned about the upright axis -
# boughs and nooses then reach forward and back as well (v0.169.2, the user: "aby ty větve měl nejen do stran, ale i
# dopředu a dozadu").
if C.get("clone") and not MEASURE:
    cl = C["clone"]
    cx_, cy_ = hips.x, hips.y
    arms = []
    for sd in ("L", "R"):
        jj = C["joints"][sd]
        if "elbow" in jj:
            tip_ = Vector(jj["tip"]); tip_ = tip_ + (tip_ - Vector(jj["wrist"])).normalized() * 0.6   # (and the claws past it)
            pts_ = [Vector(jj.get("shoulder", jj["elbow"])), Vector(jj["elbow"]), Vector(jj["wrist"]), tip_]
            arms += list(zip(pts_, pts_[1:]))
    def near_arm(p):
        for a_, b_ in arms:
            ab = b_ - a_; t_ = max(0.0, min(1.0, (p - a_).dot(ab) / max(ab.length_squared, 1e-9)))
            if (a_ + ab * t_ - p).length < cl.get("avoid_arms", 0.5): return True
        return False
    bm = bmesh.new(); bm.from_mesh(new.data); bm.faces.ensure_lookup_table()
    pick = []
    for f in bm.faces:
        c_ = f.calc_center_median()
        out = ((c_.x - cx_) ** 2 + (c_.y - cy_) ** 2) ** 0.5 > cl["core"]
        if c_.z > cl["zmin"] and (out or c_.z > cl.get("ztop", 1e9)) and not near_arm(c_):
            pick.append(f)
    dup = bmesh.ops.duplicate(bm, geom=pick)
    verts_ = [g for g in dup["geom"] if isinstance(g, bmesh.types.BMVert)]
    R_ = Matrix.Translation((cx_, cy_, 0)) @ Matrix.Rotation(math.radians(cl.get("turn", 90.0)), 4, 'Z') @ Matrix.Translation((-cx_, -cy_, 0))
    bmesh.ops.transform(bm, matrix=R_, verts=verts_)
    bm.to_mesh(new.data); bm.free()
    print("CLONED", len(pick))

# (a pass may stop short of the target where the generated surface does not collapse well: up to four passes)
for _ in range(4):
    tris = sum(len(p.vertices) - 2 for p in new.data.polygons)
    if tris <= C.get("tris", 100000) * 1.03: break
    dm = new.modifiers.new("Dec", 'DECIMATE'); dm.ratio = C.get("tris", 100000) / tris
    with bpy.context.temp_override(object=new, active_object=new):
        bpy.ops.object.modifier_apply(modifier=dm.name)

# ---- the generated texture
img = next(n.image for n in new.data.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE' and n.image is not None)
W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
img.filepath_raw = ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\" + NAME + "Albedo.png"; img.file_format = 'PNG'; img.save()

def face_rgb(f):
    uv = new.data.uv_layers.active.data
    u = sum(uv[li].uv.x for li in f.loop_indices) / f.loop_total; v = sum(uv[li].uv.y for li in f.loop_indices) / f.loop_total
    return px[min(H - 1, max(0, int(v * H))), min(W - 1, max(0, int(u * W)))][:3]

# ---- 2. pose the rig into the mesh's pose
J = {sd: {k: Vector(v) for k, v in C["joints"][sd].items()} for sd in ("L", "R")}
# (v0.227.1, the user: "zase je skrz ty ruce vidět, a jsou divně gumově ohnuté") With Meshy's weights the limbs must
# bend where Meshy's rig bends: its weights change from upper arm to forearm at ITS elbow. The hand-measured joints lay
# 18-23 cm away (shoulder, elbow, knee), so the skin bent beside the joint and stretched like rubber. The limbs' joints
# (shoulder, elbow, wrist; hip, knee, ankle) are therefore taken from Meshy's rig, set on the fitted mesh by bounds.
if C.get("weights_glb") and not MEASURE:
    before_ = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=ROOT + "\\ArtSource\\ai\\" + C["weights_glb"])
    got_ = [o for o in bpy.data.objects if o not in before_]
    mrig_ = next(o for o in got_ if o.type == 'ARMATURE')
    msh_ = max((o for o in got_ if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    sco_ = np.array([tuple(msh_.matrix_world @ v.co) for v in msh_.data.vertices])
    nco_ = np.array([tuple(v.co) for v in new.data.vertices])
    # (v0.233.0) CFG "meshy_box": Meshy was shown only a part of the mesh (the Ent without its crown,
    # ent_meshy_input.py): the bounds of that part in rig space stand for the mesh's own
    if C.get("meshy_box"): nco_ = np.array(C["meshy_box"], dtype=float)
    kk_ = (nco_[:, 2].max() - nco_[:, 2].min()) / (sco_[:, 2].max() - sco_[:, 2].min())
    sc0_ = Vector(tuple((sco_.max(axis=0) + sco_.min(axis=0)) / 2)); nc0_ = Vector(tuple((nco_.max(axis=0) + nco_.min(axis=0)) / 2))
    def mj(b): return rwi @ (nc0_ + ((mrig_.matrix_world @ mrig_.data.bones[b].head_local) - sc0_) * kk_)
    for sd, pre in (("L", "Left"), ("R", "Right")):
        j = J[sd]
        if "elbow" in j and pre + "Hand" in mrig_.data.bones:
            hand_off = j["tip"] - j["wrist"]
            j["shoulder"] = mj(pre + "Arm"); j["elbow"] = mj(pre + "ForeArm"); j["wrist"] = mj(pre + "Hand")
            j["tip"] = j["wrist"] + hand_off
            # (v0.233.0) CFG "meshy_tip": the fingertips measured on the mesh, where the hand's length from Meshy's wrist
            # is not the measured one (the Ent's claws, 2.1-2.4 m)
            if sd in C.get("meshy_tip", {}): j["tip"] = Vector(C["meshy_tip"][sd])
        if "knee" in j and pre + "Leg" in mrig_.data.bones:
            j["hip"] = mj(pre + "UpLeg"); j["knee"] = mj(pre + "Leg"); j["ankle"] = mj(pre + "Foot")
    # (v0.228.0) Meshy's auto-rig is not always right on both sides: the Butcher's left elbow lay 15 cm inside his arm and
    # his right knee 37 cm behind his leg (cross-sections of the mesh at those heights). CFG "meshy_mirror":
    # {joint: the side to trust}; the other side's joint becomes its mirror across and in depth (rig space: x his left),
    # keeping its own height, where Meshy's weights of that side change from bone to bone.
    for jn_, sd_ in C.get("meshy_mirror", {}).items():
        od_ = "R" if sd_ == "L" else "L"
        if jn_ in J[sd_] and jn_ in J[od_]:
            v_ = J[sd_][jn_].copy(); v_.x = -v_.x
            # (an arm whose weights are mirrored too bends where the good one does: its height as well)
            if not (jn_ in ("shoulder", "elbow", "wrist", "tip") and C.get("meshy_mirror_weights") == sd_): v_.z = J[od_][jn_].z
            print("MESHY_MIRROR", jn_, "from", sd_, "moved", round((J[od_][jn_] - v_).length, 3))
            J[od_][jn_] = v_
    print("MESHY_JOINTS", json.dumps({sd: {k: [round(x, 3) for x in v] for k, v in J[sd].items()} for sd in ("L", "R")}))
    for o in got_: bpy.data.objects.remove(o, do_unlink=True)
ARM = C.get("arm", ("UpperArm", "LowerArm", "Hand"))
LEG = C.get("leg", ("UpperLeg", "LowerLeg"))

# 2a. the limbs' bones take the new mesh's lengths (upper arm, forearm, hand; thigh, shin) keeping their rest directions:
# a joint that bends where the mesh has none would fold the forearm in the middle. Whatever hangs below (fingers, foot)
# moves along with its parent's end.
if C.get("fit_lengths", True):
    def descendants(eb):
        out = []
        for ch in eb.children: out.append(ch); out += descendants(ch)
        return out
    changed = {}
    with bpy.context.temp_override(active_object=rig, object=rig, selected_objects=[rig]):
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode='EDIT')
        ebs = rig.data.edit_bones
        chains = []
        for sd in ("L", "R"):
            j = J[sd]
            if "elbow" in j: chains.append(([f"{ARM[0]}.{sd}", f"{ARM[1]}.{sd}", f"{ARM[2]}.{sd}"], j.get("shoulder"), [j["elbow"], j["wrist"], j["tip"]]))
            if "knee" in j and LEG: chains.append(([f"{LEG[0]}.{sd}", f"{LEG[1]}.{sd}"], j.get("hip"), [j["knee"], j["ankle"]]))
        for bones, start, ends in chains:
            ebl = [ebs[b] for b in bones]
            old = [(e.head.copy(), e.tail.copy()) for e in ebl]
            dirs = [(t - h).normalized() for h, t in old]
            # every bone below the chain: where it was, relative to the chain bone it hangs from
            hang = {}
            for i, e in enumerate(ebl):
                for d in descendants(e):
                    if d.name in bones: continue
                    if d.name not in hang: hang[d.name] = (i, d.head.copy(), d.tail.copy())
                    else: hang[d.name] = (i, hang[d.name][1], hang[d.name][2])
            conn = {e.name: e.use_connect for e in ebl}
            for e in ebl: e.use_connect = False
            for dn in hang: ebs[dn].use_connect = False if ebs[dn].parent and ebs[dn].parent.name in bones else ebs[dn].use_connect
            # new joints: from the (measured or old) start along each bone's own rest direction, the measured lengths
            pts = [Vector(start) if start is not None else old[0][0]]
            prev = pts[0]
            for i, end in enumerate(ends):
                Lnew = (Vector(end) - (Vector(start) if (i == 0 and start is not None) else (Vector(ends[i - 1]) if i else old[0][0]))).length
                prev = prev + dirs[i] * Lnew; pts.append(prev)
            if start is not None and ebl[0].parent is not None and conn[ebl[0].name]:
                ebl[0].parent.tail = pts[0]
            for i, e in enumerate(ebl):
                e.head = pts[i]; e.tail = pts[i + 1]
                changed[e.name] = round((pts[i + 1] - old[i][1]).length, 3)
            # what hangs below follows its bone: moved with its head and scaled as the bone's length changed
            for dn, (i, h0, t0) in hang.items():
                oh, ot = old[i]; k = (pts[i + 1] - pts[i]).length / max((ot - oh).length, 1e-6)
                d = ebs[dn]
                d.head = pts[i] + (h0 - oh) * k if i == len(ebl) - 1 else pts[i + 1] + (h0 - ot)
                d.tail = pts[i] + (t0 - oh) * k if i == len(ebl) - 1 else pts[i + 1] + (t0 - ot)
            for e in ebl: e.use_connect = conn[e.name]
        bpy.ops.object.mode_set(mode='OBJECT')
    # the old body was skinned to the old lengths: only its weights are used (transferred in the same pose), its rest
    # shape no longer matching the bones does not matter
    print("LENGTHS", json.dumps(changed))
# (v0.236.0, the user: "Ještě ho dolaď" on the Ent) CFG "bone_head": {bone: [x, y, z]} (rig space) moves a bone's head,
# its tail staying. Meshy put the Ent's shoulders at the top edge of its arms (5.7 m, beside the face), where they meet
# the trunk 4.5-5.7 m: every swing of an arm swung the seam round a metre-long lever and tore it into pale flat sheets.
# Its own joint is the middle of the arm's cross-section by the trunk.
if C.get("bone_head"):
    with bpy.context.temp_override(active_object=rig, object=rig, selected_objects=[rig]):
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode='EDIT')
        for bn_, h_ in C["bone_head"].items():
            eb_ = rig.data.edit_bones[bn_]; eb_.use_connect = False; eb_.head = Vector(h_)
        bpy.ops.object.mode_set(mode='OBJECT')
    print("BONE_HEAD", json.dumps({b_: [round(x, 2) for x in rig.data.bones[b_].head_local] for b_ in C["bone_head"]}))

if C.get("bones_at"):
    with bpy.context.temp_override(active_object=rig, object=rig, selected_objects=[rig]):
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode='EDIT')
        for bn, pt in C["bones_at"].items():
            eb = rig.data.edit_bones[bn]; L_ = eb.length; d_ = (eb.tail - eb.head).normalized()
            eb.use_connect = False
            eb.head = rwi @ (TURN @ Vector(pt)); eb.tail = eb.head + d_ * L_
        bpy.ops.object.mode_set(mode='OBJECT')

def aim(bone, direction):
    pb = rig.pose.bones[bone]
    bpy.context.view_layer.update()
    head = pb.head.copy()
    rest = pb.bone.matrix_local.copy()
    q = (pb.bone.tail_local - pb.bone.head_local).normalized().rotation_difference(Vector(direction).normalized())
    pb.matrix = Matrix.Translation(head) @ (q.to_matrix().to_4x4() @ Matrix(rest.to_3x3()).to_4x4())
    bpy.context.view_layer.update()

for sd in ("L", "R"):
    j = J[sd]
    if "elbow" in j:
        aim(f"{ARM[0]}.{sd}", j["elbow"] - rwi @ (rig.matrix_world @ rig.pose.bones[f"{ARM[0]}.{sd}"].head))
        aim(f"{ARM[1]}.{sd}", j["wrist"] - j["elbow"])
        aim(f"{ARM[2]}.{sd}", j["tip"] - j["wrist"])
    if "knee" in j and LEG:
        aim(f"{LEG[0]}.{sd}", j["knee"] - rwi @ (rig.matrix_world @ rig.pose.bones[f"{LEG[0]}.{sd}"].head))
        aim(f"{LEG[1]}.{sd}", j["ankle"] - j["knee"])
bpy.context.view_layer.update()
# the measured chains start where the posed bones start
for sd in ("L", "R"):
    if "elbow" in J[sd]: J[sd]["shoulder"] = rig.pose.bones[f"{ARM[0]}.{sd}"].head.copy()
    if "knee" in J[sd] and LEG: J[sd]["hip"] = rig.pose.bones[f"{LEG[0]}.{sd}"].head.copy()

# ---- 3. bone weights from the old body in the same pose
dg = bpy.context.evaluated_depsgraph_get()
groups = []
for o in olds:
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world)
    ob = bpy.data.objects.new("tmp", me); bpy.context.scene.collection.objects.link(ob)
    for g in o.vertex_groups: ob.vertex_groups.new(name=g.name)
    for v in o.data.vertices:
        for ge in v.groups: ob.vertex_groups[ge.group].add([v.index], ge.weight, 'REPLACE')
    groups.append(ob)
if len(groups) > 1:
    with bpy.context.temp_override(active_object=groups[0], selected_editable_objects=groups, selected_objects=groups, object=groups[0]):
        bpy.ops.object.join()
src = groups[0]
# (v0.227.0, the user: "jak je možné, že z takhle krásného modelu je ve hře takový paskvil") The weights from the
# generated mesh's own rig (Meshy's automatic rigging of the same mesh) instead of the old body's: the old body was
# shaped otherwise (thin arms, no skirt), and what it handed over - the arms' skin to the trunk, the skirt to the hips -
# tore the arms off as they rose. CFG "weights_glb": the rigged GLB (ArtSource/ai/...), "bone_map": its bone -> ours.
MESHY = bool(C.get("weights_glb")) and not MEASURE
# (v0.230.0) CFG "old_bones": name prefixes of our bones Meshy's rig has nothing for (the Jester's cap points and his
# tail, Tatter chains the level kit swings on spring bones). Those keep the old body's weights; Meshy's weights of the
# vertex share what they leave. Without it the cap hung stiff from the head.
OLDB = tuple(C.get("old_bones", ())) if MESHY else ()
# (v0.233.0) CFG "meshy_only": name prefixes of our bones taken from Meshy (the Ent's arms); everything else keeps the old
# body's weights, sharing what Meshy's arms leave. The Ent's rig is no humanoid's below the arms: its root legs are its
# trunk (hips and spine), its "legs" the roots it strides on at the ground - Meshy's thighs and shins have no bones there.
ONLY = tuple(C.get("meshy_only", ())) if MESHY else ()
if MESHY and OLDB:
    old_src = src; old_src.name = "old_tmp"
    for g in list(old_src.vertex_groups):
        if not g.name.startswith(OLDB): old_src.vertex_groups.remove(g)
    oldg_ = [g.name for g in old_src.vertex_groups]
elif MESHY and ONLY:
    old_full = src; old_full.name = "old_full"
elif MESHY:
    bpy.data.objects.remove(src, do_unlink=True)
if MESHY:
    before_ = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=ROOT + "\\ArtSource\\ai\\" + C["weights_glb"])
    got_ = [o for o in bpy.data.objects if o not in before_]
    mrig = next(o for o in got_ if o.type == 'ARMATURE')
    msh = max((o for o in got_ if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    for pb in mrig.pose.bones: pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(msh.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.transform(msh.matrix_world)
    src = bpy.data.objects.new("tmp", me); bpy.context.scene.collection.objects.link(src)
    src.vertex_groups.clear()  # (the copy keeps Meshy's own group names; only ours may travel on)
    bmap = C["bone_map"]
    for g in msh.vertex_groups:
        to = bmap.get(g.name)
        if to and to not in src.vertex_groups: src.vertex_groups.new(name=to)
    for b_ in rig.data.bones:
        if b_.use_deform and b_.name not in src.vertex_groups: src.vertex_groups.new(name=b_.name)
    unmapped = set()
    for v in msh.data.vertices:
        acc = {}
        for ge in v.groups:
            gn = msh.vertex_groups[ge.group].name; to = bmap.get(gn)
            if to is None: unmapped.add(gn); continue
            acc[to] = acc.get(to, 0.0) + ge.weight
        for to, w in acc.items(): src.vertex_groups[to].add([v.index], w, 'REPLACE')
    # (v0.228.0) CFG "meshy_mirror_weights": the side whose arm Meshy weighted well ("L" or "R"). The other arm, and the
    # trunk round it, take its weights mirrored (L and R swapped). Rigged round an elbow inside the arm, the Butcher's left
    # arm reached 0.1-0.2 of its weight into 2700 vertices of his trunk (the right one into 200): raised, it drew his side
    # up after it like a sheet.
    if C.get("meshy_mirror_weights"):
        from mathutils import kdtree
        good_ = C["meshy_mirror_weights"]; sg_ = 1.0 if good_ == "L" else -1.0   # (x: his left)
        xc_ = (mrig.matrix_world @ mrig.data.bones["Hips"].head_local).x
        armset_ = ("Shoulder", "UpperArm", "LowerArm", "Hand", "Finger", "Thumb")
        def swap_(n_):
            p_ = n_.split(".")
            return ".".join("R" if q == "L" else "L" if q == "R" else q for q in p_)
        gname_ = {g.index: g.name for g in src.vertex_groups}
        W_ = [{gname_[ge.group]: ge.weight for ge in v.groups if ge.weight > 1e-5} for v in src.data.vertices]
        goodv_ = [v.index for v in src.data.vertices if sg_ * (v.co.x - xc_) > 0.0]
        kd_ = kdtree.KDTree(len(goodv_))
        for i_ in goodv_: kd_.insert(src.data.vertices[i_].co, i_)
        kd_.balance()
        mirrored_ = 0
        for v in src.data.vertices:
            if sg_ * (v.co.x - xc_) >= 0.0: continue
            _, j_, _ = kd_.find(Vector((2 * xc_ - v.co.x, v.co.y, v.co.z)))
            mine_ = any(k.split(".")[0] in armset_ for k in W_[v.index]); theirs_ = any(k.split(".")[0] in armset_ for k in W_[j_])
            if not (mine_ or theirs_): continue
            for k in W_[v.index]: src.vertex_groups[k].remove([v.index])
            for k, w in W_[j_].items():
                k2 = swap_(k)
                if k2 not in src.vertex_groups: src.vertex_groups.new(name=k2)
                src.vertex_groups[k2].add([v.index], w, 'REPLACE')
            mirrored_ += 1
        print("MESHY_MIRROR_WEIGHTS", good_, mirrored_)
    # onto the fitted mesh: the same generated surface, scaled and set where step 1 put it (by their bounds)
    sco = np.array([tuple(v.co) for v in src.data.vertices]); nco = np.array([tuple(v.co) for v in new.data.vertices])
    if C.get("meshy_box"): nco = np.array(C["meshy_box"], dtype=float)
    k_ = (nco[:, 2].max() - nco[:, 2].min()) / (sco[:, 2].max() - sco[:, 2].min())
    sc_ = (sco.max(axis=0) + sco.min(axis=0)) / 2; nc_ = (nco.max(axis=0) + nco.min(axis=0)) / 2
    src.data.transform(Matrix.Translation(Vector(tuple(nc_))) @ Matrix.Scale(k_, 4) @ Matrix.Translation(-Vector(tuple(sc_))))
    MJ = {}
    for b_ in mrig.data.bones:
        h_ = mrig.matrix_world @ b_.head_local
        MJ[b_.name] = Vector(tuple(nc_)) + (h_ - Vector(tuple(sc_))) * k_
    cmp_ = {}
    for mb, ob in bmap.items():
        if mb in MJ and ob in rig.pose.bones and mb not in cmp_:
            ph = rig.matrix_world @ rig.pose.bones[ob].head
            cmp_[mb + ">" + ob] = round((ph - MJ[mb]).length, 3)
    print("JOINTS", json.dumps(cmp_))
    for o in got_: bpy.data.objects.remove(o, do_unlink=True)
    print("MESHY", json.dumps({"unmapped": sorted(unmapped), "scale": round(float(k_), 4)}))
if ONLY:
    # the old body's weights first, kept aside; Meshy's come on top of them below
    for g in old_full.vertex_groups:
        if g.name not in new.vertex_groups: new.vertex_groups.new(name=g.name)
    dt = new.modifiers.new("WTO", 'DATA_TRANSFER')
    dt.object = old_full; dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}
    dt.vert_mapping = 'POLYINTERP_NEAREST'; dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
    with bpy.context.temp_override(object=new, active_object=new):
        bpy.ops.object.modifier_apply(modifier=dt.name)
    gn_ = {g.index: g.name for g in new.vertex_groups}
    W_OLD = [{gn_[ge.group]: ge.weight for ge in v.groups if ge.weight > 1e-5} for v in new.data.vertices]
    allv_ = list(range(len(new.data.vertices)))
    for g in new.vertex_groups: g.remove(allv_)
    bpy.data.objects.remove(old_full, do_unlink=True)
for g in src.vertex_groups:
    if g.name not in new.vertex_groups: new.vertex_groups.new(name=g.name)
dt = new.modifiers.new("WT", 'DATA_TRANSFER')
dt.object = src; dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}
dt.vert_mapping = 'POLYINTERP_NEAREST'; dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
with bpy.context.temp_override(object=new, active_object=new):
    bpy.ops.object.modifier_apply(modifier=dt.name)
# (v0.233.0) CFG "meshy_far": [d0, d1, bone] - what Meshy was not shown (the Ent's crown) took the weights of the nearest
# surface it saw, a shoulder's or an arm's for a bough beside them; past d0 metres from that surface the weights go over
# to the bone (the head, as the crown was weighted before), wholly past d1 (with "meshy_only": Meshy's arm weights there
# give way to the old body's)
TFAR = None
if MESHY and C.get("meshy_far"):
    from mathutils.bvhtree import BVHTree
    d0_, d1_, fb_ = C["meshy_far"]
    tree_ = BVHTree.FromPolygons([tuple(v.co) for v in src.data.vertices], [tuple(p.vertices) for p in src.data.polygons])
    if fb_ not in new.vertex_groups: new.vertex_groups.new(name=fb_)
    gfb_ = new.vertex_groups[fb_].index
    far_n, part_n = 0, 0
    TFAR = [0.0] * len(new.data.vertices)
    for v in new.data.vertices:
        hit_ = tree_.find_nearest(v.co)
        d_ = (hit_[0] - v.co).length if hit_[0] is not None else 99.0
        if d_ <= d0_: continue
        t_ = min(1.0, (d_ - d0_) / max(d1_ - d0_, 1e-6))
        TFAR[v.index] = t_
        if not ONLY:
            keep_ = {ge.group: ge.weight * (1.0 - t_) for ge in v.groups}
            keep_[gfb_] = keep_.get(gfb_, 0.0) + t_
            for gi_, w_ in keep_.items(): new.vertex_groups[gi_].add([v.index], w_, 'REPLACE')
        if t_ >= 1.0: far_n += 1
        else: part_n += 1
    print("MESHY_FAR", json.dumps({"to": "old body" if ONLY else fb_, "whole": far_n, "partly": part_n}))
bpy.data.objects.remove(src, do_unlink=True)
if ONLY:
    # Meshy's weights on the bones it is trusted with, the old body's on the rest in the share left
    gn_ = {g.index: g.name for g in new.vertex_groups}
    rest_b = C.get("meshy_only_rest", "Chest")
    arms_, rests_, fill_ = [], [], set()
    for v in new.data.vertices:
        t_ = TFAR[v.index] if TFAR else 0.0
        arm_ = {gn_[ge.group]: ge.weight * (1.0 - t_) for ge in v.groups if ge.weight > 1e-5 and gn_[ge.group].startswith(ONLY)}
        a_ = sum(arm_.values())
        if a_ > 1.0: arm_ = {k: w / a_ for k, w in arm_.items()}; a_ = 1.0
        rest_ = {k: w for k, w in W_OLD[v.index].items() if not k.startswith(ONLY)}
        s_ = sum(rest_.values())
        if s_ < 1e-6:
            # the old body had it wholly on an arm: wholly on Meshy's arm where Meshy has it half on one or more (a claw
            # tip Meshy shares with the shin it touches must not keep the share on the chest), the rest from the
            # surrounding surface's own weights (the Ent's root legs where the old arms had lain); a whole arm weight
            # for Meshy's small share at the armpit tore the seam to the chest
            k_ = min(1.0, a_ * 2.0)
            if a_ > 1e-6: arm_ = {k: w / a_ * k_ for k, w in arm_.items()}
            a_ = k_; rest_ = {}
            if a_ < 1.0: fill_.add(v.index)
        else: rest_ = {k: w / s_ for k, w in rest_.items()}
        arms_.append((arm_, a_)); rests_.append(rest_)
    filled_, left_ = len(fill_), set(fill_)
    if left_:
        nb_ = [[] for _ in new.data.vertices]
        for e in new.data.edges:
            a, b = e.vertices; nb_[a].append(b); nb_[b].append(a)
        while left_:
            wave_ = {}
            for i in left_:
                got = [rests_[k] for k in nb_[i] if k not in left_ and rests_[k]]
                if not got: continue
                acc = {}
                for r in got:
                    for k, w in r.items(): acc[k] = acc.get(k, 0.0) + w / len(got)
                wave_[i] = acc
            if not wave_: break
            for i, r in wave_.items(): rests_[i] = r
            left_ -= set(wave_)
        for i in left_: rests_[i] = {rest_b: 1.0}
    finals_, took_ = [], 0
    for i, (arm_, a_) in enumerate(arms_):
        fin_ = dict(arm_)
        for k, w in rests_[i].items(): fin_[k] = fin_.get(k, 0.0) + w * (1.0 - a_)
        finals_.append(fin_)
        if a_ > 0.01: took_ += 1
    print("MESHY_ONLY_FILL", json.dumps({"filled": filled_, "to_" + rest_b: len(left_)}))
    allv_ = list(range(len(new.data.vertices)))
    for g in new.vertex_groups: g.remove(allv_)
    for i, fin_ in enumerate(finals_):
        for k, w in fin_.items():
            if w <= 1e-4: continue
            if k not in new.vertex_groups: new.vertex_groups.new(name=k)
            new.vertex_groups[k].add([i], w, 'REPLACE')
    print("MESHY_ONLY", json.dumps({"bones": list(ONLY), "vertices": took_}))
if OLDB:
    dt = new.modifiers.new("WT0", 'DATA_TRANSFER')
    dt.object = old_src; dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}
    dt.vert_mapping = 'POLYINTERP_NEAREST'; dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
    with bpy.context.temp_override(object=new, active_object=new):
        bpy.ops.object.modifier_apply(modifier=dt.name)
    bpy.data.objects.remove(old_src, do_unlink=True)
    # an old weight counts only as far as Meshy hangs the vertex on the bone the chain grows from (the head for the
    # cap's points, the hips for the tail): the old tail had caught the new mesh's seat and thighs, and as a thigh
    # stepped forward the tail held their skin back in a long red spike
    gi_ = {new.vertex_groups[n].index: n for n in oldg_ if n in new.vertex_groups}
    pi_ = {}
    for n in gi_.values():
        b_ = rig.data.bones.get(n)
        while b_ is not None and b_.name.startswith(OLDB): b_ = b_.parent
        if b_ is not None and b_.name in new.vertex_groups: pi_[n] = new.vertex_groups[b_.name].index
    took_, was_, kept_ = 0, 0.0, 0.0
    for v in new.data.vertices:
        mine_ = [g for g in v.groups if g.group in gi_ and g.weight > 1e-5]
        if not mine_: continue
        rest_ = {g.group: g.weight for g in v.groups if g.group not in gi_}
        tot_ = sum(rest_.values())
        for g in mine_:
            was_ += g.weight
            p_ = pi_.get(gi_[g.group])
            g.weight *= (rest_.get(p_, 0.0) / tot_) if tot_ > 1e-6 and p_ is not None else 0.0
            kept_ += g.weight
        t_ = min(1.0, sum(g.weight for g in mine_))
        if t_ <= 1e-4: continue
        took_ += 1
        for g in v.groups:
            if g.group not in gi_: g.weight *= (1.0 - t_)
    print("OLD_BONES", json.dumps({"groups": len(oldg_), "vertices": took_, "weight_was": round(was_), "kept": round(kept_)}))

names = [g.name for g in new.vertex_groups]
segs = {pb.name: (pb.head.copy(), pb.tail.copy()) for pb in rig.pose.bones}
def seg_dist(p, a, b):
    ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (a + ab * t - p).length
ed = np.empty(len(new.data.edges) * 2, np.int32); new.data.edges.foreach_get("vertices", ed)
adj = [[] for _ in new.data.vertices]
for a, b in ed.reshape(-1, 2).tolist(): adj[a].append(b); adj[b].append(a)
vco = [rwi @ v.co for v in new.data.vertices]

def grow(chain_dist, seed_r, grow_r):
    """The limb: vertices within seed_r of the measured chain, grown along the mesh's edges to all within grow_r."""
    near = {}; stack = []
    for i, p in enumerate(vco):
        d = chain_dist(p)
        if min(d) <= seed_r: near[i] = d; stack.append(i)
    while stack:
        i = stack.pop()
        for k in adj[i]:
            if k in near: continue
            d = chain_dist(vco[k])
            if min(d) <= grow_r: near[k] = d; stack.append(k)
    if C.get("limb_whole", False):
        # only the limb's own piece of surface: what hangs beside it apart from it (the Ent's nooses before its arms -
        # the user: "oprátky budou na větvích, ale ne na rukou") is not the arm's
        seen_, best = set(), []
        for s0 in near:
            if s0 in seen_: continue
            comp, st = [], [s0]; seen_.add(s0)
            while st:
                i = st.pop(); comp.append(i)
                for k in adj[i]:
                    if k in near and k not in seen_: seen_.add(k); st.append(k)
            if len(comp) > len(best): best = comp
        # (a piece lying wholly by the limb is the limb's too - a claw generated apart from the hand; a noose runs on
        # up to its bough, far from the arm)
        keep_ = set(best)
        whole = {}
        for i in near:
            c_ = piece[i]
            whole.setdefault(c_, [0, piece_size[c_]])[0] += 1
        for i in near:
            got, size = whole[piece[i]]
            if got >= 0.8 * size: keep_.add(i)
        near = {i: near[i] for i in keep_}
    return near

# the mesh's separate pieces (for limb_whole)
piece = np.full(len(vco), -1, np.int64); piece_size = {}
for s0 in range(len(vco)):
    if piece[s0] >= 0: continue
    st, n_ = [s0], 0; piece[s0] = s0
    while st:
        i = st.pop(); n_ += 1
        for k in adj[i]:
            if piece[k] < 0: piece[k] = s0; st.append(k)
    piece_size[s0] = n_

def setw(i, pairs):
    v = new.data.vertices[i]
    for ge in list(v.groups): new.vertex_groups[ge.group].remove([i])
    for n, w in pairs:
        if w > 1e-4: new.vertex_groups[n].add([i], w, 'REPLACE')

R_ARM = C.get("arm_r", 0.08 * HEIGHT / 3)            # radii of the limbs' tubes (scaled to a 3 m body)
R_LEG = C.get("leg_r", 0.12 * HEIGHT / 3)
limb = np.zeros(len(vco), np.int8)                   # 1 arm, 2 leg
hand_v = []                                            # the hand's vertices of the arm being weighted
stats = {}
for sd in ("L", "R"):
    j = J[sd]
    if "elbow" in j:
        sh_z = j["shoulder"].z
        def arm_d(p, j=j, sh_z=sh_z):
            du = seg_dist(p, j["shoulder"], j["elbow"]) if p.z < sh_z - 0.05 * HEIGHT / 3 else 9.0
            return du, seg_dist(p, j["elbow"], j["wrist"]), seg_dist(p, j["wrist"], j["tip"]) * 0.85
        near = grow(arm_d, R_ARM * C.get("arm_seed", 0.8), R_ARM * C.get("arm_grow", 1.4)) if not MESHY else {}
        if MESHY:
            # (the rig's weights stand; the hand's vertices are those mostly its, for the fingers below)
            for i, v in enumerate(new.data.vertices):
                top = max(v.groups, key=lambda ge: ge.weight, default=None)
                if top is None: continue
                tn = names[top.group]
                if tn == f"{ARM[2]}.{sd}": hand_v.append(i)
                if tn in (f"{ARM[0]}.{sd}", f"{ARM[1]}.{sd}", f"{ARM[2]}.{sd}"): limb[i] = 1
        blend_w = 0.05 * HEIGHT / 3
        for i, (du, dl, dh) in near.items():
            p = vco[i]
            if du < min(dl, dh):
                k = max(0.0, min(1.0, 0.5 + (du - dl) / (2 * blend_w) if dl < 9 else 0.0))
                pairs = ([(f"{ARM[0]}.{sd}", 1.0), (f"{ARM[1]}.{sd}", 0)] if dl - du > blend_w else
                         [(f"{ARM[0]}.{sd}", 0.5 + (dl - du) / (2 * blend_w)), (f"{ARM[1]}.{sd}", 0.5 - (dl - du) / (2 * blend_w))])
                # (v0.171.1) near the shoulder the arm hands over to the chest gradually: a hard seam there stretched into
                # flat plates between arm and chest as the arm rose
                sb = C.get("shoulder_blend", 0.0)
                if sb > 0:
                    up_ = j["elbow"] - j["shoulder"]
                    tt = (p - j["shoulder"]).dot(up_.normalized()) / max(up_.length, 1e-6)
                    w_ = max(0.0, min(1.0, tt / sb))
                    trunk_b = C.get("shoulder_bone", "Chest")
                    pairs = [(n_, w0 * w_) for n_, w0 in pairs] + [(trunk_b, 1.0 - w_)]
                setw(i, pairs)
            elif dl < dh:
                setw(i, [(f"{ARM[1]}.{sd}", 1.0)])
            else:
                setw(i, [(f"{ARM[2]}.{sd}", 1.0)])
                hand_v.append(i)
            limb[i] = 1
        stats["arm_" + sd] = len(near)
        # (v0.168, the user: "špatně drží zbraně v rukou, levitují") The fingers as a hand rig does it, so the fist the game
        # closes round a haft closes the generated fingers too (a rigid hand stayed open, the haft hung beside it): which
        # finger by where the vertex lies ACROSS the palm (between the finger roots), which joint by how far ALONG the hand
        # (past that finger's joints); near the thumb's bones, the thumb.
        fingers = sorted({int(n.split(".")[2]) for n in segs if n.startswith(f"Finger.{sd}.") and n.count(".") == 3})
        if fingers and hand_v:
            W_ = j["wrist"]; axis_ = (j["tip"] - W_); Lh = axis_.length; axis_ = axis_.normalized()
            heads = {k: [segs[f"Finger.{sd}.{k}.{q}"][0] for q in range(3) if f"Finger.{sd}.{k}.{q}" in segs] for k in fingers}
            lat = heads[fingers[-1]][0] - heads[fingers[0]][0] if len(fingers) > 1 else axis_.orthogonal()
            lat = (lat - axis_ * lat.dot(axis_)).normalized()
            f_lat = {k: (heads[k][0] - W_).dot(lat) for k in fingers}
            f_along = {k: [(h - W_).dot(axis_) for h in heads[k]] for k in fingers}
            # (the measured hand runs from the wrist to the fingertips, the rig's fingers hang past the hand bone's end:
            # the joints are laid along the generated hand as a hand is built - knuckles at 45 %, then 65 % and 82 %)
            for k in fingers:
                if f_along[k][0] > 0.7 * Lh: f_along[k] = [Lh * f for f in (0.45, 0.65, 0.82)][:len(f_along[k])]
            thumbs = [n for n in (f"Thumb.{sd}.{q}" for q in range(3)) if n in segs]
            curled = 0
            for i in hand_v:
                p = vco[i]; t = (p - W_).dot(axis_)
                dth = min(((seg_dist(p, *segs[n]), n) for n in thumbs), default=(9.0, None))
                if dth[1] and dth[0] < 0.12 * Lh:
                    setw(i, [(dth[1], 1.0)]); curled += 1; continue
                k = min(fingers, key=lambda k_: abs((p - W_).dot(lat) - f_lat[k_]))
                al = f_along[k]
                if t < al[0] - 0.04 * Lh: continue                              # the palm: the hand's
                names_k = [f"Finger.{sd}.{k}.{q}" for q in range(len(al))]
                q = 0
                while q + 1 < len(al) and t >= al[q + 1]: q += 1
                if t < al[0] + 0.04 * Lh:                                         # across the knuckle: half the hand's
                    setw(i, [(f"{ARM[2]}.{sd}", 0.5), (names_k[0], 0.5)])
                else:
                    setw(i, [(names_k[q], 1.0)])
                curled += 1
            stats["fingers_" + sd] = curled
            stats["finger_along_" + sd] = [round(f_along[k][0] / Lh, 2) for k in fingers] + [round(len(hand_v) * 1.0, 0)]
        hand_v.clear()
    if "knee" in j and LEG and not MESHY:
        def leg_d(p, j=j):
            return seg_dist(p, j["hip"], j["knee"]), seg_dist(p, j["knee"], j["ankle"])
        near = grow(leg_d, R_LEG * 0.8, R_LEG * 1.3)
        n_leg = 0
        for i, (dt_, ds_) in near.items():
            if limb[i] == 1: continue
            p = vco[i]
            if p.z > j["hip"].z - 0.05 * HEIGHT / 3: continue          # the hip itself keeps the body's weights
            names_here = [names[ge.group] for ge in new.data.vertices[i].groups if ge.weight > 0.3]
            if any(n.startswith(("Foot", "Toe")) for n in names_here): continue   # the foot keeps its own
            setw(i, [(f"{LEG[0]}.{sd}", 1.0)] if dt_ < ds_ else [(f"{LEG[1]}.{sd}", 1.0)])
            limb[i] = 2; n_leg += 1
        stats["leg_" + sd] = n_leg

# ---- 3c. nothing but the arms keeps forearm or hand weights; the upper arm only a little of the shoulder
TRUNK = [n for n in C.get("trunk", ("Hips", "Spine", "Chest", "Neck")) if n in segs]
ARM_PREFIX = (ARM[1], ARM[2], "Finger", "Thumb")
freed = 0
for i, v in enumerate(new.data.vertices):
    if MESHY: break
    if limb[i] == 1: continue
    p = vco[i]; lost = 0.0
    for ge in list(v.groups):
        n = names[ge.group]
        if n.startswith(ARM_PREFIX):
            lost += ge.weight; new.vertex_groups[n].remove([i])
        elif n.startswith(ARM[0] + "."):
            sd = n[-1]
            keep = min(ge.weight, 0.5) if "elbow" in J[sd] and seg_dist(p, J[sd]["shoulder"], J[sd]["elbow"]) < 1.6 * R_ARM \
                and p.z > J[sd]["elbow"].z else 0.0
            lost += ge.weight - keep
            if keep > 0: new.vertex_groups[n].add([i], keep, 'REPLACE')
            else: new.vertex_groups[n].remove([i])
    if lost > 1e-4:
        best = min(TRUNK, key=lambda n: seg_dist(p, *segs[n]))
        g = new.vertex_groups[best]
        try: w0 = g.weight(i)
        except RuntimeError: w0 = 0.0
        g.add([i], w0 + lost, 'REPLACE'); freed += 1
stats["freed"] = freed

# ---- 3c'. small separate pieces (a claw tip, a shard of bark, a leaf generated apart) go wholly with the surface they
# lie by: each takes the weights of the nearest vertex of the big pieces (v0.171.1, the user: "některé věci se tam jako
# artefakty jen vznášejí" - they stayed where they were while the arm or the bough moved away)
if C.get("stick_pieces", 0) and not MEASURE:
    from mathutils.kdtree import KDTree
    if "piece" not in globals() or len(piece) != len(vco):
        piece = np.full(len(vco), -1, np.int64); piece_size = {}
        for s0 in range(len(vco)):
            if piece[s0] >= 0: continue
            st, n_ = [s0], 0; piece[s0] = s0
            while st:
                i = st.pop(); n_ += 1
                for k in adj[i]:
                    if piece[k] < 0: piece[k] = s0; st.append(k)
            piece_size[s0] = n_
    small = C["stick_pieces"]
    big_idx = [i for i in range(len(vco)) if piece_size[piece[i]] >= small]
    kd = KDTree(len(big_idx))
    for k_, i in enumerate(big_idx): kd.insert(vco[i], k_)
    kd.balance()
    stuck = 0
    for root_, size_ in piece_size.items():
        if size_ >= small: continue
        members = np.where(piece == root_)[0]
        c_ = sum((vco[i] for i in members), Vector()) / len(members)
        src_ = big_idx[kd.find(c_)[1]]
        wts_ = [(names[ge.group], ge.weight) for ge in new.data.vertices[src_].groups]
        for i in members:
            setw(int(i), wts_); limb[i] = limb[src_]
        stuck += 1
    stats["pieces_stuck"] = stuck

# ---- 3d. cut the faces joining an arm to anything below the shoulders, and a leg to the other leg
low_z = min(J[sd]["shoulder"].z for sd in ("L", "R") if "shoulder" in J[sd]) - 0.1 * HEIGHT / 3 if any("elbow" in J[s_] for s_ in J) else -9
bm = bmesh.new(); bm.from_mesh(new.data); bm.faces.ensure_lookup_table()
cut = []
for f in (bm.faces if not MESHY else []):
    ls = {int(limb[v.index]) for v in f.verts}
    if 1 in ls and len(ls) > 1 and min(vco[v.index].z for v in f.verts) < low_z: cut.append(f)
stats["bridges"] = len(cut)
bmesh.ops.delete(bm, geom=cut, context='FACES_ONLY')
bm.to_mesh(new.data); bm.free()

# ---- 3e. (v0.227.2, the user: "dodělej, co nesedí") a skirt over the thighs: Meshy bound all of it to the thighs, so it
# split between the legs like trousers at every step. CFG "skirt": {"core", "out", "top", "full"} (m, rig space): of a
# thigh's weight a vertex keeps all within "core" of the thigh bone, none beyond "out" (smoothly between); what it lets go
# hangs from the hips at the top and, from "top" down to "full", from the nearest of the rig's Tatter chains (spring bones
# that swing), shared between the two chains nearest round the hips and between the two links nearest in height.
if MESHY and C.get("skirt"):
    sk = C["skirt"]
    def sstep(e0, e1, x):
        t_ = max(0.0, min(1.0, (x - e0) / (e1 - e0))); return t_ * t_ * (3 - 2 * t_)
    hipc = segs[C.get("hips", "Hips")][0]
    chains = {}
    for pbn in segs:
        if pbn.startswith("Tatter.") and pbn.count(".") == 2:
            n_, k_ = pbn.split(".")[1:]; chains.setdefault(int(n_), {})[int(k_)] = pbn
    for n_ in chains:
        if C.get("hips", "Hips") not in new.vertex_groups: new.vertex_groups.new(name=C.get("hips", "Hips"))
        for pbn in chains[n_].values():
            if pbn not in new.vertex_groups: new.vertex_groups.new(name=pbn)
    cang = {n_: math.atan2(segs[c[0]][0].y - hipc.y, segs[c[0]][0].x - hipc.x) for n_, c in chains.items()}
    moved_ = 0
    gi = {g.name: g.index for g in new.vertex_groups}
    yr_ = []
    for v in new.data.vertices:
        p = vco[v.index]
        # (v0.228.0) "front": only what hangs in front of this (rig y, his front -y) - the Butcher's apron, not his trousers
        if sk.get("front") is not None and p.y > sk["front"]: continue
        let = 0.0
        for sd in ("L", "R"):
            ln = f"{LEG[0]}.{sd}"
            if ln not in gi: continue
            w = next((ge.weight for ge in v.groups if ge.group == gi[ln]), 0.0)
            if w <= 0.0: continue
            d = seg_dist(p, *segs[ln])
            keep = w * (1.0 - sstep(sk["core"], sk["out"], d))
            if keep < w:
                let += w - keep
                if keep > 1e-4: new.vertex_groups[ln].add([v.index], keep, 'REPLACE')
                else: new.vertex_groups[ln].remove([v.index])
        if let <= 1e-4: continue
        moved_ += 1; yr_.append((p.y, p.z))
        hang = sstep(sk["top"], sk["full"], p.z) if chains else 0.0   # (top > full: 0 at the top, 1 below "full")
        targets = {C.get("hips", "Hips"): let * (1.0 - hang)}
        if hang > 0.0:
            a_ = math.atan2(p.y - hipc.y, p.x - hipc.x)
            near_ = sorted(chains, key=lambda n_: abs((a_ - cang[n_] + math.pi) % (2 * math.pi) - math.pi))[:2]
            da = [abs((a_ - cang[n_] + math.pi) % (2 * math.pi) - math.pi) for n_ in near_]
            share = [1.0, 0.0] if len(near_) < 2 or da[0] + da[1] < 1e-6 else [da[1] / (da[0] + da[1]), da[0] / (da[0] + da[1])]
            for n_, sh in zip(near_, share):
                links = sorted(chains[n_].items())
                zs = [segs[b_][0].z for _, b_ in links]
                # the link the height falls in, shared with the next one down towards its end
                for i_ in range(len(links)):
                    lo = zs[i_ + 1] if i_ + 1 < len(links) else segs[links[i_][1]][1].z
                    if p.z >= lo or i_ == len(links) - 1:
                        f_ = 0.0 if i_ + 1 >= len(links) else max(0.0, min(1.0, (zs[i_] - p.z) / max(zs[i_] - lo, 1e-6)))
                        targets[links[i_][1]] = targets.get(links[i_][1], 0.0) + let * hang * sh * (1.0 - 0.5 * f_)
                        if i_ + 1 < len(links): targets[links[i_ + 1][1]] = targets.get(links[i_ + 1][1], 0.0) + let * hang * sh * 0.5 * f_
                        break
        for tn, tw in targets.items():
            if tw <= 1e-5: continue
            old_ = next((ge.weight for ge in v.groups if ge.group == gi[tn]), 0.0)
            new.vertex_groups[tn].add([v.index], old_ + tw, 'REPLACE')
    stats["skirt"] = moved_
    if yr_: print("SKIRT", moved_, "y", round(min(a for a, _ in yr_), 2), round(max(a for a, _ in yr_), 2), "z", round(min(b for _, b in yr_), 2), round(max(b for _, b in yr_), 2),
                  "chains", {n_: [round(segs[c[0]][0].x, 2), round(segs[c[0]][0].y, 2), round(segs[c[0]][0].z, 2)] for n_, c in chains.items()})

# ---- 3f. (v0.234.0, the user: "Ano, rozhodně" to mending the Ent's crown) CFG "height_blend": {"to", "from", "z": [z0, z1]}:
# of what a vertex hangs on these bones together, the share of "to" goes by height alone - none at z0 (the old split kept
# below it), all at z1 and above, smoothly between; the rest keeps its old ratio among "from" (the first of them where it
# had none). The Ent's crown had these weights from the old body by the nearest surface: islands on the chest among the
# head's boughs (the copies turned to reach forward, v0.169.2) and the lower face on the chest beside the head's eyes. As
# the head nodded the skin tore between them into flat dark beams in the crown.
if C.get("height_blend") and not MEASURE:
    hb_ = C["height_blend"]; to_ = hb_["to"]; fr_ = list(hb_["from"]); z0_, z1_ = hb_["z"]
    for b_ in [to_] + fr_:
        if b_ not in new.vertex_groups: new.vertex_groups.new(name=b_)
    hgi_ = {new.vertex_groups[b_].index: b_ for b_ in [to_] + fr_}
    blended_ = 0
    for v in new.data.vertices:
        z_ = vco[v.index].z
        if z_ <= z0_: continue
        mine_ = {hgi_[ge.group]: ge.weight for ge in v.groups if ge.group in hgi_}
        tot_ = sum(mine_.values())
        if tot_ <= 1e-5: continue
        t_ = min(1.0, (z_ - z0_) / (z1_ - z0_)); t_ = t_ * t_ * (3.0 - 2.0 * t_)
        rest_ = {b_: mine_.get(b_, 0.0) for b_ in fr_}; rs_ = sum(rest_.values())
        if rs_ <= 1e-6: rest_, rs_ = {fr_[0]: 1.0}, 1.0
        want_ = {to_: tot_ * t_}
        for b_ in fr_: want_[b_] = tot_ * (1.0 - t_) * rest_.get(b_, 0.0) / rs_
        if max(abs(w_ - mine_.get(b_, 0.0)) for b_, w_ in want_.items()) > 0.02: blended_ += 1
        for b_, w_ in want_.items():
            if w_ > 1e-4: new.vertex_groups[b_].add([v.index], w_, 'REPLACE')
            elif b_ in mine_: new.vertex_groups[b_].remove([v.index])
    stats["height_blend"] = blended_

# ---- 3g. (v0.235.0, the user: "Ano oprav to" to mending the Ent's roots) CFG "root_blend": {"r", "zmax", "contrast",
# "trunk", "bones"}: the legs' share over the trunk's, below zmax, made smooth in space. The Ent's root legs had it from
# the old body by the nearest surface as a patchwork - each vertex wholly on a leg or wholly on the hips, beside the leg
# bones only some 40 % on the leg - and at every step the roots tore along its seams. Now each vertex takes the average of
# its surroundings within r (gaussian), sharpened by "contrast" [lo, hi] (a share under lo none, over hi whole): which
# roots belong to a leg stays as it was, only the seams between become gradients. A vertex's weight on the other bones
# (the claws hanging by the roots) stays its own; the trunk's part keeps its own hips/spine ratio.
if C.get("root_blend") and not MEASURE:
    from mathutils.kdtree import KDTree
    rb_ = C["root_blend"]; rr_ = rb_["r"]; zmax_ = rb_["zmax"]; clo_, chi_ = rb_["contrast"]
    trunk_ = list(rb_.get("trunk", ("Hips", "Spine")))
    legb_ = {sd: [f"{b_}.{sd}" for b_ in rb_.get("bones", ("UpperLeg", "LowerLeg", "Foot"))] for sd in ("L", "R")}
    allb_ = trunk_ + legb_["L"] + legb_["R"]
    for b_ in allb_:
        if b_ not in new.vertex_groups: new.vertex_groups.new(name=b_)
    col_ = {new.vertex_groups[b_].index: k_ for k_, b_ in enumerate(allb_)}
    nv_ = len(vco)
    Wb_ = np.zeros((nv_, len(allb_)))
    near_ = [i for i in range(nv_) if vco[i].z < zmax_ + rr_]
    for i in near_:
        for ge in new.data.vertices[i].groups:
            if ge.group in col_: Wb_[i, col_[ge.group]] = ge.weight
    tot_ = Wb_.sum(axis=1)
    fr_ = np.where(tot_[:, None] > 1e-6, Wb_ / np.maximum(tot_, 1e-6)[:, None], 0.0)
    src_ = [i for i in near_ if tot_[i] > 1e-5]
    kd_ = KDTree(len(src_))
    for k_, i in enumerate(src_): kd_.insert(vco[i], k_)
    kd_.balance()
    srca_ = np.array(src_)
    nt_ = len(trunk_); nl_ = len(legb_["L"])
    sl_ = {"L": slice(nt_, nt_ + nl_), "R": slice(nt_ + nl_, nt_ + 2 * nl_)}
    def sstep_(e0, e1, x):
        t_ = min(1.0, max(0.0, (x - e0) / (e1 - e0))); return t_ * t_ * (3.0 - 2.0 * t_)
    out_ = {}
    for i in src_:
        if vco[i].z >= zmax_: continue
        hits_ = kd_.find_range(vco[i], rr_)
        if not hits_: continue
        ks_ = np.array([h[1] for h in hits_]); ds_ = np.array([h[2] for h in hits_])
        g_ = np.exp(-(ds_ / (rr_ * 0.5)) ** 2)
        fa_ = (fr_[srca_[ks_]] * g_[:, None]).sum(axis=0) / g_.sum()
        sh_ = {sd: sstep_(clo_, chi_, float(fa_[sl_[sd]].sum())) for sd in ("L", "R")}
        s2_ = sh_["L"] + sh_["R"]
        if s2_ > 1.0: sh_ = {sd: s / s2_ for sd, s in sh_.items()}; s2_ = 1.0
        w_ = np.zeros(len(allb_))
        for sd in ("L", "R"):
            if sh_[sd] <= 0.0: continue
            d_ = fa_[sl_[sd]]; w_[sl_[sd]] = sh_[sd] * d_ / max(d_.sum(), 1e-9)
        own_t_ = fr_[i, :nt_]
        tr_ = own_t_ if own_t_.sum() > 1e-6 else (fa_[:nt_] if fa_[:nt_].sum() > 1e-6 else np.eye(nt_)[0])
        w_[:nt_] = (1.0 - s2_) * tr_ / tr_.sum()
        out_[i] = w_ * tot_[i]
    # (v0.236.0, the user: "Ještě ho dolaď") "smooth": n rounds of averaging each vertex with its mesh neighbours. The
    # contrast above made the average steep again in places - a leg share jumping 0.5-0.7 over one 15-30 cm edge - and
    # the stride still stretched those edges; along the surface the jumps spread into slopes. The vertices above zmax
    # hold still and lead the slope into the rest.
    ns_ = int(rb_.get("smooth", 0))
    if ns_ > 0 and out_:
        ids_ = list(out_.keys()); pos_ = {i: k for k, i in enumerate(ids_)}
        F_ = np.array([out_[i] / max(tot_[i], 1e-9) for i in ids_])
        nb_ = [[(pos_.get(j), j) for j in adj[i] if j in pos_ or tot_[j] > 1e-5] for i in ids_]
        for _ in range(ns_):
            G_ = F_.copy()
            for k, i in enumerate(ids_):
                if not nb_[k]: continue
                acc_ = F_[k].copy()
                for q_, j in nb_[k]: acc_ += F_[q_] if q_ is not None else fr_[j]
                G_[k] = acc_ / (1 + len(nb_[k]))
            F_ = G_
        for k, i in enumerate(ids_): out_[i] = F_[k] * tot_[i]
    changed_ = 0
    for i, w_ in out_.items():
        if np.abs(w_ - Wb_[i]).max() > 0.02: changed_ += 1
        for k_, b_ in enumerate(allb_):
            if w_[k_] > 1e-4: new.vertex_groups[b_].add([i], float(w_[k_]), 'REPLACE')
            elif Wb_[i, k_] > 0.0: new.vertex_groups[b_].remove([i])
    stats["root_blend"] = changed_

# ---- 3h. (v0.236.0, the user: "Ještě ho dolaď") CFG "joint_blend": [{"bones": [limb bones], "at": bone, "R", "r",
# "smooth"}]: the weights round a joint made smooth - within R of the bone's head each vertex takes the gaussian average
# of its surroundings within r, then "smooth" rounds along the mesh, fading back to its own weights from 0.6 R to R.
# The Ent's shoulders: Meshy's arm weights met the old body's chest, shoulder and neck in a seam one edge wide (an arm
# share jumping 0.2 -> 0.7 over 5-20 cm), and the game's swings (-70 to 170 degrees) stretched it into flat sheets.
for jb_ in (C.get("joint_blend") or []) if not MEASURE else []:
    from mathutils.kdtree import KDTree
    c_ = rig.data.bones[jb_["at"]].head_local.copy(); R_ = jb_["R"]; r_ = jb_["r"]
    bn_ = [g.name for g in new.vertex_groups if g.name in rig.data.bones]
    col_ = {new.vertex_groups[b_].index: k_ for k_, b_ in enumerate(bn_)}
    nv_ = len(vco)
    dist_ = np.array([(vco[i] - c_).length for i in range(nv_)])
    srcs_ = np.nonzero(dist_ < R_ + r_)[0]
    Wj_ = {}
    for i in srcs_:
        w_ = np.zeros(len(bn_))
        for ge in new.data.vertices[i].groups:
            if ge.group in col_: w_[col_[ge.group]] = ge.weight
        if w_.sum() > 1e-5: Wj_[int(i)] = w_
    src_ = list(Wj_.keys())
    tot_ = {i: Wj_[i].sum() for i in src_}
    fr_ = {i: Wj_[i] / tot_[i] for i in src_}
    kd_ = KDTree(len(src_))
    for k_, i in enumerate(src_): kd_.insert(vco[i], k_)
    kd_.balance()
    reg_ = [i for i in src_ if dist_[i] < R_]
    F_ = {}
    for i in reg_:
        hits_ = kd_.find_range(vco[i], r_)
        g_ = np.array([np.exp(-(h[2] / (r_ * 0.5)) ** 2) for h in hits_])
        F_[i] = sum(fr_[src_[h[1]]] * g for h, g in zip(hits_, g_)) / g_.sum()
    nb_ = {i: [j for j in adj[i] if j in fr_] for i in reg_}
    for _ in range(int(jb_.get("smooth", 0))):
        G_ = {}
        for i in reg_:
            if not nb_[i]: G_[i] = F_[i]; continue
            acc_ = F_[i].copy()
            for j in nb_[i]: acc_ = acc_ + (F_[j] if j in F_ else fr_[j])
            G_[i] = acc_ / (1 + len(nb_[i]))
        F_ = G_
    changed_ = 0
    mid_ = jb_.get("mid")   # [a, b]: fading out towards the body's middle too, none within |x| a, whole from b (the face)
    for i in reg_:
        t_ = min(1.0, max(0.0, (dist_[i] - 0.6 * R_) / (0.4 * R_))); f_ = 1.0 - t_ * t_ * (3.0 - 2.0 * t_)
        if mid_:
            t_ = min(1.0, max(0.0, (abs(vco[i].x) - mid_[0]) / (mid_[1] - mid_[0]))); f_ *= t_ * t_ * (3.0 - 2.0 * t_)
        w_ = (f_ * F_[i] + (1.0 - f_) * fr_[i]) * tot_[i]
        if np.abs(w_ - Wj_[i]).max() > 0.02: changed_ += 1
        for k_, b_ in enumerate(bn_):
            if w_[k_] > 1e-4: new.vertex_groups[b_].add([i], float(w_[k_]), 'REPLACE')
            elif Wj_[i][k_] > 0.0: new.vertex_groups[b_].remove([i])
    stats.setdefault("joint_blend", []).append(changed_)

# ---- 3i. (v0.237.0, the user: "Proč mi píšeš furt co ještě nesedí místo toho aby sedělo všechno") CFG "smooth_all":
# {"rounds": n}: every vertex's weights averaged with its mesh neighbours' n times over, the whole body. Measured in the
# game through every state of the Ent (TempReadmeMedia.M111_EntStretch) the seams left after the joints' blends lay
# all over - the arms' tops against the crown, the armpits, the spine against the chest twisting, the chest against the
# neck under the face, the crown's branches - each where weights from different sources met one edge wide; along the
# surface every one of them widens at once (only along the mesh: what merely touches does not blend). More is not
# better: the game skins linearly, and a blend of two bones turned far apart (the Ent's arms swing 100-140 degrees off
# the shoulder) folds in on itself - the wider the blend, the more of it folds (the Ent: 12 rounds 84 torn edges in the
# game, 20 rounds 86, 40 rounds 139). Neither did averaging only where the game's own poses tore, nor a bone turning
# halfway between trunk and arm (tried, v0.237.0: both tore more).
if C.get("smooth_all") and not MEASURE:
    sa_ = C["smooth_all"]
    bn_ = [g.name for g in new.vertex_groups if g.name in rig.data.bones]
    gidx_ = {new.vertex_groups[b_].index: k_ for k_, b_ in enumerate(bn_)}
    vgs_ = [new.vertex_groups[b_] for b_ in bn_]
    nv_ = len(new.data.vertices)
    W_ = np.zeros((nv_, len(bn_)))
    for v in new.data.vertices:
        for ge in v.groups:
            k_ = gidx_.get(ge.group)
            if k_ is not None: W_[v.index, k_] = ge.weight
    tot_ = W_.sum(axis=1); has_ = tot_ > 1e-6
    F_ = np.where(has_[:, None], W_ / np.maximum(tot_, 1e-9)[:, None], 0.0)
    E_ = np.asarray(ed).reshape(-1, 2)
    E_ = E_[has_[E_[:, 0]] & has_[E_[:, 1]]]
    deg_ = 1.0 + np.bincount(E_[:, 0], minlength=nv_) + np.bincount(E_[:, 1], minlength=nv_)
    for _ in range(int(sa_["rounds"])):
        S_ = F_.copy()
        np.add.at(S_, E_[:, 0], F_[E_[:, 1]]); np.add.at(S_, E_[:, 1], F_[E_[:, 0]])
        F_ = S_ / deg_[:, None]
    # the 4 strongest kept (the game skins with 4 bones a vertex): what is left out is shared among them here, not cut off there
    Wn_ = F_.copy()
    if Wn_.shape[1] > 4:
        cut_ = np.argsort(-Wn_, axis=1)[:, 4:]
        np.put_along_axis(Wn_, cut_, 0.0, axis=1)
    Wn_ = np.where(has_[:, None], Wn_ / np.maximum(Wn_.sum(axis=1), 1e-9)[:, None] * tot_[:, None], 0.0)
    changed_ = 0
    for i in np.nonzero(has_)[0]:
        i = int(i); row_ = Wn_[i]; old_ = W_[i]
        if np.abs(row_ - old_).max() > 0.02: changed_ += 1
        for k_ in np.nonzero((row_ > 1e-4) | (old_ > 0.0))[0]:
            if row_[k_] > 1e-4: vgs_[k_].add([i], float(row_[k_]), 'REPLACE')
            else: vgs_[k_].remove([i])
    stats["smooth_all"] = changed_

# ---- 4. inverse skinning
skin = {n: rig.pose.bones[n].matrix @ rig.pose.bones[n].bone.matrix_local.inverted() for n in names if n in rig.pose.bones}
rw = rig.matrix_world
unweighted = 0
for v in new.data.vertices:
    acc = Matrix(((0, 0, 0, 0),) * 4); tot = 0.0
    for ge in v.groups:
        n = names[ge.group]
        if ge.weight > 0 and n in skin: acc += skin[n] * ge.weight; tot += ge.weight
    if tot <= 1e-6: unweighted += 1; continue
    v.co = rw @ ((acc * (1.0 / tot)).inverted() @ (rwi @ v.co))
for pb in rig.pose.bones: pb.matrix_basis = Matrix.Identity(4)
bpy.context.view_layer.update()
stats["unweighted"] = unweighted

# ---- tidy: tiny loose islands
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
    if len(comp) < C.get("loose", 40): loose.extend(comp)
bmesh.ops.delete(bm, geom=loose, context='VERTS')
bm.to_mesh(new.data); bm.free()
stats["loose"] = len(loose)

# ---- nooses made, not generated (v0.170.1, the user: "u enta jsou špatně ty oprátky na větvích, jsou prapodivné a
# přerušené"): the generator breaks thin ropes. Under the crown's boughs, where a rope can hang down free of the boughs
# and of the arms, clean nooses are hung - a rope, a knot, a loop - spread round the crown; each goes with the bough it
# hangs from (its weights are that bough's), its texture the bark's there.
if C.get("nooses") and not MEASURE:
    from mathutils.kdtree import KDTree
    nc = C["nooses"]
    me = new.data
    co_ = np.array([v.co for v in me.vertices])
    kd = KDTree(len(co_))
    for i_, q in enumerate(co_): kd.insert(Vector(q), i_)
    kd.balance()
    cx_, cy_ = hips.x, hips.y
    arm_segs = []
    for sd in ("L", "R"):
        names_ = [f"{ARM[0]}.{sd}", f"{ARM[1]}.{sd}", f"{ARM[2]}.{sd}"]
        for bn in names_:
            if bn in rig.data.bones:
                b_ = rig.data.bones[bn]
                arm_segs.append((rig.matrix_world @ b_.head_local, rig.matrix_world @ b_.tail_local))
    def clear_of_arms(p_, r_):
        for a_, b_ in arm_segs:
            ab = b_ - a_; t_ = max(0.0, min(1.0, (p_ - a_).dot(ab) / max(ab.length_squared, 1e-9)))
            if (a_ + ab * t_ - p_).length < r_: return False
        return True
    rng = np.random.default_rng(7)
    cands = []
    for i_ in rng.permutation(len(co_))[:60000]:
        q = Vector(co_[i_])
        rad = ((q.x - cx_) ** 2 + (q.y - cy_) ** 2) ** 0.5
        if not (nc["zmin"] < q.z < nc["zmax"] and nc["rmin"] < rad < nc["rmax"]): continue
        L_ = float(rng.uniform(*nc["length"]))
        ok = True
        for k_ in range(1, 9):
            pt = q - Vector((0, 0, L_ * k_ / 8.0 + 0.15))
            if kd.find(pt)[2] < nc.get("free", 0.3) or not clear_of_arms(pt, nc.get("arms", 1.3)): ok = False; break
        if ok: cands.append((i_, L_))
    # spread: farthest point sampling round the crown
    chosen = []
    while cands and len(chosen) < nc["count"]:
        if not chosen: chosen.append(cands[len(cands) // 2]); continue
        best_ = max(cands, key=lambda c_: min((Vector(co_[c_[0]]) - Vector(co_[o[0]])).length for o in chosen))
        if min((Vector(co_[best_[0]]) - Vector(co_[o[0]])).length for o in chosen) < nc.get("apart", 0.8): break
        chosen.append(best_)
    # the ropes' colour: a dark grey texel of the bark (the texel at the bough could be a crimson leaf or a pale knot)
    bark_uv = None
    uvd_ = me.uv_layers.active.data
    for f in me.polygons:
        r_, g_, b_ = face_rgb(f)
        if 0.12 < (r_ + g_ + b_) / 3 < 0.22 and max(r_, g_, b_) - min(r_, g_, b_) < 0.04:
            bark_uv = sum((uvd_[l].uv for l in f.loop_indices), Vector((0, 0))) / f.loop_total
            break
    n_before = len(me.polygons)
    bm = bmesh.new(); bm.from_mesh(me)
    uv_l = bm.loops.layers.uv.active
    dl = bm.verts.layers.deform.verify()
    bm.verts.ensure_lookup_table()
    made = 0
    srcs = []
    for i_, L_ in chosen:                                    # (read before any vertex is added: the index goes stale)
        src_v = bm.verts[i_]
        srcs.append((i_, L_, bark_uv.copy() if bark_uv is not None else (next(iter(src_v.link_loops))[uv_l].uv.copy() if src_v.link_loops else None), dict(src_v[dl])))
    # (v0.170.2, the user: "a udělej ty oprátky ohebnější") Each noose hangs on a chain of three bones of its own -
    # Tatter.N.0 (the upper rope), .1 (the lower rope), .2 (the knot and the loop) - from the bone of its bough: the
    # level kit swings every Tatter chain on SpringBones, so the ropes sway and bend.
    group_names = [g.name for g in new.vertex_groups]
    chains_ = []
    if nc.get("swing", True):
        base_ = len({b.name.split(".")[1] for b in rig.data.bones if b.name.startswith("Tatter.")})
        with bpy.context.temp_override(active_object=rig, object=rig, selected_objects=[rig]):
            bpy.context.view_layer.objects.active = rig
            bpy.ops.object.mode_set(mode='EDIT')
            ebs = rig.data.edit_bones
            for k_, (i_, L_, src_uv, wts) in enumerate(srcs):
                top_r = rwi @ Vector(co_[i_])
                parent_name = group_names[max(wts, key=wts.get)] if wts else "Chest"
                drop_ = L_ + 0.12 + 2 * nc.get("loop", 0.2)
                pts_ = [top_r, top_r - Vector((0, 0, L_ * 0.5)), top_r - Vector((0, 0, L_)), top_r - Vector((0, 0, drop_))]
                prev = ebs.get(parent_name)
                bns = []
                for q in range(3):
                    eb = ebs.new(f"Tatter.{base_ + k_}.{q}")
                    eb.head = pts_[q]; eb.tail = pts_[q + 1]
                    eb.parent = prev; eb.use_connect = q > 0; eb.use_deform = True
                    prev = eb; bns.append(eb.name)
                chains_.append(bns)
            bpy.ops.object.mode_set(mode='OBJECT')

        for bns in chains_:
            for bn in bns: new.vertex_groups.new(name=bn)
    def bone_weights(k_, q, wts):
        if not chains_: return wts
        return {new.vertex_groups[chains_[k_][q]].index: 1.0}
    for nk_, (i_, L_, src_uv, wts) in enumerate(srcs):
        top = Vector(co_[i_])
        yaw = float(rng.uniform(0, math.pi))
        ring_r, rope_r, n_ = nc.get("loop", 0.2), nc.get("rope", 0.035), 6
        # the path: down from the bough to the knot (in short pieces, to bend), the knot, then round the loop
        path = [top + Vector((0, 0, 0.05))] + [top - Vector((0, 0, L_ * f_ / 6.0)) for f_ in range(1, 7)]
        knot_z = top.z - L_
        centre = Vector((top.x, top.y, knot_z - 0.12 - ring_r))
        ax = Vector((math.cos(yaw), math.sin(yaw), 0))
        loop_pts = [centre + ax * (ring_r * math.sin(a_)) + Vector((0, 0, ring_r * math.cos(a_))) for a_ in np.linspace(0, 2 * math.pi, 15)]
        segments = [(path, rope_r, None), ([top - Vector((0, 0, L_ - 0.02)), top - Vector((0, 0, L_ + 0.16))], rope_r * 1.9, 2), (loop_pts, rope_r, 2)]
        for pts, rr, seg_q in segments:
            rings = []
            for k_, c_ in enumerate(pts):
                d_ = (pts[min(k_ + 1, len(pts) - 1)] - pts[max(k_ - 1, 0)]).normalized()
                u_ = d_.orthogonal().normalized(); v_ = d_.cross(u_)
                ring = [bm.verts.new(c_ + (u_ * math.cos(2 * math.pi * j_ / n_) + v_ * math.sin(2 * math.pi * j_ / n_)) * rr) for j_ in range(n_)]
                q_ = seg_q if seg_q is not None else (0 if (top.z - c_.z) < L_ * 0.5 else 1)
                for vv in ring:
                    for g_, w_ in bone_weights(nk_, q_, wts).items(): vv[dl][g_] = w_
                rings.append(ring)
            for a_, b_ in zip(rings, rings[1:]):
                for j_ in range(n_):
                    f = bm.faces.new((a_[j_], a_[(j_ + 1) % n_], b_[(j_ + 1) % n_], b_[j_]))
                    if src_uv is not None:
                        for lp in f.loops: lp[uv_l].uv = src_uv
        made += 1
    bm.to_mesh(me); bm.free()
    noose_faces = set(range(n_before, len(me.polygons)))
    stats["nooses"] = made

# ---- 5. material slots: 0 ink (the texture under it), 1 crimson (whole red areas, not the texture's speckle), 2 eyes
eyes = C.get("eyes")                                   # ((x, y, z), radius) round the glowing eyes, or None
slot = []
noose_faces = globals().get("noose_faces", set())
for f in new.data.polygons:
    if f.index in noose_faces: slot.append(0); continue
    r, g, b = face_rgb(f)
    red = r > C.get("red_min", 0.16) and r > C.get("red_ratio", 3.0) * max(g, b)
    if red and eyes and (rwi @ f.center - Vector(eyes[0])).length < eyes[1] and r > C.get("eye_min", 0.3): slot.append(2)
    elif any((rwi @ f.center - Vector(c_)).length < r_ and lo_ < (r + g + b) / 3 < hi_ and r - b > (p_[0] if p_ else 0.05)
             for c_, r_, lo_, hi_, *p_ in C.get("paint_crimson", [])): slot.append(3)   # painted crimson (a rope the game shows red)
    else: slot.append(1 if red else 0)
painted = {i for i, x in enumerate(slot) if x == 3}
slot = [1 if x == 3 else x for x in slot]
bm = bmesh.new(); bm.from_mesh(new.data); bm.faces.ensure_lookup_table()
for _ in range(3):
    nxt = list(slot)
    for f in bm.faces:
        if slot[f.index] != 1 or f.index in painted: continue
        nb = {o.index for e in f.edges for o in e.link_faces if o.index != f.index}
        if nb and sum(1 for i in nb if slot[i] != 0) < 0.6 * len(nb): nxt[f.index] = 0
    slot = nxt
bm.free()
new.data.materials.clear()
for suffix in ("Ink", "Crimson", "Eyes"):
    nm = NAME + suffix
    new.data.materials.append(bpy.data.materials.get(nm) or bpy.data.materials.new(nm))
new.data.polygons.foreach_set("material_index", slot)
stats["slots_ink_crimson_eyes"] = [slot.count(i) for i in range(3)]

# ---- bind in place of the old body, keep the rig's other parts (weapons, props), export
for o in olds:
    o.hide_set(True); o.hide_render = True; o.name = o.name + "Old"; o.data.name = o.name
new.parent = rig
new.modifiers.new("Armature", 'ARMATURE').object = rig
new.name = new.data.name = NAME
bpy.ops.wm.save_as_mainfile(filepath=ROOT + "\\ArtSource\\" + NAME + "AI.blend")
if C.get("export", True):
    sel = [rig, new] + [bpy.data.objects[n] for n in C.get("keep", [])]
    for o in bpy.context.scene.objects: o.select_set(o in sel)
    with bpy.context.temp_override(active_object=rig, selected_objects=sel):
        bpy.ops.export_scene.fbx(filepath=ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\" + NAME + ".fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True, path_mode='STRIP')
stats.update(tris=sum(len(p.vertices) - 2 for p in new.data.polygons), verts=len(new.data.vertices), scale=round(float(s), 4))
print("RESULT", json.dumps(stats))
