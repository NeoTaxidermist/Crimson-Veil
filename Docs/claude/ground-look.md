# The ground's stone look and the grass's tones (v0.252.0)

The user, 2026-12-11: "A taky chci aby vylepsi textury travy a obecne terenu. Prijde mi to takove ploche. Tim myslim i
v te testovaci mistnosti." Before: the walkable rock a near-black slab with faint crack lines, the grass one black
cut-out, the test room and the six bosses' halls flat grey cubes before a flat grey backdrop.

## The ground: `_GROUND_ON` in `Shaders/Silhouette.shader`

A keyword variant (only materials that enable it pay for it: three more reads of baked textures).

- **Fitted stones.** The baked crack texture (`_CVCracks`, the distance to the nearest crack) is read as the joints
  between stones: `top = smoothstep(0, _GroundBevel, distance)` is a stone's level face with a bevelled rim. It is read
  again a little towards the moon (up and to its side, `float2(0.38, 0.92) * _GroundBevel`): `bump = top - topThere` is
  +1 on the rim that faces the moon and -1 where the stone lies in its neighbour's shade.
- **Washes.** One read of the baked grain at a broad scale: lighter and darker patches (`_GroundWash`).
- **The lip.** `under` = metres under the mesh's top (`(_GroundTopY - positionOS.y) * the object's y scale`). Light is
  added under the top edge (`_GroundLip`, falling off over `_GroundLipDepth`, with a long soft tail `_GroundLipTail`),
  cut by the stones' joints and shaded rims. A top face has no lip: `_EdgeLight` is its light (multiplied by the same
  stone tone, so a top shows its flags).
- **Depth.** `_GroundDeep` darkens down to `_GroundDeepDepth` metres under the top.
- **The face's plane.** The pattern is read in the face's own plane (x-z on a top, z-y on a side, x-y on a front).
  `_GroundBeds` stretches the stones on faces (0.75, 1.5: long flat stones, like beds); tops get even flags.
- **Who is ground.** `groundOn = saturate(_GroundAll + 1 - vertexAlpha)`. A `TerrainBlock`'s body flags itself with
  vertex alpha `ProceduralMeshes.GroundFlag` (0); `InkPlay.mat` is also worn by urns, plinths, posts and planks, whose
  meshes have alpha 1 and stay as they were. Plain cubes (the test room, the halls) have no vertex colours, so their
  materials set `_GroundAll` 1 and `_GroundTopY` 0.5 (a unit cube's top).
- The old crack lines (`_Cracks`) are not drawn where the ground look is on.

Values live in `LevelKitMaterials` (`GroundLook` struct): `PlayGround` (InkPlay), `TestGround` (TestBlock),
`TestWall` (TestBackdrop: great faint stones, no lip). `LevelKitMaterials.Get(true)` writes them to the `.mat` assets.
Scenes need no edit: the test room and every boss hall wear `TestBlock.mat` / `TestBackdrop.mat`, terrain bodies are
rebuilt at run time.

## The grass

`ProceduralMeshes.Grass`: 8 pieces a blade (`GrassSegments`; with 5 a leaning blade's joints turned 10 degrees and
showed as kinks, now under 7), drawn to a point, and vertex tones: `GrassToneAt(t)` from `GrassRootTone` 0.2 at the
root to 1 at the tip, each blade its own tone (one in six dry and pale), the edge turned from the moon
`GrassShadedEdge` 0.55 of the lit one. The grass of a top gets lighter from the front (0.62) to the back (1): three rows
until v0.253.0, one field since (`TerrainBlock.GrassOver`, see [grass-field.md](grass-field.md)). `GrassInk.mat` has `_VertexTint` 1 and its colour is the palest tip (`LevelKitMaterials.GrassTip`, 0.3; it was
0.02 for the whole clump). **Every mesh that wears GrassInk needs tones** - ferns and hanging roots got them; a mesh
without vertex colours would come out the palest grey.

## Pitfalls met

- **How dark the picture is.** A material value v comes out at roughly v x 255 in the game's picture (0.34 -> ~85,
  0.075 -> ~15, measured on a real screen grab and on the stills: they agree). So a tone of 0.02..0.13 is all black,
  and a multiply on near-black rock shows nothing: the rock's light has to be **added** (lip 0.14, rims 0.06).
  The first two rounds changed the numbers and nothing in the picture.
- **A soft relief from noise reads as water.** The first ground look took its relief from the baked grain read twice
  (beds of rock, embossed). On the test room's floor it looked like a sea, on its backdrop like a curtain. Stone needs
  crisp borders: the crack distance field gives them.
- **Stretched patterns on a top read as wood grain**: tops get an even pattern.
- `LevelKitMaterials.Get(true)` re-saves every kit material; after the shader gains properties each of them gets the new
  defaults written in. They are committed once (v0.252.0) so later runs leave no diff. Creature `*Body.mat` and
  `Art/Enemy/Motion/*.asset` changed by test runs are still restored, not committed.
- Play-mode tests cannot see the editor's material kit: `GroundLookPlayTests` builds its materials by hand with the
  same numbers.

## How to look at it

Local clip `TempReadmeMedia.M140_TerrainLook` (not committed): the test room, the ruins (also at +14, +30, +52, +80 m)
and the Butcher's hall, wide and close, then the test room and the ruins with the characters in ink. Before-stills of
v0.251.0 were kept in the session's scratchpad (`readme/terrain_before`).

## Not done, open

- Props (the altar, urns, plinths, posts) and the far layers of the ruins are as they were.
- A stone's face is even inside (only the material's grain); stones are irregular polygons, not dressed blocks.
- The cost on the phone was not measured (three more texture reads on the ground and, in the halls, on the whole
  backdrop). The grass has 8 pieces a blade instead of 5: 60 % more triangles (the ruins: 294 thousand instead
  of 183 thousand in the whole level, a part of it in view). Since v0.253.0 (a field instead of three rows):
  374 thousand, see [grass-field.md](grass-field.md).
- The user saw the grass (2026-12-12: it grew out of the side, sparse, in three strips; fixed in v0.253.0) and has
  said nothing of the stone yet. The whole PlayMode run waits for the approval of the look.
