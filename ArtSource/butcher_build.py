# Builds the Butcher (Butcher.blend -> Assets/_CrimsonVeil/Art/Enemy/Butcher.fbx), the first boss (2026-11-28, the user:
# "Teď jdeme vyrábět modely bossů. Udělej řezníka. Bude velký."): a huge man of hell's shambles, some 2.9 m - broad
# shoulders, a heavy belly hanging over his belt, the bare trunk scarred and creased with fat; a small head for the bulk,
# hidden in a burlap sack, its mouth sewn shut, crimson eyes in the cut holes, a rope round the neck; a heavy leather
# apron from the chest to the shins, soaked in crimson stains that run down it; a belt hung with knives and chains with
# hooks; huge bare arms, leather bracers, big hands; trousers into heavy boots. Apart from the body, as objects the
# game places in his fists itself (as the monk's flail): a huge cleaver ("Cleaver", its edge crimson) and a meat hook
# ("MeatHook").
#   exec(open(r"C:\Dev\CrimsonVeil\ArtSource\butcher_build.py", encoding="utf-8").read())
# Built at a man's size and scaled by SCALE when the meshes and bones are made. Blender space: Z up, he faces -Y, his left
# is +X. Bones: the hero's / monk's names (Hips, Spine, Chest, Neck, Head, Shoulder/UpperArm/LowerArm/Hand.<side>,
# Finger.<side>.<i>.<k>, Thumb.<side>.<k>, UpperLeg/LowerLeg/Foot.<side>), the swinging apron and chains Tatter.<n>.<k>.
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\sculpt_kit.py", encoding="utf-8").read())

SCALE = globals().get("SCALE", 1.5)   # v0.118: a head bigger (the user: "ještě o něco větší")
GLOW = 2   # (v0.126: his eyes alone glow; the blood is painted in the scarf's crimson)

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


# ---------------------------------------------------------------- the trunk: bare, huge, the belly hanging
TORSO_KEYS = [(1.9, 0.1, 0.09, -0.11), (1.885, 0.18, 0.14, -0.08), (1.86, 0.27, 0.2, -0.05), (1.81, 0.36, 0.25, -0.02),   # (v0.129: a rounded dome, not a shelf)
              (1.72, 0.44, 0.29, -0.0),
              (1.6, 0.44, 0.32, -0.03), (1.48, 0.43, 0.36, -0.09), (1.38, 0.45, 0.42, -0.13), (1.29, 0.46, 0.47, -0.16),   # (v0.130: the belly a round arc - it bent
              (1.2, 0.46, 0.49, -0.17), (1.12, 0.44, 0.46, -0.17), (1.06, 0.41, 0.41, -0.14), (1.02, 0.39, 0.36, -0.12),   #  back over 8 cm into a point)
              (0.95, 0.37, 0.27, -0.015), (0.86, 0.35, 0.25, 0.0)]


def torso_disp(z, th, p, out):
    fy, side = math.sin(th), math.cos(th)
    d = V(0, 0, 0)
    bk = max(0.0, -fy) ** 2   # (v0.129: the back's share, fading in without a kink at the flanks - the kink showed as an edge)
    # the chest's slabs and the fold of fat under them
    d = d + out * (0.03 * g2(z - 1.58, 0.07) * max(0.0, fy) * g2(abs(side) - 0.4, 0.3))
    d = d - out * (0.025 * g2(z - 1.48, 0.025) * max(0.0, fy) * g2(side, 0.8))
    # the belly sagging over the belt, the navel, a crease across it
    d = d + out * 0.02 * g2(z - 1.2, 0.14) * max(0.0, fy) ** 2
    d = d - out * 0.03 * g2(z - 1.22, 0.025) * g2(side, 0.08) * max(0.0, fy)
    d = d - out * 0.012 * g2(z - 1.34, 0.015) * max(0.0, fy) * g2(side, 0.6)
    d = d - out * 0.03 * g2(z - 1.07, 0.03) * max(0.0, fy)       # tucked under, where it hangs over the belt
    # the shoulders' muscle and the back's breadth, the spine's groove, rolls of fat over the hips
    d = d + out * 0.035 * g2(z - 1.72, 0.06) * g2(abs(side) - 0.92, 0.2)
    d = d + out * 0.03 * g2(z - 1.8, 0.08) * g2(abs(side) - 0.55, 0.4) * (1.0 - 0.5 * max(0.0, fy))
    # (v0.129) the latissimus and the back of the shoulder swelling out from the back's sides into the arms: without them the
    # trunk's outline stood as a plate between the arms
    d = d + out * 0.07 * g2(z - 1.62, 0.16) * g2(abs(side) - 0.88, 0.22) * (0.5 + 0.5 * max(0.0, -fy) ** 0.5)
    d = d + out * 0.05 * g2(z - 1.76, 0.07) * g2(abs(side) - 0.8, 0.25) * (0.4 + 0.6 * max(0.0, -fy) ** 0.5)   # the trapezius, a slope of muscle up to the neck
    d = d + out * 0.02 * g2(z - 1.6, 0.12) * bk * g2(abs(side) - 0.5, 0.35)
    d = d - out * 0.018 * g2(side, 0.07) * bk * (1.0 if z > 1.1 else 0.0)
    d = d + out * 0.018 * g2(z - 1.12, 0.03) * g2(abs(side) - 0.8, 0.3)
    # old scars: raised welts across the back and the flank, and the skin's unevenness
    d = d + out * 0.004 * noise.noise(Vector((side * 4.0, fy * 4.0, z * 8.0)))
    # v0.118: sagging breasts, the rolls of fat stacked at his flanks, the hump's knotted muscle, the welts of cuts
    for sx in (1, -1):
        d = d + out * 0.03 * g2(z - 1.5, 0.05) * max(0.0, fy) * g2(side - 0.42 * sx, 0.18)
    d = d + out * 0.03 * g2(z - 1.74, 0.08) * bk * g2(abs(side) - 0.35, 0.3)
    d = d - out * 0.012 * g2(side, 0.05) * bk * g2(z - 1.55, 0.25)
    d = d + out * 0.007 * g2(z - (1.2 + 0.25 * side), 0.009) * max(0.0, fy) * g2(side + 0.2, 0.35)
    d = d + out * 0.006 * noise.noise(Vector((side * 9.0, fy * 9.0, z * 14.0)))
    return d


