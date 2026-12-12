# Ivy on the blocks' front faces (v0.255.0, darker and prettier in v0.256.0)

The user, 2026-12-12: "Muzem udwlat u nejake popinave veci na bok tech kamenych bloku? Neco jako brectan?"
On the first version (v0.255.0: pale grey leaves of three lobes, six vertices each, sitting on thick stems) the
user said: "Brectan tmavsi a hezci." v0.256.0 answers that; its look is not judged by the user yet.

## What there is

- **`ProceduralMeshes.Ivy(seed, outline, width, height, IvyLook)`** (`ProceduralMeshes.Ivy.cs`): one mesh for a block's
  front face, in the face's plane (x along the block, y 0 at the lip and negative down, z a little before the face).
  - The lip is cut into stretches `IvyPlantBreadth` 1.6 m long; each carries a plant with the chance `cover`. All the
    random numbers of a stretch are drawn whether it gets a plant or not, so a block's plants stay where they are when
    its cover changes.
  - A plant: 2-4 leaders side by side over the lip (a curtain over the edge, not a fan from one point), the middle
    ones the longest, each curving down in steps of `IvyStep` 8 cm and forking (a leader, branches, twigs). Its bend
    changes little from step to step, so it curves and does not zigzag. A stem keeps `IvyInset` 7 cm inside the
    face's outline (`TerrainOutline`): where it would leave the face it turns down, then stops.
  - Leaves (v0.256.0) on both sides of a stem, each on a short stalk and hanging with its tip to the ground; larger
    near the lip and on the leaders, smaller towards a stem's end and down the face. Five lobes: the long one at
    the tip, one to each side, a small one each side of the foot, which they leave heart-shaped; cut in between.
    A leaf is `IvyLeafVertices` 15 vertices and 9 triangles: its stalk (two at the stem, one in the leaf's foot),
    then its left half (foot, the lobe at its base, a notch, the lobe at its side, a notch, the tip) and its right
    half the other way round. None is drawn off the face; one that would stand over the lip hangs that much lower.
  - uv.y of a leaf's vertices is `IvyLeafMark` (2), a stem's 0..1 along it: tests and tools tell them apart by it.
- **Depth:** `IvyProud(y, look)`: 2 cm before the face at the lip, over the face's proud stones lower down
  (`ReliefProud(style, roughness)` + 3 cm, reached 28 cm under the top: the highest corner of a tilted slab is 29 cm
  under it). Each vertex of a leaf takes its own depth, so a leaf that begins at the lip and ends over a slab lies
  over it. The block's hanging roots take the same depth (`HangingRoots(..., face)`): until now a long root ended
  behind the first slab it met.
- **Tones:** vertex colours for the grass material (`GrassInk`, `_VertexTint`), which multiply its colour **in linear
  light**: 3 is about 1.7 times as bright on the screen, not three times. Measured on the stills, the stone of a
  face is 0.5 to 1.2 of that colour (grey 30-55 of 255), so a leaf of one tone between 0.4 and 1.5 cannot be told
  from the stone. Since v0.256.0 a leaf is folded along its midrib and has both: the half turned from the moon is
  ink, darker than the stone (`IvyLeafShadeDark` 0.14 to `IvyLeafShadeLight` 0.32); the half turned to the moon
  (`IvyMoon`, up and to +x) is the stone's grey on a leaf at the back (`IvyLeafLitBack` 0.75) and a little lighter
  than the stone on one in front (`IvyLeafLitFront` 2). The leaf's heart, where the veins meet, is half as light,
  the notches darker than the lobes. Stems 0.12. `mesh.SetColors(List<Color>)` keeps values over 1.
- **Wind:** only the leaves move (`IvyLobeWind` 0.22, `IvyTipWind` 0.3 in uv2.y; the shader squares it): in the
  strongest gust a leaf's tip is carried about 2 cm, a stem not at all.
- **`TerrainBlock.ivy`** (0..1, `DefaultIvy` 0.4): the cover; the part `Ivy` of `__Generated`, in the grass material,
  at the front face. None on a block lower than `IvyLowest` 0.8 m or narrower than `IvyNarrowest` 1.2 m. Leaders
  reach `IvyReach` 1.9 m down, `IvyWallReach` 2.8 m on a block at least `IvyWallFrom` 6 m high, never more than
  0.85 of the block's height. `IvyLookOf(style, roughness, height, cover)` puts the numbers together.

## Numbers (the saved `Prototype_Ruins`)

66 blocks, 48 with ivy, 78,882 triangles since v0.256.0 (57,310 in v0.255.0, with more but simpler leaves; the
level's grass and plants have 374 thousand). `IvyTests` holds it under 90 thousand. Not measured on the phone.

## Traps

- **A new serialized field and the kit's prefabs.** A field a prefab's file leaves out is filled in when the prefab is
  imported, from what the script says that day, and stays so in the Library until the prefab is imported again:
  changing the initializer from 0.35 to 0.4 changed nothing in the level, and another computer (or a clean Library)
  would have shown a different level. `Cliff`, `Ledge`, `Platform` and `Wall` now carry `ivy: 0.4` in their files
  (`IvyTests.TheKitsBlocks_CarryTheirIvyWrittenDown`). To change the default: change `DefaultIvy` and write it into
  the four prefabs (`SerializedObject` + `PrefabUtility.SaveAsPrefabAsset`).
- **Tones are linear.** See above; the first two tries (0.42-0.85, then 0.95-1.5) were invisible on the stone.
- **One pale tone all over reads as paper.** v0.255.0's leaves (2.2-3.6, flat) were seen, but looked like grey
  paper stuck on the wall, and the user asked for darker ones. What makes a dark leaf readable is the contrast
  inside it (the two halves) and its outline, not its lightness against the stone.
- **A leaf's first shape was a spiky star.** Notches cut in to half the lobes' breadth (0.27 against 0.4 and 0.52
  of the leaf's length) read as thorns from a few metres. The lobes are now fuller (notches at 0.35 and 0.27,
  lobes at 0.42 and 0.56).
- **Stills:** the local clip `TempReadmeMedia.M144_Ivy` shoots every view twice, without the ivy and with it
  (the `Ivy` parts switched off and on), in true colours and in ink.

## Open

- The user has not seen v0.256.0. Offered: a few crimson leaves (the level's only colour is crimson; not done,
  the ivy is all ink).
- The bosses' halls have no terrain blocks, so no ivy. The test room has one wall of the kit (2 m broad, 10 m high):
  its one stretch of lip happens to be bare.
