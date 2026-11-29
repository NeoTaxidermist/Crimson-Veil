# Builds the Executioner (Executioner.blend -> Assets/_CrimsonVeil/Art/Enemy/Executioner.fbx), the fourth boss (2026-11-29,
# the user: "nejdřív zkontroluj ty ostatní bosse a pak hned začni vytvářet ty další"; from his list: "popravčí se
# sekerou"; in the proposed descent through Dante's circles the fifth - wrath): some 3 m, a heavy powerful man - not fat
# as the Butcher but built for the axe: broad shoulders, a deep chest, the belly hard, the back knotted and scarred by
# the lash; a crimson executioner's hood, pointed, with two slits for the eyes (they glow), ending in a short shoulder
# cape that falls to points before and behind; leather straps crossed over the chest to an iron ring; a wide studded
# belt, a kilt of hanging leather strips to the knees (they swing), a coiled noose on his hip; the Butcher's huge arms,
# bracers and hands, trousers into heavy boots. Apart from the body, an object the game puts in his fist: a long
# executioner's axe with a broad bearded blade ("Axe", its edge crimson).
#   exec(open(r"C:\Dev\CrimsonVeil\ArtSource\executioner_build.py", encoding="utf-8").read())
# Built at a man's size and scaled by SCALE when the meshes and bones are made. Blender space: Z up, he faces -Y, his left
# is +X. Bones: the hero's / monk's names, the kilt's strips Tatter.<n>.<k>. The arms, hands and legs are the Butcher's
# (v0.127-v0.136, checked in close-ups for the cutscenes).
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\sculpt_kit.py", encoding="utf-8").read())

SCALE = globals().get("SCALE", 1.3)
GLOW = 2   # (his eyes alone glow; the hood is painted in the scarf's crimson)

# ---------------------------------------------------------------- the skeleton
BONES = []


def bone(name, head, tail, parent):
    BONES.append((name, V(*head), V(*tail), parent))


bone("Hips", (0, 0.02, 1.0), (0, 0.0, 1.25), None)
bone("Spine", (0, 0.0, 1.25), (0, -0.02, 1.5), "Hips")
bone("Chest", (0, -0.02, 1.5), (0, -0.07, 1.78), "Spine")
bone("Neck", (0, -0.08, 1.78), (0, -0.15, 1.88), "Chest")
bone("Head", (0, -0.15, 1.88), (0, -0.18, 2.12), "Neck")
for side, sx in (("L", 1.0), ("R", -1.0)):
    bone("Shoulder." + side, (0.1 * sx, -0.04, 1.72), (0.4 * sx, -0.02, 1.7), "Chest")
# (v0.126: both arms hang alike at rest - the game poses the arm on the camera's side with one set of angles)
bone("UpperArm.L", (0.4, -0.02, 1.7), (0.51, -0.03, 1.34), "Shoulder.L")
bone("LowerArm.L", (0.51, -0.03, 1.34), (0.52, -0.1, 1.02), "UpperArm.L")
bone("Hand.L", (0.52, -0.1, 1.02), (0.52, -0.13, 0.88), "LowerArm.L")
bone("UpperArm.R", (-0.4, -0.02, 1.7), (-0.51, -0.03, 1.34), "Shoulder.R")
bone("LowerArm.R", (-0.51, -0.03, 1.34), (-0.52, -0.1, 1.02), "UpperArm.R")
bone("Hand.R", (-0.52, -0.1, 1.02), (-0.52, -0.13, 0.88), "LowerArm.R")
for side, sx in (("L", 1.0), ("R", -1.0)):
    bone("UpperLeg." + side, (0.19 * sx, 0.02, 0.98), (0.22 * sx, 0.0, 0.55), "Hips")
    bone("LowerLeg." + side, (0.22 * sx, 0.0, 0.55), (0.22 * sx, 0.04, 0.13), "UpperLeg." + side)
    bone("Foot." + side, (0.22 * sx, 0.04, 0.13), (0.22 * sx, -0.18, 0.04), "LowerLeg." + side)
B = {n: (h, t) for n, h, t, p in BONES}


def head_of(n):
    return B[n][0]


def tail_of(n):
    return B[n][1]


def body_w(p, s):
    z = p.z
    if z > 1.62 and abs(p.x) > 0.16:
        sb = "Shoulder.L" if p.x > 0 else "Shoulder.R"
        t = min(1.0, (abs(p.x) - 0.16) / 0.12)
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


# ---------------------------------------------------------------- the trunk: bare, powerful, scarred
TORSO_KEYS = [(1.9, 0.1, 0.09, -0.11), (1.885, 0.18, 0.14, -0.08), (1.86, 0.27, 0.19, -0.05), (1.81, 0.36, 0.22, -0.03),
              (1.72, 0.43, 0.24, -0.02), (1.6, 0.42, 0.26, -0.045), (1.48, 0.38, 0.245, -0.05), (1.36, 0.335, 0.215, -0.04),
              (1.24, 0.315, 0.2, -0.03), (1.12, 0.325, 0.2, -0.02), (1.02, 0.345, 0.205, -0.01), (0.95, 0.355, 0.215, 0.0),
              (0.86, 0.35, 0.22, 0.0)]


