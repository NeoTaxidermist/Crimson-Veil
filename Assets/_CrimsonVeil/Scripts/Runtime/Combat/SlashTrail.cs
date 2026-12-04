using System.Collections.Generic;
using CrimsonVeil.Veil;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The trail of a cut: thin crescents of red ink over the way the blade swept while it could hit (the user, with
    /// a clip of a game whose every blow shows it: "každý útok má jasně ukázaný zásah a to pole toho zásahu"). They are
    /// laid from the very blade positions the hits are tested with (<see cref="VeilCombat"/>): one along the way the
    /// point went - the edge of what the cut reached - and fainter, shorter ones from points further down the blade
    /// inside it, so together they draw one arc of brush strokes (the user: "srpek ztenčit a těch srpků by tam mělo
    /// být víc i z jiných míst čepele, ať to dělá hezký oblouk"). Whole as the cut ends, they thin from where the cut
    /// began and are gone. Painted in red ink (CrimsonVeil/SlashInk, Art/Veil/SlashInk.mat). (v0.195.0: one broad
    /// crescent with a wash over the whole sweep; painted with the scarf's own shader its edge was a saw of teeth.)
    /// </summary>
    [DefaultExecutionOrder(58)]   // (after VeilCombat lays this frame's weapon into it)
    public sealed class SlashTrail : MonoBehaviour
    {
        /// <summary>How long (s, game time: it stands through a hit-stop) the crescent lasts once the cut is over.</summary>
        public const float Life = 0.24f;
        /// <summary>The crescents: where along the blade each is drawn from (1 the point, with its reach), how thick
        /// it is at most (m), the share of the cut it runs over (from, to) and how much ink it holds.</summary>
        public static readonly (float share, float width, float from, float to, float ink)[] Strokes =
        {
            (1f, 0.13f, 0f, 1f, 1f),
            (0.84f, 0.07f, 0.06f, 0.96f, 0.85f),
            (0.68f, 0.05f, 0.14f, 0.9f, 0.7f),
            (0.5f, 0.035f, 0.24f, 0.8f, 0.5f),
            // (the blade strikes from the fist out: two fainter ones in by the hand show it does there too - until v0.203
            // its inner half struck with nothing drawn)
            (0.34f, 0.03f, 0.3f, 0.74f, 0.38f),
            (0.18f, 0.025f, 0.36f, 0.68f, 0.28f),
        };
        /// <summary>How far (m) in front of the hero, towards the camera, it is laid.</summary>
        public const float Front = 0.2f;
        /// <summary>The largest turn (degrees) between two points of the arc as it is drawn (the frames between are
        /// filled in round the hand: at 30 fps a cut is three frames).</summary>
        public const float Step = 4f;

        /// <summary>How a blow's trail is laid: round the hand (a cut: crescents), or along the way points of the weapon
        /// went (a thrust, a lash: streaks).</summary>
        public enum Mode { Arc, Path }

        /// <summary>The spear's streaks: from where along the shaft each is drawn (1 the point), how far (m) to the side
        /// of the thrust it runs, how thick it is at most (m), the share of the way it runs over and its ink. The point's
        /// own runs the whole way the thrust reached; two fainter ones beside it make it read as one drive.</summary>
        public static readonly (float share, float offset, float width, float from, float to, float ink)[] SpearStreaks =
        {
            // (the way begins with the spear still drawn back at his hip: the streaks beside it start further out, where
            // the drive is - from its start the lower one ran out of his hip)
            (1f, 0f, 0.09f, 0.1f, 1f, 1f),
            (0.94f, 0.1f, 0.045f, 0.4f, 0.98f, 0.7f),
            (0.88f, -0.1f, 0.04f, 0.5f, 0.95f, 0.55f),
        };

        /// <summary>The whip's streaks: the way its end lashed and, inside it, the ways of two points a little further
        /// back down the lash - one curve of brush strokes over the crack.</summary>
        public static readonly (float share, float offset, float width, float from, float to, float ink)[] WhipStreaks =
        {
            (1f, 0f, 0.1f, 0f, 1f, 1f),
            (0.92f, 0f, 0.05f, 0.08f, 0.95f, 0.75f),
            (0.84f, 0f, 0.04f, 0.16f, 0.9f, 0.55f),
            // (the whole lash strikes, not its end only: the ways of points further down it show the sweep it covers -
            // until v0.203 only its end's)
            (0.66f, 0f, 0.085f, 0.06f, 0.95f, 0.9f),
            (0.42f, 0f, 0.075f, 0.1f, 0.92f, 0.8f),
        };

        /// <summary>How the trail of a weapon is laid (null: it leaves none).</summary>
        public static Mode? ModeOf(VeilForm form) =>
            form == VeilForm.Sword ? Mode.Arc : form == VeilForm.Spear || form == VeilForm.Whip ? Mode.Path : (Mode?)null;

        struct Sample { public Vector2 hand; public float angle, length; }

        readonly List<Sample> samples = new List<Sample>();
        // (Path: for each sample the points of the weapon each streak is drawn from)
        readonly List<Vector2[]> path = new List<Vector2[]>();
        readonly List<Vector2> rawPath = new List<Vector2>(), densePath = new List<Vector2>();
        readonly List<float> along = new List<float>();
        (float share, float offset, float width, float from, float to, float ink)[] streaks = SpearStreaks;
        Mode mode;
        readonly List<Sample> arc = new List<Sample>(), smooth = new List<Sample>();
        readonly List<float> lengths = new List<float>();
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        Mesh mesh;
        MeshRenderer meshRenderer;
        float reach, z, endedAt = -1f, seed;
        bool live;

        /// <summary>The body the trail is laid round: it is kept where the weapon went relative to him and goes along with
        /// him, so a blow in a leap, a fall or a run draws the same mark as one standing (the user: "potřebuju, aby během
        /// výskoku byl útok taky jasný" - laid in the world, a falling hero's lash was smeared out down the way he fell).
        /// Null: laid in the world.</summary>
        public Transform Follow;

        Vector2 Origin => Follow != null ? (Vector2)Follow.position : Vector2.zero;

        /// <summary>Is a crescent showing (being swept or fading) - for tests.</summary>
        public bool Showing => Samples > 1 && (live || Time.time - endedAt < Life);
        /// <summary>How many blade positions the crescent is laid from (for tests).</summary>
        public int Samples => mode == Mode.Arc ? samples.Count : path.Count;
        /// <summary>How the trail now showing is laid (for tests).</summary>
        public Mode Laid => mode;
        /// <summary>How long (m) the way of the point's streak is (Path; for tests).</summary>
        public float PathLength
        {
            get
            {
                float l = 0f;
                for (int i = 1; i < path.Count; i++) l += Vector2.Distance(path[i - 1][0], path[i][0]);
                return l;
            }
        }
        /// <summary>How far (0 just ended .. 1 gone) the crescent has faded.</summary>
        public float Faded => live || endedAt < 0f ? 0f : Mathf.Clamp01((Time.time - endedAt) / Life);

        public static SlashTrail Create(Material ink)
        {
            var go = new GameObject("SlashTrail");
            var trail = go.AddComponent<SlashTrail>();
            trail.mesh = new Mesh { name = "SlashTrail" };
            trail.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = trail.mesh;
            trail.meshRenderer = go.AddComponent<MeshRenderer>();
            trail.meshRenderer.sharedMaterial = ink;
            trail.meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.meshRenderer.receiveShadows = false;
            trail.meshRenderer.enabled = false;
            return trail;
        }

        /// <summary>A new cut: the last crescent is dropped.</summary>
        public void Begin(float depth) => Begin(depth, Mode.Arc, VeilForm.Sword);

        /// <summary>A new blow of <paramref name="form"/>, its trail laid as <paramref name="laid"/>.</summary>
        public void Begin(float depth, Mode laid, VeilForm form)
        {
            samples.Clear();
            path.Clear();
            mode = laid;
            streaks = form == VeilForm.Whip ? WhipStreaks : SpearStreaks;
            live = true;
            endedAt = -1f;
            z = depth - Front;
            seed = Random.value;
        }

        /// <summary>The blade where it is now, from the hand to its tip; <paramref name="radius"/> is how far round it
        /// it hits.</summary>
        public void Add(Vector3 hand, Vector3 tip, float radius)
        {
            if (!live) return;
            Vector2 h = (Vector2)hand - Origin, d = (Vector2)tip - (Vector2)hand;
            float length = d.magnitude;
            if (length < 0.05f) return;
            reach = radius;
            var s = new Sample { hand = h, angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, length = length };
            if (samples.Count > 0)
            {
                var last = samples[samples.Count - 1];
                if (Mathf.Abs(Mathf.DeltaAngle(last.angle, s.angle)) < 0.5f && (last.hand - s.hand).sqrMagnitude < 1e-4f) return;
            }
            samples.Add(s);
        }

        /// <summary>The weapon where it is now (Path): its points <paramref name="p"/>[<paramref name="start"/>] (the
        /// hand) to [<paramref name="n"/> - 1] (its point).</summary>
        public void AddPath(Vector3[] p, int start, int n)
        {
            if (!live || n - 1 <= start) return;
            var at = new Vector2[streaks.Length];
            Vector2 o = Origin;
            for (int k = 0; k < streaks.Length; k++)
            {
                float f = start + streaks[k].share * (n - 1 - start);
                int i = Mathf.Min(Mathf.FloorToInt(f), n - 2);
                at[k] = Vector2.Lerp(p[i], p[i + 1], f - i) - o;
            }
            if (path.Count > 0 && (path[path.Count - 1][0] - at[0]).sqrMagnitude < 1e-6f) return;
            path.Add(at);
        }

        /// <summary>The cut is over: the crescent fades from now.</summary>
        public void End()
        {
            if (!live) return;
            live = false;
            endedAt = Time.time;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        void LateUpdate()
        {
            bool show = Showing && meshRenderer.sharedMaterial != null;
            meshRenderer.enabled = show;
            if (!show) return;
            Vector2 o = Origin;
            transform.position = new Vector3(o.x, o.y, 0f);
            Build(Faded);
        }

        /// <summary>The arc filled in between the blade's positions: round the hand, never more than <see cref="Step"/>
        /// degrees apart.</summary>
        void Fill()
        {
            // The blade is stiff: its reach is one length all through the cut, and the hand's way is smoothed (the
            // simulated blade flexes a little and the arm jerks frame to frame - laid as they were, the crescent's
            // edge was a saw of teeth).
            smooth.Clear();
            lengths.Clear();
            for (int i = 0; i < samples.Count; i++) lengths.Add(samples[i].length);
            lengths.Sort();
            float length = lengths[lengths.Count / 2];
            for (int i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                if (i > 0 && i < samples.Count - 1)
                    s.hand = (samples[i - 1].hand + samples[i].hand * 2f + samples[i + 1].hand) * 0.25f;
                s.length = length;
                smooth.Add(s);
            }
            arc.Clear();
            arc.Add(smooth[0]);
            float unwrapped = smooth[0].angle;
            for (int i = 1; i < smooth.Count; i++)
            {
                Sample a = smooth[i - 1], b = smooth[i];
                float turn = Mathf.DeltaAngle(a.angle, b.angle);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(turn) / Step));
                for (int k = 1; k <= steps; k++)
                {
                    float f = (float)k / steps;
                    arc.Add(new Sample { hand = Vector2.Lerp(a.hand, b.hand, f), angle = unwrapped + turn * f, length = Mathf.Lerp(a.length, b.length, f) });
                }
                unwrapped += turn;
            }
        }

        void Build(float faded)
        {
            verts.Clear(); normals.Clear(); colors.Clear(); uv.Clear(); uv2.Clear(); tris.Clear();
            // fading: it thins towards its edge and is eaten from where the cut began
            float thin = Mathf.Pow(1f - faded, 1.3f);
            float alpha = 1f - faded * faded;
            float from = faded * 0.7f;
            if (mode == Mode.Arc)
            {
                Fill();
                int m = arc.Count;
                for (int k = 0; k < Strokes.Length; k++)
                    Stroke(m, from, thin, Strokes[k], new Color(1f, 1f, 1f, alpha * Strokes[k].ink), k);
            }
            else
                for (int k = 0; k < streaks.Length; k++)
                    Streak(k, from, thin, new Color(1f, 1f, 1f, alpha * streaks[k].ink));
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, uv2);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>One streak (Path) along the way its point of the weapon went: smoothed, filled in as a curve through
        /// the frames' points, drawn to a point at both ends of the share of the way it runs over.</summary>
        void Streak(int index, float from, float thin, Color tint)
        {
            var k = streaks[index];
            rawPath.Clear();
            for (int i = 0; i < path.Count; i++)
                rawPath.Add(i > 0 && i < path.Count - 1
                    ? (path[i - 1][index] + path[i][index] * 2f + path[i + 1][index]) * 0.25f
                    : path[i][index]);
            densePath.Clear();
            for (int i = 0; i < rawPath.Count - 1; i++)
            {
                Vector2 p0 = rawPath[Mathf.Max(0, i - 1)], p1 = rawPath[i], p2 = rawPath[i + 1], p3 = rawPath[Mathf.Min(rawPath.Count - 1, i + 2)];
                for (int s = 0; s < PathSteps; s++)
                {
                    float t = (float)s / PathSteps, t2 = t * t, t3 = t2 * t;
                    densePath.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
                }
            }
            densePath.Add(rawPath[rawPath.Count - 1]);
            int m = densePath.Count;
            along.Clear();
            float total = 0f;
            along.Add(0f);
            for (int i = 1; i < m; i++) { total += Vector2.Distance(densePath[i - 1], densePath[i]); along.Add(total); }
            if (total < 0.05f) return;
            int start = verts.Count, made = 0;
            for (int i = 0; i < m; i++)
            {
                float u = along[i] / total;
                if (u < Mathf.Max(from, k.from) || u > k.to) continue;
                float v = Mathf.InverseLerp(k.from, k.to, u);
                Vector2 tangent = densePath[Mathf.Min(m - 1, i + 1)] - densePath[Mathf.Max(0, i - 1)];
                if (tangent.sqrMagnitude < 1e-8f) continue;
                tangent.Normalize();
                var normal = new Vector2(-tangent.y, tangent.x);
                float width = k.width * Mathf.Min(1f, Mathf.Sin(Mathf.PI * v) * 1.5f) * thin;
                Vector2 c = densePath[i] + normal * k.offset;
                Vector2 a = c - normal * (width * 0.5f), b = c + normal * (width * 0.5f);
                verts.Add(new Vector3(a.x, a.y, z)); verts.Add(new Vector3(b.x, b.y, z));
                normals.Add(Vector3.back); normals.Add(Vector3.back);
                colors.Add(tint); colors.Add(tint);
                uv.Add(new Vector2(v, 0f)); uv.Add(new Vector2(v, 1f));
                uv2.Add(new Vector2(seed + index * 0.37f, 0f)); uv2.Add(new Vector2(seed + index * 0.37f, 0f));
                if (made > 0)
                {
                    int w = start + (made - 1) * 2;
                    tris.Add(w); tris.Add(w + 1); tris.Add(w + 2);
                    tris.Add(w + 1); tris.Add(w + 3); tris.Add(w + 2);
                }
                made++;
            }
        }

        /// <summary>Points a streak is filled in with between two frames' points.</summary>
        const int PathSteps = 6;

        /// <summary>A point <paramref name="r"/> (m) out from the hand along the blade.</summary>
        static Vector2 Along(Sample s, float r)
        {
            float a = s.angle * Mathf.Deg2Rad;
            return s.hand + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        /// <summary>How far (m) out from the hand a stroke from <paramref name="share"/> of the blade runs (the point's
        /// own with the reach it hits round it).</summary>
        float Radius(Sample s, float share) => share >= 1f ? s.length + reach * 0.6f : s.length * share;

        /// <summary>One thin crescent: uv.y 0 at its inner edge, 1 at its outer; drawn to a point at both ends of the
        /// share of the cut it runs over.</summary>
        void Stroke(int m, float from, float thin, (float share, float width, float from, float to, float ink) k, Color tint, int index)
        {
            int start = verts.Count, made = 0;
            for (int i = 0; i < m; i++)
            {
                float u = m > 1 ? (float)i / (m - 1) : 0f;
                if (u < Mathf.Max(from, k.from) || u > k.to) continue;
                float v = Mathf.InverseLerp(k.from, k.to, u);
                float width = k.width * Mathf.Min(1f, Mathf.Sin(Mathf.PI * v) * 1.5f) * thin;
                float outer = Radius(arc[i], k.share);
                Vector2 a = Along(arc[i], outer - width), b = Along(arc[i], outer);
                verts.Add(new Vector3(a.x, a.y, z)); verts.Add(new Vector3(b.x, b.y, z));
                normals.Add(Vector3.back); normals.Add(Vector3.back);
                colors.Add(tint); colors.Add(tint);
                uv.Add(new Vector2(v, 0f)); uv.Add(new Vector2(v, 1f));
                uv2.Add(new Vector2(seed + index * 0.37f, 0f)); uv2.Add(new Vector2(seed + index * 0.37f, 0f));
                if (made > 0)
                {
                    int w = start + (made - 1) * 2;
                    tris.Add(w); tris.Add(w + 1); tris.Add(w + 2);
                    tris.Add(w + 1); tris.Add(w + 3); tris.Add(w + 2);
                }
                made++;
            }
        }
    }
}
