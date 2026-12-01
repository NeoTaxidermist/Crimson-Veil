# The Executioner from TRELLIS.2 (ArtSource/ai/executioner_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/executioner_ai_fit.py [-- measure]
CFG = {
    "name": "Executioner", "blend": "Executioner.blend", "rig": "ExecutionerRig", "old": ["Executioner"], "glb": "executioner_v1.glb",
    "keep": ["Axe"],
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"elbow": (0.62, -0.03, 1.75), "wrist": (0.645, -0.06, 1.43), "tip": (0.645, -0.08, 1.14),
              "knee": (0.34, 0.0, 0.62), "ankle": (0.40, 0.02, 0.23)},
        "R": {"elbow": (-0.645, -0.03, 1.75), "wrist": (-0.645, -0.06, 1.43), "tip": (-0.66, -0.08, 1.14),
              "knee": (-0.355, 0.0, 0.62), "ankle": (-0.42, 0.02, 0.23)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
