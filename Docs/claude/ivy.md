# Ivy on the blocks' front faces (v0.255.0)

The user, 2026-12-12: "Muzem udwlat u nejake popinave veci na bok tech kamenych bloku? Neco jako brectan?"
The look is not judged by the user yet.

## What there is

- **`ProceduralMeshes.Ivy(seed, outline, width, height, IvyLook)`** (`ProceduralMeshes.Ivy.cs`): one mesh for a block's
  front face, in the face's plane (x along the block, y 0 at the lip and negative down, z a little before the face).
  - The lip is cut into stretches `IvyPlantBreadth` 1.6 m long; each carries a plant with the chance `cover`. All the
    random numbers of a stretch are drawn whether it gets a plant or not, so a block's plants stay where they are when
    its cover changes.
  - A plant: 2-4 leaders side by side over the lip (a curtain over the edge, not a fan from one point), the middle
    ones the longest, each wandering down in steps of `IvyStep` 8 cm and forking (a leader, branches, twigs). A stem
    keeps `IvyInset` 7 cm inside the face's outline (`TerrainOutline`): where it would leave the face it turns down,
    then stops.
  - Leaves on both sides of a stem, pointing out and a little down, larger near the lip and on the leaders, smaller
    towards a stem's end and down the face. A leaf is six vertices and four triangles: foot, lobe, notch, tip, notch,
    lobe. None is drawn over the lip or off the face.
  - uv.y of a leaf's vertices is `IvyLeafMark` (2), a stem's 0..1 along it: tests and tools tell them apart by it.
- **Depth:** `IvyProud(y, look)`: 2 cm before the face at the lip, over the face's proud stones lower down
  (`ReliefProud(style, roughness)` + 3 cm, reached 28 cm under the top: the highest corner of a tilted slab is 29 cm
  under it). Each vertex of a leaf takes its own depth, so a leaf that begins at the lip and ends over a slab lies
  over it. The block's hanging roots take the same depth (`HangingRoots(..., face)`): until now a long root ended
  behind the first slab it met.
- **Tones:** vertex colours for the grass material (`GrassInk`, `_VertexTint`), which multiply its colour **in linear
  light**: 3 is about 1.7 times as bright on the screen, not three times. Leaves 2.2-3.6 (`IvyLeafDark`,
  `IvyLeafLight`), the half towards the moon (+x) lighter, the foot dark; stems 0.12. At the grass's own tones
  (0.4-1) the ivy could not be told from the stone: the grass stands black before the light behind it, the ivy lies
  on dark stone and has to be lighter than it. `mesh.SetColors(List<Color>)` keeps values over 1.
- **Wind:** only the leaves move (`IvyLobeWind` 0.22, `IvyTipWind` 0.3 in uv2.y; the shader squares it): in the
  strongest gust a leaf's tip is carried about 2 cm, a stem not at all.
- **`TerrainBlock.ivy`** (0..1, `DefaultIvy` 0.4): the cover; the part `Ivy` of `__Generated`, in the grass material,
  at the front face. None on a block lower than `IvyLowest` 0.8 m or narrower than `IvyNarrowest` 1.2 m. Leaders
  reach `IvyReach` 1.9 m down, `IvyWallReach` 2.8 m on a block at least `IvyWallFrom` 6 m high, never more than
  0.85 of the block's height. `IvyLookOf(style, roughness, height, cover)` puts the numbers together.

## Numbers (the saved `Prototype_Ruins`)

66 blocks, 48 with ivy, 57,310 triangles (the level's grass and plants had 374 thousand). Not measured on the phone.

## Traps

- **A new serialized field and the kit's prefabs.** A field a prefab's file leaves out is filled in when the prefab is
  imported, from what the script says that day, and stays so in the Library until the prefab is imported again:
  changing the initializer from 0.35 to 0.4 changed nothing in the level, and another computer (or a clean Library)
  would have shown a different level. `Cliff`, `Ledge`, `Platform` and `Wall` now carry `ivy: 0.4` in their files
  (`IvyTests.TheKitsBlocks_CarryTheirIvyWrittenDown`). To change the default: change `DefaultIvy` and write it into
  the four prefabs (`SerializedObject` + `PrefabUtility.SaveAsPrefabAsset`).
- **Tones are linear.** See above; the first two tries (0.42-0.85, then 0.95-1.5) were invisible on the stone.
- **Stills:** the local clip `TempReadmeMedia.M144_Ivy` shoots every view twice, without the ivy and with it
  (the `Ivy` parts switched off and on), in true colours and in ink.

## Open

- The user has not seen it. Offered: a few crimson leaves among the grey ones (the level's only colour is crimson;
  not done, the ivy is all ink).
- The bosses' halls have no terrain blocks, so no ivy. The test room has one wall of the kit (2 m broad, 10 m high):
  its one stretch of lip happens to be bare.
