# Crops the front view out of each concept sheet: cut at the emptiest column between the first and the second view
# (wings and boughs reach past the third), then padded with the background on all sides.
#   blender -b --python Tools/trellis/crop_front.py -- name [name ...]   (ArtSource/ref/<name>_turnaround.png -> Tools/trellis/work/<name>_front.png)
import bpy, sys, numpy as np
import os
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
WORK = os.path.join(HERE, "work") + os.sep            # (inputs for TRELLIS, not in git)
os.makedirs(WORK, exist_ok=True)
REF = os.path.join(ROOT, "ArtSource", "ref") + os.sep
OUT = WORK
NAMES = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else \
    ["butcher", "plague", "jester", "executioner", "ent", "wraith", "monk", "hanged", "rootcrawler", "crow", "moth", "wisp"]
for n in NAMES:
    im = bpy.data.images.load(REF + n + "_turnaround.png")
    w, h = im.size
    px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bg = np.median(np.concatenate([px[:20, :20, :3].reshape(-1, 3), px[:20, -20:, :3].reshape(-1, 3)]), axis=0)
    fg = np.abs(px[:, :, :3] - bg).max(axis=2) > 0.08
    occ = fg.mean(axis=0)
    lo, hi = int(0.28 * w), int(0.47 * w)
    cut = lo + int(np.argmin(occ[lo:hi]))
    crop = px[:, :cut, :].copy()
    crop[:, -2:, :3] = bg                                     # (the cut column itself)
    side = int(max(cut, h) * 1.08)
    canvas = np.empty((side, side, 4), np.float32); canvas[:, :, :3] = bg; canvas[:, :, 3] = 1
    y0 = (side - h) // 2; x0 = (side - cut) // 2
    canvas[y0:y0 + h, x0:x0 + cut] = crop
    o = bpy.data.images.new(n + "_front", side, side, alpha=True)
    o.pixels = canvas.ravel()
    o.filepath_raw = OUT + n + "_front.png"; o.file_format = 'PNG'; o.save()
    print("CROP", n, "cut", cut, "of", w, "occupancy there", round(float(occ[cut]), 4))
