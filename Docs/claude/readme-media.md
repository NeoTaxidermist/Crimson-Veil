# README media and the showreel (v0.193.0)

The user wanted "everything recorded anew so I can show it to someone": the hero's moves and attacks, the scarf turning
into every weapon and back, every enemy and boss moving and attacking. Tools are in `Tools/media/`. Their work folder is
`%TEMP%\cv_media`, not the repo.

## Recording (Unity, PlayMode)
- `TempShowreel.cs.txt` (showreel clips) and `TempReadmeMedia.cs.txt` (GIF clips, portraits, world shots) are PlayMode tests.
  Copy one into `Assets/_CrimsonVeil/Tests/PlayMode/` as `.cs`, run it, then **delete it again; it must not be committed**.
- Frames: `Time.captureFramerate = 30`, after `WaitForEndOfFrame` render a clone of `Camera.main` (scripts and
  AudioListener off) into a RenderTexture, then `ReadPixels`, then a PNG per frame. It is the game's own look, InkGrade included.
- The hero is scripted:
  - `ScriptedInput` goes to `PlayerController.InputSource` and also into `VeilController`'s private `input` field (reflection);
  - destroy `PlayerInputReader` and `Unlock` every form;
  - each frame, `health.Model.Restore()` keeps him alive.
- Creatures: spawn the prefab under an inactive holder, then unparent it and set it active (`Spawn`).
- Bosses: find the `IBoss` in their room.
- Camera:
  - lerp it to the focus (0.15 per frame) and snap it on frame 0, otherwise the first second is off-subject;
  - for falls use 0.6, or the hero leaves the frame.
- Portraits are framed by renderer bounds (`Framed`). Skinned bounds are loose (a 2 m wraith reads 3.8 m), so a `fit`
  factor below 1 is needed. Skip renderers taller than the creature, such as the hanged man's rope.
- **ButcherRoom has an invisible ceiling over part of the floor.** A 10 m deck under it is useless: the hero walks on the
  ceiling. `M02_Drops` finds open sky with upward raycasts first.

## Encoding (no ffmpeg, no PIL on the machines)
- MP4: Blender's built-in ffmpeg, headless:
  ```
  blender -b -P Tools/media/encode.py -- <reel> <out> [prefix|small]
  ```
  - Set `image_settings.media_type = 'VIDEO'` **before** `file_format = 'FFMPEG'` (Blender 5.x), otherwise the enum is not found.
  - Each clip becomes its own MP4, plus a showreel with 1.5 s black title cards (COLOR + TEXT strips; Czech titles in `TITLES`).
  - `small` makes only the showreel, at 960x540 with crf LOW. It comes to about 25 MB: under the 30 MB file limit of
    Remote Control and fit for git. That copy is `Docs/video/CrimsonVeil_showreel.mp4`. The full 1280x720 one is 65 MB
    and is not committed.
- GIF: `gif.ps1` is a C# GIF89a encoder through `Add-Type` (System.Drawing):
  - one median-cut palette of 255 colours per clip;
  - unchanged pixels become transparent index 255, so the static background compresses;
  - LZW, a NETSCAPE loop, every 2nd frame (15 fps), 400 px wide.
- `todocs.ps1` writes every GIF to `Docs/moves`, portraits to `Docs/enemies` (creatures 360x360, bosses 600x450) and the
  world shots to `Docs/hero.jpg` and `Docs/world/1-4.jpg`.

## Checking
Run `sheet.ps1` / `sheetdir.ps1` / `overview.ps1` (contact sheets) and look at every clip before it goes into Docs:
- the hero swinging at air;
- a flyer at the edge of the frame;
- an empty frame while he falls;
- a portrait that is too close.
