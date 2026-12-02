using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The scarf that stays at the hero's neck while the veil is a weapon (veil_forms_v1, panels 2-6: whatever weapon
    /// he holds, a scarf of ink still streams back from his collar). The veil's own cloth has become the weapon, so this
    /// is drawn on its own: a shorter scarf laid on the same S (<see cref="VeilSpine"/>) in the same ink (the Veil
    /// material, loose), its layers fanned and tapered as the loose scarf's are, fading in as the weapon forms and out
    /// as it melts back into the scarf. Owned and driven by <see cref="VeilRenderer"/>.
    /// </summary>
    public sealed class VeilNeckScarf
    {
        /// <summary>The scarf's length (m) while the veil is a weapon.</summary>
        public const float Length = 1.9f;
        /// <summary>Samples along each layer.</summary>
        public const int Samples = 40;
        /// <summary>Its share of the loose scarf's width.</summary>
        public const float WidthScale = 1.25f;   // (the concept's: broad light washes, not a narrow dark streak)

        /// <summary>Its layers: which of the loose scarf's strands (VeilRenderer.Strands) it is drawn with.</summary>
        // (fewer layers spread wider: all ten laid over one another blurred into a smudge)
        static readonly int[] Layers = { 0, 17, 2, 4, 1, 5, 18 };

        readonly Mesh mesh;
        readonly GameObject meshObject;
        readonly Vector3[] verts;
        readonly Vector3[] normals;
        readonly Color[] colors;
        readonly Vector2[] data;
        readonly Vector3[] line = new Vector3[Samples];

        public VeilNeckScarf(Material material)
        {
            int per = Samples * 2;
            verts = new Vector3[Layers.Length * per];
            normals = new Vector3[verts.Length];
            colors = new Color[verts.Length];
            data = new Vector2[verts.Length];
            var uvs = new Vector2[verts.Length];
            var rows = new Vector2[verts.Length];
            var tris = new int[Layers.Length * (Samples - 1) * 6];
            int t = 0;
            for (int l = 0; l < Layers.Length; l++)
            {
                var st = VeilRenderer.Strands[Layers[l]];
                var row = new Vector2(VeilRenderer.StrokeRow(st.width), Mathf.Max(1f, VeilRenderer.StrokeRepeats(st) * 0.6f));
                for (int i = 0; i < Samples; i++)
                {
                    int v = l * per + i * 2;
                    float u = 0.9f * i / (Samples - 1);
                    uvs[v] = new Vector2(u, 0f); uvs[v + 1] = new Vector2(u, 1f);
                    rows[v] = rows[v + 1] = row;
                    normals[v] = normals[v + 1] = Vector3.back;
                    data[v] = data[v + 1] = new Vector2(0f, st.seed);
                    if (i == Samples - 1) continue;
                    tris[t++] = v; tris[t++] = v + 2; tris[t++] = v + 1;
                    tris[t++] = v + 1; tris[t++] = v + 2; tris[t++] = v + 3;
                }
            }
            mesh = new Mesh { name = "VeilNeckScarf" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetUVs(1, data);
            mesh.SetUVs(2, rows);
            mesh.triangles = tris;
            meshObject = new GameObject("VeilNeckScarf");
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

        /// <summary>
        /// Lays the scarf from <paramref name="root"/> (behind the collar), streaming towards <paramref name="back"/>
        /// (-1 left, +1 right), at <paramref name="shown"/> (0 hidden .. 1 full: how far the veil is a weapon).
        /// </summary>
        public void Update(Vector3 root, float back, float time, Vector2 motion, float shown)
        {
            if (shown <= 0.001f) { if (meshObject.activeSelf) meshObject.SetActive(false); return; }
            if (!meshObject.activeSelf) meshObject.SetActive(true);
            // grows out of the collar as it appears (a scarf, not a flag snapped on)
            float length = Length * Mathf.Lerp(0.35f, 1f, Mathf.SmoothStep(0f, 1f, shown));
            for (int i = 0; i < Samples; i++)
            {
                float s = (float)i / (Samples - 1);
                Vector2 p = VeilSpine.Point(s, length, time, motion, back);
                line[i] = root + new Vector3(p.x, p.y, 0f);
            }
            int per = Samples * 2;
            for (int l = 0; l < Layers.Length; l++)
            {
                var st = VeilRenderer.Strands[Layers[l]];
                bool hair = st.width < 0.2f;
                float start = st.start * 0.6f, end = Mathf.Min(1f, st.end);
                for (int i = 0; i < Samples; i++)
                {
                    int v = l * per + i * 2;
                    float u = (float)i / (Samples - 1);
                    float f = Mathf.Lerp(start, end, u);
                    float fi = f * (Samples - 1);
                    int i0 = Mathf.Min(Mathf.FloorToInt(fi), Samples - 2);
                    Vector3 c = Vector3.Lerp(line[i0], line[i0 + 1], fi - i0);
                    Vector3 flow = line[i0 + 1] - line[i0];
                    flow.z = 0f;
                    Vector3 across = flow.sqrMagnitude > 1e-10f ? new Vector3(-flow.y, flow.x, 0f).normalized : Vector3.up;
                    // its layers above and below the band, opening out towards its end (the loose scarf's sheaf)
                    float off = (VeilRenderer.InkFan(f, st.side) * 2.2f + st.side * 0.1f * Mathf.SmoothStep(0f, 1f, f * 2f)) * (hair ? 0.6f : 1f);
                    off *= Mathf.SmoothStep(0f, 1f, u / 0.35f);
                    c += Vector3.down * off;
                    c.z += 0.01f * l;
                    // wide behind the collar, thinning to a point at its end; each layer grows out of the band
                    float w = VeilRenderer.InkScarfWidth(f * length * 1.4f) * st.width * VeilRenderer.LooseInkWidth * WidthScale;
                    w *= Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, (1f - u) / 0.45f));
                    if (st.start > 0f) w *= Mathf.SmoothStep(0f, 1f, u / 0.3f);
                    w = Mathf.Max(w, hair ? 0.006f : 0.01f);
                    verts[v] = c + across * (w * 0.5f);
                    verts[v + 1] = c - across * (w * 0.5f);
                    float a = st.alpha * 0.75f * shown * Mathf.SmoothStep(0f, 1f, u / 0.12f + (st.start > 0f ? 0f : 0.6f));
                    // (lighter than the loose scarf: the concept's scarf beside a weapon is a pale translucent veil)
                    colors[v] = colors[v + 1] = new Color(st.tint.r * 1.15f, st.tint.g * 1.1f, st.tint.b * 1.1f, a);
                }
            }
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.RecalculateBounds();
        }
    }
}
