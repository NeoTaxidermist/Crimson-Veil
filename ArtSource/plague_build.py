# Builds the Plague Doctor (PlagueDoctor.blend -> Assets/_CrimsonVeil/Art/Enemy/PlagueDoctor.fbx), the second boss
# (2026-11-29, the user: "Udělej morového doktora"): a tall, thin, stooping figure some 2.5 m to the top of his hat - a
# long waxed greatcoat to the ankles, torn at the hem, a short cape over the shoulders and a high collar; the leather
# mask with its long curved beak, round crimson glass eyes in brass rims, straps round the head; a wide-brimmed hat with
# a crimson band; long thin gloved fingers; a belt hung with vials of crimson and pouches; trousers into tall boots.
# Apart from the body, as objects the game places in his fists itself (as the Butcher's cleaver): his cane ("Cane",
# a crow's skull for its knob) and a censer on a short chain ("Censer", a cage with an ember in it, for his miasma).
#   exec(open(r"C:\Dev\CrimsonVeil\ArtSource\plague_build.py", encoding="utf-8").read())
# Built at a man's size and scaled by SCALE when the meshes and bones are made. Blender space: Z up, he faces -Y, his left
# is +X. Bones: the hero's names (Hips, Spine, Chest, Neck, Head, Shoulder/UpperArm/LowerArm/Hand.<side>,
# Finger.<side>.<i>.<k>, Thumb.<side>.<k>, UpperLeg/LowerLeg/Foot.<side>), the coat's hem on Tatter.<n>.<k> (0/1 front
# left/right, 2/3 back left/right).
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\sculpt_kit.py", encoding="utf-8").read())

SCALE = globals().get("SCALE", 1.3)
GLOW = 2   # (v0.124: his glass eyes, the skull's stones and the censer's ember glow; crimson cloth and vials are painted)

# ---------------------------------------------------------------- the skeleton: thin, long-limbed, stooping
BONES = []


def bone(name, head, tail, parent):
    BONES.append((name, V(*head), V(*tail), parent))


bone("Hips", (0, 0.02, 1.0), (0, 0.01, 1.22), None)
bone("Spine", (0, 0.01, 1.22), (0, -0.01, 1.46), "Hips")
bone("Chest", (0, -0.01, 1.46), (0, -0.04, 1.7), "Spine")
bone("Neck", (0, -0.04, 1.7), (0, -0.065, 1.8), "Chest")      # (v0.126: upright - the user: "krk a hlavu moc vepředu")
bone("Head", (0, -0.065, 1.8), (0, -0.075, 2.02), "Neck")
for side, sx in (("L", 1.0), ("R", -1.0)):
    bone("Shoulder." + side, (0.06 * sx, -0.05, 1.68), (0.21 * sx, -0.04, 1.67), "Chest")
# (v0.124: both arms hang alike at rest - the game poses whichever arm is on the camera's side with the same angles,
# and an arm bent at rest looked different with each way he faced)
bone("UpperArm.L", (0.21, -0.04, 1.67), (0.25, -0.05, 1.36), "Shoulder.L")
bone("LowerArm.L", (0.25, -0.05, 1.36), (0.26, -0.1, 1.06), "UpperArm.L")
bone("Hand.L", (0.26, -0.1, 1.06), (0.26, -0.13, 0.93), "LowerArm.L")
bone("UpperArm.R", (-0.21, -0.04, 1.67), (-0.25, -0.05, 1.36), "Shoulder.R")
bone("LowerArm.R", (-0.25, -0.05, 1.36), (-0.26, -0.1, 1.06), "UpperArm.R")
bone("Hand.R", (-0.26, -0.1, 1.06), (-0.26, -0.13, 0.93), "LowerArm.R")
for side, sx in (("L", 1.0), ("R", -1.0)):
    bone("UpperLeg." + side, (0.1 * sx, 0.02, 0.98), (0.11 * sx, 0.0, 0.54), "Hips")
    bone("LowerLeg." + side, (0.11 * sx, 0.0, 0.54), (0.11 * sx, 0.03, 0.1), "UpperLeg." + side)
    bone("Foot." + side, (0.11 * sx, 0.03, 0.1), (0.11 * sx, -0.16, 0.03), "LowerLeg." + side)
B = {n: (h, t) for n, h, t, p in BONES}


def head_of(n):
    return B[n][0]


def tail_of(n):
    return B[n][1]


def body_w(p, s):
    z = p.z
    if z > 1.6 and abs(p.x) > 0.1:
        sb = "Shoulder.L" if p.x > 0 else "Shoulder.R"
        t = min(1.0, (abs(p.x) - 0.1) / 0.1)
        return {"Chest": 1 - 0.7 * t, sb: 0.7 * t}
    if z > 1.5:
        return {"Chest": 1.0}
    if z > 1.3:
        t = (z - 1.3) / 0.2
        return {"Spine": 1 - t, "Chest": t}
    if z > 1.08:
        t = (z - 1.08) / 0.22
        return {"Hips": 1 - t, "Spine": t}
    return {"Hips": 1.0}


# ---------------------------------------------------------------- the greatcoat: shoulders to the ankles, flaring, torn
COAT_KEYS = [(1.72, 0.1, 0.09, -0.05), (1.7, 0.2, 0.14, -0.035), (1.65, 0.25, 0.17, -0.025), (1.55, 0.235, 0.17, -0.025),
             (1.4, 0.215, 0.15, -0.03), (1.22, 0.2, 0.14, -0.01), (1.08, 0.21, 0.15, 0.0), (0.95, 0.24, 0.17, 0.0),
             (0.7, 0.29, 0.21, 0.01), (0.45, 0.33, 0.25, 0.02), (0.22, 0.37, 0.28, 0.03), (0.1, 0.39, 0.3, 0.03)]
