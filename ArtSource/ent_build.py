# Builds the Ent (Ent.blend -> Assets/_CrimsonVeil/Art/Enemy/Ent.fbx), the fifth boss (2026-11-29, the user: "udělej
# pak i toho enta"; "co kdyby z jeho větví viseli oběšenci?"): a walking tree of the wood of the suicides (Dante's
# seventh circle), some 4.7 m - a gnarled trunk splitting into a crown of bare boughs, a face in the bark (two hollow
# eyes glowing crimson, a gaping split of a mouth), two great boughs for arms ending in claws of twigs, roots spread at
# its foot (two of them its legs when it tears itself out of the earth), a few crimson leaves still clinging. The hanged
# men on its boughs are the game's HangedMan creatures hung from the Hang.<n> bones at the boughs' ends. Apart from the
# body: a root spike ("RootSpike") the game raises from the floor.
#   exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ent_build.py", encoding="utf-8").read())
# Blender space: Z up, it faces -Y, its left is +X. Bones: Hips, Spine, Chest, Neck, Head (the crown),
# Shoulder/UpperArm/LowerArm/Hand.<side> (the bough arms), UpperLeg/LowerLeg/Foot.<side> (the root legs), Hang.<n>.
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\sculpt_kit.py", encoding="utf-8").read())

SCALE = globals().get("SCALE", 1.0)
GLOW = 2

BONES = []


def bone(name, head, tail, parent):
    BONES.append((name, V(*head), V(*tail), parent))


bone("Hips", (0, 0.0, 0.5), (0, 0.0, 1.4), None)
bone("Spine", (0, 0.0, 1.4), (0, -0.04, 2.3), "Hips")
bone("Chest", (0, -0.04, 2.3), (0, -0.06, 3.1), "Spine")
bone("Neck", (0, -0.06, 3.1), (0, -0.04, 3.6), "Chest")
bone("Head", (0, -0.04, 3.6), (0, 0.0, 4.4), "Neck")
for side, sx in (("L", 1.0), ("R", -1.0)):
    bone("Shoulder." + side, (0.2 * sx, -0.05, 2.85), (0.55 * sx, -0.06, 2.95), "Chest")
    bone("UpperArm." + side, (0.55 * sx, -0.06, 2.95), (1.15 * sx, -0.1, 2.45), "Shoulder." + side)
    bone("LowerArm." + side, (1.15 * sx, -0.1, 2.45), (1.5 * sx, -0.18, 1.7), "UpperArm." + side)
    bone("Hand." + side, (1.5 * sx, -0.18, 1.7), (1.62 * sx, -0.24, 1.25), "LowerArm." + side)
    bone("UpperLeg." + side, (0.22 * sx, 0.0, 0.55), (0.55 * sx, 0.0, 0.22), "Hips")
    bone("LowerLeg." + side, (0.55 * sx, 0.0, 0.22), (0.85 * sx, -0.08, 0.05), "UpperLeg." + side)
    bone("Foot." + side, (0.85 * sx, -0.08, 0.05), (1.2 * sx, -0.18, 0.02), "LowerLeg." + side)
B = {n: (h, t) for n, h, t, p in BONES}


def head_of(n):
    return B[n][0]


def tail_of(n):
    return B[n][1]


def bark(t, th, seed, depth=1.0):
    """The bark's deep furrows running along the wood, knotted."""
    f = 0.035 * abs(math.sin(th * 7 + 2.0 * noise.noise(Vector((t * 3.0, th, seed)))))
    f += 0.012 * noise.noise(Vector((t * 14.0, th * 3.0, seed + 5)))
    return depth * (f - 0.02)


def span_w(a, b, bone_a, bone_b=None, blend_from=0.8):
    """Weights along a span: bone_a, blending into bone_b over its last part."""
    def f(t):
        if bone_b is None or t < blend_from:
            return {bone_a: 1.0}
        k = (t - blend_from) / (1.0 - blend_from)
        return {bone_a: 1.0 - 0.5 * k, bone_b: 0.5 * k}
    return f


# ---------------------------------------------------------------- the trunk, from its roots to where the crown splits
TRUNK = chain([V(0, 0.0, 0.02), V(0.03, 0.0, 0.9), V(-0.04, -0.02, 1.6), V(0.02, -0.05, 2.3), V(0.04, -0.06, 2.9), V(0, -0.05, 3.5), V(-0.02, -0.03, 4.0)], 22)
EYE_Z, EYE_TH, MOUTH_Z = 2.78, 0.42, 2.35


