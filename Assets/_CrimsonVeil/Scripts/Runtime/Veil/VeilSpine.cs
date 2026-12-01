using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The loose scarf's spine as the concept draws it (ArtSource/ref/veil/veil_forms_v1.png, panel 1): one elegant S
    /// streaming back from the neck - down behind the shoulder, up again to about the neck's height, down into the
    /// whorls - waving slowly and answering the hero's motion only gently. VeilRenderer lays the loose cloth's centre
    /// line on it and wraps the strands round it (WrapAngle); the cloth's physics only roots it at the neck and takes
    /// over in a somersault, a turn, a fall or against a wall. Pure functions, no state.
    /// (The user, 2026-12-01: "a slowly moving skeleton with the right S profile, wrapped in strands and torn-off bits
    /// of strands" - the physics alone flew nearly level and restless, and an S laid over it read as a tent.)
    /// </summary>
    public static class VeilSpine
    {
        /// <summary>The concept's S: heights (m, + up) of the spine below the root, at even steps of its reach, measured
        /// on panel 1 of veil_forms_v1 (hero 1.8 m) and normalised to the concept's 2.4 m of scarf.</summary>
        // (straight back off the collar first, only then down: dropping at once, it hung off the shoulders)
        public static readonly float[] Profile = { 0f, -0.04f, -0.1f, -0.22f, -0.3f, -0.24f, -0.04f, -0.06f, -0.12f, -0.22f, -0.26f };

        /// <summary>How far (of the scarf) past the wrap round the neck the spine takes the cloth over, and over how much
        /// of the spine it blends in (none at its root, all of it beyond).</summary>
        // (the spine takes over right at its root: blended in over the first stretch, the cloth's lower course showed
        // through there as a kink behind the collar)
        public const float RootPast = 0.02f, BlendIn = 0.015f;
        /// <summary>Over how much of the scarf (before the spine's root) the cloth rises from its wrap to the collar.</summary>
        public const float CollarRise = 0.06f;
        /// <summary>How far (m) above the neck's anchor (where the cloth wraps the neck) the spine leaves the collar: the
        /// concept's scarf streams back level with the collar's top.</summary>
        public const float CollarLift = 0.1f;
        /// <summary>The share of the scarf's length its S reaches back (the rest is taken up by its bends).</summary>
        public const float Reach = 0.9f;
        /// <summary>Scale of the concept's heights for our longer scarf.</summary>
        public const float Depth = 0.85f;
        /// <summary>The slow wave running down the spine: height (m, at the tail), waves along it, loops per second.</summary>
        public const float WaveHeight = 0.08f, WaveCount = 1.1f, WaveSpeed = 0.22f;
        /// <summary>How the tail lags a rise or a drop of the hero (s), at most (m); how much a run flattens the S.</summary>
        public const float Lag = 0.06f, MaxLag = 0.35f, RunFlatten = 0.3f, RunSpeed = 8f;

        /// <summary>The spine's point at <paramref name="s"/> (0 root .. 1 tail) relative to its root, for a scarf of
        /// <paramref name="length"/> m streaming towards <paramref name="back"/> (-1 left, +1 right), with the hero moving
        /// at <paramref name="motion"/> (m/s).</summary>
        public static Vector2 Point(float s, float length, float time, Vector2 motion, float back)
        {
            s = Mathf.Clamp01(s);
            float scale = length / 2.4f;
            float run = Mathf.Clamp01(Mathf.Abs(motion.x) / RunSpeed);
            float y = ProfileAt(s) * Depth * Mathf.Min(scale, 1.4f) * (1f - RunFlatten * run);
            y += WaveHeight * s * Mathf.Sin(Mathf.PI * 2f * (WaveCount * s - WaveSpeed * time));
            y -= Mathf.Clamp(motion.y * Lag, -MaxLag, MaxLag) * s * s;
            float x = s * length * Reach * back;
            return new Vector2(x, y);
        }

        /// <summary>How much of the spine is left while the hero falls at <paramref name="vy"/> (m/s): all of it until a
        /// real fall, none in a long drop (the cloth's physics streams it up over him then).</summary>
        public static float FallFade(float vy) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FallFrom, FallFull, -vy));

        public const float FallFrom = 6f, FallFull = 12f;

        /// <summary>The concept's S at <paramref name="s"/>: a smooth curve through <see cref="Profile"/>, its bends
        /// rounded over <see cref="Round"/> of the spine.</summary>
        // (the curve alone turned from its steep rise into the crest within a few cm: the band drew a sharp peak there,
        // one of the user's "strange breaks")
        public static float ProfileAt(float s)
        {
            s = Mathf.Clamp01(s);
            float r = Round * Mathf.Clamp01(Mathf.Min(s, 1f - s) / Round); // (none at the ends: rooted at the neck)
            return (CurveAt(s - r) + 2f * CurveAt(s - r * 0.5f) + 2f * CurveAt(s) + 2f * CurveAt(s + r * 0.5f) + CurveAt(s + r)) / 8f;
        }

        public const float Round = 0.08f;

        static float CurveAt(float s)
        {
            int last = Profile.Length - 1;
            float f = Mathf.Clamp01(s) * last;
            int j = Mathf.Min(Mathf.FloorToInt(f), last - 1);
            float v = f - j;
            float p0 = Profile[Mathf.Max(j - 1, 0)], p1 = Profile[j], p2 = Profile[j + 1], p3 = Profile[Mathf.Min(j + 2, last)];
            // Catmull-Rom
            return 0.5f * (2f * p1 + (-p0 + p2) * v + (2f * p0 - 5f * p1 + 4f * p2 - p3) * v * v + (-p0 + 3f * p1 - 3f * p2 + p3) * v * v * v);
        }

        /// <summary>How far round the spine (rad) a strand of <paramref name="phase"/> lies at <paramref name="f"/> along the
        /// scarf: winding slowly down it and round in time.</summary>
        public static float WrapAngle(float f, float time, float phase) => phase + Mathf.PI * 2f * (WrapTurns * f - WrapSpeed * time);

        /// <summary>Turns a strand winds round the spine over the scarf, and how fast (turns per second) it turns.</summary>
        public const float WrapTurns = 0.55f, WrapSpeed = 0.06f;
        /// <summary>How much of its offset a strand keeps as it crosses the band (0: right through its middle) and how
        /// deep (of its offset) it passes in front of and behind it.</summary>
        // (no depth: passing in front of the band and behind it, a translucent wash changed its painted order piece by
        // piece, VeilRenderer.PaintOrder, and every change showed as a straight seam across the washes - a crumpled flag)
        public const float WrapCross = 0.35f, WrapDepth = 0f;
    }
}
