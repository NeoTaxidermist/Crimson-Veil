# Cuts each item out of a weapon sheet (items side by side, empty background between them) into its own square image
# for TRELLIS: blender -b --python Tools/trellis/crop_items.py   -> Tools/trellis/work/<item>_front.png (SHEETS: a sheet's items left to right)
import bpy, numpy as np
import os
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
WORK = os.path.join(HERE, "work") + os.sep            # (inputs for TRELLIS, not in git)
os.makedirs(WORK, exist_ok=True)
REF = os.path.join(ROOT, "ArtSource", "ref", "weapons") + os.sep
OUT = WORK
SHEETS = {"butcher": ["cleaver", "meathook"], "axe_scythe": ["axe", "scythe"],
          "monk": ["shield", "flailhandle", "flailhead"], "plague": ["cane", "censer", "vial"],
          "jester": ["marotte", "knife", "jackbox"],
          "butcher_ribs": ["ribs", "ribs_side"],
          "exec_guillotines": ["guillotine1", "guillotine2", "guillotine3", "guillotine4", "guillotine5"],
          "exec_stakes": ["stakes1", "stakes2", "stakes3"],
          "reaper_hands": ["gravehand1", "gravehand2", "gravehand3"],
          "reaper_stones": ["gravestone1", "gravestone2", "gravestone3", "gravestone4", "gravestone5"]}
for sheet, items in SHEETS.items():
    im = bpy.data.images.load(REF + sheet + ".png")
    w, h = im.size
    px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bg = np.median(np.concatenate([px[:20, :20, :3].reshape(-1, 3), px[:20, -20:, :3].reshape(-1, 3)]), axis=0)
    fg = np.abs(px[:, :, :3] - bg).max(axis=2) > 0.1
    col = fg.sum(axis=0) > 2
    segs = []; x = 0
    while x < w:
        if col[x]:
            x0 = x
            while x < w and (col[x] or col[min(w - 1, x + 1):min(w, x + 25)].any()): x += 1
            if x - x0 > 30: segs.append((x0, x))
        x += 1
    if len(segs) != len(items):
        print("SEGMENTS MISMATCH", sheet, segs); continue
    for (x0, x1), name in zip(segs, items):
        rows = np.where(fg[:, x0:x1].sum(axis=1) > 1)[0]; y0, y1 = rows.min(), rows.max() + 1
        crop = px[y0:y1, x0:x1].copy()
        ch, cw = crop.shape[:2]; side = int(max(ch, cw) * 1.15)
        canvas = np.empty((side, side, 4), np.float32); canvas[:, :, :3] = bg; canvas[:, :, 3] = 1
        oy = (side - ch) // 2; ox = (side - cw) // 2
        canvas[oy:oy + ch, ox:ox + cw] = crop
        o = bpy.data.images.new(name, side, side, alpha=True); o.pixels = canvas.ravel()
        o.filepath_raw = OUT + name + "_front.png"; o.file_format = 'PNG'; o.save()
        print("ITEM", sheet, name, x0, x1, side)
