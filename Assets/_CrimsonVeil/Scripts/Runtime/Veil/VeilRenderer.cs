using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// Draws the veil as in the key art: from the wrap at the neck a broad ribbon of crimson streams back in an S,
    /// twisting so its bright face and its dark wine reverse alternate; further back it comes apart into tongues that
    /// wind into big open spirals, with fine brush strokes around them.
    /// Every strand follows the simulated centre line; tendrils branch off the main ribbon (they start *on* it,
    /// so the swirl stays connected) and every end winds into a smooth spiral curl (an Euler spiral whose
    /// curvature grows towards the tip). When the veil hardens into a weapon the tendrils fold back into the
    /// blade and the curls unroll. Colour, shading and smoky edges come from the CrimsonVeil/Veil shader.
    /// </summary>
    [DefaultExecutionOrder(60)]
    [RequireComponent(typeof(VeilController))]
    public sealed class VeilRenderer : MonoBehaviour
    {
        [SerializeField] Material material;
        /// <summary>The ink drops' material (CrimsonVeil/InkDrop, Art/Veil/VeilDrop.mat).</summary>
        [SerializeField] Material dropMaterial;
        [Tooltip("Catmull-Rom samples per simulation segment.")]
        [SerializeField, Range(1, 6)] int smoothing = 3;
        [Tooltip("How much the loose cloth twists edge-on as it flutters (ink washes lie flat: a strong twist read as tubes).")]
        [SerializeField, Range(0f, 1f)] float flutterTwist = 0.08f;
        [Tooltip("Points in each end curl.")]
        [SerializeField, Range(6, 40)] int curlPoints = 34;
        [Tooltip("Global multiplier of the curl size.")]
        [SerializeField] float curlScale = 1.4f;
        [Tooltip("How far (m) the tendrils fan away from the main ribbon at their ends.")]
        [SerializeField] float tendrilSpread = 0.38f;

        public struct Strand
        {
            /// <summary>Where on the scarf the strand starts and ends (0 = neck, 1 = tip).</summary>
            public float start, end;
            public float width, side, spread, phase, alpha, seed;
            /// <summary>End curl: length (m), number of turns, winding direction.</summary>
            public float curlLength, curlTurns, curlSign;
            public Color tint;
            /// <summary>Drawn on the spine only: no cloth of its own in the simulation (VeilStrands.Def.pinned).</summary>
            public bool drawnOnly;
        }

        /// <summary>The band itself among <see cref="Strands"/> (the scarf's centre line); the rest are simulated (VeilStrands).</summary>
        public const int MainStrand = 1;

        public static readonly Strand[] Strands =
        {
            // One flame-like mass, not an octopus: the layers overlap and only fan apart towards the tail. As in
            // the scarf's animation sheet the end winds into two whorls: the body and the lower tongues roll down
            // and under, the upper tongues up and back (LooseCurl).
            // Dark wine under-layer, drifting a little behind.
            new Strand { start = 0f, end = 0.97f, width = 1.15f, side = 0.35f, spread = 0.8f, phase = 1.7f, alpha = 0.75f, seed = 0.31f,
                curlLength = 0.9f, curlTurns = 0.8f, curlSign = -1f, tint = new Color(0.72f, 0.55f, 0.55f) },
            // Main body.
            new Strand { start = 0f, end = 1f, width = 1f, side = 0f, spread = 0.25f, phase = 0f, alpha = 0.95f, seed = 0f,
                curlLength = 1f, curlTurns = 0.95f, curlSign = -1f, tint = Color.white },
            // Layers peeling off the body like tongues of a flame.
            new Strand { start = 0.18f, end = 0.92f, width = 0.75f, side = -0.8f, spread = 1f, phase = 3.9f, alpha = 0.8f, seed = 0.67f,
                curlLength = 0.8f, curlTurns = 0.75f, curlSign = 1f, tint = new Color(0.75f, 0.72f, 0.72f) },
            new Strand { start = 0.45f, end = 1f, width = 0.6f, side = 0.9f, spread = 1.1f, phase = 0.8f, alpha = 0.8f, seed = 0.12f,
                curlLength = 0.85f, curlTurns = 0.9f, curlSign = -1f, tint = new Color(1.1f, 1.02f, 1.02f) },
            new Strand { start = 0.25f, end = 0.75f, width = 0.55f, side = 0.7f, spread = 0.9f, phase = 2.4f, alpha = 0.65f, seed = 0.48f,
                curlLength = 0.6f, curlTurns = 0.6f, curlSign = -1f, tint = new Color(0.62f, 0.45f, 0.45f) },
            new Strand { start = 0.28f, end = 0.95f, width = 0.5f, side = -1.1f, spread = 1.2f, phase = 5.1f, alpha = 0.7f, seed = 0.83f,
                curlLength = 0.7f, curlTurns = 0.7f, curlSign = 1f, tint = new Color(0.9f, 0.86f, 0.86f) },
            // Bright streaks running along the flame.
            new Strand { start = 0.1f, end = 1f, width = 0.18f, side = 0.15f, spread = 1.2f, phase = 4.4f, alpha = 0.85f, seed = 0.21f,
                curlLength = 0.8f, curlTurns = 0.85f, curlSign = -1f, tint = new Color(1.35f, 1.2f, 1.2f) },
            new Strand { start = 0.3f, end = 0.95f, width = 0.14f, side = -0.35f, spread = 1.3f, phase = 1.1f, alpha = 0.8f, seed = 0.92f,
                curlLength = 0.7f, curlTurns = 0.8f, curlSign = 1f, tint = new Color(1.3f, 1.15f, 1.15f) },
            new Strand { start = 0.5f, end = 1f, width = 0.12f, side = 1.2f, spread = 1.2f, phase = 3.2f, alpha = 0.7f, seed = 0.57f,
                curlLength = 0.6f, curlTurns = 0.7f, curlSign = -1f, tint = new Color(1.2f, 1.1f, 1.1f) },
            // Hairline wisps winding round the sheaf, as in the concept (veil_forms_v1): fine strokes of the brush that
            // fly off the layers above and below and end in their own small whorls.
            new Strand { start = 0.15f, end = 1f, width = 0.08f, side = -0.6f, spread = 1.4f, phase = 2f, alpha = 0.75f, seed = 0.37f,
                curlLength = 0.9f, curlTurns = 1f, curlSign = 1f, tint = new Color(1.2f, 1.1f, 1.1f) },
            new Strand { start = 0.2f, end = 0.95f, width = 0.07f, side = 1.5f, spread = 1.5f, phase = 5.6f, alpha = 0.7f, seed = 0.74f,
                curlLength = 0.8f, curlTurns = 0.9f, curlSign = -1f, tint = new Color(1.1f, 1f, 1f) },
            new Strand { start = 0.4f, end = 1f, width = 0.06f, side = -1.4f, spread = 1.6f, phase = 0.4f, alpha = 0.65f, seed = 0.06f,
                curlLength = 0.9f, curlTurns = 1.1f, curlSign = 1f, tint = new Color(1.25f, 1.1f, 1.1f) },
            new Strand { start = 0.3f, end = 0.9f, width = 0.07f, side = 1.1f, spread = 1.5f, phase = 4.1f, alpha = 0.7f, seed = 0.88f,
                curlLength = 0.7f, curlTurns = 0.9f, curlSign = -1f, tint = new Color(1.15f, 1.05f, 1.05f) },
            // Torn-off bits of strands (the user: "útržky pramenů"): short pieces flying off the sheaf, out where it
            // opens, each starting from nothing and ending in a small hook.
            new Strand { start = 0.45f, end = 0.66f, width = 0.13f, side = -1.9f, spread = 1.2f, phase = 1.3f, alpha = 0.9f, seed = 0.15f,
                curlLength = 0.25f, curlTurns = 0.6f, curlSign = 1f, tint = new Color(1.1f, 1f, 1f) },
            new Strand { start = 0.55f, end = 0.78f, width = 0.11f, side = 1.8f, spread = 1.3f, phase = 3.7f, alpha = 0.85f, seed = 0.63f,
                curlLength = 0.25f, curlTurns = 0.6f, curlSign = -1f, tint = new Color(1.2f, 1.1f, 1.1f) },
            new Strand { start = 0.68f, end = 0.86f, width = 0.1f, side = -2.2f, spread = 1.4f, phase = 5.2f, alpha = 0.85f, seed = 0.41f,
                curlLength = 0.25f, curlTurns = 0.7f, curlSign = 1f, tint = new Color(1.15f, 1.05f, 1.05f) },
            new Strand { start = 0.35f, end = 0.52f, width = 0.1f, side = 2.0f, spread = 1.2f, phase = 0.9f, alpha = 0.85f, seed = 0.97f,
                curlLength = 0.25f, curlTurns = 0.6f, curlSign = -1f, tint = new Color(1.2f, 1.1f, 1.1f) },
            // Light translucent washes round the sheaf (the concept: pale red veils the paper shows through, above and
            // below the dense crimson).
            new Strand { start = 0.15f, end = 0.97f, width = 1.0f, side = -0.7f, spread = 0.8f, phase = 2.7f, alpha = 0.32f, seed = 0.52f,
                curlLength = 0.5f, curlTurns = 0.6f, curlSign = 1f, tint = new Color(1.3f, 1.2f, 1.2f), drawnOnly = true },
            new Strand { start = 0.2f, end = 0.9f, width = 0.95f, side = 0.6f, spread = 0.9f, phase = 4.6f, alpha = 0.24f, seed = 0.27f,
                curlLength = 0.5f, curlTurns = 0.6f, curlSign = -1f, tint = new Color(1.3f, 1.2f, 1.2f), drawnOnly = true },
        };



        VeilController veil;
        GameObject meshObject;
        Mesh mesh;
        Vector3[] centre, normalAt;
        float[] hardAt, widthAt, alphaAt, twistAt, bendAt, bendPeak, bendTmp;
        Vector3[] vertices, normals;
        Color[] colors;
        Vector2[] uv2;
        Vector3[] curl;
        // per strand sample: the face's normal (bright side) and how deep the cloth bows across (in half widths)
        Vector3[] faceAt;
        float[] cupAt;
        // a simulated strand's course along the drawn samples and its direction there
        Vector3[] simPt, simRun;
        // each end's whorl: where it heads and how far it winds, eased in time (taken afresh from the strand's last
        // segment every frame, a whorl swung to and fro with every flicker of the strand's tip)
        float[] curlHeading, curlTurnsNow;
        bool curlsStarted;
        int samples, perStrand, centreBase;
        // The cloth is drawn back to front in pieces (PaintOrder): a strand winding round in front of the band covers
        // it, one behind is covered (one mesh otherwise paints in its own order, and depth-tested layers of the
        // painted cloth cut each other into jagged seams).
        int[] trisAll, trisSorted, chunkTri, chunkTris, chunkV, chunkVs, order;
        float[] chunkKey;
        Camera viewer;
        float minHalfWidth;

        /// <summary>How much of its layer's own tint a weapon's strand shows: at full, the braid of bright and dark
        /// strands read as a scribble of lines, not the scarf's cloth set solid.</summary>
        public const float WeaponTintContrast = 0.5f;

        /// <summary>The loose scarf's strokes are broad washes of ink (ArtSource/ref/veil/veil_forms_v1.png): every strand a
        /// third wider than the slim bands of the cloth it was, so the layers merge into one wide flowing stroke.</summary>
        public const float LooseInkWidth = 1.3f;

        /// <summary>The row of the painted ink strokes (Art/Veil/VeilStroke.png, from ArtSource/ref/veil/veil_stroke_v1.png) a
        /// strand of this width is drawn with: 0 the wide layered wash, 1 the narrower ribbon, 2 the bundle of hairline
        /// fibres.</summary>
        public static int StrokeRow(float width) => width >= 0.9f ? 0 : width >= 0.3f ? 1 : 2;

        /// <summary>How many times the painted stroke repeats along a strand: about once per 0.8 of the scarf for a full
        /// band, more often along a thin one (the stroke keeps the proportions it was painted with).</summary>
        public static float StrokeRepeats(Strand st) => Mathf.Clamp((st.end - st.start) * 1.25f / Mathf.Max(st.width, 0.1f), 1f, 6f);

        /// <summary>How far (m) a loose layer on side <paramref name="side"/> (+ below the band) opens out from it at
        /// <paramref name="f"/> along the scarf: nothing off the neck, growing to the tail, the layers above climbing a
        /// little higher than those below sink (the concept's sheaf rises into its upper whorls).</summary>
        // (the concept, veil_forms_v1: the upper washes climb into a high swell past the middle and come back down into
        // the whorl; the lower ones open out gently towards the tail)
        public static float InkFan(float f, float side)
        {
            float ramp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, f));
            if (side >= 0f) return side * InkFanReach * 0.7f * ramp;
            float d = (f - 0.6f) / 0.3f;
            // (the user: the upper strand peeled off too far from the rest and spoilt it - it stays with the sheaf)
            return side * InkFanReach * (0.45f * ramp + 0.4f * Mathf.Exp(-d * d));
        }

        // (the concept's sheaf is broad translucent layers opened well apart - at 0.22 and its layers 1.1 wide it was
        // one dense dark band of streaks)
        public const float InkFanReach = 0.3f, InkFanWiden = 0.7f, InkSwellWiden = 0.25f;
        /// <summary>The share of its whorl a broad wash keeps on the spine: a short tapering point.</summary>
        public const float WashTipLength = 0.3f;
        /// <summary>The share of its length over which a broad wash narrows to its point on the spine.</summary>
        public const float WashTaper = 0.3f;
        /// <summary>How much farther a hairline stroke waves on the spine than a broad wash.</summary>
        public const float HairSweep = 0.9f;
        /// <summary>How far out (of their full reach) the hairline strokes lie round the sheaf on the spine.</summary>
        public const float SpineHairReach = 0.55f;
        /// <summary>The share of its own length over which a layer peels off the band into its place in the sheaf.</summary>
        public const float PeelOff = 0.45f;
        /// <summary>Over how much of itself a broad wash grows out of the band on the spine.</summary>
        public const float WashGrow = 0.4f;
        /// <summary>How much the tongues follow the band instead of their own cloth while wound round the body.</summary>
        public const float SwirlFollowBand = 0.75f;

        /// <summary>
        /// An offset <paramref name="off"/> (m, along the band's normal) from a band bending at <paramref name="curvature"/>
        /// (1/m, towards the normal): towards the inside of the bend it is held to <see cref="OffsetRoom"/> of the
        /// bend's radius (beyond the bend's centre a line laid off to the side runs backwards); outwards it is left alone.
        /// </summary>
        public static float InnerOffset(float off, float curvature)
        {
            float inward = off * curvature;
            return inward <= OffsetRoom ? off : OffsetRoom / curvature;
        }

        /// <summary>
        /// A piece of the band's line turned by the slope of its ripple: the ripple rises <paramref name="rise"/> m to
        /// the left of the line over this piece. Its length (and its run in depth) is kept.
        /// </summary>
        public static Vector3 Rippled(Vector3 piece, float rise)
        {
            float run = Mathf.Sqrt(piece.x * piece.x + piece.y * piece.y);
            if (run < 1e-6f) return piece;
            float turn = Mathf.Atan2(rise, run);
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            return new Vector3(piece.x * c - piece.y * s, piece.x * s + piece.y * c, piece.z);
        }

        /// <summary>
        /// A sway <paramref name="off"/> (m, to either side of the band) held to <see cref="RippleRoom"/> of the radius of
        /// the sharpest bend nearby (<paramref name="peak"/>, 1/m): where the band streams straight it ripples at its
        /// full height, round a bend only a little. (At its full 0.2 m round the tail's curl - a bend of 0.2 m - the
        /// rippled line ran back on itself: a notch in the band, pinched thin.)
        /// </summary>
        public static float WithinBend(float off, float peak)
        {
            float room = RippleRoom / Mathf.Max(peak, 1e-3f);
            // (eased into: cut off flat, the sway had a corner where the limit set in)
            return room * (float)System.Math.Tanh(off / room);
        }

        /// <summary>Share of a bend's radius a layer may reach inside it, and the band's ripple to either side of it; the
        /// passes of smoothing the band's measured bend gets, and the samples either side its sharpest bend is looked for.</summary>
        public const float OffsetRoom = 0.5f, RippleRoom = 0.25f;
        public const int BendSmoothing = 6, BendReach = 4;

        /// <summary>Blurs <paramref name="values"/> along their length (1-2-1, <paramref name="passes"/> times; the ends
        /// kept), using <paramref name="tmp"/> (as long) as scratch.</summary>
        public static void SmoothAlong(float[] values, float[] tmp, int passes)
        {
            int n = values.Length;
            if (n < 3) return;
            for (int k = 0; k < passes; k++)
            {
                for (int i = 1; i < n - 1; i++) tmp[i] = 0.25f * values[i - 1] + 0.5f * values[i] + 0.25f * values[i + 1];
                for (int i = 1; i < n - 1; i++) values[i] = tmp[i];
            }
        }

        /// <summary>
        /// Signed curvature (1/m, in the picture) of the line through <paramref name="a"/>, <paramref name="b"/>,
        /// <paramref name="c"/>: positive turning towards its left normal (-tan.y, tan.x), the way the band's normal points.
        /// </summary>
        public static float Curvature(Vector3 a, Vector3 b, Vector3 c)
        {
            float ux = b.x - a.x, uy = b.y - a.y, vx = c.x - b.x, vy = c.y - b.y;
            float lu = Mathf.Sqrt(ux * ux + uy * uy), lv = Mathf.Sqrt(vx * vx + vy * vy);
            if (lu < 1e-6f || lv < 1e-6f) return 0f;
            float angle = Mathf.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);
            return angle / (0.5f * (lu + lv));
        }

        /// <summary>
        /// How far (0..1) the scarf's tip has swung round to stream the way <paramref name="dir"/> it is blown
        /// (<paramref name="tipDrift"/> = VeilSimulation.DriftAt(1)): 0 while it still streams the old way or passes
        /// over the top, 1 once it trails behind him again.
        /// </summary>
        public static float SwungOver(float tipDrift, float dir)
            => dir == 0f ? 1f : Mathf.InverseLerp(0.8f, 1f, tipDrift * Mathf.Sign(dir));

        /// <summary>
        /// How far (0..1) the loose scarf is slimmed for a turn: quickly all the way once it starts to swing over
        /// (<paramref name="swungOver"/> below 1), opening out again over a moment once it trails behind him.
        /// <paramref name="now"/> is the last value, <paramref name="dt"/> s since.
        /// </summary>
        public static float TurnSlim(float now, float swungOver, float dt)
        {
            float want = 1f - Mathf.Clamp01(swungOver);
            return Mathf.MoveTowards(now, want, dt * (want > now ? TurnSlimIn : TurnSlimOut));
        }

        /// <summary>Slimmed for a turn: the share of its width the band keeps, of their offset from it the layers keep,
        /// and of their opacity the tongues keep; how fast (1/s) it slims and opens out again.</summary>
        public const float TurnWidth = 0.66f, TurnLayers = 0.38f, TurnLayerAlpha = 0.5f, TurnSlimIn = 8f, TurnSlimOut = 2.5f;

        /// <summary>Radians the band is turned out of the picture plane: from the side it keeps cos of it of its width
        /// (96 %), from the front it shows sin of it (about a third) instead of an edge.</summary>
        public const float BandRoll = 0.3f;

        /// <summary>Radians the tongue fanned out farthest in depth is turned face up (see VeilStrands.DepthFan).</summary>
        public const float DepthRoll = 0.55f;

        /// <summary>The least half width (in pixels) a strand is drawn with on screen.</summary>
        public const float MinVisibleHalf = 0.6f;

        /// <summary>World size of a screen pixel at <paramref name="at"/> for <paramref name="cam"/>.</summary>
        public static float PixelSize(Camera cam, Vector3 at)
        {
            float h = Mathf.Max(1, cam.pixelHeight);
            if (cam.orthographic) return 2f * cam.orthographicSize / h;
            float d = Mathf.Max(0.01f, Vector3.Dot(at - cam.transform.position, cam.transform.forward));
            return 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / h;
        }

        /// <summary>
        /// Keeps a ribbon of half width <paramref name="hw"/> twisted by cos <paramref name="cs"/> at least
        /// <paramref name="least"/> wide across the screen: it turns a little less edge-on, and a ribbon narrower than that
        /// is widened to it and made fainter by as much.
        /// </summary>
        public static void VisibleHalf(ref float cs, ref float hw, ref float alpha, float least)
        {
            if (Mathf.Abs(cs) * hw >= least) return;
            if (hw < least)
            {
                alpha *= hw / least;
                hw = least;
            }
            float c = Mathf.Min(1f, least / hw);
            cs = (cs < 0f ? -1f : 1f) * Mathf.Max(Mathf.Abs(cs), c);
        }

        /// <summary>Segments of a strand in one piece of the painter's order.</summary>
        public const int ChunkSegments = 4;
        /// <summary>How much nearer (m) each later strand of the drawing counts in the order: layers lying together
        /// keep their painted order instead of flickering.</summary>
        public const float LayerBias = 0.004f;

        Vector3 lastAnchor;
        float speedSmoothed;
        float turnSlim;   // see TurnSlim
        float spineWeight;   // how much the loose scarf is drawn on its spine (VeilSpine) this frame
        float sinceSwirl = 10f;
        float settleNow;

        /// <summary>
        /// Width (m) of the loose scarf <paramref name="d"/> metres from the neck, measured on its animation sheet
        /// (ArtSource/ref/scarf_anim_sheet.png, the hero 170 px = 1.9 m): slim where it leaves the wrap at the neck
        /// (~0.16 m), ~0.32 m a metre back, ~0.38 m along the middle, opening to ~0.48 m into its whorls.
        /// </summary>
        /// <summary>
        /// Width (m) of the loose scarf <paramref name="d"/> metres from the neck as the new concept draws it
        /// (ArtSource/ref/veil/veil_forms_v1.png): already broad where it leaves the collar - as tall as the collar - and
        /// a little broader along its middle, narrowing as its washes take over at the tail.
        /// </summary>
        public static float InkScarfWidth(float d)
        {
            if (d < 0f) d = 0f;
            if (d < 2f) return Mathf.Lerp(InkNeckWidth, 0.4f, Mathf.SmoothStep(0f, 1f, d / 1.6f));
            // (the concept's band thins before its whorls into the strokes that wind them: kept broad to the end it
            // finished in a heavy dark lump)
            return Mathf.Lerp(0.4f, InkTailWidth, Mathf.SmoothStep(0f, 1f, (d - 2f) / 1.3f));
        }

        public const float InkNeckWidth = 0.3f, InkTailWidth = 0.17f;

        public static float ScarfWidth(float d)
        {
            if (d < 0f) d = 0f;
            if (d < 1f) return Mathf.Lerp(0.16f, 0.32f, Mathf.SmoothStep(0f, 1f, d));
            if (d < 2f) return Mathf.Lerp(0.32f, 0.38f, Mathf.SmoothStep(0f, 1f, d - 1f));
            return Mathf.Lerp(0.38f, 0.32f, Mathf.SmoothStep(0f, 1f, (d - 2f) / 1.2f));   // (the key art: the band narrows as its tongues take over)
        }

        /// <summary>
        /// The ribbon's twist (radians) at veil fraction <paramref name="t"/>. As in the key art the band shows its bright
        /// face all the way: it leaves the neck flat, then sways round its length in waves running back along it
        /// (TwistSway of a turn at most), narrowing where it leans away - a flame licking, never turned over into a
        /// dark knot.
        /// </summary>
        public static float Twist(float t, float time)
            => TwistSway * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.5f, t)) * Mathf.Sin(2f * Mathf.PI * 0.9f * t - 1.3f * time);

        /// <summary>How far (rad) the loose ribbon sways round its length at most (0.3 pi: it narrows to three fifths).</summary>
        public const float TwistSway = 0.3f * Mathf.PI;

        /// <summary>
        /// The direction across the ribbon, its in-picture normal <paramref name="nrm"/> turned by
        /// <paramref name="twist"/> round the ribbon's course into depth: flat to the camera at 0, edge-on at a
        /// quarter turn (it is seen |cos| as wide), the other way round at a half.
        /// </summary>
        public static Vector3 RibbonSide(Vector3 nrm, float twist)
        {
            float c = Mathf.Cos(twist), s = Mathf.Sin(twist);
            return new Vector3(nrm.x * c, nrm.y * c, s);
        }

        /// <summary>The normal of the ribbon's bright face (towards the camera at twist 0, away from it at a half turn:
        /// there the dark wine reverse shows - the CrimsonVeil/Veil shader shades by it).</summary>
        public static Vector3 RibbonFace(Vector3 nrm, float twist)
        {
            float c = Mathf.Cos(twist), s = Mathf.Sin(twist);
            return new Vector3(nrm.x * s, nrm.y * s, -c);
        }

        /// <summary>How deep (in half widths) loose cloth bows out across its middle: no flat paper strip, and
        /// edge-on it still shows that much of itself.</summary>
        public const float CupDepth = 0.1f;

        /// <summary>
        /// The ribbon's cross-section between its edges <paramref name="left"/> and <paramref name="right"/>: its middle
        /// bows out along the face normal <paramref name="face"/> by <paramref name="cup"/> half widths, and the normals at
        /// the edges lean out with the slope of the bow (the light runs across the cloth as across a real fold).
        /// </summary>
        public static void CupSection(Vector3 left, Vector3 right, Vector3 face, float cup, out Vector3 centre, out Vector3 nLeft, out Vector3 nRight)
        {
            Vector3 half = (left - right) * 0.5f;
            float hw = half.magnitude;
            centre = right + half + face * (cup * hw);
            if (hw < 1e-6f || cup <= 0f) { nLeft = nRight = face; return; }
            Vector3 lean = half * (2f * cup / hw);
            nLeft = (face + lean).normalized;
            nRight = (face - lean).normalized;
        }

        /// <summary>
        /// Signed turns of a loose end's whorl of smoke (+ rolls down, - up, for a scarf streaming either way: BuildCurl
        /// turns with the facing). As in the new key art the scarf ends in an S of whorls: the band and the tongues
        /// above it curl up and back over, the tongues below it roll down and under.
        /// </summary>
        public static float LooseCurl(Strand st) => (st.side > 0.05f ? 1f : -1f) * st.curlTurns * LooseCurlTurns;

        // (the concept's ends wind into tight whorls of ink, about a turn and a half: at 0.9 turns over a long curl they
        // hung as open arcs, the legs of an octopus, and the lower one's reached down to the floor)
        public const float LooseCurlTurns = 1.4f;

        /// <summary>
        /// Opacity of strand <paramref name="s"/> of the loose scarf at veil fraction <paramref name="f"/>: near the
        /// neck it is one band of cloth (the body and its darker underside); the other layers - the tongues of smoke
        /// of the key art - only come out where the cloth starts to come apart.
        /// </summary>
        public static float LooseLayerAlpha(int s, float f) => s <= 1 ? 1f : Mathf.SmoothStep(0f, 1f, (f - ClothUntil) / 0.18f);

        /// <summary>Veil fraction up to which the loose scarf is solid cloth (~0.8 m of 2.7 m, the concept's part).</summary>
        public const float ClothUntil = 0.3f;

        /// <summary>How far (in band widths) the loose scarf hangs below the line of the neck.</summary>
        public const float HangBelowNeck = 0.1f;

        public int SampleCount => samples;
        public int PointsPerStrand => perStrand;

        void Awake() => veil = GetComponent<VeilController>();

        void Start()
        {
            int n = veil.Simulation.Count;
            samples = (n - 1) * smoothing + 1;
            perStrand = samples + curlPoints;
            centre = new Vector3[samples];
            normalAt = new Vector3[samples];
            hardAt = new float[samples];
            widthAt = new float[samples];
            bendAt = new float[samples];
            bendPeak = new float[samples];
            bendTmp = new float[samples];
            alphaAt = new float[samples];
            twistAt = new float[samples];
            curl = new Vector3[curlPoints + 1];
            simPt = new Vector3[samples];
            simRun = new Vector3[samples];
            curlHeading = new float[Strands.Length];
            curlTurnsNow = new float[Strands.Length];

            // Every strand is a ribbon of three rows: its two edges (pairs, as ClampFolds wants them) and, after all
            // the pairs, the row down its middle, where the cloth bows out (CupSection).
            int per = perStrand * 2;
            centreBase = per * Strands.Length;
            vertices = new Vector3[centreBase + perStrand * Strands.Length];
            normals = new Vector3[vertices.Length];
            colors = new Color[vertices.Length];
            uv2 = new Vector2[vertices.Length];
            faceAt = new Vector3[perStrand * Strands.Length];
            cupAt = new float[faceAt.Length];
            var uvs = new Vector2[vertices.Length];
            var tris = new int[(perStrand - 1) * 12 * Strands.Length];
            int k = 0;
            for (int s = 0; s < Strands.Length; s++)
            {
                int baseV = s * per, baseC = centreBase + s * perStrand;
                for (int i = 0; i < perStrand; i++)
                {
                    // Keep the curl mostly out of the shader's tail erosion: it ends at 0.9.
                    float t = 0.9f * i / (perStrand - 1);
                    uvs[baseV + i * 2] = new Vector2(t, 0f);
                    uvs[baseV + i * 2 + 1] = new Vector2(t, 1f);
                    uvs[baseC + i] = new Vector2(t, 0.5f);
                    if (i == perStrand - 1) continue;
                    int l = baseV + i * 2, r = l + 1, c = baseC + i;
                    tris[k++] = l; tris[k++] = l + 2; tris[k++] = c;
                    tris[k++] = c; tris[k++] = l + 2; tris[k++] = c + 1;
                    tris[k++] = c; tris[k++] = c + 1; tris[k++] = r;
                    tris[k++] = r; tris[k++] = c + 1; tris[k++] = r + 2;
                }
            }

            // Which painted stroke of the ink texture (Art/Veil/VeilStroke.png) each strand is drawn with and how many
            // times it repeats along it: the broad layers take the wide wash, the tongues the narrower one, the streaks
            // the bundle of hairline fibres (StrokeRow).
            var uv3 = new Vector2[vertices.Length];
            for (int s = 0; s < Strands.Length; s++)
            {
                var row = new Vector2(StrokeRow(Strands[s].width), StrokeRepeats(Strands[s]));
                int baseV = s * per, baseC = centreBase + s * perStrand;
                for (int i = 0; i < perStrand; i++) { uv3[baseV + i * 2] = uv3[baseV + i * 2 + 1] = uv3[baseC + i] = row; }
            }

            // pieces of ChunkSegments segments along every strand
            int perChunks = (perStrand - 1 + ChunkSegments - 1) / ChunkSegments;
            int chunks = perChunks * Strands.Length;
            chunkTri = new int[chunks]; chunkTris = new int[chunks]; chunkV = new int[chunks]; chunkVs = new int[chunks];
            chunkKey = new float[chunks]; order = new int[chunks];
            for (int s = 0, ch = 0; s < Strands.Length; s++)
                for (int c = 0; c < perChunks; c++, ch++)
                {
                    int first = c * ChunkSegments, segs = Mathf.Min(ChunkSegments, perStrand - 1 - first);
                    chunkTri[ch] = (s * (perStrand - 1) + first) * 12;
                    chunkTris[ch] = segs * 12;
                    chunkV[ch] = centreBase + s * perStrand + first;
                    chunkVs[ch] = segs + 1;
                    order[ch] = ch;
                }
            trisAll = tris;
            trisSorted = new int[tris.Length];

            mesh = new Mesh { name = "VeilCloth" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetUVs(2, uv3);
            // (32-bit indices written straight into the index buffer each frame, unchecked: SetTriangles validated
            // every index and RecalculateBounds walked every vertex again - most of the upload, v0.205.9)
            mesh.SetIndexBufferParams(tris.Length, UnityEngine.Rendering.IndexFormat.UInt32);
            mesh.SetIndexBufferData(tris, 0, 0, tris.Length, Upload);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new UnityEngine.Rendering.SubMeshDescriptor(0, tris.Length), Upload);

            meshObject = new GameObject("VeilCloth");
            meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = meshObject.AddComponent<MeshRenderer>();
            clothRenderer = mr;
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // the drops and flecks of ink flung off it (VeilDrops)
            if (dropMaterial == null)
            {
                var sh = Shader.Find("CrimsonVeil/InkDrop");
                if (sh != null) dropMaterial = new Material(sh);
            }
            if (dropMaterial != null) drops = new VeilDrops(dropMaterial);
            if (material != null) { shieldOrb = new VeilShieldOrb(material); weaponInk = new VeilWeaponInk(material, dropMaterial); cocoon = new VeilCocoon(material); }
        }

        VeilDrops drops;
        VeilShieldOrb shieldOrb;
        VeilCocoon cocoon;
        MeshRenderer clothRenderer;
        /// <summary>The cocoon's bands (v0.251.0), null before Start.</summary>
        public VeilCocoon Cocoon => cocoon;
        /// <summary>The loose scarf is drawn (not while it is wound into the cocoon).</summary>
        public bool ClothDrawn => clothRenderer != null && clothRenderer.enabled;
        VeilWeaponInk weaponInk;

        /// <summary>How much of the weapon's dressing shows (VeilWeaponInk) when the veil is <paramref name="weapon"/> a
        /// weapon (0..1): it appears as the band from the neck melts into the weapon.</summary>
        // (the user: with a weapon in hand he has no scarf - only his collar, fibres lightly wound round his arm and the
        // weapon; the concept's scarf beside the weapons is its mistake)
        public static float WeaponInkShown(float weapon) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.9f, weapon));


        /// <summary>
        /// A point of strand <paramref name="s"/>'s body as last drawn, <paramref name="u"/> of the way from its start to its
        /// end: where it is (<paramref name="at"/>), which way it flows on (<paramref name="flow"/>), the way across it that
        /// is "below" it (<paramref name="below"/>, in the picture's plane), its half width and its opacity. False where
        /// it isn't loose cloth (set into a weapon) or hasn't been drawn yet.
        /// </summary>
        public bool StrandPoint(int s, float u, out Vector3 at, out Vector3 flow, out Vector3 below, out float half, out float alpha)
            => DrawnPoint(s, u, false, out at, out flow, out below, out half, out alpha);

        /// <summary>As <see cref="StrandPoint"/>, set into a weapon too when <paramref name="weaponToo"/>: where the weapon is
        /// drawn (the cloth's physics lies elsewhere then - the weapon's shape is its own).</summary>
        public bool DrawnPoint(int s, float u, bool weaponToo, out Vector3 at, out Vector3 flow, out Vector3 below, out float half, out float alpha)
        {
            at = flow = below = Vector3.zero; half = alpha = 0f;
            if (vertices == null || s < 0 || s >= Strands.Length) return false;
            int baseV = s * perStrand * 2;
            float fi = Mathf.Clamp01(u) * (samples - 1);
            int i0 = Mathf.Min(Mathf.FloorToInt(fi), samples - 2);
            float fr = fi - i0;
            int v0 = baseV + i0 * 2, v1 = v0 + 2;
            if (!weaponToo && uv2[v0].x > 0.5f) return false;
            Vector3 m0 = (vertices[v0] + vertices[v0 + 1]) * 0.5f, m1 = (vertices[v1] + vertices[v1 + 1]) * 0.5f;
            at = Vector3.Lerp(m0, m1, fr);
            flow = m1 - m0; flow.z = 0f;
            if (flow.sqrMagnitude < 1e-10f) return false;
            flow.Normalize();
            below = new Vector3(flow.y, -flow.x, 0f);
            if (below.y > 0f) below = -below;
            half = Mathf.Lerp(Vector3.Distance(vertices[v0], vertices[v0 + 1]), Vector3.Distance(vertices[v1], vertices[v1 + 1]), fr) * 0.5f;
            alpha = Mathf.Lerp(colors[v0].a, colors[v1].a, fr);
            return true;
        }

        void OnDestroy()
        {
            drops?.Destroy();
            shieldOrb?.Destroy();
            cocoon?.Destroy();
            weaponInk?.Destroy();
            if (meshObject != null) Destroy(meshObject);
            if (mesh != null) Destroy(mesh);
            if (self.IsAllocated) self.Free();
        }

        /// <summary>Catmull-Rom point between p1 and p2.</summary>
        public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>
        /// The centripetal Catmull-Rom spline from <paramref name="p1"/> to <paramref name="p2"/> at
        /// <paramref name="u"/> (0..1): knots spaced by the square root of the distance between the points (Barry-Goldman
        /// form). Unlike the uniform one it never forms a cusp or a loop within a segment, however unequal the segments
        /// (Yuksel, Schaefer and Keyser 2011).
        /// </summary>
        public static Vector3 CentripetalCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
        {
            const float least = 1e-3f;
            float t0 = 0f;
            float t1 = t0 + Mathf.Max(least, Mathf.Sqrt(Vector3.Distance(p0, p1)));
            float t2 = t1 + Mathf.Max(least, Mathf.Sqrt(Vector3.Distance(p1, p2)));
            float t3 = t2 + Mathf.Max(least, Mathf.Sqrt(Vector3.Distance(p2, p3)));
            float t = Mathf.Lerp(t1, t2, u);
            Vector3 a1 = ((t1 - t) * p0 + (t - t0) * p1) / (t1 - t0);
            Vector3 a2 = ((t2 - t) * p1 + (t - t1) * p2) / (t2 - t1);
            Vector3 a3 = ((t3 - t) * p2 + (t - t2) * p3) / (t3 - t2);
            Vector3 b1 = ((t2 - t) * a1 + (t - t0) * a2) / (t2 - t0);
            Vector3 b2 = ((t3 - t) * a2 + (t - t1) * a3) / (t3 - t1);
            return ((t2 - t) * b1 + (t - t1) * b2) / (t2 - t1);
        }

        /// <summary>
        /// Smooth end curl (Euler spiral): starts at <paramref name="start"/> heading along <paramref name="heading"/>
        /// (radians, XY plane) and turns by <paramref name="turns"/> full revolutions, the curvature growing
        /// with the distance, so the stroke winds tighter towards its tip. Writes count + 1 points.
        /// </summary>
        public static void BuildCurl(Vector3 start, float heading, float sign, float length, float turns, int count, Vector3[] into)
        {
            into[0] = start;
            float total = turns * Mathf.PI * 2f * sign;
            float ds = length / count;
            Vector3 p = start;
            for (int i = 1; i <= count; i++)
            {
                float u = (i - 0.5f) / count;
                float a = heading + total * u * u;
                p += new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * ds;
                into[i] = p;
            }
        }

        /// <summary>Sideways offset of a tendril from the main ribbon: zero where it branches, so it is attached.</summary>
        public static float BranchOffset(float u, float side, float width) => side * width * Mathf.SmoothStep(0f, 1f, u);

        void LateUpdate()
        {
            var sim = veil.Simulation;
            if (sim == null || mesh == null) return;
            using var marker = CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.VeilDraw);
            // (v0.251.0) wound round him - a shroud, the cocoon - the scarf is those bands and is not drawn itself
            var wound = veil.Cocoon;
            cocoon?.Update(wound, Time.time);
            if (clothRenderer != null && clothRenderer.enabled == wound.hidesScarf) clothRenderer.enabled = !wound.hidesScarf;

            var p = sim.Positions;
            int n = sim.Count;
            var strands = veil.Strands;
            float formHardness = Mathf.Max(0.01f, VeilFormLibrary.Hardness(veil.ShapeForm));
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);

            // Speed of the hero: curls stretch open a little at a run and wind up again at rest.
            // After a somersault the cloth is still wound round in front: it swings back behind on its own (the
            // rest shape pulls it) instead of being folded flat against the chest into a crumpled ball.
            sinceSwirl = sim.SwirlWeight > 0.01f ? 0f : sinceSwirl + dt;
            float speed = (p[0] - lastAnchor).magnitude / dt;
            lastAnchor = p[0];
            if (speed > 40f) speed = 0f; // teleport
            speedSmoothed = Mathf.Lerp(speedSmoothed, speed, 1f - Mathf.Exp(-3f * dt));
            turnSlim = TurnSlim(turnSlim, SwungOver(sim.DriftAt(1f), sim.DriftDirection), dt);
            float unroll = Mathf.Lerp(1f, 0.62f, Mathf.Clamp01(speedSmoothed / 8f));
            // Against a wall the end hangs down it: no spirals curling round in the pile of cloth (they made a ball of it).
            float walled = 0f;
            for (int i = n / 2; i < n; i++) walled = Mathf.Max(walled, sim.WallContact(i));
            unroll *= 1f - 0.8f * walled;
            // Streaming up over him in a fall the whorls open out into straight tongues: wound up they curled off to
            // the side of the upright scarf, half of them forward over his head.
            unroll *= UnrollInTilt(sim.TrailTilt);
            // Falling past a ledge, what of the drawn band strays into it is left there, hidden behind its face as if
            // the cloth trailed past behind the edge: pushed out, each strand was laid flat on the top in steps.
            // (The cloth itself is still kept out of it by the simulation.)
            float keepOut = KeepOutInTilt(sim.TrailTilt);

            var partMarker = CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.VeilDrawCentre);
            // Smooth centre line + per-sample hardness.
            for (int seg = 0; seg < n - 1; seg++)
            {
                Vector3 p0 = p[Mathf.Max(seg - 1, 0)], p1 = p[seg], p2 = p[seg + 1], p3 = p[Mathf.Min(seg + 2, n - 1)];
                float h1 = sim.UseNodeHardness ? sim.NodeHardness[seg] : sim.Hardness;
                float h2 = sim.UseNodeHardness ? sim.NodeHardness[seg + 1] : sim.Hardness;
                for (int k = 0; k < smoothing; k++)
                {
                    float u = (float)k / smoothing;
                    int idx = seg * smoothing + k;
                    // (centripetal: the uniform spline overshot where the cloth's segments were of unequal length and
                    // looped round into a cusp - one point of the band flung out, drawn as a shard)
                    centre[idx] = CentripetalCatmullRom(p0, p1, p2, p3, u);
                    hardAt[idx] = Mathf.Clamp01(Mathf.Lerp(h1, h2, u) / formHardness);
                }
            }
            centre[samples - 1] = p[n - 1];

            // Out from under the collar: from where the band first shows (tucked in at the side of the neck) to a hand's
            // breadth along the loose cloth it is drawn as one fair curve, not through the last turn of the wrap. (The
            // wrap turns with his body, the sheet swings over on its own time: while he turned round the line doubled
            // back at the wrap's end - up to 170 degrees - and the band stood kinked at his collar.)
            {
                float wrapEndsAt = (float)Mathf.Min(sim.Settings.wrapNodes, n - 2) / (n - 1);
                int i0 = Mathf.Clamp(Mathf.RoundToInt((wrapEndsAt - NeckTuck) * (samples - 1)), 0, samples - 4);
                int i3 = Mathf.Min(samples - 2, (Mathf.Min(sim.Settings.wrapNodes, n - 2) + NeckCurveNodes) * smoothing);
                if (i3 > i0 + 2)
                {
                    Vector3 from = centre[i0], to = centre[i3];
                    Vector3 heading = centre[i3 + 1] - centre[i3];
                    float span = (to - from).magnitude;
                    if (heading.sqrMagnitude > 1e-10f && span > 1e-4f)
                    {
                        Vector3 c2 = to - heading.normalized * (span * 0.4f);
                        Vector3 c1 = Vector3.Lerp(from, c2, 0.5f);
                        for (int i = i0 + 1; i < i3; i++)
                        {
                            float v = (float)(i - i0) / (i3 - i0), w = 1f - v;
                            Vector3 at = from * (w * w * w) + c1 * (3f * w * w * v) + c2 * (3f * w * v * v) + to * (v * v * v);
                            at.z = centre[i].z;   // (its depth stays the wrap's: behind the collar, then out)
                            centre[i] = Vector3.Lerp(at, centre[i], hardAt[i]);
                        }
                    }
                }
            }
            hardAt[samples - 1] = Mathf.Clamp01((sim.UseNodeHardness ? sim.NodeHardness[n - 1] : sim.Hardness) / formHardness);

            // How wide a pixel is where the scarf is: no strand is drawn thinner than about one (see WriteVertex).
            if (viewer == null || !viewer.isActiveAndEnabled) viewer = Camera.main;
            minHalfWidth = viewer != null ? MinVisibleHalf * PixelSize(viewer, p[0]) : 0f;

            // Wound round the body in a somersault, the cloth draws in to a slim band (no crumpled blob).
            float flowW = VeilFormLibrary.Width(VeilForm.Flow) * (1f - 0.4f * sim.SwirlWeight);
            float formW = VeilFormLibrary.Width(veil.ShapeForm);
            float hf = veil.HandFraction;
            float time = Time.time;
            float vit = Mathf.Clamp01(veil.Vitality);
            // Length of the loose scarf: the lesser of the hero's life and the scarf's strength.
            float reach = veil.LooseReach;
            float facing = veil.Facing;
            // the loose cloth turns over with the hero as he turns round (his facing eases from one side to the other):
            // flipped in a single frame, its twist and its whorls snapped over and the cloth broke up in the turn
            // (the turn runs down the scarf from the neck, VeilSimulation.TurnTravel: the tail and its whorls turn last)
            float turnFacing = Mathf.Clamp(-sim.DriftAt(1f), -1f, 1f);
            bool bow = veil.ShapeForm == VeilForm.Bow;
            // Pulled out into a rope (the whip round a ring) the scarf runs several times its length: it must still
            // read as the braided weapon, not a stretched-out red line.
            bool rope = veil.Latched != null;
            // a whip is no stiff blade: like the loose scarf it lies on the floor rather than passing into it
            var form = veil.ShapeForm;
            float arc = 0f;
            for (int i = 1; i < samples; i++) arc += Vector3.Distance(centre[i - 1], centre[i]);
            float braidScale = rope ? RopeBraidScale(arc, sim.Settings.length) * RopeBraidTwist : 1f;
            bool shield = veil.ShapeForm == VeilForm.Shield;
            // (v0.115.1) thrown round him as the shield's ring, the tongues follow the band's smooth circle as in a
            // somersault: their own cloth, 14 nodes along a ring 9 m round, broke into straight runs and sharp corners
            // ("zubaté plameny prstence štítu", open since v0.16)
            float ringFollow = shield ? Mathf.SmoothStep(0f, 1f, veil.TransformProgress) : 0f;
            float shieldCut = Mathf.Ceil(hf * (n - 1)) / (n - 1) + 0.002f;
            Vector2 sc = veil.ShieldCentre;   // (up round the crouched body)
            Vector3 shieldCentre = p[0] + new Vector3(sc.x * facing, sc.y, 0f);
            float gripFraction = Mathf.Max(hf, VeilFormLibrary.GripFraction(veil.ShapeForm));
            // A sword's flame tongues run along its blade, from the crossguard: the hilt stays a clean hilt.
            if (veil.ShapeForm == VeilForm.Sword)
            {
                VeilFormLibrary.SwordHilt(out _, out _, out float guardAt);
                gripFraction = Mathf.Max(gripFraction, guardAt);
            }

            bool whipForm = veil.ShapeForm == VeilForm.Whip;
            VeilFormLibrary.WhipHandleSpan(out float whipButt, out _, out float whipStockEnd);
            float whipHandleShown = whipForm && veil.Form == VeilForm.Whip && veil.Hardness > 0.5f * formHardness ? 1f : 0f;

            // How far the weapon has set where it leaves the hand (the neck band only melts away after that).
            float handHard = Mathf.SmoothStep(0f, 1f, hardAt[Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(1f, hf + 0.03f) * (samples - 1)), 0, samples - 1)]);
            // ... and once the weapon has taken its shape (the shield's ring is thrown round first): until then the
            // band is what joins the forming weapon to the neck. Releasing, the band comes back with the hardness.
            float bandShaped = veil.Form == VeilForm.Flow ? 1f : NeckBandShaped(veil.ShapeMorph);

            float wrapEnd = (float)Mathf.Min(sim.Settings.wrapNodes, n - 2) / (n - 1);
            // Per-sample frame, width and alpha of the scarf body.
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / (samples - 1);
                Vector3 tan = centre[Mathf.Min(i + 1, samples - 1)] - centre[Mathf.Max(i - 1, 0)];
                tan.z = 0f;
                if (tan.sqrMagnitude < 1e-8f) tan = Vector3.down;
                tan.Normalize();
                normalAt[i] = new Vector3(-tan.y, tan.x, 0f);
                float hard = Mathf.SmoothStep(0f, 1f, hardAt[i]);
                hardAt[i] = hard;

                // The concept's scarf: a slim band at the neck that opens out behind the shoulder, then comes apart
                // into the key art's tongues of smoke (ScarfWidth, in metres); it ripples gently as it flies.
                // (on the spine the new concept's width: broad right off the collar, InkScarfWidth - the sheet's slim
                // band at the neck left a thin throat behind the collar)
                float dNeck = t * sim.Settings.length;
                float flowProfile = Mathf.Lerp(ScarfWidth(dNeck), InkScarfWidth(dNeck), spineWeight) / VeilFormLibrary.Width(VeilForm.Flow) * (1f + 0.07f * Mathf.Sin(t * 7f - time * 2.4f));
                float twist = Mathf.Abs(Mathf.Cos(time * 1.1f + t * 5f));
                flowProfile *= Mathf.Lerp(1f, twist * 0.65f + 0.35f, flutterTwist * t);

                float weaponProfile = t < hf ? 0.4f : TipProfile(veil.ShapeForm, t);
                // the rope keeps the lash's width all the way to the ring (a whip tapering over 7 m read as a thread)
                if (rope && t >= hf) weaponProfile = Mathf.Max(weaponProfile, RopeWidth);
                weaponProfile *= 1f + 0.08f * Mathf.Sin(t * 14f - time * 5f);
                // The bow's string is part of the same ribbon: a thin glowing thread between the limb tips.
                if (bow) weaponProfile *= Mathf.Lerp(1f, BowStringWidth, VeilFormLibrary.BowStringWeight(t));
                // Keeps its volume until nearly set, so the transformation reads as the scarf winding in, not thinning out.
                // The loose ribbon twists for real (RibbonSide): it turns edge-on and over, showing its dark reverse.
                // (mirror-true: the other way round when the hero faces the other way)
                twistAt[i] = Twist(t, time) * (1f - hard) * Mathf.Clamp(-sim.DriftAt(t), -1f, 1f);
                // (a weapon being reeled back in keeps its own width until it is out behind him: softened as it
                // drew into the hand, it was drawn as the broad scarf heaped on the floor before him)
                float shapeHard = Mathf.Max(hard, veil.MeltAhead(t));
                widthAt[i] = Mathf.Lerp(flowW * flowProfile, formW * weaponProfile, shapeHard * shapeHard * shapeHard) * Mathf.Lerp(0.45f, 1f, vit);
                // slipping out from behind the collar it is gathered narrow, and opens out as it flies
                widthAt[i] *= Mathf.Lerp(1f, NeckGather(t, wrapEnd), 1f - hard);
                // swinging over his head as he turns round it gives up its volume: a slim band goes over, and it opens
                // out again once it trails behind him (swung over full, its broad layers crumpled into shards up there)
                widthAt[i] *= Mathf.Lerp(1f, TurnWidth, turnSlim * (1f - hard));

                // (the loose scarf's length follows its strength in the cloth itself - VeilSimulation.LengthScale - so
                // its end keeps its curls; fading the tail out instead looked like a scarf cut off)
                alphaAt[i] = Mathf.Lerp(0.6f, 1f, vit) * Mathf.SmoothStep(0f, 1f, t * 12f + 0.3f);
                // The wrap round the neck isn't drawn: seen from the side it doubled back on itself into a blob stuck to
                // the neck (the hero's collar is his own); the loose scarf streams from the back of the neck.
                alphaAt[i] *= Mathf.Lerp(1f, FromTheNeck(t, wrapEnd), 1f - hard);
                // A weapon is the whole veil transformed: the band from the neck to the hand melts away as it
                // sets (and comes back as the weapon softens), so the weapon isn't tied to the neck.
                // It goes once the weapon has set *at the hand*: the hardening starts at the neck, and fading the band
                // by its own hardness cut the scarf off at the neck on the first frame of a cast.
                float bandSet = Mathf.Min(Mathf.Min(hard, handHard), bandShaped);
                alphaAt[i] *= 1f - NeckBandFade(t, hf, bandSet);
                // A weapon reeled back in runs up the arm inside the sleeve to the neck: not drawn there.
                alphaAt[i] *= 1f - veil.MeltOnArm(t);
                // Set, the bow's string is the crisp thread alone (VeilController's BowString, in the drawing fingers):
                // the cloth's own string lags the hand and was drawn as a second line beside it.
                if (bow) alphaAt[i] *= 1f - VeilFormLibrary.BowStringWeight(t) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.9f, hard));
                // The shield's ring floats free of the hand: nothing may be drawn across the gap to it.
                if (shield && t < shieldCut) alphaAt[i] *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.8f, bandSet));
                // The whip's handle is a solid stock in the fist (VeilController.UpdateWhipHandle): no ink over it.
                if (whipForm && t >= whipButt - 0.01f && t <= whipStockEnd + 0.004f) alphaAt[i] *= 1f - whipHandleShown;
            }

            // How sharply the band turns at each sample (1/m, signed towards its normal; evened out along it): whatever
            // is laid off to its side - its ripple, its layers - stays within the bend (InnerOffset).
            for (int i = 0; i < samples; i++)
                bendAt[i] = i == 0 || i == samples - 1 ? 0f : Curvature(centre[i - 1], centre[i], centre[i + 1]);
            // (the sharpest bend near each sample, whichever way it turns: what the ripple goes by - it sways to both
            // sides, and the spline's bend peaks between the samples it is measured at)
            for (int i = 0; i < samples; i++)
            {
                float peak = 0f;
                for (int k = Mathf.Max(0, i - BendReach); k <= Mathf.Min(samples - 1, i + BendReach); k++) peak = Mathf.Max(peak, Mathf.Abs(bendAt[k]));
                bendPeak[i] = peak;
            }
            SmoothAlong(bendPeak, bendTmp, BendSmoothing);
            SmoothAlong(bendAt, bendTmp, BendSmoothing);

            // A flame's ripple runs back along the loose cloth (from the neck, growing towards the tail). It turns the
            // line's direction piece by piece - by the slope of its wave - and the line is laid out again at its own
            // lengths (Rippled), so it sways without ever being stretched, bunched or folded. (Moved 0.2 m to the side
            // of itself instead, round a bend of 0.2 m - the tail's curl - the line ran back on itself: the band's
            // notches, creases and pinched tail.)
            {
                Vector3 from = centre[0], laid = centre[0];
                float rippleBefore = 0f;
                for (int i = 1; i < samples; i++)
                {
                    Vector3 piece = centre[i] - from;
                    from = centre[i];
                    float ripple = FlameRipple((float)i / (samples - 1), time) * (1f - hardAt[i]);
                    laid += Rippled(piece, ripple - rippleBefore);
                    rippleBefore = ripple;
                    // (a weapon is where its shape has it: the ripple runs out as the cloth sets)
                    centre[i] = Vector3.Lerp(laid, centre[i], hardAt[i]);
                    if (hardAt[i] > 0.999f) laid = centre[i];
                }
            }
            // The loose scarf's spine (VeilSpine): the concept's S, waving slowly and answering the hero's motion only
            // gently. The cloth's physics only roots it at the neck and takes over where the scarf must do something of
            // its own - wound round him in a somersault, swinging over as he turns, streaming in a fall, piled at a wall.
            // Laid on the line before its frame is taken, so the band turns with the S.
            // (a fall is the hero falling, VeilSpine.FallFade: taken from the cloth's tilt, standing still - the cloth
            // hanging down - counted as a fall and the hanging cloth was mixed into the S as a jagged flag)
            float spineW = (1f - sim.SwirlWeight) * (1f - turnSlim) * (1f - walled) * VeilSpine.FallFade(sim.AnchorVelocity.y) * (1f - Mathf.Clamp01(veil.Hardness / formHardness));
            spineWeight = spineW;
            if (spineW > 0.001f)
            {
                float wrapAt = (float)Mathf.Min(sim.Settings.wrapNodes, n - 2) / (n - 1) + VeilSpine.RootPast;
                int iRoot = Mathf.Clamp(Mathf.RoundToInt(wrapAt * (samples - 1)), 1, samples - 2);
                float loose = 0f;
                for (int i = iRoot + 1; i < samples; i++) loose += Vector3.Distance(centre[i - 1], centre[i]);
                Vector3 root = centre[iRoot];
                // (a weapon being reeled in: the spine is rooted at the neck, not on the weapon's line it is still on)
                float rootAhead = veil.MeltAhead((float)iRoot / (samples - 1));
                if (rootAhead > 0f) { root.x = Mathf.Lerp(root.x, p[0].x, rootAhead); root.y = Mathf.Lerp(root.y, p[0].y, rootAhead); }
                // The concept's scarf streams back straight off the collar, its top edge at the collar's height: the
                // cloth's wrap ends lower down the back, and the scarf hung off his shoulder blades with a gap under the
                // collar. The spine is rooted at the collar.
                if (veil.Anchor != null)
                    root.y = Mathf.Lerp(root.y, Mathf.Max(root.y, veil.Anchor.position.y + VeilSpine.CollarLift), spineW);
                // ... and the cloth comes up to it from its wrap round the neck in one smooth rise, under the collar:
                // lifted at the root alone, the scarf stepped up out of the cloth in a kink behind the collar.
                {
                    float dy = root.y - centre[iRoot].y;
                    int rise = Mathf.Max(2, Mathf.RoundToInt(VeilSpine.CollarRise * (samples - 1)));
                    for (int i = Mathf.Max(1, iRoot - rise); i <= iRoot; i++)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, (float)(i - (iRoot - rise)) / rise);
                        centre[i].y += dy * k;
                    }
                }
                var motion = new Vector2(sim.AnchorVelocity.x, sim.AnchorVelocity.y);
                for (int i = iRoot + 1; i < samples; i++)
                {
                    float s = (float)(i - iRoot) / (samples - 1 - iRoot);
                    // (v0.215.7) Melting back from a sword, a spear or a whip, the S grows out from the collar as the
                    // scarf is reeled out behind him, and only there: what is still on the weapon is not laid on it.
                    // (Laid on it as the weapon softened, the blade still reaching down to the floor before him was
                    // swung round onto the S - in loops over his head and down his back.)
                    float ti = (float)i / (samples - 1);
                    s *= veil.MeltOut(ti);
                    Vector2 at = VeilSpine.Point(s, loose, time, motion, -facing);
                    // (at the root's depth: the cloth's own wandering in depth let the washes overtake each other in the
                    // painted order piece by piece, seams across the translucent ink)
                    var target = new Vector3(root.x + at.x, root.y + at.y, root.z);
                    float w = spineW * (1f - hardAt[i]) * Mathf.SmoothStep(0f, 1f, (float)(i - iRoot) / (samples - 1 - iRoot) / VeilSpine.BlendIn)
                              * (1f - veil.MeltAhead(ti));
                    centre[i] = Vector3.Lerp(centre[i], target, w);
                }
            }
            // (its frame goes with the rippled line: left as it was, the band's width stood askew to its course)
            for (int i = 0; i < samples; i++)
            {
                Vector3 tan = centre[Mathf.Min(i + 1, samples - 1)] - centre[Mathf.Max(i - 1, 0)];
                tan.z = 0f;
                if (tan.sqrMagnitude < 1e-8f) continue;
                tan.Normalize();
                normalAt[i] = Vector3.Lerp(new Vector3(-tan.y, tan.x, 0f), normalAt[i], hardAt[i]).normalized;
            }

            partMarker.Dispose();
            partMarker = CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.VeilDrawStrands);
            int per = perStrand * 2;
            // How far the veil is into its weapon form (0 cloth .. 1 weapon).
            float weaponness = Mathf.Clamp01(veil.Hardness / formHardness);
            // A coiled whip is just its loops: no braids or flame tongues tangling it into a ball of wool.
            float coiled = veil.ShapeForm == VeilForm.Whip ? (1f - veil.WhipOpen) * weaponness : 0f;
            Vector3 up = Vector3.up, back = new Vector3(-facing, 0f, 0f);
            // Each strand drawn on its own (v0.205.6): it reads the band and the frame laid above and writes only its
            // own vertices, so the strands are drawn side by side on the worker threads, each exactly as before.
            frame = new StrandFrame { sim = sim, strands = strands, dt = dt, unroll = unroll, walled = walled, keepOut = keepOut, time = time, vit = vit, reach = reach, facing = facing, turnFacing = turnFacing, bow = bow, rope = rope, form = form, braidScale = braidScale, shield = shield, ringFollow = ringFollow, hf = hf, shieldCentre = shieldCentre, gripFraction = gripFraction, per = per, weaponness = weaponness, coiled = coiled, up = up, back = back };
            DrawStrands();

            curlsStarted = true;
            partMarker.Dispose();

            // Loose cloth stays behind the hero: when he stops, the swinging band and its layers must not sweep
            // out in front of the body. Anything past the chest line is softly folded back (not cut).
            // Only once the hero faces one way — while turning round the scarf swings freely across.
            // (Not while it is wound round the body in a somersault: there it must go round the front too.)
            // (nor while it streams up over him in a fall, VeilSimulation.TrailTilt: cut at the chest line it stood as a flat board)
            // (and only once the scarf has swung over too: starting off from standing his body turned round first, and
            // the fold, pressing every point of the cloth still sweeping over his head and out in front back onto the
            // chest line, flattened the band into a sliver whose edges crossed - a Z-shaped notch)
            float settleWanted = Mathf.InverseLerp(0.85f, 1f, Mathf.Abs(veil.FacingBlend)) * (1f - sim.SwirlWeight)
                                 * SettleAfterSwirl(sinceSwirl) * SettleInTilt(sim.TrailTilt)
                                 * SwungOver(sim.DriftAt(1f), sim.DriftDirection);
            // eased in (out at once): it came in within a frame as he finished turning round, and the cloth still
            // swinging round in front of him jumped behind him
            settleNow = settleWanted < settleNow ? settleWanted : Mathf.MoveTowards(settleNow, settleWanted, dt * SettleRate);
            // The cloth itself stops at the chest line (VeilSimulation.FrontHold) and drapes back from it. (It used to be
            // folded back here in the drawing, vertex by vertex: where the band reached up or out in front with its width
            // lying level, both edges were pressed onto one line - a seam pinched across it, a Z-shaped notch.)
            // (only the loose scarf: a weapon forming reaches out in front on purpose, and it strikes with the cloth's own
            // places - held back, a low lash of the whip passed over what it should have hit)
            sim.FrontHold = veil.Form == VeilForm.Flow && veil.Hardness <= 0.001f ? settleNow : 0f;
            sim.FrontFacing = facing;

            partMarker = CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.VeilDrawUpload);
            if (viewer == null || !viewer.isActiveAndEnabled) viewer = Camera.main;
            if (viewer != null)
            {
                var vt = viewer.transform;
                PaintOrder(vertices, chunkV, chunkVs, chunkKey, order, vt.position, vt.forward, Strands.Length > 0 ? chunkKey.Length / Strands.Length : 1, spineWeight > 0.5f);
                for (int o = 0, k = 0; o < order.Length; o++)
                {
                    int ch = order[o];
                    System.Array.Copy(trisAll, chunkTri[ch], trisSorted, k, chunkTris[ch]);
                    k += chunkTris[ch];
                }
            }
            else System.Array.Copy(trisAll, trisSorted, trisAll.Length);

            int vn = vertices.Length;
            mesh.SetVertices(vertices, 0, vn, Upload);
            mesh.SetNormals(normals, 0, vn, Upload);
            mesh.SetIndexBufferData(trisSorted, 0, 0, trisSorted.Length, Upload);
            mesh.SetColors(colors, 0, vn, Upload);
            mesh.SetUVs(1, uv2, 0, vn, Upload);
            mesh.bounds = BoundsOf(vertices);

            partMarker.Dispose();
            partMarker = CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.VeilDrawInk);
            float weaponNow = Mathf.Clamp01(veil.Hardness / formHardness);
            drops?.Update(this, Time.deltaTime, 1f - weaponNow);
            // the fibres dressing the weapon and the ink wound round his arm (VeilWeaponInk)
            if (weaponInk != null)
            {
                float inkShown = veil.Form == VeilForm.Flow && weaponNow < 0.01f ? 0f : WeaponInkShown(weaponNow);
                int count = 0;
                if (inkShown > 0.001f)
                {
                    float from = veil.ShapeForm == VeilForm.Spear ? VeilFormLibrary.GripFraction(VeilForm.Spear) : gripFraction;
                    var path = weaponInk.Path;
                    for (int k = 0; k < VeilWeaponInk.PathPoints; k++)
                    {
                        float u = Mathf.Lerp(from, 1f, (float)k / (VeilWeaponInk.PathPoints - 1));
                        if (DrawnPoint(MainStrand, u, true, out var at, out _, out _, out float half, out _)) { weaponInk.PathHalf[count] = half; path[count++] = at; }
                    }
                }
                Transform wrist = veil.Hand, elbowT = wrist != null ? wrist.parent : null, shoulderT = elbowT != null ? elbowT.parent : null;
                bool armKnown = shoulderT != null;
                // the bow's arrow, nocked at the middle of its string (the concept, panel 6)
                var strings = VeilFormLibrary.BowStringRange;
                Vector3 nock = Vector3.zero;
                bool arrow = veil.ShapeForm == VeilForm.Bow && inkShown > 0.001f
                             && DrawnPoint(MainStrand, (strings.x + strings.y) * 0.5f, true, out nock, out _, out _, out _, out _);
                // (nocked on the line through his fist, as the concept's - the bow is held in its upper third - and that line
                // is the aim: until v0.202 the arrow lay level whatever way the bow was turned)
                float aimRad = veil.ShapeForm == VeilForm.Bow ? veil.AimTilt * Mathf.Deg2Rad : 0f;
                var arrowDir = new Vector3((facing < 0f ? -1f : 1f) * Mathf.Cos(aimRad), Mathf.Sin(aimRad), 0f);
                weaponInk.ArrowDir = arrowDir;
                if (arrow && wrist != null)
                {
                    Vector3 w = wrist.position;
                    Vector3 off = nock - w;
                    float along = off.x * arrowDir.x + off.y * arrowDir.y;
                    nock = new Vector3(w.x + arrowDir.x * along, w.y + arrowDir.y * along, nock.z);
                }
                // (on the string in the drawing fingers, when it is drawn: VeilController.BowStringMiddle)
                if (arrow && veil.BowStringMiddle is Vector3 held) nock = held;
                weaponInk.MinHalfWidth = minHalfWidth;
                // (the user: an arrow left on the string after the shot is nonsense - it is gone as it flies, and a new
                // one is nocked half a second later)
                // (and only on a bow that has formed: nocked on the cloth still forming, it stuck out through his body)
                // (the hardness runs ahead of the shape: a shot out of the cloth nocks it as the hand takes the string)
                float formed = veil.IsAttacking && veil.BowPull < 0.5f
                    ? Mathf.InverseLerp(VeilWeaponPose.BowDrawFrom - 0.06f, VeilWeaponPose.BowDrawFrom, veil.AttackProgress) : 1f;
                float nocked = ArrowNocked(Time.time - veil.LastArrowAt)
                               * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, veil.TransformProgress));
                // (an arrow already on the string stays on it as he draws: the wait for the bow to form is for a shot out
                // of the cloth only - shot after shot from the bow held, the nocked arrow went out at each press and came
                // back as he drew, the user: "nějak problikávají šípy")
                bowStood = veil.ShapeForm == VeilForm.Bow && veil.TransformProgress >= 0.999f ? bowStood + Time.deltaTime : 0f;
                weaponInk.ArrowShown = bowStood > BowStoodFor ? nocked : nocked * formed;   // (its hairlines kept a pixel wide, as the scarf's)
                weaponInk.Update(count, veil.ShapeForm, armKnown ? shoulderT.position : Vector3.zero, armKnown ? elbowT.position : Vector3.zero,
                    armKnown ? wrist.position : Vector3.zero, armKnown, facing, time, inkShown, arrow, arrow ? nock : Vector3.zero);
            }
            // the swirling ink inside the shield's ring (VeilShieldOrb)
            shieldOrb?.Update(shieldCentre, VeilFormLibrary.ShieldRadius, facing, time,
                veil.ShapeForm == VeilForm.Shield ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.9f, weaponNow)) : 0f);
            partMarker.Dispose();
        }

        /// <summary>What every strand of this frame is drawn from (the band's own arrays aside): set by LateUpdate.</summary>
        struct StrandFrame
        {
            public VeilSimulation sim;
            public VeilStrands strands;
            public float dt;
            public float unroll;
            public float walled;
            public float keepOut;
            public float time;
            public float vit;
            public float reach;
            public float facing;
            public float turnFacing;
            public bool bow;
            public bool rope;
            public VeilForm form;
            public float braidScale;
            public bool shield;
            public float ringFollow;
            public float hf;
            public Vector3 shieldCentre;
            public float gripFraction;
            public int per;
            public float weaponness;
            public float coiled;
            public Vector3 up;
            public Vector3 back;
        }

        StrandFrame frame;

        /// <summary>The strands drawn side by side on the worker threads (false: one after another on the main thread -
        /// the same picture to the bit, VeilParallelPlayTests).</summary>
        public static bool ParallelStrands = true;

        /// <summary>Each strand's own scratch (the course of its cloth, its whorl): shared, the strands drawn side by
        /// side would write over each other's.</summary>
        Vector3[][] strandSimPt, strandSimRun, strandCurl;
        System.Runtime.InteropServices.GCHandle self;

        struct StrandJob : Unity.Jobs.IJobParallelFor
        {
            public System.Runtime.InteropServices.GCHandle renderer;
            public void Execute(int s) => ((VeilRenderer)renderer.Target).DrawStrand(s);
        }

        /// <summary>Draws every strand of the frame (<see cref="frame"/>), side by side or one after another.</summary>
        public void DrawStrands()
        {
            if (strandCurl == null || strandCurl.Length != Strands.Length)
            {
                strandSimPt = new Vector3[Strands.Length][]; strandSimRun = new Vector3[Strands.Length][]; strandCurl = new Vector3[Strands.Length][];
                for (int s = 0; s < Strands.Length; s++)
                {
                    strandSimPt[s] = new Vector3[samples]; strandSimRun[s] = new Vector3[samples]; strandCurl[s] = new Vector3[curlPoints + 1];
                }
            }
            if (ParallelStrands && Strands.Length > 1)
            {
                if (!self.IsAllocated) self = System.Runtime.InteropServices.GCHandle.Alloc(this);
                Unity.Jobs.IJobParallelForExtensions.Schedule(new StrandJob { renderer = self }, Strands.Length, 1).Complete();
            }
            else
                for (int s = 0; s < Strands.Length; s++) DrawStrand(s);
        }

        /// <summary>Strand <paramref name="s"/>'s body, whorl and middle row, from <see cref="frame"/> (thread-safe: it
        /// writes only its own vertices and scratch).</summary>
        void DrawStrand(int s)
        {
            var sim = frame.sim;
            var strands = frame.strands;
            var dt = frame.dt;
            var unroll = frame.unroll;
            var walled = frame.walled;
            var keepOut = frame.keepOut;
            var time = frame.time;
            var vit = frame.vit;
            var reach = frame.reach;
            var facing = frame.facing;
            var turnFacing = frame.turnFacing;
            var bow = frame.bow;
            var rope = frame.rope;
            var form = frame.form;
            var braidScale = frame.braidScale;
            var shield = frame.shield;
            var ringFollow = frame.ringFollow;
            var hf = frame.hf;
            var shieldCentre = frame.shieldCentre;
            var gripFraction = frame.gripFraction;
            var per = frame.per;
            var weaponness = frame.weaponness;
            var coiled = frame.coiled;
            var up = frame.up;
            var back = frame.back;
            var simPt = strandSimPt[s];
            var simRun = strandSimRun[s];
            var curl = strandCurl[s];
            var st = Strands[s];
            bool main = s == 1;
            bool branch = st.start > 0f;
            int baseV = s * per;
            Vector3 lastC = centre[0], lastTan = Vector3.right, lastStep = Vector3.zero;
            float lastW = 0f, lastA = 0f, lastHard = 0f, lastFront = 0f;
            // As a weapon, each strand ends somewhere along the blade, where its flame tongue peels off.
            // (On a bow every strand runs the whole way round, so both limbs are equally full.)
            // (every layer burns all round the shield, and runs the whole rope: braided all the way to the ring)
            float end = StrandEnd(st, main, bow || shield || rope, weaponness, gripFraction);
            // Keep a pointed weapon's tip clean: the braided strands' tongues flare before the point.
            if (!main && Pointed(veil.ShapeForm)) end = Mathf.Min(end, Mathf.Lerp(1f, 0.82f, weaponness));
            // On a weapon the braided strands start at the hand, so the part behind it (a spear's butt) is
            // just the slim shaft, not every layer of the scarf bundled together.
            float start = branch && !bow ? Mathf.Lerp(st.start, Mathf.Max(st.start, gripFraction), weaponness) : st.start;

            // A simulated strand's course (VeilStrands) at the drawn samples, once: where it runs and which way.
            int si = s < MainStrand ? s : s - 1;
            // (a drawn-only wash has no cloth, VeilStrands.FromDrawing: they come last in Strands, past the cloth's)
            bool simulated = strands != null && !main && !st.drawnOnly && si < strands.Count && weaponness < 0.999f;
            // A tongue runs only part of the scarf on as many samples as the band: every other one is enough, the
            // ones between are laid half way (FillBetween).
            // (not on the shield's ring: its braided tongues, 9 m round, between every other sample ran straight
            // and turned at sharp corners - the jagged ring)
            int step = branch && !shield ? 2 : 1;
            float defStart = 0f, defEnd = 1f;
            if (simulated)
            {
                var def = strands.Defs[si];
                defStart = def.start; defEnd = def.end;
                for (int i = 0; i < samples; i++)
                {
                    if (Skipped(i, step, samples)) continue;
                    float fs = Mathf.Lerp(start, end, (float)i / (samples - 1));
                    simPt[i] = strands.At(si, Mathf.InverseLerp(defStart, defEnd, fs));
                }
                for (int i = 0; i < samples; i++)
                {
                    if (Skipped(i, step, samples)) continue;
                    Vector3 run = simPt[Mathf.Min(i + step, samples - 1)] - simPt[Mathf.Max(i - step, 0)];
                    run.z = 0f;
                    simRun[i] = run;
                }
            }
            // (the tongues fanned out in depth turn their faces a little up and out: seen from above or behind
            // they show cloth, not a row of edges)
            // (the band itself is turned a little too, BandRoll: facing the side camera square on, seen from the
            // front its S rising over the head was only an edge - a thin fin)
            float strandTwist = branch ? (st.phase * 0.25f + DepthRoll * VeilStrands.DepthShare(s, Strands.Length) * VeilStrands.DepthSide(s)) * turnFacing : BandRoll * turnFacing;
            int baseF = s * perStrand;
            float lastTwist = 0f, lastCup = 0f;

            // 1) Body: follows the scarf from `start` to `end`.
            for (int i = 0; i < samples; i++)
            {
                if (Skipped(i, step, samples)) continue;
                float u = (float)i / (samples - 1);
                float f = Mathf.Lerp(start, end, u);
                float fi = f * (samples - 1);
                int i0 = Mathf.Min(Mathf.FloorToInt(fi), samples - 2);
                float fr = fi - i0;
                Vector3 c = Vector3.Lerp(centre[i0], centre[i0 + 1], fr);
                Vector3 nrm = Vector3.Lerp(normalAt[i0], normalAt[i0 + 1], fr).normalized;
                float w = Mathf.Lerp(widthAt[i0], widthAt[i0 + 1], fr);
                float a = Mathf.Lerp(alphaAt[i0], alphaAt[i0 + 1], fr);
                // (what is still on a weapon being reeled back in stays bundled on its line as the weapon's: let loose as
                // it softened, its strands fanned out round it as it drew into the hand)
                float hard = Mathf.Max(Mathf.Lerp(hardAt[i0], hardAt[i0 + 1], fr), veil.MeltAhead(f));
                float loose = 1f - hard;

                // Strands drift apart towards the tail and fold back into one when hardened.
                float wave = Mathf.Sin(f * Mathf.PI * 2f - time * 0.9f + st.phase);
                float off;
                // (a torn-off bit floats where it was torn, out by the sheaf: grown out of the band like a tongue, a
                // short bit climbed from it to its place in one steep wedge, a spike over the swell)
                float bu = branch && st.end - st.start < VeilStrands.TornBit ? Mathf.Lerp(u, 1f, spineWeight) : u;
                if (branch)
                    // (a hairline stroke sweeps in long arcs round the sheaf, as the concept's: on the spine it waves
                    // three times as far as a broad wash)
                    off = (BranchOffset(bu, st.side, tendrilSpread * Mathf.Lerp(0.5f, 1f, vit))
                           + wave * 0.14f * st.spread * bu * (st.width < 0.2f ? Mathf.Lerp(1f, HairSweep, spineWeight) : 1f)) * loose;
                else
                    off = (st.side + wave * 0.35f * st.spread * f) * w * loose * Mathf.SmoothStep(0f, 1f, f * 3f);
                // Mirror-true: a positive side is below the band whichever way it streams (the normal points
                // down for a scarf streaming left, up for one streaming right); hanging straight down, the
                // layers close up on the band.
                // (on the spine the scarf always streams back behind him, so below is below by his facing: taken from
                // the band's normal, the side flipped where the swell climbed steeply and the washes there jumped
                // across the band into jagged spikes)
                off *= Mathf.Lerp(1f, Mathf.Lerp(Mathf.Clamp(-nrm.y * 4f, -1f, 1f), facing, spineWeight), loose);
                // Hang from the neck rather than centre on it: the band and its layers spread mostly
                // downwards, so the scarf streams level behind the hero instead of rising over the head.
                // The hardening front (half-set cloth) flares up and swirls hardest: the ignition wave.
                float front = 4f * hard * loose;
                // As a weapon the strands don't vanish into the blade: they braid around it like
                // twisting flames (a helix running up the blade), wilder while it ignites.
                // A real helix: round the blade in depth too, in front of it and behind it in turn (PaintOrder).
                float braidZ = 0f;
                if (!main)
                {
                    float braidGain = (1f + 1.5f * front) * (1f - coiled) * (rope ? RopeBraidSwell : 1f);
                    off += WeaponBraid(f * braidScale, time, st.phase, w, hard) * braidGain;
                    braidZ = WeaponBraidDepth(f * braidScale, time, st.phase, w, hard) * braidGain;
                }

                off *= Mathf.Lerp(1f, TurnLayers, turnSlim * loose);   // (the layers close up on the band, as above)
                // (on the spine the hairline strokes arc close round the sheaf, as the concept's: out at their full
                // reach they swept far above and below it and the scarf stood half again as tall as the concept's)
                if (branch && st.width < 0.2f) off *= Mathf.Lerp(1f, SpineHairReach, spineWeight * loose);
                float bendHere = Mathf.Lerp(bendAt[i0], bendAt[i0 + 1], fr);
                // (a layer stays within the band's bend - but not on the spine, where the layers lie straight above
                // and below it: there the limit only cut a corner into a layer where it set in)
                // (nor for the layers that start at the neck: limited there, the dark under-layer dipped towards the
                // band round each bend of the S into a hump - one of the user's "strange breaks")
                off = Mathf.Lerp(InnerOffset(off, bendHere), off, Mathf.Max(hard, spineWeight));
                // On the spine the strands wind round it: slowly, each in its own phase, so they cross the band and
                // pass in front of it and behind it in turn - the concept's strands wrapped round the scarf's S.
                float wrapZ = 0f;
                if (branch && spineWeight > 0f && loose > 0f)
                {
                    float ang = VeilSpine.WrapAngle(f, time, st.phase);
                    float k = spineWeight * loose;
                    wrapZ = Mathf.Sin(ang) * Mathf.Abs(off) * VeilSpine.WrapDepth * k;
                    off *= Mathf.Lerp(1f, VeilSpine.WrapCross + (1f - VeilSpine.WrapCross) * Mathf.Cos(ang), k);
                }
                // (on the spine a layer lies straight above or below the band, as the concept stacks them - out along
                // the band's normal it was pushed back towards the hero where the band fell past its swell)
                Vector3 ov = Vector3.Lerp(nrm * off, Vector3.down * (off * facing), branch ? spineWeight * loose : 0f);
                ov.z += wrapZ;
                // The band itself is kept from rising over the head; the tongues further back fan as in the key
                // art - the upper one climbs into its hook, the lower ones stay close under the band.
                // (on the spine the sheaf opens out both ways as the concept's does)
                if (ov.y > 0f) ov.y *= Mathf.Lerp(branch ? Mathf.Lerp(0.55f, 0.5f, hard) : 0.5f, 1f, spineWeight * loose);
                else if (branch) ov.y *= Mathf.Lerp(Mathf.Lerp(0.55f, 1f, hard), 1f, spineWeight * loose);
                // (the dark under-layer lies behind the band: the cloth is drawn with depth now)
                // (on the spine the scarf streams back off the collar itself: no hanging below it)
                c += ov + new Vector3(0f, -w * HangBelowNeck * loose * (1f - spineWeight) * Mathf.SmoothStep(0f, 1f, f * 4f), (s == 0 ? 0f : (s - 1) * 0.012f) * loose + braidZ);
                // Loose, a strand is cloth of its own (VeilStrands): it runs where its simulation has it - round
                // the band, over and under the others - from where it comes off the band; set into a weapon it
                // is the braid drawn above.
                if (simulated)
                {
                    // (wound round the body in a somersault the tongues follow the band's smooth ring: their own
                    // cloth could not keep up with the spin and broke into sharp zigzags round him)
                    // (on the spine the strands are wrapped round it as drawn, VeilSpine: their own cloth only takes
                    // over where the spine gives way to the physics)
                    float simW = loose * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(defStart, defStart + 0.04f, f)) * (1f - SwirlFollowBand * Mathf.Max(sim.SwirlWeight, ringFollow)) * (1f - spineWeight);
                    if (simW > 0f)
                    {
                        c = Vector3.Lerp(c, simPt[i], simW);
                        // its width across its own course, not the band's (across the band's, a strand turning
                        // away from it folded into spikes)
                        Vector3 run = simRun[i];
                        if (run.sqrMagnitude > 1e-8f)
                        {
                            var own = new Vector3(-run.y, run.x, 0f).normalized;
                            if (own.x * nrm.x + own.y * nrm.y < 0f) own = -own;
                            nrm = Vector3.Lerp(nrm, own, simW);
                            float nl = nrm.magnitude;
                            nrm = nl > 1e-6f ? nrm / nl : own;
                        }
                    }
                }
                // The concept's sheaf (veil_forms_v1): towards the tail the layers open out above and below the band
                // like a brush stroke splitting into its washes. (Their cloth keeps its length and winds round the
                // band, so on its own the sheaf stayed one slim band.)
                if (branch && loose > 0f)
                {
                    Vector3 bandN = Vector3.Lerp(normalAt[i0], normalAt[i0 + 1], fr).normalized;
                    // (peeling off the band gradually along its own first stretch: a layer starting where the sheaf
                    // is open leapt out of the band at once into a steep peak)
                    float fan = InkFan(f, st.side) * loose * Mathf.Lerp(1f, TurnLayers, turnSlim) * (1f - SwirlFollowBand * Mathf.Max(sim.SwirlWeight, ringFollow))
                                * Mathf.SmoothStep(0f, 1f, bu / PeelOff);   // (a torn-off bit floats out there whole, bu)
                    float fanOff = fan * Mathf.Lerp(Mathf.Clamp(-bandN.y * 4f, -1f, 1f), facing, spineWeight);
                    // (within the band's bend with the rest of its offset, InnerOffset: farther out than the bend's
                    // radius on its inner side, the opened-out wash folded over itself into a jagged crumple)
                    // (but not on the spine, where the washes open out straight up and down: limited by the band's
                    // bend there, a wash stepped at the sharpest bend of the S - one of the user's "strange breaks")
                    fanOff = Mathf.Lerp(InnerOffset(off + fanOff, bendHere) - off, fanOff, spineWeight);
                    // On the spine the washes open out straight up and down, as the concept stacks them: out along
                    // the band's normal, past the swell where the band falls steeply the upper ones were pushed back
                    // towards the hero and turned back on themselves into a peak.
                    c += Vector3.Lerp(bandN * fanOff, Vector3.down * fan, spineWeight);
                }

                // The shield's ring burns: tongues of flame lick outwards off it and its body flickers.
                float lick = 0f, burn = 1f, set = 0f;
                if (shield && f >= hf)
                {
                    set = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.9f, hard));
                    // (in ink a gentle swell along the rim, as the concept's concentric strokes: licking out
                    // at full reach the rim was a ragged crown of flames)
                    lick = ShieldFlameLick(f, time, st.phase, st.seed) * set * Mathf.Lerp(1f, ShieldInkLick, InkLook);
                    burn = Mathf.Lerp(1f, ShieldFlicker(f, time, st.phase), set);
                    Vector3 outward = c - shieldCentre;
                    outward.z = 0f;
                    if (outward.sqrMagnitude > 1e-6f)
                        c += outward.normalized * (lick * (main ? 0.05f : ShieldLickReach) + (main ? 0f : 0.04f * set));
                    // ... and it circles the body in three dimensions: tilted, its forward half comes round in
                    // front of the hero and its rear half passes behind him (its outline in the picture unchanged).
                    // (tilted the way it was thrown round, not the way he faces now: flipped as he turned, its front
                    // half went behind his body in a frame and the ring seemed to fall apart)
                    c.z += ShieldRingDepth(c.x - shieldCentre.x, veil.ShieldRingSide, set);
                }

                // Tendrils emerge from the ribbon: thin where they split, then full.
                float sw = w * Mathf.Lerp(st.width * LooseInkWidth, main ? 1f : 0.3f, hard) * burn;
                // (a braided layer on a weapon runs out into a fine point where it ends, as the concept's strokes:
                // ending at full width, the layers left a blunt blob in the whip's spiral and shards by a blade)
                if (!main && !shield && !bow) sw *= Mathf.Lerp(1f, Mathf.Lerp(0.1f, 1f, Mathf.SmoothStep(0f, 1f, (end - f) / 0.1f)), hard);
                if (!main) sw *= (1f + 1.6f * set) * (1f - 0.3f * lick); // bold tongues, broad brush strokes
                // (opened out into the concept's sheaf, InkFan, the layers widen with it: each wash broadens towards
                // the tail so they still overlap into one mass, not a fan of separate ribbons)
                // (and narrows again before its end: kept broad to the end it was cut off square into a flag where
                // its thin curl began)
                if (branch) sw *= 1f + InkFanWiden * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.6f, f)) * (1f - Mathf.SmoothStep(0.6f, 1f, u)) * loose;
                // (the upper washes are broad translucent sheets where they climb into the swell, InkFan)
                if (branch && st.side < 0f && st.width >= 0.3f)
                {
                    float sd = (f - 0.6f) / 0.22f;
                    sw *= 1f + InkSwellWiden * Mathf.Exp(-sd * sd) * loose * spineWeight;
                }
                // On the spine a broad wash narrows to a point at its end, as the concept's washes do: ending at its
                // full width into a short tip, it read as a wash cut off square (the user's "strange breaks").
                if (branch && st.width >= 0.3f)
                    sw *= Mathf.Lerp(1f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f - WashTaper, 1f, u)) * 0.92f, spineWeight * loose);
                if (branch) sw *= Mathf.Lerp(TongueWidth(u), Mathf.Lerp(0.25f, 0.51f, Mathf.SmoothStep(0f, 1f, u)), hard);
                // a tongue grows out of the band from nothing (no square-cut start where it branches off)
                // (on the spine a broad wash grows out over longer, WashGrow: grown over the usual stretch, the light
                // washes began as a blunt pale blot beside the band)
                float grow = branch && st.width >= 0.3f ? Mathf.Lerp(0.22f, WashGrow, spineWeight * loose) : 0.22f;
                if (branch) sw *= Mathf.Lerp(Mathf.SmoothStep(0f, 1f, u / grow), 1f, hard);
                // the key art's cloth is solid ink, not a translucent wash (layers seen through each other looked as
                // if they passed through each other)
                float alpha = a * Mathf.Lerp(Mathf.Lerp(st.alpha, SolidCloth, OpaqueLoose), main ? 1f : 0.7f, hard);
                // Loose, it is one band of cloth near the neck (the concept); the tongues of smoke come out
                // further back (the key art), and all of them as it hardens into a weapon.
                alpha *= Mathf.Lerp(LooseLayerAlpha(s, f), 1f, hard);
                if (branch) alpha *= Mathf.SmoothStep(0f, 1f, u * 0.22f / grow * 5f) * Mathf.Lerp(1f, 0.12f, coiled);
                if (!main) alpha = Mathf.Lerp(Mathf.Min(1f, alpha * 1.2f), alpha, hard); // fuller tongues (the sheet)
                if (!main) alpha *= Mathf.Lerp(1f, TurnLayerAlpha, turnSlim * loose);    // (and fade into it)

                // a tongue of flame ripples on its own, out of step with the band
                // (on the spine a gentle sway of its own, the same all along: held in by the band's bends there, it
                // rippled freely between them and stood still round them - a hump in the wash at each bend of the S,
                // one of the user's "strange breaks")
                if (branch)
                {
                    float sway = FlameRipple(f, time + st.phase * 0.4f) * TongueRipple * loose;
                    c += nrm * Mathf.Lerp(WithinBend(sway, Mathf.Lerp(bendPeak[i0], bendPeak[i0 + 1], fr)), sway * SpineTongueSway, spineWeight);
                }
                // (on the spine the ink lies flat, as the concept's: turning edge-on and over, the band pinched to a
                // waist with a step in its edge - one of the user's "strange breaks")
                float twist = Mathf.Lerp(twistAt[i0], twistAt[i0 + 1], fr) * (1f - spineWeight) + strandTwist * loose;
                // set into a weapon the cloth is solid: a ridged blade, a round shaft, lash and limbs (the light runs
                // round them)
                float cup = CupDepth * loose + WeaponCup(form, f, main) * hard;
                c = AboveFloor(sim, c, sw, FloorHold(form, loose) * keepOut);
                if (loose > 0.01f) c = Vector3.Lerp(c, sim.OutOfObstacles(c, sw * 0.5f), loose * keepOut);   // no tongue cut off by a wall or ceiling
                // (the dark under-layer lies behind the band's face, turning with it: kept behind it in world depth,
                // the band's edges swung through it as it twisted and a dark and light 'centipede' showed)
                WriteVertex(baseV + i * 2, baseF + i, c, nrm, sw, alpha, st, hard, vit, front, twist, cup, s == 0 ? UnderLayerDepth * loose : 0f);
                // (the strand's direction at its end, for the whorl that carries it on: from its last two steps, so
                // it is the direction the strand ends in, not the one it had a step before)
                if (i > 0)
                {
                    Vector3 stepNow = c - lastC;
                    lastTan = lastStep.sqrMagnitude > 1e-10f && stepNow.sqrMagnitude > 1e-10f
                        ? (stepNow.normalized * 1.5f - lastStep.normalized * 0.5f) : stepNow;
                    lastStep = stepNow;
                }
                lastC = c; lastW = sw; lastA = alpha; lastHard = hard; lastFront = front; lastTwist = twist; lastCup = cup;
            }

            if (step > 1) FillBetween(baseV, baseF);
            // 2) End curl: loose cloth winds into a spiral; on a weapon the end becomes a flame tongue
            // that licks upwards and back off the blade.
            float looseEnd = 1f - lastHard;
            float breathe = 1f + 0.18f * Mathf.Sin(time * (0.5f + 0.4f * st.seed) + st.phase);
            float flicker = 1f + 0.25f * Mathf.Sin(time * (3.1f + 2f * st.seed) + st.phase * 2f);
            // Signed turns, blended so the change is smooth: loose, the ends roll down and under into the key
            // art's spirals (LooseCurl: against the weapon tongues' sense, and tighter); as a weapon a short
            // tongue flicks off.
            // (a weapon's tongues curl into small whorls of the key art too - only the strands peeling off the
            // blade: its core, edge and point keep their crisp shape, WeaponTongueTurns)
            // (the tongues trail back along the blade and their ends hook upwards - always up: curling down they
            // closed into little hoops on the blade)
            float turns = Mathf.Lerp((main ? st.curlSign * 0.2f : -WeaponTongueTurns) * flicker, LooseCurl(st) * breathe * unroll, looseEnd);
            // A pointed weapon ends in its point: the core gets no flame tongue curling off the tip.
            // (nor do the braided layers: a weapon's flames are VeilWeaponInk's, drawn as the scarf's strokes - their
            // own tongues stood off a blade as pale shards and wound into a blob in the whip's spiral; the shield's
            // ring keeps its licking tongues)
            float tongue = (main && (Pointed(veil.ShapeForm) || veil.ShapeForm == VeilForm.Whip)) || (!main && !shield) ? 0f : FlameTongueLength(main) * (1f - coiled);   // (the whip's too: its spiral winds into a hairline, not a blob)
            // (unrolled in a fall the whorl is a straight stroke: at its full length it stood out as a broad flat
            // wedge with hard edges, CurlLengthInTilt)
            float length = Mathf.Lerp(tongue * flicker, st.curlLength * curlScale * (1f - 0.6f * walled) * CurlLengthInTilt(sim.TrailTilt), looseEnd) * Mathf.Lerp(0.5f, 1f, reach);
            // On the spine a broad wash ends in a short tapering point, as the concept's do: only the band and the
            // thin strokes wind into whorls (a broad wash wound up and back over itself stood up as a hooked flag).
            if (branch && st.width >= 0.3f) length *= Mathf.Lerp(1f, WashTipLength, spineWeight * looseEnd);
            lastTan.z = 0f;
            Vector3 dir = lastTan.sqrMagnitude > 1e-10f ? lastTan.normalized : Vector3.down;
            // Flames rise: a weapon's tongues bend up and back, away from the direction of the blow.
            // (the strands peeling off a weapon trail back along it, as the concept's fibres stream off a blade: bent
            // up off it they stood along its back like the teeth of a comb)
            Vector3 flameDir = main ? (dir * 0.35f + up * 0.9f + back * 0.35f).normalized : (dir * 0.15f + up * WeaponTongueRise + back).normalized;
            dir = Vector3.Slerp(dir, flameDir, lastHard).normalized;
            float heading = Mathf.Atan2(dir.y, dir.x);
            if (!curlsStarted) { curlHeading[s] = heading; curlTurnsNow[s] = turns; }
            curlHeading[s] = EaseAngle(curlHeading[s], heading, CurlEase, dt);
            // (never far behind the strand's own end: easing alone, the whorl kept its old heading for a quarter of
            // a second after the scarf swung over, and stood off its end at a sharp angle - a hook)
            curlHeading[s] = heading + Mathf.Clamp(Mathf.DeltaAngle(heading * Mathf.Rad2Deg, curlHeading[s] * Mathf.Rad2Deg), -MaxCurlLag, MaxCurlLag) * Mathf.Deg2Rad;
            curlTurnsNow[s] = Mathf.Lerp(curlTurnsNow[s], turns, 1f - Mathf.Exp(-CurlEase * dt));
            // (a weapon's tongue follows its blade at once: the ease is for loose cloth)
            heading = Mathf.LerpAngle(curlHeading[s] * Mathf.Rad2Deg, heading * Mathf.Rad2Deg, lastHard) * Mathf.Deg2Rad;
            curlHeading[s] = heading;
            turns = Mathf.Lerp(curlTurnsNow[s], turns, lastHard);
            BuildCurl(lastC, heading, Mathf.Lerp(turnFacing, facing, lastHard), length, turns, curlPoints, curl);
            for (int k = 1; k <= curlPoints; k++)
            {
                float u = (float)k / curlPoints;
                Vector3 d = curl[Mathf.Min(k + 1, curlPoints)] - curl[k - 1];
                d.z = 0f;
                Vector3 nrm = d.sqrMagnitude > 1e-10f ? new Vector3(-d.y, d.x, 0f).normalized : Vector3.up;
                // Loose, a curl of smoke: it narrows to a thin line within its first third and winds on as that line
                // into an open whorl, fading (the key art; a broad stroke wound into a whorl made a ball of wool).
                float sw = lastW * Mathf.Lerp(1f, Mathf.Lerp(TipWidth, 0.03f, lastHard), Mathf.Pow(u, Mathf.Lerp(SmokeTaper, 0.6f, lastHard)));
                float alpha = lastA * Mathf.Lerp(1f, Mathf.Lerp(TipAlpha, 0.55f, lastHard), u);
                curl[k] = AboveFloor(sim, curl[k], sw, FloorHold(form, looseEnd) * keepOut);
                if (looseEnd > 0.01f) curl[k] = Vector3.Lerp(curl[k], sim.OutOfObstacles(curl[k], sw * 0.5f), looseEnd * keepOut);
                WriteVertex(baseV + (samples - 1 + k) * 2, baseF + samples - 1 + k, curl[k], nrm, sw, alpha, st, lastHard, vit, lastFront, lastTwist, lastCup * (1f - u), s == 0 ? UnderLayerDepth * looseEnd : 0f);
            }
            ClampFolds(vertices, uv2, baseV, perStrand);
            // No strand may break sharply (the user: "no strand may break sharply, it must always stay smooth"):
            // whatever offsets, limits and physics laid its body, its line, the angle of its width and its width
            // are evened out (its ends stay where they are: rooted at the neck, carried on by its whorl).
            SmoothLine(vertices, uv2, baseV, samples);

            // 3) The middle row: the cloth bows out between its edges, and its normals follow the bow.
            int baseC = centreBase + baseF;
            for (int i = 0; i < perStrand; i++)
            {
                int v = baseV + i * 2, cv = baseC + i;
                CupSection(vertices[v], vertices[v + 1], faceAt[baseF + i], cupAt[baseF + i], out vertices[cv], out normals[v], out normals[v + 1]);
                normals[cv] = faceAt[baseF + i];
                colors[cv] = colors[v];
                uv2[cv] = uv2[v];
            }
        }

        /// <summary>
        /// How much of the neck → hand band is hidden (0..1) at veil fraction <paramref name="t"/>: nothing on loose
        /// cloth, all of it once that part has set into the weapon form; the weapon itself (past the hand) stays.
        /// </summary>
        /// <summary>How far the neck band may melt away given the weapon's morph (0..1): not before it is mostly formed.</summary>
        public static float NeckBandShaped(float morph) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.9f, morph));

        public static float NeckBandFade(float t, float handFraction, float hard)
        {
            float beforeHand = Mathf.SmoothStep(0f, 1f, (handFraction - t) / 0.05f);
            return beforeHand * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, hard));
        }

        /// <summary>How firmly the cloth may be folded back off the chest <paramref name="since"/> s after a somersault's
        /// whirl let go: not at first (it swings back by itself instead of being crumpled), fully after ~0.9 s.</summary>
        public static float SettleAfterSwirl(float since) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.9f, since));


        /// <summary>Sideways offset of a strand braided around a weapon: a travelling helix, zero for loose cloth.</summary>
        /// <summary>The braid's depth (m) off the weapon: the other half of the helix of <see cref="WeaponBraid"/> - behind
        /// the blade (positive) as it comes back across it, in front of it on the way out.</summary>
        public static float WeaponBraidDepth(float f, float time, float phase, float width, float hard)
            => Mathf.Cos(f * 16f - time * 3.2f + phase) * width * 0.24f * hard;

        /// <summary>
        /// The weapon's cross-section, in half widths of bow (<see cref="CupSection"/>): a sword's blade is ridged down
        /// its middle and its grip is round, a spear has a round shaft and a ridged leaf-head, a whip's lash, a bow's
        /// limbs and the braided strands are round cords, the shield's ring a thick band.
        /// </summary>
        public static float WeaponCup(VeilForm form, float t, bool core)
        {
            if (!core) return RoundCup;
            switch (form)
            {
                case VeilForm.Sword:
                    VeilFormLibrary.SwordHilt(out _, out _, out float guard);
                    return t < guard ? RoundCup : BladeRidge;
                case VeilForm.Spear: return t < 0.86f ? RoundCup : BladeRidge;
                case VeilForm.Whip:
                case VeilForm.Bow: return RoundCup;
                case VeilForm.Shield: return 0.6f;
                default: return 0f;
            }
        }

        /// <summary>A round cord (shaft, lash, limb) and a blade's ridge, in half widths of bow.</summary>
        public const float RoundCup = 0.9f, BladeRidge = 0.5f;

        /// <summary>How far the shield's ring is tilted round the hero: depth (m) per metre across the picture.</summary>
        public const float ShieldTilt = 0.45f;

        /// <summary>Depth (m) of a point of the shield's ring <paramref name="across"/> m in front of (+, the way the hero
        /// faces) or behind its centre: the front half towards the camera, the rear half away, once it has set.</summary>
        public static float ShieldRingDepth(float across, float facing, float set) => -across * facing * ShieldTilt * set;

        public static float WeaponBraid(float f, float time, float phase, float width, float hard)
            => Mathf.Sin(f * 16f - time * 3.2f + phase) * width * 0.24f * hard;

        /// <summary>How much faster the braid twists along a rope pulled out to <paramref name="arcLength"/> (m) from
        /// a scarf of <paramref name="restLength"/>: its turns keep their length in metres instead of being drawn out
        /// (never slower than on the weapon itself).</summary>
        public static float RopeBraidScale(float arcLength, float restLength)
            => restLength > 1e-3f ? Mathf.Max(1f, arcLength / restLength) : 1f;

        /// <summary>The rope, in the whip's width: a little fuller than the lash, so it reads as a cord of the scarf.</summary>
        public const float RopeWidth = 0.9f;
        /// <summary>The rope's braid twists twice as tight as a weapon's and its strands swell out further round it:
        /// thin as it is, the crimson and ink strands winding round each other show along its whole length.</summary>
        public const float RopeBraidTwist = 2f, RopeBraidSwell = 1.8f;

        /// <summary>Where along the veil a strand ends once it is a weapon: spread along the blade, so flame
        /// tongues peel off all along it rather than only at the tip.</summary>
        public static float WeaponStrandEnd(Strand st, float handFraction)
            => Mathf.Lerp(Mathf.Min(handFraction + 0.12f, 0.95f), 0.99f, 0.6f + 0.4f * Mathf.Repeat(st.seed * 1.7f + st.phase * 0.13f, 1f));
        // (the strands run on to the blade's last stretch: ending all along it, from the hilt on, they stood out of it
        // in pale shards - the concept's flames off a weapon are VeilWeaponInk's strokes)

        /// <summary>
        /// 0..1 how far a tongue of flame licks out of the shield's ring at veil fraction <paramref name="f"/>:
        /// sharp, irregular spikes that run along the ring and flicker (each strand its own set).
        /// </summary>
        public static float ShieldFlameLick(float f, float time, float phase, float seed)
        {
            // broad, rounded tongues (a brush stroke licking out), not needle spikes
            float s = Mathf.Sin(f * 2f * Mathf.PI * 6f + phase * 2.3f - time * 8f);
            float spike = Mathf.Pow(Mathf.Max(0f, s), 2f);
            float gust = 0.55f + 0.45f * Mathf.Sin(f * 31f - time * 6.5f + seed * 17f);
            return Mathf.Clamp01(spike * gust * 1.2f);
        }

        /// <summary>
        /// How far (m) the shield's tongues of flame lick out from its ring: at 0.3 m the strands' tongues stood out in a
        /// ring of angular spikes, not a burning band of the scarf's cloth.
        /// </summary>
        public const float ShieldLickReach = 0.15f;
        /// <summary>How much of the flame licks the shield's rim keeps in ink, and how fully the weapons are ink.</summary>
        public const float ShieldInkLick = 0.2f, InkLook = 1f;

        /// <summary>Flickering thickness of the burning ring (about 0.65..1.3).</summary>
        public static float ShieldFlicker(float f, float time, float phase)
            => 0.98f + 0.2f * Mathf.Sin(f * 23f - time * 11f + phase) + 0.13f * Mathf.Sin(f * 11f + time * 6f + phase * 1.7f);

        /// <summary>How firmly a stroke of this form is kept on the floor: a whip always (it is no stiff blade), else as loose as it is.</summary>
        public static float FloorHold(VeilForm form, float loose) => form == VeilForm.Whip ? 1f : loose;

        /// <summary>
        /// Loose cloth drawn into the floor (a curl rolling down, the band's width round a node lying low) is laid on
        /// it instead: the point is lifted to half its stroke's width over the floor under it. A weapon is left alone.
        /// A point that went into the block through its side (the scarf round the corner of a ledge he dropped off)
        /// is not lifted onto the top: it is nearer the side, and lifted, pieces of the band snapped up to 0.6 m
        /// onto the ledge and lay there cut flat.
        /// </summary>
        public static Vector3 AboveFloor(VeilSimulation sim, Vector3 p, float width, float loose)
        {
            if (loose <= 0.01f) return p;
            float floor = sim.FloorUnder(p.x, p.y);
            if (float.IsNegativeInfinity(floor)) return p;
            if (p.y < floor)
            {
                Vector3 shortest = sim.OutOfObstacles(p, 0f);
                if (Mathf.Abs(shortest.x - p.x) > Mathf.Abs(shortest.y - p.y)) return p;
            }
            float lowest = floor + 0.5f * width + VeilSimulation.WallSkin * 0.5f;
            if (p.y < lowest) p.y = Mathf.Lerp(p.y, lowest, loose);
            return p;
        }

        /// <summary>Weapons that end in a point (no flame curl at the tip).</summary>
        public static bool Pointed(VeilForm form) => form == VeilForm.Sword || form == VeilForm.Spear;

        /// <summary>
        /// Width multiplier of the weapon part at veil fraction <paramref name="t"/> (1 = the weapon's width):
        /// a sword's blade narrows to a sharp point, a spear's slim shaft ends in a leaf-shaped head,
        /// a bow keeps its width; the others thin out towards a smouldering tip.
        /// </summary>
        public static float TipProfile(VeilForm form, float t)
        {
            switch (form)
            {
                case VeilForm.Bow:
                {
                    // (the concept's limbs are broad brush strokes at the grip, tapering to fine hooked tips - kept
                    // even, the bow read as a bent tube)
                    float g = VeilFormLibrary.GripFraction(VeilForm.Bow);
                    Vector2 s = VeilFormLibrary.BowStringRange;
                    float w;
                    if (t <= s.x) w = Mathf.InverseLerp(s.x, g, t);
                    else if (t >= s.y) w = Mathf.InverseLerp(s.y, 1f, t);
                    else return 1f;   // the string (BowStringWidth)
                    return Mathf.Lerp(BowTipWidth, BowGripWidth, BowLimbSwell(1f - w));
                }
                case VeilForm.Shield:
                    // A firm ring: full width almost to its end, rounded off only at the very tip.
                    return 1f - Mathf.SmoothStep(0f, 1f, (t - 0.96f) / 0.04f) * 0.6f;
                case VeilForm.Sword:
                {
                    // The hilt: a knob of a pommel, a slim grip through the fist, a broad crossguard; then the blade,
                    // whose last 16% sweeps into a point.
                    VeilFormLibrary.SwordHilt(out float pommel, out float fist, out float guard);
                    float span = Mathf.Max(1e-4f, guard - pommel);
                    if (t < guard + span * 0.35f)
                    {
                        float knob = SwordPommelWidth * Mathf.Exp(-Mathf.Pow((t - pommel) / (span * 0.12f), 2f));
                        float cross = SwordGuardWidth * Mathf.Exp(-Mathf.Pow((t - guard) / (span * 0.1f), 2f));
                        float grip = t < guard ? SwordGripWidth : Mathf.Lerp(SwordGripWidth, 1f, Mathf.SmoothStep(0f, 1f, (t - guard) / (span * 0.35f)));
                        return Mathf.Max(grip, Mathf.Max(knob, cross));
                    }
                    // (the concept's blade narrows all along from the guard and runs into a long fine point - kept
                    // full to its last sixth it read as a plank with a short tip)
                    float bladeFrom = guard + span * 0.35f;
                    float x = Mathf.Clamp01((t - bladeFrom) / Mathf.Max(1e-3f, 1f - bladeFrom));
                    if (x < SwordPointFrom) return 1f - SwordNarrows * x;
                    float atPoint = 1f - SwordNarrows * SwordPointFrom;
                    return atPoint * Mathf.Pow(1f - (x - SwordPointFrom) / (1f - SwordPointFrom), 0.85f);
                }
                case VeilForm.Whip:
                {
                    // The handle is a solid stock drawn on its own (VeilController.UpdateWhipHandle), not ink; the ink
                    // is the lash, leaving the stock's collar and tapering to the tip.
                    VeilFormLibrary.WhipHandleSpan(out _, out _, out float stockEnd);
                    if (t <= stockEnd) return WhipLashWidth;
                    float x = Mathf.Clamp01((t - stockEnd) / Mathf.Max(1e-3f, 1f - stockEnd));
                    // A braided whip: the thong tapers evenly from the stock's collar (WhipThongEnd), then the thin fall
                    // and the cracker wind in to a hairline (the user: "u držadla je tlustý a postupně ke špičce se
                    // ztenčuje"). (Until v0.211 it kept its breadth out to half its length and thinned only after; tapered
                    // to a thread all along, before v0.200, it was a thread before it reached its loop.)
                    if (x <= WhipThongEnd) return Mathf.Lerp(WhipLashWidth, WhipLashWidth * WhipThongTaper, x / WhipThongEnd);
                    return Mathf.Lerp(WhipLashWidth * WhipThongTaper, 0.04f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WhipThongEnd, 1f, x)));
                }
                case VeilForm.Spear:
                {
                    // The concept's spearhead (veil_forms_v1 panel 4): a long barbed arrowhead, its last 0.7 m - it
                    // flares at once into its barbs, tapers, flares again into a second pair and runs to the point.
                    float x = Mathf.Clamp01((t - SpearHeadFrom) / (1f - SpearHeadFrom));
                    if (x <= 0f) return 1f;
                    // (narrow, as the concept's: its barbs a hand's breadth across, its point a long needle - at 4.5
                    // shafts wide and running straight to the point it was a broad blunt wedge)
                    // (one head, as the concept's: its barbs swept back at its base, a small second pair just ahead
                    // of them, then one long taper to the point - the second pair halfway up read as two heads)
                    if (x < 0.05f) return Mathf.Lerp(1f, SpearHeadWidth, Mathf.SmoothStep(0f, 1f, x / 0.05f));
                    if (x < 0.15f) return SpearHeadWidth * (1f - 0.3f * (x - 0.05f) / 0.1f);
                    if (x < 0.19f) return Mathf.Lerp(SpearHeadWidth * 0.7f, SpearHeadWidth * 0.85f, Mathf.SmoothStep(0f, 1f, (x - 0.15f) / 0.04f));
                    return SpearHeadWidth * 0.85f * Mathf.Pow(1f - (x - 0.19f) / 0.81f, 1.1f);
                }
                default:
                    return 1f - Mathf.SmoothStep(0f, 1f, (t - 0.86f) / 0.14f) * 0.85f;
            }
        }

        /// <summary>The sword's hilt, in blade widths: the grip in the fist, the pommel's knob, the crossguard.</summary>
        public const float SwordGripWidth = 0.32f, SwordPommelWidth = 0.6f, SwordGuardWidth = 1.5f;
        /// <summary>How much the blade narrows from the guard to where its point begins, and where (of the blade) that is.</summary>
        public const float SwordNarrows = 0.5f, SwordPointFrom = 0.78f;

        /// <summary>How long (s) the bow has stood formed in his hand: an arrow on it is not taken off as he draws.</summary>
        float bowStood;

        /// <summary>How far the nocked arrow is shown this frame (0..1; 0 with no bow).</summary>
        public float ArrowShown => weaponInk != null ? weaponInk.ArrowShown : 0f;

        /// <summary>After how long (s) formed the bow counts as held, not still forming out of the cloth.</summary>
        public const float BowStoodFor = 0.2f;

        /// <summary>How far a new arrow is nocked (0..1) <paramref name="sinceShot"/> s after the last one was loosed.</summary>
        public static float ArrowNocked(float sinceShot) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ArrowRenockFrom, ArrowRenockFrom + 0.25f, sinceShot));
        public const float ArrowRenockFrom = 0.5f;

        /// <summary>The bow string's width, in the limbs' width: a fine line, as the concept's.</summary>
        public const float BowStringWidth = 0.1f;
        /// <summary>The bow's limbs, in its width: broad at the grip, fine at the tips.</summary>
        public const float BowGripWidth = 1.15f, BowTipWidth = 0.22f;

        /// <summary>A bow limb's width (0 tip .. 1 broadest) at <paramref name="fromGrip"/> (0 grip .. 1 tip): the concept's
        /// limbs are slim at the grip in the fist, swell to their broadest a third of the way out and taper to the hooked
        /// tips (broadest at the grip, the bow read as a D of tube).</summary>
        public static float BowLimbSwell(float fromGrip)
        {
            float x = Mathf.Clamp01(fromGrip);
            if (x < BowSwellAt) return Mathf.Lerp(BowWaist, 1f, Mathf.SmoothStep(0f, 1f, x / BowSwellAt));
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Pow((x - BowSwellAt) / (1f - BowSwellAt), 0.9f));
        }
        public const float BowSwellAt = 0.35f, BowWaist = 0.45f;

        /// <summary>The whip, in its width: the stock of the handle, the knob at its butt, the collar, the lash.</summary>
        public const float WhipLashWidth = 0.8f;

        /// <summary>Where along the lash (0 the collar, 1 the tip) the braided thong ends and the fall begins, and what
        /// share of its breadth at the collar it has tapered to there.</summary>
        public const float WhipThongEnd = 0.82f, WhipThongTaper = 0.35f;

        /// <summary>The spearhead's widest point, in shaft widths.</summary>
        public const float SpearHeadWidth = 4.2f;   // (the concept's head: 0.19 m across its barbs)
        /// <summary>Where along the spear (0 neck .. 1 point) its head begins.</summary>
        public const float SpearHeadFrom = 0.75f;   // (the concept's head: a quarter of the spear ahead of the fist)

        /// <summary>
        /// Where a strand ends (veil fraction) for weapon-ness 0..1. The core ribbon always runs the whole weapon to
        /// its tip, as does every strand of a bow; the other strands' flame tongues peel off along the part of the
        /// weapon in front of the hand (<paramref name="gripFraction"/>).
        /// </summary>
        public static float StrandEnd(Strand st, bool main, bool bow, float weaponness, float gripFraction)
            => Mathf.Lerp(LooseEnd(st), main || bow ? 1f : WeaponStrandEnd(st, gripFraction), weaponness);

        /// <summary>Where a layer of the loose scarf ends: every layer runs on into the whorls at the end (the sheet
        /// has curls only there - a layer ending mid-band curled up into a stray scrap on top of it).</summary>
        public static float LooseEnd(Strand st) => Mathf.Max(st.end, LooseLayersEnd);

        public const float LooseLayersEnd = 0.93f;

        /// <summary>Length (m) of the flame tongue at a weapon strand's end.</summary>
        public static float FlameTongueLength(bool main) => main ? 0.22f : 0.3f;

        /// <summary>How much a weapon's strand tongue rises as it trails back off the blade (against 1 back).</summary>
        public const float WeaponTongueRise = 0.25f;

        /// <summary>
        /// Turns a weapon's flame tongue winds through: a small whorl, as the loose scarf's ends in the key art (at 0.2
        /// they stood off the blade as straight little spikes). The blade's core is left alone: the weapon keeps its shape.
        /// </summary>
        public const float WeaponTongueTurns = 0.3f;

        /// <summary>
        /// A broad stroke must not fold over itself where its centre line bends tighter than its half width (a sharp
        /// turn into a curl drew a stray triangle): the half width is limited to 0.9 of the radius of the bend - on the
        /// loose cloth (hardness in <paramref name="data"/>.x below 0.5). The bend is measured over FoldReach samples
        /// either side, and the narrowing eases in over <see cref="FoldSpread"/> samples (measured point by point and narrowed
        /// there alone, a little kink in the line pinched the band into a V-shaped notch, a seam across it). Works on
        /// the strand's vertex pairs in place (left = v, right = v + 1).
        /// </summary>
        public static void ClampFolds(Vector3[] verts, Vector2[] data, int baseV, int count)
        {
            if (foldLimit == null || foldLimit.Length < count)
            {
                foldLimit = new float[count]; foldStep = new Vector3[count]; foldLen = new float[count]; foldTurn = new float[count];
            }
            for (int k = 0; k < count; k++) foldLimit[k] = float.MaxValue;
            // The line's steps and the turn between each two, once (v0.205.6): measured afresh for every sample over the
            // reach either side, each turn's atan2 was taken eight times - a quarter of the scarf's drawing. The sums
            // below add the same values in the same order, so the limits are the same to the bit (VeilFoldTests).
            for (int j = 0; j < count - 1; j++)
            {
                int ja = baseV + j * 2, jb = ja + 2;
                Vector3 step = (verts[jb] + verts[jb + 1] - verts[ja] - verts[ja + 1]) * 0.5f;
                step.z = 0f;
                foldStep[j] = step;
                foldLen[j] = step.magnitude;
            }
            for (int j = 1; j < count - 1; j++)
            {
                Vector3 a = foldStep[j - 1], b = foldStep[j];
                foldTurn[j] = Mathf.Atan2(a.x * b.y - a.y * b.x, a.x * b.x + a.y * b.y);
            }
            for (int k = 1; k < count - 1; k++)
            {
                int v = baseV + k * 2;
                if (data != null && data[v].x > 0.5f) continue; // a weapon keeps its own shape
                // (measured over FoldReach samples either side: over two, a little kink of one sample in a broad wash
                // read as a tight bend and pinched it there into a notch - one of the user's "strange breaks")
                // (its turn summed sample by sample, signed: a kink turns there and back and cancels out, while a curl
                // turning past a half circle within the reach still counts in full)
                int reach = Mathf.Max(1, Mathf.Min(FoldReach, Mathf.Min(k, count - 1 - k)));
                // (each turn taken over the half steps either side of its sample: the line's length round its bends)
                float turn = 0f, arc = 0f, prevLen = 0f;
                int prevJ = -1;
                for (int j = k - reach; j < k + reach; j++)
                {
                    float len = foldLen[j];
                    if (len < 1e-6f) continue;
                    if (prevJ >= 0)
                    {
                        // (the turn from the step before; past a step of no length, from the last one that had one)
                        if (prevJ == j - 1) turn += foldTurn[j];
                        else
                        {
                            Vector3 prev = foldStep[prevJ], step = foldStep[j];
                            turn += Mathf.Atan2(prev.x * step.y - prev.y * step.x, prev.x * step.x + prev.y * step.y);
                        }
                        arc += 0.5f * (prevLen + len);
                    }
                    prevJ = j;
                    prevLen = len;
                }
                turn = Mathf.Abs(turn);
                if (turn < 1e-3f || arc < 1e-5f) continue;
                // (arc / turn is the bend's radius: the half width folds over only beyond it - at half of it, a broad
                // wash was pinched at every gentle bend of the S)
                foldLimit[k] = 0.9f * arc / turn;
            }
            // (the two ends have no bend of their own to measure: they go by the one next to them, or the band narrowed
            // round a curl at its tip opened out to full width in its last sample - a flag on the end of it)
            if (count > 2) { foldLimit[0] = foldLimit[1]; foldLimit[count - 1] = foldLimit[count - 2]; }
            for (int k = 0; k < count; k++)
            {
                int v = baseV + k * 2;
                if (data != null && data[v].x > 0.5f) continue;
                float limit = float.MaxValue;
                for (int j = Mathf.Max(0, k - FoldSpread); j <= Mathf.Min(count - 1, k + FoldSpread); j++)
                    limit = Mathf.Min(limit, foldLimit[j] * (1f + FoldEase * Mathf.Abs(k - j)));
                Vector3 half = (verts[v] - verts[v + 1]) * 0.5f;
                float hl = half.magnitude;
                if (hl <= limit) continue;
                Vector3 c1 = (verts[v] + verts[v + 1]) * 0.5f;
                half *= limit / hl;
                verts[v] = c1 + half;
                verts[v + 1] = c1 - half;
            }
        }

        // (each thread its own: the strands are drawn side by side, DrawStrands)
        [System.ThreadStatic] static float[] foldLimit, foldLen, foldTurn;
        [System.ThreadStatic] static Vector3[] foldStep;

        /// <summary>
        /// Smooths a strand's line (the middles of its vertex pairs <paramref name="baseV"/> .. + 2 * <paramref name="count"/>,
        /// each pair keeping its own width and slant) so it can never bend sharply: <see cref="SmoothPasses"/> passes of
        /// Taubin smoothing (a step to the neighbours' middle, then a slightly larger one back), which irons out kinks
        /// and notches of a sample or a few while keeping the strand's broad curves - the S, its swell - and its length.
        /// Only the loose cloth (hardness in <paramref name="data"/>.x): a weapon keeps its shape. Its two ends stay put
        /// (rooted at the neck, carried on by its whorl).
        /// </summary>
        public static void SmoothLine(Vector3[] verts, Vector2[] data, int baseV, int count)
        {
            if (count < 3) return;
            if (smoothMid == null || smoothMid.Length < count)
            {
                smoothMid = new Vector3[count]; smoothTmp = new Vector3[count];
                smoothAng = new float[count]; smoothLoose = new float[count]; smoothRadius = new float[count];
                smoothLen = new float[count]; smoothSharp = new bool[count];
            }
            // the line (middles) and the angle its width lies at in the picture, unwound so it never jumps a full turn
            float lastAng = 0f;
            for (int k = 0; k < count; k++)
            {
                int v = baseV + k * 2;
                smoothMid[k] = (verts[v] + verts[v + 1]) * 0.5f;
                smoothLoose[k] = data != null ? 1f - Mathf.Clamp01(data[v].x) : 1f;
                Vector3 h = verts[v] - smoothMid[k];
                float ang = h.x * h.x + h.y * h.y > 1e-12f ? Mathf.Atan2(h.y, h.x) : lastAng;
                if (k > 0) ang = lastAng + Mathf.DeltaAngle(lastAng * Mathf.Rad2Deg, ang * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                smoothAng[k] = lastAng = ang;
                smoothLen[k] = Mathf.Sqrt(h.x * h.x + h.y * h.y);
            }
            // (in place, carrying each sample's old value on to the next; plain floats - vector arithmetic cost the
            // editor milliseconds a frame)
            for (int pass = 0; pass < SmoothPasses * 2; pass++)
            {
                float factor = pass % 2 == 0 ? SmoothShrink : SmoothInflate;
                Vector3 m0 = smoothMid[0];
                float px = m0.x, py = m0.y, pz = m0.z, pa = smoothAng[0], pl = smoothLen[0];
                for (int k = 1; k < count - 1; k++)
                {
                    Vector3 m = smoothMid[k], n = smoothMid[k + 1];
                    float w = factor * smoothLoose[k], wa = SmoothShrink * smoothLoose[k];
                    float a = smoothAng[k], l = smoothLen[k];
                    smoothMid[k] = new Vector3(m.x + ((px + n.x) * 0.5f - m.x) * w, m.y + ((py + n.y) * 0.5f - m.y) * w, m.z + ((pz + n.z) * 0.5f - m.z) * w);
                    // (the angle of its width only ever towards its neighbours: it has no shape of its own to keep)
                    smoothAng[k] = a + ((pa + smoothAng[k + 1]) * 0.5f - a) * wa;
                    float nl = l + ((pl + smoothLen[k + 1]) * 0.5f - l) * w;
                    smoothLen[k] = nl > 0f ? nl : 0f;
                    px = m.x; py = m.y; pz = m.z; pa = a; pl = l;
                }
            }
            // (and its width never changes faster than WidthSlope of its length - only ever narrowed to keep to it, so
            // nothing narrowed against a fold opens out again: narrowed or widened within a sample, its edge broke)
            for (int pass = 0; pass < 2; pass++)
                for (int n = 1; n < count - 1; n++)
                {
                    int k = pass == 0 ? n : count - 1 - n, j = pass == 0 ? k - 1 : k + 1;
                    float room = WidthSlope * Vector3.Distance(smoothMid[k], smoothMid[j]);
                    smoothLen[k] = Mathf.Lerp(smoothLen[k], Mathf.Min(smoothLen[k], smoothLen[j] + room), smoothLoose[k]);
                }
            for (int k = 1; k < count - 1; k++)
                smoothRadius[k] = Mathf.Max(MinBendRadius, FoldFree * smoothLen[k]);
            // ... and no bend tighter than MinBendRadius (or the strand's half width): where the line still turns sharper (the cloth's physics folds
            // it into an elbow in a fall or a landing), the corner is eased into its neighbours until it is an arc
            // (checked without trigonometry, and only where a corner was found and round it: done for every sample on
            // every pass it cost a frame's worth of time)
            int lo = 1, hi = count - 2;
            for (int it = 0; it < BendPasses && lo <= hi; it++)
            {
                int newLo = int.MaxValue, newHi = -1;
                for (int k = lo; k <= hi; k++)
                {
                    smoothSharp[k] = false;
                    if (smoothLoose[k] <= 0f) continue;
                    Vector3 p0 = smoothMid[k - 1], p1 = smoothMid[k], p2 = smoothMid[k + 1];
                    float ax = p1.x - p0.x, ay = p1.y - p0.y, bx = p2.x - p1.x, by = p2.y - p1.y;
                    float la = Mathf.Sqrt(ax * ax + ay * ay), lb = Mathf.Sqrt(bx * bx + by * by);
                    if (la < 1e-5f || lb < 1e-5f) continue;
                    // the most it may turn here (rad): its length round the sample over the radius it must keep
                    float most = 0.5f * (la + lb) / smoothRadius[k];
                    if (most >= 1.2f) continue;
                    float cross = Mathf.Abs(ax * by - ay * bx), dot = ax * bx + ay * by;
                    if (dot > 0f && cross <= dot * (most + most * most * most / 3f)) continue;   // tan(turn) <= tan(most)
                    smoothSharp[k] = true;
                    if (k < newLo) newLo = k;
                    if (k > newHi) newHi = k;
                }
                if (newHi < 0) break;
                for (int k = newLo; k <= newHi; k++)
                    if (smoothSharp[k]) smoothTmp[k] = Vector3.Lerp(smoothMid[k], (smoothMid[k - 1] + smoothMid[k + 1]) * 0.5f, 0.6f * smoothLoose[k]);
                for (int k = newLo; k <= newHi; k++)
                    if (smoothSharp[k]) smoothMid[k] = smoothTmp[k];
                // (easing a corner moves the turn to its neighbours: look there next)
                lo = Mathf.Max(1, newLo - 1);
                hi = Mathf.Min(count - 2, newHi + 1);
            }
            // (each pair keeps its width and its slant in depth; only its line and the angle of its width are evened out:
            // turning a fifth of a circle within one sample behind the collar, the band's edges crossed over)
            for (int k = 1; k < count - 1; k++)
            {
                int v = baseV + k * 2;
                Vector3 mid = (verts[v] + verts[v + 1]) * 0.5f, h = verts[v] - mid;
                float len = smoothLen[k];
                var hNew = new Vector3(Mathf.Cos(smoothAng[k]) * len, Mathf.Sin(smoothAng[k]) * len, h.z);
                verts[v] = smoothMid[k] + hNew;
                verts[v + 1] = smoothMid[k] - hNew;
            }
        }

        // (each thread its own: the strands are drawn side by side, DrawStrands)
        [System.ThreadStatic] static Vector3[] smoothMid, smoothTmp;
        [System.ThreadStatic] static float[] smoothAng, smoothLoose, smoothRadius, smoothLen;
        [System.ThreadStatic] static bool[] smoothSharp;
        /// <summary>Taubin passes over a strand's line and their two steps (towards the neighbours, then back).</summary>
        public const int SmoothPasses = 4;
        public const float SmoothShrink = 0.5f, SmoothInflate = -0.53f;
        /// <summary>The tightest bend (m) a strand's body may make, and the passes allowed to ease sharper ones out.</summary>
        public const float MinBendRadius = 0.15f;
        public const int BendPasses = 24;
        /// <summary>How much more than its half width a strand's bend's radius must be.</summary>
        public const float FoldFree = 1.05f;
        /// <summary>How fast a strand's half width may change along it (m per m).</summary>
        public const float WidthSlope = 0.35f;

        /// <summary>
        /// The sharpest break in a strand (m): how far a point of its middle line or of either edge lies off the smooth
        /// curve through the two points either side of it (the cubic through them) - none on any smooth curve however
        /// tight (the whorl), the size of the corner at a kink, a notch, a spike or a fold. Measured in the picture's
        /// plane on the vertex pairs <paramref name="baseV"/> .. + 2 * <paramref name="count"/>, loose cloth only and only
        /// where it is drawn (<paramref name="colors"/> alpha; the wrap round the neck isn't). <paramref name="at"/> is the
        /// sample of the sharpest break.
        /// </summary>
        public static float SharpestKink(Vector3[] verts, Vector2[] data, Color[] colors, int baseV, int count, out int at)
        {
            at = -1;
            float worst = 0f;
            for (int k = 2; k + 2 < count; k++)
            {
                bool drawn = true;
                for (int j = k - 2; j <= k + 2 && drawn; j++)
                {
                    int v = baseV + j * 2;
                    drawn = (data == null || data[v].x < 0.5f) && (colors == null || colors[v].a > KinkVisible);
                }
                if (!drawn) continue;
                for (int line = 0; line < 3; line++)
                {
                    Vector3 P(int j)
                    {
                        int v = baseV + j * 2;
                        return line == 0 ? verts[v] : line == 1 ? verts[v + 1] : (verts[v] + verts[v + 1]) * 0.5f;
                    }
                    Vector3 off = P(k) - (-P(k - 2) + 4f * P(k - 1) + 4f * P(k + 1) - P(k + 2)) / 6f;
                    off.z = 0f;
                    float kink = off.magnitude;
                    if (kink > worst) { worst = kink; at = k; }
                }
            }
            return worst;
        }

        /// <summary>The alpha below which a strand isn't drawn (for <see cref="SharpestKink"/>).</summary>
        public const float KinkVisible = 0.05f;

        /// <summary>The sharpest bend (<see cref="SharpestKink"/>) of any strand's body as last drawn.</summary>
        public float SharpestBodyKink() => SharpestBodyKink(out _, out _);
        /// <summary>How much of the loose scarf is laid on the spine (VeilSpine) this frame, not by the cloth's physics.</summary>
        public float SpineWeight => spineWeight;

        /// <summary>... and which strand, at which sample of its body.</summary>
        public float SharpestBodyKink(out int strand, out int sample)
        {
            strand = sample = -1;
            if (vertices == null) return 0f;
            float worst = 0f;
            for (int s = 0; s < Strands.Length; s++)
            {
                float k = SharpestKink(vertices, uv2, colors, s * perStrand * 2, samples, out int at);
                if (k > worst) { worst = k; strand = s; sample = at; }
            }
            return worst;
        }

        /// <summary>Samples either side a narrowing at a tight bend eases over, and how much wider it may be per sample away.</summary>
        public const int FoldSpread = 4, FoldReach = 4;
        public const float FoldEase = 0.3f;

        /// <summary>
        /// The painter's order of the cloth's pieces: each piece (<paramref name="firstV"/>, <paramref name="countV"/> of
        /// its middle row in <paramref name="verts"/>) is as far from the viewer as its middle along the view (a later
        /// strand a little nearer, LayerBias); <paramref name="order"/> comes out farthest first. Sorted in place by
        /// insertion: from one frame to the next it is nearly sorted already.
        /// </summary>
        const UnityEngine.Rendering.MeshUpdateFlags Upload = UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices
            | UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontResetBoneBounds;

        /// <summary>The box round <paramref name="v"/>, as <see cref="Mesh.RecalculateBounds()"/> makes it.</summary>
        public static Bounds BoundsOf(Vector3[] v)
        {
            if (v.Length == 0) return default;
            Vector3 min = v[0], max = v[0];
            for (int i = 1; i < v.Length; i++)
            {
                Vector3 p = v[i];
                if (p.x < min.x) min.x = p.x; else if (p.x > max.x) max.x = p.x;
                if (p.y < min.y) min.y = p.y; else if (p.y > max.y) max.y = p.y;
                if (p.z < min.z) min.z = p.z; else if (p.z > max.z) max.z = p.z;
            }
            var b = new Bounds();
            b.SetMinMax(min, max);
            return b;
        }

        public static void PaintOrder(Vector3[] verts, int[] firstV, int[] countV, float[] key, int[] order, Vector3 eye, Vector3 forward, int chunksPerStrand, bool wholeStrands = false)
        {
            for (int ch = 0; ch < key.Length; ch++)
            {
                float sum = 0f;
                int a = firstV[ch], n = countV[ch];
                for (int v = a; v < a + n; v++)
                {
                    var d = verts[v];
                    sum += (d.x - eye.x) * forward.x + (d.y - eye.y) * forward.y + (d.z - eye.z) * forward.z;
                }
                key[ch] = sum / Mathf.Max(1, n) - LayerBias * (ch / Mathf.Max(1, chunksPerStrand));
            }
            // The ink wash on the spine is painted strand by strand, each whole at its mean depth: ordered piece by
            // piece, where two translucent washes crossed one piece lay over the other wash and the next under it, and
            // the change showed as a straight cut across the ink (the user: "those strange breaks").
            if (wholeStrands && chunksPerStrand > 1)
                for (int s0 = 0; s0 + chunksPerStrand <= key.Length; s0 += chunksPerStrand)
                {
                    float mean = 0f;
                    for (int ch = s0; ch < s0 + chunksPerStrand; ch++) mean += key[ch];
                    mean /= chunksPerStrand;
                    // ... and light ink first, the deep ink over it, as ink is painted: a light translucent wash laid
                    // over the dark band paled it, and its edge showed as a straight pale stripe across the ink
                    int strand = s0 / chunksPerStrand;
                    if (strand < Strands.Length) mean += InkLightness(Strands[strand]) * InkOrderWeight;
                    for (int ch = s0; ch < s0 + chunksPerStrand; ch++) key[ch] = mean - (ch - s0) * 1e-5f;
                }
            for (int i = 1; i < order.Length; i++)
            {
                int o = order[i];
                float k = key[o];
                int j = i - 1;
                while (j >= 0 && key[order[j]] < k) { order[j + 1] = order[j]; j--; }
                order[j + 1] = o;
            }
        }

        /// <summary>
        /// How light a strand's ink is, for the order it is painted in on the spine (lightest first): the pale washes
        /// drawn only to veil the sheaf, then the broad layers by their tint, the hairline strokes last (thin dark lines
        /// over everything, as the concept draws them).
        /// </summary>
        public static float InkLightness(Strand st) =>
            st.drawnOnly ? 3f : st.width < 0.2f ? -1f : (st.tint.r + st.tint.g + st.tint.b) / 3f;

        /// <summary>How much more the ink's lightness counts in the spine's painted order than depth (m per unit).</summary>
        public const float InkOrderWeight = 10f;

        /// <summary>Whether sample <paramref name="i"/> is left out when every <paramref name="step"/>-th is drawn (the
        /// last one never is).</summary>
        public static bool Skipped(int i, int step, int count) => step > 1 && i % step != 0 && i != count - 1;

        /// <summary>Lays the samples left out of a tongue's body (every other one) half way between their neighbours.</summary>
        void FillBetween(int baseV, int baseF)
        {
            for (int i = 1; i < samples - 1; i += 2)
            {
                int v = baseV + i * 2, f = baseF + i;
                vertices[v] = (vertices[v - 2] + vertices[v + 2]) * 0.5f;
                vertices[v + 1] = (vertices[v - 1] + vertices[v + 3]) * 0.5f;
                var face = faceAt[f - 1] + faceAt[f + 1];
                float fl = face.magnitude;
                faceAt[f] = fl > 1e-6f ? face / fl : faceAt[f - 1];
                cupAt[f] = (cupAt[f - 1] + cupAt[f + 1]) * 0.5f;
                var col = (colors[v - 2] + colors[v + 2]) * 0.5f;
                colors[v] = colors[v + 1] = col;
                uv2[v] = uv2[v + 1] = (uv2[v - 2] + uv2[v + 2]) * 0.5f;
            }
        }

        /// <summary>
        /// The ripple (m, across the cloth) running back along the loose scarf at fraction <paramref name="t"/>: a wave of
        /// about 2.2 m that travels from the neck to the tail, nothing at the neck, its full height towards the end -
        /// the cloth licks like a flame.
        /// </summary>
        public static float FlameRipple(float t, float time)
            => RippleHeight * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.85f, t)) * Mathf.Sin(2f * Mathf.PI * RippleWaves * t - RippleSpeed * time);

        public const float RippleHeight = 0.2f, RippleWaves = 0.9f, RippleSpeed = 2.6f;
        /// <summary>How much more a tongue ripples than the band.</summary>
        public const float TongueRipple = 1f;
        /// <summary>How much of it a layer sways on the spine.</summary>
        public const float SpineTongueSway = 0.35f;

        /// <summary>
        /// Width of a loose tongue along its length (0 where it leaves the band .. 1 at its tip), in its strand's width:
        /// it swells out of the band, is full through its first half and narrows towards its tip - a tongue of flame,
        /// not a brush stroke broadening into a whorl.
        /// </summary>
        public static float TongueWidth(float u)
            => Mathf.Lerp(0.45f, 1f, Mathf.SmoothStep(0f, 1f, u / 0.35f)) * Mathf.Lerp(1f, 0.65f, Mathf.SmoothStep(0f, 1f, (u - 0.55f) / 0.45f));

        /// <summary>A loose end's tip: its width (of the stroke's) and opacity where it ends - a hairline fading out.</summary>
        public const float TipWidth = 0.04f, TipAlpha = 0.45f;
        /// <summary>How fast a loose end narrows into its line of smoke (the power of its taper: under 1, fast).
        /// (The concept's whorls, veil_forms_v1, are strokes of ink that thin only as they wind in: narrowed within
        /// their first third, 0.4, they read as faint hairlines.)</summary>
        public const float SmokeTaper = 1.2f;

        /// <summary>How much of the loose scarf is drawn at fraction <paramref name="t"/>: none of the wrap round the neck
        /// (up to <paramref name="wrapEnd"/>), then it grows out of the back of the neck.</summary>
        public static float FromTheNeck(float t, float wrapEnd)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(wrapEnd - NeckTuck, wrapEnd - NeckTuck + NeckEmerge, t));

        /// <summary>Over what fraction of the scarf it grows out of the back of the neck, and how far before the wrap's
        /// end it starts (tucked under the collar: no gap between the collar and the scarf).</summary>
        public const float NeckEmerge = 0.05f, NeckTuck = 0.03f;

        /// <summary>Width factor of the loose scarf at <paramref name="t"/> as it slips out from behind the collar: gathered
        /// to NeckGatherWidth there (no thick slab stuck to the neck), opening out over the next ~0.4 m.</summary>
        public static float NeckGather(float t, float wrapEnd)
            => Mathf.Lerp(NeckGatherWidth, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(wrapEnd - NeckTuck, wrapEnd + 0.12f, t)));

        public const float NeckGatherWidth = 0.3f;

        /// <summary>Nodes of loose cloth past the wrap round the neck over which the band is drawn as one curve out from
        /// under the collar.</summary>
        public const int NeckCurveNodes = 3;

        /// <summary>How much of its layer's own tint the loose cloth shows (a weapon all of it).</summary>
        public const float LooseTintContrast = 0.35f;

        /// <summary>How firmly the drawn loose cloth is put out of walls while the scarf is tilted by <paramref name="tilt"/> (radians) into a fall.</summary>
        public static float KeepOutInTilt(float tilt) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(tilt) / 0.6f);

        /// <summary>How much of their length the end whorls keep while the scarf is tilted by <paramref name="tilt"/> into a fall.</summary>
        public static float CurlLengthInTilt(float tilt) => 1f - 0.6f * Mathf.SmoothStep(0f, 1f, Mathf.Abs(tilt) / 0.9f);

        /// <summary>How wound up the end whorls stay while the scarf is tilted by <paramref name="tilt"/> (radians) into a fall.</summary>
        public static float UnrollInTilt(float tilt) => 1f - 0.8f * Mathf.SmoothStep(0f, 1f, Mathf.Abs(tilt) / 0.9f);

        /// <summary>How much of the fold behind the chest is kept while the scarf is tilted by <paramref name="tilt"/> (radians).</summary>
        public static float SettleInTilt(float tilt) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(tilt) / 0.5f);

        /// <summary>Eases angle <paramref name="from"/> (radians) towards <paramref name="to"/> at <paramref name="rate"/>
        /// per second, the short way round.</summary>
        public static float EaseAngle(float from, float to, float rate, float dt)
            => from + Mathf.DeltaAngle(from * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1f - Mathf.Exp(-rate * dt));

        /// <summary>How quickly (1/s) a loose end's whorl turns to where its strand heads.</summary>
        public const float CurlEase = 5f;

        /// <summary>Degrees at most a loose end's whorl lags the heading its strand ends in.</summary>
        public const float MaxCurlLag = 10f;

        /// <summary>How fast (per second) the fold back behind the chest comes in once he faces one way.</summary>
        public const float SettleRate = 1.5f;

        /// <summary>How far (m) behind the band its dark under-layer lies.</summary>
        public const float UnderLayerDepth = 0.1f;

        /// <summary>How opaque every layer of the loose cloth is (the key art: solid ink), and how far its own opacity
        /// gives way to that.</summary>
        public const float SolidCloth = 0.97f, OpaqueLoose = 1f;

        void WriteVertex(int v, int f, Vector3 c, Vector3 nrm, float width, float alpha, Strand st, float hard, float vit, float glow, float twist, float cup, float behind)
        {
            float cs = Mathf.Cos(twist), sn = Mathf.Sin(twist), hw = width * 0.5f;
            // A strand narrowed to its tip or turned edge-on went thinner than a pixel and was drawn as a broken,
            // dotted line - torn to look at. It keeps about a pixel on screen; where it is meant to be thinner still it
            // is drawn that wide but fainter (as much colour, spread over the pixel).
            if (minHalfWidth > 0f) VisibleHalf(ref cs, ref hw, ref alpha, minHalfWidth);
            // behind the face of the cloth (its face looks towards the camera at no twist)
            c -= new Vector3(nrm.x * sn, nrm.y * sn, -cs) * behind;
            var side = new Vector3(nrm.x * cs * hw, nrm.y * cs * hw, sn * hw);   // RibbonSide * half width
            vertices[v] = c + side;
            vertices[v + 1] = c - side;
            faceAt[f] = new Vector3(nrm.x * sn, nrm.y * sn, -cs);                 // RibbonFace
            cupAt[f] = cup;
            // loose, the layers are one cloth: their tints only hint (stacked at full contrast they read as bands)
            var col = Color.Lerp(Color.white, st.tint, Mathf.Lerp(LooseTintContrast, WeaponTintContrast, hard)) * (1f + 0.9f * glow);
            col.a = alpha;
            col.r *= Mathf.Lerp(0.6f, 1f, vit);
            colors[v] = colors[v + 1] = col;
            uv2[v] = uv2[v + 1] = new Vector2(hard, st.seed);
        }
    }
}
