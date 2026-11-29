# Builds the Reaper (Reaper.blend -> Assets/_CrimsonVeil/Art/Enemy/Reaper.fbx), the sixth boss (2026-11-29, the user:
# "další boss" ... "co třeba reaper s kosou?"): Death with his scythe, some 3.2 m, floating - no legs: a gaunt hunched
# figure in a long black robe whose hem frays into long tatters that trail over the floor; a deep cowl lined in the
# scarf's crimson, and in its shadow a skull - deep sockets with a coal of crimson far in each, the teeth bared, the jaw
# dropped a little; wide bell sleeves, from them bare bone: the forearm's two bones, a skeletal hand of long jointed
# fingers; a rope girdle with an hourglass of crimson sand hung from it (the user's "přesýpací hodiny"). Apart from the
# body, an object the game puts in his fist: a great scythe, a crooked snath with two grips and a long crescent blade,
# its edge crimson ("Scythe").
#   exec(open(r"C:\Dev\CrimsonVeil\ArtSource\reaper_build.py", encoding="utf-8").read())
# Built at a man's size and scaled by SCALE when the meshes and bones are made. Blender space: Z up, he faces -Y, his left
# is +X. Bones: the hero's / monk's names (no legs), the hem's tatters Tatter.<n>.<k>. The inside of the cowl, the
# sleeves and the robe is crimson: the solidify's inner shell takes the next material.
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\sculpt_kit.py", encoding="utf-8").read())

SCALE = globals().get("SCALE", 1.4)
CRIMSON = 1
GLOW = 2
CLOTH = []     # (face ranges of the cloth: the robe, the cowl, the sleeves, the tatters - lined in crimson; the rest is bone and rope)


def cloth(f, *a, **k):
    s0 = len(faces)
    r = f(*a, **k)
    CLOTH.append((s0, len(faces)))
    return r

# ---------------------------------------------------------------- the skeleton
BONES = []


def bone(name, head, tail, parent):
    BONES.append((name, V(*head), V(*tail), parent))


bone("Hips", (0, 0.0, 1.0), (0, 0.0, 1.25), None)
bone("Spine", (0, 0.0, 1.25), (0, -0.02, 1.5), "Hips")
bone("Chest", (0, -0.02, 1.5), (0, -0.07, 1.74), "Spine")
bone("Neck", (0, -0.08, 1.74), (0, -0.13, 1.86), "Chest")
bone("Head", (0, -0.13, 1.86), (0, -0.16, 2.1), "Neck")
for side, sx in (("L", 1.0), ("R", -1.0)):
    bone("Shoulder." + side, (0.1 * sx, -0.04, 1.71), (0.34 * sx, -0.04, 1.69), "Chest")
    # (both arms hang alike at rest - the game poses the arm on the camera's side with one set of angles)
    bone("UpperArm." + side, (0.34 * sx, -0.04, 1.69), (0.41 * sx, -0.06, 1.37), "Shoulder." + side)
    bone("LowerArm." + side, (0.41 * sx, -0.06, 1.37), (0.43 * sx, -0.18, 1.1), "UpperArm." + side)
    bone("Hand." + side, (0.43 * sx, -0.18, 1.1), (0.44 * sx, -0.22, 0.99), "LowerArm." + side)
B = {n: (h, t) for n, h, t, p in BONES}


def head_of(n):
    return B[n][0]


def tail_of(n):
    return B[n][1]


def body_w(p, s):
    z = p.z
    if z > 1.6 and abs(p.x) > 0.15:
        sb = "Shoulder.L" if p.x > 0 else "Shoulder.R"
        t = min(1.0, (abs(p.x) - 0.15) / 0.12)
        return {"Chest": 1 - 0.7 * t, sb: 0.7 * t}
    if z > 1.52:
        return {"Chest": 1.0}
    if z > 1.32:
        t = (z - 1.32) / 0.2
        return {"Spine": 1 - t, "Chest": t}
    if z > 1.1:
        t = (z - 1.1) / 0.22
        return {"Hips": 1 - t, "Spine": t}
    return {"Hips": 1.0}


def smooth_rows(keys, steps):
    """Rows between the keys on a Catmull-Rom curve."""
    out = []
    m = len(keys)
    for i in range(m - 1):
        k0, k1, k2, k3 = keys[max(i - 1, 0)], keys[i], keys[i + 1], keys[min(i + 2, m - 1)]
        for st in range(steps):
            u = st / steps
            out.append(tuple(0.5 * ((2 * k1[q]) + (-k0[q] + k2[q]) * u + (2 * k0[q] - 5 * k1[q] + 4 * k2[q] - k3[q]) * u * u
                                    + (-k0[q] + 3 * k1[q] - 3 * k2[q] + k3[q]) * u ** 3) for q in range(4)))
    out.append(keys[-1])
    return out


def row_at(rows, z):
    for a, b in zip(rows, rows[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0]) if a[0] != b[0] else 0.0
            return tuple(a[q] + (b[q] - a[q]) * t for q in range(4))
    return rows[0] if z > rows[0][0] else rows[-1]


