---
name: butcher-boss
description: The Butcher, first boss (v0.117 fight, v0.118 the whole proposal + bigger model) – every attack, defence, phases, numbers, counterplay, arena, HUD bar, sounds, tests, pitfalls
metadata:
  type: project
---

# The Butcher – first boss fight

- v0.117.0: the minimal fight (user: "Udělej to a hlavně to popiš").
- v0.118.0: the user said "Udělej to všechno. A taky vylepši ten model, je trochu odfláknutý. A myslím, že by měl být
  ještě o něco větší". Done:
  - everything left of the proposal;
  - the model reworked and scaled 1.35 → 1.5 (3.31 m);
  - a boss life bar and his own sounds.
- Open: a place in a chapter, and balance by a human player.

## Files
- **Fight**
  - `Scripts/Runtime/Combat/Creatures/Butcher.cs`:
    - `Butcher : CreatureBase`: the state machine, poses and weapons;
    - `ButcherLogic`: engine-free rules (`Choose(Situation)`, `PhaseAt`, `Share`, `PoiseOf`, `Shrugs`);
    - `ButcherPose`: the pose table.
  - `Scripts/Runtime/Combat/Creatures/ButcherProps.cs`:
    - `ButcherMeat`: the thrown lump, a ballistic arc (`Aim`);
    - `SlickPuddle`: the slick, `GripAt`;
    - `FallingHook`: hooks raining from the rail, plus `HangDown`, which orients an imported part by its longest axis;
    - `ButcherCarcass`: a hanging side of meat to feed on, cut down in 3 hits.
- **Core hooks**
  - v0.117:
    - `CreatureBase.Stagger` is virtual;
    - `CreatureBase.HitReel` was added;
    - `DamageKind.Crush` passes the shield and the parry.
  - v0.118:
    - `MotorLogic.Grip`: ground acceleration and deceleration scale on the ground;
    - `PlayerController.Holder` (`Func<Vector3>`) and `Struggles`: while held, the body sits where the Holder says, keys do not move him, weapons still work, and each jump or dash press counts as a struggle. `SlickPuddle.GripAt` feeds `Motor.Grip` every frame.
- **UI**: `Scripts/Runtime/UI/BossBar.cs`, holding `BossBar` and `BossStroke`. `ScarfHud.Ensure` creates it.
- **Sounds** (`GameSound`): new cues `BossChop`, `BossRoar`, `BossChain`, `MeatSplat` and `BossStep`, built from SoundSynth parts:
  - `Mix` normalises;
  - `Roar` is Hurt slowed 1.9×, with tanh saturation;
  - every cue must stay under 2 s and peak at 0.8 (`HitFeelTests` / `MoveSoundTests`).
- **Art**: `ArtSource/butcher_build.py` (SCALE 1.5). Extra parts in the FBX, hidden at runtime and cloned:
  - `Carcass`: side of meat on an S-hook, origin at the hook, hanging −z. Since v0.241.0 a rack of ribs from TRELLIS
    (`ArtSource/ref/weapons/butcher_ribs.png` → `ai/ribs_v1.glb`, `ai_weapons.py -- Butcher Carcass=ribs~`, then
    `boss_fingers.py -- Butcher`), its ribs facing the camera. Each clone goes through `FallingHook.Vary` (v0.241.1:
    turned up to 30° on its hook, some mirrored, width ±10 %, length ±5 %, all by its place) so no row repeats;
  - `MeatChunk`.
