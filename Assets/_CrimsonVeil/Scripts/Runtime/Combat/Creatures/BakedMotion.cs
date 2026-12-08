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

        // (v0.220.0, the user: "tak to použij na pohyby bossů a nepřátel. U všech") the move's beats, measured by the baker
        // from how fast the source's hands travel: so each creature's states fall on the clip by its beats, not by hand
        /// <summary>When the clip's lead-in is over (Meshy clips start by snapping from their rest into the move's first
        /// pose, half a second): nothing before it is played, s.</summary>
        public float leadIn;
        /// <summary>When the hands start moving (faster than 15 % of their fastest, after the lead-in), s.</summary>
        public float moveFrom;
        /// <summary>When the blow starts: the last moment before the fastest the hands went slower than half of it, s.</summary>
        public float strikeFrom;
        /// <summary>When the hands go fastest (the blow), s.</summary>
        public float strikeAt;
        /// <summary>When the blow is over: the first moment after the fastest the hands go slower than half of it, s.</summary>
        public float strikeTo;
        /// <summary>When the hands come to rest (the last moment faster than 15 % of their fastest), s.</summary>
        public float moveTo;
        /// <summary>Which hand goes fastest in the blow: true the right.</summary>
        public bool rightLeads = true;
        /// <summary>How fast the faster hand travels each frame, m/s (in the source's size).</summary>
        public float[] handSpeed = new float[0];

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
        /// <summary>(v0.220.0) For each bone, the move's bone on the body's other side (".L" for ".R"), or itself.</summary>
        readonly int[] across;
        /// <summary>(v0.220.0) Which bones are an arm's (collar, upper arm, forearm, hand).</summary>
        readonly bool[] arm;
        bool applied;
        /// <summary>(v0.220.0) How much of the move the arms take, 0-1 (the rest of the body takes it whole): where the
        /// captured arms swing the weapon into the scene's depth, the boss's own arms keep it in sight.</summary>
        public float ArmWeight = 1f;

        /// <summary>(v0.220.0) The move played mirrored, left for right: the moves are made right-handed, and a boss holds his
        /// weapon in the hand towards the camera, the left as he faces the other way.</summary>
        public readonly bool Mirror;

        public MotionPose(BakedMotion motion, Transform root, bool mirror = false)
        {
            this.motion = motion; this.root = root; Mirror = mirror;
            int n = motion != null ? motion.bones.Length : 0;
            bone = new Transform[n]; child = new Transform[n]; rest = new Quaternion[n]; restLocal = new Quaternion[n]; toChild = new Vector3[n];
            across = new int[n]; arm = new bool[n];
            for (int i = 0; i < n; i++)
            {
                across[i] = i;
                string b = motion.bones[i];
                arm[i] = b.StartsWith("Shoulder.") || b.StartsWith("UpperArm.") || b.StartsWith("LowerArm.") || b.StartsWith("Hand.");
                string name = motion.bones[i], other = name.EndsWith(".L") ? name.Substring(0, name.Length - 2) + ".R"
                    : name.EndsWith(".R") ? name.Substring(0, name.Length - 2) + ".L" : name;
                if (mirror) for (int j = 0; j < n; j++) if (motion.bones[j] == other) across[i] = j;
            }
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
        /// <summary>(v0.225.0) <paramref name="want"/> (world) without its turn about the forearm, against the bone's rest on
        /// its parent: only the bend is left.</summary>
        public static Quaternion NoTwist(Quaternion want, Transform bone, Quaternion restLocal)
        {
            Quaternion parent = bone.parent.rotation;
            Quaternion delta = Quaternion.Inverse(restLocal) * (Quaternion.Inverse(parent) * want);
            Vector3 along = bone.localPosition;
            if (along.sqrMagnitude < 1e-10f) return want;
            Vector3 axis = (Quaternion.Inverse(restLocal) * along).normalized;
            Vector3 v = new Vector3(delta.x, delta.y, delta.z), p = Vector3.Dot(v, axis) * axis;
            float m = Mathf.Sqrt(p.sqrMagnitude + delta.w * delta.w);
            if (m < 1e-6f) return want;
            var twist = new Quaternion(p.x / m, p.y / m, p.z / m, delta.w / m);
            return parent * restLocal * (delta * Quaternion.Inverse(twist));
        }

        public void Apply(float t, float weight)
        {
            if (!Ready || weight <= 0f) return;
            applied = true;
            weight = Mathf.Clamp01(weight);
            for (int i = 0; i < bone.Length; i++)
            {
                if (bone[i] == null) continue;
                float w = arm[i] ? weight * Mathf.Clamp01(ArmWeight) : weight;
                if (w <= 0f) continue;
                motion.Sample(t, across[i], out Quaternion q, out Vector3 d);
                // (v0.220.0) mirrored across his middle (the source's x): a turn's axis is mirrored as a pseudo-vector
                if (Mirror) { q = new Quaternion(q.x, -q.y, -q.z, q.w); d.x = -d.x; }
                if (child[i] == null && Twist < 1f) q = Share(q, Twist);
                if (Spread < 1f && d.sqrMagnitude > 0.5f) { d.x *= Spread; d.Normalize(); }
                Quaternion want = root.rotation * (q * rest[i]);
                if (child[i] != null && d.sqrMagnitude > 0.5f)
                {
                    Vector3 now = want * toChild[i];
                    want = Quaternion.FromToRotation(now, root.rotation * d) * want;
                }
                // (v0.225.0, the user: "to nejsou ruce ale pahýly") a hand takes the move's bend, not its turn on the forearm:
                // the source's skin spreads that turn along the forearm, ours wrings it at the wrist - turned 70-150 deg
                // there the hands were twisted into spirals
                if (arm[i] && motion.bones[i].StartsWith("Hand.") && bone[i].parent != null) want = NoTwist(want, bone[i], restLocal[i]);
                bone[i].rotation = Toward(i, bone[i].rotation, want, w);
            }
        }
    }

    /// <summary>
    /// (v0.220.0, the user: "tak to použij na pohyby bossů a nepřátel. U všech") A creature's captured moves (Meshy
    /// text-to-motion, baked per creature by <c>MotionBaker</c>), played over its own pose: each frame the creature says
    /// which move, where in it and how much (<see cref="Drive"/>); a new move eases in as the last one eases out.
    /// Every move is ready both ways round (<see cref="MotionPose.Mirror"/>). Built once, with the body at its rest.
    /// </summary>
    public sealed class MotionTrack
    {
        readonly System.Collections.Generic.Dictionary<string, BakedMotion> byName = new System.Collections.Generic.Dictionary<string, BakedMotion>();
        readonly System.Collections.Generic.Dictionary<BakedMotion, MotionPose[]> poses = new System.Collections.Generic.Dictionary<BakedMotion, MotionPose[]>();
        BakedMotion cur, prev;
        float curT, prevT;
        bool curMirror, prevMirror;

        /// <summary>How long a move takes to come in and to go out, s.</summary>
        public float BlendIn = 0.15f, BlendOut = 0.3f;
        /// <summary>The move now, where in it (s) and how much of it is on the body (0-1).</summary>
        public BakedMotion Current => cur;
        public float Time => curT;
        public float Weight { get; private set; }
        float prevWeight;

        public MotionTrack(Transform model, BakedMotion[] moves, float twist = 1f, float spread = 1f)
        {
            if (model == null || moves == null) return;
            foreach (var m in moves)
            {
                if (m == null || poses.ContainsKey(m)) continue;
                byName[m.name] = m;
                poses[m] = new[]
                {
                    new MotionPose(m, model) { Twist = twist, Spread = spread },
                    new MotionPose(m, model, true) { Twist = twist, Spread = spread },
                };
            }
        }

        /// <summary>The move of that name (its asset's), or null.</summary>
        public BakedMotion this[string name] => name != null && byName.TryGetValue(name, out var m) ? m : null;
        public bool Has(string name) => this[name] != null;
        public int Count => poses.Count;

        /// <summary>All its bones back at their rest - call before the body is posed each frame.</summary>
        public void Restore()
        {
            foreach (var p in poses.Values) { p[0].Restore(); p[1].Restore(); }
        }

        /// <summary>The move wanted now (null: none), at <paramref name="t"/> s into it, wanted on the body by
        /// <paramref name="want"/> (0-1), <paramref name="mirror"/>ed or not: eased there from how it was.</summary>
        public void Drive(BakedMotion m, float t, float want, bool mirror, float dt)
        {
            // (v0.222.0) turned round, the move mirrored: crossfaded as a new one - swapped in a frame the hand leapt 0.32 m
            if (m != cur || (m != null && mirror != curMirror && Weight > 0f))
            {
                if (cur != null && Weight > prevWeight) { prev = cur; prevT = curT; prevMirror = curMirror; prevWeight = Weight; prevArms = Arms; }
                cur = m; Weight = 0f;
            }
            if (m == null) want = 0f;
            curT = t; curMirror = mirror;
            Weight = want > Weight ? Mathf.MoveTowards(Weight, want, dt / BlendIn) : Mathf.Max(want, Mathf.MoveTowards(Weight, 0f, dt / BlendOut));
            if (prev != null)
            {
                prevWeight = Mathf.MoveTowards(prevWeight, 0f, dt / BlendIn);
                if (prevWeight <= 0f) prev = null;
            }
        }

        /// <summary>Lays the moves on the body, the one going out first.</summary>
        public void Apply()
        {
            if (prev != null && prevWeight > 0f) { var p = poses[prev][prevMirror ? 1 : 0]; p.ArmWeight = prevArms; p.Apply(prevT, prevWeight); }
            if (cur != null && Weight > 0f) { var p = poses[cur][curMirror ? 1 : 0]; p.ArmWeight = Arms; p.Apply(curT, Weight); }
        }

        /// <summary>(v0.220.0) How much of the move now the arms take, 0-1, eased there as the move is
        /// (see <see cref="MotionPose.ArmWeight"/>).</summary>
        public float Arms { get; private set; } = 1f;
        float prevArms = 1f;

        /// <summary>(v0.220.0) The arms' share of the move wanted now, eased there over the blend-in.</summary>
        public void DriveArms(float want, float dt)
        {
            Arms = Mathf.MoveTowards(Arms, Mathf.Clamp01(want), dt / BlendIn);
        }
    }
}
