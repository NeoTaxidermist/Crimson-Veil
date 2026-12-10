# The Plague Doctor's rat (v0.240.0): the TRELLIS model (ArtSource/ai/rat_v1.glb) rigged by Meshy as a four-legged
# animal (ArtSource/meshy/rat/rig2.glb, see _meta.json there) made ready for the game:
#   1. Meshy's bones (joint_NN) named by what they are, found from where they lie: the path from the root to the snout
#      is the spine and the head, a chain from the spine down to the floor is a leg (front or hind by where it hangs,
#      left or right by its side), the chain out behind is the tail, the rest (ears, jaw, toes) keep a plain name;
#   2. scaled to the game's rat (HEIGHT tall), decimated to TRIS (the weights go along), its junk helper dropped;
#   3. material slots RatInk / RatCrimson (the red of its eyes), the texture as Art/Enemy/RatAlbedo.png;
#   4. exported like the other creatures (Art/Enemy/Rat.fbx, facing Unity +z) plus a check render with its legs swung.
# Meshy would not put its library motions on either rig (the skeleton was not recognized), so the game moves these
# bones itself (RatGait).
#   blender -b --python ArtSource/rat_fit.py
import bpy, sys, math, os, json
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
SRC = os.path.join(HERE, "meshy", "rat", "rig2.glb")
ENEMY = os.path.join(ROOT, "Assets", "_CrimsonVeil", "Art", "Enemy")
CHECK = os.path.join(HERE, "ai", "rat_fit_check.png")
HEIGHT = 0.26          # the top of its fur over the floor, m (its length with the tail comes to about 0.86)
TRIS = 10000           # ten of them run at once

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=SRC)
arm = next(o for o in sc.objects if o.type == 'ARMATURE')
body = max((o for o in sc.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
for o in list(sc.objects):
    if o not in (arm, body): bpy.data.objects.remove(o, do_unlink=True)

# ---- 2. the game's size: scale both, then bake the transforms into the rest pose and the mesh
bpy.context.view_layer.update()
zs = [(body.matrix_world @ v.co).z for v in body.data.vertices]
s = HEIGHT / (max(zs) - min(zs))
arm.scale = arm.scale * s
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT')
for o in (arm, body): o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.context.view_layer.update()
ws = [body.matrix_world @ v.co for v in body.data.vertices]
lo = Vector([min(w[i] for w in ws) for i in range(3)]); hi = Vector([max(w[i] for w in ws) for i in range(3)])
L = hi.y - lo.y; W = hi.x - lo.x; H = hi.z - lo.z
print("SIZE", [round(c, 3) for c in (W, L, H)], "scale", round(s, 4))

# ---- 1. name the bones by where they lie
bones = {b.name: b for b in arm.data.bones}
def head(b): return b.head_local
def subtree(b):
    out = [b]
    for c in b.children: out += subtree(c)
    return out
root = next(b for b in arm.data.bones if b.parent is None)
snout = min(arm.data.bones, key=lambda b: head(b).y)                 # (the nose points to -y: glTF +z)
path = []
b = snout
while b is not None: path.append(b); b = b.parent
path.reverse()
# the head: the last bone on the path that branches (its ears, jaw and snout hang from it)
headb = [b for b in path[:-1] if len(b.children) >= 2][-1]
names = {}
spine = path[:path.index(headb)]
for i, b in enumerate(spine): names[b.name] = "Root" if b is root else "Spine.%d" % i
names[headb.name] = "Head"
for i, b in enumerate(path[path.index(headb) + 1:]): names[b.name] = "Snout.%d" % i
found = []
for sb in spine:
    for c in sb.children:
        if c.name in names: continue
        sub = subtree(c)
        low = min(head(x).z for x in sub)
        reach = max(head(x).y for x in sub)
        if low < lo.z + 0.2 * H and abs(head(c).x) > 0.04 * W:
            found.append((sum(head(x).y for x in sub) / len(sub), c))
        elif reach > hi.y - 0.2 * L:
            chain = []
            x = c
            while x is not None:
                chain.append(x)
                x = max(x.children, key=lambda k: len(subtree(k)), default=None)
            for i, t in enumerate(chain): names[t.name] = "Tail.%d" % i
# the legs: the two hanging nearer the snout are the front ones (the long tail puts the middle of its bounds behind the
# hind legs); left is +x, as it faces -y
found.sort(key=lambda m: m[0])
legs = {("F" if i < 2 else "H") + ("L" if head(c).x > 0 else "R"): c for i, (_, c) in enumerate(found)}
for key, c in legs.items():
    chain = []
    x = c
    while x is not None:
        chain.append(x)
        # (down the leg while it does not branch; where it does, its toes)
        x = x.children[0] if len(x.children) == 1 else None
    for i, t in enumerate(chain): names[t.name] = "Leg.%s.%d" % (key, i)
    for j, t in enumerate(x for x in subtree(c) if x.name not in names): names[t.name] = "Leg.%s.Toe.%d" % (key, j)
n = 0
for b in arm.data.bones:
    if b.name not in names: names[b.name] = "Extra.%d" % n; n += 1
print("LEGS", sorted(legs), "TAIL", sum(1 for v in names.values() if v.startswith("Tail.")),
      "SPINE", len(spine), "EXTRA", n)
assert sorted(legs) == ["FL", "FR", "HL", "HR"], legs
for old, new in names.items():
    bones[old].name = new                                                # (vertex groups follow the bone's name)
for vg in body.vertex_groups:
    if vg.name in names: vg.name = names[vg.name]

# ---- 2a. where its red eyes are, while the mesh is whole (a few texels each: decimated, no face keeps them)
mat0 = body.data.materials[0]
img0 = next(nd.image for nd in mat0.node_tree.nodes if nd.type == 'TEX_IMAGE' and nd.image is not None)
EW, EH = img0.size
epx = np.array(img0.pixels[:], dtype=np.float32).reshape(EH, EW, 4)
uv0 = body.data.uv_layers.active.data
eyes = {1: [], -1: []}
for f in body.data.polygons:
    for li in f.loop_indices:
        u, v = uv0[li].uv
        r, g, bl = epx[int(v * EH) % EH, int(u * EW) % EW, :3]
        if r > 0.2 and r > 2.5 * g and r > 2.5 * bl:
            p = f.center
            if p.y < lo.y + 0.25 * L and p.z > lo.z + 0.45 * H:          # (on its head, not a red speck elsewhere)
                eyes[1 if p.x > 0 else -1].append(Vector(p))
            break
print("EYE faces", {k: len(v) for k, v in eyes.items()})

# ---- 2b. fewer triangles; the decimation goes first in the stack so the weights decimate with it
dec = body.modifiers.new("Dec", 'DECIMATE')
dec.ratio = min(1.0, TRIS / max(1, sum(len(p.vertices) - 2 for p in body.data.polygons)))
bpy.context.view_layer.objects.active = body
bpy.ops.object.modifier_move_to_index(modifier=dec.name, index=0)
bpy.ops.object.modifier_apply(modifier=dec.name)
tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
print("TRIS", tris)

# ---- 3. ink and crimson slots from its texture; the texture for the game
mat = body.data.materials[0]
img = next(nd.image for nd in mat.node_tree.nodes if nd.type == 'TEX_IMAGE' and nd.image is not None)
IW, IH = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(IH, IW, 4)
uv = body.data.uv_layers.active.data
mat.name = "RatInk"
crimson = bpy.data.materials.new("RatCrimson")
body.data.materials.append(crimson)
red = 0
for f in body.data.polygons:
    u = sum(uv[li].uv.x for li in f.loop_indices) / f.loop_total
    v = sum(uv[li].uv.y for li in f.loop_indices) / f.loop_total
    r, g, bl = px[min(IH - 1, int(v * IH)) % IH, min(IW - 1, int(u * IW)) % IW, :3]
    if r > 0.25 and r > 2.2 * g and r > 2.2 * bl:
        f.material_index = 1; red += 1
print("CRIMSON faces", red)
# its eyes as two small beads where the red was (or where a rat's eyes sit, if the texture had none), on its head bone
import bmesh
EYE_R = 0.0075
bm = bmesh.new(); bm.from_mesh(body.data)
deform = bm.verts.layers.deform.verify()
hg = body.vertex_groups["Head"].index
hb = arm.data.bones["Head"]
for side in (1, -1):
    if eyes[side]:
        at = sum(eyes[side], Vector()) / len(eyes[side])
    else:
        # (the sheet's side view: the eye 6.5 % of its length behind the tip of its snout, at 62 % of its height,
        # on the side of its head there)
        ey, ez = lo.y + 0.065 * L, lo.z + 0.62 * H
        near = [v.co for v in bm.verts if abs(v.co.y - ey) < 0.01 and abs(v.co.z - ez) < 0.012 and v.co.x * side > 0]
        ex = max((abs(c.x) for c in near), default=0.02)
        at = Vector((side * ex, ey, ez))
    at = at + Vector((side * 0.002, 0, 0))                               # (just proud of the fur)
    made = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=EYE_R, matrix=Matrix.Translation(at))
    for v in made["verts"]: v[deform][hg] = 1.0
    for f in {f for v in made["verts"] for f in v.link_faces}: f.material_index = 1
    print("EYE", side, [round(c, 3) for c in at], "from", len(eyes[side]), "faces")
bm.to_mesh(body.data); bm.free()
tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
if IW > 1024: img.scale(1024, 1024)
img.filepath_raw = os.path.join(ENEMY, "RatAlbedo.png"); img.file_format = 'PNG'; img.save()
body.name = "Rat"; body.data.name = "Rat"; arm.name = "RatRig"

# ---- 4. export like the other creatures (ai_fit.py)
bpy.ops.object.select_all(action='DESELECT')
for o in (arm, body): o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(ENEMY, "Rat.fbx"), use_selection=True,
                         object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, primary_bone_axis='Y',
                         secondary_bone_axis='X', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                         bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True, path_mode='STRIP')

