using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.World
{
    public static partial class ProceduralMeshes
    {
        // ------------------------------------------------------------------ Ivy (v0.255.0)

        /// <summary>How ivy lies on a block's front face (the user: "Muzem udelat nejake popinave veci na bok tech
        /// kamenych bloku? Neco jako brectan?").</summary>
        public struct IvyLook
        {
            /// <summary>The chance that a stretch of the lip <see cref="IvyPlantBreadth"/> long carries a plant, 0..1.</summary>
            public float cover;
            /// <summary>How far down the face the longest leaders creep (m).</summary>
            public float reach;
            /// <summary>The largest leaves' length (m).</summary>
            public float leaf;
            /// <summary>How far before the face it lies at the lip, and over the face's proud stones (m): it creeps
            /// over them, not through them.</summary>
            public float proudAtLip, proudOverRelief;
            /// <summary>Metres under the top from which, and by which, it has come out over the relief.</summary>
            public float reliefFrom, reliefBy;
        }

        /// <summary>A plant's share of the lip (m): the lip is cut into stretches this long, each with a plant or bare.</summary>
        public const float IvyPlantBreadth = 1.6f;
        /// <summary>A stem is laid in steps this long (m).</summary>
        public const float IvyStep = 0.08f;
        /// <summary>How far inside the face's outline a stem keeps (m).</summary>
        public const float IvyInset = 0.07f;
        /// <summary>Nothing of it stands higher than this under the lip (m, negative): the top is the grass's.</summary>
        public const float IvyUnderLip = -0.006f;
        /// <summary>uv2.x of every vertex of a leaf (a stem's is 0): how tests and tools tell them apart. (uv2.y is the
        /// wind's weight; a leaf's uv is its place in the leaf's shape.)</summary>
        public const float IvyLeafMark = 2f;
        /// <summary>(v0.257.0) A leaf is laid as this many vertices: its stalk (two at the stem, one in the leaf's foot),
        /// then the two halves of its card, left of its midrib and right of it, four corners each: the left half its
        /// outer corner behind the foot, the midrib there, the midrib past the tip, its outer corner there; the right
        /// half the midrib behind the foot, its outer corner there, its outer corner past the tip, the midrib there.</summary>
        public const int IvyLeafVertices = 11;
        /// <summary>How much of the wind the far end of a leaf's card takes (its near end, behind the foot, and a stem
        /// take none: they cling to the stone). The shader squares it: in the strongest gust (24 cm at a blade's tip)
        /// a leaf's tip is carried 2 cm, its side lobes 1 cm.</summary>
        public const float IvyTipWind = 0.3f;

        // ------------------------------------------------------------------ the leaf's round outline (v0.257.0)

        /// <summary>The middle of the leaf's shape in its square (-1..1 both ways, the tip up): its lobes are
        /// measured from here.</summary>
        public const float IvyLeafMiddle = -0.16f;
        /// <summary>Where its side lobes and the lobes at its foot point (degrees from its tip, to either side).</summary>
        public const float IvyLeafSideLobe = 70f, IvyLeafFootLobe = 150f;

        /// <summary>(v0.257.0, the user on the leaves of v0.256.0: "Nechci aby byli hranate") The outline of an ivy
        /// leaf, round: how far from <see cref="IvyLeafMiddle"/> its edge lies in the direction
        /// <paramref name="degrees"/> from its tip (the same to either side). Five lobes - the long one at its tip, one
        /// to each side, a small one each side of its foot, which they leave heart-shaped - each a smooth swell, with
        /// smooth shallow bays between: nowhere a corner, and a full leaf (it fills 0.64 of its box; the polygon of
        /// v0.256.0 filled half of its, and from the game's distance read as a star). The leaf's cut-out texture is
        /// drawn from it (LevelKitMaterials) and the leaves' cards are laid by it.</summary>
        public static float IvyLeafEdge(float degrees)
        {
            float a = Mathf.Abs(Mathf.DeltaAngle(0f, degrees));
            float Swell(float at, float broad) { float x = (a - at) / broad; return Mathf.Exp(-x * x); }
            float tip = Swell(0f, 23f);
            float side = Swell(IvyLeafSideLobe, 26f) + Swell(-IvyLeafSideLobe, 26f);
            float foot = Swell(IvyLeafFootLobe, 17f) + Swell(360f - IvyLeafFootLobe, 17f);
            // (the notch where its stalk joins it, between the two lobes at its foot)
            return 0.62f + 0.42f * tip + 0.2f * side + 0.17f * foot - 0.1f * Swell(180f, 13f);
        }

        /// <summary>A point of the leaf's outline in its square, <paramref name="degrees"/> from its tip (to +x positive).</summary>
        public static Vector2 IvyLeafOutline(float degrees)
        {
            float r = IvyLeafEdge(degrees);
            return new Vector2(r * Mathf.Sin(degrees * Mathf.Deg2Rad), IvyLeafMiddle + r * Mathf.Cos(degrees * Mathf.Deg2Rad));
        }

        /// <summary>The leaf's shape for its cut-out texture: 1 inside the leaf, 0 outside, a soft ramp across its edge
        /// (the shader cuts at a half; a soft edge stays round when the leaf is seen large). x and y -1..1.</summary>
        public static float IvyLeafAlpha(float x, float y)
        {
            float dy = y - IvyLeafMiddle;
            float r = Mathf.Sqrt(x * x + dy * dy);
            return Mathf.Clamp01(0.5f + (IvyLeafEdge(Mathf.Atan2(x, dy) * Mathf.Rad2Deg) - r) * 14f);
        }

        /// <summary>How much lighter than the leaf's blade a vein is where it is thickest (a multiple of its tone).</summary>
        public const float IvyVeinTone = 1.5f;

        /// <summary>The leaf's veins: what its tone is multiplied by at a point of its square - 1 on the blade, up to
        /// <see cref="IvyVeinTone"/> on a vein. Pale on the dark leaf, as an ivy's are: its midrib to its tip and a
        /// vein from its foot into each lobe, each thinning and fading towards its end, a small one each side off the
        /// midrib. They are painted into the colours of the leaf's texture (its shape is the alpha); from the game's
        /// distance they are not seen, from close they make it an ivy's leaf.</summary>
        public static float IvyLeafVeins(float x, float y)
        {
            var p = new Vector2(Mathf.Abs(x), y);
            var foot = new Vector2(0f, IvyLeafFootAt);
            float vein = IvyVein(p, foot, new Vector2(0f, IvyLeafTipAt), 0.9f, 1f);
            vein = Mathf.Max(vein, IvyVein(p, foot, IvyLeafOutline(IvyLeafSideLobe), 0.88f, 0.9f));
            vein = Mathf.Max(vein, IvyVein(p, foot, IvyLeafOutline(IvyLeafFootLobe), 0.8f, 0.7f));
            vein = Mathf.Max(vein, IvyVein(p, new Vector2(0f, 0.12f), new Vector2(0.3f, 0.42f), 1f, 0.55f));
            return Mathf.Lerp(1f, IvyVeinTone, vein);
        }

        /// <summary>How much of a vein from <paramref name="from"/> towards <paramref name="to"/> (it stops at
        /// <paramref name="reach"/> of the way) lies on the point: 0 off it, <paramref name="strength"/> at its root.</summary>
        static float IvyVein(Vector2 p, Vector2 from, Vector2 to, float reach, float strength)
        {
            var along = (to - from) * reach;
            float t = Mathf.Clamp01(Vector2.Dot(p - from, along) / along.sqrMagnitude);
            float off = (p - (from + along * t)).magnitude;
            float half = Mathf.Lerp(0.022f, 0.006f, t);
            return Mathf.Clamp01(1f - (off - half) / 0.012f) * Mathf.Lerp(1f, 0.35f, t) * strength;
        }

        /// <summary>The height of the leaf's tip and of its foot (where its stalk joins it) in its square.</summary>
        public static float IvyLeafTipAt => IvyLeafMiddle + IvyLeafEdge(0f);
        public static float IvyLeafFootAt => IvyLeafMiddle - IvyLeafEdge(180f);
        /// <summary>A stem's tone: a multiple of the material's colour (the palest blade of grass) in linear light - 3
        /// is about 1.7 times as bright on the screen. The stone of a face is 0.5 to 1.2 of it.</summary>
        public const float IvyStemTone = 0.12f;
        /// <summary>(v0.256.0, the user: "Brectan tmavsi a hezci.") The moon's light falls across a leaf. Its edge
        /// turned from the moon is ink, darker than the stone (from its darkest to its lightest); its edge turned to
        /// the moon is the stone's darker grey on a leaf that lies at the back and a little lighter than the stone on
        /// one that lies in front. A leaf of one pale tone all over (2.2 to 3.6, v0.255.0) read as paper stuck on the
        /// wall. (v0.257.0) Between its two edges the tone falls smoothly: in v0.256.0 each half had its own tone, and
        /// the straight line between them down the midrib made every leaf two shards - on the stone often only the
        /// dark half was seen, a half leaf with a straight side ("Nechci aby byli hranate").</summary>
        public const float IvyLeafShadeDark = 0.12f, IvyLeafShadeLight = 0.26f, IvyLeafLitBack = 0.55f, IvyLeafLitFront = 1.9f;
        /// <summary>The tone along a leaf's midrib, between its dark edge (0) and its lit one (1): nearer the dark, so
        /// the midrib is a soft valley. And how dark the leaf is behind its foot, at its heart where its veins meet,
        /// against its far end.</summary>
        public const float IvyLeafRib = 0.3f, IvyLeafHeart = 0.7f;
        /// <summary>Where the moon stands, seen on the face (up and to +x).</summary>
        static readonly Vector2 IvyMoon = new Vector2(0.55f, 0.835f);

        /// <summary>How far before the face ivy lies <paramref name="y"/> under the top (y is negative).</summary>
        public static float IvyProud(float y, IvyLook look)
        {
            float k = Mathf.Clamp01(Mathf.InverseLerp(look.reliefFrom, Mathf.Max(look.reliefFrom + 1e-3f, look.reliefBy), -y));
            k = k * k * (3f - 2f * k);
            return Mathf.Lerp(look.proudAtLip, look.proudOverRelief, k);
        }

        /// <summary>
        /// Ivy over a block's front face: plants that come over the lip (y = 0) and creep down the face in the plane
        /// z = 0 (a little before it: <see cref="IvyProud"/>), their stems wandering and forking, leaves on both
        /// sides, larger near the lip. It keeps inside <paramref name="outline"/> (the face, see
        /// <see cref="TerrainOutline"/>). uv2.y is the wind's weight: only the leaves flutter.
        /// </summary>
        public static Mesh Ivy(int seed, IReadOnlyList<Vector2> outline, float width, float height, IvyLook look)
        {
            var rnd = new System.Random(seed);
            var b = new Builder(2);     // its stems and stalks (the grass's ink), its leaves (the leaf's cut-out ink)
            float hw = width * 0.5f - 0.3f;      // clear of the chipped corners
            if (hw > 0.2f && look.cover > 0f && look.reach > 0.1f)
            {
                int slots = Mathf.Max(1, Mathf.RoundToInt(hw * 2f / IvyPlantBreadth));
                float slot = hw * 2f / slots;
                for (int i = 0; i < slots; i++)
                {
                    // (all drawn for every stretch, so that a block's plants stay where they are when its cover changes)
                    float chance = (float)rnd.NextDouble();
                    float at = 0.2f + 0.6f * (float)rnd.NextDouble();
                    float size = 0.55f + 0.45f * (float)rnd.NextDouble();
                    int plantSeed = rnd.Next();
                    if (chance >= look.cover) continue;
                    IvyPlant(b, new System.Random(plantSeed), outline, -hw + (i + at) * slot, size, height, look, hw + 0.05f);
                }
            }
            return b.ToMesh("Ivy");
        }

        static void IvyPlant(Builder b, System.Random rnd, IReadOnlyList<Vector2> outline, float x0, float size, float height, IvyLook look, float within)
        {
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            float reach = Mathf.Min(look.reach * size, height * 0.85f);
            int leaders = 2 + rnd.Next(3);
            for (int i = 0; i < leaders; i++)
            {
                // side by side over the lip, a hand or two apart, each on its own way down: the middle ones the
                // longest, the outer ones leaning a little outwards (a curtain over the edge, not a fan from a point)
                float u = (i + 0.5f) / leaders * 2f - 1f;
                float heading = u * 22f + R(-12f, 12f);
                float len = reach * (1f - 0.45f * Mathf.Abs(u)) * R(0.7f, 1f);
                var from = new Vector2(Mathf.Clamp(x0 + u * 0.4f * size + R(-0.08f, 0.08f), -within, within), -0.01f);
                IvyStem(b, rnd, outline, from, heading, heading * 0.4f, len, 0, look, reach);
            }
        }

        static bool IvyInside(IReadOnlyList<Vector2> outline, Vector2 p, Vector2 dir)
        {
            if (p.y > -0.005f) return false;
            if (p.y < -0.05f && !PointInPolygon(p, outline)) return false;
            // (ahead of it and under it: it stops short of the face's ends and of its ragged foot)
            return PointInPolygon(p + dir * IvyInset, outline) && PointInPolygon(p + Vector2.down * IvyInset, outline);
        }

        static Vector2 IvyDir(float degrees) => new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), -Mathf.Cos(degrees * Mathf.Deg2Rad));

        /// <summary>One stem from <paramref name="from"/>, heading <paramref name="heading"/> degrees from straight
        /// down (to +x positive), wandering about <paramref name="drift"/>; order 0 a leader, 1 a branch, 2 a twig.</summary>
        static void IvyStem(Builder b, System.Random rnd, IReadOnlyList<Vector2> outline, Vector2 from, float heading, float drift,
            float length, int order, IvyLook look, float reach)
        {
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);

            // its way down the face first: where it would leave the face it turns down, then gives up
            var way = new List<Vector2> { from };
            var turn = new List<float> { heading };
            int steps = Mathf.Max(2, Mathf.RoundToInt(length / IvyStep));
            float ang = heading, bend = 0f;
            var p = from;
            for (int s = 0; s < steps; s++)
            {
                // (its bend changes little from step to step: it curves, it does not zigzag)
                bend = Mathf.Lerp(bend, R(-15f, 15f), 0.4f);
                ang = Mathf.Clamp(Mathf.Lerp(ang + bend, drift, 0.07f), -105f, 105f);
                var q = p + IvyDir(ang) * IvyStep;
                if (!IvyInside(outline, q, IvyDir(ang)))
                {
                    ang = Mathf.Lerp(ang, 0f, 0.7f);
                    drift *= 0.3f;
                    q = p + IvyDir(ang) * IvyStep;
                    if (!IvyInside(outline, q, IvyDir(ang))) break;
                }
                p = q;
                way.Add(p);
                turn.Add(ang);
            }
            if (way.Count < 3) return;

            float w0 = order == 0 ? 0.026f : order == 1 ? 0.017f : 0.011f;
            float leafScale = order == 0 ? 1f : order == 1 ? 0.85f : 0.7f;
            int pl = -1, pr = -1;
            int side = rnd.Next(2) * 2 - 1, forkSide = rnd.Next(2) * 2 - 1;
            float nextLeaf = R(0.04f, 0.1f), nextFork = R(0.16f, 0.34f);
            int n = way.Count;
            var forks = new List<(Vector2 at, float heading, float length)>();
            var leaves = new List<(Vector2 at, float stalkTo, float size)>();
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / (n - 1), run = i * IvyStep;
                var at = way[i];
                var dir = IvyDir(turn[i]);
                var across = new Vector2(-dir.y, dir.x);
                float half = w0 * 0.5f * (1f - 0.75f * t);
                float z = -IvyProud(at.y, look);
                float tone = IvyStemTone * (order == 0 ? 1f : 1.15f);
                b.tint = new Color(tone * GrassShadedEdge, tone * GrassShadedEdge, tone * GrassShadedEdge, 1f);
                int l = b.Vert(new Vector3(at.x - across.x * half, Mathf.Min(at.y - across.y * half, IvyUnderLip), z), Vector3.back, new Vector2(0f, t), Vector2.zero);
                b.tint = new Color(tone, tone, tone, 1f);
                int r = b.Vert(new Vector3(at.x + across.x * half, Mathf.Min(at.y + across.y * half, IvyUnderLip), z), Vector3.back, new Vector2(1f, t), Vector2.zero);
                if (i > 0) { b.Tri(pl, r, l); b.Tri(pl, pr, r); }
                pl = l; pr = r;

                if (run >= nextLeaf)
                {
                    // on a stalk to one side and the other; smaller towards the stem's end and down the face
                    float out_ = turn[i] + side * R(55f, 100f);
                    float deep = Mathf.Clamp01(-at.y / Mathf.Max(0.3f, reach));
                    float size = look.leaf * leafScale * Mathf.Lerp(1f, 0.6f, t) * Mathf.Lerp(1f, 0.72f, deep) * R(0.75f, 1.15f);
                    leaves.Add((at, out_, size));
                    side = -side;
                    nextLeaf += R(0.07f, 0.125f) * (1f + 0.5f * t);
                }
                if (order < 2 && run >= nextFork)
                {
                    float left = (n - 1 - i) * IvyStep;
                    if (left > 0.2f)
                    {
                        float h = turn[i] + forkSide * R(38f, 72f);
                        forks.Add((at, h, Mathf.Clamp(left * R(0.5f, 0.85f), 0.2f, order == 0 ? 0.95f : 0.45f)));
                        forkSide = -forkSide;
                    }
                    nextFork += order == 0 ? R(0.2f, 0.4f) : R(0.24f, 0.5f);
                }
            }
            foreach (var f in leaves) IvyLeaf(b, rnd, outline, f.at, f.stalkTo, f.size, look);
            foreach (var f in forks) IvyStem(b, rnd, outline, f.at, f.heading, f.heading * 0.55f, f.length, order + 1, look, reach);
        }

        /// <summary>An ivy leaf on its stalk: the stalk leaves the stem at <paramref name="from"/> towards
        /// <paramref name="stalkTo"/> (degrees from straight down), the leaf hangs from its end with its tip to the
        /// ground. (v0.257.0) The leaf is a card with its round shape cut out of it by the leaf's material
        /// (<see cref="IvyLeafEdge"/>) - until then it was ten triangles with corners. The moon's light falls across
        /// it (see <see cref="IvyLeafShadeDark"/>). None is drawn off the face; one that would stand over the lip
        /// hangs that much lower.</summary>
        static void IvyLeaf(Builder b, System.Random rnd, IReadOnlyList<Vector2> outline, Vector2 from, float stalkTo, float size, IvyLook look)
        {
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            // (always drawn from the same count of random numbers, drawn or not)
            float stalk = R(0.2f, 0.5f) * size, hang = Mathf.Lerp(stalkTo, R(-18f, 18f), R(0.5f, 0.8f));
            float front = R(0f, 1f), shade = R(IvyLeafShadeDark, IvyLeafShadeLight);
            float curl = R(-0.1f, 0.1f), longer = R(0.9f, 1.1f), broadL = R(0.85f, 1.12f), broadR = R(0.85f, 1.12f);

            var foot = from + IvyDir(stalkTo) * stalk;
            var d = IvyDir(hang);
            var across = new Vector2(-d.y, d.x);
            // a point of the leaf's square (x across it, y to its tip) on the face: the square is stretched to the
            // leaf's own length and each half's breadth, and leans to the side its tip curls to
            float footAt = IvyLeafFootAt, unit = size / (IvyLeafTipAt - footAt);
            Vector2 P(float x, float y)
            {
                float along = (y - footAt) * unit * longer;
                return foot + d * along + across * (x * unit * (x < 0f ? broadL : broadR) + curl * along);
            }
            Vector2 P2(Vector2 v) => P(v.x, v.y);

            // the whole card under the lip
            float top = float.NegativeInfinity;
            for (int ix = -1; ix <= 1; ix += 2) for (int iy = -1; iy <= 1; iy += 2) top = Mathf.Max(top, P(ix, iy).y);
            foot.y -= Mathf.Max(0f, top - (IvyUnderLip - 0.002f));
            // and none of the leaf itself past the face's ends or its foot (right under the lip the plants stand clear
            // of the ends): its tip, its side lobes, the lobes at its foot
            foreach (float at in new[] { 0f, IvyLeafSideLobe, -IvyLeafSideLobe, IvyLeafFootLobe, -IvyLeafFootLobe })
            {
                var v = P2(IvyLeafOutline(at));
                if (!PointInPolygon(new Vector2(v.x, Mathf.Min(v.y, -0.05f)), outline)) return;
            }

            // a leaf at the back lies close to the stone and is dark all over, one in front stands off it and its
            // edge to the moon catches the light; from that edge the tone falls smoothly to the other, which is ink
            float lift = Mathf.Lerp(0.006f, 0.03f, front);
            float lit = Mathf.Lerp(IvyLeafLitBack, IvyLeafLitFront, front);
            bool leftToTheMoon = Vector2.Dot(-across, IvyMoon) > 0f;
            float toneL = leftToTheMoon ? lit : shade, toneR = leftToTheMoon ? shade : lit;
            float rib = Mathf.Lerp(shade, lit, IvyLeafRib);
            // (the card is flat, as far before the face as the face needs at the card's lowest point: a leaf that
            // starts near the lip and ends over a proud stone hangs over it, not through its corner)
            float low = Mathf.Min(Mathf.Min(P(-1f, -1f).y, P(1f, -1f).y), Mathf.Min(P(-1f, 1f).y, P(1f, 1f).y));
            float plane = -IvyProud(low, look) - lift;

            // its stalk, from the stem into its foot, in the stems' ink
            var stalkAlong = foot + d * (0.06f * size) - from;
            var stalkAcross = stalkAlong.sqrMagnitude > 1e-8f ? new Vector2(-stalkAlong.y, stalkAlong.x).normalized * 0.005f : Vector2.zero;
            float stalkTone = IvyStemTone * 1.3f;
            int S(Vector2 v, float z)
            {
                b.tint = new Color(stalkTone, stalkTone, stalkTone, 1f);
                return b.Vert(new Vector3(v.x, Mathf.Min(v.y, IvyUnderLip), z), Vector3.back, Vector2.zero, new Vector2(IvyLeafMark, 0f));
            }
            int s1 = S(from + stalkAcross, -IvyProud(from.y, look) - 0.003f);
            int s0 = S(from - stalkAcross, -IvyProud(from.y, look) - 0.003f);
            int s2 = S(from + stalkAlong, plane + 0.001f);
            b.Tri(s1, s0, s2);

            // its card: the two halves meet in one tone at the midrib; darker behind the foot than past the tip
            int V(float x, float y, float tone)
            {
                b.tint = new Color(tone, tone, tone, 1f);
                var v = P(x, y);
                return b.Vert(new Vector3(v.x, Mathf.Min(v.y, IvyUnderLip), plane - (y > 0f ? 0.012f : 0.003f)), Vector3.back,
                    new Vector2(x * 0.5f + 0.5f, y * 0.5f + 0.5f), new Vector2(IvyLeafMark, y > 0f ? IvyTipWind : 0f));
            }
            int l0 = V(-1f, -1f, toneL * IvyLeafHeart), l1 = V(0f, -1f, rib * IvyLeafHeart), l2 = V(0f, 1f, rib), l3 = V(-1f, 1f, toneL);
            int r0 = V(0f, -1f, rib * IvyLeafHeart), r1 = V(1f, -1f, toneR * IvyLeafHeart), r2 = V(1f, 1f, toneR), r3 = V(0f, 1f, rib);
            // (each half cut from its outer corner behind the foot to the midrib past the tip: the same on both sides)
            b.Tri(l0, l2, l1, 1); b.Tri(l0, l3, l2, 1);
            b.Tri(r0, r3, r1, 1); b.Tri(r1, r3, r2, 1);
        }
    }
}