HEM_TOP = 0.95
_cf = folds(11, 0.03, 0.98, 0.25, 7.0)
TAT_ANG = (math.radians(55), math.radians(125), math.radians(235), math.radians(305))   # (front left, front right, back left, back right)


def coat_at(z, th, lift=0.0):
    """A point on the coat's surface at height z, angle th (0 = his left, pi/2 = the front)."""
    rows = COAT_KEYS
    for a, b in zip(rows, rows[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0])
            rx, ry, cy = (a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t, a[3] + (b[3] - a[3]) * t)
            return V(math.cos(th) * (rx + lift), cy - math.sin(th) * (ry + lift), z)
    return V(0, 0, z)


def coat_w(p, s):
    if p.z > HEM_TOP:
        return body_w(p, s)
    th = math.atan2(-(p.y - 0.0), p.x) % (2 * math.pi)
    order = sorted(TAT_ANG)
    ids = [TAT_ANG.index(a) for a in order]
    # the two chains either side of this angle, weighted by how near each is
    for j in range(4):
        a0, a1 = order[j], order[(j + 1) % 4] + (2 * math.pi if j == 3 else 0.0)
        tt = th if th >= a0 else th + 2 * math.pi
        if a0 <= tt <= a1:
            u = (tt - a0) / (a1 - a0)
            c0, c1 = ids[j], ids[(j + 1) % 4]
            break
    u = u * u * (3 - 2 * u)
    depth = (HEM_TOP - p.z)
    k = min(3, max(0, int(depth / 0.2)))
    f = max(0.0, min(1.0, depth / 0.25)) * 0.75
    w = {"Hips": 1.0 - f}
    w["Tatter.%d.%d" % (c0, k)] = w.get("Tatter.%d.%d" % (c0, k), 0.0) + f * (1 - u)
    w["Tatter.%d.%d" % (c1, k)] = w.get("Tatter.%d.%d" % (c1, k), 0.0) + f * u
    # the front panels carried a little by the thighs: the coat parts round the stride, not through it
    front = max(0.0, math.sin(th)) ** 2 * min(1.0, depth / 0.5) * 0.3
    if front > 0.0:
        leg = "UpperLeg.L" if p.x > 0 else "UpperLeg.R"
        for key in list(w):
            w[key] *= (1.0 - front)
        w[leg] = front
    return w


_CROWS = dense(COAT_KEYS, 4)


def _crow(z):
    for a, b in zip(_CROWS, _CROWS[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0]) if a[0] != b[0] else 0.0
            return tuple(a[q] + (b[q] - a[q]) * t for q in range(4))
    return _CROWS[0] if z > _CROWS[0][0] else _CROWS[-1]


def slit_half(z):
    return 0.1 + (0.92 - z) * 0.35


def coat_surf(z, th, lift=0.0):
    """(v0.136) A point on the coat as it is made: its smoothed rows and its folds (coat_at leaves the folds out, and
    what was laid on it with coat_at floated off it or sank into it)."""
    zz, rx, ry, cy = _crow(z)
    q = V(0, cy, z) + V(math.cos(th) * rx, -math.sin(th) * ry, 0)
    o = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
    return q + _coat_disp(z, th, q, o) + o * lift


def coat_disp(z, th, p, out):
    # (v0.136) the slit's edge: the ring's points in it are drawn onto its line, so the cloth ends in a smooth edge
    # (before it ended in steps, face by face, and the hem laid along the true line showed gaps)
    if z < 0.92:
        half = slit_half(z)
        dth = th - math.pi / 2
        if abs(dth) < half + math.radians(5.5):
            tb = math.pi / 2 + (half if dth >= 0 else -half)
            if abs(dth) < half or abs(dth) - half < math.radians(2.5):
                return coat_surf(z, tb) - p + out * 0.0
    return _coat_disp(z, th, p, out)


def _coat_disp(z, th, p, out):
    d = _cf(z, th, p, out) + out * 0.003 * noise.noise(Vector((th * 7.0, z * 6.0, 2.2)))
    d = d + out * 0.002 * noise.noise(Vector((th * 25.0, z * 22.0, 5.1)))                      # waxed, cracked
    d = d - out * 0.008 * g2(math.cos(th), 0.05) * max(0.0, math.sin(th)) * (1.0 if 0.95 < z < 1.6 else 0.0)   # the buttoned front
    d = d + out * 0.007 * g2(z - 1.1, 0.07) * math.sin(z * 110.0 + 2.0 * noise.noise(Vector((th * 2.0, z, 3.3))))   # gathered under the belt
    d = d + out * 0.01 * g2(z - 1.6, 0.08) * (g2(th - (math.pi / 2 + 0.55), 0.35) + g2(th - (math.pi / 2 - 0.55), 0.35))   # the chest under it
    d = d + out * 0.012 * g2(z - 1.58, 0.1) * (g2(th - (3 * math.pi / 2 + 0.5), 0.35) + g2(th - (3 * math.pi / 2 - 0.5), 0.35))   # shoulder blades (he stoops)
    d = d - out * 0.006 * g2(th - 3 * math.pi / 2, 0.03) * (1.0 if z < 0.9 else 0.0)                          # the back vent's seam
    if z < 0.105:   # the hem torn in tongues of differing length
        d = d + V(0, 0, -0.09 * (0.5 + 0.5 * noise.noise(Vector((th * 5.0, 1.3, 0.0)))) * (0.4 + 0.6 * abs(math.sin(th * 7.0))))
    return d


