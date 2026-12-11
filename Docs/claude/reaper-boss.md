---
name: reaper-boss
description: The Reaper, the sixth boss (v0.147, model only so far) - Death with his scythe: model build, pitfalls, the proposed fight
metadata:
  type: project
---

# The Reaper – sixth boss

The user (2026-11-29): "další boss", then turned down my pick (a red snowman from his ideas: "Ne") and said "co třeba
reaper s kosou?". Model done in v0.147.0. The fight is only proposed and waits for his word.

## Model (`ArtSource/reaper_build.py`, `Art/Enemy/Reaper.fbx`), ~3.1 m (SCALE 1.4)
- **Body:** floating, no legs.
  - A gaunt hunched robe (`ROBE_KEYS`, folds deepening downwards), drawn in by a knotted rope girdle.
  - Its hem frays into 22 long torn strips, pointed and swept back, on 6 `Tatter.<n>.<k>` chains (SpringBones).
- **Cowl:**
  - Deep, peaked, a capelet over the shoulders.
  - Built by `hood_build`: rows wrapped from one side of the opening to the other. Dropping faces with `keep` cut its edge in steps (a saw).
  - The rim is rolled out by `hood_disp`. A tube round it read as a pipe.
- **Crimson lining:**
  - Cloth (robe, cowl, sleeves, tatters) is collected by `cloth(...)` into its own mesh "Reaper", solidified with `material_offset = 1`: the inner shell is crimson.
  - Bone, rope and the hourglass are a second mesh "ReaperBones", solidified without an offset.
  - In one mesh the offset turned the skull and the bones crimson: the kit's blobs and lofts are wound inward, their visible side is the solidify's shell.
  - The tatters' winding was reversed so that their outside stays ink.
- **Skull:**
  - Rows round it (`SKULL_KEYS`, metres), the features cut in metres by `skull_h(zz, th)`: deep socket bowls with rims, a heart-shaped nose hole, cheekbones, hollow temples, a brow ridge; the cranium long behind, the maxilla forward and narrow.
  - A sphere displaced by directions gave shallow bumps for sockets: they read as swellings.
  - The coals (GLOW) sit on the sockets' floors (`skull_surf`).
  - The teeth and the dropped jaw are placed on the skull's own surface (`skull_surf`). Rods placed by hand stood beside the face like a handle.
  - A neck spine of five vertebrae goes down into the dark.
- **Arms:**
  - Bell sleeves (cloth, lined crimson), open at the cuff, torn.
  - From each, the forearm's two bones, a wrist and a skeletal hand: four fingers of three bones (`Finger.<side>.<i>.<k>`), a thumb of two, knuckle balls, a bony claw at each tip.
  - Both arms hang alike at rest.
- **Hourglass:**
  - On the right hip: two plates, three turned posts, crimson sand (above, a thread, the heap below), a chain up to the girdle.
  - The user's "přesýpací hodiny" from the story ideas.
- **Scythe** (separate object "Scythe", origin at the lower grip, the snath up +z, the blade forward -y):
  - A worn crooked snath, two knobbed grips standing out behind, iron collars at the heel.
  - A 1.05 m crescent blade, its edge on the inside of the curve, built like the Executioner's axe (two faces, `q if front else reversed`).
  - The crimson edge is a clean band (v > 0.72). A ragged one, face by face, stepped like stairs.
- **Checked:**
  - Close-ups in Blender from 4 sides and of the skull.
  - In the game next to the hero (a temporary test that put the FBX in the Executioner's room with the game's boss materials).

