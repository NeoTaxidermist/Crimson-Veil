using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// Drops and flecks of ink flung off the loose scarf (veil_forms_v1: little round drops and short comet-tailed
    /// flecks scattered round the sheaf, mostly along its outer layers and towards its end). Each one is born beside a
    /// strand, drifts out from it and back along the flow, and fades; it is drawn by the InkDrop shader (its shape is
    /// computed there, a round head and a thinning tail). Owned and driven by <see cref="VeilRenderer"/>.
    /// </summary>
    public sealed class VeilDrops
    {
        /// <summary>How many drops are out at once.</summary>
        public const int Count = 22;
        /// <summary>How far along a strand's body (0 where it starts .. 1 its end) drops are flung from.</summary>
        public const float FromAlong = 0.35f, ToAlong = 0.98f;
        /// <summary>How long a drop lives (s), and over how long it appears and fades.</summary>
        public const float LifeMin = 1.8f, LifeMax = 3.6f, FadeIn = 0.35f, FadeOut = 0.8f;
        /// <summary>How far (m) beyond its strand's edge a drop is born, and how far it drifts out over its life.</summary>
        public const float GapMin = 0.02f, GapMax = 0.16f, DriftOut = 0.12f;
        /// <summary>How far (m) it falls back along the flow over its life.</summary>
        public const float DriftBack = 0.18f;
        /// <summary>A round drop's size (head radius, m), a fleck's length (m) - one in <see cref="FleckShare"/> is a fleck.</summary>
        public const float DropMin = 0.01f, DropMax = 0.026f, FleckMin = 0.07f, FleckMax = 0.16f, FleckShare = 0.45f;

        struct Drop
        {
            public int strand;
            public float along, side, gap, age, life, length, head;
        }

        readonly Drop[] drops = new Drop[Count];
        readonly System.Random random = new System.Random(1931);
        readonly Mesh mesh;
        readonly GameObject meshObject;
        readonly Vector3[] verts = new Vector3[Count * 4];
        readonly Color[] colors = new Color[Count * 4];
        readonly Vector2[] uvs = new Vector2[Count * 4];
        readonly Vector2[] shapes = new Vector2[Count * 4];

        public VeilDrops(Material material)
        {
            mesh = new Mesh { name = "VeilDrops" };
            mesh.MarkDynamic();
            var tris = new int[Count * 6];
            for (int d = 0; d < Count; d++)
            {
                int v = d * 4, t = d * 6;
                uvs[v] = new Vector2(0f, 0f); uvs[v + 1] = new Vector2(0f, 1f); uvs[v + 2] = new Vector2(1f, 0f); uvs[v + 3] = new Vector2(1f, 1f);
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v + 2; tris[t + 4] = v + 1; tris[t + 5] = v + 3;
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            meshObject = new GameObject("VeilDrops");
            meshObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = meshObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            // (born spread out over their lives, not all at once)
            for (int d = 0; d < Count; d++) { drops[d] = NewDrop(); drops[d].age = (float)random.NextDouble() * drops[d].life; }
        }

        public void Destroy()
        {
            if (meshObject != null) Object.Destroy(meshObject);
            if (mesh != null) Object.Destroy(mesh);
        }

        float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();

        Drop NewDrop()
        {
            // (from the strands that make the sheaf's outline: the outer layers more often than the band itself)
            var strands = VeilRenderer.Strands;
            int s;
            do s = random.Next(strands.Length);
            while (strands[s].drawnOnly && random.NextDouble() < 0.7);
            bool fleck = random.NextDouble() < FleckShare;
            var d = new Drop
            {
                strand = s,
                along = Mathf.Lerp(FromAlong, ToAlong, Mathf.Sqrt((float)random.NextDouble())),   // more towards the end
                side = strands[s].side > 0f ? 1f : strands[s].side < 0f ? -1f : (random.NextDouble() < 0.5 ? -1f : 1f),
                gap = Range(GapMin, GapMax),
                life = Range(LifeMin, LifeMax),
                age = 0f,
            };
            if (fleck) { d.length = Range(FleckMin, FleckMax); d.head = Range(0.1f, 0.16f); }
            else { float r = Range(DropMin, DropMax); d.length = r * Range(2.2f, 3.2f); d.head = r / d.length; }
            return d;
        }

        /// <summary>Moves the drops on by <paramref name="dt"/> and lays them beside the scarf as <paramref name="veil"/>
        /// last drew it; <paramref name="loose"/> (0..1) fades them all out as it hardens into a weapon.</summary>
        public void Update(VeilRenderer veil, float dt, float loose)
        {
            for (int d = 0; d < Count; d++)
            {
                ref var dr = ref drops[d];
                dr.age += dt;
                if (dr.age >= dr.life) dr = NewDrop();
                float life = dr.age / dr.life;
                int v = d * 4;
                float a = Mathf.SmoothStep(0f, 1f, dr.age / FadeIn) * Mathf.SmoothStep(0f, 1f, (dr.life - dr.age) / FadeOut) * loose;
                if (a <= 0.001f || !veil.StrandPoint(dr.strand, dr.along, out var at, out var flow, out var across, out float half, out float alpha))
                {
                    verts[v] = verts[v + 1] = verts[v + 2] = verts[v + 3] = Vector3.zero;
                    colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = Color.clear;
                    continue;
                }
                a *= Mathf.Clamp01(alpha * 1.5f);
                // beside the strand on its own side, drifting out and back along the flow as it goes
                Vector3 centre = at + across * (dr.side * (half + dr.gap + DriftOut * life)) + flow * (DriftBack * life);
                // a fleck points along the flow, its tail trailing back towards where it came from
                Vector3 head = centre + flow * (dr.length * 0.5f), tail = centre - flow * (dr.length * 0.5f);
                Vector3 w = across * (dr.head * dr.length);
                verts[v] = tail - w; verts[v + 1] = tail + w; verts[v + 2] = head - w; verts[v + 3] = head + w;
                var c = new Color(1f, 1f, 1f, a);
                colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = c;
                shapes[v] = shapes[v + 1] = shapes[v + 2] = shapes[v + 3] = new Vector2(dr.head, 0f);
            }
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.SetUVs(1, shapes);
            mesh.RecalculateBounds();
        }
    }
}
