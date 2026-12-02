# Blender (headless): PNG frame folders -> MP4 (H.264), one per clip, plus one showreel of all clips with a title card
# before each. Run: blender -b -P encode.py -- <reel dir> <out dir>
import bpy, os, sys

args = sys.argv[sys.argv.index('--') + 1:]
reel, out = args[0], args[1]
only = args[2] if len(args) > 2 else ''
SMALL = only == 'small'  # only the showreel, 960x540 at a lower quality (under 30 MB, for git and phones)
if SMALL: only = ''
reel_too = only == ''
os.makedirs(out, exist_ok=True)
FPS = 30

TITLES = {
    '01_hrdina_pohyby': 'Hrdina - pohyby',
    '02_hrdina_zbrane_a_promeny_saly': 'Hrdina - proměny šály ve zbraně a zpět',
    '10_nepritel_prizrak': 'Nepřítel - přízrak',
    '11_nepritel_mnich_se_stitem': 'Nepřítel - mnich se štítem',
    '12_nepritel_obeseny': 'Nepřítel - oběšenec',
    '13_nepritel_korenovy_plaz': 'Nepřítel - kořenový plaz',
    '14_nepritel_popelava_mura': 'Nepřítel - popelavá můra',
    '15_nepritel_lucernova_bludicka': 'Nepřítel - lucernová bludička',
    '16_nepritel_hejno_vran': 'Nepřítel - hejno vran',
    '17_nepritel_stinovy_dvojnik': 'Nepřítel - stínový dvojník',
    '20_boss_reznik': 'Boss - Řezník',
    '21_boss_ent': 'Boss - Ent',
    '22_boss_popravci': 'Boss - Popravčí',
    '23_boss_sasek': 'Boss - Šašek',
    '24_boss_morovy_doktor': 'Boss - Morový doktor',
    '25_boss_smrtka': 'Boss - Smrtka',
}


def scene_for(name):
    sc = bpy.data.scenes.new(name)
    sc.render.resolution_x, sc.render.resolution_y = 1280, 720
    sc.render.resolution_percentage = 75 if SMALL else 100
    sc.render.fps = FPS
    if hasattr(sc.render.image_settings, 'media_type'): sc.render.image_settings.media_type = 'VIDEO'
    sc.render.image_settings.file_format = 'FFMPEG'
    sc.render.ffmpeg.format = 'MPEG4'
    sc.render.ffmpeg.codec = 'H264'
    sc.render.ffmpeg.constant_rate_factor = 'LOW' if SMALL else 'MEDIUM'
    sc.render.ffmpeg.ffmpeg_preset = 'GOOD'
    sc.sequence_editor_create()
    return sc


def strips(sc):
    se = sc.sequence_editor
    return se.strips if hasattr(se, 'strips') else se.sequences


def add_frames(sc, folder, channel, start):
    files = sorted(f for f in os.listdir(folder) if f.endswith('.png'))
    s = strips(sc).new_image(name=os.path.basename(folder)[:60], filepath=os.path.join(folder, files[0]), channel=channel, frame_start=start)
    for f in files[1:]:
        s.elements.append(f)
    return s, len(files)


def new_effect(sc, **kw):
    try:
        return strips(sc).new_effect(**kw)
    except TypeError:
        kw['frame_end'] = kw['frame_start'] + kw.pop('length')
        return strips(sc).new_effect(**kw)


def render(sc, path, end):
    sc.frame_start, sc.frame_end = 1, end
    sc.render.filepath = path
    bpy.context.window_manager  # (keeps the context alive in -b)
    with bpy.context.temp_override(scene=sc):
        bpy.ops.render.render(animation=True, scene=sc.name)
    print('ENCODED', path, end)


clips = sorted(d for d in os.listdir(reel) if d.startswith(only) and os.path.isdir(os.path.join(reel, d)) and any(f.endswith('.png') for f in os.listdir(os.path.join(reel, d))))
# each clip on its own
for d in ([] if SMALL else clips):
    sc = scene_for(d)
    _, n = add_frames(sc, os.path.join(reel, d), 1, 1)
    render(sc, os.path.join(out, d + '.mp4'), n)

if not reel_too: sys.exit(0)
# the showreel: a black title card (1.5 s) before each clip
sc = scene_for('showreel')
frame = 1
for d in clips:
    card = int(FPS * 1.5)
    col = new_effect(sc, name='bg' + d[:8], type='COLOR', channel=1, frame_start=frame, length=card)
    col.color = (0.0, 0.0, 0.0)
    t = new_effect(sc, name='t' + d[:8], type='TEXT', channel=2, frame_start=frame, length=card)
    t.text = TITLES.get(d, d)
    t.font_size = 42 if SMALL else 56
    t.color = (0.92, 0.92, 0.92, 1.0)
    t.location = (0.5, 0.5)
    t.anchor_x = 'CENTER'; t.anchor_y = 'CENTER'
    frame += card
    _, n = add_frames(sc, os.path.join(reel, d), 1, frame)
    frame += n
render(sc, os.path.join(out, 'CrimsonVeil_showreel_540p.mp4' if SMALL else 'CrimsonVeil_showreel.mp4'), frame - 1)
