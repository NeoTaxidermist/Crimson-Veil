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

SCALE = globals().get("SCALE", 1.3)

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
bone("UpperArm.L", (0.19, -0.03, 1.54), (0.27, -0.12, 1.25), "Shoulder.L")
bone("LowerArm.L", (0.27, -0.12, 1.25), (0.25, -0.4, 1.1), "UpperArm.L")
bone("Hand.L", (0.25, -0.4, 1.1), (0.25, -0.52, 1.08), "LowerArm.L")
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
                idx[i][j] = add_vert(tunic_at(z, th, 0.004), tunic_w(V(math.cos(th) * 0.2, 0, z), 0))
        for i in range(N):
            for j in range(N):
                faces.append((idx[i][j + 1], idx[i + 1][j + 1], idx[i + 1][j], idx[i][j])); fmat.append(EYES)
for k in range(14):    # a small bell at the tip of each tongue
    th = (k + 0.5) * math.pi / 7.0
    c = V(math.cos(th) * 0.225, 0.02 - math.sin(th) * 0.16, 0.86 - 0.115)
    blob(c, 0.016, lambda p, s: tunic_w(p, s), seg=10, rings=8)
tube_loop([V(0.165 * math.cos(2 * math.pi * k / 40), 0.0 - 0.12 * math.sin(2 * math.pi * k / 40), 1.17) for k in range(40)], 0.01, lambda p, s: {"Hips": 0.5, "Spine": 0.5}, n=6)   # the sash
# the tunic's tail at the back, hanging down past the hem (it swings)
TAT = []
TAT_TAIL = [V(0, 0.15, TAIL_TOP - 0.06 * k) for k in range(5)]

# ---------------------------------------------------------------- the ruff: a great pleated collar
for ring, (z, r0, r1, amp) in enumerate(((1.6, 0.1, 0.27, 0.035), (1.63, 0.09, 0.22, 0.03))):
    pts = []
    rows = []
    for i in range(3):
        rr = r0 + (r1 - r0) * i / 2
        rows.append(rr)
    # a flat disc of pleats: rings outward, the rim waved up and down
    rings_v = []
    for i, rr in enumerate(rows):
        rv = []
        for k in range(72):
            a = 2 * math.pi * k / 72
            wave = amp * math.sin(a * 24) * (i / 2.0)
            rv.append(add_vert(V(math.cos(a) * rr, -0.06 - math.sin(a) * rr * 0.9, z + wave - 0.03 * (i / 2.0)), {"Chest": 0.6, "Neck": 0.4}))
        rings_v.append(rv)
    for i in range(len(rings_v) - 1):
        for k in range(72):
            a, b, c2, d2 = rings_v[i][k], rings_v[i][(k + 1) % 72], rings_v[i + 1][(k + 1) % 72], rings_v[i + 1][k]
            faces.append((d2, c2, b, a)); fmat.append(INK if ring == 0 else EYES)

# ---------------------------------------------------------------- the head: a smooth mask with a carved grin; the cap
HC = V(0, -0.12, 1.79)
HR = (0.095, 0.105, 0.12)


def mask(d):
    fwd = max(0.0, -d.y)
    f = 0.05 * g2(d.z + 0.25, 0.3) * fwd * g2(d.x, 0.6)                 # the cheeks swelling into the grin
    f += 0.08 * g2(d.z + 0.55, 0.2) * fwd * g2(d.x, 0.35)                # a long pointed chin
    for sx in (1, -1):
        f -= 0.09 * g2(d.x - 0.35 * sx, 0.12) * g2(d.z - 0.2, 0.06) * fwd   # the eye slits, narrow and slanted
    f -= 0.06 * g2(d.z + 0.3 - 0.35 * d.x * d.x, 0.04) * fwd * g2(d.x, 0.55)   # the grin, carved in, curving up at its ends
    return f


