using System.Collections.Generic;
using CrimsonVeil.Core;
using UnityEngine;

namespace CrimsonVeil.Veil
{
    public enum VeilForm
    {
        Flow = 0,
        Whip = 1,
        Sword = 2,
        Spear = 3,
        Shield = 4,
        Bow = 5,
    }

    /// <summary>
    /// Target shapes of the veil's weapon forms, in local 2D space relative to the neck anchor
    /// (x = facing direction, y = up). The ribbon always starts at the neck, wraps to the hand
    /// and then becomes the weapon — it is never a separate object.
    /// </summary>
    public static class VeilFormLibrary
    {
        public static readonly Vector2 Shoulder = new Vector2(0.2f, -0.22f);
        public static readonly Vector2 Hand = new Vector2(0.42f, -0.38f);

        public static float Hardness(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Whip: return 0.75f; // firm enough to show the rolling loop, still supple
                case VeilForm.Sword: return 0.96f; // a straight, stiff blade
                case VeilForm.Spear: return 0.95f;
                case VeilForm.Shield: return 0.95f; // a firm ring
                case VeilForm.Bow: return 0.9f;
                default: return 0f;
            }
        }

        public static float Width(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Whip: return 0.13f;  // (the concept's lash: a stroke of ink with fibres round it)
                case VeilForm.Sword: return 0.2f;   // (the concept's broad blade: the ink's soft edges take a third)
                case VeilForm.Spear: return 0.07f; // a slim shaft
                case VeilForm.Shield: return 0.3f; // one firm ring (the concept's rim: a bold band of strokes)
                case VeilForm.Bow: return 0.14f;   // (the concept's limbs: broad brush strokes)
                default: return 0.65f;
            }
        }

        public static float AttackDuration(VeilForm form)
        {
            switch (form)
            {
                // (a lash is quick: back over the shoulder, thrown, cracked a third of a second after the press - at
                // 0.8 s, cracking after half a second, it was a slow swing of a rope)
                // (0.62 until v0.202: it struck a fifth of a second after the press, twice the sword's - the user: "nejsou
                // všechny útoky stejné, například bič"; the loop runs down it quicker with it, WhipLag)
                case VeilForm.Whip: return 0.46f;
                case VeilForm.Sword: return 0.44f;   // (the clock: cut in its first third, then held - VeilWeaponPose.PoseTime; 0.46 until v0.195, 0.5 in v0.195)
                case VeilForm.Spear: return 0.46f;   // (paced as the sword since v0.196: VeilWeaponPose.PoseTime; 0.5 with a 0.17 s wind-up until then)
                case VeilForm.Shield: return 0.42f;
                case VeilForm.Bow: return 1.0f;   // (loosed at 0.45 s, VeilWeaponPose.BowLooseAt: until v0.194 0.72 s, loosed at 0.22 s)
                default: return 0f;
            }
        }

        /// <summary>
        /// Fills <paramref name="output"/> with the shape resampled to evenly spaced points.
        /// Returns the fraction (0..1) of the ribbon length where the weapon part starts.
        /// </summary>
        public static float BuildShape(VeilForm form, Vector2[] output)
        {
            // (a weapon's shape never changes: worked out once per form and length, then copied - built anew at every
            // cast, its lists were garbage)
            var key = ((int)form, output.Length);
            if (!Shapes.TryGetValue(key, out var built))
            {
                var pts = new Vector2[output.Length];
                var points = ControlPoints(form, out int weaponStartIndex);
                float hand = Resample(points, weaponStartIndex, pts);
                built = (pts, hand);
                Shapes[key] = built;
            }
            System.Array.Copy(built.points, output, output.Length);
            return built.hand;
        }

        static readonly Dictionary<(int, int), (Vector2[] points, float hand)> Shapes = new Dictionary<(int, int), (Vector2[] points, float hand)>();

        public static List<Vector2> ControlPoints(VeilForm form, out int weaponStartIndex)
        {
            var pts = new List<Vector2> { Vector2.zero, Shoulder, Hand };
            weaponStartIndex = 2;
            switch (form)
            {
                case VeilForm.Whip:
                    // A whip has a handle: its butt just behind the fist, the stock through it and a little ahead,
                    // and the lash running on from the end of the stock.
                    pts[2] = Hand - new Vector2(WhipPommel, 0f);
                    pts.Add(Hand);
                    pts.Add(Hand + new Vector2(WhipHandle, 0f));
                    // (all but straight: thrown out, the lash is a taut line to its tip - drooping 0.4 m it reached the
                    // floor before the target)
                    pts.Add(Hand + new Vector2(1.1f, 0.03f));
                    pts.Add(Hand + new Vector2(2.3f, -0.03f));
                    pts.Add(Hand + new Vector2(3.4f, -0.14f));
                    break;
                case VeilForm.Sword:
                {
                    // A sword with its hilt: the pommel just behind the fist, the grip through it, the crossguard
                    // just in front of it, then the straight blade (SwordLength from the fist to the point).
                    var dir = new Vector2(Mathf.Cos(SwordAngle * Mathf.Deg2Rad), Mathf.Sin(SwordAngle * Mathf.Deg2Rad));
                    pts[2] = Hand - dir * SwordPommel;
                    pts.Add(Hand);
                    pts.Add(Hand + dir * SwordGuard);
                    const int steps = 8;
                    for (int i = 1; i <= steps; i++) pts.Add(Hand + dir * (SwordGuard + (SwordLength - SwordGuard) * i / steps));
                    break;
                }
                case VeilForm.Spear:
                    // Held a third of the way along, not by its end: the scarf runs down to the butt behind the
                    // hand, and the shaft passes through the fist straight ahead (level: a spear is thrust).
                    pts.RemoveRange(1, 2); // straight from the neck down to the butt
                    pts.Add(Hand + new Vector2(-SpearButt, 0f));
                    weaponStartIndex = pts.Count - 1;
                    pts.Add(Hand);
                    pts.Add(Hand + new Vector2(SpearReach, 0f));
                    break;
                case VeilForm.Shield:
                    weaponStartIndex = pts.Count; // the weapon is the ring itself, not the reach out to it
                    AddRing(pts, ShieldCenter, ShieldRadius, ShieldTurns, 40);
                    break;
                case VeilForm.Bow:
                    AddBow(pts, out _, out _);
                    break;
                default:
                    pts.Clear();
                    pts.Add(Vector2.zero);
                    pts.Add(new Vector2(-0.8f, -2.4f));
                    weaponStartIndex = 0;
                    break;
            }
            return pts;
        }

        static readonly float[] gripFractions = new float[8];

        /// <summary>
        /// Where along the veil (0 neck .. 1 end) the hand grips the weapon. Usually where the weapon starts, but a
        /// spear's shaft starts at the butt behind the hand.
        /// </summary>
        public static float GripFraction(VeilForm form)
        {
            int k = (int)form;
            if (k < 0 || k >= gripFractions.Length) return 0f;
            if (gripFractions[k] > 0f) return gripFractions[k];
            var pts = ControlPoints(form, out int start);
            int grip = pts.IndexOf(Hand);
            if (grip < 0) grip = start;
            float total = 0f, upTo = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                float d = Vector2.Distance(pts[i - 1], pts[i]);
                total += d;
                if (i <= grip) upTo += d;
            }
            gripFractions[k] = total > 1e-6f ? Mathf.Max(1e-4f, upTo / total) : 1e-4f;
            return gripFractions[k];
        }

        /// <summary>Spear shaft behind the hand (the butt) and ahead of it (to the point), in metres.</summary>
        // (the concept, veil_forms_v1 panel 4: the spear runs on from his fist, hardly any of it behind him)
        public const float SpearButt = 0.3f, SpearReach = 2.1f;

        /// <summary>
        /// The whip at rest: the concept's flourish (veil_forms_v1, panel 3) - the lash runs out of the fist, dips and
        /// sweeps up into a great loop in the air that winds into a spiral. Same ribbon and same length as the extended
        /// whip (so the hand sits at the same fraction and every node has a partner in both shapes).
        /// </summary>
        public static float BuildWhipCoil(Vector2[] output)
        {
            var extended = ControlPoints(VeilForm.Whip, out _);
            Vector2 stockEnd = Hand + new Vector2(WhipHandle, 0f);
            int lashFrom = extended.IndexOf(stockEnd);
            float lash = 0f;
            for (int i = lashFrom + 1; i < extended.Count; i++) lash += Vector2.Distance(extended[i - 1], extended[i]);

            // (held as a coil hanging from the fist it read as a rope; the concept's whip is a flourish of ink in the air)
            var pts = new List<Vector2> { Vector2.zero, Shoulder, Hand - new Vector2(WhipPommel, 0f), Hand, stockEnd };
            // (the measured path is 4.5 m of lash, ours 3.4: its approach to the loop is drawn in and the loop kept
            // near the concept's size - scaled down whole, the loop came out half as big)
            var path = new Vector2[WhipFlourish.Length];
            for (int i = 0; i < path.Length; i++)
            {
                Vector2 q = WhipFlourish[i] - WhipFlourish[0];
                path[i] = i < WhipLoopFrom ? new Vector2(q.x * WhipApproach, q.y) : q;
                if (i >= WhipLoopFrom) path[i].x -= (WhipFlourish[WhipLoopFrom].x - WhipFlourish[0].x) * (1f - WhipApproach);
            }
            float pathLength = 0f;
            for (int i = 1; i < path.Length; i++) pathLength += Vector2.Distance(path[i - 1], path[i]);
            float k = lash / pathLength;
            for (int i = 1; i < path.Length; i++) pts.Add(stockEnd + path[i] * k);
            return Resample(pts, 2, output);
        }

        static float Append(List<Vector2> pts, ref Vector2 prev, Vector2 next, float left)
        {
            float d = Vector2.Distance(prev, next);
            if (d > left) { next = prev + (next - prev) * (left / d); d = left; }
            pts.Add(next);
            prev = next;
            return d;
        }

        /// <summary>The whip's handle: its butt this far (m) behind the fist, its stock ending this far in front of it.</summary>
        public const float WhipPommel = 0.07f, WhipHandle = 0.17f; // a knob just behind the little finger, the stock running on past the thumb

        static float[] whipHandle;

        /// <summary>Where along the veil (0 neck .. 1 end) the whip's handle lies: its butt (where the weapon starts),
        /// the fist and the end of the stock, where the lash begins.</summary>
        public static void WhipHandleSpan(out float butt, out float fist, out float stockEnd)
        {
            if (whipHandle == null)
            {
                var pts = ControlPoints(VeilForm.Whip, out int start);
                int fistIndex = pts.IndexOf(Hand);
                float total = 0f;
                var at = new float[pts.Count];
                for (int i = 1; i < pts.Count; i++) { total += Vector2.Distance(pts[i - 1], pts[i]); at[i] = total; }
                whipHandle = new[] { at[start] / total, at[fistIndex] / total, at[fistIndex + 1] / total };
            }
            butt = whipHandle[0]; fist = whipHandle[1]; stockEnd = whipHandle[2];
        }

        /// <summary>
        /// The part of the veil held firmly in the fist from the moment a weapon is cast (so it is in the hand at once
        /// and the rest grows out of it): a sword's hilt, a whip's handle, a bow's grip. None for a spear (its shaft
        /// slides through the fist in a thrust) or the shield (it floats round the body).
        /// </summary>
        public static bool HeldSpan(VeilForm form, out float from, out float to)
        {
            from = to = 0f;
            switch (form)
            {
                case VeilForm.Sword: { SwordHilt(out from, out _, out float guard); to = guard + 0.01f; return true; }
                case VeilForm.Whip: { WhipHandleSpan(out from, out _, out to); return true; }
                case VeilForm.Bow: { float g = GripFraction(VeilForm.Bow); from = g - 0.025f; to = g + 0.025f; return true; }
                default: return false;
            }
        }

        /// <summary>Where the resting lash's loop begins (a point of <see cref="WhipFlourish"/>), and how far its approach
        /// to it is drawn in.</summary>
        public const int WhipLoopFrom = 9;
        public const float WhipApproach = 1f;   // (drawn in, the loop sat at his fist; the concept's whole shape, scaled, reads truer)

        /// <summary>
        /// The resting whip's lash as the concept draws it (veil_forms_v1 panel 3, measured in metres from the fist, x
        /// ahead, y up): out and down to below the hand, then up into a loop of some 0.6 m that winds into a spiral.
        /// </summary>
        public static readonly Vector2[] WhipFlourish =
        {
            new Vector2(0.09f, 0.05f), new Vector2(0.32f, 0.1f), new Vector2(0.55f, 0.075f), new Vector2(0.78f, -0.04f),
            new Vector2(0.95f, -0.16f), new Vector2(1.13f, -0.25f), new Vector2(1.3f, -0.29f), new Vector2(1.53f, -0.27f),
            new Vector2(1.82f, -0.21f), new Vector2(2.11f, -0.07f), new Vector2(2.27f, 0.16f), new Vector2(2.29f, 0.39f),
            new Vector2(2.19f, 0.59f), new Vector2(1.99f, 0.71f), new Vector2(1.76f, 0.74f), new Vector2(1.53f, 0.69f),
            new Vector2(1.3f, 0.57f), new Vector2(1.21f, 0.39f), new Vector2(1.27f, 0.27f), new Vector2(1.41f, 0.22f),
            new Vector2(1.58f, 0.27f), new Vector2(1.64f, 0.36f), new Vector2(1.58f, 0.44f), new Vector2(1.48f, 0.39f),
        };


        /// <summary>
        /// Upper limb of a recurve bow, relative to the grip (x = towards the target, the archer is at -x):
        /// it sweeps back towards the archer and its tip flicks forward again.
        /// </summary>
        // (the concept's bow, veil_forms_v1 panel 6: a big deep arc held out at arm's length, its string back by his
        // chest - shallower, the string ran just behind his fist and the bow read as a small hoop)
        // (measured on the concept's panel in metres from the fist: the limbs rise almost straight off the grip with
        // a slight swell forward, then sweep back to their tips; the upper limb 0.57 m, the lower 0.73 m - held in its
        // upper third)
        static readonly Vector2[] BowLimb =
        {
            new Vector2(0.02f, 0.1f), new Vector2(0.03f, 0.2f), new Vector2(0.02f, 0.3f), new Vector2(-0.02f, 0.4f),
            new Vector2(-0.1f, 0.49f), new Vector2(-0.22f, 0.55f), new Vector2(-0.32f, 0.57f), new Vector2(-0.4f, 0.565f),
        };
        static readonly Vector2[] BowLowerLimb =
        {
            new Vector2(0.02f, 0.1f), new Vector2(0.04f, 0.2f), new Vector2(0.05f, 0.3f), new Vector2(0.03f, 0.4f),
            new Vector2(-0.03f, 0.5f), new Vector2(-0.1f, 0.6f), new Vector2(-0.2f, 0.665f), new Vector2(-0.3f, 0.705f),
            new Vector2(-0.38f, 0.73f),
        };

        /// <summary>
        /// The bow as one ribbon: neck → hand (grip) → upper limb → the string, drawn back into a V to his chest as
        /// the concept's → lower limb back into the grip. Returns the point indices where the string starts (upper
        /// tip) and ends (lower tip).
        /// </summary>
        static void AddBow(List<Vector2> pts, out int stringStart, out int stringEnd)
        {
            // The grip sits in the fist, a little ahead of the wrist.
            Vector2 grip = Hand + BowGripOffset;
            pts.Add(grip);
            foreach (var p in BowLimb) pts.Add(grip + Upper(p));
            stringStart = pts.Count - 1;
            var tip = Lower(BowLowerLimb[BowLowerLimb.Length - 1]);
            Vector2 top = pts[stringStart], bottom = grip + new Vector2(tip.x, -tip.y), nock = grip + BowNock;
            const int half = 6;
            for (int i = 1; i <= half; i++) pts.Add(Vector2.Lerp(top, nock, (float)i / half));
            for (int i = 1; i <= half; i++) pts.Add(Vector2.Lerp(nock, bottom, (float)i / half));
            stringEnd = pts.Count - 1;
            for (int i = BowLowerLimb.Length - 2; i >= 0; i--) { var b = Lower(BowLowerLimb[i]); pts.Add(grip + new Vector2(b.x, -b.y)); }
            pts.Add(grip);
        }

        /// <summary>Size of the bow against the limb templates (the concept's metres: the hero grows in the world as the veil does).</summary>
        public const float BowScale = 1f;
        /// <summary>The limbs' sweep back against the concept's: the bow keeps the concept's shape whole (user: "the
        /// same shape" - only the concept's arm is drawn unrealistically long, not the bow).</summary>
        public const float BowDepth = 0.62f;   // (the user: held out, drawn by the other hand - with his real arm the string is drawn 0.5 m, and the tips reaching back 0.42 m left no V; the concept's tips lie halfway back to the drawing hand)
        /// <summary>Where the string is drawn back to, from the grip: at his chest as it is in the game (his real arm,
        /// not the concept's overlong one), level with the fist; the arrow is nocked there.</summary>
        public static readonly Vector2 BowNock = new Vector2(-0.6f, 0.02f);
        public static readonly Vector2 BowGripOffset = new Vector2(0.03f, 0f);   // (in the fist: the concept's limbs run through it)
        static Vector2 Bend(Vector2 limbPoint) => new Vector2(limbPoint.x * BowDepth, limbPoint.y) * BowScale;
        static Vector2 Upper(Vector2 limbPoint) => Bend(limbPoint);
        static Vector2 Lower(Vector2 limbPoint) => Bend(limbPoint);

        /// <summary>Gap (m) between the grip and the string where the arrow is nocked.</summary>
        public static float BowBraceHeight => -BowNock.x;

        /// <summary>How far (m) the bow's limb tips reach back from the grip towards the hero.</summary>
        public static float BowLimbReachBack
        {
            get
            {
                float min = 0f;
                foreach (var p in BowLimb) min = Mathf.Min(min, Bend(p).x + BowGripOffset.x);
                foreach (var p in BowLowerLimb) min = Mathf.Min(min, Bend(p).x + BowGripOffset.x);
                return -min;
            }
        }

        /// <summary>1 on the bow string, 0 on the limbs, with a short smooth blend at the tips.</summary>
        public static float BowStringWeight(float f)
        {
            var r = BowStringRange;
            const float e = 0.01f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(r.x - e, r.x + e, f))
                 * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(r.y - e, r.y + e, f)));
        }

        static Vector2 bowString = new Vector2(-1f, -1f);

        /// <summary>Where along the veil (0 neck .. 1 end) the bow string runs, from the upper to the lower tip.</summary>
        public static Vector2 BowStringRange
        {
            get
            {
                if (bowString.x >= 0f) return bowString;
                var pts = new List<Vector2> { Vector2.zero, Shoulder, Hand };
                AddBow(pts, out int s0, out int s1);
                var cum = new float[pts.Count];
                for (int i = 1; i < pts.Count; i++) cum[i] = cum[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
                float total = cum[pts.Count - 1];
                bowString = new Vector2(cum[s0] / total, cum[s1] / total);
                return bowString;
            }
        }

        /// <summary>The blade: its angle above the forearm's line (degrees) and length (m).</summary>
        // (the concept, veil_forms_v1 panel 2: held low at his side, the blade points down and ahead of him, some 19
        // degrees below level - stood 36 degrees up off the forearm it pointed at the sky)
        public const float SwordAngle = -3f, SwordLength = 1.53f;   // (measured in the game against the concept: -19 degrees, 1.6 m from the fist)
        /// <summary>The hilt: the pommel this far (m) behind the fist, the crossguard this far in front of it.</summary>
        public const float SwordPommel = 0.13f, SwordGuard = 0.06f;

        static float[] swordHilt;

        /// <summary>
        /// Where along the veil (0 neck .. 1 end) the sword's hilt lies: the pommel (where the weapon starts), the fist
        /// (the grip) and the crossguard, where the blade begins.
        /// </summary>
        public static void SwordHilt(out float pommel, out float fist, out float guard)
        {
            if (swordHilt == null)
            {
                var pts = ControlPoints(VeilForm.Sword, out int start);
                int fistIndex = pts.IndexOf(Hand);
                float total = 0f;
                var at = new float[pts.Count];
                for (int i = 1; i < pts.Count; i++) { total += Vector2.Distance(pts[i - 1], pts[i]); at[i] = total; }
                swordHilt = new[] { at[start] / total, at[fistIndex] / total, at[fistIndex + 1] / total };
            }
            pommel = swordHilt[0]; fist = swordHilt[1]; guard = swordHilt[2];
        }

        /// <summary>Centre of the shield bubble: the middle of the body (the veil anchor is at the neck).</summary>
        // (the concept, veil_forms_v1 panel 5: a sphere round the whole hero, its middle at his middle and its foot on
        // the ground - at 1.22 m round a point lower down it sank into the floor and reached far out past him)
        // (measured against the concept: a sphere 2 m across, its foot on the ground, its top just over his head)
        public static readonly Vector2 ShieldCenter = new Vector2(0f, -0.47f);
        /// <summary>Radius of the shield bubble round the hero.</summary>
        public const float ShieldRadius = 1.0f; // just clear of the head, round the outstretched arm, its foot on the ground

        /// <summary>How much of the circle the shield's ring covers: almost all of it, leaving a small gap.</summary>
        public const float ShieldTurns = 1.03f;   // (the concept's rim is whole: it closes on itself)
        /// <summary>How fast the shield's ring circles round the hero (degrees per second, + = anticlockwise).</summary>
        public const float ShieldSpin = 330f;

        /// <summary>
        /// The shield is the veil whirled into one clean ring round the whole hero, open by a small gap: it starts
        /// level with the hand and runs round almost a full circle. (It circles round the body — see
        /// <see cref="VeilWeaponPose.Idle"/>; the band from the neck to the hand melts away.)
        /// </summary>
        static void AddRing(List<Vector2> pts, Vector2 center, float radius, float turns, int samples)
        {
            Vector2 fromHand = pts[pts.Count - 1] - center;
            float a0 = Mathf.Atan2(fromHand.y, fromHand.x);
            for (int i = 0; i <= samples; i++)
            {
                float a = a0 + (float)i / samples * turns * Mathf.PI * 2f;
                pts.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
        }

        /// <summary>0 for the part of the shield at the hand, 1 out on the bubble (which spins round the body).</summary>
        public static float BubbleWeight(Vector2 local)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.9f, Vector2.Distance(local, ShieldCenter) / ShieldRadius));


        static void AddArc(List<Vector2> pts, Vector2 center, float radius, float fromDeg, float toDeg, int segments, float squashX)
        {
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, (float)i / segments) * Mathf.Deg2Rad;
                pts.Add(center + new Vector2(Mathf.Cos(a) * radius * squashX, Mathf.Sin(a) * radius));
            }
        }

        public static float Resample(IReadOnlyList<Vector2> points, int markerIndex, Vector2[] output)
        {
            int n = output.Length;
            var cumulative = new float[points.Count];
            for (int i = 1; i < points.Count; i++)
                cumulative[i] = cumulative[i - 1] + Vector2.Distance(points[i - 1], points[i]);
            float total = cumulative[points.Count - 1];

            int seg = 0;
            for (int i = 0; i < n; i++)
            {
                float s = total * i / (n - 1);
                while (seg < points.Count - 2 && cumulative[seg + 1] < s) seg++;
                float segLen = cumulative[seg + 1] - cumulative[seg];
                float t = segLen > 1e-6f ? (s - cumulative[seg]) / segLen : 0f;
                output[i] = Vector2.Lerp(points[seg], points[seg + 1], Mathf.Clamp01(t));
            }

            return total > 1e-6f ? cumulative[Mathf.Clamp(markerIndex, 0, points.Count - 1)] / total : 0f;
        }
    }

    /// <summary>Procedural attack motion applied on top of a form's rest shape.</summary>
    public static class VeilWeaponPose
    {
        /// <summary>
        /// Three-key curve: 0 → v1 (by t1, smooth) → v2 (by t2, ease-out snap) → 0 (by 1, smooth).
        /// </summary>
        public static float Curve(float t, float t1, float v1, float t2, float v2)
        {
            t = Mathf.Clamp01(t);
            if (t < t1) return Mathf.Lerp(0f, v1, MovementMath.EaseInOutSine(t / t1));
            if (t < t2) return Mathf.Lerp(v1, v2, MovementMath.EaseOutCubic((t - t1) / (t2 - t1)));
            return Mathf.Lerp(v2, 0f, MovementMath.EaseInOutSine((t - t2) / (1f - t2)));
        }

        /// <summary>
        /// The blow's clock (share of <see cref="VeilFormLibrary.AttackDuration"/> gone) as the progress its poses, its
        /// active window and its effects are written in. The sword (the user, with a clip of a game whose cuts are fast
        /// and read at a glance: "rychlý, predikovatelný, nechává za sebou stopu útoku") is wound up in a flash, cuts
        /// in a tenth of a second and then holds its follow-through - the same poses, keyed in progress, played at
        /// that pace. (Until v0.195 the clock was the progress: a 0.14 s wind-up, then the blade hung out at the foe.)
        /// The spear and the shield's bash go the same way since v0.196 (the user: "všechny útoky by se měly provádět
        /// rychleji, asi tak jako je to v Lost Crown"). The whip keeps its clock: its crack comes down the lash a
        /// moment after the throw (WhipLag, seconds), which a quicker throw would part from its written crack.
        /// </summary>
        public static float PoseTime(VeilForm form, float clock)
        {
            if (clock < 0f || clock >= 1f || !Paced(form, out var p)) return clock;
            var window = CrimsonVeil.Combat.VeilCombatProfile.ActiveWindow(form);
            // (clock -> progress: the wind-up, the blow = the active window, the held follow-through, the way back)
            if (clock < p.from) return Mathf.Lerp(0f, window.x, clock / p.from);
            if (clock < p.to) return Mathf.Lerp(window.x, window.y, (clock - p.from) / (p.to - p.from));
            if (clock < p.held) return Mathf.Lerp(window.y, p.heldPose, (clock - p.to) / (p.held - p.to));
            return Mathf.Lerp(p.heldPose, 1f, (clock - p.held) / (1f - p.held));
        }

        /// <summary>How a weapon's blow is paced (<see cref="PoseTime"/>): its clock when the blow begins and ends
        /// (the active window), until when the follow-through is held and the progress it is held to.</summary>
        public static bool Paced(VeilForm form, out (float from, float to, float held, float heldPose) pace)
        {
            switch (form)
            {
                case VeilForm.Sword: pace = (SwordCutFrom, SwordCutTo, SwordHeldTo, 0.7f); return true;
                case VeilForm.Spear: pace = (0.14f, 0.34f, 0.78f, 0.72f); return true;   // (the thrust held at full reach)
                case VeilForm.Shield: pace = (0.12f, 0.34f, 0.75f, 0.65f); return true;
                default: pace = default; return false;
            }
        }

        /// <summary>The sword's clock (<see cref="PoseTime"/>): the cut runs from <see cref="SwordCutFrom"/> to
        /// <see cref="SwordCutTo"/>, the follow-through is held to <see cref="SwordHeldTo"/>.</summary>
        public const float SwordCutFrom = 0.14f, SwordCutTo = 0.34f, SwordHeldTo = 0.8f;

        /// <summary>
        /// The sword's cut, the same every time (degrees in the hero's own left-and-right: 0 straight ahead, 90 up): the
        /// blade raised up over his head, one arc over the front down to the floor before him, held there. Written,
        /// not left to the arm (the captured cuts and the arm's keys ended with the blade out level at the foe, a
        /// stick held out). Progress as <see cref="PoseTime"/> gives it; the active window is the sweep.
        /// </summary>
        public static float SwordArc(float t) => SwordArc(t, 0);

        /// <summary>
        /// The cut of the <paramref name="step"/>-th blow of a sword chain (VeilCombo): the first from over the head down
        /// to the floor ahead, the second from below - at his feet - up over the front to high before him, the
        /// finisher round him from his feet, behind, over and down far in front (the user: "meč má tři různé oblouky:
        /// shora dopředu, zespodu nahoru a jako třetí otočku kolem sebe"; then "to se přece musí protáhnout i víc před
        /// postavu"). Each the same every time.
        /// </summary>
        public static float SwordArc(float t, int step)
        {
            var (from, to) = SwordArcs[Mathf.Clamp(step, 0, SwordArcs.Length - 1)];
            if (t < SwordArcTop) return from;
            if (t < 0.56f) return Mathf.Lerp(from, to, MovementMath.EaseInOutSine(Mathf.InverseLerp(SwordArcTop, 0.56f, t)));
            return Mathf.Lerp(to, to + Mathf.Sign(to - from) * 6f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.56f, 0.7f, t)));
        }

        /// <summary>The three cuts of a sword chain (<see cref="SwordArc(float, int)"/>): from and to (degrees, 0 ahead,
        /// 90 up; the finisher goes once round, up over the head, behind, under and ahead again).</summary>
        public static readonly (float from, float to)[] SwordArcs =
        {
            (SwordArcFrom, SwordArcTo),
            // (until v0.202: from -130 down behind his feet up to 100, over his head - the user: it ended behind him)
            (-100f, 70f),
            // the finisher from straight down at his feet back round behind him, over his head and down far in front:
            // it ends - and strikes - before him (until v0.202 it went from ahead up over and round behind him, struck
            // the foe as it began and laid its ring behind him: "končí útokem za postavou")
            (270f, -30f),
        };

        /// <summary>How far the written cut (<see cref="SwordArc"/>) has the blade (0 the arm's own, 1 the cut's): it is
        /// raised onto it over the wind-up and let back to the arm on the way back.</summary>
        public static float SwordArcWeight(float t)
        {
            if (t < 0f) return 0f;
            return Mathf.SmoothStep(0f, 1f, t / SwordArcTop) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1f, t)));
        }

        /// <summary>The cut's arc (<see cref="SwordArc"/>): from (degrees) over the head, to just over the floor ahead;
        /// the blade is up by (progress) and sweeps from there.</summary>
        public const float SwordArcFrom = 120f, SwordArcTo = -30f, SwordArcTop = 0.27f;
        /// <summary>Between blows the sword's point is held diagonally down and ahead (degrees from the facing
        /// direction), as the concept holds it: the written cut ends just above it and settles into it.</summary>
        public const float SwordGuard = -40f;

        /// <summary>
        /// How much the weapon is swung (degrees, + = upwards) at attack progress t — the hero's arm follows it.
        /// Thrusts are expressed as an equivalent arm extension.
        /// </summary>
        public static float SwingAngle(VeilForm form, float t)
        {
            if (t < 0f) return 0f;
            switch (form)
            {
                case VeilForm.Sword: return Curve(t, 0.18f, 55f, 0.55f, -105f);
                case VeilForm.Whip: return Curve(t, WhipWoundAt, 120f, WhipThrownAt, -6f);
                case VeilForm.Spear: return Curve(t, 0.2f, -0.35f, 0.45f, 1.1f) * 22f;
                case VeilForm.Shield: return Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 18f;
                case VeilForm.Bow: return Curve(t, BowFullAt, -10f, BowLooseAt + 0.1f, 4f);
                default: return 0f;
            }
        }

        /// <summary>
        /// How far the weapon is turned through depth (radians) at attack progress <paramref name="t"/>, about its
        /// hand: + its far end behind the hero, - in front of him. A slash is wound up behind the body, crosses the
        /// picture as it strikes and follows through in front of it; a thrust barely turns; a shield and a bow none.
        /// (The picture - the shape, the reach, what it hits - is the same: only depth changes.)
        /// </summary>
        public static float SweepTilt(VeilForm form, float t)
        {
            if (t < 0f) return 0f;
            switch (form)
            {
                case VeilForm.Sword: return Curve(t, 0.18f, 0.75f, 0.55f, -0.65f);
                case VeilForm.Whip: return Curve(t, WhipWoundAt, 0.55f, WhipThrownAt, -0.3f);
                case VeilForm.Spear: return Curve(t, 0.2f, 0.18f, 0.45f, -0.12f);
                default: return 0f;
            }
        }

        /// <summary>Which way through depth (-1 towards the camera .. 1 away) the weapon is sweeping at
        /// <paramref name="t"/>: the spray of a hit flies on with the blow.</summary>
        public static float SweepDirection(VeilForm form, float t)
        {
            if (t < 0f) return 0f;
            const float e = 0.03f;
            float rate = (SweepTilt(form, Mathf.Min(1f, t + e)) - SweepTilt(form, Mathf.Max(0f, t - e))) / (2f * e);
            return Mathf.Clamp(rate * 0.25f, -1f, 1f);
        }

        /// <summary>Transforms a local shape point for attack progress <paramref name="t"/> (0..1).</summary>
        /// <param name="armDriven">When the weapon already follows the hero's forearm, the arm animation
        /// performs sword and whip swings, so they are not rotated here a second time.</param>
        public static Vector2 Apply(VeilForm form, Vector2 local, bool isWeaponPart, float t, bool armDriven = false)
        {
            if (!isWeaponPart || t < 0f) return local;
            Vector2 pivot = VeilFormLibrary.Hand;
            switch (form)
            {
                case VeilForm.Sword:
                    return armDriven ? local : Rotate(local, pivot, Curve(t, 0.18f, 55f, 0.55f, -105f));
                case VeilForm.Whip:
                    return armDriven ? local : Rotate(local, pivot, Curve(t, WhipWoundAt, 120f, WhipThrownAt, -6f));
                case VeilForm.Spear:
                    return local + new Vector2(SpearSlide(t), 0f);
                case VeilForm.Shield:
                {
                    // Bash: the ring bursts outwards all round the hero and whirls on faster.
                    Vector2 c = VeilFormLibrary.ShieldCenter;
                    float swell = 1f + 0.4f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                    return Rotate(c + (local - c) * swell, c, Curve(t, 0.15f, 20f, 0.6f, 140f));
                }
                case VeilForm.Bow:
                    return local + new Vector2(Curve(t, BowFullAt, -0.15f, BowLooseAt + 0.1f, 0.05f), 0f);
                default:
                    return local;
            }
        }

        /// <summary>
        /// Living rest pose: weapons breathe instead of freezing — the sword sways, the spear bobs,
        /// the whip ripples and the shield's open ring circles round the hero.
        /// </summary>
        public static Vector2 Idle(VeilForm form, Vector2 local, bool isWeaponPart, float time)
        {
            if (!isWeaponPart) return local;
            Vector2 hand = VeilFormLibrary.Hand;
            float dist = Vector2.Distance(local, hand);
            switch (form)
            {
                case VeilForm.Sword:
                    return Rotate(local, hand, Mathf.Sin(time * 1.3f) * 2.5f);
                case VeilForm.Spear:
                    return local + new Vector2(0f, Mathf.Sin(time * 1.1f - dist * 0.8f) * 0.03f * dist);
                case VeilForm.Whip:
                    return local + new Vector2(0f, Mathf.Sin(time * 3f - dist * 2.2f) * 0.07f * dist);
                case VeilForm.Shield:
                {
                    // The open ring circles round the hero, gap and all, and breathes a little.
                    Vector2 c = VeilFormLibrary.ShieldCenter;
                    Vector2 p = c + (local - c) * (1f + 0.025f * Mathf.Sin(time * 2.2f));
                    return Rotate(p, c, Mathf.Repeat(time * VeilFormLibrary.ShieldSpin, 360f));
                }
                default:
                    return local;
            }
        }

        /// <summary>How strongly each weapon turns with the forearm (a bow stays upright, a sword is the arm).</summary>
        public static float ForearmFollow(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Sword: return 1f;
                case VeilForm.Spear: return 0f;  // a spear stays level: it is aimed, the arm only pushes it
                case VeilForm.Whip: return 1f;   // the handle is the forearm; the rest lags behind (WhipChain)
                case VeilForm.Shield: return 0f; // the bubble surrounds the body, it does not swing with the arm
                case VeilForm.Bow: return 0f;    // a bow stays upright
                default: return 0f;
            }
        }

        /// <summary>How much a weapon follows the run-guard tilt while running.</summary>
        public static float CarryFactor(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Sword: return 1f;
                case VeilForm.Spear: return 0f;
                case VeilForm.Whip: return 0.5f;
                default: return 0f;
            }
        }

        /// <summary>
        /// How far the bow string is drawn (0..1) at attack progress t: once the bow has formed in the hand, the string
        /// is taken and pulled back to the chest, held a moment, loosed at <see cref="BowLooseAt"/> and it snaps
        /// straight again.
        /// </summary>
        public static float BowDraw(float t)
        {
            if (t < 0f) return 0f;
            // (the user: the drawing must be seen. Loosed at 0.22 s, the arrow left while the bow was still forming out
            // of the cloth - since v0.194 it leaves at 0.45 s, drawn over the quarter second before)
            if (t < BowLooseAt) return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BowDrawFrom, BowFullAt, t));
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BowLooseAt, BowLooseAt + 0.04f, t));
        }

        /// <summary>The bow's shot (share of its <see cref="VeilFormLibrary.AttackDuration"/>): the string is taken
        /// once the bow has formed, fully drawn, the arrow loosed.</summary>
        public const float BowDrawFrom = 0.2f, BowFullAt = 0.4f, BowLooseAt = 0.45f;

        /// <summary>How far the coiled whip has unfurled (0 coiled .. 1 out) at attack progress t: during the wind-up.</summary>
        /// (Early in it: the lash runs out behind him as the hand goes back. Paid out through the whole wind-up, the
        /// coil hung at the fist as a knot of loops for the first quarter of a second.)
        public static float WhipUncoil(float t) => t < 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, 0.16f, t));

        /// <summary>Per-node unfurling: the coil pays out from the hand towards the tip.</summary>
        public static float WhipNodeOpen(float open, float alongLash) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open * 1.6f - alongLash * 0.6f));

        /// <summary>Attack progress at which the hand is back over the shoulder (the lash laid out behind him), at which
        /// it has driven forward and stopped at arm's length, and until which the thrown lash is held taut - then it
        /// goes slack and is let fall.</summary>
        public const float WhipWoundAt = 0.24f, WhipThrownAt = 0.36f, WhipHeldTo = 0.66f;

        /// <summary>Seconds the whip's tip lags behind its handle - the loop that rolls down it.</summary>
        public const float WhipLag = 0.083f;   // (0.11 with a 0.62 s blow until v0.202: the crack stays where it is written)

        /// <summary>Attack progress at which the whip's loop reaches the tip (the crack): the stop of the hand and the
        /// loop's run down the lash after it.</summary>
        public const float WhipCrackAt = 0.54f;

        /// <summary>Attack progress at which a rising strike with the whip carries him up: once the lash has come over
        /// the top. (Leaping with the blow, as the sword does, he shot up past what was over him before the lash -
        /// wound back behind him - came round to it: it struck only when the arm snapped forward early, which made the
        /// upward lash jerk.)</summary>
        public const float WhipRiseAt = 0.45f;

        /// <summary>The way the lash is thrown from behind him, in degrees off the blow's aim: up and back for a level
        /// lash, down behind the hip for one aimed up.</summary>
        public const float WhipBack = 150f;

        /// <summary>
        /// The turn (degrees) the lash takes up at attack progress <paramref name="t"/>: the forearm's
        /// (<paramref name="forearmTurn"/>) - but as the blow begins it lies out behind him (<see cref="WhipBack"/> off
        /// the <paramref name="aim"/>) and only joins the arm as the hand arrives back there. The scarf is behind him:
        /// the lash that forms from it is thrown from there. (Following the arm from the first moment it flopped
        /// out in front of him, then was hauled back over his head for the wind-up.)
        /// </summary>
        public static float WhipLashTurn(float t, float forearmTurn, float aim)
        {
            if (t < 0f || t >= WhipWoundAt) return forearmTurn;
            return Mathf.LerpAngle(aim + WhipBack, forearmTurn, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f * WhipWoundAt, WhipWoundAt, t)));
        }

        /// <summary>
        /// The turn (degrees) the lash takes up at attack progress <paramref name="t"/> of a blow, written out as an
        /// animator would key it, the same every time: laid out behind him (<see cref="WhipBack"/> off the
        /// <paramref name="aim"/>) through the wind-up, thrown over the top during the throw, along the aim from then on
        /// - the loop rolls down it and cracks, the lash is held there and let fall ahead of him. (Taken from the
        /// forearm, as until v0.160, the lash went wherever the captured arm went - three different throws, a follow-through
        /// that swung the hand down behind the hip: every blow flew another way, and the cracked lash fell behind him.)
        /// </summary>
        public static float WhipBlowTurn(float t, float aim)
        {
            float back = WhipWindUp(aim);
            // aimed up: one great arc from behind him over his head to before him (not the shortest way round), swept
            // slower than a level throw so the arc is seen: it sets off already in the wind-up and gathers speed into
            // the throw (as a hand cracks a whip: the stop sends a loop rolling up the lash), then eases out before him.
            // (Swept in the throw alone, u², it went from lying behind him to straight up in two frames - "práskání
            // nahoru není plynulé a zase ztratilo ten oblouk"; at an even pace it was a stiff rod turned through a half
            // circle - "nemá tu eleganci biče".)
            if (aim >= WhipOverheadFrom)
            {
                if (t < 0f) return aim + WhipOverheadBack;
                float u = Mathf.InverseLerp(WhipOverheadSetOff, WhipOverheadThrownAt, t);
                float eased = u * u * (3f - 2f * u);
                eased = Mathf.Lerp(eased, u * u, 0.35f);   // (leaning to the throw: slow out of the wind-up, fast over the top)
                return aim + Mathf.Lerp(WhipOverheadBack, WhipOverheadEnd, eased);
            }
            if (t < WhipWoundAt) return back;
            float thrown = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WhipWoundAt, WhipThrownAt, t));
            return Mathf.LerpAngle(back, aim, thrown);
        }

        /// <summary>Aimed this steeply up (degrees) or more, the lash is an overhead arc (<see cref="WhipOverheadBack"/>
        /// to <see cref="WhipOverheadEnd"/>).</summary>
        public const float WhipOverheadFrom = 45f;

        /// <summary>
        /// The lash aimed up sweeps one great arc over his head: wound up behind him at shoulder height, thrown up over
        /// the top and on down before him - everything in the half circle over him is struck, a flock of crows above
        /// too (the user: "hlavně při útoku nad hlavu musí opsat hezký oblouk, aby se to dalo používat třeba na hejno
        /// vran"). Degrees off the aim. (Until v0.206 it was underhand: wound low in front of him and thrown straight
        /// up - a line over his head, not an arc.)
        /// </summary>
        public const float WhipOverheadBack = 70f, WhipOverheadEnd = -45f;   // (100 / -80 in v0.209: "nemůže to být až takový půlkruh")

        /// <summary>
        /// Blow progress by which the overhead arc is swept (from <see cref="WhipWoundAt"/>), and the share of
        /// <see cref="WhipLag"/> its lash trails the handle by: nearly straight, its whole length sweeps the half circle
        /// over him - the whip reaches further than the sword (the user: "to pole nad hlavou je malé, bič má být přece
        /// zbraň na větší vzdálenost než meč"). (With the level lash's lag and throw the loop curled it into a hook
        /// 1.5 m over his head.)
        /// </summary>
        public const float WhipOverheadThrownAt = 0.5f, WhipOverheadLagShare = 0.55f;   // (0.5 / 0.2 in v0.209: a rigid rod; 0.44 from the wound-up until v0.213)
        /// <summary>Blow progress at which the overhead arc sets off (in the wind-up, before <see cref="WhipWoundAt"/>).</summary>
        public const float WhipOverheadSetOff = 0.12f;

        /// <summary>How far (degrees) the wrist cocks the whip's stock off the forearm towards the lash.</summary>
        public const float WhipWristCock = 45f;

        /// <summary>
        /// How far (degrees) the wrist cocks the whip's stock off the forearm with the lash <paramref name="toLash"/>
        /// degrees off it: towards it, at most <see cref="WhipWristCock"/>, and less and less as the lash comes to lie
        /// right behind the forearm - none at all there, where neither way round is the nearer. (Cocked fully the short
        /// way, it flipped from -45 to +45 in a frame as the lash passed behind the forearm, the stiff lash flung 2 m
        /// with it: "práskání nahoru není plynulé".)
        /// </summary>
        public static float WhipCock(float toLash)
        {
            float off = Mathf.Abs(Mathf.DeltaAngle(0f, toLash));
            float most = off <= 90f ? WhipWristCock : WhipWristCock * Mathf.SmoothStep(1f, 0f, (off - 90f) / 90f);
            return Mathf.Sign(Mathf.DeltaAngle(0f, toLash)) * Mathf.Min(off, most);
        }

        /// <summary>Seconds the lash's tip trails its handle in a blow aimed <paramref name="aim"/>.</summary>
        public static float WhipLagFor(float aim) => aim >= WhipOverheadFrom ? WhipLag * WhipOverheadLagShare : WhipLag;

        /// <summary>
        /// Where (degrees) the lash lies at the end of the wind-up for a blow aimed <paramref name="aim"/>: up behind
        /// him (<see cref="WhipBack"/> on from the aim) for a level or a low lash, behind him at shoulder height for one
        /// aimed up (<see cref="WhipOverheadBack"/>).
        /// </summary>
        public static float WhipWindUp(float aim) => aim >= WhipOverheadFrom ? aim + WhipOverheadBack : aim + WhipBack;

        /// <summary>
        /// The turn (degrees) of the lash in the <paramref name="step"/>-th blow of a whip chain (VeilCombo), like the
        /// sword's three cuts (the user: "kombo jen opakováním stejné zbraně"): the first over the top
        /// (<see cref="WhipBlowTurn(float, float)"/>), the second underhand - wound low behind him, thrown up past the
        /// front a little over the aim - the finisher a great overhead lash, wound further round behind and brought down
        /// onto the floor ahead. Aimed up steeply, every blow is the first.
        /// </summary>
        public static float WhipBlowTurn(float t, float aim, int step)
        {
            if (step <= 0 || aim >= WhipOverheadFrom) return WhipBlowTurn(t, aim);
            var (back, end) = WhipLashes[Mathf.Clamp(step, 0, WhipLashes.Length - 1)];
            float thrown = t < WhipWoundAt ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WhipWoundAt, WhipThrownAt, t));
            // (not the shortest way round: the finisher goes up over his head, the underhand one under the hand)
            return aim + Mathf.Lerp(back, end, thrown);
        }

        /// <summary>The whip chain's lashes (<see cref="WhipBlowTurn(float, float, int)"/>): where the lash lies wound up
        /// and where it is thrown to, degrees off the aim (0 ahead, 90 up, the way through is the straight one between).</summary>
        public static readonly (float back, float end)[] WhipLashes =
        {
            (WhipBack, 0f),
            (-WhipBack, 25f),
            (WhipBack + 40f, -25f),
        };

        /// <summary>How far (m, along the aim) the spear is driven out of the hand at attack progress t.</summary>
        public static float SpearSlide(float t) => t < 0f ? 0f : Curve(t, 0.2f, -0.35f, 0.45f, 1.1f);

        /// <summary>
        /// The turn (degrees) of the spear in the <paramref name="step"/>-th blow of its chain, as the sword's three cuts:
        /// the first a straight thrust; the second from low up, its point rising through the thrust; the finisher raised
        /// high and driven down level as it reaches furthest (<see cref="SpearReach"/>). (A twirl round its middle was
        /// tried: the spear's cloth could not follow a turn that quick - the shaft broke into a V, the point dug into
        /// the floor.)
        /// </summary>
        public static float SpearTurn(float t, int step) => 0f;
        // (Since v0.204 the spear is never turned through a thrust: turned round the fist while the arm drove it level
        // (v0.201: the second from -25 up to 30, the finisher from 55 down to level), the shaft broke at the hand - the
        // user: "proč zalamuješ při útoku kopí, to přece nedává smysl". Each thrust of the chain is straight along its
        // own line instead, the arm aimed along it: SpearChainAim.)

        /// <summary>The line (degrees up from level) the <paramref name="step"/>-th thrust of a level spear chain is driven
        /// along: straight; up at a slant (under a foe's guard, up into a flier); straight again, furthest, with the
        /// longest lunge (<see cref="SpearReach"/>, HeroAttackChoreography.FinisherLunge).</summary>
        public static float SpearChainAim(int step) => step == 1 ? SpearRiseAim : 0f;

        /// <summary>How steeply (degrees) the second thrust of the spear's chain rises.</summary>
        public const float SpearRiseAim = 24f;

        /// <summary>How much further (share) the spear of the <paramref name="step"/>-th blow is driven out: the finisher's
        /// thrust reaches furthest.</summary>
        public static float SpearReach(int step) => step >= 2 ? 1.35f : 1f;

        /// <summary>
        /// How far (0..1) the wrist lays the sword's blade level along the thrust from the crouch at attack progress
        /// <paramref name="t"/>: from the draw-back to the end of the reach, then the blade comes back up into the guard.
        /// </summary>
        public static float LowThrust(float t)
            => t < 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.06f, 0.22f, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.9f, t)));

        /// <summary>Whether the whole whip follows its handle exactly at attack progress <paramref name="t"/>: from the
        /// throw until the lash has cracked and been held (a loop of 40 m/s at the tip is not something the cloth's
        /// springs can follow: left to them it was smeared into a slow arc). Before and after, it is supple.</summary>
        public static bool WhipDriven(float t) => t >= WhipWoundAt * 0.5f && t <= WhipHeldTo;

        /// <summary>
        /// Whip as a chain that propagates the handle's motion with a delay: segment k of the lash (s = 0 at the
        /// handle, 1 at the tip) points the way the handle pointed <c>s · lag</c> seconds ago. A fast swing that
        /// stops therefore rolls a loop out along the whip, and the tip moves last and fastest — the crack.
        /// Segment lengths and the rest curve come from <paramref name="rest"/>; nodes before the hand are copied.
        /// </summary>
        /// <param name="turnAgo">Handle turn (degrees) the given number of seconds ago.</param>
        public static void WhipChain(Vector2[] rest, int handIndex, System.Func<float, float> turnAgo, float lag, Vector2[] output, bool stiff = false)
        {
            int last = rest.Length - 1;
            for (int i = 0; i <= handIndex && i <= last; i++) output[i] = rest[i];
            if (handIndex >= last) return;
            // Stiff, it bends as a braided whip does: thick at the stock it turns only in a wide curve, thinner and
            // thinner towards the tip ever tighter (WhipBendRadius) - each piece goes the way the chain asks only as far
            // as the one before lets it, from the way the stock points. (Every piece free, it broke into a corner where
            // it left the stock: "je spletený tak, že u držadla je tlustý a postupně ke špičce se ztenčuje, takže se
            // přece nemůže u držadla takhle zalamovat".)
            float prev = 0f;
            bool bend = stiff && handIndex > 0;
            if (bend)
            {
                Vector2 st = rest[handIndex] - rest[handIndex - 1];
                prev = Mathf.Atan2(st.y, st.x) * Mathf.Rad2Deg;
            }
            for (int i = handIndex + 1; i <= last; i++)
            {
                Vector2 seg = rest[i] - rest[i - 1];
                float len = seg.magnitude;
                // (the first piece runs from the stock's end - turned with the forearm in a blow - to the lash's first
                // node, laid as it rests: its way is neither's, a dent of 25-35 degrees just past the stock, an S as the
                // lash came up over his head - "nepřirozený ohyb kousek od držadla". It goes the way the next one does.)
                if (stiff && i == handIndex + 1 && i < last) seg = (rest[i + 1] - rest[i]).normalized * len;
                float s = (float)(i - handIndex) / (last - handIndex);
                float a = Mathf.Atan2(seg.y, seg.x) * Mathf.Rad2Deg + turnAgo(s * lag);
                if (bend)
                {
                    float most = len / WhipBendRadius(s) * Mathf.Rad2Deg;
                    a = prev + Mathf.Clamp(Mathf.DeltaAngle(prev, a), -most, most);
                    prev = a;
                }
                a *= Mathf.Deg2Rad;
                output[i] = output[i - 1] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len;
            }
        }

        /// <summary>
        /// The tightest radius (m) the lash bends to at <paramref name="along"/> (0 at the stock, 1 at the tip): the
        /// braided thong is thick and stiff at the stock and tapers, its fall and cracker bend at a hair.
        /// </summary>
        public static float WhipBendRadius(float along)
        {
            float rest = 1f - Mathf.Clamp01(along);
            return WhipTipBend + (WhipStockBend - WhipTipBend) * rest * Mathf.Sqrt(rest);
        }

        /// <summary>
        /// How hard (per second) the whip's rod (WhipRod) is pulled towards the written lash at blow progress
        /// <paramref name="t"/>: firmly while it is wound up behind him, lightly from the throw through the crack - there
        /// the lash is the stock's to drive - and firmly again once it has cracked and is held.
        /// </summary>
        public static float WhipGuideRate(float t, float aimDegrees = 0f)
        {
            float throwing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WhipWoundAt * 0.6f, WhipWoundAt, t))
                             * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WhipCrackAt, WhipCrackAt + 0.06f, t)));
            float light = Mathf.Lerp(WhipGuideLight, WhipGuideLightOverhead, Mathf.InverseLerp(0f, 60f, aimDegrees));
            return Mathf.Lerp(WhipGuideFirm, light, throwing);
        }

        /// <summary>
        /// How far (0..1) the whip's rod is laid onto the written lash at blow progress <paramref name="t"/>: not at all
        /// until it has cracked and swung out, then wholly by the end of the hold - it is let fall from one clean curve.
        /// </summary>
        public static float WhipRodSettled(float t)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WhipCrackAt + 0.06f, WhipHeldTo - 0.02f, t));

        /// <summary>The pulls of <see cref="WhipGuideRate"/> (per second). Thrown over his head (aimed 60° up and more)
        /// the lash is led more firmly: left to itself it trailed low behind the arc, 2.9 m over his neck, not 3.5.</summary>
        public const float WhipGuideFirm = 30f, WhipGuideLight = 8f, WhipGuideLightOverhead = 30f;

        /// <summary>Tightest bend (m, radius) of the lash where it leaves the stock and at its tip.</summary>
        public const float WhipStockBend = 0.5f, WhipTipBend = 0.04f;

        /// <summary>Degrees the slack lash bends from one piece to the next as it falls from the stock: a rope's curve,
        /// not a corner.</summary>
        public const float WhipSlackBend = 16f;
        /// <summary>Seconds the lash takes to fall slack once it has cracked, and to be taken up again by the next blow.</summary>
        public const float WhipSlackTime = 0.4f, WhipTakeUpTime = 0.07f;
        /// <summary>How high (m) over the floor the lash lies on it, and from how high over it the falling lash starts
        /// to turn along it (it is laid down along the floor: no corner where it lands).</summary>
        public const float WhipOnFloor = 0.03f, WhipLandFrom = 0.7f;
        /// <summary>Degrees under the level the lash still runs as it reaches the floor: it comes down onto it. (Turned
        /// right along the floor it only ever neared it, and hung a few centimetres over it all its length.)</summary>
        public const float WhipLandAngle = 8f;

        /// <summary>
        /// The way (degrees) the slack lash wants to run at <paramref name="height"/> m over the floor, heading
        /// <paramref name="heading"/> (+1 ahead, -1 back): straight down while it is high, turning along the floor
        /// as it comes down to it - still a little down (<see cref="WhipLandAngle"/>), so it lands.
        /// </summary>
        public static float WhipHang(float height, float heading)
        {
            float land = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(height / WhipLandFrom));
            return heading >= 0f ? Mathf.Lerp(-90f, -WhipLandAngle, land) : Mathf.Lerp(-90f, -180f + WhipLandAngle, land);
        }

        /// <summary>Whether the lash hangs slack at attack progress <paramref name="t"/>: once the thrown lash has cracked
        /// and been held (<see cref="WhipHeldTo"/>), until the blow is over. Between blows it is not slack: it holds the
        /// concept's flourish in the air (VeilFormLibrary.WhipFlourish) - lying on the floor, it read as a dropped rope.</summary>
        public static bool WhipFalls(float t) => t > WhipHeldTo;

        /// <summary>How slack (0 taut .. 1 hanging) the piece of the lash at <paramref name="along"/> (0 the stock .. 1
        /// the tip) is when the whip as a whole is <paramref name="slack"/>: the tip, which nothing holds, goes first.</summary>
        public static float WhipSlackAt(float slack, float along)
            => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(slack * 1.3f - (1f - along) * 0.3f));

        /// <summary>
        /// The lash let go: it falls from the stock in a rope's curve - each piece bent a little further down than the
        /// one before, until it hangs straight - reaches the floor and lies along it, the way it was going. Blended in
        /// by <paramref name="slack"/> from the thrown lash <paramref name="lash"/>, by the pieces' ANGLES (not their
        /// places): the lash keeps its length and has no corner at any stage of the fall. (Left to the cloth's springs
        /// it stood out level in the air after the crack, and the scarf's own shape, pulling its soft end back behind
        /// his neck, crumpled it into ripples: up to 19 bends in 30 nodes.)
        /// </summary>
        /// <param name="floorAt">The floor's height under a point of the shape (null: none); a negative infinity where
        /// there is none.</param>
        /// <param name="blocked">Whether a point of the shape is inside a wall (null: never): there the lash doubles
        /// back along the floor instead of running into the stone.</param>
        public static void WhipSlack(Vector2[] lash, int handIndex, float slack, System.Func<Vector2, float> floorAt,
            System.Func<Vector2, bool> blocked, Vector2[] output)
        {
            int last = lash.Length - 1;
            for (int i = 0; i <= handIndex && i <= last; i++) output[i] = lash[i];
            if (handIndex >= last) return;
            Vector2 stock = handIndex > 0 ? lash[handIndex] - lash[handIndex - 1] : lash[handIndex + 1] - lash[handIndex];
            float hang = Mathf.Atan2(stock.y, stock.x) * Mathf.Rad2Deg;
            float heading = stock.x >= 0f ? 1f : -1f;
            bool turned = false, atWall = false, buried = false;   // (stopped by a wall: slack from there on)
            for (int i = handIndex + 1; i <= last; i++)
            {
                Vector2 seg = lash[i] - lash[i - 1];
                float len = seg.magnitude;
                if (buried)
                {
                    // (down the wall's face to its foot: the rest goes into the stone along the floor, out of sight, as
                    // the thrown lash does; at a thin wall's far side up inside it, else back - never out of it: on the
                    // floor past a pillar it lay out in sight again, the drawing keeps a whip over the floor)
                    Vector2 prev = output[i - 1], q = prev + new Vector2(heading * len, 0f);
                    if (blocked != null && !blocked(q)) q = prev + Vector2.up * len;
                    if (blocked != null && !blocked(q)) q = prev - new Vector2(heading * len, 0f);
                    if (blocked != null && !blocked(q)) q = prev;
                    output[i] = q;
                    continue;
                }
                float own = Mathf.Atan2(seg.y, seg.x) * Mathf.Rad2Deg;
                float along = (float)(i - handIndex) / (last - handIndex);
                Vector2 from = output[i - 1];
                float over = floorAt != null ? from.y - (floorAt(from) + WhipOnFloor) : float.PositiveInfinity;
                hang = Mathf.MoveTowardsAngle(hang, WhipHang(over, heading), WhipSlackBend);
                // (what a wall has stopped is slack from there on, however hard the rest was thrown)
                float angle = Mathf.LerpAngle(own, hang, turned ? 1f : WhipSlackAt(slack, along)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                if (turned) dir.x = heading * Mathf.Abs(dir.x);
                else if (Mathf.Abs(dir.x) > 0.2f) heading = Mathf.Sign(dir.x);
                Vector2 p = from + dir * len;
                if (blocked != null && blocked(p))
                {
                    // a wall: it cannot go on - it drops down the wall's face, and at its foot the rest goes into it.
                    // (Until v0.215.2 it doubled back from the foot along the floor: standing at a wall he lashed at,
                    // it broke on the floor and ran back behind him - the user: "brutalne zalomi o zem a zahne se za
                    // postavu".)
                    turned = true;
                    atWall = true;
                    p = from + Vector2.down * len;
                    hang = -90f;
                }
                else atWall = false;
                float floor = floorAt != null ? floorAt(p) + WhipOnFloor : float.NegativeInfinity;
                if (atWall && p.y < floor)
                {
                    // at the wall's foot: on into the stone along the floor
                    float drop = Mathf.Max(0f, from.y - floor);
                    p = new Vector2(from.x, from.y - Mathf.Min(drop, len));
                    output[i] = p;
                    buried = true;
                    continue;
                }
                if (p.y < floor)
                {
                    // Laid on the floor (or up a low step onto it), as far along it as the piece is long - thrown or
                    // slack: the lash never goes under the floor. (Thrown from the crouch, coming down from over his
                    // head, its far end went 8 cm under it.)
                    float rise = Mathf.Clamp(floor - from.y, -len, len);
                    float run = Mathf.Sqrt(Mathf.Max(0f, len * len - rise * rise));
                    p = new Vector2(from.x + heading * run, from.y + rise);
                    hang = heading > 0f ? 0f : 180f;   // (and on along the floor)
                }
                output[i] = p;
            }
        }

        /// <summary>The grapple ring's iron: the middle of its rim, from the ring's centre (m).</summary>
        public const float RingRim = 0.34f;
        /// <summary>The whip wound round the ring's iron: the loop's radius (m), and how far round it goes (turns).</summary>
        public const float RingWind = 0.09f, RingTurns = 0.85f;
        /// <summary>The lash on a ring: up to this share of it runs from the hand to the ring, up to the second it is
        /// wound round the iron; the rest is its end, hanging from the knot.</summary>
        public const float RopeTaut = 0.78f, RopeWound = 0.94f;
        /// <summary>How far (m) the whip's end hangs down from the knot.</summary>
        public const float RopeEnd = 0.24f;

        /// <summary>
        /// The whip lashed round a ring, at <paramref name="along"/> of its lash (0 the stock .. 1 the tip): taut from
        /// the hand to the ring's iron on his side (he hangs on it: barely a sag), wound round the iron, its end hanging
        /// from the knot (swayed <paramref name="sway"/> m by his swing).
        /// </summary>
        public static Vector2 WhipOnRing(Vector2 grip, Vector2 ring, float along, float sway)
        {
            Vector2 to = ring - grip;
            float dist = to.magnitude;
            Vector2 dir = dist > 1e-4f ? to / dist : Vector2.up;
            var side = new Vector2(-dir.y, dir.x);
            Vector2 iron = ring - dir * Mathf.Min(RingRim, 0.5f * dist);
            float turns = RingTurns * 2f * Mathf.PI;
            if (along <= RopeTaut)
            {
                float u = along / RopeTaut;
                // (it meets the loop along the loop's own line: no corner where it goes round the iron)
                // (the way it sags: down, by as much as it lies across - straight under the ring not at all. Sagging to
                // whichever side was the lower, a rope hanging still leapt 6 cm from side to side as he swayed a hair's
                // breadth either way.)
                Vector2 sag = Vector2.down - dir * Vector2.Dot(Vector2.down, dir);
                return Vector2.Lerp(grip, iron + side * RingWind, u) + sag * (Mathf.Sin(u * Mathf.PI) * 0.03f);
            }
            if (along <= RopeWound)
            {
                float w = (along - RopeTaut) / (RopeWound - RopeTaut) * turns;
                return iron + (side * Mathf.Cos(w) + dir * Mathf.Sin(w)) * RingWind;
            }
            Vector2 knot = iron + (side * Mathf.Cos(turns) + dir * Mathf.Sin(turns)) * RingWind;
            float v = (along - RopeWound) / (1f - RopeWound);
            return knot + new Vector2(sway * v * v, -RopeEnd * v);
        }

        public static Vector2 Rotate(Vector2 p, Vector2 pivot, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            Vector2 d = p - pivot;
            return pivot + new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
        }
    }
}
