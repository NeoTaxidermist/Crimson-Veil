# PlayMode tests that load a scene must clear the stage (v0.251.0)

Ten PlayMode tests failed in the whole run after `alpha_14` (v0.250.2) and passed when their classes were run alone:
`HeroMoveSetPlayTests.InTheLowTunnel_...`, `HeroSoundsPlayTests.TheSwing_...`, `PlagueDoctorPlayTests.AHero
StandingOffAndShooting_...`, three `ReaperWavesPlayTests`, `TraversalPlayTests.Shaft_CanBeClimbedByAlternatingWallJumps`
and three `VeilSmoothnessPlayTests`.

**Cause:** a test that loads one of the game's scenes (`SceneManager.LoadSceneAsync`,
`EditorSceneManager.LoadSceneAsyncInPlayMode`) left it loaded. The classes run after it (alphabetical order) built
their own floor and hero inside that scene: beside the scene's own hero (`GameObject.Find("VeilCloth")` found the
wrong scarf: "6630 vertices behind him"), on its ground and walls, among its creatures, at its frame rate.

**Fix:** `Tests/PlayMode/TestStage.cs`. `TestStage.Clear()` makes an empty scene, makes it active and unloads the
rest. Every class that loads a scene has

```csharp
[UnityTearDown] public IEnumerator LeaveTheStageClear() { yield return TestStage.Clear(); }
```

(the plain `[TearDown]` of the class still runs, before it). Classes: `HallGrassPlayTests`,
`LevelExtensionPlayTests`, `MenuPlayTests`, `MinimapPlayTests`, `PlaytestLogPlayTests`, `SaveGamePlayTests`,
`TouchMenuPlayTests`. **A new test class that loads a scene needs the same line.**

Checked with a run of those seven classes together with the ones that had failed (158 tests): all the ten passed,
one failure left - the swing's sound, a bound of 0.05 s against a real 0.045 s (the sword cuts within 0.1 s since
v0.195), loosened to 0.025 s. The whole PlayMode run was not repeated (design work under way: full runs after the
user approves the look).

How to tell this kind of failure: it fails only in a long run, the failing class follows a scene-loading class in
the alphabet, and numbers are far off (a count of thousands where zero is expected), not a near miss.

Also brought up to date in v0.251.0: `VeilAimTests.AnAimedSwing_TurnsTheArm` (the sword's level cut already bends
the knee since v0.197), `VeilMeltTests.BigShapes_TakeAFewFramesToForm` (the sword forms in `SwordFormTime`),
`LedgeStanceBowTests.TheBowAimedUp_...` (the bend back to shoot high is on the bones since v0.210:
`BowUpLean * aim`), and 17 EditMode classes that had no `[Category]` and so never ran in a category run.
