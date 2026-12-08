# (v0.225.0, the user: "a to nejsou ruce ale pahýly") The finger bones laid into the fingers ai_fit.py weighted.
# ai_fit.py gave a generated hand's vertices to the rig's finger bones by where they lie on the hand (the knuckles at
# 45 % of it, the joints at 65 and 82 %) - but left the bones where the old rig had them: 11-28 cm past the visible
# fingertips. Every curl of a finger then swung its skin round a point outside the hand, and a fist (or a hand closed on
# a haft) tore into shards: a stump. (The Reaper had the same, mended on its own by reaper_fingers.py.)
# Here each finger's joints are found in its own skin: where each of its three weighted parts begins along the finger,
# the middle of the finger there. The bones go there (rest pose, the weights stay: the body is the same at rest).
#   blender -b --python ArtSource/boss_fingers.py -- Executioner Butcher Jester PlagueDoctor
import bpy, sys, json
import numpy as np
from mathutils import Vector

ROOT = r"C:\Dev\CrimsonVeil"
CFG = {
    "Executioner": ("ExecutionerRig", ["Axe"]),
    "Butcher": ("ButcherRig", ["Cleaver", "MeatHook", "Carcass", "MeatChunk"]),
    "Jester": ("JesterRig", ["Knife", "Marotte"]),
    "PlagueDoctor": ("PlagueRig", ["Cane", "Censer"]),
    "ShieldMonk": ("ShieldMonkRig", ["Shield", "Flail", "FlailHead"] + [f"FlailLink.{i}" for i in range(6)]),
    "Wraith": ("WraithRig", []),
    "HangedMan": ("HangedManRig", []),
}
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
EXPORT = "noexport" not in args
names = [a for a in args if a in CFG]

