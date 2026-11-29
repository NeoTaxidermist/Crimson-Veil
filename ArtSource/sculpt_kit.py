# Shared sculpting helpers for the bestiary build scripts (the wraith's method, see wraith_build.py / monk_build.py):
# lofts, ring lofts with openings, blobs with displacement, tube loops, folds, the skeleton list and the finishing
# pipeline (solidify, subdivide once, decimate). Exec it at the top of a build script:
#   exec(open(r"C:\Dev\CrimsonVeil\ArtSource\sculpt_kit.py", encoding="utf-8").read())
# Blender space: Z up, the creature faces -Y, its left is +X.
import math
import bpy
from mathutils import Vector, noise

ROOT = r"C:\Dev\CrimsonVeil"
DECIMATE_RATIO = globals().get("DECIMATE_RATIO", 0.4)
bpy.ops.wm.read_homefile(use_empty=True)
INK, EYES = 0, 1
verts, faces, fmat, vweights = [], [], [], []


def V(x, y, z):
    return Vector((x, y, z))


def add_vert(p, w):
    verts.append(Vector(p))
    vweights.append(w)
    return len(verts) - 1


def frame(t):
    ref = Vector((1, 0, 0)) if abs(t.x) < 0.9 else Vector((0, 0, 1))
    u = (ref - t * ref.dot(t)).normalized()
    return u, t.cross(u).normalized()


def loft(sections, weight, mat=INK, n=16, cap0=True, cap1=True, disp=None):
    """sections: [(centre, rx, ry)]; weight(p, s) -> {bone: w}; disp(i, k, p, c) -> offset of ring point k of section i."""
    rings, m = [], len(sections)
    for i, (c, rx, ry) in enumerate(sections):
        c = Vector(c)
        a, b = Vector(sections[max(i - 1, 0)][0]), Vector(sections[min(i + 1, m - 1)][0])
        t = (b - a).normalized()
        u, v = frame(t)
        ring = []
        for k in range(n):
            th = 2 * math.pi * k / n
            p = c + u * (rx * math.cos(th)) + v * (ry * math.sin(th))
            if disp is not None:
                p = p + disp(i, k, p, c)
            ring.append(add_vert(p, weight(p, i / max(m - 1, 1))))
        rings.append(ring)
    for i in range(m - 1):
        for k in range(n):
            faces.append((rings[i][k], rings[i][(k + 1) % n], rings[i + 1][(k + 1) % n], rings[i + 1][k])); fmat.append(mat)
    for ring, flip, cap in ((rings[0], True, cap0), (rings[-1], False, cap1)):
        if not cap:
            continue
        cen = sum((verts[j] for j in ring), Vector()) / n
        ci = add_vert(cen, vweights[ring[0]])
        for k in range(n):
            faces.append((ci, ring[(k + 1) % n], ring[k]) if flip else (ci, ring[k], ring[(k + 1) % n])); fmat.append(mat)
    return rings


def ring_loft(rows, weight, mat=INK, n=48, disp=None, arc=None, closed_top=False, cap_end=False, keep=None):
    """Horizontal rings round a leaning axis: rows [(z, rx, ry, cy)]. th: 0 = left (+x), pi/2 = the very front (-y).
    disp(z, th, p, out) -> offset. keep(z, th) -> False drops the face there (an opening)."""
    rings, angles = [], []
    span = arc if arc else (0.0, 2 * math.pi)
    cnt = n if not arc else n + 1
    for (z, rx, ry, cy) in rows:
        ring = []
        for k in range(cnt):
            th = span[0] + (span[1] - span[0]) * k / n
            if len(rings) == 0:
                angles.append(th)
            out = V(math.cos(th) * rx, -math.sin(th) * ry, 0)
            p = V(0, cy, z) + out
            o = V(math.cos(th) / max(rx, 1e-4), -math.sin(th) / max(ry, 1e-4), 0).normalized()
            if disp is not None:
                p = p + disp(z, th, p, o)
            ring.append(add_vert(p, weight(p, 0)))
        rings.append(ring)
    for i in range(len(rows) - 1):
        for k in range(n):
            k1 = (k + 1) % cnt if not arc else k + 1
            if keep is not None and not keep((rows[i][0] + rows[i + 1][0]) / 2, (angles[k] + angles[k1 % len(angles)]) / 2 if k1 < len(angles) else angles[k]):
                continue
            faces.append((rings[i][k], rings[i][k1], rings[i + 1][k1], rings[i + 1][k])); fmat.append(mat)
    if closed_top:
        ring = rings[0]
        cen = sum((verts[j] for j in ring), Vector()) / len(ring)
        ci = add_vert(cen, vweights[ring[0]])
        for k in range(n):
            faces.append((ci, ring[(k + 1) % n], ring[k])); fmat.append(mat)
    if cap_end:
        ring = rings[-1]
        cen = sum((verts[j] for j in ring), Vector()) / len(ring)
        ci = add_vert(cen, vweights[ring[0]])
        for k in range(n):
            faces.append((ci, ring[k], ring[(k + 1) % n])); fmat.append(mat)
    return rings