def coat_keep(z, th):
    # open at the front below the belt, the slit widening down to show the legs and boots
    if z < 0.92:
        if abs(th - math.pi / 2) < slit_half(z):
            return False
    return True


ring_loft(dense(COAT_KEYS, 4), coat_w, n=72, disp=coat_disp, closed_top=True, keep=coat_keep)
# its open edges thickened, so the slit reads as cloth with a hem, not a hole
for sgn in (1, -1):
    pts = []
    for i in range(12):
        z = 0.92 - (0.92 - 0.12) * i / 11
        pts.append((coat_surf(z, math.pi / 2 + sgn * slit_half(z), 0.002), 0.008, 0.008))
    loft(pts, lambda p, s: coat_w(p, s), n=6)

for i in range(8):    # a row of buttons down the front, to the belt
    blob(coat_surf(1.56 - 0.065 * i, math.pi / 2 + 0.04, 0.004), 0.011, lambda p, s: body_w(p, s), seg=10, rings=8, scale=(1, 0.6, 1))
for th in (0.15, math.pi - 0.15):    # the side seams, stitched
    loft([(coat_surf(z, th, 0.001), 0.004, 0.004) for z in [1.6 - 0.12 * k for k in range(13)]], lambda p, s: coat_w(p, s), n=6)

# ---------------------------------------------------------------- the short cape over the shoulders, ragged
CAPE_KEYS = [(1.76, 0.12, 0.1, -0.06), (1.72, 0.22, 0.17, -0.045), (1.67, 0.29, 0.22, -0.04), (1.58, 0.33, 0.245, -0.03),
             (1.48, 0.355, 0.25, -0.035), (1.42, 0.37, 0.26, -0.03)]


def cape_disp(z, th, p, out):
    d = out * 0.012 * math.sin(11 * th + 1.3) * max(0.0, (1.66 - z) / 0.24)
    if z < 1.425:
        d = d + V(0, 0, -0.05 * (0.5 + 0.5 * noise.noise(Vector((th * 6.0, 4.1, 0.0)))))
    return d


ring_loft(dense(CAPE_KEYS, 3), body_w, n=72, disp=cape_disp)
# the high collar, standing up round the mask's chin
loft([(V(0, -0.05, 1.7), 0.12, 0.11), (V(0, -0.06, 1.77), 0.115, 0.11), (V(0, -0.07, 1.83), 0.125, 0.12)],
     lambda p, s: {"Chest": 0.5, "Neck": 0.5}, n=36, cap0=False, cap1=False)

# ---------------------------------------------------------------- the belt, the vials and the pouches
tube_loop([coat_at(1.1, 2 * math.pi * k / 60, 0.006) for k in range(60)], 0.016, lambda p, s: {"Hips": 0.5, "Spine": 0.5}, n=8)
blob(coat_at(1.1, math.pi / 2, 0.02), 0.03, W("Hips"), seg=14, rings=10, scale=(1.2, 0.5, 1.0))   # the buckle
for k, th in enumerate((1.05, 1.25, 1.45, 1.95, 2.15)):        # vials of crimson in leather loops
    c = coat_at(1.04, th, 0.03)
    blob(c + V(0, 0, -0.035), 0.015, W("Hips"), mat=EYES, seg=12, rings=10, scale=(1, 1, 2.6))
    loft([(c + V(0, 0, 0.012), 0.012, 0.012), (c + V(0, 0, 0.035), 0.01, 0.01)], W("Hips"), n=8)     # the cork
    tube_loop([c + V(0.02 * math.cos(2 * math.pi * q / 12), 0.02 * math.sin(2 * math.pi * q / 12), -0.02) for q in range(12)],
              0.005, W("Hips"), n=6)
for th in (3.6, 5.6):    # pouches on the hips behind
    c = coat_at(1.0, th, 0.04)
    blob(c, 0.055, W("Hips"), seg=16, rings=12, scale=(1.05, 0.5, 1.2),
         disp=lambda d: 0.25 * max(abs(d.x), abs(d.z)) ** 4 - 0.06 + 0.04 * noise.noise(Vector((d.x * 3, d.y * 3, d.z * 3))))   # squarish leather
    loft([(c + V(-0.05, -0.03, 0.05), 0.004, 0.004), (c + V(0.05, -0.03, 0.05), 0.004, 0.004)], W("Hips"), n=6)               # its flap's edge

# ---------------------------------------------------------------- the bones the hem hangs on
TAT = []
for ang in TAT_ANG:
    TAT.append([coat_at(HEM_TOP - 0.2 * k, ang, -0.01) for k in range(5)])
for n, pts in enumerate(TAT):
    parent = "Hips"
    for k in range(4):
        bone("Tatter.%d.%d" % (n, k), tuple(pts[k]), tuple(pts[k + 1]), parent)
        parent = "Tatter.%d.%d" % (n, k)

# ---------------------------------------------------------------- the head: the beaked mask, the glass eyes, the hat
HC = V(0, -0.08, 1.91)
HR = (0.1, 0.115, 0.125)