# ---------------------------------------------------------------- the robe: from the shoulders to the hem, gaunt, long folds
ROBE_KEYS = [(1.75, 0.33, 0.2, -0.03), (1.62, 0.33, 0.21, -0.02), (1.46, 0.29, 0.2, -0.01), (1.3, 0.255, 0.185, 0.0),
             (1.2, 0.235, 0.175, 0.0), (1.1, 0.255, 0.19, 0.0), (0.95, 0.29, 0.22, 0.01), (0.8, 0.32, 0.25, 0.02),
             (0.68, 0.345, 0.275, 0.03), (0.58, 0.36, 0.29, 0.03)]
_RROWS = smooth_rows(ROBE_KEYS, 5)
HEM = 0.58


def fold_k(z):
    return 0.25 + 0.75 * max(0.0, min(1.0, (1.3 - z) / 0.6))


def robe_disp(z, th, p, out):
    d = out * 0.02 * fold_k(z) * math.sin(th * 9 + 0.9 * noise.noise(Vector((th * 1.5, z * 2.0, 0.7))))
    d = d + out * 0.008 * fold_k(z) * math.sin(th * 23 + 2.0 * noise.noise(Vector((th * 3, z * 4, 1.9))))
    d = d - out * 0.025 * g2(z - 1.2, 0.04)                                       # drawn in by the girdle
    d = d + out * 0.004 * noise.noise(Vector((th * 6, z * 12, 3.3)))
    # the hunch: the back rounded, the chest hollow
    d = d + V(0, 0.03, 0) * g2(z - 1.6, 0.12) * max(0.0, -math.sin(th))
    return d


def robe_surf(z, th, lift=0.0):
    zz, rx, ry, cy = row_at(_RROWS, z)
    q = V(math.cos(th) * rx, cy - math.sin(th) * ry, z)
    o = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
    return q + robe_disp(z, th, q, o) + o * lift


cloth(ring_loft, _RROWS, body_w, n=96, disp=robe_disp, closed_top=True)

# the hem's tatters: long strips torn ragged and pointed, trailing over the floor (the hem floats; he has no feet)
NTAT = 6
TAT_ANG = [2 * math.pi * (k + 0.5) / NTAT for k in range(NTAT)]
TAT_LEN = 0.5


def tat_at(z, th, lift=0.0):
    u = (HEM - z) / TAT_LEN
    rx = 0.36 + 0.07 * u + lift
    ry = 0.29 + 0.06 * u + lift
    return V(math.cos(th) * rx, 0.03 - math.sin(th) * ry + 0.14 * max(0.0, u) ** 2, z)


TAT = [[tat_at(HEM + 0.02 - 0.13 * k, a, -0.03) for k in range(5)] for a in TAT_ANG]
for n_, pts in enumerate(TAT):
    parent = "Hips"
    for k in range(4):
        bone("Tatter.%d.%d" % (n_, k), tuple(pts[k]), tuple(pts[k + 1]), parent)
        parent = "Tatter.%d.%d" % (n_, k)


def tat_w(p, s):
    th = math.atan2(-(p.y - 0.03), p.x) % (2 * math.pi)
    step = 2 * math.pi / NTAT
    f0 = (th - TAT_ANG[0]) / step
    j0 = int(math.floor(f0)) % NTAT
    u = f0 - math.floor(f0)
    u = u * u * (3 - 2 * u)
    j1 = (j0 + 1) % NTAT
    depth = HEM + 0.02 - p.z
    k = min(3, max(0, int(depth / 0.13)))
    f = max(0.0, min(1.0, depth / 0.12)) * 0.9
    w = {"Hips": 1.0 - f}
    w["Tatter.%d.%d" % (j0, k)] = f * (1 - u)
    w["Tatter.%d.%d" % (j1, k)] = w.get("Tatter.%d.%d" % (j1, k), 0.0) + f * u
    return w


NSTRIP = 22
_t0 = len(faces)
for sI in range(NSTRIP):
    a = 2 * math.pi * (sI + 0.3 * math.sin(sI * 1.9)) / NSTRIP
    half = math.pi / NSTRIP * (1.05 + 0.25 * math.sin(sI * 2.3))
    ln = TAT_LEN * (0.4 + 0.75 * (0.5 + 0.5 * math.sin(sI * 2.7 + 1.0)) ** 1.5)
    NZ, NX = 12, 4
    rows = []
    for j in range(NZ + 1):
        v = j / float(NZ)
        z = HEM + 0.05 - (0.05 + ln) * v
        wid = 1.0 - 0.85 * max(0.0, (v - 0.35) / 0.65) ** 1.3                      # torn to a point
        row = []
        for i in range(NX + 1):
            uu = i / float(NX)
            th = a + half * (uu - 0.5) * 2 * wid + 0.04 * v * math.sin(sI * 3.1)
            flut = 0.03 * v * noise.noise(Vector((sI * 1.3, v * 3.0, 0.5))) + 0.012 * math.sin(math.pi * uu)
            zz = z - (0.03 * v * noise.noise(Vector((th * 8, sI, 2.2))) if j == NZ else 0.0)
            q = tat_at(zz, th, 0.004 + flut + 0.008 * (sI % 2))
            row.append(add_vert(q, tat_w(q, 0)))
        rows.append(row)
    for j in range(NZ):
        for i in range(NX):
            faces.append((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i])); fmat.append(INK)   # (facing out: the lining in)