def dense(keys, steps):
    out = []
    for j in range(len(keys) - 1):
        for s in range(steps):
            u = s / steps
            u = u * u * (3 - 2 * u) * 0.5 + u * 0.5
            out.append(tuple(keys[j][q] + (keys[j + 1][q] - keys[j][q]) * u for q in range(4)))
    out.append(keys[-1])
    return out


def blob(c, r, weight, mat=INK, seg=12, rings=8, scale=(1, 1, 1), disp=None):
    """A sphere (scaled); disp(d) -> radial factor for its unit direction d (x lateral, y back, z up)."""
    c = Vector(c)

    def at(d):
        f = 1.0 + (disp(d) if disp else 0.0)
        return c + V(r * scale[0] * d.x, r * scale[1] * d.y, r * scale[2] * d.z) * f
    top = add_vert(at(V(0, 0, 1)), weight(c, 0))
    idx = []
    for i in range(1, rings):
        ph = math.pi * i / rings
        row = []
        for k in range(seg):
            th = 2 * math.pi * k / seg
            d = V(math.sin(ph) * math.cos(th), math.sin(ph) * math.sin(th), math.cos(ph))
            p = at(d)
            row.append(add_vert(p, weight(p, 0)))
        idx.append(row)
    bot = add_vert(at(V(0, 0, -1)), weight(c, 0))
    for k in range(seg):
        faces.append((top, idx[0][(k + 1) % seg], idx[0][k])); fmat.append(mat)
        faces.append((bot, idx[-1][k], idx[-1][(k + 1) % seg])); fmat.append(mat)
    for i in range(len(idx) - 1):
        for k in range(seg):
            faces.append((idx[i][k], idx[i][(k + 1) % seg], idx[i + 1][(k + 1) % seg], idx[i + 1][k])); fmat.append(mat)


def tube_loop(points, r, weight, mat=INK, n=10, normal=V(0, 0, 1)):
    m = len(points)
    rings = []
    for i, c in enumerate(points):
        t = (points[(i + 1) % m] - points[i - 1]).normalized()
        u = t.cross(normal).normalized()
        v = t.cross(u).normalized()
        rr = r(i) if callable(r) else r
        rings.append([add_vert(c + u * (rr * math.cos(2 * math.pi * k / n)) + v * (rr * math.sin(2 * math.pi * k / n)), weight(c, 0)) for k in range(n)])
    for i in range(m):
        a, b = rings[i], rings[(i + 1) % m]
        for k in range(n):
            faces.append((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k])); fmat.append(mat)


def W(b):
    return lambda p, s: {b: 1.0}


def g2(x, w):
    return math.exp(-(x / w) ** 2)


def along(a, b, bone_a, bone_b, from_=0.75):
    a, b = Vector(a), Vector(b)
    d = b - a

    def f(p, s):
        t = max(0.0, min(1.0, (p - a).dot(d) / d.length_squared))
        if t <= from_:
            return {bone_a: 1.0}
        k = (t - from_) / (1 - from_) * 0.5
        return {bone_a: 1 - k, bone_b: k}
    return f