def torso_disp(z, th, p, out):
    fy, side = math.sin(th), math.cos(th)
    fr = max(0.0, fy)
    bk = max(0.0, -fy) ** 2
    d = V(0, 0, 0)
    # the chest: two slabs of muscle, their lower edge, the breastbone between
    d = d + out * 0.045 * g2(z - 1.57, 0.07) * fr * g2(abs(side) - 0.38, 0.22)
    d = d - out * 0.02 * g2(z - 1.47, 0.02) * fr * g2(abs(side) - 0.35, 0.25)
    d = d - out * 0.012 * g2(side, 0.05) * fr * (1.0 if 1.42 < z < 1.68 else 0.0)
    # the belly hard: three rows of the abdominal muscle, the line down its middle, the obliques over the hips
    for zc in (1.4, 1.31, 1.22):
        d = d + out * 0.012 * g2(z - zc, 0.035) * fr ** 2 * (g2(side - 0.12, 0.08) + g2(side + 0.12, 0.08))
    d = d - out * 0.01 * g2(side, 0.03) * fr * (1.0 if 1.15 < z < 1.45 else 0.0)
    d = d + out * 0.022 * g2(z - 1.13, 0.06) * g2(abs(side) - 0.85, 0.25)
    # the shoulders and the trapezius up to the neck (as the Butcher's), the lats spreading the back
    d = d + out * 0.035 * g2(z - 1.72, 0.06) * g2(abs(side) - 0.92, 0.2)
    d = d + out * 0.03 * g2(z - 1.8, 0.08) * g2(abs(side) - 0.55, 0.4) * (1.0 - 0.5 * fr)
    d = d + out * 0.06 * g2(z - 1.56, 0.14) * g2(abs(side) - 0.86, 0.22) * (0.5 + 0.5 * max(0.0, -fy) ** 0.5)
    d = d + out * 0.05 * g2(z - 1.76, 0.07) * g2(abs(side) - 0.8, 0.25) * (0.4 + 0.6 * max(0.0, -fy) ** 0.5)
    d = d + out * 0.025 * g2(z - 1.62, 0.1) * bk * g2(abs(side) - 0.45, 0.3)           # the shoulder blades' muscle
    d = d - out * 0.018 * g2(side, 0.07) * bk * (1.0 if z > 1.1 else 0.0)                 # the spine's groove
    d = d + out * 0.015 * g2(abs(side) - 0.15, 0.08) * bk * g2(z - 1.25, 0.15)            # the muscles either side of it
    # scars: a long welt across the belly; the lash's stripes across the back
    d = d + out * 0.006 * g2(z - (1.3 + 0.3 * side), 0.008) * fr * g2(side - 0.1, 0.3)
    for k in range(4):
        d = d + out * 0.005 * g2(z - (1.38 + 0.09 * k + 0.22 * side), 0.007) * bk * g2(side, 0.55)
    d = d + out * 0.004 * noise.noise(Vector((side * 4.0, fy * 4.0, z * 8.0))) + out * 0.004 * noise.noise(Vector((side * 9.0, fy * 9.0, z * 14.0)))
    return d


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


ring_loft(smooth_rows(TORSO_KEYS, 5), body_w, n=72, disp=torso_disp, cap_end=True, closed_top=True)
_TROWS = smooth_rows(TORSO_KEYS, 5)


def _trow(z):
    for a, b in zip(_TROWS, _TROWS[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0])
            return tuple(a[q] + (b[q] - a[q]) * t for q in range(4))
    return _TROWS[0] if z > _TROWS[0][0] else _TROWS[-1]


def on_torso(x, z, back, lift=0.012):
    """A point on the trunk's real surface (its rows and torso_disp) at x, height z, front or back."""
    zz, rx, ry, cy = _trow(z)
    c = max(-1.0, min(1.0, x / rx))
    th = -math.acos(c) if back else math.acos(c)
    out = V(math.cos(th) * rx, -math.sin(th) * ry, 0)
    q = V(0, cy, z) + out
    o = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
    return q + torso_disp(z, th, q, o) + o * lift


# ---------------------------------------------------------------- the straps crossed over the chest to an iron ring
RING_Z = 1.5
_ZTOP = 1.878
for sx in (1, -1):
    front, back = [], []
    for k in range(13):
        u = k / 12.0
        z = _ZTOP - (_ZTOP - 1.1) * u
        # down the front: from beside the neck to the ring on the breastbone, on to the belt on the other side
        if z >= RING_Z:
            x = 0.2 * sx * (z - RING_Z) / (_ZTOP - RING_Z)
        else:
            x = -0.24 * sx * (RING_Z - z) / (RING_Z - 1.1)
        front.append(on_torso(x, z, False, 0.01))
        back.append(on_torso(sx * (0.2 - 0.44 * u), z, True, 0.01))
    pts = list(reversed(front)) + back[1:]
    loft([(q, 0.032, 0.009) for q in pts], body_w, n=8)
_rc = on_torso(0.0, RING_Z, False, 0.025)
tube_loop([_rc + V(0.055 * math.cos(2 * math.pi * k / 28), 0.0, 0.055 * math.sin(2 * math.pi * k / 28)) for k in range(28)], 0.013, body_w, n=8,
          normal=V(0, -1, 0))
for sx in (1, -1):    # the rivets where the straps meet the ring
    for sz in (1, -1):
        blob(on_torso(0.06 * sx, RING_Z + 0.055 * sz, False, 0.018), 0.012, body_w, seg=10, rings=8)

