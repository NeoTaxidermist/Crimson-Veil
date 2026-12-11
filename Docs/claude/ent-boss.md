---
name: ent-boss
description: The Ent, the fifth boss (v0.141) - a tree of the wood of the suicides with the hanged on its boughs: model, fight, files, pitfalls
metadata:
  type: project
---

# The Ent – fifth boss

The user (2026-11-29): "udělej pak i toho enta"; the idea was his: "co kdyby z jeho větví viseli oběšenci?". In the
proposed descent through Dante's circles (not confirmed by the user) the 7th circle's wood of the suicides - its trees
are souls, and they bleed when broken.

## Model (`ArtSource/ent_build.py`, `Art/Enemy/Ent.fbx`), ~5.3 m
- A gnarled trunk (one `limb`, 72 around): flaring into buttressed roots at its foot, knots, deep bark furrows
  (`bark()`), tapering where the crown splits off - a cut-off pillar looked like a post.
- A face in the bark: a heavy brow, two hollow eyes glowing crimson, a knot of a nose, a deep split of a mouth (its
  shadow alone: a crimson blob in it read as a ball on its lip).
- Boughs are `rmf_tube`s (rings turned smoothly): lofted with `limb`'s frames they showed breaks where they ran sideways.
  Twigs with a few crimson leaves.
- **The four long boughs reach before (-y) and behind (+y) it**, a `Hang.<n>` bone at each end: the game sees it from
  the side, and only there do the hanged swing in the play's plane. (Spread to its sides first, they hung before and
  behind the trunk, out of the hero's reach.)
- Two bough arms ending in claws of four twigs; two roots are its legs (UpperLeg/LowerLeg/Foot) for the last phase;
  five more roots grip the floor.
- Separate object `RootSpike` (origin at its foot, up its length): the game raises it from the floor.

## Model rebuild (v0.142, the user: "no ten model, to je snad vtip")
The v0.141 model was a smooth pillar with hoses for boughs. Rebuilt in `ent_build.py`:
- `bark_tube(pts, radii, weight, n, ridges, depth, seed, knots, cap0)`: rings parallel-transported along the path (no
  twist) with bark - furrows `0.35 - exp(-(sin(ph)/0.45)^2)` (sharp dips between broad plates), noise, burls. **The
  furrows are capped at n/4 a ring**: more of them than the ring's points can carry vanished between the points and the
  wood looked smooth.
- Trunk: five strands twisting up round a heartwood core (0.62 rad/m), splaying at z~0 into roots that taper and sink
  into the floor (capped at their start - open, they showed as pipes); the two at +x/-x weighted to the leg bones low.
- `crooked()` + `branch()`: crooked tapering boughs splitting into lesser ones (3 kids, then 2) down to twigs with spurs
  and an occasional hanging crimson leaf (flat and pointed - round ones read as berries). The crown ~6.7 x 6.2 m.
- The face: a burl blob sunk into the trunk (its rim pulled in: `-1.1 * max(0, 0.62 - fwd)^1.2`), its features scaled
  to the burl's depth - a mouth cut deeper than the burl showed the strands behind it. Splinter teeth set at its front.
- Arms: `bark_tube` with knots at the elbow; claws of five crooked twig fingers with knuckle burls.

## Size (v0.143, the user: "měl by být daleko větší než postava")
- Built at SCALE 1.6: ~10 m to its crown (6.9 x 10.7 m wide), the trunk ~5.7 m. Capsule 7 x 1 m centred at 3.5.
- The hanged's ropes are worked out from the bough: `len = anchor.y - feet - HangedHeight (2.6)` (clamped 0.3..8) - their
  necks at 2.6 m, feet ~0.9 m off the floor, whatever height the bough is at.
- Sweep reach 6.6 (two touch spheres along it), telegraphs and the groan's burst raised with it; it walks 1.3 m/s.
- `BuildBossRoom(..., tall: true)` for its hall: no beam (8.8 m) and no high ledge - its crown stood through them.
- The game's own camera does not draw back for it: near it, only its lower half and the hanged are in the picture.

