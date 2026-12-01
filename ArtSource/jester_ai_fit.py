# The Jester from TRELLIS.2 (ArtSource/ai/jester_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/jester_ai_fit.py [-- measure]
CFG = {
    "name": "Jester", "blend": "Jester.blend", "rig": "JesterRig", "old": ["Jester"], "glb": "jester_v1.glb",
    "keep": ["Knife", "Marotte"],
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"elbow": (0.41, -0.03, 1.57), "wrist": (0.53, -0.05, 1.33), "tip": (0.55, -0.07, 1.01),
              "knee": (0.18, 0.0, 0.71), "ankle": (0.21, 0.02, 0.21)},
        "R": {"elbow": (-0.41, -0.03, 1.57), "wrist": (-0.53, -0.05, 1.33), "tip": (-0.56, -0.07, 1.01),
              "knee": (-0.18, 0.0, 0.71), "ankle": (-0.21, 0.02, 0.21)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
