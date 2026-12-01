# The Wraith from TRELLIS.2 (ArtSource/ai/wraith_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/wraith_ai_fit.py [-- measure]
CFG = {
    "name": "Wraith", "blend": "Wraith.blend", "rig": "WraithRig", "old": ["Wraith"], "glb": "wraith_v1.glb",
    "keep": [], "leg": (),
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "tris": 34000,   # an enemy, many at once (the wraith: eleven, under 60 000 vertices in Unity)
    "joints": {
        "L": {"elbow": (0.366, -0.05, 1.18), "wrist": (0.451, -0.08, 0.95), "tip": (0.451, -0.1, 0.715)},
        "R": {"elbow": (-0.272, -0.05, 1.18), "wrist": (-0.367, -0.08, 0.95), "tip": (-0.378, -0.1, 0.715)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
