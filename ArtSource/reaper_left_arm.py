# (v0.219.2, the user: "smrtka mi přijde, že má přerušené ruce") The Reaper's left forearm and sleeve on his left arm's
# bones. reaper_ai_fit.py found the bare forearm bone per side by its pale colour; on the left it found little (the
# hourglass hangs before it), so the left forearm and its sleeve kept the old body's weights - the spine's: 153
# vertices 57-72 cm out from his middle at the forearm's height, 7 on LowerArm.L against 362 on LowerArm.R (the right
# arm has none of the spine's out there). As he raised the arm the hand went with it and the forearm stayed by his
# chest: the arm looked cut through at the wrist.
# Here the trunk's vertices out on the left arm (as far from his middle as the right arm's forearm lies, near the left
# arm's bones) go to the left upper arm and forearm by which of the two is nearer, eased across the elbow - as
# ai_fit.py weights an arm. The left hand and its claws (reaper_fingers.py) keep theirs.
#   blender -b --python ArtSource/reaper_left_arm.py      (works on ArtSource/ReaperAI.blend, exports Reaper.fbx)
#   DRY=1 in the environment: only report.
import bpy, json, os
import numpy as np

ROOT = r"C:\Dev\CrimsonVeil"
DRY = os.environ.get("DRY") == "1"
OUT = 0.5             # metres out from his middle (x) where only the arm lies at the arm's height
REACH = 0.18          # metres from the left arm's bones
BLEND = 0.06          # metres eased across the seam
SEAM = 0.115          # metres above the elbow where the forearm's vertices end (the right arm's: 2.03 against 1.92)
TRUNK = ("Spine", "Chest", "Hips", "Neck", "Shoulder.L")

bpy.ops.wm.open_mainfile(filepath=ROOT + r"\ArtSource\ReaperAI.blend")
rig = bpy.data.objects["ReaperRig"]; me = bpy.data.objects["Reaper"]; scythe = bpy.data.objects["Scythe"]
names = [g.name for g in me.vertex_groups]
co = np.array([me.matrix_world @ v.co for v in me.data.vertices])
def head(n): return np.array(rig.matrix_world @ rig.data.bones[n].head_local)
def seg_d(p, a, b):
    ab = b - a; t = np.clip((p - a) @ ab / ab.dot(ab), 0, 1)
    return np.linalg.norm(a + t[:, None] * ab - p, axis=1)
dom = []
for v in me.data.vertices:
    b = max(v.groups, key=lambda g: g.weight, default=None)
    dom.append(names[b.group] if b else "")
dom = np.array(dom)

report = {}
for sd, sx in (("L", 1), ("R", -1)):
    sh, el, wr = head("UpperArm." + sd), head("LowerArm." + sd), head("Hand." + sd)
    du, dl = seg_d(co, sh, el), seg_d(co, el, wr)
    pick = (co[:, 0] * sx > OUT) & (np.minimum(du, dl) < REACH) & np.isin(dom, [t.replace(".L", "." + sd) for t in TRUNK])
    report["trunk_out_on_arm_" + sd] = int(pick.sum())
    if sd != "L": continue
    idx = np.nonzero(pick)[0]
    up = lo = mix = 0
    plan = []
    for i in idx:
        # (by height, as the right arm is weighted: its forearm's vertices reach 11 cm above the elbow, its upper arm's
        # begin there - by distance alone the short forearm bone, 12 cm, left all but none half and half)
        k = min(1.0, max(0.0, (el[2] + SEAM + BLEND / 2 - co[i][2]) / BLEND))   # 1: the forearm's
        if k >= 1.0: w = [("LowerArm.L", 1.0)]; lo += 1
        elif k <= 0.0: w = [("UpperArm.L", 1.0)]; up += 1
        else: w = [("LowerArm.L", k), ("UpperArm.L", 1 - k)]; mix += 1
        plan.append((int(i), w))
    report["to_upper"] = up; report["to_forearm"] = lo; report["eased"] = mix
    if not DRY:
        for i, w in plan:
            v = me.data.vertices[i]
            for g in list(v.groups): me.vertex_groups[g.group].remove([i])
            for n, x in w:
                if x > 1e-4: me.vertex_groups[n].add([i], x, 'REPLACE')

if not DRY:
    bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\ReaperAI.blend")
    sel = [rig, me, scythe]
    for o in bpy.context.scene.objects: o.select_set(o in sel)
    bpy.context.view_layer.objects.active = rig
    with bpy.context.temp_override(active_object=rig, selected_objects=sel):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\Reaper.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True, path_mode='STRIP')
print("RESULT " + json.dumps(report))
