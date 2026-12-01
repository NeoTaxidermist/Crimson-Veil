# The Ent from TRELLIS.2 (ArtSource/ai/ent3_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/ent_ai_fit.py [-- measure]
CFG = {
    "name": "Ent", "blend": "Ent.blend", "rig": "EntRig", "old": ["Ent"], "glb": "ent3_v1.glb",
    "keep": ["RootSpike"], "leg": (),
    # (v0.167.1 turned it 90 degrees for the crown to show; the user did not like it: a new concept with boughs to every
    # side comes instead. The hanged men no longer hang from it - it calls them up, v0.168)
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"shoulder": (1.08, -0.1, 5.33), "elbow": (2.09, -0.15, 3.99), "wrist": (2.76, -0.2, 3.10), "tip": (3.20, -0.25, 1.75)},
        "R": {"shoulder": (-1.16, -0.1, 5.33), "elbow": (-2.16, -0.15, 3.99), "wrist": (-2.83, -0.2, 3.10), "tip": (-3.33, -0.25, 1.75)},
    },
    # (v0.169.2) the generated crown is flat from the side: its boughs and nooses copied turned a quarter round
    "clone": {"zmin": 3.3, "core": 1.0, "ztop": 7.0, "avoid_arms": 1.4, "turn": 90.0},
    # the dark wine-red leaves and the glowing eyes in the bark (the generated reds are dull)
    "red_min": 0.12, "red_ratio": 1.9, "eyes": ((0.0, -0.5, 6.4), 0.9), "eye_min": 0.2,
    "limb_whole": True,   # the arms are their own piece of surface: the nooses hanging before them stay on the boughs
    "arm_r": 0.55,        # (its bough arms are thick: some 1.1 m across)
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
