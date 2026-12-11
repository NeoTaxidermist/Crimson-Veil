using System.IO;
using CrimsonVeil.Combat;
using CrimsonVeil.World;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>v0.114.13: the saved game - what is written is what comes back, nothing in the test room, a bad file is no save.</summary>
    [Category("UI")]
    public class SaveGameTests
    {
        string path;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Application.temporaryCachePath, "save_unit_test.json");
            SaveGame.FilePath = path;
            SaveGame.Delete();
            HeroProgress.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            SaveGame.Delete();
            SaveGame.FilePath = null;
            HeroProgress.Reset();
        }

        [Test]
        public void WhatIsSaved_ComesBack()
        {
            HeroProgress.AddCrimson(30);
            HeroProgress.AddShard();
            HeroProgress.RememberChapterStart("Prototype_Ruins");   // (he came in with 30 and a shard)
            HeroProgress.AddCrimson(70);
            HeroProgress.Buy(HeroProgress.Upgrade.Blade);              // (40 of it)
            HeroProgress.AddShard();
            for (int i = 0; i < 4; i++) HeroProgress.BlowLanded();
            Assert.IsTrue(SaveGame.Save("Prototype_Ruins", new Vector3(12.5f, 3f, 0f)));
            Assert.IsTrue(SaveGame.Exists);

            HeroProgress.Reset();
            Assert.IsTrue(SaveGame.Continue(loadScene: false));
            Assert.AreEqual(60, HeroProgress.Crimson);
            Assert.AreEqual(2, HeroProgress.Shards);
            Assert.AreEqual(1, HeroProgress.Level(HeroProgress.Upgrade.Blade));
            Assert.AreEqual(1f, HeroProgress.Mend, 1e-4f, "the knot as it was");
            var d = SaveGame.Read();
            Assert.AreEqual("Prototype_Ruins", d.scene);
            Assert.AreEqual(12.5f, d.spawnX, 1e-4f);
            // and the chapter's start came back with it: restarting still takes back what was gathered in the chapter
            Assert.IsTrue(HeroProgress.RestoreChapterStart());
            Assert.AreEqual(30, HeroProgress.Crimson);
            Assert.AreEqual(1, HeroProgress.Shards);
            Assert.AreEqual(0, HeroProgress.Level(HeroProgress.Upgrade.Blade));
        }

        [Test]
        public void LearntWeapons_AreSaved_AndTheChapterStartKeepsItsOwn()
        {
            HeroProgress.LearnWeapon(2);
            HeroProgress.RememberChapterStart("Prototype_Ruins");   // (he came in knowing one)
            HeroProgress.LearnWeapon(3);
            HeroProgress.LearnWeapon(0);                            // (the loose scarf is no weapon to learn)
            Assert.IsTrue(SaveGame.Save("Prototype_Ruins", new Vector3(4f, 0f, 0f)));

            HeroProgress.Reset();
            Assert.IsFalse(HeroProgress.KnowsWeapon(2));
            Assert.IsTrue(SaveGame.Continue(loadScene: false));
            Assert.IsTrue(HeroProgress.KnowsWeapon(2), "a weapon found before is still his after Continue");
            Assert.IsTrue(HeroProgress.KnowsWeapon(3));
            Assert.IsFalse(HeroProgress.KnowsWeapon(0));
            Assert.IsTrue(HeroProgress.RestoreChapterStart());
            Assert.IsTrue(HeroProgress.KnowsWeapon(2));
            Assert.IsFalse(HeroProgress.KnowsWeapon(3), "restarting the chapter takes back what was found in it");
        }

        [Test]
        public void TheTestRoom_SavesNothing_ABadFileIsNoSave()
        {
            Assert.IsFalse(SaveGame.Save("TestRoom", Vector3.zero), "the test room is no chapter");
            Assert.IsFalse(SaveGame.Exists);
            File.WriteAllText(path, "{ not json");
            Assert.IsFalse(SaveGame.Exists, "a broken file is no save");
            Assert.IsFalse(SaveGame.Continue(loadScene: false));
            File.WriteAllText(path, "{\"version\": 999, \"scene\": \"Prototype_Ruins\"}");
            Assert.IsNull(SaveGame.Read(), "nor one of another version");
        }

        [Test]
        public void AKey_IsTheSceneTheNameAndThePlace()
        {
            Assert.AreEqual("Prototype_Ruins/ShieldMonk@9.0,-1.5", SaveGame.Key("Prototype_Ruins", "ShieldMonk", new Vector3(9f, -1.5f, 3f)));
        }
    }
}
