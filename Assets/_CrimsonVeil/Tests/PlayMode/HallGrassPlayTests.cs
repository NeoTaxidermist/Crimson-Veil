using System.Collections;
using System.Linq;
using CrimsonVeil.Core;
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
    /// (v0.250.0, the user: "dej mi volitelnou moznost zapnout travu v mistostech bosu ... zapnout a vypnout i na
    /// telefonu") The grass of a boss's hall in the game: the pause menu has its switch there (and nowhere else), a
    /// press grows the grass at once while the game stands, another takes it away; a boss's own room comes with it.
    /// </summary>
    [Category("World")]
    public class HallGrassPlayTests
    {
        [SetUp] public void SetUp() { Time.timeScale = 1f; InputBindings.BuildDefaultsForTests(); GameSettings.BeginTests(); }

        /// <summary>(v0.251.0) The scene a test loaded is not left for the classes run after this one.</summary>
        [UnityTearDown] public IEnumerator LeaveTheStageClear() { yield return TestStage.Clear(); }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            InputBindings.GameplayBlocked = false;
            InputBindings.EndTests();
            GameSettings.EndTests();
        }

        static HallGrass Hall(out GameObject hall)
        {
            hall = new GameObject("PlagueHall");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = HallGrass.FloorName;
            floor.transform.SetParent(hall.transform, false);
            floor.transform.position = new Vector3(0f, -3f, 0f);
            floor.transform.localScale = new Vector3(40f, 6f, 4f);
            hall.SetActive(false);
            var g = hall.AddComponent<HallGrass>();
            g.grassMaterial = new Material(Shader.Find("CrimsonVeil/Silhouette"));
            hall.SetActive(true);
            return g;
        }

        [UnityTest]
        public IEnumerator InAHall_ThePauseMenuSwitchesItsGrass_AtOnce_WhileTheGameStands()
        {
            var grass = Hall(out var hall);
            var hud = ScarfHud.Ensure();
            yield return null;
            var pause = hud.GetComponentInChildren<PauseMenu>(true);
            Assert.IsNotNull(pause);
            Assert.IsFalse(grass.Grown, "off till switched on");

            pause.Open();
            yield return null;
            Assert.IsTrue(pause.Grass.gameObject.activeInHierarchy, "a hall: the grass's switch is in the pause menu");
            Assert.AreEqual("Tráva: vypnutá", pause.Grass.GetComponentInChildren<Text>().text);
            // among the menu's buttons, on the screen, none over another and clear of the title
            var buttons = pause.GetComponentsInChildren<Button>().Where(b => b.transform.parent == pause.Grass.transform.parent).ToArray();
            Assert.AreEqual(6, buttons.Length, "Pokračovat, Začít znovu, Nastavení, Tráva, Hlavní menu, Ukončit");
            var canvas = new Vector3[4];
            ((RectTransform)hud.transform).GetWorldCorners(canvas);
            var title = pause.GetComponentsInChildren<Text>().First(t => t.text == "PAUZA");
            float titleLow = title.rectTransform.position.y - title.preferredHeight * 0.5f * title.rectTransform.lossyScale.y;
            float lastLow = float.MaxValue;
            foreach (var b in buttons)
            {
                var c = new Vector3[4];
                ((RectTransform)b.transform).GetWorldCorners(c);
                Assert.That(c[0].y, Is.GreaterThan(canvas[0].y), b.name + ": on the screen");
                Assert.That(c[1].y, Is.LessThan(titleLow), b.name + ": under the title");
                Assert.That(c[1].y, Is.LessThanOrEqualTo(lastLow + 0.01f), b.name + ": under the one before it");
                lastLow = c[0].y;
            }

            Assert.AreEqual(0f, Time.timeScale, "the game stands");
            pause.Grass.onClick.Invoke();
            Assert.IsTrue(GameSettings.BossGrass);
            Assert.IsTrue(grass.Grown, "grown at once, the game still standing");
            Assert.AreEqual(5, grass.Pieces.childCount, "the field over a floor 40 m long: five pieces");
            Assert.AreEqual("Tráva: zapnutá", pause.Grass.GetComponentInChildren<Text>().text);
            pause.Close();
            yield return null;
            Assert.IsTrue(grass.Grown, "and stays when the game goes on");

            pause.Open();
            Assert.AreEqual("Tráva: zapnutá", pause.Grass.GetComponentInChildren<Text>().text, "opened again: it says how it is");
            pause.Grass.onClick.Invoke();
            Assert.IsFalse(GameSettings.BossGrass);
            yield return null;
            Assert.IsFalse(grass.Grown, "switched off: gone");
            Assert.AreEqual(1, hall.transform.childCount, "nothing left but the floor");
            pause.Close();

            // a hall made while the grass is on has it from the start
            GameSettings.SetBossGrass(true);
            var second = Hall(out var hall2);
            Assert.IsTrue(second.Grown, "on already: a hall comes with its grass");
            Object.Destroy(hall2);
            Object.Destroy(hall);
            Object.Destroy(hud.gameObject);
        }

        [UnityTest]
        public IEnumerator OutOfAHall_ThePauseMenuHasNoGrassSwitch()
        {
            var hud = ScarfHud.Ensure();
            yield return null;
            var pause = hud.GetComponentInChildren<PauseMenu>(true);
            pause.Open();
            yield return null;
            Assert.IsFalse(pause.Grass.gameObject.activeSelf, "no hall: no switch");
            Assert.AreEqual(5, pause.GetComponentsInChildren<Button>().Count(b => b.transform.parent == pause.Grass.transform.parent), "the five buttons it always had");
            pause.Close();
            Object.Destroy(hud.gameObject);
        }

        /// <summary>A boss's own room as it is built into the game: its hall grows the grass over its floor.</summary>
        [UnityTest]
        public IEnumerator ABosssRoom_ComesWithItsHallsGrass()
        {
            GameSettings.SetBossGrass(true);
            yield return SceneManager.LoadSceneAsync(MainMenu.ReaperRoomScene);
            yield return null;
            var grass = Object.FindFirstObjectByType<HallGrass>();
            Assert.IsNotNull(grass, "the Reaper's room has its hall's grass");
            Assert.IsNotNull(grass.grassMaterial, "with its material");
            Assert.IsTrue(grass.Grown, "on: grown when the room is entered");
            var floor = grass.transform.Find(HallGrass.FloorName);
            float top = floor.position.y + floor.lossyScale.y * 0.5f;
            var pieces = grass.Pieces.GetComponentsInChildren<MeshRenderer>();
            Assert.Greater(pieces.Length, 0);
            var all = pieces[0].bounds;
            foreach (var r in pieces)
            {
                Assert.That(r.bounds.min.y, Is.InRange(top - 0.05f, top + 0.001f), r.name + ": on the hall's floor");
                Assert.That(r.bounds.min.z, Is.GreaterThanOrEqualTo(floor.position.z - floor.lossyScale.z * 0.5f + TerrainBlock.GrassLipInset - 0.001f), r.name + ": none of it over the floor's front lip");
                all.Encapsulate(r.bounds);
            }
            Assert.That(all.size.x, Is.InRange(37f, 40f), "from wall to wall");
            GameSettings.SetBossGrass(false);
            yield return null;
            Assert.IsFalse(grass.Grown, "off: bare floor as before");
            yield return SceneManager.LoadSceneAsync(MainMenu.MenuScene);
        }
    }
}
