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

## Stones and bricks: what does not sit (step A done in v0.258.0; step B built in v0.259.0, taken out in v0.260.0)

The user: "Ale nejak mi nesedi ty prechody mez kameny a cihlamy. Jak bys to resil? Pouzivat oboje q neprovazovat?
Vylepsit provazani? Nebo treba v kazdem levelu jine?" On the recommendation below, the same evening: "Udelame to
co doporucujes, ale az zitra. Ted si to jenom zapis". So: step A, then step B, beginning on 2026-12-13. Step A is
built ("Step A as built" below). Step B was built ("Step B as built") and taken out again on the user's word
("Step B taken out: straight seams again", the last part); what follows here is the state before them and
the plan.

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
    "ground without stones" (as built it is a half value after all, with the shader's `groundOn` doubled: below).
    The lip's light, the washes and the shade with depth stay; a brick keeps its tone.
  - Step A, rock: no boxes. Irregular proud stones (or none), their depth still within `ReliefProud`, so that the
    ivy and the hanging roots keep lying over them.
  - Then stills before and after to the user, and only after their word step B (teeth of bricks into the rock,
    bricks missing, rubble at the foot) on the 17 joins.
  - Look work: targeted tests only (`GroundLookPlayTests`, the terrain's and the ivy's EditMode tests); the whole
    PlayMode when the user approves the look.
- What would be touched: the `_GROUND_ON` part of the shader (a way to switch the stones off on a block, e.g. a
  second value of the vertex flag), `TerrainRelief`, `TerrainBlock`, `GroundLookPlayTests` and the terrain's
  EditMode tests; the ivy and the hanging roots lie over the relief (`ReliefProud`) and have to follow it.

### Step A as built (v0.258.0, 2026-12-13; the user: "tak se do toho pust")

One pattern a face. The seams between a rock block and a masonry one are still straight lines: that is step B.

- **Two ground flags in the vertex alpha** (`ProceduralMeshes.Terrain`, the loop over `b.col` at its end):
  - `GroundFlag` 0: ground with the shader's fitted stones. The rock's body, and every top (normal y over 0.7).
  - `GroundPlainFlag` 0.5: ground that is one stone already: every vertex of the relief (a brick, a coping
    stone, a stone standing proud of the rock) and masonry's faces (the bed the bricks lie in).
  - 1: no ground (urns, plinths, posts), unless the material says `_GroundAll` (plain cubes).
  - The shader: `groundOn = saturate(_GroundAll + (1 - a) * 2)`, so a half is full ground;
    `fitted = saturate(abs(a - 0.5) * 4 - 0.5)` is 1 at alpha 0 and at 1 and 0 round a half. `fitted` scales the
    joints' bump and lifts `top` to 1 (no dark joint); the washes, the lip and the shade with depth do not ask it.
  - No other mesh has a vertex alpha between 0 and 1 (checked: `Terrain` is the only place that writes one).
- **Masonry** (`TerrainRelief`, the Ruin branch). With the shader's stones gone, bare bed showed wherever no
  brick lay: a strip under the lip and the last 0.7 m over the foot. So:
  - A coping course under the lip: stones 1 to 1.9 m long from `CopingBelowTop` (0.05) down to the first
    course, proud by `CopingProud` (0.012) only. That is less than `TerrainBlock.FaceProudAtLip` (0.02), so the
    ivy and the hanging roots at the lip lie before it. It is the one piece of relief above `ReliefBelowTop`.
  - The courses go down to the face's foot (`FootAt`: the outline's lowest point at that x), the last brick cut
    to what is left (`MasonryLeast` 0.14, `MasonryFootClear` 0.04); under a floating block they follow its belly.
