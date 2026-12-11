---
name: plague-doctor-boss
description: The Plague Doctor, second boss (v0.119 model, v0.120 first fight in his own test room, v0.122 crows and phases) – attacks, defence, numbers, room, IBoss bar, core hooks, tests, pitfalls, what is left
metadata:
  type: project
---

# The Plague Doctor – second boss

History:
- **v0.119.0:** the model (user: "Udělej morového doktora").
- **v0.120.0:** the first version of the fight, in a test room of his own, chosen from the menu (user: "postav ho ve vlastní testovací místnosti").
- **v0.122.0:** the crows and the phases (user: "dodělej havrany a další fáze").

The idea, against the Butcher: distance and space, not weight. He keeps the hero at arm's length, fills the room with miasma and is never where the hero struck.

## Files
- **Fight:**
  - `Scripts/Runtime/Combat/Creatures/PlagueDoctor.cs`: `PlagueDoctor : CreatureBase, IBoss`, `CenserTarget`, `PlagueLogic` (`Choose`, `Share`, `Crowded`), `PlaguePose`.
  - `Scripts/Runtime/Combat/Creatures/PlagueProps.cs`:
    - `MiasmaCloud`: a ParticleSystem with `CombatFx.BurstMaterial`, a trigger box, `IDamageable` + `IArrowTransparent`.
    - `PlagueVial`: thrown arc, `Aim`, shootable.
    - `PlaguePool`: poison ticks.
- **Core hooks:**
  - `DamageKind.Poison`: like Crush, no shield or parry (`PlayerHealth` shieldable).
  - `IArrowTransparent`: `VeilArrow` flies through such colliders.
  - `MotorLogic.Pace`: max run speed factor, set each frame from `MiasmaCloud.PaceAt`.
  - `CombatFx.BurstMaterial`.
  - `IBoss` (BossName, Health, IsDead, EngagedWithHero, PhaseMarks, Phase): the boss bar shows any IBoss; Butcher and PlagueDoctor implement it.
- **Model:** `ArtSource/plague_build.py` (SCALE 1.3, 2.85 m with the hat). Parts:
  - `Cane`: origin at the grip, length +z; a crow skull knob at −z.
  - `Censer`: origin at the chain's top, hanging −z; cage + ember.
- **Crows (v0.122):** the existing `CrowSwarm` prefab. `LevelKitFactory.PlagueDoctor` sets `doc.CrowSwarmPrefab` from the catalog's "CrowSwarm" entry; `ReleaseCrows` instantiates it at his coat. `doc.Swarm` is the live one (a new one only when it is gone).
- **Phases (v0.122):** `Phase` (property), `PhaseMarks = {0.5, 0.2}`, `PlagueLogic.PhaseAt(life)`, `CheckPhase` each Tick (a pending cough waits for Walk/Recover), `Tempo` divides every wind-up. `MiasmaCloud.SpawnHall` = the hall mist; `OnDeath` scatters it.
- **Editor:**
  - `LevelKitFactory.PlagueDoctor`: capsule h 2.7, r 0.42; `RiggedCreature(go, "PlagueDoctor", 8, 2.5, 5)`.
  - Catalog entry "Morový doktor (boss)".
  - Prefab: rebuild ONLY this entry (`e.build()` + `SaveAsPrefabAsset`).
- **Room:** `ChapterScenes.BuildPlagueRoom` (menu **Crimson Veil → Build Plague Room**) → `Scenes/PlagueRoom.unity`. It is a copy of TestRoom with its essentials, backdrop and checkpoint kept. The rest becomes a 40 m hall:
  - floor, walls at ±20.5, a beam at y 8.8;
  - ledges at (−4, 2.6) and (10, 2.9);
  - hero spawn (−11), doctor (5).

  It is added to the build scenes.
