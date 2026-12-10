using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// (v0.240.0, the user: "modely dělal TRELLIS a pak pohyb Meshy") The Plague Doctor's rat moved by its own bones. Its
    /// model is TRELLIS's, rigged by Meshy as a four-legged animal (<c>ArtSource/rat_fit.py</c> names the bones), but
    /// Meshy put none of its library motions on that rig (the skeleton was not recognized), so the game moves it:
    /// running, a half-bound - the hind legs reach together, then the front ones - the back flexing to it, the head held
    /// level and the tail lashing behind; squirming (at his feet, before a run), short quick paddles, the head sniffing
    /// and the tail whipping. Bones are turned about the rat's own axes (its nose along +x, its side along +z), from their
    /// rest pose every frame.
    /// </summary>
    public sealed class RatGait : MonoBehaviour
    {
        /// <summary>Strides a second at a run; paddles a second at a squirm.</summary>
        public const float RunRate = 7f, SquirmRate = 10f;
        /// <summary>Degrees: a leg's swing from the shoulder or hip, its knee's lift on the way forward, a leg's paddle
        /// at a squirm; each bone of the back's flex; the tail's lash at a run and at a squirm.</summary>
        public const float LegSwing = 34f, KneeLift = 24f, SquirmSwing = 14f, BackFlex = 2.5f, TailLash = 8f, SquirmLash = 15f;

        /// <summary>Running (or squirming in place).</summary>
        public bool Running { get; set; }
        /// <summary>Where it is in its stride, in strides (each rat of a pack starts its own).</summary>
        public float Clock { get; set; }
        /// <summary>How far off the floor its bound carries it now, 0..1 (all four legs reaching out).</summary>
        public float Lift => run * Mathf.Max(0f, Mathf.Sin(Clock * Mathf.PI * 2f + 0.6f));
        public bool Rigged => found;

        static readonly string[] Keys = { "FL", "FR", "HL", "HR" };
        readonly Transform[] legs = new Transform[4], knees = new Transform[4];
        readonly Quaternion[] legRest = new Quaternion[4], kneeRest = new Quaternion[4];
        Transform[] spine, tail;
        Quaternion[] spineRest, tailRest;
        Transform head;
        Quaternion headRest;
        bool found;
        float run;

        void Awake() => Find();

        void Find()
        {
            var all = GetComponentsInChildren<Transform>(true);
            Transform Named(string n)
            {
                foreach (var t in all) if (t.name == n) return t;
                return null;
            }
            for (int i = 0; i < 4; i++)
            {
                legs[i] = Named("Leg." + Keys[i] + ".0");
                knees[i] = Named("Leg." + Keys[i] + ".2") ?? Named("Leg." + Keys[i] + ".1");
            }
            head = Named("Head");
            var sp = new System.Collections.Generic.List<Transform>();
            var tl = new System.Collections.Generic.List<Transform>();
            for (int i = 1; i < 16; i++) { var t = Named("Spine." + i); if (t != null) sp.Add(t); }
            for (int i = 0; i < 16; i++) { var t = Named("Tail." + i); if (t != null) tl.Add(t); else break; }
            spine = sp.ToArray(); tail = tl.ToArray();
            found = head != null && System.Array.TrueForAll(legs, l => l != null);
            if (!found) return;
            for (int i = 0; i < 4; i++) { legRest[i] = legs[i].localRotation; kneeRest[i] = knees[i] != null ? knees[i].localRotation : Quaternion.identity; }
            spineRest = System.Array.ConvertAll(spine, t => t.localRotation);
            tailRest = System.Array.ConvertAll(tail, t => t.localRotation);
            headRest = head.localRotation;
        }

        void LateUpdate()
        {
            if (!found) return;
            float dt = Time.deltaTime;
            run = Mathf.MoveTowards(run, Running ? 1f : 0f, dt * 6f);
            Clock += dt * Mathf.Lerp(SquirmRate, RunRate, run);
            float ph = Clock * Mathf.PI * 2f;
            Vector3 side = transform.forward, up = transform.up;   // (its nose along +x: +z is its side)

            // from the rest pose, parents first: the back, the head, the legs, the knees, the tail
            for (int i = 0; i < spine.Length; i++) spine[i].localRotation = spineRest[i];
            head.localRotation = headRest;
            for (int i = 0; i < 4; i++) { legs[i].localRotation = legRest[i]; if (knees[i] != null) knees[i].localRotation = kneeRest[i]; }
            for (int i = 0; i < tail.Length; i++) tail[i].localRotation = tailRest[i];

            // the back flexes as the hind legs come forward under it and straightens as they push off
            float flex = BackFlex * run * Mathf.Sin(ph);
            for (int i = 0; i < spine.Length; i++) Turn(spine[i], side, flex);
            // the head held level against the back; at a squirm it sniffs about
            float sniffYaw = (1f - run) * 12f * Mathf.Sin(ph * 0.45f), sniffPitch = (1f - run) * 7f * Mathf.Sin(ph * 0.8f + 1f);
            Turn(head, side, -flex * spine.Length * 0.8f + sniffPitch);
            Turn(head, up, sniffYaw);

            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2, left = i % 2 == 0;
                // a half-bound: the hind pair, half a stride later the front pair, the left a little before the right;
                // at a squirm each leg paddles to its own beat
                float bound = ph + (front ? Mathf.PI : 0f) + (left ? 0f : 0.35f);
                float paddle = ph * 1.3f + i * 1.9f;
                float phase = Mathf.Lerp(paddle, bound, run);
                float swing = Mathf.Lerp(SquirmSwing, LegSwing, run) * Mathf.Sin(phase);
                Turn(legs[i], side, swing);
                // the foot lifted on its way forward (the knee folding it back and up)
                if (knees[i] != null) Turn(knees[i], side, -KneeLift * Mathf.Max(0f, Mathf.Cos(phase)) * Mathf.Lerp(0.6f, 1f, run));
            }

            // the tail: a wave running down it, wider at a squirm, its root lifted a little at a run
            float lash = Mathf.Lerp(SquirmLash, TailLash, run);
            for (int i = 0; i < tail.Length; i++)
            {
                float k = tail.Length > 1 ? i / (tail.Length - 1f) : 1f;
                Turn(tail[i], up, lash * (0.35f + 0.65f * k) * Mathf.Sin(ph * 0.5f - i * 0.6f));
                Turn(tail[i], side, (i == 0 ? 6f * run : 0f) + 3f * Mathf.Sin(ph - i * 0.5f));
            }
        }

        /// <summary>Turns <paramref name="b"/> about its pivot by <paramref name="deg"/> about the world axis
        /// <paramref name="axis"/>.</summary>
        static void Turn(Transform b, Vector3 axis, float deg)
        {
            if (deg != 0f) b.rotation = Quaternion.AngleAxis(deg, axis) * b.rotation;
        }
    }
}
