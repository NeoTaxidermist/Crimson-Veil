using CrimsonVeil.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace CrimsonVeil.UI
{
    /// <summary>
    /// Controls on the screen of a phone. They are a gamepad drawn on the glass: the stick and the buttons press the
    /// same gamepad controls a real pad would (InputBindings' pad bindings), so the hero, the menus and the tests know
    /// nothing of them. Shown on a phone only (or forced, to try them in the editor: <see cref="Forced"/>), and only
    /// while the hero is in play - a menu open hides them.
    /// <para>The left half of the screen is the stick: where the thumb comes down, the stick's base is set, and it
    /// moves and aims (eight ways, as the left stick). The right thumb has the buttons: the jump the biggest, the
    /// weapons round it.</para>
    /// </summary>
    public sealed class TouchControls : MonoBehaviour
    {
        /// <summary>Shown though this is not a phone (to try them in the editor with the mouse).</summary>
        public static bool Forced;

        /// <summary>The buttons: what each presses on the pad, its label, where it sits (from the bottom-right corner,
        /// in the 1920 x 1080 canvas) and its radius. Weapons are ringed in the scarf's crimson.</summary>
        public struct Spec
        {
            public string path, label;
            public Vector2 at;
            public float radius;
            public bool weapon;
            public bool top;   // from the top-right corner instead
        }

        public static readonly Spec[] Buttons =
        {
            new Spec { path = "<Gamepad>/buttonSouth", label = "Skok", at = new Vector2(-200f, 190f), radius = 108f },
            new Spec { path = "<Gamepad>/buttonWest", label = "Meč", at = new Vector2(-430f, 160f), radius = 84f, weapon = true },
            new Spec { path = "<Gamepad>/buttonNorth", label = "Kopí", at = new Vector2(-400f, 370f), radius = 76f, weapon = true },
            new Spec { path = "<Gamepad>/rightTrigger", label = "Bič", at = new Vector2(-210f, 420f), radius = 76f, weapon = true },
            new Spec { path = "<Gamepad>/leftShoulder", label = "Luk", at = new Vector2(-590f, 330f), radius = 70f, weapon = true },
            new Spec { path = "<Gamepad>/leftTrigger", label = "Štít", at = new Vector2(-640f, 140f), radius = 70f, weapon = true },
            new Spec { path = "<Gamepad>/buttonEast", label = "Úskok", at = new Vector2(-560f, 520f), radius = 62f },
            new Spec { path = "<Gamepad>/rightShoulder", label = "Obvaz", at = new Vector2(-370f, 560f), radius = 56f },
            new Spec { path = "<Gamepad>/dpad/up", label = "Oltář", at = new Vector2(-170f, 610f), radius = 56f },
            new Spec { path = "<Gamepad>/start", label = "II", at = new Vector2(-90f, -90f), radius = 50f, top = true },
            new Spec { path = "<Gamepad>/select", label = "Mapa", at = new Vector2(-220f, -90f), radius = 50f, top = true },
        };

        /// <summary>How far (canvas px) the thumb moves the stick to its full tilt.</summary>
        public const float StickRange = 120f;

        static TouchControls instance;
        Canvas canvas;
        GameObject root;
        PlayerController hero;
        float lookedForHero;

        public static bool Wanted => Application.isMobilePlatform || Forced;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Application.isMobilePlatform) return;   // (forced ones are made by Ensure)
            Ensure();
        }

        /// <summary>Makes the controls (once; they live across scenes).</summary>
        public static TouchControls Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("TouchControls");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<TouchControls>();
            return instance;
        }

        /// <summary>Are they on the screen now?</summary>
        public bool Showing => root != null && root.activeSelf;

        void Awake()
        {
            canvas = MenuKit.Canvas("TouchCanvas", 50, transform);
            canvas.overrideSorting = false;
            var rt = (RectTransform)canvas.transform;
            MenuKit.Fill(rt);
            root = MenuKit.Rect("Controls", rt).gameObject;
            MenuKit.Fill((RectTransform)root.transform);
            BuildStick((RectTransform)root.transform);
            foreach (var s in Buttons) BuildButton((RectTransform)root.transform, s);
            root.SetActive(false);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Update()
        {
            if (Time.unscaledTime >= lookedForHero)
            {
                lookedForHero = Time.unscaledTime + 0.5f;
                if (hero == null) hero = FindFirstObjectByType<PlayerController>();
                // (the event system belongs to a scene: a new scene without one and the glass would hear nothing)
                if (Wanted && EventSystem.current == null) MenuKit.EnsureEventSystem();
            }
            bool show = Wanted && hero != null && hero.isActiveAndEnabled && !InputBindings.GameplayBlocked;
            if (root.activeSelf != show) root.SetActive(show);
            // (under the open map only its own button and the pause stay: the stick and the actions would cover the
            // map, and a thumb on them would play blind - v0.205.6; a hidden control lets go of its button)
            bool playing = !Minimap.AnyOpen;
            if (play.Count > 0 && play[0].activeSelf != playing)
                foreach (var go in play) go.SetActive(playing);
        }

        /// <summary>The stick and the action buttons: what steps aside under the map (not the map's button, not pause).</summary>
        readonly System.Collections.Generic.List<GameObject> play = new System.Collections.Generic.List<GameObject>();

        /// <summary>For the tests: is the stick on the screen?</summary>
        public bool PlayShowing => Showing && play.Count > 0 && play[0].activeSelf;

        // ---- the pieces ---------------------------------------------------------------------------------------------

        void BuildStick(RectTransform parent)
        {
            // the zone: the left half, below the top fifth (the top is left free for the HUD's health and scarf)
            var zone = MenuKit.Rect("StickZone", parent);
            play.Add(zone.gameObject);
            zone.anchorMin = new Vector2(0f, 0f);
            zone.anchorMax = new Vector2(0.45f, 0.8f);
            zone.offsetMin = zone.offsetMax = Vector2.zero;
            var hit = zone.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);   // (catches the touch, not drawn)

            var baseRt = MenuKit.Rect("StickBase", zone);
            baseRt.anchorMin = baseRt.anchorMax = new Vector2(0f, 0f);
            baseRt.sizeDelta = Vector2.one * (StickRange * 2f + 40f);
            baseRt.anchoredPosition = new Vector2(300f, 260f);
            var baseImg = baseRt.gameObject.AddComponent<Image>();
            baseImg.sprite = TouchArt.Ring;
            baseImg.color = new Color(MenuKit.Paper.r, MenuKit.Paper.g, MenuKit.Paper.b, 0.35f);
            baseImg.raycastTarget = false;

            var knob = MenuKit.Rect("StickKnob", baseRt);
            knob.sizeDelta = Vector2.one * 120f;
            var knobImg = knob.gameObject.AddComponent<Image>();
            knobImg.sprite = TouchArt.Disc;
            knobImg.color = new Color(MenuKit.Ink.r, MenuKit.Ink.g, MenuKit.Ink.b, 0.55f);
            knobImg.raycastTarget = false;
            var ring = MenuKit.Rect("KnobRing", knob);
            MenuKit.Fill(ring);
            var ringImg = ring.gameObject.AddComponent<Image>();
            ringImg.sprite = TouchArt.Ring;
            ringImg.color = new Color(MenuKit.Paper.r, MenuKit.Paper.g, MenuKit.Paper.b, 0.6f);
            ringImg.raycastTarget = false;

            zone.gameObject.SetActive(false);   // (the path is set before the control is enabled)
            var stick = zone.gameObject.AddComponent<TouchStick>();
            stick.controlPath = "<Gamepad>/leftStick";
            stick.Setup(baseRt, knob, StickRange);
            zone.gameObject.SetActive(true);
        }

        void BuildButton(RectTransform parent, Spec s)
        {
            var rt = MenuKit.Rect("Button " + s.label, parent);
            rt.anchorMin = rt.anchorMax = s.top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rt.sizeDelta = Vector2.one * (s.radius * 2f);
            rt.anchoredPosition = s.at;
            if (!s.top) play.Add(rt.gameObject);
            var disc = rt.gameObject.AddComponent<Image>();
            disc.sprite = TouchArt.Disc;
            disc.color = new Color(MenuKit.Ink.r, MenuKit.Ink.g, MenuKit.Ink.b, 0.45f);
            // (the whole square takes the thumb: a disc's corners too - fingers are not precise)

            var ring = MenuKit.Rect("Ring", rt);
            MenuKit.Fill(ring);
            var ringImg = ring.gameObject.AddComponent<Image>();
            ringImg.sprite = TouchArt.Ring;
            var c = s.weapon ? MenuKit.Crimson : MenuKit.Paper;
            ringImg.color = new Color(c.r, c.g, c.b, s.weapon ? 0.85f : 0.55f);
            ringImg.raycastTarget = false;

            var label = MenuKit.Rect("Label", rt);
            MenuKit.Fill(label);
            var text = label.gameObject.AddComponent<Text>();
            text.font = MenuKit.Font;
            text.text = s.label;
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = Mathf.RoundToInt(Mathf.Clamp(s.radius * 0.42f, 22f, 40f));
            text.color = new Color(MenuKit.Paper.r, MenuKit.Paper.g, MenuKit.Paper.b, 0.85f);
            text.raycastTarget = false;

            rt.gameObject.SetActive(false);
            var press = rt.gameObject.AddComponent<TouchButton>();
            press.controlPath = s.path;
            press.Setup(disc, ringImg);
            rt.gameObject.SetActive(true);
        }
    }

    /// <summary>A floating stick: where the thumb comes down in its zone the base is set; the thumb's way from there,
    /// up to the range, is the stick's tilt (a pad's left stick).</summary>
    public sealed class TouchStick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [InputControl(layout = "Vector2")]
        [SerializeField] string path;
        protected override string controlPathInternal { get => path; set => path = value; }

        RectTransform zone, stickBase, knob;
        float range;
        Vector2 home;
        int pointer = int.MinValue;

        /// <summary>The tilt last sent (-1..1 each way).</summary>
        public Vector2 Tilt { get; private set; }

        public void Setup(RectTransform stickBase, RectTransform knob, float range)
        {
            zone = (RectTransform)transform;
            this.stickBase = stickBase;
            this.knob = knob;
            this.range = range;
            home = stickBase.anchoredPosition;
        }

        Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, e.position, e.pressEventCamera, out var p);
            return p - zone.rect.min;   // (from the zone's bottom-left, as the base's anchored position)
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) return;
            pointer = e.pointerId;
            stickBase.anchoredPosition = Local(e);
            Move(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == pointer) Move(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            Release();
        }

        void Move(PointerEventData e)
        {
            Vector2 d = Vector2.ClampMagnitude(Local(e) - stickBase.anchoredPosition, range);
            knob.anchoredPosition = d;
            Tilt = d / range;
            SendValueToControl(Tilt);
        }

        void Release()
        {
            pointer = int.MinValue;
            knob.anchoredPosition = Vector2.zero;
            stickBase.anchoredPosition = home;
            Tilt = Vector2.zero;
            SendValueToControl(Vector2.zero);
        }

        protected override void OnDisable()
        {
            // (hidden mid-press, by a menu: let go, or the hero kept running under the menu)
            if (pointer != int.MinValue && knob != null) Release();
            base.OnDisable();
        }
    }

    /// <summary>A button on the glass: pressed while a finger is on it (a pad's button), lit while held.</summary>
    public sealed class TouchButton : OnScreenControl, IPointerDownHandler, IPointerUpHandler
    {
        [InputControl(layout = "Button")]
        [SerializeField] string path;
        protected override string controlPathInternal { get => path; set => path = value; }

        Image disc, ring;
        Color discUp, ringUp;

        public bool Held { get; private set; }

        public void Setup(Image disc, Image ring)
        {
            this.disc = disc;
            this.ring = ring;
            discUp = disc.color;
            ringUp = ring.color;
        }

        public void OnPointerDown(PointerEventData e) => Set(true);
        public void OnPointerUp(PointerEventData e) => Set(false);

        void Set(bool down)
        {
            Held = down;
            SendValueToControl(down ? 1f : 0f);
            if (disc != null) disc.color = down ? new Color(discUp.r, discUp.g, discUp.b, Mathf.Min(1f, discUp.a + 0.3f)) : discUp;
            if (ring != null) ring.color = down ? new Color(ringUp.r, ringUp.g, ringUp.b, 1f) : ringUp;
        }

        protected override void OnDisable()
        {
            if (Held) Set(false);
            base.OnDisable();
        }
    }

    /// <summary>The controls' art, painted once in code: a soft ink disc and a thin brushed ring, both smooth at their
    /// edges at any size (no bare polygons, no boxes behind them).</summary>
    public static class TouchArt
    {
        const int Size = 256;
        static Sprite disc, ring;

        public static Sprite Disc => disc != null ? disc : disc = Make("TouchDisc", (r) => Mathf.Clamp01((0.98f - r) * Size * 0.5f) * Mathf.Lerp(1f, 0.75f, r * r));
        public static Sprite Ring => ring != null ? ring : ring = Make("TouchRing", (r) =>
        {
            float d = Mathf.Abs(r - 0.93f) * Size * 0.5f;   // px from the ring's middle line
            return Mathf.Clamp01(3.2f - d);                 // ~6 px wide, a pixel of soft edge each side
        });

        static Sprite Make(string name, System.Func<float, float> alphaAt)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[Size * Size];
            float h = (Size - 1) * 0.5f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float r = Mathf.Sqrt((x - h) * (x - h) + (y - h) * (y - h)) / h;
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(alphaAt(r))));
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
