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
            r.fistL = FistOf(r.HandL, F("Finger.L.0.0"), F("Finger.L.3.0"), F("Finger.L.1.0"));
            r.fistR = FistOf(r.HandR, F("Finger.R.0.0"), F("Finger.R.3.0"), F("Finger.R.1.0"));
            if (r.HandL != null) r.restHandL = r.HandL.localRotation;
            if (r.HandR != null) r.restHandR = r.HandR.localRotation;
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
            return f0 != null && f3 != null ? Vector3.Lerp(f0.position, f3.position, 0.5f) : hand.position;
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
