using System.Collections.Generic;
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
        };
        /// <summary>How far (m) in front of the hero, towards the camera, it is laid.</summary>
        public const float Front = 0.2f;
        /// <summary>The largest turn (degrees) between two points of the arc as it is drawn (the frames between are
        /// filled in round the hand: at 30 fps a cut is three frames).</summary>
        public const float Step = 4f;

        struct Sample { public Vector2 hand; public float angle, length; }

        readonly List<Sample> samples = new List<Sample>();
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

        /// <summary>Is a crescent showing (being swept or fading) - for tests.</summary>
        public bool Showing => samples.Count > 1 && (live || Time.time - endedAt < Life);
        /// <summary>How many blade positions the crescent is laid from (for tests).</summary>
        public int Samples => samples.Count;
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
        public void Begin(float depth)
        {
            samples.Clear();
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
            Vector2 h = hand, d = (Vector2)tip - h;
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
            Fill();
            verts.Clear(); normals.Clear(); colors.Clear(); uv.Clear(); uv2.Clear(); tris.Clear();
            int m = arc.Count;
            // fading: it thins towards its edge and is eaten from where the cut began
            float thin = Mathf.Pow(1f - faded, 1.3f);
            float alpha = 1f - faded * faded;
            float from = faded * 0.7f;
            for (int k = 0; k < Strokes.Length; k++)
                Stroke(m, from, thin, Strokes[k], new Color(1f, 1f, 1f, alpha * Strokes[k].ink), k);
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, uv2);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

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
