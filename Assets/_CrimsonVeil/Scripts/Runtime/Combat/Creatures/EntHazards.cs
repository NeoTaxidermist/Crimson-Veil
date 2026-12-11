using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>(v0.245.0) The shapes of the Ent's waves, made once and shared: a low clump of roots, a tall thicket of
    /// them, a dead bough - its own grey bark (sub 0), their tips and broken ends crimson (sub 1: the wood of the suicides
    /// bleeds), earth and leaves (sub 2: dark clods, its leaves - near black in ink), the fold at a leaf's edge that the
    /// ink draws crimson (sub 3).</summary>
    public static class EntShapes
    {
        /// <summary>How tall the low roots of its running wave stand, and the tall ones of its comb.</summary>
        public const float LowTall = 1.4f, HighTall = 3.0f;
        /// <summary>How long a bough is from end to end.</summary>
        public const float BoughLength = 1.7f;

        static Mesh low, high, bough;

        /// <summary>How much a root swells at a knot <paramref name="at"/> along it (0-1), <paramref name="t"/> along it.</summary>
        static float Knot(float t, float at) => Mathf.Exp(-(t - at) * (t - at) / (0.07f * 0.07f));

        /// <summary>
        /// One root up out of the floor (from under it), leaning, its tip hooked over like a claw and crimson - gnarled as
        /// the Ent's own (v0.247.0; a smooth spike with thorns till then): it winds about its own line as it climbs, swells
        /// at two knots and kinks at the upper one, its bark deep in furrows, and a shoot forks off it part way up.
        /// </summary>
        static void Root(HazardMesh b, Vector3 foot, float tall, float r0, float lean, float curl, float yaw, float seed)
        {
            const int n = 14;
            var path = new Vector3[n];
            var rad = new float[n];
            var turn = Quaternion.Euler(0f, yaw, 0f);
            float knotA = 0.2f + 0.07f * Mathf.Sin(seed * 1.9f), knotB = 0.5f + 0.08f * Mathf.Sin(seed * 2.7f + 1f);
            float kinkSide = Mathf.Sin(seed * 5.3f) >= 0f ? 1f : -1f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                // (it winds most half way up, not at all at its foot and its tip: the tip stays where its hook puts it)
                float wind = r0 * 1.15f * Mathf.Sin(t * Mathf.PI) * (1f - 0.4f * t), a = t * 7.5f + seed * 2.1f;
                float kink = kinkSide * r0 * 0.7f * Mathf.SmoothStep(0f, 1f, (t - knotB + 0.07f) / 0.14f) * (1f - t);
                var p = new Vector3(lean * t + curl * t * t * t + wind * Mathf.Cos(a) + kink,
                                    -0.25f + (tall + 0.25f) * Mathf.Sin(t * Mathf.PI * 0.5f),
                                    wind * Mathf.Sin(a));
                path[i] = foot + turn * p;
                rad[i] = Mathf.Lerp(r0, 0.004f, Mathf.Pow(t, 0.85f)) * (i == 0 ? 1.3f : 1f) * (1f + 0.55f * Knot(t, knotA) + 0.45f * Knot(t, knotB));
            }
            b.Tube(path, rad, 7, n - 5, 0.3f, seed);
            // thorns off it
            for (int i = 3; i < n - 3; i += 3)
            {
                var along = (path[i + 1] - path[i - 1]).normalized;
                var out_ = Vector3.Cross(along, Vector3.forward * (i % 2 == 0 ? 1f : -1f)).normalized;
                b.Cone(1, path[i], (out_ + along * 0.8f).normalized, rad[i] * 0.45f, rad[i] * 2.2f + 0.05f, 5);
            }
            // a shoot forking off it at its lower knot, hooked and crimson at its tip as the root itself
            int at = Mathf.Clamp(Mathf.RoundToInt(knotA * (n - 1)) + 1, 2, n - 4);
            var up = (path[at + 1] - path[at - 1]).normalized;
            var away = (turn * new Vector3(-kinkSide, 0.1f, 0.45f * Mathf.Cos(seed * 3.1f))).normalized;
            const int m = 6;
            var shoot = new Vector3[m];
            var sr = new float[m];
            float reach = tall * 0.32f;
            for (int i = 0; i < m; i++)
            {
                float t = i / (m - 1f);
                // (no further out than the clump's own breadth: what stands outside where it strikes would lie)
                shoot[i] = path[at] + away * reach * 0.36f * Mathf.Sin(t * Mathf.PI * 0.5f) + up * reach * t * t
                           + turn * new Vector3(0f, 0f, 0.03f * Mathf.Sin(t * 6f + seed));
                sr[i] = Mathf.Lerp(rad[at] * 0.5f, 0.004f, Mathf.Pow(t, 0.8f));
            }
            b.Tube(shoot, sr, 5, m - 2, 0.25f, seed + 3f);
        }

        /// <summary>
        /// A leaf like those on its crown (v0.247.0; a flat five-pointed star till then): round and toothed, crumpled
        /// through and through - its rim folded up and down by turns, the ring inside it the other way - turned its own way
        /// out of the picture, no two alike. Dark (sub 2), two of its outer folds side by side crimson in ink (sub 3).
        /// <paramref name="r"/> m from its middle to its points, its stem end toward <paramref name="angle"/> + 180 degrees.
        /// </summary>
        static void Leaf(HazardMesh b, Vector3 at, float r, float angle, float seed)
        {
            const int points = 10;
            var rim = new Vector3[points];
            var inner = new Vector3[points];
            var turn = Quaternion.Euler(38f * Mathf.Sin(seed * 3.3f), 42f * Mathf.Sin(seed * 5.1f + 1f), angle);
            for (int i = 0; i < points; i++)
            {
                float a = (i + 0.22f * Mathf.Sin(seed * 7.7f + i * 2.9f)) / points * Mathf.PI * 2f + Mathf.PI * 0.5f;
                // a point, a notch, a point - its tip a little the longest
                float k = (i % 2 == 0 ? 1f : 0.78f) * (0.9f + 0.1f * Mathf.Sin(seed * 4.1f + i * 1.7f)) * (i == 0 ? 1.1f : 1f);
                float fold = (i % 2 == 0 ? 1f : -1f) * r * (0.17f + 0.1f * Mathf.Sin(seed * 2.3f + i));
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                rim[i] = at + turn * (dir * r * k + Vector3.forward * fold);
                inner[i] = at + turn * (dir * r * 0.5f * (0.9f + 0.2f * Mathf.Sin(seed * 6.3f + i * 2.1f)) - Vector3.forward * fold * 0.8f);
            }
            int from = Mathf.Abs(Mathf.RoundToInt(seed * 13f)) % points;
            b.Crumpled(2, 3, at + turn * new Vector3(0f, 0f, r * 0.1f), inner, rim, from, 2);
        }

        /// <summary>The low clump of roots of its running wave: three, the tallest <see cref="LowTall"/> - its origin on
        /// the floor under them (their feet run on below it).</summary>
        public static Mesh LowRoots()
        {
            if (low != null) return low;
            var b = new HazardMesh();
            Root(b, Vector3.zero, LowTall, 0.11f, 0.06f, 0.26f, 0f, 1f);
            Root(b, new Vector3(-0.14f, 0f, 0.08f), LowTall * 0.68f, 0.08f, -0.1f, -0.2f, 25f, 2.3f);
            Root(b, new Vector3(0.12f, 0f, -0.07f), LowTall * 0.43f, 0.065f, 0.08f, 0.14f, -30f, 3.7f);
            // clods of earth thrown up round them
            b.Ball(2, new Vector3(-0.24f, 0.02f, -0.08f), 0.07f, 6, 1.2f, 0.9f);
            b.Ball(2, new Vector3(0.22f, 0.02f, 0.1f), 0.055f, 6, 1.1f, 0.8f);
            low = b.Build("EntLowRoots");
            return low;
        }

        /// <summary>The tall thicket of its comb: three thick roots, the tallest <see cref="HighTall"/>.</summary>
        public static Mesh HighRoots()
        {
            if (high != null) return high;
            var b = new HazardMesh();
            Root(b, Vector3.zero, HighTall, 0.2f, 0.08f, 0.36f, 0f, 1.6f);
            Root(b, new Vector3(-0.2f, 0f, 0.1f), HighTall * 0.72f, 0.15f, -0.12f, -0.3f, 30f, 2.9f);
            Root(b, new Vector3(0.18f, 0f, -0.1f), HighTall * 0.5f, 0.12f, 0.14f, 0.2f, -35f, 4.4f);
            b.Ball(2, new Vector3(-0.34f, 0.03f, -0.1f), 0.1f, 6, 1.2f, 0.9f);
            b.Ball(2, new Vector3(0.32f, 0.03f, 0.12f), 0.08f, 6, 1.1f, 0.8f);
            high = b.Build("EntHighRoots");
            return high;
        }

        /// <summary>A dead bough torn from its crown: crooked, lying along x, its broken end bleeding, twigs with a few of
        /// its crumpled dark leaves, crimson at their edges - its origin in its middle.</summary>
        public static Mesh Bough()
        {
            if (bough != null) return bough;
            var b = new HazardMesh();
            const int n = 9;
            var path = new Vector3[n];
            var rad = new float[n];
            float half = BoughLength * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                path[i] = new Vector3(Mathf.Lerp(-half, half, t), 0.1f * Mathf.Sin(t * Mathf.PI) + 0.03f * Mathf.Sin(t * 11f), 0.04f * Mathf.Sin(t * 7f + 1f));
                rad[i] = Mathf.Lerp(0.1f, 0.022f, t);
            }
            b.Tube(path, rad, 7, int.MaxValue, 0.24f, 5.1f);
            // the broken end, bleeding
            b.Cone(1, path[0] + Vector3.right * 0.02f, Vector3.left, 0.085f, 0.09f, 7);
            void Twig(int at, Vector3 dir, float len, float r)
            {
                var foot = path[at];
                var tw = new Vector3[4];
                var tr = new float[4];
                for (int i = 0; i < 4; i++)
                {
                    float t = i / 3f;
                    tw[i] = foot + dir.normalized * len * t + Vector3.up * 0.06f * t * t;
                    tr[i] = Mathf.Lerp(r, 0.006f, t);
                }
                b.Tube(tw, tr, 5, int.MaxValue, 0.2f, at * 1.3f);
                // its crumpled leaves, as on its crown: each its own
                Leaf(b, tw[3] + dir.normalized * 0.1f, 0.19f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f, at * 1.7f + 0.3f);
                Leaf(b, tw[2] + new Vector3(0.07f, 0.1f, 0.02f), 0.165f, 25f + at * 31f, at * 2.9f + 1.1f);
                Leaf(b, tw[1] + new Vector3(-0.07f, -0.09f, -0.02f), 0.145f, 160f - at * 23f, at * 4.3f + 2.2f);
            }
            Twig(2, new Vector3(0.5f, 0.85f, 0.1f), 0.5f, 0.04f);
            Twig(4, new Vector3(0.6f, -0.55f, -0.1f), 0.38f, 0.035f);
            Twig(6, new Vector3(0.4f, 0.9f, -0.05f), 0.42f, 0.028f);
            Leaf(b, path[n - 1] + Vector3.right * 0.12f, 0.17f, -90f, 6.6f);
            bough = b.Build("EntBough");
            return bough;
        }

        /// <summary>How far a bough's twigs reach below and above its middle.</summary>
        public const float BoughBelow = 0.3f, BoughAbove = 0.45f;
    }

    /// <summary>
    /// (v0.245.0, the Backlog: "Ent: kořeny jako běžící vlna a hřeben místo jednotlivých bodců") Roots bursting up through
    /// the Ent's floor, one cell of its waves: the floor cracks and glows crimson for <see cref="ArenaWaves.Warning"/> s,
    /// then the roots shoot up and sink again. Low (<see cref="EntShapes.LowTall"/>) in its running wave - jumped over, or
    /// dashed through as they burst; tall (<see cref="EntShapes.HighTall"/>) in its comb, thorny for as long as they stand
    /// - a crouch does not help, nor a jump (the hero jumps 3.4 m, and twice as high again in the air: he comes down into
    /// them before they sink): run to the gap.
    /// </summary>
    public sealed class RootSurge : MonoBehaviour
    {
        /// <summary>How long they rise and sink; how long after bursting the low ones still strike (then they stand
        /// harmless; the tall ones strike for as long as they stand).</summary>
        public const float Rise = 0.08f, Sink = 0.3f, StrikeFor = 0.08f, Damage = 0.75f;
        /// <summary>How long they stand, and how wide they strike, low and tall. (The tall ones stand longer than the hero
        /// stays over them with both his jumps.)</summary>
        public const float LowStand = 0.3f, HighStand = 0.9f, LowHalf = 0.34f, HighHalf = 0.55f;
        /// <summary>How long after bursting they strike: the low ones as they burst, the tall ones as long as they stand.</summary>
        public static float StrikesFor(bool tall) => Rise + (tall ? HighStand : StrikeFor);
        /// <summary>(v0.247.0) How long the floor says so before they burst: the tall ones are a comb, whose gap has to be
        /// run to.</summary>
        public static float WarningFor(bool tall) => tall ? ArenaWaves.CombWarning : ArenaWaves.Warning;
        /// <summary>(v0.247.0) How long the low ones strike, and how long either is in the way once burst.</summary>
        public const float Live = Rise * 0.6f + StrikeFor;
        public static float Lasts(bool tall) => Rise + (tall ? HighStand : LowStand) + Sink;
        static readonly List<RootSurge> all = new List<RootSurge>();
        public static IReadOnlyList<RootSurge> All => all;
        static float lastBurst;

        public float X => x;
        public bool Tall => tall;
        /// <summary>Which of its rows (a comb's, or a run's coming back) it is in.</summary>
        public int Row { get; private set; }
        public bool Sprung { get; private set; }
        public bool Struck { get; private set; }
        /// <summary>The top of the roots over the floor now.</summary>
        public float Top { get; private set; }
        /// <summary>Done striking: sinking back into the floor.</summary>
        public bool Sinking { get; private set; }
        /// <summary>When it bursts, s after it was called.</summary>
        public float BurstsAt => delay + WarningFor(tall);
        public float HalfWidth => tall ? HighHalf : LowHalf;

        float x, floorY, z, age, delay, size;
        bool tall;
        GameObject thrower;
        Ent owner;
        LineRenderer crack;
        Transform roots;

        /// <summary>Its own roots spare the Ent: none bursts up under it, wherever it has walked meanwhile.</summary>
        bool SparesIt => owner != null && owner.Spares(x, Ent.RootClear, HalfWidth);

        public static RootSurge Burst(float atX, float floorY, float delay, bool tall, int row, GameObject thrower, Material crimson)
        {
            var go = new GameObject(tall ? "RootThicket" : "RootSurge");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            go.transform.position = new Vector3(atX, floorY, z);
            var s = go.AddComponent<RootSurge>();
            s.x = atX; s.floorY = floorY; s.z = z; s.delay = delay; s.thrower = thrower; s.tall = tall; s.Row = row;
            s.owner = thrower != null ? thrower.GetComponent<Ent>() : null;
            var blood = HazardPaint.Blood(crimson) ?? crimson;
            // the floor's crack: a jagged line across where they will burst
            var c = new GameObject("Crack");
            c.transform.SetParent(go.transform, false);
            s.crack = JesterShapes.Line(c, blood, 6, 0f, true);
            float j = Mathf.Repeat(atX * 0.7071f + 0.37f, 1f), w = tall ? 0.6f : 0.42f;
            for (int i = 0; i < 6; i++)
                s.crack.SetPosition(i, new Vector3(atX - w + i * w * 0.4f + (i % 2 == 1 ? 0.05f * (j - 0.5f) : 0f), floorY + 0.015f,
                                                   z - 0.3f + ((i + (int)(j * 3f)) % 2 == 0 ? 0.05f : -0.04f)));
            s.crack.enabled = false;
            // (no two alike: each clump turned its own way, mirrored or not, a little taller or shorter)
            s.size = Mathf.Lerp(0.9f, 1.08f, Mathf.Repeat(atX * 0.4142f + 0.2f, 1f));
            s.roots = JesterShapes.Shape("Roots", go.transform, tall ? EntShapes.HighRoots() : EntShapes.LowRoots(), HazardPaint.RootBark(crimson) ?? crimson, blood,
                                         HazardPaint.Ink(crimson) ?? crimson);
            s.roots.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-35f, 35f, j) + (Mathf.Repeat(atX * 0.6180f, 1f) < 0.5f ? 180f : 0f), 0f);
            s.roots.localScale = new Vector3(1f, s.size, 1f);
            s.roots.gameObject.SetActive(false);
            return s;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Its Ent fell: the floor falls still, striking no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null && all[i].thrower == thrower) Destroy(all[i].gameObject);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            float t = age - delay;
            if (t < 0f) return;
            if (!Sprung && SparesIt) { Destroy(gameObject); return; }
            float warning = WarningFor(tall);
            if (t < warning)
            {
                // the floor cracks ever wider, glowing; earth jumps from it
                float w = t / warning;
                crack.enabled = true;
                crack.widthMultiplier = (tall ? 0.03f : 0.02f) + (tall ? 0.07f : 0.05f) * w;
                if (Random.value < dt * 5f * w) CombatFx.Burst(new Vector3(x, floorY + 0.05f, z), Vector2.up, CombatFx.Ink, 2, 1.5f);
                return;
            }
            float u = t - warning, stand = tall ? HighStand : LowStand, full = (tall ? EntShapes.HighTall : EntShapes.LowTall) * size;
            if (!Sprung)
            {
                Sprung = true;
                roots.gameObject.SetActive(true);
                CombatFx.Burst(new Vector3(x, floorY + 0.1f, z), Vector2.up, CombatFx.Ink, tall ? 14 : 10, tall ? 7f : 6f);
                CombatFx.Burst(new Vector3(x, floorY + 0.1f, z), Vector2.up, CombatFx.Crimson, 5, 4f);
                ExecutionerShapes.Sound(Cue.RootBurst, tall ? 0.6f : 0.45f, ref lastBurst, 0.08f);
            }
            float h = u < Rise ? u / Rise : u < Rise + stand ? 1f : 1f - (u - Rise - stand) / Sink;
            h = Mathf.Clamp01(h);
            Sinking = u >= Rise + stand;
            Top = full * h;
            roots.localPosition = new Vector3(0f, Top - full, 0f);
            crack.widthMultiplier = (tall ? 0.1f : 0.07f) * h;
            // the low ones strike as they burst, then only stand; the thorny thickets strike as long as they stand
            if (!Struck && h > 0.4f && u < StrikesFor(tall))
            {
                float half = HalfWidth;
                HitZones.Rect(new Vector3(x - half, floorY - 0.3f, 0f), new Vector3(x + half, floorY + Top, 0f), HitZones.Foe);
                if (ArenaWaves.HeroIn(x - half, x + half, floorY - 0.3f, floorY + Top))
                {
                    Struck = true;
                    JesterShapes.Strike(Damage, DamageKind.Pierce, new Vector2(JesterShapes.HeroSide(x) * (tall ? 5f : 3f), tall ? 11f : 9f),
                                        new Vector3(x, floorY + Mathf.Min(Top, 1.6f) - 0.3f, z), thrower);
                }
            }
            if (u > Rise + stand + Sink + 0.1f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// (v0.245.0, the Backlog: "Ent: ... z koruny padají větve") A dead bough flung out of the Ent's shaken crown high over
    /// its hall, one cell of its falling boughs (<see cref="ArenaWaves.Alternate"/>: every other place, then the others, in
    /// a beat): for <see cref="ArenaWaves.Warning"/> s it flies tumbling out of the crown to high over its place and hangs
    /// there trembling, leaves fluttering from it, its shadow darkening below; then it falls and shatters on the floor - no
    /// crouching under it. Step from where it falls to where the last fell. (With no Ent it shows high over its place.)
    /// </summary>
    public sealed class FallingBough : MonoBehaviour
    {
        public const float StartSpeed = 6f, Pull = 45f, MostSpeed = 26f, Lie = 0.3f, Fade = 0.25f, HalfWidth = 0.8f, Damage = 0.75f;
        /// <summary>(v0.247.0) How long it is in the way once it falls: its fall from the highest, and its lying.</summary>
        public const float Lasts = 0.55f + Lie;
        /// <summary>How high over the floor they hang at the most (the Ent's hall is open above: out of the dark there).</summary>
        public const float Highest = 9.2f;
        static readonly List<FallingBough> all = new List<FallingBough>();
        public static IReadOnlyList<FallingBough> All => all;
        static float lastBreak, lastLand, lastFling;
        /// <summary>How much of its warning it flies out of the crown (then it hangs trembling over its place).</summary>
        public const float Flight = 0.8f;

        public enum Stage { Waiting, Warning, Falling, Landed }
        public Stage Now { get; private set; }
        public float X => x;
        /// <summary>The middle of the bough over the floor's level.</summary>
        public float Y => y;
        /// <summary>Which beat of its fall it is in (0 the first).</summary>
        public int Beat { get; private set; }
        public bool Struck { get; private set; }
        /// <summary>When it reaches the floor at the latest, s after it was called.</summary>
        public float LandsBy(float floorY) => delay + ArenaWaves.Warning + FallTime(top - floorY);

        float x, z, top, floorY, y, speed, age, delay, stageTime, tilt, yaw, fx, spin;
        Vector3 from;
        bool flung;
        GameObject thrower;
        Ent owner;
        LineRenderer shadow;
        Transform bough;

        /// <summary>How long a bough takes to fall <paramref name="height"/> m.</summary>
        public static float FallTime(float height)
        {
            float v = StartSpeed, t = 0f, h = height;
            while (h > 0f && t < 3f) { v = Mathf.Min(MostSpeed, v + Pull * 0.01f); h -= v * 0.01f; t += 0.01f; }
            return t;
        }

        /// <summary>Its boughs spare the Ent: none comes down on it.</summary>
        bool SparesIt => owner != null && owner.Spares(x, Ent.BoughClear, HalfWidth);

        public static FallingBough Drop(float atX, float topY, float floorY, float delay, int beat, GameObject thrower, Material crimson)
        {
            var go = new GameObject("FallingBough");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            var f = go.AddComponent<FallingBough>();
            f.x = f.fx = atX; f.z = z; f.top = topY; f.floorY = floorY; f.y = topY; f.delay = delay; f.thrower = thrower; f.Beat = beat;
            f.owner = thrower != null ? thrower.GetComponent<Ent>() : null;
            f.bough = JesterShapes.Shape("Bough", go.transform, EntShapes.Bough(), HazardPaint.Bark(crimson) ?? crimson, HazardPaint.Blood(crimson) ?? crimson,
                                         HazardPaint.Leaf(crimson) ?? crimson, HazardPaint.LeafFold(crimson) ?? crimson);
            // (no two alike: tilted one way or the other, turned a little, its broken end left or right)
            float h = Mathf.Repeat(atX * 0.7548777f + 0.41f, 1f);
            f.tilt = Mathf.Lerp(-14f, 14f, h);
            f.yaw = (h < 0.5f ? 180f : 0f) + Mathf.Lerp(-12f, 12f, Mathf.Repeat(atX * 0.4142f + 0.1f, 1f));
            f.bough.localRotation = Quaternion.Euler(0f, f.yaw, f.tilt);
            f.shadow = JesterShapes.FloorShadow(go.transform, atX, floorY, z, HalfWidth, crimson);
            go.transform.position = new Vector3(atX, topY, z);
            f.bough.gameObject.SetActive(false);
            return f;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Go(Stage st) { Now = st; stageTime = 0f; }

        /// <summary>Its Ent fell: what has not yet fallen never does, striking no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var f = all[i];
                if (f == null || f.thrower != thrower) continue;
                if (f.Now != Stage.Landed) Destroy(f.gameObject);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt; stageTime += dt;
            float tremble = 0f;
            switch (Now)
            {
                case Stage.Waiting:
                    if (age < delay) return;
                    if (SparesIt) { Destroy(gameObject); return; }
                    Go(Stage.Warning);
                    bough.gameObject.SetActive(true);
                    shadow.enabled = true;
                    ExecutionerShapes.Sound(Cue.BarkSplit, 0.3f, ref lastBreak, 0.1f);
                    if (owner != null)
                    {
                        // torn out of its crown and flung, its crown rustling as each beat of them goes
                        from = owner.Crown;
                        flung = true;
                        spin = (x > from.x ? -1f : 1f) * Mathf.Lerp(300f, 620f, Mathf.Repeat(x * 0.31f, 1f));
                        if (Time.time - lastFling > 0.2f || Time.time < lastFling)
                        {
                            lastFling = Time.time;
                            CombatFx.Burst(from, Vector2.up, CombatFx.Crimson, 10, 4f);
                            CombatFx.Burst(from, Vector2.up, CombatFx.Ink, 6, 3f);
                        }
                    }
                    break;
                case Stage.Warning:
                {
                    // flying out of the crown to high over its place; there creaking, leaves fluttering down off it, its
                    // shadow darkening on the floor
                    float w = stageTime / ArenaWaves.Warning, turn = 0f;
                    shadow.widthMultiplier = 0.08f + 0.24f * w;
                    if (flung)
                    {
                        float p = 1f - Mathf.Pow(1f - Mathf.Clamp01(w / Flight), 3f);
                        fx = Mathf.Lerp(from.x, x, p);
                        y = Mathf.Lerp(from.y, top, p) + Mathf.Min(2f, Mathf.Abs(x - from.x) * 0.15f) * Mathf.Sin(Mathf.PI * p);
                        turn = spin * (1f - p);
                    }
                    float settled = flung ? Mathf.Clamp01((w - Flight) / (1f - Flight)) : w;
                    tremble = Mathf.Sin(stageTime * 31f + x * 3f) * 0.03f * settled;
                    bough.localRotation = Quaternion.Euler(0f, yaw, tilt + turn);
                    if (Random.value < dt * 5f) CombatFx.Burst(new Vector3(fx + (Random.value - 0.5f) * 1.2f, y - 0.2f, z), Vector2.down, CombatFx.Crimson, 1, 0.9f);
                    if (Random.value < dt * 3f) CombatFx.Burst(new Vector3(fx + (Random.value - 0.5f) * 0.8f, y - 0.2f, z), Vector2.down, CombatFx.Ink, 1, 1.2f);
                    if (stageTime >= ArenaWaves.Warning)
                    {
                        // (the Ent stepped in under it meanwhile: it hangs on)
                        if (SparesIt) { Destroy(gameObject); return; }
                        Go(Stage.Falling);
                        fx = x; y = top;
                        bough.localRotation = Quaternion.Euler(0f, yaw, tilt);
                        speed = StartSpeed;
                    }
                    break;
                }
                case Stage.Falling:
                {
                    float was = y;
                    speed = Mathf.Min(MostSpeed, speed + Pull * dt);
                    y = Mathf.Max(floorY + 0.12f, y - speed * dt);
                    // whoever is under it as it comes down is struck, crouched or not: it comes down onto the floor
                    if (!Struck && ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, y - EntShapes.BoughBelow, was + EntShapes.BoughAbove))
                    {
                        Struck = true;
                        JesterShapes.Strike(Damage, DamageKind.Crush, new Vector2(JesterShapes.HeroSide(x) * 4f, 2f), new Vector3(x, Mathf.Max(y, floorY) + 0.4f, z), thrower);
                    }
                    if (y <= floorY + 0.12f + 1e-4f)
                    {
                        Go(Stage.Landed);
                        shadow.enabled = false;
                        CombatFx.Burst(new Vector3(x, floorY + 0.1f, z), Vector2.up, CombatFx.Ink, 10, 3.5f);
                        CombatFx.Burst(new Vector3(x, floorY + 0.15f, z), Vector2.up, CombatFx.Crimson, 6, 2.5f);
                        if (Time.time - lastLand > 0.06f || Time.time < lastLand) CombatFx.Shake(0.1f);
                        ExecutionerShapes.Sound(Cue.BarkSplit, 0.55f, ref lastLand);
                    }
                    break;
                }
                case Stage.Landed:
                {
                    // shattered where it fell; it crumbles away
                    float k = Mathf.Clamp01((stageTime - Lie) / Fade);
                    bough.localScale = new Vector3(1f, 1f - k, 1f);
                    if (k >= 1f) { Destroy(gameObject); return; }
                    break;
                }
            }
            transform.position = new Vector3(fx + tremble, y, z);
        }
    }
}
