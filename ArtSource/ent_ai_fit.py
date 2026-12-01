# The Ent from TRELLIS.2 (ArtSource/ai/ent_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/ent_ai_fit.py [-- measure]
CFG = {
    "name": "Ent", "blend": "Ent.blend", "rig": "EntRig", "old": ["Ent"], "glb": "ent_v1.glb",
    "keep": ["RootSpike"], "leg": (),
    # the game shows the Ent from its side (the bosses stand side-on): the generated tree is broad from the front, so it
    # is turned for its crown and nooses to spread across the picture, as the old Ent's did; the hanged men hang from
    # the generated nooses (points measured on the front render, before the turn)
    "turn": 90.0,
    "bones_at": {"Hang.0": (-1.78, 0.0, 6.41), "Hang.1": (2.01, 0.0, 6.04), "Hang.2": (1.14, 0.0, 6.9), "Hang.3": (-0.9, 0.0, 7.3)}, "ground": 0.0, "height": 9.64,
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"shoulder": (1.03, -0.1, 5.77), "elbow": (1.88, -0.15, 4.50), "wrist": (2.09, -0.2, 3.34), "tip": (2.20, -0.25, 2.49)},
        "R": {"shoulder": (-1.09, -0.1, 5.77), "elbow": (-2.04, -0.15, 4.50), "wrist": (-2.25, -0.2, 3.34), "tip": (-2.31, -0.25, 2.49)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
