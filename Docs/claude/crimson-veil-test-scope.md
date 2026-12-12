---
name: crimson-veil-test-scope
description: Run only the test categories of the touched areas (EditMode + PlayMode by NUnit category, map in Tests/KATEGORIE.md); full suites only after big parts
metadata:
  node_type: memory
  type: feedback
  modified: 2026-11-26T11:54:22.174Z
---

2026-11-22 the user said test runs take far too long; 2026-11-26 they objected again ("to jako poustis vsechny testy kvuli takovehle malickosti?") and asked to tag the tests and run only the relevant ones per change.

**Why:** full PlayMode takes ~8 min (139 tests), full EditMode ~35 s (623); the user watches the session and the waiting annoys them.

**How to apply:**
- Since v0.87.0 every test class has NUnit categories: Motor, Hero, Veil, Combat, World, UI, Camera, Tools. `Assets/_CrimsonVeil/Tests/KATEGORIE.md` maps changed files to categories. Run `run_tests` with `category_names` for both EditMode and PlayMode - no longer the whole EditMode by default.
- New test classes must get a `[Category]` (an uncategorised test is never selected).
- Full suites only after a bigger finished part, before merging to main and before milestone tags.
- **The whole PlayMode without the local clips** (`Temp*.cs`: hundreds of stills and videos, over an hour). A group
  regex that only says what to leave out (`^(?!.*TempReadmeMedia).*$`) leaves nothing out: the assembly's own suite
  matches it, and a test passes when a parent of it matches. On 2026-12-12 such a run shot 13 thousand stills for
  55 minutes before it was noticed and cancelled (`TestRunnerApi.CancelTestRun(guid)`; the guid is what `Execute`
  returns, or `TestRunnerApi.m_testJobDataHolder.TestRuns`). Name what to run instead: one group regex
  `^CrimsonVeil\.Tests\.(ClassA|ClassB|...)(\.|$)` built from the classes of `Tests/PlayMode/*.cs` without `Temp*`,
  or `categoryNames` with every category. Within a minute check the run is going, and during it that nothing new
  appears where the clips write their stills; at the end the total must be the README's count.
- Say in the CHANGELOG exactly which categories/tests ran.
- Every commit still needs its tests, CHANGELOG and tag per [[crimson-veil-project]].
