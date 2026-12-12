# Grass in the bosses' halls – a switch for trying the look (v0.250.0)

The user, 2026-12-11: "dej mi volitelnou moznost zapnout travu v mistostech bosu. Potrebuju mit moznost to ted pro
testovani designu zapnout a vypnout i ma telefonu." It is a **design test**, not a decided look: the user will say
whether the halls keep the grass. Until then it is off by default.

**2026-12-11, the user, asked whether the grass stays: "Zatim nechat".** The switch stays as it is for now (off by
default, nothing made permanent, nothing removed); the final word comes later.

**Since v0.253.0 the halls' grass is one field over the whole floor**, not three rows (`TerrainBlock.GrassOver`,
`HallGrass.Pieces`; five pieces, 3 444 blades, 30 thousand triangles; nothing hangs over the front lip). Where this
note speaks of rows, of `GrassRows` or of a front row over the lip, read [grass-field.md](grass-field.md) instead.
Seed 53 no longer matters: a tuft stands in every cell of the grid whatever the seed.

## What there is
- **The switch:** the pause menu of a boss's room has a sixth button, **Tráva: vypnutá / Tráva: zapnutá**
  (`PauseMenu.Grass`, `ToggleGrass`, `GrassLabel`), between Nastavení and Hlavní menu. A press grows or clears the grass
  at once, the game still paused, and keeps the choice (`PlayerPrefs`, `CrimsonVeil.Settings.BossGrass`). It is a
  plain UI button, so a finger presses it on the phone (the touch controls have a pause button). One choice for all
  six rooms. The button is shown only where the scene has a `HallGrass` (`PauseMenu.Open` looks for one and puts the
  column 50 px lower, clear of the title).
- **The setting:** `GameSettings.BossGrass` / `SetBossGrass(bool)` – not on the settings' pages and not in
  `GameSettings.Snapshot` (Uložit / Zrušit do not touch it): saved the moment it is set, `GameSettings.Changed` raised.
  `Load` reads it, `BeginTests` puts it off.
- **The grass:** `World/HallGrass.cs` on each room's `PlagueHall`. On `OnEnable` and at every `GameSettings.Changed`
  it grows or clears. It finds the child `hall floor` (a cube 40 x 6 x 4, its top at y = 0) and grows over its top
  the three rows a level's ground has – `TerrainBlock.GrassRows(seed, width, depth, density, height, row)`, taken out
  of `TerrainBlock.Rebuild` for this, the block's own grass unchanged – in the levels' material `Materials/GrassInk.mat`
  (ink black, sways in the wind in the shader). Density 12 blades a metre and height 0.6 m are a `TerrainBlock`'s
  defaults. About 1 480 blades, 15 thousand triangles, three draw calls. Only drawn: no collider, nothing reads it.
- **Seed 53**, chosen: a row's blades are placed with `System.Random`, and the three rows' seeds are neighbours, so
  their thin places fall together. Seed 7 left a metre nearly bare (one blade in the back row, 14 in all three where
  37 is the mean); of the first sixty seeds 53 is the most even (no metre of a row under five blades). A test holds it.
- **In the rooms:** `ChapterScenes.BossRoomPaths` (the six), `GrassMaterialPath`, and menu **Crimson Veil → Add Grass
  Switch To Boss Rooms** (`AddGrassToBossRooms`), which adds the component to each room as it is – 17 lines a scene,
  nothing else moved. `BuildBossRoom` adds it to a room built anew.

## What was seen on the stills (both looks, all six rooms, the Reaper's waves in it)
- The front row hangs a little over the floor's front lip (roots up to 12 cm under the top), as on a level's block.
- The front and middle rows stand in front of the hero and cover his shins and a boss's feet, as in the levels.
- **In the ink the Reaper's hands are hard to tell from the grass** (black on black; only their crimson nails stand
  out). In the true colours the grey bone reads well. The crack's red line on the floor shows through the blades.
- The gravestones (1.15-1.5 m) stand well over the grass (0.6-0.85 m).

## Stills and tests
- Local clips in `TempReadmeMedia` (never committed): `M128_HallsGrass` (six rooms, off and on, both looks),
  `M126_ReaperWavesGrass`, `M127_ReaperWavesGrassInk` (his waves in the grass), `M129_PauseGrass` (the pause menu at
  1920 x 1080 and 2400 x 1080).
- `Tests/EditMode/HallGrassTests` (5), `Tests/PlayMode/HallGrassPlayTests` (3).

## When the user decides
- **Keep the grass:** make it the halls' own (no switch), or keep the switch as a setting on the Obraz page. Then look
  at the hazards that lie on the floor (the Reaper's hands in the ink, the other bosses' warnings on the floor, the
  crimson drops) and at the phone's frame time with it.
- **Drop it:** remove `HallGrass`, the button, `BossGrass`, the six scenes' components and the tests;
  `TerrainBlock.GrassOver` stays (the levels' blocks grow their grass with it).
