---
name: executioner-boss
description: The Executioner, the fourth boss (v0.137+) - model, design of his fight (wrath), files and pitfalls
metadata:
  type: project
---

# The Executioner – fourth boss

The user (2026-11-29): "nejdřív zkontroluj ty ostatní bosse a pak hned začni vytvářet ty další". From the user's enemy
list ("popravčí se sekerou"). In the proposed descent through Dante's circles (my proposal, not confirmed by the user)
he is the 5th circle, **wrath**.

## Model (v0.137, `ArtSource/executioner_build.py`, `Art/Enemy/Executioner.fbx`)
- ~2.9 m (SCALE 1.3). Powerful, not fat: V-shaped trunk (chest slabs, a hard belly in three rows, lats, the lash's
  scars across the back).
- A **crimson executioner's hood**: close over the skull with a short point flopping back, two almond slits sunk in
  (a dark patch in each, the eyes glowing), a seam down the back, ending in a shoulder cape falling to points before and
  behind, short over the arms (raised arms do not poke through it).
  - Not a tall cone: that reads as another kind of hood (KKK / penitents). Keep it close and rounded.
  - Slits are not holes: holes come out square face by face. They are a smooth dent (`slit()` in `hood_disp`) with a
    dark almond patch laid in it via `hood_surf`.
- Straps crossed over the chest to an iron ring on the breastbone, crossing again on the back (`on_torso`, the
  trunk's real surface - see the Butcher's close-up pass).
