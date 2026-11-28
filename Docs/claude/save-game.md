---
name: save-game
description: "v0.115.0 saved game: what is kept, when it saves, foe/shard keys, file paths (editor vs build vs tests), the menu's Pokračovat"
metadata:
  type: project
---

2026-11-28 the user picked "3" (saving) from my list. Before it the game kept nothing past quitting.

`World/SaveGame.cs` (static) + `SaveData` (JsonUtility):
- **When:** `Checkpoint` arrival (`SaveHere`) and after an altar purchase (`AltarPanel.Buy` -> `Checkpoint.Nearby.SaveHere`). Never in a scene that is no chapter (`HeroProgress.ChapterOf` 0: the test room). The HUD hint shows "uloženo" for `ProgressHud.SavedHintSeconds` (1.8 s).
- **Kept:**
  - scene and checkpoint position;
  - crimson, shards, mend, the upgrades' levels;
  - the chapter's start snapshot, so that "Začít kapitolu znovu" still takes back what was gathered after loading (`HeroProgress.Get/SetChapterStart`, the `Loading` flag keeps `OnSceneLoaded` from taking a new start);
  - `gone` keys of slain foes and taken shards;
  - the death cache (`CrimsonCache.Current`).
- **Keys:** `scene/name@x,y` (F1, InvariantCulture) taken in `sceneLoaded` for every `CreatureBase`, `Enemy`, `HeartShard`, and each `Crow` as `swarm/crowN` at the swarm's position. Gone ones are destroyed right there; `CrowSwarm.Forget` drops a crow without a drop. Deaths call `SaveGame.MarkGone(this)` (CreatureBase.Kill, Enemy.Kill, Crow.ReceiveHit, HeartShard pickup). Slain foes staying slain is deliberate: else save/load would breed crimson (the anti-grind of v0.111). Restart chapter -> `SaveGame.ForgetScene`.
- **Loading:** `SaveGame.Continue()` applies the progress, then `LoadScene`. A `Rise` helper waits one frame (after `PlayerSpawn.Start`), then teleports the hero to the checkpoint and sets the spawn point, and re-leaves the cache.
- **Files:** build `persistentDataPath/save.json`, editor `save_editor.json`, tests (`GameSettings.Persist` false) `temporaryCachePath/save_tests.json`; `SaveGame.FilePath` can be set (EditMode tests). Written to `.tmp`, then moved. Version 1; another version or a broken file = no save.
- **Menu:** `MainMenu.Continue` ("Pokračovat", first and chosen) when `SaveGame.Exists`. A story chapter card with a save asks first (the card's line says `StartOverQuestion`, 4 s), and the second press deletes the save and starts fresh. The test room never asks.
- Not kept on purpose: anything after the last checkpoint (the genre's norm), life (full at a checkpoint anyway).
- Tests: `SaveGameTests` (EditMode 3), `SaveGamePlayTests` (PlayMode 2: slain crawler and taken shard stay gone, he rises at the checkpoint, a restart brings foes back, the menu goes on and asks before deleting).
