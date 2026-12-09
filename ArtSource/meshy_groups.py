# Meshy's skin weights at a glance, before they are used (v0.231.0): for each Meshy bone, how many vertices it holds
# most strongly and where they lie (x across, z up). The Reaper's rig showed at once that its hips held half the robe
# up to the chest and its left arm reached across the body: not used.
#   blender -b --python ArtSource/meshy_groups.py -- ArtSource/ai/meshy_<name>/rigged_character.glb
import bpy, sys, collections
import numpy as np
args = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=args[0])
msh = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
names = {g.index: g.name for g in msh.vertex_groups}
top = collections.Counter(); zs = collections.defaultdict(list)
for v in msh.data.vertices:
    if not v.groups: top["-"] += 1; continue
    g = max(v.groups, key=lambda e: e.weight); top[names[g.group]] += 1
    zs[names[g.group]].append(tuple(msh.matrix_world @ v.co))
print("NVERTS", len(msh.data.vertices), [o.name for o in bpy.data.objects if o.type == 'MESH'])
for k in sorted(top):
    if k == "-": print("TOP - ", top[k]); continue
    a = np.array(zs[k])
    print("TOP", k, top[k], "x", round(float(a[:, 0].min()), 2), round(float(a[:, 0].max()), 2), "z", round(float(a[:, 2].min()), 2), round(float(a[:, 2].max()), 2))