CLOTH.append((_t0, len(faces)))

# ---------------------------------------------------------------- the girdle: a knotted rope, the hourglass hung from it
GZ = 1.2
_gr = []
for k in range(64):
    th = 2 * math.pi * k / 64
    _gr.append(robe_surf(GZ, th, 0.012))
tube_loop(_gr, 0.016, lambda p, s: {"Hips": 0.5, "Spine": 0.5}, n=8, normal=V(0, 0, 1))
for k in range(64):     # its twist
    th = 2 * math.pi * k / 64
    blob(robe_surf(GZ + 0.01 * math.sin(k * 1.6), th, 0.022), 0.006, lambda p, s: {"Hips": 0.5, "Spine": 0.5}, seg=6, rings=4, scale=(1.4, 1.4, 0.8))
_kn = robe_surf(GZ, math.pi / 2 - 0.45, 0.03)
blob(_kn, 0.03, W("Hips"), seg=12, rings=8, scale=(1.0, 0.8, 1.1))
for e, (dx, ln) in enumerate(((0.03, 0.42), (-0.02, 0.3))):   # the ends hanging, frayed
    pts = [_kn + V(dx, -0.01, -0.02), _kn + V(dx * 1.5, -0.03, -ln * 0.5), _kn + V(dx * 2.0, -0.02, -ln)]
    loft([(pts[0], 0.014, 0.014), (pts[1], 0.013, 0.013), (pts[2], 0.012, 0.012)], W("Hips"), n=8)
    for f in range(4):
        fa = 2 * math.pi * f / 4
        loft([(pts[2], 0.005, 0.005), (pts[2] + V(0.015 * math.cos(fa), 0.015 * math.sin(fa), -0.05), 0.001, 0.001)], W("Hips"), n=4)
# the hourglass on his right hip: two plates, three turned posts, crimson sand run down
_hg = robe_surf(1.04, math.pi + 0.35, 0.09)
HG_H, HG_R = 0.2, 0.065
for zz in (HG_H / 2, -HG_H / 2):
    loft([(_hg + V(0, 0, zz - 0.012), HG_R, HG_R), (_hg + V(0, 0, zz + 0.012), HG_R, HG_R)], W("Hips"), n=20)
for k in range(3):
    a = 2 * math.pi * k / 3 + 0.4
    o = V(math.cos(a), math.sin(a), 0) * HG_R * 0.78
    loft([(_hg + o + V(0, 0, -HG_H / 2), 0.007, 0.007), (_hg + o + V(0, 0, -0.04), 0.009, 0.009), (_hg + o, 0.006, 0.006),
          (_hg + o + V(0, 0, 0.04), 0.009, 0.009), (_hg + o + V(0, 0, HG_H / 2), 0.007, 0.007)], W("Hips"), n=8)
# its sand: a little left above, a cone, the heap below, the thread between
loft([(_hg + V(0, 0, 0.075), 0.045, 0.045), (_hg + V(0, 0, 0.035), 0.022, 0.022), (_hg + V(0, 0, 0.012), 0.003, 0.003)], W("Hips"), mat=CRIMSON, n=16)
loft([(_hg + V(0, 0, -0.088), 0.052, 0.052), (_hg + V(0, 0, -0.06), 0.04, 0.04), (_hg + V(0, 0, -0.035), 0.003, 0.003)], W("Hips"), mat=CRIMSON, n=16)
loft([(_hg + V(0, 0, 0.012), 0.0025, 0.0025), (_hg + V(0, 0, -0.035), 0.0025, 0.0025)], W("Hips"), mat=CRIMSON, n=6)
_top = _hg + V(0, 0, HG_H / 2 + 0.012)
for k in range(4):      # its chain up to the girdle
    c = _top.lerp(robe_surf(GZ - 0.01, math.pi + 0.3, 0.02), (k + 0.5) / 4)
    nrm = V(1, 0, 0) if k % 2 else V(0, 1, 0)
    up = V(0, 0, 1)
    side = nrm.cross(up)
    tube_loop([c + side * 0.011 * math.cos(2 * math.pi * q / 12) + up * 0.018 * math.sin(2 * math.pi * q / 12) for q in range(12)],
              0.0035, W("Hips"), n=6, normal=nrm)

# ---------------------------------------------------------------- the cowl, deep; in its shadow the skull
HC = V(0, -0.15, 1.98)
HOOD_ROWS = [(HC.z + 0.25, 0.008, 0.008, HC.y + 0.16), (HC.z + 0.225, 0.06, 0.07, HC.y + 0.12), (HC.z + 0.18, 0.12, 0.14, HC.y + 0.07),
             (HC.z + 0.11, 0.155, 0.18, HC.y + 0.035), (HC.z + 0.02, 0.168, 0.195, HC.y + 0.02), (HC.z - 0.07, 0.165, 0.195, HC.y + 0.025),
             (HC.z - 0.14, 0.17, 0.19, HC.y + 0.04), (1.82, 0.27, 0.23, -0.05), (1.77, 0.39, 0.27, -0.04), (1.71, 0.43, 0.29, -0.03),
             (1.66, 0.44, 0.3, -0.03)]