blob(HC, 1.0, W("Head"), seg=40, rings=30, scale=HR, disp=mask)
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
    blob(e, 0.016, W("Head"), mat=EYES, seg=12, rings=8, scale=(1.8, 0.5, 0.55))          # the eyes' crimson glint in the slits
    d1 = V(0.36 * sx, -0.9, -0.02).normalized()
    t = HC + V(HR[0] * d1.x, HR[1] * d1.y, HR[2] * d1.z) * 1.0
    blob(t, 0.014, W("Head"), mat=EYES, seg=4, rings=4, scale=(0.6, 0.3, 1.2))           # a tear-diamond under it
# the cap: a close hood round the mask, three long points flopping out and down, a bell at each tip
_fh = len(faces)
ring_loft([(HC.z + dz, r, r * 1.08, HC.y + 0.012) for dz, r in ((-0.13, 0.085), (-0.06, 0.112), (0.02, 0.118), (0.08, 0.11), (0.12, 0.085), (0.14, 0.05))],
          W("Head"), n=40, arc=(math.pi / 2 + 1.7, math.pi / 2 + 2 * math.pi - 1.7))      # round the back only: the grinning mask shows in profile, as the game sees him
blob(HC + V(0, 0.012, 0.135), 0.06, W("Head"), seg=20, rings=10, scale=(1.0, 1.1, 0.45))   # its crown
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
    _f1 = len(faces)
    loft([(q, r, r) for q, r in zip(pts, rr)], lambda p, s, n=n: {"Head": 1.0} if s < 0.15 else {"Tatter.%d.%d" % (n, min(3, int(s * 4))): 1.0}, n=16)
    for fi in range(_f1, len(faces)):
        fmat[fi] = EYES if n != 2 else INK
    blob(pts[-1] + V(0, 0, -0.02), 0.022, lambda p, s, n=n: {"Tatter.%d.3" % n: 1.0}, seg=12, rings=10)   # the bell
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
    blob(a + V(-0.01 * sx, 0, -0.02), 0.075, lambda p, s, sh=sh, ua=ua: {sh: 0.5, ua: 0.5}, seg=20, rings=12, scale=(1, 1, 1.1),
         disp=lambda d: 0.1 * math.sin(8 * math.atan2(d.y, d.x)) * (1 - abs(d.z)))       # the puffed, slashed shoulder
    _fa = len(faces)
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((0.05, 0.058), (0.35, 0.056), (0.7, 0.049), (1.05, 0.045))], along(a, b, ua, la, 0.85), n=18, cap0=False,
         disp=lambda i, k, p, c: (p - c).normalized() * 0.004 * math.sin(k * 2.1 + i))
    a2, b2 = head_of(la), tail_of(la)
    loft([(a2.lerp(b2, u), r, r * 0.95) for u, r in ((-0.04, 0.045), (0.25, 0.046), (0.6, 0.039), (0.9, 0.034), (1.0, 0.042))], along(a2, b2, la, ha, 0.9), n=18, cap0=False)
    for fi in range(_fa, len(faces)):
        fmat[fi] = EYES if side == "R" else INK      # (parti-coloured: each sleeve the other leg's colour)
    blob(b, 0.045, lambda p, s, ua=ua, la=la: {ua: 0.5, la: 0.5}, seg=14, rings=10, scale=(0.95, 0.95, 1.2))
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
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((-0.05, 0.085), (0.3, 0.078), (0.7, 0.064), (1.05, 0.056))], along(a, b, ul, ll, 0.85), n=18, cap0=False)
    blob(b + V(0, -0.012, 0), 0.056, lambda p, s, ul=ul, ll=ll: {ul: 0.5, ll: 0.5}, seg=14, rings=10, scale=(0.95, 0.9, 1.15))
    a, b = head_of(ll), tail_of(ll)
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((-0.04, 0.055), (0.25, 0.058), (0.6, 0.045), (1.0, 0.038))], along(a, b, ll, ft, 0.92), n=18)
    for fi in range(_fl, len(faces)):
        fmat[fi] = EYES if side == "L" else INK
    f0 = tail_of(ll)
    # the shoe: slender, its toe drawn out long and curling up over itself, a bell on the curl
    toe = [f0 + V(0, 0.04, -0.03), f0 + V(0, -0.05, -0.05), f0 + V(0, -0.15, -0.055), f0 + V(0, -0.25, -0.045), f0 + V(0, -0.32, -0.01),
           f0 + V(0, -0.34, 0.04), f0 + V(0, -0.31, 0.07)]
    rr = [0.045, 0.045, 0.036, 0.026, 0.016, 0.01, 0.006]
    loft([(q, r, r * 0.8) for q, r in zip(toe, rr)], lambda p, s, ll=ll, ft=ft: {ll: 0.5, ft: 0.5} if s < 0.15 else {ft: 1.0}, n=14)
    blob(toe[-1] + V(0, 0, 0.018), 0.018, W(ft), seg=10, rings=8)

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

