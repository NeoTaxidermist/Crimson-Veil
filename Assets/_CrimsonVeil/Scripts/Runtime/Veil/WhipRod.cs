using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The lash of a whip in a blow as a small rod of its own, driven only by its stock: every bit of its motion comes
    /// from the fist and the wrist and runs out along it as a wave - a braided whip, thick and heavy at the stock, lighter
    /// and suppler towards the tip, so the wave quickens as it runs out and the loop cracks at the thin end. (Until
    /// v0.212 the lash was laid by written turns about the fist - a curved rod turned round the hand, the hand's own
    /// motion never in it: "to není vůbec plynulý pohyb, co by vycházel ze zápěstí".)
    /// <para>It lives in the hero's own picture space (about the neck, his facing taken out): his run or leap puts nothing
    /// into it, so a blow is the same in every state. A light pull towards the written lash
    /// (<see cref="VeilWeaponPose.WhipChain"/>) keeps the blow's line - where it is wound and where it cracks - readable.</para>
    /// </summary>
    public sealed class WhipRod
    {
        Vector2[] p, q, prevGuide, shape, guide;
        Vector2 stock0, stock1;   // the stock's last two points at the end of the step before (its butt side, its end)
        bool live;
        float behind;             // how far (s) the rod's own time stands behind the frame's
        const int MostSteps = 24;
        int lastFrame = -10, takenFrames;
        const int TakenUpOver = 2;
        /// <summary>Seconds per step of the rod (a fast lash needs fine steps).</summary>
        public const float Step = 1f / 240f;
        /// <summary>How many times per step the lengths and bends are set right.</summary>
        public const int Passes = 6;
        /// <summary>Weight of the lash at the stock and at the tip (relative): the taper of the braid.</summary>
        public const float MassAtStock = 1f, MassAtTip = 0.12f;
        /// <summary>Fall (m/s²) and the air's drag (per second) on the flying lash.</summary>
        public const float Gravity = 6f, Drag = 2.5f;
        /// <summary>The thick root of the thong (share of the lash) is carried by the stock along the written lash, as a
        /// braided whip's stiff root is: it hands the stock's motion on; from <see cref="DrivenTo"/> on the lash is free.</summary>
        public const float DrivenTo = 0.22f, FreeFrom = 0.4f;
        /// <summary>The same, in a blow thrown over his head: the arc there is the blow's whole picture (the user: "zase
        /// ztratilo ten oblouk" - left freer, the lash trailed low behind him and then flew straight up), so the written
        /// arc carries the lash further out and only its thin end flies free.</summary>
        public const float DrivenToOverhead = 0.5f, FreeFromOverhead = 0.8f;
        /// <summary>How far (0..1) the blow is one thrown over his head (set before <see cref="Tick"/>).</summary>
        public float Overhead;
        /// <summary>How much of the guide's pull the lash keeps as speed (0: a pull of the shape only).</summary>
        public const float GuideCarry = 0.5f;
        /// <summary>The tightest curl the flying lash may take (m): a real fall curls tighter, but in a blow seen from afar
        /// a tighter curl reads as a tangle.</summary>
        public const float TightestBend = 0.12f;

        public bool Live => live;

        public void Stop() => live = false;

        /// <summary>
        /// Steps the rod on by <paramref name="dt"/>: <paramref name="shape"/> holds the stock (up to
        /// <paramref name="handIndex"/>, set by the arm) and the lash's lengths; <paramref name="guide"/> the written lash,
        /// pulled towards at <paramref name="guideRate"/> per second; the lash is written back into <paramref name="shape"/>.
        /// </summary>
        public void Tick(Vector2[] shapeIn, int handIndex, Vector2[] guideIn, float guideRate, float dt)
        {
            int n = shapeIn.Length, last = n - 1;
            if (handIndex < 1 || handIndex >= last) return;
            if (p == null || p.Length != n)
            {
                p = new Vector2[n]; q = new Vector2[n]; prevGuide = new Vector2[n];
                shape = new Vector2[n]; guide = new Vector2[n]; live = false;
            }
            // The rod lives about the fist: where the fist is (a centimetre apart from a run to a leap) does not go into
            // its swing - only the stock's turn and the written lash do, the same in every state. (About the neck, that
            // centimetre came out 0.1 m at the cracking tip.)
            Vector2 fist = shapeIn[handIndex];
            for (int i = 0; i < n; i++) { shape[i] = shapeIn[i] - fist; guide[i] = guideIn[i] - fist; }
            Vector2 s0 = shape[handIndex - 1], s1 = shape[handIndex];
            // a rod not stepped last frame is a blow over (the whip melted back into the veil): a new blow starts afresh
            int frame = Time.frameCount;
            if (frame != lastFrame + 1 && frame != lastFrame) { live = false; takenFrames = 0; }
            if (frame != lastFrame) takenFrames++;
            lastFrame = frame;
            // over the blow's first frames the stock is still being taken onto the written arm (it comes from wherever the
            // veil was): the rod is taken up from the written lash afresh each of them, so nothing of that comes along
            if (takenFrames <= TakenUpOver) live = false;
            if (!live)
            {
                // taken up from the written lash as it lies, at rest
                for (int i = 0; i < n; i++) p[i] = q[i] = i <= handIndex ? shape[i] : guide[i];
                stock0 = s0; stock1 = s1;
                System.Array.Copy(guide, prevGuide, n);
                behind = 0f;
                live = true;
            }
            // Steps of a fixed length whatever the frame's (a lash is a touchy thing: stepped by the frame, two like blows
            // parted by 0.24 m); the rod runs up to one step behind the frame, its stock and guide read in between.
            dt = Mathf.Max(0f, dt);
            float ahead = behind + dt;
            int steps = Mathf.FloorToInt(ahead / Step);
            if (steps > MostSteps) { behind = 0f; ahead = MostSteps * Step; steps = MostSteps; }
            behind = ahead - steps * Step;
            const float h = Step;
            float keep = Mathf.Exp(-Drag * h);
            float pull = 1f - Mathf.Exp(-Mathf.Max(0f, guideRate) * h);
            float startLag = ahead - dt;   // how far behind the last frame the rod stood
            float over = Mathf.Clamp01(Overhead);
            float drivenTo = Mathf.Lerp(DrivenTo, DrivenToOverhead, over), freeFrom = Mathf.Lerp(FreeFrom, FreeFromOverhead, over);
            for (int k = 1; k <= steps; k++)
            {
                float u = dt > 1e-6f ? Mathf.Clamp01((k * Step - startLag) / dt) : 1f;
                Vector2 b0 = Vector2.Lerp(stock0, s0, u), b1 = Vector2.Lerp(stock1, s1, u);
                p[handIndex - 1] = b0; p[handIndex] = b1;
                for (int i = handIndex + 1; i <= last; i++)
                {
                    Vector2 v = (p[i] - q[i]) * keep;
                    q[i] = p[i];
                    p[i] += v + new Vector2(0f, -Gravity) * (h * h);
                    // the root goes with the stock (eased into the free lash)
                    float s = (float)(i - handIndex) / (last - handIndex);
                    float carried = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(drivenTo, freeFrom, s));
                    if (carried > 0f)
                    {
                        Vector2 g = Vector2.Lerp(prevGuide[i], guide[i], u);
                        p[i] = Vector2.Lerp(p[i], g, carried);
                    }
                }
                if (pull > 0f)
                    for (int i = handIndex + 1; i <= last; i++)
                    {
                        Vector2 to = (Vector2.Lerp(prevGuide[i], guide[i], u) - p[i]) * pull;
                        p[i] += to;
                        q[i] += to * (1f - GuideCarry);   // (it keeps some of the pull as speed: the lash is thrown, not dragged)
                    }
                for (int pass = 0; pass < Passes; pass++)
                {
                    for (int i = handIndex + 1; i <= last; i++)
                    {
                        float len = (shape[i] - shape[i - 1]).magnitude;
                        Vector2 d = p[i] - p[i - 1];
                        float m = d.magnitude;
                        if (m < 1e-6f) continue;
                        float wa = i - 1 <= handIndex ? 0f : 1f / MassAt(i - 1, handIndex, last);
                        float wb = 1f / MassAt(i, handIndex, last);
                        Vector2 c = d * ((m - len) / (m * (wa + wb)));
                        p[i - 1] += c * wa;
                        p[i] -= c * wb;
                    }
                    // thick at the stock it bends only in a wide curve, ever tighter towards the tip
                    for (int i = handIndex + 1; i <= last; i++)
                    {
                        Vector2 before = p[i - 1] - p[i - 2], d = p[i] - p[i - 1];
                        float m = d.magnitude;
                        if (m < 1e-6f || before.sqrMagnitude < 1e-10f) continue;
                        float s = (float)(i - handIndex) / (last - handIndex);
                        float most = m / BendRadius(s) * Mathf.Rad2Deg;
                        float from = Mathf.Atan2(before.y, before.x) * Mathf.Rad2Deg;
                        float now = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                        float off = Mathf.DeltaAngle(from, now);
                        if (Mathf.Abs(off) <= most) continue;
                        // straightened from both sides about the middle point, softly (a hard snap of the outer piece
                        // alone puts swing into the lash with every pass: it spun into rings)
                        float excess = (off - Mathf.Clamp(off, -most, most)) * BendGive;
                        bool rootFixed = i - 2 <= handIndex;
                        float wOut = 1f / MassAt(i, handIndex, last);
                        float wIn = rootFixed ? 0f : 1f / MassAt(i - 2, handIndex, last);
                        float share = wOut / (wOut + wIn);
                        p[i] = p[i - 1] + Turn(d, -excess * share);
                        if (!rootFixed) p[i - 2] = p[i - 1] - Turn(before, excess * (1f - share));
                    }
                }
            }
            stock0 = s0; stock1 = s1;
            System.Array.Copy(guide, prevGuide, n);
            for (int i = handIndex + 1; i <= last; i++) shapeIn[i] = p[i] + fist;
        }

        /// <summary>
        /// Lays the lash <paramref name="share"/> of the way onto the written <paramref name="guideIn"/> - in the rod
        /// itself too, so a blow chained on goes on from where the lash lies - and writes it into
        /// <paramref name="shapeIn"/> (whose stock it is about, as in <see cref="Tick"/>).
        /// </summary>
        public void Settle(Vector2[] shapeIn, int handIndex, Vector2[] guideIn, float share)
        {
            if (!live || p == null || p.Length != shapeIn.Length) return;
            Vector2 fist = shapeIn[handIndex];
            for (int i = handIndex + 1; i < p.Length; i++)
            {
                Vector2 to = Vector2.Lerp(p[i], guideIn[i] - fist, share) - p[i];
                p[i] += to; q[i] += to;   // (moved, not flung: its speed is kept)
                shapeIn[i] = p[i] + fist;
            }
        }

        /// <summary>How tight the flying lash may curl at <paramref name="s"/> (share of the lash from the stock): the
        /// written lash's bend (<see cref="VeilWeaponPose.WhipBendRadius"/>), stiffened <see cref="RootStiffen"/>-fold at
        /// the stock - thrown, the thick root must hand the wrist's turn on in one wide sweep, not curl round the head.</summary>
        public static float BendRadius(float s)
            => Mathf.Max(TightestBend, VeilWeaponPose.WhipBendRadius(s) * Mathf.Lerp(RootStiffen, 1f, Mathf.Clamp01(s)));

        public const float RootStiffen = 1.5f;
        /// <summary>Share of an over-bend set right per pass.</summary>
        public const float BendGive = 0.5f;

        static Vector2 Turn(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y);
        }

        static float MassAt(int i, int handIndex, int last)
            => Mathf.Lerp(MassAtStock, MassAtTip, (float)(i - handIndex) / Mathf.Max(1, last - handIndex));
    }
}
