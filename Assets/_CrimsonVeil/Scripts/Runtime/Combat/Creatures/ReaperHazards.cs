using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>(v0.248.0) The shapes of the Reaper's waves, made once and shared: a skeletal hand and forearm up out of
    /// the floor - old bone (sub 0), its claws crimson (sub 1), clods of earth (sub 2); gravestones - stone (sub 0), what
    /// is cut into them crimson (sub 1), their darker foot (sub 2); a heap of the hourglass's sand (crimson).</summary>
    public static class ReaperShapes
    {
        /// <summary>How tall a hand stands over the floor, to the top of its longest finger.</summary>
        public const float HandTall = 1.1f;
        /// <summary>How tall a gravestone is, and half its breadth at its foot.</summary>
        public const float StoneTall = 1.35f, StoneHalf = 0.5f;
        public const int StoneKinds = 3;

        /// <summary>(v0.249.0, the user: "chci skutecne modely aby to bylo jako u ostatnich") How many hands and
        /// gravestones his model carries (ArtSource/ai_hazards.py: objects GraveHand1..3 and Gravestone1..5 beside him,
        /// hidden; their concepts ArtSource/ref/weapons/reaper_hands.png and reaper_stones.png). Taken and copied as the
        /// Executioner's blades are (<see cref="ExecutionerShapes.Models"/>, <see cref="ExecutionerShapes.Copy"/>);
        /// without his model the shapes from code below stay.</summary>
        public const int HandModelKinds = 3, StoneModelKinds = 5;
        /// <summary>A hand's model is never wider than this (the one snatching aside is squeezed in): the next hand of
        /// the wave stands <see cref="Reaper.HandSpacing"/> on.</summary>
        public const float HandWidest = 0.85f;
        /// <summary>How much of a gravestone's model, of its height, is under its foot - the earth and the roots torn
        /// out with it: driven that deep into the floor, it stands there on its stone. (v0.249.1) Only for a model
        /// that does not say so itself: each of his five has its ground line at the stone's foot, 22-26 % up
        /// (<see cref="Tombstone.Roots"/>) - by this share they stood on their earth, the stone in the air.</summary>
        public const float StoneRoots = 0.15f;

        static Mesh hand, heap;
        static readonly Mesh[] stones = new Mesh[StoneKinds];

        /// <summary>A bone from <paramref name="from"/> to <paramref name="to"/>: slim between, swelling to its ends by
        /// <paramref name="knob"/>, a knuckle closing each end.</summary>
        static void Bone(HazardMesh b, Vector3 from, Vector3 to, float r, float knob, float bow = 0f, Vector3 bowDir = default)
        {
            const int n = 6;
            var path = new Vector3[n];
            var rad = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                path[i] = Vector3.Lerp(from, to, t) + bowDir * bow * Mathf.Sin(t * Mathf.PI);
                rad[i] = r * (1f + knob * Mathf.Pow(Mathf.Abs(2f * t - 1f), 2.2f));
            }
            b.Tube(path, rad, 6);
            b.Ball(0, from, r * (1f + knob) * 1.08f, 6);
            b.Ball(0, to, r * (1f + knob) * 1.08f, 6);
        }

        /// <summary>A finger from its <paramref name="knuckle"/> on along <paramref name="fan"/>: three bones, each curled
        /// further over toward the camera - a claw closing - the last of them the claw itself, crimson.</summary>
        static void Finger(HazardMesh b, Vector3 knuckle, Vector3 fan, float len, float r, float curl)
        {
            Vector3 over = Vector3.Cross(fan, Vector3.back);
            if (over.sqrMagnitude < 1e-6f) over = Vector3.right;
            over.Normalize();
            Vector3 at = knuckle;
            for (int k = 0; k < 3; k++)
            {
                float share = k == 0 ? 0.42f : k == 1 ? 0.33f : 0.3f;
                Vector3 dir = Quaternion.AngleAxis(curl + k * 40f, over) * fan;
                Vector3 to = at + dir * len * share;
                float rr = r * (1f - 0.16f * k);
                if (k < 2) Bone(b, at, to, rr, 0.4f);
                else { b.Ball(0, at, rr * 1.4f, 6); b.Cone(1, at, dir, rr * 1.15f, len * share, 6); }
                at = to;
            }
        }

        /// <summary>One hand and forearm: its foot at <paramref name="foot"/> on the floor (the forearm runs on below it),
        /// turned by <paramref name="rot"/>, <paramref name="k"/> times the size.</summary>
        static void HandAt(HazardMesh b, Vector3 foot, Quaternion rot, float k)
        {
            Vector3 P(float x, float y, float z) => foot + rot * (new Vector3(x, y, z) * k);
            Vector3 D(Vector3 v) => rot * v;
            // the forearm's two bones side by side, bowed apart
            Vector3 wrist = new Vector3(0.02f, 0.56f, 0f);
            Bone(b, P(-0.07f, -0.3f, 0.02f), P(wrist.x - 0.05f, wrist.y, 0f), 0.036f * k, 0.5f, 0.03f * k, D(Vector3.left));
            Bone(b, P(0.06f, -0.3f, -0.02f), P(wrist.x + 0.05f, wrist.y, 0f), 0.031f * k, 0.55f, 0.03f * k, D(Vector3.right));
            // the wrist: a knot of small bones
            for (int i = 0; i < 5; i++)
                b.Ball(0, P(wrist.x - 0.07f + i * 0.035f, wrist.y + 0.055f + (i % 2) * 0.03f, i % 2 == 0 ? -0.012f : 0.014f), 0.033f * k, 5);
            // the palm's bones fanned out, the fingers on them clawing forward; the thumb off to one side
            for (int i = 0; i < 5; i++)
            {
                bool thumb = i == 0;
                float a = thumb ? -62f : Mathf.Lerp(-26f, 28f, (i - 1) / 3f);
                Vector3 fan = (Quaternion.Euler(0f, 0f, -a) * Vector3.up + Vector3.back * 0.16f).normalized;
                float mid = thumb ? 0.72f : 1f - 0.13f * Mathf.Abs(i - 2.4f);
                Vector3 from = new Vector3(wrist.x + (thumb ? -0.075f : Mathf.Lerp(-0.06f, 0.065f, (i - 1) / 3f)), wrist.y + (thumb ? 0.06f : 0.1f), 0f);
                Vector3 knuckle = from + fan * (thumb ? 0.1f : 0.2f * mid);
                Bone(b, P(from.x, from.y, from.z), P(knuckle.x, knuckle.y, knuckle.z), 0.021f * k, 0.45f);
                Finger(b, P(knuckle.x, knuckle.y, knuckle.z), D(fan), (thumb ? 0.27f : 0.44f) * mid * k, 0.024f * k, thumb ? 24f : 14f);
            }
        }

        /// <summary>Scaled about its origin so that its top stands <paramref name="tall"/> over it.</summary>
        static Mesh Sized(Mesh m, float tall)
        {
            float top = m.bounds.max.y;
            if (top <= 1e-4f) return m;
            var v = m.vertices;
            float k = tall / top;
            for (int i = 0; i < v.Length; i++) v[i] *= k;
            m.vertices = v;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A dead man's hand and forearm up out of the floor, clawing, a smaller one beside it - its origin on
        /// the floor under them, the tallest finger <see cref="HandTall"/> up.</summary>
        public static Mesh Hand()
        {
            if (hand != null) return hand;
            var b = new HazardMesh();
            HandAt(b, new Vector3(0.03f, 0f, 0f), Quaternion.Euler(0f, 0f, -4f), 1f);
            HandAt(b, new Vector3(-0.22f, 0f, 0.16f), Quaternion.Euler(6f, 150f, 12f), 0.62f);
            // clods of earth they broke up through
            b.Ball(2, new Vector3(-0.2f, 0.02f, -0.08f), 0.07f, 6, 1.2f, 0.9f);
            b.Ball(2, new Vector3(0.2f, 0.02f, 0.09f), 0.055f, 6, 1.1f, 0.8f);
            b.Ball(2, new Vector3(0.05f, 0.015f, -0.15f), 0.045f, 6, 1.2f, 0.9f);
            hand = Sized(b.Build("ReaperHand"), HandTall);
            return hand;
        }

        static Vector2[] Box(float x0, float y0, float x1, float y1)
            => new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };

        /// <summary>A gravestone, one of <see cref="StoneKinds"/>: a round-topped headstone with a cross cut into it, a
        /// stone cross, a pointed slab with the hourglass on it - its origin under the middle of its foot, its face to
        /// the camera.</summary>
        public static Mesh Stone(int kind)
        {
            kind = Mathf.Clamp(kind, 0, StoneKinds - 1);
            if (stones[kind] != null) return stones[kind];
            var b = new HazardMesh();
            const float d = 0.24f, face = -d * 0.5f - 0.004f;
            // its foot: a broader, darker slab
            b.Prism(2, Vector3.zero, Box(-StoneHalf, 0f, StoneHalf, 0.13f), 0.34f);
            switch (kind)
            {
                case 0:
                {
                    var o = new List<Vector2> { new Vector2(-0.42f, 0.1f), new Vector2(0.42f, 0.1f), new Vector2(0.42f, 0.88f) };
                    // (its round top, a corner of it chipped off)
                    foreach (float a in new[] { 25f, 50f, 72f, 90f, 112f, 152f })
                        o.Add(new Vector2(0.42f * Mathf.Cos(a * Mathf.Deg2Rad), 0.88f + (StoneTall - 0.88f) * Mathf.Sin(a * Mathf.Deg2Rad)));
                    o.Add(new Vector2(-0.42f, 0.88f));
                    b.Prism(0, Vector3.zero, o.ToArray(), d);
                    b.Prism(1, new Vector3(0f, 0f, face), Box(-0.032f, 0.48f, 0.032f, 1.02f), 0.012f);
                    b.Prism(1, new Vector3(0f, 0f, face), Box(-0.16f, 0.78f, 0.16f, 0.845f), 0.012f);
                    break;
                }
                case 1:
                {
                    b.Prism(0, Vector3.zero, Box(-0.15f, 0.1f, 0.15f, StoneTall), d);
                    b.Prism(0, Vector3.zero, Box(-0.45f, 0.82f, 0.45f, 1.08f), d * 0.92f);
                    b.Diamond(1, new Vector3(0f, 0.95f, face - 0.006f), 0.1f);
                    break;
                }
                default:
                {
                    b.Prism(0, Vector3.zero, new[] { new Vector2(-0.4f, 0.1f), new Vector2(0.4f, 0.1f), new Vector2(0.37f, 1.02f), new Vector2(0f, StoneTall), new Vector2(-0.37f, 1.02f) }, d);
                    // the hourglass: two wedges point to point
                    b.Prism(1, new Vector3(0f, 0f, face), new[] { new Vector2(-0.12f, 0.9f), new Vector2(0f, 0.72f), new Vector2(0.12f, 0.9f) }, 0.012f);
                    b.Prism(1, new Vector3(0f, 0f, face), new[] { new Vector2(0f, 0.72f), new Vector2(-0.12f, 0.54f), new Vector2(0.12f, 0.54f) }, 0.012f);
                    break;
                }
            }
            // earth clinging to its foot
            b.Ball(2, new Vector3(-0.36f, 0.03f, -0.14f), 0.07f, 6, 1.3f, 0.9f);
            b.Ball(2, new Vector3(0.33f, 0.02f, -0.16f), 0.055f, 6, 1.2f, 0.8f);
            stones[kind] = b.Build("ReaperStone" + kind);
            return stones[kind];
        }

        /// <summary>A low heap of sand, 1 m each way and 0.2 m high - drawn out along its strip.</summary>
        public static Mesh Heap()
        {
            if (heap != null) return heap;
            var b = new HazardMesh();
            b.Lathe(1, Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(1f, 0f), new Vector2(0.86f, 0.05f), new Vector2(0.6f, 0.11f), new Vector2(0.3f, 0.17f), new Vector2(0.002f, 0.2f),
            }, 14, 1f, 0.4f, 0.1f, 3f);
            heap = b.Build("ReaperSandHeap");
            return heap;
        }
    }

    /// <summary>
    /// (v0.248.0, the Backlog: "z podlahy vyrážejí kostlivé ruce a chytí stojícího hrdinu (vyprostit kotoulem)") The hold
    /// of the Reaper's hands on the hero: caught, he neither walks nor jumps (the hero's motor reads it, as it reads the
    /// miasma and the turned hourglass); a dash or a slide tears him free - he has no roll of his own to call on. Held for
    /// <see cref="GripTime"/> s, the hands crush him (<see cref="GraspingHand.CrushDamage"/>) and let go.
    /// </summary>
    public static class ReaperGrasp
    {
        /// <summary>How long the hands hold before they crush; how far from where he was caught, or how high over the
        /// floor, he is out of their hold (dragged or thrown off by something else).</summary>
        public const float GripTime = 1.2f, BreakAway = 0.9f, LiftOff = 0.7f;

        static GraspingHand by;
        static float since, atX, floorY;

        /// <summary>Whether the hands hold the hero now.</summary>
        public static bool Holds => by != null;
        public static GraspingHand By => by;
        /// <summary>Where he was caught.</summary>
        public static float X => atX;
        /// <summary>The hold has lasted its time: the hands crush.</summary>
        public static bool TimeUp => Holds && (Time.time - since >= GripTime || Time.time < since);
        /// <summary>How far through its time the hold is, 0-1.</summary>
        public static float Share => Holds ? Mathf.Clamp01((Time.time - since) / GripTime) : 0f;
        /// <summary>How many times the hero was caught, and how many of them he tore himself free.</summary>
        public static int Caught { get; private set; }
        public static int Torn { get; private set; }

        public static void Hold(GraspingHand hand, float heroX, float floor)
        {
            by = hand; atX = heroX; floorY = floor; since = Time.time;
            Caught++;
        }

        public static void Release() => by = null;

        /// <summary>Whether a hold breaks: he dashes or slides (<paramref name="tearing"/>), or he is no longer where he
        /// was caught - <paramref name="dx"/> m along the floor from it, <paramref name="lift"/> m over it.</summary>
        public static bool Breaks(float dx, float lift, bool tearing)
            => tearing || Mathf.Abs(dx) > BreakAway || lift > LiftOff;

        /// <summary>Looked at by the hero's controller each frame: whether he is still held (his motor then keeps him
        /// where he stands).</summary>
        public static bool Tend(Vector3 hero, bool tearing)
        {
            if (!Holds) { by = null; return false; }
            if (!Breaks(hero.x - atX, hero.y - floorY, tearing)) return true;
            if (tearing) Torn++;
            Release();
            return false;
        }
    }

    /// <summary>
    /// (v0.248.0, the Backlog: "Smrtka: z podlahy vyrážejí kostlivé ruce a chytí stojícího hrdinu") A dead man's hand
    /// bursting up through the Reaper's floor, one cell of his running wave (<see cref="ArenaWaves.Run"/>): the floor
    /// cracks and glows crimson for <see cref="ArenaWaves.Warning"/> s, then the hand shoots up, clawing, and sinks again.
    /// It reaches only as it bursts (<see cref="StrikeFor"/>): jumped over, or dashed through. Whoever stands there it
    /// claws (<see cref="CatchDamage"/>) and holds (<see cref="ReaperGrasp"/>) - it stays up, gripping, till he tears
    /// himself free with a dash or a slide, or till it crushes him (<see cref="CrushDamage"/>).
    /// </summary>
    public sealed class GraspingHand : MonoBehaviour
    {
        public const float Rise = 0.08f, Stand = 0.3f, Sink = 0.3f, StrikeFor = 0.08f, HalfWidth = 0.34f;
        public const float CatchDamage = 0.25f, CrushDamage = 0.75f;
        /// <summary>How long it reaches for him once burst, and how long it is in the way (holding no one).</summary>
        public const float Live = Rise * 0.6f + StrikeFor, Lasts = Rise + Stand + Sink;
        static readonly List<GraspingHand> all = new List<GraspingHand>();
        public static IReadOnlyList<GraspingHand> All => all;
        static float lastBurst;

        public float X => x;
        /// <summary>Which of its runs it is in (0 out from him, 1 back from the walls).</summary>
        public int Row { get; private set; }
        public bool Sprung { get; private set; }
        /// <summary>It reached for the hero (whether or not it got him).</summary>
        public bool Struck { get; private set; }
        /// <summary>It caught him; it crushed him.</summary>
        public bool Caught { get; private set; }
        public bool Crushed { get; private set; }
        public bool Holding => holding;
        public bool Sinking { get; private set; }
        /// <summary>(v0.249.0) It is one of his models (not the shape from code).</summary>
        public bool Modelled { get; private set; }
        /// <summary>Its top over the floor now.</summary>
        public float Top { get; private set; }
        /// <summary>When it bursts, s after it was called.</summary>
        public float BurstsAt => delay + ArenaWaves.Warning;

        float x, floorY, z, age, delay, up, size, reach;
        bool holding;
        GameObject thrower;
        LineRenderer crack;
        Transform shape;

        public static GraspingHand Burst(float atX, float floorY, float delay, int row, GameObject thrower, Material crimson)
        {
            var go = new GameObject("GraspingHand");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            go.transform.position = new Vector3(atX, floorY, z);
            var h = go.AddComponent<GraspingHand>();
            h.x = atX; h.floorY = floorY; h.z = z; h.delay = delay; h.thrower = thrower; h.Row = row;
            var blood = HazardPaint.Blood(crimson) ?? crimson;
            // the floor's crack: a jagged line across where it will burst
            var c = new GameObject("Crack");
            c.transform.SetParent(go.transform, false);
            h.crack = JesterShapes.Line(c, blood, 6, 0f, true);
            float j = Mathf.Repeat(atX * 0.7071f + 0.37f, 1f);
            const float w = 0.42f;
            for (int i = 0; i < 6; i++)
                h.crack.SetPosition(i, new Vector3(atX - w + i * w * 0.4f + (i % 2 == 1 ? 0.05f * (j - 0.5f) : 0f), floorY + 0.015f,
                                                   z - 0.3f + ((i + (int)(j * 3f)) % 2 == 0 ? 0.05f : -0.04f)));
            h.crack.enabled = false;
            // (no two alike: each turned its own way, a left hand or a right, a little taller or shorter)
            h.size = Mathf.Lerp(0.88f, 1.06f, Mathf.Repeat(atX * 0.4142f + 0.2f, 1f));
            var owner = thrower != null ? thrower.GetComponent<Reaper>() : null;
            var models = owner != null ? owner.HandModels : null;
            if (models != null && models.Length > 0)
            {
                // (v0.249.0) one of his three hands from TRELLIS - open and clawing, grabbing with a smaller one beside
                // it, snatching aside in the rags of its shroud - never the same as the one beside it; all as tall as
                // the hand from code (what the hero's jump is measured against)
                h.shape = new GameObject("Hand").transform;
                h.shape.SetParent(go.transform, false);
                ExecutionerShapes.Copy(models[ExecutionerShapes.Pick(atX, Reaper.HandSpacing, row, models.Length)], h.shape, 0f, ReaperShapes.HandTall, ReaperShapes.HandWidest);
                h.Modelled = true;
            }
            else
                h.shape = JesterShapes.Shape("Hand", go.transform, ReaperShapes.Hand(), HazardPaint.Bone(crimson) ?? crimson, blood, HazardPaint.Ink(crimson) ?? crimson);
            h.shape.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-28f, 28f, j), Mathf.Lerp(-7f, 7f, Mathf.Repeat(atX * 0.2917f + 0.6f, 1f)));
            h.shape.localScale = new Vector3(Mathf.Repeat(atX * 0.6180f, 1f) < 0.5f ? -1f : 1f, h.size, 1f);
            h.shape.gameObject.SetActive(false);
            return h;
        }

        void OnEnable() => all.Add(this);

        void OnDisable()
        {
            all.Remove(this);
            if (ReaperGrasp.By == this) ReaperGrasp.Release();
        }

        /// <summary>Their Reaper fell: the floor falls still, the hands let go, reaching for no one.</summary>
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
            if (t < ArenaWaves.Warning)
            {
                // the floor cracks ever wider, glowing; earth jumps from it
                float w = t / ArenaWaves.Warning;
                crack.enabled = true;
                crack.widthMultiplier = 0.02f + 0.05f * w;
                if (Random.value < dt * 5f * w) CombatFx.Burst(new Vector3(x, floorY + 0.05f, z), Vector2.up, CombatFx.Ink, 2, 1.5f);
                return;
            }
            float full = ReaperShapes.HandTall * size;
            if (!Sprung)
            {
                Sprung = true;
                shape.gameObject.SetActive(true);
                CombatFx.Burst(new Vector3(x, floorY + 0.1f, z), Vector2.up, CombatFx.Ink, 10, 6f);
                CombatFx.Burst(new Vector3(x, floorY + 0.1f, z), Vector2.up, JesterShapes.Sand, 4, 3.5f);
                ExecutionerShapes.Sound(Cue.RootBurst, 0.4f, ref lastBurst, 0.08f);
            }
            if (holding)
            {
                if (ReaperGrasp.By != this)
                {
                    // torn out of it (or dragged off by something else): its bones fly, it sinks
                    holding = false;
                    up = Rise + Stand;
                    CombatFx.Burst(new Vector3(x + reach, floorY + 0.7f, z), Vector2.up, JesterShapes.Sand, 14, 5f);
                    GameSound.Play(Cue.BarkSplit, 0.45f);
                }
                else if (ReaperGrasp.TimeUp)
                {
                    // held too long: it crushes him and lets go
                    holding = false;
                    Crushed = true;
                    up = Rise + Stand;
                    ReaperGrasp.Release();
                    CombatFx.Shake(0.3f);
                    JesterShapes.Strike(CrushDamage, DamageKind.Crush, new Vector2(JesterShapes.HeroSide(x) * 3f, 7f), new Vector3(x + reach, floorY + 0.8f, z), thrower);
                }
                else
                {
                    // gripping him: reached over to where he stands, shaking, the floor's crack flaring ever quicker
                    float s = ReaperGrasp.Share;
                    reach = Mathf.MoveTowards(reach, ReaperGrasp.X - x, 6f * dt);
                    Top = full;
                    shape.localPosition = new Vector3(reach + Mathf.Sin(age * 53f) * 0.012f, 0f, -0.12f);
                    crack.widthMultiplier = 0.07f + 0.05f * (0.5f + 0.5f * Mathf.Sin(age * (14f + 26f * s)));
                    if (Random.value < dt * (4f + 10f * s)) CombatFx.Burst(new Vector3(x + reach, floorY + 0.5f, z), Vector2.up, CombatFx.Crimson, 1, 2f);
                    return;
                }
            }
            up += dt;
            float h = up < Rise ? up / Rise : up < Rise + Stand ? 1f : 1f - (up - Rise - Stand) / Sink;
            h = Mathf.Clamp01(h);
            Sinking = up >= Rise + Stand;
            Top = full * h;
            shape.localPosition = new Vector3(reach, Top - full, reach != 0f ? -0.12f : 0f);
            crack.widthMultiplier = 0.07f * h;
            // it reaches only as it bursts, then stands harmless a moment
            if (!Struck && !Sinking && h > 0.4f && up < Rise + StrikeFor)
            {
                HitZones.Rect(new Vector3(x - HalfWidth, floorY - 0.3f, 0f), new Vector3(x + HalfWidth, floorY + Top, 0f), HitZones.Foe);
                if (ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, floorY - 0.3f, floorY + Top)) Reach();
            }
            if (up > Rise + Stand + Sink + 0.1f) Destroy(gameObject);
        }

        /// <summary>It claws whoever is over it; a hero it found standing it holds.</summary>
        void Reach()
        {
            Struck = true;
            var tg = CombatTarget.Find();
            if (!tg.IsValid || !tg.IsAlive) return;
            ArenaWaves.HeroBody(out float heroX, out float bottom, out _, out _);
            bool took = tg.Damageable.ReceiveHit(new DamageInfo
            {
                amount = CatchDamage, knockback = Vector2.zero, point = new Vector3(heroX, floorY + 0.5f, z), kind = DamageKind.Crush, source = thrower,
            });
            // (a dash slips through it; the scarf at its full length is torn in his stead; another hand has him already)
            if (!took || !tg.IsAlive || bottom > floorY + 0.4f || ReaperGrasp.Holds) return;
            Caught = holding = true;
            ReaperGrasp.Hold(this, heroX, floorY);
            CombatFx.Telegraph(new Vector3(heroX, floorY + 2.3f, z));
            GameSound.Play(Cue.ScytheHook, 0.6f);
        }
    }

    /// <summary>
    /// (v0.248.0, the Backlog: "ze stropu padá v pruzích písek z prasklých hodin (zpomalí)") The sand of the Reaper's
    /// cracked hourglass pouring down over one strip of his hall, one cell of his falling sand
    /// (<see cref="ArenaWaves.Alternate"/>: every other strip, then the others, in a beat): for
    /// <see cref="ArenaWaves.Warning"/> s grains trickle down over it and the floor along it darkens; then it pours for
    /// <see cref="Pour"/> s, from the ceiling to the floor - no jumping it, no crouching under it. Whoever stands in it is
    /// scoured (<see cref="Damage"/>, once) and time runs slow for him for <see cref="SlowFor"/> s after
    /// (<see cref="ReaperTime"/>). Step to the strip that has just poured.
    /// </summary>
    public sealed class SandFall : MonoBehaviour
    {
        public const float Pour = 0.9f, Thin = 0.35f, Damage = 0.25f, SlowFor = 2.5f, SlowTo = 0.45f;
        /// <summary>How long it is in the way once it pours.</summary>
        public const float Lasts = Pour;
        /// <summary>How high over the floor it pours from at the most (a hall open above: out of the dark there).</summary>
        public const float Highest = 9f;
        static readonly List<SandFall> all = new List<SandFall>();
        public static IReadOnlyList<SandFall> All => all;
        static float lastPour;

        public float X => x;
        public float HalfWidth => half;
        /// <summary>Which beat of the sand it is in (0 the first).</summary>
        public int Beat { get; private set; }
        public bool Pouring { get; private set; }
        /// <summary>It scoured the hero; time ran slow for him in it.</summary>
        public bool Struck { get; private set; }
        public bool Slowed { get; private set; }
        /// <summary>When it begins to pour, s after it was called.</summary>
        public float PoursAt => delay + ArenaWaves.Warning;

        /// <summary>How fast the body of the sand falls, m/s: its head leaves the top of the hall so much before the pour
        /// that it reaches the floor as the pour begins - what is seen coming down is what strikes - and its tail so
        /// much before the pour is over that it is down as it ends.</summary>
        public const float FallSpeed = 13f;
        const int Streams = 7;
        /// <summary>How long its streams' pattern is, m.</summary>
        const float StreamTile = 3.2f;
        static Material streamMaterial;

        float x, half, floorY, top, z, age, delay, fall;
        bool headed, poured, stopped, tried, calm;
        GameObject thrower;
        LineRenderer seam, shadow;
        LineRenderer[] streams;
        ParticleSystem sand;
        Transform heap;

        /// <summary>How long the head of the sand falls from the top of the hall to the floor, s.</summary>
        public float FallTime => fall;
        /// <summary>How far down the head of the sand has come (the floor's height once it is down; the top's before
        /// it has left).</summary>
        public float Head => Mathf.Clamp(top - (age - delay - (ArenaWaves.Warning - fall)) * (top - floorY) / Mathf.Max(0.01f, fall), floorY, top);

        public static SandFall Begin(float atX, float halfWidth, float topY, float floorY, float delay, int beat, GameObject thrower, Material crimson)
        {
            var go = new GameObject("SandFall");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            go.transform.position = new Vector3(atX, floorY, z);
            var s = go.AddComponent<SandFall>();
            s.x = atX; s.half = halfWidth; s.floorY = floorY; s.top = topY; s.z = z; s.delay = delay; s.thrower = thrower; s.Beat = beat;
            var blood = HazardPaint.Blood(crimson) ?? crimson;
            // a ragged seam of the sand along the floor's front edge
            var c = new GameObject("Seam");
            c.transform.SetParent(go.transform, false);
            const int n = 9;
            s.seam = JesterShapes.Line(c, blood, n, 0f, true);
            float j = Mathf.Repeat(atX * 5.13f, 1f);
            for (int i = 0; i < n; i++)
                s.seam.SetPosition(i, new Vector3(atX - halfWidth * 0.95f + i * halfWidth * 1.9f / (n - 1), floorY + 0.015f + (i % 2 == 1 ? 0.02f + 0.02f * j : 0f),
                                                  z - 0.36f - 0.05f * ((i + j * 3f) % 2f)));
            s.seam.enabled = false;
            s.shadow = JesterShapes.FloorShadow(go.transform, atX, floorY, z, halfWidth - 0.2f, crimson);
            s.heap = JesterShapes.Shape("Heap", go.transform, ReaperShapes.Heap(), blood, blood);
            s.heap.localPosition = new Vector3(0f, 0f, -0.1f);
            s.heap.gameObject.SetActive(false);
            s.fall = Mathf.Min(Mathf.Max(1f, topY - floorY) / FallSpeed, ArenaWaves.Warning * 0.75f);
            s.sand = s.MakeSand();
            s.MakeStreams();
            return s;
        }

        /// <summary>The sand itself: grains falling from the top of the hall over the whole strip - a few while it warns,
        /// a curtain while it pours.</summary>
        ParticleSystem MakeSand()
        {
            var go = new GameObject("Sand");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(x, top, z - 0.15f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            float height = Mathf.Max(1f, top - floorY);
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            // (every grain reaches the floor: the slowest of them in its whole life; what falls on is hidden in the floor)
            // (and none of them outruns the head of the sand)
            float speed = height / fall;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.88f, speed);
            main.startLifetime = height / (speed * 0.88f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            // (the sand of his hourglass is crimson: it trails him so once the glass is cracked)
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.86f, 0.1f, 0.08f, 0.95f), new Color(0.5f, 0.03f, 0.05f, 0.9f));
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 420;
            var em = ps.emission;
            em.rateOverTime = TrickleRate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            // (turned to send them down: the box's own y is then the hall's depth, its z the way they fall)
            sh.rotation = new Vector3(90f, 0f, 0f);
            sh.scale = new Vector3(half * 1.9f, 0.35f, 0.1f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = CombatFx.BurstMaterial;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.035f;
            r.lengthScale = 1.6f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sortingFudge = 2f;
            return ps;
        }

        /// <summary>The soft particle's own material with a streaked sheet in place of its dot: soft at both edges,
        /// clumps of sand along it - it repeats along a stream and is run down it.</summary>
        static Material StreamMaterial()
        {
            if (streamMaterial != null) return streamMaterial;
            var soft = CombatFx.BurstMaterial;
            if (soft == null) return null;
            const int w = 128, h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "SandStream", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                float v = (j + 0.5f) / h;
                float across = Mathf.Pow(Mathf.Sin(Mathf.PI * v), 1.4f);
                for (int i = 0; i < w; i++)
                {
                    float u = (i + 0.5f) / w, tau = 2f * Mathf.PI;
                    // (whole turns along it: it joins on itself)
                    float n = 0.5f + 0.25f * Mathf.Sin(tau * (3f * u + 0.3f * Mathf.Sin(tau * v))) + 0.15f * Mathf.Sin(tau * (7f * u + 2f * v)) + 0.1f * Mathf.Sin(tau * (13f * u - 3f * v));
                    px[j * w + i] = new Color(1f, 1f, 1f, across * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(n)));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            streamMaterial = new Material(soft) { name = "SandStream" };
            if (streamMaterial.HasProperty("_BaseMap")) streamMaterial.SetTexture("_BaseMap", tex);
            else streamMaterial.mainTexture = tex;
            return streamMaterial;
        }

        /// <summary>The body of the sand: soft crimson streams side by side over the whole strip, from the top of the
        /// hall down to where its head has fallen to. (Its grains alone were a thin rain, hardly seen - and what
        /// stood under it was scoured from the first moment, the grains still high over his head.)</summary>
        void MakeStreams()
        {
            var m = StreamMaterial();
            if (m == null) { streams = new LineRenderer[0]; return; }
            streams = new LineRenderer[Streams];
            for (int i = 0; i < Streams; i++)
            {
                var go = new GameObject("Stream");
                go.transform.SetParent(transform, false);
                var lr = JesterShapes.Line(go, m, 2, 0f, true);
                lr.numCornerVertices = 0;
                lr.numCapVertices = 8;   // (a round head to each stream; with few, a cut corner)
                lr.textureMode = LineTextureMode.Tile;
                lr.textureScale = new Vector2(1f / StreamTile, 1f);
                float j = Mathf.Repeat(x * 3.7f + i * 0.618f, 1f);
                // (the deeper of them still crimson: darker, over the pale wall they went grey)
                Color c = i % 3 == 1 ? new Color(0.66f, 0.05f, 0.06f, 0.6f) : new Color(0.84f, 0.09f, 0.08f, 0.5f + 0.16f * j);
                // (thin under the top of the hall, thick where it comes down)
                lr.startColor = new Color(c.r, c.g, c.b, c.a * 0.4f);
                lr.endColor = c;
                lr.enabled = false;
                streams[i] = lr;
            }
        }

        /// <summary>Draws the streams between where the sand's tail and its head have fallen to, <paramref name="t"/> s
        /// after the strip was called.</summary>
        void DrawStreams(float t)
        {
            if (streams == null || streams.Length == 0) return;
            float height = top - floorY, under = 0.5f, speed = height / fall;
            float headAt = ArenaWaves.Warning - fall, tailAt = ArenaWaves.Warning + Pour - fall;
            // (its clumps run down it)
            if (streamMaterial != null) streamMaterial.mainTextureOffset = new Vector2(-Mathf.Repeat(Time.time * speed / StreamTile, 1f), 0f);
            for (int i = 0; i < streams.Length; i++)
            {
                var lr = streams[i];
                float j = Mathf.Repeat(x * 3.7f + i * 0.618f, 1f);
                // (a ragged head and tail: each stream a little behind the first)
                float head = top - (t - headAt - 0.06f * j) * speed;
                float tail = top + 0.3f - Mathf.Max(0f, t - tailAt - 0.05f * j) * speed;
                bool on = !calm && t > headAt && head < top - 0.05f && tail > floorY - under + 0.1f;
                lr.enabled = on;
                if (!on) continue;
                head = Mathf.Max(head, floorY - under);
                float sx = x + half * 0.9f * (2f * (i + 0.5f) / streams.Length - 1f) + 0.06f * Mathf.Sin(t * 9f + i * 2.1f);
                lr.widthMultiplier = 2f * half / streams.Length * (1.5f + 0.7f * j) * (0.88f + 0.12f * Mathf.Sin(t * 13f + i * 1.3f));
                float depth = z - 0.12f - 0.02f * i;
                lr.SetPosition(0, new Vector3(sx, tail, depth));
                lr.SetPosition(1, new Vector3(sx, head, depth));
            }
        }

        float TrickleRate => 9f * half / 1.6f;
        float PourRate => 230f * half / 1.6f;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Their Reaper fell: the sand runs out, slowing no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var s = all[i];
                if (s == null || s.thrower != thrower || s.calm) continue;
                s.calm = true;
                s.Pouring = false;
                s.seam.enabled = s.shadow.enabled = false;
                if (s.streams != null) foreach (var lr in s.streams) lr.enabled = false;
                s.heap.gameObject.SetActive(false);
                s.sand.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(s.gameObject, 1f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || calm) return;
            age += dt;
            float t = age - delay;
            if (t < 0f) return;
            DrawStreams(t);
            if (!headed && t >= ArenaWaves.Warning - fall)
            {
                // the head of the sand leaves the top of the hall: it is down as the pour begins
                headed = true;
                var em = sand.emission;
                em.rateOverTime = PourRate;
                if (!sand.isPlaying) sand.Play();
            }
            if (t < ArenaWaves.Warning)
            {
                // grains trickle down over the strip, the floor along it darkening
                float w = t / ArenaWaves.Warning;
                if (!sand.isPlaying) sand.Play();
                seam.enabled = shadow.enabled = true;
                seam.widthMultiplier = 0.02f + 0.05f * w;
                shadow.widthMultiplier = 0.06f + 0.2f * w;
                return;
            }
            float u = t - ArenaWaves.Warning;
            if (!poured)
            {
                poured = true;
                heap.gameObject.SetActive(true);
                ExecutionerShapes.Sound(Cue.HourglassTurn, 0.35f, ref lastPour, 0.2f);
            }
            Pouring = u < Pour;
            float grown = Mathf.Clamp01(u / Pour) * (1f - Mathf.Clamp01((u - Pour) / Thin));
            heap.localScale = new Vector3(half * 0.95f, 0.3f + 1.5f * grown, 1f);
            heap.gameObject.SetActive(grown > 0.01f);
            seam.widthMultiplier = 0.07f * (1f - Mathf.Clamp01((u - Pour) / Thin));
            shadow.widthMultiplier = 0.26f * (1f - Mathf.Clamp01((u - Pour) / Thin));
            if (u >= Pour - fall && !stopped)
            {
                // (its tail leaves the top of the hall: it is down as the pour ends)
                stopped = true;
                sand.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (Pouring)
            {
                HitZones.Rect(new Vector3(x - half, floorY - 0.3f, 0f), new Vector3(x + half, top, 0f), HitZones.Foe);
                // (by where he stands, not by his body's edge: on the line between two strips he is in one of them)
                if (ArenaWaves.HeroBody(out float heroX, out float bottom, out float head, out _) && Mathf.Abs(heroX - x) < half && head > floorY - 0.3f && bottom < top)
                {
                    Slowed = true;
                    ReaperTime.Slow(SlowFor, SlowTo);
                    if (!tried)
                    {
                        tried = true;
                        var tg = CombatTarget.Find();
                        Struck = tg.IsValid && tg.IsAlive && tg.Damageable.ReceiveHit(new DamageInfo
                        {
                            amount = Damage, knockback = Vector2.zero, point = new Vector3(heroX, bottom + 1.2f, z), kind = DamageKind.Crush, source = thrower,
                        });
                        CombatFx.Burst(new Vector3(heroX, bottom + 1.2f, z), Vector2.down, CombatFx.Crimson, 14, 3f);
                    }
                }
            }
            if (u > Pour + Thin + 0.9f) Destroy(gameObject);   // (the last of the sand has fallen)
        }
    }

    /// <summary>
    /// (v0.248.0, the Backlog: "Smrtka: ... padají náhrobky") A gravestone dropped out of the dark over the Reaper's hall,
    /// one cell of one of his rows of stones (<see cref="ArenaWaves.Comb"/>): it shows high up, trembling, dust sifting
    /// from it and its shadow darkening below, for <see cref="Warning"/> s; then it falls and drives into the floor - no
    /// crouching under it - stands there a moment, a grave, and sinks into the earth. Run to the row's gap.
    /// </summary>
    public sealed class Tombstone : MonoBehaviour
    {
        public const float DropSpeed = 24f, Stand = 0.4f, Sink = 0.35f, Sunk = 0.12f, HalfWidth = ReaperShapes.StoneHalf, Damage = 0.75f;
        /// <summary>How long it says so before it falls (a comb: its gap has to be run to); how long its fall takes at
        /// most; how long it is in the way once let go - its fall, standing, sunk.</summary>
        public const float Warning = ArenaWaves.CombWarning, Fall = 9f / DropSpeed, Lasts = Fall + Stand + Sink;
        static readonly List<Tombstone> all = new List<Tombstone>();
        public static IReadOnlyList<Tombstone> All => all;
        static float lastShow, lastLand;

        public enum Stage { Waiting, Warning, Falling, Standing, Sinking }
        public Stage Now { get; private set; }
        public float X => x;
        /// <summary>Which of his rows it is in (0 the first), and which of the stones it is.</summary>
        public int Row { get; private set; }
        public int Kind { get; private set; }
        public bool Struck { get; private set; }
        /// <summary>Its foot's height now; how tall it is (v0.249.0: a model is as tall as it was made).</summary>
        public float Bottom => bottomY;
        public float Tall => tall;
        /// <summary>(v0.249.0) It is one of his models (not a shape from code).</summary>
        public bool Modelled { get; private set; }
        /// <summary>(v0.249.1) How much of its model is under the stone's own foot - its earth and roots; and how deep
        /// it is driven into the floor: that, and for one that leans as much more as the higher end of its foot
        /// would lift off the floor.</summary>
        public float Roots { get; private set; }
        public float DrivenIn => sunk;
        /// <summary>When it is let go, s after it was called.</summary>
        public float FallsAt => delay + Warning;

        float x, z, top, floorY, bottomY, age, delay, stageTime, tilt, yaw;
        float tall = ReaperShapes.StoneTall, sunk = Sunk;
        GameObject thrower;
        Reaper owner;
        LineRenderer shadow;
        Transform stone;

        /// <summary>His own stones spare him: none comes down on him, wherever he has floated meanwhile.</summary>
        bool SparesHim => owner != null && owner.Spares(x, Reaper.StoneClear, HalfWidth);

        public static Tombstone Drop(float atX, float topY, float floorY, float delay, int row, int kind, GameObject thrower, Material crimson)
        {
            var go = new GameObject("Tombstone");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            var s = go.AddComponent<Tombstone>();
            s.x = atX; s.z = z; s.top = topY; s.floorY = floorY; s.delay = delay; s.thrower = thrower; s.Row = row;
            s.owner = thrower != null ? thrower.GetComponent<Reaper>() : null;
            var models = s.owner != null ? s.owner.StoneModels : null;
            if (models != null && models.Length > 0)
            {
                // (v0.249.0) one of his five gravestones from TRELLIS, torn out with their earth and roots; all as wide
                // as they strike, each as tall as it was made, driven into the floor as deep as its roots reach -
                // (v0.249.1) to the stone's own foot, the model's ground line, not by a guessed share of its height:
                // by 15 % the five stood on their earth, the stone's foot in the air (the user: "Ty nahrobky levituji")
                s.Kind = Mathf.Clamp(kind, 0, models.Length - 1);
                s.stone = new GameObject("Stone").transform;
                s.stone.SetParent(go.transform, false);
                s.tall = ExecutionerShapes.Copy(models[s.Kind], s.stone, 2f * HalfWidth, 0f, out float under);
                s.Roots = under > 0.01f ? under : s.tall * ReaperShapes.StoneRoots;
                s.sunk = s.Roots;
                s.Modelled = true;
            }
            else
            {
                s.Kind = Mathf.Clamp(kind, 0, ReaperShapes.StoneKinds - 1);
                s.stone = JesterShapes.Shape("Stone", go.transform, ReaperShapes.Stone(s.Kind), HazardPaint.Stone(crimson) ?? crimson, HazardPaint.Blood(crimson) ?? crimson,
                                             HazardPaint.Ink(crimson) ?? crimson);
            }
            // (no two alike: leaning one way or the other, turned a little - its face still to the eye)
            s.tilt = Mathf.Lerp(-9f, 9f, Mathf.Repeat(atX * 0.7548777f + 0.27f, 1f));
            s.yaw = Mathf.Lerp(-14f, 14f, Mathf.Repeat(atX * 0.4142f + 0.6f, 1f));
            s.stone.localRotation = Quaternion.Euler(0f, s.yaw, s.tilt);
            if (s.Modelled) s.sunk = s.Roots + HalfWidth * Mathf.Abs(Mathf.Sin(s.tilt * Mathf.Deg2Rad));
            s.bottomY = topY - s.tall;
            go.transform.position = new Vector3(atX, s.bottomY, z);
            s.shadow = JesterShapes.FloorShadow(go.transform, atX, floorY, z, HalfWidth, crimson);
            s.stone.gameObject.SetActive(false);
            return s;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Go(Stage st) { Now = st; stageTime = 0f; }

        /// <summary>Their Reaper fell: what has not yet fallen never does, what stands sinks, striking no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var s = all[i];
                if (s == null || s.thrower != thrower) continue;
                if (s.Now == Stage.Standing) s.Go(Stage.Sinking);
                else if (s.Now != Stage.Sinking) Destroy(s.gameObject);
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
                    if (SparesHim) { Destroy(gameObject); return; }
                    Go(Stage.Warning);
                    stone.gameObject.SetActive(true);
                    shadow.enabled = true;
                    CombatFx.Burst(new Vector3(x, bottomY + 0.7f, z), Vector2.down, CombatFx.Ink, 6, 2f);
                    ExecutionerShapes.Sound(Cue.ReaperWhisper, 0.35f, ref lastShow, 0.3f);
                    break;
                case Stage.Warning:
                {
                    // out of the dark over its place: trembling, dust sifting off it, its shadow darkening on the floor
                    float w = stageTime / Warning;
                    stone.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(stageTime / 0.25f));
                    shadow.widthMultiplier = 0.08f + 0.24f * w;
                    tremble = Mathf.Sin(stageTime * 43f + x * 3f) * 0.014f * w;
                    if (Random.value < dt * 6f) CombatFx.Burst(new Vector3(x + (Random.value - 0.5f) * 0.6f, bottomY + 0.2f, z), Vector2.down, JesterShapes.Sand, 2, 1.2f);
                    if (stageTime >= Warning)
                    {
                        // (he floated in under it meanwhile: it is gone back into the dark)
                        if (SparesHim) { Destroy(gameObject); return; }
                        stone.localScale = Vector3.one;
                        Go(Stage.Falling);
                    }
                    break;
                }
                case Stage.Falling:
                {
                    float was = bottomY;
                    bottomY = Mathf.Max(floorY - sunk, bottomY - DropSpeed * dt);
                    // whoever is under it as it comes down is struck, crouched or not: it comes down into the floor
                    if (!Struck && ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, bottomY, was + tall))
                    {
                        Struck = true;
                        JesterShapes.Strike(Damage, DamageKind.Crush, new Vector2(JesterShapes.HeroSide(x) * 4f, 3f), new Vector3(x, Mathf.Max(bottomY, floorY) + 0.7f, z), thrower);
                    }
                    if (bottomY <= floorY - sunk)
                    {
                        Go(Stage.Standing);
                        shadow.enabled = false;
                        CombatFx.Burst(new Vector3(x, floorY + 0.05f, z), Vector2.up, CombatFx.Ink, 9, 3.5f);
                        CombatFx.Burst(new Vector3(x, floorY + 0.05f, z), Vector2.up, JesterShapes.Sand, 5, 2.5f);
                        if (Time.time - lastLand > 0.06f || Time.time < lastLand) CombatFx.Shake(0.15f);
                        ExecutionerShapes.Sound(Cue.AxeBite, 0.4f, ref lastLand);
                    }
                    break;
                }
                case Stage.Standing:
                    // driven into the floor: a grave, quivering where it struck
                    tremble = Mathf.Sin(stageTime * 60f) * 0.02f * Mathf.Exp(-10f * stageTime);
                    if (stageTime >= Stand) Go(Stage.Sinking);
                    break;
                case Stage.Sinking:
                    // the earth takes it back
                    bottomY -= (tall + 0.3f) / Sink * dt;
                    if (Random.value < dt * 20f) CombatFx.Burst(new Vector3(x + (Random.value - 0.5f) * 0.7f, floorY + 0.05f, z), Vector2.up, CombatFx.Ink, 1, 1.5f);
                    if (bottomY < floorY - tall - 0.2f) { Destroy(gameObject); return; }
                    break;
            }
            transform.position = new Vector3(x + tremble, bottomY, z);
        }
    }
}