- **Editor**:
  - `LevelKitFactory.Butcher`: capsule h 3.3, r 0.82, centre 1.65.
  - Arena: menu "Build Butcher Arena (Test Room)". It adds two "arena meat" (`ButcherCarcass`) at (−8, 4.2) and (7, 4.2), hanging from the beam.
  - Own room (v0.145, the user: "kde je testovací místnost pro řezníka"):
    - menu "Build Butcher Room" (`ChapterScenes.BuildButcherRoom`) builds scene `ButcherRoom`, the bosses' hall with him at x 5;
    - two "hall meat" at (−8, 4.2) and (13, 4.2), clear of the hall's ledge at −4;
    - the second card in the menu, "Řezník", picture `Resources/Chapters/ButcherRoom.jpg`;
    - `BuildBossRoom(..., extra:)` adds a boss's own props.
  - **`ButcherCarcass` lives in `ButcherCarcass.cs` (v0.146).** In `ButcherProps.cs` a component the editor put in a scene was saved without its script (`m_Script: {fileID: …}` with no guid; Unity warns "The referenced script (Unknown) … is missing"). So the meat was gone in the game, in the arena too. **Any MonoBehaviour placed in a scene or a prefab by the editor needs a file of its own name.**
  - Prefab: rebuild ONLY the Butcher entry (`e.build()` + `SaveAsPrefabAsset`), never `LevelKitCatalog.Prefab()`.
- **Tests**:
  - `Tests/PlayMode/ButcherPlayTests.cs`: 15 tests;
  - `Tests/EditMode/ButcherLogicTests.cs`: 9 tests;
  - `MenuPlayTests` expects exactly one creature in the test room, the Butcher.