## Proposed fight (mine, sent to the user; nothing built)
Theme: death and time - the hourglass.
- **Attacks:**
  1. **Reap:** a wide low sweep of the scythe (~3.5 m) - jump it. The shield holds it, but the blade hooks round it and drags the hero a step in.
  2. **Hook:** from afar he reaches over and hooks the hero with the blade's point, pulling him in to the next reap. A blow at the right moment knocks the blade off.
  3. **The hourglass turned:** for 3 s time runs slow for the hero (he moves at half speed), not for him. An arrow into the hourglass stops it and stuns him.
  4. **Through the dark:** he fades (his eyes glow first where he will come) and floats out of another place - through walls too.
  5. **Souls:** he calls up wraiths (the game's Wraith) from the floor. Each one killed is a breath of life back to the hero.
- **Defence:**
  - Ethereal: blows pass through the robe while he floats; he is solid only during and just after his own attacks (the opening).
  - The skull is his weak spot (x1.5).
- **Phases:**
  - Under half, the hourglass cracks: crimson sand trails him, he is quicker, and throws the scythe so that it comes back like a sickle.
  - Under a fifth he turns the great hourglass: a 30 s countdown. Kill him before it runs out, or the final reap takes a whole life.

## The fight as built (v0.148, the user: "Ano")
`Combat/Creatures/Reaper.cs` (+ `ReaperLogic`, `ReaperPose`), `ReaperProps.cs` (`ReaperTime`, `ReaperHook`, `ThrownScythe`).
- **States:** Float, ReapWindup/Reap, HookWindup/Hook, GlassWindup, Fade, SoulsWindup, ThrowWindup/Throw, Stunned, Recover, Toll (a phase begun), FinalWindup/Final.
- **Choosing** (`ReaperLogic.Choose`):
  - within the reach (3.6 m) the reap;
  - else the hourglass when ready (10 m);
  - the souls;
  - from 4.5 to 9.5 m the hook, or (phase 2) the throw, in turn;
  - farther than 7 m a fade;
  - else he floats on (1.7 m/s) to the reach.
- **Ethereal:**
  - `AcceptHit` refuses every blow while Float or Fade (a wisp of ink).
  - Solid in every other state (`ReaperLogic.SolidIn`).
  - The skull above 2.55 m takes x1.5.
  - A shield that turns his blade puts him in Recover (open).
- **Reap:** Slash with knockback *towards* him (`-Facing * 6`): the blade drags the hero in.
- **Hook** (`ReaperHook`):
  - A crimson line and head from `Origin` (his side at 1.7 m); 18 m/s, up to 10 m.
  - Caught: `Motor.ApplyKnockback(towards him * 15, 0.35)`.
  - IDamageable: a blow knocks it off, `HookKnockedOff` stuns him.
  - Aimed first from the raised hand while it ran out from his side, it passed under the hero: cast and run from the same origin.
- **Hourglass:**
  - `ReaperTime.Slow(3 s, 0.5)`. The hero's `PlayerController` takes `Motor.Pace = min(miasma, ReaperTime.Pace)`.
  - An `Arrow` (the hero's arrows are `DamageKind.Arrow`, not Pierce) or `Pierce` while he turns it: Stunned.
- **Fade:**
  - The body's renderers off.
  - Halfway, the telegraph where he will come (`EmergePoint`: the hero's other side, 2.4 m off, floor and room checked, else this side).
  - He comes out facing the hero and reaps quickly (x0.6 wind-up).
- **Souls:**
  - `SoulPrefab` is the level kit's Wraith (an `Enemy`), two by the hero.
  - Their `Died` event heals the hero 0.25. Polled, a slain soul was destroyed first.
- **Phase 2:** `Tempo` x1.3, crimson sand trailing. `ThrownScythe` flies past the hero's x by 1.6 m and back to his hand, striking once each way; his own scythe is hidden meanwhile.
- **Phase 3:**
  - `countdown` 30 s, shown in the boss bar's title ("Smrtka 0:23").
  - At 0: FinalWindup 1.4 s, then `DamageKind.Doom` x3 wherever the hero is.
  - `Doom` is new: no shield, and the scarf cannot absorb it (`PlayerHealth`).
  - Then the countdown restarts.
- **Scythe in the hand:** `Lay(axis, dir, bladeAxis, edge)`.
  - The import keeps Blender's axes in the mesh (the snath along local z), so `Vector3.back` lay along the snath and the blade's turn was never set (it hung edge-on).
  - `BladeAxis` takes the second-longest extent, to the side its bounds lie.
  - At rest the blade runs forward over his head; in the reap the snath is out level, the blade hanging over the floor (lower, it went into it).
- **Prefab and room:**
  - `LevelKitFactory.Reaper`: capsule h 3, r 0.45, SpringBones on the tatters.
  - `ChapterScenes.BuildReaperRoom`.
  - The card "Smrtka" with `Resources/Chapters/ReaperRoom.jpg`.
- **Sounds (v0.150, his own):**
  - `ScytheSwing`: the reap, the hook's and the throw's wind-up (softer), the last reap.
  - `ScytheHook`: the hook catching.
  - `HourglassTurn`: glass and sand.
  - `ReaperWhisper`: the fade and the emergence.
  - `SoulWail`: the souls rising.
  - `GraveToll`: the Toll and the FinalWindup; the sentence's bell pitched to 0.74, cut at 1.7 s.
  - `ClockTick`: each second of the countdown's last ten, louder as it nears 0; variants 0/1 are tick/tock.
  - Still borrowed: `VialBreak` (the arrow breaking the hourglass), `Parry` (the hook knocked off).
  - A curve under `Mathf.Pow` must be clamped at 0: sin(pi) is a hair below zero and the wail came out NaN.
- **Tests:** `ReaperPlayTests` (9), `ReaperLogicTests` (4), the menu card test.

## Waves (v0.248.0, the Backlog: "z podlahy vyrážejí kostlivé ruce a chytí stojícího hrdinu (vyprostit kotoulem); ze stropu padá v pruzích písek z prasklých hodin (zpomalí); padají náhrobky")
Built on the shared `ArenaWaves`; the hazards are in `Combat/Creatures/ReaperHazards.cs`. The fair-play rules of
v0.247.0 hold for him (`ent-boss.md`, "fair play").
- **By turns** (`ReaperLogic.WaveFor(phase, turn)`): the first `WaveFirst` 2.5 s into the fight, then
  `ReaperLogic.WaveEvery` = `ArenaWaves.Rest` 6 / 4.5 / 3.5 s after the hall is empty; never while `waves.Live` or
  `ReaperTime.Slowed`.
  - Turn 0 **Hands** (phase 2: **HandsAndBack**), 1 **Stones**, 2 **Sand**; phase 3: **SandThenStones** and
    **HandsThenStones** by turns.
  - States: `CallWindup` 0.7 s then `Call` 1.2 s (the scythe's butt on the floor: hands, stones); `SandWindup` 0.8 s
    then `Sand` 1.2 s (the hourglass shaken). Both end in `Recover`. He is solid in all four. An arrow or a pierce in
    `SandWindup` stuns him and no sand comes.
- **Hands** (`GraspingHand`; `ArenaWaves.Run` from under him, 0.9 m apart, 10 m/s; `Echo` back from the walls 1.4 s
  behind): a crimson crack for `Warning` 1.0 s, then up in 0.08 s. A hand reaches only for `StrikeFor` 0.08 s as it
  bursts (so the jump has its window). A hero on the floor (feet under 0.4 m) is hit 0.25 and held.
  - `ReaperGrasp` (static): `Hold`, `Release`, and `Tend(hero, tearing)`, which `PlayerController` calls each frame and
    puts into `MotorLogic.Held` (no walking, no jumping; a dash or a slide still carries him).
  - Free by a dash or a slide, or once 0.9 m away or 0.7 m up. Held `GripTime` 1.2 s he is crushed, 0.75. (1.1 s left a
    hero who had just dashed 0.59 s to see it: `WaveFairnessTests.TheHandsHold_…`.)
  - A full scarf takes the crush as it takes any hit (the game's rule; the tests spend the scarf first).
- **Stones** (`Tombstone`; `ArenaWaves.Comb`, 1.1 m apart, the gap +-1.5 m by `ReaperLogic.StoneGaps` =
  `ArenaWaves.Gaps` reach 3, step 3.2, nearHim 4.5): shown under the top of the hall, trembling, for `CombWarning`
  1.3 s; they fall at 24 m/s, stand 0.4 s, sink 0.35 s. 0.75 to a hero standing or crouched. Phase 2+: two rows
  `RowEvery` 2.0 s apart. None over himself (`Reaper.Spares`, `StoneClear` 1.3): close beside him is safe.
- **Sand** (`SandFall`; `ArenaWaves.Alternate`, strips 3.2 m, the beat `SandBeat` 1.7 s = `Pour` 0.9 + `Breather` 0.8;
  4 beats, phase 2: 5, phase 3: 3): a trickle and a seam on the floor for `Warning` 1.0 s, then it pours 0.9 s. By
  where the hero's centre stands: 0.25 once, and `ReaperTime.Slow(2.5 s, 0.45)`.
  - **What is seen is what strikes (found on the stills):** it was a thin rain of grains, hardly seen, and it scoured
    from the first moment with the grains still high over his head. Now a curtain of 7 soft streams (`MakeStreams`: a
    made texture `SandStream` on a copy of the bursts' material, LineRenderers in Tile mode, the texture run down by
    `mainTextureOffset`). Its head leaves the top `FallTime` (height / `FallSpeed` 13 m/s, at most 0.75 of the warning)
    before the pour and is on the floor as the pour begins; its tail is down as the pour ends. `SandFall.Head` is for
    the tests.
  - `ReaperTime.Slow` keeps the longer and the slower of two (the turned hourglass and the sand do not add up).
- **Two in a row (phase 3):** the stones are not placed with the call. `StonesAfter` sets `stonesIn` = the first
  wave's end + `Breather` and holds the hall (`ArenaWaves.Schedule.Hold`, new: an entry that keeps `Live` and presses on
  no one). When it runs out the stones are placed, their gap by where the hero stands then - and they wait on while he
  is `ReaperTime.Slowed` or held (he could not run to the gap in its warning).
- **Nothing else meanwhile:** in `Float`, `pressed` (a cell pressing the hero's place, or the grasp holding him) keeps
  him from any blow of his own; hook, glass, souls and throw wait for `waves.Quiet >= AloneAfter`.
- **Felled:** hands, sand and stones are calmed, the grasp let go, the schedule cleared.
- **Look:** shapes of code (`ReaperShapes.Hand`, `Stone(kind)` of 3 kinds, `Heap`); paints `HazardPaint.Bone` and
  `Stone` (ink: grey bone, charcoal stone; TrueColours: ivory and grey). The bones' furrows were toned down: on the
  forearm they stood out as stripes.
- **Still unlike his own bones and props** (stills sent to the user 2026-12-11, not yet judged):
  - the hands are whiter and shorter in the finger than his own; their claws are crimson (his are dark) - meant so,
    they hurt;
  - bones of tubes and balls, no wrist bones; one shape (a larger hand, a smaller beside it);
  - the stones have the shader's strokes, not a stone's texture, and flat crimson marks;
  - the sand is a sheer crimson curtain with grains, not a stream of grains, and pours from no hourglass seen;
  - a held hero has no pose of his own (he stands);
  - real models only on the user's word.
- **Tests:** `ReaperWavesPlayTests` (11), `ReaperLogicTests` (+3), `WaveFairnessTests` (hands, stones and sand; +2),
  `MotorLogicTests` (+1). Shots: `TempReadmeMedia.M123_ReaperWaves`, `M124_ReaperWavesInk` (local, never committed).

## v0.248.1 – his waves' models: the concepts, and the game ready for them (the user: "Jasne ze chci skutecne modely aby to bylo jako u ostatnich")
- **Concepts** (ChatGPT, the chat "Guillotine Blade Sheet", waiting for the user's approval - no TRELLIS before it):
  `ArtSource/ref/weapons/reaper_hands.png` (three skeletal forearms and hands out of a mound of earth: open and clawing;
  grabbing, a smaller one beside it; snatching aside in the rags of a shroud - crimson claws) and `reaper_stones.png`
  (five gravestones torn out with their earth and roots: round-topped with a cross and a chipped corner; a stone cross
  with a diamond; a gothic arch with an hourglass; cracked, with a skull; a wheel cross with a broken ring - crimson only
  in what is cut into them). `Tools/trellis/crop_items.py` cuts them into `gravehand1..3`, `gravestone1..5`.
- **In the game** (as the Executioner's blades, `executioner-boss.md` v0.244.0): `Reaper.HandModels` / `StoneModels` =
  `ExecutionerShapes.Models(model, "GraveHand" / "Gravestone", ReaperShapes.HandModelKinds 3 / StoneModelKinds 5)`;
  `LevelKitFactory.Reaper` hides them in his prefab.
  - `GraspingHand.Burst`: `ExecutionerShapes.Copy(…, tall: ReaperShapes.HandTall, widest: HandWidest 0.85)`, which one by
    `ExecutionerShapes.Pick(x, HandSpacing, row, kinds)`; mirrored, turned and sized by place as the hand from code
    (so `WaveFairnessTests`' `HandTall * 1.06` still holds). `Modelled` says which it is.
  - `Tombstone.Drop`: `Copy(…, wide: 2 * HalfWidth)` - as wide as it strikes, as tall as it was made (`Tall`, in place of
    `ReaperShapes.StoneTall` for its fall, its strike and its sinking), driven in `Tall * ReaperShapes.StoneRoots` (0.15:
    the earth and roots under its foot) in place of `Sunk`. The Reaper picks among as many kinds as he has models.
  - Without his model the shapes from code stay (`ReaperWavesPlayTests` 11/11 that way).
- **Found on the way:** `Reaper.ShowBody(false)` (gone into the dark) puts out every renderer under his visual - it
  would have put out the hidden templates too, and a wave called meanwhile would have copied them unseen.
  `bodyRenderers` leaves out `GraveHand*` and `Gravestone*`.
- **Done in v0.249.0** (below). What was still to do then (step by step in `Docs/Rozpracovano.md`, v0.248.1): TRELLIS, `ai_hazards.py -- Reaper …`, his prefab
  rebuilt, close-ups from every side (`TempReadmeMedia.M125_ReaperModels`), the test
  `HisHandsAndStones_AreHisModels_NeverTheSameBesideIt_SeenEvenWhileHeIsInTheDark` (written, not committed: it needs the
  models).

## v0.249.0 – his waves' models are in (the user, on the concepts: "Schvaluju")
- **What is there:** `GraveHand1..3` (4000 triangles each, 1.1 m tall, 0.64 / 0.78 / 0.86 m wide, crimson claws of 101 /
  132 / 34 triangles) and `Gravestone1..5` (2758 / 2588 / 2630 / 2563 / 2848 triangles, 1.0 m wide, 1.72 / 1.85 / 1.82 /
  1.64 / 1.93 m tall, what is cut into them a crimson shell of 284 / 96 / 150 / 79 / 383 triangles) in
  `ArtSource/ReaperAI.blend` and `Art/Enemy/Reaper.fbx`, each with two material slots (ink, crimson), textures
  `Art/Enemy/ReaperGraveHand<N>Albedo.png` / `ReaperGravestone<N>Albedo.png`, materials `Materials/ReaperGrave…Body[Crimson].mat`.
  His body, rig and scythe are the same as before (compared FBX to FBX).
- **How** (`ai-models.md`, section 4, has the flags and why):
  `blender -b --python ArtSource/ai_hazards.py -- Reaper GraveHand1=gravehand1@1.1:4000:y-90:t0.26
  GraveHand2=gravehand2@1.1:4000:y180 GraveHand3=gravehand3@1.1:4000:y180:b0.51,0.30,0.88,0.09
  Gravestone1=gravestone1@w1.0:2500:o:r1.7:f0.1:z0.36:t0.245:b0.66,0.93,0.23,0.05
  Gravestone2=gravestone2@w1.0:2500:o:r1.7:f0.1:z0.36:t0.245` and `Gravestone3`, `4`, `5` as the second. Then his prefab
  rebuilt (a model's count of material slots changed, and the prefab keeps each renderer's list of materials).
- **What went wrong on the way:**
  - TRELLIS stood the first hand side on (87 degrees) and the other two back to front - mirrored against the concept.
    Its preview sheet (`_v1_sheet.png`) shows which of the four views is the concept's. `y-90`, `y180`.
  - Gravestones 4 and 5 came out with no crimson at all and 1-3 with five to eight faces: black in the ink. Three
    causes at once - the red cut into grey stone is too dull for the thresholds made for blood on black iron; what is
    cut in lies under the surface, so the nearest face of the model to a point of the fitted skin is the grey rim;
    and it is narrower than a face of a 2500-triangle skin. `r1.7:f0.1`, a ray down the normal, and the crimson as a
    shell of its own from a skin twenty times finer (`o`).
  - A bright red blot on the back of the third hand and a red point behind the first stone's plinth (made of smudges
    in the concept): painted over (`b`).
  - The first hand and the stones were darker than their concepts (mean brightness 0.13-0.21 against 0.24-0.26; on the
    ink too the texture's light and shade lift the ink, so a dark texture reads as a flat black shape): `t`, the
    texture lightened 1.43 times for the hand, 1.74 / 1.72 / 1.26 / 1.21 / 1.76 times for the stones.
  - Not a flaw of the models: red points at the stones' feet in the stills are grains of sand and ink from the
    impact (`CombatFx.Burst`); and the ink still of the stone wave shows the second row behind the first.
- **Still different from the concepts** (side by side sent to the user 2026-12-11; no claim that they match): faceted
  low-poly outlines close up; the lichen (a light patch of the texture), the fine tracery and columns of the gothic
  arch, the deep crack of the skull stone, the single rags of the third hand's shroud and the wrist bones are
  simplified; the crimson is a flat shell, not a cut with depth, the skull's eyes small and dim in the ink, the stone
  cross's diamond smaller; roots and earth shorter and coarser (under the floor once a stone stands - to the stone's foot since v0.249.1, not 15 % of its
  height - seen only as it falls); the hands' mounds of earth smaller; in the temporary true colours the lit faces of
  the stone are lighter than the concept's since the tone was matched, most on the two crosses; the backs are
  TRELLIS's own; in a wave the hands are mirrored, turned +-28 degrees, leaned +-7 and sized 0.88-1.06 on purpose.
- **Load, not measured on the phone:** a row of stones is 29-31 copies of about 2700 triangles (some 80 thousand, two
  rows under half his life 160 thousand); a hand's model is drawn only while it is out of the floor, 17 at once at
  most (68 thousand). The Backlog says what to do if the phone slows.
- **Tests:** `ReaperWavesPlayTests.HisHandsAndStones_AreHisModels_NeverTheSameBesideIt_SeenEvenWhileHeIsInTheDark`
  (3 and 5 models, each with a crimson part of 20 triangles or more, hidden beside him, seen in a wave called while
  he is in the dark, never the same beside it, hands `HandTall * 0.8 … 1.12` tall, stones 1.5-2.1 m and driven in
  `Tall * StoneRoots`). `ReaperWavesPlayTests` + `ReaperPlayTests` 22/22; edit mode `WaveFairnessTests`,
  `ReaperLogicTests`, `LevelKitTests`, `VersionStampTests` 91/91. Shots: `TempReadmeMedia.M125_ReaperModels` (each
  model from five sides in true colours and two in the ink; it turns the model's holder, not the camera - behind
  the room's wall the back views were empty; triangles by `GetIndexCount`, an FBX's mesh is not readable).

## v0.249.1 – the gravestones stand on the stone's own foot (the user: "Ty nahrobky levituji", "Tak prece vidis kde je pata tech kamenych nahrobku")
- **What was wrong:** a stone was driven into the floor `Tall * ReaperShapes.StoneRoots` = 15 % of its height, a share
  guessed in v0.248.1 from the models' breadth by height. The earth and roots torn out with a stone are 22-26 % of
  it: each stood on its clod of earth, the stone's foot 10-20 cm over the floor.
- **Now the model says where its foot is:** its origin is at its ground line (`ai_hazards.py`, flag `g`: 0.24 / 0.26 /
  0.22 / 0.25 / 0.23 of the height for `Gravestone1..5`, which leaves 0.41 / 0.48 / 0.40 / 0.41 / 0.44 m under it).
  The lines were read off `Tools/trellis/foot_probe.py`'s flat front views (a tick every 5 %) and set 2-3 % over the
  lower edge of the plinth, so no earth shows under the stone anywhere; the clods beside the foot still show.
  `blender -b --python ArtSource/ai_hazards.py -- Reaper Gravestone1=@g0.24 Gravestone2=@g0.26 Gravestone3=@g0.22
  Gravestone4=@g0.25 Gravestone5=@g0.23` moves only the lines of what is in the file (4 s); made anew, `:g0.24` and
  so on is added to v0.249.0's commands. No prefab rebuild (the same material slots).
- **In the game:** `ExecutionerShapes.Copy(…, out under, …)` gives how much of a copy is under its model's origin
  (0 for a model with its origin at its lowest point: the hands, the Executioner's blades and stakes).
  `Tombstone.Roots` = that (or `Tall * StoneRoots` for a model that does not say); `Tombstone.DrivenIn` = `Roots` +
  `HalfWidth * |sin(tilt)|` - a stone leans up to 9 degrees, and the higher end of its foot would lift off the floor
  by up to 8 cm. What stands over the floor is 1.15-1.5 m of it (1.4-1.64 m before). Its fall, strike and the wave's
  timing are as they were; its earth and roots are still seen while it hangs in the dark and falls.
- **Checked** on stills of the fight in both looks, the row enlarged: all five kinds stand with the plinth on the floor
  at the level of the hero's soles. The hands stand with their mound on the floor as before.
- **Tests:** `HisHandsAndStones_AreHisModels_…` now asks `Roots / Tall` in 0.18-0.32 and over the old 15 %, `Bottom` =
  `-DrivenIn`, `DrivenIn` within `Roots … Roots + HalfWidth * 0.16`, the top 1.05-1.6 m over the floor.
  `ReaperWavesPlayTests` + `ReaperPlayTests` + `ExecutionerWavesPlayTests` 28/28; edit mode `WaveFairnessTests`,
  `ReaperLogicTests`, `LevelKitTests`, `VersionStampTests` 91/91.

## Shared with the other bosses (v0.149)
- `BossRig` (`Combat/Creatures/BossRig.cs`):
  - `Build(visual, chestTo, headOnNeck)` gives the joints, hands, forearms, grip fingers and HeroHands.
  - `Bone(name)` finds any other bone.
  - `Grip(hand)` is where a fist holds a prop.
- `HeldProp`: `LongAxis(t, signed)`, `BladeAxis`, `Lay`.
- A new boss uses these instead of copying `SetupRig`/`LongAxis`/`Lay`/`Grip` from another (six copies until v0.149).
- The ShieldMonk keeps his own (his `Lay` rolls, his `LongAxis` also measures).

## Not done yet
- Balance by play.
