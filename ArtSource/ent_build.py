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
SMALL_ENDS = []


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
    for j in range(2, m - 2, 3):     # thorns along it, crooked
        dd = (pts[j + 1] - pts[j - 1]).normalized()
        a = seed * 5.3 + j * 2.4
        outd = dd.cross(V(math.cos(a), math.sin(a), 0.3)).normalized()
        b0 = pts[j] + outd * radii[j] * 0.8
        loft([(b0, radii[j] * 0.22 + 0.004, radii[j] * 0.22 + 0.004), (b0 + (outd + dd * 0.5).normalized() * (radii[j] * 0.9 + 0.03), 0.002, 0.002)],
             W(bone_name), n=5)
    if depth == 1:
        SMALL_ENDS.append((end, bone_name))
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
        fz = min(1.0, max(0.0, (z - 1.8) / 0.35)) * min(1.0, max(0.0, (3.75 - z) / 0.3))     # (v0.144) where the face is
        d = (th + math.pi * 0.5 + math.pi) % (2 * math.pi) - math.pi          # its angle from the front (-y)
        d = math.copysign(1.6 * fz + abs(d) * (math.pi - 1.6 * fz) / math.pi, d if d != 0 else 1.0)
        th = d - math.pi * 0.5
        r = 0.17 + 1.05 * math.exp(-max(0.0, z) / 0.17) + 0.2 * max(0.0, (z - 2.9) / 0.65) ** 2
        if si == 4:
            r *= 0.6
        pts.append(V(math.cos(th) * r, math.sin(th) * r, max(z, -0.02)))
        tipk = min(1.0, k / 5.0)    # (the root's end: tapering into the earth)
        rads.append(rho * (1.0 - 0.3 * fz) * (1.0 + 0.45 * math.exp(-max(0.0, z) / 0.25)) * (1.0 - 0.25 * max(0.0, (z - 2.9) / 0.65)) * (0.25 + 0.75 * tipk * tipk * (3 - 2 * tipk)))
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
bark_tube(core, [(0.26 - 0.05 * (k / 30.0)) * (1.0 - 0.4 * min(1.0, max(0.0, (0.25 + (TOP - 0.4) * k / 30.0 - 1.8) / 0.4))) for k in range(31)], lambda t: trunk_w(0.25 + (TOP - 0.4) * t), n=20, ridges=8, depth=0.2, seed=3.0, cap0=True)
# more roots gripping the floor, crooked, sunk at their ends
for k in range(6):
    a = 0.5 + k * 1.05
    d = V(math.cos(a), math.sin(a), -0.08)
    raw = crooked(V(math.cos(a) * 0.3, math.sin(a) * 0.3, 0.45), d + V(0, 0, -0.6), 1.3 + 0.25 * (k % 2), 4, 40 + k, kink=0.25, droop=0.25)
    raw = [V(q.x, q.y, max(q.z, -0.06 + 0.4 * max(0.0, 1.0 - i / 2.0))) for i, q in enumerate(raw)]
    rr = smooth(raw, 3)
    bark_tube(rr, [0.2 * (1 - 0.85 * j / (len(rr) - 1)) + 0.015 for j in range(len(rr))], lambda t: {"Hips": 1.0}, n=14, ridges=7, depth=0.25, seed=40 + k)

# ---------------------------------------------------------------- the face, carved in the wood (v0.144)
# (the user: "chci propracovanější a děsivější obličej") A patch of its own, 90 x 120 points, wrapped round the trunk's
# front and sunk into it at its edges: a long gaunt face screaming - a knotted brow drawn down in anger, deep hollow
# sockets with a pinpoint of ember far in each, sharp cheekbones over hollow cheeks, a hooked nose of a knot, a long
# mouth gaping, its lips torn bark, splinters for teeth round it; cracks run from its eyes and its mouth, and crimson sap
# weeps from both down the wood (Dante's trees bleed).
F_R0, F_PHI, F_Z0, F_Z1 = 0.38, 1.15, 2.0, 3.55
F_ZC, F_ZH = 2.78, 0.75
CRACKS = [[(0.42, 0.1), (0.55, -0.1), (0.62, -0.35), (0.72, -0.6)], [(-0.42, 0.12), (-0.56, -0.05), (-0.66, -0.3), (-0.7, -0.62)],
          [(0.25, -0.75), (0.3, -0.95)], [(-0.22, -0.78), (-0.3, -0.98)], [(0.05, 0.5), (0.12, 0.72), (0.08, 0.95)],
          [(-0.18, 0.55), (-0.3, 0.8)], [(0.6, 0.35), (0.78, 0.55)]]
