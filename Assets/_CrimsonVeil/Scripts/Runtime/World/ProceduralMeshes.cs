using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.World
{
    /// <summary>
    /// Code-generated meshes for the grey-box-to-art pass: round arches, grass clumps,
    /// tattered banners and branching trees. Deterministic per seed.
    /// </summary>
    public static partial class ProceduralMeshes
    {
        sealed class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            /// <summary>uv2.y is the wind weight read by the Silhouette shader (defaults to uv).</summary>
            public readonly List<Vector2> uv2 = new List<Vector2>();
            /// <summary>Per-vertex tone (masonry: stones vary, mortar is dark), read by the Silhouette shader.</summary>
            public readonly List<Color> col = new List<Color>();
            /// <summary>Tone given to vertices added from now on.</summary>
            public Color tint = Color.white;
            public readonly List<int>[] tris;

            public Builder(int submeshes)
            {
                tris = new List<int>[submeshes];
                for (int i = 0; i < submeshes; i++) tris[i] = new List<int>();
            }

            public int Vert(Vector3 p, Vector3 normal, Vector2 texcoord) => Vert(p, normal, texcoord, texcoord);

            public int Vert(Vector3 p, Vector3 normal, Vector2 texcoord, Vector2 wind)
            {
                v.Add(p); n.Add(normal); uv.Add(texcoord); uv2.Add(wind); col.Add(tint);
                return v.Count - 1;
            }

            /// <summary>Adds a quad, fixing the winding so it faces <paramref name="normal"/>.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, int sub = 0)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f)
                {
                    (b, d) = (d, b);
                    (ub, ud) = (ud, ub);
                }
                int i0 = Vert(a, normal, ua), i1 = Vert(b, normal, ub), i2 = Vert(c, normal, uc), i3 = Vert(d, normal, ud);
                var t = tris[sub];
                t.Add(i0); t.Add(i1); t.Add(i2);
                t.Add(i0); t.Add(i2); t.Add(i3);
            }

            public void Tri(int a, int b, int c, int sub = 0)
            {
                var t = tris[sub];
                t.Add(a); t.Add(b); t.Add(c);
            }

            /// <summary>Removes every triangle whose centroid satisfies <paramref name="remove"/>.</summary>
            public void Clip(System.Func<Vector3, bool> remove)
            {
                foreach (var t in tris)
                {
                    var kept = new List<int>(t.Count);
                    for (int i = 0; i < t.Count; i += 3)
                    {
                        var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                        if (remove(c)) continue;
                        kept.Add(t[i]); kept.Add(t[i + 1]); kept.Add(t[i + 2]);
                    }
                    t.Clear();
                    t.AddRange(kept);
                }
            }

            public void Box(Vector3 center, Vector3 size, Quaternion rotation, int sub = 0)
            {
                Vector3 h = size * 0.5f;
                Vector3 P(float x, float y, float z) => center + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
                Vector3[] n = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (var dir in n)
                {
                    Vector3 a = Mathf.Abs(dir.y) > 0.5f ? Vector3.right : Vector3.up;
                    Vector3 bAxis = Vector3.Cross(dir, a);
                    Vector3 c0 = dir + a + bAxis, c1 = dir + a - bAxis, c2 = dir - a - bAxis, c3 = dir - a + bAxis;
                    Quad(P(c0.x, c0.y, c0.z), P(c1.x, c1.y, c1.z), P(c2.x, c2.y, c2.z), P(c3.x, c3.y, c3.z), rotation * dir,
                        new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), sub);
                }
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetUVs(0, uv);
                mesh.SetUVs(1, uv2);
                mesh.SetColors(col);
                mesh.subMeshCount = tris.Length;
                for (int i = 0; i < tris.Length; i++) mesh.SetTriangles(tris[i], i);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // ------------------------------------------------------------------ Arch

        /// <summary>
        /// Round arch: two pillars and a semicircular opening. Base at y = 0, centred on x, depth along z.
        /// </summary>
        public static Mesh Arch(float span, float pillarWidth, float springHeight, float crown, float depth, int segments = 16)
            => Arch(span, pillarWidth, springHeight, crown, depth, 0f, 0, segments);

        /// <summary>
        /// Round arch, optionally ruined: <paramref name="breakAmount"/> (0..1) removes a jagged chunk from
        /// the top corner (side chosen by <paramref name="seed"/>). Geometry is finely subdivided so the
        /// break follows a ragged line.
        /// </summary>
        public static Mesh Arch(float span, float pillarWidth, float springHeight, float crown, float depth, float breakAmount, int seed, int segments = 16)
        {
            var mesh = BuildArch(span, pillarWidth, springHeight, crown, depth, segments, out var builder, seed);
            if (breakAmount <= 0.001f) return mesh;

            float r = span * 0.5f, R = r + pillarWidth, H = springHeight + r + crown;
            float side = (seed & 1) == 0 ? 1f : -1f;
            var n = new Vector2(side, 1.3f).normalized;
            var corner = new Vector2(side * R, H);
            var p0 = corner - n * (Mathf.Clamp01(breakAmount) * (R + H) * 0.55f);
            float ox = seed * 3.17f, oy = seed * 1.91f;
            builder.Clip(c =>
            {
                float jag = (Mathf.PerlinNoise(c.x * 1.7f + ox, c.y * 1.7f + oy) - 0.5f) * 1.1f;
                return Vector2.Dot(new Vector2(c.x, c.y) - p0, n) + jag > 0f;
            });
            return builder.ToMesh("ArchRuined");
        }

        static Mesh BuildArch(float span, float pillarWidth, float springHeight, float crown, float depth, int segments, out Builder b, int seed = 0)
        {
            float r = span * 0.5f;
            float R = r + pillarWidth;
            float H = springHeight + r + crown;
            float hz = depth * 0.5f;
            b = new Builder(1);
            var bb = b;
            const float piece = 0.45f; // subdivision length so ruins can break raggedly

            // Outline with the solid on the left (counter-clockwise).
            var loop = new List<Vector2> { new Vector2(-R, 0f), new Vector2(-r, 0f), new Vector2(-r, springHeight) };
            for (int k = 1; k < segments; k++)
            {
                float a = Mathf.PI * (1f - (float)k / segments);
                loop.Add(new Vector2(Mathf.Cos(a) * r, springHeight + Mathf.Sin(a) * r));
            }
            loop.Add(new Vector2(r, springHeight));
            loop.Add(new Vector2(r, 0f));
            loop.Add(new Vector2(R, 0f));
            loop.Add(new Vector2(R, H));
            loop.Add(new Vector2(-R, H));

            Vector2 UV(Vector2 p) => new Vector2((p.x + R) / (2f * R), p.y / H);

            // Side walls (extrude every outline edge).
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2 p = loop[i], q = loop[(i + 1) % loop.Count];
                Vector2 d = q - p;
                if (d.sqrMagnitude < 1e-8f) continue;
                var normal = new Vector3(d.y, -d.x, 0f).normalized;
                int parts = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / piece));
                for (int k = 0; k < parts; k++)
                {
                    Vector2 s0 = Vector2.Lerp(p, q, (float)k / parts), s1 = Vector2.Lerp(p, q, (float)(k + 1) / parts);
                    b.Quad(new Vector3(s0.x, s0.y, -hz), new Vector3(s1.x, s1.y, -hz), new Vector3(s1.x, s1.y, hz), new Vector3(s0.x, s0.y, hz),
                        normal, UV(s0), UV(s1), UV(s1), UV(s0));
                }
            }

            // Front and back faces: pillars + ring between intrados and outer rectangle.
            void Face(float z, Vector3 normal)
            {
                Rect(-R, 0f, -r, springHeight);
                Rect(r, 0f, R, springHeight);

                float cornerAngle = Mathf.Atan2(H - springHeight, R);
                var angles = new List<float>();
                for (int k = 0; k <= segments; k++) angles.Add(Mathf.PI * (1f - (float)k / segments));
                angles.Add(cornerAngle);
                angles.Add(Mathf.PI - cornerAngle);
                angles.Sort((x, y) => y.CompareTo(x));

                for (int k = 0; k < angles.Count - 1; k++)
                {
                    Vector2 i0 = Inner(angles[k]), i1 = Inner(angles[k + 1]);
                    Vector2 o0 = Outer(angles[k]), o1 = Outer(angles[k + 1]);
                    int parts = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Vector2.Distance(i0, o0), Vector2.Distance(i1, o1)) / piece));
                    for (int m = 0; m < parts; m++)
                    {
                        float t0 = (float)m / parts, t1 = (float)(m + 1) / parts;
                        Vector2 a0 = Vector2.Lerp(i0, o0, t0), a1 = Vector2.Lerp(i0, o0, t1);
                        Vector2 c0 = Vector2.Lerp(i1, o1, t0), c1 = Vector2.Lerp(i1, o1, t1);
                        bb.Quad(new Vector3(a0.x, a0.y, z), new Vector3(a1.x, a1.y, z), new Vector3(c1.x, c1.y, z), new Vector3(c0.x, c0.y, z),
                            normal, UV(a0), UV(a1), UV(c1), UV(c0));
                    }
                }

                void Rect(float x0, float y0, float x1, float y1)
                {
                    int rows = Mathf.Max(1, Mathf.CeilToInt((y1 - y0) / piece));
                    for (int m = 0; m < rows; m++)
                    {
                        float ya = Mathf.Lerp(y0, y1, (float)m / rows), yb = Mathf.Lerp(y0, y1, (float)(m + 1) / rows);
                        bb.Quad(new Vector3(x0, ya, z), new Vector3(x1, ya, z), new Vector3(x1, yb, z), new Vector3(x0, yb, z),
                            normal, UV(new Vector2(x0, ya)), UV(new Vector2(x1, ya)), UV(new Vector2(x1, yb)), UV(new Vector2(x0, yb)));
                    }
                }
            }

            Vector2 Inner(float a) => new Vector2(Mathf.Cos(a) * r, springHeight + Mathf.Sin(a) * r);
            Vector2 Outer(float a)
            {
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                float tx = Mathf.Abs(c) > 1e-5f ? R / Mathf.Abs(c) : float.MaxValue;
                float ty = s > 1e-5f ? (H - springHeight) / s : float.MaxValue;
                float t = Mathf.Min(tx, ty);
                return new Vector2(c * t, springHeight + s * t);
            }

            // The front face is the mortar bed the dressed stones sit in: darker, so every joint reads.
            b.tint = Mortar;
            Face(-hz, Vector3.back);
            b.tint = Color.white;
            Face(hz, Vector3.forward);
            ArchMasonry(b, r, pillarWidth, springHeight, H, hz, seed);
            b.tint = Color.white;
            return b.ToMesh("Arch");
        }

        /// <summary>
        /// Carved detail on the camera side of an arch (key art): a ring of wedge voussoirs with a keystone,
        /// impost cornices and plinths on the piers, staggered ashlar courses with recessed joints, a top
        /// cornice and ivy hanging from the ring and the crown. All of it stands proud of the front face, so
        /// the stone relief shading draws every block.
        /// </summary>
        static void ArchMasonry(Builder b, float r, float pillarWidth, float spring, float H, float hz, int seed)
        {
            var rnd = new System.Random(seed * 7919 + 13);
            float Rn(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            float u = pillarWidth / 0.8f;              // unit: 1 at Near scale
            float R = r + pillarWidth;
            float z = -hz;                             // front face
            float ring = Mathf.Max(0.12f, Mathf.Min(Mathf.Min(pillarWidth * 0.8f, r * 0.45f), H - spring - r - 0.06f));

            // Voussoirs: an odd number of equal wedges set tight, every joint radial (pointing at the arch's centre),
            // the same thin joint as the coursed stone; the keystone at the crown a little longer and prouder.
            float joint = 0.04f * u;
            int count = Mathf.Max(9, Mathf.RoundToInt(Mathf.PI * (r + ring * 0.5f) / (0.42f * u)) | 1);
            float gap = joint * 0.5f / (r + ring * 0.5f);   // half a joint (radians) at each side of a wedge
            float extr = Mathf.Min(r + ring, H - spring - 0.02f);
            float keyOuter = Mathf.Min(r + ring * 1.3f, H - spring - 0.02f);
            float keyHalf = keyOuter * Mathf.Sin(Mathf.PI / count * 0.5f) + joint;
            for (int k = 0; k < count; k++)
            {
                float a0 = Mathf.PI * k / count + gap, a1 = Mathf.PI * (k + 1) / count - gap;
                bool key = k == count / 2;
                float outer = key ? keyOuter : extr;
                float proud = (key ? 0.14f : Rn(0.07f, 0.09f)) * u;
                Vector2 P(float rad, float a) => new Vector2(Mathf.Cos(a) * rad, spring + Mathf.Sin(a) * rad);
                float b0 = Mathf.PI - a1, b1 = Mathf.PI - a0;
                b.tint = StoneTone(rnd, key ? 1.1f : 1f);
                StoneQuad(b, new[] { P(r, b0), P(r, b1), P(outer, b1), P(outer, b0) }, z, proud, 0.025f * u);
            }
            b.tint = StoneTone(rnd, 1.05f);
            // The extrados (the arch's outer curve, with the keystone standing up out of it): spandrel stones are cut to it.
            float Extrados(float x)
            {
                float re = extr + joint;
                float y = Mathf.Abs(x) < re ? spring + Mathf.Sqrt(re * re - x * x) : float.NegativeInfinity;
                if (Mathf.Abs(x) < keyHalf) y = Mathf.Max(y, spring + keyOuter + joint);
                return y;
            }

            // Piers: plinth, ashlar courses, impost cornice.
            foreach (float side in new[] { -1f, 1f })
            {
                float x0 = side < 0 ? -R : r, x1 = side < 0 ? -r : R, cx = (x0 + x1) * 0.5f, w = x1 - x0;
                Slab(b, cx, 0.25f * u, w + 0.22f * u, 0.5f * u, z, 0.14f * u);                          // plinth
                Slab(b, cx, 0.58f * u, w + 0.12f * u, 0.12f * u, z, 0.09f * u);                          // plinth moulding
                Slab(b, cx, spring - 0.05f * u, w + 0.3f * u, 0.18f * u, z, 0.16f * u);                  // impost
                Slab(b, cx, spring - 0.22f * u, w + 0.14f * u, 0.12f * u, z, 0.1f * u);
                Courses(b, rnd, x0, x1, 0.7f * u, spring - 0.3f * u, z, u);
            }

            // Spandrels: full courses right across, each stone that meets the arch cut to its extrados, so the
            // coursing closes onto the voussoirs with an ordinary joint — no voids round the arch.
            float y = spring + 0.02f * u, ch = 0.42f * u;
            int row = 0;
            while (y + ch < H - 0.35f * u)
            {
                StoneRow(b, rnd, -R, R, y, Mathf.Min(ch, H - 0.35f * u - y), z, u, row, Extrados);
                y += ch; row++;
            }
            Slab(b, 0f, H - 0.12f * u, 2f * R + 0.3f * u, 0.24f * u, z, 0.18f * u);                      // cornice
            for (float x = -R; x < R - 0.2f * u; x += 0.5f * u)                                           // dentils
                Slab(b, x + 0.2f * u, H - 0.32f * u, 0.2f * u, 0.14f * u, z, 0.1f * u);

            // Ivy: strands with leaves hanging from the ring and the cornice (darker than the stone).
            b.tint = new Color(0.5f, 0.5f, 0.5f, 1f);
            int strands = 3 + rnd.Next(4);
            for (int s = 0; s < strands; s++)
            {
                bool fromRing = rnd.NextDouble() < 0.6;
                float x = fromRing ? Rn(-r * 0.8f, r * 0.8f) : Rn(-R, R);
                float top = fromRing ? spring + Mathf.Sqrt(Mathf.Max(0f, r * r - x * x)) : H - 0.2f * u;
                float len = Rn(0.8f, fromRing ? 2.6f : 3.4f) * u;
                Vine(b, rnd, new Vector3(x, top, z - 0.2f * u), len, u);
            }
        }

        /// <summary>Wedge stone between radii r0..r1 and angles a0..a1 around (0, spring), standing proud by <paramref name="proud"/>.</summary>
        static void Wedge(Builder b, float spring, float r0, float r1, float a0, float a1, float z, float proud)
        {
            Vector3 P(float rad, float a, float zz) => new Vector3(Mathf.Cos(a) * rad, spring + Mathf.Sin(a) * rad, zz);
            float zf = z - proud;
            Vector3 i0 = P(r0, a0, zf), i1 = P(r0, a1, zf), o1 = P(r1, a1, zf), o0 = P(r1, a0, zf);
            b.Quad(i0, i1, o1, o0, Vector3.back, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            // Sides back to the wall, each facing away from the stone's centre.
            var centre = (i0 + i1 + o1 + o0) * 0.25f;
            void Side(Vector3 p, Vector3 q)
            {
                var pb = new Vector3(p.x, p.y, z); var qb = new Vector3(q.x, q.y, z);
                var e = q - p;
                var nrm = new Vector3(e.y, -e.x, 0f).normalized;
                var outward = (p + q) * 0.5f - centre;
                if (Vector3.Dot(nrm, new Vector3(outward.x, outward.y, 0f)) < 0f) nrm = -nrm;
                b.Quad(p, q, qb, pb, nrm, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
            Side(i0, i1); Side(i1, o1); Side(o1, o0); Side(o0, i0);
        }

        /// <summary>A box standing proud of the wall plane z, centred at (cx, cy).</summary>
        static void Slab(Builder b, float cx, float cy, float w, float h, float z, float proud)
            => b.Box(new Vector3(cx, cy, z - proud * 0.5f + 0.01f), new Vector3(w, h, proud + 0.02f), Quaternion.identity);

        /// <summary>
        /// A dressed stone standing proud of the wall plane z with chamfered front edges: the 45° chamfers face
        /// the camera, so the top one catches the moon and the bottom/left ones fall into shade — each block
        /// reads clearly inside a flat silhouette.
        /// </summary>
        static void Stone(Builder b, Vector2 c, float w, float h, float z, float proud, float bevel, float tiltDeg = 0f)
        {
            var rot = Quaternion.Euler(0f, 0f, tiltDeg);
            Vector2 R(float x, float y) { var p = rot * new Vector3(x, y, 0f); return c + new Vector2(p.x, p.y); }
            float hx = w * 0.5f, hy = h * 0.5f;
            StoneQuad(b, new[] { R(-hx, -hy), R(hx, -hy), R(hx, hy), R(-hx, hy) }, z, proud, Mathf.Min(bevel, w * 0.3f, h * 0.3f));
        }

        /// <summary>Mortar between the stones: dark, so the joints read.</summary>
        static readonly Color Mortar = new Color(0.55f, 0.55f, 0.56f, 1f);

        /// <summary>Each dressed stone a slightly different shade (weathering), around <paramref name="bias"/>.</summary>
        static Color StoneTone(System.Random rnd, float bias)
        {
            float v = bias * (0.88f + (float)rnd.NextDouble() * 0.24f);
            return new Color(v, v, v * 1.01f, 1f);
        }

        /// <summary>
        /// A dressed stone over any convex quad (bl, br, tr, tl) standing proud of the wall plane z, its front
        /// edges chamfered towards the camera (moonlit top chamfer, shaded bottom and sides).
        /// </summary>
        static void StoneQuad(Builder b, Vector2[] q, float z, float proud, float bevel) => StonePoly(b, q, z, proud, bevel);

        /// <summary>
        /// A stone of course height cut to an arch's extrados: the part of the rectangle (centre, w × h) below
        /// the curve is trimmed away along it. Null when the stone does not meet the arch (lay it plain);
        /// an empty list when too little of it is left to be worth laying.
        /// </summary>
        public static List<Vector2> CutToExtrados(Vector2 c, float w, float h, System.Func<float, float> extrados)
        {
            float x0 = c.x - w * 0.5f, x1 = c.x + w * 0.5f, y0 = c.y - h * 0.5f, y1 = c.y + h * 0.5f;
            bool touches = false;
            for (int i = 0; i <= 8 && !touches; i++) touches = extrados(Mathf.Lerp(x0, x1, i / 8f)) > y0;
            if (!touches) return null;
            var pts = new List<Vector2>();
            const int n = 10;
            for (int i = 0; i < n; i++) pts.Add(new Vector2(Mathf.Lerp(x0, x1, (float)i / n), y0));   // bottom, left → right
            for (int i = 0; i < 3; i++) pts.Add(new Vector2(x1, Mathf.Lerp(y0, y1, (float)i / 3)));  // right side up
            pts.Add(new Vector2(x1, y1)); pts.Add(new Vector2(x0, y1));                             // top
            for (int i = 2; i >= 1; i--) pts.Add(new Vector2(x0, Mathf.Lerp(y0, y1, (float)i / 3)));  // left side down
            var cut = new List<Vector2>();
            foreach (var p in pts)
            {
                float e = extrados(p.x);
                var q = p.y < e ? new Vector2(p.x, Mathf.Min(e, y1)) : p;
                if (cut.Count == 0 || (cut[cut.Count - 1] - q).sqrMagnitude > 1e-6f) cut.Add(q);
            }
            if (cut.Count > 2 && (cut[0] - cut[cut.Count - 1]).sqrMagnitude < 1e-6f) cut.RemoveAt(cut.Count - 1);
            float area = 0f;
            for (int i = 0; i < cut.Count; i++) { var p = cut[i]; var q = cut[(i + 1) % cut.Count]; area += p.x * q.y - q.x * p.y; }
            return Mathf.Abs(area) * 0.5f < w * h * 0.3f ? new List<Vector2>() : cut;
        }

        /// <summary>
        /// A dressed stone over a polygon (a quad, a wedge, a stone cut to an arch) standing proud of the wall
        /// plane z, its front edges chamfered towards the camera (moonlit top chamfer, shaded bottom and sides).
        /// </summary>
        static void StonePoly(Builder b, IList<Vector2> q, float z, float proud, float bevel)
        {
            int count = q.Count;
            bevel = Mathf.Min(bevel, proud * 0.9f);
            Vector2 centre = Vector2.zero;
            foreach (var p in q) centre += p;
            centre /= count;
            float zf = z - proud, zb = zf + bevel, zw = z + 0.01f;
            var f = new Vector3[count]; var o = new Vector3[count]; var w = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 inward = centre - q[i];
                float d = inward.magnitude;
                Vector2 fi = d > 1e-5f ? q[i] + inward / d * Mathf.Min(bevel * 1.41f, d * 0.45f) : q[i];
                f[i] = new Vector3(fi.x, fi.y, zf);
                o[i] = new Vector3(q[i].x, q[i].y, zb);
                w[i] = new Vector3(q[i].x, q[i].y, zw);
            }
            Vector2 U = Vector2.zero;
            if (count == 4) b.Quad(f[0], f[1], f[2], f[3], Vector3.back, U, U, U, U);
            else
            {
                // Front face as a fan round the centre (the outline may curve inwards along an arch).
                int cIdx = b.Vert(new Vector3(centre.x, centre.y, zf), Vector3.back, U);
                int first = b.v.Count;
                for (int i = 0; i < count; i++) b.Vert(f[i], Vector3.back, U);
                for (int i = 0; i < count; i++)
                {
                    int i0 = first + i, i1 = first + (i + 1) % count;
                    var face = Vector3.Cross(b.v[i0] - b.v[cIdx], b.v[i1] - b.v[cIdx]);
                    if (Vector3.Dot(face, Vector3.back) >= 0f) b.Tri(cIdx, i0, i1); else b.Tri(cIdx, i1, i0);
                }
            }
            for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                Vector2 e = q[j] - q[i];
                var outward2 = new Vector2(e.y, -e.x).normalized;
                if (Vector2.Dot(outward2, (q[i] + q[j]) * 0.5f - centre) < 0f) outward2 = -outward2;
                var outward = new Vector3(outward2.x, outward2.y, 0f);
                b.Quad(f[i], f[j], o[j], o[i], (outward + Vector3.back).normalized, U, U, U, U);  // chamfer
                b.Quad(o[i], o[j], w[j], w[i], outward, U, U, U, U);                             // side down to the wall
            }
        }

        static void Courses(Builder b, System.Random rnd, float x0, float x1, float y0, float y1, float z, float u)
        {
            float ch = 0.42f * u;
            int row = 0;
            for (float y = y0; y + ch * 0.6f < y1; y += ch, row++)
                StoneRow(b, rnd, x0, x1, y, Mathf.Min(ch, y1 - y), z, u, row);
        }

        /// <summary>One course of ashlar between x0..x1, joints staggered every other row, stones slightly uneven.</summary>
        static void StoneRow(Builder b, System.Random rnd, float x0, float x1, float y, float ch, float z, float u, int row,
                             System.Func<float, float> extrados = null)
        {
            float joint = 0.04f * u;
            float x = x0 + (row % 2 == 1 ? 0.3f * u : 0f);
            if (x > x0 + 0.05f) Lay(x0, x);
            while (x < x1 - 0.05f)
            {
                float w = (0.55f + (float)rnd.NextDouble() * 0.5f) * u;
                float xe = Mathf.Min(x1, x + w);
                if (x1 - xe < 0.25f * u) xe = x1;
                Lay(x, xe);
                x = xe;
            }
            void Lay(float a, float c)
            {
                if (c - a < joint * 2f) return;
                float proud = (0.06f + (float)rnd.NextDouble() * 0.05f) * u;
                float sag = (float)rnd.NextDouble() * 0.02f * u;
                var keep = b.tint;
                b.tint = StoneTone(rnd, 1f);
                float tilt = ((float)rnd.NextDouble() - 0.5f) * 1.6f;
                var c0 = new Vector2((a + c) * 0.5f, y + ch * 0.5f - sag);
                float w = c - a - joint, h = ch - joint;
                if (extrados != null && CutToExtrados(c0, w, h, extrados) is List<Vector2> cut)
                {
                    if (cut.Count >= 3) StonePoly(b, cut, z, proud, 0.035f * u);
                }
                else Stone(b, c0, w, h, z, proud, 0.035f * u, tilt);
                b.tint = keep;
            }
        }

        /// <summary>Ivy strand hanging from <paramref name="top"/>: a thin swaying ribbon with alternating leaves.</summary>
        static void Vine(Builder b, System.Random rnd, Vector3 top, float len, float u)
        {
            const int segs = 8;
            float curl = ((float)rnd.NextDouble() - 0.5f) * 0.6f * u;
            float w = 0.035f * u;
            int pl = -1, pr = -1;
            for (int s = 0; s <= segs; s++)
            {
                float t = (float)s / segs;
                var c = top + new Vector3(curl * Mathf.Sin(t * 3f), -len * t, 0f);
                float half = w * (1f - t * 0.7f);
                int l = b.Vert(c + Vector3.left * half, Vector3.back, new Vector2(0f, t));
                int rr = b.Vert(c + Vector3.right * half, Vector3.back, new Vector2(1f, t));
                // Hanging downwards, so the winding is the reverse of an upright grass blade (front faces -z).
                if (s > 0) { b.Tri(pl, rr, l); b.Tri(pl, pr, rr); }
                pl = l; pr = rr;
                if (s > 0 && s < segs)
                {
                    float dir = s % 2 == 0 ? 1f : -1f, leaf = (0.16f - 0.06f * t) * u;
                    var a = b.Vert(c, Vector3.back, Vector2.zero);
                    var p1 = b.Vert(c + new Vector3(dir * leaf * 0.5f, leaf * 0.45f, 0f), Vector3.back, Vector2.zero);
                    var p2 = b.Vert(c + new Vector3(dir * leaf, -leaf * 0.1f, 0f), Vector3.back, Vector2.zero);
                    var p3 = b.Vert(c + new Vector3(dir * leaf * 0.45f, -leaf * 0.4f, 0f), Vector3.back, Vector2.zero);
                    if (dir > 0f) { b.Tri(a, p1, p2); b.Tri(a, p2, p3); }
                    else { b.Tri(a, p2, p1); b.Tri(a, p3, p2); } // mirrored leaf: flip to keep facing the camera
                }
            }
        }

        // ------------------------------------------------------------------ Rubble & urns

        /// <summary>Pile of tumbled stone blocks resting on y = 0.</summary>
        public static Mesh Rubble(int seed, int blocks, float width, float maxSize)
        {
            var rnd = new System.Random(seed);
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            var b = new Builder(1);
            for (int i = 0; i < blocks; i++)
            {
                float x = R(-0.5f, 0.5f) * width;
                // bigger blocks in the middle, smaller towards the edges
                float s = maxSize * R(0.35f, 1f) * (1f - Mathf.Abs(x) / width);
                var size = new Vector3(s * R(0.8f, 1.6f), s * R(0.5f, 1f), s * R(0.7f, 1.2f));
                var rot = Quaternion.Euler(R(-12f, 12f), R(-30f, 30f), R(-35f, 35f));
                b.Box(new Vector3(x, size.y * 0.35f, R(-0.3f, 0.3f)), size, rot);
            }
            return b.ToMesh("Rubble");
        }

        /// <summary>Surface of revolution around +y from a (radius, height) profile.</summary>
        public static Mesh Lathe(IReadOnlyList<Vector2> profile, int sides = 16, string name = "Lathe")
        {
            var b = new Builder(1);
            LatheInto(b, profile, sides, null);
            return b.ToMesh(name);
        }

        /// <summary>
        /// Lathe into a builder. <paramref name="radiusScale"/>(angle, ring) may carve the surface (column flutes,
        /// gadrooned urns): faces then take their real normals, so the relief shading draws every groove.
        /// </summary>
        static void LatheInto(Builder b, IReadOnlyList<Vector2> profile, int sides, System.Func<float, int, float> radiusScale)
        {
            Vector3 D(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            float S(float a, int ring) => radiusScale != null ? radiusScale(a, ring) : 1f;
            for (int i = 0; i < profile.Count - 1; i++)
            {
                Vector2 p = profile[i], q = profile[i + 1];
                Vector2 edge = q - p;
                var n2 = new Vector2(edge.y, -edge.x).normalized; // outward in the (r, y) plane
                for (int k = 0; k < sides; k++)
                {
                    float a0 = Mathf.PI * 2f * k / sides, a1 = Mathf.PI * 2f * (k + 1) / sides;
                    Vector3 v0 = D(a0) * p.x * S(a0, i) + Vector3.up * p.y, v1 = D(a1) * p.x * S(a1, i) + Vector3.up * p.y;
                    Vector3 v2 = D(a1) * q.x * S(a1, i + 1) + Vector3.up * q.y, v3 = D(a0) * q.x * S(a0, i + 1) + Vector3.up * q.y;
                    Vector3 analytic = (D((a0 + a1) * 0.5f) * n2.x + Vector3.up * n2.y).normalized;
                    Vector3 normal = analytic;
                    if (radiusScale != null)
                    {
                        var real = Vector3.Cross(v3 - v0, v1 - v0);
                        if (real.sqrMagnitude > 1e-10f) normal = Vector3.Dot(real, analytic) >= 0f ? real.normalized : -real.normalized;
                    }
                    b.Quad(v0, v1, v2, v3, normal, new Vector2(0, p.y), new Vector2(1, p.y), new Vector2(1, q.y), new Vector2(0, q.y));
                }
            }
        }

        public static Mesh Urn(int seed, float height = 0.8f)
        {
            var rnd = new System.Random(seed);
            float w = 0.85f + (float)rnd.NextDouble() * 0.4f;
            // Foot ring, gadrooned belly, a raised band at the shoulder, a rolled lip.
            var profile = new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(0.15f, 0f), new Vector2(0.155f, 0.035f), new Vector2(0.135f, 0.05f),
                new Vector2(0.2f, 0.1f), new Vector2(0.25f, 0.18f), new Vector2(0.27f, 0.3f), new Vector2(0.255f, 0.4f),
                new Vector2(0.235f, 0.45f), new Vector2(0.255f, 0.465f), new Vector2(0.255f, 0.49f), new Vector2(0.215f, 0.505f),
                new Vector2(0.16f, 0.56f), new Vector2(0.11f, 0.62f), new Vector2(0.1f, 0.7f), new Vector2(0.15f, 0.755f),
                new Vector2(0.155f, 0.78f), new Vector2(0.13f, 0.8f), new Vector2(0f, 0.8f),
            };
            for (int i = 0; i < profile.Count; i++)
                profile[i] = new Vector2(profile[i].x * w, profile[i].y) * (height / 0.8f);
            int lobes = 10 + rnd.Next(5);
            var b = new Builder(1);
            // Gadroons: vertical lobes swelling the belly (rings 4..7), worn smooth towards the shoulder.
            LatheInto(b, profile, 40, (a, ring) => ring >= 4 && ring <= 7 ? 1f + 0.045f * Mathf.Abs(Mathf.Sin(a * lobes * 0.5f)) * (ring == 7 ? 0.4f : 1f) : 1f);
            return b.ToMesh("Urn");
        }

        // ------------------------------------------------------------------ Grass

        /// <summary>How many pieces a blade of grass is bent from (5 until v0.252.0: its bends showed as kinks).</summary>
        public const int GrassSegments = 8;
        /// <summary>A blade's tone at its root, as a share of its tip's (the tones are vertex colours, read by the
        /// Silhouette shader's _VertexTint): the foot of a clump lies in its own shade.</summary>
        public const float GrassRootTone = 0.2f;
        /// <summary>The tone of a blade's edge turned from the moon, against the lit one's.</summary>
        public const float GrassShadedEdge = 0.55f;

        /// <summary>A blade's tone <paramref name="t"/> of the way up it: dark at the root, lightening fast.</summary>
        public static float GrassToneAt(float t) => Mathf.Lerp(GrassRootTone, 1f, Mathf.Pow(Mathf.Clamp01(t), 0.75f));

        /// <summary>Clump of curved, tapering blades. uv.y = 0 at the root, 1 at the tip (for wind).</summary>
        /// <param name="tone">The whole clump's tone (rows further from the camera are lighter). Every blade has
        /// its own under it, runs from a dark root to a lighter tip, and its edge towards the moon (+x) is lighter
        /// than the other - so a clump reads as blades in the round, not as one black cut-out (v0.252.0).</param>
        /// <param name="edgeTaper">Distance over which blades shrink towards both ends of the clump (0 = hard ends),
        /// so grass thins out naturally at a platform's corners instead of stopping in a straight cut.</param>
        /// <param name="rootDepth">Roots start up to this far below y = 0, so the clump's base is ragged and
        /// overlaps the edge it grows from instead of sitting on it in one straight line.</param>
        public static Mesh Grass(int seed, int blades, float width, Vector2 heightRange, float bladeWidth = 0.05f, float edgeTaper = 0f, float rootDepth = 0f, float tone = 1f)
        {
            var rnd = new System.Random(seed);
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            // (the tones are drawn from their own sequence: the blades stand where they stood before v0.252.0)
            var look = new System.Random(seed * 7919 + 13);
            var b = new Builder(1);
            const int segs = GrassSegments;

            for (int i = 0; i < blades; i++)
            {
                float x0 = R(-width * 0.5f, width * 0.5f);
                float z = R(-0.15f, 0.15f);
                float h = R(heightRange.x, heightRange.y);
                float w = bladeWidth * R(0.6f, 1.4f);
                float root = -R(0f, rootDepth);
                if (edgeTaper > 0f)
                {
                    float edge = Mathf.Clamp01((width * 0.5f - Mathf.Abs(x0)) / edgeTaper);
                    h *= Mathf.Lerp(0.2f, 1f, edge * edge * (3f - 2f * edge));
                }
                h -= root; // a sunk root still reaches the same tip height
                // Blades may lean, but never past the clump's edges (a clump on a platform must not overhang it).
                x0 = Mathf.Clamp(x0, -width * 0.5f + w, width * 0.5f - w);
                float lean = Mathf.Clamp(R(-0.45f, 0.45f) * h, -width * 0.5f - x0 + w, width * 0.5f - x0 - w);
                // one blade in six is dry and pale, the rest darker, each its own
                float own = look.NextDouble() < 0.17 ? 0.88f + 0.12f * (float)look.NextDouble() : 0.5f + 0.34f * (float)look.NextDouble();
                own *= tone;
                Blade(b, new Vector3(x0, root, z), h, w, lean, own, segs);
            }
            b.tint = Color.white;
            return b.ToMesh("Grass");
        }

        /// <summary>One blade into <paramref name="b"/>, bent from <paramref name="segs"/> pieces: its foot, its height
        /// from the foot, its breadth, how far its tip leans along x, its own tone. Two vertices a ring, the left one
        /// (the edge turned from the moon) first; uv.y runs from 0 at the foot to 1 at the tip.</summary>
        static void Blade(Builder b, Vector3 foot, float h, float w, float lean, float own, int segs)
        {
            int prevL = -1, prevR = -1;
            for (int s = 0; s <= segs; s++)
            {
                float t = (float)s / segs;
                var center = new Vector3(foot.x + lean * t * t, foot.y + h * t, foot.z);
                // (full in its lower half, then drawn to a point: a straight taper made short blades wedges)
                float half = w * 0.5f * (1f - Mathf.Pow(t, 1.3f) * 0.97f);
                float lit = own * GrassToneAt(t);
                b.tint = new Color(lit * GrassShadedEdge, lit * GrassShadedEdge, lit * GrassShadedEdge, 1f);
                int l = b.Vert(center + Vector3.left * half, Vector3.back, new Vector2(0f, t));
                b.tint = new Color(lit, lit, lit, 1f);
                int r = b.Vert(center + Vector3.right * half, Vector3.back, new Vector2(1f, t));
                if (s > 0)
                {
                    b.Tri(prevL, l, r);
                    b.Tri(prevL, r, prevR);
                }
                prevL = l; prevR = r;
            }
        }

        // ------------------------------------------------------------------ A field of grass

        /// <summary>How deep under the top a field's blades are rooted (m): in the stone, so none stands on a line
        /// drawn along it. Never seen: a field's blades stand on the top, behind its lip.</summary>
        public const float GrassRootSink = 0.03f;
        /// <summary>The most a joint of a field's blade turns (degrees). A blade is bent from as many pieces as its
        /// lean needs - an upright one from <see cref="GrassFewestSegments"/>, the most leaning from
        /// <see cref="GrassSegments"/> - so the field's many blades cost no more than they must.</summary>
        public const float GrassJointTurn = 6.5f;
        public const int GrassFewestSegments = 4;
        /// <summary>The blades of a tuft: from two to four (three on average).</summary>
        public const int GrassTuftFewest = 2, GrassTuftMost = 4;

        /// <summary>What a field of grass is grown from (<see cref="GrassField"/>). Metres; x and z from the top's middle.</summary>
        public struct GrassPatch
        {
            /// <summary>This piece of the field along the top (a long top is grown in pieces).</summary>
            public float fromX, toX;
            /// <summary>Half the top's breadth: no blade stands or leans past it.</summary>
            public float halfWidth;
            /// <summary>The first and the last roots in depth: behind the front lip, before the back edge.</summary>
            public float frontZ, backZ;
            /// <summary>Tufts to a square metre.</summary>
            public float tufts;
            /// <summary>A tuft's height at the front (the lowest, the tallest); at the back times <see cref="backHeight"/>.</summary>
            public Vector2 height;
            public float backHeight;
            /// <summary>The tones at the front and at the back (the back lighter: the field parts in depth).</summary>
            public float frontTone, backTone;
            /// <summary>Tufts shrink over this distance towards the top's two ends (0 = hard ends).</summary>
            public float edgeTaper;
            /// <summary>Where the hero walks (z), how far to each side of it the grass is lower (0 = nowhere), and how
            /// low (a share of its height): he stands in the grass, his feet not lost in it.</summary>
            public float pathZ, pathHalf, pathHeight;
            public float bladeWidth;
        }

        /// <summary>How many pieces a blade that leans <paramref name="lean"/> over its height <paramref name="h"/>
        /// is bent from, so that no joint of it turns more than <see cref="GrassJointTurn"/>.</summary>
        public static int GrassSegmentsFor(float lean, float h)
        {
            float a = Mathf.Abs(lean) / Mathf.Max(1e-4f, h);
            for (int n = GrassFewestSegments; n < GrassSegments; n++)
                // (the sharpest joint is the first: the blade's curve x = lean * t^2 turns most at its foot)
                if ((Mathf.Atan(3f * a / n) - Mathf.Atan(a / n)) * Mathf.Rad2Deg <= GrassJointTurn) return n;
            return GrassSegments;
        }

        /// <summary>
        /// (v0.253.0, the user: "Ta trava vyrusta divne z boku prostredi. A je si necridka a jen ve trech pruzich.")
        /// The grass of a top: tufts scattered over its whole breadth and depth - one to a cell of an even grid,
        /// anywhere in the cell, so there is no bare patch and no row - each of a few blades that fan out, the outer
        /// ones shorter. Lower and darker at the front, taller and lighter at the back, lower where the hero walks.
        /// Every blade is rooted <see cref="GrassRootSink"/> under y = 0 between <see cref="GrassPatch.frontZ"/> and
        /// <see cref="GrassPatch.backZ"/>: on the top, none out of the front face. The blades as in
        /// <see cref="Grass"/> (uv.y for the wind, tones as vertex colours).
        /// </summary>
        public static Mesh GrassField(int seed, GrassPatch p)
        {
            var rnd = new System.Random(seed);
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            var look = new System.Random(seed * 7919 + 13);
            var b = new Builder(1);
            float hw = p.halfWidth;
            float cell = 1f / Mathf.Sqrt(Mathf.Max(0.01f, p.tufts));
            int nx = Mathf.Max(1, Mathf.RoundToInt((p.toX - p.fromX) / cell)), nz = Mathf.Max(1, Mathf.RoundToInt((p.backZ - p.frontZ) / cell));
            float cx = (p.toX - p.fromX) / nx, cz = (p.backZ - p.frontZ) / nz;
            for (int iz = 0; iz < nz; iz++)
                for (int ix = 0; ix < nx; ix++)
                {
                    float tx = p.fromX + (ix + R(0f, 1f)) * cx, tz = p.frontZ + (iz + R(0f, 1f)) * cz;
                    float f = Mathf.InverseLerp(p.frontZ, p.backZ, tz);
                    float tall = Mathf.Lerp(1f, p.backHeight, f);
                    if (p.pathHalf > 0f) tall *= Mathf.Lerp(p.pathHeight, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Abs(tz - p.pathZ) / p.pathHalf));
                    if (p.edgeTaper > 0f)
                    {
                        float edge = Mathf.Clamp01((hw - Mathf.Abs(tx)) / p.edgeTaper);
                        tall *= Mathf.Lerp(0.2f, 1f, edge * edge * (3f - 2f * edge));
                    }
                    float top = R(p.height.x, p.height.y) * tall;
                    float tone = Mathf.Lerp(p.frontTone, p.backTone, f);
                    int blades = GrassTuftFewest + rnd.Next(GrassTuftMost - GrassTuftFewest + 1);
                    for (int j = 0; j < blades; j++)
                    {
                        float u = (j + 0.5f) / blades * 2f - 1f;   // (across the tuft, -1..1: its outer blades lean out and are shorter)
                        float w = p.bladeWidth * R(0.6f, 1.4f);
                        float h = top * (1f - 0.3f * Mathf.Abs(u)) * R(0.75f, 1f);
                        float x0 = Mathf.Clamp(tx + u * 0.07f + R(-0.02f, 0.02f), -hw + w, hw - w);
                        float z = Mathf.Clamp(tz + R(-0.06f, 0.06f), p.frontZ, p.backZ);
                        float lean = Mathf.Clamp((u * 0.3f + R(-0.2f, 0.2f)) * h, -hw - x0 + w, hw - x0 - w);
                        // one blade in six is dry and pale, the rest darker, each its own
                        float own = look.NextDouble() < 0.17 ? 0.88f + 0.12f * (float)look.NextDouble() : 0.5f + 0.34f * (float)look.NextDouble();
                        Blade(b, new Vector3(x0, -GrassRootSink, z), h + GrassRootSink, w, lean, own * tone, GrassSegmentsFor(lean, h + GrassRootSink));
                    }
                }
            b.tint = Color.white;
            return b.ToMesh("GrassField");
        }

        // ------------------------------------------------------------------ Banner

        /// <summary>Hanging cloth with a torn bottom edge. Top edge at y = 0, uv.y = 1 at the top (pinned).</summary>
        public static Mesh Banner(int seed, float width, float height, int columns = 16, int rows = 22)
        {
            var rnd = new System.Random(seed);
            var b = new Builder(1);
            // Torn hem: each strip of cloth a different length, the middle a long point.
            var lengths = new float[columns + 1];
            float baseLen = 0.62f;
            for (int c = 0; c <= columns; c++)
            {
                float u = (float)c / columns;
                float point = 1f - Mathf.Abs(u - 0.5f) * 2f;                       // longer towards the middle
                lengths[c] = height * Mathf.Clamp01(baseLen + 0.3f * point + 0.14f * ((float)rnd.NextDouble() - 0.4f));
                if (c == columns / 2) lengths[c] = height;
            }
            float foldPhase = (float)rnd.NextDouble() * 6.3f, stainX = (float)rnd.NextDouble() * 10f;

            // The cloth: worn crimson with vertical folds, a dark hem and a woven border at the top, darker selvedges,
            // stains, and a scorched, frayed lower edge. (Tones are vertex colours read by the Silhouette shader.)
            Color Cloth(float u, float y, float len)
            {
                float fold = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 6f + foldPhase + Mathf.Sin(y * 3f) * 0.6f);
                float v = Mathf.Lerp(0.72f, 1.18f, fold);
                if (y < height * 0.05f) v *= 0.55f;                                          // the hem round the rod
                float border = Mathf.Abs(y - height * 0.11f);
                if (border < height * 0.018f) v *= 0.45f;                                    // a woven band
                v *= Mathf.Lerp(0.7f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Min(u, 1f - u) / 0.08f)); // selvedges
                v *= 0.86f + 0.14f * Mathf.PerlinNoise(u * 3.1f + stainX, y / height * 3.7f);     // stains
                float burn = Mathf.SmoothStep(0f, 1f, (y / Mathf.Max(0.01f, len) - 0.72f) / 0.28f);
                v *= Mathf.Lerp(1f, 0.35f, burn);                                            // scorched, frayed end
                return new Color(v, v, v, 1f);
            }

            var idx = new int[columns + 1, rows + 1];
            for (int c = 0; c <= columns; c++)
            for (int r = 0; r <= rows; r++)
            {
                float u = (float)c / columns;
                float t = (float)r / rows;
                float y = lengths[c] * t;
                var p = new Vector3((u - 0.5f) * width * (1f - 0.12f * y / height), -y, 0f);
                b.tint = Cloth(u, y, lengths[c]);
                idx[c, r] = b.Vert(p, Vector3.back, new Vector2(u, 1f - y / height));
            }
            for (int c = 0; c < columns; c++)
            for (int r = 0; r < rows; r++)
            {
                b.Tri(idx[c, r], idx[c + 1, r], idx[c + 1, r + 1]);
                b.Tri(idx[c, r], idx[c + 1, r + 1], idx[c, r + 1]);
            }

            // The emblem: a dark ink sigil on the cloth (a ring round the veil's flame, a blade pointing down,
            // two diamonds), laid just in front of the cloth with the same wind weights so it sways with it.
            float S = width * 0.3f, cy = height * 0.36f;
            b.tint = new Color(0.1f, 0.1f, 0.1f, 1f);
            void Poly(IReadOnlyList<Vector2> outline)
            {
                var tri = Triangulate(outline);
                int start = b.v.Count;
                foreach (var e in outline)
                {
                    float y = cy - e.y * S, x = e.x * S * (1f - 0.12f * y / height);
                    b.Vert(new Vector3(x, -y, -0.006f), Vector3.back, new Vector2(0.5f + x / width, 1f - y / height));
                }
                for (int i = 0; i < tri.Count; i += 3)
                {
                    var face = Vector3.Cross(b.v[start + tri[i + 1]] - b.v[start + tri[i]], b.v[start + tri[i + 2]] - b.v[start + tri[i]]);
                    if (Vector3.Dot(face, Vector3.back) >= 0f) b.Tri(start + tri[i], start + tri[i + 1], start + tri[i + 2]);
                    else b.Tri(start + tri[i], start + tri[i + 2], start + tri[i + 1]);
                }
            }
            // Ring, as a strip of small quads.
            const int seg = 28;
            for (int k = 0; k < seg; k++)
            {
                float a0 = Mathf.PI * 2f * k / seg, a1 = Mathf.PI * 2f * (k + 1) / seg;
                Poly(new[] { new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.8f, new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.8f,
                             new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.95f, new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.95f });
            }
            // The flame of the veil: three tongues rising from a round body.
            var flame = new List<Vector2>();
            for (int k = 0; k <= 10; k++) { float a = Mathf.PI * (1f + k / 10f); flame.Add(new Vector2(Mathf.Cos(a) * 0.32f, -0.12f + Mathf.Sin(a) * 0.3f)); }
            flame.AddRange(new[] { new Vector2(0.3f, 0.02f), new Vector2(0.26f, 0.3f), new Vector2(0.14f, 0.1f), new Vector2(0.05f, 0.62f),
                                   new Vector2(-0.07f, 0.12f), new Vector2(-0.22f, 0.36f), new Vector2(-0.28f, 0.0f) });
            Poly(flame);
            // A blade pointing down from the ring, with a cross-guard.
            Poly(new[] { new Vector2(-0.07f, -0.95f), new Vector2(0.07f, -0.95f), new Vector2(0.0f, -1.75f) });
            Poly(new[] { new Vector2(-0.3f, -0.95f), new Vector2(0.3f, -0.95f), new Vector2(0.3f, -0.85f), new Vector2(-0.3f, -0.85f) });
            // Two diamonds beside the ring.
            foreach (float sx in new[] { -1.25f, 1.25f })
                Poly(new[] { new Vector2(sx, 0.2f), new Vector2(sx + 0.13f, 0f), new Vector2(sx, -0.2f), new Vector2(sx - 0.13f, 0f) });

            // The rod it hangs from, with knobbed ends (it does not sway: wind weight 0 at the top).
            b.tint = new Color(0.12f, 0.12f, 0.12f, 1f);
            float half = width * 0.62f;
            int rodStart = b.v.Count;
            b.Box(new Vector3(0f, 0.02f, -0.01f), new Vector3(half * 2f, 0.07f, 0.07f), Quaternion.identity);
            foreach (float sx in new[] { -half, half })
                b.Box(new Vector3(sx, 0.02f, -0.01f), new Vector3(0.12f, 0.12f, 0.12f), Quaternion.Euler(0f, 0f, 45f));
            for (int i = rodStart; i < b.v.Count; i++) { b.uv[i] = new Vector2(0.5f, 1f); b.uv2[i] = new Vector2(0.5f, 1f); } // rigid
            b.tint = Color.white;
            return b.ToMesh("Banner");
        }

        // ------------------------------------------------------------------ Tree

        /// <summary>
        /// Gnarled branching tree. Submesh 0 = trunk/branches, submesh 1 = leaf cards.
        /// Leaves carry uv.y = 1 so they sway in the wind shader.
        /// </summary>
        public static Mesh Tree(int seed, float height, float trunkRadius, int depth = 5, int leavesPerTip = 14, float leafSize = 0.22f)
        {
            var rnd = new System.Random(seed);
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            var b = new Builder(2);

            void Branch(Vector3 start, Vector3 dir, float length, float radius, int level)
            {
                const int sides = 7;
                const int segs = 4;
                Vector3 pos = start;
                Vector3 d = dir.normalized;
                var ringPrev = new int[sides + 1];
                float endRadius = radius * 0.62f;

                for (int s = 0; s <= segs; s++)
                {
                    float t = (float)s / segs;
                    if (s > 0)
                    {
                        // Gnarl: bend the branch a little each segment, slight droop for thin limbs.
                        d = (d + new Vector3(R(-0.35f, 0.35f), R(-0.15f, 0.25f) - (level < 2 ? 0.12f : 0f), R(-0.2f, 0.2f))).normalized;
                        pos += d * (length / segs);
                    }
                    float rad = Mathf.Lerp(radius, endRadius, t);
                    Vector3 side = Vector3.Cross(d, Vector3.forward);
                    if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
                    side.Normalize();
                    Vector3 up = Vector3.Cross(side, d).normalized;
                    var ring = new int[sides + 1];
                    for (int k = 0; k <= sides; k++)
                    {
                        float a = Mathf.PI * 2f * k / sides;
                        Vector3 nrm = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                        ring[k] = b.Vert(pos + nrm * rad, nrm, new Vector2((float)k / sides, 0f));
                    }
                    if (s > 0)
                    {
                        for (int k = 0; k < sides; k++)
                        {
                            b.Tri(ringPrev[k], ring[k], ring[k + 1], 0);
                            b.Tri(ringPrev[k], ring[k + 1], ringPrev[k + 1], 0);
                        }
                    }
                    ringPrev = ring;
                }

                if (level <= 0)
                {
                    Leaves(pos, length * 1.6f);
                    return;
                }

                int children = level > 3 ? 2 : (rnd.NextDouble() < 0.5 ? 2 : 3);
                for (int c = 0; c < children; c++)
                {
                    float spread = R(25f, 55f) * (c % 2 == 0 ? 1f : -1f) + R(-10f, 10f);
                    Vector3 cd = Quaternion.AngleAxis(spread, Vector3.forward) * d;
                    cd = (cd + Vector3.right * 0.25f + Vector3.forward * R(-0.3f, 0.3f)).normalized; // lean towards +x like the reference tree
                    Branch(pos, cd, length * R(0.62f, 0.8f), endRadius, level - 1);
                }
                if (level <= 2) Leaves(pos, length);
            }

            void Leaves(Vector3 center, float radius)
            {
                for (int i = 0; i < leavesPerTip; i++)
                {
                    var c = center + new Vector3(R(-1f, 1f) * radius, R(-0.6f, 0.7f) * radius * 0.7f, R(-0.5f, 0.5f) * radius);
                    float s = leafSize * R(0.6f, 1.3f);
                    float rot = R(0f, Mathf.PI * 2f);
                    // Maple leaf card facing the camera: uv = leaf texture (alpha-clipped), uv2.y = 1 so it sways.
                    Vector3 ax = new Vector3(Mathf.Cos(rot), Mathf.Sin(rot), 0f) * s;
                    Vector3 ay = new Vector3(-Mathf.Sin(rot), Mathf.Cos(rot), 0f) * s;
                    var wind = new Vector2(0f, 1f);
                    int q0 = b.Vert(c - ax - ay, Vector3.back, new Vector2(0f, 0f), wind);
                    int q1 = b.Vert(c + ax - ay, Vector3.back, new Vector2(1f, 0f), wind);
                    int q2 = b.Vert(c + ax + ay, Vector3.back, new Vector2(1f, 1f), wind);
                    int q3 = b.Vert(c - ax + ay, Vector3.back, new Vector2(0f, 1f), wind);
                    b.Tri(q0, q2, q1, 1); b.Tri(q0, q3, q2, 1);
                }
            }

            Branch(Vector3.zero, new Vector3(0.15f, 1f, 0f), height * 0.38f, trunkRadius, depth);
            return b.ToMesh("Tree");
        }
    }
}
