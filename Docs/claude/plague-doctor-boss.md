---
name: plague-doctor-boss
description: The Plague Doctor, second boss (v0.119 model, v0.120 first fight in his own test room) – attacks, defence, numbers, room, IBoss bar, core hooks, tests, pitfalls, what is left
metadata:
  type: project
---

# The Plague Doctor – second boss

History:
- **v0.119.0:** the model (user: "Udělej morového doktora").
- **v0.120.0:** the first version of the fight, in a test room of his own, chosen from the menu (user: "postav ho ve vlastní testovací místnosti").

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
  - `PlagueDoctorPlayTests` (8);
  - `PlagueLogicTests` (6, EditMode);
  - `MenuPlayTests`: 3 cards within the picture; the Plague Room card loads with him alone.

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

## Not done yet (Backlog)
- **Crows** from his coat (the existing CrowSwarm).
- **Phases:**
  - under 50 % the mask cracks: faster, and the miasma spreads by itself;
  - under 20 % the whole hall fills with mist and only the censer and his eyes show.
- His own sounds (now Absorb / SwingWhip / ArrowHit / Block stand in).
- The coat's hem SpringBones were not tuned.
- Balance: no human has played it.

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
