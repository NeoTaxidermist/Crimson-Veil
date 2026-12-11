using System.Collections;
using CrimsonVeil.Combat;
using CrimsonVeil.Player;
using CrimsonVeil.UI;
using CrimsonVeil.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// v0.114.13: the saved game in the chapter itself - a foe slain and a shard taken stay gone, he rises at the
    /// checkpoint with what he had, and the title screen offers to go on (and asks before a new game deletes it).
    /// </summary>
    [Category("UI")]
    public class SaveGamePlayTests
    {
        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            InputBindings.BuildDefaultsForTests();
            CrimsonVeil.Core.GameSettings.BeginTests();   // (a save of the tests' own, never the player's)
            SaveGame.Delete();
            HeroProgress.Reset();
        }

        /// <summary>(v0.251.0) The scene a test loaded is not left for the classes run after this one.</summary>
        [UnityTearDown] public IEnumerator LeaveTheStageClear() { yield return TestStage.Clear(); }

        [TearDown]
        public void TearDown()
        {
            SaveGame.Delete();
            HeroProgress.Reset();
            Time.timeScale = 1f;
            InputBindings.EndTests();
            CrimsonVeil.Core.GameSettings.EndTests();
        }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        [UnityTest]
        public IEnumerator ASlainFoe_AndATakenShard_StayGone_HeRisesAtTheCheckpoint()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.GameScene);
            yield return Frames(3);
            var crawler = Object.FindFirstObjectByType<RootCrawler>();
            var shard = Object.FindFirstObjectByType<HeartShard>();
            Assert.IsNotNull(crawler, "a crawler in the ruins");
            Assert.IsNotNull(shard, "a shard in the ruins");
            Vector3 crawlerAt = crawler.transform.position, shardAt = shard.transform.position;
            int crawlers = Object.FindObjectsByType<RootCrawler>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

            crawler.Kill();
            SaveGame.MarkGone(shard);   // (taken, as the hero would)
            HeroProgress.AddShard();
            Object.Destroy(shard.gameObject);
            HeroProgress.AddCrimson(55);
            var restAt = new Vector3(crawlerAt.x, crawlerAt.y + 0.5f, 0f);
            Assert.IsTrue(SaveGame.Save(MainMenu.GameScene, restAt));

            HeroProgress.Reset();
            Assert.IsTrue(SaveGame.Continue());
            yield return Frames(6);
            Assert.AreEqual(55, HeroProgress.Crimson, "the crimson he had");
            Assert.AreEqual(1, HeroProgress.Shards);
            Assert.AreEqual(1, HeroProgress.ChapterCap, "the chapter's cap");
            Assert.AreEqual(crawlers - 1, Object.FindObjectsByType<RootCrawler>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "the slain crawler stays slain");
            foreach (var s in Object.FindObjectsByType<HeartShard>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.Greater(Vector3.Distance(s.transform.position, shardAt), 0.2f, "the shard taken is not there again");
            var hero = Object.FindFirstObjectByType<PlayerController>();
            Assert.Less(Mathf.Abs(hero.transform.position.x - restAt.x), 1f, "he rises at the checkpoint, not the level's start");

            // restarting the chapter brings them all back
            Object.FindFirstObjectByType<PauseMenu>().RestartChapter();
            yield return Frames(4);
            Assert.AreEqual(crawlers, Object.FindObjectsByType<RootCrawler>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "a restart: every foe back");
        }

        [UnityTest]
        public IEnumerator TheTitleScreen_GoesOn_AndAsksBeforeANewGameDeletesTheSave()
        {
            HeroProgress.AddCrimson(20);
            HeroProgress.RememberChapterStart(MainMenu.GameScene);
            Assert.IsTrue(SaveGame.Save(MainMenu.GameScene, new Vector3(5f, 0f, 0f)));
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            Assert.IsNotNull(menu.Continue, "Pokračovat, with a save");
            Assert.AreEqual(menu.Continue.gameObject, UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject, "chosen first");

            menu.OpenChapters();
            menu.StartChapter(MainMenu.GameScene);
            yield return null;
            Assert.AreEqual(MainMenu.MenuScene, SceneManager.GetActiveScene().name, "the first press only asks");
            Assert.IsTrue(SaveGame.Exists, "the save still there");
            var card = menu.ChapterCards[menu.ChapterCards.Count - 1];
            StringAssert.Contains("uložená hra se smaže", card.transform.Find("Picture/Line").GetComponent<Text>().text);
            menu.StartChapter(MainMenu.GameScene);
            Assert.IsFalse(SaveGame.Exists, "the second deletes it and starts over");
            yield return Frames(3);
            Assert.AreEqual(MainMenu.GameScene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(0, HeroProgress.Crimson, "nothing carried over");
        }
    }
}