SAPS = [(0.33, 0.04, -0.95, 1.3), (-0.33, 0.05, -0.92, 2.1), (0.2, -0.82, -1.0, 3.7), (-0.17, -0.84, -1.0, 4.4)]


def _seg_dist(px, py, a, b):
    ax, ay = a; bx, by = b
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / max(dx * dx + dy * dy, 1e-9)))
    return math.hypot(px - ax - dx * t, py - ay - dy * t)


def mouth_m(x, y):
    """Where (x, y) is in the mouth's ellipse: < 1 inside, its edge torn."""
    a = math.atan2(y + 0.52, x - 0.02)
    m = ((x - 0.02) / 0.23) ** 2 + ((y + 0.52) / 0.33) ** 2
    return m * (1.0 + 0.16 * noise.noise(Vector((math.cos(a) * 3.0, math.sin(a) * 3.0, 7.7))))


def sap(x, y):
    """How much a point is on a run of crimson sap (0..1): from the lower lids and the mouth's corners, down."""
    best = 0.0
    for (x0, y0, y1, sd) in SAPS:
        if y1 <= y <= y0:
            u = (y0 - y) / (y0 - y1)
            cx = x0 + 0.035 * math.sin(u * 9.0 + sd) + 0.02 * u
            w = 0.03 * (1.0 - 0.6 * u) + 0.008
            best = max(best, g2((x - cx) / w, 0.9) if abs(x - cx) < w * 2 else 0.0)
    return best


def face_h(x, y):
    """The face's height over the trunk's round (m) at x (-1..1 across), y (-1..1 up)."""
    ax = abs(x)
    h = 0.07 * (1.0 - min(1.0, x * x)) * (1.0 - 0.5 * min(1.0, y * y))
    brow_y = 0.36 + 0.12 * min(1.0, ax / 0.42)                       # drawn down to the middle: anger
    h += 0.12 * g2(y - brow_y, 0.075) * g2(ax - 0.3, 0.32)
    h -= 0.05 * g2(x, 0.045) * g2(y - 0.36, 0.12)                     # the furrow between the brows
    h += 0.03 * g2(y - 0.52, 0.05) * g2(ax - 0.25, 0.3) * (1 + math.sin(x * 40.0))   # (knotted above them)
    h -= 0.22 * g2(ax - 0.33, 0.12) * g2(y - 0.17, 0.11)               # the eyes' deep sockets
    h += 0.07 * g2(ax - 0.47, 0.1) * g2(y + 0.02, 0.06)                # sharp cheekbones
    h -= 0.08 * g2(ax - 0.42, 0.13) * g2(y + 0.28, 0.13)               # the cheeks hollow under them
    h += 0.14 * g2(x, 0.075) * g2(y - 0.03, 0.17)                      # the nose, a long knot
    h += 0.07 * g2(x, 0.06) * g2(y + 0.13, 0.05)                       # its hooked tip
    h -= 0.04 * g2(ax - 0.06, 0.028) * g2(y + 0.17, 0.03)              # nostrils
    m = mouth_m(x, y)
    if m < 1.0:
        h -= 0.36 * (1.0 - m) ** 0.35                                  # the mouth gaping, deep
    h += 0.045 * g2(m - 1.06, 0.07)                                    # its lips, torn bark turned out
    h -= 0.03 * g2(y + 0.95, 0.12) * g2(x, 0.35)                       # under the chin
    for c in CRACKS:                                                   # cracks split in the wood
        d = min(_seg_dist(x, y, c[i], c[i + 1]) for i in range(len(c) - 1))
        h -= 0.035 * g2(d, 0.016)
    far = g2(ax - 0.33, 0.2) * g2(y - 0.17, 0.2) + g2(m - 1.0, 0.4)
    h += (1.0 - min(1.0, far)) * 0.016 * abs(math.sin(x * 34.0 + 3.0 * noise.noise(Vector((x * 2, y * 4, 3.3)))))   # bark grain
    h += 0.008 * noise.noise(Vector((x * 9, y * 9, 1.1)))
    h -= 0.012 * sap(x, y)          # (the grain worn smooth where the sap runs)
    return h


