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
            r.HandL = F("Hand.L"); r.HandR = F("Hand.R"); r.LowerArmL = F("LowerArm.L"); r.LowerArmR = F("LowerArm.R");
            // (the fist's grip: between the first and the last finger's middle joints)
            r.GripL0 = F("Finger.L.0.1"); r.GripL3 = F("Finger.L.3.1"); r.GripR0 = F("Finger.R.0.1"); r.GripR3 = F("Finger.R.3.1");
            var hips = F("Hips");
            if (hips != null)
            {
                var hh = new Player.HeroHands(model, hips);
                if (hh.IsReady) r.Hands = hh;
            }
            return r;
        }

        /// <summary>Where a fist holds a prop: in the middle of the curled fingers, not at the wrist (from there a prop
        /// floated beside the hand).</summary>
        public Vector3 Grip(Transform hand)
        {
            Transform f0 = hand == HandL ? GripL0 : GripR0, f3 = hand == HandL ? GripL3 : GripR3;
            return f0 != null && f3 != null ? Vector3.Lerp(f0.position, f3.position, 0.5f) : hand.position;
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