def trunk_r(t, th):
    z = 0.02 + 3.98 * t
    # (v0.141) flaring into the roots at its foot, tapering where the crown splits off - not a cut pillar
    r = 0.46 - 0.1 * t + 0.42 * g2(t, 0.07) - 0.28 * max(0.0, (t - 0.82) / 0.18) ** 1.4
    r += 0.07 * g2(t - 0.3, 0.05) * g2(adiff(th, 0.6), 0.5) + 0.06 * g2(t - 0.62, 0.05) * g2(adiff(th, 3.8), 0.6)   # knots
    r += 0.05 * g2(t - 0.05, 0.05) * abs(math.sin(th * 2.5))   # the flare's buttresses
    r += bark(t, th, 1.0)
    fwd = max(0.0, math.sin(th))
    # the face in the bark: a heavy brow, two hollow eyes, a nose of a knot, the long split of a mouth
    r += 0.07 * g2(z - (EYE_Z + 0.13), 0.06) * fwd ** 2 * g2(math.cos(th), 0.55)
    for s in (1, -1):
        r -= 0.12 * g2(z - EYE_Z, 0.07) * g2(adiff(th, math.pi / 2 - s * EYE_TH), 0.16)
    r += 0.06 * g2(z - 2.58, 0.09) * g2(adiff(th, math.pi / 2), 0.12)
    r -= 0.22 * g2(z - MOUTH_Z, 0.07 + 0.03 * g2(math.cos(th), 0.2)) * g2(adiff(th, math.pi / 2), 0.42)   # a deep split
    return max(0.12, r)


def trunk_w(t):
    z = 0.02 + 3.98 * t
    for lo, hi, a, b in ((0.0, 1.2, "Hips", "Spine"), (1.2, 2.2, "Spine", "Chest"), (2.2, 3.05, "Chest", "Neck"), (3.05, 3.55, "Neck", "Head")):
        if z < hi:
            k = max(0.0, min(1.0, (z - (hi - 0.2)) / 0.2))
            return {a: 1.0 - k, b: k} if k > 0 else {a: 1.0}
    return {"Head": 1.0}


limb(TRUNK, trunk_r, trunk_w, 1.0, n=72, cap0=True, cap1=True)
for s in (1, -1):    # the eyes glowing deep in their hollows
    a = math.pi / 2 - s * EYE_TH
    c = V(math.cos(a) * 0.34, -0.06 - math.sin(a) * 0.34, EYE_Z)
    blob(c, 0.05, W("Chest"), mat=GLOW, seg=14, rings=10, scale=(1.3, 0.5, 0.8))
# (the mouth: the split's shadow alone - a crimson blob in it read as a ball on its lip)

# ---------------------------------------------------------------- the crown: boughs splitting off, the long ones to hang men from
HANGS = []   # (bough end point) for Hang.<n>


def bough(pts, r0, r1, bone_name, seed, twigs=2, hang=False, leaves=2):
    path = [q for q, t in chain(pts, 8)]
    # (v0.141: a tube turned smoothly along it - lofted with limb's frames it showed breaks where it ran sideways)
    radii = [max(0.02, r0 + (r1 - r0) * (i / (len(path) - 1.0)) + 0.012 * noise.noise(Vector((i * 0.4, seed, 0.0)))) for i in range(len(path))]
    rmf_tube(path, radii, lambda t, bn=bone_name: {bn: 1.0}, n=12, flat=1.0)
    end = V(*pts[-1])
    d = (V(*pts[-1]) - V(*pts[-2])).normalized()
    for k in range(twigs):     # bare twigs off its end, crooked
        a = seed * 3.1 + k * 2.3
        side = V(math.cos(a), math.sin(a) * 0.6, 0.5 + 0.3 * math.sin(a * 1.7)).normalized()
        q1 = end - d * 0.15 * (k + 1) + side * 0.25
        q2 = q1 + (side + d * 0.5).normalized() * 0.22 + V(0, 0, 0.08)
        limb(chain([end - d * 0.15 * (k + 1), q1, q2], 4), lambda t, th: 0.025 * (1 - 0.8 * t) + 0.003, lambda t: {bone_name: 1.0}, 1.0, n=6, cap1=True)
        for j in range(leaves if k == 0 else 0):     # a few crimson leaves still clinging
            lp = q2 + V(0.05 * math.cos(a + j), 0.04 * math.sin(a + j), -0.04 * j)
            blob(lp, 0.06, W(bone_name), mat=EYES, seg=8, rings=5, scale=(1.0, 0.25, 0.55))
    if hang:
        HANGS.append((end, bone_name))


