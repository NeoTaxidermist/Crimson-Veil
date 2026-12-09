# Where a character's skin tears: the edges a test pose stretches to more than twice their length (and by more than
# 15 cm), grouped by place and by the bones the two ends hang on. For comparing a fit before and after (v0.233.0,
# the Ent: 930 such edges before Meshy's arms, 538 after).
#   blender -b <path.blend> --python ArtSource/weight_stretch.py -- <rig> <mesh> [legs|walk|walkb|pose=Bone:deg,...]
# "legs": a stride instead (hips, spine and the leg bones; the Ent's root legs are its trunk), each bone about its own X;
# "walk": the Ent's stride as the game turns it (about the body's lateral axis, the game's angles)
import bpy, json, sys, numpy as np
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
rig = bpy.data.objects[args[0] if args else "EntRig"]; me = bpy.data.objects[args[1] if len(args) > 1 else "Ent"]
dg = bpy.context.evaluated_depsgraph_get()
def coords():
    dg.update()
    ev = me.evaluated_get(dg); m = ev.to_mesh()
    c = np.array([tuple(me.matrix_world @ v.co) for v in m.vertices]); ev.to_mesh_clear(); return c
for pb in rig.pose.bones: pb.rotation_mode = 'XYZ'; pb.rotation_euler = (0, 0, 0)
rest = coords()
# the arms forward and in, the head nodding, the chest turning a little
pose = {"UpperArm.L": (0.45, 0, 0.3), "LowerArm.L": (0.5, 0, 0), "Hand.L": (0.4, 0, 0),
        "UpperArm.R": (0.45, 0, -0.3), "LowerArm.R": (0.5, 0, 0), "Hand.R": (0.4, 0, 0),
        "Head": (0.2, 0.15, 0), "Chest": (0.12, 0, 0.1), "Shoulder.L": (0, 0, 0.15), "Shoulder.R": (0, 0, -0.15)}
if "legs" in args:
    pose = {"Hips": (0.1, 0, 0.1), "Spine": (0.1, 0.05, 0), "UpperLeg.L": (0.45, 0, 0), "LowerLeg.L": (0.5, 0, 0),
            "Foot.L": (0.3, 0, 0), "UpperLeg.R": (-0.35, 0, 0), "LowerLeg.R": (0.4, 0, 0), "Foot.R": (-0.2, 0, 0)}
if "walk" in args or "walkb" in args:
    # (v0.235.0) the game's own stride at its fullest (Ent.cs EntPose: thighs +-18 degrees, the knee behind 20, the
    # spine 3), each about the body's lateral axis as RigJoint turns them; "walkb" (v0.236.0) the other half-step
    import math
    from mathutils import Quaternion, Vector
    pose = {}
    st = -1.0 if "walkb" in args else 1.0
    for n, deg in (("UpperLeg.L", 18.0 * st), ("UpperLeg.R", -18.0 * st), ("LowerLeg.R" if st > 0 else "LowerLeg.L", -20.0),
                   ("Spine", 3.0)):
        if n not in rig.pose.bones: continue
        pb = rig.pose.bones[n]; pb.rotation_mode = 'QUATERNION'
        ax = (pb.bone.matrix_local.to_3x3().inverted() @ Vector((1.0, 0.0, 0.0))).normalized()
        pb.rotation_quaternion = Quaternion(ax, math.radians(deg))
if any(a.startswith("pose=") for a in args):
    # (v0.236.0) any pose: "pose=Bone:degrees,..." each about the body's lateral axis (the game's arm swings: the Ent's
    # front arm -70 to 170 degrees)
    import math
    from mathutils import Quaternion, Vector
    pose = {}
    for p in next(a for a in args if a.startswith("pose="))[5:].split(","):
        n, deg = p.split(":")
        if n not in rig.pose.bones: continue
        pb = rig.pose.bones[n]; pb.rotation_mode = 'QUATERNION'
        ax = (pb.bone.matrix_local.to_3x3().inverted() @ Vector((1.0, 0.0, 0.0))).normalized()
        pb.rotation_quaternion = Quaternion(ax, math.radians(float(deg)))
for n, r in pose.items():
    if n in rig.pose.bones: rig.pose.bones[n].rotation_euler = r
posed = coords()
ed = np.array([tuple(e.vertices) for e in me.data.edges])
l0 = np.linalg.norm(rest[ed[:, 0]] - rest[ed[:, 1]], axis=1)
l1 = np.linalg.norm(posed[ed[:, 0]] - posed[ed[:, 1]], axis=1)
bad = (l1 / np.maximum(l0, 1e-5) > 2.0) & (l1 - l0 > 0.15)
gi = {g.index: g.name for g in me.vertex_groups}
def top(vi):
    gs = sorted(((g.weight, gi[g.group]) for g in me.data.vertices[vi].groups), reverse=True)
    return gs[0][1] if gs else "-"
rw = rig.matrix_world.inverted()
cells = {}
for k in np.nonzero(bad)[0]:
    a, b = ed[k]
    p = rw @ me.matrix_world @ ((me.data.vertices[a].co + me.data.vertices[b].co) * 0.5)
    c = cells.setdefault((round(p.x / 0.6), round(p.z / 0.6)), {"n": 0, "pairs": {}, "dmax": 0.0})
    pr = "|".join(sorted((top(a), top(b))))
    c["n"] += 1; c["pairs"][pr] = c["pairs"].get(pr, 0) + 1; c["dmax"] = max(c["dmax"], float(l1[k] - l0[k]))
print("STRETCH", json.dumps({"edges_bad": int(bad.sum()), "edges": len(ed), "extra_len": round(float((l1 - l0)[bad].sum()), 1)}))
for (cx, cz), c in sorted(cells.items(), key=lambda kv: -kv[1]["n"])[:14]:
    prs = sorted(c["pairs"].items(), key=lambda kv: -kv[1])[:3]
    print("CELL x %.1f z %.1f n %d dmax %.2f %s" % (cx * 0.6, cz * 0.6, c["n"], c["dmax"], prs))
