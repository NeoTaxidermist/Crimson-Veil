using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.World
{
    public enum TerrainStyle
    {
        /// <summary>Natural cliff: ragged sides, chipped corners, jagged underside.</summary>
        Rock,
        /// <summary>Masonry: straighter, with cut stone steps on the sides.</summary>
        Ruin,
    }

    public static partial class ProceduralMeshes
    {
        /// <summary>
        /// Silhouette outline (counter-clockwise, solid on the left) of a terrain block whose walkable top
        /// spans x ∈ [-w/2, w/2] at y = 0 and which extends down to y = -h. The top stays almost flat
        /// (feet must match the box collider); sides, corners and the underside get the character.
        /// </summary>
        /// <summary>
        /// How far (m) a block's drawn side may stand in or out of its collider's face, and how much of its top corner is
        /// chipped off. The hero's hands, feet and body are set on the collider: a side drawn up to 18 cm behind it
        /// (and 12 cm before it, with an 8 cm overhang under the top and a 12 cm chip off the corner - as it was) left
        /// a hand braced on a wall, or holding a lip, that far from the stone one sees.
        /// </summary>
        public const float SideRelief = 0.02f, CornerChip = 0.03f;

        public static List<Vector2> TerrainOutline(float width, float height, TerrainStyle style, float roughness, int seed)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            float hw = width * 0.5f;
            float rough = Mathf.Clamp01(roughness);
            var pts = new List<Vector2>();

            // Top edge, left → right is clockwise for the top; we walk the outline CCW: bottom-left → bottom-right → top-right → top-left.
            int bottomSteps = Mathf.Max(3, Mathf.CeilToInt(width / 0.6f));
            int sideSteps = Mathf.Max(2, Mathf.CeilToInt(height / 0.5f));
            int topSteps = Mathf.Max(3, Mathf.CeilToInt(width / 0.5f));
            bool floating = height < 3.5f;

            // Bottom: jagged and tapering for floating ledges, roughly flat for tall cliffs (usually off-screen).
            for (int i = 0; i <= bottomSteps; i++)
            {
                float t = (float)i / bottomSteps;
                float x = Mathf.Lerp(-hw, hw, t);
                float taper = floating ? Mathf.Sin(t * Mathf.PI) * height * 0.45f * rough : 0f;
                float jag = style == TerrainStyle.Rock ? R(-0.25f, 0.25f) * rough * Mathf.Min(1f, height) : 0f;
                float inset = (i == 0 || i == bottomSteps) ? 0.25f * rough * Mathf.Min(1f, width * 0.2f) : 0f;
                pts.Add(new Vector2(x + (i == 0 ? inset : i == bottomSteps ? -inset : 0f), -height - taper + jag));
            }

            // Right side, bottom → top.
            for (int i = 1; i < sideSteps; i++)
            {
                float t = (float)i / sideSteps;
                float y = Mathf.Lerp(-height, 0f, t);
                float n = style == TerrainStyle.Rock ? R(-SideRelief, SideRelief) : (i % 2 == 0 ? -SideRelief : 0f);
                pts.Add(new Vector2(hw + n * rough, y));
            }

            // Top, right → left: nearly flat, with a chipped corner on each end.
            float chip = CornerChip * rough;
            pts.Add(new Vector2(hw, -chip));
            for (int i = 0; i <= topSteps; i++)
            {
                float t = (float)i / topSteps;
                float x = Mathf.Lerp(hw - chip, -hw + chip, t);
                float bump = (i == 0 || i == topSteps) ? 0f : R(-0.025f, 0.025f) * rough;
                pts.Add(new Vector2(x, bump));
            }
            pts.Add(new Vector2(-hw, -chip));

            // Left side, top → bottom.
            for (int i = sideSteps - 1; i >= 1; i--)
            {
                float t = (float)i / sideSteps;
                float y = Mathf.Lerp(-height, 0f, t);
                float n = style == TerrainStyle.Rock ? R(-SideRelief, SideRelief) : (i % 2 == 0 ? -SideRelief : 0f);
                pts.Add(new Vector2(-hw - n * rough, y));
            }
            return pts;
        }

        /// <summary>The vertex alpha by which a terrain body tells the Silhouette shader it is ground: the shader lays its
        /// fitted stones there, the moonlit lip and the shade with depth.</summary>
        public const float GroundFlag = 0f;
        /// <summary>(v0.258.0) Ground too, but one stone already - a brick of masonry and the bed it lies in, a stone
        /// standing proud of the rock: the lip, the washes and the shade, and no fitted stones across it. (The user,
        /// 2026-12-12: the stones and the bricks did not sit together - the stones' joints ran across the bricks.)</summary>
        public const float GroundPlainFlag = 0.5f;

        /// <summary>Extruded terrain block mesh (front, back and side walls) from <see cref="TerrainOutline"/>.
        /// <paramref name="joins"/> (v0.259.0): what its front face meets - masonry beside rock stands out into it in
        /// teeth and has a foundation of rough stones where it stands on rock, rock sets its stones between the
        /// teeth and carries the bricks that fell off, and of two blocks side by side one covers their seam
        /// (<see cref="TerrainJoins"/>). Without them the block is built as if it stood alone.</summary>
        public static Mesh Terrain(float width, float height, float depth, TerrainStyle style, float roughness, int seed, TerrainJoins joins = null)
        {
            var outline = TerrainOutline(width, height, style, roughness, seed);
            var b = new Builder(1);
            float hz = depth * 0.5f;
            float minX = -width * 0.5f - 1f, maxX = width * 0.5f + 1f;
            Vector2 UV(Vector2 p) => new Vector2((p.x - minX) / (maxX - minX), p.y / Mathf.Max(0.01f, height) + 1f);

            // Side walls.
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Count];
                Vector2 d = q - p;
                if (d.sqrMagnitude < 1e-8f) continue;
                var normal = new Vector3(d.y, -d.x, 0f).normalized;
                b.Quad(new Vector3(p.x, p.y, -hz), new Vector3(q.x, q.y, -hz), new Vector3(q.x, q.y, hz), new Vector3(p.x, p.y, hz),
                    normal, UV(p), UV(q), UV(q), UV(p));
            }

            // Front & back caps.
            var tris = Triangulate(outline);
            foreach (var (z, normal) in new[] { (-hz, Vector3.back), (hz, Vector3.forward) })
            {
                int start = b.v.Count;
                // Masonry's front face is the mortar bed between the blocks: darker, so the joints read.
                b.tint = z < 0f && style == TerrainStyle.Ruin ? Mortar : Color.white;
                foreach (var p in outline) b.Vert(new Vector3(p.x, p.y, z), normal, UV(p));
                b.tint = Color.white;
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = start + tris[i], c1 = start + tris[i + 1], c2 = start + tris[i + 2];
                    var face = Vector3.Cross(b.v[c1] - b.v[a], b.v[c2] - b.v[a]);
                    if (Vector3.Dot(face, normal) >= 0f) b.Tri(a, c1, c2);
                    else b.Tri(a, c2, c1);
                }
            }
            // (v0.259.0) The seams it covers: a strip of its own face (the rock's fitted stones, the masonry's bed)
            // over the slit between it and the block beside it - part of the body, so it is shaded as the face is.
            if (joins != null)
            {
                b.tint = style == TerrainStyle.Ruin ? Mortar : Color.white;
                foreach (var s in joins.seams)
                {
                    float x0 = s.edge - SeamCover, x1 = s.edge + SeamCover, zs = -hz - SeamProud;
                    Vector2 p0 = new Vector2(x0, s.from), p1 = new Vector2(x0, s.to), p2 = new Vector2(x1, s.to), p3 = new Vector2(x1, s.from);
                    b.Quad(new Vector3(p0.x, p0.y, zs), new Vector3(p1.x, p1.y, zs), new Vector3(p2.x, p2.y, zs), new Vector3(p3.x, p3.y, zs),
                        Vector3.back, UV(p0), UV(p1), UV(p2), UV(p3));
                }
                b.tint = Color.white;
            }
            int body = b.v.Count;
            TerrainRelief(b, outline, width, height, -hz, style, roughness, seed, joins);
            if (joins != null && style == TerrainStyle.Rock) RockJoins(b, outline, -hz, roughness, joins);
            b.tint = Color.white;
            // (v0.252.0) the body says it is ground: the Silhouette shader lays its stone look (washes, the moonlit
            // lip, shade with depth) only where a vertex's alpha is a ground flag - the urns, plinths and posts that
            // wear the same material have none (alpha 1) and stay as they were.
            // (v0.258.0) One pattern a face: the shader's fitted stones only on the rock itself and on a top. What
            // stands proud of a face is one stone each, and masonry's faces are its bricks and their bed.
            for (int i = 0; i < b.col.Count; i++)
            {
                var c = b.col[i];
                bool fitted = i < body && (style == TerrainStyle.Rock || b.n[i].y > 0.7f);
                c.a = fitted ? GroundFlag : GroundPlainFlag;
                b.col[i] = c;
            }
            return b.ToMesh("Terrain");
        }

        /// <summary>The most the stones of a front face stand proud of it (m), and how far under the top the first of
        /// them begins: what lies on the face (ivy, hanging roots) lies over them. See <see cref="TerrainRelief"/>.</summary>
        public static float ReliefProud(TerrainStyle style, float roughness)
            => style == TerrainStyle.Ruin ? 0.11f : 0.16f * (0.5f + Mathf.Clamp01(roughness));
        public const float ReliefBelowTop = 0.38f;

        /// <summary>
        /// Masonry (v0.258.0): the bed showing between two stones, the first course's line under the top, the least
        /// of a brick worth laying at the face's foot and how far it stays off that foot.
        /// </summary>
        public const float MasonryJoint = 0.06f, MasonryFirstCourse = 0.4f, MasonryLeast = 0.14f, MasonryFootClear = 0.04f;
        /// <summary>
        /// Masonry's coping: a course of long stones from this far under the top down to the first course, standing
        /// only so proud of the face - less than what lies on the face at the lip (ivy, hanging roots:
        /// <c>TerrainBlock.FaceProudAtLip</c>).
        /// </summary>
        public const float CopingBelowTop = 0.05f, CopingProud = 0.012f;

        /// <summary>No corner of one of the rock's proud stones is sharper than this (degrees); a box's are 90.</summary>
        public const float RockStoneBluntest = 95f;

        /// <summary>
        /// (v0.258.0) The outline of one of the rock's proud stones (counter-clockwise), inside a box
        /// <paramref name="w"/> by <paramref name="h"/> round <paramref name="centre"/>, tilted: a slab with every
        /// corner broken off, its ends leaning, its long edges crooked - 8 to 10 corners, convex, none sharper
        /// than <see cref="RockStoneBluntest"/>. (Meant for stones broader than they are tall.)
        /// </summary>
        public static List<Vector2> RockStone(int seed, Vector2 centre, float w, float h, float tiltDeg)
        {
            var rnd = new System.Random(seed);
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            float hx = w * 0.5f, hy = h * 0.5f;
            // each corner of the box is broken off: so far along the stone's end and so far along its long edge
            // (bottom-left, bottom-right, top-right, top-left)
            var cutX = new float[4]; var cutY = new float[4]; var dip = new float[4];
            for (int i = 0; i < 4; i++)
            {
                dip[i] = R(0f, 0.1f) * h;
                float end = R(0.14f, 0.24f) * h;
                cutY[i] = dip[i] + end;
                cutX[i] = Mathf.Min(R(0.35f, 0.9f) * h, 0.3f * w, end * 2.7f);
            }
            float lean = R(-0.25f, 0.25f);
            float ridgeBottom = R(0.3f, 0.7f), ridgeTop = R(0.3f, 0.7f);
            bool hasRidgeBottom = rnd.NextDouble() < 0.6, hasRidgeTop = rnd.NextDouble() < 0.6;
            var rot = Quaternion.Euler(0f, 0f, tiltDeg);
            for (int plain = 0; ; plain++)
            {
                // (the plain stone - no dips, no ridges - is the one sure to be blunt enough)
                float k = plain == 0 ? 1f : 0f;
                var pts = new List<Vector2>(10);
                float bl = -hx + cutX[0], br = hx - cutX[1], tr = hx - cutX[2], tl = -hx + cutX[3];
                pts.Add(new Vector2(bl, -hy + dip[0] * k));
                if (hasRidgeBottom && plain == 0) pts.Add(new Vector2(Mathf.Lerp(bl, br, ridgeBottom), -hy));
                pts.Add(new Vector2(br, -hy + dip[1] * k));
                pts.Add(new Vector2(hx, -hy + cutY[1]));
                pts.Add(new Vector2(hx, hy - cutY[2]));
                pts.Add(new Vector2(tr, hy - dip[2] * k));
                if (hasRidgeTop && plain == 0) pts.Add(new Vector2(Mathf.Lerp(tr, tl, ridgeTop), hy));
                pts.Add(new Vector2(tl, hy - dip[3] * k));
                pts.Add(new Vector2(-hx, hy - cutY[3]));
                pts.Add(new Vector2(-hx, -hy + cutY[0]));
                for (int i = 0; i < pts.Count; i++)
                {
                    var p = rot * new Vector3(pts[i].x + pts[i].y * lean, pts[i].y, 0f);
                    pts[i] = centre + new Vector2(p.x, p.y);
                }
                if (plain > 0 || SharpestCorner(pts) >= RockStoneBluntest) return pts;
            }
        }

        /// <summary>The sharpest corner (degrees inside) of a counter-clockwise polygon; 0 if it is not convex.</summary>
        public static float SharpestCorner(IReadOnlyList<Vector2> poly)
        {
            float sharpest = 180f;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 into = poly[i] - poly[(i + poly.Count - 1) % poly.Count], on = poly[(i + 1) % poly.Count] - poly[i];
                if (into.x * on.y - into.y * on.x <= 0f) return 0f;
                sharpest = Mathf.Min(sharpest, 180f - Vector2.Angle(into, on));
            }
            return sharpest;
        }

        /// <summary>
        /// Carved front face: rock gets protruding strata slabs (tilted a little, moonlit on top), ruin
        /// masonry gets staggered ashlar courses. Everything stays inside the outline and below the grass line.
        /// </summary>
        static void TerrainRelief(Builder b, List<Vector2> outline, float width, float height, float z, TerrainStyle style, float roughness, int seed, TerrainJoins joins = null)
        {
            var rnd = new System.Random(seed * 4241 + 7);
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            float hw = width * 0.5f;
            float bottom = -height + 0.25f;
            bool Inside(float x, float y) => PointInPolygon(new Vector2(x, y), outline);

            if (style == TerrainStyle.Ruin)
            {
                // (the face's foot under a place on it: the lowest the outline goes there)
                float FootAt(float px)
                {
                    float low = float.MaxValue;
                    for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
                    {
                        Vector2 a = outline[i], c = outline[j];
                        if ((a.x > px) == (c.x > px)) continue;
                        low = Mathf.Min(low, a.y + (px - a.x) / (c.x - a.x) * (c.y - a.y));
                    }
                    return low;
                }
                float half = MasonryJoint * 0.5f;
                // (v0.258.0) The coping: a course of long stones under the lip, all but flush with the face - what lies
                // on the face there (ivy, hanging roots) lies before it. The strip was bare bed: the shader's fitted
                // stones showed in it, as they did across the bricks.
                for (float x = -hw; x < hw;)
                {
                    float xe = x + R(1f, 1.9f);
                    if (xe > hw - 0.6f) xe = hw;   // no sliver at the end
                    float left = x + half, right = xe - half, top = -CopingBelowTop, foot = -MasonryFirstCourse + half;
                    Color tone = StoneTone(rnd, 1f);
                    x = xe;
                    if (right - left <= 0.2f || !Inside(left, top - 0.005f) || !Inside(right, top - 0.005f)) continue;
                    b.tint = tone;
                    Stone(b, new Vector2((left + right) * 0.5f, (top + foot) * 0.5f), right - left, top - foot, z, CopingProud, 0.01f);
                }
                // The courses. (v0.258.0) They go down to the face's foot, the last of them cut to what is left of it,
                // and under a floating block's belly as far as the stone does: under them was bare bed too.
                // (v0.259.0) Where rock lies beside a course, its last brick stands out into the rock or is gone
                // (ToothRows: the rock fits its stones to the same rows); and here and there a brick has fallen out
                // of the wall - it read as very regular.
                Dictionary<int, ToothRow> teethLeft = null, teethRight = null;
                if (joins != null)
                    foreach (var t in joins.teeth)
                    {
                        var into = t.side < 0 ? (teethLeft ?? (teethLeft = new Dictionary<int, ToothRow>())) : (teethRight ?? (teethRight = new Dictionary<int, ToothRow>()));
                        foreach (var tooth in ToothRows(t)) into[tooth.row] = tooth;
                    }
                float ch = MasonryCourse, lowest = float.MaxValue;
                foreach (var p in outline) lowest = Mathf.Min(lowest, p.y);
                // (v0.259.0) Where it stands on rock its lowest courses are a foundation (below): bricks are laid
                // there only from this height up - the foot of the lowest course that clears the foundation.
                float bricksFrom = float.MinValue;
                if (joins != null && joins.footings.Count > 0)
                    for (float fy = -MasonryFirstCourse; ; fy -= ch)
                    {
                        float f = fy - half - (ch - MasonryJoint);
                        if (f < -height + FoundationLeast) break;
                        bricksFrom = f;
                    }
                bool Founded(float left, float right)
                {
                    foreach (var f in joins.footings) if (left < f.to && right > f.from) return true;
                    return false;
                }
                int row = 0;
                for (float y = -MasonryFirstCourse; y - half - MasonryLeast > lowest + MasonryFootClear; y -= ch, row++)
                {
                    ToothRow t0 = default, t1 = default;
                    bool join0 = teethLeft != null && teethLeft.TryGetValue(row, out t0), join1 = teethRight != null && teethRight.TryGetValue(row, out t1);
                    // (a brick out in the rock is held by the wall behind its end: it is asked about there)
                    bool joined = join0 || join1;
                    float In(float px) => joined ? Mathf.Clamp(px, -hw + 0.06f, hw - 0.06f) : px;
                    float x = join0 ? -hw - t0.length : -hw + (row % 2 == 1 ? 0.35f : 0f), end = join1 ? hw + t1.length : hw;
                    for (int n = 0; x < end; n++)
                    {
                        float xe = Mathf.Min(end, x + R(0.7f, 1.3f));
                        if (join1 && end - xe < 0.3f) xe = end;   // (a tooth is no sliver)
                        bool first = join0 && n == 0, last = join1 && xe >= end;
                        float left = x + half, right = xe - half, mid = (x + xe) * 0.5f, top = y - half;
                        Color tone = StoneTone(rnd, 1f);
                        float proud = R(0.06f, 0.11f), tilt = R(-1f, 1f);
                        x = xe;
                        if (right - left <= 0.2f) continue;
                        if ((first && t0.missing) || (last && t1.missing)) continue;
                        if (!first && !last && Hash01(seed, row, n) < MasonryMissing) continue;
                        if (top - (ch - MasonryJoint) < bricksFrom - 0.001f && Founded(left, right)) continue;
                        float under = Mathf.Max(FootAt(In(left)), Mathf.Max(FootAt(In(mid)), FootAt(In(right)))) + MasonryFootClear;
                        float foot = Mathf.Max(top - (ch - MasonryJoint), under);
                        if (top - foot < MasonryLeast) continue;
                        float cy = (top + foot) * 0.5f;
                        if (!Inside(In(left), cy) || !Inside(In(right), cy) || !Inside(In(left), top - 0.01f) || !Inside(In(right), top - 0.01f)) continue;
                        b.tint = tone;
                        Stone(b, new Vector2(mid, cy), right - left, top - foot, z, proud, 0.07f, tilt);
                    }
                }
                // The foundation: large rough stones from the rock's edge (a little into it: the straight line of
                // the rock's lip is broken under the wall) up to the first course of bricks. Brick, rough block,
                // rock - the bricks stood straight on the rock's lip.
                if (bricksFrom > float.MinValue)
                    foreach (var f in joins.footings)
                    {
                        var fr = new System.Random(f.seed * 5381 + 17);
                        float FR(float a, float c) => a + (float)fr.NextDouble() * (c - a);
                        // (a stone's leaning ends reach a little past its box: the first and the last stay that
                        // much inside the stretch, so that none stands out past the wall's end)
                        float last = f.to - 0.12f;
                        for (float x = f.from + 0.12f; x < last - 0.3f;)
                        {
                            float xe = Mathf.Min(last, x + FR(0.8f, 1.5f));
                            if (last - xe < 0.5f) xe = last;
                            float dip = FR(0f, FoundationDip), shy = FR(0.02f, 0.09f), tilt = FR(-1.5f, 1.5f);
                            float proud = FR(0.08f, 0.11f), bevel = FR(0.05f, 0.08f);
                            int shape = fr.Next();
                            b.tint = StoneTone(fr, 0.95f);
                            float left = x + half, right = xe - half, foot = -height - dip, top = bricksFrom - MasonryJoint - shy;
                            x = xe;
                            StonePoly(b, RockStone(shape, new Vector2((left + right) * 0.5f, (top + foot) * 0.5f), right - left, top - foot, tilt), z, proud, bevel);
                        }
                    }
                return;
            }

            // Rock: stones standing proud of the face in rough bands, some missing, the bands' spacing varies.
            // (v0.258.0) Irregular ones (RockStone): they were boxes - dressed blocks stuck on a cliff of fitted stones.
            bool AllInside(List<Vector2> poly) { foreach (var p in poly) if (!Inside(p.x, p.y)) return false; return true; }
            // (v0.259.0) where masonry's teeth lie on this face, or masonry itself stands in it, it sets no stone of its own
            bool Cleared(List<Vector2> poly)
            {
                if (joins == null || joins.clear.Count == 0) return false;
                float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                foreach (var p in poly) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
                foreach (var c in joins.clear) if (x0 < c.xMax && x1 > c.xMin && y0 < c.yMax && y1 > c.yMin) return true;
                return false;
            }
            float rough = Mathf.Clamp01(roughness);
            float bandTop = -ReliefBelowTop;
            while (bandTop > bottom)
            {
                float band = R(0.65f, 1.05f);
                float x = -hw + R(0f, 0.5f);
                while (x < hw)
                {
                    // (broad rather than long: as long thin slabs they read as blades, not as stones of the cliff)
                    float h = R(0.36f, Mathf.Min(0.72f, band - 0.12f)), w = Mathf.Max(R(0.6f, 1.3f), h * 1.25f);
                    // (each a little lower in its band than the last: a row of them in one line read as a string of beads)
                    float cx = x + w * 0.5f, cy = bandTop - h * 0.5f - R(0f, Mathf.Max(0f, band - h - 0.14f));
                    x += w + R(0.05f, 0.4f);
                    float tilt = R(-6f, 6f) * rough;
                    float proud = R(0.06f, 0.16f) * (0.5f + rough), bevel = R(0.05f, 0.1f);
                    int shape = rnd.Next();
                    bool gap = rnd.NextDouble() < 0.35, chip = rnd.NextDouble() < 0.25;
                    float chipAt = R(-0.3f, 0.3f), chipW = R(0.22f, 0.4f), chipH = R(0.14f, 0.22f), chipTilt = R(-15f, 15f);
                    Color tone = StoneTone(rnd, 1.05f);
                    if (gap) continue;   // the raw rock behind shows
                    var stone = RockStone(shape, new Vector2(cx, cy), w, h, tilt);
                    if (!AllInside(stone) || Cleared(stone)) continue;
                    b.tint = tone;
                    StonePoly(b, stone, z, proud, bevel);
                    // A chip of rock sitting on some of them (never nearer the top than the stones themselves may be).
                    if (!chip) continue;
                    var small = RockStone(shape ^ 0x5bd1, new Vector2(cx + chipAt * w, cy + h * 0.5f + chipH * 0.5f + 0.02f), chipW, chipH, chipTilt);
                    float highest = float.MinValue;
                    foreach (var p in small) highest = Mathf.Max(highest, p.y);
                    if (highest > -ReliefBelowTop + 0.08f || !AllInside(small) || Cleared(small)) continue;
                    StonePoly(b, small, z, proud * 0.8f, bevel * 0.7f);
                }
                bandTop -= band;
            }
        }

        public static bool PointInPolygon(Vector2 p, IReadOnlyList<Vector2> poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Vector2 a = poly[i], c = poly[j];
                if ((a.y > p.y) != (c.y > p.y) && p.x < (c.x - a.x) * (p.y - a.y) / (c.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        /// <summary>Ear-clipping triangulation of a simple polygon (any winding). Returns index triples.</summary>
        public static List<int> Triangulate(IReadOnlyList<Vector2> poly)
        {
            var result = new List<int>();
            int n = poly.Count;
            if (n < 3) return result;

            float area = 0f;
            for (int i = 0; i < n; i++)
            {
                var p = poly[i]; var q = poly[(i + 1) % n];
                area += p.x * q.y - q.x * p.y;
            }
            bool ccw = area > 0f;

            var idx = new List<int>(n);
            for (int i = 0; i < n; i++) idx.Add(i);

            int guard = 0;
            while (idx.Count > 3 && guard++ < n * n)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    Vector2 a = poly[ia], b = poly[ib], c = poly[ic];
                    float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (ccw ? cross <= 1e-9f : cross >= -1e-9f) continue; // reflex
                    bool inside = false;
                    for (int k = 0; k < idx.Count && !inside; k++)
                    {
                        int ip = idx[k];
                        if (ip == ia || ip == ib || ip == ic) continue;
                        inside = PointInTriangle(poly[ip], a, b, c);
                    }
                    if (inside) continue;
                    result.Add(ia); result.Add(ib); result.Add(ic);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break; // degenerate polygon: stop rather than loop forever
            }
            if (idx.Count == 3) { result.Add(idx[0]); result.Add(idx[1]); result.Add(idx[2]); }
            return result;
        }

        static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0;
            bool pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>Hanging roots / dead grass, growing downward from y = 0 (uv2.y = wind weight, 1 at the tip).
        /// Never behind z = 0: hung before a face they do not dip into it (until v0.253.0 they wandered 5 cm each
        /// way in depth, and on a block's front face showed as broken dashes). With <paramref name="face"/> they lie
        /// over the face's proud stones as its ivy does (v0.255.0: they ended behind the first slab they met).</summary>
        public static Mesh HangingRoots(int seed, int strands, float width, Vector2 lengthRange, IvyLook? face = null)
        {
            var rnd = new System.Random(seed);
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            var b = new Builder(1);
            const int segs = 7;
            for (int i = 0; i < strands; i++)
            {
                float x0 = R(-width * 0.5f, width * 0.5f);
                float len = R(lengthRange.x, lengthRange.y);
                float curl = R(-0.3f, 0.3f) * len;
                float w = R(0.015f, 0.04f);
                int pl = -1, pr = -1;
                for (int s = 0; s <= segs; s++)
                {
                    float t = (float)s / segs;
                    var c = new Vector3(x0 + curl * t * t, -len * t, -R(0f, 0.05f));
                    if (face.HasValue) c.z = c.z * 0.6f - IvyProud(c.y, face.Value);
                    float half = w * 0.5f * (1f - t * 0.9f);
                    // (tones, v0.252.0: the grass material now reads them)
                    float lit = Mathf.Lerp(0.22f, 0.5f, t);
                    b.tint = new Color(lit * GrassShadedEdge, lit * GrassShadedEdge, lit * GrassShadedEdge, 1f);
                    int l = b.Vert(c + Vector3.left * half, Vector3.back, new Vector2(0f, t), new Vector2(0f, t));
                    b.tint = new Color(lit, lit, lit, 1f);
                    int r = b.Vert(c + Vector3.right * half, Vector3.back, new Vector2(1f, t), new Vector2(0f, t));
                    if (s > 0) { b.Tri(pl, l, r); b.Tri(pl, r, pr); }
                    pl = l; pr = r;
                }
            }
            b.tint = Color.white;
            return b.ToMesh("HangingRoots");
        }

        /// <summary>
        /// Fern / bush silhouette: arching fronds with alternating leaflets, rooted at y = 0.
        /// uv2.y grows along each frond so the tips sway most.
        /// </summary>
        public static Mesh Fern(int seed, int fronds, float size)
        {
            var rnd = new System.Random(seed);
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            var look = new System.Random(seed * 7919 + 13);
            var b = new Builder(1);
            for (int f = 0; f < fronds; f++)
            {
                float side = R(-1f, 1f);
                float len = size * R(0.6f, 1f);
                // quadratic arch: up first, then over and down
                Vector2 p0 = new Vector2(R(-0.1f, 0.1f) * size, 0f);
                Vector2 p1 = p0 + new Vector2(side * len * 0.35f, len * R(0.6f, 0.9f));
                Vector2 p2 = p0 + new Vector2(side * len * R(0.8f, 1.1f), len * R(0.15f, 0.45f));
                float z = R(-0.2f, 0.2f);
                Vector2 Q(float t) => (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2;
                // (tones, v0.252.0: a frond its own, from a dark root to a lighter tip)
                float own = 0.55f + 0.45f * (float)look.NextDouble();

                const int segs = 10;
                int pl = -1, pr = -1;
                for (int s = 0; s <= segs; s++)
                {
                    float t = (float)s / segs;
                    Vector2 c = Q(t);
                    Vector2 tan = (Q(Mathf.Min(1f, t + 0.02f)) - Q(Mathf.Max(0f, t - 0.02f))).normalized;
                    Vector2 n = new Vector2(-tan.y, tan.x);
                    float stem = size * 0.018f * (1f - t * 0.8f);
                    var w = new Vector2(0f, t);
                    float lit = own * Mathf.Lerp(0.3f, 1f, Mathf.Pow(t, 0.7f));
                    b.tint = new Color(lit * 0.6f, lit * 0.6f, lit * 0.6f, 1f);   // (the stem: darker than its leaflets)
                    int l = b.Vert(new Vector3(c.x + n.x * stem, c.y + n.y * stem, z), Vector3.back, new Vector2(0f, t), w);
                    int r = b.Vert(new Vector3(c.x - n.x * stem, c.y - n.y * stem, z), Vector3.back, new Vector2(1f, t), w);
                    if (s > 0) { b.Tri(pl, l, r); b.Tri(pl, r, pr); }
                    pl = l; pr = r;

                    // leaflets, alternating, shrinking towards the tip
                    if (s > 1 && s < segs)
                    {
                        float leaf = size * 0.16f * (1f - t) + size * 0.03f;
                        float dir = s % 2 == 0 ? 1f : -1f;
                        // (a leaflet: darker where it leaves the stem; the one whose tip stands higher catches the moon)
                        float leafLit = lit * ((n * dir).y > 0f ? 1f : GrassShadedEdge);
                        b.tint = new Color(leafLit * 0.65f, leafLit * 0.65f, leafLit * 0.65f, 1f);
                        Vector2 baseA = c - tan * leaf * 0.12f, baseB = c + tan * leaf * 0.12f;
                        Vector2 tip = c + (n * dir * 0.85f + tan * 0.5f).normalized * leaf;
                        int a0 = b.Vert(new Vector3(baseA.x, baseA.y, z), Vector3.back, Vector2.zero, w);
                        int a1 = b.Vert(new Vector3(baseB.x, baseB.y, z), Vector3.back, Vector2.zero, w);
                        b.tint = new Color(leafLit, leafLit, leafLit, 1f);
                        int a2 = b.Vert(new Vector3(tip.x, tip.y, z), Vector3.back, Vector2.one, new Vector2(0f, Mathf.Min(1f, t + 0.15f)));
                        b.Tri(a0, a1, a2);
                    }
                }
            }
            b.tint = Color.white;
            return b.ToMesh("Fern");
        }

        /// <summary>Classical column with base and capital, standing on y = 0.</summary>
        public static Mesh Column(float height, float radius, bool broken, int seed)
        {
            var rnd = new System.Random(seed);
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            float top = broken ? height * (0.45f + 0.35f * (float)rnd.NextDouble()) : height;
            float abacus = broken ? 0f : radius * 0.26f;
            float capTop = top - abacus;
            // Plinth, torus mouldings, then a fluted shaft built of drums (a faint joint between each), capital.
            var profile = new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(radius * 1.45f, 0f), new Vector2(radius * 1.45f, radius * 0.35f),
                new Vector2(radius * 1.2f, radius * 0.5f), new Vector2(radius * 1.05f, radius * 0.7f),
                new Vector2(radius, radius * 0.9f),
            };
            int shaftFrom = profile.Count;
            float y0 = radius * 1.0f, y1 = (broken ? top : capTop - radius * 0.9f);
            int drums = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / (radius * 2.6f)));
            for (int d = 0; d <= drums; d++)
            {
                float y = Mathf.Lerp(y0, y1, (float)d / drums);
                float r = Mathf.Lerp(radius * 0.99f, radius * 0.88f, (y - y0) / Mathf.Max(0.01f, y1 - y0)); // entasis taper
                if (d > 0 && d < drums)
                {
                    profile.Add(new Vector2(r, y - radius * 0.03f));
                    profile.Add(new Vector2(r * 0.955f, y));           // the joint between two drums
                    profile.Add(new Vector2(r, y + radius * 0.03f));
                }
                else profile.Add(new Vector2(r, y));
            }
            int shaftTo = profile.Count - 1;
            if (!broken)
            {
                profile.Add(new Vector2(radius * 0.9f, capTop - radius * 0.75f));   // necking ring
                profile.Add(new Vector2(radius * 0.95f, capTop - radius * 0.68f));
                profile.Add(new Vector2(radius * 1.05f, capTop - radius * 0.55f));
                profile.Add(new Vector2(radius * 1.5f, capTop - radius * 0.2f));    // echinus
                profile.Add(new Vector2(radius * 1.6f, capTop));
            }
            else profile.Add(new Vector2(radius * 0.8f, top));
            profile.Add(new Vector2(0f, capTop));
            var b = new Builder(1);
            // 20 flutes along the shaft.
            LatheInto(b, profile, 40, (a, ring) => ring >= shaftFrom && ring <= shaftTo
                ? 1f - 0.075f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 10f)), 0.6f) : 1f);
            if (!broken)
                b.Box(new Vector3(0f, capTop + abacus * 0.5f, 0f), new Vector3(radius * 3.4f, abacus, radius * 3.4f), Quaternion.identity); // abacus
            else
            {
                // A jagged break: shards still standing on the stump, and pieces fallen at its foot.
                for (int k = 0; k < 5; k++)
                {
                    float a = R(0f, Mathf.PI * 2f), d = R(0f, radius * 0.5f);
                    var size = new Vector3(R(0.4f, 0.9f) * radius, R(0.25f, 0.9f) * radius, R(0.4f, 0.8f) * radius);
                    b.Box(new Vector3(Mathf.Cos(a) * d, top + size.y * 0.3f, Mathf.Sin(a) * d), size, Quaternion.Euler(R(-15f, 15f), R(0f, 90f), R(-20f, 20f)));
                }
                for (int k = 0; k < 3; k++)
                {
                    float side = k % 2 == 0 ? 1f : -1f, s = R(0.5f, 1f) * radius;
                    b.Box(new Vector3(side * R(1.7f, 2.6f) * radius, s * 0.4f, R(-0.4f, 0.4f) * radius), new Vector3(s * 1.3f, s * 0.8f, s), Quaternion.Euler(0f, R(0f, 90f), R(-25f, 25f)));
                }
            }
            return b.ToMesh(broken ? "ColumnBroken" : "Column");
        }
    }
}
