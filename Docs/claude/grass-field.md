# The grass is a field on the top; nothing grows out of a front face (v0.253.0)

The user, 2026-12-12: "Ta trava vyrusta divne z boku prostredi. A je si necridka a jen ve trech pruzich."

## What was wrong (measured in the saved `Prototype_Ruins`)

- **Three rows.** `TerrainBlock.GrassRows` grew three flat rows a block: the front one on the lip itself
  (z = -depth/2 + 0.12, its roots sunk 12 cm, its blades 15 cm each way in depth), a middle and a back one. 37 blades
  to a metre of breadth. A tenth of the front row's blades stood before the front face.
- **The foreground's plants.** 80 of the level's 81 foreground clumps (`GrassProp`) and all 20 foreground ferns hung
  over the front face, up to 26 cm under the top: `GroundAnchor` rooted them 10 cm behind the face with a `sink` of
  0.1-0.26 m, and their feet reach 14-15 cm from their origin.
- **The hanging roots** of a block began 12 cm under its lip and wandered 5 cm each way in depth: on the face they
  showed as dashes that began in the middle of the stone and broke off where they dipped into it.
- **Why only now:** since v0.252.0 the stone under the top edge is lit and the grass is paler. On the old black rock
  none of this could be seen.

## What there is now

- **`ProceduralMeshes.GrassField(seed, GrassPatch)`**: one tuft (2-4 blades, fanning out, the outer ones shorter) in
  every cell of an even grid, anywhere in its cell, so no metre is bare and no row shows. Rooted `GrassRootSink` 3 cm
  under the top between `frontZ` and `backZ`. Lower and darker at the front (tone 0.62), 1.4 times taller and lighter
  (1.0) at the back; 0.6 of its height within 0.7 m of where the hero walks (`pathZ`: the world's z 0 in the top's own
  coordinates); tapering at the top's ends. A blade is bent from as many pieces as its lean needs
  (`GrassSegmentsFor`, 4-8, no joint over 6.5 degrees), so a straight blade costs half of a leaning one.
- **`TerrainBlock.GrassOver(seed, width, depth, density, height, pathZ, piece)`** grows it over a top in pieces no
  broader than 8 m (`Grass0`, `Grass1`, ...). Its numbers are the block's constants: `GrassLipInset` 0.15 (the first
  roots stand this far behind the lip), `GrassBackInset` 0.2, `GrassTuftsPerDensity` 0.68, `GrassBackHeight` 1.4,
  `GrassPathHeight` 0.6, `GrassPathHalf` 0.7, `GrassPieceWidth` 8, `GrassFrontTone` 0.62, `GrassBackTone` 1.
  `GrassRows` is gone.
- **`HallGrass`** (the switch in the bosses' halls) grows the same field: `Pieces` instead of `Rows`, five pieces over
  a floor 40 m long. Its seed 53 was chosen for the rows and no longer matters.
- **`GroundAnchor`**: a Foreground plant stands at the front face + `LipMargin` 0.08 + its own `FootReach()` (the
  nearest of its mesh's vertices lower than `FootHeight` 0.3 above its origin), sunk `RootSink` 0.03. Feet measured on
  the kit's prefabs (lowest point / reach towards the camera): Grass 0.000 / 0.136, Fern -0.013 / 0.152,
  Bramble -0.002 / 0.084, Weeds -0.002 / 0.043, LeafPile -0.080 / 0.667. The five prefabs carry `sink` 0.03.
- **`PrototypeSceneBuilder`** places the foreground's grass and ferns at `gy - GroundAnchor.RootSink`.
- **Hanging roots** (`ProceduralMeshes.HangingRoots`, the block's `Roots` part): from the lip itself (the part at
  y 0, 1 cm before the face) and only away from the face in depth, never into it.

## Numbers

- Density 12 (a block's default): about 8 tufts and 24 blades to a square metre, about 85 blades to a metre of a top
  4 m deep (the rows: 37).
- The ruins: 66 blocks, 49 with grass, 416 m of it; 73 pieces, 312 thousand triangles (the largest piece 7 666
  vertices). With the clumps (45 thousand), the ferns (9 thousand) and the roots (8 thousand): 374 thousand, where
  v0.252.0 had 294 thousand. A part of it is in view at a time.
- A boss's hall with its grass on: 3 444 blades, 30 thousand triangles (the rows: 1 480 blades, 24 thousand).

## Pitfalls met

- **A saved scene keeps each anchor's `sink` and place.** Changing the rule in `GroundAnchor` moves nothing by
  itself: the ruins were re-snapped by editor code (the 101 foreground anchors of grass and ferns got `sink` 0.03,
  all 114 foreground plants were snapped again; the most a plant moved was 18 cm in depth and 23 cm up).
  `GrassFieldTests.InTheRuins_AsSaved_NoPlantOfTheForeground_HangsOverAFrontFace` holds the saved scene to it.
- **A block's generated children are not saved.** To measure the terrain's grass in the editor, call `Rebuild()` on
  each `TerrainBlock` of the opened scene first (the saved scene shows only the props' meshes).
- **Tests that knew the rows** by name (`GrassFront`, `Rows`, "three rows") had to follow: `DecorationPlacementTests`,
  `LevelKitTests`, `GroundLookTests`, `HallGrassTests`, `HallGrassPlayTests`.
- The foreground's clumps all stand right behind the lip (that is what Foreground means for a plant), so the tallest
  blades of a picture are at its lip. With 81 clumps over 416 m they do not read as a row.

## How to look at it

Local clips in `TempReadmeMedia` (never committed): `M141_GrassField` (the ruins wide, close and at the lip, four more
places, a ledge from below, the ink) and `M142_HallGrassField` (the Butcher's hall with its grass on). The stills of
v0.252.0 from `M140_TerrainLook` are the "before".

## Not done, open

- The cost on the phone was not measured (see the backlog: "Nova zeme a trava: zmerit cenu na telefonu").
- The whole PlayMode run waits for the user's approval of the look (v0.251.0 - v0.253.0).
- Whether the field's density and heights are what the user wants: `GrassTuftsPerDensity`, `GrassBackHeight`,
  `GrassPathHeight` are the three numbers to turn.
