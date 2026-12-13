using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.World
{
    /// <summary>A terrain block as its neighbours see it: its box in the level and what it is made of.</summary>
    public struct TerrainBox
    {
        public float left, right, top, bottom;
        public TerrainStyle style;
    }

    /// <summary>
    /// What the front face of a terrain block has to know of the blocks whose front lies in one plane with its own.
    /// Everything here is in the block's own space: x from its middle, y from its top (down is negative).
    /// <para>
    /// (v0.260.0) Two quiet things are left of step B of the stones and the bricks: the seam of two blocks side by
    /// side is closed, and the rock sets no stone of its own where masonry stands in it. The worked joins
    /// of v0.259.0 - the masonry's courses standing out into the rock in teeth, the rock's stones between them, a
    /// foundation of rough stones under a wall on rock, fallen bricks in the corner - are gone: the user, on the
    /// stills before and after, 2026-12-13: "Tyvlo to je jak pest na oko ty prechody", and chose the straight
    /// seams of step A back. They made the seam louder, not quieter: a row of pale stones along it, a lumpy row
    /// under the wall. Do not bring them back unasked.
    /// </para>
    /// </summary>
    public sealed class TerrainJoins
    {
        /// <summary>
        /// Another block's side lies against this one's at <see cref="edge"/> (<see cref="side"/> +1: this block's
        /// right side), from <see cref="from"/> up to <see cref="to"/>. A block's drawn side wanders up to 2 cm in
        /// and out of its box (<c>ProceduralMeshes.SideRelief</c>), so between two blocks there are slits up to 4 cm
        /// wide and as deep as the blocks: with the camera straight before one, the pale haze behind showed through
        /// as a hairline. Each of the two lays a strip of its own face out to the seam, so the seam is a straight
        /// line where the boxes meet and each face has its own look up to it. One strip lies over (of two makes
        /// the masonry's, of one make the left block's) and ends at its block's own side; the other lies
        /// <see cref="under"/> it and goes on <see cref="reach"/> past its block's side - to the other block's
        /// side and a little beneath its strip, so that no crack is left between the two.
        /// (v0.259.0 had one strip a seam, laid by one of the two over both: on a lit rock it was 3.5 cm of the
        /// wall's dark bed, ending in a step at both its ends.)
        /// </summary>
        public struct Seam
        {
            public float edge, from, to, reach;
            public int side;
            public bool under;
        }

        public readonly List<Seam> seams = new List<Seam>();
        /// <summary>Rock: masonry stands in it here (a wall let into the rock, both fronts in one plane). It sets no
        /// proud stone of its own there - they came through the bricks.</summary>
        public readonly List<Rect> clear = new List<Rect>();

        public bool Any => seams.Count + clear.Count > 0;

        /// <summary>Two blocks touch when they are this near (m).</summary>
        public const float Touch = 0.05f;

        /// <summary>A number that changes when the joins do: a block built with one is rebuilt when it has another.
        /// It does not depend on the order the joins stand in: the blocks round a block are found in no order that
        /// holds (a block with a neighbour on both its sides had another stamp after its level had loaded than
        /// while it did). Never 0 for a block that has joins.</summary>
        public int Stamp()
        {
            unchecked
            {
                int sum = 0, h = 0;
                void Begin(int kind) { h = 17 + kind; }
                void F(float v) { h = h * 31 + Mathf.RoundToInt(v * 100f); }
                void I(int v) { h = h * 31 + v; }
                void End() { h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12; sum += h; }
                foreach (var c in clear) { Begin(2); F(c.xMin); F(c.yMin); F(c.xMax); F(c.yMax); End(); }
                foreach (var s in seams) { Begin(5); F(s.edge); F(s.from); F(s.to); I(Mathf.RoundToInt(s.reach * 1000f)); I(s.side); I(s.under ? 1 : 0); End(); }
                return sum != 0 || !Any ? sum : 1;
            }
        }

        /// <summary>
        /// The joins of <paramref name="self"/> with the blocks round it (<paramref name="others"/>: every block
        /// whose front lies in its plane, of either make; <paramref name="skip"/>: where it is in that list
        /// itself, if it is). Null when it meets nothing.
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

                // Side against side: each of the two lays its own face out to the seam.
                for (int side = -1; side <= 1; side += 2)
                {
                    float mine = side > 0 ? self.right : self.left, theirs = side > 0 ? o.left : o.right;
                    if (Mathf.Abs(mine - theirs) > Touch) continue;
                    // (a block's lower corner is cut off, its top corner chipped: the strips keep off both)
                    float low = Mathf.Max(self.bottom, o.bottom) + ProceduralMeshes.SeamOverFoot, high = Mathf.Min(self.top, o.top) - ProceduralMeshes.SeamUnderTop;
                    if (high - low < ProceduralMeshes.SeamLeast) continue;
                    bool under = o.style != self.style ? rock : side < 0;
                    (j ?? (j = new TerrainJoins())).seams.Add(new Seam
                    {
                        edge = mine - cx, side = side, from = low - self.top, to = high - self.top, under = under,
                        reach = under ? side * (theirs - mine) + ProceduralMeshes.SeamLap : 0f
                    });
                }

                // Masonry stands in the rock: the rock's proud stones would come through the bricks.
                if (!rock || o.style == self.style) continue;
                float ol = Mathf.Max(o.left, self.left), ori = Mathf.Min(o.right, self.right);
                float ob = Mathf.Max(o.bottom, self.bottom), ot = Mathf.Min(o.top, self.top);
                if (ori - ol > Touch && ot - ob > Touch)
                    (j ?? (j = new TerrainJoins())).clear.Add(Rect.MinMaxRect(ol - 0.06f - cx, ob - 0.06f - self.top, ori + 0.06f - cx, ot + 0.06f - self.top));
            }
            return j;
        }
    }

    public static partial class ProceduralMeshes
    {
        /// <summary>The height of one course of masonry, joint and all (m).</summary>
        public const float MasonryCourse = 0.48f;
        /// <summary>Of all a wall's bricks this share has fallen out (v0.259.0: with every brick in its place the
        /// masonry read as very regular) - a little less, as never two side by side do (v0.260.0).</summary>
        public const float MasonryMissing = 0.06f;

        /// <summary>
        /// The strips that close a seam (<see cref="TerrainJoins.Seam"/>). Each is a strip of its block's own face:
        /// it begins this far inside the block's side (more than <see cref="SideRelief"/>: the side wanders) and
        /// lies this proud of the face - the one over, and the one under (both under every chamfer: the coping's
        /// begins 2 mm off the face, a brick's 6 mm, a rock's stone's 2.4 mm). The one under goes this far past
        /// the other block's side, beneath its strip.
        /// </summary>
        public const float SeamCover = 0.035f, SeamProud = 0.0015f, SeamProudUnder = 0.0008f, SeamLap = 0.006f;
        /// <summary>The strips keep this far over the higher of the two feet (a block's lower corner is cut off over its
        /// lowest half metre) and under the lower of the two tops (<see cref="CornerChip"/>); a seam shorter than
        /// the last gets none.</summary>
        public const float SeamOverFoot = 0.5f, SeamUnderTop = 0.03f, SeamLeast = 0.3f;

        /// <summary>A number from 0 to 1 that depends on the three and on nothing else: which brick of which course of
        /// which wall has fallen out does not depend on what else the wall's random stream was asked.</summary>
        public static float Hash01(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; h *= 0x27d4eb2du; h ^= h >> 13;
                return (h & 0xffffffu) / 16777216f;
            }
        }
    }
}
