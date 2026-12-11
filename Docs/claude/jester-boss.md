---
name: jester-boss
description: The Jester, third boss (v0.121 model, v0.122 first fight in his own test room) – knives (shield throws them back), flip over the hero + stab, laugh ring (jump it), shadows (decoys), dodge; numbers, files, tests, pitfalls, what is left
metadata:
  type: project
---

# The Jester – third boss

History:
- **v0.121.0:** the model (user: "Další boss"; the Jester picked as the most different from the other two).
- **v0.122.0:** the first version of the fight, in a test room of his own with a menu card (user: "šaška chci taky, tak prostě udělej obojí" – together with the Plague Doctor's crows and phases).

The idea, against the Butcher (weight) and the Plague Doctor (space): quickness and deceit. Never still, never where he seems; his own knives can be turned on him.

## Files
- **Fight:**
  - `Scripts/Runtime/Combat/Creatures/Jester.cs`: `Jester : CreatureBase, IBoss`, `JesterLogic` (`Choose`, `Share`), `JesterPose`.
  - `Scripts/Runtime/Combat/Creatures/JesterProps.cs`:
    - `JesterKnife`: a copy of his `Knife` part, flies straight. It strikes the hero for 0.75 Slash. When `PlayerHealth.BlockCount` rises (the shield held it), it turns back **homing on the thrower's chest** at ×1.15 speed and strikes any `Jester.All` member for 1.5 Pierce.
    - `LaughRing`: two fronts running out along the floor, each a crimson spark stream (a ParticleSystem with `CombatFx.BurstMaterial`). It strikes a hero whose feet are below `floorY + Height`: 0.5 Crush plus `Motor.ApplyKnockback` stun 0.8 s.
  - `GameSound`: `Cue.Bells` (two plucks, level −30). He jingles at every wind-up and at his steps; **his shadows never do**.
- **Model:** `ArtSource/jester_build.py` → `Art/Enemy/Jester.fbx`. Parts `Marotte` and `Knife` are put in his fists by the script (the marotte in the arm on the camera side).
- **Editor:**
  - `LevelKitFactory.Jester`: capsule (0, 1.2, 0), h 2.4, r 0.38; `RiggedCreature(go, "Jester", 6, 2, 5)`.
  - Catalog entry "Šašek (boss)". Rebuild ONLY this prefab.
- **Room:** `ChapterScenes.BuildJesterRoom` (menu **Crimson Veil → Build Jester Room**) → `Scenes/JesterRoom.unity`. `BuildBossRoom(path, levelName, bossId, spawnAt, bossAt)` is shared with the Plague Room: the same 40 m hall, the boss from the catalog.
- **Menu:** 4th card (`JesterRoomScene`, "ZKUŠEBNA – Šašek – Nože, salta a dvojníci").
  - With 4 cards they are 410×360, title 28, line 19.
  - Order: test room, Plague Doctor, Jester, chapter 1. Chapter 1 is last and chosen first.
  - Picture: `Resources/Chapters/JesterRoom.jpg` (960×540, shot in the room).

## Numbers (`public const` on `Jester`)
| | value |
|---|---|
| health | 16 (a shadow 0.5) |
| walk / sight / turn | 2.2 m/s, 13 m, 0.2 s; keeps the hero 3.5–6.5 m away |
| knives | 3–11 m; windup 0.5, a spring 1.6 m up, three knives in a 12° fan at 13 m/s at the top of it; cooldown 3.5 |
| flip | hero closer than 1.7 m (even behind him); windup 0.4, 0.6 s arc 2.6 m high, lands 1.8 m behind the hero (or before him if a wall is there), then a quick stab (0.2 s windup); cooldown 5 |
| stab | reach 1.7, windup 0.35, 1 Pierce, cooldown 1; the shield's stagger cuts it off (Recover) |
| laugh | 2.5–9 m, the hero not more than 1 m above him; windup 0.6; ring 8 m/s out to 11 m each way, 0.6 m high; cooldown 6 |
| split | under 10 m, when no shadow lives; 2 shadows at ±2.8 m (closer if a wall), live 9 s, flicker; cooldown 14 |
| dodge | the first blow after 1.2 s without one: a cartwheel away (0.4 s, 8 m/s), no damage; cooldown 2.5. Not during Stab/Knives, never from his own knife thrown back |
| shares | front 1, back 1.25, mask (higher than 1.9 m) ×1.5; reel 0.15 s |

Decision order (`JesterLogic.Choose`): flip (close) → stab → split → laugh → box (3–9 m, hero not above) → knives → keep distance.

## v0.134 – box, mock, phases, voice (user: "dodělej ty rozpracované věci u bossů")
- **Jack-in-the-box** (`JackInBox` in `JesterProps.cs`): BoxWindup 0.45 s → tossed in an arc to the hero's feet. It rattles while it winds (`ArmTime` 0.7), then pops when the hero is within 0.95 m: 1 Crush, knockback (side·4, 10), 0.5 s stun. Any hit breaks it before; it breaks 1.4 s after popping, or after 14 s. Cooldown 9 s, at most 2 at once. Decoys never toss one.
  - Pitfall: the flight linecast and the floor raycast at the target hit the hero's own capsule (the box popped mid-air, then landed 1.6 m off on his head). Both use `RaycastAll` filtered by `CreatureMotion.IsObstacle`.
- **Mock:** `WatchHeroSwing` follows `VeilController.IsAttacking`. A swing that starts and ends with the hero within `MockReach` 4 m and adds nothing to `hitsTaken` sets `pendingMock` (cooldown 4 s); in Walk/Recover he enters Mock (0.6 s, laugh), then is Taunted 3 s: walk ×1.4, cooldowns tick ×1.5.
  - Pitfall (test): he backs off while the hero forms the sword; from 2.6 m he was 4.3 m away when the blow came. The test starts at 1.6 m. The first `cast` only forms the sword; the second swings it.
- **Phases** (`PhaseAt`: ≤ 0.5 → 2, ≤ 0.2 → 3): each change laughs, shakes, bursts.
  - Phase 2: split at once and every 8 s; decoys in Walk/Recover copy his KnivesWindup, LaughWindup and FlipWindup. A decoy's laugh ring is illusory (no strike).
  - Phase 3: `JesterDark.Begin()` – a ScreenSpaceOverlay canvas (sortingOrder 40, under the HUD's 50), darkness 0.88 with a soft hole (radius 3.2 m) round the hero and red eye dots on every Jester. `Lift()` on his death fades it out (1.2 s).
- **Sounds** (`GameSound`): `JesterLaugh`, `JackInBox`.

## v0.242.0 – his stage's waves (the user: "ty mechaniky musí vynucovat pohyb po aréně")
- **Conduct** (`State.Conduct`, last in the enum): once the fight is on (`EngagedWithHero` → `fightOn`), every `JesterLogic.WaveEvery(phase)` (8.5 / 6.5 / 5 s, timer held while he conducts) he stops in Walk, raises the marotte like a baton (pose in `JesterPose`), laughs; at `ConductAt` 0.35 s `CallWave()`, at `ConductTime` 1.0 s Recover. No dodge while conducting. Decoys never conduct. Once fightOn he sees the hero anywhere in his hall.
- **Waves by turns** (`JesterLogic.WaveFor`): phase 1 trapdoors → sandbags → puppets; phase 2 sandbags+puppets, puppets+trapdoors, trapdoors; phase 3 always two (the second after `BagsFirst` 1.7 / `PuppetsFirst` 1.6 s).
- **Hazards** (`JesterHazards.cs`, procedural low-poly meshes from `JesterShapes`, ink + crimson):
  - `TrapdoorJack`: `ArenaWaves.Alternate` (spacing 1.7, beat 1.3, 4 beats), none within 0.9 m of him. Warning 0.7 s (seams glow, board rattles, bells), then the board flips open and a jack on a spring with a knife (a clone of his own knife) shoots up 1.5 m; strikes ±0.55 m from the floor to its top (Pierce 0.5). Answer: step onto the set that just sprang, or jump.
  - `Sandbag`: `ArenaWaves.Comb` (spacing 1.0) with a gap (`GapFor`, half 1.6, reach 3.4: away from the hero and from him), none within 1.2 m of him. Warning 0.8 s swinging at the ceiling with its floor shadow, falls at 22 m/s to the floor (Crush 0.75 – crouching does not help), lies 0.45 s, hoisted. Each bag turned and sized by its place.
  - `Marionette`: `ArenaWaves.Run` out from him (spacing 1.3, 7 m/s), none within 1.0 m. Lowered over the warning to feet 1.35 m up, dances 0.6 s (strikes 1.35–2.1 m: Slash 0.5), lifted. Answer: crouch or slide.
  - Each `Calm(thrower)` on his death: trapdoors gone, bags that have not landed gone, puppets lifted.
- **Pitfall:** primitives made in the same frame as the next cell's `FloorAt` raycast must lose their collider with `DestroyImmediate` – `Destroy` waits for the frame's end, and the next trapdoor stood on the stale box at the world's middle (a board floating 0.45 m up).

## Tests
- `JesterWavesPlayTests` (6): the jack strikes a hero on its trapdoor, a jump clears it; two sets, the other set safe until its turn; the sandbag strikes standing and crouched, one beside misses; the puppet strikes standing, dances over crouched; his conducting lets them loose by turns (gap away from hero and him, puppets nearest first); felled as he conducts, nothing strikes after.
- `JesterPlayTests.AHeroStandingOffAndShooting_IsStruckAgainAndAgain`: 12 m off, the bow every 0.9 s.
- `JesterPlayTests` (13): knives strike; a held shield throws them back and he is hurt; flip over the hero and stab from behind; the laugh strikes a hero on the floor; it passes under a hero on a crate; 2 shadows, a blow scatters one; first blow dodged, the next lands; the box lands at the hero's feet and springs him up; one blow breaks it; a missed blow → Mock, then Taunted; under half the shadows attack with him; under a fifth the dark falls and lifts when he dies.
- `JesterLogicTests` (7, EditMode).
- `MenuPlayTests`: 4 cards within the picture; the Jester card loads him alone in his room.

## Not done yet (Backlog)
- Balance: no human has played it.

## Model rebuild (v0.124, user: "brutálně vylepši modely a animace … aby odpovídali kvalitativně naší herní postavě")
- New helpers at the top of `jester_build.py` (candidates for sculpt_kit when the other bosses get them): `chain` (Catmull-Rom path with a 0..1 arc parameter), `limb` (a loft along a path with an anatomical section `prof(t, th)`: th 0 outer side, pi/2 front, pi inner, 3pi/2 back; it picks the outward winding itself), `ell`, `bump`, `bell`.
- Muscles are `bump`s on the section radius: thigh quads/vastus/hamstrings/adductors, kneecap and the hollow behind, two calf heads (the inner lower), shin ridge, ankle bones; deltoid, biceps, triceps, elbow point, brachioradialis.
- Third material slot `JesterEyes` (index `GLOW`): only it glows in the game (`RiggedCreature(..., boss: true)`); the crimson cloth gets `BossCrimson`.
- No SUBSURF on the body (224k verts with it): the lofts are dense enough; 58k verts.
- **Arms alike at rest.** The script poses "the arm on the camera's side" with one set of angles; with the left arm bent forward at rest and the right one hanging, he looked different facing each way (the marotte through his head facing left). Both arms now hang alike.
- **Props in the fist:** placed at the middle of the curled fingers (`Finger.X.0.1`–`Finger.X.3.1`), pointing where the action wants. Aligning them with the fist's own axis failed: the posed fist's axis rarely points where the knife should.
- **Faces:** `limb` winds its quads by the side (a mirrored ring flips them); `bell` faces were inward at first.
- **Hair (v0.133, "ty šaškovi vylepši"):** a flattened noisy blob of hair (`MASS`) under the hood's edge each side, locks growing out of it in two layers (9 long outer, 5 short over the mask's edge), plus 7 at the nape; `hair_lock(..., wave, flick, root, taper=0.78)`. Pitfalls: a flick added late and strong (from 55 % of the length) with a thin tip read as claws; a blunt taper (0.6) read as fingers; the mass must sit below the hood's top edge or it pokes out above it.
- **Hair (v0.132):** `hair_lock` (sculpt_kit) locks from under the hood's edge behind the mask (x ±0.098), falling along the jaw: broad (r0 0.027) and flat (0.3), low gravity, mostly downward. First try - thin even strands set off sideways from the face - read as cat's whiskers.
- **Cap points (v0.131):** sculpt_kit's `loft` takes each ring's frame from `frame(t)`, which swaps its reference axis when the tangent runs nearly along x: a point reaching sideways twisted there and looked broken in two (its seams too). The points are now built with rotation-minimising frames (parallel transport) and a capped tip; their Tatter weights blend between neighbouring bones (`BOUNDS` 0/0.2/0.4/0.8/1 match the bones' spans). Use the same for any loft that runs sideways.
- **Neck (v0.130):** there was none - the head's blob floated over the ruff with a gap. A loft from inside the tunic (z 1.53) up under the mask (1.75), r ~0.05, weighted Chest→Neck→Head, with two cords.
- **Shoulder puff (v0.129):** a ball on the shoulder read as stuck on. Now two `limb`s along a short path from the shoulder seam down the upper arm (`PUFF_PATH`): an ink one pleated (cos 8θ) swelling and drawn in again, a crimson one inside showing in the slashes.
- **Diamonds on a displaced tunic:** lay them with the same displacement (`dia_pt` uses `tunic_disp`), else the chest and shoulder-blade swellings push through them.

## Hair (v0.135, the user: "nerostou tomu šaškovi z divného místa" - models must hold up in cutscenes)
- v0.133 put a blob "mass" of hair on each side of the mask at cheek height and grew the locks out of it: from the front it read as earmuffs glued to the cheeks.
- Now the roots lie on the head's ellipsoid (`_scalp`, pulled in to 97 %) just behind the hood's front edge (y = HC.y + 0.018 / 0.045, two layers, 9 + 11 locks a side, temple down to behind the jaw). The hood shell stands ~2 cm off the head at the sides, so the roots are hidden and the locks come out of that gap. Directions fall mostly down (x 0.32→0.15, gravity 0.32) - wider spreads looked like a broom.
- Nape: 15 locks under the hood's lower rim (z = HC.z - 0.105), lengths varied by `(k*7) % 5` so they are not a comb.
- No `flick` on the ends: flicked ends read as fingers.
- Check hair with head close-ups from front, 3/4, side and back 3/4 (ortho 0.62 m round the Head bone), not the full turnaround.

## Pitfalls found
- **Spinning the whole body about the feet** (the somersault, the cartwheel): at 180° the body hangs below the feet, through the floor; mid-flip he seemed to stand on the hero's head and mid-cartwheel vanished. Now the visual turns about `SpinCentre` (1.15 m): `localPosition += middle − spin·middle`.
- **A knife thrown back along its own path** sails over him: he threw it from the top of his spring and has landed by the time it returns. Thrown back it homes on his chest.
- **The laugh ring as solid ellipses** read as two red blobs, not as sound. It is a stream of sparks now.
- **Shadows fresh out of him attacked at once** (their timers start at 0): they now get 0.6–2.2 s before they fight.
- **The boss rooms lost the Test Room's weapons (fixed v0.122.1):** the `TestRoom` component (arms the hero with every weapon) sat on a Test Room object that `BuildBossRoom` deletes. The hall now gets its own `TestRoom` (x −21…21).
- **Rebuilding a room by delete + `CopyAsset`** gave the scene a new GUID, out of step with `EditorBuildSettings` (which still held the old one). `BuildBossRoom` now copies over the existing file (meta and GUID kept) and replaces the build entry by path.
- **Shadows are `Instantiate(gameObject)` of him.** `IsDecoy` is set from a static flag during Instantiate, read in Awake. Private fields are not copied (not serialized), so their timers start fresh.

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
- **Jester:** `TrapBeat` = `Warning + BeatAfter` 1.5 s; `Sandbag.Warning` = `CombWarning`; his doubles are sequential
  (`BagsFirst` / `PuppetsFirst` are gone). His decoys keep to the real Jester's schedule (`Jester.Stage`, the static
  `conductor`): they start no blow either while his wave is at the hero. `JesterLogic.WaveEvery` = `ArenaWaves.Rest`.
  PlayMode `JesterWavesPlayTests.UnderHalf_WhatHeConductsComesOneAfterTheOther_NeverTogether`.
