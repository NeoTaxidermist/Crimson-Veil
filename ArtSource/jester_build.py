# Builds the Jester (Jester.blend -> Assets/_CrimsonVeil/Art/Enemy/Jester.fbx), the third boss (2026-11-29, the user:
# "Další boss" - the next of his list: butcher, plague doctor, jester, executioner, ent; the jester chosen as the one most
# unlike the first two): a lanky, long-limbed acrobat some 2.4 m to the tips of his cap, crouched as if about to spring -
# a tight tunic in harlequin diamonds of ink and crimson with a dagged hem of tongues, each ending in a bell; a great
# pleated ruff; parti-coloured tights (one leg crimson, one ink); long pointed shoes curling up to a bell; a three-pointed
# cap whose points flop and swing; a smooth mask with a wide carved grin and crimson tear-diamonds under the eye slits;
# long thin gloved fingers. Apart from the body, as objects the game places in his fists itself: his marotte ("Marotte",
# a stick topped with a little grinning head in its own cap) and a throwing knife ("Knife").
#   exec(open(r"C:\Dev\CrimsonVeil\ArtSource\jester_build.py", encoding="utf-8").read())
# Built at a man's size and scaled by SCALE. Blender space: Z up, he faces -Y, his left is +X. Bones: the hero's names,
# the cap's three points on Tatter.0/1/2.<k>, the tunic's back tail on Tatter.3.<k>.
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\sculpt_kit.py", encoding="utf-8").read())
from mathutils import Quaternion

SCALE = globals().get("SCALE", 1.3)
GLOW = 2   # (v0.123: the eyes alone glow; the crimson cloth is painted in the scarf's shades)


def ell(rx, ry, th):
    """The radius of an ellipse (rx across, ry front-back) at angle th."""
    return rx * ry / math.sqrt((ry * math.cos(th)) ** 2 + (rx * math.sin(th)) ** 2)


def adiff(a, b):
    return (a - b + math.pi) % (2 * math.pi) - math.pi


def bump(t, th, t0, tw, th0, aw, amp):
    return amp * g2(t - t0, tw) * g2(adiff(th, th0), aw)


def chain(points, steps):
    """A smooth path through the points (Catmull-Rom), steps samples per span, with its 0..1 arc parameter."""
    pts = [Vector(q) for q in points]
    out = []
    for i in range(len(pts) - 1):
        p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, len(pts) - 1)]
        for k in range(steps):
            u = k / steps
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (-p0 + 3 * p1 - 3 * p2 + p3) * u * u * u))
    out.append(pts[-1])
    acc = [0.0]
    for a, b in zip(out, out[1:]):
        acc.append(acc[-1] + (b - a).length)
    return [(q, d / acc[-1]) for q, d in zip(out, acc)]