# ---- the check: rest pose and a bound (hind legs back, front legs forward, the tail swung) from the side
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
sc.render.resolution_x = 800; sc.render.resolution_y = 320
sc.world = bpy.data.worlds.new("W"); sc.world.color = (0.75, 0.75, 0.75)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = L * 1.1
c = (lo + hi) / 2
cam.location = (c.x + 3, c.y, c.z + 0.05); cam.rotation_euler = (math.radians(90), 0, math.radians(90))
tiles = []
def shot():
    p = os.path.join(HERE, "ai", "_rat_tile.png"); sc.render.filepath = p
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(p, check_existing=False)
    tiles.append(np.array(im.pixels[:], dtype=np.float32).reshape(im.size[1], im.size[0], 4))
shot()
pb = arm.pose.bones
for k, a in (("HL", 40), ("HR", 30), ("FL", -40), ("FR", -30)):
    pb["Leg.%s.0" % k].rotation_mode = 'XYZ'
    pb["Leg.%s.0" % k].rotation_euler = (0, 0, 0)
    # (about the body's side axis, in the bone's own frame)
    axis = (pb["Leg.%s.0" % k].bone.matrix_local.inverted().to_3x3() @ Vector((1, 0, 0))).normalized()
    pb["Leg.%s.0" % k].rotation_mode = 'QUATERNION'
    from mathutils import Quaternion
    pb["Leg.%s.0" % k].rotation_quaternion = Quaternion(axis, math.radians(a))
for i in range(12):
    nm = "Tail.%d" % i
    if nm not in pb: break
    pb[nm].rotation_mode = 'QUATERNION'
    ax = (pb[nm].bone.matrix_local.inverted().to_3x3() @ Vector((0, 0, 1))).normalized()
    pb[nm].rotation_quaternion = Quaternion(ax, math.radians(9))
bpy.context.view_layer.update()
shot()
sheet = np.concatenate(tiles[::-1], axis=0)
o = bpy.data.images.new("check", sheet.shape[1], sheet.shape[0], alpha=True)
o.pixels = sheet.ravel(); o.filepath_raw = CHECK; o.file_format = 'PNG'; o.save()
os.remove(os.path.join(HERE, "ai", "_rat_tile.png"))
print("RESULT", json.dumps(dict(tris=tris, size=[round(W, 3), round(L, 3), round(H, 3)], crimson=red, check=CHECK)))