_HROWS = smooth_rows(HOOD_ROWS, 6)
OPEN_Z, OPEN_DZ, OPEN_DTH = HC.z - 0.02, 0.145, 0.82


def hood_open(z, th):
    return ((th - math.pi / 2) / OPEN_DTH) ** 2 + ((z - OPEN_Z) / OPEN_DZ) ** 2


def hood_keep(z, th):
    return hood_open(z, th) > 1.0


def hood_disp(z, th, p, out):
    d = out * 0.004 * noise.noise(Vector((th * 3, z * 10, 4.4)))
    o = hood_open(z, th)
    d = d + out * 0.018 * g2(o - 1.0, 0.25) * (1.0 if z > HC.z - 0.16 else 0.0)            # the rim rolled out round the opening
    d = d + V(0, -0.025, 0) * g2(o - 1.0, 0.6) * (1.0 if z > OPEN_Z else 0.4)              # the brow of the cowl overhanging
    d = d + out * 0.012 * math.sin(th * 6 + 1.2 * noise.noise(Vector((th, z * 3, 1.1)))) * max(0.0, min(1.0, (1.86 - z) / 0.08))   # the capelet's folds
    d = d + out * 0.007 * math.sin(th * 13 + z * 20) * g2(z - (HC.z - 0.15), 0.04) * (1.0 if o > 1.3 else 0.0)   # gathered under the chin
    if z < 1.72:      # the capelet's hem ragged, longer before and behind
        d = d + V(0, 0, -0.04 * (0.5 + 0.5 * noise.noise(Vector((th * 6.0, 5.1, 0.0)))) - 0.06 * abs(math.sin(th)) ** 3)
    return d


def hood_w(p, s):
    if p.z > HC.z - 0.12:
        return {"Head": 1.0}
    if p.z > 1.86:
        return {"Neck": 0.6, "Head": 0.4}
    return body_w(p, s)


def hood_gap(z):
    """Half the opening's angle at height z (0 where the cowl is closed)."""
    t = (z - OPEN_Z) / OPEN_DZ
    return OPEN_DTH * math.sqrt(max(0.0, 1.0 - t * t))


def hood_build(rows, n=128):
    rings = []
    for (z, rx, ry, cy) in rows:
        g = hood_gap(z)
        ring = []
        for k in range(n + 1):
            th = math.pi / 2 + g + (2 * math.pi - 2 * g) * k / n
            out = V(math.cos(th) * rx, -math.sin(th) * ry, 0)
            q = V(0, cy, z) + out
            o = V(math.cos(th) / max(rx, 1e-4), -math.sin(th) / max(ry, 1e-4), 0).normalized()
            q = q + hood_disp(z, th, q, o)
            ring.append(add_vert(q, hood_w(q, 0)))
        rings.append(ring)
    for i in range(len(rows) - 1):
        for k in range(n):
            faces.append((rings[i][k], rings[i][k + 1], rings[i + 1][k + 1], rings[i + 1][k])); fmat.append(INK)
    top = rings[0]
    ci = add_vert(sum((verts[j] for j in top), Vector()) / len(top), vweights[top[0]])
    for k in range(n):
        faces.append((ci, top[k + 1], top[k])); fmat.append(INK)


cloth(hood_build, smooth_rows(HOOD_ROWS, 10))


def hood_surf(z, th, lift=0.0):
    zz, rx, ry, cy = row_at(_HROWS, z)
    q = V(0, cy, z) + V(math.cos(th) * rx, -math.sin(th) * ry, 0)
    o = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
    return q + hood_disp(z, th, q, o) + o * lift


# the skull: gaunt, a little forward in the cowl - deep sockets, the nose's hole, cheekbones, the teeth bared
SK = HC + V(0, -0.015, 0.0)
# (v0.147) The skull is rows round it with its features cut in metres (th: pi/2 the very front), not a sphere
# displaced by directions: so the sockets came out shallow bumps. The cranium long behind and high, the face narrow
# under the cheekbones, the maxilla narrower still where the teeth sit.
SKULL_KEYS = [(0.094, 0.004, 0.004, 0.022), (0.088, 0.03, 0.045, 0.02), (0.075, 0.05, 0.072, 0.017), (0.05, 0.065, 0.092, 0.013),
              (0.02, 0.07, 0.1, 0.009), (-0.01, 0.069, 0.1, 0.006), (-0.035, 0.064, 0.094, 0.002), (-0.052, 0.054, 0.08, -0.008),
              (-0.066, 0.043, 0.066, -0.02), (-0.077, 0.036, 0.056, -0.027), (-0.086, 0.026, 0.04, -0.03), (-0.092, 0.004, 0.004, -0.03)]
SK_ROWS = [(SK.z + z, rx, ry, SK.y + cy) for z, rx, ry, cy in SKULL_KEYS]
EYE_U, EYE_Z, EYE_RU, EYE_RZ, EYE_D = 0.46, 0.004, 0.34, 0.027, 0.032


