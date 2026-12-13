using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.World
{
    /// <summary>A terrain block as its neighbours see it: its box in the level and what it is made of.</summary>
    public struct TerrainBox
    {
        public float left, right, top, bottom;
        public int seed;
        public TerrainStyle style;

        public bool Holds(float x, float y) => x > left && x < right && y > bottom && y < top;
    }

    /// <summary>
    /// (v0.259.0) What the front face of a terrain block meets: a block of the other make - rock against masonry -
    /// whose front lies in one plane with its own (and, for the cover over their seam alone, a block of its own
    /// make beside it). Step B of the stones and the bricks (the user, 2026-12-12: "nejak
    /// mi nesedi ty prechody mez kameny a cihlamy"; 2026-12-13, to step A: "ano"): until now one pattern stopped on a
    /// straight line and the other began. Everything here is in the block's own space: x from its middle, y from
    /// its top (down is negative).
    /// </summary>
    public sealed class TerrainJoins
    {
        /// <summary>
        /// Masonry ends at <see cref="edge"/> and rock lies beside it (<see cref="side"/> +1: to its right, -1: to
        /// its left). Between <see cref="from"/> and <see cref="to"/> - heights <b>from the masonry's top</b> - the
        /// masonry's courses stand out into the rock in teeth. Both blocks carry the join: the masonry lays the
        /// bricks, the rock keeps its own stones off them and sets stones between the teeth.
        /// <see cref="courses"/>: the masonry's top in this block's space (0 for the masonry itself).
        /// </summary>
        public struct Teeth
        {
            public float edge, from, to, courses;
            public int side, seed;
        }

        /// <summary>Masonry: it stands on a rock's top from here to there - its lowest courses there are a foundation of
        /// large rough stones, set a little into the rock's edge.</summary>
        public struct Footing
        {
            public float from, to;
            public int seed;
        }

        /// <summary>Rock: a wall's side rises from its top at <see cref="x"/>; fallen bricks lie on the top towards
        /// <see cref="dir"/>, no further than <see cref="room"/> (m).</summary>
        public struct Rubble
        {
            public float x, room;
            public int dir, seed;
        }

        /// <summary>
        /// Another block's side lies against this one's at <see cref="edge"/> (<see cref="side"/> +1: this block's
        /// right side), from <see cref="from"/> up to <see cref="to"/>, and this block is the one that covers the
        /// seam. A block's drawn side wanders up to 2 cm in and out of its box (<c>ProceduralMeshes.SideRelief</c>),
        /// so between two blocks there are slits up to 4 cm wide and as deep as the blocks: with the camera straight
        /// before one, the pale haze behind showed through as a hairline (found on the close stills of the teeth:
        /// a white stroke in every bed joint on the seam). Of two makes the masonry covers, of one make the block
        /// on the left - blocks of one make get this too, it is the only join they have.
        /// </summary>
        public struct Seam
        {
            public float edge, from, to;
            public int side;
        }

        public readonly List<Teeth> teeth = new List<Teeth>();
        public readonly List<Seam> seams = new List<Seam>();
        /// <summary>Rock: no proud stone of its own here (masonry's teeth lie there, or masonry itself).</summary>
        public readonly List<Rect> clear = new List<Rect>();
        public readonly List<Footing> footings = new List<Footing>();
        public readonly List<Rubble> rubble = new List<Rubble>();

        public bool Any => teeth.Count + clear.Count + footings.Count + rubble.Count + seams.Count > 0;

        /// <summary>Two blocks touch when they are this near (m).</summary>
        public const float Touch = 0.05f;
        /// <summary>A wall gets its foundation only where at least this much of it stands on the rock, and
        /// fallen bricks lie only where the top goes on at least this far (m).</summary>
        public const float FootingLeast = 1.2f, RubbleRoom = 1.5f, RubbleFurthest = 1.7f;

        /// <summary>A number that changes when the joins do: a block built with one is rebuilt when it has another.
        /// It does not depend on the order the joins stand in: the blocks round a block are found in no order that
        /// holds (a wall with rock on both its sides had another stamp after its level had loaded than while it did).
        /// Never 0 for a block that has joins.</summary>
        public int Stamp()
        {
            unchecked
            {
                int sum = 0, h = 0;
                void Begin(int kind) { h = 17 + kind; }
                void F(float v) { h = h * 31 + Mathf.RoundToInt(v * 100f); }
                void I(int v) { h = h * 31 + v; }
                void End() { h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12; sum += h; }
                foreach (var t in teeth) { Begin(1); F(t.edge); F(t.from); F(t.to); F(t.courses); I(t.side); I(t.seed); End(); }
                foreach (var c in clear) { Begin(2); F(c.xMin); F(c.yMin); F(c.xMax); F(c.yMax); End(); }
                foreach (var f in footings) { Begin(3); F(f.from); F(f.to); I(f.seed); End(); }
                foreach (var r in rubble) { Begin(4); F(r.x); F(r.room); I(r.dir); I(r.seed); End(); }
                foreach (var s in seams) { Begin(5); F(s.edge); F(s.from); F(s.to); I(s.side); End(); }
                return sum != 0 || !Any ? sum : 1;
            }
        }

        /// <summary>
        /// The joins of <paramref name="self"/> with the blocks round it (<paramref name="others"/>: every
        /// block whose front lies in its plane, of either make - a place taken by any of them gets no rubble;
        /// <paramref name="skip"/>: where it is in that list itself, if it is). Null when it meets nothing.
        /// </summary>
        public static TerrainJoins Of(TerrainBox self, IReadOnlyList<TerrainBox> others, int skip = -1)
        {
            TerrainJoins j = null;
            float cx = (self.left + self.right) * 0.5f;
            bool rock = self.style == TerrainStyle.Rock;
            for (int i = 0; i < others.Count; i++)
            {
                var o = others[i];
                if (i == skip) continue;
                // (nothing of this pair within reach: most pairs of a level)
                if (o.left > self.right + Touch || o.right < self.left - Touch || o.bottom > self.top + Touch || o.top < self.bottom - Touch) continue;

                // Side against side: one of the two covers the seam.
                for (int side = -1; side <= 1; side += 2)
                {
                    float mine = side > 0 ? self.right : self.left, theirs = side > 0 ? o.left : o.right;
                    if (Mathf.Abs(mine - theirs) > Touch || !(o.style != self.style ? !rock : side > 0)) continue;
                    // (a block's lower corner is cut off, its top corner chipped: the cover keeps off both)
                    float low = Mathf.Max(self.bottom, o.bottom) + ProceduralMeshes.SeamOverFoot, high = Mathf.Min(self.top, o.top) - ProceduralMeshes.SeamUnderTop;
                    if (high - low >= ProceduralMeshes.SeamLeast)
                        (j ?? (j = new TerrainJoins())).seams.Add(new Seam { edge = mine - cx, side = side, from = low - self.top, to = high - self.top });
                }
                if (o.style == self.style) continue;
                var m = rock ? o : self;
                var r = rock ? self : o;

                // One stands in the other: the rock's proud stones would come through the bricks.
                float ol = Mathf.Max(m.left, r.left), ori = Mathf.Min(m.right, r.right);
                float ob = Mathf.Max(m.bottom, r.bottom), ot = Mathf.Min(m.top, r.top);
                if (rock && ori - ol > Touch && ot - ob > Touch)
                    (j ?? (j = new TerrainJoins())).clear.Add(Rect.MinMaxRect(ol - 0.06f - cx, ob - 0.06f - self.top, ori + 0.06f - cx, ot + 0.06f - self.top));

                // Side by side.
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = side > 0 ? m.right : m.left;
                    float beyond = side > 0 ? r.right - edge : edge - r.left;   // how far the rock goes on past the end
                    float reaches = side > 0 ? edge - r.left : r.right - edge;  // (it begins at the end, or before it)
                    if (reaches < -Touch || beyond < ProceduralMeshes.TeethStrip) continue;
                    if (ot - ob > Touch)
                    {
                        var t = new Teeth
                        {
                            edge = edge - cx, side = side, seed = m.seed, courses = m.top - self.top,
                            // (a rock's foot is ragged, and its lower corner is cut off)
                            from = Mathf.Max(m.bottom + ProceduralMeshes.MasonryFootClear, r.bottom + ProceduralMeshes.TeethOverRockFoot) - m.top,
                            to = ot - ProceduralMeshes.TeethBelowTop - m.top,
                        };
                        if (ProceduralMeshes.ToothRows(t).Count > 0)
                        {
                            (j ?? (j = new TerrainJoins())).teeth.Add(t);
                            if (rock)
                            {
                                float a = edge - side * Touch, b = edge + side * ProceduralMeshes.TeethStrip;
                                j.clear.Add(Rect.MinMaxRect(Mathf.Min(a, b) - cx, ob - self.top, Mathf.Max(a, b) - cx, ot - self.top));
                            }
                        }
                    }
                    // The wall's side rises from the rock's top: what fell off it lies in the corner.
                    if (rock && r.top > m.bottom + 0.3f && r.top < m.top - 0.5f && beyond >= RubbleRoom
                        && Free(edge + side * 0.5f, r.top + 0.25f, self, others))
                        (j ?? (j = new TerrainJoins())).rubble.Add(new Rubble { x = edge - cx, dir = side, room = Mathf.Min(beyond, RubbleFurthest), seed = m.seed + side });
                }

                // The masonry stands on the rock's top.
                if (Mathf.Abs(m.bottom - r.top) > Touch || ori - ol < FootingLeast) continue;
                if (!rock)
                {
                    (j ?? (j = new TerrainJoins())).footings.Add(new Footing { from = ol - cx, to = ori - cx, seed = m.seed });
                    continue;
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = side > 0 ? m.right : m.left;
                    float beyond = side > 0 ? r.right - edge : edge - r.left;
                    if (beyond >= RubbleRoom && Free(edge + side * 0.5f, r.top + 0.25f, self, others))
                        (j ?? (j = new TerrainJoins())).rubble.Add(new Rubble { x = edge - cx, dir = side, room = Mathf.Min(beyond, RubbleFurthest), seed = m.seed + side });
                }
            }
            return j;
        }

        static bool Free(float x, float y, TerrainBox self, IReadOnlyList<TerrainBox> others)
        {
            // (itself, if it is in the list, is asked twice: no matter)
            if (self.Holds(x, y)) return false;
            for (int i = 0; i < others.Count; i++) if (others[i].Holds(x, y)) return false;
            return true;
        }
    }

    public static partial class ProceduralMeshes
    {
        /// <summary>The height of one course of masonry, joint and all (m).</summary>
        public const float MasonryCourse = 0.48f;
        /// <summary>
        /// A join's teeth: how far past the masonry's end the join reaches (the rock keeps its own proud stones off
        /// that strip), how far a long tooth stands out at least and at most, and a short one at most (m).
        /// </summary>
        public const float TeethStrip = 0.9f, ToothLongLeast = 0.3f, ToothLongMost = 0.62f, ToothShortMost = 0.08f;
        /// <summary>The first tooth begins this far under the lower of the two tops (what lies on a face at its lip -
        /// ivy, hanging roots - is still close to it there), and none stands nearer a rock's ragged foot than this.</summary>
        public const float TeethBelowTop = 0.3f, TeethOverRockFoot = 0.55f;
        /// <summary>Of the courses along a join this share has lost its last brick; of all a wall's bricks, this share.</summary>
        public const float ToothMissing = 0.16f, MasonryMissing = 0.06f;
        /// <summary>The stones a rock sets between a join's teeth stand no prouder than this (m): masonry's ivy
        /// lies over its bricks (<see cref="ReliefProud"/> 0.11), and one of them may reach into a hole in the wall.</summary>
        public const float JoinStoneProud = 0.11f;
        /// <summary>A wall's foundation where it stands on rock: at least this high (m; it ends under a course, so
        /// it is up to a course higher), and its stones reach at most this far down over the rock's edge (m).</summary>
        public const float FoundationLeast = 0.5f, FoundationDip = 0.1f;
        /// <summary>The largest piece of rubble (m) and how far from the front lip the heap may lie (m).</summary>
        public const float RubbleLargest = 0.6f, RubbleDeepest = 1.3f;

        /// <summary>
        /// The cover over a seam (<see cref="TerrainJoins.Seam"/>): a strip of the block's own face, this far to
        /// each side of the seam (more than <see cref="SideRelief"/>: both sides wander) and this proud of the face
        /// (under every chamfer: the coping's begins 2 mm off the face, a brick's 6 mm). It keeps this far over the lower
        /// of the two feet (a block's lower corner is cut off over its lowest half metre) and under the lower of
        /// the two tops (<see cref="CornerChip"/>); a seam shorter than the last gets none.
        /// </summary>
        public const float SeamCover = 0.035f, SeamProud = 0.0015f, SeamOverFoot = 0.5f, SeamUnderTop = 0.03f, SeamLeast = 0.3f;

        /// <summary>One course of masonry along a join: its brick's top and foot (from the masonry's top), how far its
        /// last brick stands out into the rock (0: it ends flush), or that the brick is missing.</summary>
        public struct ToothRow
        {
            public int row;
            public float top, foot, length;
            public bool missing;
        }

        /// <summary>A number in [0, 1) from three whole ones; the same everywhere (System.Random would do, but
        /// two blocks must agree on a join without sharing a stream).</summary>
        public static float Hash01(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; h *= 0x27d4eb2du; h ^= h >> 13;
                return (h & 0xffffffu) / 16777216f;
            }
        }

        /// <summary>
        /// The masonry's courses along a join, top down: alternately long and short (not strictly - one in five
        /// breaks the step), some with the last brick gone. The same for the masonry that lays the bricks and for
        /// the rock that fits its stones between them: it is worked out from the join alone.
        /// </summary>
        public static List<ToothRow> ToothRows(TerrainJoins.Teeth t)
        {
            var rows = new List<ToothRow>();
            float half = MasonryJoint * 0.5f;
            int phase = Hash01(t.seed, t.side, 4057) < 0.5f ? 0 : 1;
            for (int k = 0; k < 4096; k++)
            {
                float top = -MasonryFirstCourse - k * MasonryCourse - half, foot = top - (MasonryCourse - MasonryJoint);
                if (foot < t.from) break;
                if (top > t.to) continue;
                bool isLong = ((k + phase) & 1) == 0;
                if (Hash01(t.seed, t.side * 7 + 3, k) < 0.2f) isLong = !isLong;
                bool missing = Hash01(t.seed, t.side * 7 + 5, k) < ToothMissing;
                float u = Hash01(t.seed, t.side * 7 + 1, k);
                rows.Add(new ToothRow
                {
                    row = k, top = top, foot = foot, missing = missing,
                    length = missing ? 0f : isLong ? Mathf.Lerp(ToothLongLeast, ToothLongMost, u) : u * ToothShortMost,
                });
            }
            return rows;
        }

        /// <summary>
        /// What a rock adds to its face where it meets masonry (v0.259.0): stones between a join's teeth (one of them
        /// reaching into the hole a missing brick left), and bricks fallen onto its top in the corner under a wall's
        /// side. (Tried and thrown out: boulders of its own rising before the foot of a wall that stands on it. Above
        /// its top they are all as bright as its lip, and read as pale stepping stones stuck on a black wall.)
        /// </summary>
        static void RockJoins(Builder b, List<Vector2> outline, float z, float roughness, TerrainJoins joins)
        {
            float rough = Mathf.Clamp01(roughness);
            foreach (var t in joins.teeth)
            {
                var rnd = new System.Random(t.seed * 9173 + t.side * 31 + 5);
                float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
                foreach (var row in ToothRows(t))
                {
                    // (from the masonry's end into the rock; below zero: into the wall)
                    // (a stone's leaning ends reach up to 6 cm past its box: it stays that much clear of the tooth,
                    // and inside the strip the rock keeps free of its own stones)
                    float near = row.missing ? -R(0.12f, 0.32f) : row.length + R(0.1f, 0.16f);
                    float far = row.missing ? R(0.3f, 0.6f) : row.length >= 0.2f ? TeethStrip - R(0.07f, 0.15f) : R(0.5f, 0.8f);
                    float h = R(0.3f, 0.4f), up = R(-1f, 1f), tilt = R(-5f, 5f) * rough, proud = R(0.07f, JoinStoneProud), bevel = R(0.04f, 0.07f);
                    int shape = rnd.Next();
                    Color tone = StoneTone(rnd, 1.05f);
                    bool none = !row.missing && rnd.NextDouble() < 0.2;
                    float w = far - near;
                    if (none || w < 0.28f) continue;
                    h = Mathf.Min(h, w / 1.05f);
                    float band = row.top - row.foot;
                    var centre = new Vector2(t.edge + t.side * (near + far) * 0.5f, t.courses + (row.top + row.foot) * 0.5f + up * Mathf.Max(0f, band - h) * 0.5f);
                    var stone = RockStone(shape, centre, w, h, tilt);
                    // (the part of it on the rock's side has rock behind it)
                    bool held = true;
                    foreach (var p in stone)
                    {
                        float px = t.side > 0 ? Mathf.Max(p.x, t.edge + 0.06f) : Mathf.Min(p.x, t.edge - 0.06f);
                        if (!PointInPolygon(new Vector2(px, p.y), outline)) { held = false; break; }
                    }
                    if (!held) continue;
                    b.tint = tone;
                    StonePoly(b, stone, z, proud, bevel);
                }
            }

            foreach (var s in joins.rubble)
            {
                var rnd = new System.Random(s.seed * 2731 + 3);
                float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
                int pieces = 4 + rnd.Next(4);
                for (int i = 0; i < pieces; i++)
                {
                    // (most of it close under the wall, the largest pieces there too)
                    float u = R(0f, 1f); u *= u;
                    float big = Mathf.Lerp(1f, 0.6f, u);
                    var size = new Vector3(R(0.3f, RubbleLargest) * big, R(0.16f, 0.28f) * big, R(0.22f, 0.4f) * big);
                    float away = 0.2f + size.x * 0.5f + u * Mathf.Max(0f, s.room - 0.3f - size.x);
                    float front = R(0.45f, RubbleDeepest);
                    var turn = Quaternion.Euler(R(-10f, 10f), R(-70f, 70f), R(-22f, 22f));
                    float sink = R(0.3f, 0.45f);
                    b.tint = StoneTone(rnd, 0.95f);
                    b.Box(new Vector3(s.x + s.dir * away, size.y * sink, z + front), size, turn);
                }
            }
        }
    }
}
