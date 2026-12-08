# The Executioner from TRELLIS.2 (ArtSource/ai/executioner_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/executioner_ai_fit.py [-- measure]
CFG = {
    "name": "Executioner", "blend": "Executioner.blend", "rig": "ExecutionerRig", "old": ["Executioner"], "glb": "executioner_v1.glb",
    "keep": ["Axe"],
    # skin weights from Meshy's auto-rig (5 credits), mapped onto our bones
    "weights_glb": r"meshy_exec\rigged_character.glb",
    # the skirt off the thighs: kept on a thigh within 0.17 m of its bone, none past 0.30; hung from the hips, below 1.15 m
    # wholly from the Tatter chains (spring bones)
    "skirt": {"core": 0.17, "out": 0.30, "top": 1.40, "full": 1.15},
    "bone_map": {"Hips": "Hips", "Spine02": "Spine", "Spine01": "Chest", "Spine": "Chest", "neck": "Neck",
                 "Head": "Head", "head_end": "Head", "headfront": "Head",
                 "LeftShoulder": "Shoulder.L", "LeftArm": "UpperArm.L", "LeftForeArm": "LowerArm.L", "LeftHand": "Hand.L",
                 "RightShoulder": "Shoulder.R", "RightArm": "UpperArm.R", "RightForeArm": "LowerArm.R", "RightHand": "Hand.R",
                 "LeftUpLeg": "UpperLeg.L", "LeftLeg": "LowerLeg.L", "LeftFoot": "Foot.L", "LeftToeBase": "Foot.L",
                 "RightUpLeg": "UpperLeg.R", "RightLeg": "LowerLeg.R", "RightFoot": "Foot.R", "RightToeBase": "Foot.R"},
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"elbow": (0.62, -0.03, 1.75), "wrist": (0.645, -0.06, 1.43), "tip": (0.645, -0.08, 1.14),
              "knee": (0.34, 0.0, 0.62), "ankle": (0.40, 0.02, 0.23)},
        "R": {"elbow": (-0.645, -0.03, 1.75), "wrist": (-0.645, -0.06, 1.43), "tip": (-0.66, -0.08, 1.14),
              "knee": (-0.355, 0.0, 0.62), "ankle": (-0.42, 0.02, 0.23)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