def mask(d):
    fwd = max(0.0, -d.y)
    f = 0.015 * noise.noise(Vector((d.x * 6, d.y * 6, d.z * 6)))                 # stiff leather, a little dented
    f += 0.05 * g2(d.z + 0.2, 0.25) * fwd                                          # the brow over the eyes
    f -= 0.06 * g2(d.z + 0.85, 0.15)                                               # tucked under the collar
    return f


blob(HC, 1.0, W("Head"), seg=40, rings=30, scale=HR, disp=mask)
# the beak: from the face forward and curving down, a seam down its top, stitched
BEAK = [HC + V(0, -0.08, -0.02), HC + V(0, -0.15, -0.035), HC + V(0, -0.22, -0.06), HC + V(0, -0.29, -0.095),
        HC + V(0, -0.35, -0.14), HC + V(0, -0.395, -0.19), HC + V(0, -0.42, -0.24)]
_br = [0.072, 0.06, 0.048, 0.036, 0.024, 0.013, 0.004]
loft([(q, r, r * 1.15) for q, r in zip(BEAK, _br)], W("Head"), n=20,
     disp=lambda i, k, p, c: (p - c).normalized() * 0.004 * noise.noise(Vector((p.x * 20, p.y * 20, p.z * 20))))
for i in range(1, 6):    # its stitched seam
    c = BEAK[i] + V(0, 0, _br[i] * 1.12)
    loft([(c + V(0.008, 0, 0), 0.0025, 0.0025), (c + V(-0.008, 0, 0), 0.0025, 0.0025)], W("Head"), n=6)
loft([(q + V(0, 0, r * 1.1), 0.003, 0.003) for q, r in zip(BEAK[:6], _br[:6])], W("Head"), n=6)
for sx in (1, -1):    # the beak's breathing holes, near its root
    c = BEAK[1] + V(0.03 * sx, -0.012, 0.012)
    tube_loop([c + V(0.0, 0.007 * math.cos(2 * math.pi * q / 10), 0.004 * math.sin(2 * math.pi * q / 10)) + V(0.003 * sx, 0, 0) for q in range(10)], 0.002, W("Head"), n=5, normal=V(1, 0, 0))
_seam = [HC + V(0.0, 0.12 * math.sin(a) - 0.0, 0.126 * math.cos(a)) for a in [-0.35 + 2.1 * k / 20 for k in range(21)]]
loft([(q, 0.004, 0.004) for q in _seam], W("Head"), n=6)                 # the leather's seam over the crown, back to the strap
for k in range(1, 20, 2):
    q = _seam[k]
    blob(q + V(0, 0, 0.002), 0.004, W("Head"), seg=6, rings=4, scale=(2.2, 0.6, 0.6))   # its cross-stitches
# the round glass eyes, crimson, in thick brass rims standing out of the leather
for sx in (1, -1):
    e = HC + V(0.072 * sx, -0.072, 0.03)
    dirn = V(0.8 * sx, -0.62, 0.08).normalized()
    blob(e + dirn * 0.012, 0.032, W("Head"), mat=GLOW, seg=24, rings=14, scale=(1.0, 0.45, 1.0))
    u, v = frame(dirn)
    tube_loop([e + dirn * 0.014 + (u * math.cos(2 * math.pi * q / 24) + v * math.sin(2 * math.pi * q / 24)) * 0.036 for q in range(24)],
              0.008, W("Head"), n=8, normal=dirn)
# (v0.136) the straps: flat leather from each glass back under the hood's edge (the round wire strap showed as a loop
# of wire in the face's opening and its buckle poked through the hood)
for sx in (1, -1):
    e = HC + V(0.072 * sx, -0.072, 0.03)
    dirn = V(0.8 * sx, -0.62, 0.08).normalized()
    st = e + dirn * 0.01 + V(0.03 * sx, 0.012, 0.0)
    pts = [st]
    for k in range(1, 6):
        a = math.atan2(-(st.y - HC.y), st.x / 1.0) - sx * 0.12 * k
        pts.append(V(math.cos(a) * 0.108, HC.y - math.sin(a) * 0.124, st.z - 0.004 * k))
    loft([(q, 0.011, 0.0035) for q in pts], W("Head"), n=6)
# the hood: waxed cloth round the head and neck, open where the mask's eyes and beak come out, folds falling to the cape
# (v0.136, close-ups for the cutscenes) the skull's round under the cloth - widest at the temples, drawn in under the
# back of the head - and below it the cloth spreading as a cowl into the collar; before the rows kept one width from
# the hat to the collar and the hood stood as a stovepipe
HOOD_ROWS = [(HC.z + 0.105, 0.078, 0.088, HC.y + 0.02), (HC.z + 0.08, 0.106, 0.12, HC.y + 0.014), (HC.z + 0.03, 0.116, 0.133, HC.y + 0.01),
             (HC.z - 0.02, 0.115, 0.134, HC.y + 0.012), (HC.z - 0.07, 0.106, 0.124, HC.y + 0.006), (HC.z - 0.11, 0.1, 0.112, HC.y + 0.0),
             (HC.z - 0.145, 0.112, 0.118, HC.y + 0.012), (1.79, 0.128, 0.122, -0.062)]   # (ending inside the high collar)


FACE_Z, FACE_TH, FACE_HZ = HC.z - 0.02, 1.12, 0.095