def limb(path, prof, weight, side, n=28, mat=INK, cap0=False, cap1=False, wrinkle=None):
    """A limb lofted along a path with an anatomical cross-section: prof(t, th) -> radius at angle th, where th 0 is
    the outer side, pi/2 the front (-y), pi the inner side, 3pi/2 the back. weight(t) -> {bone: w}."""
    rings = []
    m = len(path)
    for i, (c, t) in enumerate(path):
        a, b = path[max(i - 1, 0)][0], path[min(i + 1, m - 1)][0]
        tan = (b - a).normalized()
        out = V(side, 0, 0)
        out = (out - tan * out.dot(tan)).normalized()
        fr = V(0, -1, 0)
        fr = (fr - tan * fr.dot(tan) - out * fr.dot(out))
        fr = fr.normalized() if fr.length > 1e-4 else tan.cross(out).normalized()
        ring = []
        w = weight(t)
        for k in range(n):
            th = 2 * math.pi * k / n
            r = prof(t, th)
            if wrinkle is not None:
                r += wrinkle(t, th)
            ring.append(add_vert(c + out * (r * math.cos(th)) + fr * (r * math.sin(th)), w))
        rings.append(ring)
    # (the winding that faces out: it depends on the side, the ring's turn and the path's direction)
    mid = m // 2
    tan = (path[min(mid + 1, m - 1)][0] - path[max(mid - 1, 0)][0]).normalized()
    p0, p1, pq = verts[rings[mid][0]], verts[rings[mid][1]], verts[rings[mid][n // 2]]
    outward = (tan.cross(p1 - p0)).dot(p0 - pq) > 0
    for i in range(m - 1):
        for k in range(n):
            q = (rings[i][k], rings[i + 1][k], rings[i + 1][(k + 1) % n], rings[i][(k + 1) % n])
            faces.append(q if outward else q[::-1]); fmat.append(mat)
    for ring, flip, cap in ((rings[0], not outward, cap0), (rings[-1], outward, cap1)):
        if not cap:
            continue
        cen = sum((verts[j] for j in ring), Vector()) / n
        ci = add_vert(cen, vweights[ring[0]])
        for k in range(n):
            faces.append((ci, ring[k], ring[(k + 1) % n]) if flip else (ci, ring[(k + 1) % n], ring[k])); fmat.append(mat)
    return rings


def bell(c, r, weight, mat=INK, up=V(0, 0, 1)):
    """A little bell: a rounded cup with a flared lip and a slit, a knob on top."""
    c = Vector(c)
    rows = [(0.95, 0.0), (0.9, 0.45), (0.6, 0.85), (0.1, 1.0), (-0.45, 0.95), (-0.7, 1.08), (-0.78, 1.12), (-0.7, 0.9)]
    u, v = frame(up)
    rings = []
    for z, rr in rows:
        ring = []
        for k in range(14):
            th = 2 * math.pi * k / 14
            slit = 1.0 - 0.35 * g2(adiff(th, math.pi / 2), 0.18) * (1.0 if z < -0.2 else 0.0)
            ring.append(add_vert(c + up * (z * r) + (u * math.cos(th) + v * math.sin(th)) * (rr * r * slit), weight(c, 0)))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for k in range(14):
            faces.append((rings[i + 1][k], rings[i + 1][(k + 1) % 14], rings[i][(k + 1) % 14], rings[i][k])); fmat.append(mat)
    blob(c + up * (1.05 * r), 0.25 * r, weight, mat=mat, seg=8, rings=6)

# ---------------------------------------------------------------- the skeleton: lanky, crouched to spring
BONES = []


def bone(name, head, tail, parent):
    BONES.append((name, V(*head), V(*tail), parent))


bone("Hips", (0, 0.03, 0.94), (0, 0.02, 1.14), None)
bone("Spine", (0, 0.02, 1.14), (0, -0.01, 1.36), "Hips")
bone("Chest", (0, -0.01, 1.36), (0, -0.05, 1.58), "Spine")
bone("Neck", (0, -0.05, 1.58), (0, -0.1, 1.68), "Chest")
bone("Head", (0, -0.1, 1.68), (0, -0.12, 1.9), "Neck")
for side, sx in (("L", 1.0), ("R", -1.0)):
    bone("Shoulder." + side, (0.05 * sx, -0.04, 1.55), (0.19 * sx, -0.03, 1.54), "Chest")
# long arms held out a little from the body, ready: the left forward with the marotte, the right low with a knife
# (v0.123: both arms alike at rest - the game poses whichever arm is on the camera's side with the same angles, so an
# arm bent at rest turned the marotte through his head when he faced the other way)
bone("UpperArm.L", (0.19, -0.03, 1.54), (0.27, -0.06, 1.24), "Shoulder.L")
bone("LowerArm.L", (0.27, -0.06, 1.24), (0.3, -0.12, 0.94), "UpperArm.L")
bone("Hand.L", (0.3, -0.12, 0.94), (0.31, -0.15, 0.82), "LowerArm.L")
bone("UpperArm.R", (-0.19, -0.03, 1.54), (-0.27, -0.06, 1.24), "Shoulder.R")
bone("LowerArm.R", (-0.27, -0.06, 1.24), (-0.3, -0.12, 0.94), "UpperArm.R")
bone("Hand.R", (-0.3, -0.12, 0.94), (-0.31, -0.15, 0.82), "LowerArm.R")
for side, sx in (("L", 1.0), ("R", -1.0)):
    bone("UpperLeg." + side, (0.09 * sx, 0.03, 0.92), (0.12 * sx, -0.06, 0.5), "Hips")       # (knees a little bent)
    bone("LowerLeg." + side, (0.12 * sx, -0.06, 0.5), (0.12 * sx, 0.04, 0.09), "UpperLeg." + side)
    bone("Foot." + side, (0.12 * sx, 0.04, 0.09), (0.12 * sx, -0.18, 0.03), "LowerLeg." + side)
B = {n: (h, t) for n, h, t, p in BONES}


def head_of(n):
    return B[n][0]


def tail_of(n):
    return B[n][1]


def body_w(p, s):
    z = p.z
    if z > 1.46 and abs(p.x) > 0.09:
        sb = "Shoulder.L" if p.x > 0 else "Shoulder.R"
        t = min(1.0, (abs(p.x) - 0.09) / 0.09)
        return {"Chest": 1 - 0.7 * t, sb: 0.7 * t}
    if z > 1.4:
        return {"Chest": 1.0}
    if z > 1.22:
        t = (z - 1.22) / 0.18
        return {"Spine": 1 - t, "Chest": t}
    if z > 1.02:
        t = (z - 1.02) / 0.2
        return {"Hips": 1 - t, "Spine": t}
    return {"Hips": 1.0}


def harlequin(f0):
    """Gives the faces added since f0 the ink and crimson of a harlequin's diamonds, by where each face lies."""
    for fi in range(f0, len(faces)):
        c = sum((verts[j] for j in faces[fi]), Vector()) / len(faces[fi])
        th = math.atan2(-c.y, c.x) % (2 * math.pi)
        u = th / (2 * math.pi) * 6.0 + 0.5
        v = c.z / 0.2
        fmat[fi] = EYES if (math.floor(u + v) + math.floor(u - v)) % 2 == 0 else INK


# ---------------------------------------------------------------- the tunic: tight, in diamonds, a dagged hem
TUNIC_KEYS = [(1.6, 0.09, 0.08, -0.06), (1.58, 0.19, 0.12, -0.05), (1.53, 0.235, 0.14, -0.04), (1.42, 0.22, 0.14, -0.03),
              (1.3, 0.17, 0.12, -0.01), (1.16, 0.16, 0.115, 0.0), (1.04, 0.18, 0.13, 0.01), (0.95, 0.2, 0.14, 0.02),
              (0.86, 0.22, 0.155, 0.02)]
TAIL_TOP = 0.95


def tunic_disp(z, th, p, out):
    d = out * 0.002 * noise.noise(Vector((th * 8.0, z * 8.0, 1.3)))
    # the cloth gathered under the sash: soft horizontal creases above and below it, each a little askew
    gather = g2(z - 1.17, 0.09)
    d = d + out * (0.006 * gather * math.sin(z * 120.0 + 2.0 * noise.noise(Vector((th * 2.0, z * 3.0, 4.1)))))
    # drape: long vertical folds from the chest down, deepening to the hem
    drape = max(0.0, min(1.0, (1.12 - z) / 0.25))
    d = d + out * (0.007 * drape * math.sin(th * 9.0 + 1.5 * noise.noise(Vector((th, z * 2.0, 7.7)))))
    # the chest and shoulder blades under the cloth
    d = d + out * (0.012 * g2(z - 1.47, 0.07) * g2(adiff(th, math.pi / 2 + 0.5), 0.45) + 0.012 * g2(z - 1.47, 0.07) * g2(adiff(th, math.pi / 2 - 0.5), 0.45))
    d = d + out * (0.01 * g2(z - 1.45, 0.08) * (g2(adiff(th, 3 * math.pi / 2 + 0.55), 0.35) + g2(adiff(th, 3 * math.pi / 2 - 0.55), 0.35)))
    d = d - out * 0.006 * g2(math.cos(th), 0.04) * max(0.0, math.sin(th)) * (1.0 if z > 1.0 else 0.0)   # the laced front
    if z < 0.87:   # dagged: the hem cut in pointed tongues
        tongue = abs(math.sin(th * 7.0))
        d = d + V(0, 0, -0.11 * tongue)
    return d


def tunic_w(p, s):
    if p.z > TAIL_TOP or p.y < 0.0:
        return body_w(p, s)
    k = min(3, max(0, int((TAIL_TOP - p.z) / 0.06)))
    f = max(0.0, min(1.0, (TAIL_TOP - p.z) / 0.06))
    return {"Hips": 1.0 - f, "Tatter.3.%d" % k: f}


ring_loft(dense(TUNIC_KEYS, 4), tunic_w, n=60, disp=tunic_disp, closed_top=True)


def tunic_at(z, th, lift=0.0):
    """A point on the tunic's surface at height z, angle th (0 = his left, pi/2 = the front)."""
    rows = TUNIC_KEYS
    for a, b in zip(rows, rows[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0])
            rx, ry, cy = (a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t, a[3] + (b[3] - a[3]) * t)
            out = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
            return V(math.cos(th) * rx, cy - math.sin(th) * ry, z) + out * lift
    return V(0, 0, z)


def dia_pt(z, th):
    """A point of a diamond: on the tunic with its folds and swellings (tunic_disp), lifted a hair off it."""
    base = tunic_at(z, th, 0.0)
    out = (tunic_at(z, th, 0.01) - base).normalized()
    return base + tunic_disp(z, th, base, out) + out * 0.0035

# the harlequin's diamonds: smooth crimson lozenges laid over the ink cloth (cut from the mesh's own faces their edges
# came out stepped), every other one of a lattice six round and four high, clipped at the collar and the hem
DIA_W, DIA_H = 2 * math.pi / 6, 0.2
for row in range(5):
    zc = 0.92 + row * DIA_H / 2 + 0.06
    for col in range(12):
        if (row + col) % 2 or row % 2:    # (the lattice of all the diamonds; every other row of them crimson, the rest the ink between)
            continue
        thc = col * DIA_W / 2 + (math.pi / 2)
        N = 6
        idx = [[None] * (N + 1) for _ in range(N + 1)]
        for i in range(N + 1):
            for j in range(N + 1):
                a, b = i / N, j / N
                du, dv = (a - b), (a + b - 1.0)          # a diamond: corners at the four compass points
                z = zc + dv * DIA_H / 2
                th = thc + du * DIA_W / 2
                z = max(0.9, min(1.55, z))
                idx[i][j] = add_vert(dia_pt(z, th), tunic_w(V(math.cos(th) * 0.2, 0, z), 0))
        for i in range(N):
            for j in range(N):
                faces.append((idx[i][j + 1], idx[i + 1][j + 1], idx[i + 1][j], idx[i][j])); fmat.append(EYES)
for k in range(14):    # a small bell at the tip of each tongue
    th = (k + 0.5) * math.pi / 7.0
    c = V(math.cos(th) * 0.225, 0.02 - math.sin(th) * 0.16, 0.86 - 0.115)
    bell(c, 0.017, lambda p, s: tunic_w(p, s))
SASH_W = lambda p, s: {"Hips": 0.5, "Spine": 0.5}
for dz, rr in ((-0.012, 0.012), (0.012, 0.012)):    # two twisted turns of cloth
    tube_loop([V((0.168 + 0.004 * math.sin(8 * math.pi * k / 48)) * math.cos(2 * math.pi * k / 48), -(0.123 + 0.004 * math.sin(8 * math.pi * k / 48)) * math.sin(2 * math.pi * k / 48),
                 1.17 + dz + 0.004 * math.cos(6 * math.pi * k / 48)) for k in range(48)], rr, SASH_W, mat=EYES, n=8)
KNOT = tunic_at(1.17, math.pi / 2 - 0.55, 0.02)
blob(KNOT, 0.026, SASH_W, mat=EYES, seg=14, rings=10, scale=(1.1, 0.8, 0.9), disp=lambda d: 0.12 * noise.noise(d * 3.0))
for k, (dx, ln) in enumerate(((0.02, 0.2), (-0.015, 0.15))):
    pts = [KNOT + V(dx * u * 2, -0.012 - 0.01 * u, -ln * u) for u in (0.0, 0.3, 0.6, 1.0)]
    loft([(q, 0.022 * (1 - 0.35 * j / 3), 0.005) for j, q in enumerate(pts)], lambda p, s: {"Hips": 1.0}, mat=EYES, n=10)
# a little pouch on the sash, his other side
POUCH = tunic_at(1.12, math.pi / 2 + 1.1, 0.03)
blob(POUCH, 0.04, lambda p, s: {"Hips": 1.0}, seg=16, rings=12, scale=(0.8, 0.55, 1.0), disp=lambda d: 0.05 * noise.noise(d * 4.0) - 0.15 * max(0.0, d.z - 0.7))
tube_loop([POUCH + V(0.034 * math.cos(2 * math.pi * k / 16), 0.022 * math.sin(2 * math.pi * k / 16), 0.03) for k in range(16)], 0.004, lambda p, s: {"Hips": 1.0}, n=6)
# the tunic's tail at the back, hanging down past the hem (it swings)
TAT = []
TAT_TAIL = [V(0, 0.15, TAIL_TOP - 0.06 * k) for k in range(5)]

# ---------------------------------------------------------------- the ruff: a millstone of figure-eight pleats
# (v0.123) two tiers of fine accordion pleats (ink over crimson), each a disc thickening to its rim, the rim waving
# up and down, the pleats a little uneven
RUFF_W = lambda p, s: {"Chest": 0.6, "Neck": 0.4}
for tier, (zc, r0, r1, npl, amp, mat) in enumerate(((1.585, 0.1, 0.29, 34, 0.034, EYES), (1.62, 0.095, 0.24, 30, 0.026, INK))):
    NA = npl * 6
    prof = []                                   # (radius share, z offset at the rim side): bottom out, round the rim, top in
    for j in range(6):
        u = j / 5
        prof.append((u, -0.004 - 0.008 * u))
    for j in range(1, 4):
        v = j / 4
        prof.append((1.0 + 0.03 * math.sin(v * math.pi), -0.012 + 0.024 * v))
    for j in range(5, -1, -1):
        u = j / 5
        prof.append((u, 0.004 + 0.008 * u))
    grid = []
    for ia in range(NA):
        a = 2 * math.pi * ia / NA
        jit = 0.25 * noise.noise(Vector((a * 3.0, tier * 2.3, 0.7)))
        col = []
        for (u, dz) in prof:
            rr = r0 + (r1 - r0) * u
            wave = amp * (u ** 1.3) * math.sin(npl * a + jit)
            sag = -0.025 * u * u                    # the outer rim droops a touch
            col.append(add_vert(V(math.cos(a) * rr, -0.06 - math.sin(a) * rr * 0.92, zc + dz + wave + sag), RUFF_W(None, 0)))
        grid.append(col)
    L = len(grid[0])
    for ia in range(NA):
        A, Bc = grid[ia], grid[(ia + 1) % NA]
        for j in range(L - 1):
            faces.append((A[j], A[j + 1], Bc[j + 1], Bc[j])); fmat.append(mat)
        faces.append((A[L - 1], A[0], Bc[0], Bc[L - 1])); fmat.append(mat)

# ---------------------------------------------------------------- the head: a smooth mask with a carved grin; the cap
HC = V(0, -0.12, 1.79)
HR = (0.095, 0.105, 0.12)


def mask(d):
    fwd = max(0.0, -d.y)
    f = 0.05 * g2(d.z + 0.25, 0.3) * fwd * g2(d.x, 0.6)                 # the cheeks swelling into the grin
    f += 0.05 * g2(d.z - 0.32, 0.07) * fwd * g2(d.x, 0.55)               # a brow ridge over the slits
    f += 0.04 * fwd * (g2(d.x - 0.48, 0.12) + g2(d.x + 0.48, 0.12)) * g2(d.z - 0.02, 0.1)   # high cheekbones
    f += 0.07 * g2(d.x, 0.07) * g2(d.z - 0.08, 0.16) * fwd ** 3          # a thin long nose
    f += 0.1 * g2(d.x, 0.05) * g2(d.z + 0.02, 0.05) * fwd ** 4           # its pointed tip
    f -= 0.025 * fwd * (g2(d.x - 0.5, 0.14) + g2(d.x + 0.5, 0.14)) * g2(d.z + 0.15, 0.08)   # hollows under the cheekbones
    f += 0.08 * g2(d.z + 0.55, 0.2) * fwd * g2(d.x, 0.35)                # a long pointed chin
    for sx in (1, -1):
        f -= 0.09 * g2(d.x - 0.35 * sx, 0.12) * g2(d.z - 0.2, 0.06) * fwd   # the eye slits, narrow and slanted
    f -= 0.06 * g2(d.z + 0.3 - 0.35 * d.x * d.x, 0.04) * fwd * g2(d.x, 0.55)   # the grin, carved in, curving up at its ends
    return f


blob(HC, 1.0, W("Head"), seg=64, rings=44, scale=HR, disp=mask)
# (v0.130) the neck: slim, rising out of the tunic under the ruff into the mask's underside - without it his head
# floated over the ruff (the user: "vůbec nemá krk, jen mu levituje hlava")
loft([(V(0, -0.045, 1.53), 0.07, 0.065), (V(0, -0.06, 1.6), 0.056, 0.052), (V(0, -0.085, 1.66), 0.048, 0.046),
      (V(0, -0.105, 1.71), 0.046, 0.044), (V(0, -0.115, 1.75), 0.05, 0.048)],
     lambda p, s: {"Chest": 1.0} if s < 0.2 else ({"Chest": 0.5, "Neck": 0.5} if s < 0.4 else ({"Neck": 1.0} if s < 0.8 else {"Neck": 0.4, "Head": 0.6})),
     n=24, cap0=False, cap1=False,
     disp=lambda i, k, p, c: (p - c).normalized() * (0.004 * g2(math.cos(2 * math.pi * k / 24 - 0.6), 0.2) + 0.004 * g2(math.cos(2 * math.pi * k / 24 + 0.6), 0.2)) * (1 if 1 <= i <= 3 else 0))   # (the cords of the neck)
# (v0.132) hair: unruly locks escaping from under the hood at the temples, curling forward round the mask, and a few
# at the nape over the ruff (the user: "neměli by mít nějací bossové vlasy?")
HAIR_W = lambda t: {"Head": 1.0}
# (v0.135, the user: "nějak bojuješ s vlasama, nerostou tomu šaškovi z divného místa" - the v0.133 masses sat on the
# mask's cheeks like earmuffs and the locks grew out of them) the hair now grows where a hood leaves it: its roots lie
# on the scalp in the gap between the head and the hood's front edge (the hood shell stands ~2 cm off the head at the
# sides, so the roots are hidden under it), the locks come out of that gap at the temples and behind the jaw and fall
# past the jaw onto the ruff; at the back they come out under the hood's lower rim at the nape. Ends taper, no flicks.
def _scalp(x_sign, y, z, inset=0.97):
    """A point on the head's ellipsoid at (y, z) on the side x_sign, pulled in a little (under the hood)."""
    q = 1.0 - ((z - HC.z) / HR[2]) ** 2 - ((y - HC.y) / HR[1]) ** 2
    return V(x_sign * HR[0] * math.sqrt(max(0.02, q)) * inset, y, z)
for sx in (1, -1):
    for layer, (dy, n, r0, lmin, lmax) in enumerate(((0.045, 9, 0.019, 0.2, 0.3), (0.018, 11, 0.022, 0.15, 0.26))):
        for k in range(n):
            u = k / (n - 1.0)
            z = HC.z + 0.085 - 0.175 * u                      # from the temple down to behind the jaw
            y = HC.y + dy - 0.012 * math.sin(k * 1.9 + layer)
            st = _scalp(sx, y, z)
            ln = lmin + (lmax - lmin) * (0.5 + 0.5 * math.sin(k * 2.3 + layer * 1.1 + (0.0 if sx > 0 else 0.9)))
            # out of the gap: sideways and a little forward at the temples (framing the mask), straight down lower
            d = V(sx * (0.32 - 0.17 * u), -0.38 * (1.0 - u) - 0.04, -0.85 - 0.25 * u)
            hair_lock(st, d, ln, r0 * (0.85 + 0.3 * ((k * 7) % 5) / 4.0), HAIR_W,
                      seed=k * 1.7 + layer * 5.0 + (3.1 if sx > 0 else 0.0), gravity=0.32, curl=0.15, flat=0.42,
                      wave=0.009, root=1.15, taper=0.9)
for k in range(15):                                       # the nape, under the hood's lower rim
    t = math.radians(-80 + 160 * k / 14.0)
    st = V(math.sin(t) * 0.075, HC.y + 0.012 + math.cos(t) * 0.075, HC.z - 0.105)
    hair_lock(st, V(math.sin(t) * 0.45, math.cos(t) * 0.5, -1.0), 0.1 + 0.09 * ((k * 7) % 5) / 4.0, 0.022 + 0.008 * ((k * 3) % 4) / 3.0, HAIR_W,
              seed=k * 2.3 + 9.0, gravity=0.3, curl=0.25, flat=0.5, wave=0.008, root=1.15, taper=0.9)
# the grin's crimson, the teeth, the tear-diamonds
for k in range(13):
    x = (k - 6) * 0.011
    zz = -0.3 + 0.35 * (x / HR[0]) ** 2
    d0 = V(x / HR[0], -0.93, zz).normalized()
    c = HC + V(HR[0] * d0.x, HR[1] * d0.y, HR[2] * d0.z) * 0.99
    blob(c, 0.0085, W("Head"), mat=EYES, seg=8, rings=6, scale=(0.9, 0.5, 1.6))
for sx in (1, -1):
    d0 = V(0.35 * sx, -0.92, 0.2).normalized()
    e = HC + V(HR[0] * d0.x, HR[1] * d0.y, HR[2] * d0.z) * 0.9
    blob(e, 0.016, W("Head"), mat=GLOW, seg=12, rings=8, scale=(1.8, 0.5, 0.55))          # the eyes' glint in the slits (they glow)
    d1 = V(0.36 * sx, -0.9, -0.02).normalized()
    t = HC + V(HR[0] * d1.x, HR[1] * d1.y, HR[2] * d1.z) * 1.0
    blob(t, 0.014, W("Head"), mat=EYES, seg=4, rings=4, scale=(0.6, 0.3, 1.2))           # a tear-diamond under it
# the cap: a close hood round the mask, three long points flopping out and down, a bell at each tip
_fh = len(faces)
ring_loft([(HC.z + dz, r, r * 1.08, HC.y + 0.012) for dz, r in ((-0.13, 0.085), (-0.06, 0.112), (0.02, 0.118), (0.08, 0.11), (0.12, 0.085), (0.14, 0.05))],
          W("Head"), n=40, arc=(math.pi / 2 + 1.7, math.pi / 2 + 2 * math.pi - 1.7))      # round the back only: the grinning mask shows in profile, as the game sees him
blob(HC + V(0, 0.012, 0.135), 0.06, W("Head"), seg=32, rings=16, scale=(1.0, 1.1, 0.45))   # its crown
# the rolled band where the hood meets the mask (round the back and over the brow)
_band = [HC + V(math.cos(a) * 0.118, 0.012 - math.sin(a) * 0.127, 0.05 + 0.03 * math.sin(a)) for a in [math.pi / 2 + 1.5 + (2 * math.pi - 3.0) * k / 30 for k in range(31)]]
loft([(q, 0.011, 0.011) for q in _band], W("Head"), mat=INK, n=8)
for fi in range(_fh, len(faces)):
    fmat[fi] = EYES
CAP_PTS = []
for n, (sx, sy, tilt) in enumerate(((1.0, 0.0, 1.0), (-1.0, 0.0, 1.0), (0.0, 1.0, 0.4))):
    base = HC + V(0.07 * sx, 0.04 + 0.04 * sy, 0.1)
    pts = [base]
    for k in range(1, 6):
        u = k / 5.0
        pts.append(base + V(sx * (0.09 + 0.1 * u) * u * 1.6, sy * 0.22 * u, 0.18 * u * tilt - 0.32 * u * u))
    CAP_PTS.append(pts)
    rr = [0.05, 0.042, 0.033, 0.024, 0.015, 0.008]
    _dense = chain(pts, 5)
    _rr = []
    for q, t in _dense:
        f = t * 5
        k = min(4, int(f))
        _rr.append(rr[k] + (rr[k + 1] - rr[k]) * (f - k))
    pts_f, rr_f = [q for q, t in _dense], _rr
    _f1 = len(faces)
    # (v0.131) rings turned smoothly along the point (rotation-minimising frames): sculpt_kit's frame() swaps its
    # reference axis when a point runs nearly sideways, the rings twisted there and the point looked broken in two;
    # its bones blended into each other (a hard switch from one to the next creased it as it swung)
    BOUNDS = [0.0, 0.2, 0.4, 0.8, 1.0]          # where the four bones of the point begin and end along it

    def cw(t, n=n):
        if t < 0.12:
            k = t / 0.12
            return {"Head": 1.0 - 0.5 * k, "Tatter.%d.0" % n: 0.5 * k}
        for b in range(4):
            if t <= BOUNDS[b + 1]:
                u = (t - BOUNDS[b]) / (BOUNDS[b + 1] - BOUNDS[b])
                w = {"Tatter.%d.%d" % (n, b): 1.0}
                if u > 0.7 and b < 3:                       # easing into the next bone
                    k = (u - 0.7) / 0.3 * 0.5
                    w = {"Tatter.%d.%d" % (n, b): 1.0 - k, "Tatter.%d.%d" % (n, b + 1): k}
                if u < 0.3 and b > 0:                       # and out of the last one
                    k = (0.3 - u) / 0.3 * 0.5
                    w = {"Tatter.%d.%d" % (n, b): 1.0 - k, "Tatter.%d.%d" % (n, b - 1): k}
                return w
        return {"Tatter.%d.3" % n: 1.0}

    ts = [t for q, t in _dense]
    tans = []
    for jj in range(len(pts_f)):
        tans.append((pts_f[min(jj + 1, len(pts_f) - 1)] - pts_f[max(jj - 1, 0)]).normalized())
    u0 = V(0, 0, 1)
    u0 = (u0 - tans[0] * u0.dot(tans[0])).normalized()
    us = [u0]
    for jj in range(1, len(pts_f)):
        a, b2_ = tans[jj - 1], tans[jj]
        ax = a.cross(b2_)
        uu = us[-1]
        if ax.length > 1e-6:
            ang = math.acos(max(-1.0, min(1.0, a.dot(b2_))))
            uu = uu.copy(); uu.rotate(Quaternion(ax.normalized(), ang))
        uu = (uu - b2_ * uu.dot(b2_)).normalized()
        us.append(uu)
    NR = 24
    rings_c = []
    for jj, (q, r) in enumerate(zip(pts_f, rr_f)):
        uu = us[jj]; vv = tans[jj].cross(uu).normalized()
        w = cw(ts[jj])
        ring = []
        for k in range(NR):
            th = 2 * math.pi * k / NR
            rr2 = r + 0.003 * math.sin(th * 3 + ts[jj] * 2.0) * min(1.0, ts[jj] * 6)      # soft cloth ridges
            ring.append(add_vert(q + (uu * math.cos(th) + vv * math.sin(th)) * rr2, w))
        rings_c.append(ring)
    for jj in range(len(rings_c) - 1):
        for k in range(NR):
            faces.append((rings_c[jj][k], rings_c[jj][(k + 1) % NR], rings_c[jj + 1][(k + 1) % NR], rings_c[jj + 1][k])); fmat.append(EYES)
    tip = add_vert(pts_f[-1] + tans[-1] * 0.004, cw(1.0))
    for k in range(NR):
        faces.append((rings_c[-1][k], rings_c[-1][(k + 1) % NR], tip)); fmat.append(EYES)
    for sk in (5, 17):   # the two seams down each point, riding the same frames
        th = 2 * math.pi * sk / NR
        seam = [pts_f[jj] + (us[jj] * math.cos(th) + tans[jj].cross(us[jj]).normalized() * math.sin(th)) * (rr_f[jj] + 0.0015) for jj in range(2, len(pts_f) - 2)]
        sw = [cw(ts[jj]) for jj in range(2, len(pts_f) - 2)]
        srings = []
        for jj, q in enumerate(seam):
            t2 = (seam[min(jj + 1, len(seam) - 1)] - seam[max(jj - 1, 0)]).normalized()
            a2 = (us[jj + 2] - t2 * us[jj + 2].dot(t2)).normalized(); b3 = t2.cross(a2)
            srings.append([add_vert(q + (a2 * math.cos(2 * math.pi * k / 6) + b3 * math.sin(2 * math.pi * k / 6)) * 0.003, sw[jj]) for k in range(6)])
        for jj in range(len(srings) - 1):
            for k in range(6):
                faces.append((srings[jj][k], srings[jj][(k + 1) % 6], srings[jj + 1][(k + 1) % 6], srings[jj + 1][k])); fmat.append(INK if n != 2 else EYES)
    for fi in range(_f1, len(faces)):
        fmat[fi] = EYES if n != 2 else INK
    bell(pts[-1] + V(0, 0, -0.024), 0.024, lambda p, s, n=n: {"Tatter.%d.3" % n: 1.0})   # the bell
for n, pts in enumerate(CAP_PTS):
    sel = [pts[0], pts[1], pts[2], pts[4], pts[5]]
    parent = "Head"
    for k in range(4):
        bone("Tatter.%d.%d" % (n, k), tuple(sel[k]), tuple(sel[k + 1]), parent)
        parent = "Tatter.%d.%d" % (n, k)
parent = "Hips"
for k in range(4):
    bone("Tatter.3.%d" % k, tuple(TAT_TAIL[k]), tuple(TAT_TAIL[k + 1]), parent)
    parent = "Tatter.3.%d" % k
# the tail itself: a long dagged flap of the tunic down the back
_f2 = len(faces)
loft([(TAT_TAIL[0] + V(0, 0.02, 0.02), 0.09, 0.012), (TAT_TAIL[2] + V(0, 0.02, 0), 0.07, 0.01), (TAT_TAIL[4] + V(0, 0.02, -0.05), 0.012, 0.006)],
     lambda p, s: {"Tatter.3.%d" % min(3, int(s * 4)): 1.0}, n=12)
for fi in range(_f2, len(faces)):
    fmat[fi] = EYES

# ---------------------------------------------------------------- arms: long and thin in close sleeves, puffed at the shoulder
HS = 1.1
for side, sx in (("L", 1.0), ("R", -1.0)):
    sh, ua, la, ha = "Shoulder." + side, "UpperArm." + side, "LowerArm." + side, "Hand." + side
    a, b = head_of(ua), tail_of(ua)
    a2, b2 = head_of(la), tail_of(la)
    _fa = len(faces)
    ARM_PATH = chain([a + V(0, 0, 0.02), a.lerp(b, 0.5), b, a2.lerp(b2, 0.5), b2 + (b2 - a2).normalized() * 0.015], 10)

    def arm_r(t, th):
        if t < 0.5:          # the upper arm: deltoid, biceps in front, triceps behind
            r = ell(0.056 - 0.018 * t * 2, 0.058 - 0.016 * t * 2, th)
            r += bump(t, th, 0.08, 0.1, 0.0, 1.2, 0.01)                    # deltoid
            r += bump(t, th, 0.3, 0.09, math.pi / 2, 0.7, 0.009)           # biceps
            r += bump(t, th, 0.25, 0.12, 3 * math.pi / 2, 0.8, 0.008)      # triceps
        else:                # the forearm: full by the elbow, tapering flat to the wrist
            u = (t - 0.5) * 2
            r = ell(0.04 + 0.006 * math.sin(min(1.0, u * 3) * math.pi / 2) - 0.022 * u, 0.04 - 0.016 * u, th)
            r += bump(t, th, 0.62, 0.08, math.pi / 4, 0.7, 0.009)          # brachioradialis
            r += bump(t, th, 0.62, 0.08, 3 * math.pi / 4 + 0.3, 0.6, 0.006)
        r += bump(t, th, 0.5, 0.03, 3 * math.pi / 2, 0.5, 0.007)           # the point of the elbow
        return r

    def arm_wr(t, th):       # the sleeve creased at the elbow's bend
        return 0.003 * g2(t - 0.47, 0.05) * math.sin(th * 5 + t * 40) * g2(adiff(th, math.pi / 2), 1.0)

    def arm_w(t, ua=ua, la=la, ha=ha, sh=sh):
        if t < 0.06:
            return {sh: 0.4, ua: 0.6}
        if t < 0.45:
            return {ua: 1.0}
        if t < 0.55:
            k = (t - 0.45) / 0.1
            return {ua: 1 - k, la: k}
        if t > 0.97:
            return {la: 0.6, ha: 0.4}
        return {la: 1.0}
    limb(ARM_PATH, arm_r, arm_w, sx, n=28, mat=EYES if side == "R" else INK, wrinkle=arm_wr)
    # (v0.129) the puffed sleeve-head: gathered out of the shoulder seam, swelling and drawn in again round the upper arm
    # in pleats, crimson showing deep in the slashes between them (a ball stuck on the shoulder read as just that)
    PUFF_PATH = chain([a + V(-0.05 * sx, 0, 0.035), a + V(0.0, 0, 0.0), a.lerp(b, 0.22), a.lerp(b, 0.42)], 8)

    def puff_r(t, th, outer):
        swell = math.sin(min(1.0, t * 1.15) * math.pi) ** 0.7
        base = arm_r(t * 0.21, th)
        pleat = 0.5 + 0.5 * math.cos(8 * th + 0.4 * math.sin(t * 6.0))
        return base + 0.004 + 0.042 * swell * ((0.55 + 0.45 * pleat) if outer else 0.6) + 0.006 * swell * (1.0 if th > math.pi else 0.0) * 0

    def puff_w(t, sh=sh, ua=ua):
        k = min(1.0, t * 1.6)
        return {sh: 1.0 - 0.7 * k, ua: 0.3 + 0.7 * k}
    limb(PUFF_PATH, lambda t, th: puff_r(t, th, True), puff_w, sx, n=48, mat=INK)
    limb(PUFF_PATH, lambda t, th: puff_r(t, th, False), puff_w, sx, n=48, mat=EYES)
    # the glove's flared, dagged cuff over the wrist
    cu = b2 - (b2 - a2).normalized() * 0.02
    dcu = (b2 - a2).normalized()
    u0, v0 = frame(dcu)
    cuff = []
    for k in range(32):
        th = 2 * math.pi * k / 32
        tip = 0.5 + 0.5 * math.cos(th * 6)
        ring = [add_vert(cu + dcu * (0.008 + 0.018 * j) + (u0 * math.cos(th) + v0 * math.sin(th)) * (0.034 + 0.005 * j + 0.004 * tip * j), {la: 0.5, ha: 0.5}) for j in range(3)]
        cuff.append(ring)
    for k in range(32):
        A, Bc = cuff[k], cuff[(k + 1) % 32]
        for j in range(2):
            faces.append((A[j], Bc[j], Bc[j + 1], A[j + 1])); fmat.append(INK if side == "R" else EYES)
    a, b = a2, b2
    # the gloved hand: a narrow palm, four long jointed fingers, a thumb
    a, b = head_of(ha), tail_of(ha)
    loft([(a.lerp(b, u2), 0.045, 0.045) for u2 in (0.6, 0.9)], W(la), n=12)        # the glove's wrist
    d = (b - a).normalized()
    palm_in = V(-sx, 0, 0)
    spread = d.cross(palm_in).normalized()
    loft([(a.lerp(b, u2), 0.02 * HS, r * HS) for u2, r in ((-0.1, 0.03), (0.4, 0.037), (1.0, 0.038))], W(ha), n=14)
    for i, (off, lens) in enumerate(((-0.026, (0.046, 0.032, 0.027)), (-0.009, (0.054, 0.037, 0.03)), (0.009, (0.052, 0.035, 0.029)), (0.025, (0.042, 0.029, 0.024)))):
        base = b + spread * off * HS
        name = "Finger.%s.%d" % (side, i)
        pts, dirn = [base], d.copy()
        for k, ln in enumerate(lens):
            dirn = (dirn + palm_in * math.tan(math.radians(12 + 10 * k))).normalized()
            pts.append(pts[-1] + dirn * ln * HS)
        parent = ha
        for k in range(3):
            bone("%s.%d" % (name, k), tuple(pts[k]), tuple(pts[k + 1]), parent)
            parent = "%s.%d" % (name, k)
        secs, sw = [], []
        for k in range(3):
            for u2 in (0.0, 0.25, 0.5, 0.8, 1.0):
                r0 = 0.0095 * HS * (1.0 - 0.1 * k) * (0.85 if i == 3 else 1.0)
                knuckle = 1.0 + 0.2 * g2(u2, 0.14) + (0.12 * g2(u2 - 1.0, 0.12) if k < 2 else 0.0)
                taper = (1.0 - 0.5 * u2 ** 2) if k == 2 else 1.0                   # drawn to a point: a claw of a glove
                r = r0 * knuckle * taper
                secs.append((pts[k].lerp(pts[k + 1], u2), r, r * 0.88))
                sw.append({ha: 0.5, "%s.%d" % (name, k): 0.5} if (k == 0 and u2 == 0.0) else {"%s.%d" % (name, k): 1.0})
        loft(secs, piecewise(sw), n=10)
    tb = a + d * 0.03 * HS + spread * (-0.03 * HS) + palm_in * 0.008 * HS
    tdir = (d * 0.55 + spread * (-0.5) + palm_in * 0.45).normalized()
    t1 = tb + tdir * 0.042 * HS
    t2 = t1 + (tdir + palm_in * 0.5).normalized() * 0.036 * HS
    bone("Thumb.%s.0" % side, tuple(tb), tuple(t1), ha)
    bone("Thumb.%s.1" % side, tuple(t1), tuple(t2), "Thumb.%s.0" % side)
    loft([(tb, 0.012 * HS, 0.012 * HS), (t1, 0.011 * HS, 0.011 * HS), (t1.lerp(t2, 0.6), 0.009 * HS, 0.009 * HS), (t2, 0.005 * HS, 0.005 * HS)],
         lambda p, s, side=side: {"Thumb.%s.0" % side: 1.0} if s < 0.5 else {"Thumb.%s.1" % side: 1.0}, n=10)


# ---------------------------------------------------------------- legs: parti-coloured tights, long pointed curled shoes
for side, sx in (("L", 1.0), ("R", -1.0)):
    ul, ll, ft = "UpperLeg." + side, "LowerLeg." + side, "Foot." + side
    _fl = len(faces)
    a, b = head_of(ul), tail_of(ul)
    a2, b2 = head_of(ll), tail_of(ll)
    LEG_PATH = chain([a + V(0, 0, 0.08), a.lerp(b, 0.5), b, a2.lerp(b2, 0.5), b2 + V(0, 0, -0.01)], 12)

    def leg_r(t, th):
        if t < 0.5:          # the thigh: quadriceps in front, the inner vastus above the knee, hamstrings behind
            r = ell(0.088 - 0.06 * t, 0.094 - 0.06 * t, th)
            r += bump(t, th, 0.25, 0.14, math.pi / 2 - 0.2, 0.8, 0.012)
            r += bump(t, th, 0.42, 0.06, math.pi / 2 + 0.7, 0.45, 0.012)
            r += bump(t, th, 0.22, 0.16, 3 * math.pi / 2, 0.9, 0.009)
            r += bump(t, th, 0.1, 0.1, math.pi, 0.9, 0.008)                # the adductors high inside
        else:                # the shin: the calf's two heads behind (the inner lower), tapering to a slim ankle
            u = (t - 0.5) * 2
            r = ell(0.054 - 0.026 * u, 0.058 - 0.026 * u, th)
            r += bump(t, th, 0.63, 0.09, 3 * math.pi / 2 - 0.35, 0.55, 0.016)
            r += bump(t, th, 0.67, 0.1, 3 * math.pi / 2 + 0.4, 0.5, 0.013)
            r += bump(t, th, 0.72, 0.25, math.pi / 2, 0.25, 0.004)         # the shin bone's ridge
            r += bump(t, th, 0.97, 0.03, 0.0, 0.5, 0.006) + bump(t, th, 0.955, 0.03, math.pi, 0.5, 0.006)   # ankle bones
        r += bump(t, th, 0.5, 0.035, math.pi / 2, 0.55, 0.01)              # the kneecap
        r -= bump(t, th, 0.5, 0.04, 3 * math.pi / 2, 0.6, 0.006)           # the hollow behind the knee
        return r

    def leg_wr(t, th):       # the tights wrinkled behind the bent knee and at the ankle
        return (0.0025 * g2(t - 0.5, 0.05) * math.sin(t * 90 + th * 3) * g2(adiff(th, 3 * math.pi / 2), 0.8)
                + 0.002 * g2(t - 0.9, 0.05) * math.sin(t * 120 + th * 2))

    def leg_w(t, ul=ul, ll=ll, ft=ft):
        if t < 0.08:
            return {"Hips": 0.5, ul: 0.5}
        if t < 0.45:
            return {ul: 1.0}
        if t < 0.55:
            k = (t - 0.45) / 0.1
            return {ul: 1 - k, ll: k}
        if t > 0.96:
            return {ll: 0.6, ft: 0.4}
        return {ll: 1.0}
    limb(LEG_PATH, leg_r, leg_w, sx, n=28, mat=EYES if side == "L" else INK, wrinkle=leg_wr)
    f0 = tail_of(ll)
    # the shoe: slender, its toe drawn out long and curling up over itself, a bell on the curl
    toe = [f0 + V(0, 0.04, -0.03), f0 + V(0, -0.05, -0.05), f0 + V(0, -0.15, -0.055), f0 + V(0, -0.25, -0.045), f0 + V(0, -0.32, -0.01),
           f0 + V(0, -0.34, 0.04), f0 + V(0, -0.31, 0.07)]
    rr = [0.045, 0.045, 0.036, 0.026, 0.016, 0.01, 0.006]
    shoe_w = lambda p, s, ll=ll, ft=ft: {ll: 0.5, ft: 0.5} if s < 0.15 else {ft: 1.0}
    loft([(q, r, r * 0.8) for q, r in zip(toe, rr)], shoe_w, n=20,
         disp=lambda i, k, p, c: (p - c).normalized() * (0.002 * math.sin(k * 1.3 + i * 2.0)))
    # a thin sole along the shoe's underside, and a seam down its top
    loft([(q + V(0, 0, -r * 0.72), r * 0.82, r * 0.16) for q, r in list(zip(toe, rr))[:4]], shoe_w, n=12)
    loft([(q + V(0, 0, r * 0.78), 0.003, 0.003) for q, r in list(zip(toe, rr))[1:6]], shoe_w, mat=EYES, n=6)
    bell(toe[-1] + V(0, 0.0, -0.028), 0.019, W(ft))
    # the dagged cuff flopping over the ankle
    ac = f0 + V(0, 0.0, 0.035)
    cuffv = []
    for k in range(30):
        th = 2 * math.pi * k / 30
        tip = max(0.0, math.cos(th * 5))
        cuffv.append([add_vert(ac + V(math.cos(th) * (0.042 + 0.012 * j), -math.sin(th) * (0.045 + 0.012 * j), -0.03 * j - 0.02 * tip * j), {ll: 0.5, ft: 0.5}) for j in range(3)])
    for k in range(30):
        A, Bc = cuffv[k], cuffv[(k + 1) % 30]
        for j in range(2):
            faces.append((A[j], Bc[j], Bc[j + 1], A[j + 1])); fmat.append(INK if side == "L" else EYES)

# ---------------------------------------------------------------- armature + body mesh (scaled to his size here)
arm = bpy.data.armatures.new("JesterRig")
rig = bpy.data.objects.new("JesterRig", arm)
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

MATS = (("JesterInk", (0.07, 0.07, 0.08, 1)), ("JesterCrimson", (0.6, 0.03, 0.04, 1)), ("JesterEyes", (1.0, 0.05, 0.05, 1)))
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


body = make_mesh("Jester")
groups = {}
for vi, w in enumerate(vweights):
    tot = sum(w.values())
    for bn, x in w.items():
        g = groups.get(bn) or body.vertex_groups.new(name=bn)
        groups[bn] = g
        g.add([vi], x / tot, 'REPLACE')
apply_mods(body, thick=0.006, smooth=globals().get("BODY_SMOOTH", 0), ratio=None)   # (no decimating: it tore the diamonds' edges)
mod = body.modifiers.new("Armature", 'ARMATURE')
mod.object = rig


def reset():
    verts.clear(); faces.clear(); fmat.clear(); vweights.clear()


NOW = lambda p, s: {}

# the diamonds and the parti-colour belong to the cloth: crimson faces kept as built (fmat), the body mesh done
# ---------------------------------------------------------------- the marotte: origin at the grip, its length up +z; a little grinning head in a cap
reset()
loft([(V(0, 0, z), r, r) for z, r in ((-0.075, 0.012), (-0.07, 0.019), (-0.06, 0.016), (0.0, 0.015), (0.2, 0.0145), (0.4, 0.013), (0.5, 0.017), (0.53, 0.02), (0.545, 0.012))], NOW, n=16)
for zr in (0.12, 0.25, 0.38):   # turned rings along the stick
    tube_loop([V(0.0155 * math.cos(2 * math.pi * q / 16), 0.0155 * math.sin(2 * math.pi * q / 16), zr) for q in range(16)], 0.003, NOW, n=6)
for q in range(3):   # ribbons twisted down from under its head
    pts = [V(0.017 * math.cos(q * 2.1 + z * 9), 0.017 * math.sin(q * 2.1 + z * 9), 0.52 - z) for z in (0.0, 0.08, 0.16, 0.24)]
    loft([(pp, 0.008, 0.0015) for pp in pts], NOW, mat=EYES, n=6)
tube_loop([V(0.018 * math.cos(2 * math.pi * q / 14), 0.018 * math.sin(2 * math.pi * q / 14), 0.05) for q in range(14)], 0.004, NOW, n=6)
MH = V(0, 0, 0.6)
blob(MH, 0.055, NOW, seg=20, rings=14, scale=(0.9, 0.95, 1.1), disp=lambda d: -0.25 * g2(d.z + 0.3 - 0.3 * d.x * d.x, 0.08) * max(0.0, -d.y))   # its grin
for sx in (1, -1):
    blob(MH + V(0.02 * sx, -0.045, 0.015), 0.008, NOW, mat=GLOW, seg=8, rings=6)
for n, sx in enumerate((1, 0, -1)):    # its own little three-pointed cap
    pts = [MH + V(0.02 * sx, 0, 0.04)] + [MH + V(sx * 0.03 * k, (0.03 * k if sx == 0 else 0), 0.06 + 0.02 * k - 0.012 * k * k) for k in range(1, 4)]
    loft([(q, r, r) for q, r in zip(pts, (0.025, 0.018, 0.011, 0.005))], NOW, mat=EYES if n != 1 else INK, n=10)
    bell(pts[-1], 0.008, NOW)
loft([(MH + V(0, 0, -0.06), 0.035, 0.035), (MH + V(0, 0, -0.04), 0.06, 0.06), (MH + V(0, 0, -0.03), 0.02, 0.02)], NOW, mat=EYES, n=20)   # its ruff
marotte = make_mesh("Marotte")
apply_mods(marotte, smooth=1)

# ---------------------------------------------------------------- the throwing knife: origin at the grip, the blade up +z, edge crimson
reset()
blob(V(0, 0, -0.095), 0.016, NOW, seg=12, rings=8)                                                                                   # the pommel
loft([(V(0, 0, z), 0.012 + 0.0015 * math.sin(z * 400), 0.0105) for z in [(-0.085 + 0.0085 * k) for k in range(11)]], NOW, n=12)      # the wrapped grip
loft([(V(0, 0, z), w, d) for z, w, d in ((0.0, 0.016, 0.008), (0.006, 0.034, 0.009), (0.014, 0.036, 0.008), (0.02, 0.014, 0.008))], NOW, n=12)   # the guard
loft([(V(0, 0, z), w, 0.0045 * (1 - z * 3)) for z, w in ((0.02, 0.022), (0.08, 0.021), (0.15, 0.018), (0.21, 0.012), (0.255, 0.004), (0.27, 0.0005))], NOW, n=10)   # the blade
loft([(V(0, -0.0045, z), 0.003, 0.001) for z in (0.03, 0.12, 0.19)], NOW, n=6)                                                    # its fuller
loft([(V(0.019 - 0.008 * u, 0, 0.03 + 0.22 * u), 0.003, 0.004) for u in (0.0, 0.5, 1.0)], NOW, mat=EYES, n=6)                    # its crimson edge
knife = make_mesh("Knife")
apply_mods(knife, smooth=1)

# rest: the marotte in the left fist before him, a knife in the right
marotte.location = (tail_of("Hand.L") + V(0.0, -0.02, 0.0)) * SCALE   # (rest only: the game puts it in his fist)
knife.location = (tail_of("Hand.R") + V(0.0, -0.01, 0.0)) * SCALE
knife.rotation_euler = (math.pi, 0, 0)

bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\Jester.blend")
_parts = [marotte, knife]
result = {"verts": len(body.data.vertices), "faces": len(body.data.polygons), "bones": len(BONES),
          "dims": [round(x, 3) for x in body.dimensions], "parts": {o.name: len(o.data.vertices) for o in _parts}}

if globals().get("EXPORT", True):
    sel = [rig, body] + _parts
    for o in bpy.context.scene.objects:
        o.select_set(o in sel)
    with bpy.context.temp_override(window=_win, screen=_win.screen, active_object=rig, selected_objects=sel):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\Jester.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True)
