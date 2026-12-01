# The Plague Doctor from TRELLIS.2 (ArtSource/ai/plague_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/plague_ai_fit.py [-- measure]
CFG = {
    "name": "PlagueDoctor", "blend": "PlagueDoctor.blend", "rig": "PlagueRig", "old": ["PlagueDoctor"], "glb": "plague_v1.glb",
    "keep": ["Cane", "Censer"],
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"elbow": (0.52, -0.03, 1.81), "wrist": (0.61, -0.06, 1.53), "tip": (0.645, -0.08, 1.23),
              "knee": (0.27, 0.0, 0.70), "ankle": (0.29, 0.02, 0.15)},
        "R": {"elbow": (-0.52, -0.03, 1.81), "wrist": (-0.63, -0.06, 1.53), "tip": (-0.66, -0.08, 1.23),
              "knee": (-0.27, 0.0, 0.70), "ankle": (-0.30, 0.02, 0.15)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