FACE_LOW = 0.072     # (v0.136) below the glasses the opening narrows round the beak's root: wide and deep, it showed the
                     # dark inside of the hood under the beak


def face_half(z):
    """The face opening's half-width (in th) at height z, 0 outside it."""
    if z >= FACE_Z:
        t = (z - FACE_Z) / FACE_HZ
        return FACE_TH * math.sqrt(max(0.0, 1 - t * t))
    t = (FACE_Z - z) / FACE_LOW
    return FACE_TH * math.sqrt(max(0.0, 1 - t * t)) * (1 - 0.45 * min(1.0, t))


def hood_keep(z, th):
    # the face open: the eyes and the beak's root show
    return abs(th - math.pi / 2) >= face_half(z)


def hood_w(p, s):
    return {"Head": 1.0} if p.z > HC.z - 0.12 else {"Neck": 0.6, "Head": 0.4} if p.z > 1.79 else {"Chest": 0.6, "Neck": 0.4}


def hood_disp(z, th, p, out):
    below = max(0.0, (HC.z - 0.04 - z) / 0.14)
    d = out * 0.008 * math.sin(th * 7 + z * 9 + 1.5 * noise.noise(Vector((th, z * 4, 0.7)))) * min(1.0, below)   # the cowl's folds
    d = d + out * 0.004 * noise.noise(Vector((th * 3, z * 12, 1.9)))                                           # cloth over the skull
    d = d + out * 0.006 * g2(th - 3 * math.pi / 2, 0.25) * g2(z - (HC.z - 0.03), 0.05)                         # the back of the skull
    d = d - out * 0.006 * g2(th - 3 * math.pi / 2, 0.06) * min(1.0, below * 1.5)                               # the seam down the back
    return d


ring_loft(dense(HOOD_ROWS, 3), hood_w, n=64, closed_top=True, keep=hood_keep, disp=hood_disp)
# the face opening's hemmed edge
_HROWS = dense(HOOD_ROWS, 3)


def hood_at(z, th, lift=0.0):
    for a, b in zip(_HROWS, _HROWS[1:]):
        if b[0] <= z <= a[0]:
            t = (a[0] - z) / (a[0] - b[0]) if a[0] != b[0] else 0.0
            zz, rx, ry, cy = tuple(a[q] + (b[q] - a[q]) * t for q in range(4))
            q = V(0, cy, z) + V(math.cos(th) * rx, -math.sin(th) * ry, 0)
            o = V(math.cos(th) / rx, -math.sin(th) / ry, 0).normalized()
            return q + hood_disp(z, th, q, o) + o * lift
    return HC


_he = []
for k in range(40):
    ph = 2 * math.pi * k / 40
    if math.sin(ph) >= 0:
        th, z = math.pi / 2 + FACE_TH * math.cos(ph), FACE_Z + FACE_HZ * math.sin(ph)
    else:
        tt = -math.sin(ph)
        th, z = math.pi / 2 + FACE_TH * math.cos(ph) * (1 - 0.45 * tt), FACE_Z - FACE_LOW * tt
    _he.append(hood_at(z, th, 0.002))   # (v0.136: on the hood itself - at a fixed round it stood off it as a loop of wire)
_he.append(_he[0])
tube_loop(_he[:-1], 0.008, W("Head"), n=6, normal=V(0, -1, 0))

# the hat: a wide brim drooping at its edge, a tall crown, a crimson band
HAT = HC + V(0, 0.01, 0.1)


def brim(d):
    r = math.hypot(d.x, d.y)
    return 0.0


def brim_z(r, a):
    u = max(0.0, (r - 0.1) / 0.185)
    return -0.034 * u * u * (0.6 * abs(math.sin(a)) + 0.15) + 0.004 * noise.noise(Vector((math.cos(a) * 3, math.sin(a) * 3, 1.0)))


_brim = []
for ia in range(96):
    a = 2 * math.pi * ia / 96
    _brim.append([add_vert(HAT + V(math.cos(a) * r, math.sin(a) * r * 0.965, brim_z(r, a)), W("Head")(None, 0)) for r in [0.1 + 0.185 * j / 8 for j in range(9)]])
for ia in range(96):
    A, Bc = _brim[ia], _brim[(ia + 1) % 96]
    for j in range(8):
        faces.append((A[j + 1], Bc[j + 1], Bc[j], A[j])); fmat.append(INK)
# the brim's drooping rim
tube_loop([HAT + V(0.285 * math.cos(2 * math.pi * k / 96), 0.285 * 0.965 * math.sin(2 * math.pi * k / 96),
                   brim_z(0.285, 2 * math.pi * k / 96)) for k in range(96)], 0.008, W("Head"), n=8)
loft([(HAT + V(0, 0, z), r, r * 0.95) for z, r in ((0.0, 0.118), (0.06, 0.112), (0.13, 0.107), (0.17, 0.1), (0.19, 0.075), (0.195, 0.04))],
     W("Head"), n=48, disp=lambda i, k, p, c: (p - c).normalized() * 0.004 * noise.noise(Vector((p.x * 9, p.y * 9, p.z * 9)))
     - V(0, 0, 0.025) * (1.0 if i >= 4 else 0.0) * g2(((p - c).normalized()).x, 0.5))   # the crown pinched in down its middle