## Face, shoulders, details (v0.144, the user: "chci propracovanější a děsivější obličej, ramena vypadají divně, a co ty lana? a oběšenci? to tam jen tak vlají?")
- **The face is a patch of its own** (146 x 154 points) wrapped round the trunk's front, its height `face_h(x, y)`:
  - a brow drawn down to the middle, its furrow;
  - deep sockets (-0.22) with a crimson coal and a glowing core in each;
  - cheekbones over hollow cheeks, a hooked nose;
  - the mouth an ellipse cut -0.36 deep with torn lips, 14 splinter teeth lying in the lips' plane (sunk into the mouth's floor they could not be seen);
  - cracks (polylines), bark grain away from the features.
- Round the sides the patch *is* the trunk (sunk only 0.1 there, 0.4 above and below). Sunk deep at its edges, it stood on the trunk as a plate - a mask.
- **The strands part round the face:** in its height their angle is squeezed out of the front ±1.6 rad, and they and the core are thinner there. One ran across an eye, deeper than the socket, and filled it - a flat oval where the eye should be.
- **Sap:** separate smooth strips laid 0.02 over the face. Faces of the grid recoloured stepped like a staircase. Their winding counter-clockwise from the front: Blender showed them the wrong way round, Unity culled them.
- **Arms:** rooted deep in the trunk (from (0.02, 0.06, 2.45)), their radius x1.75 where they leave it (a branch collar), weighted to the Chest there.
- **Details:**
  - thorns along every bough (in `branch`);
  - knotholes: a lip, sap welling within (EYES), a run down;
  - bracket fungi: half shelves (the inner half drawn into the trunk);
  - four empty frayed nooses on small boughs (`SMALL_ENDS`).
  - All of them are kept off the face.
- **The hanged on the tree** (`HangedMan.Hang`):
  - pump 0.3, damping 0.7, at most ±0.5 rad (the swing halves at the stop);
  - a jerk every 2.5-6 s (a shove and a kick of the body);
  - the rope 0.035 wide.
  - Their `Dormancy` is taken off: one asleep stood where it was made, off its bough (4 of them, cheap).
- Shots in game: put `DormancyWatch.Enabled = false` (the hero is far off, everything round the Ent sleeps and freezes in its rest pose - the hanged "sat" in the air).

## Root spike (v0.146, the user: "ty kořeny co útočí ze země jsou trapné, vypadají jako trojúhelník")
- Not one tapering cone, but a knot of roots (`ArtSource/ent_build.py`, after the body):
  - the great root bends in both axes, r 0.33 to 0.15, with knots;
  - three hooked claws open at its top in three directions (bent in one plane only, it read as a cone from the side);
  - three lesser roots twist up round it, splaying, with hooked tips and trailing rootlets;
  - thorns everywhere, a sap run (EYES);
  - eight floor shards tilted up round its foot: pentagonal lofts, not blobs, which read as rocks.
- About 2.1 m tall (3.4 in the game), its longest axis still up: `FallingHook.HangDown` stands it by its bounds.

## Walking, far blows, camera (v0.145)
- The user: "čekal bych, že i ent bude schopný chůze. A když jsem daleko, můžu útočit z dálky a on mě nezraní".
- **It walks from the start:** `WalkSpeed` 1.0 when the hero is more than `KeepDistance` 4.5 m away; uprooted `StrideSpeed` 1.8. The legs swing whenever it moves (smaller while rooted), and ink spurts where its roots drag.
- **Struck from far** (≥ 0.6 × `SightRange`): `alertLeft = AlertTime` (10 s).
  - Meanwhile `EngagedWithHero` reaches to `AlertRange` (45 m, |dy| < 12).
  - A hero more than `FarAt` (10 m) away gets roots every `FarRootsCooldown` (2.4 s).
