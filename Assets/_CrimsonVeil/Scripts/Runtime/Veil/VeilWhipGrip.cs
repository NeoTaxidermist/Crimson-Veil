using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The whip hand's written way through a blow: where the wrist, the fist and the elbow are at each moment of the lash,
    /// from where the veil is tied (the neck), his facing laid forward. The arm is set onto it in every state - standing,
    /// running, in a leap, out of a somersault - so the lash, which follows the fist, is the same every time (the user:
    /// "pohyby z ran byly vždy stejné"). Until v0.208 the hand was the sum of the captured throw (another one in the air),
    /// the arm easing in from wherever it was and the gait: in a leap the fist went 0.8 m another way.
    /// Recorded from the standing lash (TempReadmeMedia.M44_WhipGripRecord, 60 frames a second): level, straight up, and
    /// straight down out of a leap (the whip is aimed only those ways).
    /// </summary>
    public static class VeilWhipGrip
    {
        /// <summary>Blow progress between two samples (one frame at 60 a second of the 0.46 s lash); the first is one step in.</summary>
        public const float Step = 1f / 27.6f;

        /// <summary>How much of the blow's start (0..1 progress) the arm takes to come onto its way, and from when it lets go of
        /// it at the end (back to the body's own pose).</summary>
        public const float SetIn = 0.08f, LetGoFrom = 0.85f;

        /// <summary>0..1: how fully the arm is on its written way at blow progress t.</summary>
        public static float Weight(float t)
        {
            if (t < 0f || t >= 1f) return 0f;
            return Mathf.SmoothStep(0f, 1f, t / SetIn) * (1f - Mathf.SmoothStep(0f, 1f, (t - LetGoFrom) / (1f - LetGoFrom)));
        }

        /// <summary>The wrist, the fist (palm) and the elbow at blow progress t aimed <paramref name="aim"/> degrees (+up).</summary>
        public static void Sample(float t, float aim, out Vector2 wrist, out Vector2 palm, out Vector2 elbow)
        {
            float u = Mathf.Clamp(aim / 90f, -1f, 1f);
            Sample(Level, t, out wrist, out palm, out elbow);
            if (Mathf.Abs(u) < 1e-3f) return;
            Sample(u > 0f ? Up : Down, t, out var w2, out var p2, out var e2);
            float k = Mathf.Abs(u);
            wrist = Vector2.Lerp(wrist, w2, k);
            palm = Vector2.Lerp(palm, p2, k);
            elbow = Vector2.Lerp(elbow, e2, k);
        }

        static void Sample(float[][] way, float t, out Vector2 wrist, out Vector2 palm, out Vector2 elbow)
        {
            int n = way[0].Length;
            float x = Mathf.Clamp(t / Step - 1f, 0f, n - 1);
            int i = Mathf.Min((int)x, n - 2);
            float f = x - i;
            wrist = new Vector2(At(way[0], i, f), At(way[1], i, f));
            palm = new Vector2(At(way[2], i, f), At(way[3], i, f));
            elbow = new Vector2(At(way[4], i, f), At(way[5], i, f));
        }

        // (Catmull-Rom through the samples: smooth through each frame of the record)
        static float At(float[] v, int i, float f)
        {
            int n = v.Length;
            float p0 = v[Mathf.Max(0, i - 1)], p1 = v[i], p2 = v[Mathf.Min(n - 1, i + 1)], p3 = v[Mathf.Min(n - 1, i + 2)];
            float f2 = f * f, f3 = f2 * f;
            return 0.5f * (2f * p1 + (-p0 + p2) * f + (2f * p0 - 5f * p1 + 4f * p2 - p3) * f2 + (-p0 + 3f * p1 - 3f * p2 + p3) * f3);
        }

        // (the record; declared before the ways below, which are made from it in this order)
        static readonly float[] LevelWristX = { 0.165f, 0.288f, 0.379f, 0.390f, 0.381f, 0.344f, 0.204f, 0.090f, 0.164f, 0.257f, 0.321f, 0.411f, 0.426f, 0.427f, 0.396f, 0.354f, 0.325f, 0.314f, 0.328f, 0.347f, 0.361f, 0.347f, 0.300f, 0.243f, 0.201f, 0.159f, 0.133f };
        static readonly float[] LevelWristY = { -0.388f, -0.262f, -0.076f, 0.054f, 0.007f, -0.237f, -0.390f, -0.400f, -0.272f, -0.201f, 0.023f, -0.048f, -0.164f, -0.250f, -0.332f, -0.367f, -0.376f, -0.384f, -0.384f, -0.372f, -0.359f, -0.364f, -0.385f, -0.395f, -0.387f, -0.380f, -0.376f };
        static readonly float[] LevelPalmX = { 0.213f, 0.357f, 0.453f, 0.450f, 0.440f, 0.415f, 0.259f, 0.125f, 0.209f, 0.314f, 0.383f, 0.479f, 0.487f, 0.491f, 0.452f, 0.404f, 0.374f, 0.361f, 0.380f, 0.403f, 0.420f, 0.410f, 0.359f, 0.299f, 0.255f, 0.212f, 0.191f };
        static readonly float[] LevelPalmY = { -0.442f, -0.288f, -0.061f, 0.098f, 0.053f, -0.223f, -0.413f, -0.435f, -0.281f, -0.197f, 0.026f, -0.061f, -0.191f, -0.288f, -0.380f, -0.415f, -0.422f, -0.425f, -0.429f, -0.415f, -0.402f, -0.406f, -0.431f, -0.443f, -0.433f, -0.417f, -0.404f };
        static readonly float[] LevelElbowX = { 0.037f, 0.112f, 0.197f, 0.227f, 0.226f, 0.164f, 0.056f, -0.005f, 0.052f, 0.115f, 0.174f, 0.233f, 0.249f, 0.262f, 0.247f, 0.221f, 0.197f, 0.185f, 0.191f, 0.202f, 0.210f, 0.195f, 0.153f, 0.104f, 0.070f, 0.035f, 0.010f };
        static readonly float[] LevelElbowY = { -0.261f, -0.214f, -0.117f, -0.041f, -0.097f, -0.250f, -0.334f, -0.330f, -0.271f, -0.229f, -0.030f, -0.045f, -0.109f, -0.159f, -0.225f, -0.259f, -0.277f, -0.286f, -0.282f, -0.268f, -0.255f, -0.256f, -0.266f, -0.269f, -0.258f, -0.249f, -0.246f };
        static readonly float[] UpWristX = { 0.125f, 0.132f, 0.084f, -0.012f, -0.112f, -0.186f, -0.206f, -0.143f, 0.133f, 0.223f, 0.021f, -0.119f, -0.184f, -0.196f, -0.179f, -0.157f, -0.127f, -0.100f, -0.077f, -0.041f, 0.046f, 0.157f, 0.250f, 0.321f, 0.366f, 0.357f, 0.283f };
        static readonly float[] UpWristY = { -0.408f, -0.400f, -0.423f, -0.439f, -0.427f, -0.378f, -0.349f, -0.372f, -0.310f, 0.069f, 0.324f, 0.379f, 0.367f, 0.349f, 0.337f, 0.325f, 0.318f, 0.314f, 0.315f, 0.316f, 0.301f, 0.262f, 0.204f, 0.122f, 0.007f, -0.161f, -0.293f };
        static readonly float[] UpPalmX = { 0.166f, 0.176f, 0.123f, 0.017f, -0.095f, -0.177f, -0.196f, -0.113f, 0.202f, 0.267f, 0.020f, -0.138f, -0.210f, -0.225f, -0.206f, -0.182f, -0.148f, -0.118f, -0.091f, -0.049f, 0.051f, 0.179f, 0.286f, 0.371f, 0.428f, 0.428f, 0.350f };
        static readonly float[] UpPalmY = { -0.467f, -0.457f, -0.485f, -0.507f, -0.499f, -0.452f, -0.422f, -0.439f, -0.327f, 0.123f, 0.396f, 0.449f, 0.435f, 0.414f, 0.402f, 0.390f, 0.383f, 0.379f, 0.381f, 0.383f, 0.369f, 0.326f, 0.262f, 0.170f, 0.039f, -0.157f, -0.314f };
        static readonly float[] UpElbowX = { 0.013f, 0.010f, -0.025f, -0.092f, -0.161f, -0.213f, -0.237f, -0.225f, -0.041f, 0.125f, 0.043f, -0.050f, -0.095f, -0.102f, -0.090f, -0.074f, -0.055f, -0.040f, -0.028f, -0.009f, 0.041f, 0.106f, 0.159f, 0.195f, 0.209f, 0.181f, 0.116f };
        static readonly float[] UpElbowY = { -0.266f, -0.266f, -0.275f, -0.272f, -0.247f, -0.194f, -0.165f, -0.205f, -0.277f, -0.076f, 0.142f, 0.207f, 0.207f, 0.194f, 0.184f, 0.171f, 0.162f, 0.154f, 0.151f, 0.148f, 0.132f, 0.101f, 0.060f, 0.004f, -0.069f, -0.166f, -0.233f };
        static readonly float[] DownWristX = { 0.297f, 0.260f, 0.301f, 0.346f, 0.274f, 0.112f, -0.051f, -0.063f, 0.167f, 0.388f, 0.255f, 0.049f, -0.071f, -0.127f, -0.143f, -0.135f, -0.117f, -0.092f, -0.067f, -0.037f, 0.003f, 0.052f, 0.102f, 0.142f, 0.170f, 0.190f, 0.203f };
        static readonly float[] DownWristY = { -0.235f, -0.300f, -0.239f, -0.053f, 0.164f, 0.295f, 0.325f, 0.313f, 0.260f, -0.050f, -0.379f, -0.471f, -0.458f, -0.432f, -0.421f, -0.425f, -0.435f, -0.447f, -0.455f, -0.460f, -0.463f, -0.459f, -0.447f, -0.431f, -0.414f, -0.396f, -0.382f };
        static readonly float[] DownPalmX = { 0.371f, 0.326f, 0.371f, 0.417f, 0.323f, 0.120f, -0.082f, -0.105f, 0.160f, 0.452f, 0.317f, 0.068f, -0.080f, -0.150f, -0.171f, -0.163f, -0.141f, -0.111f, -0.080f, -0.044f, 0.006f, 0.067f, 0.128f, 0.178f, 0.214f, 0.239f, 0.255f };
        static readonly float[] DownPalmY = { -0.247f, -0.334f, -0.263f, -0.040f, 0.217f, 0.367f, 0.393f, 0.375f, 0.333f, -0.011f, -0.418f, -0.543f, -0.533f, -0.503f, -0.489f, -0.493f, -0.505f, -0.518f, -0.528f, -0.535f, -0.537f, -0.532f, -0.517f, -0.496f, -0.474f, -0.452f, -0.434f };
        static readonly float[] DownElbowX = { 0.115f, 0.089f, 0.124f, 0.174f, 0.172f, 0.117f, 0.049f, 0.063f, 0.204f, 0.235f, 0.095f, -0.005f, -0.051f, -0.073f, -0.077f, -0.072f, -0.063f, -0.053f, -0.043f, -0.033f, -0.017f, 0.003f, 0.023f, 0.039f, 0.050f, 0.057f, 0.062f };
        static readonly float[] DownElbowY = { -0.230f, -0.234f, -0.200f, -0.109f, 0.011f, 0.107f, 0.165f, 0.173f, 0.075f, -0.160f, -0.285f, -0.290f, -0.270f, -0.253f, -0.247f, -0.250f, -0.257f, -0.263f, -0.268f, -0.272f, -0.275f, -0.277f, -0.276f, -0.273f, -0.269f, -0.264f, -0.260f };

        static readonly float[][] Level = { LevelWristX, LevelWristY, LevelPalmX, LevelPalmY, LevelElbowX, LevelElbowY };
        static readonly float[][] Up = { UpWristX, UpWristY, UpPalmX, UpPalmY, UpElbowX, UpElbowY };
        static readonly float[][] Down = { DownWristX, DownWristY, DownPalmX, DownPalmY, DownElbowX, DownElbowY };
    }
}