loft([(HAT + V(0, 0, 0.012), 0.121, 0.116), (HAT + V(0, 0, 0.045), 0.117, 0.112)], W("Head"), mat=EYES, n=48)   # the band
_bk = HAT + V(0.06, -0.105, 0.028)
tube_loop([_bk + V(0.016 * math.cos(2 * math.pi * q / 16), -0.004, 0.012 * math.sin(2 * math.pi * q / 16)) for q in range(16)], 0.003, W("Head"), n=5, normal=V(0, 1, 0))

# ---------------------------------------------------------------- arms: long and thin in wide-cuffed sleeves, gloved
HS = 1.05
for side, sx in (("L", 1.0), ("R", -1.0)):
    sh, ua, la, ha = "Shoulder." + side, "UpperArm." + side, "LowerArm." + side, "Hand." + side
    a, b = head_of(ua), tail_of(ua)
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((-0.05, 0.07), (0.25, 0.066), (0.55, 0.062), (0.85, 0.06), (1.0, 0.061), (1.14, 0.058))],
         along(a, b, ua, la, 0.85), n=20, cap0=False,
         disp=lambda i, k, p, c: (p - c).normalized() * (0.007 * math.sin(k * 1.9 + i * 2.3) + 0.003 * noise.noise(Vector((p.x * 15, p.y * 15, p.z * 15)))))   # the sleeve's creases
    # (v0.136) the sleeve bunched at the elbow by a few creases (a ball there showed under the cape like a shoulder joint)
    for kk in range(3):
        cc = a.lerp(b, 0.93 + 0.06 * kk)
        dd_ = (b - a).normalized()
        u_, v_ = frame(dd_)
        tube_loop([cc + (u_ * math.cos(2 * math.pi * q / 20) + v_ * math.sin(2 * math.pi * q / 20)) * (0.06 + 0.002 * math.sin(q * 1.7 + kk))
                   for q in range(20)], 0.006, lambda p, s, ua=ua, la=la: {ua: 0.5, la: 0.5}, n=5, normal=dd_)
    a, b = head_of(la), tail_of(la)
    # the sleeve widening to a deep turned-back cuff
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((-0.12, 0.057), (0.0, 0.058), (0.4, 0.06), (0.7, 0.07), (0.85, 0.085), (0.95, 0.09), (0.97, 0.06))],
         along(a, b, la, ha, 0.9), n=20, cap0=False)
    c = a.lerp(b, 0.86)
    dd = (b - a).normalized()
    u, v = frame(dd)
    tube_loop([c + (u * math.cos(2 * math.pi * q / 24) + v * math.sin(2 * math.pi * q / 24)) * 0.083 for q in range(24)], 0.009, W(la), n=6, normal=dd)
    # the gloved hand. (v0.136, close-ups) A wrist of its own coming out of the sleeve, the glove's gauntlet flaring
    # back into the cuff, a palm as broad as the four fingers, the thumb from the palm's side - before the wrist was a
    # thin rod between the sleeve and a cylinder of a gauntlet, the palm a slat and the thumb a spike from the wrist
    a, b = head_of(ha), tail_of(ha)
    d = (b - a).normalized()
    palm_in = V(-sx, 0, 0)
    spread = d.cross(palm_in).normalized()
    thick = palm_in
    def ell_loft(secs, weight, n=16):
        """Rings across the hand: secs [(centre, half-width along spread, half-thickness along palm_in)]."""
        rings = []
        for c, w, t in secs:
            rings.append([add_vert(c + spread * (math.cos(2 * math.pi * q / n) * w) + thick * (math.sin(2 * math.pi * q / n) * t), weight(c, 0))
                          for q in range(n)])
        for i in range(len(rings) - 1):
            A, B = rings[i], rings[i + 1]
            for q in range(n):
                faces.append((A[q], B[q], B[(q + 1) % n], A[(q + 1) % n])); fmat.append(INK)   # (facing out)
        for ring, flip in ((rings[0], True), (rings[-1], False)):
            cen = sum((verts[j] for j in ring), Vector()) / n
            ci = add_vert(cen, vweights[ring[0]])
            for q in range(n):
                faces.append((ci, ring[q], ring[(q + 1) % n]) if flip else (ci, ring[(q + 1) % n], ring[q])); fmat.append(INK)
    hw = lambda c, s_, ha=ha, la=la: {la: 0.6, ha: 0.4} if (c - a).dot(d) < 0.02 * HS else {ha: 1.0}
    # the wrist out of the sleeve, in the glove
    ell_loft([(a - d * 0.06 * HS, 0.026 * HS, 0.022 * HS), (a + d * 0.0, 0.025 * HS, 0.02 * HS), (a + d * 0.025 * HS, 0.027 * HS, 0.019 * HS)], hw, n=14)
    # the gauntlet: snug at the wrist, flaring back into the sleeve's cuff, its edge turned
    loft([(a + d * u2 * HS, r2, r2) for u2, r2 in ((0.03, 0.031), (-0.01, 0.036), (-0.05, 0.046), (-0.085, 0.056))],
         lambda c, s_, ha=ha, la=la: {la: 0.6, ha: 0.4}, n=18, cap0=False, cap1=False,
         disp=lambda i, k, p_, c: (p_ - c).normalized() * 0.002 * math.sin(k * 2.0 + i))
    # the palm: broad across the knuckles, flat, the heel of the hand rounder
    L = (b - a).length
    ell_loft([(a + d * (0.02 * HS), 0.028 * HS, 0.019 * HS), (a + d * (0.35 * L), 0.033 * HS, 0.017 * HS),
              (a + d * (0.75 * L), 0.036 * HS, 0.015 * HS), (b - d * 0.004, 0.035 * HS, 0.013 * HS)], W(ha), n=16)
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
                r0 = 0.0112 * HS * (1.0 - 0.1 * k) * (0.86 if i == 3 else 1.0)
                knuckle = 1.0 + 0.2 * g2(u2, 0.14) + (0.12 * g2(u2 - 1.0, 0.12) if k < 2 else 0.0)
                taper = (1.0 - 0.35 * u2 ** 2) if k == 2 else 1.0                  # the glove's fingertips, a little pointed
                r = r0 * knuckle * taper
                secs.append((pts[k].lerp(pts[k + 1], u2), r, r * 0.88))
                sw.append({ha: 0.5, "%s.%d" % (name, k): 0.5} if (k == 0 and u2 == 0.0) else {"%s.%d" % (name, k): 1.0})
        loft(secs, piecewise(sw), n=10)
    tb = a + d * (0.32 * L) + spread * (-0.022 * HS) + palm_in * 0.008 * HS     # (v0.136) from the palm's side, along it
    tdir = (d * 0.9 + spread * (-0.22) + palm_in * 0.25).normalized()
    t1 = tb + tdir * 0.042 * HS
    t2 = t1 + (tdir + palm_in * 0.5).normalized() * 0.036 * HS
    bone("Thumb.%s.0" % side, tuple(tb), tuple(t1), ha)
    bone("Thumb.%s.1" % side, tuple(t1), tuple(t2), "Thumb.%s.0" % side)
    loft([(tb - tdir * 0.012 * HS, 0.015 * HS, 0.015 * HS), (tb, 0.0135 * HS, 0.0135 * HS), (t1, 0.012 * HS, 0.012 * HS), (t1.lerp(t2, 0.6), 0.0105 * HS, 0.0105 * HS), (t2, 0.007 * HS, 0.007 * HS)],
         lambda p, s, side=side: {"Thumb.%s.0" % side: 1.0} if s < 0.5 else {"Thumb.%s.1" % side: 1.0}, n=10)

