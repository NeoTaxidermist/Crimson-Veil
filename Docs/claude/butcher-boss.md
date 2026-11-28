---
name: butcher-boss
description: The Butcher, first boss (v0.117.0) – attacks, defence, numbers, counterplay, arena, tests, open parts of the proposal
metadata:
  type: project
---

# The Butcher – first boss fight (v0.117.0)

User asked: "Udělej to a hlavně to popiš" – build the minimal first version of the fight proposed in v0.116.1
(Backlog "Řezník – souboj s bossem") and describe it well. The model is from v0.116.0 (`ArtSource/butcher_build.py`).

## Files
- `Scripts/Runtime/Combat/Creatures/Butcher.cs` – `Butcher : CreatureBase` (state machine, poses, weapons) +
  `ButcherLogic` (engine-free rules: `Choose`, `Share`, `PoiseOf`) + `ButcherPose` (pose table).
- Core hooks added for him (usable by later bosses):
  - `CreatureBase.Stagger()` is now `virtual` (the hook overrides it: a shield block bounces the hook).
  - `CreatureBase.HitReel` (protected virtual, default `HurtReel`): 0 = the creature does not reel from blows.
  - `DamageKind.Crush` (appended at the end of the enum): **the shield and the parry do not stop it**
    (`PlayerHealth.ReceiveHit` gates both branches with `info.kind != DamageKind.Crush`).
- Editor: `LevelKitFactory.Butcher` (capsule h 3, r 0.75; `RiggedCreature(go, "Butcher", 9, 3, 5)`: apron Tatter.0/1,
  chains Tatter.2/3), catalog entry "Řezník (boss)", prefab `LevelKit/Prefabs/Butcher.prefab` (built alone with
  `e.build()` + `SaveAsPrefabAsset`, NOT via `LevelKitCatalog.Prefab()`, which rebuilds every prefab).
- Arena: menu **Crimson Veil → Build Butcher Arena (Test Room)** (`ChapterScenes.BuildButcherArenaInTestRoom`).
  It removes the "Wall (plug)" and adds "ButcherArena": a floor at (−2, −3) 22×6, end wall at x 9.5, a beam at
  y 8.6, and the Butcher at (2, 0). The test room is saved with it: in the test room go right, under the wall.
- Tests: `Tests/PlayMode/ButcherPlayTests.cs` (7, real hero prefab + real Butcher prefab).

## Numbers (all `public const` on `Butcher`)
| | value |
|---|---|
| health | 24 (wraith ~3) |
| walk / sight / turn | 1.15 m/s, 11 m, **1.1 s to turn round** (only while walking) |
| chop | windup 0.95 s, blow 0.22 s, reach 3 m, 1.5 dmg Crush (+ floor shock 0.4× at reach+0.6 m), **stuck 1.3 s** |
| sweep | windup 0.6 s, blow 0.32 s, reach 2.6 m, 1 dmg Slash |
| hook | windup 0.6 s, 15 m/s, range 9.5 m (thrown at 4–8 m), 0.5 dmg Pierce, stuck in stone 3.2 s, cooldown 4 s |
| belly | windup 0.35 s, 0.22 s, reach 1.6 m, 0.5 dmg + shove (14, 6) |
| recover / stagger | 0.65 s / 2.2 s |
| poise | 7; Pierce ×1.5, Lash ×0.6, min 0.25 per hit; shield block +1.5 |
| damage share | front 0.5, back 1.25, head ×2, staggered 1.25 |
| shrug | 4 hits within 2.2 s → belly |
| crimson | 30 |

## How each attack works and how to beat it
1. **Chop (sek shora)** – in reach and facing the hero, alternating with the sweep. A long raise over the head
   (crimson telegraph), then the cleaver comes down and **bites into the floor for 1.3 s**. Crush: the shield does not
   hold it, nor the parry. Counter: step out of the 3 m reach (or behind him), then punish while it is stuck.
2. **Sweep (mávnutí)** – waist-high swing, shorter windup. Slash: **the shield holds it** (once formed, Hardness ≥ 0.7);
   the block fills his poise. Counter: shield, or jump/back off.
3. **Hook (hák na řetězu)** – when the hero is 4–8 m away and the hook is back. Thrown straight at the hero.
   - Caught: tears the hero to him (even when the scarf absorbs the hit – `Shove` uses `Motor.ApplyKnockback`
     directly), then a **quick chop** (0.6× windup).
   - **Shield up when it arrives: it bounces back** (`Stagger` override → Recover). The proposal said "a well-timed
     blow bounces it"; it is the shield, because that already reaches Stagger.
   - Missed: if it strikes stone it bites in and becomes a **whip ring** (`ButcherHookRing`, a runtime
     `GrapplePoint`) for 3.2 s – a way over/behind him. Nothing hit: it falls back at the chain's end.
4. **Belly (náraz břichem)** – hero closer than 1.3 m, **in front or behind**: short windup, then a heave that throws
   the hero off (shove 14, 6), also through the scarf. Answers hugging him and cornering.
5. **Shrug** – 4 hits within 2.2 s start the belly at once: he cannot be beaten in one long string.

## Defence
- **Heavy body**: he never reels from blows (`HitReel` 0) except while staggered.
- **Poise 7**: blows fill it (spear ×1.5, whip ×0.6, shield block +1.5). Full → **Staggered 2.2 s** (kneels on the
  cleaver), takes 1.25× damage, poise resets to 0.
- **Apron**: from the front half damage, his back 1.25×, the sack on the head (point higher than 2.45 m) ×2 on top.
- **Slow turn**: 1.1 s, only while walking → getting behind him (whip ring, slide) is the main opening.

## Poses
`ButcherPose.Body` table per state; the cleaver arm = slots armL/elbowL mapped to the camera-side arm (monk trick
`visual.TransformDirection(Vector3.right).x`), the hook arm the other one; legs via thigh/knee joints (stride).
`PlaceWeapons` lays the cleaver along the forearm with the edge toward the blow (down in Stuck); the hook in the other
fist, in flight at `hookAt` with a LineRenderer chain. Verified on in-game shots (v0.117.0): windup, stuck, sweep,
hook in flight, staggered kneel.

## Not done yet (Backlog item stays open)
Grab onto the hook, meat throw + slick puddle, cleaver guard vs arrows/spear, feeding/healing at hanging meat,
phases (<50 % chain torn off + faster + hooks from the rail, <20 % spinning frenzy), a story/chapter placement,
own sounds (uses Cue.Dissolve for the chop), a health bar for the boss. Balance is untested by a human player.

## Pitfalls found
- The scarf absorbs the first hit (`ReceiveHit` returns false) – a pull or a shove riding on knockback silently did
  nothing. Use `Shove` for effects that must happen.
- The shield only blocks once formed (Hardness ≥ 0.7); raised during a 0.6 s windup it is too late in tests.
- A shield ring held up near him strikes him → counts as hits → shrug. Tests raise it out of reach first.
- In-game shots: catch the hook ≥ 0.3 s into flight; poise hits in one frame do not count (hit cooldown) – space them.
