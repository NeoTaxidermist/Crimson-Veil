using System.Collections;
using CrimsonVeil.Player;
using CrimsonVeil.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace CrimsonVeil.Tests
{
    /// <summary>The phone's controls (v0.205, the user: "udělej mi dotykové ovládání"): a stick and buttons on the glass
    /// that press a gamepad's controls - the hero hears them through his usual reader, as he hears a real pad.</summary>
    [Category("UI")]
    public class TouchControlsPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player;
        TouchControls touch;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            root = new GameObject("TouchRoom");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(200f, 1f, 4f);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"));
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            InputBindings.GameplayBlocked = false;
            TouchControls.Forced = true;
            touch = TouchControls.Ensure();
        }

        [TearDown]
        public void TearDown()
        {
            TouchControls.Forced = false;
            if (touch != null) Object.Destroy(touch.gameObject);
            Object.Destroy(player);
            Object.Destroy(root);
        }

        static PointerEventData Pointer(Vector2 screen, int id = 1) =>
            new PointerEventData(EventSystem.current) { position = screen, pointerId = id, button = PointerEventData.InputButton.Left };

        static Vector2 ScreenOf(RectTransform rt) => RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));

        [UnityTest]
        public IEnumerator TheStickMovesHim_AndTheJumpButtonJumps_AsAPadWould()
        {
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(touch.Showing, "shown while the hero is in play");
            var reader = player.GetComponent<PlayerInputReader>();
            var controller = player.GetComponent<PlayerController>();

            // the stick: a thumb down on the left, drawn to the right
            var stick = touch.GetComponentInChildren<TouchStick>();
            var zone = (RectTransform)stick.transform;
            Vector2 down = ScreenOf(zone) - new Vector2(Screen.width * 0.05f, 0f);
            ExecuteEvents.Execute(stick.gameObject, Pointer(down), ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(stick.gameObject, Pointer(down + new Vector2(Screen.height * 0.2f, 0f)), ExecuteEvents.dragHandler);
            float x0 = player.transform.position.x, most = 0f;
            for (int i = 0; i < 30; i++) { yield return null; most = Mathf.Max(most, reader.MoveX); }
            Assert.Greater(stick.Tilt.x, 0.9f, "drawn full right");
            Assert.Greater(most, 0.9f, "he hears it as the left stick");
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(player.transform.position.x - x0, 0.5f, "and runs right");
            ExecuteEvents.Execute(stick.gameObject, Pointer(down), ExecuteEvents.pointerUpHandler);
            yield return null;
            yield return null;
            Assert.AreEqual(0f, reader.MoveX, 1e-3f, "let go, he stops");

            // the jump
            yield return new WaitForSeconds(0.5f);
            TouchButton jump = null;
            foreach (var b in touch.GetComponentsInChildren<TouchButton>()) if (b.name == "Button Skok") jump = b;
            Assert.IsNotNull(jump);
            float y0 = player.transform.position.y;
            ExecuteEvents.Execute(jump.gameObject, Pointer(Vector2.zero, 2), ExecuteEvents.pointerDownHandler);
            bool heard = false; float top = y0;
            for (int i = 0; i < 20; i++) { yield return null; heard |= reader.JumpHeld; top = Mathf.Max(top, player.transform.position.y); }
            ExecuteEvents.Execute(jump.gameObject, Pointer(Vector2.zero, 2), ExecuteEvents.pointerUpHandler);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(heard, "the jump button is the pad's south button");
            Assert.Greater(top - y0, 0.5f, "and he jumps");
            Assert.IsTrue(controller != null);
        }

        [UnityTest]
        public IEnumerator AMenuOpen_HidesThem_AndLetsGoOfAHeldButton()
        {
            yield return new WaitForSeconds(0.6f);
            TouchButton sword = null;
            foreach (var b in touch.GetComponentsInChildren<TouchButton>()) if (b.name == "Button Meč") sword = b;
            ExecuteEvents.Execute(sword.gameObject, Pointer(Vector2.zero, 3), ExecuteEvents.pointerDownHandler);
            yield return null;
            Assert.IsTrue(Gamepad.current != null && Gamepad.current.buttonWest.isPressed, "held");
            InputBindings.GameplayBlocked = true;
            yield return null;
            yield return null;
            Assert.IsFalse(touch.Showing, "hidden under a menu");
            Assert.IsFalse(Gamepad.current != null && Gamepad.current.buttonWest.isPressed, "and let go");
            InputBindings.GameplayBlocked = false;
            yield return null;
            yield return null;
            Assert.IsTrue(touch.Showing, "back as the menu closes");
        }

        /// <summary>The user (v0.205.6, a picture from the phone): the buttons should not show over the map.</summary>
        [UnityTest]
        public IEnumerator TheMapOpen_HidesTheStickAndActions_ButNotTheMapButton()
        {
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(touch.PlayShowing, "the stick shown in play");
            var canvas = new GameObject("MapCanvas", typeof(Canvas)).transform;
            canvas.SetParent(root.transform);
            var map = Minimap.Create(canvas);
            map.SetOpen(true);
            yield return null;
            yield return null;
            Assert.IsTrue(touch.Showing, "the controls stay (the map's button closes it)");
            Assert.IsFalse(touch.PlayShowing, "but the stick and the actions step aside");
            TouchButton mapButton = null, sword = null;
            foreach (var b in touch.GetComponentsInChildren<TouchButton>()) { if (b.name == "Button Mapa") mapButton = b; if (b.name == "Button Meč") sword = b; }
            Assert.IsNotNull(mapButton, "the map's button is still there");
            Assert.IsNull(sword, "the sword's is not");
            map.SetOpen(false);
            yield return null;
            yield return null;
            Assert.IsTrue(touch.PlayShowing, "back as the map closes");
        }
    }
}
