# (v0.217.1, the user: "pořád nesedí v ruce a ruka je nějaká přerušená") The Reaper's claws on his finger bones.
# reaper_ai_fit.py gave every vertex of the generated hand to the Hand bone ("the generated fingers don't lie along the
# rig's finger bones"): the claws stood open whatever the game curled, and the rig's finger bones hung 10-20 cm past
# the visible fingertips - the game closed its fist (and put the scythe's snath) in the air beyond the claws.
# Here each claw is found on the mesh as a branch of the hand (cut ever further from the wrist, the parts that reach
# far stand apart one by one: where a claw's part first stands alone is its knuckle), the finger bones are laid along
# the four longest (rest pose: the mesh does not move) and each claw's vertices are weighted to its three bones.
#   blender -b --python ArtSource/reaper_fingers.py      (works on ArtSource/ReaperAI.blend, exports Reaper.fbx)
import bpy, heapq, json
import numpy as np
from mathutils import Vector

ROOT = r"C:\Dev\CrimsonVeil"
bpy.ops.wm.open_mainfile(filepath=ROOT + r"\ArtSource\ReaperAI.blend")
rig = bpy.data.objects["ReaperRig"]; me = bpy.data.objects["Reaper"]; scythe = bpy.data.objects["Scythe"]
names = [g.name for g in me.vertex_groups]
co = np.array([me.matrix_world @ v.co for v in me.data.vertices])
dom = []
for v in me.data.vertices:
    best = max(v.groups, key=lambda g: g.weight, default=None)
    dom.append(names[best.group] if best else "")
ed = np.empty(len(me.data.edges) * 2, np.int32); me.data.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
adj = [[] for _ in range(len(co))]
for a, b in ed.tolist(): adj[a].append(b); adj[b].append(a)
rwi = rig.matrix_world.inverted()
JOINT = (0.36, 0.68)     # the two finger joints, shares of a claw's length from its knuckle
BLEND = 0.015            # metres eased across a joint

def parts(cut):
    seen = set(); out = []
    for v0 in cut:
        if v0 in seen: continue
        st = [v0]; seen.add(v0); c = []
        while st:
            v = st.pop(); c.append(v)
            for o in adj[v]:
                if o in cut and o not in seen: seen.add(o); st.append(o)
        out.append(c)
    return out

report = {}; plans = {}
for side in ("L", "R"):
    # (with the claws already on their bones from an earlier run: run again it finds the same)
    hand = set(i for i, d in enumerate(dom) if d == "Hand." + side or d.startswith(f"Finger.{side}."))
    fore = set(i for i, d in enumerate(dom) if d == "LowerArm." + side)
    seeds = [i for i in hand if any(j in fore for j in adj[i])]
    dist = {i: 0.0 for i in seeds}
    pq = [(0.0, i) for i in seeds]
    while pq:
        d, i = heapq.heappop(pq)
        if d > dist.get(i, 9e9): continue
        for j in adj[i]:
            if j not in hand: continue
            nd = d + float(np.linalg.norm(co[i] - co[j]))
            if nd < dist.get(j, 9e9): dist[j] = nd; heapq.heappush(pq, (nd, j))
    dmax = max(dist.values())
    steps = list(np.arange(0.02, dmax, 0.005))
    cuts = [parts(set(i for i, d in dist.items() if d > t)) for t in steps]
    # the far tips: the farthest vertex of a part reaching at least 0.7 of the hand's reach
    tips = set()
    for comps in cuts:
        for c in comps:
            far = max(c, key=lambda i: dist[i])
            if dist[far] >= 0.7 * dmax: tips.add(far)
    # the four reaching furthest that stand alone somewhere: each one's knuckle is the first cut where its part holds
    # no other of them
    # (a claw's tip forks in a few vertices: tips under 2.5 cm apart are one claw's, the farthest kept)
    chosen = []
    for t in sorted(tips, key=lambda t: -dist[t]):
        if all(np.linalg.norm(co[t] - co[o]) > 0.025 for o in chosen): chosen.append(t)
    claws = []
    for tip in chosen:
        for t, comps in zip(steps, cuts):
            own = next((c for c in comps if tip in c), None)
            if own is None: break
            others = [o for o in chosen if o != tip and o in set(own)]
            if not others:
                if dist[tip] - t >= 0.1: claws.append({"tip": tip, "own": set(own), "d0": t, "d1": dist[tip]})
                break
        if len(claws) == 4: break
    if len(claws) < 4: raise Exception(f"{side}: only {len(claws)} claws found")
    for c in claws:
        def ring(t):
            sel = [i for i in c["own"] if abs(dist[i] - t) < 0.01]
            if not sel: sel = [min(c["own"], key=lambda i: abs(dist[i] - t))]
            return Vector(co[sel].mean(axis=0))
        L = c["d1"] - c["d0"]
        c["pts"] = [ring(c["d0"] + 0.008), ring(c["d0"] + L * JOINT[0]), ring(c["d0"] + L * JOINT[1]), Vector(co[c["tip"]])]
        c["dist"] = {i: dist[i] for i in c["own"]}
    # (in the rig's own order across the hand: its old finger 0 lay that way from its finger 3)
    old0 = rig.matrix_world @ rig.data.bones[f"Finger.{side}.0.0"].head_local
    old3 = rig.matrix_world @ rig.data.bones[f"Finger.{side}.3.0"].head_local
    across = (old0 - old3).normalized()
    claws.sort(key=lambda c: -c["pts"][0].dot(across))
    import os
    # (the right hand's claws in the other order: in the rig's order its fist curled out, away from the body - checked
    # in Unity by the fingertips' way at a quarter fist)
    if side in os.environ.get("REAPER_FINGERS_FLIP", "R").split(","): claws.reverse()
    # the hand bone from the wrist (where the hand's part leaves the forearm's) to the knuckles: the generated hand lay
    # 6 cm up the forearm from the rig's and its claws ran across the rig's hand bone - the game's fist (worked out
    # from the hand bone to the knuckles) curled them the wrong way
    claws_wrist = Vector(co[seeds].mean(axis=0))
    claws[0]["wrist"] = claws_wrist
    plans[side] = claws
    report[side] = {"dmax": round(dmax, 3), "claws": [{"len": round(c["d1"] - c["d0"], 3), "verts": len(c["own"]),
                    "pts": [[round(x, 3) for x in p] for p in c["pts"]]} for c in claws]}

