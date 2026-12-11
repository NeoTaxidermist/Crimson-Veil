# Where is the foot of a fitted wave model that stands on the floor with something under it (a gravestone torn out
# with its earth and roots): a flat front view of each object of the boss's fitted file with a tick every 5 % of its
# height (a longer one every 10 %) and a red line at the share asked for, and how light, how brown and how broad it is
# by height. (v0.249.1, for ArtSource/ai_hazards.py's flag g<share>: the Reaper's gravestones stood on their earth, the
# stone's own foot in the air - the user: "Ty nahrobky levituji".)
# blender -b --python Tools/trellis/foot_probe.py -- Reaper Gravestone <folder for the views> [Gravestone1=0.22 ...]
import bpy, sys, os
import numpy as np

ROOT = r"C:\Dev\CrimsonVeil"
args = sys.argv[sys.argv.index("--") + 1:]
name, prefix, out = args[0], args[1], args[2]
asked = {a.split("=")[0]: float(a.split("=")[1]) for a in args[3:]}
bpy.ops.wm.open_mainfile(filepath=ROOT + "\\ArtSource\\" + name + "AI.blend")
S, M, N = 420.0, 40, 14   # (pixels a metre, the margin, samples along a triangle's edge)
bary = np.array([(i / N, j / N, 1.0 - i / N - j / N) for i in range(N + 1) for j in range(N + 1 - i)])

for o in sorted(bpy.data.objects, key=lambda o: o.name):
    if o.type != 'MESH' or not o.name.startswith(prefix): continue
    me = o.data
    me.calc_loop_triangles()
    nt = len(me.loop_triangles)
    tv = np.empty(nt * 3, dtype=np.int64); me.loop_triangles.foreach_get("vertices", tv); tv = tv.reshape(-1, 3)
    tl = np.empty(nt * 3, dtype=np.int64); me.loop_triangles.foreach_get("loops", tl); tl = tl.reshape(-1, 3)
    tn = np.empty(nt * 3, dtype=np.float64); me.loop_triangles.foreach_get("normal", tn); tn = tn.reshape(-1, 3)
    co = np.empty(len(me.vertices) * 3, dtype=np.float64); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    uv = np.empty(len(me.loops) * 2, dtype=np.float64); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    img = bpy.data.images.load(ROOT + "/Assets/_CrimsonVeil/Art/Enemy/" + name + o.name + "Albedo.png")
    W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    front = tn[:, 1] < -0.05
    P = np.einsum("kb,tbc->tkc", bary, co[tv[front]]).reshape(-1, 3)
    U = np.einsum("kb,tbc->tkc", bary, uv[tl[front]]).reshape(-1, 2)
    C = px[np.clip((U[:, 1] * H).astype(int), 0, H - 1), np.clip((U[:, 0] * W).astype(int), 0, W - 1), :3]
    lo, hi = co.min(axis=0), co.max(axis=0)
    tall = hi[2] - lo[2]
    w, h = int((hi[0] - lo[0]) * S) + 2 * M, int(tall * S) + 2 * M
    order = np.argsort(-P[:, 1])   # (the far ones first: the near ones are drawn over them)
    col = np.clip(((P[order, 0] - lo[0]) * S).astype(int) + M, 0, w - 1)
    row = np.clip(((P[order, 2] - lo[2]) * S).astype(int) + M, 0, h - 1)
    view = np.ones((h, w, 4), dtype=np.float32); view[..., :3] = 0.8
    view[row, col, :3] = C[order]
    for k in range(21):
        y = M + int(tall * S * k / 20)
        view[y:y + 2, 0:(M - 6 if k % 2 == 0 else M // 2), :3] = (0.1, 0.1, 0.1)
    share = asked.get(o.name, -1.0)
    if share >= 0.0:
        y = M + int(tall * S * share)
        view[y:y + 2, M // 2:w - 4, :3] = (0.9, 0.0, 0.0)
    pic = bpy.data.images.new(o.name + "Foot", w, h)
    pic.pixels.foreach_set(view.ravel())
    pic.filepath_raw = os.path.join(out, o.name + "_foot.png"); pic.file_format = 'PNG'; pic.save()
    lum = C @ np.array([0.299, 0.587, 0.114]); brown = C[:, 0] - C[:, 2]
    q = (P[:, 2] - lo[2]) / tall
    line = []
    for k in range(20):
        m = (q >= k / 40) & (q < (k + 1) / 40)
        if m.sum() < 5: line.append("%2d: -" % int(k * 2.5)); continue
        line.append("%4.1f: lum %.2f brown %+.2f wide %.2f" % (k * 2.5, float(np.median(lum[m])), float(np.median(brown[m])),
                                                              float(P[m, 0].max() - P[m, 0].min())))
    print("ITEM %s tall %.3f wide %.3f, by height (%% from the bottom, the lower half):" % (o.name, tall, hi[0] - lo[0]))
    for l in line: print("   " + l)