def face_pt(x, y, lift=0.0):
    phi = x * F_PHI
    z = F_ZC + y * F_ZH
    # sunk into the trunk at its edges: grown from it
    ex = max(0.0, min(1.0, (1.62 - abs(x)) / 0.5))
    ey = max(0.0, min(1.0, (y + 1.32) / 0.38)) * max(0.0, min(1.0, (1.28 - y) / 0.36))
    edge = ex * ey
    edge = edge * edge * (3 - 2 * edge)
    dv = 0.1 + 0.3 * (1.0 - ey)      # (above and below sunk deeper: under the crown's fork, into the strands)
    r = F_R0 - dv + (dv + face_h(x, y) + lift) * edge     # (round the sides it is the trunk, the strands parted behind)
    return V(math.sin(phi) * r, -math.cos(phi) * r - 0.02, z)


NU, NV = 146, 154
_fg = []
for j in range(NV + 1):
    y = -1.32 + 2.6 * j / NV
    row = []
    for i in range(NU + 1):
        x = -1.62 + 3.24 * i / NU
        q = face_pt(x, y)
        row.append(add_vert(q, trunk_w(q.z)))
    _fg.append(row)
for j in range(NV):
    for i in range(NU):
        faces.append((_fg[j][i], _fg[j][i + 1], _fg[j + 1][i + 1], _fg[j + 1][i]))
        fmat.append(INK)
for (x0, y0, y1, sd) in SAPS:     # the sap: smooth strips laid on the wood, narrowing as they run, a drop at their end
    L_, R_ = [], []
    steps = 30
    for k in range(steps + 1):
        u = k / float(steps)
        y = y0 + (y1 - y0) * u
        cx = x0 + 0.035 * math.sin(u * 9.0 + sd) + 0.02 * u
        w = (0.045 * (1.0 - 0.55 * u) + 0.012) * (0.6 + 0.4 * min(1.0, u * 6.0))
        w += 0.02 * g2(u - 1.0, 0.06)
        L_.append(add_vert(face_pt(cx - w, y, 0.02), trunk_w(F_ZC + y * F_ZH)))
        R_.append(add_vert(face_pt(cx + w, y, 0.02), trunk_w(F_ZC + y * F_ZH)))
    for k in range(steps):
        faces.append((L_[k], L_[k + 1], R_[k + 1], R_[k])); fmat.append(EYES)     # (counter-clockwise from before: Unity culls the back)
for s in (1, -1):    # the embers, far in the sockets: pinpoints
    e = face_pt(0.33 * s, 0.17, 0.02)
    blob(e, 0.055, W("Chest"), mat=EYES, seg=14, rings=10, scale=(1.25, 0.6, 1.0))
    blob(e + V(0, -0.025, 0), 0.026, W("Chest"), mat=GLOW, seg=10, rings=8, scale=(1.3, 0.6, 1.0))
# splinters for teeth round the mouth's rim, long and crooked, pointing in - most above and below (v0.144: bigger)
for k in range(16):
    a = 2 * math.pi * k / 16 + 0.18 * math.sin(k * 2.7)
    if abs(math.cos(a)) > 0.88:
        continue     # (not at the corners)
    rx, ry = 0.02 + 0.225 * math.cos(a), -0.52 + 0.32 * math.sin(a)
    ln = 0.3 + 0.35 * (0.5 + 0.5 * math.sin(k * 3.9))
    tx, ty = rx + (0.02 - rx) * ln + 0.03 * math.sin(k * 5.1), ry + (-0.52 - ry) * ln
    base = face_pt(rx, ry, -0.035)
    tp = face_pt(tx, ty)
    nb = V(base.x, base.y, 0).normalized()
    tip = tp - nb * (tp - base).dot(nb) - nb * 0.02
    mid = base.lerp(tip, 0.5) + V(0.012 * math.cos(k * 1.9), 0, 0)
    w = 0.03 + 0.016 * ((k * 7) % 3) / 2.0
    loft([(base, w, w * 0.6), (mid, w * 0.55, w * 0.4), (tip, 0.003, 0.003)], W("Chest"), n=6)

