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
        /// A leaf's foot has uv.x 0, its lobes 0.5, its tip 1.</summary>
        public const float IvyLeafMark = 2f;
        /// <summary>How much of the wind a leaf's lobes and its tip take (a stem takes none: it clings to the stone). The
        /// shader squares it: in the strongest gust (24 cm at a blade's tip) a leaf's tip is carried 2 cm, its lobes 1 cm.</summary>
        public const float IvyLobeWind = 0.22f, IvyTipWind = 0.3f;
        /// <summary>A stem's tone, and a leaf's own tones from the darkest to the lightest: multiples of the material's
        /// colour (the palest blade of grass) in linear light - 3 is about 1.7 times as bright on the screen. The
        /// grass stands black before the light behind it; the ivy lies on dark stone and has to be lighter than the
        /// stone to be seen at all (at the grass's own tones it could not be told from the face), its stems darker.</summary>
        public const float IvyStemTone = 0.12f, IvyLeafDark = 2.2f, IvyLeafLight = 3.6f;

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
            float ang = heading;
            var p = from;
            for (int s = 0; s < steps; s++)
            {
                ang = Mathf.Clamp(Mathf.Lerp(ang + R(-16f, 16f), drift, 0.1f), -105f, 105f);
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

            float w0 = order == 0 ? 0.034f : order == 1 ? 0.022f : 0.014f;
            float leafScale = order == 0 ? 1f : order == 1 ? 0.85f : 0.7f;
            int pl = -1, pr = -1;
            int side = rnd.Next(2) * 2 - 1, forkSide = rnd.Next(2) * 2 - 1;
            float nextLeaf = R(0.04f, 0.1f), nextFork = R(0.16f, 0.34f);
            int n = way.Count;
            var forks = new List<(Vector2 at, float heading, float length)>();
            var leaves = new List<(Vector2 at, float heading, float size)>();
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
                    // to one side and the other, hanging a little towards the ground; smaller towards the stem's end
                    // and down the face
                    float out_ = turn[i] + side * R(40f, 88f);
                    float deep = Mathf.Clamp01(-at.y / Mathf.Max(0.3f, reach));
                    float size = look.leaf * leafScale * Mathf.Lerp(1f, 0.55f, t) * Mathf.Lerp(1f, 0.7f, deep) * R(0.75f, 1.15f);
                    leaves.Add((at, Mathf.Lerp(out_, 0f, 0.3f), size));
                    side = -side;
                    nextLeaf += R(0.055f, 0.1f) * (1f + 0.6f * t);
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
            foreach (var f in leaves) IvyLeaf(b, rnd, outline, f.at, f.heading, f.size, look);
            foreach (var f in forks) IvyStem(b, rnd, outline, f.at, f.heading, f.heading * 0.55f, f.length, order + 1, look, reach);
        }

        /// <summary>A leaf of three lobes with its foot at <paramref name="foot"/>, pointing <paramref name="heading"/>
        /// degrees from straight down. None is drawn over the lip or off the face.</summary>
        static void IvyLeaf(Builder b, System.Random rnd, IReadOnlyList<Vector2> outline, Vector2 foot, float heading, float size, IvyLook look)
        {
            float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            var d = IvyDir(heading);
            var across = new Vector2(-d.y, d.x);
            // (always drawn from the same count of random numbers, drawn or not)
            float own = R(IvyLeafDark, IvyLeafLight), lift = R(0.006f, 0.03f);
            // along the leaf and across it, in its own length: its foot, a lobe, a notch, its tip, a notch, a lobe
            Vector2 P(float along, float side) => foot + d * (along * size) + across * (side * size);
            var lobeL = P(0.28f, -0.46f); var notchL = P(0.54f, -0.24f); var tip = P(1f, 0f); var notchR = P(0.54f, 0.24f); var lobeR = P(0.28f, 0.46f);
            float top = Mathf.Max(Mathf.Max(lobeL.y, lobeR.y), Mathf.Max(tip.y, foot.y));
            if (top > IvyUnderLip - 0.002f) return;
            // (and none past the face's ends or its foot; right under the lip the plants stand clear of the ends)
            bool On(Vector2 v) => v.y > -0.05f || PointInPolygon(v, outline);
            if (!On(tip) || !On(lobeL) || !On(lobeR)) return;

            // the half towards the moon (up and to +x) is the lighter one; the foot is dark, where the leaf stalk is
            float Tone(Vector2 v) => own * (1f + 0.28f * Mathf.Clamp((v.x - foot.x - d.x * size * 0.5f) / (size * 0.45f), -1f, 1f));
            int V(Vector2 v, float tone, float u, float wind, float out_)
            {
                b.tint = new Color(tone, tone, tone, 1f);
                // (each point as far before the face as the face needs there: a leaf that starts near the lip and
                // ends over a proud stone lies over it)
                return b.Vert(new Vector3(v.x, v.y, -IvyProud(v.y, look) - lift - out_), Vector3.back, new Vector2(u, IvyLeafMark), new Vector2(0f, wind));
            }
            int f0 = V(foot, own * 0.5f, 0f, 0f, 0f);
            int a1 = V(lobeL, Tone(lobeL), 0.5f, IvyLobeWind, 0.006f);
            int a2 = V(notchL, Tone(notchL) * 0.85f, 0.5f, IvyLobeWind, 0.008f);
            int a3 = V(tip, Tone(tip), 1f, IvyTipWind, 0.014f);
            int a4 = V(notchR, Tone(notchR) * 0.85f, 0.5f, IvyLobeWind, 0.008f);
            int a5 = V(lobeR, Tone(lobeR), 0.5f, IvyLobeWind, 0.006f);
            b.Tri(f0, a1, a2); b.Tri(f0, a2, a3); b.Tri(f0, a3, a4); b.Tri(f0, a4, a5);
        }
    }
}
