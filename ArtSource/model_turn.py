# Renders a built model from the front, three quarters, the side and the back, plus a close-up, for review (Workbench,
# studio light; the ink lightened to grey so the forms read). Set before exec: TURN_OUT (folder), TURN_FOCUS (a world
# point for the close-up), TURN_CLOSE (its half height, m).
#   TURN_OUT = r"C:\_ClaudeAI\unity\world\butcher"; exec(open(r"C:\Dev\CrimsonVeil\ArtSource\model_turn.py", encoding="utf-8").read())
import math, os
import bpy
from mathutils import Vector

out = globals().get("TURN_OUT", r"C:\_ClaudeAI\unity\world\turn")
os.makedirs(out, exist_ok=True)
sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'MATERIAL'
sc.display.shading.show_cavity = True
sc.display.shading.cavity_type = 'BOTH'
sc.display.shading.show_shadows = True
sc.render.film_transparent = False
sc.world = sc.world or bpy.data.worlds.new("World")
sc.display.shading.background_type = 'VIEWPORT'
sc.display.shading.background_color = (0.86, 0.84, 0.8)
sc.render.resolution_x, sc.render.resolution_y = 900, 1200
for m in bpy.data.materials:
    c = m.diffuse_color
    if c[0] < 0.2 and c[1] < 0.2:
        m.diffuse_color = (0.42, 0.41, 0.41, 1)     # ink -> grey, to see the forms

meshes = [o for o in sc.objects if o.type == 'MESH']
lo = Vector((min(min((o.matrix_world @ Vector(b)).x for b in o.bound_box) for o in meshes), min(min((o.matrix_world @ Vector(b)).y for b in o.bound_box) for o in meshes), min(min((o.matrix_world @ Vector(b)).z for b in o.bound_box) for o in meshes)))
hi = Vector((max(max((o.matrix_world @ Vector(b)).x for b in o.bound_box) for o in meshes), max(max((o.matrix_world @ Vector(b)).y for b in o.bound_box) for o in meshes), max(max((o.matrix_world @ Vector(b)).z for b in o.bound_box) for o in meshes)))
centre = (lo + hi) / 2
height = hi.z - lo.z
cam_data = bpy.data.cameras.get("TurnCam") or bpy.data.cameras.new("TurnCam")
cam = bpy.data.objects.get("TurnCam") or bpy.data.objects.new("TurnCam", cam_data)
if cam.name not in sc.collection.objects:
    sc.collection.objects.link(cam)
sc.camera = cam
cam_data.type = 'ORTHO'
shots = []


def shot(name, yaw_deg, look_at, half):
    cam_data.ortho_scale = half * 2 * 1.0
    a = math.radians(yaw_deg)
    d = Vector((math.sin(a), -math.cos(a), 0.0))
    cam.location = look_at + d * 12.0
    cam.rotation_euler = (math.radians(90), 0, a)
    sc.render.filepath = os.path.join(out, name + ".png")
    bpy.ops.render.render(write_still=True)
    shots.append(sc.render.filepath)


half = height * 0.56
for name, yaw in (("front", 0), ("three_quarter", 35), ("side", 90), ("back", 180)):
    shot(name, yaw, centre, half)
focus = Vector(globals().get("TURN_FOCUS", (0, 0, hi.z - 0.35)))
shot("close", 20, focus, globals().get("TURN_CLOSE", 0.45))
result = {"shots": shots, "height": round(height, 3)}
