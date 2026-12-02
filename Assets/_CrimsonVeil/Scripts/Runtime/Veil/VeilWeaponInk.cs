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
        public const int Fibres = 34, FibreSamples = 44;
        /// <summary>Bands of ink wound round the arm, and samples along each.</summary>
        public const int Wraps = 3, WrapSamples = 48;
        /// <summary>Points along the weapon's line handed in.</summary>
        public const int PathPoints = 48;

        /// <summary>The bow's arrow, nocked on the string (the concept, panel 6): its length and its head (m).</summary>
        public const float ArrowLength = 1.3f, ArrowHead = 0.22f, ArrowHeadWidth = 0.13f, ArrowShaft = 0.032f;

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
        readonly float[] lineW = new float[MaxSamples];
        readonly float[] lineA = new float[MaxSamples];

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
                    // (set like the weapon itself: crisp saturated crimson strokes with a deep core - as loose wash
                    // the flames read pale pink, not the concept's ink)
                    data[v] = data[v + 1] = new Vector2(1f, 0.11f * k + 0.05f);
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
                Flame(k, form, count, total, from, to, reach, lengthOf, upShare, width, facing, time);
                LayShaped(k, FibreSamples, shown, new Color(FlameTint, FlameTint, FlameTint));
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

        /// <summary>The flames' ink: a deep crimson as the concept's (the light tints read pink and pale).</summary>
        public const float FlameTint = 1f;
        /// <summary>How long (s) a flame lives: it licks out of the weapon, burns, and dies down as another rises.</summary>
        public const float FlameLife = 3.2f;

        /// <summary>
        /// One flame of ink off the weapon as the concept paints them: a brush stroke that leaves the weapon's edge,
        /// sweeps back along it in a long arc and curls at its end into a hook or a whole loop, ending in a drop of
        /// ink (some with a drop flung on past it); on the spear some weave over and under the shaft instead. Drawn by
        /// its turning: the stroke's heading turns ever faster to its end, so every flame is a smooth curve, never
        /// a bent wire. Each one licks out, burns and dies down in its own time, so the weapon flickers.
        /// </summary>
        void Flame(int k, VeilForm form, int count, float total, float from, float to, float reach, float lengthOf,
            float upShare, float width, float facing, float time)
        {
            float sd = seeds[k];
            float r1 = Mathf.Repeat(sd * 7.31f, 1f), r2 = Mathf.Repeat(sd * 3.7f, 1f), r3 = Mathf.Repeat(sd * 5.3f, 1f);
            float r4 = Mathf.Repeat(sd * 2.9f, 1f), r5 = Mathf.Repeat(sd * 9.1f, 1f);
            float side = r1 < upShare ? 1f : -1f;
            float fs = facing < 0f ? -1f : 1f;
            // its life: it licks out (grows), burns, then fades as it drifts back along the weapon
            float life = Mathf.Repeat(time / (FlameLife * Mathf.Lerp(0.8f, 1.25f, r5)) + sd, 1f);
            float grow = Mathf.SmoothStep(0f, 1f, life / 0.28f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, (life - 0.72f) / 0.28f);
            float s0 = Mathf.Clamp01(Mathf.Lerp(from, to, sd) - 0.04f * life);
            Vector3 at0 = At(s0 * total, count, out Vector3 dir0);
            Vector3 up = new Vector3(-dir0.y, dir0.x, 0f) * fs;
            if (up.y < 0f && form != VeilForm.Shield) up = -up;
            Vector3 across = up * side;
            Vector3 back = -dir0;
            bool weave = form == VeilForm.Spear && r4 < 0.55f;
            float L = lengthOf * Mathf.Lerp(0.45f, 1f, r3) * Mathf.Lerp(0.35f, 1f, grow);
            // (how high it rises off the weapon, and how hard its end curls: a hook, or a whole loop)
            // (the concept's flames are long open arcs, a fountain of ink over the weapon; a few end in a loop)
            float rise = Mathf.Lerp(0.5f, 1.5f, r2) * Mathf.Clamp01(reach / Mathf.Max(0.05f, lengthOf) * 2.2f);
            bool loop = r4 > 0.8f;
            float curlEnd = loop ? Mathf.Lerp(4.2f, 5.2f, r2) : Mathf.Lerp(1.6f, 2.6f, r2);
            float sway = 0.18f * Mathf.Sin(time * (1.3f + 0.9f * sd) + sd * 17f);
            float step = L / (FibreSamples - 1);
            Vector3 p = at0 + across * 0.012f;
            float heading = Mathf.Atan2(rise, 1f) + sway;   // away from the weapon, back along it
            float wobble = Mathf.Lerp(2f, 3.2f, r5);
            bool drop = r3 > 0.55f;
            for (int i = 0; i < FibreSamples; i++)
            {
                float u = (float)i / (FibreSamples - 1);
                float a;
                // (gentle S-curves round the shaft: weaving harder, they coiled round it like a spring)
                if (weave) a = 0.5f * Mathf.Sin(u * Mathf.PI * wobble + sd * 6f + time * 0.8f) + sway * 0.5f;
                else
                {
                    // up and over in one open arc, and only its end curled tight into a small hook (curled all along
                    // its length a flame closed into a ring, a coil of rings round the weapon)
                    a = heading - 1.3f * heading * u - curlEnd * Mathf.SmoothStep(0f, 1f, (u - 0.76f) / 0.24f);
                }
                Vector3 d = back * Mathf.Cos(a) + across * Mathf.Sin(a);
                // (the drop is round, as the concept's: drawn over the stroke's last eighth it was a straight dash)
                if (i > 0) p += d * (drop && u >= 0.88f ? Mathf.Min(step, width * 0.45f) : step);
                line[i] = new Vector3(p.x, p.y, at0.z - 0.02f);
                // a brush stroke: fine where it leaves the weapon, swelling, finer through its curl, a drop at its end
                float body = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(u / 0.92f, 0.02f, 1f)), 0.6f);
                float w = width * (0.35f + 0.85f * body) * Mathf.Lerp(0.4f, 1f, fade);   // (dying down it thins, not pales)
                float a1 = Mathf.SmoothStep(0f, 1f, fade / 0.35f);
                if (drop)
                {
                    // the stroke ends a little short, a drop of ink flung on past it
                    if (u > 0.82f && u < 0.88f) a1 = 0f;
                    if (u >= 0.88f) w = width * 1.9f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - 0.88f) / 0.12f));
                }
                else if (u > 0.9f) w = Mathf.Max(w, width * 1.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - 0.9f) / 0.1f)));
                lineW[i] = w;
                lineA[i] = a1 * Mathf.SmoothStep(0f, 1f, u / 0.06f);
            }
        }

        /// <summary>Lays stroke <paramref name="k"/> along <see cref="line"/> with the widths and opacities of
        /// <see cref="lineW"/> and <see cref="lineA"/>.</summary>
        void LayShaped(int k, int samples, float shown, Color tint)
        {
            int per = MaxSamples * 2;
            for (int i = 0; i < MaxSamples; i++)
            {
                int v = k * per + i * 2;
                int j = Mathf.Min(i, samples - 1);
                Vector3 p = line[j];
                Vector3 d = line[Mathf.Min(j + 1, samples - 1)] - line[Mathf.Max(j - 1, 0)];
                d.z = 0f;
                Vector3 across = d.sqrMagnitude > 1e-10f ? new Vector3(-d.y, d.x, 0f).normalized : Vector3.up;
                float w = lineW[j];
                verts[v] = p + across * (w * 0.5f);
                verts[v + 1] = p - across * (w * 0.5f);
                float a = i >= samples ? 0f : lineA[j] * shown;
                colors[v] = colors[v + 1] = new Color(tint.r, tint.g, tint.b, a);
            }
        }

        /// <summary>How the concept dresses each weapon: fibres peel off between <paramref name="from"/> and
        /// <paramref name="to"/> along it, curl up to <paramref name="reach"/> m out, run <paramref name="length"/> m,
        /// the share of them above it, and their width (m).</summary>
        public static void Profile(VeilForm form, out float from, out float to, out float reach, out float length, out float upShare, out float width)
        {
            switch (form)
            {
                // (the concept's flames: the sword's rise up to 0.4 m off the blade and sweep back to the hilt; the
                // spear's weave along the shaft's front half; the whip's and the bow's are small licks off the stroke)
                case VeilForm.Sword: from = 0.04f; to = 0.9f; reach = 0.3f; length = 0.8f; upShare = 0.72f; width = 0.009f; return;
                case VeilForm.Spear: from = 0.22f; to = 0.86f; reach = 0.2f; length = 0.8f; upShare = 0.55f; width = 0.008f; return;
                case VeilForm.Whip: from = 0.1f; to = 0.98f; reach = 0.1f; length = 0.35f; upShare = 0.5f; width = 0.007f; return;
                case VeilForm.Bow: from = 0.03f; to = 0.28f; reach = 0.14f; length = 0.35f; upShare = 0.5f; width = 0.007f; return;   // (on the limb: laid on the string they flew off it as wedges)
                case VeilForm.Shield: from = 0f; to = 1f; reach = 0.24f; length = 0.6f; upShare = 0.5f; width = 0.01f; return;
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
