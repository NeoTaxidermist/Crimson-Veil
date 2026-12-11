# How red is the red of a generated item: the share of its skin that counts as crimson at several ratios of red to the
# stronger of green and blue, and the crimson islands (area, where) at chosen ratios.
# (v0.249.0, for ArtSource/ai_hazards.py's flags r<ratio>, f<floor> and b<x>,<y>,<z>,<radius>: the places are in shares
# of the item's box, as its blot flag takes them.)
# blender -b --python Tools/trellis/red_probe.py -- gravestone4 gravehand3 ...
import bpy, sys
import numpy as np
from mathutils import Matrix

ROOT = r"C:\Dev\CrimsonVeil"
items = sys.argv[sys.argv.index("--") + 1:]

for item in items:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=ROOT + "\\ArtSource\\ai\\" + item + "_v1.glb")
    src = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    bpy.context.view_layer.update()
    src.data.transform(src.matrix_world); src.matrix_world = Matrix.Identity(4)
    me = src.data
    mat = me.materials[0]
    bsdf = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    fed = bsdf.inputs["Base Color"].links[0].from_node if bsdf.inputs["Base Color"].links else None
    img = fed.image if fed is not None and fed.type == 'TEX_IMAGE' else \
        next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image is not None)
    W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    n = len(me.polygons)
    ls = np.empty(n, dtype=np.int64); me.polygons.foreach_get("loop_start", ls)
    lt = np.empty(n, dtype=np.int64); me.polygons.foreach_get("loop_total", lt)
    area = np.empty(n, dtype=np.float64); me.polygons.foreach_get("area", area)
    cen = np.empty(n * 3, dtype=np.float64); me.polygons.foreach_get("center", cen); cen = cen.reshape(-1, 3)
    uv = np.empty(len(me.loops) * 2, dtype=np.float64); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    u = np.add.reduceat(uv[:, 0], ls) / lt; v = np.add.reduceat(uv[:, 1], ls) / lt
    c = px[np.clip((v * H).astype(int), 0, H - 1), np.clip((u * W).astype(int), 0, W - 1), :3]
    r = c[:, 0]; gb = np.maximum(np.maximum(c[:, 1], c[:, 2]), 1e-6); ratio = r / gb
    co = np.array([v.co for v in me.vertices]); lo, hi = co.min(axis=0), co.max(axis=0)
    print("ITEM", item, "faces", n, "texture", W, "x", H, "mean colour %.2f %.2f %.2f" % tuple(c.mean(axis=0)))
    for k in (3.0, 2.5, 2.0, 1.7, 1.5, 1.35):
        for floor in (0.16, 0.10):
            m = (r > floor) & (ratio > k)
            print("   ratio %.2f floor %.2f: faces %6d  area share %.4f" % (k, floor, int(m.sum()), area[m].sum() / area.sum()))
    # islands of crimson faces
    le = np.empty(len(me.loops), dtype=np.int64); me.loops.foreach_get("edge_index", le)
    lf = np.repeat(np.arange(n), lt)
    order = np.argsort(le, kind="stable"); es = le[order]; fs = lf[order]
    same = es[1:] == es[:-1]
    pa, pb = fs[:-1][same], fs[1:][same]
    for k, floor in ((3.0, 0.16), (2.0, 0.16), (1.5, 0.10)):
        red = (r > floor) & (ratio > k)
        keep = red[pa] & red[pb]
        a0, b0 = pa[keep], pb[keep]
        lab = np.arange(n)
        while True:
            a = lab[a0]; b = lab[b0]
            diff = a != b
            if not diff.any(): break
            lo2, hi2 = np.minimum(a[diff], b[diff]), np.maximum(a[diff], b[diff])
            np.minimum.at(lab, hi2, lo2)
            while True:
                j = lab[lab]
                if np.array_equal(j, lab): break
                lab = j
        ids = np.unique(lab[red])
        isl = []
        for i in ids:
            m = red & (lab == i)
            w = area[m]
            p = (cen[m] * w[:, None]).sum(axis=0) / w.sum()
            q = (p - lo) / (hi - lo)
            isl.append((w.sum(), int(m.sum()), q, c[m].mean(axis=0)))
        isl.sort(key=lambda t: -t[0])
        tot = sum(t[0] for t in isl)
        print("   islands at ratio %.1f floor %.2f: %d, crimson area %.5f" % (k, floor, len(isl), tot))
        for t in isl[:14]:
            print("      area %.5f (%4.1f %%) faces %5d at x %.2f y %.2f z %.2f colour %.2f %.2f %.2f" %
                  (t[0], 100 * t[0] / max(tot, 1e-9), t[1], t[2][0], t[2][1], t[2][2], t[3][0], t[3][1], t[3][2]))
