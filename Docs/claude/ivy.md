# Ivy on the blocks' front faces (v0.255.0, darker in v0.256.0, round leaves in v0.257.0)

The user, 2026-12-12: "Muzem udwlat u nejake popinave veci na bok tech kamenych bloku? Neco jako brectan?"
- On the first version (v0.255.0: pale grey leaves of three lobes, six vertices each, on thick stems):
  "Brectan tmavsi a hezci."
- On the second (v0.256.0: a polygon of five lobes, ten triangles, each half of the leaf its own tone):
  "Tak to oprav. Nechci aby byli hranate"
- v0.257.0 answers that. The user, 2026-12-12: "Jo brectan v pohode." The ivy is approved as it is.

## What there is

- **`ProceduralMeshes.Ivy(seed, outline, width, height, IvyLook)`** (`ProceduralMeshes.Ivy.cs`): one mesh for a block's
  front face, in the face's plane (x along the block, y 0 at the lip and negative down, z a little before the face).
  Two submeshes: 0 its stems and the leaves' stalks, 1 the leaves' cards.
  - The lip is cut into stretches `IvyPlantBreadth` 1.6 m long; each carries a plant with the chance `cover`. All the
    random numbers of a stretch are drawn whether it gets a plant or not, so a block's plants stay where they are when
    its cover changes.
  - A plant: 2-4 leaders side by side over the lip (a curtain over the edge, not a fan from one point), the middle
    ones the longest, each curving down in steps of `IvyStep` 8 cm and forking (a leader, branches, twigs). Its bend
    changes little from step to step, so it curves and does not zigzag. A stem keeps `IvyInset` 7 cm inside the
    face's outline (`TerrainOutline`): where it would leave the face it turns down, then stops.
  - Leaves on both sides of a stem, each on a short stalk and hanging with its tip to the ground; larger near the
    lip and on the leaders, smaller towards a stem's end and down the face.
