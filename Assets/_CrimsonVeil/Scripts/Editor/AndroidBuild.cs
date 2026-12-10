using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// The phone's build (v0.205, the user: "build pro telefon"): an APK to put on an Android phone by hand.
    /// <para>The phone's player settings are set here, at each build, not kept in ProjectSettings.asset (that file is
    /// not committed: it changes on every machine) - so either computer builds the same game.</para>
    /// <para>The editor is switched to Android for the build and back to Windows after it, so the PC game and the
    /// tests go on as before (the first switch imports every texture for the phone: minutes; later ones are cached).</para>
    /// </summary>
    public static class AndroidBuild
    {
        public const string Identifier = "com.crimsonveil.game";
        public const string Folder = "Builds/Android";

        [MenuItem("Crimson Veil/Build/Android (telefon)")]
        public static void Release() => Build(false);

        [MenuItem("Crimson Veil/Build/Android vývojový (log na tento počítač)")]
        public static void Development() => Build(true);

        /// <summary>The phone's controls shown in the editor's game too (played with the mouse), to try them.</summary>
        [MenuItem("Crimson Veil/Dotykové ovládání v editoru")]
        public static void ToggleTouch()
        {
            CrimsonVeil.UI.TouchControls.Forced = !CrimsonVeil.UI.TouchControls.Forced;
            if (CrimsonVeil.UI.TouchControls.Forced && Application.isPlaying) CrimsonVeil.UI.TouchControls.Ensure();
            Debug.Log($"[touch] in the editor: {(CrimsonVeil.UI.TouchControls.Forced ? "on" : "off")}");
        }

        [MenuItem("Crimson Veil/Dotykové ovládání v editoru", true)]
        static bool ToggleTouchCheck()
        {
            Menu.SetChecked("Crimson Veil/Dotykové ovládání v editoru", CrimsonVeil.UI.TouchControls.Forced);
            return true;
        }

        /// <summary>The phone's settings: landscape only, 64-bit ARM through IL2CPP (what phones run), an APK.</summary>
        public static void ApplySettings()
        {
            // The JDK installed with Unity's Android module (Preferences > External Tools): on this computer the
            // preference pointed at an old Java 8 elsewhere and the build stopped on "JDK not found".
            if (!EditorPrefs.GetBool("JdkUseEmbedded", false))
            {
                EditorPrefs.SetBool("JdkUseEmbedded", true);
                Debug.Log("[android] using the JDK installed with Unity");
            }
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Identifier);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            EditorUserBuildSettings.buildAppBundle = false;
            // (the CPU's and GPU's time per frame, for the development build's log: PhoneLog)
            PlayerSettings.enableFrameTimingStats = true;
            KeepUberPost();
            // (v0.246.0) the version from the CHANGELOG, before the build reads the settings
            string v = VersionStamp.Apply();
            Debug.Log($"[android] version {v} (code {PlayerSettings.Android.bundleVersionCode})");
        }

        /// <summary>The phone's URP asset without "fast sRGB/linear conversion" (v0.205.5). With it on, URP's shader
        /// stripping took every variant of the post-processing shader (UberPost: "after scriptable stripping: 0" in the
        /// build log) - the option's keyword is stripped "off" and filtered "on" - and on the phone every frame of a
        /// game scene failed in post-processing, the menu's last picture staying on screen. Set here, at each build,
        /// as the URP assets' files carry other changes Unity makes on each computer and are not committed.</summary>
        public static void KeepUberPost()
        {
            var levels = QualitySettings.names;
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i] != "Mobile") continue;
                var rp = QualitySettings.GetRenderPipelineAssetAt(i);
                if (rp == null) continue;
                var so = new SerializedObject(rp);
                var p = so.FindProperty("m_UseFastSRGBLinearConversion");
                if (p == null || !p.boolValue) continue;
                p.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(rp);
                Debug.Log($"[android] {rp.name}: fast sRGB conversion off (it stripped the post-processing shader)");
            }
        }

        /// <summary>Where a development build sends its log (<see cref="CrimsonVeil.Core.PhoneLog"/>): this computer's
        /// address on the Wi-Fi, the port of Tools' little server.</summary>
        public const int LogPort = 8765;
        const string HostFile = "Assets/_CrimsonVeil/Resources/PhoneLogHost.txt";

        static string LanAddress()
        {
            foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                foreach (var a in ni.GetIPProperties().UnicastAddresses)
                {
                    var ip = a.Address.ToString();
                    if (a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
                        && (ip.StartsWith("192.168.") || ip.StartsWith("10.") || ip.StartsWith("172."))) return ip;
                }
            }
            return null;
        }

        public static string Build(bool development)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { Debug.LogError("[android] no scenes in the build settings"); return null; }
            var before = EditorUserBuildSettings.activeBuildTarget;
            var beforeGroup = BuildPipeline.GetBuildTargetGroup(before);
            ApplySettings();
            // (a development build: its log to this computer, over plain HTTP on the home network)
            PlayerSettings.insecureHttpOption = development ? InsecureHttpOption.DevelopmentOnly : InsecureHttpOption.NotAllowed;
            bool wroteHost = false;
            if (development)
            {
                var ip = LanAddress();
                if (ip != null)
                {
                    File.WriteAllText(HostFile, ip + ":" + LogPort);
                    AssetDatabase.ImportAsset(HostFile);
                    wroteHost = true;
                    Debug.Log("[android] the build logs to " + ip + ":" + LogPort);
                }
            }
            try { return BuildNow(development, scenes, before, beforeGroup); }
            finally
            {
                if (wroteHost) AssetDatabase.DeleteAsset(HostFile);
            }
        }

        static string BuildNow(bool development, string[] scenes, BuildTarget before, BuildTargetGroup beforeGroup)
        {
            Directory.CreateDirectory(Folder);
            string name = ApkName(PlayerSettings.bundleVersion, development);
            string path = Path.Combine(Folder, name);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[android] {s.result}: {path}, {s.totalSize / (1024f * 1024f):F1} MB, {s.totalTime.TotalMinutes:F1} min, {s.totalErrors} errors, {s.totalWarnings} warnings");
            if (s.result == BuildResult.Succeeded) ClearOlder(name, development);
            if (before != BuildTarget.Android) EditorUserBuildSettings.SwitchActiveBuildTarget(beforeGroup, before);
            return s.result == BuildResult.Succeeded ? Path.GetFullPath(path) : null;
        }

        /// <summary>(v0.246.1) The APK's name carries the game's version ("CrimsonVeil-0.246.1.apk", a development
        /// build's "CrimsonVeil-0.246.1-dev.apk"), so the phone's download page shows which version it is.</summary>
        public static string ApkName(string version, bool development) =>
            "CrimsonVeil-" + version + (development ? "-dev" : "") + ".apk";

        /// <summary>After a build: the older APKs of its kind (a release's or a development build's), with the folder
        /// of symbols Unity leaves beside each (some 700 MB), are removed - a version each would fill the disk.</summary>
        static void ClearOlder(string kept, bool development)
        {
            foreach (var file in Directory.GetFiles(Folder, "CrimsonVeil*.apk"))
            {
                string name = Path.GetFileName(file);
                if (name == kept || name.EndsWith("-dev.apk") != development) continue;
                File.Delete(file);
                string symbols = Path.Combine(Folder, Path.GetFileNameWithoutExtension(name) + "_BackUpThisFolder_ButDontShipItWithYourGame");
                if (Directory.Exists(symbols)) Directory.Delete(symbols, true);
                Debug.Log("[android] removed the older " + name);
            }
        }
    }
}
