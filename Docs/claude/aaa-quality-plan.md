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

**Waiting on the user (original list):** AI-generated base meshes vs the no-stock rule ([[crimson-veil-no-stock-art]]); whether they will act motions on video; budget for paid tools (Cascadeur, Tripo/Rodin credits); downloads only after approval.
