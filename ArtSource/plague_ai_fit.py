# The Plague Doctor from TRELLIS.2 (ArtSource/ai/plague_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/plague_ai_fit.py [-- measure]
CFG = {
    "name": "PlagueDoctor", "blend": "PlagueDoctor.blend", "rig": "PlagueRig", "old": ["PlagueDoctor"], "glb": "plague_v1.glb",
    "keep": ["Cane", "Censer"],
    # skin weights and limb joints from Meshy's auto-rig (5 credits, v0.229.0), mapped onto our bones as the
    # Butcher's (v0.228.0)
    "weights_glb": r"meshy_plague\rigged_character.glb",
    "bone_map": {"Hips": "Hips", "Spine02": "Spine", "Spine01": "Chest", "Spine": "Chest", "neck": "Neck",
                 "Head": "Head", "head_end": "Head", "headfront": "Head",
                 "LeftShoulder": "Shoulder.L", "LeftArm": "UpperArm.L", "LeftForeArm": "LowerArm.L", "LeftHand": "Hand.L",
                 "RightShoulder": "Shoulder.R", "RightArm": "UpperArm.R", "RightForeArm": "LowerArm.R", "RightHand": "Hand.R",
                 "LeftUpLeg": "UpperLeg.L", "LeftLeg": "LowerLeg.L", "LeftFoot": "Foot.L", "LeftToeBase": "Foot.L",
                 "RightUpLeg": "UpperLeg.R", "RightLeg": "LowerLeg.R", "RightFoot": "Foot.R", "RightToeBase": "Foot.R"},
    # his long coat off his thighs (as the Executioner's skirt, v0.227.2): kept on a thigh within 0.13 m of its bone,
    # none past 0.24; from the hips down to his four Tatter chains (their roots at 1.23 m), wholly on them below 1.05
    "skirt": {"core": 0.13, "out": 0.24, "top": 1.30, "full": 1.05},
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"elbow": (0.52, -0.03, 1.81), "wrist": (0.61, -0.06, 1.53), "tip": (0.645, -0.08, 1.23),
              "knee": (0.27, 0.0, 0.70), "ankle": (0.29, 0.02, 0.15)},
        "R": {"elbow": (-0.52, -0.03, 1.81), "wrist": (-0.63, -0.06, 1.53), "tip": (-0.66, -0.08, 1.23),
              "knee": (-0.27, 0.0, 0.70), "ankle": (-0.30, 0.02, 0.15)},
    },
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
