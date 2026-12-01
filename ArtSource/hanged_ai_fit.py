# The Hanged Man from TRELLIS.2 (ArtSource/ai/hanged_v1.glb) on the existing rig: see ai_fit.py.
#   blender -b --python ArtSource/hanged_ai_fit.py [-- measure]
CFG = {
    "name": "HangedMan", "blend": "HangedMan.blend", "rig": "HangedManRig", "old": ["HangedMan"], "glb": "hanged_v1.glb",
    "keep": [], "leg": (), "trunk": ("Hips", "Spine", "Chest"),
    # joints of the new mesh (rig space: x his left, z up), measured on the measure renders
    "tris": 30000,   # an enemy, several at once (under 60 000 vertices in Unity)
    "loose": 150,    # (hundreds of tiny strands of hair and rag that no decimation collapses)
    # the rope round his neck shows crimson in the game (as the old noose): its brown faces round the neck
    "paint_crimson": [((-0.11, 0.0, 1.58), 0.085, 0.0, 1.0, -1.0)],   # (the generated rope is as grey as the skin: the band at the neck, whatever its colour)
    "joints": {"L": {}, "R": {}},
}
exec(open(r"C:\Dev\CrimsonVeil\ArtSource\ai_fit.py", encoding="utf-8").read())