# ---------------------------------------------------------------- the belt: wide, studded, buckled
BELT_Z0, BELT_Z1 = 1.15, 1.03
_brows = []
for z in (BELT_Z0, (BELT_Z0 + BELT_Z1) / 2, BELT_Z1):
    zz, rx, ry, cy = _trow(z)
    _brows.append((z, rx + 0.035, ry + 0.035, cy))
ring_loft(_brows, lambda p, s: {"Hips": 0.6, "Spine": 0.4}, n=72,
          disp=lambda z, th, p, out: out * (0.004 * noise.noise(Vector((th * 8, z * 20, 2.5))) + 0.006 * g2(z - (BELT_Z0 + BELT_Z1) / 2, 0.06)))
for k in range(24):
    th = 2 * math.pi * k / 24 + 0.13
    if abs(th - math.pi / 2) < 0.25:
        continue   # (the buckle)
    zz, rx, ry, cy = _trow((BELT_Z0 + BELT_Z1) / 2)
    q = V(math.cos(th) * (rx + 0.045), cy - math.sin(th) * (ry + 0.045), (BELT_Z0 + BELT_Z1) / 2)
    blob(q, 0.013, lambda p, s: {"Hips": 1.0}, seg=8, rings=6, scale=(1.0, 1.0, 1.0))
zz, rx, ry, cy = _trow((BELT_Z0 + BELT_Z1) / 2)
_bk = V(0, cy - ry - 0.05, (BELT_Z0 + BELT_Z1) / 2)
tube_loop([_bk + V(0.07 * math.cos(2 * math.pi * k / 24) * (1.0 + 0.15 * abs(math.cos(2 * math.pi * k / 24)) ** 3), 0.0, 0.055 * math.sin(2 * math.pi * k / 24)) for k in range(24)],
          0.012, lambda p, s: {"Hips": 1.0}, n=8, normal=V(0, -1, 0))    # the buckle, iron
loft([(_bk + V(0, 0.002, 0.05), 0.008, 0.008), (_bk + V(0, -0.004, -0.05), 0.008, 0.008)], lambda p, s: {"Hips": 1.0}, n=6)   # its tongue

# ---------------------------------------------------------------- the kilt: leather strips hanging from the belt to the knees
KILT_TOP, KILT_BOT = 1.04, 0.5
TAT_ANG = (math.radians(55), math.radians(125), math.radians(235), math.radians(305))


def kilt_at(z, th, lift=0.0):
    u = (KILT_TOP - z) / (KILT_TOP - KILT_BOT)
    rx = 0.38 + 0.07 * u + lift
    ry = 0.245 + 0.065 * u + lift
    return V(math.cos(th) * rx, 0.0 - math.sin(th) * ry, z)


def kilt_w(p, s):
    th = math.atan2(-p.y, p.x) % (2 * math.pi)
    order = sorted(TAT_ANG)
    ids = [TAT_ANG.index(a) for a in order]
    c0 = c1 = 0
    u = 0.0
    for j in range(4):
        a0, a1 = order[j], order[(j + 1) % 4] + (2 * math.pi if j == 3 else 0.0)
        tt = th if th >= a0 else th + 2 * math.pi
        if a0 <= tt <= a1:
            u = (tt - a0) / (a1 - a0)
            c0, c1 = ids[j], ids[(j + 1) % 4]
            break
    u = u * u * (3 - 2 * u)
    depth = KILT_TOP - p.z
    k = min(3, max(0, int(depth / 0.135)))
    f = max(0.0, min(1.0, depth / 0.15)) * 0.85
    w = {"Hips": 1.0 - f}
    w["Tatter.%d.%d" % (c0, k)] = w.get("Tatter.%d.%d" % (c0, k), 0.0) + f * (1 - u)
    w["Tatter.%d.%d" % (c1, k)] = w.get("Tatter.%d.%d" % (c1, k), 0.0) + f * u
    front = max(0.0, math.sin(th)) ** 2 * min(1.0, depth / 0.4) * 0.35   # (the front strips carried a little by the thighs)
    if front > 0.0:
        leg = "UpperLeg.L" if p.x > 0 else "UpperLeg.R"
        for key in list(w):
            w[key] *= (1.0 - front)
        w[leg] = front
    return w


TAT = [[kilt_at(KILT_TOP - 0.135 * k, a, -0.02) for k in range(5)] for a in TAT_ANG]
for n, pts in enumerate(TAT):
    parent = "Hips"
    for k in range(4):
        bone("Tatter.%d.%d" % (n, k), tuple(pts[k]), tuple(pts[k + 1]), parent)
        parent = "Tatter.%d.%d" % (n, k)