def _bowl(r2):
    return max(0.0, 1.0 - r2) ** 0.7


def skull_h(zz, th):
    u = math.atan2(math.sin(th - math.pi / 2), math.cos(th - math.pi / 2))     # 0 at the very front
    front = max(0.0, math.cos(u))
    h = 0.0
    for sx in (1, -1):
        r2 = ((u - sx * EYE_U) / EYE_RU) ** 2 + ((zz - EYE_Z) / EYE_RZ) ** 2
        h -= EYE_D * _bowl(r2)                                                   # the sockets: deep bowls
        h += 0.004 * g2(math.sqrt(r2) - 1.05, 0.12)                               # their rims
        h += 0.006 * g2(u - sx * 0.82, 0.14) * g2(zz + 0.026, 0.012)              # the cheekbones
        h -= 0.005 * g2(u - sx * 1.35, 0.25) * g2(zz - 0.02, 0.02)                # the temples hollow
    h += 0.004 * g2(zz - 0.034, 0.008) * g2(u, 0.75) * front                      # the brow ridge
    h -= 0.002 * g2(u, 0.06) * g2(zz - 0.03, 0.015)                               # (between the brows)
    nz = (zz + 0.032) / 0.02                                                      # the nose's hole: a heart, wider below
    if -1.0 < nz < 1.0:
        wid = 0.08 + 0.09 * (1.0 - nz) / 2.0
        h -= 0.026 * _bowl((u / wid) ** 2 + nz * nz) * front
    h -= 0.004 * g2(zz + 0.052, 0.01) * g2(u, 0.5)                                 # under the nose, before the teeth
    h += 0.0012 * noise.noise(Vector((u * 6, zz * 60, 1.7)))                      # old bone, pitted
    h -= 0.0015 * g2(u - math.pi, 0.02) * (1.0 if zz > 0.0 else 0.0)              # (the suture over the crown, behind)
    return h


def skull_disp(z, th, p, out):
    return out * skull_h(z - SK.z, th)


ring_loft(smooth_rows(SK_ROWS, 5), W("Head"), n=96, disp=skull_disp, closed_top=True, cap_end=True)
_SKR = smooth_rows(SK_ROWS, 5)


def skull_surf(zz, th, lift=0.0):
    z = SK.z + zz
    _, rx, ry, cy = row_at(_SKR, z)
    q = V(math.cos(th) * rx, cy - math.sin(th) * ry, z)
    o = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
    return q + o * (skull_h(zz, th) + lift)


for sx in (1, -1):      # the coals on the sockets' floors
    e = skull_surf(EYE_Z, math.pi / 2 - sx * EYE_U, 0.004)
    blob(e, 0.0058, W("Head"), mat=GLOW, seg=12, rings=8, scale=(1.2, 0.6, 1.0))
# the upper teeth along the maxilla's lower edge, long, bared, gapped
_TZ = -0.08
for k in range(10):
    u = (k - 4.5) / 4.5 * 1.05
    base = skull_surf(_TZ, math.pi / 2 + u, -0.004)
    ln = (0.02 - 0.006 * abs(u)) * (0.85 + 0.3 * (0.5 + 0.5 * math.sin(k * 2.9)))
    blob(base + V(0, 0, -ln * 0.45), 1.0, W("Head"), seg=10, rings=8, scale=(0.0045 - 0.0009 * abs(u), 0.005, ln * 0.55))
# the jaw dropped, as in a scream: a U of flat bone under the teeth, its rami rising behind to the hinges
_JD = 0.016
_jp = []
for k in range(17):
    u = (k - 8) / 8.0 * 1.25
    q = skull_surf(_TZ, math.pi / 2 + u, -0.006) + V(0, 0, -0.034 - _JD * math.cos(u * 0.8))
    _jp.append(q)
for sx_, end in ((1, 0), (-1, -1)):
    h_ = skull_surf(-0.058, math.pi / 2 - sx_ * 1.55, -0.008)
    if end == 0:
        _jp.insert(0, h_)
    else:
        _jp.append(h_)