## Numbers (`public const` on `Butcher`)
| | value |
|---|---|
| health | 30 |
| walk / sight / turn | 1.2 m/s (×1.3 raging), 12 m, **1.1 s to turn** (only while walking) |
| chop | windup 0.95, blow 0.22, reach 3.3, 1.5 **Crush** (+ floor shock), **stuck 1.3 s** |
| sweep | windup 0.6, 0.32, reach 2.85 (touch centre 0.8×reach, r 1.25), 1 Slash |
| hook | windup 0.6, 16 m/s, range 10 (thrown 4–8.5 m), 0.5 Pierce, stuck 3.2 s, cooldown 4 (2.5 raging) |
| belly | below 1.45 m in front or behind; windup 0.35, reach 1.75, 0.5 + shove (14, 6) |
| **grab** | below 2.1 m in front (hero not more than 1.2 m above him); windup 0.45, reach 0.3; **no shield**, dodged by roll/dash/invulnerability; hold 2.6 s; freed by **6 struggles** (jump/dash) or **3 hits**; else **slam 1.5 Crush**; cooldown 7 |
| **meat** | beyond 8.5 m (out of the hook's reach), hero ≥ 2 m above him, or hook not back and over 4 m; up to 16 m; windup 0.7; 0.75 Bash; slick 7 s, half-width 1.15, grip 0.12; cooldown 5 |
| **guard** | an arrow flying at him from in front, or an Arrow/Pierce hit from the front (in Walk/Recover); 1.4 s; front hits turned (`AcceptHit` false + `Deflection.Report`), back hits land; walks into the shots at 1.3; cooldown 3.5 |
| **feed** | under 60 % life, a carcass within 14 m, cooldown 12; heals 1.6/s up to 3.5 s, each carcass holds 5; head blow (above 1.9 m while bent) → **Staggered**; carcass cut in 3 hits → falls, spoiled |
| **phases** | ≤ 50 % rage: roar, wind-ups ×1/1.25, walk ×1.3, hook cooldown 2.5, **hooks fall** every 3.2 s on the hero's x (crimson mark 0.8 s ahead, 0.75 Pierce). ≤ 20 % frenzy: roar again, hooks every 2.4 s, **spin** (below 5 m, windup 0.55, 2.2 s, 1 Slash r 2.9, follows at 2.2 m/s, cooldown 6) then **dizzy 1.6 s** (open) |
| roar | 1.3 s; at 0.3 s it shoves a hero within 3.2 m |
| recover / stagger | 0.65 / 2.2 s |
| poise | 7; Pierce ×1.5, Lash ×0.6, min 0.25; a shield block adds 1.5 |
| damage share | front 0.5, back 1.25, head ×2 (above 2.7 m, or 1.9 m while feeding); **open** (stuck, dizzy, feeding) counts as the back; staggered 1.25 |
| shrug | 4 hits within 2.2 s → belly |

## Decision order (`ButcherLogic.Choose`, in Walk)
Before `Choose`:
1. A pending roar.
2. Feed, when life is low and the hero is not hugging him.
3. Guard, when an arrow is coming.

Then `Choose` picks the first that applies:
1. Belly (hugged).
2. Spin (frenzy, ready, under 5 m).
3. Grab (ready, under 2.1 m).
4. Chop and sweep in turn (under 3.3 m).
5. Hook (4–8.5 m).
6. Meat (see the table).
7. Otherwise walk.

## Counterplay (also in README, for players)
- **Chop**: step out of the 3.3 m reach, then punish while it sticks.
- **Sweep**: the shield holds it.
- **Hook**: the shield bounces it. A missed hook is a whip ring, a way behind him.
- **Grab**: do not stand before him; roll or dash through it. If caught, mash jump or strike him.
- **Meat**: stay off the slick.
- **Feeding**: cut the meat down early, or hit his head while he feeds.
- **Rage**: watch the crimson marks on the floor.
- **Frenzy**: keep away from the spin, then use the dizzy opening.

## Model rebuild (v0.127, the user: "brutálně vylepši modely a animace … aby odpovídali kvalitativně naší herní postavě")
- Arms: `limb` (now in sculpt_kit) along `chain([shoulder sunk in the trunk, shoulder, mid, elbow, mid, wrist])`, the path's arc remapped so the elbow sits at t 0.5 (`_te`); `arm_r` muscles: deltoid cap, biceps, triceps long and outer heads, brachialis, elbow point, flexors/extensors, veins. `cap0=True`: the arm's open root stood out of the shoulder as a spike.
- Trapezius in `torso_disp`; the trunk and apron rows from `smooth_rows` (Catmull-Rom): sculpt_kit's `dense` eases into every key and left a ridge at each (bands like a puffer jacket). Bib edges hemmed (`_he`).
- `ButcherEyes` slot (GLOW) for the eyes only; arms alike at rest; no DECIMATE, no SUBSURF (57k verts).
- `Butcher.Grip(hand)`: cleaver and hook at the fist's grip.
- **v0.128:** the apron below the belly hung plumb from it, ~0.3 m in front of the legs: in the side view it read as another pair of legs. `APRON_KEYS` below 1.14 now pull in under the belly to the belt (1.04: ry 0.4, cy -0.11) and fall close over the thighs (ry ~0.28, cy -0.02). Check a garment's side silhouette in the game: the side view is what the player sees.
- **Hair (v0.132):** nape hair vanished inside the trunk (short neck, high hump). Instead a tuft through a frayed rip at the back of the crown (13 locks, gravity 1.1 so they spill over) and limp locks under the sack's lower edge at the sides (r 0.016, gravity 0.9); straight stiff locks there read as spider legs.
- **v0.130 (a pointed belly):** the trunk's front fell from -0.63 to -0.41 m in 8 cm at the belt, and the apron bib had a sharp row at 1.26. Now both are round arcs (`TORSO_KEYS` 1.48-1.02, `APRON_KEYS` 1.5-1.06 a few cm off the belly), the belly's sag gaussian wider (0.14).
- **v0.129 (an edge across the back):** it was the trunk's outline against the huge arms behind it, plus arm roots standing above the shoulder line and a flat shoulder shelf. Fixes: arm roots sunk and slimmed (`arm_r` × 0.8→1 over t 0–0.2), a rounded dome of `TORSO_KEYS` at the top, the trapezius broader, lats bridging back and arms (`|side|` ≈ 0.8–0.9), the back's terms weighted by `bk = max(0, -fy)^2` (no kink at the flanks), the neck fat blobs removed (they poked out of the new dome as dark discs).

## The chain torn off the belt (v0.134)
In the first roar of rage (phase 2, `RipAt` 0.3 s into the Roar) the hook arm goes down to the hip and flings up; the outer belt chain (bone `Tatter.3.0`, scaled to 0.001 so its links and hook vanish) becomes a `FlungChain` (`ButcherProps.cs`): 8 verlet links (0.07 m) behind a hook head drawn as a curved LineRenderer, thrown on an arc that reaches the hero's chest in 0.55 s. It strikes once in flight (0.5, Slash), lands with a clank (`BossChain`), lies 4 s and is gone. Floor tests use `IsObstacle` so it never lands on the hero. `ChainRipped` says it happened; test `InHisFirstRage_HeTearsAChainOffHisBelt_AndFlingsItAtTheHero`.

## Close-up pass (v0.136, models are for cutscenes)
- Anything laid on a surface must use the surface as it is *made*: `on_torso` (trunk rows + `torso_disp`) and `on_apron` (smoothed `_AROWS` + `apron_disp`). Points from the bare key rows floated off or sank into folds and bulges.
- Straps: one loft per side, bib corner -> over the shoulder (x held, z up to 1.878 where the ring narrows to x) -> down the back crossing to the belt.
- Stains are thin patches (`stain_patch`, `drip_patch`) 4-5 mm over the leather, counter-clockwise as seen from the front so they face out (Unity culls back faces).
- A narrow groove (the sewn mouth) is bridged by the mesh's chords: what lies in it is hidden. Widen the groove and lift what lies in it.

## Pitfalls found
- The scarf absorbs the first hit (`ReceiveHit` returns false), so the hook pull and the belly use `Shove` (`Motor.ApplyKnockback`).
- The shield only blocks once formed (Hardness ≥ 0.7). A shield ring held near him counts as hits and makes him shrug.
- His generic turning resets `turnTimer` outside Walk. FeedWalk counts its own turn; otherwise he never turned to the meat.
- `GetComponent<T>() ?? Add…` does not work in Unity (fake null). Use `TryGetComponent`.
- The FBX material is not called "ButcherCrimson" at runtime. Find the crimson material by colour (`IsCrimson`).
- **Held hero placement**: the hand of the hook arm can be on the far side of his body, so the held hero was hidden behind him. He is held at a fixed point instead: Facing × 1.45, +1.15.
- **Reading poses from shots**: the side view can mislead. Measure the head's x against the hips (the roar has the head 0.36 m behind the hips; it looked like a stoop).
- **In-game shots with the HUD**: make the root HUD canvas `ScreenSpaceCamera` on the shot camera and render to 1920×1080.
- **Poise in tests**: hits in one frame do not count (0.12 s invulnerability). Space them out.
- **Phase in tests**: lower his life with `Health.TryDamage` (no poise). The phase is checked every frame.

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
- **Butcher:** the blood strikes only as it bursts (`BloodGeyser.StrikeFor` 0.08 s after it has risen; till then all
  the 0.3 s it stood, which left a 0.1 s window for the jump), 1.3 m tall, 0.45 m each way. Raging, the blood's first
  warning comes 0.8 s after the meat is hoisted (`HangingCarcass.Lasts`; `BloodAfterMeat` is gone). Frenzy:
  `FrenzyBeat` = `Warning + BeatAfter` 1.5 s, `FrenzyBeats` 4. `WaveEvery` / `RageWaveEvery` / `FrenzyWaveEvery` =
  6 / 4.5 / 3.5 s after the wave. The hook rain (`RainEvery` 3.6, frenzy 3 s) counts only while the hall has been
  quiet 1.2 s. PlayMode `ButcherWavesPlayTests.Raging_HisBloodComesOnlyOnceTheMeatIsHoisted_AndNothingElseOfHisMeanwhile`.