# (v0.141: the long boughs reach before it (-y) and behind it (+y) - the game sees it from the side, and only there do the
# hanged swing in the play's plane; spread to its sides they hung before and behind the trunk, out of reach)
bough([V(0, -0.03, 3.6), V(0.08, -0.3, 3.95), V(0.1, -0.9, 4.15), V(0.06, -1.6, 4.05), V(0.0, -2.2, 3.85)], 0.16, 0.035, "Head", 1.0, hang=True)
bough([V(0, -0.03, 3.6), V(-0.08, 0.3, 3.95), V(-0.1, 0.95, 4.2), V(-0.05, 1.7, 4.1), V(0.0, 2.3, 3.9)], 0.16, 0.035, "Head", 2.0, hang=True)
bough([V(0.05, -0.05, 3.2), V(0.12, -0.5, 3.4), V(0.1, -1.2, 3.45), V(0.05, -1.85, 3.3)], 0.15, 0.04, "Chest", 3.0, hang=True)
bough([V(-0.05, -0.05, 3.2), V(-0.12, 0.5, 3.38), V(-0.1, 1.25, 3.42), V(-0.05, 1.9, 3.25)], 0.15, 0.04, "Chest", 4.0, hang=True)
bough([V(0.0, -0.03, 3.5), V(0.5, -0.02, 3.8), V(1.1, 0.0, 3.95), V(1.5, 0.02, 3.8)], 0.11, 0.03, "Head", 9.0, twigs=2)
bough([V(0.0, -0.03, 3.5), V(-0.5, -0.02, 3.8), V(-1.1, 0.0, 3.9), V(-1.45, 0.02, 3.75)], 0.11, 0.03, "Head", 10.0, twigs=2)
bough([V(0, -0.03, 3.85), V(0.15, 0.02, 4.3), V(0.4, 0.05, 4.65), V(0.55, 0.1, 4.85)], 0.13, 0.03, "Head", 5.0, twigs=3)
bough([V(0, -0.03, 3.85), V(-0.2, 0.0, 4.35), V(-0.35, 0.08, 4.7)], 0.12, 0.03, "Head", 6.0, twigs=3)
bough([V(0, 0.0, 3.7), V(0.1, 0.25, 4.1), V(0.2, 0.55, 4.35)], 0.1, 0.03, "Head", 7.0, twigs=2)
bough([V(0, 0.0, 3.4), V(-0.2, 0.3, 3.7), V(-0.4, 0.6, 3.85)], 0.1, 0.03, "Chest", 8.0, twigs=2)
for n, (end, bn) in enumerate(HANGS):
    bone("Hang.%d" % n, tuple(end), tuple(end + V(0, 0, -0.1)), bn)
    tube_loop([end + V(0.04 * math.cos(2 * math.pi * k / 10), 0.04 * math.sin(2 * math.pi * k / 10), -0.02) for k in range(10)], 0.012, W(bn), mat=EYES, n=6)   # the rope's knot round the bough

# ---------------------------------------------------------------- the bough arms, ending in claws of twigs
for side, sx in (("L", 1.0), ("R", -1.0)):
    sh, ua, la, ha = "Shoulder." + side, "UpperArm." + side, "LowerArm." + side, "Hand." + side
    ARM = chain([V(0.15 * sx, -0.05, 2.8), head_of(ua), head_of(ua).lerp(tail_of(ua), 0.5), tail_of(ua), head_of(la).lerp(tail_of(la), 0.5), tail_of(la), tail_of(ha)], 8)

    def arm_r(t, th, sx=sx):
        r = 0.2 - 0.13 * t + 0.05 * g2(t - 0.47, 0.06) + bark(t, th, 10 + sx, 0.7)   # a knot at the elbow
        return max(0.04, r)

    def arm_w(t, sh=sh, ua=ua, la=la, ha=ha):
        if t < 0.12:
            return {"Chest": 0.5, sh: 0.5}
        if t < 0.45:
            return {ua: 1.0}
        if t < 0.52:
            k = (t - 0.45) / 0.07
            return {ua: 1 - k, la: k}
        if t > 0.86:
            return {ha: 1.0}
        return {la: 1.0}
    limb(ARM, arm_r, arm_w, sx, n=20, cap0=True)
    end = tail_of(ha)
    d = (tail_of(ha) - head_of(ha)).normalized()
    for k in range(4):     # the claw: four long crooked twigs
        a = (k - 1.5) * 0.45
        out = V(math.cos(a) * sx * 0.6, -math.sin(a) * 0.8 - 0.2, 0).normalized()
        q0 = head_of(ha).lerp(end, 0.6)
        q1 = end + out * 0.12 + d * 0.15
        q2 = q1 + (d * 0.8 + out * 0.3).normalized() * 0.28 + V(0, -0.04, 0)
        q3 = q2 + (d + out * -0.4).normalized() * 0.18
        limb(chain([q0, q1, q2, q3], 4), lambda t, th: 0.04 * (1 - 0.85 * t) + 0.004, lambda t, ha=ha: {ha: 1.0}, sx, n=8, cap1=True)