def smooth_rows(keys, steps):
    """Rows between the keys on a Catmull-Rom curve (sculpt_kit's dense eases into every key and leaves a ridge there)."""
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

# ---------------------------------------------------------------- the apron: heavy leather, bib to the shins
APRON_KEYS = [(1.66, 0.45, 0.36, -0.06), (1.5, 0.45, 0.38, -0.09), (1.38, 0.47, 0.44, -0.14), (1.29, 0.48, 0.49, -0.165),
              # (v0.130: over the belly in a round arc a little off it - a sharp row at 1.26 made the belly look pointed)
              (1.2, 0.48, 0.51, -0.18), (1.12, 0.46, 0.49, -0.175), (1.06, 0.44, 0.45, -0.14),
              # (v0.128: drawn in under the belly by the belt and falling close over the thighs - hanging plumb from the
              # belly it stood off his legs like another pair of them, the user: "vypadá jak další nohy")
              (1.04, 0.43, 0.425, -0.11), (0.95, 0.42, 0.32, -0.05), (0.8, 0.42, 0.29, -0.03), (0.55, 0.43, 0.28, -0.02),
              (0.33, 0.44, 0.28, -0.02)]
_af = folds(7, 0.025, 0.95, 0.35, 4.0)


def apron_w(p, s):
    if p.z > 1.0:
        return body_w(p, s)
    chain = "Tatter.0" if p.x > 0 else "Tatter.1"
    k = min(3, max(0, int((1.0 - p.z) / 0.175)))
    f = max(0.0, min(1.0, (1.0 - p.z) / 0.12))
    return {"Hips": 1.0 - f, "%s.%d" % (chain, k): f}


def apron_disp(z, th, p, out):
    d = _af(z, th, p, out) + out * 0.004 * noise.noise(Vector((th * 6.0, z * 5.0, 1.7)))
    d = d + out * 0.003 * noise.noise(Vector((th * 18.0, z * 16.0, 4.1)))                    # the leather's grain
    d = d - out * 0.006 * g2(th - math.radians(118), 0.012) * (1.0 if z < 1.2 else 0.0)       # a seam
    for zc, tc in ((0.9, 1.3), (0.62, 1.85), (1.18, 2.0)):                                     # old cuts in it
        d = d - out * 0.008 * g2(z - zc - 0.15 * (th - tc), 0.008) * g2(th - tc, 0.12)
    if z < 0.331:   # its hem worn ragged
        d = d + V(0, 0, -0.03 * (0.5 + 0.5 * noise.noise(Vector((th * 7.0, 2.3, 0.0)))))
    return d


def apron_keep(z, th):
    side = math.cos(th)
    return not (z > 1.3 and abs(side) > 0.5 - 0.25 * max(0.0, (z - 1.3) / 0.36))   # the bib narrows to the chest


ring_loft(smooth_rows(APRON_KEYS, 5), apron_w, n=96, disp=apron_disp, arc=(math.radians(14), math.radians(166)), keep=apron_keep)


def _rx_at(z):
    for a, b in zip(APRON_KEYS, APRON_KEYS[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0])
            return a[1] + (b[1] - a[1]) * t
    return APRON_KEYS[0][1]


_AROWS = smooth_rows(APRON_KEYS, 5)


def on_apron(x, z, lift=0.012):
    """A point on the apron's face at x, height z (for the stains and the straps). (v0.136) On its real surface - the
    smoothed rows the apron is made of and its folds - so a stain lies on it instead of dipping under a fold."""
    rows = _AROWS
    for a, b in zip(rows, rows[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0])
            rx, ry, cy = (a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t, a[3] + (b[3] - a[3]) * t)
            c = max(-1.0, min(1.0, x / rx))
            th = math.acos(c)
            out = V(math.cos(th) * rx, -math.sin(th) * ry, 0)
            q = V(0, cy, z) + out
            o = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
            d = apron_disp(z, th, q, o)
            d.z = 0.0   # (the ragged hem's drop is not wanted here)
            return q + d + o * lift
    return V(x, -0.45, z)


