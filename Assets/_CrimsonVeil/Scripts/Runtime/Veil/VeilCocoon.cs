using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The scarf wound round the hero (the user: "bude se znovuzrozovat v pokleku jakoby obaleny v kokonu z saly a
    /// postavi se"). Dead, it winds over him where he fell - a shroud - and lifts away; where he last rested it winds
    /// into an egg he kneels in, and comes undone from the top down into the scarf at his neck. Bands of the scarf's own
    /// ink wound slantwise round an egg: those behind him, a wash that fills it (he is not seen through it), those in
    /// front. Drawn with the Veil material, owned and driven by <see cref="VeilRenderer"/> from
    /// <see cref="VeilController.Cocoon"/>.
    /// </summary>
    public sealed class VeilCocoon
    {
        /// <summary>Samples along each band.</summary>
        public const int Samples = 40;
        /// <summary>How far (m) the bands in front of him lie towards the camera, and those behind him away from it.</summary>
        public const float Depth = 0.45f;
        /// <summary>How far (rad) a band runs on round the egg's edge past the half turn that is seen.</summary>
        public const float RoundTheEdge = 0.22f;

        /// <summary>What is drawn this frame.</summary>
        public struct Look
        {
            /// <summary>The middle of what it is wound round (world).</summary>
            public Vector3 centre;
            /// <summary>Half its width and half its height (m).</summary>
            public float halfWidth, halfHeight;
            /// <summary>0..1 how far the bands have wound round it (0: nothing yet, 1: closed).</summary>
            public float wrap;
            /// <summary>0..1 how far it has come undone again (1: gone).</summary>
            public float open;
            /// <summary>Where the bands go as it comes undone (world): the scarf's knot at his neck, or up and away.</summary>
            public Vector3 gather;
            /// <summary>How far (m) its bands lie towards the camera and away from it (0: <see cref="Depth"/>) - lying,
            /// his arms are flung out wider than a kneeling man is deep.</summary>
            public float depth;
            /// <summary>The scarf itself is not drawn meanwhile: it is the cocoon.</summary>
            public bool hidesScarf;

            public bool Shown => wrap > 0.001f && open < 0.999f && halfWidth > 0.01f && halfHeight > 0.01f;
        }

        enum Kind { Back, Fill, Front }

        struct Band
        {
            public Kind kind;
            /// <summary>Where on the egg's height it starts and ends (-1 the foot .. 1 the top).</summary>
            public float from, to;
            /// <summary>Half its width as a share of the egg's half height, its opacity and its tint.</summary>
            public float width, alpha, tint;
        }

        // back to front: the bands behind him, the wash that fills the egg, the bands in front (two layers: broad
        // ones that cover, slimmer brighter ones across them)
        static readonly Band[] Bands =
        {
            new Band { kind = Kind.Back, from = -0.92f, to = -0.30f, width = 0.24f, alpha = 0.85f, tint = 0.9f },
            new Band { kind = Kind.Back, from = -0.56f, to = 0.06f, width = 0.25f, alpha = 0.85f, tint = 0.94f },
            new Band { kind = Kind.Back, from = -0.20f, to = 0.42f, width = 0.24f, alpha = 0.85f, tint = 0.9f },
            new Band { kind = Kind.Back, from = 0.16f, to = 0.78f, width = 0.22f, alpha = 0.85f, tint = 0.96f },
            new Band { kind = Kind.Back, from = 0.52f, to = 0.97f, width = 0.18f, alpha = 0.85f, tint = 0.92f },
            new Band { kind = Kind.Fill, from = -1f, to = 1f, width = 1f, alpha = 1f, tint = 0.92f },
            new Band { kind = Kind.Front, from = -0.98f, to = -0.42f, width = 0.26f, alpha = 0.96f, tint = 0.9f },
            new Band { kind = Kind.Front, from = -0.66f, to = -0.08f, width = 0.27f, alpha = 0.96f, tint = 0.98f },
            new Band { kind = Kind.Front, from = -0.32f, to = 0.28f, width = 0.27f, alpha = 0.96f, tint = 0.88f },
            new Band { kind = Kind.Front, from = 0.02f, to = 0.62f, width = 0.25f, alpha = 0.96f, tint = 1.0f },
            new Band { kind = Kind.Front, from = 0.38f, to = 0.96f, width = 0.2f, alpha = 0.96f, tint = 0.92f },
            new Band { kind = Kind.Front, from = -0.84f, to = -0.2f, width = 0.07f, alpha = 0.9f, tint = 1.14f },
            new Band { kind = Kind.Front, from = -0.46f, to = 0.18f, width = 0.06f, alpha = 0.9f, tint = 1.1f },
            new Band { kind = Kind.Front, from = -0.1f, to = 0.5f, width = 0.07f, alpha = 0.9f, tint = 1.16f },
            new Band { kind = Kind.Front, from = 0.26f, to = 0.8f, width = 0.05f, alpha = 0.9f, tint = 1.1f },
        };

        public static int BandCount => Bands.Length;

        readonly Mesh mesh;
        readonly GameObject meshObject;
        readonly Vector3[] verts;
        readonly Color[] colors;
        readonly Vector3[] line = new Vector3[Samples];
        readonly float[] seen = new float[Samples];

        public Mesh Mesh => mesh;
        public bool Visible => meshObject != null && meshObject.activeSelf;

        public VeilCocoon(Material material)
        {
            int per = Samples * 2, n = Bands.Length;
            verts = new Vector3[n * per];
            colors = new Color[verts.Length];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var data = new Vector2[verts.Length];
            var rows = new Vector2[verts.Length];
            var tris = new int[n * (Samples - 1) * 6];
            int t = 0;
            for (int w = 0; w < n; w++)
                for (int i = 0; i < Samples; i++)
                {
                    int v = w * per + i * 2;
                    // (the middle of the stroke: its start and its tail dissolve into smoke in the shader)
                    float u = 0.08f + 0.8f * i / (Samples - 1);
                    uvs[v] = new Vector2(u, 0f); uvs[v + 1] = new Vector2(u, 1f);
                    normals[v] = normals[v + 1] = Vector3.back;
                    bool fill = Bands[w].kind == Kind.Fill;
                    // bands are half-set strokes with a crisp edge (as the shield's swirls), the fill a loose wash
                    data[v] = data[v + 1] = new Vector2(fill ? 0.25f : 0.5f, 0.11f * w + 0.05f);
                    rows[v] = rows[v + 1] = fill ? new Vector2(0f, 2f) : new Vector2(1f, 3f);
                    if (i == Samples - 1) continue;
                    tris[t++] = v; tris[t++] = v + 2; tris[t++] = v + 1;
                    tris[t++] = v + 1; tris[t++] = v + 2; tris[t++] = v + 3;
                }
            mesh = new Mesh { name = "VeilCocoon" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetUVs(1, data);
            mesh.SetUVs(2, rows);
            mesh.triangles = tris;
            meshObject = new GameObject("VeilCocoon");
            meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = meshObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            meshObject.SetActive(false);
        }

        public void Destroy()
        {
            if (Application.isPlaying)
            {
                if (meshObject != null) Object.Destroy(meshObject);
                if (mesh != null) Object.Destroy(mesh);
            }
            else   // (the edit-mode tests)
            {
                if (meshObject != null) Object.DestroyImmediate(meshObject);
                if (mesh != null) Object.DestroyImmediate(mesh);
            }
        }

        /// <summary>0 below <paramref name="a"/>, 1 above <paramref name="b"/>, eased between (the shaders' smoothstep).
        /// Mathf.SmoothStep(a, b, t) is NOT this: it eases from the value a to the value b as t goes 0..1 - written
        /// for an edge it left every band standing whole and faint before it was wound, and under half its opacity
        /// once laid.</summary>
        public static float Edge(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>Where up its height (0 the foot .. 1 the top) it is broadest, and its width at the foot as a share
        /// of that.</summary>
        public const float Broadest = 0.3f, AtTheFoot = 0.88f;

        /// <summary>Its half width at height <paramref name="h"/> (-1 the foot .. 1 the top) as a share of its
        /// greatest: it stands on the ground - a broad foot drawn in a little (his feet are inside it, a ball's point
        /// would leave them out) - broadest a third of the way up, a full round dome over his bowed head.</summary>
        public static float Girth(float h)
        {
            float u = (Mathf.Clamp(h, -1f, 1f) + 1f) * 0.5f;
            if (u <= Broadest)
            {
                float k = (Broadest - u) / Broadest;
                return 1f - (1f - AtTheFoot) * k * k;
            }
            float up = (u - Broadest) / (1f - Broadest);
            return Mathf.Pow(Mathf.Max(0f, 1f - up * up), 0.45f);
        }

        /// <summary>How far up (-1 the foot .. 1 the top) the wash that hides him reaches: it comes up behind the bands
        /// already laid in front of it (ahead of them it showed, a dark sheet with a hard edge), and sinks from the top
        /// as it comes undone (his bowed head shows first).</summary>
        public static float FillTop(float wrap, float open)
            => Mathf.Lerp(Mathf.Clamp((WindPace * Mathf.Clamp01(wrap) - 1f) / WindLag - 0.7f, -1f, 1f), -1f,
                          Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.6f, open)));

        /// <summary>The bands wind on one after another from the foot up: how fast each runs round (its whole length
        /// in 1 / this of the winding), and how much later one at the top starts than one at the foot (as a share of
        /// a band's own run, per half of the height).</summary>
        public const float WindPace = 1.7f, WindLag = 0.35f;

        /// <summary>How far along itself (0..1) a band that starts at height <paramref name="from"/> has wound at
        /// <paramref name="wrap"/>: the low ones first.</summary>
        public static float Wound(float from, float wrap) => Mathf.Clamp01(wrap * WindPace - (from + 1f) * WindLag);

        /// <summary>How far (0..1) a point at height <paramref name="h"/> has been drawn off to where the bands gather at
        /// <paramref name="open"/>: the top first.</summary>
        public static float Drawn(float h, float open) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open * 1.8f - (1f - h) * 0.4f));

        /// <summary>Whether a closed cocoon hides the point <paramref name="p"/> (in the picture's plane).</summary>
        public static bool Covers(in Look look, Vector3 p)
        {
            if (!look.Shown) return false;
            float h = (p.y - look.centre.y) / look.halfHeight;
            if (h < -1f || h > FillTop(look.wrap, look.open)) return false;
            return Mathf.Abs(p.x - look.centre.x) <= look.halfWidth * Girth(h);
        }

        /// <summary>Lays the bands for <paramref name="look"/> (hidden when there is nothing of it).</summary>
        public void Update(in Look look, float time)
        {
            if (!look.Shown) { if (meshObject.activeSelf) meshObject.SetActive(false); return; }
            if (!meshObject.activeSelf) meshObject.SetActive(true);
            float wrap = Mathf.Clamp01(look.wrap), open = Mathf.Clamp01(look.open);
            // (a breath: it swells and settles, slower than a heart)
            float breath = 1f + 0.025f * Mathf.Sin(time * 4.2f) * (1f - open);
            float a = look.halfWidth * breath, b = look.halfHeight;
            float depth = look.depth > 0.01f ? look.depth : Depth;
            Vector3 gather = look.gather - look.centre;
            int per = Samples * 2;
            for (int w = 0; w < Bands.Length; w++)
            {
                var band = Bands[w];
                bool fill = band.kind == Kind.Fill;
                float top = FillTop(wrap, open);
                float wound = Wound(band.from, wrap);
                for (int i = 0; i < Samples; i++)
                {
                    float u = (float)i / (Samples - 1);
                    if (fill)
                    {
                        float h = Mathf.Lerp(-1f, top, u);
                        line[i] = new Vector3(0f, b * h, -depth * 0.8f);
                        seen[i] = h;
                        continue;
                    }
                    float hb = Mathf.Clamp(Mathf.Lerp(band.from, band.to, u), -0.985f, 0.985f);
                    // the half turn that is seen: in front from his back round to his front, behind the other way on
                    float th = band.kind == Kind.Front
                        ? Mathf.Lerp(Mathf.PI - RoundTheEdge, 2f * Mathf.PI + RoundTheEdge, u)
                        : Mathf.Lerp(-RoundTheEdge, Mathf.PI + RoundTheEdge, u);
                    float drawn = Drawn(hb, open);
                    // coming undone it whirls on round him and swells out before it is drawn off
                    th += drawn * 2.4f;
                    float girth = Girth(hb) * (1f + 0.9f * Mathf.Sin(Mathf.PI * drawn));
                    var p = new Vector3(a * girth * Mathf.Cos(th), b * hb, depth * Mathf.Sin(th) * Mathf.Max(0.25f, girth));
                    line[i] = Vector3.Lerp(p, gather, drawn * drawn);
                    seen[i] = th;
                }
                for (int i = 0; i < Samples; i++)
                {
                    float u = (float)i / (Samples - 1);
                    int v = w * per + i * 2;
                    Vector3 c = look.centre + line[i];
                    if (fill)
                    {
                        float half = a * Girth(seen[i]) * 0.97f;
                        verts[v] = c + new Vector3(half, 0f, 0f);
                        verts[v + 1] = c - new Vector3(half, 0f, 0f);
                        float gone = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.6f, open));
                        float there = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.7f, wrap));
                        // (its upper edge is no line)
                        float soft = 1f - Edge(0.86f, 1f, u);
                        colors[v] = colors[v + 1] = new Color(band.tint, band.tint * 0.93f, band.tint * 0.93f, band.alpha * there * (1f - gone) * soft);
                        continue;
                    }
                    Vector3 along = line[Mathf.Min(i + 1, Samples - 1)] - line[Mathf.Max(i - 1, 0)];
                    along.z = 0f;
                    float len = along.magnitude;
                    Vector3 across = len > 1e-5f ? new Vector3(-along.y, along.x, 0f) / len : Vector3.up;
                    float hb = Mathf.Clamp(Mathf.Lerp(band.from, band.to, u), -0.985f, 0.985f);
                    float drawn = Drawn(hb, open);
                    // a band on the egg's flank is seen edge on: slim there, broad across its face
                    float faceOn = Mathf.Lerp(0.4f, 1f, Mathf.Abs(Mathf.Sin(seen[i])));
                    float ends = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * u)), 0.35f);
                    // winding on, its end is a point that runs on round him
                    float laid = 1f - Edge(wound - 0.1f, wound + 0.001f, u);
                    if (wound >= 0.999f) laid = 1f;
                    float half2 = band.width * b * faceOn * ends * laid * (1f - 0.75f * drawn) + 0.003f;
                    verts[v] = c + across * half2;
                    verts[v + 1] = c - across * half2;
                    float fade = Mathf.Clamp01(Mathf.Sin(Mathf.PI * u) * 4f) * laid * (1f - Edge(0.55f, 1f, drawn));
                    colors[v] = colors[v + 1] = new Color(band.tint, band.tint * 0.93f, band.tint * 0.93f, band.alpha * fade);
                }
            }
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.RecalculateBounds();
        }
    }
}