# ---------------------------------------------------------------- the roots spread at its foot; two are its legs
for side, sx in (("L", 1.0), ("R", -1.0)):
    ul, ll, ft = "UpperLeg." + side, "LowerLeg." + side, "Foot." + side
    LEG = chain([V(0.1 * sx, 0.0, 0.65), head_of(ul), tail_of(ul), tail_of(ll), tail_of(ft)], 8)
    limb(LEG, lambda t, th, sx=sx: max(0.05, 0.28 - 0.22 * t + bark(t, th, 20 + sx, 0.6)),
         lambda t, ul=ul, ll=ll, ft=ft: {ul: 1.0} if t < 0.4 else ({ll: 1.0} if t < 0.75 else {ft: 1.0}), sx, n=18, cap1=True)
for k in range(5):     # the other roots, gripping the earth
    a = math.radians(70 + 55 * k)
    dirn = V(math.cos(a), -math.sin(a) * 0.8, 0)
    pts = [V(0, 0, 0.5) + dirn * 0.25, V(0, 0, 0.18) + dirn * 0.6, V(0, 0, 0.04) + dirn * 0.95 + V(0, 0, 0), V(0, 0, 0.0) + dirn * 1.25]
    limb(chain(pts, 6), lambda t, th, k=k: max(0.03, 0.2 - 0.17 * t + bark(t, th, 30 + k, 0.5)), lambda t: {"Hips": 1.0}, 1.0, n=12, cap1=True)

# ---------------------------------------------------------------- armature + body mesh
arm = bpy.data.armatures.new("EntRig")
rig = bpy.data.objects.new("EntRig", arm)
bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
_win = bpy.context.window_manager.windows[0]
_ctx = dict(window=_win, screen=_win.screen, active_object=rig, object=rig, selected_objects=[rig])
with bpy.context.temp_override(**_ctx):
    bpy.ops.object.mode_set(mode='EDIT')
eb = arm.edit_bones
for name, h, t, parent in BONES:
    b = eb.new(name)
    b.head, b.tail = h * SCALE, t * SCALE
    if parent:
        b.parent = eb[parent]
with bpy.context.temp_override(**_ctx):
    bpy.ops.object.mode_set(mode='OBJECT')

MATS = (("EntInk", (0.07, 0.07, 0.08, 1)), ("EntCrimson", (0.6, 0.03, 0.04, 1)), ("EntEyes", (1.0, 0.05, 0.05, 1)))
for name, col in MATS:
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = col


def make_mesh(name):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v * SCALE) for v in verts], [], faces)
    me.validate()
    me.update()
    me.shade_smooth()
    for mname, _ in MATS:
        me.materials.append(bpy.data.materials[mname])
    for poly, m in zip(me.polygons, fmat):
        poly.material_index = m
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    return ob


body = make_mesh("Ent")
groups = {}
for vi, w in enumerate(vweights):
    tot = sum(w.values())
    if tot <= 0:
        continue
    for bn, x in w.items():
        g = groups.get(bn) or body.vertex_groups.new(name=bn)
        groups[bn] = g
        g.add([vi], x / tot, 'REPLACE')
mod = body.modifiers.new("Armature", 'ARMATURE')
mod.object = rig


def reset():
    verts.clear(); faces.clear(); fmat.clear(); vweights.clear()


NOW = lambda p, s: {}
# ---------------------------------------------------------------- the root spike it raises from the floor: origin at its foot, up +z
reset()
limb(chain([V(0, 0, -0.1), V(0.05, 0.02, 0.5), V(-0.04, 0.0, 1.0), V(0.06, -0.02, 1.5), V(0.02, 0.0, 1.9)], 8),
     lambda t, th: max(0.01, 0.2 * (1 - t) ** 1.2 + bark(t, th, 40, 0.5 * (1 - t))), lambda t: {}, 1.0, n=14, cap0=True, cap1=True)
for k in range(3):     # side shoots
    a = 2.1 * k
    b0 = V(0, 0, 0.3 + 0.4 * k)
    limb(chain([b0, b0 + V(0.2 * math.cos(a), 0.2 * math.sin(a), 0.25), b0 + V(0.32 * math.cos(a), 0.32 * math.sin(a), 0.5)], 4),
         lambda t, th: 0.05 * (1 - t) + 0.004, lambda t: {}, 1.0, n=8, cap1=True)
spike = make_mesh("RootSpike")
spike.location = (2.6 * SCALE, 0, 0)

bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\Ent.blend")
_parts = [spike]
result = {"verts": len(body.data.vertices), "faces": len(body.data.polygons), "bones": len(BONES), "hangs": len(HANGS),
          "dims": [round(x, 3) for x in body.dimensions], "parts": {o.name: len(o.data.vertices) for o in _parts}}

if globals().get("EXPORT", True):
    sel = [rig, body] + _parts
    for o in bpy.context.scene.objects:
        o.select_set(o in sel)
    with bpy.context.temp_override(window=_win, screen=_win.screen, active_object=rig, selected_objects=sel):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\Ent.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True)