# the bib's cut edges, hemmed (they were stepped where the faces were dropped)
for sgn in (1, -1):
    _he = []
    for k in range(13):
        z = 1.3 + 0.36 * k / 12
        lim = 0.5 - 0.25 * max(0.0, (z - 1.3) / 0.36)
        _he.append((on_apron(sgn * lim * _rx_at(z), z, -0.002), 0.008, 0.008))   # (v0.136: slimmer and on the leather - it stood out as a rod)
    loft(_he, body_w, n=8)


_TROWS = smooth_rows(TORSO_KEYS, 5)


def _trow(z):
    for a, b in zip(_TROWS, _TROWS[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0])
            return tuple(a[q] + (b[q] - a[q]) * t for q in range(4))
    return _TROWS[0] if z > _TROWS[0][0] else _TROWS[-1]


def on_torso(x, z, back, lift=0.012):
    """(v0.136) A point on the trunk's real surface (its rows and torso_disp) at x, height z, front or back."""
    zz, rx, ry, cy = _trow(z)
    c = max(-1.0, min(1.0, x / rx))
    th = -math.acos(c) if back else math.acos(c)
    out = V(math.cos(th) * rx, -math.sin(th) * ry, 0)
    q = V(0, cy, z) + out
    o = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
    return q + torso_disp(z, th, q, o) + o * lift


def on_back(x, z, lift=0.012):
    """A point on his bare back at x, height z."""
    return on_torso(x, z, True, lift)


# (v0.136, close-ups for the cutscenes) each strap runs in one piece on the body: from a corner of the bib up over the
# chest, over the shoulder beside the neck and down across the back to the belt on the other side (they cross there).
# Before, a strap hung in the air from the bib to a loop round the neck and the back's cross stopped at the shoulders:
# up close they read as loose rods.
_ZTOP = 1.878
for sx in (1, -1):
    _bx = 0.25 * _rx_at(1.655) * sx * 0.96            # the bib's top corner (it narrows to a quarter of the round there)
    pts = [on_apron(_bx, 1.655, 0.0)]
    for k in range(1, 9):
        z = 1.655 + (_ZTOP - 1.655) * k / 8.0
        pts.append(on_torso(_bx + (0.2 * sx - _bx) * (k / 8.0) ** 0.7, z, False, 0.01))
    for k in range(1, 15):
        u = k / 14.0
        z = _ZTOP - (_ZTOP - 1.14) * u
        pts.append(on_torso(sx * (0.2 - 0.46 * u), z, True, 0.01))
    loft([(q, 0.028, 0.008) for q in pts], body_w, n=8)
    blob(pts[0] + V(0, -0.006, 0.01), 0.022, body_w, seg=12, rings=8, scale=(1.0, 0.45, 1.0))   # the rivet at the bib's corner
tube_loop([V(0.415 * math.cos(2 * math.pi * k / 48), -0.075 - 0.335 * math.sin(2 * math.pi * k / 48), 1.12) for k in range(48)], 0.014,
          lambda p, s: {"Spine": 0.5, "Hips": 0.5}, n=8)

# crimson soaked into it: blotches, and runs dripping down from them. (v0.136) Each is a thin patch laid on the
# leather and following it (the stain's outline ragged); before they were flattened balls and beads standing off it.
def stain_patch(x, z, r, seed, lift=0.0045, squash=0.8, rings=5, seg=20):
    """A ragged patch of crimson on the apron round (x, z)."""
    cen = add_vert(on_apron(x, z, lift), apron_w(V(x, 0, z), 0))
    prev = None
    first = None
    for i in range(1, rings + 1):
        f = i / float(rings)
        ring = []
        for j in range(seg):
            a = 2 * math.pi * j / seg
            rr = r * f * (1.0 + 0.35 * noise.noise(Vector((math.cos(a) * 1.7 + seed, math.sin(a) * 1.7, seed * 0.37)))
                          + 0.12 * math.sin(5 * a + seed))
            q = on_apron(x + math.cos(a) * rr, z + math.sin(a) * rr * squash, lift)
            ring.append(add_vert(q, apron_w(q, 0)))
        if prev is None:
            for j in range(seg):
                faces.append((cen, ring[j], ring[(j + 1) % seg])); fmat.append(EYES)   # (counter-clockwise seen from the front: facing out)
        else:
            for j in range(seg):
                faces.append((prev[j], ring[j], ring[(j + 1) % seg], prev[(j + 1) % seg])); fmat.append(EYES)
        prev = ring