# ---------------------------------------------------------------- the crown: boughs parting from the strands' tops
# (the four long ones reach before (-y) and behind (+y): only there do the hanged swing in the play's plane)
branch(V(0.0, -0.12, 3.45), (0.05, -0.9, 0.4), 2.0, 0.19, 2, "Head", 1.3, hang=True, up=0.1, droop=0.3, leaves=0.15)
branch(V(0.0, 0.12, 3.48), (-0.05, 0.9, 0.4), 2.05, 0.19, 2, "Head", 2.9, hang=True, up=0.1, droop=0.3, leaves=0.15)
branch(V(0.18, -0.15, 3.5), (0.3, -1.0, 0.3), 1.7, 0.17, 2, "Chest", 4.1, hang=True, up=0.12, droop=0.12, leaves=0.15)
branch(V(-0.18, 0.15, 3.22), (-0.15, 1.0, 0.14), 1.75, 0.17, 2, "Chest", 5.7, hang=True, up=0.08, droop=0.25, leaves=0.15)
branch(V(0.0, 0.0, TOP), (0.08, 0.05, 1.0), 1.25, 0.2, 2, "Head", 6.2, up=0.2, leaves=0.15)
branch(V(0.12, 0.0, 3.35), (0.85, -0.1, 0.6), 1.3, 0.15, 2, "Head", 7.4, up=0.15, leaves=0.15)
branch(V(-0.12, 0.0, 3.38), (-0.85, 0.12, 0.55), 1.3, 0.15, 2, "Head", 8.6, up=0.15, leaves=0.15)
branch(V(0.05, 0.1, 3.5), (0.3, 0.6, 0.9), 1.1, 0.13, 2, "Head", 9.8, up=0.2, leaves=0.15)

# ---------------------------------------------------------------- (v0.144) details: knotholes weeping sap, bracket fungi, empty nooses
def trunk_pt(a, z, lift=0.0):
    r = 0.47 + lift
    return V(math.cos(a) * r, math.sin(a) * r, z)


for (a, z, rr) in ((2.5, 1.55, 0.09), (2.2, 2.25, 0.07), (0.5, 1.15, 0.08), (3.4, 3.0, 0.06), (5.6, 1.9, 0.07)):
    c = trunk_pt(a, z, 0.02)
    nrm = V(math.cos(a), math.sin(a), 0)
    tube_loop([c + (V(-math.sin(a), math.cos(a), 0) * math.cos(2 * math.pi * k / 18) * rr + V(0, 0, 1) * math.sin(2 * math.pi * k / 18) * rr * 1.8)
               for k in range(18)], rr * 0.5, lambda p, s_, z=z: trunk_w(z), n=8, normal=nrm)   # its swollen lip
    blob(c - nrm * 0.02, rr * 0.75, lambda p, s_, z=z: trunk_w(z), mat=EYES, seg=12, rings=8, scale=(0.9, 0.9, 1.3))   # (sap welling within)
    run = [c + V(0, 0, -rr * 1.2) - nrm * 0.0 + V(0, 0, -0.08 * k) + V(-math.sin(a), math.cos(a), 0) * 0.012 * math.sin(k * 1.7) for k in range(7)]
    loft([(q + nrm * 0.012, 0.016 * (1.0 - 0.08 * k) + 0.004, 0.006) for k, q in enumerate(run)], lambda p, s_, z=z: trunk_w(z), mat=EYES, n=6)   # sap weeping down
for (a, z, w) in ((3.0, 1.35, 0.24), (3.15, 1.62, 0.17), (1.9, 2.5, 0.2), (2.05, 2.72, 0.14), (1.0, 0.85, 0.16), (6.1, 1.2, 0.18)):     # bracket fungi, shelves on the bark
    nrm = V(math.cos(a), math.sin(a), 0)
    c = trunk_pt(a, z, -0.06)
    # a half shelf: the half towards the trunk drawn into it, a domed cap over a flat underside, its rim wavy
    blob(c, w, lambda p, s_, z=z: trunk_w(z), seg=20, rings=10, scale=(1.0, 1.0, 0.45),
         disp=lambda d, a=a: (0.12 * noise.noise(Vector((d.x * 4, d.y * 4, 2.0))) - 0.7 * max(0.0, -(d.x * math.cos(a) + d.y * math.sin(a)))
                              - 0.55 * max(0.0, -d.z)))
    blob(c + V(0, 0, w * 0.2), w * 0.6, lambda p, s_, z=z: trunk_w(z), seg=16, rings=8, scale=(1.0, 1.0, 0.4),
         disp=lambda d, a=a: -0.7 * max(0.0, -(d.x * math.cos(a) + d.y * math.sin(a))))      # a smaller one grown on it
for k, (end, bn) in enumerate(SMALL_ENDS[1::5][:4]):   # old empty nooses, frayed, hanging from small boughs
    top = end - V(0, 0, 0.02)
    low = top + V(0.03 * math.sin(k), 0.02, -0.45 - 0.15 * (k % 2))
    loft([(top, 0.012, 0.012), (top.lerp(low, 0.5) + V(0.01, 0, 0), 0.012, 0.012), (low, 0.012, 0.012)], W(bn), n=6)
    tube_loop([low + V(0.09 * math.sin(2 * math.pi * q / 14), 0.0, -0.12 - 0.12 * math.cos(2 * math.pi * q / 14)) for q in range(14)], 0.012, W(bn), n=6, normal=V(0, 1, 0))
    loft([(low + V(0, 0, 0.02), 0.022, 0.022), (low + V(0, 0, -0.06), 0.022, 0.022)], W(bn), n=8)    # its knot

