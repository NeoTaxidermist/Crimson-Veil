# The Shield Monk from TRELLIS.2 (ArtSource/ai/monk_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/monk_ai_fit.py [-- measure]
CFG = {
    "name": "ShieldMonk", "blend": "ShieldMonk.blend", "rig": "ShieldMonkRig", "old": ["ShieldMonk"], "glb": "monk_v1.glb",
    "keep": ["Shield", "Flail", "FlailHead"] + [f"FlailLink.{i}" for i in range(6)], "leg": (),
    # skin weights and arm joints from Meshy's auto-rig (5 credits, v0.231.0), as the Butcher's (v0.228.0); he has no
    # leg bones (he walks in his habit), so Meshy's legs go to the hips
    "weights_glb": r"meshy_monk\rigged_character.glb",
    "bone_map": {"Hips": "Hips", "Spine02": "Spine", "Spine01": "Chest", "Spine": "Chest", "neck": "Neck",
                 "Head": "Head", "head_end": "Head", "headfront": "Head",
                 "LeftShoulder": "Shoulder.L", "LeftArm": "UpperArm.L", "LeftForeArm": "LowerArm.L", "LeftHand": "Hand.L",
                 "RightShoulder": "Shoulder.R", "RightArm": "UpperArm.R", "RightForeArm": "LowerArm.R", "RightHand": "Hand.R",
                 "LeftUpLeg": "Hips", "LeftLeg": "Hips", "LeftFoot": "Hips", "LeftToeBase": "Hips",
                 "RightUpLeg": "Hips", "RightLeg": "Hips", "RightFoot": "Hips", "RightToeBase": "Hips"},
    # the habit's hem, hood and cord swing on Tatter chains Meshy has nothing for: they keep the old body's weights
    # (in the share Meshy gives the hips or chest they grow from, as the Jester's cap and tail)
    "old_bones": ["Tatter."],
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "tris": 34000,   # an enemy, several at once (under 60 000 vertices in Unity)
    # (Meshy's elbows and wrists replace these; its wrist lies at the gauntlet's cuff, 35 cm above the fingertips of his
    # big gloves, so the hand is that long here: the finger joints are laid along it)
    "joints": {
        "L": {"elbow": (0.446, -0.03, 1.28), "wrist": (0.46, -0.05, 1.07), "tip": (0.48, -0.086, 0.722)},
        "R": {"elbow": (-0.461, -0.03, 1.28), "wrist": (-0.484, -0.05, 1.07), "tip": (-0.484, -0.087, 0.722)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
