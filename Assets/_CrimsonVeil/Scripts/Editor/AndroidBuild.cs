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

        [MenuItem("Crimson Veil/Build/Android vývojový (profiler, FPS)")]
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
        }

        public static string Build(bool development)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { Debug.LogError("[android] no scenes in the build settings"); return null; }
            var before = EditorUserBuildSettings.activeBuildTarget;
            var beforeGroup = BuildPipeline.GetBuildTargetGroup(before);
            ApplySettings();
            Directory.CreateDirectory(Folder);
            string path = Path.Combine(Folder, development ? "CrimsonVeil-dev.apk" : "CrimsonVeil.apk");
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development | BuildOptions.ConnectWithProfiler : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[android] {s.result}: {path}, {s.totalSize / (1024f * 1024f):F1} MB, {s.totalTime.TotalMinutes:F1} min, {s.totalErrors} errors, {s.totalWarnings} warnings");
            if (before != BuildTarget.Android) EditorUserBuildSettings.SwitchActiveBuildTarget(beforeGroup, before);
            return s.result == BuildResult.Succeeded ? Path.GetFullPath(path) : null;
        }
    }
}