def drip_patch(x0, z0, ln, w0, seed, lift=0.005):
    """A run of crimson down the apron from (x0, z0), narrowing, a drop at its end."""
    L, R = [], []
    steps = 10
    for i in range(steps + 1):
        u = i / float(steps)
        z = z0 - ln * u
        if z < 0.36:
            break
        x = x0 + 0.004 * math.sin(u * 9 + seed)
        w = w0 * (1 - 0.6 * u) + w0 * 0.5 * g2(u - 1.0, 0.08)
        L.append(add_vert(on_apron(x - w, z, lift), apron_w(V(x, 0, z), 0)))
        R.append(add_vert(on_apron(x + w, z, lift), apron_w(V(x, 0, z), 0)))
    for i in range(len(L) - 1):
        faces.append((L[i], L[i + 1], R[i + 1], R[i])); fmat.append(EYES)
    return z0 - ln * (len(L) - 1) / float(steps), x0


_rng = [(0.12, 1.42, 0.07), (-0.16, 1.22, 0.09), (0.05, 1.05, 0.06), (0.2, 0.86, 0.05), (-0.08, 0.72, 0.08), (0.1, 0.55, 0.045), (-0.22, 1.5, 0.04)]
for n, (x, z, r) in enumerate(_rng):
    stain_patch(x, z, r, n * 1.7)
    for j in range(5):     # spatter flung round it
        a = n * 2.4 + j * 1.3
        dd = r * (1.3 + 0.6 * (0.5 + 0.5 * noise.noise(Vector((n, j, 0.3)))))
        stain_patch(x + math.cos(a) * dd, z + math.sin(a) * dd * 0.8, r * (0.1 + 0.07 * ((j * 7 + n) % 3)), n + j * 3.1,
                    lift=0.005, rings=2, seg=10)
    for j in range(2 + n % 2):
        x0 = x + (j - 0.5) * r * 0.7
        ln = 0.12 + 0.18 * (0.5 + 0.5 * noise.noise(Vector((n * 2.1, j * 1.3, 0.5))))
        ze, xe = drip_patch(x0, z - r * 0.3, ln, 0.008 + 0.003 * (n % 2), n * 2.0 + j)
        if ze > 0.37:
            stain_patch(xe, ze, 0.011, n + j, lift=0.0055, rings=2, seg=10, squash=1.2)   # the drop at its end

# ---------------------------------------------------------------- the belt over the belly, knives, chains with hooks
_belt = [V(0.455 * math.cos(2 * math.pi * k / 72), -0.095 - 0.395 * math.sin(2 * math.pi * k / 72), 1.03 + 0.012 * math.sin(2 * math.pi * k / 72))
         for k in range(72)]
_beltw = lambda p, s: {"Hips": 1.0}
for dz in (-0.022, 0.0, 0.022):
    tube_loop([q + V(0, 0, dz) for q in _belt], 0.016, _beltw, n=8)
blob(V(0, -0.5, 1.05), 0.05, _beltw, seg=16, rings=10, scale=(1.1, 0.4, 1.0))     # the buckle, iron
for k, x in enumerate((-0.3, -0.36, -0.41)):     # knives in sheaths on his right hip
    y = -0.095 - 0.395 * math.sqrt(max(0.0, 1 - (x / 0.455) ** 2)) * 0.8
    top = V(x, y - 0.02, 1.0)
    loft([(top + V(0, 0, 0.12 + 0.01 * k), 0.018, 0.018), (top + V(0, 0, 0.0), 0.02, 0.02), (top + V(0, 0, -0.01), 0.032, 0.012),
          (top + V(0, 0, -0.2 - 0.04 * k), 0.026, 0.01), (top + V(0, 0, -0.28 - 0.04 * k), 0.006, 0.006)], _beltw, n=10)

# the bones the swinging apron and chains hang on
TAT = []
for n, (x, y) in enumerate(((0.18, -0.48), (-0.18, -0.48))):
    pts = [on_apron(x, 1.0 - 0.175 * k, 0.03) for k in range(5)]
    TAT.append(pts)
for n, x in ((2, 0.3), (3, 0.38)):   # chains from the left hip, a hook at the end
    y = -0.095 - 0.395 * math.sqrt(max(0.0, 1 - (x / 0.455) ** 2)) * 0.85
    top = V(x, y - 0.03, 1.0)
    pts = [top + V(0.01 * k, -0.01 * k, -0.11 * k) for k in range(5)]
    TAT.append(pts)
for n, pts in enumerate(TAT):
    parent = "Hips"
    for k in range(4):
        bone("Tatter.%d.%d" % (n, k), tuple(pts[k]), tuple(pts[k + 1]), parent)
        parent = "Tatter.%d.%d" % (n, k)
