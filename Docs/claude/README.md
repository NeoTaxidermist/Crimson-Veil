# Znalosti projektu pro Claude

Poznámky, které si Claude vedl během vývoje: pravidla od uživatele, rozhodnutí, postupy a úskalí. Dřív byly jen v místní paměti Claude na Lenovu, teď jsou tady, aby je měla každá session na každém počítači.

**Pravidla:**
- Před prací si přečti poznámky, které se týkají úkolu. Poznámky jsou psané anglicky, s uživatelem se mluví česky.
- Nové poznatky o projektu (rozhodnutí uživatele, postupy, úskalí) zapisuj sem jako samostatný soubor a přidej řádek do rejstříku níže. Commituj je s prací, které se týkají.
- Do místní paměti Claude patří jen věci, které platí pro jeden konkrétní počítač.
- Rozpracovanou práci předávej přes `Docs/Rozpracovano.md`.

## Projekt
- [Crimson Veil project](crimson-veil-project.md) – game vision, repo path, rule: tests + CHANGELOG + VERSION (tag + section) for EVERY commit on every branch + push
- [Mluvit česky](speak-czech.md) – all user-facing text in Czech, incl. mid-task status updates
- [Clean character shots](character-shots-clean.md) – hero photos without grass/busy background: hide other renderers, plain backdrop
- [Milestone tags](milestone-tags-underscore.md) – alpha_N with underscore, never hyphen
- [Scarf work state](crimson-veil-scarf-state.md) – refs, open issues (shield, salto, weapons), clip recording, no recompile in play
- [Cutscenes from the models](crimson-veil-cutscenes.md) – models will drive story cutscenes: check close-ups from all sides
- [Modely z AI](ai-models.md) – ChatGPT concept → user approves → TRELLIS.2 (Tools/trellis) → ai_fit/ai_parts/ai_weapons; FIXED style block, prompt templates, references and TRELLIS settings so both computers keep one coherent style; section 5: Meshy (paid, multi-view models, clean topology, rigging, 805 library actions, text-to-motion) - main use: authored motion for enemies/bosses via Humanoid retarget onto OUR rigs
- [No stock art](crimson-veil-no-stock-art.md) – no ready-made characters/environment kits; tag withoutAssets marks the all-self-made state
- [Branches](crimson-veil-mocap-branch.md) – mocap merged at v0.42.1; new work on test branch newFeatures; delete merged branches; old git: checkout -b, no switch
- [Animation gallery artifact](crimson-veil-anim-artifact.md) – re-record + republish "Crimson Veil – animace" ONLY when the user asks
- [Move-set tests](crimson-veil-moveset-tests.md) – every move/combo gets a PlayMode test on the real hero prefab (HeroMoveSetPlayTests)
- [Check Play before refresh](unity-check-play-before-refresh.md) – isPlaying check before refresh_unity/tests; user playtests while I work
- [Hero animation layering](crimson-veil-additive-style-plan.md) – style layer (v0.71), firm footfalls (v0.77), head+trunk follow the blow (v0.78) done; never 100% clips; gait tempo ruling; bone-layer pitfalls
- [3D scarf state](crimson-veil-3d-veil-plan.md) – v0.74.0 on newFeatures, NOT merged to main until the user says; how to diagnose scarf kinks (harness + target-vs-cloth plots) and pitfalls
- [Unity memory and restarts](unity-memory-watchdog.md) – garbage test ballooned Unity to 49 GB (fixed v0.57); watchdog for long jobs; restart Unity myself
- [Unity slow reloads](unity-slow-reloads.md) – reload of the scripts grows 0.4 s with each (4.3 min after 8 days); Domain Reload Profiling in Editor.log; restart the editor, in auto mode the user has to
- [Hero's death and rebirth](hero-death-rebirth.md) – v0.251.0: fall on his back or face, shroud, dark curtain, cocoon, kneel, rise; PlayerHealth.LifePhase, VeilCocoon, timings, pitfalls (Mathf.SmoothStep is not smoothstep), open questions
- [Ivy on the blocks' front faces](ivy.md) – v0.255.0, darker in v0.256.0, round leaves in v0.257.0 (approved by the user): ProceduralMeshes.Ivy / TerrainBlock.ivy (plants over the lip, leaders forking down the face, lying over the face's proud stones); a leaf is a card with a round five-lobed shape cut out of it (IvyLeafEdge, the material IvyLeafInk, TerrainBlock.ivyLeafMaterial), veins painted in the texture, the moon's light falling smoothly across it; vertex tones multiply in linear light and the stone is 0.5 to 1.2 of the grass's colour; a new serialized field has to be written into the kit's prefabs and into blocks kept in a scene; compare assets with AreEqual, not AreSame
- [The grass is a field on the top](grass-field.md) – v0.253.0: GrassField / TerrainBlock.GrassOver (a tuft in every cell of a grid, lower and darker at the front, lower where the hero walks), foreground plants stand behind the lip by their own foot's reach (GroundAnchor.FootReach), hanging roots hang from the lip; a saved scene must be re-snapped after the anchor rule changes
- [The ground's stone look and the grass's tones](ground-look.md) – v0.252.0: _GROUND_ON in Silhouette.shader (fitted stones from the baked crack texture, moonlit lip, vertex-alpha ground flag), grass tones per vertex; a material value shows at about v x 255, so light on near-black rock must be added; rejected: soft noise relief (reads as water), stretched pattern on tops (wood); a still on a shader's first draw shows the editor's placeholder (wait while ShaderUtil.anythingCompiling); stones and bricks (the user 2026-12-12: their joins do not sit): step A done in v0.258.0 (one pattern a face: GroundPlainFlag = vertex alpha 0.5 for what is one stone already, masonry with a coping and courses down to its foot, the rock's proud stones irregular via RockStone; long thin stones read as blades, a row of them as beads); step B built in v0.259.0 and taken out again in v0.260.0 (the user on its stills: "Tyvlo to je jak pest na oko ty prechody" - worked joins (teeth of bricks into the rock, the rock's stones between them, a foundation of rough stones under a wall, fallen bricks) made the seam louder, not quieter: do not bring them back unasked; what stays: 6 % of bricks missing but never two side by side, the seam of two blocks side by side closed by a strip of each block's own face laid out to the seam (one strip over both showed as dark masonry on lit rock), no rock stones where masonry stands in the rock; boulders built by the rock above its top are lip-bright; the stamp must not depend on the order blocks are found in), the user has yet to see it in the game
- [Tests leave the stage clear](tests-leave-the-stage-clear.md) – a PlayMode class that loads a scene needs [UnityTearDown] TestStage.Clear(); ten failures seen only in the whole run came from a scene left loaded
- [Test scope](crimson-veil-test-scope.md) – small changes: full EditMode + PlayMode of the touched area only; full PlayMode after bigger parts
- [Clipping measure + ledge hold](crimson-veil-clipping-measure.md) – vertex-in-stone method, BakeMesh(mesh, true) pitfall, v0.81.0 ledge state and my open decisions
- [Enemy rebuild](crimson-veil-enemy-rebuild.md) – rebuild each enemy to hero level, one per version, show each; wraith done v0.96; method + pitfalls
- [Performance](crimson-veil-performance.md) – target ~250 fps; measure builds with Benchmark -cvbench; v0.98 breakdown; levers IL2CPP + Burst
- [Meshy re-skin recipe](meshy-reskin-recipe.md) – postup převázání kůže bossů a nepřátel přes rig Meshy (po Katovi v0.227), pořadí postav, kontroly, poučení
- [Grass in the bosses' halls](boss-hall-grass.md) – v0.250.0: a design-test switch in a boss room's pause menu (works on the phone), HallGrass + GameSettings.BossGrass, what the stills showed, what to do when the user decides
- [Phone build](phone-build.md) – Android build menu/AndroidBuild.cs (from Claude with Unity in the background: a one-shot on EditorApplication.update, a delayCall may never run), Tools/phone/serve.ps1 serves the APK on the Wi-Fi (Mi Prohlížeč, not Chrome) and collects the dev build's log in Builds/Android/phone.log; phone measurements
- [Health and crimson](health-and-crimson.md) – v0.110: no autoheal, mend knot from hits (R), drops -> altar upgrades (F at checkpoints), heart shards, crimson left at death
- [Combat feel](combat-feel.md) – v0.109 rules: startup 0.05, follow window 0.3 + held press, pin during the cut, sweep, recoil/reel, whiff, deflect, telegraph
- [Kite cloth free glide](kite-cloth-free-glide.md) – gliding without scarf drain = the PaperKite's cloth (8 s), by design; user: leave as is
- [Butcher boss](butcher-boss.md) – v0.117/v0.118 first boss: every attack (chop/sweep/grab/hook/meat/belly), guard, feeding, phases (rage hooks, frenzy spin), boss bar, sounds, numbers, decision order, pitfalls
- [Plague Doctor boss](plague-doctor-boss.md) – v0.119 model, v0.120 fight in his own room (PlagueRoom, a menu card): cane (shield bounces), miasma (scarf drain, pace; whip/shield scatter), vials + poison pools, vanish behind the hero, hop, breakable censer; IBoss bar; v0.122 crows from his coat, phases (cracked mask, hall mist)
- [Jester boss](jester-boss.md) – v0.121 model, v0.122 fight in his own room (JesterRoom, 4th menu card): knife fan (shield throws it back at him), flip over the hero + stab, laugh ring (jump it), shadows, dodge; spin-about-the-middle pitfall
- [README media and showreel](readme-media.md) – Tools/media: record in PlayMode (Temp*.cs.txt, never commit as .cs), MP4 via headless Blender, GIF via C# Add-Type, the ButcherRoom invisible ceiling
- [Sound judging](crimson-veil-sound-judging.md) – CLAP model + LUFS instead of ears; sine thumps and digital silence sounded fake; mix targets

## Prostředí (zjištěno na Lenovu, na jiném počítači ověř)
- [Unity MCP setup](unity-mcp-setup.md) – C:\Dev\CrimsonVeil 6.3 project path, MCP for Unity on 127.0.0.1:8080, Start Server+Connect routine
- [Claude app MSIX virtualization](claude-app-msix-virtualization.md) – AppData\Roaming installs from Claude are invisible to Unity; user runs them
- [Unity batchmode pitfall](unity-batchmode-opens-last-project.md) – -createProjectPath opened Swarm game instead; create projects in Hub
- [Python path](python-path.md) – use C:\Users\vasek\.local\bin\python.exe; bare `python` hits the Store stub
- [Unity MCP po restartu](unity-mcp-restart.md) – ECONNREFUSED na 8080: ověř, že běží editor (ne pomocník Hubu `resources\unity.exe`), a spusť server přes uvx a editor ručně
- [Šála jako tuš](veil-ink.md) – kostra VeilSpine, prameny, shader tuše a InkGrade, měření proti konceptu v Tools/veil
- [DELL setup pitfalls](dell-setup-pitfalls.md) – Hub 4 has no headless CLI (deep link + signed IL2CPP installer), Smart App Control blocks uv Python
- [Keep-awake stays on](keep-awake-stays-on.md) – C:\_ClaudeAI\unity\keep-awake.ps1 must keep running; never stop it when a task ends
