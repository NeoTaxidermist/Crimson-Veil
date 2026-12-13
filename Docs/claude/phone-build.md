# Phone build (Android) – build, get it onto the phone, read its log

Since v0.205 the game builds for Android. The user's phone is a Xiaomi 2506BPN68G (Mali-G925, Vulkan, 2772x1280,
120 Hz). Everything below works on either computer; only the APK and the phone's log stay on the machine (`Builds/`
is not committed).

## 1. Build
- Unity menu **Crimson Veil/Build/Android (telefon)** → `Builds/Android/CrimsonVeil-<verze>.apk` (release), or
  **… Android vývojový (log na tento počítač)** → `Builds/Android/CrimsonVeil-<verze>-dev.apk` (development:
  profiler markers, frame timing, log sent to this computer).
- **Version (v0.246.0+):** the top released section of `CHANGELOG.md`, stamped by `Editor/VersionStamp.cs` into
  `bundleVersion` and the version code (0.246.1 = 246001), shown in the title screen's bottom right corner and in the
  APK's name. Build only after the commit, so the version matches it. After a successful build the older APKs of the
  same kind and their `_BackUpThisFolder_…` symbol folders (~700 MB each) are deleted.
- From Claude: `execute_code` with `EditorApplication.delayCall += () => CrimsonVeil.EditorTools.AndroidBuild.Development();`
  (or `.Release()`), then bring Unity to the front (the build stalls in the background: keybd_event Alt +
  SetForegroundWindow). Check the game is not playing first. Takes ~10 min; the first switch to Android imports
  every texture (longer). Confirm within a minute that it started.
  - (2026-12-13, v0.258.0) With Unity in the background the `delayCall` may never run: two handlers sat in the
    queue for three minutes (`EditorApplication.delayCall.GetInvocationList()` still listed them, with MCP's own
    `CacheIdentityOnMainThread`) and no `[android] version` line came. A one-shot on `EditorApplication.update`
    (a handler that takes itself off, then calls `AndroidBuild.Release()`) ran at once, and the build went
    through with Unity still in the background (6.5 min).
  - Before queueing the second way, take the stuck handlers off `delayCall` (those whose declaring type is
    `MCPDynamicCode`), or the build runs once more when they do fire.
- `Editor/AndroidBuild.cs` sets everything at build time, so `ProjectSettings.asset` and the URP assets need not be
  committed (they differ per machine):
  - IL2CPP, ARM64 only, landscape only, APK (not AAB), frame timing stats on, Unity's own JDK.
  - `KeepUberPost`: turns off "fast sRGB/linear conversion" on the Mobile URP asset. With it on, URP stripped every
    variant of the post-processing shader and the phone showed a frozen menu (v0.205.5).
  - Development build: writes `Resources/PhoneLogHost.txt` = this computer's LAN address + port 8765 for the build
    only and deletes it afterwards; HTTP allowed in development builds only.
  - Switches the editor back to Windows after the build.
- Result line in the console: `[android] Succeeded: … MB, … min`. Release ~160 MB, development ~210 MB.
- Requirements of the game: Android 7.1+ (minSdk 25), ARM64, Vulkan or OpenGL ES 3.

## 2. Get it onto the phone (no cable)
- Start the server: `powershell -ExecutionPolicy Bypass -File Tools\phone\serve.ps1` (run it in the background from
  Claude). It prints `On the phone open: http://<LAN IP>:8765/` and serves every `.apk` in `Builds/Android`, newest
  first. On Lenovo the address is `http://192.168.0.221:8765/`.
- First run on a computer: Windows Firewall must allow Node.js on private networks (the user allows it once).
  Node.js: `C:\Program Files\nodejs\node.exe` (winget install OpenJS.NodeJS.LTS if missing).
- On the phone: open the address in **Mi Prohlížeč** (Xiaomi's browser), tap the APK, then install it from
  **Správce souborů** (Downloads). Allow installing from that app when Android asks.
- Dead ends (do not suggest again): Chrome on the phone wants the "nearby devices" permission even for a home-network
  address and the user won't grant it; Bluetooth wanted the same; Remote Control carries at most 30 MB.
  (`obexpush` over Bluetooth was tried and dropped.)

## 3. Read the phone's log
- A development build (`Core/PhoneLog.cs`) POSTs to `/log` of the server: log lines, exceptions, loaded scenes,
  `[render-guard]` (Core/MobileRenderGuard.cs checks post-processing shaders per scene) and every 5 s a `[perf]` line
  (FrameTimingManager main/render/gpu ms + ProfilerRecorder for engine phases and the game's `Perf` markers, e.g.
  `CV.Veil`, `CV.VeilRenderer.Strands`, `CV.HeroAnimator`).
- The server appends them to `Builds/Android/phone.log` (before v0.206.2 it was the scratchpad's `apkserver/phone.log`).
- Watch it from Claude with a Monitor on `tail -F` + `grep -E "\[perf\]|Exception|render-guard"`; stop the Monitor
  once there are enough samples (a line every 5 s floods the chat).
- A release build sends nothing.

## Measurements so far
- v0.205.9 dev build, Prototype_Ruins: main thread 6.6-7.5 ms (was 9.8), LateUpdate 3.3-4.0, scarf drawing 1.3-1.7,
  scarf sim 0.9-1.1, GPU 8-12 ms (the largest now). 60 fps target (`GameSettings.Apply` sets it on mobile; Android
  otherwise holds 30). Weaker phones: backlog item "Nižší kvalita pro slabší telefony".