NSTRIP = 12
for sI in range(NSTRIP):
    a = 2 * math.pi * (sI + 0.5) / NSTRIP
    half = 0.215 * (0.9 + 0.1 * math.sin(sI * 2.3))
    ln = 0.0 + 0.05 * math.sin(sI * 1.7)                    # (each a little longer or shorter)
    rows = []
    NZ, NX = 10, 4
    for j in range(NZ + 1):
        v = j / float(NZ)
        z = KILT_TOP - (KILT_TOP - KILT_BOT + ln) * v
        row = []
        for i in range(NX + 1):
            uu = i / float(NX)
            th = a + half * (uu - 0.5) * 2 * (1.0 + 0.08 * v)
            bulge = 0.012 * math.sin(math.pi * uu) + 0.004 * noise.noise(Vector((th * 6, z * 9, sI)))
            if j == NZ:
                z = z - 0.015 * noise.noise(Vector((th * 9, 3.1, sI)))   # its end cut rough
            q = kilt_at(z, th, 0.012 + bulge + 0.006 * (sI % 2))
            row.append(add_vert(q, kilt_w(q, 0)))
        rows.append(row)
    for j in range(NZ):
        for i in range(NX):
            faces.append((rows[j][i], rows[j + 1][i], rows[j + 1][i + 1], rows[j][i + 1])); fmat.append(INK)   # (facing out)
    for j in (2, 7):     # a rivet or two down each
        blob(kilt_at(KILT_TOP - (KILT_TOP - KILT_BOT) * j / 10.0, a, 0.022), 0.009, kilt_w, seg=8, rings=6, scale=(1.0, 1.0, 1.0))

# a noose coiled on his left hip, hung from the belt
_nc = V(0.43, 0.06, 0.98)
for k in range(5):
    tube_loop([_nc + V(0.0, 0.075 * math.cos(2 * math.pi * q / 24), -0.03 * k + 0.075 * math.sin(2 * math.pi * q / 24) * 0.55) for q in range(24)],
              0.013, lambda p, s: {"Hips": 1.0}, n=8, normal=V(1, 0, 0))
_nk = [_nc + V(0.0, 0.02, -0.15), _nc + V(0.0, 0.02, -0.25)]
loft([(_nk[0], 0.024, 0.024), (_nk[1], 0.024, 0.024)], lambda p, s: {"Hips": 1.0}, n=12,
     disp=lambda i, k, p, c: (p - c).normalized() * 0.004 * math.sin((p.z - _nk[0].z) * 160))   # its hangman's knot, wound
tube_loop([_nc + V(0.0, 0.02 + 0.06 * math.sin(2 * math.pi * q / 24), -0.25 - 0.1 * (1 - math.cos(2 * math.pi * q / 24))) for q in range(24)],
          0.012, lambda p, s: {"Hips": 1.0}, n=8, normal=V(1, 0, 0))     # its loop hanging

# ---------------------------------------------------------------- the neck and the head in the hood
loft([(V(0, -0.07, 1.78), 0.15, 0.14), (V(0, -0.12, 1.86), 0.12, 0.115), (V(0, -0.15, 1.92), 0.095, 0.095)],
     lambda p, s: {"Chest": 0.4, "Neck": 0.6} if s < 0.3 else ({"Neck": 0.5, "Head": 0.5} if s > 0.8 else {"Neck": 1.0}), n=28, cap0=False, cap1=False)
HC = V(0, -0.16, 2.03)
HR = (0.11, 0.125, 0.135)
blob(HC, 1.0, W("Head"), seg=36, rings=26, scale=HR)     # (dark inside the hood)
# (a close hood over the skull with a short point flopping back - not a tall cone: that reads as another kind of hood)
HOOD_ROWS = [(HC.z + 0.215, 0.008, 0.008, HC.y + 0.17), (HC.z + 0.195, 0.045, 0.05, HC.y + 0.125), (HC.z + 0.165, 0.09, 0.1, HC.y + 0.065),
             (HC.z + 0.12, 0.124, 0.138, HC.y + 0.025), (HC.z + 0.05, 0.137, 0.153, HC.y + 0.01), (HC.z - 0.03, 0.138, 0.155, HC.y + 0.006),
             (HC.z - 0.1, 0.131, 0.147, HC.y + 0.01), (HC.z - 0.15, 0.136, 0.143, HC.y + 0.03),
             (1.875, 0.29, 0.24, -0.07), (1.825, 0.44, 0.31, -0.045), (1.775, 0.5, 0.345, -0.035)]
EYE_Z, EYE_TH, EYE_DTH, EYE_DZ = HC.z + 0.01, 0.38, 0.17, 0.026


def slit(z, th):
    """How deep in an eye slit (z, th) is: 1 at its middle, 0 outside (two almonds slanted down to the nose)."""
    best = 0.0
    for sx in (1, -1):
        c = math.pi / 2 - sx * EYE_TH
        dz = z - (EYE_Z + 0.25 * EYE_DZ * (th - c) / EYE_DTH * sx)
        r2 = ((th - c) / EYE_DTH) ** 2 + (dz / EYE_DZ) ** 2
        best = max(best, max(0.0, 1.0 - r2))
    return best


def hood_keep(z, th):
    return True


def hood_disp(z, th, p, out):
    sl = slit(z, th)
    d = out * (-0.03 * min(1.0, sl * 2.5) ** 0.7 + 0.004 * g2(sl - 0.08, 0.06))      # the slits cut in, their edges turned
    d = d + out * 0.004 * noise.noise(Vector((th * 3, z * 10, 4.4)))
    d = d + out * 0.007 * math.sin(th * 9 + z * 14) * g2(z - (HC.z - 0.17), 0.05)       # gathered at the neck
    d = d + out * 0.016 * math.sin(th * 7 + 1.3 * noise.noise(Vector((th, z * 3, 1.1)))) * max(0.0, min(1.0, (1.85 - z) / 0.06))   # the cape's folds
    if z < 1.83:      # the cape falls to points before and behind, short over the arms
        drop = 0.2 * abs(math.sin(th)) ** 3 * min(1.0, (1.83 - z) / 0.06)
        d = d + V(0, 0, -drop) + out * 0.04 * abs(math.sin(th)) ** 3 * min(1.0, (1.83 - z) / 0.06)
    if z < 1.775:     # its hem ragged
        d = d + V(0, 0, -0.025 * (0.5 + 0.5 * noise.noise(Vector((th * 7.0, 5.1, 0.0)))))
    return d


