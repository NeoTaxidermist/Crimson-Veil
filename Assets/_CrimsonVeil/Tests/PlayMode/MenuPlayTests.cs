using System.Collections;
using System.Linq;
using CrimsonVeil.Player;
using CrimsonVeil.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CrimsonVeil.Tests
{
    /// <summary>The title screen, the settings and the pause menu, in the game itself.</summary>
    [Category("UI")]
    public class MenuPlayTests
    {
        [SetUp] public void SetUp() { Time.timeScale = 1f; InputBindings.BuildDefaultsForTests(); CrimsonVeil.Core.GameSettings.BeginTests(); }

        /// <summary>(v0.251.0) The scene a test loaded is not left for the classes run after this one.</summary>
        [UnityTearDown] public IEnumerator LeaveTheStageClear() { yield return TestStage.Clear(); }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            InputBindings.EndTests();
            CrimsonVeil.Core.GameSettings.EndTests();
        }

        /// <summary>(v0.246.0, the user: "ať je vidět co je to za verzi ... propsaná i uvnitř hry v menu") The title screen
        /// shows the game's version, the top released section of the CHANGELOG.</summary>
        [UnityTest]
        public IEnumerator TheTitleScreen_ShowsTheGamesVersion_TheChangelogs()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var label = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Version");
            Assert.IsNotNull(label, "the version on the title screen");
            Assert.IsTrue(label.gameObject.activeInHierarchy && label.color.a > 0.3f, "shown");
            string changelog = System.IO.File.ReadAllText(System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "CHANGELOG.md"));
            var top = System.Text.RegularExpressions.Regex.Match(changelog, @"^## \[(\d+\.\d+\.\d+)\]", System.Text.RegularExpressions.RegexOptions.Multiline);
            Assert.IsTrue(top.Success);
            Assert.AreEqual("v" + top.Groups[1].Value, label.text, "the version of the CHANGELOG's top section");
            Assert.AreEqual(top.Groups[1].Value, Application.version);
            // in the bottom right corner, on the screen
            var corners = new Vector3[4];
            label.rectTransform.GetWorldCorners(corners);
            var canvas = label.canvas.rootCanvas.GetComponent<RectTransform>();
            var c = new Vector3[4];
            canvas.GetWorldCorners(c);
            Assert.That(corners[2].x, Is.LessThan(c[2].x) & Is.GreaterThan(c[0].x + (c[2].x - c[0].x) * 0.75f), "at the right, inside");
            Assert.That(corners[0].y, Is.GreaterThan(c[0].y) & Is.LessThan(c[0].y + (c[2].y - c[0].y) * 0.1f), "at the bottom, inside");
        }

        [UnityTest]
        public IEnumerator TheTitleScreen_HasPlaySettingsAndExit_AndPlayStartsTheGame()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            Assert.IsNotNull(menu, "the title screen");
            Assert.AreEqual("Hrát", menu.Play.GetComponentInChildren<Text>().text);
            Assert.AreEqual("Nastavení", menu.Settings.GetComponentInChildren<Text>().text);
            Assert.AreEqual("Konec", menu.Exit.GetComponentInChildren<Text>().text);
            Assert.AreEqual(menu.Play.gameObject, UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject, "Play is chosen: Enter starts");

            menu.OpenSettings();
            yield return null;
            Assert.IsTrue(menu.SettingsPanel.IsOpen);
            var cells = menu.SettingsPanel.GetComponentsInChildren<Button>().Select(b => b.GetComponentInChildren<Text>().text).ToList();
            CollectionAssert.Contains(cells, "U", "the sword's key is listed");
            CollectionAssert.Contains(cells, "Mezerník");
            CollectionAssert.Contains(cells, "Výchozí ovládání");
            // the sound and the picture: their own pages
            menu.SettingsPanel.Show(SettingsPanel.Page.Sound);
            yield return null;
            var sliders = menu.SettingsPanel.GetComponentsInChildren<Slider>();
            Assert.AreEqual(3, sliders.Length, "overall, music, effects");
            menu.SettingsPanel.Show(SettingsPanel.Page.Picture);
            yield return null;
            var panel = menu.SettingsPanel;
            Assert.Greater(panel.ResolutionList.options.Count, 0, "the resolutions in a drop-down list");
            Assert.AreEqual(3, panel.ModeList.options.Count, "window, borderless, fullscreen");
            Assert.AreEqual(QualitySettings.names.Length, panel.QualityList.options.Count);
            // the quality's items: a preset shows its own, changing one makes the quality Vlastní
            int medium = CrimsonVeil.Core.QualityPresets.IndexOf(CrimsonVeil.Core.QualityPresets.Medium);
            panel.QualityList.value = medium;
            Assert.IsFalse(panel.AmbientOcclusionBox.isOn, "Střední draws no ambient occlusion");
            Assert.AreEqual("100 %", panel.RenderScaleList.options[panel.RenderScaleList.value].text);
            Assert.AreEqual("Střední", panel.ShadowsList.options[panel.ShadowsList.value].text);
            panel.ShadowsList.value = 2;
            Assert.AreEqual(CrimsonVeil.Core.QualityPresets.Custom, CrimsonVeil.Core.GameSettings.LevelName(panel.QualityList.value), "the list shows Vlastní");
            Assert.AreEqual(2, CrimsonVeil.Core.GameSettings.ChosenDetail.shadows);
            Assert.IsFalse(panel.AmbientOcclusionBox.isOn, "the other items stay Střední's");
            panel.Cancel();
            Assert.AreNotEqual(CrimsonVeil.Core.QualityPresets.Custom, CrimsonVeil.Core.GameSettings.LevelName(CrimsonVeil.Core.GameSettings.Quality), "Zrušit takes Vlastní back");
            menu.OpenSettings();
            yield return null;
            panel.Show(SettingsPanel.Page.Picture);
            // a change is tried, Zrušit takes it back...
            bool vsync = CrimsonVeil.Core.GameSettings.VSync;
            panel.VSyncBox.isOn = !vsync;
            Assert.AreNotEqual(vsync, CrimsonVeil.Core.GameSettings.VSync, "ticked: changed");
            panel.Cancel();
            Assert.AreEqual(vsync, CrimsonVeil.Core.GameSettings.VSync, "Zrušit takes it back");
            Assert.IsFalse(panel.IsOpen);
            // ...and Uložit keeps it
            menu.OpenSettings();
            yield return null;
            panel.Show(SettingsPanel.Page.Picture);
            panel.VSyncBox.isOn = !vsync;
            panel.Save();
            Assert.AreEqual(!vsync, CrimsonVeil.Core.GameSettings.VSync, "Uložit keeps it");
            Assert.IsFalse(panel.IsOpen);
            Assert.IsFalse(menu.SettingsPanel.IsOpen, "closed");

            // Hrát: the chapters, a card each with its picture; Esc back, Space plays the chosen one
            menu.Play.onClick.Invoke();
            yield return null;
            Assert.IsTrue(menu.ChaptersOpen, "Hrát shows the chapters");
            Assert.AreEqual(MainMenu.Chapters.Length, menu.ChapterCards.Count);
            Assert.AreEqual(8, menu.ChapterCards.Count, "the test room, the Butcher's, the Plague Doctor's, the Jester's, the Executioner's, the Ent's and the Reaper's rooms and chapter 1");
            foreach (var card in menu.ChapterCards)
                Assert.IsNotNull(card.GetComponentInChildren<RawImage>().texture, card.name + " shows its chapter's picture");
            Assert.AreEqual(menu.ChapterCards[menu.ChapterCards.Count - 1].gameObject, UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject, "chapter 1 chosen first");
            // (v0.139: a gallery - the chosen card in the middle of the picture, the row gliding to another when it is chosen)
            float Middle(Button card)
            {
                var corners = new Vector3[4];
                ((RectTransform)card.transform).GetWorldCorners(corners);
                Assert.GreaterOrEqual(corners[0].x, 0f, card.name + " within the picture");
                Assert.LessOrEqual(corners[2].x, Screen.width, card.name + " within the picture");
                return (corners[0].x + corners[2].x) * 0.5f;
            }
            Assert.AreEqual(Screen.width * 0.5f, Middle(menu.ChapterCards[menu.ChapterCards.Count - 1]), Screen.width * 0.02f, "the chosen card in the middle");
            CrimsonVeil.UI.MenuKit.Select(menu.ChapterCards[0]);
            float glide = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < glide) yield return null;
            Assert.AreEqual(0, menu.Gallery.Chosen);
            Assert.AreEqual(0f, menu.Gallery.Scroll, 0.05f, "the row glided to the first card");
            Assert.AreEqual(Screen.width * 0.5f, Middle(menu.ChapterCards[0]), Screen.width * 0.02f, "now it stands in the middle");
            CrimsonVeil.UI.MenuKit.Select(menu.ChapterCards[menu.ChapterCards.Count - 1]);
            menu.CloseChapters();
            Assert.IsFalse(menu.ChaptersOpen);
            menu.Play.onClick.Invoke();
            yield return null;
            Assert.IsTrue(MenuSubmit.Submit(), "Space (as Enter) plays the chosen chapter");
            float end = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != MainMenu.GameScene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(MainMenu.GameScene, SceneManager.GetActiveScene().name, "the chosen chapter loads");
            yield return null;
            yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<PlayerController>(), "with the hero in it");
            Assert.IsNotNull(Object.FindFirstObjectByType<PauseMenu>(), "and a pause menu");
        }

        [UnityTest]
        public IEnumerator RestartingTheChapter_BringsTheFoesBack_AndTakesBackWhatWasGathered()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            CrimsonVeil.Combat.HeroProgress.AddCrimson(99);   // (left from an earlier run: a new game starts with none)
            menu.StartGame();
            float end = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != MainMenu.GameScene && Time.realtimeSinceStartup < end) yield return null;
            yield return null; yield return null;
            Assert.AreEqual(0, CrimsonVeil.Combat.HeroProgress.Crimson, "a new game from the title starts with nothing");
            Assert.AreEqual(1, CrimsonVeil.Combat.HeroProgress.ChapterCap, "the first chapter caps the upgrades at level 1");
            int foes = Object.FindObjectsByType<CrimsonVeil.Combat.Enemy>(FindObjectsSortMode.None).Length;
            Assert.Greater(foes, 0);
            // a wraith slain and crimson gathered in the chapter
            var w = Object.FindFirstObjectByType<CrimsonVeil.Combat.Enemy>();
            w.ReceiveHit(new CrimsonVeil.Combat.DamageInfo { amount = 999f, point = w.transform.position });
            CrimsonVeil.Combat.HeroProgress.AddCrimson(45);
            CrimsonVeil.Combat.HeroProgress.Buy(CrimsonVeil.Combat.HeroProgress.Upgrade.Blade);
            yield return new WaitForSeconds(2f);
            Assert.Less(Object.FindObjectsByType<CrimsonVeil.Combat.Enemy>(FindObjectsSortMode.None).Length, foes, "the wraith is gone");
            var pause = Object.FindFirstObjectByType<PauseMenu>();
            pause.Open();
            yield return null;
            Assert.IsNotNull(pause.Restart, "the pause menu offers to start the chapter again");
            pause.Restart.onClick.Invoke();
            yield return null;
            Assert.AreEqual(MainMenu.GameScene, SceneManager.GetActiveScene().name, "the first press only asks");
            pause.Restart.onClick.Invoke();   // (the second does it)
            end = Time.realtimeSinceStartup + 30f;
            int frames = 0;
            while ((Object.FindFirstObjectByType<PauseMenu>() == pause || frames++ < 3) && Time.realtimeSinceStartup < end) yield return null;
            yield return null; yield return null;
            Assert.AreEqual(foes, Object.FindObjectsByType<CrimsonVeil.Combat.Enemy>(FindObjectsSortMode.None).Length, "every foe is back");
            Assert.AreEqual(0, CrimsonVeil.Combat.HeroProgress.Crimson, "what he gathered in it is taken back");
            Assert.AreEqual(0, CrimsonVeil.Combat.HeroProgress.Level(CrimsonVeil.Combat.HeroProgress.Upgrade.Blade), "and the upgrade bought in it");
            Assert.AreEqual(1f, Time.timeScale, "the game runs");
            Assert.IsFalse(InputBindings.GameplayBlocked);
        }

        [UnityTest]
        public IEnumerator ThePlagueDoctorsRoom_IsACardOfItsOwn_WithHimAloneInIt()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            menu.OpenChapters();
            yield return null;
            Card(menu, MainMenu.PlagueRoomScene).onClick.Invoke();
            float end = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != MainMenu.PlagueRoomScene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(MainMenu.PlagueRoomScene, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(0.5f);
            var hero = Object.FindFirstObjectByType<PlayerController>();
            Assert.IsNotNull(hero, "the hero is there");
            var creatures = Object.FindObjectsByType<CrimsonVeil.Combat.CreatureBase>(FindObjectsSortMode.None);
            Assert.AreEqual(1, creatures.Length, "only the Plague Doctor");
            Assert.IsInstanceOf<CrimsonVeil.Combat.PlagueDoctor>(creatures[0]);
            Assert.Greater(creatures[0].transform.position.x - hero.transform.position.x, 8f, "across the hall from him");
            Assert.AreEqual(0, CrimsonVeil.Combat.HeroProgress.ChapterCap, "a test room: it caps nothing");
            var heroVeil = hero.GetComponent<CrimsonVeil.Veil.VeilController>();
            foreach (var w in CrimsonVeil.World.TestRoom.AllWeapons)
                Assert.IsTrue(heroVeil.IsUnlocked(w), "a test room: he has every weapon - " + w);
            // (back to the title: his hall left loaded, its hero and he would be found by the tests after this one)
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
        }

        [UnityTest]
        public IEnumerator TheEntsRoom_IsACardOfItsOwn_WithItInIt()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            menu.OpenChapters();
            yield return null;
            Card(menu, MainMenu.EntRoomScene).onClick.Invoke();
            float end = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != MainMenu.EntRoomScene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(MainMenu.EntRoomScene, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(0.5f);
            var hero = Object.FindFirstObjectByType<PlayerController>();
            Assert.IsNotNull(hero, "the hero is there");
            var ent = Object.FindFirstObjectByType<CrimsonVeil.Combat.Ent>();
            Assert.IsNotNull(ent, "the Ent");
            // (v0.168: no hanged men on its boughs - it calls them up in the fight)
            Assert.AreEqual(0, ent.StillHanging, "none hangs from its boughs");
            Assert.AreEqual(1, Object.FindObjectsByType<CrimsonVeil.Combat.CreatureBase>(FindObjectsSortMode.None).Length, "and nothing else");
            Assert.Greater(ent.transform.position.x - hero.transform.position.x, 8f, "across the hall from him");
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
        }

        /// <summary>The card of <paramref name="scene"/> (found by its scene: cards are added in between).</summary>
        static Button Card(MainMenu menu, string scene) => menu.ChapterCards[System.Array.FindIndex(MainMenu.Chapters, c => c.scene == scene)];

        [UnityTest]
        public IEnumerator TheButchersRoom_IsACardOfItsOwn_WithHimAndHisMeatInIt()
        {
            // (v0.145, the user: "kde je testovací místnost pro řezníka")
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            menu.OpenChapters();
            yield return null;
            Assert.AreEqual(1, System.Array.FindIndex(MainMenu.Chapters, c => c.scene == MainMenu.ButcherRoomScene), "the first boss's card right after the test room");
            Card(menu, MainMenu.ButcherRoomScene).onClick.Invoke();
            float end = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != MainMenu.ButcherRoomScene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(MainMenu.ButcherRoomScene, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(0.5f);
            var hero = Object.FindFirstObjectByType<PlayerController>();
            Assert.IsNotNull(hero, "the hero is there");
            var creatures = Object.FindObjectsByType<CrimsonVeil.Combat.CreatureBase>(FindObjectsSortMode.None);
            Assert.AreEqual(1, creatures.Length, "only the Butcher");
            Assert.IsInstanceOf<CrimsonVeil.Combat.Butcher>(creatures[0]);
            Assert.Greater(creatures[0].transform.position.x - hero.transform.position.x, 8f, "across the hall from him");
            Assert.AreEqual(2, Object.FindObjectsByType<CrimsonVeil.Combat.ButcherCarcass>(FindObjectsSortMode.None).Length, "two sides of meat where he feeds");
            var heroVeil = hero.GetComponent<CrimsonVeil.Veil.VeilController>();
            foreach (var w in CrimsonVeil.World.TestRoom.AllWeapons)
                Assert.IsTrue(heroVeil.IsUnlocked(w), "a test room: he has every weapon - " + w);
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
        }

        [UnityTest]
        public IEnumerator TheReapersRoom_IsACardOfItsOwn_WithHimAloneInIt()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            menu.OpenChapters();
            yield return null;
            Card(menu, MainMenu.ReaperRoomScene).onClick.Invoke();
            float end = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != MainMenu.ReaperRoomScene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(MainMenu.ReaperRoomScene, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(0.5f);
            var hero = Object.FindFirstObjectByType<PlayerController>();
            Assert.IsNotNull(hero, "the hero is there");
            var creatures = Object.FindObjectsByType<CrimsonVeil.Combat.CreatureBase>(FindObjectsSortMode.None);
            Assert.AreEqual(1, creatures.Length, "only the Reaper");
            Assert.IsInstanceOf<CrimsonVeil.Combat.Reaper>(creatures[0]);
            Assert.Greater(creatures[0].transform.position.x - hero.transform.position.x, 8f, "across the hall from him");
            var heroVeil = hero.GetComponent<CrimsonVeil.Veil.VeilController>();
            foreach (var w in CrimsonVeil.World.TestRoom.AllWeapons)
                Assert.IsTrue(heroVeil.IsUnlocked(w), "a test room: he has every weapon - " + w);
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
        }

        [UnityTest]
        public IEnumerator TheExecutionersRoom_IsACardOfItsOwn_WithHimAloneInIt()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            menu.OpenChapters();
            yield return null;
            Card(menu, MainMenu.ExecutionerRoomScene).onClick.Invoke();
            float end = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != MainMenu.ExecutionerRoomScene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(MainMenu.ExecutionerRoomScene, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(0.5f);
            var hero = Object.FindFirstObjectByType<PlayerController>();
            Assert.IsNotNull(hero, "the hero is there");
            var creatures = Object.FindObjectsByType<CrimsonVeil.Combat.CreatureBase>(FindObjectsSortMode.None);
            Assert.AreEqual(1, creatures.Length, "only the Executioner");
            Assert.IsInstanceOf<CrimsonVeil.Combat.Executioner>(creatures[0]);
            Assert.Greater(creatures[0].transform.position.x - hero.transform.position.x, 8f, "across the hall from him");
            var heroVeil = hero.GetComponent<CrimsonVeil.Veil.VeilController>();
            foreach (var w in CrimsonVeil.World.TestRoom.AllWeapons)
                Assert.IsTrue(heroVeil.IsUnlocked(w), "a test room: he has every weapon - " + w);
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
        }

        [UnityTest]
        public IEnumerator TheJestersRoom_IsACardOfItsOwn_WithHimAloneInIt()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            menu.OpenChapters();
            yield return null;
            Card(menu, MainMenu.JesterRoomScene).onClick.Invoke();
            float end = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != MainMenu.JesterRoomScene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(MainMenu.JesterRoomScene, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(0.5f);
            var hero = Object.FindFirstObjectByType<PlayerController>();
            Assert.IsNotNull(hero, "the hero is there");
            var creatures = Object.FindObjectsByType<CrimsonVeil.Combat.CreatureBase>(FindObjectsSortMode.None);
            Assert.AreEqual(1, creatures.Length, "only the Jester");
            Assert.IsInstanceOf<CrimsonVeil.Combat.Jester>(creatures[0]);
            Assert.Greater(creatures[0].transform.position.x - hero.transform.position.x, 8f, "across the hall from him");
            Assert.AreEqual(0, CrimsonVeil.Combat.HeroProgress.ChapterCap, "a test room: it caps nothing");
            var heroVeil = hero.GetComponent<CrimsonVeil.Veil.VeilController>();
            foreach (var w in CrimsonVeil.World.TestRoom.AllWeapons)
                Assert.IsTrue(heroVeil.IsUnlocked(w), "a test room: he has every weapon - " + w);
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
        }

        [UnityTest]
        public IEnumerator TheTestRoom_IsAChapterOfItsOwn_WalledOffFromTheRuins()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            menu.OpenChapters();
            yield return null;
            Card(menu, MainMenu.TestRoomScene).onClick.Invoke();
            float end = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != MainMenu.TestRoomScene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(MainMenu.TestRoomScene, SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(0.5f);
            var hero = Object.FindFirstObjectByType<PlayerController>();
            Assert.IsNotNull(hero);
            Assert.That(hero.transform.position.x, Is.InRange(-61f, -14f), "he starts in the room");
            // no creatures of the ruins: only the Butcher in his arena past the room (v0.117)
            var creatures = Object.FindObjectsByType<CrimsonVeil.Combat.CreatureBase>(FindObjectsSortMode.None);
            Assert.AreEqual(1, creatures.Length, "no creatures of the ruins in it, only the Butcher");
            Assert.IsInstanceOf<CrimsonVeil.Combat.Butcher>(creatures[0]);
            Assert.AreEqual(2, Object.FindObjectsByType<CrimsonVeil.Combat.ButcherCarcass>(FindObjectsSortMode.None).Length,
                "his two sides of meat in the arena (v0.146: their script reference was lost in the scene, they were gone)");
            Assert.AreEqual(0, CrimsonVeil.Combat.HeroProgress.ChapterCap, "the test room caps nothing");
            // walking right he goes under the room's wall into the arena - whose end wall shuts off the ruins
            var input = hero.gameObject.AddComponent<ScriptedInput>();
            hero.InputSource = input;
            input.moveX = 1f;
            yield return new WaitForSeconds(2f);
            Assert.Greater(hero.transform.position.x, -13f, "under the wall, into the Butcher's arena");
            var endWall = GameObject.Find("arena end wall");
            Assert.IsNotNull(endWall, "the arena's end wall: the ruins are another chapter");
            Assert.Less(hero.transform.position.x, endWall.transform.position.x);
        }

        [UnityTest]
        public IEnumerator ThePauseMenu_StopsTheGame_AndTheHeroHearsNothing_TillItIsClosed()
        {
            var hud = ScarfHud.Ensure();
            yield return null;
            var pause = hud.GetComponentInChildren<PauseMenu>(true);
            Assert.IsNotNull(pause);
            Assert.IsFalse(pause.IsOpen);
            pause.Open();
            yield return null;
            var backdrop = (RectTransform)pause.transform.Find("Panel");
            var hudRect = ((RectTransform)hud.transform).rect;
            Assert.AreEqual(hudRect.width, backdrop.rect.width, 1f, "the dark backdrop covers the whole screen (it was a 100 x 100 square)");
            Assert.AreEqual(hudRect.height, backdrop.rect.height, 1f);
            Assert.AreEqual(0f, Time.timeScale, "the game stands still");
            Assert.IsTrue(InputBindings.GameplayBlocked, "the hero hears nothing");
            var reader = hud.gameObject.AddComponent<PlayerInputReader>();
            Assert.AreEqual(0f, reader.MoveX);
            Assert.IsNull(reader.CastPressed);
            pause.Close();
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(InputBindings.GameplayBlocked);
            Object.Destroy(hud.gameObject);
        }

        /// <summary>
        /// Paused while a blow is landing, the game still stands - the hit-stop's end used to set it running again under
        /// the open menu (a foe struck the hero dead behind it) - and closed, it runs at full speed, not at the crawl the
        /// menu found it at (the game went on at 3 %).
        /// </summary>
        [UnityTest]
        public IEnumerator PausedWhileABlowLands_TheGameStillStands_AndRunsAtFullSpeedAfter()
        {
            var fxHost = new GameObject("Fx");
            fxHost.AddComponent<CrimsonVeil.Combat.CombatFx>();
            var hud = ScarfHud.Ensure();
            yield return null;
            var pause = hud.GetComponentInChildren<PauseMenu>(true);
            CrimsonVeil.Combat.CombatFx.HitStop(0.15f);
            Assert.Less(Time.timeScale, 0.5f, "a blow lands: the world crawls");
            pause.Open();
            Assert.AreEqual(0f, Time.timeScale, "paused: it stands");
            float end = Time.realtimeSinceStartup + 0.4f;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                Assert.AreEqual(0f, Time.timeScale, "and stands when the blow's moment is over");
            }
            pause.Close();
            Assert.AreEqual(1f, Time.timeScale, "closed: full speed, not the crawl");
            CrimsonVeil.Combat.CombatFx.HitStop(0.1f);
            pause.Open();
            pause.Close();
            Assert.Less(Time.timeScale, 0.5f, "closed while a blow is still landing: it finishes landing");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(1f, Time.timeScale, "and then full speed");
            Object.Destroy(hud.gameObject);
            Object.Destroy(fxHost);
        }
    }
}