- **Rock** (`TerrainRelief`, the rest). `RockStone(seed, centre, w, h, tilt)` gives an outline of 8 to 10
  corners: a slab with every corner broken off, leaning ends, crooked long edges; convex, no corner sharper
  than `RockStoneBluntest` (95 degrees; if the crooked one fails, the plain octagon is returned). Built with
  `StonePoly`. A chip (a small `RockStone`) sits on a quarter of them.
  - Tried and thrown out on the stills: stones 0.3 to 0.7 m tall and up to 1.6 m long with deep dips read as
    blades. Now `h` 0.36 to 0.72, `w` at least 1.25 `h` and at most 1.3 m, dips up to 0.1 `h`.
  - A band's stones all hanging from its top line read as a string of beads: each now sits a random way down
    its band.
  - `ReliefProud` and `ReliefBelowTop` are as they were, so the ivy needed no change.
- **What it costs:** the terrain of the saved ruins went from 89,760 to 133,783 triangles (rock 54,640 to
  93,101: a stone of 8 to 10 corners is about 40 triangles, a box was 18; masonry 35,120 to 40,682) and from
  172,050 to 244,700 vertices. Not measured on the phone.
- **Tests:** `GroundLookTests` (the flags by part, `RockStone`'s shape, the coping and the courses to the
  foot), `IvyTests.TheFacesRelief_...` (knows the coping), `GroundLookPlayTests.AFaceThatIsOneStone_...` (a
  face flagged plain: spread of brightness along a strip 0.05 against 0.16 with joints; lip 0.53, middle 0.31,
  foot 0.23).
- **Stills:** the local clip `TempReadmeMedia.M145_StonesAndBricks` (never committed) shoots rock, masonry and
  four joins close and at the game's zoom, in true colours and in ink. The sheets before and after are
  `C:\_ClaudeAI\unity\shots\kameny_krokA_*.png`.