def hood_w(p, s):
    if p.z > HC.z - 0.12:
        return {"Head": 1.0}
    if p.z > 1.88:
        return {"Neck": 0.6, "Head": 0.4}
    return body_w(p, s)


_fh = len(faces)
ring_loft(smooth_rows(HOOD_ROWS, 6), hood_w, n=128, closed_top=True, keep=hood_keep, disp=hood_disp)
for fi in range(_fh, len(faces)):
    fmat[fi] = EYES       # (the hood is crimson, painted like the scarf)
_HROWS = smooth_rows(HOOD_ROWS, 6)


def hood_surf(z, th, lift=0.0):
    """A point on the hood as it is made (its rows and hood_disp)."""
    for a, b in zip(_HROWS, _HROWS[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0]) if a[0] != b[0] else 0.0
            zz, rx, ry, cy = tuple(a[q] + (b[q] - a[q]) * t for q in range(4))
            q = V(0, cy, z) + V(math.cos(th) * rx, -math.sin(th) * ry, 0)
            o = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
            return q + hood_disp(z, th, q, o) + o * lift
    return HC


# the slits: a dark almond lying in each dent (the cut's shadow), the eye glowing in it
for sx in (1, -1):
    c = math.pi / 2 - sx * EYE_TH
    NR, NA = 4, 20
    cen = add_vert(hood_surf(EYE_Z, c, 0.002), W("Head")(None, 0))
    prev = None
    for i in range(1, NR + 1):
        f = 0.78 * i / NR
        ring = []
        for j in range(NA):
            a = 2 * math.pi * j / NA
            th_ = c + math.cos(a) * EYE_DTH * f
            z_ = EYE_Z + math.sin(a) * EYE_DZ * f * (1.0 - 0.35 * abs(math.cos(a))) + 0.25 * EYE_DZ * (th_ - c) / EYE_DTH * sx
            ring.append(add_vert(hood_surf(z_, th_, 0.002), W("Head")(None, 0)))
        # (counter-clockwise seen from the front: facing out; th grows to his left, so the order runs against it)
        if prev is None:
            for j in range(NA):
                faces.append((cen, ring[(j + 1) % NA], ring[j])); fmat.append(INK)
        else:
            for j in range(NA):
                faces.append((prev[j], prev[(j + 1) % NA], ring[(j + 1) % NA], ring[j])); fmat.append(INK)
        prev = ring
    e = hood_surf(EYE_Z, c, -0.002)
    blob(e, 0.009, W("Head"), mat=GLOW, seg=14, rings=10, scale=(1.7, 0.45, 0.6))
# a seam down the hood's back to its point, stitched
_seam = [hood_surf(HC.z + 0.2 - 0.3 * k / 13.0, 3 * math.pi / 2, 0.002) for k in range(14)]
loft([(q, 0.004, 0.004) for q in _seam], lambda p, s: {"Head": 1.0}, n=6)