for n, (end, bn) in enumerate(HANGS):     # where the hanged hang: a bone at each long bough's end, the rope's knot round it
    bone("Hang.%d" % n, tuple(end), tuple(end + V(0, 0, -0.1)), bn)
    tube_loop([end + V(0.045 * math.cos(2 * math.pi * k / 10), 0.045 * math.sin(2 * math.pi * k / 10), -0.02) for k in range(10)], 0.013, W(bn), mat=EYES, n=6)

# ---------------------------------------------------------------- the bough arms, knotted, ending in claws of twigs
for side, sx in (("L", 1.0), ("R", -1.0)):
    sh, ua, la, ha = "Shoulder." + side, "UpperArm." + side, "LowerArm." + side, "Hand." + side
    raw = [V(0.02 * sx, 0.06, 2.45), V(0.3 * sx, 0.02, 2.78), head_of(ua) + V(0.05 * sx, 0, 0.04), head_of(ua).lerp(tail_of(ua), 0.5) + V(0, 0.02, 0.06), tail_of(ua),
           head_of(la).lerp(tail_of(la), 0.5) + V(0.03 * sx, 0, 0), tail_of(la), tail_of(ha)]
    pts = smooth(raw, 5)
    m = len(pts)

    def arm_w(t, sh=sh, ua=ua, la=la, ha=ha):
        if t < 0.08:
            return {"Chest": 1.0}
        if t < 0.18:
            return {"Chest": 0.5, sh: 0.5}
        if t < 0.45:
            return {ua: 1.0}
        if t < 0.52:
            k = (t - 0.45) / 0.07
            return {ua: 1 - k, la: k}
        if t > 0.86:
            return {ha: 1.0}
        return {la: 1.0}
    # (v0.144: the collar where it grows from the trunk, widening into it - "ramena vypadají divně": it stood stuck on)
    radii = [(0.21 - 0.12 * (j / (m - 1)) + 0.05 * g2(j / (m - 1) - 0.52, 0.05)) * (1.0 + 0.75 * math.exp(-(j / (m - 1)) / 0.07)) for j in range(m)]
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
# (v0.146, the user: "ty kořeny co útočí ze země jsou trapné, vypadají jako trojúhelník") Not one tapering cone: a knot of
# roots bursting out together - a great one rising crooked and curling over at its top into a hooked claw, three lesser
# ones twisting up round it and splaying, thorned, rootlets trailing from them, crimson sap running down the great one,
# and slabs of the floor heaved up and broken round its foot. Some 2.1 m (x1.6 in the game: its Height 3.4).
RW = lambda *a: {}     # (bark_tube weighs by t, loft and blob by point: no bones either way)


def root(pts, r0, r1, seed, n=16, ridges=7, depth=0.22, knots=()):
    m = len(pts)
    bark_tube(pts, [r1 + (r0 - r1) * (1 - j / (m - 1)) ** 1.3 for j in range(m)], RW, n=n, ridges=ridges, depth=depth, seed=seed,
              cap0=True, knots=knots)
    return pts


def thorns(pts, r0, r1, seed, every=3):
    m = len(pts)
    for j in range(2, m - 2, every):
        t = j / (m - 1)
        rr = r1 + (r0 - r1) * (1 - t) ** 1.3
        dd = (pts[j + 1] - pts[j - 1]).normalized()
        a = seed * 3.7 + j * 2.1
        outd = dd.cross(V(math.cos(a), math.sin(a), 0.2)).normalized()
        b0 = pts[j] + outd * rr * 0.8
        loft([(b0, rr * 0.35 + 0.006, rr * 0.35 + 0.006), (b0 + (outd * 1.0 + dd * 0.55).normalized() * (rr * 0.9 + 0.05), 0.003, 0.003)], RW, n=5)


