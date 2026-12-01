# The Shield Monk from TRELLIS.2 (ArtSource/ai/monk_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/monk_ai_fit.py [-- measure]
CFG = {
    "name": "ShieldMonk", "blend": "ShieldMonk.blend", "rig": "ShieldMonkRig", "old": ["ShieldMonk"], "glb": "monk_v1.glb",
    "keep": ["Shield", "Flail", "FlailHead"] + [f"FlailLink.{i}" for i in range(6)], "leg": (),
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "tris": 34000,   # an enemy, several at once (under 60 000 vertices in Unity)
    "joints": {
        "L": {"elbow": (0.446, -0.03, 1.28), "wrist": (0.46, -0.05, 1.07), "tip": (0.471, -0.07, 0.88)},
        "R": {"elbow": (-0.461, -0.03, 1.28), "wrist": (-0.484, -0.05, 1.07), "tip": (-0.484, -0.07, 0.88)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