# ---------------------------------------------------------------- arms: huge, bare, leather bracers, big hands
HS = 1.45   # the hands half again a man's
for side, sx in (("L", 1.0), ("R", -1.0)):
    sh, ua, la, ha = "Shoulder." + side, "UpperArm." + side, "LowerArm." + side, "Hand." + side
    a, b = head_of(ua), tail_of(ua)
    a2, b2 = head_of(la), tail_of(la)
    ARM = chain([a + V(-0.16 * sx, 0.01, -0.1), a + V(-0.02 * sx, 0.0, -0.06), a.lerp(b, 0.5), b, a2.lerp(b2, 0.5), b2 + (b2 - a2).normalized() * 0.02], 12)

    # (the profile reads t = 0.5 as the elbow: map the path's own arc onto that)
    _te = min(ARM, key=lambda e: (e[0] - b).length)[1]
    ARM = [(q, 0.5 * t / _te if t <= _te else 0.5 + 0.5 * (t - _te) / (1 - _te)) for q, t in ARM]
    def arm_r(t, th, sx=sx):
        if t < 0.5:
            u = t * 2
            r = ell(0.15 - 0.045 * u, 0.145 - 0.04 * u, th)
            r += bump(t, th, 0.06, 0.1, 0.0, 1.5, 0.04)                     # the deltoid's cap
            r += bump(t, th, 0.3, 0.12, math.pi / 2, 0.75, 0.038)            # the biceps
            r += bump(t, th, 0.24, 0.14, 3 * math.pi / 2, 0.9, 0.032)        # the triceps' long head
            r += bump(t, th, 0.14, 0.08, 3 * math.pi / 2 - 0.7, 0.5, 0.02)   # its outer head
            r += bump(t, th, 0.42, 0.06, 0.6, 0.5, 0.014)                    # the brachialis showing outside
        else:
            u = (t - 0.5) * 2
            r = ell(0.11 + 0.016 * math.sin(min(1.0, u * 2.5) * math.pi / 2) - 0.05 * u, 0.1 + 0.01 * math.sin(min(1.0, u * 2.5) * math.pi / 2) - 0.042 * u, th)
            r += bump(t, th, 0.62, 0.1, 3 * math.pi / 4, 0.7, 0.024)         # the flexors' mass
            r += bump(t, th, 0.6, 0.09, math.pi / 4, 0.6, 0.022)             # the extensors
            r += sum(bump(t, th, 0.75, 0.2, math.pi / 2 + o, 0.05, 0.005) for o in (0.25, 0.9))   # veins down the forearm
        r += bump(t, th, 0.5, 0.035, 3 * math.pi / 2, 0.5, 0.014)            # the point of the elbow
        r += bump(t, th, 0.35, 0.25, math.pi / 2 - 0.4, 0.05, 0.004)          # a vein over the biceps
        r += 0.004 * noise.noise(Vector((t * 12.0, th * 3.0, sx)))           # the skin's unevenness
        # (v0.129: the root inside the trunk slimmer - full-size it stood above the shoulder line like a pad, an edge across his back)
        return r * (0.8 + 0.2 * min(1.0, t / 0.2) ** 2 * (3 - 2 * min(1.0, t / 0.2)))

    def arm_w(t, ua=ua, la=la, ha=ha, sh=sh):
        if t < 0.08:
            return {sh: 0.5, ua: 0.5}
        if t < 0.45:
            return {ua: 1.0}
        if t < 0.55:
            k = (t - 0.45) / 0.1
            return {ua: 1 - k, la: k}
        if t > 0.97:
            return {la: 0.6, ha: 0.4}
        return {la: 1.0}
    limb(ARM, arm_r, arm_w, sx, n=32, cap0=True)   # (its root sunk in the shoulder and closed: an open end stood up as a spike)
    a, b = head_of(la), tail_of(la)

    def bracer(i, k, p, c):
        th = 2 * math.pi * k / 24
        return (p - c).normalized() * (0.005 * g2(math.sin(math.pi * (i / 1.6)), 0.3) + 0.0015 * noise.noise(Vector((th * 3, i, 1.0))))
    loft([(a.lerp(b, u), r, r * 0.92) for u, r in ((0.42, 0.126), (0.55, 0.117), (0.7, 0.107), (0.85, 0.097), (0.98, 0.093))],
         along(a, b, la, ha, 0.9), n=24, disp=bracer)
    for u in (0.5, 0.78):     # buckled straps round it
        c = a.lerp(b, u)
        dd = (b - a).normalized()
        uu, vv = frame(dd)
        rr = 0.126 - 0.034 * u
        tube_loop([c + (uu * math.cos(2 * math.pi * q / 24) + vv * math.sin(2 * math.pi * q / 24)) * rr for q in range(24)], 0.008, W(la), n=6, normal=dd)
    # the hand: a broad palm, four thick jointed fingers, a thumb (the monk's, a third bigger)
    a, b = head_of(ha), tail_of(ha)
    d = (b - a).normalized()
    palm_in = V(-sx, 0, 0)
    spread = d.cross(palm_in).normalized()
    loft([(a.lerp(b, u), 0.026 * HS, r * HS) for u, r in ((-0.1, 0.035), (0.4, 0.045), (1.0, 0.046))], W(ha), n=16)
    for i, (off, lens) in enumerate(((-0.033, (0.044, 0.03, 0.025)), (-0.011, (0.05, 0.034, 0.027)), (0.011, (0.048, 0.033, 0.026)), (0.031, (0.038, 0.026, 0.022)))):
        base = b + spread * off * HS
        name = "Finger.%s.%d" % (side, i)
        pts, dirn = [base], d.copy()
        for k, ln in enumerate(lens):
            dirn = (dirn + palm_in * math.tan(math.radians(14 + 10 * k))).normalized()
            pts.append(pts[-1] + dirn * ln * HS)
        parent = ha
        for k in range(3):
            bone("%s.%d" % (name, k), tuple(pts[k]), tuple(pts[k + 1]), parent)
            parent = "%s.%d" % (name, k)
        secs, sw = [], []
        for k in range(3):
            for u in (0.0, 0.25, 0.5, 0.8, 1.0):
                r0 = 0.0125 * HS * (1.0 - 0.12 * k) * (0.85 if i == 3 else 1.0)
                knuckle = 1.0 + 0.22 * g2(u, 0.14) + (0.15 * g2(u - 1.0, 0.12) if k < 2 else 0.0)
                taper = (1.0 - 0.35 * u ** 2) if k == 2 else 1.0
                r = r0 * knuckle * taper
                secs.append((pts[k].lerp(pts[k + 1], u), r, r * 0.88))
                sw.append({ha: 0.5, "%s.%d" % (name, k): 0.5} if (k == 0 and u == 0.0) else {"%s.%d" % (name, k): 1.0})
        loft(secs, piecewise(sw), n=10)
    tb = a + d * 0.03 * HS + spread * (-0.035 * HS) + palm_in * 0.01 * HS
    tdir = (d * 0.55 + spread * (-0.5) + palm_in * 0.45).normalized()
    t1 = tb + tdir * 0.045 * HS
    t2 = t1 + (tdir + palm_in * 0.5).normalized() * 0.038 * HS
    bone("Thumb.%s.0" % side, tuple(tb), tuple(t1), ha)
    bone("Thumb.%s.1" % side, tuple(t1), tuple(t2), "Thumb.%s.0" % side)
    loft([(tb, 0.016 * HS, 0.016 * HS), (tb.lerp(t1, 0.5), 0.014 * HS, 0.014 * HS), (t1, 0.015 * HS, 0.015 * HS), (t1.lerp(t2, 0.6), 0.012 * HS, 0.012 * HS), (t2, 0.008 * HS, 0.008 * HS)],
         lambda p, s, side=side: {"Thumb.%s.0" % side: 1.0} if s < 0.5 else {"Thumb.%s.1" % side: 1.0}, n=10)

