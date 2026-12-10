using System.Collections.Generic;
using CrimsonVeil.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrimsonVeil.UI
{
    /// <summary>
    /// The title screen (the MainMenu scene), in the game's own look (v0.112, the user: "brutálně vylepši design
    /// menu... obdélníčky, kde bude vždycky náhled kapitoly"): the ruins under the crimson tree drift slowly behind,
    /// sunk in ink at the edges, crimson leaves fall; the title is painted over a stroke of the scarf; the choices
    /// stand on the left, the chosen one on a crimson stroke of a brush. Hrát opens the chapters - a card each, its
    /// picture, its name; Nastavení the settings; Konec leaves. Space, Enter or the gamepad's A confirm, Esc goes back.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        /// <summary>The first chapter's scene, and the menu's own (both in the build's scene list).</summary>
        public const string GameScene = "Prototype_Ruins", MenuScene = "MainMenu", TestRoomScene = "TestRoom", PlagueRoomScene = "PlagueRoom", JesterRoomScene = "JesterRoom", ExecutionerRoomScene = "ExecutionerRoom", EntRoomScene = "EntRoom", ButcherRoomScene = "ButcherRoom", ReaperRoomScene = "ReaperRoom";

        /// <summary>A chapter on the chapter screen.</summary>
        public struct Chapter
        {
            public string scene, number, title, line;
        }

        /// <summary>The chapters, in order: the test room first (every weapon, a place to try things), then the story's.</summary>
        public static readonly Chapter[] Chapters =
        {
            new Chapter { scene = TestRoomScene, number = "ZKUŠEBNA", title = "Zkušební místnost", line = "Zbraně, hrany, kruhy pro bič a řezník" },
            // (v0.145: the Butcher's own room, the user: "kde je testovací místnost pro řezníka" - he was only in the test room's arena)
            new Chapter { scene = ButcherRoomScene, number = "ZKUŠEBNA", title = "Řezník", line = "Hák, sekáček a maso na hácích" },
            // (v0.120: the Plague Doctor's own room, the user: "postav ho ve vlastní testovací místnosti")
            new Chapter { scene = PlagueRoomScene, number = "ZKUŠEBNA", title = "Morový doktor", line = "Hala, mlha a druhý boss" },
            // (v0.122: the Jester's own room)
            new Chapter { scene = JesterRoomScene, number = "ZKUŠEBNA", title = "Šašek", line = "Nože, salta a dvojníci" },
            // (v0.138: the Executioner's own room)
            new Chapter { scene = ExecutionerRoomScene, number = "ZKUŠEBNA", title = "Popravčí", line = "Rozsudek, sekera a hněv" },
            // (v0.141: the Ent's own room)
            new Chapter { scene = EntRoomScene, number = "ZKUŠEBNA", title = "Ent", line = "Kořeny, větve a oběšenci" },
            // (v0.148: the Reaper's own room)
            new Chapter { scene = ReaperRoomScene, number = "ZKUŠEBNA", title = "Smrtka", line = "Kosa, duše a přesýpací hodiny" },
            new Chapter { scene = GameScene, number = "KAPITOLA 1", title = "Ruiny pod rudým stromem", line = "Hradby, propast a mnich se štítem" },
        };

        /// <summary>Pokračovat: the saved game (only when there is one).</summary>
        public Button Continue { get; private set; }
        public Button Play { get; private set; }
        public Button Settings { get; private set; }
        public Button Exit { get; private set; }
        public SettingsPanel SettingsPanel { get; private set; }
        /// <summary>The chapter cards (in the order of <see cref="Chapters"/>).</summary>
        public readonly List<Button> ChapterCards = new List<Button>();
        /// <summary>The chapter screen's gallery (v0.139).</summary>
        public ChapterGallery Gallery { get; private set; }
        /// <summary>Zpět on the chapter screen (only when played with fingers).</summary>
        public Button ChaptersBack { get; private set; }
        public bool ChaptersOpen => chapters != null && chapters.gameObject.activeSelf;

        RectTransform front, chapters, backdrop, frontBand;
        readonly Dictionary<string, Text> cardLines = new Dictionary<string, Text>();
        string confirmScene;
        float confirmUntil = -1f;
        /// <summary>The card's line while it asks whether to start over (a save would be lost).</summary>
        public const string StartOverQuestion = "Potvrď znovu: začne se od začátku a uložená hra se smaže";
        readonly List<RectTransform> petals = new List<RectTransform>();
        readonly List<Vector3> petalMotion = new List<Vector3>();
        float time;

        void Start()
        {
            CrimsonVeil.Core.GameClock.Reset();
            InputBindings.GameplayBlocked = false;
            _ = InputBindings.Asset;
            Build();
        }

        void Build()
        {
            var canvas = MenuKit.Canvas("Menu", 100, transform);
            var root = MenuKit.Panel("Backdrop", canvas.transform, new Color(0.04f, 0.04f, 0.05f, 1f));

            // the ruins behind, darkened, drifting slowly; the edges sunk in ink
            var pic = Resources.Load<Texture2D>("Chapters/TitleBackdrop");
            if (pic != null)
            {
                backdrop = MenuKit.Rect("Ruins", root);
                MenuKit.Fill(backdrop);
                backdrop.offsetMin = new Vector2(-60f, -40f); backdrop.offsetMax = new Vector2(60f, 40f);
                var raw = backdrop.gameObject.AddComponent<RawImage>();
                raw.texture = pic;
                raw.color = new Color(0.62f, 0.6f, 0.6f, 1f);
                raw.raycastTarget = false;
            }
            var vig = MenuKit.Fill(MenuKit.Rect("Vignette", root)).gameObject.AddComponent<RawImage>();
            vig.texture = MenuKit.Vignette;
            vig.raycastTarget = false;
            // a darker band on the left, under the choices
            var band = MenuKit.Rect("Band", root);
            band.anchorMin = new Vector2(0f, 0f); band.anchorMax = new Vector2(0.6f, 1f);
            band.offsetMin = band.offsetMax = Vector2.zero;
            var bandImg = band.gameObject.AddComponent<RawImage>();
            bandImg.texture = MenuKit.LeftShade;
            bandImg.raycastTarget = false;
            frontBand = band;
            MakePetals(root);

            front = MenuKit.Fill(MenuKit.Rect("Front", root));
            Title(front, new Vector2(150f, -170f));

            var column = MenuKit.Column("Choices", front, 14f, TextAnchor.UpperLeft);
            column.anchorMin = column.anchorMax = new Vector2(0f, 0.5f);
            column.pivot = new Vector2(0f, 0.5f);
            column.anchoredPosition = new Vector2(130f, -90f);
            column.sizeDelta = new Vector2(520f, 390f);   // (room for Pokračovat)
            // (v0.114.13) a saved game: Pokračovat first, chosen at once
            if (CrimsonVeil.World.SaveGame.Exists) Continue = Choice(column, "Pokračovat", ContinueGame);
            Play = Choice(column, "Hrát", OpenChapters);
            Settings = Choice(column, "Nastavení", OpenSettings);
            Exit = Choice(column, "Konec", MenuKit.Quit);

            Hint(front, MenuKit.Touch ? "Klepni na volbu" : "Mezerník / Enter · potvrdit      Esc · zpět      W S · výběr");
            Version(front);

            BuildChapters(root);
            SettingsPanel = SettingsPanel.Create(canvas.transform, CloseSettings);
            MenuKit.Select(Continue != null ? Continue : Play);
        }

        /// <summary>"CRIMSON VEIL", painted over a crimson stroke of the scarf.</summary>
        static void Title(RectTransform parent, Vector2 at)
        {
            var stroke = MenuKit.Rect("Stroke", parent);
            stroke.anchorMin = stroke.anchorMax = new Vector2(0f, 1f);
            stroke.pivot = new Vector2(0f, 0.5f);
            stroke.anchoredPosition = at + new Vector2(-40f, -62f);
            stroke.sizeDelta = new Vector2(760f, 70f);
            stroke.localRotation = Quaternion.Euler(0f, 0f, 1.5f);
            var si = stroke.gameObject.AddComponent<Image>();
            si.sprite = MenuKit.BrushSprite;
            si.color = MenuKit.Crimson;
            si.raycastTarget = false;
            var title = MenuKit.Label(parent, "C R I M S O N    V E I L", 84, MenuKit.Paper, TextAnchor.MiddleLeft, "Title");
            title.fontStyle = FontStyle.Bold;
            var t = title.rectTransform;
            t.anchorMin = t.anchorMax = new Vector2(0f, 1f);
            t.pivot = new Vector2(0f, 0.5f);
            t.anchoredPosition = at;
            t.sizeDelta = new Vector2(1200f, 110f);
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(4f, -4f);
        }

        /// <summary>A choice on the left: its word, on a brush stroke that turns crimson when chosen.</summary>
        static Button Choice(RectTransform column, string label, System.Action onClick)
        {
            var b = MenuKit.Button(column, label, onClick, 440f, 74f, 40);
            var text = b.GetComponentInChildren<Text>();
            text.alignment = TextAnchor.MiddleLeft;
            text.rectTransform.offsetMin = new Vector2(46f, 0f);
            var c = b.colors;
            c.normalColor = new Color(0f, 0f, 0f, 0f);   // (at rest only the word: the stroke comes with the choice)
            b.colors = c;
            return b;
        }

        static void Hint(RectTransform parent, string text)
        {
            var hint = MenuKit.Label(parent, text, 22, MenuKit.Dim);
            var h = hint.rectTransform;
            h.anchorMin = h.anchorMax = new Vector2(0.5f, 0f);
            h.anchoredPosition = new Vector2(0f, 44f);
        }

        /// <summary>(v0.246.0) The game's version in the bottom right corner ("v0.246.0"), level with the hint (far
        /// enough in from the corner for a phone's rounded one).</summary>
        public static Text Version(RectTransform parent)
        {
            var label = MenuKit.Label(parent, CrimsonVeil.Core.GameVersion.Label, 22, MenuKit.Dim, TextAnchor.MiddleRight, "Version");
            var v = label.rectTransform;
            v.anchorMin = v.anchorMax = new Vector2(1f, 0f);
            v.pivot = new Vector2(1f, 0.5f);
            v.anchoredPosition = new Vector2(-96f, 44f);
            v.sizeDelta = new Vector2(300f, 30f);
            return label;
        }

        /// <summary>The chapter screen: a card each - its picture, a crimson rule, its number, name and a line on it.</summary>
        void BuildChapters(RectTransform root)
        {
            chapters = MenuKit.Fill(MenuKit.Rect("Chapters", root));
            var heading = MenuKit.Label(chapters, "VYBER KAPITOLU", 54, MenuKit.Paper);
            heading.fontStyle = FontStyle.Bold;
            var hr = heading.rectTransform;
            hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -150f);
            var rule = MenuKit.Rect("Rule", chapters);
            rule.anchorMin = rule.anchorMax = new Vector2(0.5f, 1f);
            rule.anchoredPosition = new Vector2(0f, -205f);
            rule.sizeDelta = new Vector2(460f, 26f);
            var ri = rule.gameObject.AddComponent<Image>();
            ri.sprite = MenuKit.BrushSprite; ri.color = MenuKit.Crimson; ri.raycastTarget = false;

            // (v0.139, the user: "mezi kapitolami se to bude trochu přetáčet jako v galerii ... jich bude víc, než se vejde
            // na obrazovku") a gallery: the chosen card in the middle, the row gliding to it, the others smaller, fading
            // and turned a little away to either side; dots under it say where you are
            var row = MenuKit.Rect("Cards", chapters);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = new Vector2(0f, -10f);
            row.sizeDelta = new Vector2(1920f, 480f);
            foreach (var ch in Chapters) ChapterCards.Add(Card(row, ch));
            Gallery = row.gameObject.AddComponent<ChapterGallery>();
            Gallery.Build(ChapterCards, chapters);
            if (MenuKit.Touch)
            {
                // (v0.205.3, the phone: "nejde ovládat menu") a finger has no Esc: Zpět in the corner
                ChaptersBack = MenuKit.Button(chapters, "‹  Zpět", CloseChapters, 240f, 72f, 34);
                var br = (RectTransform)ChaptersBack.transform;
                br.anchorMin = br.anchorMax = br.pivot = new Vector2(0f, 1f);
                br.anchoredPosition = new Vector2(60f, -60f);
                ChaptersBack.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            Hint(chapters, MenuKit.Touch ? "Klepni na kartu uprostřed · hrát      Táhni do strany · další kapitoly"
                                         : "Mezerník / Enter · hrát      Esc · zpět      A D · výběr");
            chapters.gameObject.SetActive(false);
        }

        Button Card(RectTransform row, Chapter ch)
        {
            // (v0.139: one size for any number of cards - the gallery shows as many as fit, the rest beyond the edges)
            float w = ChapterGallery.CardWidth, hgt = ChapterGallery.CardHeight;
            var rt = MenuKit.Rect("Card " + ch.scene, row);
            rt.sizeDelta = new Vector2(w, hgt);
            // the frame: ink at rest, crimson chosen
            var frame = rt.gameObject.AddComponent<Image>();
            frame.color = Color.white;
            var b = rt.gameObject.AddComponent<Button>();
            var c = b.colors;
            c.normalColor = new Color(0.1f, 0.1f, 0.11f, 1f);
            c.highlightedColor = MenuKit.Crimson; c.selectedColor = MenuKit.Crimson;
            c.pressedColor = new Color(0.45f, 0.03f, 0.05f, 1f);
            c.fadeDuration = 0.08f;
            b.colors = c;
            b.targetGraphic = frame;
            string scene = ch.scene;
            // (a tap on a card beside the middle brings it to the middle; only the middle one starts)
            b.onClick.AddListener(() => { if (Gallery != null && Gallery.TapAside(b)) return; StartChapter(scene); });
            rt.gameObject.AddComponent<CardTap>();
            var nav = new Navigation { mode = Navigation.Mode.Horizontal };
            b.navigation = nav;

            // the picture, inset in the frame
            var picRt = MenuKit.Rect("Picture", rt);
            picRt.anchorMin = new Vector2(0f, 0f); picRt.anchorMax = new Vector2(1f, 1f);
            picRt.offsetMin = new Vector2(8f, 8f); picRt.offsetMax = new Vector2(-8f, -8f);
            var raw = picRt.gameObject.AddComponent<RawImage>();
            raw.texture = Resources.Load<Texture2D>("Chapters/" + ch.scene);
            raw.color = raw.texture != null ? Color.white : new Color(0.15f, 0.15f, 0.16f, 1f);
            raw.raycastTarget = false;
            // ink rising from the bottom, under the words
            var shade = MenuKit.Rect("Shade", picRt);
            shade.anchorMin = new Vector2(0f, 0f); shade.anchorMax = new Vector2(1f, 0.48f);
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            var si = shade.gameObject.AddComponent<Image>();
            si.color = new Color(0.02f, 0.02f, 0.025f, 0.82f); si.raycastTarget = false;
            var number = MenuKit.Label(picRt, ch.number, 22, new Color(0.9f, 0.18f, 0.18f, 1f), TextAnchor.MiddleLeft, "Number");
            Place(number.rectTransform, new Vector2(28f, 150f), new Vector2(w - 60f, 30f));
            var title = MenuKit.Label(picRt, ch.title, 38, MenuKit.Paper, TextAnchor.MiddleLeft, "Name");
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, new Vector2(28f, 106f), new Vector2(w - 60f, 48f));
            var line = MenuKit.Label(picRt, ch.line, 22, MenuKit.Dim, TextAnchor.MiddleLeft, "Line");
            cardLines[ch.scene] = line;
            Place(line.rectTransform, new Vector2(28f, 62f), new Vector2(w - 60f, 30f));
            return b;
        }

        static void Place(RectTransform r, Vector2 bottomLeft, Vector2 size)
        {
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = Vector2.zero;
            r.anchoredPosition = bottomLeft;
            r.sizeDelta = size;
        }

        /// <summary>Crimson leaves drifting down over the ruins, as from the tree.</summary>
        void MakePetals(RectTransform root)
        {
            var rng = new System.Random(3);
            for (int i = 0; i < 26; i++)
            {
                var p = MenuKit.Rect("Leaf", root);
                p.anchorMin = p.anchorMax = new Vector2(0f, 0f);
                float s = 8f + 14f * (float)rng.NextDouble();
                p.sizeDelta = new Vector2(s * 1.6f, s);
                p.anchoredPosition = new Vector2((float)rng.NextDouble() * 1920f, (float)rng.NextDouble() * 1080f);
                var img = p.gameObject.AddComponent<Image>();
                img.sprite = MenuKit.SoftSprite;
                img.color = new Color(0.75f, 0.04f, 0.06f, 0.35f + 0.5f * (float)rng.NextDouble());
                img.raycastTarget = false;
                petals.Add(p);
                petalMotion.Add(new Vector3(-20f - 40f * (float)rng.NextDouble(), -40f - 70f * (float)rng.NextDouble(), (float)rng.NextDouble() * 6.28f));
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            time += dt;
            if (backdrop != null)
            {
                // the ruins drift: a slow sway and breath
                backdrop.anchoredPosition = new Vector2(Mathf.Sin(time * 0.05f) * 40f, Mathf.Sin(time * 0.07f) * 14f);
                backdrop.localScale = Vector3.one * (1.03f + 0.02f * Mathf.Sin(time * 0.04f));
            }
            for (int i = 0; i < petals.Count; i++)
            {
                var p = petals[i]; var m = petalMotion[i];
                var pos = p.anchoredPosition + new Vector2(m.x + Mathf.Sin(time * 1.3f + m.z) * 30f, m.y) * dt;
                if (pos.y < -30f) pos = new Vector2(pos.x + 300f, 1110f);
                if (pos.x < -30f) pos.x += 1980f;
                p.anchoredPosition = pos;
                p.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 2f + m.z) * 40f);
            }
            if (ChaptersOpen && SettingsPanel.MenuEscPressed()) CloseChapters();
            // the question on a card lapses after a while
            if (confirmScene != null && time > confirmUntil) { RestoreCardLine(confirmScene); confirmScene = null; }
        }

        /// <summary>Hrát: the chapters.</summary>
        public void OpenChapters()
        {
            front.gameObject.SetActive(false);
            frontBand.gameObject.SetActive(false);   // (the cards stand in the middle: no shade on the left)
            chapters.gameObject.SetActive(true);
            // (the story's latest chapter chosen first; the test room beside it)
            MenuKit.Select(ChapterCards[ChapterCards.Count - 1]);
            Gallery.SnapToChosen();   // (opened on the chosen card, not gliding in from the first)
        }

        public void CloseChapters()
        {
            chapters.gameObject.SetActive(false);
            frontBand.gameObject.SetActive(true);
            front.gameObject.SetActive(true);
            MenuKit.Select(Play);
        }

        /// <summary>A new game in the first chapter (kept for the tests and the old Hrát).</summary>
        public void StartGame() => StartChapter(GameScene);

        /// <summary>Pokračovat: the saved game, at the checkpoint where he last rested.</summary>
        public void ContinueGame()
        {
            CrimsonVeil.Core.GameClock.Reset();
            InputBindings.GameplayBlocked = false;
            if (!CrimsonVeil.World.SaveGame.Continue()) OpenChapters();
        }

        void RestoreCardLine(string scene)
        {
            foreach (var ch in Chapters)
                if (ch.scene == scene && cardLines.TryGetValue(scene, out var t)) t.text = ch.line;
        }

        /// <summary>
        /// A new game in <paramref name="scene"/>: nothing carried over from an earlier run (v0.111). A story chapter
        /// with a saved game asks first - the card says the save will be lost - and starts on the second press
        /// within a few seconds, deleting the save (v0.114.13). The test room keeps nothing and asks nothing.
        /// </summary>
        public void StartChapter(string scene)
        {
            if (CrimsonVeil.Combat.HeroProgress.ChapterOf(scene) > 0 && CrimsonVeil.World.SaveGame.Exists)
            {
                if (confirmScene != scene || time > confirmUntil)
                {
                    if (confirmScene != null) RestoreCardLine(confirmScene);
                    confirmScene = scene; confirmUntil = time + 4f;
                    if (cardLines.TryGetValue(scene, out var t)) t.text = StartOverQuestion;
                    return;
                }
                confirmScene = null;
                CrimsonVeil.World.SaveGame.Delete();
            }
            CrimsonVeil.Core.GameClock.Reset();
            InputBindings.GameplayBlocked = false;
            CrimsonVeil.Combat.HeroProgress.Reset();
            SceneManager.LoadScene(scene);
        }

        public void OpenSettings()
        {
            front.gameObject.SetActive(false);
            SettingsPanel.Open();
        }

        void CloseSettings()
        {
            front.gameObject.SetActive(true);
            MenuKit.Select(Settings);
        }
    }

    /// <summary>
    /// The chapter cards as a gallery (v0.139): the chosen card stands in the middle, full size; the row glides to it
    /// whenever another is chosen (A/D, the arrows, the stick); the cards beside it are smaller, fainter and turned a
    /// little away, as on a turning drum, and those further than <see cref="Visible"/> places are gone. Dots under it say
    /// which of how many is chosen; arrows at the edges say there are more beyond.
    /// </summary>
    public sealed class ChapterGallery : MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
    {
        /// <summary>How far a finger draws the row (in the 1920 x 1080 canvas) to bring the next card to the middle.</summary>
        public const float SwipeStep = 180f;
        float drawn;
        public const float CardWidth = 520f, CardHeight = 400f, Step = 470f, Glide = 0.18f, Visible = 2.4f, Turn = 28f;
        readonly List<RectTransform> cards = new List<RectTransform>();
        readonly List<CanvasGroup> groups = new List<CanvasGroup>();
        readonly List<Image> shades = new List<Image>();
        readonly List<Image> dots = new List<Image>();
        RectTransform arrowL, arrowR;
        float scroll, velocity;

        /// <summary>Where the row stands now, in cards (0: the first card in the middle).</summary>
        public float Scroll => scroll;
        /// <summary>The chosen card's place in the row (-1 when none of them is chosen).</summary>
        public int Chosen { get; private set; }

        public void Build(List<Button> buttons, RectTransform screen)
        {
            foreach (var b in buttons)
            {
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                cards.Add(rt);
                groups.Add(b.gameObject.AddComponent<CanvasGroup>());
                // the cards beside the chosen one darkened (not see-through: the frame behind the picture would show)
                var dim = MenuKit.Rect("Dim", rt);
                dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; dim.offsetMin = dim.offsetMax = Vector2.zero;
                var di = dim.gameObject.AddComponent<Image>();
                di.color = new Color(0f, 0f, 0f, 0f); di.raycastTarget = false;
                shades.Add(di);
            }
            var pips = MenuKit.Rect("Dots", screen);
            pips.anchorMin = pips.anchorMax = new Vector2(0.5f, 0.5f);
            pips.anchoredPosition = new Vector2(0f, -270f);
            for (int i = 0; i < buttons.Count; i++)
            {
                var d = MenuKit.Rect("Dot", pips);
                d.sizeDelta = new Vector2(14f, 14f);
                d.anchoredPosition = new Vector2((i - (buttons.Count - 1) * 0.5f) * 30f, 0f);
                var img = d.gameObject.AddComponent<Image>();
                img.sprite = MenuKit.SoftSprite; img.raycastTarget = false;
                dots.Add(img);
            }
            float half = (buttons.Count - 1) * 0.5f * 30f + 46f;
            arrowL = Arrow(screen, "‹", -half); arrowR = Arrow(screen, "›", half);
            Chosen = buttons.Count - 1;
            SnapToChosen();
            // (the row takes a finger drawn across it, between and beside the cards too)
            var catcher = gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f);
        }

        /// <summary>The next card (+1, to the right) or the one before (-1) brought to the middle.</summary>
        public void Move(int dir)
        {
            FindChosen();
            int i = Mathf.Clamp(Chosen + dir, 0, cards.Count - 1);
            if (i != Chosen) MenuKit.Select(cards[i].GetComponent<Button>());
        }

        /// <summary>A card's click that was a tap on it while it stood beside the middle: it is brought to the middle
        /// (true), and not started. Enter and the pad's A always start the chosen one.</summary>
        public bool TapAside(Button card)
        {
            var tap = card.GetComponent<CardTap>();
            if (tap == null || !tap.JustTapped) return false;
            if (!tap.WasAside) return false;
            MenuKit.Select(card);
            return true;
        }

        /// <summary>Whether the card at <paramref name="card"/> stands in the middle now.</summary>
        public bool InTheMiddle(Transform card)
        {
            int i = cards.IndexOf((RectTransform)card);
            return i >= 0 && Mathf.Abs(i - scroll) < 0.5f;
        }

        bool stepped;

        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e) { drawn = 0f; stepped = false; }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            drawn += e.delta.x / scale;
            // (drawn left, the cards from the right come to the middle)
            while (drawn <= -SwipeStep) { drawn += SwipeStep; Move(+1); stepped = true; }
            while (drawn >= SwipeStep) { drawn -= SwipeStep; Move(-1); stepped = true; }
        }

        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            // (a short flick still turns one card)
            if (!stepped && drawn <= -SwipeStep * 0.35f) Move(+1);
            else if (!stepped && drawn >= SwipeStep * 0.35f) Move(-1);
            drawn = 0f;
        }

        /// <summary>An arrow beside the dots: more cards that way.</summary>
        static RectTransform Arrow(RectTransform screen, string glyph, float x)
        {
            var t = MenuKit.Label(screen, glyph, 56, MenuKit.Crimson, TextAnchor.MiddleCenter, x < 0f ? "MoreLeft" : "MoreRight");
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x, -274f);
            r.sizeDelta = new Vector2(50f, 70f);
            t.raycastTarget = false;
            return r;
        }

        /// <summary>The row put at once on the chosen card.</summary>
        public void SnapToChosen()
        {
            FindChosen();
            scroll = Mathf.Max(0, Chosen);
            velocity = 0f;
            Layout();
        }

        void FindChosen()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var sel = es != null ? es.currentSelectedGameObject : null;
            for (int i = 0; i < cards.Count; i++) if (sel == cards[i].gameObject) { Chosen = i; return; }
        }

        void Update()
        {
            FindChosen();
            scroll = Mathf.SmoothDamp(scroll, Chosen, ref velocity, Glide, Mathf.Infinity, Time.unscaledDeltaTime);
            Layout();
        }

        void Layout()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                float d = i - scroll, a = Mathf.Abs(d);
                // beside the middle the cards draw closer together, smaller and turned away, as round a drum
                float x = Mathf.Sign(d) * (Mathf.Min(a, 1f) * Step + Mathf.Max(0f, a - 1f) * Step * 0.72f);
                float scale = 1f - 0.18f * Mathf.Min(a, 2f);
                cards[i].anchoredPosition = new Vector2(x, 0f);
                cards[i].localScale = new Vector3(scale, scale, 1f);
                cards[i].localRotation = Quaternion.Euler(0f, Mathf.Clamp(d, -1.5f, 1.5f) * Turn, 0f);
                var g = groups[i];
                g.alpha = a < 1.6f ? 1f : Mathf.Clamp01(1f - (a - 1.6f) / (Visible - 1.6f));   // (only the furthest fade out)
                g.interactable = g.blocksRaycasts = a < Visible;
                shades[i].color = new Color(0f, 0f, 0f, 0.55f * Mathf.Clamp01(a / 1.5f));
            }
            // (drawn far first, the middle last)
            var order = new List<int>();
            for (int i = 0; i < cards.Count; i++) order.Add(i);
            order.Sort((p, q) => Mathf.Abs(q - scroll).CompareTo(Mathf.Abs(p - scroll)));
            for (int k = 0; k < order.Count; k++) cards[order[k]].SetSiblingIndex(k);
            for (int i = 0; i < dots.Count; i++)
            {
                bool on = i == Chosen;
                dots[i].color = on ? MenuKit.Crimson : new Color(0.85f, 0.82f, 0.78f, 0.45f);
                dots[i].rectTransform.localScale = Vector3.one * (on ? 1.35f : 1f);
            }
            if (arrowL != null)
            {
                arrowL.gameObject.SetActive(Chosen > 0);
                arrowR.gameObject.SetActive(Chosen < cards.Count - 1);
            }
        }
    }

    /// <summary>A chapter card's tap (v0.205.3): whether it stood beside the middle as the finger came down (the
    /// card is chosen as it is touched, so by the click it is already gliding in), and whether the click now is a
    /// finger's or the mouse's (lifted this very frame) - not Enter's.</summary>
    public sealed class CardTap : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        public bool WasAside { get; private set; }
        int upFrame = -10;
        public bool JustTapped => Time.frameCount == upFrame;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e)
        {
            var g = GetComponentInParent<ChapterGallery>();
            WasAside = g != null && !g.InTheMiddle(transform);
        }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => upFrame = Time.frameCount;
    }
}
