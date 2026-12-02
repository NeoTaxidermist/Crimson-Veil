using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The ink that dresses a weapon as the concept paints it (veil_forms_v1, panels 2-6): fine fibres of ink that
    /// peel off the weapon and curl away from it into little whorls, flickering as it moves, and the bands of ink wound
    /// round the weapon arm from the shoulder to the fist. Laid on the weapon as it is drawn (its line from the grip to
    /// its tip, VeilRenderer.DrawnPoint) and on the arm's bones; drawn with the Veil material as loose ink. Owned and
    /// driven by <see cref="VeilRenderer"/>.
    /// </summary>
    public sealed class VeilWeaponInk
    {
        /// <summary>Fibres dressing a weapon, and samples along each.</summary>
        public const int Fibres = 34, FibreSamples = 24;
        /// <summary>Bands of ink wound round the arm, and samples along each.</summary>
        public const int Wraps = 3, WrapSamples = 48;
        /// <summary>Points along the weapon's line handed in.</summary>
        public const int PathPoints = 48;

        /// <summary>The bow's arrow, nocked on the string (the concept, panel 6): its length and its head (m).</summary>
        public const float ArrowLength = 1.55f, ArrowHead = 0.22f, ArrowHeadWidth = 0.13f, ArrowShaft = 0.032f;

        const int Arrow = Fibres + Wraps;
        const int Strokes = Fibres + Wraps + 1;
        const int MaxSamples = WrapSamples;

        readonly Mesh mesh;
        readonly GameObject meshObject;
        readonly Vector3[] verts;
        readonly Color[] colors;
        readonly Vector3[] path = new Vector3[PathPoints];
        readonly float[] pathAt = new float[PathPoints];
        readonly Vector3[] line = new Vector3[MaxSamples];
        readonly float[] seeds = new float[Fibres];

        public VeilWeaponInk(Material material)
        {
            int per = MaxSamples * 2;
            verts = new Vector3[Strokes * per];
            colors = new Color[verts.Length];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var data = new Vector2[verts.Length];
            var rows = new Vector2[verts.Length];
            var tris = new int[Strokes * (MaxSamples - 1) * 6];
            int t = 0;
            for (int k = 0; k < Strokes; k++)
                for (int i = 0; i < MaxSamples; i++)
                {
                    int v = k * per + i * 2;
                    float u = 0.9f * i / (MaxSamples - 1);
                    uvs[v] = new Vector2(u, 0f); uvs[v + 1] = new Vector2(u, 1f);
                    normals[v] = normals[v + 1] = Vector3.back;
                    data[v] = data[v + 1] = new Vector2(0f, 0.11f * k + 0.05f);
                    // the fibres take the hairline row of the painted strokes, the wound bands the narrower ribbon
                    rows[v] = rows[v + 1] = k < Fibres ? new Vector2(2f, 2f) : new Vector2(1f, 3f);
                    if (i == MaxSamples - 1) continue;
                    tris[t++] = v; tris[t++] = v + 2; tris[t++] = v + 1;
                    tris[t++] = v + 1; tris[t++] = v + 2; tris[t++] = v + 3;
                }
            for (int k = 0; k < Fibres; k++) seeds[k] = Mathf.Repeat(k * 0.618034f + 0.137f, 1f);
            mesh = new Mesh { name = "VeilWeaponInk" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetUVs(1, data);
            mesh.SetUVs(2, rows);
            mesh.triangles = tris;
            meshObject = new GameObject("VeilWeaponInk");
            meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = meshObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            meshObject.SetActive(false);
        }

        public void Destroy()
        {
            if (meshObject != null) Object.Destroy(meshObject);
            if (mesh != null) Object.Destroy(mesh);
        }

        /// <summary>The weapon's line (grip to tip) to dress: <paramref name="count"/> points into <see cref="Path"/>.</summary>
        public Vector3[] Path => path;

        /// <summary>
        /// Dresses the weapon whose line is in <see cref="Path"/> (<paramref name="count"/> points) as
        /// <paramref name="form"/>, the arm from <paramref name="shoulder"/> by <paramref name="elbow"/> to
        /// <paramref name="wrist"/>, at <paramref name="shown"/> (0..1: how far the veil is a weapon).
        /// </summary>
        public void Update(int count, VeilForm form, Vector3 shoulder, Vector3 elbow, Vector3 wrist, bool armKnown,
            float facing, float time, float shown) => Update(count, form, shoulder, elbow, wrist, armKnown, facing, time, shown, false, Vector3.zero);

        /// <summary>... and the bow's arrow nocked at <paramref name="nock"/> when <paramref name="arrow"/>.</summary>
        public void Update(int count, VeilForm form, Vector3 shoulder, Vector3 elbow, Vector3 wrist, bool armKnown,
            float facing, float time, float shown, bool arrow, Vector3 nock)
        {
            if (shown <= 0.001f || count < 2) { if (meshObject.activeSelf) meshObject.SetActive(false); return; }
            if (!meshObject.activeSelf) meshObject.SetActive(true);
            // the line's length along it
            pathAt[0] = 0f;
            for (int i = 1; i < count; i++) pathAt[i] = pathAt[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            float total = Mathf.Max(1e-4f, pathAt[count - 1]);

            Profile(form, out float from, out float to, out float reach, out float lengthOf, out float upShare, out float width);
            int per = MaxSamples * 2;
            for (int k = 0; k < Fibres; k++)
            {
                float sd = seeds[k];
                // where it peels off the weapon, which side, how far out it curls and how long it runs
                float s0 = Mathf.Lerp(from, to, sd);
                float side = Mathf.Repeat(sd * 7.31f, 1f) < upShare ? 1f : -1f;
                float out0 = reach * Mathf.Lerp(0.35f, 1f, Mathf.Repeat(sd * 3.7f, 1f));
                float run = lengthOf * Mathf.Lerp(0.5f, 1f, Mathf.Repeat(sd * 5.3f, 1f));
                float curl = Mathf.Lerp(0.6f, 1.3f, Mathf.Repeat(sd * 2.9f, 1f)) * side * facing;
                float flick = Mathf.Sin(time * (2.1f + 1.7f * sd) + sd * 20f);
                for (int i = 0; i < MaxSamples; i++)
                {
                    float u = (float)Mathf.Min(i, FibreSamples - 1) / (FibreSamples - 1);
                    // along the weapon, trailing back towards the grip as it lifts off
                    float s = Mathf.Clamp01(s0 - run * u / total);
                    Vector3 at = At(s * total, count, out Vector3 dir);
                    Vector3 across = new Vector3(-dir.y, dir.x, 0f) * (side * Mathf.Sign(facing == 0f ? 1f : facing));
                    if (across.y * side < 0f && form != VeilForm.Shield) across = -across;
                    // out from the weapon in a swelling arc, its end winding into a little whorl
                    // (rising gently as it trails back, a fibre of the concept's; lifted straight off the weapon in the
                    // first stretch, the fibres stood along it like spikes)
                    float lift = out0 * Mathf.Pow(u, 1.15f) * (1f + 0.15f * flick);
                    float a = curl * Mathf.PI * 1.4f * Mathf.Pow(u, 2.2f);
                    Vector3 p = at + across * lift + (Mathf.Cos(a) - 1f) * across * out0 * 0.35f * u - dir * Mathf.Sin(a) * out0 * 0.35f * u;
                    p.z = at.z - 0.02f;
                    line[i] = p;
                }
                float w0 = width * Mathf.Lerp(0.5f, 1.2f, Mathf.Repeat(sd * 9.1f, 1f));
                Lay(k, FibreSamples, w0, 0.95f * shown, new Color(0.95f, 0.9f, 0.9f));
            }

            // the fibres lightly wound round the arm, from the shoulder to the fist
            for (int b = 0; b < Wraps; b++)
            {
                int k = Fibres + b;
                if (!armKnown) { Lay(k, WrapSamples, 0f, 0f, Color.white); continue; }
                float upper = Vector3.Distance(shoulder, elbow), lower = Vector3.Distance(elbow, wrist);
                float arm = Mathf.Max(1e-3f, upper + lower);
                float turns = 1.6f + 0.4f * b, phase = b * 2.1f + time * (0.6f + 0.2f * b);
                for (int i = 0; i < WrapSamples; i++)
                {
                    float u = (float)i / (WrapSamples - 1);
                    float d = u * arm;
                    Vector3 c = d < upper ? Vector3.Lerp(shoulder, elbow, d / Mathf.Max(1e-3f, upper)) : Vector3.Lerp(elbow, wrist, (d - upper) / Mathf.Max(1e-3f, lower));
                    Vector3 dir = d < upper ? elbow - shoulder : wrist - elbow;
                    dir.z = 0f;
                    dir = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.down;
                    Vector3 across = new Vector3(-dir.y, dir.x, 0f);
                    float th = phase + turns * Mathf.PI * 2f * u;
                    float r = WrapRadius * (1f + 0.25f * Mathf.Sin(u * 9f + b));
                    Vector3 p = c + across * (Mathf.Sin(th) * r) + dir * (Mathf.Cos(th) * r * 0.35f);
                    p.z = c.z - Mathf.Cos(th) * r - 0.05f;   // round in front of the arm (toward the camera) and behind it
                    line[i] = p;
                }
                Lay(k, WrapSamples, WrapWidth, 0.7f * shown, new Color(1.05f, 1f, 1f), wrap: true, phase: phase, turns: turns);
            }

            // the arrow: a straight shaft from the string ahead past the bow, a barbed head at its point
            {
                Vector3 dir = new Vector3(facing < 0f ? -1f : 1f, 0f, 0f);
                for (int i = 0; i < MaxSamples; i++)
                {
                    float u = (float)i / (MaxSamples - 1);
                    line[i] = nock + dir * (ArrowLength * u) + Vector3.back * 0.03f;
                }
                int per2 = MaxSamples * 2;
                for (int i = 0; i < MaxSamples; i++)
                {
                    int v = Arrow * per2 + i * 2;
                    float u = (float)i / (MaxSamples - 1);
                    float d = (1f - u) * ArrowLength;   // from the point back
                    float w = d < ArrowHead ? Mathf.Lerp(0f, ArrowHeadWidth, d / ArrowHead) : ArrowShaft;
                    if (d >= ArrowHead && d < ArrowHead + 0.03f) w = Mathf.Lerp(ArrowHeadWidth * 0.5f, ArrowShaft, (d - ArrowHead) / 0.03f);
                    verts[v] = line[i] + Vector3.up * (w * 0.5f);
                    verts[v + 1] = line[i] - Vector3.up * (w * 0.5f);
                    colors[v] = colors[v + 1] = new Color(0.9f, 0.85f, 0.85f, arrow ? shown : 0f);
                }
            }

            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.RecalculateBounds();
        }

        /// <summary>How the concept dresses each weapon: fibres peel off between <paramref name="from"/> and
        /// <paramref name="to"/> along it, curl up to <paramref name="reach"/> m out, run <paramref name="length"/> m,
        /// the share of them above it, and their width (m).</summary>
        public static void Profile(VeilForm form, out float from, out float to, out float reach, out float length, out float upShare, out float width)
        {
            switch (form)
            {
                case VeilForm.Sword: from = 0.15f; to = 0.95f; reach = 0.36f; length = 0.8f; upShare = 0.7f; width = 0.024f; return;
                case VeilForm.Spear: from = 0.05f; to = 0.78f; reach = 0.24f; length = 0.7f; upShare = 0.55f; width = 0.02f; return;
                case VeilForm.Whip: from = 0.1f; to = 0.98f; reach = 0.14f; length = 0.8f; upShare = 0.5f; width = 0.02f; return;
                case VeilForm.Bow: from = 0.03f; to = 0.28f; reach = 0.12f; length = 0.25f; upShare = 0.5f; width = 0.018f; return;   // (on the limb: laid on the string they flew off it as wedges)
                case VeilForm.Shield: from = 0f; to = 1f; reach = 0.24f; length = 0.6f; upShare = 0.5f; width = 0.022f; return;
                default: from = 0f; to = 1f; reach = 0.1f; length = 0.3f; upShare = 0.5f; width = 0.01f; return;
            }
        }

        /// <summary>How far (m) the bands of ink stand off the arm's bones, and their width.</summary>
        // (the user: fibres that lightly wind round the arm - not bands of ink)
        public const float WrapRadius = 0.07f, WrapWidth = 0.011f;

        Vector3 At(float d, int count, out Vector3 dir)
        {
            int i = 1;
            while (i < count - 1 && pathAt[i] < d) i++;
            float span = Mathf.Max(1e-5f, pathAt[i] - pathAt[i - 1]);
            float f = Mathf.Clamp01((d - pathAt[i - 1]) / span);
            dir = path[i] - path[i - 1];
            dir.z = 0f;
            dir = dir.sqrMagnitude > 1e-10f ? dir.normalized : Vector3.right;
            return Vector3.Lerp(path[i - 1], path[i], f);
        }

        void Lay(int k, int samples, float width, float alpha, Color tint, bool wrap = false, float phase = 0f, float turns = 0f)
        {
            int per = MaxSamples * 2;
            for (int i = 0; i < MaxSamples; i++)
            {
                int v = k * per + i * 2;
                int j = Mathf.Min(i, samples - 1);
                float u = (float)j / Mathf.Max(1, samples - 1);
                Vector3 p = line[j];
                Vector3 d = line[Mathf.Min(j + 1, samples - 1)] - line[Mathf.Max(j - 1, 0)];
                d.z = 0f;
                Vector3 across = d.sqrMagnitude > 1e-10f ? new Vector3(-d.y, d.x, 0f).normalized : Vector3.up;
                // tapering to nothing at both ends (a fibre is a flick of the brush)
                float w = width * Mathf.Sin(Mathf.PI * Mathf.Clamp(u, 0.02f, 0.98f)) * (wrap ? 1f : Mathf.Lerp(1.15f, 0.4f, u));
                verts[v] = p + across * (w * 0.5f);
                verts[v + 1] = p - across * (w * 0.5f);
                float a = alpha * Mathf.SmoothStep(0f, 1f, u / 0.15f) * Mathf.SmoothStep(0f, 1f, (1f - u) / 0.15f);
                // a band behind the arm shows only faintly through it
                if (wrap) a *= Mathf.Lerp(0.25f, 1f, 0.5f + 0.5f * Mathf.Cos(phase + turns * Mathf.PI * 2f * u));
                if (i >= samples) a = 0f;
                colors[v] = colors[v + 1] = new Color(tint.r, tint.g, tint.b, a);
            }
        }
    }
}
