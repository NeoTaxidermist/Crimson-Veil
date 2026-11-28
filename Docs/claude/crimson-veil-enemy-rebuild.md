---
name: crimson-veil-enemy-rebuild
description: "User wants every enemy rebuilt from scratch to the hero's level, one at a time, each shown; wraith done in v0.96.0 - method and pitfalls"
metadata:
  node_type: memory
  type: project
  modified: 2026-11-26T19:51:06.975Z
---

2026-11-26: user chose "rebuild enemies from scratch" (not a quick smoothing pass) so they match the hero (anatomy, detail). One enemy per version, render each and show the user. Done: Wraith (v0.96.0). Left: ShieldMonk (monk_build.py), HangedMan (hanged_build.py), RootCrawler/AshMoth/LanternWisp/PaperKite/Crow (creature_kit + ArtSource/creatures/*.py, rigid parts), ShadowDouble uses the hero mesh.

Method that worked (wraith_build.py): dense ring_loft bodies with displacement functions (ribs, collarbones, spine), a displaced-sphere skull, holes via `keep(z, th)`, tube_loop with a fixed plane normal for rims/cords, then SOLIDIFY (use_even_offset False - even offset shot a blade across the face) + SUBSURF 1 + DECIMATE 0.4 (~50k verts; hero 42k; 11 wraiths in level). Keep bone names (EnemyAnimator, HeroHands, SpringBones "Tatter."). Mesh in FBX is stored z-up.
Pitfalls: blob-assembled faces look cartoonish; separate capped segments for a rim look like beads; a closed "face hollow" hides what is behind - cut a real hole.
Performance (v0.97, user: a chapter may hold hundreds of enemies): Dormancy sleeps creatures >12 m past the picture, wakes <8 m; FixBounds replaces updateWhenOffscreen (it CPU-re-skinned every creature every frame - the real cost). Stress probe kept in scratchpad keep/TempStressProbe.cs: 100 wraiths/30 in view 13.9 ms, 300 creatures/10 in view 10.8 ms (editor). Next lever if many are on screen: LODs.
**ShieldMonk done v0.101.0 (2026-11-27, DELL):** monk_build.py is now self-contained like wraith_build.py (rig_kit no longer used by it; hanged_build still uses rig_kit). User chose a **flail** instead of the old "stick" (the hanging rosary read as a stick) plus a new flail attack. Pitfalls met:
- In-game the shield arm is whichever arm is on the camera's side (R facing +x, L facing -x), so a weapon skinned to one hand would end up on the shield arm half the time. The flail is therefore separate objects (Flail haft, FlailLink.0-5, FlailHead) placed by ShieldMonk.AnimateFlail into the FREE fist each frame; the chain is FlailChain (verlet, kept in z of the tip). Part axes are measured from mesh bounds (LongAxis) - don't assume the FBX axis conversion.
- A verlet chain pulled by the head alone does not follow an arc (the constraints drag it back): pull every node towards its spot on the tip->target line, outer ones more.
- Reset the chain at the real tip on the first animated frame (the model's rest pose is elsewhere), else it flails about for a second.
- New FBX parts keep the FBX materials (MonkInk) in the prefab: LevelKitFactory swaps materials only when building. Fix in place with PrefabUtility.LoadPrefabContents (do NOT rebuild the prefab: the scene holds 65 instances whose overrides hang on file IDs).
- The shield used to float at a fixed spot while the arm held an empty fist at the face (invisible with the old blob hands, obvious with real ones): it now follows the shield hand; MonkShieldArm/Elbow (30/40) put the fist before the chest.
- In-game shots: a temporary PlayMode test (Category TempShots) rendering a Camera to a RenderTexture on a plain background, deleted before the commit.
**HangedMan done v0.102.0 (2026-11-27, DELL):** hanged_build.py rewritten on ArtSource/sculpt_kit.py (the shared helpers, exec'd at the top; rig_kit.py is now unused by the rebuilt ones). Kept the old skeleton exactly (Tatter.0-3 limbs, Tatter.4 neck+head, 5-10 shirt tails) so HangedMan.cs and its tests are untouched; the prefab picked up the new FBX by itself (same object names, same material slots). Tricks: a tilted part (the fallen head) is built upright about the origin and turned with rotate_from(); hair must be added AFTER the turn and hung along world -z, else it sticks out like quills. Feet/hands: build them as one volume with the toes/fingers starting inside it, not a flat plate with a comb on the end. 57k verts.
**creature_kit creatures done v0.103.0 (2026-11-27, DELL)** - rigid parts the scripts drive by name (Knot/Root0-8, Body/WingL/WingR, Lantern/Flame/Wisps, PaperKite, crow Body/WingL/WingR); kept names, pivots and material slots so the prefabs (nested FBX) pick them up with their WraithInk/WraithEyes overrides. Part.build(smooth=, thin=) adds SUBSURF / DECIMATE applied on export. Lessons:
- DECIMATE breaks thin tubes (hair, legs, antennae, comb teeth) into dashes - no `thin` on parts made of them (moth body).
- Crisp ironwork (lantern) looks better unsmoothed with more sides; smoothing doubled it to 78k tris.
- Budget by how many are on screen: crows come 8 to a swarm (21k tris each, no smoothing), RootCrawler 5 in the level (59k).
- LedgeReachRootTests limits how far a root's mesh may reach when swung to the edge of its fan (-0.25 m): longer side twigs failed it, not the claws - measure per root (worst vertex) before guessing.
- PowerShell string replaces with `r`n silently miss in these LF files - use the Edit tool.
- K.export() now uses a temp_override with the window (an MCP exec has no window in the context).
- Flail chain: see crimson-veil-enemy-rebuild above / FlailChain.cs - a free verlet chain was unstable (uneven frames, the step's bob at ~2x its swing frequency => parametric pumping, then folding); replaced by one damped pendulum angle driven by the fist's smoothed acceleration, clamped to 55 deg when carried.
The bestiary rebuild is complete (ShadowDouble uses the hero's mesh).
**Bosses (2026-11-28, Lenovo), the user: "Teď jdeme vyrábět modely bossů. Udělej řezníka. Bude velký."** `ArtSource/butcher_build.py` (on sculpt_kit) -> `Art/Enemy/Butcher.fbx`, `ArtSource/Butcher.blend`. Built at a man's size, then everything is scaled by `SCALE` 1.35 (verts in make_mesh, bones in the armature, part locations): 2.99 m tall (hero 1.9). Bare trunk with a hanging belly, burlap sack over the head (sewn mouth, crimson eyes sunk in the holes, a rope and knot at the neck), a leather apron to the shins with ragged crimson splashes and runs, a belt with knives and two chains of links ending in hooks, bare arms with bracers, the monk's hands 1.35x, trousers into laced boots. 72k verts, 63 bones: the hero's names (Hips/Spine/Chest/Neck/Head, Shoulder/UpperArm/LowerArm/Hand, Finger/Thumb, UpperLeg/LowerLeg/Foot), the apron's lower panel on Tatter.0/1 and the chains on Tatter.2/3. Parts the game will place in his fists (as the flail): `Cleaver` (origin at the grip, length up +z, edge to -y, a crimson smear) and `MeatHook` (a T-grip, a hook). Model only: no prefab, no behaviour yet. Lessons:
- An open top on a ring_loft trunk stands round the neck like a collar: close it (`closed_top`) and keep the neck narrower than the sack's pinch.
- Spikes or evenly spaced blobs along an edge read as a saw: one smear wiped back from the edge reads as blood.
- Round discs read as stickers: splashes need a ragged edge (noise plus a sin of the angle) and spatter round them.
- Two "corners" on a sack read as cat ears or horns: leave them out.
- In the game's side view only the profile and the crimson show (ink is flat black): check the silhouette (belly, apron, sack, cleaver) on an in-game shot, not only on grey renders.
- `ArtSource/model_turn.py`: a reusable Workbench turnaround (front/34/side/back + close-up, ink lightened to grey). Importing Hero.fbx into the same Blender scene failed (bone "Hips" clash): compare sizes in Unity instead (temporary PlayMode test, materials WraithInk/WraithEyes).

Renders: scratchpad model_turn_open.py (Blender, front/34/side/back + close-up) and keep/TempEnemyShots.cs (PlayMode in-game shot next to the hero; copy into Tests/PlayMode, delete before commit). See [[crimson-veil-no-stock-art]], [[crimson-veil-cutscenes]].
