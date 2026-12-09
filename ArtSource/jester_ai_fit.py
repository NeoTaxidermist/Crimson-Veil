# The Jester from TRELLIS.2 (ArtSource/ai/jester_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/jester_ai_fit.py [-- measure]
CFG = {
    "name": "Jester", "blend": "Jester.blend", "rig": "JesterRig", "old": ["Jester"], "glb": "jester_v1.glb",
    "keep": ["Knife", "Marotte"],
    # skin weights and limb joints from Meshy's auto-rig (5 credits, v0.230.0), mapped onto our bones as the
    # Butcher's (v0.228.0); his cap's three points and his tail (Tatter chains, which Meshy's rig has not) keep the old
    # body's weights, so they still swing
    "weights_glb": r"meshy_jester\rigged_character.glb",
    "bone_map": {"Hips": "Hips", "Spine02": "Spine", "Spine01": "Chest", "Spine": "Chest", "neck": "Neck",
                 "Head": "Head", "head_end": "Head", "headfront": "Head",
                 "LeftShoulder": "Shoulder.L", "LeftArm": "UpperArm.L", "LeftForeArm": "LowerArm.L", "LeftHand": "Hand.L",
                 "RightShoulder": "Shoulder.R", "RightArm": "UpperArm.R", "RightForeArm": "LowerArm.R", "RightHand": "Hand.R",
                 "LeftUpLeg": "UpperLeg.L", "LeftLeg": "LowerLeg.L", "LeftFoot": "Foot.L", "LeftToeBase": "Foot.L",
                 "RightUpLeg": "UpperLeg.R", "RightLeg": "LowerLeg.R", "RightFoot": "Foot.R", "RightToeBase": "Foot.R"},
    "old_bones": ["Tatter."],
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"elbow": (0.41, -0.03, 1.57), "wrist": (0.53, -0.05, 1.33), "tip": (0.55, -0.07, 1.01),
              "knee": (0.18, 0.0, 0.71), "ankle": (0.21, 0.02, 0.21)},
        "R": {"elbow": (-0.41, -0.03, 1.57), "wrist": (-0.53, -0.05, 1.33), "tip": (-0.56, -0.07, 1.01),
              "knee": (-0.18, 0.0, 0.71), "ankle": (-0.21, 0.02, 0.21)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