- **`CreatureTurn` is a struct:** a `readonly` field of it made `turn.Step` run on a copy. Its body never turned (nor did the Executioner's). Never mark it readonly.
- **Camera:**
  - It implements `CameraSystem.ICameraSubject` (height 10.2, range 22).
  - `CameraFollow25D` asks `CameraFraming.Apply`, which draws back until the hero and the whole Ent fit, centred between them, eased in over the last 6 m of the range.
- **The hanged on it:**
  - `Dormancy.Release` (not just `Destroy`, which waits for the frame's end, during which the watch put two to sleep for good).
  - `Hang(anchor, len, floorY)`: the rope draws up when the bough bows (neck ≥ 2 m over the floor).

## The fight (`Combat/Creatures/Ent.cs`, `EntProps.cs`)
- **The hanged** are the level kit's own `HangedMan` prefab (set on `Ent.HangedPrefab` by `LevelKitFactory.Ent`),
  spawned in `Start` at each `Hang.<n>` and hung there: `HangedMan.Hang(anchor, length)` makes the rope's top follow the
  bough (kept in the play's plane, z of the body); `HangedMan.CutDown()` drops one as if its rope were cut. Rope lengths
  are worked out from the bough's height (see Size). While they hang it heals 0.12/s each.
- **Roots** (`RootSpike.Raise`): the floor cracks (ink spurting, 0.7 s), then the spike bursts up (scaled 1.5x, risen
  out of the floor, `FallingHook.HangDown` + turned over to stand it up); a hero on it is thrown up. Since v0.245.0 it
  is the one great root where its arms go into the earth (2.2 m before it) for a wave of roots - see Waves.
- **Sweep**: a bough swept low at 4.3 m (Crush). **Throw**: the hanged man nearest the hero torn off and flung
  (`ThrownBody`, his look cloned from his Visual). **Noose** (`DroppedNoose`): let down over the hero, follows him only
  0.2 s, falls in 0.55 s; still under it he is yanked up (knockback 14 up, 0.8 s).
- Choice (`EntLogic.Choose`): facing and near - sweep; facing, further - throw (while one hangs); seen at all - its
  wave (roots, or its crown shaken for the boughs); facing - noose.
- **Bark** x0.6 from the front, back x1; a blow makes it bleed 3 s and a bleeding wound takes x1.2 (any side). Shields
  do not stagger a tree.
- **Phases**: under half it groans and shakes all the hanged off (no more healing; roots quicker); under a fifth it
  tears itself out and walks (0.85 m/s) after the hero.
- Sounds: `TreeGroan`, `BoughSweep`, `BarkSplit`, `RootBurst` (+ RopeSwoosh, RopeCreak, RopeLatch, MeatSplat, BossStep).
- Room `EntRoom` (the boss hall, the Ent 3 m further in), sixth menu card "Ent", picture `Resources/Chapters/EntRoom.jpg`.
- Tests: `EntPlayTests` (7), `EntLogicTests` (4), a menu card test (the Ent and its 4 hanged, nothing else).

## Waves (v0.245.0, the Backlog: "kořeny jako běžící vlna a hřeben místo jednotlivých bodců; z koruny padají větve")
Built on the shared `ArenaWaves` (`Combat/ArenaWaves.cs`, its summary lists the patterns). Hazards in
`Combat/Creatures/EntHazards.cs`, all code shapes (`EntShapes`, `HazardMesh.Tube`), painted `HazardPaint.Bark`/`Leaf`
(the Ent as the ink draws it: smooth charcoal, crimson tips and broken ends).
- **By turns** (`EntLogic.WaveFor(phase, turn)`, every `WaveEvery` 7 / 5.5 / 4.5 s, the first `WaveFirst` 2.5 s after the
  fight is on): phase 1 Run, Comb, Boughs; phase 2 RunAndBack, Comb, Boughs; phase 3 CombThenRun and BoughsThenRun by
  turns. Never the same twice running.
- **Roots** (state `Roots`, arms in the earth 1.8 s): the great root (`RootSpike`) at the bite, then
  - **Run**: low clumps (`RootSurge`, 1.4 m, 0.9 m apart) running from the bite to both walls at 10 m/s (quicker than
    the hero's 8): jump them, or dash through as they burst (they strike only as they burst, 0.12 s; then stand).
    **RunAndBack** (phase 2): `ArenaWaves.Echo` brings them back from the walls, never sooner than 1.4 s after the run
    went by at any place (row 1).
  - **Comb**: tall thickets (3 m, 1.2 m apart, thorny for as long as they stand, 0.98 s - longer than the hero stays
    over them with both his jumps) the whole hall at once but for a gap 3 m from the hero away from the Ent
    (`ArenaWaves.Gaps`, shared with the Executioner); phase 2+: two rows 1.9 s apart, the second's gap a step (3.2 m)
    on toward the Ent, never within 4.5 m of it.
  - None within `RootClear` 1.6 m of the Ent wherever it has walked (`Ent.Spares`).
- **Boughs** (states `ShakeWindup` 0.8 s, `Shake` 1.6 s - the groan's move): `FallingBough`s flung out of its crown
  (`Ent.Crown`) during the 0.7 s warning to high over their places (8.7 m, under any ceiling), then they fall (Crush,
  standing or crouched) and shatter. `ArenaWaves.Alternate`, 1.8 m apart, beats 1.1 s, 4 beats (6 under half its life):
  step to where the last beat fell. None on its own crown (`BoughClear` 1.8 m).
- **Open**: in `Roots` and `Shake` its bark turns no blow (`EntLogic.Share(..., open)`).
- **Felled**: `RootSurge.Calm`, `FallingBough.Calm`, `RootSpike.Calm` - nothing strikes after it.
- `ArenaWaves.FarthestWall` is 42 m since (a boss by one wall of its 40 m hall left the far end out); hall sight is its
  own `ArenaWaves.HallSight` 48 m.
- Tests: `EntWavesPlayTests` (7: each wave on the real hero, the turns, the echo, felled mid-wave, the standoff),
  `EntLogicTests` (+3), `ArenaWavesTests` (+1, the echo). Shots: `TempReadmeMedia.M120_EntWaves`, `M121_EntWavesInk`.

## Not done yet
- Balance by play.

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
- **Ent:** the thickets warn `RootSurge.WarningFor(true)` = `CombWarning`; `RowEvery` 2.4 s (1.9): the next row's
  cracks show as the last strikes no more; `BoughBeat` = `Warning + BeatAfter` 1.5 s (1.1), `RagingBoughBeats` 5 (6);
  low roots strike 0.08 s after rising (`StrikeFor`). Comb-then-run and boughs-then-run are sequential (`SecondAfter`
  is gone). The noose comes down in `DroppedNoose.FallTime` 1.0 s (0.55) and is not chosen while a wave is in the hall
  nor 1.2 s after. `EntLogic.WaveEvery` = `ArenaWaves.Rest`; the count does not run during its own wave states.
  PlayMode `EntWavesPlayTests.TornFromTheEarth_ItsRootsComeOnlyOnceItsThicketsOrItsBoughsAreDown_AndNothingElseOfItsMeanwhile`.

## v0.247.0 – the waves' shapes (the hand-over: "listy na větvích jsou ploché pěticípé, Entovy jsou zmačkané … kořeny jsou hladké trubky s trny, Entovy kořeny jsou sukovitější")
Still shapes from code (`EntShapes` in `EntHazards.cs`); real models only on the user's word.
- **Roots** (`EntShapes.Root`, 14 points): wind about their own line (most half way up, none at the foot and the tip, so
  the hooked tip stays where it was), swell at two knots (`Knot`), kink at the upper one, a shoot forks off the lower
  one (0.32 of the root's height, no further out than the clump's own breadth - the hit box is `LowHalf` 0.34 /
  `HighHalf` 0.55), thorns every third point. `LowTall` / `HighTall` are unchanged (the tests measure by them).
- **Bark** (`HazardPaint.RootBark`): the shader's ink streaks ran round what stands up - bands across a root. The new
  `_StreakAlong` (Silhouette.shader, 0 by default: nothing else changes) runs them along it, fine furrows side by side.
  The boughs keep `HazardPaint.Bark` (they lie: level strokes are along them).
- **Leaves** (`EntShapes.Leaf`, `HazardMesh.Crumpled`): ten points round, a point and a notch by turns, an inner ring
  folded the other way, each face its own (flat shading shows the folds), turned its own way; two outer faces side by
  side are submesh 3 (`HazardMesh` has four now; `JesterShapes.Shape(..., fourth)`).
- **TrueColours:** `HazardPaint.Bark` / `RootBark` / `Leaf` pick their colours by `TrueColours.On` when the hazard is
  made: ink - charcoal bark, near-black leaves with the fold crimson (`LeafFold` = `Blood`); own colours - the grey of
  its limbs, rust-red leaves with the fold the leaf's own.
- **Compared with its crown and trunk** (stills `scratchpad/readme/ent_koreny_v0246_v0247.png`,
  `ent_vetve_v0246_v0247.png`), what still differs: the leaves are flat faces with hard folds and sharper teeth, the
  crown's are a sculpted model, smoothly shaded, mottled by its texture; in ink the bough leaves' crimson is brighter
  than the crown's; the roots' bark is the shader's strokes, not the trunk's generated texture with its deep irregular
  furrows; the wave roots are slimmer and more alike than its own (one clump mesh turned, mirrored and scaled) and
  carry crimson tips and thorns its own roots do not (on purpose: they are what hurts).