def folds(n_folds, amp, z_top, z_full, seed):
    """Folds deepening downwards, each its own depth and a little off its place."""
    def f(z, th, p, out):
        g = max(0.0, min(1.0, (z_top - z) / max(1e-3, z_top - z_full)))
        depth = 0.55 + 0.9 * (0.5 + 0.5 * noise.noise(Vector((th * 3.0 + seed, z * 2.0, seed * 0.3))))
        shift = 0.8 * noise.noise(Vector((th * 1.1, seed + 3.1, z * 1.3)))
        return out * (amp * g * depth * math.sin(n_folds * th + shift))
    return f


def piecewise(sw):
    return lambda p, s, sw=sw: sw[min(len(sw) - 1, int(round(s * (len(sw) - 1))))]


# ---------------------------------------------------------------- anatomy helpers (v0.124, first in jester_build.py)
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

# ---------------------------------------------------------------- tubes on rotation-minimising frames, and hair (v0.132)
def rmf_tube(pts, radii, weight, mat=INK, n=8, flat=1.0, cap=True):
    """A tube along pts whose rings turn smoothly with the path (parallel transport: no twist where the path runs
    along an axis, unlike loft's frame()). radii per point; weight(t) -> {bone: w}; flat squashes one side (a lock)."""
    from mathutils import Quaternion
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
    rings = []
    for j in range(m):
        vv = tans[j].cross(us[j]).normalized()
        w = weight(j / max(1, m - 1))
        rings.append([add_vert(pts[j] + (us[j] * math.cos(2 * math.pi * k / n) * flat + vv * math.sin(2 * math.pi * k / n)) * radii[j], w)
                      for k in range(n)])
    for j in range(m - 1):
        for k in range(n):
            faces.append((rings[j][k], rings[j][(k + 1) % n], rings[j + 1][(k + 1) % n], rings[j + 1][k])); fmat.append(mat)
    if cap:
        tip = add_vert(pts[-1] + tans[-1] * radii[-1], weight(1.0))
        for k in range(n):
            faces.append((rings[-1][k], rings[-1][(k + 1) % n], tip)); fmat.append(mat)
    return rings


def hair_lock(start, direction, length, r0, weight, seed, gravity=0.35, curl=0.6, segs=10, mat=INK, flat=0.6, wave=0.0, flick=None, root=1.0, taper=0.85):
    """A lock of hair from start: setting off along direction, bending down under its weight and curling a little,
    tapering to a point."""
    d = Vector(direction).normalized()
    p = Vector(start)
    pts = [p.copy()]
    side = d.cross(V(0, 0, 1))
    side = side.normalized() if side.length > 1e-4 else V(1, 0, 0)
    for k in range(segs):
        u = (k + 1) / segs
        bend = V(0, 0, -gravity) + side * (curl * math.sin(u * 3.0 + seed) * 0.5) + V(0, 0, 0.0)
        d = (d + bend * (1.0 / segs) * 2.0 + V(noise.noise(Vector((seed, u * 3, 0.0))), noise.noise(Vector((u * 3, seed, 1.0))), 0) * 0.15).normalized()
        p = p + d * (length / segs)
        pts.append(p.copy())
    if wave > 0.0 or flick is not None:
        # (v0.133) a wave along the lock (across it, growing towards the end) and its end flicked out
        for j in range(1, len(pts)):
            u = j / segs
            pts[j] = pts[j] + side * (wave * math.sin(u * math.pi * 2.2 + seed) * u)
            if flick is not None:
                pts[j] = pts[j] + Vector(flick) * (max(0.0, u - 0.3) / 0.7) ** 2
    radii = [r0 * (root + (1.0 - root) * min(1.0, (j / segs) * 4)) * (1.0 - taper * (j / segs) ** 1.3) for j in range(segs + 1)]
    return rmf_tube(pts, radii, weight, mat=mat, n=6, flat=flat)