# ---------------------------------------------------------------- legs: thin trousers into tall buckled boots
for side, sx in (("L", 1.0), ("R", -1.0)):
    ul, ll, ft = "UpperLeg." + side, "LowerLeg." + side, "Foot." + side
    a, b = head_of(ul), tail_of(ul)
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((-0.05, 0.09), (0.3, 0.082), (0.7, 0.07), (1.05, 0.062))], along(a, b, ul, ll, 0.85), n=20, cap0=False)
    a, b = head_of(ll), tail_of(ll)
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((0.0, 0.062), (0.2, 0.058), (0.3, 0.056))], along(a, b, ll, ft, 0.95), n=18)
    # the boot from below the knee: a turned-down top, buckled straps
    loft([(a.lerp(b, u), r, r * 0.95) for u, r in ((0.12, 0.08), (0.2, 0.078), (0.28, 0.064), (0.6, 0.058), (0.9, 0.056), (1.05, 0.06))],
         along(a, b, ll, ft, 0.92), n=20)
    for u in (0.45, 0.7):
        c = a.lerp(b, u)
        tube_loop([c + V(0.062 * math.cos(2 * math.pi * q / 20), 0.06 * math.sin(2 * math.pi * q / 20), 0) for q in range(20)], 0.006, W(ll), n=6)
        blob(c + V(0.06 * sx, -0.02, 0), 0.012, W(ll), seg=8, rings=6, scale=(0.5, 1, 1))
    f0 = tail_of(ll)
    loft([(f0 + V(0, 0.04, -0.03), 0.055, 0.045), (f0 + V(0, -0.05, -0.05), 0.055, 0.045), (f0 + V(0, -0.14, -0.06), 0.045, 0.035),
          (f0 + V(0, -0.2, -0.06), 0.02, 0.02)], lambda p, s, ll=ll, ft=ft: {ll: 0.5, ft: 0.5} if s < 0.2 else {ft: 1.0}, n=16)
    loft([(f0 + V(0, 0.05, -0.085), 0.058, 0.012), (f0 + V(0, -0.19, -0.08), 0.03, 0.01)], W(ft), n=12)
    loft([(f0 + V(0, 0.04, -0.06), 0.035, 0.03), (f0 + V(0, 0.045, -0.09), 0.036, 0.03)], W(ft), n=12)              # the heel
    for k in range(3):    # creases at the ankle
        c = a.lerp(b, 0.82 + 0.04 * k)
        tube_loop([c + V(0.059 * math.cos(2 * math.pi * q / 20), 0.057 * math.sin(2 * math.pi * q / 20), 0.004 * math.sin(4 * math.pi * q / 20 + k)) for q in range(20)], 0.003, W(ll), n=5)

# ---------------------------------------------------------------- armature + body mesh (scaled to his size here)
arm = bpy.data.armatures.new("PlagueRig")
rig = bpy.data.objects.new("PlagueRig", arm)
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

MATS = (("PlagueInk", (0.07, 0.07, 0.08, 1)), ("PlagueCrimson", (0.6, 0.03, 0.04, 1)), ("PlagueEyes", (1.0, 0.05, 0.05, 1)))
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


body = make_mesh("PlagueDoctor")
groups = {}
for vi, w in enumerate(vweights):
    tot = sum(w.values())
    for bn, x in w.items():
        g = groups.get(bn) or body.vertex_groups.new(name=bn)
        groups[bn] = g
        g.add([vi], x / tot, 'REPLACE')
