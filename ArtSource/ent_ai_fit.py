# The Ent from TRELLIS.2 (ArtSource/ai/ent_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/ent_ai_fit.py [-- measure]
CFG = {
    "name": "Ent", "blend": "Ent.blend", "rig": "EntRig", "old": ["Ent"], "glb": "ent_v1.glb",
    "keep": ["RootSpike"], "leg": (),
    # (v0.167.1 turned it 90 degrees for the crown to show; the user did not like it: a new concept with boughs to every
    # side comes instead. The hanged men no longer hang from it - it calls them up, v0.168)
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"shoulder": (1.03, -0.1, 5.77), "elbow": (1.88, -0.15, 4.50), "wrist": (2.09, -0.2, 3.34), "tip": (2.20, -0.25, 2.49)},
        "R": {"shoulder": (-1.09, -0.1, 5.77), "elbow": (-2.04, -0.15, 4.50), "wrist": (-2.25, -0.2, 3.34), "tip": (-2.31, -0.25, 2.49)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