- **Menu:** `MainMenu.Chapters` has a third card (PlagueRoomScene, "ZKUŠEBNA – Morový doktor").
  - Cards are 520×400 when there are 3 (they fit 1920).
  - The card picture is `Resources/Chapters/PlagueRoom.jpg` (960×540, shot in the room).
  - `HeroProgress.ChapterOf` gives 0 for it: nothing saved, nothing capped.
- **Tests:**
  - `PlagueDoctorPlayTests` (11; the arena holds the crows back with `crowTimer` 99 except in their own test);
  - `PlagueLogicTests` (8, EditMode);
  - `MenuPlayTests`: 4 cards within the picture; the Plague Room card loads with him alone.

## Numbers (`public const` on `PlagueDoctor`)
| | value |
|---|---|
| health | 18 |
| walk / sight / turn | 1.7 m/s, 13 m, 0.35 s; keeps the hero 3.5–7 m away (backs off, comes on) |
| cane | windup 0.45 (0.3 right after rising), 0.2 s, reach 2.6, 1 Pierce, cooldown 1.2; **shield → CaneBounced 1.1 s, open (×1.5)** |
| miasma | below 6 m, censer whole; windup 0.8, swing 0.4, cooldown 7. The cloud: half-width 2.6, height 2.8, 5 s; **scarf −0.3/s, pace ×0.55**; Lash or Bash scatters it, arrows fly through |
| vial | 3–12 m, windup 0.55, cooldown 3.5; arc ~9 m/s. Pool: half-width 1.2, 3 s, 0.5 **Poison** every 0.7 s. Broken in the air within 1.8 m of him: he takes 1.5 Poison |
| vanish | hero closer than 1.6 m, or behind him within 4 m; cooldown 10. Sinks 0.5 s, hidden 0.9 s (untouchable; eyes glint at the spot 0.5 s before), rises 2.2 m behind the hero (or in front if a wall is behind), then a quick cane |
| hop | 2 hits within 1.2 s → hop back 0.45 s at 7.5 m/s (~1.7 m), cooldown 2.5 |
| shares | front 1, back 1.25, mask (higher than 2.0 m) ×1.75, open ×1.5; reel 0.18 s |
| censer | 3 hits on its cage (`CenserTarget`, r 0.2) → broken, no more miasma |
| crows | 3–10 m (after the cane, before the vial); windup 0.8 (coat flung open), 0.5 s; the swarm from his coat hunts the hero; cooldown 12, only one swarm at a time |
| phase 2 (≤ 50 %) | cough 1.3 s; the mask cracks (crimson drips); every wind-up ×1.25 quicker; a miasma cloud (half-width 1.3, 3 s) left behind every 3.5 s while he fights |
| phase 3 (≤ 20 %) | cough; the whole hall drowns in dense mist (half-width 22): scarf −0.08/s, pace ×0.8, nothing scatters it; it lifts when he dies |

## Sounds (v0.134)
`DoctorCane` (cane thrust), `CenserSwing` (miasma), `VialBreak` (the vial shatters), `Cough` (phase changes), `CrowCaw` + `RopeSwoosh` (crows out of the coat), `DoctorVanish` (vanish and appear). All synthesised in `GameSound.Make`.

## Not done yet (Backlog)
- The coat's hem SpringBones were not tuned.
- Balance: no human has played it.

