using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// (v0.217.0, the user: "zkusit Meshy na jednom útoku" - "Ano, nech vygenerovat") A captured move baked for a boss's
    /// own bones: per frame and per bone, how the source bone has turned since the clip's first frame and which way it
    /// points (to its child), both in the source character's own space (forward +z, up +y). Baked in the editor from a
    /// motion clip (Meshy text-to-motion, an SMPL skeleton) by <c>MotionBaker</c>; played on the boss by
    /// <see cref="MotionPose"/>, so a body of other proportions and without legs takes the move over.
    /// </summary>
    public sealed class BakedMotion : ScriptableObject
    {
        public float fps = 30f;
        public int frames;
        /// <summary>The boss's bones the move drives, parents before children.</summary>
        public string[] bones = new string[0];
        /// <summary>For each bone, the boss's bone it points at (its child), or "" when only its turn is taken.</summary>
        public string[] aimAt = new string[0];
        /// <summary>frames x bones: the source bone's turn since the first frame, in the source's space.</summary>
        public Quaternion[] turn = new Quaternion[0];
        /// <summary>frames x bones: the way the source bone points (to its child), in the source's space; zero if none.</summary>
        public Vector3[] dir = new Vector3[0];

        public float Length => frames > 1 ? (frames - 1) / fps : 0f;

        /// <summary>Bone <paramref name="b"/> at <paramref name="t"/> seconds, between the frames.</summary>
        public void Sample(float t, int b, out Quaternion q, out Vector3 d)
        {
            int n = bones.Length;
            if (frames <= 0 || b < 0 || b >= n) { q = Quaternion.identity; d = Vector3.zero; return; }
            float f = Mathf.Clamp(t * fps, 0f, frames - 1);
            int i = Mathf.Min((int)f, frames - 1), j = Mathf.Min(i + 1, frames - 1);
            float k = f - i;
            q = Quaternion.Slerp(turn[i * n + b], turn[j * n + b], k);
            Vector3 a = dir[i * n + b], c = dir[j * n + b];
            d = a.sqrMagnitude > 0f && c.sqrMagnitude > 0f ? Vector3.Slerp(a, c, k).normalized : Vector3.zero;
        }
    }

    /// <summary>
    /// (v0.217.0) Plays a <see cref="BakedMotion"/> on a boss's bones, over whatever pose they are in, by a weight: each
    /// bone is turned from its rest as the source bone turned, then swung so it points the way the source bone pointed
    /// (so arms of other lengths and another rest pose reach the same way).
    /// </summary>
    public sealed class MotionPose
    {
        readonly BakedMotion motion;
        readonly Transform root;
        readonly Transform[] bone, child;
        readonly Quaternion[] rest, restLocal;
        readonly Vector3[] toChild;
        bool applied;

        public MotionPose(BakedMotion motion, Transform root)
        {
            this.motion = motion; this.root = root;
            int n = motion != null ? motion.bones.Length : 0;
            bone = new Transform[n]; child = new Transform[n]; rest = new Quaternion[n]; restLocal = new Quaternion[n]; toChild = new Vector3[n];
            if (root == null) return;
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < n; i++)
            {
                bone[i] = Find(all, motion.bones[i]);
                child[i] = string.IsNullOrEmpty(motion.aimAt[i]) ? null : Find(all, motion.aimAt[i]);
                if (bone[i] == null) continue;
                rest[i] = Quaternion.Inverse(root.rotation) * bone[i].rotation;
                restLocal[i] = bone[i].localRotation;
                if (child[i] != null) toChild[i] = Quaternion.Inverse(bone[i].rotation) * (child[i].position - bone[i].position).normalized;
            }
        }

        static Transform Find(Transform[] all, string name)
        {
            foreach (var t in all) if (t.name == name) return t;
            return null;
        }

        public bool Ready => motion != null && root != null && bone.Length > 0;

        /// <summary>(v0.217.1) How much of the trunk's turn is taken (the bones only turned, not aimed), 0-1: a side
        /// view reads a reap swung round the body poorly, the scythe hidden behind it.</summary>
        public float Twist = 1f;
        /// <summary>(v0.217.1) How much of the arms' reach out to his sides (the depth of the scene) is taken, 0-1: the
        /// rest goes up, down, before and behind him, in the screen's plane.</summary>
        public float Spread = 1f;
        public float Length => motion != null ? motion.Length : 0f;

        Vector3[] lastAxis;

        /// <summary>(v0.217.1) From the pose toward the move by <paramref name="k"/>, the way it went last frame: the
        /// shortest way flips side when the two are near a half turn apart (the forearm as the move let go, 0.67 m).</summary>
        Quaternion Toward(int i, Quaternion from, Quaternion to, float k)
        {
            if (k >= 1f) { if (lastAxis != null) lastAxis[i] = Vector3.zero; return to; }
            if (lastAxis == null) lastAxis = new Vector3[bone.Length];
            (to * Quaternion.Inverse(from)).ToAngleAxis(out float angle, out Vector3 axis);
            if (float.IsNaN(axis.x) || axis.sqrMagnitude < 1e-8f) return from;
            if (angle > 180f) { angle = 360f - angle; axis = -axis; }
            // (only near a half turn: through nought the axis turns over of itself)
            if (angle > 120f && lastAxis[i].sqrMagnitude > 0.5f && Vector3.Dot(axis, lastAxis[i]) < 0f) { angle = 360f - angle; axis = -axis; }
            lastAxis[i] = axis;
            return Quaternion.AngleAxis(angle * k, axis) * from;
        }

        /// <summary>(v0.217.1) A share of a turn, along the way the baked turn ran (it is kept on one cover frame to frame):
        /// not the shortest way, which past a half turn swung the share round the other side in a frame.</summary>
        public static Quaternion Share(Quaternion q, float k)
        {
            float w = Mathf.Clamp(q.w, -1f, 1f);
            float half = Mathf.Acos(w);                       // 0..pi: the turn is 2*half, 0..360 deg
            float s = Mathf.Sin(half);
            if (s < 1e-5f) return w > 0f ? Quaternion.identity : q;
            Vector3 axis = new Vector3(q.x, q.y, q.z) / s;
            return Quaternion.AngleAxis(2f * half * Mathf.Rad2Deg * k, axis);
        }

        /// <summary>Its bones back at their rest, as the move left them last frame - call before the body is posed each
        /// frame: bones the boss's own pose never sets (hips, collars, wrists) stayed where the move had turned them.</summary>
        public void Restore()
        {
            if (!applied) return;
            applied = false;
            for (int i = 0; i < bone.Length; i++) if (bone[i] != null) bone[i].localRotation = restLocal[i];
        }

        /// <summary>The move at <paramref name="t"/> s laid over the bones' pose by <paramref name="weight"/> (0-1).</summary>
        public void Apply(float t, float weight)
        {
            if (!Ready || weight <= 0f) return;
            applied = true;
            weight = Mathf.Clamp01(weight);
            for (int i = 0; i < bone.Length; i++)
            {
                if (bone[i] == null) continue;
                motion.Sample(t, i, out Quaternion q, out Vector3 d);
                if (child[i] == null && Twist < 1f) q = Share(q, Twist);
                if (Spread < 1f && d.sqrMagnitude > 0.5f) { d.x *= Spread; d.Normalize(); }
                Quaternion want = root.rotation * (q * rest[i]);
                if (child[i] != null && d.sqrMagnitude > 0.5f)
                {
                    Vector3 now = want * toChild[i];
                    want = Quaternion.FromToRotation(now, root.rotation * d) * want;
                }
                bone[i].rotation = Toward(i, bone[i].rotation, want, weight);
            }
        }
    }
}