- **The leaf (v0.257.0) is a card with its shape cut out of it**, like the maple leaves of the trees.
  - `IvyLeafEdge(degrees)`: the outline as a radius from the leaf's middle (`IvyLeafMiddle`, in a square -1..1 with
    the tip up). Five smooth swells (the tip, the side lobes at `IvyLeafSideLobe` 70 degrees, the foot lobes at
    `IvyLeafFootLobe` 150) on a base of 0.62, a notch at the foot: shallow bays, a heart-shaped foot, no corner. The
    leaf fills 0.64 of its box (the polygon of v0.256.0: half).
  - `IvyLeafAlpha(x, y)` is that shape for the texture (a soft ramp across the edge; the shader cuts at a half) and
    `IvyLeafVeins(x, y)` its veins: pale lines (up to `IvyVeinTone` 1.5 times the leaf's tone) from the foot into each
    lobe. `LevelKitMaterials` writes both into `Materials/IvyLeaf.png` (alpha the shape, colours the veins).
  - The mesh: `IvyLeafVertices` 11 a leaf: its stalk (3, in submesh 0) and the two halves of its card (4 + 4, in
    submesh 1, the card's uv 0..1 across the texture). Five triangles a leaf (v0.256.0: nine). The card is flat, as
    far before the face as the face needs at the card's lowest point, its far end 9 mm further off.
  - `uv2.x` of a leaf's vertices is `IvyLeafMark` (2), a stem's 0: tests and tools tell them apart by it.
  - None is drawn off the face (its tip and its four lobes are tried against the outline); one that would stand
    over the lip hangs that much lower.
- **The leaves' material `IvyLeafInk`** (`LevelKitMaterials.ivyLeaf`): the grass's ink (same colour, vertex tones,
  wind) with `_ALPHACLIP_ON` (the shape) and `_ALBEDO_ON` with `_AlbedoInk` 1 (the veins as light and shade only).
  `LevelKitMaterials.InkedGrey(multiple)` gives the grey to write into a texture for the ink to come out so many
  times as light (the shader: `lerp(0.45, 1.8, saturate(lum * 1.6))`, the texture is sRGB).
- **`TerrainBlock.ivyLeafMaterial`**: the block's `Ivy` part has two materials (`grassMaterial`, `ivyLeafMaterial`).
  A block without the leaves' material grows no ivy. `LevelKitFactory.Terrain` sets it.
- **Depth:** `IvyProud(y, look)`: 2 cm before the face at the lip, over the face's proud stones lower down
  (`ReliefProud(style, roughness)` + 3 cm, reached 28 cm under the top: the highest corner of a tilted slab is 29 cm
  under it). The block's hanging roots take the same depth (`HangingRoots(..., face)`).
- **Tones:** vertex colours (`_VertexTint`), which multiply the material's colour **in linear light**: 3 is about 1.7
  times as bright on the screen, not three times. Measured on the stills, the stone of a face is 0.5 to 1.2 of that
  colour (grey 30-55 of 255).
  - The moon's light falls across a leaf (`IvyMoon`, up and to +x). Its edge turned from the moon is ink
    (`IvyLeafShadeDark` 0.12 to `IvyLeafShadeLight` 0.26); its edge to the moon is `IvyLeafLitBack` 0.55 on a leaf at
    the back and `IvyLeafLitFront` 1.9 on one in front. Between them the tone falls smoothly: the two halves of the
    card share the midrib's tone (`IvyLeafRib` 0.3 of the way from the dark edge to the lit one). Behind the foot the
    leaf is `IvyLeafHeart` 0.7 as light as at its far end.
  - Stems 0.12. `mesh.SetColors(List<Color>)` keeps values over 1.
  - Measured at the game's zoom (stills with and without the ivy): the ivy darkens about 90 % of the pixels it
    covers, from grey 33 to 15. It is a dark shape on the stone, not a light one.
- **Wind:** only the leaves move: the far end of a card has `IvyTipWind` 0.3 in uv2.y, its near end and the stems 0
  (the shader squares it): in the strongest gust a leaf's tip is carried about 2 cm. Checked by look: two stills
  0.6 s apart, their difference shows the leaves' edges and veins and no stem.
- **`TerrainBlock.ivy`** (0..1, `DefaultIvy` 0.4): the cover; the part `Ivy` of `__Generated` at the front face. None on
  a block lower than `IvyLowest` 0.8 m or narrower than `IvyNarrowest` 1.2 m. Leaders reach `IvyReach` 1.9 m down,
  `IvyWallReach` 2.8 m on a block at least `IvyWallFrom` 6 m high, never more than 0.85 of the block's height.
  `IvyLookOf(style, roughness, height, cover)` puts the numbers together.

## Numbers (the saved `Prototype_Ruins`)

66 blocks, 48 with ivy. v0.257.0: 7,204 leaves, 58,558 triangles (28,816 of the cards, 7,204 of the stalks, 22,538
of the stems). v0.256.0: 6,248 leaves, 78,882 triangles. v0.255.0: about 8,665 leaves, 57,310 triangles. The level's
grass and plants have 374 thousand. `IvyTests` holds the ivy under 90 thousand. Not measured on the phone; the cards
are cut-out (alpha-tested) surfaces, which a phone's GPU likes less than plain triangles.

## Traps

- **A new serialized field, the kit's prefabs and blocks kept in a scene.** A field a prefab's or a scene's file
  leaves out is filled in when the file is imported or loaded, from what the script says that day: for a number its
  initializer (changing 0.35 to 0.4 changed nothing in the level until the prefabs were imported again), for a
  material nothing - and a block without `ivyLeafMaterial` grows no ivy. `Cliff`, `Ledge`, `Platform` and `Wall`
  carry `ivy: 0.4` and `ivyLeafMaterial` in their files, and so does the one block the ruins keep in the scene itself
  (not an instance of a prefab): `IvyTests.TheKitsBlocks_CarryTheirIvyWrittenDown` and
  `BlocksKeptInAScene_CarryTheLeavesMaterialWrittenDown`. A new field: write it into those five files (a line after
  `grassMaterial:` in the block's document, or `SerializedObject` + `PrefabUtility.SaveAsPrefabAsset`).
- **Tones are linear.** See above; the first two tries (0.42-0.85, then 0.95-1.5) were invisible on the stone.
- **One pale tone all over reads as paper.** v0.255.0's leaves (2.2-3.6, flat) were seen, but looked like grey
  paper stuck on the wall, and the user asked for darker ones.
- **A hard line down the leaf makes it two shards.** In v0.256.0 each half of a leaf had its own tone. On the stone
  often only the dark half was seen: a half leaf with a straight side. With the round outline the leaves still read
  as shards from the game's distance until the tone fell smoothly across the leaf.
- **Deep bays read as a star.** Bays cut in to half the lobes' reach (the first round outline: 0.52 of the tip's)
  read as a star from a few metres; they are now 0.61 to 0.66, the notch at the foot 0.51.
- **Two wrappers of one asset.** `LevelKitMaterials.Get()` keeps its materials in a static; the object a renderer
  hands out for the same asset can be another managed wrapper (same instance id). Compare with `Assert.AreEqual`
  or `==`, not `Assert.AreSame`.
- **`_WIND_ON` is not a keyword of the shader.** `LevelKitMaterials.Wind` enables it, but Silhouette reads the float
  `_Wind`; `IsKeywordEnabled("_WIND_ON")` is false.
- **Stills:** the local clip `TempReadmeMedia.M144_Ivy` shoots every view twice, without the ivy and with it
  (the `Ivy` parts switched off and on), in true colours and in ink, and one close view twice 0.6 s apart for the
  wind. Scratchpad tools of the session (not in the repository): the difference of two stills as a picture, and the
  ivy's mean grey against the stone under it.

## Open

- Nothing waits on the look: the user approved v0.257.0. From the game's distance the ivy is dark on dark stone
  and inconspicuous; should that be wanted otherwise one day, the levers are `IvyLeafLitFront` / `IvyLeafLitBack`
  (lighter leaves) and `DefaultIvy` (more plants). Offered earlier: a few crimson leaves (not done, not asked for).
- The whole PlayMode ran after the approval (v0.257.1): 352 of 353. The one failure was not the ivy's: a still of
  the ground taken while the editor was still compiling the shader, see [ground-look.md](ground-look.md).
- Not measured on the phone (the cards are alpha-tested).
- If the face's relief changes (see the stones and bricks in [ground-look.md](ground-look.md)), the ivy's depth
  over it (`IvyProud`, `ReliefProud`) has to follow.
- The bosses' halls have no terrain blocks, so no ivy. The test room has one wall of the kit (2 m broad, 10 m high):
  its one stretch of lip happens to be bare.