## Model rebuild (v0.125, after the Jester's)
- Hood (`HOOD_ROWS`, `hood_keep` cuts an oval face opening, `_he` its hem); hat brim a custom drooping disc (`brim_z`), crown pinched; seam and stitches over the crown; beak breathing holes; coat folds 11 × 0.03 m, belt gather, chest/blades, back vent; elbow bunching, glove gauntlets, boot heels and ankle creases.
- Third slot `PlagueEyes` (`GLOW`): glass eyes, the skull's stones, the censer's ember.
- No DECIMATE (it flattened him into facets) and no SUBSURF: 37k verts.
- Both arms alike at rest (as the Jester: the camera-side arm is posed with one set of angles). Cane and censer at the fist's grip (`Grip`: between `Finger.X.0.1` and `Finger.X.3.1`).
- **v0.126 (user feedback with a reference photo):** upright neck/head (bones and idle pose spine 4/chest 2/head 0), eyes at the mask's sides (e = HC + (±0.072, -0.072, 0.03), looking 0.8 sideways), face opening ±1.12 rad. The skirt: `coat_w` blends between the two neighbouring hem chains (a nearest-chain switch tore the coat into flaps swinging apart), front panels 30 % on the thighs, springs 14/6 (were 8/2.5); stride 0.95 m, thighs ±15° (±26° kicked the legs out of the coat).
- Pitfall: a `blob` `disp` is a radial factor, not an offset - a "droop" written as `-k * r^4` turned the brim inside out and left the rim tube floating. Build such shapes as their own grid.

## Close-up pass (v0.136, models are for cutscenes)
- `coat_surf` / `hood_at`: points on the coat and the hood as made (dense rows + disp). `coat_at` skips the folds - the slit's hem and the buttons floated off it.
- The coat's slit: `coat_disp` draws the ring's points in and next to the slit onto its line, so the cloth ends in a smooth edge (dropping faces left steps).
- Hood rows follow the skull (widest at the temples, in under the back of the head) and spread into the collar; the face opening narrows below the glasses (`face_half`).
- Gloved hand: `ell_loft` (rings across the hand along spread/palm_in) for wrist and palm; gauntlet flaring back into the sleeve; thumb from the palm's front edge at 0.32 of the bone, along it.

## Pitfalls found
- **Moving the hero in a test:** with `autoSyncTransforms` off, setting `hero.transform.position` and then letting the CharacterController move puts him back. Call `Physics.SyncTransforms()` after moving him. This made shots show the doctor "facing away".
- **States forced by reflection:** they keep his current Facing. Turning only happens in Walk, so keep the hero on the side he already faces.
- **The mist colour:** dark crimson at alpha 0.3 read as grey smoke. The mist now uses 0.62/0.03/0.08 at α 0.38, with more particles.
- **Test isolation in the full PlayMode suite:** `MinimapPlayTests` (and the menu tests) load real scenes and leave them standing, with their hero and Main Camera.
  - **Dormancy sleeps the creatures.** `DormancyWatch` puts to sleep every creature outside that far camera's picture, so the boss tests looked dead. The boss tests (Butcher and Plague) now set `DormancyWatch.Enabled = false` for their run and switch it back in TearDown.
  - **They clear stray heroes and creatures first:** any `PlayerHealth` or `CreatureBase` left in the scene is destroyed before the arena is built.
  - **The Plague Room menu test** loads the title scene again at its end.
  - **Lesson:** a boss test that passes on its own but fails in the full suite points to a scene an earlier test left standing.
- **The hero hung mid-pull:** the Butcher's hook pull threw the hero (stunned) through the air, and now and then he caught a lip (`LedgeHang`) and hung there, so the pull was lost.
  - Fix in `PlayerController`: no ledge probing while `Motor.IsStunned`.
  - The Butcher also no longer shoves with his bulk during HookPull or the pulled chop windup.
- **Ledges catch vials:** a vial thrown over the ledge breaks on it, with its pool on the ledge. That is intended and part of the room.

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
- **Plague Doctor:** `LooseRats` and `SendCrows` return when they are at the wall (`Schedule.AddSweep`), so
  rats-then-crows and crows-then-rats never share the hall (`SecondAfter` is gone); `CrowSweep.Gather` = `Warning`.
  The tide: `TideBeat` = rise 0.25 + `TideStand` 1.0 + `Breather` 0.8 = 2.05 s, so the next strips well up 0.9 s after
  the last sank. `PlagueLogic.WaveEvery` = `ArenaWaves.Rest`. PlayMode
  `PlagueWavesPlayTests.UnderHalf_HisCrowsSetOffOnlyOnceHisRatsAreAtTheWalls_AndTheOtherWayRound`.