_jp = [q for q, t in chain(_jp, 3)]
loft([(q, 0.0075, 0.012) for q in _jp], W("Head"), n=10)
_chin = _jp[len(_jp) // 2]
blob(_chin + V(0, -0.004, -0.008), 0.012, W("Head"), seg=12, rings=8, scale=(1.5, 0.7, 0.8))
for k in range(9):     # the lower teeth along the jaw's front, shorter, some missing
    if k in (2, 6):
        continue
    u = (k - 4) / 4.0 * 0.95
    q = skull_surf(_TZ, math.pi / 2 + u, -0.007) + V(0, 0, -0.034 - _JD * math.cos(u * 0.8) + 0.014)
    blob(q, 1.0, W("Head"), seg=8, rings=6, scale=(0.0042, 0.0048, 0.0085))
# the neck's vertebrae, going down into the dark
_nk = [SK + V(0, 0.04, -0.07), SK + V(0, 0.055, -0.11), SK + V(0, 0.07, -0.15), SK + V(0, 0.08, -0.2)]
loft([(q, 0.011, 0.011) for q in _nk], lambda p, s: {"Head": 1.0} if s < 0.2 else {"Neck": 1.0}, n=10)   # the spine of the neck
for k in range(5):      # its vertebrae on it, each with its spur behind
    q = _nk[0].lerp(_nk[-1], (k + 0.5) / 5)
    blob(q, 0.017, lambda p, s: {"Neck": 1.0}, seg=12, rings=8, scale=(1.1, 0.9, 0.5))
    loft([(q + V(0, 0.01, 0), 0.006, 0.004), (q + V(0, 0.03, -0.008), 0.002, 0.002)], lambda p, s: {"Neck": 1.0}, n=6)

# ---------------------------------------------------------------- arms: wide bell sleeves; from them bare bone
for side, sx in (("L", 1.0), ("R", -1.0)):
    sh, ua, la, ha = "Shoulder." + side, "UpperArm." + side, "LowerArm." + side, "Hand." + side
    a, b = head_of(ua), tail_of(ua)
    a2, b2 = head_of(la), tail_of(la)
    path = [V(0.16 * sx, -0.03, 1.71), a + V(0, 0, 0.02), a.lerp(b, 0.5), b, a2.lerp(b2, 0.4), a2.lerp(b2, 0.72)]
    path = [q for q, t in chain(path, 6)]
    m = len(path)
    secs, ws = [], []
    for j, q in enumerate(path):
        t = j / (m - 1)
        r = 0.1 + 0.02 * t + 0.1 * max(0.0, (t - 0.55) / 0.45) ** 1.6                  # widening to a bell
        secs.append((q, r, r * 0.92))
        if t < 0.1:
            ws.append({sh: 0.5, "Chest": 0.5})
        elif t < 0.45:
            ws.append({ua: 1.0})
        elif t < 0.6:
            k = (t - 0.45) / 0.15
            ws.append({ua: 1 - k, la: k})
        else:
            ws.append({la: 1.0})

    def sleeve(i, k, p, c, m=m):
        t = i / (m - 1)
        th = 2 * math.pi * k / 20
        dd = (p - c).normalized()
        f = dd * (0.012 * t * math.sin(th * 4 + i * 0.4) + 0.004 * noise.noise(Vector((th * 2, t * 6, 3.0))))
        if i == m - 1:      # its cuff torn ragged
            f = f + (path[-1] - path[-2]).normalized() * (0.03 * noise.noise(Vector((th * 3.0, 7.7, sx))) - 0.015)
        return f
    cloth(loft, secs, lambda p, s, ws=ws, m=m: ws[min(m - 1, int(round(s * (m - 1))))], n=20, disp=sleeve, cap0=True, cap1=False)
    # the forearm's two bones out of the cuff to the wrist, knobbed at it
    d = (b2 - a2).normalized()
    u_, v_ = frame(d)
    for o, r in ((0.011, 0.0095), (-0.011, 0.008)):
        p0 = a2.lerp(b2, 0.45) + u_ * o
        p1 = b2 + u_ * o * 0.9
        loft([(p0, r * 1.2, r * 1.2), (p0.lerp(p1, 0.3), r, r), (p0.lerp(p1, 0.75), r * 0.85, r * 0.85), (p1, r * 1.35, r * 1.2)], W(la), n=10)
    # the hand: the wrist's small bones, five long fingers of three jointed bones each (the thumb two), curled to a claw
    ha0, ha1 = head_of(ha), tail_of(ha)
    hd = (ha1 - ha0).normalized()
    palm_in = V(-sx, 0, 0)
    spread = hd.cross(palm_in).normalized()
    blob(ha0 + hd * 0.012, 0.022, W(ha), seg=12, rings=8, scale=(1.0, 0.8, 1.0))
    for i, off in enumerate((-0.026, -0.009, 0.009, 0.025)):
        base = ha0 + hd * 0.015 + spread * off * 0.6
        knuck = ha1 + spread * off + hd * 0.008
        loft([(base, 0.005, 0.005), (base.lerp(knuck, 0.5), 0.0042, 0.0042), (knuck, 0.0058, 0.0058)], W(ha), n=8)     # the metacarpal
        lens = (0.05, 0.036, 0.028) if i in (1, 2) else (0.044, 0.031, 0.024)
        pts, dirn = [knuck], hd.copy()
        for k, ln in enumerate(lens):
            dirn = (dirn + palm_in * math.tan(math.radians(16 + 12 * k))).normalized()
            pts.append(pts[-1] + dirn * ln)
        name = "Finger.%s.%d" % (side, i)
        parent = ha
        for k in range(3):
            bone("%s.%d" % (name, k), tuple(pts[k]), tuple(pts[k + 1]), parent)
            parent = "%s.%d" % (name, k)
        for k in range(3):
            bw = {"%s.%d" % (name, k): 1.0}
            r0 = 0.0052 - 0.0009 * k
            loft([(pts[k], r0 * 1.25, r0 * 1.15), (pts[k].lerp(pts[k + 1], 0.5), r0 * 0.8, r0 * 0.75), (pts[k + 1], r0 * 1.15 if k < 2 else r0 * 0.5, r0)],
                 lambda p, s, bw=bw: bw, n=8)
            blob(pts[k], r0 * 1.35, lambda p, s, bw=bw: bw, seg=8, rings=6)            # the knuckle
        tip = pts[3]
        loft([(tip, 0.003, 0.003), (tip + dirn * 0.012 + palm_in * 0.004, 0.0006, 0.0006)], lambda p, s, nm=name: {nm + ".2": 1.0}, n=6)   # a claw of bone
    tb = ha0 + hd * 0.02 + spread * (-0.03) + palm_in * 0.008
    tdir = (hd * 0.5 + spread * (-0.55) + palm_in * 0.45).normalized()
    t1 = tb + tdir * 0.04
    t2 = t1 + (tdir + palm_in * 0.5).normalized() * 0.032
    bone("Thumb.%s.0" % side, tuple(tb), tuple(t1), ha)
    bone("Thumb.%s.1" % side, tuple(t1), tuple(t2), "Thumb.%s.0" % side)
    loft([(tb, 0.0065, 0.0065), (tb.lerp(t1, 0.5), 0.005, 0.005), (t1, 0.0062, 0.0062)], lambda p, s, side=side: {"Thumb.%s.0" % side: 1.0}, n=8)
    loft([(t1, 0.0055, 0.0055), (t1.lerp(t2, 0.5), 0.0042, 0.0042), (t2, 0.0025, 0.0025)], lambda p, s, side=side: {"Thumb.%s.1" % side: 1.0}, n=8)
    blob(t1, 0.0075, lambda p, s, side=side: {"Thumb.%s.1" % side: 1.0}, seg=8, rings=6)

# ---------------------------------------------------------------- armature + body mesh (scaled to his size here)
arm = bpy.data.armatures.new("ReaperRig")
rig = bpy.data.objects.new("ReaperRig", arm)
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
        b.use_connect = (parent.startswith("Finger.") or parent.startswith("Tatter.") or parent.startswith("Thumb.")) \
            and (eb[parent].tail - h * SCALE).length < 1e-5
with bpy.context.temp_override(**_ctx):
    bpy.ops.object.mode_set(mode='OBJECT')

MATS = (("ReaperInk", (0.07, 0.07, 0.08, 1)), ("ReaperCrimson", (0.6, 0.03, 0.04, 1)), ("ReaperEyes", (1.0, 0.05, 0.05, 1)))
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


def apply_mods(ob, thick=None, smooth=1, lining=0):
    if thick:
        s = ob.modifiers.new("Thick", 'SOLIDIFY'); s.thickness = thick; s.offset = -1.0; s.use_even_offset = False
        s.material_offset = lining           # (the inner shell crimson: the cowl's, the sleeves' and the robe's lining)
    if smooth:
        s = ob.modifiers.new("Smooth", 'SUBSURF'); s.levels = smooth; s.render_levels = smooth
    if globals().get("RAW", False):
        return
    with bpy.context.temp_override(window=_win, screen=_win.screen, active_object=ob, object=ob, selected_objects=[ob]):
        for m in list(ob.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)


def make_part(name, keep):
    """A mesh of the faces keep(i) is true for (their vertices only), skinned to the rig."""
    sel = [i for i in range(len(faces)) if keep(i)]
    remap = {}
    vs, fs, ms, ws = [], [], [], []
    for i in sel:
        f = []
        for vi in faces[i]:
            if vi not in remap:
                remap[vi] = len(vs)
                vs.append(verts[vi])
                ws.append(vweights[vi])
            f.append(remap[vi])
        fs.append(tuple(f)); ms.append(fmat[i])
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v * SCALE) for v in vs], [], fs)
    me.validate()
    me.update()
    me.shade_smooth()
    for mname, _ in MATS:
        me.materials.append(bpy.data.materials[mname])
    for poly, m in zip(me.polygons, ms):
        poly.material_index = m
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    groups = {}
    for vi, w in enumerate(ws):
        tot = sum(w.values())
        if tot <= 0:
            continue
        for bn, x in w.items():
            g = groups.get(bn) or ob.vertex_groups.new(name=bn)
            groups[bn] = g
            g.add([vi], x / tot, 'REPLACE')
    return ob


