---
name: unity-slow-reloads
description: Every reload of the scripts takes longer the longer the editor has run (4 s fresh, 4.3 min after 8 days and 626 reloads); read "Domain Reload Profiling" in Editor.log; the cure is restarting the editor (how, and that it needs the user's word)
metadata:
  type: project
  modified: 2026-12-11
---

Seen on the Lenovo on 2026-12-11 (v0.247.0): after every compile the editor's title said "Hold on (busy for 04:11)".

- **Measure it:** `grep "Domain Reload Profiling" Editor.log` (`C:/Users/vasek/AppData/Local/Unity/Editor/Editor.log`). In
  that editor session the times were 4 s at its start and grew by about 0.4 s with every reload: 258 s after 626
  reloads (the editor had run since 2026-12-03, eight days). The time is in `BeforeProcessingInitializeOnLoad` (42 s),
  `ProcessInitializeOnLoadAttributes` (118 s) and `AwakeInstancesAfterBackupRestoration` (71 s). The process held
  87 000 handles.
- **What it is not:** objects left behind in the editor. I destroyed 51 540 leaked terrain meshes (4.6 GB, see below),
  471 `LifeLeaves` textures, 594 `HitZones` objects, 572 "Code-based tests runner" objects and 1011 `TestRunnerApi`
  instances; the next reload took exactly as long. The cause is not found.
- **The cure is restarting the editor.** Done on 2026-12-11 on the user's word ("Zrestartuj si ho"): the reload went
  from 261 s to 4 s, the handles from 87 947 to 2 127, the memory from 11.7 GB to 2 GB; the editor was up again in 35 s.
  - **How:** check it is not playing or compiling and that the open scene is not dirty (a dirty one asks to be saved),
    `AssetDatabase.SaveAssets()`, then from PowerShell `(Get-Process -Id <pid>).CloseMainWindow()` and `WaitForExit`
    (it left cleanly in seconds). Check the process by its path: the Hub's helper is also `unity.exe`.
  - Delete leftover `Assets/InitTestScene*.unity` while it is closed.
  - Start `C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe -projectPath C:\Dev\CrimsonVeil` with
    `Start-Process` (no Hub arguments, no token), wait for the title with "Unity 6" to stay idle; the MCP plugin
    connects by itself to the server that is already running ([[unity-mcp-restart]]). It opens the last scene.
  - **Ask first unless the user has said so:** in the app's auto mode the permission check refused both
    `EditorApplication.Exit` through `execute_code` (a blocked pattern) and closing the window from the shell while
    the user had not allowed it. After the user's word the same `CloseMainWindow` went through. Do not work around a refusal.
  - **It will come back:** the growth is about 0.4 s a reload, so after some days of work look at the number again and
    offer a restart once it is over half a minute.
- **Meanwhile:** batch edits so that one compile covers them, and wait for the title to be idle for several polls in a
  row before calling the editor (the wait loop in the hand-over).
- **Found on the way (fixed in v0.247.0):** `TerrainBlock` never destroyed the meshes it made (`HideFlags.DontSave`
  keeps them from `Resources.UnloadUnusedAssets`), so every scene loaded left all its ground and grass in memory - in
  the editor and in a build alike. `HitZones` made one hidden kept object per game played in the editor.
  `Resources.FindObjectsOfTypeAll<Object>()` grouped by type and name finds such things in a minute.
