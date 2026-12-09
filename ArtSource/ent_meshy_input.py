# What Meshy's auto-rigging is shown of the Ent (v0.233.0): Meshy takes no words, only a model and its height, and
# rigs a humanoid. The Ent is one below its crown - root legs, a trunk, two bough arms with claws, a face - but the crown
# spreads 10 m across above its shoulders, and the boughs at shoulder height would read as more arms. So Meshy gets the
# figure alone: everything below the shoulders, the arms, and the head (the trunk's core up to the top of the face);
# loose leaves and chips go. Cut from the fitted mesh in rig space (ai_fit.py step 1, before the crown is cloned), so
# ent_ai_fit.py's "meshy_box" (printed here) sets Meshy's rig back where it belongs; the crown takes the head's weight
# there ("meshy_far").
#   blender -b --python ArtSource/ent_meshy_input.py   -> ArtSource/ai/ent_meshy_in.glb
#   meshy rigging create --model-url ent_meshy_in.glb --height-meters <height printed> ...
import json
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ent_ai_fit.py", encoding="utf-8").read().split("exec(open(")[0])
src_ = open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read()
exec(src_[:src_.index("# A crown that the generator made flat")])

BELOW = 4.9                     # everything under this height (rig space, m) is the figure
HEAD = {"x": 0.95, "y": (-1.7, 1.0), "top": 7.3}   # the head: the trunk's core up to the top of the face
ARM_R, ARM_TOP = 0.9, 5.9       # the bough arms: this near their bones, not above this height
MIN_PIECE = 500                 # loose pieces under this many vertices (leaves, chips) go

arms = []
for sd in ("L", "R"):
    jj = C["joints"][sd]
    tip_ = Vector(jj["tip"]); tip_ = tip_ + (tip_ - Vector(jj["wrist"])).normalized() * 0.6
    pts_ = [Vector(jj["shoulder"]), Vector(jj["elbow"]), Vector(jj["wrist"]), tip_]
    arms += list(zip(pts_, pts_[1:]))
def arm_dist(p):
    best = 9.0
    for a_, b_ in arms:
        ab = b_ - a_; t_ = max(0.0, min(1.0, (p - a_).dot(ab) / max(ab.length_squared, 1e-9)))
        best = min(best, (a_ + ab * t_ - p).length)
    return best

bm = bmesh.new(); bm.from_mesh(new.data); bm.faces.ensure_lookup_table()
drop = []
for f in bm.faces:
    c_ = f.calc_center_median()
    keep = (c_.z < BELOW
            or (c_.z < ARM_TOP and arm_dist(c_) < ARM_R)
            or (abs(c_.x) < HEAD["x"] and HEAD["y"][0] < c_.y < HEAD["y"][1] and c_.z < HEAD["top"]))
    if not keep: drop.append(f)
bmesh.ops.delete(bm, geom=drop, context='FACES')
# the loose pieces left
bm.verts.ensure_lookup_table()
seen, pieces = set(), []
for v0 in bm.verts:
    if v0.index in seen: continue
    comp, st = [], [v0]; seen.add(v0.index)
    while st:
        v = st.pop(); comp.append(v)
        for e in v.link_edges:
            o = e.other_vert(v)
            if o.index not in seen: seen.add(o.index); st.append(o)
    pieces.append(comp)
gone = [v for comp in pieces if len(comp) < MIN_PIECE for v in comp]
bmesh.ops.delete(bm, geom=gone, context='VERTS')
bm.to_mesh(new.data); bm.free()

co = np.array([tuple(v.co) for v in new.data.vertices])
box = [[round(float(x), 4) for x in co.min(axis=0)], [round(float(x), 4) for x in co.max(axis=0)]]
np.save(SCRATCH + "\\ent_meshy_in.npy", co[::7])
for o in bpy.context.scene.objects: o.select_set(o is new)
with bpy.context.temp_override(active_object=new, selected_objects=[new]):
    bpy.ops.export_scene.gltf(filepath=ROOT + "\\ArtSource\\ai\\ent_meshy_in.glb", use_selection=True, export_format='GLB')
print("ENT_MESHY_IN", json.dumps({"box": box, "height": round(box[1][2] - box[0][2], 3), "verts": len(co),
                                   "pieces_kept": sum(1 for p in pieces if len(p) >= MIN_PIECE), "pieces_dropped": sum(1 for p in pieces if len(p) < MIN_PIECE)}))