_is_cloth = [False] * len(faces)
for a0, a1 in CLOTH:
    for i in range(a0, a1):
        _is_cloth[i] = True
body = make_part("Reaper", lambda i: _is_cloth[i])
bones_ob = make_part("ReaperBones", lambda i: not _is_cloth[i])
apply_mods(body, thick=0.01, smooth=0, lining=1)
apply_mods(bones_ob, thick=0.004, smooth=0, lining=0)
for ob in (body, bones_ob):
    mod = ob.modifiers.new("Armature", 'ARMATURE')
    mod.object = rig


def reset():
    verts.clear(); faces.clear(); fmat.clear(); vweights.clear()


NOW = lambda p, s: {}

# ---------------------------------------------------------------- the scythe: origin at the lower grip, the snath up +z, the blade forward (-y)
reset()
SN0, SN1 = -0.55, 1.55


def snath(z):
    return V(0.0, 0.035 * math.sin((z - SN0) * 2.2) - 0.02 * (z - SN0), z)


_sn = [snath(SN0 + (SN1 - SN0) * k / 30.0) for k in range(31)]
loft([(q, 0.024 - 0.003 * (k / 30.0), 0.022 - 0.003 * (k / 30.0)) for k, q in enumerate(_sn)], NOW, n=14,
     disp=lambda i, k, p, c: (p - c).normalized() * (0.0025 * noise.noise(Vector((p.x * 30, p.y * 30, p.z * 5))) +
                                                    0.004 * g2(math.sin(p.z * 9.0 + 1.0), 0.15)))     # old wood, worn, its knots
