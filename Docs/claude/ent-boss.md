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

## The fight (`Combat/Creatures/Ent.cs`, `EntProps.cs`)
- **The hanged** are the level kit's own `HangedMan` prefab (set on `Ent.HangedPrefab` by `LevelKitFactory.Ent`),
  spawned in `Start` at each `Hang.<n>` and hung there: `HangedMan.Hang(anchor, length)` makes the rope's top follow the
  bough (kept in the play's plane, z of the body); `HangedMan.CutDown()` drops one as if its rope were cut. Ropes 0.55 /
  0.85 m (longer set the feet of those on the lower boughs on the floor). While they hang it heals 0.12/s each.
- **Roots** (`RootSpike.Raise`): the floor cracks (ink spurting, 0.75 s), then the spike bursts up (scaled 1.5x, risen
  out of the floor, `FallingHook.HangDown` + turned over to stand it up); a hero on it is thrown up. Phase 2: a second
  one 2.2 m on.
- **Sweep**: a bough swept low at 4.3 m (Crush). **Throw**: the hanged man nearest the hero torn off and flung
  (`ThrownBody`, his look cloned from his Visual). **Noose** (`DroppedNoose`): let down over the hero, follows him only
  0.2 s, falls in 0.55 s; still under it he is yanked up (knockback 14 up, 0.8 s).
- Choice (`EntLogic.Choose`): facing and near - sweep; facing, further - throw (while one hangs); seen at all - roots
  (they reach behind it too); facing - noose.
- **Bark** x0.6 from the front, back x1; a blow makes it bleed 3 s and a bleeding wound takes x1.2 (any side). Shields
  do not stagger a tree.
- **Phases**: under half it groans and shakes all the hanged off (no more healing; roots quicker); under a fifth it
  tears itself out and walks (0.85 m/s) after the hero.
- Sounds: `TreeGroan`, `BoughSweep`, `BarkSplit`, `RootBurst` (+ RopeSwoosh, RopeCreak, RopeLatch, MeatSplat, BossStep).
- Room `EntRoom` (the boss hall, the Ent 3 m further in), sixth menu card "Ent", picture `Resources/Chapters/EntRoom.jpg`.
- Tests: `EntPlayTests` (7), `EntLogicTests` (4), a menu card test (the Ent and its 4 hanged, nothing else).

## Not done yet
- Balance by play.
