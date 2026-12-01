---
name: aaa-quality-plan
description: "2026-11-30 user deeply unhappy with model, animation and combat quality ('like a student made it'), wants AAA; diagnosis, research with sources, proposed pipeline and the decisions waiting on the user"
metadata:
  type: project
---

**User, 2026-11-30 (DELL):** deeply unhappy with the Blender models and with the movement: unnatural weapon holding (the reaper's scythe passes through the sleeve), unnatural attacks, combat on both sides (monsters, bosses, hero) unnatural, not fun, hits without a great feel, attacks not predictable, feels unfair. Wants AAA quality including the hero. Says I invent everything myself, research too little, keep fixing details that spoil the whole; open to specialised tools for development and testing, and to inspiration (not composing from prefab asset sets). Asked whether to switch me to a better model.

**Diagnosis (why it looks like a student made it):**
- Enemy and boss motion is procedural: `CreatureAnimation.*` returns joint angles from sine waves and lerps; no authored clips, no anticipation/overshoot/follow-through, no weight shift, no root motion. Only the hero has mocap (Mixamo, v0.42).
- Props are placed into fists by code with fixed offsets (`HeldProp`, `GripOffset`): no grip sockets, no two-hand IK, no collision check between prop and body/sleeve.
- Meshes are assembled by Python from lofts, blobs and tubes (`sculpt_kit.py`): no sculpt, no retopology, no baked detail, skin weights by proximity. Real AAA characters are sculpted (ZBrush/Blender sculpt), retopologised, baked and weighted by artists.
- Combat timing is per-creature code with ad-hoc numbers; `combat-feel.md` (v0.109) unified startup and the telegraph glint, but there is no attack data model (startup/active/recovery per attack), no attack tokens (limit simultaneous attackers), hitboxes are not driven by the visible weapon, hit reactions are not directional.
- A model switch would not fix this: the method is the bottleneck (building art and motion from formulas, judging it from still frames).

**Research (2026-11-30):**
- AI image-to-3D for characters: Tripo (native quad topology, auto-rig, FBX), Meshy (texturing, rig templates Mixamo/UE5), Rodin/Hyper3D (most detailed hero assets, clean quads 18k/50k, pricier), Hunyuan3D (open source, can run locally). Sources are mostly vendor blogs - test ourselves (topology, face count, deformation). https://ai-game.dev/blog/best-ai-3d-model-generators-for-games , https://www.3daistudio.com/blog/best-ai-3d-character-and-avatar-generators-2026 , https://trify3d.com/blog/what-ai-makes-game-models-the-best
- Mocap without suits: Rokoko Vision (free, one camera, browser, no fingers, commercial use allowed), Move.ai (multi-camera, near optical accuracy, cloud, credits). Cascadeur = cleanup/posing with physics assist, not capture; indie ~$8/mo, free tier has no FBX export. Usual indie pipeline: capture -> Cascadeur cleanup -> export. https://www.strayspark.studio/blog/ai-mocap-indie-developers-2026-comparison , https://news.littlewolflabs.com/posts/2026-10-18-ai-mocap-compared
- Telegraphing/fairness: readability = telegraph before + expectation after; each attack's wind-up distinct and learnable; a strong warning makes it fair; if testers can only avoid an attack after memorising it, the tell is too weak/short. https://www.gamedeveloper.com/game-platforms/designing-for-difficulty-readability-in-arpgs , https://gdkeys.com/keys-to-combat-design-1-anatomy-of-an-attack/ , https://www.gamedeveloper.com/design/enemy-attacks-and-telegraphing , https://www.gamedeveloper.com/design/enemy-design-and-enemy-ai-for-melee-combat-systems
- Impact feel: hit stop, coherent sound and camera matter most (Steam-review study, https://arxiv.org/abs/2208.06155); freeze attacker AND target ~4-8 frames; short shake 0.1-0.3 s, squared trauma; reactions match direction/strength/size. https://uhiyama-lab.com/en/notes/unity/unity-game-feel-hit-feedback/

**Proposed pipeline (sent to the user, nothing decided yet):**
1. Vertical slice first: hero + reaper to AAA level end to end, judged by the user, before touching the rest.
2. Models: concept image -> AI image-to-3D base mesh -> Blender cleanup (proportions, retopo/decimate, ink materials) -> proper rig and weights -> props as separate meshes with grip sockets.
3. Motion: authored clips, not formulas: user acts it out on phone video (a broom for the scythe) -> Rokoko Vision / Move.ai -> cleanup (Cascadeur or Blender) -> Unity; humanoids via Humanoid retarget; Unity Animation Rigging for two-hand IK on weapons and look-at.
4. Combat: attack data (startup/active/recovery, telegraph, damage, cancel windows) as assets; one telegraph language (held wind-up pose + glint + sound, heavy >= 0.5 s); attack tokens; hitboxes from the weapon mesh; hit stop on both sides; directional reactions; punish windows after heavy attacks.
5. Tools for testing: contact sheets of every attack (frame strips from several sides), automatic prop-vs-body clipping check per frame, hitbox/phase debug overlay, playtest telemetry (which attack hit the hero, how long its tell was).

**User's answers (2026-11-30):** AI base meshes YES; motion: "animate by hand, I'll film video if really needed"; budget: FREE ONLY; start: vertical slice hero + reaper.

**Free AI 3D options checked (2026-11-30):**
- **Hunyuan3D: NOT usable** - its licence territory excludes the EU, UK and South Korea (user is in CZ). https://huggingface.co/tencent/Hunyuan3D-2/blob/main/LICENSE
- **Microsoft TRELLIS.2 (4B): MIT licence**, image -> mesh with PBR; needs ~24 GB VRAM locally (neither DELL Intel UHD nor Lenovo RTX 2060 6 GB) -> use a free Hugging Face Space in the browser (user signs in to HF for the GPU quota). https://huggingface.co/microsoft/TRELLIS.2-4B
- **Meshy free:** 100 credits/month, CC BY 4.0 = commercial use WITH attribution (credit Meshy). https://docs.meshy.ai/en/webapp/pricing , https://help.meshy.ai/en/articles/9992001-can-i-use-my-generated-assets-for-commercial-projects
- **Tripo free:** sources conflict on commercial use -> treat as not allowed. https://www.costbench.com/software/ai-3d-generation/tripo-ai/free-plan/
- Unity MCP `generate_model` supports tripo/meshy/fal but none is configured (bring-your-own-key).
- Image-to-3D needs a clean concept image per character (front/three-quarter, arms away from body). We have only `ArtSource/ref/hero_concept.jpg` (side silhouette).

**Hero done in v0.153.0 (2026-11-30, DELL) - the pipeline that worked:**
- ChatGPT (user's Plus, in his Chrome via Claude in Chrome) -> turnaround sheet (front/side/back, A-pose, plain bg) after key_art.png. Download: fetch the image's blob in the page and click an <a download>; the file lands in Downloads. **User rule (2026-12-01): send every concept to the user for approval BEFORE running TRELLIS on it.**
- TRELLIS with Hugging Face PRO (paid by the user from 2026-12-01 for a month): one model = 65 s wall, ~1 min GPU -> ~25-40 models/day. Never buy pre-paid credits or enable paid HF hardware/endpoints/providers.
- TRELLIS.2 via `Tools/trellis/gen.py` (gradio_client, HF_TOKEN from HKCU\Environment; free quota ~3 models/day; pass INTEGER decimation/texture size or extract_glb dies with AssertionError; the web UI opened directly on *.hf.space counts as anonymous - no quota).
- `ArtSource/hero_ai_fit.py`: puts the mesh on the EXISTING rig without changing its rest pose (so every animation, IK and test keeps working): weld the TRELLIS seams first (else every texture island is a separate piece) -> decimate to 150k tris (Ultra) -> pose the rig into the mesh's A-pose from joints measured on ortho renders (`JOINTS`, right side measured separately - the mesh is not symmetric) -> weights by DataTransfer from the old body posed the same way -> fixes: arm weights only inside a tube round the measured arm, the sleeve core forced to the arm, hands re-weighted (finger by position ACROSS the palm, joint by position ALONG the hand; thumb by nearest thumb bone), faces bridging an arm and the lower body deleted (the AI remesh fuses a fingertip with the skirt it touched), loose islands < 40 verts removed -> inverse skinning back to rest -> 3 slots by texture colour (crimson/skin/ink; crimson only for connected pieces >= 60 faces) -> faces sorted by slot (the FBX exporter orders materials by first use) -> FBX with hero_build's settings.
- Silhouette.shader `_ALBEDO_ON` (`_AlbedoMap`, `_AlbedoMix`, `_AlbedoGain`): the generated texture under the ink grain/mist/rim; LevelKitMaterials.Albedo() sets it on HeroInk/HeroCrimson/HeroPale.
- The gloved hand is ~2 cm thicker: HeroPoseSolver.LipHandOffset grip x -0.045 -> -0.068, flat y 0.05 -> 0.075 (LedgeHoldPlayTests body-in-stone < 5 cm).
- Old-mesh tests replaced: nose/hair-count -> skin face+hands and the Ultra budget (100-160k tris, UVs); enemies' "as fine as the hero" pinned to the scripted hero's 45000 verts; HeroFace only requires the jaw to move skin (eyes are painted).
- Reaper next: same pipeline (`reaper_front.png` ready), but a hovering robe + scythe; its rig is BossRig-based.

**Hang, wall slide and climb against the wall (v0.155-v0.156, DELL):**
- Mixamo poses alone do not touch our walls: the game's capsule and hang point decide where the body is. Contact is IK on top: `HeroAnimator.FeetOnWall` (soles on the face found by raycast, knees forward and a little out, then the foot moved as it is until its SKIN - contact points - is ToesOffFace off the stone), `BraceOnWall` (body pulled to 0.3 m, palms flat via the Palm frame), `LegsDown` (no wall under the lip).
- Order matters: wall contact AFTER `KeepOffWalls`. Before it, one knee/toe the pose put in the stone pushed the whole body 0.5 m off the wall. WallTouchUp skips WallSlide.
- `Mathf.InverseLerp(inf - a, inf - b, x)` is 0 (a == b at infinity): guard infinite limits.
- Measure in the user's own place: a temp PlayMode test loads `TestRoom.unity` in play mode (EditorSceneManager.LoadSceneAsyncInPlayMode), swaps in ScriptedInput, logs bone dx from the wall face and the deepest baked-skin vertex, and renders Camera.main + side cameras (Time.captureFramerate 30 for frame-exact climb strips). The band-based `SkinInWall` overstates; bake the mesh for the truth.
- Climb: Mantle = Mixamo "Braced Hang To Crouch" (matches the braced hang); the feet stay on the face until 30-65 % of the climb (`ClimbFeetOnWall`).

**v0.157 - the concept that replaced the patches (user: "solve it conceptually"):**
- Industry practice: the ANIMATION decides where the body is against a wall/ledge, aligned to the target (Unreal Motion Warping, Unity Animator.MatchTarget); the capsule is physics only; IK only fine-tunes. We had it inverted (capsule placed the body, four correction layers fought), which gave "sometimes good, sometimes not".
- Hang: hips moved so the pose's own hands land on the lip grip (ReachLip, s.hanging). Slide: the pose built in the wall's frame (hips SlideHipsOff from the face, palms/soles by IK), then kept off the stone by everything BUT the limbs (ForemostSkin skips LimbBones + fingers: face bones and hair count - a Head-only whitelist let the face into the wall 15 cm), then palms (PalmToStone) and soles (FeetOnWall) reached the last cm by their SKIN. KeepOffWalls and WallTouchUp are off while attached. All at once on the first contact frame (the old 0.2 s ramp left a 0.3-0.4 m gap for the first 5 frames - most of a quick wall-jump touch).
- Mixamo "Jump From Wall" frame 0 is NOT a wall-slide pose (aligned by its contacts the hips sat 0.65 m off). Mixamo has no wall slide; a hand-authored pose clip would be the next step up.
- Test pitfalls found: NUnit fixture fields persist between tests (HeroBodyWall's wallTop 4.2 from the hang test hid later tests' hands); a coroutine after `yield return null` runs BEFORE LateUpdate (measure with WaitForEndOfFrame); the slide gap check waited 0.35 s and never saw the first-frames gap.
- Measuring like the user sees it: the user's screen recording (Win+Shift+S video) -> frames via headless Blender's sequencer (no ffmpeg here) -> contact sheets.

**Waiting on the user (original list):** AI-generated base meshes vs the no-stock rule ([[crimson-veil-no-stock-art]]); whether they will act motions on video; budget for paid tools (Cascadeur, Tripo/Rodin credits); downloads only after approval.
