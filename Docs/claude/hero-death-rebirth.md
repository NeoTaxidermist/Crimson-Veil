# The hero's death and rebirth in the scarf's cocoon (v0.251.0)

The user, 2026-12-11: "Chci abys vylepsil animace smrti hrace. A bude se znovuzrozovat v pokleku jakoby obaleny v
kokonu z saly a postavi se." Before, a death was a burst, a hidden body and a respawn 1.4 s later with the captured
`GetUp` clip.

## How it runs

`PlayerHealth.LifePhase` (`Phase`, `PhaseTime`, `Reviving`, `Kneel`, `FellForward`, `RebirthCount`):

1. **Dying** (`FallTime` 1.2 s, at most `FallLongest` 3 s): the body stays, helpless (`PlayerController.Helpless`),
   and plays a captured fall - on his back (`Death`) for a blow from the front, on his face (`DeathForward`, baked
   from "standing death forward 01.fbx") for a blow from behind (`knockback.x * facing > 0.5`). The scarf's
   `Vitality` drains. It waits for the ground: slain in the air he comes down first.
2. **Shrouded** (`ShroudTime` 0.35 + `LiftTime` 0.25): the scarf winds over the lying body as a low mound
   (`ShroudLook`), the body is hidden, the bands whirl away, the picture goes dark (`DeathCurtain.Level`, a HUD image,
   applied in `LateUpdate` so it is not a frame behind). Over nothing (`Lost()`: under the kill line) there is no
   shroud, only the dark.
3. **Cocooned** (`CocoonFormTime` 0.35 + `CocoonHoldTime` 0.15): `player.Respawn()`, `Kneel = 1`, the cocoon winds
   from the foot up round where he rested (`CocoonLook`), the curtain clears; the body is shown once the cocoon is
   closed (`InTheCocoonAt` 0.96).
4. **Rising** (`CocoonOpenTime` 0.55, the rise from `RiseFrom` 0.6 of it over `RiseTime` 0.65): the cocoon comes
   undone from the top down into the scarf at his neck (`Vitality` back up), `Kneel` goes 1 -> 0, then `Alive`.

About 3.3 s of game time from the blow to control, plus the 0.2 s hit-stop (1.4 s before). `ADeath_IsNotALongWait`
keeps the sum under 4 s. A fall into a pit (`PlayerController.Fell`, under `killY`) is still an instant respawn.

## The parts

- `VeilCocoon` (drawn by `VeilRenderer`, look set through `VeilController.Cocoon`): 15 bands on a bell shape
  (`Girth`: a broad foot 0.88, broadest 30 % up, a dome), 5 behind, a wash that fills it, 9 in front. `Wound(from,
  wrap)` lays them from the foot up, `Drawn(h, open)` takes them off from the top down, `FillTop` keeps the wash
  behind the laid bands, `Covers(look, point)` is what the tests use to check that every bone is inside.
  While `Look.hidesScarf` the loose scarf's own cloth is not drawn.
- `HeroMocap.DeathClipTime(sinceDeath, forward)`: the captured falls stand reeling for a second; the clip time is
  mapped piecewise so that he is down by `DownAfter` 1.2 s and the forward fall's kicked-up leg is over quickly.
- `HeroPoseSolver`: `KneelPose` (one knee down, the other foot set flat ahead, head bowed, arms crossed),
  `HalfRisenPose`, `RisePose(stand, t)`; the solver snaps while `kneel >= 0.999`. `HeroBodyMotion.Layer`
  counter-rotates the neck by -0.22 of the spine and chest lean, hence the large neck angle in the kneel.
- `Checkpoint` ignores a helpless hero; `ReceiveHit` returns false while `Reviving`.

## Pitfalls met

- **`Mathf.SmoothStep(a, b, t)` is an interpolation from the value a to the value b, not the shaders'
  `smoothstep(edge0, edge1, x)`.** Written as an edge in three places of `VeilCocoon` it left every band standing
  whole and faint before it was wound (a ghost of the whole cocoon for the first 0.1 s), the laid bands at under half
  their opacity and the wash at a seventh - the hero showed through. Use `VeilCocoon.Edge(a, b, x)`. Found only by
  reading the stills frame by frame and then counting the mesh's visible vertices at several `wrap` values;
  `TheCocoonsBands_AreNotThereBeforeTheyAreWound_AndWholeOnceLaid` now does that count. (The same trap is noted in
  `veil-ink.md` and `crimson-veil-3d-veil-plan.md`.)
- The captured falls' first second is standing: without the time map the shroud wound over a man still on his feet.
- The kneel was first a lunge (back leg out behind): the back foot and the hair stuck out of the cocoon. Measured
  with the film's log of every bone's reach (`TempReadmeMedia.Film`, local file).
- The pose blends from lying to kneeling for ~0.27 s after the respawn (top of the hair up to 1.30 m): the body is
  shown only when the cocoon is closed.
- A cloned camera's stills do not show the HUD: the curtain was checked with `ScreenCapture.CaptureScreenshot`
  (mean grey 135 -> 96 at half level).

## Open with the user

- The whole takes about 3.5 s against 1.4 s before: offered to shorten.
- A fall into a pit stays instant; should it get the cocoon too?
- The design is not approved yet: only targeted PlayMode runs were made (see `tests-leave-the-stage-clear.md` for
  what the whole run needs).
