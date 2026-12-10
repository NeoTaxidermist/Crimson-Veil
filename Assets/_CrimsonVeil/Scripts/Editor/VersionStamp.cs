using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// (v0.246.0, the user: "začni ty verze číslovat ať je vidět co je to za verzi ... i ve verzi pro PC") The game's
    /// version is the top released section of CHANGELOG.md (<c>## [0.246.0] – ...</c>), the version of the commit -
    /// stamped into the player settings at every build (the phone's and the PC's: any <see cref="BuildPipeline"/> build)
    /// and whenever the editor loads its scripts, so the menu in the editor shows it too
    /// (<see cref="CrimsonVeil.Core.GameVersion"/>). The phone's version code grows with it (0.246.0 is 246000), so a
    /// newer APK always installs over an older one.
    /// <para>(ProjectSettings.asset, where Unity keeps them, is not committed: it changes on every machine - so the
    /// version is taken from the CHANGELOG each time, the same on either computer.)</para>
    /// </summary>
    [InitializeOnLoad]
    public class VersionStamp : IPreprocessBuildWithReport
    {
        static readonly Regex Released = new Regex(@"^## \[(\d+)\.(\d+)\.(\d+)\]", RegexOptions.Multiline);

        static VersionStamp() => EditorApplication.delayCall += () => Apply();

        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (Apply() == null) throw new BuildFailedException("[version] no released version found in CHANGELOG.md");
        }

        /// <summary>The top released version in the CHANGELOG ("0.246.0"), or null.</summary>
        public static string FromChangelog(string changelog)
        {
            var m = Released.Match(changelog ?? "");
            return m.Success ? $"{m.Groups[1].Value}.{m.Groups[2].Value}.{m.Groups[3].Value}" : null;
        }

        /// <summary>The phone's version code for a version: 0.246.0 is 246000, 1.2.3 is 1002003.</summary>
        public static int Code(string version)
        {
            var p = version.Split('.');
            return int.Parse(p[0]) * 1000000 + int.Parse(p[1]) * 1000 + int.Parse(p[2]);
        }

        static string ChangelogPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "CHANGELOG.md");

        /// <summary>Stamps the version into the player settings; the version, or null with no CHANGELOG version.</summary>
        public static string Apply()
        {
            string v = File.Exists(ChangelogPath) ? FromChangelog(File.ReadAllText(ChangelogPath)) : null;
            if (v == null) { Debug.LogWarning("[version] no released version found in CHANGELOG.md"); return null; }
            if (PlayerSettings.bundleVersion != v) PlayerSettings.bundleVersion = v;
            int code = Code(v);
            if (PlayerSettings.Android.bundleVersionCode != code) PlayerSettings.Android.bundleVersionCode = code;
            return v;
        }
    }
}