apply_mods(body, thick=0.008, smooth=globals().get("BODY_SMOOTH", 0), ratio=None)
mod = body.modifiers.new("Armature", 'ARMATURE')
mod.object = rig


def reset():
    verts.clear(); faces.clear(); fmat.clear(); vweights.clear()


NOW = lambda p, s: {}

# ---------------------------------------------------------------- the cane: origin at the grip, its length up +z; a crow's skull for its knob
reset()
loft([(V(0, 0, z), r, r) for z, r in ((-0.02, 0.016), (0.1, 0.015), (0.6, 0.014), (1.15, 0.013), (1.2, 0.016), (1.24, 0.012))], NOW, n=12,
     disp=lambda i, k, p, c: (p - c).normalized() * 0.0015 * noise.noise(Vector((p.x * 30, p.y * 30, p.z * 12))))   # knotted black wood
tube_loop([V(0.017 * math.cos(2 * math.pi * q / 14), 0.017 * math.sin(2 * math.pi * q / 14), 1.2) for q in range(14)], 0.004, NOW, n=6)   # the ferrule
SK = V(0, 0, -0.07)
blob(SK, 0.04, NOW, seg=18, rings=14, scale=(0.8, 1.0, 0.85), disp=lambda d: -0.15 * g2(d.y + 0.7, 0.3))     # the skull
loft([(SK + V(0, -0.035, -0.005), 0.016, 0.014), (SK + V(0, -0.07, -0.012), 0.01, 0.008), (SK + V(0, -0.1, -0.03), 0.002, 0.002)], NOW, n=10)   # its beak
for sx in (1, -1):
    blob(SK + V(0.022 * sx, -0.018, 0.008), 0.009, NOW, mat=GLOW, seg=8, rings=6)                     # crimson stones in its sockets
loft([(V(0, 0, -0.035), 0.014, 0.014), (V(0, 0, -0.01), 0.019, 0.019)], NOW, n=12)                     # the collar under it
cane = make_mesh("Cane")
apply_mods(cane, smooth=1)

# ---------------------------------------------------------------- the censer: origin at the top of its chain, hanging -z; a cage with an ember
reset()
for k in range(6):    # the chain
    c = V(0, 0, -0.03 - 0.04 * k)
    nm = V(1, 0, 0) if k % 2 == 0 else V(0, 1, 0)
    tube_loop([c + V(0, 0, 1) * 0.02 * math.sin(2 * math.pi * q / 12) + nm.cross(V(0, 0, 1)).normalized() * 0.011 * math.cos(2 * math.pi * q / 12) for q in range(12)],
              0.004, NOW, n=6, normal=nm)
CC = V(0, 0, -0.36)
for k in range(6):    # the cage's ribs, top to bottom
    a = 2 * math.pi * k / 6
    pts = [CC + V(0.075 * math.sin(math.pi * t) * math.cos(a), 0.075 * math.sin(math.pi * t) * math.sin(a), 0.085 * math.cos(math.pi * t)) for t in [i / 10.0 for i in range(11)]]
    loft([(q, 0.006, 0.006) for q in pts], NOW, n=6)
for zz, rr in ((0.04, 0.068), (-0.03, 0.07)):
    tube_loop([CC + V(rr * math.cos(2 * math.pi * q / 24), rr * math.sin(2 * math.pi * q / 24), zz) for q in range(24)], 0.006, NOW, n=6)
loft([(CC + V(0, 0, 0.09), 0.02, 0.02), (CC + V(0, 0, 0.11), 0.012, 0.012)], NOW, n=10)                 # the cap and ring
loft([(CC + V(0, 0, -0.09), 0.025, 0.025), (CC + V(0, 0, -0.11), 0.01, 0.01)], NOW, n=10)              # the foot
blob(CC, 0.048, NOW, mat=GLOW, seg=16, rings=12, disp=lambda d: 0.2 * noise.noise(Vector((d.x * 3, d.y * 3, d.z * 3))))   # the ember
censer = make_mesh("Censer")
apply_mods(censer, smooth=1)

# rest: the cane upright in the left fist before him, its ferrule on the ground; the censer hanging from the right fist
cane.location = (tail_of("Hand.L") + V(0.0, -0.02, 0.0)) * SCALE
cane.rotation_euler = (math.pi, 0, 0)     # (its length runs down from the fist to the ground, the skull above the fist)
censer.location = (tail_of("Hand.R") + V(0.0, -0.01, 0.0)) * SCALE

bpy.ops.wm.save_as_mainfile(filepath=ROOT + r"\ArtSource\PlagueDoctor.blend")
_parts = [cane, censer]
result = {"verts": len(body.data.vertices), "faces": len(body.data.polygons), "bones": len(BONES),
          "dims": [round(x, 3) for x in body.dimensions], "parts": {o.name: len(o.data.vertices) for o in _parts}}

if globals().get("EXPORT", True):
    sel = [rig, body] + _parts
    for o in bpy.context.scene.objects:
        o.select_set(o in sel)
    with bpy.context.temp_override(window=_win, screen=_win.screen, active_object=rig, selected_objects=sel):
        bpy.ops.export_scene.fbx(filepath=ROOT + r"\Assets\_CrimsonVeil\Art\Enemy\PlagueDoctor.fbx", use_selection=True,
                                 object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                                 secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                                 bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True)
