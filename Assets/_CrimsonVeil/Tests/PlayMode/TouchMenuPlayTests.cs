using System.Collections;
using CrimsonVeil.Player;
using CrimsonVeil.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CrimsonVeil.Tests
{
    /// <summary>The title screen played with fingers (v0.205.3, the user on the phone: "nejde ovládat menu"): a tap on
    /// a card beside the middle brings it to the middle, a finger drawn across the row turns it, a tap on the middle
    /// card plays it, Zpět goes back - no keys needed.</summary>
    [Category("UI")]
    public class TouchMenuPlayTests
    {
        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            InputBindings.BuildDefaultsForTests();
            CrimsonVeil.Core.GameSettings.BeginTests();
            TouchControls.Forced = true;
        }

        /// <summary>(v0.251.0) The scene a test loaded is not left for the classes run after this one.</summary>
        [UnityTearDown] public IEnumerator LeaveTheStageClear() { yield return TestStage.Clear(); }

        [TearDown]
        public void TearDown()
        {
            TouchControls.Forced = false;
            Time.timeScale = 1f;
            InputBindings.EndTests();
            CrimsonVeil.Core.GameSettings.EndTests();
        }

        static PointerEventData Finger() =>
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pointerId = 1 };

        static void Tap(GameObject go)
        {
            var e = Finger();
            ExecuteEvents.Execute(go, e, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(go, e, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(go, e, ExecuteEvents.pointerClickHandler);
        }

        static void Draw(GameObject row, float canvasUnits)
        {
            float scale = row.GetComponentInParent<Canvas>().scaleFactor;
            var e = Finger();
            ExecuteEvents.Execute(row, e, ExecuteEvents.beginDragHandler);
            for (int i = 0; i < 10; i++)
            {
                e.delta = new Vector2(canvasUnits * scale / 10f, 0f);
                ExecuteEvents.Execute(row, e, ExecuteEvents.dragHandler);
            }
            ExecuteEvents.Execute(row, e, ExecuteEvents.endDragHandler);
        }

        static IEnumerator Settle()
        {
            float end = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator TheChapters_TapAndDraw_ChooseAndPlay_AndZpetGoesBack()
        {
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenu>();
            Assert.IsNotNull(menu.ChaptersBack, "Zpět shown when played with fingers");
            Tap(menu.Play.gameObject);
            yield return null;
            Assert.IsTrue(menu.ChaptersOpen, "a tap on Hrát opens the chapters");
            int last = menu.ChapterCards.Count - 1;
            Assert.AreEqual(last, menu.Gallery.Chosen);

            // a tap beside the middle: that card comes to the middle, nothing starts
            Tap(menu.ChapterCards[last - 1].gameObject);
            yield return Settle();
            Assert.IsTrue(menu.ChaptersOpen, "not started");
            Assert.AreEqual(MainMenu.MenuScene, SceneManager.GetActiveScene().name);
            Assert.AreEqual(last - 1, menu.Gallery.Chosen, "the tapped card chosen");
            Assert.AreEqual(last - 1, menu.Gallery.Scroll, 0.1f, "and in the middle");

            // drawn left: the next card from the right; drawn right twice as far: two back
            var row = menu.Gallery.gameObject;
            Draw(row, -ChapterGallery.SwipeStep * 1.2f);
            yield return Settle();
            Assert.AreEqual(last, menu.Gallery.Chosen, "drawn left, the card from the right");
            Draw(row, ChapterGallery.SwipeStep * 2.2f);
            yield return Settle();
            Assert.AreEqual(last - 2, menu.Gallery.Chosen, "drawn right two steps, two cards back");
            Draw(row, -ChapterGallery.SwipeStep * 0.5f);
            yield return Settle();
            Assert.AreEqual(last - 1, menu.Gallery.Chosen, "a short flick turns one");

            // Zpět
            Tap(menu.ChaptersBack.gameObject);
            yield return null;
            Assert.IsFalse(menu.ChaptersOpen, "Zpět closes the chapters");

            // the middle card tapped plays it (the test room: it asks nothing)
            Tap(menu.Play.gameObject);
            yield return null;
            MenuKit.Select(menu.ChapterCards[0]);
            menu.Gallery.SnapToChosen();
            yield return null;
            Tap(menu.ChapterCards[0].gameObject);
            float end = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != MainMenu.TestRoomScene && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(MainMenu.TestRoomScene, SceneManager.GetActiveScene().name, "the middle card tapped: played");
        }
    }
}