for n in (2, 3):
    pts = TAT[n]
    # a chain of links, each a little ring, down to a hook
    for k in range(4):
        for j in range(3):
            u = (j + 0.5) / 3.0
            c = pts[k].lerp(pts[k + 1], u)
            nm = V(1, 0, 0) if (k * 3 + j) % 2 == 0 else V(0, 1, 0)
            tube_loop([c + (V(0, 0, 1) * 0.02 * math.sin(2 * math.pi * q / 12)) + (nm.cross(V(0, 0, 1)).normalized() * 0.012 * math.cos(2 * math.pi * q / 12)) for q in range(12)],
                      0.0045, W("Tatter.%d.%d" % (n, k)), n=6, normal=nm)
    end = pts[-1]
    hook = [end + V(0, 0, -0.03 * u) for u in (0.0, 1.0, 2.0)] + [end + V(0, -0.045 * math.sin(a), -0.09 - 0.045 * (1 - math.cos(a))) for a in [math.radians(d) for d in (0, 45, 90, 135, 180, 215)]]
    loft([(q, 0.011 * (1 - 0.7 * (i / (len(hook) - 1)) ** 2), 0.011 * (1 - 0.7 * (i / (len(hook) - 1)) ** 2)) for i, q in enumerate(hook)],
         W("Tatter.%d.3" % n), n=8)

# ---------------------------------------------------------------- the neck and the head in its sack
# (v0.129: the fat lumps beside the neck are gone - with the rounded shoulder dome they stood out of it as dark discs)
loft([(V(0, -0.07, 1.78), 0.15, 0.14), (V(0, -0.12, 1.86), 0.12, 0.115), (V(0, -0.15, 1.92), 0.095, 0.095)],
     lambda p, s: {"Chest": 0.4, "Neck": 0.6} if s < 0.3 else ({"Neck": 0.5, "Head": 0.5} if s > 0.8 else {"Neck": 1.0}), n=28, cap0=False, cap1=False)
HC = V(0, -0.17, 2.04)
HR = (0.14, 0.15, 0.155)
EYE_UP, EYE_LAT = 0.2, 0.38


def sack(d):
    fwd = max(0.0, -d.y)
    f = 0.03 * noise.noise(Vector((d.x * 4, d.y * 4, d.z * 4)))                       # coarse cloth, lumpy over the skull
    f += 0.02 * noise.noise(Vector((d.x * 11, d.y * 11, d.z * 11 + 3)))
    f -= 0.22 * g2(d.z + 0.92, 0.12)                                                  # drawn in at the neck by the rope
    f += 0.12 * g2(d.z + 0.78, 0.1)                                                   # bunched over it
    for sx in (1, -1):
        f -= 0.2 * g2(d.x - EYE_LAT * sx, 0.13) * g2(d.z - EYE_UP, 0.11) * fwd          # the cut eye holes, sunk in
    f -= 0.05 * g2(d.z + 0.3, 0.06) * fwd * g2(d.x, 0.35)   # (v0.136: wider, so the mesh follows it under the stitches)                             # the sewn mouth, pulled in
    f += 0.08 * max(0.0, -d.z) ** 2                                                    # slack, heavier below
    pleat = math.sin(13 * math.atan2(d.y, d.x) + 2.0 * noise.noise(Vector((d.x * 2, d.y * 2, 1.0))))
    f += 0.07 * pleat * g2(d.z + 0.6, 0.25) * (1.0 - 0.6 * fwd)                       # pleats gathered by the rope
    f += 0.05 * g2(noise.noise(Vector((d.x * 3, d.y * 3, d.z * 3 + 9))), 0.08) * g2(d.z - 0.6, 0.4)   # creases over the crown
    for sx in (1, -1):
        f += 0.03 * g2(math.hypot((d.x - EYE_LAT * sx) / 1.2, d.z - EYE_UP) - 0.15 - 0.03 * noise.noise(Vector((d.x * 20, d.z * 20, sx))), 0.025) * fwd   # the cut edge, frayed and turned out
    f += 0.012 * g2(d.x + 0.9, 0.15) * g2(d.z - 0.15, 0.25)                             # a patch on his right temple
    f += 0.06 * g2(d.x, 0.1) * g2(d.z, 0.16) * fwd ** 2                                # a nose under the cloth
    return f


blob(HC, 1.0, W("Head"), seg=48, rings=36, scale=HR, disp=sack)
for sx in (1, -1):
    d = V(EYE_LAT * sx, -0.92, EYE_UP).normalized()
    e = HC + V(HR[0] * d.x, HR[1] * d.y, HR[2] * d.z) * 0.84
    blob(e, 0.017, W("Head"), mat=GLOW, seg=14, rings=10, scale=(1.25, 0.6, 0.75))
# the stitches across the mouth, crude, and the seam over the crown
for k in range(7):
    x = (k - 3) * 0.022
    d0 = V(x / HR[0], -0.95, -0.3).normalized()
    c = HC + V(HR[0] * d0.x, HR[1] * d0.y, HR[2] * d0.z) * (1.0 + sack(d0))
    # (v0.136) thread lying across the slit (on the sack's displaced surface), crude and a little slanted - they stood off
    # the sack as pegs
    loft([(c + V(0.006, -0.005, 0.026), 0.004, 0.004), (c + V(0.001, -0.01, 0.0), 0.0045, 0.0045), (c + V(-0.005, -0.005, -0.026), 0.004, 0.004)], W("Head"), n=6)
for k in range(10):
    a = math.radians(-70 + 14 * k)
    d0 = V(0.0, math.sin(a), math.cos(a))
    c = HC + V(HR[0] * d0.x, HR[1] * d0.y, HR[2] * d0.z) * 1.01
    loft([(c + V(0.012, 0, 0), 0.003, 0.003), (c + V(-0.012, 0, 0), 0.003, 0.003)], W("Head"), n=6)
