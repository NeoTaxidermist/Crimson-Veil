# Builds the Ent (Ent.blend -> Assets/_CrimsonVeil/Art/Enemy/Ent.fbx), the fifth boss (2026-11-29, the user: "udělej
# pak i toho enta"; "co kdyby z jeho větví viseli oběšenci?"): a walking tree of the wood of the suicides (Dante's
# seventh circle), some 5.5 m - a trunk of twisted strands parting into a crown of bare branching boughs, a face in the bark (two hollow
# eyes glowing crimson, a gaping split of a mouth), two great boughs for arms ending in claws of twigs, roots spread at
# its foot (two of them its legs when it tears itself out of the earth), a few crimson leaves still clinging. The hanged
# men on its boughs are the game's HangedMan creatures hung from the Hang.<n> bones at the boughs' ends. Apart from the
# body: a root spike ("RootSpike") the game raises from the floor.
#   exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ent_build.py", encoding="utf-8").read())
# Blender space: Z up, it faces -Y, its left is +X. Bones: Hips, Spine, Chest, Neck, Head (the crown),
# Shoulder/UpperArm/LowerArm/Hand.<side> (the bough arms), UpperLeg/LowerLeg/Foot.<side> (the root legs), Hang.<n>.
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\sculpt_kit.py", encoding="utf-8").read())

SCALE = globals().get("SCALE", 1.6)   # (v0.143, the user: "měl by být daleko větší než postava": some 10 m to its crown)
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


# (v0.142, the user: "no ten model, to je snad vtip" - the v0.141 tree was a smooth pillar with hoses for boughs. Rebuilt:
# a trunk of strands of wood twisting round each other (an old yew's), splaying into the roots and parting into the
# crown; real branching - every bough crooked, tapering, splitting into lesser ones and those into twigs; deep bark;
# a face grown into the wood as a burl; knotted arms with claws of crooked twigs.)
from mathutils import Quaternion