# the great root: up crooked, its top bowed over and curled into a claw
_g = [V(0.0, 0.0, -0.25), V(0.04, 0.06, 0.25), V(-0.07, 0.14, 0.7), V(0.02, 0.02, 1.1), V(0.13, -0.12, 1.45), V(0.1, -0.08, 1.7)]
_g = smooth(_g, 5)
root(_g, 0.33, 0.15, 90.0, n=30, ridges=7, depth=0.32, knots=[(0.2, 0.4, 0.22), (0.4, 1.2, 0.24), (0.6, 2.6, 0.2), (0.8, 3.8, 0.2)])
thorns(_g, 0.33, 0.15, 1.0, every=4)
_top = _g[-1]
for k, (a, h, ln) in enumerate(((0.3, 0.42, 0.55), (2.4, 0.3, 0.45), (4.3, 0.36, 0.5))):     # three claws, each hooking over
    o = V(math.cos(a), math.sin(a), 0)
    cl = [_top - V(0, 0, 0.06), _top + o * 0.08 + V(0, 0, h * 0.45), _top + o * (ln * 0.45) + V(0, 0, h),
          _top + o * (ln * 0.85) + V(0, 0, h * 0.85), _top + o * ln + V(0, 0, h * 0.5), _top + o * (ln * 0.9) + V(0, 0, h * 0.3)]
    cl = smooth(cl, 4)
    root(cl, 0.15, 0.008, 140.0 + k, n=18, ridges=4, depth=0.22, knots=[(0.25, 1.0 + k, 0.18)])
    thorns(cl, 0.15, 0.008, 9.0 + k, every=5)
# sap running down it from a split near its top
for k, (u0, ln) in enumerate(((0.95, 0.35), (0.75, 0.5))):
    j0 = int(u0 * (len(_g) - 1))
    run = []
    for q in range(8):
        j = max(0, j0 - q * 2)
        rr = 0.15 + (0.33 - 0.15) * (1 - j / (len(_g) - 1)) ** 1.3
        run.append(_g[j] + V(0.0, -1.0, 0.0) * (rr * 0.95) + V(0.02 * math.sin(q * 1.3 + k), 0, 0))
    loft([(q, 0.03 * (1 - 0.07 * i) + 0.006, 0.012) for i, q in enumerate(run)], RW, mat=EYES, n=6)
# three lesser roots twisting up round it and splaying out, their tips hooked
for k, (a0, h, lean) in enumerate(((0.5, 1.35, 0.55), (2.6, 1.05, 0.7), (4.4, 1.55, 0.45))):
    pts = []
    for q in range(9):
        t = q / 8.0
        a = a0 + 1.7 * t                                          # (round the great one as they rise)
        rad = 0.2 + lean * t * t
        pts.append(V(math.cos(a) * rad, math.sin(a) * rad, -0.2 + h * t + 0.15 * math.sin(t * 3.0 + k)))
    tip = pts[-1]
    out = V(tip.x, tip.y, 0).normalized()
    pts += [tip + out * 0.12 + V(0, 0, 0.02), tip + out * 0.18 + V(0, 0, -0.1)]   # (hooked)
    pts = smooth(pts, 3)
    root(pts, 0.15, 0.008, 95.0 + k * 3.1, n=20, ridges=5, depth=0.28, knots=[(0.35, 1.0 + k, 0.2)])
    thorns(pts, 0.14, 0.008, 5.0 + k)
    # rootlets trailing from it, thin and crooked
    for q in (len(pts) // 3, len(pts) // 2):
        b0 = pts[q]
        d0 = V(b0.x, b0.y, 0).normalized() + V(0, 0, -0.6)
        tw = smooth(crooked(b0, (d0.x, d0.y, d0.z), 0.4, 3, 120.0 + k * 7 + q, kink=0.4, droop=0.3), 2)
        bark_tube(tw, [0.022 * (1 - j / (len(tw) - 1)) + 0.003 for j in range(len(tw))], RW, n=5, ridges=1, depth=0.05, seed=130 + k + q)
# the floor heaved up and broken round its foot: flat shards of it, tilted up away from the root
for k in range(8):
    a = k * 0.79 + 0.3 * math.sin(k * 2.3)
    rad = 0.45 + 0.1 * (k % 3)
    out = V(math.cos(a), math.sin(a), 0)
    tilt = math.radians(28 + 18 * ((k * 3) % 3))
    nrm = (V(0, 0, 1) * math.cos(tilt) + out * math.sin(tilt)).normalized()
    c = out * rad + V(0, 0, -0.03 + 0.04 * (k % 2))
    w = 0.17 + 0.06 * ((k * 5) % 3)
    loft([(c - nrm * 0.035, w, w * 0.75), (c + nrm * 0.035, w * 0.92, w * 0.7)], RW, n=5)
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
