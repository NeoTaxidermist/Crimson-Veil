using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The inside of the shield (veil_forms_v1, panel 5): not a hoop round the hero but a sphere of swirling ink - pale
    /// translucent washes winding round inside the ring, through which he is seen. Drawn with the Veil material as
    /// loose ink (wide, light, translucent strokes in spirals), turning slowly, shown as the shield sets. Owned and
    /// driven by <see cref="VeilRenderer"/>.
    /// </summary>
    public sealed class VeilShieldOrb
    {
        /// <summary>How many washes swirl inside the ring.</summary>
        public const int Washes = 7;
        /// <summary>Samples along each wash.</summary>
        public const int Samples = 32;
        /// <summary>How fast the washes turn (rad/s).</summary>
        public const float Spin = 0.55f;
        /// <summary>Opacity of a wash (they are veils the hero is seen through).</summary>
        public const float WashAlpha = 0.6f;   // (light pink-red washes: darker and thin, the grade turned them grey)

        readonly Mesh mesh;
        readonly GameObject meshObject;
        readonly Vector3[] verts;
        readonly Color[] colors;

        // each wash: its start angle, how far round it winds, its radius from .. to (share of the ring's), its width
        static readonly float[] Start = { 0f, 1.3f, 2.4f, 3.5f, 4.4f, 5.3f, 0.7f };
        static readonly float[] Sweep = { 2.6f, 2.2f, 2.9f, 2.4f, 2.0f, 2.7f, 3.1f };
        static readonly float[] From = { 0.92f, 0.85f, 0.7f, 0.95f, 0.6f, 0.88f, 0.5f };
        static readonly float[] To = { 0.55f, 0.35f, 0.92f, 0.45f, 0.9f, 0.62f, 0.2f };
        static readonly float[] Width = { 0.42f, 0.36f, 0.3f, 0.4f, 0.28f, 0.34f, 0.26f };

        public VeilShieldOrb(Material material)
        {
            int per = Samples * 2;
            verts = new Vector3[Washes * per];
            colors = new Color[verts.Length];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var data = new Vector2[verts.Length];
            var rows = new Vector2[verts.Length];
            var tris = new int[Washes * (Samples - 1) * 6];
            int t = 0;
            for (int w = 0; w < Washes; w++)
                for (int i = 0; i < Samples; i++)
                {
                    int v = w * per + i * 2;
                    float u = 0.9f * i / (Samples - 1);
                    uvs[v] = new Vector2(u, 0f); uvs[v + 1] = new Vector2(u, 1f);
                    normals[v] = normals[v + 1] = Vector3.back;
                    data[v] = data[v + 1] = new Vector2(0f, 0.13f * w + 0.07f);
                    rows[v] = rows[v + 1] = new Vector2(0f, 2f);   // the wide wash of the painted strokes
                    if (i == Samples - 1) continue;
                    tris[t++] = v; tris[t++] = v + 2; tris[t++] = v + 1;
                    tris[t++] = v + 1; tris[t++] = v + 2; tris[t++] = v + 3;
                }
            mesh = new Mesh { name = "VeilShieldOrb" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetUVs(1, data);
            mesh.SetUVs(2, rows);
            mesh.triangles = tris;
            meshObject = new GameObject("VeilShieldOrb");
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

        /// <summary>Lays the washes round <paramref name="centre"/> inside a ring of <paramref name="radius"/> m, at
        /// <paramref name="shown"/> (0..1, how far the shield has set), winding the way <paramref name="facing"/> turns.</summary>
        public void Update(Vector3 centre, float radius, float facing, float time, float shown)
        {
            if (shown <= 0.001f) { if (meshObject.activeSelf) meshObject.SetActive(false); return; }
            if (!meshObject.activeSelf) meshObject.SetActive(true);
            int per = Samples * 2;
            float turn = time * Spin * (facing < 0f ? -1f : 1f);
            for (int w = 0; w < Washes; w++)
            {
                for (int i = 0; i < Samples; i++)
                {
                    float u = (float)i / (Samples - 1);
                    float a = Start[w] + turn + Sweep[w] * u * (facing < 0f ? -1f : 1f);
                    float r = radius * Mathf.Lerp(From[w], To[w], u) * Mathf.Lerp(0.6f, 1f, shown);
                    // (a breath of the ink: the washes swell and settle as they turn)
                    r *= 1f + 0.04f * Mathf.Sin(time * 1.3f + w * 1.7f + u * 3f);
                    Vector3 c = centre + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.02f * (w - Washes * 0.5f));
                    // across the wash: towards the centre and out (its width thins to a point at both ends)
                    Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    float wd = Width[w] * radius * 0.45f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(u))), 0.6f) + 0.004f;
                    int v = w * per + i * 2;
                    verts[v] = c + radial * wd;
                    verts[v + 1] = c - radial * wd;
                    float alpha = WashAlpha * shown * Mathf.Max(0f, Mathf.Sin(Mathf.PI * u));
                    colors[v] = colors[v + 1] = new Color(1.2f, 1.1f, 1.1f, alpha);
                }
            }
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.RecalculateBounds();
        }
    }
}
