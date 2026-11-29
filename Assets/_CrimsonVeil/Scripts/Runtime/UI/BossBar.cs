using CrimsonVeil.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace CrimsonVeil.UI
{
    /// <summary>
    /// The boss's life (v0.118, the Butcher): at the top in the middle his name in spaced pale capitals and under it a
    /// single long brush stroke of crimson - his life - over a faint dark track; what he just lost glows on as embers
    /// and burns away (as the hero's leaves do), what he wins back feeding swells it again. Two small hooks hang from
    /// the track where his rage (a half) and his frenzy (a fifth) begin. No box, no backing: drawn over the soft stroke
    /// of <see cref="LeafAtlas"/> like the rest of the HUD. Shown only while he fights the hero, fading in and out.
    /// </summary>
    public sealed class BossBar : MonoBehaviour
    {
        public const float Width = 760f;
        public BossStroke Stroke { get; private set; }
        public Text Title { get; private set; }
        CanvasGroup group;
        float shown, trailing = -1f, trailHold, lastLife = -1f;

        /// <summary>Is it shown now (0..1).</summary>
        public float Shown => shown;

        public static BossBar Create(Transform hud)
        {
            var go = new GameObject("BossBar", typeof(RectTransform));
            go.transform.SetParent(hud, false);
            go.AddComponent<Canvas>();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -26f);
            rt.sizeDelta = new Vector2(Width + 80f, 90f);
            var bar = go.AddComponent<BossBar>();
            bar.group = go.AddComponent<CanvasGroup>();
            bar.group.alpha = 0f;
            bar.group.blocksRaycasts = false;

            var title = new GameObject("Name", typeof(RectTransform));
            title.transform.SetParent(go.transform, false);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f); trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = Vector2.zero; trt.sizeDelta = new Vector2(0f, 34f);
            var t = title.AddComponent<Text>();
            t.font = MenuKit.Font;
            t.fontSize = 22;
            t.alignment = TextAnchor.MiddleCenter;
            // ink letters with a pale rim: read on black rock and on pale mist alike (as the life twig's bark)
            t.color = new Color(0.07f, 0.06f, 0.06f, 0.95f);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            var rim = title.AddComponent<Outline>();
            rim.effectColor = new Color(0.9f, 0.87f, 0.83f, 0.55f);
            rim.effectDistance = new Vector2(1.2f, -1.2f);
            bar.Title = t;

            var stroke = new GameObject("Life", typeof(RectTransform));
            stroke.transform.SetParent(go.transform, false);
            var srt = (RectTransform)stroke.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f); srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0f, -52f); srt.sizeDelta = new Vector2(Width, 40f);
            bar.Stroke = stroke.AddComponent<BossStroke>();
            bar.Stroke.raycastTarget = false;
            return bar;
        }

        /// <summary>A name spelled out in spaced capitals ("ŘEZNÍK" -> "Ř E Z N Í K").</summary>
        public static string Spaced(string name) => string.Join(" ", name.ToUpperInvariant().ToCharArray());

        IBoss boss;
        float lookFor;

        /// <summary>The boss it shows (any creature that is an <see cref="IBoss"/>, looked for twice a second).</summary>
        public IBoss Boss => boss;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            lookFor -= dt;
            if ((boss == null || (boss as Object) == null || boss.IsDead) && lookFor <= 0f)
            {
                lookFor = 0.5f;
                boss = null;
                foreach (var c in FindObjectsByType<CreatureBase>(FindObjectsSortMode.None))
                    if (c is IBoss b0 && !b0.IsDead && b0.BossName != null) { boss = b0; trailing = -1f; break; }   // (a shadow of a boss has no name: not him)
            }
            var b = boss != null && (boss as Object) != null ? boss : null;
            bool fighting = b != null && !b.IsDead && b.EngagedWithHero;
            shown = Mathf.MoveTowards(shown, fighting ? 1f : 0f, dt * (fighting ? 2.5f : 1.2f));
            if (group != null) group.alpha = shown;
            if (b == null || Stroke == null) return;
            if (Title != null) { string name = Spaced(b.BossName); if (Title.text != name) Title.text = name; }
            float life = b.Health.Fraction;
            if (trailing < 0f) trailing = lastLife = life;
            if (life < lastLife) trailHold = 0.5f;
            lastLife = life;
            trailHold -= dt;
            if (trailing < life) trailing = life;
            else if (trailHold <= 0f) trailing = Mathf.MoveTowards(trailing, life, dt * 0.35f);
            Stroke.life = life;
            Stroke.trailing = trailing;
            Stroke.phase = b.Phase;
            Stroke.marks = b.PhaseMarks;
        }
    }

    /// <summary>The boss's life as a crimson brush stroke (see <see cref="BossBar"/>).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BossStroke : MaskableGraphic
    {
        [Range(0f, 1f)] public float life = 1f, trailing = 1f;
        public int phase = 1;
        /// <summary>Where the phases begin (shares of his life): a hook hangs from the track at each.</summary>
        public float[] marks = { Butcher.RageAt, Butcher.FrenzyAt };
        public float thickness = 9f;
        float time, drawnAt = -1f, dLife = -1f, dTrail = -1f;
        int dPhase;

        static readonly Color Track = new Color(0f, 0f, 0f, 0.5f);
        static readonly Color Ash = new Color(0.5f, 0.47f, 0.45f, 0.55f);
        static readonly Color Ember = new Color(1f, 0.55f, 0.42f, 0.75f);
        static readonly Color Deep = new Color(0.42f, 0.01f, 0.04f, 0.95f);
        static readonly Color Bright = new Color(0.86f, 0.05f, 0.08f, 0.95f);
        const float Spread = LeafAtlas.StrokeSpread;
        static Vector4 Top => new Vector4(LeafAtlas.StrokeCell.center.x, LeafAtlas.StrokeCell.yMax);
        static Vector4 Bottom => new Vector4(LeafAtlas.StrokeCell.center.x, LeafAtlas.StrokeCell.yMin);

        public override Texture mainTexture => LeafAtlas.Texture;

        void Update()
        {
            time += Time.unscaledDeltaTime;
            if (life != dLife || trailing != dTrail || phase != dPhase || time - drawnAt > 1f / 20f) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            drawnAt = time; dLife = life; dTrail = trailing; dPhase = phase;
            vh.Clear();
            var r = rectTransform.rect;
            float x0 = r.xMin + 10f, x1 = r.xMax - 10f, y = r.center.y;
            // the whole length, faint, its ends drawn to points
            Stroke(vh, x0, x1, y, 0f, 1f, 5f, Track, Track, false);
            Stroke(vh, x0, x1, y, 0f, 1f, 1.6f, Ash, Ash, false);
            // the hooks where his rage and his frenzy begin
            if (marks != null)
                for (int i = 0; i < marks.Length; i++) Hook(vh, Mathf.Lerp(x0, x1, marks[i]), y, phase >= i + 2);
            // what he just lost, glowing on
            if (trailing > life + 1e-3f) Stroke(vh, x0, x1, y, life, trailing, thickness * 0.8f, Ember, Ember, true);
            // his life: deep at its start, brightening to its living end
            if (life > 1e-3f) Stroke(vh, x0, x1, y, 0f, life, thickness, Deep, Bright, true);
        }

        /// <summary>
        /// A brush stroke from <paramref name="u0"/> to <paramref name="u1"/> of the length: swelling from a point at its
        /// start, a little uneven along (a brush, not a ruler), drawn to a point at its end.
        /// </summary>
        void Stroke(VertexHelper vh, float x0, float x1, float y, float u0, float u1, float thick, Color from, Color to, bool live)
        {
            if (u1 - u0 < 1e-4f) return;
            int n = Mathf.Max(3, Mathf.CeilToInt(60 * (u1 - u0)) + 2);
            int start = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                float u = Mathf.Lerp(u0, u1, f);
                float x = Mathf.Lerp(x0, x1, u);
                float head = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.035f));
                float tail = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u1 - u) / (live ? 0.03f : 0.035f)));
                float brush = 1f + 0.12f * Mathf.Sin(u * 37f + 1.3f) + 0.06f * Mathf.Sin(u * 91f);
                if (live) brush += 0.05f * Mathf.Sin(u * 20f - time * 3f);
                float hw = thick * 0.5f * Mathf.Max(0.12f, head * tail) * brush * Spread;
                float cy = y + (live ? 0.8f * Mathf.Sin(u * 13f - time * 1.6f) : 0f);
                var c = Color.Lerp(from, to, f);
                vh.AddVert(new Vector3(x, cy + hw), c, Top);
                vh.AddVert(new Vector3(x, cy - hw), c, Bottom);
                if (i > 0)
                {
                    int a = start + (i - 1) * 2, b = start + i * 2;
                    vh.AddTriangle(a, b, a + 1); vh.AddTriangle(a + 1, b, b + 1);
                }
            }
        }

        /// <summary>A small meat hook hanging from the track at <paramref name="x"/> (pale once its phase has come).</summary>
        void Hook(VertexHelper vh, float x, float y, bool reached)
        {
            var c = reached ? new Color(0.95f, 0.35f, 0.3f, 0.9f) : new Color(0.6f, 0.57f, 0.54f, 0.75f);
            // a short shank down from the track, then the hook curling up to its point
            const int shank = 6, curl = 14;
            var pts = new System.Collections.Generic.List<Vector2>(shank + curl + 1);
            for (int i = 0; i <= shank; i++) pts.Add(new Vector2(x, y - 3f - 9f * i / shank));
            Vector2 centre = new Vector2(x + 4.5f, y - 12f);
            for (int i = 1; i <= curl; i++)
            {
                float a = Mathf.PI - Mathf.PI * 1.25f * i / curl;
                pts.Add(centre + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * 4.5f);
            }
            int start = vh.currentVertCount;
            for (int j = 0; j < pts.Count; j++)
            {
                var t = (pts[Mathf.Min(j + 1, pts.Count - 1)] - pts[Mathf.Max(j - 1, 0)]).normalized;
                var nrm = new Vector2(-t.y, t.x);
                float s = j / (float)(pts.Count - 1);
                float hw = Mathf.Lerp(2.4f, 1.1f, s) * 0.5f * Spread;
                vh.AddVert(pts[j] + nrm * hw, c, Top);
                vh.AddVert(pts[j] - nrm * hw, c, Bottom);
                if (j > 0)
                {
                    int i0 = start + (j - 1) * 2, i1 = start + j * 2;
                    vh.AddTriangle(i0, i1, i0 + 1); vh.AddTriangle(i0 + 1, i1, i1 + 1);
                }
            }
        }
    }
}