for k in range(8):
    a = 2 * math.pi * k / 8
    d0 = V(-0.9, -0.1 + 0.25 * math.cos(a), 0.15 + 0.25 * math.sin(a)).normalized()
    c = HC + V(HR[0] * d0.x, HR[1] * d0.y, HR[2] * d0.z) * 1.02
    loft([(c + V(0, 0.006, 0.01), 0.003, 0.003), (c + V(0, -0.006, -0.01), 0.003, 0.003)], W("Head"), n=6)
tube_loop([HC + V(0.105 * math.cos(2 * math.pi * k / 36), 0.105 * math.sin(2 * math.pi * k / 36) * 1.05, -0.13) for k in range(36)],
          0.014, lambda p, s: {"Neck": 0.5, "Head": 0.5}, n=8)
# (v0.132) hair: greasy matted locks escaping from under the sack below the rope, at the nape and behind the ears,
# hanging onto his neck and shoulders (the user: "neměli by mít nějací bossové vlasy?")
_HW = lambda t: {"Head": 1.0}
# a rip in the sack at the back of his crown, its edge frayed, a tuft of matted hair forced out through it (his neck is
# too short and his hump too high for hair at the nape to show)
_rd = V(0.35, 0.8, 0.5).normalized()
_rc = HC + V(HR[0] * _rd.x, HR[1] * _rd.y, HR[2] * _rd.z) * 1.02
_ru, _rv = frame(_rd)
tube_loop([_rc + (_ru * math.cos(2 * math.pi * q / 16) * 0.04 + _rv * math.sin(2 * math.pi * q / 16) * 0.03) * (1.0 + 0.15 * math.sin(q * 2.7))
           for q in range(16)], 0.006, W("Head"), n=6, normal=_rd)
# (v0.136) a fuller tuft: roots spread over the rip, setting off outwards and falling over the sack's back under their
# weight (before they splayed flat on it like a spider). The limp locks under the sack's rim are gone: round the neck
# they stood like a picket fence.
for k in range(22):
    a_ = 2.39996 * k
    rr = 0.75 * math.sqrt((k + 0.5) / 22.0)
    st = _rc - _rd * 0.012 + (_ru * math.cos(a_) * 0.032 + _rv * math.sin(a_) * 0.024) * rr
    sp = (_ru * math.cos(a_) + _rv * math.sin(a_)) * (0.25 + 0.3 * rr)
    hair_lock(st, _rd * 0.55 + sp * 1.4 + V(0, 0.1, -0.2), 0.12 + 0.07 * ((k * 7) % 5) / 4.0, 0.017 + 0.005 * ((k * 3) % 3) / 2.0, _HW,
              seed=k * 1.9 + 4.0, gravity=1.8, curl=0.3, flat=0.5, wave=0.006, root=1.2, taper=0.88)
blob(HC + V(0.06, -0.08, -0.135), 0.025, lambda p, s: {"Neck": 0.5, "Head": 0.5}, seg=12, rings=8)     # the rope's knot
for sx in (0.05, 0.08):   # its ends hanging
    loft([(HC + V(sx, -0.09, -0.14), 0.01, 0.01), (HC + V(sx + 0.03 + (sx - 0.05), -0.12, -0.19), 0.009, 0.009), (HC + V(sx + 0.06 + 2 * (sx - 0.05), -0.13, -0.22), 0.007, 0.007)],
         lambda p, s: {"Neck": 0.5, "Head": 0.5}, n=8)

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
arm = bpy.data.armatures.new("ButcherRig")
rig = bpy.data.objects.new("ButcherRig", arm)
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

MATS = (("ButcherInk", (0.07, 0.07, 0.08, 1)), ("ButcherCrimson", (0.6, 0.03, 0.04, 1)), ("ButcherEyes", (1.0, 0.05, 0.05, 1)))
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


body = make_mesh("Butcher")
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

# ---------------------------------------------------------------- the cleaver: origin at the grip, its length up +z, the edge to -y
reset()
BL0, BL1 = 0.14, 0.86          # the blade from the handle's end up
SPINE_Y, EDGE_Y = 0.05, -0.29  # its back over the fist, its edge forward
ROWS, COLS = 30, 16


def blade_pt(j, i, front):
    z = BL0 + (BL1 - BL0) * j / (ROWS - 1)
    v = i / COLS
    y = SPINE_Y + (EDGE_Y - SPINE_Y) * v
    if z > BL1 - 0.06:   # the end squared off but a little rounded at the edge's corner
        y = SPINE_Y + (EDGE_Y + 0.05 * max(0.0, (z - BL1 + 0.06) / 0.06) ** 2 - SPINE_Y) * v
    thick = 0.016 * (1 - v) ** 0.6 + 0.0015
    pit = 0.0015 * noise.noise(Vector((y * 30, z * 18, 2.0)))       # hacked and pitted
    nick = -0.012 * g2(v - 1.0, 0.06) * max(0.0, noise.noise(Vector((z * 22, 1.1, 0.0))))   # nicks in the edge
    x = (thick + pit) * (1 if front else -1)
    return V(x, y - nick * 0, z) if v < 0.999 else V(x * 0.3, y + abs(nick), z)


