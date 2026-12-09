# The Ent from TRELLIS.2 (ArtSource/ai/ent2_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/ent_ai_fit.py [-- measure]
CFG = {
    "name": "Ent", "blend": "Ent.blend", "rig": "EntRig", "old": ["Ent"], "glb": "ent2_v1.glb",
    "keep": ["RootSpike"], "leg": (),
    # (v0.233.0) the arms' weights and joints from Meshy's auto-rig (5 credits), as the other bosses'. Meshy was shown the
    # figure without its crown (ent_meshy_input.py: legs, trunk, arms, the face up to 7.36 m); "meshy_box" is that part's
    # bounds in rig space. Only the arms are taken ("meshy_only"): below them the Ent's rig is no humanoid's (its root legs
    # are its trunk, its leg bones the roots at the ground); the crown Meshy did not see keeps the old weights
    # ("meshy_far": from 0.15 m off what Meshy saw, wholly from 0.6 m).
    "weights_glb": r"meshy_ent\rigged_character.glb",
    "bone_map": {"Hips": "Hips", "Spine02": "Spine", "Spine01": "Chest", "Spine": "Chest", "neck": "Neck",
                 "Head": "Head", "head_end": "Head", "headfront": "Head",
                 "LeftShoulder": "Shoulder.L", "LeftArm": "UpperArm.L", "LeftForeArm": "LowerArm.L", "LeftHand": "Hand.L",
                 "RightShoulder": "Shoulder.R", "RightArm": "UpperArm.R", "RightForeArm": "LowerArm.R", "RightHand": "Hand.R",
                 "LeftUpLeg": "Hips", "LeftLeg": "Hips", "LeftFoot": "Hips", "LeftToeBase": "Hips",
                 "RightUpLeg": "Hips", "RightLeg": "Hips", "RightFoot": "Hips", "RightToeBase": "Hips"},
    "meshy_box": [[-4.3111, -2.6974, -0.3218], [4.3189, 2.8425, 7.3628]],
    "meshy_only": ["UpperArm.", "LowerArm.", "Hand."],
    "meshy_far": [0.15, 0.6, "Head"],
    # the claws' tips (the 97th percentile of the hand's points from Meshy's wrist), 2.1-2.4 m from it
    "meshy_tip": {"L": (3.1, -1.25, 1.43), "R": (-3.12, -1.21, 1.42)},
    # (v0.167.1 turned it 90 degrees for the crown to show; the user did not like it: a new concept with boughs to every
    # side comes instead. The hanged men no longer hang from it - it calls them up, v0.168)
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    # (v0.171.1: the depths from the side render - the arms reach forward, the claws 1.6 m before the trunk; measured
    # from the front alone the forearms stayed on the trunk and the hands flew off without them)
    "joints": {
        "L": {"shoulder": (1.22, -0.4, 5.54), "elbow": (2.21, -0.9, 4.22), "wrist": (2.87, -1.2, 3.23), "tip": (3.31, -1.6, 1.68)},
        "R": {"shoulder": (-1.21, -0.4, 5.54), "elbow": (-2.20, -0.9, 4.22), "wrist": (-3.03, -1.2, 3.12), "tip": (-3.41, -1.6, 1.68)},
    },
    # (v0.170.1) clean nooses hung under the boughs, all round the crown, none by the arms
    "nooses": {"count": 12, "zmin": 6.0, "zmax": 8.6, "rmin": 1.9, "rmax": 4.5, "length": (0.7, 1.4), "free": 0.3, "arms": 1.4, "apart": 1.0},
    # (v0.169.2) the generated crown is flat from the side: its boughs and nooses copied turned a quarter round
    "clone": {"zmin": 3.3, "core": 1.0, "ztop": 7.0, "avoid_arms": 1.4, "turn": 90.0},
    # the dark wine-red leaves and the glowing eyes in the bark (the generated reds are dull)
    "red_min": 0.12, "red_ratio": 1.9, "eyes": ((0.0, -0.5, 6.45), 1.2), "eye_min": 0.12,
    "limb_whole": True,   # the arms are their own piece of surface: the nooses hanging before them stay on the boughs
    "arm_r": 0.8,         # (its bough arms are thick: some 1.1 m across, the claws long)
    "shoulder_blend": 0.35, "shoulder_bone": "Chest",
    "stick_pieces": 400,   # (pieces under 400 vertices go with the surface they lie by)
    # (v0.234.0) the crown and face on the head by height, from the trunk's chest at 5 m to all head at 6.3 m (the eyes
    # at 6.45): the old body had left islands of chest among the head's boughs and the lower face on the chest, and they
    # tore into flat dark beams as the head nodded
    "height_blend": {"to": "Head", "from": ["Chest", "Neck"], "z": [5.0, 6.3]},
    # (v0.235.0) the root legs' share made smooth: the average within 0.9 m, none under 15 %, whole over 60 % (the old
    # body left a patchwork of whole-leg and whole-hips vertices, and the roots tore along it at every step). In the
    # game's own stride (weight_stretch.py walk) 692 edges tore before, 186 with 0.6 m, 89 with 0.9 m. (v0.236.0) Then 10
    # rounds of averaging along the mesh: none in either half-step (walk 89 -> 0, walkb 83 -> 0), the legs' sum the same.
    "root_blend": {"r": 0.9, "zmax": 2.2, "contrast": [0.15, 0.6], "smooth": 10},
    # (v0.236.0) the shoulders where the arms meet the trunk (the middle of their cross-section 0.8-1.0 m out; Meshy had
    # them at the arms' top edge, 5.7 m), and the arm's share smooth round them: in the game's swings the seam under the
    # face tore into pale flat sheets. Torn edges in the swings (weight_stretch.py pose=UpperArm.L:100 / -70 / 160):
    # 597 / 449 / 674 before, the joint moved 502 / 308 / 608, with the blend within 1 m 286 / 189 / 337, within 1.3 m
    # 143 / 62 / 208; the face itself (|x| < 0.4) still keeps still, fading out from 0.75 m to 0.4 m off the middle.
    "bone_head": {"UpperArm.L": [0.92, -0.15, 5.05], "UpperArm.R": [-0.94, -0.15, 5.08]},
    # And the neck's: the chest and the neck from the old body met in a patchwork across the lower face (5.4 m) and a
    # nod of 20 degrees stretched 246 / 242 edges there (pose=Neck:20 / -20); within 1.1 m 104 / 135.
    "joint_blend": [{"at": "UpperArm.L", "R": 1.3, "r": 0.45, "smooth": 10, "mid": [0.4, 0.75]},
                    {"at": "UpperArm.R", "R": 1.3, "r": 0.45, "smooth": 10, "mid": [0.4, 0.75]},
                    {"at": "Neck", "R": 1.1, "r": 0.5, "smooth": 15}],
    # (v0.237.0, the user: "Proč mi píšeš furt co ještě nesedí místo toho aby sedělo všechno") then the whole body's
    # weights 12 rounds smoother along the mesh. Measured in the game through every state and a fight
    # (TempReadmeMedia.M111_EntStretch: edges past twice their length and 15 cm longer): 1274 edges tore before (the
    # noose 598, the sweep's windup 529, the sweep 424 ..., the worst 1.22 m), 84 after (the worst state 35, 0.25 m).
    "smooth_all": {"rounds": 12},
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