blob(snath(SN0), 0.03, NOW, seg=12, rings=8, scale=(1.0, 1.0, 0.8))
for zg in (0.0, 0.62):       # the two grips (nibs) standing out behind, knobbed
    g0 = snath(zg)
    loft([(g0, 0.016, 0.016), (g0 + V(0, 0.07, 0.02), 0.014, 0.014), (g0 + V(0, 0.13, 0.035), 0.016, 0.016)], NOW, n=10)
    blob(g0 + V(0, 0.135, 0.036), 0.022, NOW, seg=10, rings=8)
    tube_loop([g0 + V(0.03 * math.cos(2 * math.pi * q / 16), 0.03 * math.sin(2 * math.pi * q / 16), 0) for q in range(16)], 0.006, NOW, n=6)
# the blade: a long crescent from the snath's top, forward and drooping, its edge on the inside of the curve
BL_N, BL_M = 70, 18
BL_LEN = 1.05


def blade_spine(u):
    top = snath(SN1)
    return top + V(0.0, -BL_LEN * u, 0.04 - 0.36 * u ** 1.7 + 0.06 * math.sin(u * math.pi) )


def blade_w(u):
    return 0.15 * (1 - u) ** 0.75 + 0.004


def blade_pt(j, i, front):
    u = j / (BL_N - 1)
    v = i / BL_M
    sp = blade_spine(u)
    nxt = blade_spine(min(1.0, u + 0.01)) - blade_spine(max(0.0, u - 0.01))
    t = nxt.normalized()
    down = V(0, 0, -1)
    nrm = (down - t * down.dot(t)).normalized()          # towards the inside of the curve, in the blade's plane
    q = sp + nrm * blade_w(u) * v
    thick = (0.011 * (1 - v) ** 0.8 + 0.0008) * (1 - 0.6 * u)
    pit = 0.0012 * noise.noise(Vector((q.y * 25, q.z * 25, 3.0)))
    nick = 0.006 * g2(v - 1.0, 0.06) * max(0.0, noise.noise(Vector((u * 30, 1.7, 0.0))))
    q = q - nrm * nick
    return V((thick + pit) * (1 if front else -1), q.y, q.z)


for front in (True, False):
    idx = [[add_vert(blade_pt(j, i, front), {}) for i in range(BL_M + 1)] for j in range(BL_N)]
    for j in range(BL_N - 1):
        for i in range(BL_M):
            q = (idx[j][i], idx[j][i + 1], idx[j + 1][i + 1], idx[j + 1][i])
            uu = (j + 0.5) / (BL_N - 1)
            vv = (i + 0.5) / BL_M
            wet = vv > 0.72      # (a clean band along the edge: a ragged one, face by face, stepped like stairs)
            faces.append(q if front else tuple(reversed(q))); fmat.append(CRIMSON if wet else INK)   # (as the axe's: facing out)
loft([(blade_spine(u) + V(0, 0, 0.002), 0.012 * (1 - 0.6 * u) + 0.001, 0.005) for u in [k / 20.0 for k in range(21)]], NOW, n=8)   # its back, thick
# the heel bound to the snath: an iron collar, a wedge
_tp = snath(SN1)
for k in range(3):
    zc = SN1 - 0.03 - 0.035 * k
    tube_loop([snath(zc) + V(0.03 * math.cos(2 * math.pi * q / 18), 0.03 * math.sin(2 * math.pi * q / 18), 0) for q in range(18)], 0.007, NOW, n=6)
loft([(_tp + V(0, 0.01, -0.12), 0.026, 0.026), (_tp + V(0, 0.0, 0.03), 0.03, 0.03), (_tp + V(0, -0.03, 0.07), 0.022, 0.018)], NOW, n=12)
scythe = make_mesh("Scythe")
apply_mods(scythe, smooth=1)
# rest: the scythe upright in his left fist beside him
scythe.location = (tail_of("Hand.L") + V(0.0, -0.01, 0.0)) * SCALE

bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\Reaper.blend")
_parts = [scythe, bones_ob]
result = {"verts": len(body.data.vertices), "faces": len(body.data.polygons), "bones": len(BONES),
          "dims": [round(x, 3) for x in body.dimensions], "parts": {o.name: len(o.data.vertices) for o in _parts}}

if globals().get("EXPORT", True):
    sel = [rig, body] + _parts
    for o in bpy.context.scene.objects:
        o.select_set(o in sel)
    with bpy.context.temp_override(window=_win, screen=_win.screen, active_object=rig, selected_objects=sel):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\Reaper.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True)