# ---------------------------------------------------------------- legs: thick trousers into heavy boots
for side, sx in (("L", 1.0), ("R", -1.0)):
    ul, ll, ft = "UpperLeg." + side, "LowerLeg." + side, "Foot." + side
    a, b = head_of(ul), tail_of(ul)

    def trouser(i, k, p, c, sx=sx):
        th = 2 * math.pi * k / 28
        return (p - c).normalized() * (0.01 * math.sin(5 * th + i * 1.7) * (i / 6.0) + 0.003 * noise.noise(Vector((p.x * 7, p.y * 7, p.z * 7))))
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((-0.05, 0.21), (0.2, 0.2), (0.45, 0.182), (0.7, 0.158), (0.9, 0.14), (1.05, 0.135))],
         along(a, b, ul, ll, 0.85), n=28, disp=trouser, cap0=False)
    a, b = head_of(ll), tail_of(ll)
    blob(a + V(0, -0.06, 0.0), 0.08, lambda p, s, ul=ul, ll=ll: {ul: 0.5, ll: 0.5}, seg=16, rings=10, scale=(1.0, 0.8, 1.0))   # the knee
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((0.0, 0.135), (0.2, 0.13), (0.4, 0.12), (0.55, 0.115))], along(a, b, ll, ft, 0.95), n=24, disp=trouser)
    # the boot: from below the knee down, a thick cuff, laced up the front
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((0.5, 0.138), (0.56, 0.14), (0.62, 0.127), (0.8, 0.112), (0.95, 0.107), (1.05, 0.108))],
         along(a, b, ll, ft, 0.92), n=24)
    for u in (0.66, 0.74, 0.82, 0.9):
        c = a.lerp(b, u) + V(0, -0.108 + 0.01 * u, 0)
        loft([(c + V(0.03, 0, 0.012), 0.004, 0.004), (c + V(-0.03, 0, -0.012), 0.004, 0.004)], W(ll), n=6)
    f0 = tail_of(ll)
    loft([(f0 + V(0, 0.05, -0.04), 0.1, 0.07), (f0 + V(0, -0.02, -0.06), 0.1, 0.075), (f0 + V(0, -0.12, -0.075), 0.095, 0.06),
          (f0 + V(0, -0.2, -0.08), 0.085, 0.05), (f0 + V(0, -0.25, -0.085), 0.05, 0.035)],
         lambda p, s, ll=ll, ft=ft: {ll: 0.5, ft: 0.5} if s < 0.2 else {ft: 1.0}, n=20)
    loft([(f0 + V(0, 0.06, -0.115), 0.105, 0.02), (f0 + V(0, -0.24, -0.11), 0.06, 0.018)], W(ft), n=16)     # the heavy sole

# the trousers' seat, closing the trunk's bottom under the apron
ring_loft(dense([(0.98, 0.37, 0.27, -0.01), (0.88, 0.36, 0.26, 0.0), (0.8, 0.3, 0.22, 0.01)], 3), lambda p, s: {"Hips": 1.0}, n=48, cap_end=True)

# ---------------------------------------------------------------- armature + body mesh (scaled to his size here)
arm = bpy.data.armatures.new("ExecutionerRig")
rig = bpy.data.objects.new("ExecutionerRig", arm)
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

MATS = (("ExecutionerInk", (0.07, 0.07, 0.08, 1)), ("ExecutionerCrimson", (0.6, 0.03, 0.04, 1)), ("ExecutionerEyes", (1.0, 0.05, 0.05, 1)))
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


def apply_mods(ob, thick=None, smooth=1, ratio=None):
    if thick:
        s = ob.modifiers.new("Thick", 'SOLIDIFY'); s.thickness = thick; s.offset = -1.0; s.use_even_offset = False
    if smooth:
        s = ob.modifiers.new("Smooth", 'SUBSURF'); s.levels = smooth; s.render_levels = smooth
    if ratio:
        s = ob.modifiers.new("Thin", 'DECIMATE'); s.ratio = ratio
    if globals().get("RAW", False):
        return
    with bpy.context.temp_override(window=_win, screen=_win.screen, active_object=ob, object=ob, selected_objects=[ob]):
        for m in list(ob.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)


body = make_mesh("Executioner")
groups = {}
for vi, w in enumerate(vweights):
    tot = sum(w.values())
    for bn, x in w.items():
        g = groups.get(bn) or body.vertex_groups.new(name=bn)
        groups[bn] = g
        g.add([vi], x / tot, 'REPLACE')
apply_mods(body, thick=0.012, smooth=globals().get("BODY_SMOOTH", 0), ratio=None)
mod = body.modifiers.new("Armature", 'ARMATURE')
mod.object = rig


def reset():
    verts.clear(); faces.clear(); fmat.clear(); vweights.clear()


NOW = lambda p, s: {}

