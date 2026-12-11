using CrimsonVeil.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>(v0.246.0, the user: "začni ty verze číslovat ať je vidět co je to za verzi") The game's version is the top
    /// released section of the CHANGELOG, stamped into the player settings; the phone's version code grows with it.</summary>
    [Category("Tools")]
    public class VersionStampTests
    {
        [Test]
        public void TheVersion_IsTheChangelogsTopReleasedSection_NotUnreleased()
        {
            const string log = "# Changelog\n\n## [Unreleased]\n\n## [0.246.0] – 2026-12-10\n### Přidáno\n- x\n\n## [0.245.0] – 2026-12-10\n";
            Assert.AreEqual("0.246.0", VersionStamp.FromChangelog(log));
            Assert.IsNull(VersionStamp.FromChangelog("# Changelog\n\n## [Unreleased]\n"));
            Assert.IsNull(VersionStamp.FromChangelog(null));
        }

        [Test]
        public void ThePhonesVersionCode_GrowsWithTheVersion()
        {
            Assert.AreEqual(246000, VersionStamp.Code("0.246.0"));
            Assert.AreEqual(1002003, VersionStamp.Code("1.2.3"));
            Assert.Greater(VersionStamp.Code("0.246.1"), VersionStamp.Code("0.246.0"));
            Assert.Greater(VersionStamp.Code("0.247.0"), VersionStamp.Code("0.246.99"));
            Assert.Greater(VersionStamp.Code("1.0.0"), VersionStamp.Code("0.999.999"));
        }

        [Test]
        public void ThePhonesApk_IsNamedWithTheVersion()
        {
            Assert.AreEqual("CrimsonVeil-0.246.1.apk", AndroidBuild.ApkName("0.246.1", false));
            Assert.AreEqual("CrimsonVeil-0.246.1-dev.apk", AndroidBuild.ApkName("0.246.1", true));
        }

        [Test]
        public void TheEditor_HasTheChangelogsVersionStamped()
        {
            string v = VersionStamp.Apply();
            Assert.IsNotNull(v);
            Assert.AreEqual(v, PlayerSettings.bundleVersion);
            Assert.AreEqual(v, Application.version);
            Assert.AreEqual(VersionStamp.Code(v), PlayerSettings.Android.bundleVersionCode);
        }
    }
}
