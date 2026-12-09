# The Wraith from TRELLIS.2 (ArtSource/ai/wraith_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/wraith_ai_fit.py [-- measure]
CFG = {
    "name": "Wraith", "blend": "Wraith.blend", "rig": "WraithRig", "old": ["Wraith"], "glb": "wraith_v1.glb",
    "keep": [], "leg": (),
    # skin weights and arm joints from Meshy's auto-rig (5 credits, v0.232.0), as the Shield Monk's: no leg bones (it
    # floats in its rags), Meshy's legs go to the hips
    "weights_glb": r"meshy_wraith\rigged_character.glb",
    "bone_map": {"Hips": "Hips", "Spine02": "Spine", "Spine01": "Chest", "Spine": "Chest", "neck": "Neck",
                 "Head": "Head", "head_end": "Head", "headfront": "Head",
                 "LeftShoulder": "Shoulder.L", "LeftArm": "UpperArm.L", "LeftForeArm": "LowerArm.L", "LeftHand": "Hand.L",
                 "RightShoulder": "Shoulder.R", "RightArm": "UpperArm.R", "RightForeArm": "LowerArm.R", "RightHand": "Hand.R",
                 "LeftUpLeg": "Hips", "LeftLeg": "Hips", "LeftFoot": "Hips", "LeftToeBase": "Hips",
                 "RightUpLeg": "Hips", "RightLeg": "Hips", "RightFoot": "Hips", "RightToeBase": "Hips"},
    # its rags swing on Tatter chains Meshy has nothing for: they keep the old body's weights
    "old_bones": ["Tatter."],
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "tris": 34000,   # an enemy, many at once (the wraith: eleven, under 60 000 vertices in Unity)
    # (Meshy's elbows and wrists replace these; its hands with the claws reach 28 cm past its wrists, so the hand is
    # that long here: the finger joints are laid along it)
    "joints": {
        "L": {"elbow": (0.366, -0.05, 1.18), "wrist": (0.451, -0.08, 0.95), "tip": (0.451, -0.104, 0.671)},
        "R": {"elbow": (-0.272, -0.05, 1.18), "wrist": (-0.367, -0.08, 0.95), "tip": (-0.38, -0.104, 0.671)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
