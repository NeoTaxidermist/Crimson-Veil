using CrimsonVeil.Core;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// A boss's skeleton as his script drives it (v0.149: one for them all - each of the six bosses had his own copy):
    /// the hinge joints of his trunk, arms and legs (<see cref="RigJoint"/>), his hands and forearms, the finger joints
    /// a fist holds a prop between, and the hero's finger-curling (<see cref="Player.HeroHands"/>). Bones a model lacks
    /// stay null (the Reaper has no legs, the Ent no fingers); <see cref="Empty"/> when there is no model at all.
    /// </summary>
    public sealed class BossRig
    {
        public RigJoint Spine, Chest, Head, ArmL, ElbowL, ArmR, ElbowR, ThighL, KneeL, ThighR, KneeR;
        public Transform Model, HandL, HandR, LowerArmL, LowerArmR, GripL0, GripL3, GripR0, GripR3;
        public Player.HeroHands Hands;
        /// <summary>The legs' lengths, hip to knee and knee to ankle (0 without legs): the gait's measure.</summary>
        public float Thigh, Shin;
        public bool HasLegs => ThighL != null && KneeL != null && ThighR != null && KneeR != null && Thigh > 0f && Shin > 0f;
        /// <summary>One stride (two steps) of his gait: his legs' length, or <paramref name="fallback"/> without legs.</summary>
        public float GaitStride(float fallback) => HasLegs ? CreatureGait.StrideFor(Thigh + Shin) : fallback;

        /// <summary>
        /// (v0.168, the user: "mají prapodivnou chůzi ... s ohledem na to, že se pohybují po zemi") His walk with the feet
        /// planted: the legs' angles for <paramref name="phase"/> of the stride (<see cref="CreatureGait"/>), blended in by
        /// <paramref name="weight"/> over what the pose wanted, the body lowered as far as the bent legs need.
        /// </summary>
        public void Gait(float phase, float weight, ref float thighL, ref float thighR, ref float kneeL, ref float kneeR, ref float lift)
        {
            if (!HasLegs || weight <= 0f) return;
            CreatureGait.Legs(Thigh, Shin, phase, out float tL, out float kL, out float tR, out float kR, out float drop);
            weight = Mathf.Clamp01(weight);
            thighL = Mathf.Lerp(thighL, tL, weight); kneeL = Mathf.Lerp(kneeL, kL, weight);
            thighR = Mathf.Lerp(thighR, tR, weight); kneeR = Mathf.Lerp(kneeR, kR, weight);
            lift = Mathf.Lerp(lift, -drop, weight);
        }

        /// <summary>No model: every joint null, every call harmless.</summary>
        public static BossRig Empty => new BossRig();

        /// <summary>A bone of the model by name (null without it).</summary>
        public Transform Bone(string name) => Model == null ? null : RigJoint.FindDeep(Model, name);

        /// <summary>
        /// The rig of the model under <paramref name="visual"/>'s "Model". <paramref name="chestTo"/>: the bone the chest
        /// joint bends towards ("Head" for most; "Neck" for those with a neck bone between - the Ent, the Reaper).
        /// <paramref name="headOnNeck"/>: the head is the neck's joint bending to the head (the Ent), else the head bone
        /// bends about a point 0.2 above it.
        /// </summary>
        public static BossRig Build(Transform visual, string chestTo = "Head", bool headOnNeck = false)
        {
            var r = new BossRig();
            var model = visual != null ? CreatureParts.Find(visual, "Model") : null;
            if (model == null) return r;
            r.Model = model;
            Transform F(string n) => RigJoint.FindDeep(model, n);
            Vector3 up = model.up, forward = model.forward;
            Vector3 lateral = Vector3.Cross(up, forward).normalized;
            RigJoint J(string bone, string child)
            {
                var b = F(bone); var c = F(child);
                return b == null || c == null ? null : RigJoint.Create(b, lateral, () => c.position, forward);
            }
            r.Spine = J("Spine", "Chest"); r.Chest = J("Chest", chestTo);
            if (headOnNeck) r.Head = J("Neck", "Head");
            else
            {
                var h = F("Head");
                r.Head = h == null ? null : RigJoint.Create(h, lateral, () => h.position + h.up * 0.2f, forward);
            }
            r.ArmL = J("UpperArm.L", "LowerArm.L"); r.ArmR = J("UpperArm.R", "LowerArm.R");
            r.ElbowL = J("LowerArm.L", "Hand.L"); r.ElbowR = J("LowerArm.R", "Hand.R");
            r.ThighL = J("UpperLeg.L", "LowerLeg.L"); r.ThighR = J("UpperLeg.R", "LowerLeg.R");
            r.KneeL = J("LowerLeg.L", "Foot.L"); r.KneeR = J("LowerLeg.R", "Foot.R");
            Transform hip = F("UpperLeg.L"), knee = F("LowerLeg.L"), ankle = F("Foot.L");
            if (hip != null && knee != null && ankle != null)
            {
                r.Thigh = Vector3.Distance(hip.position, knee.position); r.Shin = Vector3.Distance(knee.position, ankle.position);
            }
            r.HandL = F("Hand.L"); r.HandR = F("Hand.R"); r.LowerArmL = F("LowerArm.L"); r.LowerArmR = F("LowerArm.R");
            // (the fist's grip: between the first and the last finger's middle joints)
            r.GripL0 = F("Finger.L.0.1"); r.GripL3 = F("Finger.L.3.1"); r.GripR0 = F("Finger.R.0.1"); r.GripR3 = F("Finger.R.3.1");
            for (int i = 0; i < 4; i++) { r.fingersL[i] = F($"Finger.L.{i}.0"); r.fingersR[i] = F($"Finger.R.{i}.0"); }
            r.restFingersL = RestOf(r.fingersL); r.restFingersR = RestOf(r.fingersR);
            r.fistL = FistOf(r.HandL, F("Finger.L.0.0"), F("Finger.L.3.0"), F("Finger.L.1.0"));
            r.fistR = FistOf(r.HandR, F("Finger.R.0.0"), F("Finger.R.3.0"), F("Finger.R.1.0"));
            if (r.HandL != null) r.restHandL = r.HandL.localRotation;
            if (r.HandR != null) r.restHandR = r.HandR.localRotation;
            if (r.LowerArmL != null) { r.restLowerL = r.LowerArmL.localRotation; if (r.LowerArmL.parent != null) r.restUpperL = r.LowerArmL.parent.localRotation; }
            if (r.LowerArmR != null) { r.restLowerR = r.LowerArmR.localRotation; if (r.LowerArmR.parent != null) r.restUpperR = r.LowerArmR.parent.localRotation; }
            var hips = F("Hips");
            if (hips != null)
            {
                var hh = new Player.HeroHands(model, hips);
                if (hh.IsReady) r.Hands = hh;
            }
            return r;
        }

        // ---- the fist (v0.216.0, the user: "řezník drží ten sekáček prapodivně ... obecně ty zbraně v rukou jsou divné") ----
        // A haft lay on along the forearm, like a stick glued on as the arm runs on. A fist holds it across: it runs
        // through the curled fingers from the little finger out past the thumb, the edge towards the knuckles - and it
        // turns with the wrist.

        Quaternion? fistL, fistR;
        Quaternion restHandL = Quaternion.identity, restHandR = Quaternion.identity;
        Quaternion restLowerL = Quaternion.identity, restLowerR = Quaternion.identity, restUpperL = Quaternion.identity, restUpperR = Quaternion.identity;

        /// <summary>The fist's frame in the hand's own axes: up the haft (little finger to index, out past the thumb),
        /// forward where the knuckles face (wrist to the middle finger's root). Null without the finger bones.</summary>
        static Quaternion? FistOf(Transform hand, Transform index, Transform little, Transform middle)
        {
            if (hand == null || index == null || little == null || middle == null) return null;
            Vector3 haft = index.position - little.position, knuckles = middle.position - hand.position;
            if (haft.sqrMagnitude < 1e-8f) return null;
            knuckles = Vector3.ProjectOnPlane(knuckles, haft.normalized);
            if (knuckles.sqrMagnitude < 1e-8f) return null;
            return Quaternion.Inverse(hand.rotation) * Quaternion.LookRotation(knuckles.normalized, haft.normalized);
        }

        /// <summary>Whether this hand closes as a fist round a haft (it has the finger bones).</summary>
        public bool HasFist(Transform hand) => (hand == HandL ? fistL : hand == HandR ? fistR : null) != null;

        /// <summary>The fist's frame now: up the haft, forward to the knuckles (the hand's own turn without fingers).</summary>
        public Quaternion Fist(Transform hand)
        {
            var f = hand == HandL ? fistL : hand == HandR ? fistR : null;
            return hand.rotation * (f ?? Quaternion.identity);
        }

        /// <summary>
        /// The wrist: the hand back at its rest on the forearm, turned round the forearm by <paramref name="twist"/>
        /// (degrees), then bent by <paramref name="cock"/> in the haft's plane - + tips what it holds towards its edge
        /// (the blow follows through), - cocks it back (the swing is loaded).
        /// </summary>
        public void Wrist(Transform hand, Transform forearm, float twist, float cock)
        {
            if (hand == null) return;
            hand.localRotation = hand == HandL ? restHandL : restHandR;
            if (forearm != null)
            {
                Vector3 along = hand.position - forearm.position;
                if (along.sqrMagnitude > 1e-8f) hand.rotation = Quaternion.AngleAxis(twist, along.normalized) * hand.rotation;
            }
            hand.rotation = Quaternion.AngleAxis(cock, Fist(hand) * Vector3.right) * hand.rotation;
        }

        /// <summary>Where a fist holds a prop: in the middle of the curled fingers, not at the wrist (from there a prop
        /// floated beside the hand).</summary>
        public Vector3 Grip(Transform hand)
        {
            Transform f0 = hand == HandL ? GripL0 : GripR0, f3 = hand == HandL ? GripL3 : GripR3;
            if (f0 == null || f3 == null) return hand.position;
            if (GripAtKnuckles > 0f && f0.parent != null && f3.parent != null)
            {
                Vector3 k0 = f0.parent.position, k3 = f3.parent.position, knuckles = Vector3.Lerp(k0, k3, 0.5f);
                Vector3 along = ((f0.position - k0).normalized + (f3.position - k3).normalized).normalized;
                // (on the palm's side of the first bones - the side the fingers curl to: along them the haft ran
                // through the fingers themselves)
                Vector3 palm = Vector3.ProjectOnPlane(Vector3.Lerp(Curl(f0), Curl(f3), 0.5f) - knuckles, along);
                palm = palm.sqrMagnitude > 1e-8f ? palm.normalized : Vector3.zero;
                return knuckles + along * (GripAtKnuckles * 0.75f) + palm * GripAtKnuckles;
            }
            if (GripInCurl) return Vector3.Lerp(Curl(f0), Curl(f3), 0.5f);
            return Vector3.Lerp(f0.position, f3.position, 0.5f);
        }

        /// <summary>(v0.217.1, the user: "pořád nesedí v ruce") The grip inside the curled fingers, not on their middle
        /// joints: long claws (the Reaper's, 0.2 m) closed round a snath run through those joints, and their tips stood
        /// 0.1 m off it - the haft lay through the fingers, the claw open beside it.</summary>
        public bool GripInCurl;

        /// <summary>(v0.218.2, the Jester) The grip just past the knuckles, this far out along the fingers' first bones
        /// (0 = off) - the fingers are then closed round it (<see cref="CloseFingers"/>). His long claws are modelled
        /// nearly straight: the middle of their "curl" lay out by the fingertips, 0.47 m from the wrist, and he held his
        /// marotte by them.</summary>
        public float GripAtKnuckles;

        // ---- the closed fist (v0.218.2, the user: "vyřeš, co nesedí" - the Jester held his marotte by his fingertips) ----
        // Long modelled claws are curled into a loose loop (the Jester's 0.35 m fingers 8-15 cm round a haft 3 cm thick):
        // its middle on the haft, the haft still only lay in the open claw. Each finger is closed round it, joint by joint.

        /// <summary>(v0.218.3) The fingers of a hand that holds something, this size of their modelled length (the
        /// Jester's: bones 13-15 cm long could only loop round a haft 9 cm off it - a claw beside it, not a fist).</summary>
        public float GripFingerScale = 1f;

        readonly Transform[] fingersL = new Transform[4], fingersR = new Transform[4];
        Quaternion[][] restFingersL, restFingersR;

        static Quaternion[][] RestOf(Transform[] roots)
        {
            var rest = new Quaternion[roots.Length][];
            for (int i = 0; i < roots.Length; i++)
            {
                var chain = new System.Collections.Generic.List<Quaternion>();
                for (var t = roots[i]; t != null && chain.Count < 3; t = t.childCount > 0 ? t.GetChild(0) : null) chain.Add(t.localRotation);
                rest[i] = chain.ToArray();
            }
            return rest;
        }

        /// <summary>The hand's fingers back to their modelled curl (before the grip is read from them).</summary>
        public void OpenFingers(Transform hand)
        {
            Transform[] roots = hand == HandL ? fingersL : hand == HandR ? fingersR : null;
            var rest = hand == HandL ? restFingersL : restFingersR;
            if (roots == null || rest == null) return;
            for (int i = 0; i < roots.Length; i++)
            {
                int k = 0;
                for (var t = roots[i]; t != null && k < rest[i].Length; t = t.childCount > 0 ? t.GetChild(0) : null) t.localRotation = rest[i][k++];
            }
        }

        /// <summary>
        /// Closes the hand's fingers round a haft: the line through <paramref name="grip"/> along <paramref name="axis"/>,
        /// each joint turned so the next one (and the tip) comes to <paramref name="radius"/> off that line - in, where
        /// the loop stood open round it, and out, where a finger ran through it.
        /// </summary>
        /// <summary>(v0.225.0) The most a finger joint is turned, degrees, past the fist's own curl to close on a haft.</summary>
        public const float WrapMost = 35f;

        public void CloseFingers(Transform hand, Vector3 grip, Vector3 axis, float radius)
        {
            Transform[] roots = hand == HandL ? fingersL : hand == HandR ? fingersR : null;
            if (roots == null || axis.sqrMagnitude < 1e-8f) return;
            axis.Normalize();
            if (GripFingerScale != 1f)
                foreach (var r in roots) if (r != null) r.localScale = Vector3.one * GripFingerScale;
            for (int i = 0; i < roots.Length; i++)
            {
                var j0 = roots[i];
                if (j0 == null || j0.childCount == 0) continue;
                var j1 = j0.GetChild(0);
                var j2 = j1.childCount > 0 ? j1.GetChild(0) : null;
                if (j2 == null) continue;
                Transform tipBone = j2.childCount > 0 ? j2.GetChild(0) : null;
                Quaternion s0 = j0.localRotation, s1 = j1.localRotation, s2 = j2.localRotation;
                for (int pass = 0; pass < 2; pass++)
                {
                    Wrap(j0, j1.position, grip, axis, radius);
                    Wrap(j1, j2.position, grip, axis, radius);
                    Vector3 tip = tipBone != null ? tipBone.position : j2.position + (j2.position - j1.position);
                    Wrap(j2, tip, grip, axis, radius);
                }
                // (v0.225.0, the user: "to nejsou ruce ale pahýly") a joint goes only so far past the fist's curl - wrapped
                // freely round the haft the fingers bent 170 deg, folded back through the hand into a stump
                j0.localRotation = Quaternion.RotateTowards(s0, j0.localRotation, WrapMost);
                j1.localRotation = Quaternion.RotateTowards(s1, j1.localRotation, WrapMost);
                j2.localRotation = Quaternion.RotateTowards(s2, j2.localRotation, WrapMost);
            }
        }

        /// <summary>(v0.218.3) The hand's fingers closed round what it holds by <paramref name="handle"/> (the line of its
        /// haft) - the bosses' captured fists closed on air beside the haft, or it ran through their middle joints.</summary>
        public void CloseOn(Transform hand, Transform prop, in HeldProp.Handle handle, float radius)
        {
            if (hand == null || prop == null || !handle.found) return;
            SpreadTwist(hand);
            CloseFingers(hand, prop.TransformPoint(handle.grip), prop.TransformDirection(handle.haft), radius);
        }

        /// <summary>(v0.225.0) How much of a hand's turn on the forearm the forearm takes (as the forearm's two bones turn
        /// over each other), the wrist the rest.</summary>
        public const float ForearmTwistShare = 0.6f;

        /// <summary>(v0.225.0, the user: "to nejsou ruce ale pahýly") The hand's turn about the forearm, against its rest,
        /// shared with the forearm - the hand stays where it is, its weapon with it. Turned the whole way at the wrist (a
        /// haft aimed by the fist, 100-130 deg) the skin there was wrung into a spiral.</summary>
        public void SpreadTwist(Transform hand)
        {
            if (hand == null || hand.parent == null) return;
            Transform lower = hand.parent;
            Quaternion restLocal = hand == HandL ? restHandL : hand == HandR ? restHandR : hand.localRotation;
            Vector3 along = hand.localPosition;
            if (along.sqrMagnitude < 1e-10f) return;
            Quaternion delta = Quaternion.Inverse(restLocal) * hand.localRotation;
            Vector3 axis = (Quaternion.Inverse(restLocal) * along).normalized;
            float dot = delta.x * axis.x + delta.y * axis.y + delta.z * axis.z;
            float angle = 2f * Mathf.Atan2(dot, delta.w) * Mathf.Rad2Deg;
            if (angle > 180f) angle -= 360f; else if (angle < -180f) angle += 360f;
            if (Mathf.Abs(angle) < 1f) return;
            Quaternion world = hand.rotation;
            Vector3 axisWorld = (hand.position - lower.position).normalized;
            lower.rotation = Quaternion.AngleAxis(angle * ForearmTwistShare, axisWorld) * lower.rotation;
            hand.rotation = world;
            BalanceArmTwist(hand);
        }

        /// <summary>(v0.228.0) The most a forearm turns about itself against the upper arm, degrees (its two bones turn
        /// over each other only so far).</summary>
        public const float ForearmTwistMost = 70f;
        /// <summary>(v0.228.0) The most the upper arm turns about itself in the shoulder, and the hand about the forearm at
        /// the wrist, when they take what the forearm may not, degrees.</summary>
        public const float UpperArmTwistMost = 80f, WristTwistMost = 60f;
        /// <summary>(v0.228.0) Off only to show the arms as they were turned before, side by side.</summary>
        public static bool BalanceTwist = true;

        /// <summary>The turn of a bone about its own length (towards <paramref name="childLocal"/>, its child's place in it)
        /// against its rest, degrees.</summary>
        public static float TwistOf(Quaternion local, Quaternion rest, Vector3 childLocal)
        {
            if (childLocal.sqrMagnitude < 1e-10f) return 0f;
            Quaternion d = Quaternion.Inverse(rest) * local;
            Vector3 a = childLocal.normalized;
            float t = 2f * Mathf.Atan2(d.x * a.x + d.y * a.y + d.z * a.z, d.w) * Mathf.Rad2Deg;
            if (t > 180f) t -= 360f; else if (t < -180f) t += 360f;
            return t;
        }

        /// <summary>The forearm's turn about itself, against its rest (for tests).</summary>
        public float ForearmTwist(Transform hand)
        {
            if (hand == null || hand.parent == null || (hand != HandL && hand != HandR)) return 0f;
            return TwistOf(hand.parent.localRotation, hand == HandL ? restLowerL : restLowerR, hand.localPosition);
        }

        /// <summary>(v0.228.0, the user: "zase je skrz ty ruce vidět... divně gumově ohnuté") What the forearm turns about
        /// itself past <see cref="ForearmTwistMost"/> is taken by the upper arm in the shoulder, then by the wrist - the
        /// elbow, the forearm's line and the fist (and what it holds) stay where they are in the world. The Butcher's
        /// raised cleaver turned his forearm 161 deg on the upper arm, and with no bone between, the skin round the elbow was
        /// wrung into a thin twisted strip.</summary>
        public void BalanceArmTwist(Transform hand)
        {
            if (!BalanceTwist || hand == null || (hand != HandL && hand != HandR)) return;
            Transform lower = hand.parent, upper = lower != null ? lower.parent : null;
            if (lower == null || upper == null) return;
            bool left = hand == HandL;
            Quaternion rLower = left ? restLowerL : restLowerR, rUpper = left ? restUpperL : restUpperR, rHand = left ? restHandL : restHandR;
            Quaternion handW = hand.rotation;
            // 1. the shoulder: the upper arm turned about itself, the forearm kept as it lies (a straight arm's forearm then
            //    turns the less on it; bent, partly - so twice)
            for (int k = 0; k < 2; k++)
            {
                float tf = TwistOf(lower.localRotation, rLower, hand.localPosition);
                float excess = tf - Mathf.Clamp(tf, -ForearmTwistMost, ForearmTwistMost);
                if (Mathf.Abs(excess) < 0.5f) break;
                float tu = TwistOf(upper.localRotation, rUpper, lower.localPosition);
                float give = Mathf.Clamp(tu + excess, -UpperArmTwistMost, UpperArmTwistMost) - tu;
                if (Mathf.Abs(give) < 0.5f) break;
                Quaternion lowerW = lower.rotation;
                Vector3 ua = lower.position - upper.position;
                if (ua.sqrMagnitude < 1e-8f) break;
                upper.rotation = Quaternion.AngleAxis(give, ua.normalized) * upper.rotation;
                lower.rotation = lowerW;
                hand.rotation = handW;
            }
            // 2. the wrist: the forearm turned back about itself, the fist kept
            {
                float tf = TwistOf(lower.localRotation, rLower, hand.localPosition);
                float excess = tf - Mathf.Clamp(tf, -ForearmTwistMost, ForearmTwistMost);
                if (Mathf.Abs(excess) >= 0.5f)
                {
                    Vector3 fa = hand.position - lower.position;
                    if (fa.sqrMagnitude > 1e-8f)
                    {
                        // the hand's turn about the forearm rises by what the forearm gives: no further than WristTwistMost
                        float th = TwistOf(hand.localRotation, rHand, Quaternion.Inverse(rHand) * hand.localPosition);
                        float give = Mathf.Clamp(th + excess, -WristTwistMost, WristTwistMost) - th;
                        if (Mathf.Sign(give) != Mathf.Sign(excess)) give = 0f;
                        if (Mathf.Abs(give) >= 0.5f)
                        {
                            lower.rotation = Quaternion.AngleAxis(-give, fa.normalized) * lower.rotation;
                            hand.rotation = handW;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Bends a joint (in the plane of its bone and the haft) so the point it carries comes as near
        /// <paramref name="radius"/> off the haft's line as it can - never inside it. (Turned straight at a point on the
        /// haft, a bone longer than the way to it ran through the haft and stood out on the far side.)
        /// </summary>
        static void Wrap(Transform joint, Vector3 end, Vector3 grip, Vector3 axis, float radius)
        {
            Vector3 bone = end - joint.position;
            if (bone.sqrMagnitude < 1e-10f) return;
            Vector3 jOn = grip + axis * Vector3.Dot(joint.position - grip, axis);
            // (two ways to bend: towards the haft, and round it - about a line along the haft. A bone pointing straight at
            // the haft has no "towards": bent only that way the Butcher's fingers stayed run through it)
            Vector3 toward = Vector3.Cross(bone, jOn - joint.position);
            float best = Off(end, grip, axis, radius), bestDeg = 0f;
            Vector3 bestHinge = axis;
            for (int h = 0; h < 2; h++)
            {
                Vector3 hinge = h == 0 ? toward : axis;
                if (hinge.sqrMagnitude < 1e-8f) continue;
                hinge.Normalize();
                for (float deg = -100f; deg <= 100f; deg += 4f)
                {
                    Vector3 e = joint.position + Quaternion.AngleAxis(deg, hinge) * bone;
                    float f = Off(e, grip, axis, radius) + Mathf.Abs(deg) * 1e-4f;   // (of two as good, the smaller bend)
                    if (f < best - 1e-6f) { best = f; bestDeg = deg; bestHinge = hinge; }
                }
            }
            if (bestDeg != 0f) joint.rotation = Quaternion.AngleAxis(bestDeg, bestHinge) * joint.rotation;
        }

        /// <summary>How far a point lies from the haft's skin (four times as bad inside it).</summary>
        static float Off(Vector3 p, Vector3 grip, Vector3 axis, float radius)
        {
            float r = Vector3.Cross(p - grip, axis).magnitude - radius;
            return r < 0f ? -4f * r : r;
        }

        /// <summary>The middle of a curled finger's loop: its root, middle joint, last joint and tip.</summary>
        static Vector3 Curl(Transform mid)
        {
            Transform root = mid.parent, last = mid.childCount > 0 ? mid.GetChild(0) : null;
            if (root == null || last == null) return mid.position;
            Vector3 tip = last.childCount > 0 ? last.GetChild(0).position : last.position + (last.position - mid.position);
            return (root.position + mid.position + last.position + tip) * 0.25f;
        }
    }

    /// <summary>
    /// A walk with the feet planted (v0.168): each foot stands still on the ground through half the stride (it goes back
    /// under the body exactly as fast as the body goes on - the stride is counted by the distance walked) and is carried
    /// forward, lifted, through the other half; the thigh and knee angles reach the foot (two bones, in the walk's plane),
    /// the body a little lowered so the legs never stretch past their length. Angles as the bosses' joints take them:
    /// a thigh + forward, a knee + bent.
    /// </summary>
    public static class CreatureGait
    {
        /// <summary>A stride (two steps) in legs' lengths; the body lowered by this share of a leg; a foot lifted so high.</summary>
        public const float StrideShare = 1.1f, Crouch = 0.04f, LiftShare = 0.12f;

        public static float StrideFor(float leg) => StrideShare * leg;

        /// <summary>Where a foot is at <paramref name="phase"/> of the stride: ahead of the hip (+) and lifted (0..1).</summary>
        public static void Foot(float phase, float stride, out float forward, out float lifted)
        {
            phase = Mathf.Repeat(phase, 1f);
            if (phase < 0.5f) { forward = stride * (0.25f - phase); lifted = 0f; }
            else
            {
                float s = (phase - 0.5f) * 2f;
                forward = stride * (-0.25f + 0.5f * Mathf.SmoothStep(0f, 1f, s));
                lifted = Mathf.Sin(s * Mathf.PI);
            }
        }

        /// <summary>A two-bone leg reaching a foot <paramref name="forward"/> of the hip and <paramref name="down"/> below it.</summary>
        public static void Leg(float thigh, float shin, float forward, float down, out float thighDeg, out float kneeDeg)
        {
            float d = Mathf.Min(Mathf.Sqrt(forward * forward + down * down), (thigh + shin) * 0.9999f);
            float aim = Mathf.Atan2(forward, down);
            float cosKnee = Mathf.Clamp((thigh * thigh + shin * shin - d * d) / (2f * thigh * shin), -1f, 1f);
            float cosHip = Mathf.Clamp((thigh * thigh + d * d - shin * shin) / (2f * thigh * d), -1f, 1f);
            kneeDeg = 180f - Mathf.Acos(cosKnee) * Mathf.Rad2Deg;
            thighDeg = (aim + Mathf.Acos(cosHip)) * Mathf.Rad2Deg;
        }

        /// <summary>Both legs at <paramref name="phase"/> (the right half a stride behind the left) and how far the body drops.</summary>
        public static void Legs(float thigh, float shin, float phase, out float thighL, out float kneeL, out float thighR, out float kneeR, out float drop)
        {
            float leg = thigh + shin, stride = StrideFor(leg);
            drop = Crouch * leg;
            float down = leg - drop;
            Foot(phase, stride, out float fL, out float hL);
            Foot(phase + 0.5f, stride, out float fR, out float hR);
            Leg(thigh, shin, fL, down - hL * LiftShare * leg, out thighL, out kneeL);
            Leg(thigh, shin, fR, down - hR * LiftShare * leg, out thighR, out kneeR);
        }
    }

    /// <summary>A prop held in a boss's fist (v0.149, shared): its axes from its own mesh, and laying it along a direction.</summary>
    public static class HeldProp
    {
        /// <summary>
        /// The prop's length in its own axes: its longest extent. <paramref name="signed"/>: pointing to the side its
        /// bounds lie (a haft running on from the grip one way); else always +.
        /// </summary>
        public static Vector3 LongAxis(Transform t, bool signed = true)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return Vector3.up;
            var b = mf.sharedMesh.bounds;
            var e = b.extents;
            int k = e.x >= e.y && e.x >= e.z ? 0 : (e.y >= e.z ? 1 : 2);
            var axis = Vector3.zero; axis[k] = signed && b.center[k] < 0f ? -1f : 1f;
            return axis;
        }

        /// <summary>Where a blade runs out from its haft in the prop's own axes: its second longest extent, to the side its
        /// bounds lie. (The import keeps Blender's axes in the mesh: a fixed "back" can lie along the haft itself.)</summary>
        public static Vector3 BladeAxis(Transform t, Vector3 haft)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return Vector3.back;
            var b = mf.sharedMesh.bounds;
            int best = -1;
            for (int i = 0; i < 3; i++)
                if (Mathf.Abs(haft[i]) < 0.5f && (best < 0 || b.extents[i] > b.extents[best])) best = i;
            var axis = Vector3.zero; axis[best] = b.center[best] < 0f ? -1f : 1f;
            return axis;
        }

        /// <summary>
        /// (v0.168, the user: "útoky nepřátel procházejí až do podlahy") A prop held at <paramref name="grip"/> never
        /// reaches more than <paramref name="allow"/> below the floor (<paramref name="floorY"/>): where its lowest corner
        /// would, it is turned about the grip just far enough to rest on the floor. A blade meant to bite into the floor
        /// passes a larger <paramref name="allow"/>.
        /// </summary>
        public static void KeepAbove(Transform prop, Vector3 grip, float floorY, float allow = 0.02f)
        {
            var mf = prop != null ? prop.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) return;
            var b = mf.sharedMesh.bounds;
            for (int pass = 0; pass < 2; pass++)
            {
                Vector3 low = Vector3.zero; float lowY = float.MaxValue;
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var w = prop.TransformPoint(c);
                    if (w.y < lowY) { lowY = w.y; low = w; }
                }
                float limit = floorY - allow;
                if (lowY >= limit) return;
                Vector3 v = low - grip;
                float reach = v.magnitude;
                if (reach < 1e-4f) return;
                // the same reach from the grip, its end raised to the floor (or level with the grip if that is lower still)
                float y = Mathf.Max(limit - grip.y, -reach * 0.999f);
                var flat = new Vector3(v.x, 0f, v.z);
                if (flat.sqrMagnitude < 1e-8f) flat = Vector3.right;
                Vector3 want = flat.normalized * Mathf.Sqrt(Mathf.Max(0f, reach * reach - y * y)) + Vector3.up * y;
                var q = Quaternion.FromToRotation(v, want);
                prop.SetPositionAndRotation(grip + q * (prop.position - grip), q * prop.rotation);
            }
        }

        /// <summary>
        /// (v0.216.1, the user: "vždyť ho ale nedrží za držadlo a chybí mu kus ruky") Where a prop is held, measured from
        /// its own mesh: the handle is the end whose cross-section stays narrow (a cleaver's grip beyond its broad
        /// blade, a hook's shank beyond its curve). The fist closed at the handle's middle - the prop's origin lay in the
        /// blade, the fist held the blade and the blade swallowed the fist and half the forearm.
        /// </summary>
        [System.Serializable]
        public struct Handle
        {
            /// <summary>The handle's middle, in the prop's own space.</summary>
            public Vector3 grip;
            /// <summary>From the handle towards the head (unit, the prop's own space).</summary>
            public Vector3 haft;
            /// <summary>Where the head reaches further from the handle's line, square to the haft (the cleaver's edge).</summary>
            public Vector3 edge;
            public bool found;
        }

        static readonly System.Collections.Generic.Dictionary<Mesh, Handle> handles = new System.Collections.Generic.Dictionary<Mesh, Handle>();

        /// <summary>The prop's handle (cached per mesh; <see cref="Handle.found"/> false without a mesh or a narrow end).</summary>
        public static Handle HandleOf(Transform t, bool nearButt = false, float gripShare = 0f)
        {
            var mf = t != null ? t.GetComponent<MeshFilter>() : null;
            var mesh = mf != null ? mf.sharedMesh : null;
            if (mesh == null) return default;
            if (!nearButt && handles.TryGetValue(mesh, out var known)) return known;
            // (v0.216.2) in play - in the game - an imported model's vertices cannot be read: measured when the prefab is built
            if (!mesh.isReadable && Application.isPlaying) return default;
            var h = MeasureHandle(mesh.vertices, mesh.triangles, mesh.bounds, nearButt, gripShare);
            if (!nearButt) handles[mesh] = h;
            return h;
        }

        /// <summary>A narrow end's bins are under this share of the widest cross-section.</summary>
        public const float HandleNarrow = 0.65f;
        /// <summary>(v0.216.7) How far up a long haft the fist holds it, a share of the whole length from the butt.</summary>
        public const float LongHaftGrip = 0.16f;
        const int Bins = 24;

        /// <summary>The handle from the mesh's surface (sampled evenly over its triangles, so a broad flat blade of a few
        /// big triangles counts as broad), cut into slices along its length.</summary>
        public static Handle MeasureHandle(Vector3[] v, int[] tri, Bounds b, bool nearButt = false, float gripShare = 0f)
        {
            var e = b.extents;
            int k = e.x >= e.y && e.x >= e.z ? 0 : (e.y >= e.z ? 1 : 2), a1 = (k + 1) % 3, a2 = (k + 2) % 3;
            var lo1 = new float[Bins]; var hi1 = new float[Bins]; var lo2 = new float[Bins]; var hi2 = new float[Bins];
            for (int i = 0; i < Bins; i++) { lo1[i] = lo2[i] = float.MaxValue; hi1[i] = hi2[i] = float.MinValue; }
            float len = Mathf.Max(1e-5f, b.size[k]);
            uint seed = 12345u;
            float Rand() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 16777216f; }
            var pts = new System.Collections.Generic.List<Vector3>(24000);
            float total = 0f;
            for (int i = 0; i + 2 < tri.Length; i += 3) total += Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]).magnitude;
            float per = 40000f / Mathf.Max(1e-6f, total);   // (about 20 000 points over the whole surface)
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                Vector3 A = v[tri[i]], B = v[tri[i + 1]], C = v[tri[i + 2]];
                int n = Mathf.Clamp(Mathf.CeilToInt(Vector3.Cross(B - A, C - A).magnitude * per), 1, 400);
                for (int j = 0; j < n; j++)
                {
                    float r1 = Rand(), r2 = Rand();
                    if (r1 + r2 > 1f) { r1 = 1f - r1; r2 = 1f - r2; }
                    var p = A + (B - A) * r1 + (C - A) * r2;
                    pts.Add(p);
                    int bin = Mathf.Clamp((int)((p[k] - b.min[k]) / len * Bins), 0, Bins - 1);
                    lo1[bin] = Mathf.Min(lo1[bin], p[a1]); hi1[bin] = Mathf.Max(hi1[bin], p[a1]);
                    lo2[bin] = Mathf.Min(lo2[bin], p[a2]); hi2[bin] = Mathf.Max(hi2[bin], p[a2]);
                }
            }
            var width = new float[Bins];
            float widest = 0f;
            for (int i = 0; i < Bins; i++)
            {
                width[i] = hi1[i] >= lo1[i] ? Mathf.Max(hi1[i] - lo1[i], hi2[i] - lo2[i]) : 0f;
                widest = Mathf.Max(widest, width[i]);
            }
            int Run(int from, int step)
            {
                int r = 0;
                for (int i = from; i >= 0 && i < Bins && width[i] > 0f && width[i] < HandleNarrow * widest; i += step) r++;
                return r;
            }
            int low = Run(0, 1), high = Run(Bins - 1, -1);
            var h = new Handle();
            if (Mathf.Max(low, high) < 2) return h;
            bool atHigh = high >= low;
            int run = atHigh ? high : low, first = atHigh ? Bins - run : 0, last = first + run - 1;
            // the handle's line: its slices' middles
            float m1 = 0f, m2 = 0f;
            for (int i = first; i <= last; i++) { m1 += (lo1[i] + hi1[i]) * 0.5f; m2 += (lo2[i] + hi2[i]) * 0.5f; }
            m1 /= run; m2 /= run;
            h.grip[k] = b.min[k] + (first + last + 1) * 0.5f / Bins * len;
            // (v0.216.7, <paramref name="nearButt"/>) a long haft swung by its end - the Executioner's axe, two metres of
            // it - is held near its butt, not in its middle (held there, half the haft stuck out behind the fist): at most
            // LongHaftGrip of the length from the butt
            float runLen = run / (float)Bins * len;
            if (nearButt && runLen * 0.5f > LongHaftGrip * len)
            {
                float butt = atHigh ? b.max[k] : b.min[k];
                h.grip[k] = butt + (atHigh ? -1f : 1f) * LongHaftGrip * len;
            }
            h.grip[a1] = m1; h.grip[a2] = m2;
            h.haft = Vector3.zero; h.haft[k] = atHigh ? -1f : 1f;
            // (v0.217.1, the user: "kosa není meč. Ať to drží v ruce a ještě tak třetina násady kouká za rukou") a long
            // bent snath held a given share of the whole length up from its butt: the fist on the snath's own line there
            // (its slice's middle, not the run's mean) and the haft along the snath's slope (a line fitted through its
            // slices' middles)
            if (nearButt && gripShare > 0f)
            {
                float butt = atHigh ? b.max[k] : b.min[k];
                h.grip[k] = butt + (atHigh ? -1f : 1f) * gripShare * len;
                int gb = Mathf.Clamp((int)((h.grip[k] - b.min[k]) / len * Bins), first, last);
                if (hi1[gb] >= lo1[gb]) { h.grip[a1] = (lo1[gb] + hi1[gb]) * 0.5f; h.grip[a2] = (lo2[gb] + hi2[gb]) * 0.5f; }
                float sx = 0f, sxx = 0f, s1 = 0f, sx1 = 0f, s2 = 0f, sx2 = 0f; int cnt = 0;
                for (int i = first; i <= last; i++)
                {
                    if (hi1[i] < lo1[i]) continue;
                    float x = b.min[k] + (i + 0.5f) / Bins * len, c1 = (lo1[i] + hi1[i]) * 0.5f, c2 = (lo2[i] + hi2[i]) * 0.5f;
                    sx += x; sxx += x * x; s1 += c1; sx1 += x * c1; s2 += c2; sx2 += x * c2; cnt++;
                }
                float den = cnt * sxx - sx * sx;
                if (cnt >= 3 && Mathf.Abs(den) > 1e-8f)
                {
                    var dir = Vector3.zero; dir[k] = 1f; dir[a1] = (cnt * sx1 - sx * s1) / den; dir[a2] = (cnt * sx2 - sx * s2) / den;
                    h.haft = (atHigh ? -dir : dir).normalized;
                }
            }
            // the edge: the head's side that reaches further from the handle's line (in the broader of the two axes)
            float up1 = 0f, dn1 = 0f, up2 = 0f, dn2 = 0f;
            for (int i = 0; i < Bins; i++)
            {
                if (i >= first && i <= last || hi1[i] < lo1[i]) continue;
                up1 = Mathf.Max(up1, hi1[i] - m1); dn1 = Mathf.Max(dn1, m1 - lo1[i]);
                up2 = Mathf.Max(up2, hi2[i] - m2); dn2 = Mathf.Max(dn2, m2 - lo2[i]);
            }
            h.edge = Vector3.zero;
            bool along1 = up1 + dn1 >= up2 + dn2;
            int ax = along1 ? a1 : a2, ox = along1 ? a2 : a1;
            float up = along1 ? up1 : up2, dn = along1 ? dn1 : dn2, mid = along1 ? m1 : m2;
            float sign = dn > up ? -1f : 1f;
            // (v0.216.6, the user: "vždyť ten nahoře je dobře, ostřím dopředu, a ten spodní blbě") a head reaching about as
            // far either side of the handle - the Butcher's cleaver, its handle in the middle of the blade's height: 0.31 m
            // against 0.32 m - is told by which side is thin: the edge is ground to nothing, the back is thick (0.001 m
            // against 0.048 m). By its reach alone the back was taken for the edge.
            if (Mathf.Min(up, dn) > 0.8f * Mathf.Max(up, dn))
            {
                float upLo = float.MaxValue, upHi = float.MinValue, dnLo = float.MaxValue, dnHi = float.MinValue;
                foreach (var q in pts)
                {
                    int bin = Mathf.Clamp((int)((q[k] - b.min[k]) / len * Bins), 0, Bins - 1);
                    if (bin >= first && bin <= last) continue;
                    float c = q[ax] - mid;
                    if (c > 0.8f * up) { upLo = Mathf.Min(upLo, q[ox]); upHi = Mathf.Max(upHi, q[ox]); }
                    else if (c < -0.8f * dn) { dnLo = Mathf.Min(dnLo, q[ox]); dnHi = Mathf.Max(dnHi, q[ox]); }
                }
                float thickUp = upHi - upLo, thickDn = dnHi - dnLo;
                if (thickUp >= 0f && thickDn >= 0f)
                {
                    if (thickUp < 0.6f * thickDn) sign = 1f;
                    else if (thickDn < 0.6f * thickUp) sign = -1f;
                }
            }
            h.edge[ax] = sign;
            h.found = true;
            return h;
        }

        /// <summary>(v0.216.0) The prop held in a fist (<paramref name="fist"/>: up the haft, forward to the knuckles):
        /// its length up the haft, its <paramref name="edgeLocal"/> to the knuckles (<paramref name="edgeBack"/>: to the
        /// back of the hand - a hook's point, a blade held the other way round).</summary>
        public static Quaternion Hold(Quaternion fist, Vector3 axis, Vector3 edgeLocal, bool edgeBack = false)
        {
            Vector3 e = Vector3.ProjectOnPlane(edgeLocal, axis);
            if (e.sqrMagnitude < 1e-8f) e = Vector3.Cross(axis, Vector3.right);
            if (e.sqrMagnitude < 1e-8f) e = Vector3.Cross(axis, Vector3.up);
            if (edgeBack) e = -e;
            return fist * Quaternion.Inverse(Quaternion.LookRotation(e.normalized, axis));
        }

        /// <summary>(v0.216.1) The prop placed in the fist by its handle: the handle's middle at <paramref name="at"/> (the
        /// curled fingers), the head out past the thumb, the edge to the knuckles. Without a measured handle: by its
        /// origin and its longest axis, as before.</summary>
        public static void HoldByHandle(Transform prop, in Handle h, Vector3 at, Quaternion fist, Vector3 axis, Vector3 edgeLocal, bool edgeBack = false)
        {
            var rot = h.found ? Hold(fist, h.haft, h.edge, edgeBack) : Hold(fist, axis, edgeLocal, edgeBack);
            prop.rotation = rot;
            prop.position = h.found ? at - (prop.TransformPoint(h.grip) - prop.position) : at;
        }

        /// <summary>The prop laid along <paramref name="dir"/>, turned round its length so its <paramref name="edgeLocal"/>
        /// faces <paramref name="edgeWorld"/> as near as it can (square to the length).</summary>
        public static Quaternion Lay(Vector3 axis, Vector3 dir, Vector3 edgeLocal, Vector3 edgeWorld)
        {
            var q = Quaternion.FromToRotation(axis, dir);
            Vector3 e = q * edgeLocal, want = Vector3.ProjectOnPlane(edgeWorld, dir);
            if (want.sqrMagnitude > 1e-6f && e.sqrMagnitude > 1e-6f) q = Quaternion.FromToRotation(Vector3.ProjectOnPlane(e, dir), want) * q;
            return q;
        }
    }
}
