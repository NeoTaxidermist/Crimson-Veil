using System.Linq;
using CrimsonVeil.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace CrimsonVeil.Tests
{
    /// <summary>(v0.244.1) The bosses' captured moves are baked from their raw moves' own generic import. The hero's
    /// humanoid set-up took them in too (2026-12-09), and each rebuilt boss prefab then baked other moves than those
    /// committed, unseen.</summary>
    [Category("Combat")]
    public class BossMotionImportTests
    {
        [Test]
        public void ABossRawMove_ToldApartFromTheHerosSources()
        {
            Assert.IsTrue(MotionBaker.IsBossRaw(MotionBaker.RawFolder + "executioner/roar/motion.fbx"));
            Assert.IsTrue(MotionBaker.IsBossRaw(MotionBaker.RawFolder + "reaper/final/motion.fbx"));
            Assert.IsFalse(MotionBaker.IsBossRaw(MotionBaker.RawFolder + "bowdraw/motion.fbx"), "the hero's own source");
            Assert.IsFalse(MotionBaker.IsBossRaw(MotionBaker.RawFolder + "wall_bow_actions.fbx"), "the hero's own source");
            Assert.IsFalse(MotionBaker.IsBossRaw(MotionBaker.Folder + "ReaperReapMotion.fbx"), "kept as first baked");
            Assert.IsFalse(MotionBaker.IsBossRaw(null));
        }

        [Test]
        public void TheBossesRawMoves_StayGeneric()
        {
            string dir = MotionBaker.RawFolder.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(dir)) Assert.Ignore("the raw moves are not in git: only on a computer that has them");
            var raws = AssetDatabase.FindAssets("t:Model", new[] { dir }).Select(AssetDatabase.GUIDToAssetPath)
                                    .Where(MotionBaker.IsBossRaw).ToArray();
            if (raws.Length == 0) Assert.Ignore("no boss's raw moves here");
            ModelImporterAnimationType Type(string p) => (AssetImporter.GetAtPath(p) as ModelImporter).animationType;
            var humanoid = raws.Where(p => !BossMocapBaker.IsSource(p) && Type(p) != ModelImporterAnimationType.Generic).ToArray();
            Assert.IsEmpty(humanoid, "raw moves not generic: a rebuilt prefab would bake other moves than committed");
            // the Butcher's clips are retargeted from his chop, sweep and walk through a humanoid avatar
            var generic = raws.Where(p => BossMocapBaker.IsSource(p) && Type(p) != ModelImporterAnimationType.Human).ToArray();
            Assert.IsEmpty(generic, "the Butcher's humanoid sources");
            Assert.AreEqual(3, raws.Count(BossMocapBaker.IsSource), "the Butcher's chop, sweep and walk are boss raws");
        }
    }
}
