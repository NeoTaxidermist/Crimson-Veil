using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The trail of a cut: a crescent of red ink over the whole way the blade swept while it could hit (the user, with
    /// a clip of a game whose every blow shows it: "každý útok má jasně ukázaný zásah a to pole toho zásahu"). It is
    /// laid from the very blade positions the hits are tested with (<see cref="VeilCombat"/>), so what it covers is
    /// what the cut reached; it is whole as the cut ends, then thins to a sliver from its start and is gone.
    /// Painted in red ink (CrimsonVeil/SlashInk, Art/Veil/SlashInk.mat): a translucent wash over the arc, a deep stroke
    /// along the edge the point drew. (Painted with the scarf's own shader its edge came out a saw of teeth.)
    /// </summary>
    public sealed class SlashTrail : MonoBehaviour
    {
        /// <summary>How long (s, game time: it stands through a hit-stop) the crescent lasts once the cut is over.</summary>
        public const float Life = 0.24f;
        /// <summary>Where along the blade (from the hand) the crescent's broad middle reaches in to.</summary>
        public const float InnerShare = 0.15f;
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
            Layer(m, from, thin, new Color(1f, 1f, 1f, alpha));
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, uv2);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>A point out along the blade at <paramref name="share"/> of its length (past 1: round the tip's reach).</summary>
        Vector2 Tip(Sample s, float share)
        {
            float r = Mathf.Lerp(s.length * InnerShare, s.length + reach * 0.6f, share);
            float a = s.angle * Mathf.Deg2Rad;
            return s.hand + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        /// <summary>The crescent: uv.y 0 at its inner edge, 1 at its outer (the shader lays the wash and the edge's
        /// stroke across it).</summary>
        void Layer(int m, float from, float thin, Color tint)
        {
            int start = verts.Count, made = 0;
            for (int i = 0; i < m; i++)
            {
                float u = m > 1 ? (float)i / (m - 1) : 0f;
                if (u < from) continue;
                // a crescent: broad through its middle, drawn to a point at both ends
                float depth = Mathf.Min(1f, Mathf.Sin(Mathf.PI * u) * 1.8f) * thin * 0.85f;
                float inner = 1f - depth;
                Vector2 a = Tip(arc[i], inner), b = Tip(arc[i], 1f);
                verts.Add(new Vector3(a.x, a.y, z)); verts.Add(new Vector3(b.x, b.y, z));
                normals.Add(Vector3.back); normals.Add(Vector3.back);
                colors.Add(tint); colors.Add(tint);
                uv.Add(new Vector2(u, 0f)); uv.Add(new Vector2(u, 1f));
                uv2.Add(new Vector2(seed, 0f)); uv2.Add(new Vector2(seed, 0f));
                if (made > 0)
                {
                    int v = start + (made - 1) * 2;
                    tris.Add(v); tris.Add(v + 1); tris.Add(v + 2);
                    tris.Add(v + 1); tris.Add(v + 3); tris.Add(v + 2);
                }
                made++;
            }
        }
    }
}
