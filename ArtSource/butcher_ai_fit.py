# The Butcher from TRELLIS.2 (ArtSource/ai/butcher_v1.glb) on his rig (Butcher.blend): see ai_fit.py.
#   blender -b --python ArtSource/butcher_ai_fit.py [-- measure]
CFG = {
    "name": "Butcher", "blend": "Butcher.blend", "rig": "ButcherRig", "old": ["Butcher"], "glb": "butcher_v1.glb",
    "keep": ["Cleaver", "MeatHook", "Carcass", "MeatChunk"],
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"elbow": (0.79, -0.03, 2.12), "wrist": (0.80, -0.06, 1.83), "tip": (0.81, -0.08, 1.49),
              "knee": (0.37, 0.0, 0.75), "ankle": (0.44, 0.02, 0.19)},
        "R": {"elbow": (-0.80, -0.03, 2.12), "wrist": (-0.80, -0.06, 1.83), "tip": (-0.80, -0.08, 1.49),
              "knee": (-0.40, 0.0, 0.75), "ankle": (-0.48, 0.02, 0.19)},
    },
    # the glowing eyes in the sack's cut holes
    "eyes": ((0.0, -0.35, 3.05), 0.25),
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
