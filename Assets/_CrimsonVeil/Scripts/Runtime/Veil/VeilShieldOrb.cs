using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The shield as the concept paints it (veil_forms_v1, panel 5): not a hoop round the hero but a sphere of ink. A
    /// translucent red body that deepens towards its rim (the hero inside is seen through it, tinged red), a rim of
    /// several concentric strokes of deep crimson, and great washes swirling round inside it. Drawn with the Veil
    /// material as loose ink, turning slowly, shown as the shield sets. Owned and driven by <see cref="VeilRenderer"/>.
    /// </summary>
    public sealed class VeilShieldOrb
    {
        /// <summary>Samples along each stroke.</summary>
        public const int Samples = 48;
        /// <summary>How fast the washes turn (rad/s).</summary>
        public const float Spin = 0.55f;
        /// <summary>Opacity of a swirling wash (veils the hero is seen through).</summary>
        public const float WashAlpha = 0.55f;   // (light pink-red washes: darker and thin, the grade turned them grey)
        /// <summary>How far a swirl is set as a crisp stroke (the Veil shader's hardness): a ribbon, not a cloud.</summary>
        public const float SwirlSet = 0.45f;
        /// <summary>How far (m) behind him the sphere's body and swirls lie.</summary>
        public const float BehindHim = 0.35f;

        enum Kind { Body, Rim, Swirl }

        struct Stroke
        {
            public Kind kind;
            public float start, sweep, from, to, width, alpha, tint, spin;
        }

        // the sphere's body: one light wash filling it (rings of it drew a second circle inside the rim - the user)
        // its rim: concentric strokes of deep crimson, each a little off the others
        // inside: flames of ink swirling in off the rim and curling up inside it (the concept's)
        static readonly Stroke[] Strokes =
        {
            new Stroke { kind = Kind.Body, start = 0f, sweep = 6.6f, from = 0.5f, to = 0.5f, width = 0.98f, alpha = 0.26f, tint = 1.08f, spin = 0.2f },
            new Stroke { kind = Kind.Rim, start = 0.4f, sweep = 5.9f, from = 0.95f, to = 0.97f, width = 0.07f, alpha = 0.9f, tint = 0.85f, spin = 0.7f },
            new Stroke { kind = Kind.Rim, start = 2.5f, sweep = 5.6f, from = 1.0f, to = 0.99f, width = 0.05f, alpha = 0.85f, tint = 0.8f, spin = -0.5f },
            new Stroke { kind = Kind.Rim, start = 4.6f, sweep = 5.2f, from = 1.04f, to = 1.02f, width = 0.035f, alpha = 0.75f, tint = 0.9f, spin = 0.9f },
            new Stroke { kind = Kind.Swirl, start = 0.3f, sweep = 2.4f, from = 0.98f, to = 0.5f, width = 0.5f, alpha = WashAlpha, tint = 1.04f, spin = 1f },
            new Stroke { kind = Kind.Swirl, start = 1.5f, sweep = 1.8f, from = 0.97f, to = 0.68f, width = 0.32f, alpha = WashAlpha, tint = 0.95f, spin = 1f },
            new Stroke { kind = Kind.Swirl, start = 2.7f, sweep = 2.6f, from = 0.98f, to = 0.42f, width = 0.44f, alpha = WashAlpha, tint = 1.06f, spin = 1f },
            new Stroke { kind = Kind.Swirl, start = 4.1f, sweep = 2.0f, from = 0.97f, to = 0.62f, width = 0.36f, alpha = WashAlpha, tint = 0.97f, spin = 1f },
            new Stroke { kind = Kind.Swirl, start = 5.2f, sweep = 2.2f, from = 0.98f, to = 0.55f, width = 0.4f, alpha = WashAlpha, tint = 1.02f, spin = 1f },
        };

        /// <summary>How far (rad) a swirling flame's end winds on as it curls up inside the sphere.</summary>
        public const float CurlIn = 1.2f;

        readonly Mesh mesh;
        readonly GameObject meshObject;
        readonly Vector3[] verts;
        readonly Color[] colors;

        public VeilShieldOrb(Material material)
        {
            int per = Samples * 2, n = Strokes.Length;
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
                    float u = 0.9f * i / (Samples - 1);
                    uvs[v] = new Vector2(u, 0f); uvs[v + 1] = new Vector2(u, 1f);
                    normals[v] = normals[v + 1] = Vector3.back;
                    // (the swirls are ribbons of ink with a crisp edge, as the concept's - as loose wash they were clouds;
                    // half set, a stroke takes the weapons' crisp edge and keeps some of the wash)
                    data[v] = data[v + 1] = new Vector2(Strokes[w].kind == Kind.Swirl ? SwirlSet : 0f, 0.13f * w + 0.07f);
                    // the wide wash of the painted strokes for the body and the swirls, the narrower ribbon for the rim
                    rows[v] = rows[v + 1] = Strokes[w].kind == Kind.Rim ? new Vector2(1f, 4f) : new Vector2(0f, 2f);
                    if (i == Samples - 1) continue;
                    tris[t++] = v; tris[t++] = v + 2; tris[t++] = v + 1;
                    tris[t++] = v + 1; tris[t++] = v + 2; tris[t++] = v + 3;
                }
            mesh = new Mesh { name = "VeilShieldOrb" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetUVs(1, data);
            mesh.SetUVs(2, rows);
            mesh.triangles = tris;
            meshObject = new GameObject("VeilShieldOrb");
            meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = meshObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            meshObject.SetActive(false);
        }

        public void Destroy()
        {
            if (meshObject != null) Object.Destroy(meshObject);
            if (mesh != null) Object.Destroy(mesh);
        }

        /// <summary>Lays the sphere round <paramref name="centre"/>, <paramref name="radius"/> m round, at
        /// <paramref name="shown"/> (0..1, how far the shield has set), turning the way <paramref name="facing"/> turns.</summary>
        public void Update(Vector3 centre, float radius, float facing, float time, float shown)
        {
            if (shown <= 0.001f) { if (meshObject.activeSelf) meshObject.SetActive(false); return; }
            if (!meshObject.activeSelf) meshObject.SetActive(true);
            int per = Samples * 2;
            float dir = facing < 0f ? -1f : 1f;
            for (int w = 0; w < Strokes.Length; w++)
            {
                var st = Strokes[w];
                float turn = time * Spin * st.spin * dir;
                bool closed = st.kind == Kind.Body;
                for (int i = 0; i < Samples; i++)
                {
                    float u = (float)i / (Samples - 1);
                    bool swirl = st.kind == Kind.Swirl;
                    // a swirling flame leaves the rim, sweeps round and in, and its end curls up tight inside
                    float a = st.start + turn + (st.sweep * u + (swirl ? CurlIn * u * u * u : 0f)) * dir;
                    float r = radius * Mathf.Lerp(st.from, st.to, swirl ? Mathf.SmoothStep(0f, 1f, u) : u) * Mathf.Lerp(0.6f, 1f, shown);
                    if (swirl) r *= 1f - 0.25f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, u));
                    // (a breath of the ink: it swells and settles as it turns)
                    r *= 1f + (st.kind == Kind.Rim ? 0.012f : 0.04f) * Mathf.Sin(time * 1.3f + w * 1.7f + u * 3f);
                    // (the body and the swirls lie behind him, as the concept's: he stands dark inside the sphere - in
                    // front of him they dyed his head and his arm red)
                    float depth = st.kind == Kind.Body ? BehindHim + 0.3f : st.kind == Kind.Rim ? -0.08f : BehindHim + 0.015f * (w - 4);
                    Vector3 c = centre + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, depth);
                    Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    float ends = Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)));
                    // a closed ring runs on round past its start and fades out over it (no seam); the others taper to
                    // a point at both ends
                    float shape = closed ? 1f : Mathf.Pow(ends, st.kind == Kind.Rim ? 0.25f : 0.6f);
                    // (a flame: broad where it leaves the rim, running out to a fine point at its curl)
                    if (swirl) shape = Mathf.Pow(1f - u, 0.8f) * Mathf.SmoothStep(0f, 1f, u / 0.1f);
                    float wd = st.width * radius * 0.5f * shape * (st.kind == Kind.Swirl ? 0.6f : 1f) + 0.004f;   // (the concept's swirls: slim ribbons)
                    if (st.kind == Kind.Rim) wd = st.width * 0.5f * shape + 0.003f;
                    int v = w * per + i * 2;
                    verts[v] = c + radial * wd;
                    verts[v + 1] = c - radial * wd;
                    float fade = closed ? Mathf.Clamp01(Mathf.Min(u, 1f - u) / 0.06f) : ends;
                    if (swirl) fade = Mathf.SmoothStep(0f, 1f, u / 0.1f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1f, u)));
                    colors[v] = colors[v + 1] = new Color(st.tint, st.tint * 0.93f, st.tint * 0.93f, st.alpha * shown * fade);
                }
            }
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.RecalculateBounds();
        }
    }
}