MATS = (("JesterInk", (0.07, 0.07, 0.08, 1)), ("JesterCrimson", (0.9, 0.02, 0.04, 1)))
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
apply_mods(body, thick=0.01, smooth=1, ratio=None)   # (no decimating: it tore the diamonds' edges)
mod = body.modifiers.new("Armature", 'ARMATURE')
mod.object = rig


def reset():
    verts.clear(); faces.clear(); fmat.clear(); vweights.clear()


NOW = lambda p, s: {}

# the diamonds and the parti-colour belong to the cloth: crimson faces kept as built (fmat), the body mesh done
# ---------------------------------------------------------------- the marotte: origin at the grip, its length up +z; a little grinning head in a cap
reset()
loft([(V(0, 0, z), r, r) for z, r in ((-0.06, 0.016), (0.0, 0.015), (0.4, 0.013), (0.52, 0.016))], NOW, n=12)
tube_loop([V(0.018 * math.cos(2 * math.pi * q / 14), 0.018 * math.sin(2 * math.pi * q / 14), 0.05) for q in range(14)], 0.004, NOW, n=6)
MH = V(0, 0, 0.6)
blob(MH, 0.055, NOW, seg=20, rings=14, scale=(0.9, 0.95, 1.1), disp=lambda d: -0.25 * g2(d.z + 0.3 - 0.3 * d.x * d.x, 0.08) * max(0.0, -d.y))   # its grin
for sx in (1, -1):
    blob(MH + V(0.02 * sx, -0.045, 0.015), 0.008, NOW, mat=EYES, seg=8, rings=6)
for n, sx in enumerate((1, 0, -1)):    # its own little three-pointed cap
    pts = [MH + V(0.02 * sx, 0, 0.04)] + [MH + V(sx * 0.03 * k, (0.03 * k if sx == 0 else 0), 0.06 + 0.02 * k - 0.012 * k * k) for k in range(1, 4)]
    loft([(q, r, r) for q, r in zip(pts, (0.025, 0.018, 0.011, 0.005))], NOW, mat=EYES if n != 1 else INK, n=10)
    blob(pts[-1], 0.008, NOW, seg=8, rings=6)
loft([(MH + V(0, 0, -0.06), 0.035, 0.035), (MH + V(0, 0, -0.04), 0.06, 0.06), (MH + V(0, 0, -0.03), 0.02, 0.02)], NOW, mat=EYES, n=20)   # its ruff
marotte = make_mesh("Marotte")
apply_mods(marotte, smooth=1)

# ---------------------------------------------------------------- the throwing knife: origin at the grip, the blade up +z, edge crimson
reset()
loft([(V(0, 0, z), r, r * 0.7) for z, r in ((-0.09, 0.012), (-0.08, 0.016), (0.0, 0.014), (0.01, 0.03), (0.02, 0.012))], NOW, n=10)   # the grip and guard
loft([(V(0, 0, z), w, 0.004) for z, w in ((0.02, 0.022), (0.12, 0.02), (0.2, 0.014), (0.26, 0.002))], NOW, n=8)                     # the blade
loft([(V(0.019 - 0.008 * u, 0, 0.03 + 0.22 * u), 0.003, 0.004) for u in (0.0, 0.5, 1.0)], NOW, mat=EYES, n=6)                    # its crimson edge
knife = make_mesh("Knife")
apply_mods(knife, smooth=1)

# rest: the marotte in the left fist before him, a knife in the right
marotte.location = (tail_of("Hand.L") + V(0.0, -0.02, 0.0)) * SCALE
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