for front in (True, False):
    idx = [[add_vert(blade_pt(j, i, front), {}) for i in range(COLS + 1)] for j in range(ROWS)]
    for j in range(ROWS - 1):
        for i in range(COLS):
            q = (idx[j][i], idx[j][i + 1], idx[j + 1][i + 1], idx[j + 1][i])
            faces.append(q if front else tuple(reversed(q))); fmat.append(INK)
# the spine and the end closed (a thick back), the hole for hanging it near the top corner
loft([(V(0, SPINE_Y, BL0), 0.018, 0.01), (V(0, SPINE_Y, BL1), 0.018, 0.01)], NOW, n=8)
tube_loop([V(0.0, SPINE_Y - 0.06 + 0.025 * math.cos(2 * math.pi * k / 20), BL1 - 0.08 + 0.025 * math.sin(2 * math.pi * k / 20)) for k in range(20)],
          0.006, NOW, n=8, normal=V(1, 0, 0))
# the crimson along its edge, running back over the steel
for sxx in (1, -1):     # a long smear wiped back over the steel from the edge, on both faces
    c = V(0.014 * sxx, EDGE_Y + 0.11, BL0 + 0.3)
    blob(c, 0.16, NOW, mat=EYES, seg=20, rings=8, scale=(0.05, 0.55, 1.25),
         disp=lambda d: 0.45 * noise.noise(Vector((d.y * 2.5, d.z * 2.5, 3.0))) + 0.2 * math.sin(9 * math.atan2(d.z, d.y)))
loft([(V(0, EDGE_Y + 0.005, BL0 + 0.02), 0.004, 0.006), (V(0, EDGE_Y + 0.005, BL1 - 0.04), 0.004, 0.006)], NOW, mat=EYES, n=6)
# the handle: wood wound in leather, an iron collar, a pommel ring
loft([(V(0, 0, z), r, r) for z, r in ((-0.2, 0.03), (-0.17, 0.034), (-0.14, 0.03), (0.0, 0.03), (0.1, 0.031), (0.13, 0.036), (0.15, 0.03))], NOW, n=16,
     disp=lambda i, k, p, c: (p - c).normalized() * (0.003 * g2(math.sin(math.pi * c.z / 0.03), 0.4) if -0.12 < c.z < 0.09 else 0.0))
tube_loop([V(0, 0.022 * math.cos(2 * math.pi * k / 16), -0.24 + 0.022 * math.sin(2 * math.pi * k / 16)) for k in range(16)], 0.007, NOW, n=8, normal=V(1, 0, 0))
for z in (-0.06, 0.04):   # rivets
    blob(V(0.032, 0, z), 0.008, NOW, seg=8, rings=6)
    blob(V(-0.032, 0, z), 0.008, NOW, seg=8, rings=6)
cleaver = make_mesh("Cleaver")
apply_mods(cleaver, smooth=1)

# ---------------------------------------------------------------- the meat hook: a T-handle, a shaft, a sharpened hook
reset()
loft([(V(-0.11, 0, 0), 0.026, 0.026), (V(0, 0, 0), 0.028, 0.028), (V(0.11, 0, 0), 0.026, 0.026)], NOW, n=14)    # the cross-grip in the fist
_hk = [V(0, 0, 0.0)] + [V(0, 0, 0.06 * k) for k in range(1, 7)]
# the hook: over and round a circle forward of the shaft's top, down to its point
_hk += [V(0, -0.07 + 0.07 * math.cos(a), 0.36 + 0.07 * math.sin(a)) for a in [math.radians(d) for d in (25, 55, 85, 115, 145, 175, 205, 230)]]
loft([(q, 0.016 * (1 - 0.75 * max(0.0, (i - 6) / (len(_hk) - 7)) ** 1.5), 0.016 * (1 - 0.75 * max(0.0, (i - 6) / (len(_hk) - 7)) ** 1.5)) for i, q in enumerate(_hk)],
     NOW, n=10)
blob(_hk[-1], 0.006, NOW, mat=EYES, seg=8, rings=6, scale=(1, 1, 2.2))     # crimson on its point
hook = make_mesh("MeatHook")
apply_mods(hook, smooth=1)

# ---------------------------------------------------------------- v0.118: a side of meat on its S-hook (his arena's, he feeds on it)
# origin at the top of the hook, hanging down -z; raw flesh on both faces (seen from either side), the skin's rind round
# its rim, ribs across it, the backbone down one edge
reset()
_s = [V(0, 0.05 + 0.05 * math.cos(a), 0.05 * math.sin(a)) for a in [math.radians(d) for d in (200, 240, 290, 340)]] + \
     [V(0, 0, -0.06 * k) for k in range(0, 4)] + [V(0, -0.045 + 0.045 * math.cos(a), -0.2 - 0.045 * math.sin(a)) for a in [math.radians(d) for d in (20, 60, 100, 140, 180)]]