- Wide studded belt (a ring_loft band), buckle; a kilt of 12 leather strips to the knees on 4 Tatter chains (weights
  like the Doctor's coat), rivets; a coiled noose on the left hip.
- Arms, bracers, hands, legs and boots are the Butcher's sections (copied by the generator from `butcher_build.py`).
- **Axe** (separate object `Axe`, origin at the grip, haft up +z, edge to -y): long haft wound with leather at the
  grip, iron bands and pommel, a broad crescent blade with a deep beard, an iron eye with rivets and a back spike;
  crimson on the steel near the edge (blade faces recoloured by a ragged threshold - a fine grid, 64x32, keeps the
  edge of the stain from stepping).

## Fight design (my proposal; the user asked to start at once)
Different from the other three: the Butcher is brute force, the Doctor space and mist, the Jester agility and illusion.
The Executioner is **wrath and judgement**: slow, deliberate, huge reach, and he punishes a hot-headed hero.
- **Verdict (overhead chop):** long wind-up, cannot be blocked; the axe bites the floor and sticks ~1 s (the window).
- **Sweep:** a wide low arc at the axe's full reach - jump it; the shield holds it but is pushed back.
- **Sentence (Rozsudek):** he points the axe; a crimson mark follows the hero for 1.5 s, then locks; 0.6 s later a
  phantom blade falls on the locked spot. Move after the lock.
- **Charge:** dragging the axe, he rushes the hero; striking a wall he is stunned (window).
- **Wrath (defence):** every blow he takes fills his wrath; full, he rages for 6 s (faster, chains two chops). A hero
  who stops attacking and evades till it burns out finds him spent - kneeling 2 s, taking double.
- **Phases:** under 50 % phantom blades fall in the arena now and then; under 20 % his wrath never cools below half
  and he passes two sentences at once.

## The fight (v0.138)
- Files: `Combat/Creatures/Executioner.cs` (states, `ExecutionerLogic`, `ExecutionerPose`), `ExecutionerProps.cs`
  (`SentenceMark`); `LevelKitFactory.Executioner` (capsule 2.8 x 0.5, SpringBones 10/4/6), catalog id `Executioner`;
  `ChapterScenes.BuildExecutionerRoom` (the Plague hall); `MainMenu.ExecutionerRoomScene`, card picture
  `Resources/Chapters/ExecutionerRoom.jpg`. Menu cards for five: 330 x 330, gaps 26, fonts 24/16.
- Numbers are `public const` on `Executioner` (verdict 1.05 s wind-up, stuck 1.2 s, reach 3.6; sweep 0.65 s, reach
  3.3; sentence 1.5 s follow + 0.6 s lock, cooldown 7; charge 7.5 m/s up to 1.8 s, stun 1.8, cooldown 8; wrath 6, rage
  5 s +0.6 per blow up to 9, tempo 1.4, spent 2.4 s at x2; head x1.5 above 2.35 m, back x1.25, stuck/stunned x1.25).
- The axe at rest is held upright before him (its blade by his shoulder), not along the forearm: hanging it would
  put the blade in the floor. In blows it runs on from the forearm; dragged behind him in the charge.
- A shield's block does not stagger him: it angers him (+0.5 wrath).
- Tests: `ExecutionerPlayTests` (8) - verdict through the shield and stuck; sweep held; sentence on a still hero; sentence
  dodged after the lock; charge into a wall stuns (and opens him); wrath -> rage -> spent x2; phase 2 blades; head x1.5.
  `ExecutionerLogicTests` (5). Pitfalls: a creature shrugs blows a moment after one (space test strikes ~0.35 s); a hit
  on the hero may be taken by the scarf's charge (check life *or* charge).

## Turning (v0.145, the user: "kat se nějak neobrací a vlastně útočí otočený na blbou stranu")
- `CreatureTurn` is a struct. Declared `readonly`, every `turn.Step` ran on a copy, so his body stayed facing +x whatever his `Facing` was. His blows went to the side he faced, his body the other way.
- Fixed by dropping `readonly` (the Ent had the same bug).
- Test `HeTurnsToTheHero_HisBodyWithHim`.

## v0.243.0 – his decree's waves (the user: "ty mechaniky musí vynucovat pohyb po aréně")
- **The decree** (`State.Decree`, appended last in the enum): once the fight is on (`EngagedWithHero` sets `fightOn`),
  every `ExecutionerLogic.WaveEvery` s (9 / 7 / 5.5 by phase; the first after `WaveFirst` 4 s) he stops in Walk. A bell
  tolls and the telegraph flares. He lifts the axe (`DecreeLift` 0.45 s) and swings it as the verdict's blow into the
  floor `DecreeBite` 2.45 m before him (`DecreeAt` 0.67: shake, ink, `AxeBite`, a small crush there). He holds the
  pose of the strike and the axe stays in the floor until `DecreeTime` 1.6. With the axe in the floor he is open
  (`AxeInFloor`, as Stuck). The timer does not run during the decree.
- **What it lets loose** (`ExecutionerLogic.WaveFor`): phase 1 guillotines / stakes by turns; phase 2 stakes then
  guillotines (`SecondAfter` 1.6 s later), guillotines, stakes; phase 3 always both, alternating which comes first.
- **Guillotines** (`GuillotineBlade`, `ExecutionerHazards.cs`): `Rows` 3 rows of blades over the whole hall
  (`ArenaWaves.Comb`, 1 m apart), one row every `RowEvery` 1.5 s. Each blade shows at the ceiling on its chain for
  `ArenaWaves.Warning` 0.7 s (trembling, dust, a widening floor shadow), drops at 26 m/s, bites 0.1 m into the floor,
  stays 0.35 s, is hauled up. It strikes whoever is under it as it comes down, crouched or not (`HeroIn` on the falling
  span). Each row leaves one 3 m gap (`GapHalf` 1.5). `ExecutionerLogic.GuillotineGaps`: the first gap `GapFor` the
  hero (away from him, never where he stands); each next one `GapStep` 3.2 m on toward the Executioner, but never within
  `GapNearHim` 4.5 m of him nor out of the hall (then back the other way, or as near a step as the room on his side
  allows - never past him). So the hero runs from gap to gap.
- **Stakes** (`Stake`): clusters of three sharpened stakes (`ExecutionerShapes.StakesMesh`), one every 0.9 m, in a wave
  running out from where the axe bit to both walls at 11 m/s (`ArenaWaves.Run`). A crimson crack widens for 0.7 s, then
  they burst up to ~1.6 m (0.07 s), stand 0.3 s and sink. They strike only while bursting (`StrikeFor` 0.12 s), so a
  jump clears them and a dash goes through them (the dash's i-frames). Phase 2+: a second wave `StakeSecond` 0.6 s behind.
- **His own hazards spare him** (`Executioner.Spares(x, clear, half)`): none within `BladeClear` 1.3 / `StakeClear` 1.2 m
  behind him, nor before him out to his axe (`DecreeBite` + 0.4 while decreeing or recovering, else 0.8). Asked again as
  each blade shows and falls and as each cluster cracks and bursts, so wherever he has walked meanwhile (a blade he
  stepped under is hauled back up). Before this, blades fell through his axe and stakes burst through its head.
- **Felled**, `OnDeath` calls `GuillotineBlade.Calm` (unfallen blades vanish, the rest are hauled up) and `Stake.Calm`.
- **Shapes**: `HazardMesh` (moved out of `JesterShapes` into its own class in `JesterHazards.cs`) got `Prism` and a third
  submesh. A blade is a steel slab with a steep crimson edge (`HazardPaint.Steel`), a dark iron weight (`HazardPaint.Ink`,
  submesh 2), crimson rivets and a ring. Each blade is mirrored or not and turned ±7° by its place.
- **Pitfalls**: the Silhouette shader's ink streaks run round object-space up (`atan2(z, x)`): on a flat blade centred on
  x = 0 they broke into a seam down the middle. The blade mesh is built `BladeAside` 3 m back in its own space and its
  child moved forward again. Its streaks also read as stacked pages from afar at high contrast, so the steel's deep and light
  are close to its base. The decree's blow swung on past the verdict's strike dropped his fists and hung the axe down by his
  leg. Let down after the strike toward the verdict's end (as Stuck runs), the arms rose and the axe rose 0.33 m off the
  floor for half a second (measured by the lowest corner of the axe's bounds, `TempReadmeMedia.M118`). Aimed at a point
  before him, it was levered up out of the floor. Now the pose is held at the strike and the haft kept the way it struck
  (`bitHaft`, brought into the picture's plane): its lowest point stays within 5 cm of the floor from the bite to the end.
  His plain verdict's `Stuck` had the same flaw, worse: run from the strike toward the move's end, the stuck axe rose to
  0.6 m off the floor for 0.7 s. It is held the same way now.
- **Tests**: `ExecutionerWavesPlayTests` (5), `ExecutionerPlayTests.AHeroStandingOffAndShooting_IsStruckAgainAndAgain`,
  `ExecutionerLogicTests.HisDecrees_ByTurns_BothUnderAFifth` and `TheGuillotinesGaps_WalkFromRowToRow_TowardHim_NeverIntoHisReach`.
  `ExecutionerPlayTests.Arena` holds `waveTimer` at 99.

## v0.244.0 – the blades and stakes from TRELLIS (the user: "3. A ať ty ostří vypadají různorodě")
- **Concepts** (approved by the user): `ArtSource/ref/weapons/exec_guillotines.png` (five blades: steep slant with a
  riveted weight; crescent with a rounded weight; chipped and patched with a jagged edge; a V point under an ornate
  spiked weight; wavy with a crack and a strapped weight - all with a ring on top) and `exec_stakes.png` (squared
  stakes in an iron band; round barked trunks with iron caps; charred and split). Cropped by `Tools/trellis/crop_items.py`
  (sheets `exec_guillotines`, `exec_stakes`), made by TRELLIS (`ArtSource/ai/guillotine1..5_v1.glb`, `stakes1..3_v1.glb`).
- **Into his model**: `ArtSource/ai_hazards.py -- Executioner Guillotine1=guillotine1@w0.84:3000 … Stakes1=stakes1@1.6:2500 …`
  - Welded, and its walls thickened by two cells before the voxel remesh. TRELLIS made the barked trunks, a blade's
    ring and its plates as walls thinner than a cell, so the remesh tore them into hundreds of shreds. The first pass in
    the game showed iron caps floating over black splinters and blades in shards, though the triangle and crimson
    counts looked right. Coarser cells (150) did not help. Thickened, each is one piece that collapses to its target.
  Unlike `ai_weapons.py` nothing old is replaced: each is a new object `Guillotine1..5`, `Stakes1..3` parented to his rig
  beside him, upright, its face to -y as the concept's front, its origin at the middle of its foot, with its own texture
  (`Art/Enemy/Executioner<Obj>Albedo.png`). The level kit hides them in his prefab (`LevelKitFactory.Executioner`).
  - The crimson slot (blood on the edge, the red points): each face of the final skin is crimson if 40 % of seven points
    over each of its triangles are, each point as the generated mesh's nearest face (`sample_red`, a BVH). By the
    texture under a face's middle alone (as `ai_weapons.py` does) a large triangle across a blade's bloody edge went all
    ink and the iron-capped stakes kept one red face; found on a finer skin and collapsed after, they kept none. (Carrying
    the UVs onto a 30 k skin to find it there took over eight minutes a blade: the data transfer is slow.)
  - Loose specks (TRELLIS's stray triangles, each closed by the remesh) are dropped on a skin ten times finer than the
    last (`drop_specks`, islands under 0.1 % of the largest): none can be collapsed below a few triangles.
- **In the game**: `Executioner.Awake` takes them (`ExecutionerShapes.Models`: the template and its turn and scale in the
  model's own space, so a copy stands as made whichever way he faces). `GuillotineBlade.Release` and `Stake.Burst` copy
  one (`ExecutionerShapes.Copy`: turned 180° about up - Blender's -y is the model's +z - its foot's middle at the holder,
  scaled by its bounds). Which one: `ExecutionerShapes.Pick` (golden ratio per cell, plus a row's share: never the same
  beside it, another at the same place in the next row). A blade is 0.84 m wide (its strike), as tall as made
  (`GuillotineBlade.Tall`, its chain to the top of its ring); stakes 1.6 m tall, squeezed in to `StakeWidest` 0.8 m.
  Mirrored and turned ±7° (blades) or ±40° (stakes) by place as before. Without his model the shapes from code stay.

## Not done yet
- Balance by play.

## Sounds (v0.140)
`AxeSwing` (verdict, sweep; softer for the sentence), `AxeBite` (the verdict into the floor, the charge into a wall),
`SentenceToll` (the mark locks: a deep bell of inharmonic partials, 1.6 s, faded - every cue must end under 2 s with the
room's tail), `PhantomBlade` (the blade lands), `ExecutionerRage` (the Butcher's roar pitched to 0.78 and faded out: cut
short it clicked), `SpentGasp` (two low breaths). Steps stay `BossStep`.

## v0.247.0 – fair play (the user: "boss fight taky musí být hratelný. Teď mi přijde že věci co padají ze stropu nebo naopak vyskakují ze země mi nedávají moc šanci se jim vyhnout. Někdy dokonce oboje pošle přímo proti sobě. A to je fakt nehratelné")
The rules are central in `ArenaWaves` (class doc, "Fair play") and every boss keeps them through its own
`ArenaWaves.Schedule` (`Waves`): every cell it lets loose, with when it strikes and when it is over.
- **Warnings:** every cell `ArenaWaves.Warning` 1.0 s (0.7 till then), a comb whose gap has to be run to
  `CombWarning` 1.3 s.
- **One thing at a time:** the second part of a call is given the first's end (`Schedule.Add` returns it) plus
  `Breather` 0.8 s for its delay. Never floor and ceiling against each other.
- **The hall rests:** the count to the next wave runs only while `!Waves.Live`; `ArenaWaves.Rest(phase)` 6 / 4.5 / 3.5 s
  after the wave is over (till then counted from the call, so at low life waves overlapped).
- **Nothing else meanwhile:** in Walk the boss starts no blow while `Waves.Presses(heroX)` (a cell within 3.5 m of the
  hero striking within 1.3 s, or striking); what it drops on the hero of its own waits for `Waves.Quiet >= AloneAfter` 1.2 s.
- **Measured:** EditMode `WaveFairnessTests` (the hero's own `MotorLogic`, a jump held from a standstill: 0.75 s in the
  air, 3.45 m; `JumpWindow` 0.3 s to press it in for every floor run; a comb's gap reached within its warning less 0.6 s
  to read it; `RowRoom` 0.9 s between rows; beats leave 0.3 s over the step across). PlayMode: one test per boss with
  `WaveWatch` (Tests/PlayMode/WaveWatch.cs) through a double call.
- **Executioner:** `GuillotineBlade.Warning` = `CombWarning`; `RowEvery` 2.0 s (1.5 till then), so a row shows only
  when the one before has fallen; `StakeSecond` 1.4 s (0.6): the hero has landed from the first wave of stakes and has
  the same window for the second; `Stake.StrikeFor` 0.08 s. His doubles are sequential (`SecondAfter` is gone). The
  blade that follows the hero of itself (`BladeEvery` 4 s) counts only while the hall has been quiet 1.2 s, and every
  locked mark gives `SentenceLock` 0.85 s (0.6). `ExecutionerLogic.WaveEvery` = `ArenaWaves.Rest`. PlayMode
  `ExecutionerWavesPlayTests.UnderHalf_HisBladesComeOnlyOnceHisStakesAreBackInTheFloor_AndNothingElseOfHisMeanwhile`.

## v0.248.0 – the blades after the stakes (found while building the Reaper's waves)
- `Wave.StakesThenGuillotines` placed its blades with the call, the first row's gap by where the hero stood then. By
  the time the stakes were back in the floor he was elsewhere, and the gap could be farther than its warning lets him
  run.
- Now as the Reaper's stones: `bladesIn` = the stakes' end + `Breather`, the hall held meanwhile
  (`ArenaWaves.Schedule.Hold`); the blades are placed when it runs out, their gap by where he stands then. Cleared on
  his death.
- No other boss lets a comb loose after another wave (checked).
- `ExecutionerWavesPlayTests.UnderHalf_HisBladesComeOnlyOnceHisStakesAreBackInTheFloor_AndNothingElseOfHisMeanwhile`:
  no blade while the stakes run, the hall held, the hero run to the far end, the first row's gap by him there.