- **After it:** asked "Sedí vám vzhled kroku A?", the user answered "ano" (2026-12-13), and step B began.
  Masonry read very regular (step B's missing bricks break it); the tall walls are near black, as before.

### Step B as built (v0.259.0, 2026-12-13; the user: "ano")

**Most of this is gone again (v0.260.0, next part).** It is kept as the record of what was tried: the teeth,
the rock's part between them, the foundation, the fallen bricks and their constants are no longer in the
code. Still there: the missing bricks, the seam (closed otherwise now), finding the neighbours, the stamp.

The joins of rock and masonry are worked. All of it is geometry in the two blocks' own meshes; the shader is
untouched. The code is `ProceduralMeshes.TerrainJoins.cs` (the joins and the rock's part), the Ruin branch of
`TerrainRelief` (the masonry's part) and `TerrainBlock` (finding the neighbours).

- **A block is told what it meets:** `ProceduralMeshes.Terrain(..., TerrainJoins joins = null)`. Without joins
  it is built as if it stood alone. `TerrainJoins.Of(self, others, skip)` works them out from the blocks'
  boxes (`TerrainBox`: left, right, top, bottom, seed, style); everything in it is in the block's own space (x
  from its middle, y from its top). Two blocks touch within `Touch` (0.05 m).
- **Both blocks of a pair must agree without sharing state.** A `Teeth` record holds the masonry's end, the
  side, the masonry's seed and the heights **from the masonry's top**; `ToothRows(teeth)` gives the courses
  from that alone, with `Hash01(a, b, c)` in place of a random stream. The masonry lays its bricks by it, the
  rock fits its stones by it.
- **Teeth** (masonry beside rock, `Teeth`): a course's last brick stands out past the block's end, alternately
  long (`ToothLongLeast` 0.3 to `ToothLongMost` 0.62) and short (up to `ToothShortMost` 0.08); one course in
  five breaks the alternation and `ToothMissing` (16 %) lose their last brick. They run from `TeethBelowTop`
  (0.3) under the lower of the two tops down to `TeethOverRockFoot` (0.55) over the rock's ragged foot.
- **The rock's part** (`RockJoins`, and `clear` in `TerrainRelief`): no proud stone of its own in the strip the
  teeth lie in (`TeethStrip` 0.9 m) nor where masonry stands in it; a stone between the teeth in four courses
  of five, no prouder than `JoinStoneProud` (0.11); for a course without its last brick a stone that reaches
  0.12 to 0.32 m into the hole.
- **Foundation** (masonry standing on a rock's top over at least `FootingLeast` 1.2 m, `Footing`): bricks only
  from the lowest course whose foot is `FoundationLeast` (0.5) over the wall's foot; below, `RockStone`s 0.8 to
  1.5 m wide in the masonry's own mesh, dipping up to `FoundationDip` (0.1) over the rock's lip.
  - Tried and thrown out: boulders built by the **rock** before the wall's foot. Whatever a rock builds above
    its own top is `under = 0` to the shader, so as bright as its lip: pale stepping stones stuck on a black
    wall. In the masonry's mesh the same stones are shaded as the wall is.
- **Fallen bricks** (`Rubble`, the rock's): 4 to 7 boxes up to `RubbleLargest` (0.6) on the rock's top, in the
  corner where a wall's side rises from it or at the free end of a wall standing on it, within `RubbleFurthest`
  (1.7) of the wall and `RubbleDeepest` (1.3) of the front. Only where the top goes on for `RubbleRoom` (1.5)
  and no block stands there (`Free`).
- **Missing bricks:** `MasonryMissing` (6 %) of all bricks, by `Hash01(seed, row, n)`; never a join's last brick.
  This changes every masonry face a little.
- **The seam's cover** (`Seam`, any two blocks side by side, also of one make). A block's drawn side wanders
  `SideRelief` (2 cm) in and out of its box, so between two blocks there are slits up to 4 cm wide and as deep
  as the blocks. With the camera straight before one the pale haze behind shows through: on the close stills
  of the teeth, a white hairline in every bed joint on the seam (it was there before step B along whole
  seams). One of the two lays a strip of its own face over it: `SeamCover` (0.035) to each side, `SeamProud`
  (0.0015) off the face, from `SeamOverFoot` (0.5) over the higher foot to `SeamUnderTop` (0.03) under the
  lower top, if that is at least `SeamLeast` (0.3). Of two makes the masonry lays it, of one make the block on
  the left.
  - It is added before `body` is counted in `Terrain`, so it carries the face's own flag and tint.
  - `SeamProud` has to stay under every chamfer: the coping's begins 2 mm off the face (`CopingProud` 0.012
    less its bevel 0.01), a brick's 6 mm. At 6 mm and at 2 mm the cover lay level with them (tests found it).
- **Finding the neighbours** (`TerrainBlock.Rebuild`): the blocks of the same scene that are enabled, square
  (`Box()` is null for a block turned or scaled) and have their front within 2 cm of its own (`InItsPlane`).
  - `FindObjectsByType` also returns blocks that have not woken, so at level load every block is built once
    with full knowledge. Do not ask `isActiveAndEnabled` there: it is false before a block wakes.
  - In the game the answer is kept for the frame (`AllBlocks`): 66 searches took 12 ms in the editor.
  - `JoinsBuilt` is the stamp of the joins a block was built with, `JoinsNow()` of those it has. After its
    own build a block rebuilds the built neighbours whose stamp changed (`RefreshNeighbours`).
  - `TerrainJoins.Stamp()` must not depend on the order of the joins: Unity returns the blocks in no order
    that holds. A wall with rock on both its sides had another stamp after the level had loaded than while
    it did (the saved-ruins test found it). It is a sum of one hash a join.
  - In the editor `TerrainJoinWatcher` calls `Moved()` on a block whose position changed; that rebuilds it
    and the neighbours it left.
- **In the saved ruins:** 32 of the 66 blocks have joins (14 of them a seam's cover only). 9 joins with teeth
  (90 courses, 12 without their last brick), 3 foundations, 8 heaps of fallen bricks, 27 covered seams. Of
  the 17 pairs of rock and masonry, a rock lying on a wall (two) and a pair touching at a corner get nothing.
- **What it costs:** the terrain of the ruins has 133,212 triangles and 243,460 vertices (133,783 and 244,700
  before: the missing bricks take away more than the joins add). `JoinsNow()` of all 66 blocks takes 22 ms in
  the editor, where nothing is kept; building all 66 takes 525 ms there. Neither is measured in the game or on
  the phone.
- **Tests:** `TerrainJoinsTests` (EditMode, 10: the same teeth from both sides, their lengths and how many
  are missing, bricks out only along the join, the rock's stones clear of the teeth, the seam's cover, the
  foundation, the fallen bricks, blocks finding one another and the neighbour rebuilt, the saved ruins) and
  `LevelExtensionPlayTests.TheJoinsOfRockAndMasonry_AreBuiltAsTheLevelLoads`. In a test a stone is told from
  the cover by how proud it lies (`IsStone`).
- **Stills:** the local clip `TempReadmeMedia.M146_Joins` (never committed) shoots 26 views (side joins,
  foundations, fallen bricks, the rock lying on a wall, the game's zoom) in true colours and in ink. For a
  "before" set of views that did not exist yet, the step's files were stashed, the clip shot and the stash
  popped. The sheets before and after are `C:\_ClaudeAI\unity\shots\kameny_krokB_*.png`.
- **What still does not sit, or is not checked:**
  - Deep down a tall wall the faces are near black as before: teeth and stones can hardly be seen there.
  - Some fallen bricks are hidden by grass and props (the join at x 17).
  - A block's lower corner is cut off over its lowest half metre, and the cover begins above it: beside a
    neighbour that notch still shows the haze behind.
  - A block lying on a block has no cover over its (level) seam. A wall on rock has its foundation stones
    over it; no slit was seen on the stills, none was looked for along a level seam.
  - The plug wall at x -14 stands inside the rock, both fronts in one plane: nothing shows on the stills;
    whether it shimmers in motion is not checked.
  - The user saw step B on the stills only, and turned it down (next part).

### Step B taken out: straight seams again (v0.260.0, 2026-12-13)

On the sheets of step B before and after, the user: "Tyvlo to je jak pest na oko ty prechody". Asked how to go
on (take the worked joins out, only quieten them, or hide the seams under ivy), they chose "Vrátit rovné
spoje": the look of step A, keeping the fix of the white hairline in the seam and the 6 % of missing bricks.

- **Why it was loud** (my reading of the stills, not the user's words): the worked joins put more things on
  the seam, not fewer. The rock's fill stones between the teeth stood in a column of pale stones along the
  seam, their top bevels lit. The foundation was a row of scalloped stones of one size under a black wall:
  a string of beads again (as the thin stones of step A were). On every sheet the straight seam of step A
  was the calmer one.
- **Lesson:** where two materials meet, a straight quiet line is better than a worked join that draws the
  eye. Do not bring teeth, fill stones, a stone foundation or rubble back unasked. The two ways the user
  did not take, if the seams are ever to be quieter still: toning the stones at the join down, or ivy over
  the seams.
- **Gone from the code:** `Teeth`, `Footing`, `Rubble`, `ToothRows`, `RockJoins`, `Free`, `TerrainBox.seed`
  and every tooth, foundation and rubble constant; in `TerrainRelief` the masonry's teeth and foundation.
  `ProceduralMeshes.Terrain.cs` is the file of v0.258.1 again plus the three things below.
- **What stays:**
  - `MasonryMissing` (6 % of a wall's bricks, by `Hash01(seed, row, n)`).
  - `clear`: a rock sets no proud stone where masonry stands in it (the plug wall at x -14: the one rect in
    the ruins). In step A the rock's stones came through that wall's bricks.
  - The closed seam, finding the neighbours (`TerrainBlock`), `TerrainJoinWatcher`, the order-free `Stamp()`.
- **Never two missing bricks side by side** (`gone` in the course's loop). The hash is even (5.9 % over 96,000
  bricks, neighbours as often as chance has it), and chance is the trouble: of a level's several hundred
  courses a few lose three of their six to eight bricks (0.4 to 1 % of courses, by the binomial), and one
  such stood at eye level by the game's path. A hole two or three bricks wide reads as a bare patch of
  wall, not as a brick fallen out.
- **The seam is closed from both sides now.** The one cover of v0.259.0 was laid by one block over both:
  where masonry met a lit rock it showed as 3.5 cm of the wall's dark bed on the rock, ending in a step at
  both its ends (found on a 3x crop of a close still; about 2 px at the game's zoom). Now each of the two
  blocks lays a strip of its **own** face from `SeamCover` (0.035) inside its side out to the seam, so each
  face keeps its own look up to a straight line where the boxes meet.
  - One strip lies over (`SeamProud` 0.0015; of two makes the masonry's, of one make the left block's) and
    ends at its block's own side. The other lies under (`SeamProudUnder` 0.0008, `Seam.under`) and goes on
    `Seam.reach` past its side: to the other block's side and `SeamLap` (6 mm) beneath its strip. Two strips
    that only met edge to edge would be two meshes sharing a line: a crack could show the haze again.
  - Boxes up to `Touch` (5 cm) apart or into one another: the strip under still goes to the other's side.
  - Heights as before: from `SeamOverFoot` over the higher foot to `SeamUnderTop` under the lower top.
  - Both heights stay under every chamfer (the coping's 2 mm, a rock stone's 2.4 mm, a brick's 6 mm).
- **In the saved ruins (v0.260.0):** 37 of the 66 blocks have joins: 27 seams, so 54 strips (27 of them
  under), and one `clear`. The terrain has 131,814 triangles and 240,847 vertices (133,783 and 244,700
  after step A). `JoinsNow()` of all 66 takes about 20 ms in the editor, building all 66 about 500 ms there.
  Not measured in the game or on the phone.
- **Tests:** `TerrainJoinsTests` has 7 tests now (who lays which strip; the stamp; a strip's geometry over
  and under; the rock's `clear`; the share of missing bricks and no hole wider than a brick, counted from
  the gaps in the courses of ten walls; blocks finding one another; the saved ruins: every seam closed from
  both sides, no stone past a block's end, nothing on a rock's top). The PlayMode test is
  `LevelExtensionPlayTests.TheSeamsOfBlocksSideBySide_AreClosedAsTheLevelLoads`. In a test a strip is told
  from a stone by how proud it lies (`IsStrip`).
- **Stills:** the same 26 views of `TempReadmeMedia.M146_Joins`; step A, step B and now side by side on
  `C:\_ClaudeAI\unity\shots\kameny_rovne_*.png`. Eleven of the 26 views were compared against step A side
  by side (side 1 and 10, foot 4 and 9, the corner at 16, the plug wall, the rock on a wall, corner 8, game
  4, 9 and 16; in ink side 1 and foot 9). The differences found: the missing bricks, the seam (no hairline,
  a straight line over the strips' height, where step A's sides wandered 2 cm), and no rock stones through
  the plug wall's bricks. The other fifteen views were not looked at one by one.
- **What still does not sit, or is not checked:**
  - Deep down a tall wall the faces are near black, as before.
  - One wall can still lose several bricks near one another in neighbouring courses (the wall of view
    game 9 has four holes in its three upper courses); only side by side in one course is ruled out.
  - A block's lower corner is cut off over its lowest half metre and the strips begin above it: beside a
    neighbour that notch still shows the haze behind.
  - A block lying on a block has nothing over its (level) seam; no slit was seen there, none was looked for.
  - The plug wall at x -14 stands inside the rock, both fronts in one plane: nothing shows on the stills;
    whether it shimmers in motion is not checked.
  - The strips lie 0.8 and 1.5 mm off the face: clean on the editor's stills; whether a phone's depth buffer
    keeps them apart from the face and from each other is not checked.
  - The user has seen none of this in the game yet. The whole PlayMode waits for their word on the look.