loft([(q, 0.012, 0.012) for q in _s], NOW, n=8)
CZ = -0.72


def carcass_d(d):
    # a side hung by its hind leg: drawn narrow at the top, broad and heavy at the shoulder below, a little bent
    return 0.08 * noise.noise(Vector((d.x * 2.5, d.y * 2.5, d.z * 2.5 + 3))) - 0.3 * max(0.0, d.z) ** 2 + 0.16 * max(0.0, -d.z) ** 1.5


FX, FY, FZ = 0.215, 0.105, 0.47


def flesh_y(x, z):
    """The flesh's face (its +y side) over x, height z - the ribs lie on it."""
    dz = (z - CZ) / FZ
    rad = 1.0 - 0.3 * max(0.0, dz) ** 2 + 0.16 * max(0.0, -dz) ** 1.5
    q = 1.0 - (x / (FX * rad)) ** 2 - (dz / rad) ** 2
    return FY * rad * math.sqrt(max(0.0, q))


blob(V(0, 0, CZ), 1.0, NOW, seg=40, rings=30, scale=(0.24, 0.12, 0.5), disp=carcass_d)                     # the rind
for sy in (-1, 1):
    blob(V(0, 0.022 * sy, CZ - 0.01), 1.0, NOW, mat=EYES, seg=40, rings=30, scale=(FX, FY, FZ),
         disp=lambda d: 0.05 * noise.noise(Vector((d.x * 4, d.y * 4, d.z * 4 + 7))) - 0.3 * max(0.0, d.z) ** 2 + 0.16 * max(0.0, -d.z) ** 1.5)   # the raw flesh
    for k in range(5):                                                                                       # the ribs, curved on it
        z = CZ - 0.32 + 0.11 * k
        pts = []
        for i in range(11):
            u = i / 10.0
            x = -0.15 + 0.3 * u
            zz = z - 0.05 * math.sin(math.pi * u)
            y = flesh_y(x, zz)
            if y <= 0.01:
                continue
            pts.append((V(x, sy * (0.022 + y - 0.004), zz), 0.011, 0.008))
        if len(pts) > 3:
            loft(pts, NOW, n=8)
loft([(V(0.19 - 0.02 * math.sin(k * 0.5), 0, CZ + 0.3 - 0.11 * k), 0.026, 0.02) for k in range(7)], NOW, n=12,
     disp=lambda i, k, p, c: (p - c).normalized() * 0.006 * math.sin(i * 3.1))                              # the backbone, in its edge
loft([(V(0, 0, -0.2), 0.02, 0.02), (V(0, 0, CZ + 0.3), 0.055, 0.04), (V(0, 0, CZ + 0.2), 0.07, 0.05)], NOW, n=10)                             # the shank on the hook
carcass = make_mesh("Carcass")
apply_mods(carcass, smooth=1)

# ---------------------------------------------------------------- a lump of meat he throws: raw, a bone through it
reset()
blob(V(0, 0, 0), 0.16, NOW, mat=EYES, seg=24, rings=16, scale=(1.2, 0.9, 0.85),
     disp=lambda d: 0.18 * noise.noise(Vector((d.x * 2.2, d.y * 2.2, d.z * 2.2 + 1))))
blob(V(0, 0, 0.02), 0.15, NOW, seg=20, rings=14, scale=(1.15, 0.92, 0.7),
     disp=lambda d: 0.2 * noise.noise(Vector((d.x * 2.2 + 4, d.y * 2.2, d.z * 2.2))) - 0.25)                 # patches of rind
loft([(V(-0.27, 0, 0.0), 0.035, 0.03), (V(-0.24, 0, 0.0), 0.022, 0.02), (V(0.22, 0, 0.01), 0.02, 0.02), (V(0.27, 0, 0.01), 0.034, 0.03)], NOW, n=10)
meat = make_mesh("MeatChunk")
apply_mods(meat, smooth=1)
carcass.location = (1.6 * SCALE, 0, 2.2 * SCALE)
meat.location = (1.6 * SCALE, 0, 0.6 * SCALE)

# rest: the cleaver upright in the left fist before him, the hook hanging from the right fist
cleaver.location = (tail_of("Hand.L") + V(0.0, -0.02, 0.0)) * SCALE
hook.location = (tail_of("Hand.R") + V(0.0, -0.01, 0.0)) * SCALE
hook.rotation_euler = (math.pi, 0, 0)

bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\Butcher.blend")
_parts = [cleaver, hook, carcass, meat]
result = {"verts": len(body.data.vertices), "faces": len(body.data.polygons), "bones": len(BONES),
          "dims": [round(x, 3) for x in body.dimensions], "parts": {o.name: len(o.data.vertices) for o in _parts}}

if globals().get("EXPORT", True):
    sel = [rig, body] + _parts
    for o in bpy.context.scene.objects:
        o.select_set(o in sel)
    with bpy.context.temp_override(window=_win, screen=_win.screen, active_object=rig, selected_objects=sel):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\Butcher.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True)
