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