report = {}
for NAME in names:
    rigname, keep = CFG[NAME]
    bpy.ops.wm.open_mainfile(filepath=ROOT + "\\ArtSource\\" + NAME + "AI.blend")
    rig = bpy.data.objects[rigname]; me = bpy.data.objects[NAME]
    gnames = [g.name for g in me.vertex_groups]
    mw = me.matrix_world
    co = np.array([tuple(mw @ v.co) for v in me.data.vertices])
    dom = []
    for v in me.data.vertices:
        best = max(v.groups, key=lambda g: g.weight, default=None)
        dom.append(gnames[best.group] if best else "")
    dom = np.array(dom)
    ed = np.empty(len(me.data.edges) * 2, np.int32); me.data.edges.foreach_get("vertices", ed); ed = ed.reshape(-1, 2)
    rwi = rig.matrix_world.inverted()
    rep = {}
    plan = {}
    for side in ("L", "R"):
        if f"Hand.{side}" not in rig.data.bones: continue
        handb = rig.data.bones[f"Hand.{side}"]
        wrist = rig.matrix_world @ handb.head_local
        # the wrist in the skin: the hand's points touching the forearm's
        hand_m = np.array([d == f"Hand.{side}" or d.startswith(f"Finger.{side}.") or d.startswith(f"Thumb.{side}.") for d in dom])
        fore_m = dom == f"LowerArm.{side}"
        touch = (hand_m[ed[:, 0]] & fore_m[ed[:, 1]]) | (hand_m[ed[:, 1]] & fore_m[ed[:, 0]])
        seeds = np.unique(np.concatenate([ed[touch][:, 0][hand_m[ed[touch][:, 0]]], ed[touch][:, 1][hand_m[ed[touch][:, 1]]]]))
        if len(seeds) >= 3: wrist = Vector(co[seeds].mean(axis=0))
        W = np.array(tuple(wrist))
        fingers = sorted({int(n.split(".")[2]) for n in rig.data.bones.keys() if n.startswith(f"Finger.{side}.") and n.count(".") == 3})
        sp = {}
        for k in fingers:
            fm = np.array([d.startswith(f"Finger.{side}.{k}.") for d in dom])
            if fm.sum() < 12: continue
            P = co[fm]
            c = P.mean(axis=0)
            axis = c - W; axis /= np.linalg.norm(axis)
            # (the finger's own line: its points' main spread, turned the way from the wrist)
            u, s, vt = np.linalg.svd(P - c, full_matrices=False)
            a2 = vt[0] if np.dot(vt[0], axis) > 0 else -vt[0]
            if np.dot(a2, axis) > 0.6: axis = a2
            t = (P - W) @ axis
            seg = [np.array([d == f"Finger.{side}.{k}.{q}" for d in dom])[fm] for q in range(3)]
            starts = []
            for q in range(3):
                tq = t[seg[q]]
                starts.append(float(np.percentile(tq, 5)) if len(tq) >= 3 else None)
            tip = float(np.percentile(t, 99))
            # (a part missing or out of order: spread the joints evenly from the knuckle to the tip)
            t0 = starts[0] if starts[0] is not None else float(np.percentile(t, 2))
            L = tip - t0
            js = [t0, starts[1], starts[2]]
            if js[1] is None or not (t0 < js[1] < tip): js[1] = t0 + 0.45 * L
            if js[2] is None or not (js[1] < js[2] < tip): js[2] = js[1] + 0.55 * (tip - js[1])
            band = max(0.008, 0.12 * L)
            def ring(tt, band=band):
                sel = np.abs(t - tt) < band
                if sel.sum() < 3: sel = np.argsort(np.abs(t - tt))[:6]
                return Vector(P[sel].mean(axis=0))
            pts = [ring(js[0]), ring(js[1]), ring(js[2]), ring(tip - band * 0.5)]
            sp[k] = pts
            old = rig.matrix_world @ rig.data.bones[f"Finger.{side}.{k}.0"].head_local
            rep[f"{side}{k}"] = {"len": round(L, 3), "moved": round((pts[0] - old).length, 3), "verts": int(fm.sum())}
        # (a finger the generated hand has no skin for - a mitten's - goes beside its nearest one, as far across as the
        # rig had them apart: left out at the old rig's place, the fist's grip, taken between fingers 0 and 3, lay 15 cm
        # out past the hand)
        def oldhead(k): return rig.matrix_world @ rig.data.bones[f"Finger.{side}.{k}.0"].head_local
        for k in fingers:
            if k in sp or not sp: continue
            j = min(sp.keys(), key=lambda j_: abs(j_ - k))
            d = oldhead(k) - oldhead(j)
            along = (sp[j][3] - sp[j][0]).normalized()
            d = d - along * d.dot(along)
            sp[k] = [p + d for p in sp[j]]
            rep[f"{side}{k}"] = {"from": j, "across": round(d.length, 3)}
        plan[side] = sp
    # ---- the bones into the fingers (rest pose; the mesh and its weights stay)
    bpy.context.view_layer.objects.active = rig
    for o in bpy.context.scene.objects: o.select_set(o is rig)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = rig.data.edit_bones
    for side, sp in plan.items():
        for k, pts in sp.items():
            p = [rwi @ q for q in pts]
            for q in range(3):
                b = eb.get(f"Finger.{side}.{k}.{q}")
                if b is None: continue
                b.use_connect = False
                b.head = p[q]; b.tail = p[q + 1]
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.wm.save_as_mainfile(filepath=ROOT + "\\ArtSource\\" + NAME + "AI.blend")
    if EXPORT:
        sel = [rig, me] + [bpy.data.objects[n] for n in keep if n in bpy.data.objects]
        for o in bpy.context.scene.objects: o.select_set(o in sel)
        with bpy.context.temp_override(active_object=rig, selected_objects=sel):
            bpy.ops.export_scene.fbx(filepath=ROOT + "\\Assets\\_CrimsonVeil\\Art\\Enemy\\" + NAME + ".fbx", use_selection=True,
                                     object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                     secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                     bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True, path_mode='STRIP')
    report[NAME] = rep
print("RESULT " + json.dumps(report))