# ---------------------------------------------------------------- the axe: origin at the grip, its haft up +z, the edge to -y
reset()
HAFT0, HAFT1 = -0.42, 1.08
loft([(V(0, 0, z), r, r * 0.92) for z, r in ((HAFT0, 0.036), (HAFT0 + 0.03, 0.04), (HAFT0 + 0.06, 0.034), (-0.2, 0.031), (0.3, 0.029),
                                             (0.72, 0.028), (HAFT1 - 0.04, 0.03), (HAFT1, 0.026))], NOW, n=16,
     disp=lambda i, k, p, c: (p - c).normalized() * (0.0025 * noise.noise(Vector((p.x * 40, p.y * 40, p.z * 6))) +
                                                    (0.004 * g2(math.sin(math.pi * c.z / 0.035), 0.4) if -0.3 < c.z < 0.18 else 0.0)))   # wood; leather wound round the grip
for z in (-0.3, 0.18):    # iron bands at the grip's ends
    tube_loop([V(0.034 * math.cos(2 * math.pi * k / 18), 0.034 * math.sin(2 * math.pi * k / 18), z) for k in range(18)], 0.007, NOW, n=6)
blob(V(0, 0, HAFT0 - 0.01), 0.045, NOW, seg=14, rings=10, scale=(1.0, 1.0, 0.8))     # the pommel, iron
# the blade: broad, its edge a convex crescent, a beard hooking down from the haft; thick at the eye, thin at the edge
ZB0, ZB1 = 0.52, 1.1
ROWS, COLS = 64, 32


def axe_spine(z):
    return 0.0 if z > 0.84 else -0.3 * ((0.84 - z) / 0.32) ** 1.25    # (the beard curving away from the haft below)


def axe_edge(z):
    zc, h = 0.82, 0.29
    return -0.46 + 0.2 * ((z - zc) / h) ** 2


def axe_pt(j, i, front):
    z = ZB0 + (ZB1 - ZB0) * j / (ROWS - 1)
    v = i / COLS
    y0, y1 = axe_spine(z), axe_edge(z)
    y = y0 + (y1 - y0) * v
    thick = 0.022 * (1 - v) ** 0.7 + 0.0012
    pit = 0.0015 * noise.noise(Vector((y * 30, z * 18, 5.0)))
    x = (thick + pit) * (1 if front else -1)
    nick = 0.01 * g2(v - 1.0, 0.05) * max(0.0, noise.noise(Vector((z * 25, 2.2, 0.0))))
    return V(x if v < 0.999 else x * 0.3, y + nick, z)


for front in (True, False):
    idx = [[add_vert(axe_pt(j, i, front), {}) for i in range(COLS + 1)] for j in range(ROWS)]
    for j in range(ROWS - 1):
        for i in range(COLS):
            q = (idx[j][i], idx[j][i + 1], idx[j + 1][i + 1], idx[j + 1][i])
            zz = ZB0 + (ZB1 - ZB0) * (j + 0.5) / (ROWS - 1)
            vv = (i + 0.5) / COLS
            # crimson on the steel near the edge, ragged, running back in tongues (on both faces)
            wet = vv > 0.68 - 0.18 * max(0.0, noise.noise(Vector((zz * 7.0, 1.3 if front else 2.9, 0.0)))) - 0.12 * g2(math.sin(zz * 23.0), 0.3)
            faces.append(q if front else tuple(reversed(q))); fmat.append(EYES if wet else INK)
# the blade's back closed along the haft and the beard, the top and bottom rims
loft([(V(0, axe_spine(z) - 0.004, z), 0.022, 0.012) for z in [ZB0 + (ZB1 - ZB0) * k / 12.0 for k in range(13)]], NOW, n=8)
for zr in (ZB0, ZB1):
    loft([(V(0, axe_spine(zr) + (axe_edge(zr) - axe_spine(zr)) * v, zr), 0.02 * (1 - v) ** 0.7 + 0.002, 0.004) for v in [k / 8.0 for k in range(9)]], NOW, n=6)
# the eye's iron collar round the haft, a spike behind it
loft([(V(0, 0.0, 0.8), 0.045, 0.042), (V(0, 0.0, 0.86), 0.047, 0.044), (V(0, 0.0, 1.04), 0.045, 0.042)], NOW, n=16)
loft([(V(0, 0.04, 0.95), 0.022, 0.02), (V(0, 0.1, 0.94), 0.014, 0.012), (V(0, 0.15, 0.93), 0.002, 0.002)], NOW, n=10)
for z in (0.88, 0.98):    # rivets through the eye
    blob(V(0.047, 0, z), 0.009, NOW, seg=8, rings=6)
    blob(V(-0.047, 0, z), 0.009, NOW, seg=8, rings=6)
axe = make_mesh("Axe")
apply_mods(axe, smooth=1)

# rest: the axe upright in the left fist before him
axe.location = (tail_of("Hand.L") + V(0.0, -0.02, 0.0)) * SCALE

bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\Executioner.blend")
_parts = [axe]
result = {"verts": len(body.data.vertices), "faces": len(body.data.polygons), "bones": len(BONES),
          "dims": [round(x, 3) for x in body.dimensions], "parts": {o.name: len(o.data.vertices) for o in _parts}}

if globals().get("EXPORT", True):
    sel = [rig, body] + _parts
    for o in bpy.context.scene.objects:
        o.select_set(o in sel)
    with bpy.context.temp_override(window=_win, screen=_win.screen, active_object=rig, selected_objects=sel):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\Executioner.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True)
