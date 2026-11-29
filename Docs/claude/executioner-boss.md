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

## Not done yet
- Balance by play.

## Sounds (v0.140)
`AxeSwing` (verdict, sweep; softer for the sentence), `AxeBite` (the verdict into the floor, the charge into a wall),
`SentenceToll` (the mark locks: a deep bell of inharmonic partials, 1.6 s, faded - every cue must end under 2 s with the
room's tail), `PhantomBlade` (the blade lands), `ExecutionerRage` (the Butcher's roar pitched to 0.78 and faded out: cut
short it clicked), `SpentGasp` (two low breaths). Steps stay `BossStep`.