# ---- the finger bones along the claws (rest pose; the mesh stays where it is)
bpy.context.view_layer.objects.active = rig
for o in bpy.context.scene.objects: o.select_set(o is rig)
bpy.ops.object.mode_set(mode='EDIT')
eb = rig.data.edit_bones
for side, claws in plans.items():
    hb = eb[f"Hand.{side}"]
    hb.use_connect = False
    knuckles = sum((c["pts"][0] for c in claws), Vector()) / len(claws)
    hb.head = rwi @ claws[0]["wrist"]; hb.tail = rwi @ knuckles
    for i, c in enumerate(claws):
        p = [rwi @ q for q in c["pts"]]
        for k in range(3):
            b = eb[f"Finger.{side}.{i}.{k}"]
            b.use_connect = False
            b.head = p[k]; b.tail = p[k + 1]
bpy.ops.object.mode_set(mode='OBJECT')

# ---- each claw's vertices to its bones, eased across the joints (the knuckle from the hand)
def group(name):
    return me.vertex_groups.get(name) or me.vertex_groups.new(name=name)
def ramp(x):
    return min(1.0, max(0.0, x / BLEND + 0.5))
for side, claws in plans.items():
    hg = group(f"Hand.{side}")
    for i, c in enumerate(claws):
        L = c["d1"] - c["d0"]
        b0, b1, b2 = c["d0"], c["d0"] + L * JOINT[0], c["d0"] + L * JOINT[1]
        gs = [group(f"Finger.{side}.{i}.{k}") for k in range(3)]
        for vi, d in c["dist"].items():
            w = [ramp(d - b0) * (1 - ramp(d - b1)), ramp(d - b1) * (1 - ramp(d - b2)), ramp(d - b2)]
            wh = 1.0 - ramp(d - b0)
            tot = sum(w) + wh
            for g in list(me.data.vertices[vi].groups):
                me.vertex_groups[g.group].remove([vi])
            if wh > 1e-4: hg.add([vi], wh / tot, 'REPLACE')
            for k in range(3):
                if w[k] > 1e-4: gs[k].add([vi], w[k] / tot, 'REPLACE')

bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\ReaperAI.blend")
if globals().get("EXPORT", True):
    sel = [rig, me, scythe]
    for o in bpy.context.scene.objects: o.select_set(o in sel)
    bpy.context.view_layer.objects.active = rig
    with bpy.context.temp_override(active_object=rig, selected_objects=sel):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\Reaper.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True, path_mode='STRIP')
print("RESULT " + json.dumps(report))