def bark_tube(pts, radii, weight, mat=INK, n=12, ridges=7, depth=0.14, seed=0.0, cap=True, knots=(), cap0=False):
    """A tube along pts with rings turned smoothly along it (parallel transport) and bark on it: plates of bark
    separated by sharp furrows running along the wood and wandering, rough, and burls (knots: [(t, angle, size)]).
    radii per point; weight(t) -> {bone: w}."""
    m = len(pts)
    tans = [(pts[min(j + 1, m - 1)] - pts[max(j - 1, 0)]).normalized() for j in range(m)]
    u = V(0, 0, 1) if abs(tans[0].z) < 0.9 else V(1, 0, 0)
    us = [(u - tans[0] * u.dot(tans[0])).normalized()]
    for j in range(1, m):
        a, b = tans[j - 1], tans[j]
        ax = a.cross(b)
        uu = us[-1].copy()
        if ax.length > 1e-6:
            uu.rotate(Quaternion(ax.normalized(), math.acos(max(-1.0, min(1.0, a.dot(b))))))
        us.append((uu - b * uu.dot(b)).normalized())
    L = [0.0]
    for j in range(1, m):
        L.append(L[-1] + (pts[j] - pts[j - 1]).length)
    tot = max(L[-1], 1e-6)
    rings = []
    for j in range(m):
        t = L[j] / tot
        vv = tans[j].cross(us[j]).normalized()
        w = weight(t)
        ring = []
        for k in range(n):
            a = 2 * math.pi * k / n
            # (the furrows no finer than the rings' points can carry - at most one in four - or they vanish between them)
            rr = max(2, min(ridges, n // 4))
            ph = a * rr * 0.5 + 1.2 * noise.noise(Vector((L[j] * 1.1, seed, math.cos(a) + 2.0)))
            f = 1.0 + depth * (0.35 - math.exp(-(math.sin(ph) / 0.45) ** 2))
            f += 0.45 * depth * noise.noise(Vector((math.cos(a) * 2.0 + seed, math.sin(a) * 2.0, L[j] * 2.6)))
            for (kt, ka, ks) in knots:
                f += ks * g2(t - kt, 0.05) * g2(adiff(a, ka), 0.6)
            ring.append(add_vert(pts[j] + (us[j] * math.cos(a) + vv * math.sin(a)) * radii[j] * f, w))
        rings.append(ring)
    for j in range(m - 1):
        for k in range(n):
            faces.append((rings[j][k], rings[j][(k + 1) % n], rings[j + 1][(k + 1) % n], rings[j + 1][k])); fmat.append(mat)
    if cap:
        tip = add_vert(pts[-1] + tans[-1] * radii[-1] * 1.2, weight(1.0))
        for k in range(n):
            faces.append((rings[-1][k], rings[-1][(k + 1) % n], tip)); fmat.append(mat)
    if cap0:
        tip = add_vert(pts[0] - tans[0] * radii[0] * 1.2, weight(0.0))
        for k in range(n):
            faces.append((rings[0][(k + 1) % n], rings[0][k], tip)); fmat.append(mat)
    return rings


def crooked(p0, d0, length, segs, seed, kink=0.35, up=0.0, droop=0.0):
    """A crooked path: setting off along d0, turning a little at every joint, rising (up) or sagging (droop)."""
    pts = [V(*p0)]
    d = V(*d0).normalized()
    step = length / segs
    for k in range(segs):
        nz = V(noise.noise(Vector((seed, k * 0.71, 0.3))), noise.noise(Vector((k * 0.71, seed, 1.3))), noise.noise(Vector((seed + 2.0, 1.7, k * 0.71))))
        d = (d + nz * kink + V(0, 0, up - droop * (k + 1) / segs)).normalized()
        pts.append(pts[-1] + d * step)
    return pts


def smooth(pts, steps=3):
    return [q for q, t in chain(pts, steps)]


def leaf(p, d, bone_name, seed):
    """A crimson leaf still clinging: small, curled, torn at its edge."""
    blob(p + d * 0.06 + V(0, 0, -0.04), 0.085, W(bone_name), mat=EYES, seg=10, rings=6, scale=(0.55, 0.1, 1.0),
         disp=lambda dd: 0.3 * noise.noise(Vector((dd.x * 3 + seed, dd.z * 3, seed))) - 0.25 * max(0.0, -dd.z) ** 2)   # (hanging, pointed below)


HANGS = []


def branch(p0, d0, length, r0, depth, bone_name, seed, hang=False, up=0.2, droop=0.0, leaves=0.5):
    """A bough: crooked, tapering, splitting into lesser boughs (depth more times) and at last into twigs."""
    raw = crooked(p0, d0, length, 3 + min(depth, 2), seed, kink=0.32, up=up, droop=droop)
    pts = smooth(raw, 3)
    m = len(pts)
    radii = [max(0.012, r0 * (1.0 - 0.5 * (j / (m - 1)) ** 0.9)) for j in range(m)]
    bark_tube(pts, radii, (lambda t, bn=bone_name: {bn: 1.0}), n=max(6, 6 + 3 * depth), ridges=3 + 2 * depth, depth=0.08 + 0.03 * depth, seed=seed,
              knots=[(0.35 + 0.3 * noise.noise(Vector((seed, 0.5, 0.0))) , seed * 2.0, 0.12)] if depth >= 1 else ())
    end = pts[-1]
    dend = (pts[-1] - pts[-2]).normalized()
    if hang:
        HANGS.append((end, bone_name))
    if depth <= 0:
        # its end: two or three spurs of twig, a leaf now and then
        for k in range(2):
            a = seed * 3.7 + k * 2.4
            side = dend.cross(V(math.cos(a), math.sin(a), 0.4)).normalized()
            tw = smooth(crooked(end - dend * 0.05, (dend + side * 0.8).normalized(), 0.22, 2, seed + k * 5.1, kink=0.5), 2)
            bark_tube(tw, [0.014 * (1 - 0.8 * j / (len(tw) - 1)) + 0.002 for j in range(len(tw))], (lambda t, bn=bone_name: {bn: 1.0}), n=5, ridges=2, depth=0.05, seed=seed)
            if (math.sin(seed * 12.9 + k * 7.3) * 0.5 + 0.5) < leaves:
                leaf(tw[-1], (tw[-1] - tw[-2]).normalized(), bone_name, seed + k)
        return
    nkids = 2 if depth == 1 else 3
    for c in range(nkids):
        idx = m - 1 if c == 0 else int(m * (0.5 + 0.18 * c))
        idx = min(m - 1, idx)
        base = pts[idx]
        dd = (pts[min(idx, m - 1)] - pts[max(idx - 1, 0)]).normalized()
        a = seed * 1.9 + c * 2.1
        axis = dd.cross(V(math.cos(a), math.sin(a), 0.3)).normalized()
        ang = math.radians(28 + 14 * ((c + int(seed)) % 2)) * (1 if c % 2 else -1)
        q = Quaternion(axis, ang)
        cd = dd.copy(); cd.rotate(q)
        branch(base, cd, length * (0.64 if c == 0 else 0.5), radii[idx] * (0.78 if c == 0 else 0.62), depth - 1, bone_name,
               seed * 1.37 + c * 3.1 + 0.7, up=up * 0.7 + 0.05, droop=droop, leaves=leaves)


def trunk_w(z):
    for lo, hi, a, b in ((0.0, 1.2, "Hips", "Spine"), (1.2, 2.2, "Spine", "Chest"), (2.2, 3.05, "Chest", "Neck"), (3.05, 3.55, "Neck", "Head")):
        if z < hi:
            k = max(0.0, min(1.0, (z - (hi - 0.2)) / 0.2))
            return {a: 1.0 - k, b: k} if k > 0 else {a: 1.0}
    return {"Head": 1.0}


# ---------------------------------------------------------------- the trunk: strands of wood twisting round each other
TOP = 3.55
STRANDS = [(0.0, "L", 0.27), (math.pi * 0.5, None, 0.25), (math.pi, "R", 0.27), (math.pi * 1.5, None, 0.24), (math.pi * 0.25, None, 0.17)]
for si, (a0, leg, rho) in enumerate(STRANDS):
    pts, rads, zs = [], [], []
    for k in range(46):
        z = -0.07 + (TOP + 0.07) * (k / 45.0) ** 1.15
        th = a0 + 0.62 * z + 0.15 * math.sin(z * 2.3 + si)
        r = 0.17 + 1.05 * math.exp(-max(0.0, z) / 0.17) + 0.2 * max(0.0, (z - 2.9) / 0.65) ** 2
        if si == 4:
            r *= 0.6
        pts.append(V(math.cos(th) * r, math.sin(th) * r, max(z, -0.02)))
        tipk = min(1.0, k / 5.0)    # (the root's end: tapering into the earth)
        rads.append(rho * (1.0 + 0.45 * math.exp(-max(0.0, z) / 0.25)) * (1.0 - 0.25 * max(0.0, (z - 2.9) / 0.65)) * (0.25 + 0.75 * tipk * tipk * (3 - 2 * tipk)))
        zs.append(z)
    zmap = zs

    def sw(t, zmap=zmap, leg=leg):
        z = zmap[min(len(zmap) - 1, int(t * (len(zmap) - 1) + 0.5))]
        if leg and z < 0.7:
            k = max(0.0, min(1.0, (z - 0.45) / 0.25))
            w = {"Hips": k} if k > 0 else {}
            legw = 1.0 - k
            if z < 0.18:
                w["LowerLeg." + leg] = legw
            else:
                w["UpperLeg." + leg] = legw
            return w
        return trunk_w(z)
    bark_tube(pts, rads, sw, n=28, ridges=11, depth=0.3, seed=10 + si * 3.3, cap0=True,
              knots=[(0.45 + 0.1 * si % 0.3, a0 + 1.0, 0.18), (0.7, a0 + 2.6, 0.14)])
# the heartwood between them (no light through the trunk)
core = [V(0.02 * math.sin(z * 2.0), 0.02 * math.cos(z * 1.7), z) for z in [0.25 + (TOP - 0.4) * k / 30.0 for k in range(31)]]
bark_tube(core, [0.26 - 0.05 * (k / 30.0) for k in range(31)], lambda t: trunk_w(0.25 + (TOP - 0.4) * t), n=20, ridges=8, depth=0.2, seed=3.0, cap0=True)
# more roots gripping the floor, crooked, sunk at their ends
for k in range(6):
    a = 0.5 + k * 1.05
    d = V(math.cos(a), math.sin(a), -0.08)
    raw = crooked(V(math.cos(a) * 0.3, math.sin(a) * 0.3, 0.45), d + V(0, 0, -0.6), 1.3 + 0.25 * (k % 2), 4, 40 + k, kink=0.25, droop=0.25)
    raw = [V(q.x, q.y, max(q.z, -0.06 + 0.4 * max(0.0, 1.0 - i / 2.0))) for i, q in enumerate(raw)]
    rr = smooth(raw, 3)
    bark_tube(rr, [0.2 * (1 - 0.85 * j / (len(rr) - 1)) + 0.015 for j in range(len(rr))], lambda t: {"Hips": 1.0}, n=14, ridges=7, depth=0.25, seed=40 + k)

# ---------------------------------------------------------------- the face, grown into the wood as a burl
FC = V(0.0, -0.22, 2.68)   # (deep in the trunk: its rim meets the wood all round, no gap behind it)
FS = (0.44, 0.32, 0.62)


def face(d):
    fwd = max(0.0, -d.y)
    ax = abs(d.x)
    f = 0.04 * noise.noise(Vector((d.x * 5, d.y * 5, d.z * 5))) * fwd + 0.06 * abs(math.sin(d.x * 16 + 2.0 * noise.noise(Vector((d.x * 2, d.z * 3, 1.0))))) * fwd
    f -= 1.1 * max(0.0, 0.62 - fwd) ** 1.2                                           # (its rim sunk into the trunk: grown from it, not stuck on)
    f += 0.24 * g2(d.z - 0.4, 0.11) * fwd * g2(d.x, 0.7) * (1.0 + 0.4 * ax)        # the heavy brow, rising to its ends
    f -= 0.12 * g2(d.z - 0.42, 0.04) * g2(d.x, 0.08) * fwd                           # (a furrow between its brows)
    f -= 0.24 * g2(d.z - 0.2, 0.13) * g2(ax - 0.4, 0.14) * fwd                       # the eyes' deep hollows
    f += 0.4 * g2(d.x, 0.12) * g2(d.z + 0.02, 0.22) * fwd ** 2 * (1.0 + 0.6 * max(0.0, -d.z))   # a long nose of a knot, hooked down
    f += 0.2 * g2(ax - 0.58, 0.16) * g2(d.z + 0.12, 0.16) * fwd                      # cheeks, burled
    f -= 0.3 * g2(d.z + 0.42, 0.2 + 0.06 * ax) * g2(d.x - 0.04, 0.36) * fwd ** 1.5   # the mouth: a hollow, a little askew (as deep as the burl: deeper showed the trunk's strands through it)
    f += 0.12 * g2(d.z + 0.62, 0.08) * g2(d.x, 0.5) * fwd                            # its lower lip of bark
    return f


blob(FC, 1.0, W("Chest"), seg=56, rings=44, scale=FS, disp=face)
for s in (1, -1):    # the eyes: embers deep in their hollows
    blob(FC + V(0.4 * FS[0] * s, -0.74 * FS[1], 0.2 * FS[2]), 0.05, W("Chest"), mat=GLOW, seg=14, rings=10, scale=(1.2, 0.6, 0.8))
MZ = FC.z - 0.42 * FS[2]
for k, (x, ln, w) in enumerate(((-0.14, 0.07, 0.02), (-0.07, 0.11, 0.026), (0.0, 0.05, 0.016), (0.06, 0.12, 0.028), (0.13, 0.06, 0.018))):
    yy = FC.y - 0.78 * FS[1]
    top = V(x, yy, MZ + 0.09)      # splinters for teeth hanging from the upper lip, of differing length, crooked
    loft([(top, w, w * 0.7), (top + V(0.01 * math.sin(k * 2.0), -0.012, -ln * 0.6), w * 0.55, w * 0.45), (top + V(0.015 * math.sin(k * 2.0), -0.016, -ln), 0.003, 0.003)], W("Chest"), n=6)
for k, (x, ln, w) in enumerate(((-0.1, 0.06, 0.018), (0.03, 0.08, 0.022), (0.11, 0.05, 0.016))):
    bot = V(x, FC.y - 0.76 * FS[1], MZ - 0.1)
    loft([(bot, w, w * 0.7), (bot + V(0.008, -0.012, ln), 0.003, 0.003)], W("Chest"), n=6)

# ---------------------------------------------------------------- the crown: boughs parting from the strands' tops
# (the four long ones reach before (-y) and behind (+y): only there do the hanged swing in the play's plane)
branch(V(0.0, -0.12, 3.45), (0.05, -0.9, 0.4), 2.0, 0.19, 2, "Head", 1.3, hang=True, up=0.1, droop=0.3, leaves=0.15)
branch(V(0.0, 0.12, 3.48), (-0.05, 0.9, 0.4), 2.05, 0.19, 2, "Head", 2.9, hang=True, up=0.1, droop=0.3, leaves=0.15)
branch(V(0.18, -0.15, 3.22), (0.15, -1.0, 0.16), 1.7, 0.17, 2, "Chest", 4.1, hang=True, up=0.08, droop=0.25, leaves=0.15)
branch(V(-0.18, 0.15, 3.22), (-0.15, 1.0, 0.14), 1.75, 0.17, 2, "Chest", 5.7, hang=True, up=0.08, droop=0.25, leaves=0.15)
branch(V(0.0, 0.0, TOP), (0.08, 0.05, 1.0), 1.25, 0.2, 2, "Head", 6.2, up=0.2, leaves=0.15)
branch(V(0.12, 0.0, 3.35), (0.85, -0.1, 0.6), 1.3, 0.15, 2, "Head", 7.4, up=0.15, leaves=0.15)
branch(V(-0.12, 0.0, 3.38), (-0.85, 0.12, 0.55), 1.3, 0.15, 2, "Head", 8.6, up=0.15, leaves=0.15)
branch(V(0.05, 0.1, 3.5), (0.3, 0.6, 0.9), 1.1, 0.13, 2, "Head", 9.8, up=0.2, leaves=0.15)
for n, (end, bn) in enumerate(HANGS):     # where the hanged hang: a bone at each long bough's end, the rope's knot round it
    bone("Hang.%d" % n, tuple(end), tuple(end + V(0, 0, -0.1)), bn)
    tube_loop([end + V(0.045 * math.cos(2 * math.pi * k / 10), 0.045 * math.sin(2 * math.pi * k / 10), -0.02) for k in range(10)], 0.013, W(bn), mat=EYES, n=6)

# ---------------------------------------------------------------- the bough arms, knotted, ending in claws of twigs
for side, sx in (("L", 1.0), ("R", -1.0)):
    sh, ua, la, ha = "Shoulder." + side, "UpperArm." + side, "LowerArm." + side, "Hand." + side
    raw = [V(0.1 * sx, -0.05, 2.85), head_of(ua), head_of(ua).lerp(tail_of(ua), 0.5) + V(0, 0.02, 0.06), tail_of(ua),
           head_of(la).lerp(tail_of(la), 0.5) + V(0.03 * sx, 0, 0), tail_of(la), tail_of(ha)]
    pts = smooth(raw, 5)
    m = len(pts)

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
    radii = [0.21 - 0.12 * (j / (m - 1)) + 0.05 * g2(j / (m - 1) - 0.48, 0.05) for j in range(m)]
    bark_tube(pts, radii, arm_w, n=22, ridges=9, depth=0.3, seed=60 + sx, knots=[(0.48, 0.0, 0.22), (0.3, 2.5, 0.12), (0.7, 4.0, 0.12)])
    end = tail_of(ha)
    d = (tail_of(ha) - head_of(ha)).normalized()
    out = V(sx, 0, 0)
    fwd = V(0, -1, 0)
    for k in range(5):     # the claw: five crooked twig fingers, knuckled, sharp
        a = (k - 2) * 0.42
        spread = (out * math.cos(a) * 0.55 + fwd * math.sin(a) * 0.9).normalized()
        start = head_of(ha).lerp(end, 0.55) + spread * 0.08
        fp = smooth(crooked(start, (d + spread * 0.55).normalized(), 0.55 + 0.08 * (k % 2), 3, 70 + k * 3 + sx, kink=0.3, droop=0.15), 3)
        bark_tube(fp, [0.045 * (1 - 0.85 * j / (len(fp) - 1)) + 0.004 for j in range(len(fp))], lambda t, ha=ha: {ha: 1.0}, n=8, ridges=3,
                  depth=0.1, seed=70 + k, knots=[(0.33, 0.0, 0.3), (0.66, 1.5, 0.25)])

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
_sp = smooth(crooked(V(0, 0, -0.15), (0.05, 0.02, 1.0), 2.0, 4, 90.0, kink=0.18), 3)
bark_tube(_sp, [0.24 * (1 - j / (len(_sp) - 1)) ** 1.1 + 0.01 for j in range(len(_sp))], lambda t: {}, n=14, ridges=6, depth=0.15, seed=90)
for k in range(4):     # side shoots, thorned
    a = 1.6 * k
    b0 = _sp[min(len(_sp) - 1, 2 + 3 * k)]
    sp2 = smooth(crooked(b0, (math.cos(a), math.sin(a), 0.7), 0.45, 2, 91 + k, kink=0.3), 2)
    bark_tube(sp2, [0.05 * (1 - j / (len(sp2) - 1)) + 0.005 for j in range(len(sp2))], lambda t: {}, n=6, ridges=2, depth=0.08, seed=91 + k)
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
