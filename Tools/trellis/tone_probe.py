# How light is a fitted wave model's skin beside its concept: the mean brightness of the faces of each object of the
# boss's fitted file (by area, the crimson left out) and of its concept's crop (the background left out).
# (v0.249.0, for ArtSource/ai_hazards.py's flag t<brightness>: TRELLIS gave five gravestones of one grey in the
# concept skins from 0.13 to 0.21. The skin is read from Art/Enemy/<Name><Object>Albedo.png, the concept from
# Tools/trellis/work/<object, lower case>_front.png - crop_items.py makes those.)
# blender -b --python Tools/trellis/tone_probe.py -- Reaper Grave
import bpy, sys
import numpy as np

ROOT = r"C:\Dev\CrimsonVeil"
name, prefix = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.open_mainfile(filepath=ROOT + "\\ArtSource\\" + name + "AI.blend")
LUM = np.array([0.299, 0.587, 0.114])


def pixels(img):
    W, H = img.size
    return np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)


for o in sorted(bpy.data.objects, key=lambda o: o.name):
    if o.type != 'MESH' or not o.name.startswith(prefix): continue
    me = o.data
    img = None
    for m in me.materials:
        if m is None or not m.use_nodes: continue
        for n in m.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image is not None: img = n.image
        if img is not None: break
    if img is None:
        try: img = bpy.data.images.load(ROOT + "/Assets/_CrimsonVeil/Art/Enemy/" + name + o.name + "Albedo.png")
        except Exception as e:
            print("ITEM", o.name, "no texture", e); continue
    px = pixels(img); H, W = px.shape[:2]
    n = len(me.polygons)
    ls = np.empty(n, dtype=np.int64); me.polygons.foreach_get("loop_start", ls)
    lt = np.empty(n, dtype=np.int64); me.polygons.foreach_get("loop_total", lt)
    area = np.empty(n, dtype=np.float64); me.polygons.foreach_get("area", area)
    uv = np.empty(len(me.loops) * 2, dtype=np.float64); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    u = np.add.reduceat(uv[:, 0], ls) / lt; v = np.add.reduceat(uv[:, 1], ls) / lt
    c = px[np.clip((v * H).astype(int), 0, H - 1), np.clip((u * W).astype(int), 0, W - 1), :3]
    grey = c[:, 0] < 1.5 * np.maximum(np.maximum(c[:, 1], c[:, 2]), 1e-4)
    lum = c @ LUM
    w = area * grey
    mine = float((lum * w).sum() / w.sum())
    order = np.argsort(lum[grey]); cw = np.cumsum(area[grey][order]); cw /= cw[-1]
    q = [float(lum[grey][order][np.searchsorted(cw, t)]) for t in (0.1, 0.5, 0.9)]
    # its concept
    item = o.name.lower()
    try:
        ref = bpy.data.images.load(ROOT + "\\Tools\\trellis\\work\\" + item + "_front.png")
        rp = pixels(ref)
        if rp[..., 3].min() < 0.5: mask = rp[..., 3] > 0.5
        else:
            bg = rp[:6, :6, :3].reshape(-1, 3).mean(axis=0)
            mask = np.abs(rp[..., :3] - bg).max(axis=2) > 0.10
        rc = rp[..., :3][mask]
        rgrey = rc[:, 0] < 1.5 * np.maximum(np.maximum(rc[:, 1], rc[:, 2]), 1e-4)
        rl = rc[rgrey] @ LUM
        theirs = float(rl.mean()); rq = [float(x) for x in np.quantile(rl, (0.1, 0.5, 0.9))]
        print("ITEM %s skin mean %.3f (10/50/90 %%: %.2f %.2f %.2f)  concept mean %.3f (%.2f %.2f %.2f)  gain by mean %.2f by median %.2f"
              % (o.name, mine, q[0], q[1], q[2], theirs, rq[0], rq[1], rq[2], theirs / mine, rq[1] / max(q[1], 1e-4)))
    except Exception as e:
        print("ITEM %s skin mean %.3f (10/50/90 %%: %.2f %.2f %.2f)  concept ? %s" % (o.name, mine, q[0], q[1], q[2], e))
