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
        /// <summary>uv.y of every vertex of a leaf (a stem's is 0..1 along it): how tests and tools tell them apart.
        /// A leaf's stalk and foot have uv.x 0, its lobes and notches 0.5, its tip 1.</summary>
        public const float IvyLeafMark = 2f;
        /// <summary>(v0.256.0) A leaf is laid as this many vertices: its stalk (two at the stem, one in the leaf's foot),
        /// then its two halves, the one to the left of its midrib and the one to the right, each its foot, the lobe at
        /// its base, a notch, the lobe at its side, a notch and its tip (the right half the other way round).</summary>
        public const int IvyLeafVertices = 15;
        /// <summary>How much of the wind a leaf's lobes and its tip take (a stem takes none: it clings to the stone). The
        /// shader squares it: in the strongest gust (24 cm at a blade's tip) a leaf's tip is carried 2 cm, its lobes 1 cm.</summary>
        public const float IvyLobeWind = 0.22f, IvyTipWind = 0.3f;
        /// <summary>A stem's tone: a multiple of the material's colour (the palest blade of grass) in linear light - 3
        /// is about 1.7 times as bright on the screen. The stone of a face is 0.5 to 1.2 of it.</summary>
        public const float IvyStemTone = 0.12f;
        /// <summary>(v0.256.0, the user: "Brectan tmavsi a hezci.") A leaf is folded along its midrib. The half turned
        /// from the moon is ink, darker than the stone (from its darkest to its lightest); the half turned to the moon
        /// is the stone's own grey on a leaf that lies at the back and a little lighter than the stone on one that
        /// lies in front. A leaf of one pale tone all over (2.2 to 3.6, v0.255.0) read as paper stuck on the wall.</summary>
        public const float IvyLeafShadeDark = 0.14f, IvyLeafShadeLight = 0.32f, IvyLeafLitBack = 0.75f, IvyLeafLitFront = 2f;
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
            var b = new Builder(1);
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
                    nextLeaf += R(0.085f, 0.15f) * (1f + 0.5f * t);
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

        /// <summary>(v0.256.0) An ivy leaf on its stalk: the stalk leaves the stem at <paramref name="from"/> towards
        /// <paramref name="stalkTo"/> (degrees from straight down), the leaf hangs from its end with its tip to the
        /// ground. Five lobes: the long one at its tip, one to each side, a small one each side of its foot, which
        /// they leave heart-shaped. It is folded along its midrib (see <see cref="IvyLeafShadeDark"/>). None is drawn
        /// off the face; one that would stand over the lip hangs that much lower.</summary>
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
            // along the leaf and across it, in its own length. Its left half from its foot round to its tip, then its
            // right half back from its tip to its foot.
            Vector2 P(float along, float side) => foot + d * (along * size) + across * (side * size);
            var pts = new[]
            {
                foot, P(-0.1f, -0.42f * broadL), P(0.17f, -0.35f * broadL), P(0.45f, -0.56f * broadL), P(0.55f, -0.27f * broadL), P(longer, curl),
                P(longer, curl), P(0.55f, 0.27f * broadR), P(0.45f, 0.56f * broadR), P(0.17f, 0.35f * broadR), P(-0.1f, 0.42f * broadR), foot,
            };
            float top = float.NegativeInfinity;
            foreach (var v in pts) top = Mathf.Max(top, v.y);
            float lower = Mathf.Max(0f, top - (IvyUnderLip - 0.002f));
            if (lower > 0f) for (int i = 0; i < pts.Length; i++) pts[i].y -= lower;
            // (and none past the face's ends or its foot; right under the lip the plants stand clear of the ends)
            foreach (var v in pts) if (v.y <= -0.05f && !PointInPolygon(v, outline)) return;

            // a leaf at the back lies close to the stone and is the stone's grey, one in front stands off it and
            // catches the moon; its heart, where its veins meet, is dark, and so are its notches
            float lift = Mathf.Lerp(0.006f, 0.03f, front);
            float lit = Mathf.Lerp(IvyLeafLitBack, IvyLeafLitFront, front);
            bool leftToTheMoon = Vector2.Dot(-across, IvyMoon) > 0f;
            float toneL = leftToTheMoon ? lit : shade, toneR = leftToTheMoon ? shade : lit;
            int V(Vector2 v, float tone, float u, float wind, float before)
            {
                b.tint = new Color(tone, tone, tone, 1f);
                // (each point as far before the face as the face needs there: a leaf that starts near the lip and
                // ends over a proud stone lies over it)
                return b.Vert(new Vector3(v.x, Mathf.Min(v.y, IvyUnderLip), -IvyProud(v.y, look) - before), Vector3.back, new Vector2(u, IvyLeafMark), new Vector2(0f, wind));
            }

            // its stalk, from the stem into its foot
            var stalkAlong = pts[0] + d * (0.05f * size) - from;
            var stalkAcross = stalkAlong.sqrMagnitude > 1e-8f ? new Vector2(-stalkAlong.y, stalkAlong.x).normalized * 0.005f : Vector2.zero;
            float stalkTone = IvyStemTone * 1.3f;
            int s1 = V(from + stalkAcross, stalkTone, 0f, 0f, 0.003f);
            int s0 = V(from - stalkAcross, stalkTone, 0f, 0f, 0.003f);
            int s2 = V(from + stalkAlong, stalkTone, 0f, 0f, lift - 0.002f);
            b.Tri(s1, s0, s2);

            // its halves: the foot, the lobe at its base, a notch, the lobe at its side, a notch, its tip
            float[] share = { 0.5f, 0.9f, 0.72f, 1.08f, 0.78f, 1f };
            float[] wind = { 0f, IvyLobeWind, IvyLobeWind, IvyLobeWind, IvyLobeWind, IvyTipWind };
            float[] before = { 0f, 0.004f, 0.006f, 0.008f, 0.008f, 0.014f };
            var l = new int[6];
            var r = new int[6];
            for (int i = 0; i < 6; i++) l[i] = V(pts[i], toneL * share[i], i == 0 ? 0f : i == 5 ? 1f : 0.5f, wind[i], lift + before[i]);
            for (int i = 0; i < 6; i++) r[i] = V(pts[6 + i], toneR * share[5 - i], i == 5 ? 0f : i == 0 ? 1f : 0.5f, wind[5 - i], lift + before[5 - i]);
            for (int i = 1; i < 5; i++) b.Tri(l[0], l[i], l[i + 1]);
            for (int i = 0; i < 4; i++) b.Tri(r[5], r[i], r[i + 1]);
        }
    }
}
