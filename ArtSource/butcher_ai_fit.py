# The Butcher from TRELLIS.2 (ArtSource/ai/butcher_v1.glb) on his rig (Butcher.blend): see ai_fit.py.
#   blender -b --python ArtSource/butcher_ai_fit.py [-- measure]
CFG = {
    "name": "Butcher", "blend": "Butcher.blend", "rig": "ButcherRig", "old": ["Butcher"], "glb": "butcher_v1.glb",
    "keep": ["Cleaver", "MeatHook", "Carcass", "MeatChunk"],
    # skin weights and limb joints from Meshy's auto-rig (5 credits, v0.228.0), mapped onto our bones as the
    # Executioner's (v0.227)
    "weights_glb": r"meshy_butcher\rigged_character.glb",
    "bone_map": {"Hips": "Hips", "Spine02": "Spine", "Spine01": "Chest", "Spine": "Chest", "neck": "Neck",
                 "Head": "Head", "head_end": "Head", "headfront": "Head",
                 "LeftShoulder": "Shoulder.L", "LeftArm": "UpperArm.L", "LeftForeArm": "LowerArm.L", "LeftHand": "Hand.L",
                 "RightShoulder": "Shoulder.R", "RightArm": "UpperArm.R", "RightForeArm": "LowerArm.R", "RightHand": "Hand.R",
                 "LeftUpLeg": "UpperLeg.L", "LeftLeg": "LowerLeg.L", "LeftFoot": "Foot.L", "LeftToeBase": "Foot.L",
                 "RightUpLeg": "UpperLeg.R", "RightLeg": "LowerLeg.R", "RightFoot": "Foot.R", "RightToeBase": "Foot.R"},
    # Meshy put his left elbow 15 cm inside the arm and his right knee 37 cm behind the leg: mirrored from the good side
    "meshy_mirror": {"elbow": "R", "knee": "L"},
    # and weighted his left arm into 2700 vertices of his trunk (the right one into 200): his left arm's from his right
    "meshy_mirror_weights": "R",
    # the apron off his thighs (Meshy bound it to them: kneeling, it rose with the thigh): in front of his trousers only,
    # kept on a thigh within 0.30 m of its bone, none past 0.42; from the belly down on the apron's Tatter chains
    "skirt": {"core": 0.30, "out": 0.42, "top": 1.75, "full": 1.45, "front": -0.30},
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "joints": {
        "L": {"elbow": (0.79, -0.03, 2.12), "wrist": (0.80, -0.06, 1.83), "tip": (0.81, -0.08, 1.49),
              "knee": (0.37, 0.0, 0.75), "ankle": (0.44, 0.02, 0.19)},
        "R": {"elbow": (-0.80, -0.03, 2.12), "wrist": (-0.80, -0.06, 1.83), "tip": (-0.80, -0.08, 1.49),
              "knee": (-0.40, 0.0, 0.75), "ankle": (-0.48, 0.02, 0.19)},
    },
    # the glowing eyes in the sack's cut holes
    "eyes": ((0.0, -0.35, 3.05), 0.25),
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
