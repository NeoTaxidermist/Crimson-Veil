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
- **A still on a shader's first draw shows the editor's placeholder.** The editor compiles a shader's variant in the
  background the first time it is drawn (`EditorSettings.asyncShaderCompilation`, on in this project) and draws a
  plain placeholder until it has it: under the game's grade one flat grey with the paper's grain (a spread of
  0.02 where the stones give over 0.1). After a switch of platform (an Android build) or an import of the shader
  every variant is new again. On 2026-12-12 the whole PlayMode, the first run after an APK build, failed in
  `ABlockOfTheTestRoom_IsFittedStone_...`, the first test to draw `_GROUND_ON`; alone, and in the targeted runs
  before the build, it passed.
  - `ShaderUtil.allowAsyncCompilation = false` round `Camera.Render()` does not help under URP (tried).
  - The tests draw the block once and wait while `ShaderUtil.anythingCompiling` (`GroundLookPlayTests.Drawn`).
  - To get the failing state back: `AssetDatabase.ImportAsset("Assets/_CrimsonVeil/Shaders/Silhouette.shader",
    ImportAssetOptions.ForceUpdate)`, then run the class. Before the fix 2 of 3, after it 3 of 3.
  - A new test that takes a still of a material it has just made needs the same wait.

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
  said of the stone on 2026-12-12 that its joins with the bricks do not sit right (below). The whole PlayMode ran
  on 2026-12-12 (v0.257.1): 352 of 353, the one failure the placeholder above.

## Stones and bricks: what does not sit (decided 2026-12-12, not begun)

The user: "Ale nejak mi nesedi ty prechody mez kameny a cihlamy. Jak bys to resil? Pouzivat oboje q neprovazovat?
Vylepsit provazani? Nebo treba v kazdem levelu jine?" On the recommendation below, the same evening: "Udelame to
co doporucujes, ale az zitra. Ted si to jenom zapis". So: step A, then step B, beginning on 2026-12-13. Nothing
is changed yet.

What is there, from the code and the stills:

- **Two patterns on one face that know nothing of each other.** The shader lays its irregular fitted stones on
  every vertex flagged as ground, and `ProceduralMeshes.Terrain` flags the whole mesh, the relief included (the
  loop over `b.col` after `TerrainRelief`).
  - Masonry (`TerrainStyle.Ruin`): staggered courses of bricks 0.48 m high and 0.7 to 1.3 m long stand proud of a
    darker mortar bed. The stones' joints run across the bricks' faces and through the bed, at their own angle.
  - Rock (`TerrainStyle.Rock`): the relief's slabs are boxes with straight edges and right angles (tilted up to 6
    degrees) on irregular stones: a dressed block stuck on a cliff.
- **Straight seams between blocks.** In the saved ruins 21 blocks are rock (2,660 square metres of front face:
  the ground and the large platforms) and 45 masonry (821: the walls and the small platforms). 17 pairs of a rock
  block and a masonry one touch or overlap, 10 of them side by side, 7 one on or in the other. At each of them one
  pattern stops on a straight line and the other begins.

The options, in the user's order, and what was recommended (2026-12-12):

- **Both, not interlinked**: a face carries one pattern. Masonry without the shader's stones (the bricks are the
  stones; the lip's light, the washes and the shade with depth stay), rock without boxes (irregular proud stones,
  or none). The seams between blocks stay straight.
- **Better interlinking**: the above, and the joins worked: where masonry meets rock its last bricks stand in
  teeth (alternately long and short, some missing), with rubble at the foot, so that the wall reads as built
  into the rock.
- **A different one in each level**: a level's blocks all rock or all masonry. The ruins need both (the ground is
  rock, what was built is masonry), so there it would only hide the question.
- **Decided, as recommended:** the first as step A (the most for the least work: it removes what looks wrong on
  every face), then the second as step B for the 17 joins; the third as a rule for later levels (each with one
  leading material), not as the fix.
- **How to go about it:**
  - Before anything: stills of the faces as they are, in true colours and in ink, close and at the game's zoom
    (the local clip `TempReadmeMedia.M144_Ivy` shoots every view without the ivy too). One sheet of today's
    state is `C:\_ClaudeAI\unity\shots\kameny_a_cihly_ted.png`.
  - Step A, masonry: the shader's stones off on `TerrainStyle.Ruin` blocks. `groundOn` is `1 - vertex alpha`, so a
    half value would only fade the whole look: the mesh needs a second flag of its own (another channel) for
    "ground without stones". The lip's light, the washes and the shade with depth stay; a brick keeps its tone.
  - Step A, rock: no boxes. Irregular proud stones (or none), their depth still within `ReliefProud`, so that the
    ivy and the hanging roots keep lying over them.
  - Then stills before and after to the user, and only after their word step B (teeth of bricks into the rock,
    bricks missing, rubble at the foot) on the 17 joins.
  - Look work: targeted tests only (`GroundLookPlayTests`, the terrain's and the ivy's EditMode tests); the whole
    PlayMode when the user approves the look.
- What would be touched: the `_GROUND_ON` part of the shader (a way to switch the stones off on a block, e.g. a
  second value of the vertex flag), `TerrainRelief`, `TerrainBlock`, `GroundLookPlayTests` and the terrain's
  EditMode tests; the ivy and the hanging roots lie over the relief (`ReliefProud`) and have to follow it.
