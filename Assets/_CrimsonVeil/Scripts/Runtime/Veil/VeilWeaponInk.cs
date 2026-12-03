using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The ink that dresses a weapon as the concept paints it (veil_forms_v1, panels 2-6): flames of ink that peel
    /// off the weapon and curl away from it, flickering as it moves, and the fibres wound round the weapon arm from the
    /// shoulder to the fist. A flame is drawn exactly as the scarf draws its hairline strokes - the same design: loose
    /// ink with the painted hairline row of the brush strokes, never thinner than a pixel (VeilRenderer.VisibleHalf),
    /// its end wound into the scarf's whorl (VeilRenderer.BuildCurl), and its drops the scarf's drops of ink (the
    /// InkDrop shader, as VeilDrops). Laid on the weapon as it is drawn (its line from the grip to its tip,
    /// VeilRenderer.DrawnPoint) and on the arm's bones. Owned and driven by <see cref="VeilRenderer"/>.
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

        /// <summary>Brush strokes laid along the weapon over its body, and the bow's two hooked tips.</summary>
        public const int Layers = 8, Hooks = 2;

        const int Arrow = Fibres + Wraps;
        const int LayerBase = Arrow + 1;
        const int HookBase = LayerBase + Layers;
        const int Strokes = HookBase + Hooks;
        const int MaxSamples = WrapSamples;

        readonly Mesh mesh;
        readonly GameObject meshObject;
        readonly Vector3[] verts;
        readonly Color[] colors;
        readonly Vector3[] path = new Vector3[PathPoints];
        readonly float[] pathAt = new float[PathPoints];
        readonly float[] pathHalf = new float[PathPoints];
        readonly Vector3[] hookCurl = new Vector3[WrapSamples];
        readonly Vector3[] line = new Vector3[MaxSamples];
        readonly float[] seeds = new float[Fibres];
        readonly float[] lineW = new float[MaxSamples];
        readonly float[] lineA = new float[MaxSamples];
        readonly Vector3[] curl = new Vector3[CurlSamples + 1];

        // the drops of ink flung off the flames' ends: one per flame, drawn as the scarf's (InkDrop)
        readonly Mesh dropMesh;
        readonly GameObject dropObject;
        readonly Vector3[] dropVerts = new Vector3[Fibres * 4];
        readonly Color[] dropColors = new Color[Fibres * 4];
        readonly Vector2[] dropShapes = new Vector2[Fibres * 4];
        Vector3 dropAt, dropFlow;
        float dropSize, dropAlpha;

        /// <summary>Half the width (m) of a screen pixel at the weapon (VeilRenderer.MinVisibleHalf): a hairline is
        /// never drawn thinner, only fainter - as the scarf's.</summary>
        public float MinHalfWidth;

        /// <summary>How far the nocked arrow is shown (0..1): gone the moment it is loosed - it flies as VeilArrow - and
        /// nocked again a moment later.</summary>
        public float ArrowShown = 1f;
        /// <summary>Which way (world, in the picture's plane) the nocked arrow points: the bow's aim.</summary>
        public Vector3 ArrowDir;

        /// <summary>The drawn mesh, and where the nocked arrow's strip lies in it (pairs of vertices across it, from its
        /// nock to its point) - for the tests.</summary>
        public Mesh Mesh => mesh;
        public static int ArrowFirstVertex => Arrow * MaxSamples * 2;
        public static int ArrowSamples => MaxSamples;

        public VeilWeaponInk(Material material, Material dropMaterial = null)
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
                    // the flames and the wound fibres are the scarf's loose ink (its hairline strokes); the arrow is set
                    // (a flame half set, FlameSet: the scarf's painted hairline stroke, but in the weapon's dense crimson -
                    // all loose, as thin as the scarf's hairlines, it read a pale pink beside the concept's red flames)
                    // (the layered strokes and the hooks are set as the weapon is: solid crimson strokes laid over it)
                    data[v] = data[v + 1] = new Vector2(k >= Arrow ? 1f : k < Fibres ? FlameSet : 0f, 0.11f * k + 0.05f);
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

            if (dropMaterial != null)
            {
                var duv = new Vector2[Fibres * 4];
                var dtris = new int[Fibres * 6];
                for (int d = 0; d < Fibres; d++)
                {
                    int v = d * 4, q = d * 6;
                    duv[v] = new Vector2(0f, 0f); duv[v + 1] = new Vector2(0f, 1f); duv[v + 2] = new Vector2(1f, 0f); duv[v + 3] = new Vector2(1f, 1f);
                    dtris[q] = v; dtris[q + 1] = v + 1; dtris[q + 2] = v + 2;
                    dtris[q + 3] = v + 2; dtris[q + 4] = v + 1; dtris[q + 5] = v + 3;
                }
                dropMesh = new Mesh { name = "VeilWeaponInkDrops" };
                dropMesh.MarkDynamic();
                dropMesh.vertices = dropVerts;
                dropMesh.uv = duv;
                dropMesh.triangles = dtris;
                dropObject = new GameObject("VeilWeaponInkDrops");
                dropObject.AddComponent<MeshFilter>().sharedMesh = dropMesh;
                var dr = dropObject.AddComponent<MeshRenderer>();
                dr.sharedMaterial = dropMaterial;
                dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dr.receiveShadows = false;
                dropObject.SetActive(false);
            }
        }

        public void Destroy()
        {
            if (meshObject != null) Object.Destroy(meshObject);
            if (mesh != null) Object.Destroy(mesh);
            if (dropObject != null) Object.Destroy(dropObject);
            if (dropMesh != null) Object.Destroy(dropMesh);
        }

        /// <summary>The weapon's line (grip to tip) to dress: <paramref name="count"/> points into <see cref="Path"/>.</summary>
        public Vector3[] Path => path;
        /// <summary>The weapon's drawn half width (m) at each point of <see cref="Path"/>.</summary>
        public float[] PathHalf => pathHalf;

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
            if (shown <= 0.001f || count < 2)
            {
                if (meshObject.activeSelf) meshObject.SetActive(false);
                if (dropObject != null && dropObject.activeSelf) dropObject.SetActive(false);
                return;
            }
            if (!meshObject.activeSelf) meshObject.SetActive(true);
            if (dropObject != null && !dropObject.activeSelf) dropObject.SetActive(true);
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
                LayDrop(k, shown);
            }
            if (dropMesh != null)
            {
                dropMesh.vertices = dropVerts;
                dropMesh.colors = dropColors;
                dropMesh.SetUVs(1, dropShapes);
                dropMesh.RecalculateBounds();
            }

            // brush strokes laid over the weapon's body (the concept's weapons are strokes laid over strokes) and the
            // bow's tips hooked as the scarf's ends are
            for (int j = 0; j < Layers; j++) Layer(LayerBase + j, j, form, count, total, time, shown);
            for (int h = 0; h < Hooks; h++) Hook(HookBase + h, h, form, count, total, facing, time, shown);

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
                // (along the aim the bow is turned to - level until v0.202, whatever the aim)
                Vector3 dir = ArrowDir.sqrMagnitude > 1e-4f ? ArrowDir.normalized : new Vector3(facing < 0f ? -1f : 1f, 0f, 0f);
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
                    // (its width across its own line: laid straight up, up-and-down it was no width at all - an arrow
                    // aimed up thinned to nothing, as the aim moved it came and went)
                    Vector3 across = new Vector3(-dir.y, dir.x, 0f);
                    verts[v] = line[i] + across * (w * 0.5f);
                    verts[v + 1] = line[i] - across * (w * 0.5f);
                    colors[v] = colors[v + 1] = new Color(0.9f, 0.85f, 0.85f, arrow ? shown * ArrowShown : 0f);
                }
            }

            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.RecalculateBounds();
        }

        /// <summary>The flames' ink: the scarf's own (a tint of 1, as its hairline strokes).</summary>
        public const float FlameTint = 1f;
        /// <summary>How opaque a flame is at its fullest: as the scarf's hairline strokes (VeilRenderer.Strands).</summary>
        public const float FlameAlpha = 0.9f;
        /// <summary>How long (s) a flame lives: it licks out of the weapon, burns, and dies down as another rises.</summary>
        public const float FlameLife = 3.2f;
        /// <summary>Samples of a flame's end whorl (VeilRenderer.BuildCurl), and its share of the flame's length.</summary>
        public const int CurlSamples = 12;
        public const float CurlShare = 0.22f;
        /// <summary>Turns of a flame's end whorl: a hook, and for one in five a whole loop (the concept's).</summary>
        public const float HookTurns = 0.4f, LoopTurns = 0.8f;
        /// <summary>How far a flame is set (the Veil shader's hardness): the scarf's stroke, the weapon's crimson.</summary>
        public const float FlameSet = 0.5f;
        /// <summary>How far a flame's arc turns back from its rise (of the rise): as the concept's, it keeps rising as
        /// flames do and eases back along the weapon (turned all the way back, it rang the blade in little circles).</summary>
        public const float FlameBend = 0.8f;
        /// <summary>The sword's flames ease back less: they rise over the blade on their way to its tip (the concept's) - bent
        /// as far as the others they sank under it.</summary>
        public const float SwordBend = 0.4f;

        /// <summary>
        /// One flame of ink off the weapon as the concept paints them, drawn as the scarf draws its hairline strokes:
        /// it leaves the weapon's edge, sweeps back along it in one open arc and winds at its end into the scarf's
        /// whorl (an Euler spiral, VeilRenderer.BuildCurl) - a hook, or a whole loop; some fling a drop of ink on past
        /// their end. On the spear some weave over and under the shaft instead. Each one licks out, burns and dies
        /// down in its own time, so the weapon flickers.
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
            // (only so many burn at once: the concept's sword has some fifteen flames and its blade shows between them -
            // all of them alight, they lay over the blade and hid it)
            if (Mathf.Repeat(sd * 13.7f, 1f) > Burning(form)) fade = 0f;
            // Which way it streams (the user: on the sword, the whip and the bow the concept's flames run from the grip
            // out to the tip - with the grain; only the spear's stream back from its point to the hero): it drifts that
            // way along the weapon as it burns.
            bool toTip = FlowsToTip(form);
            float s0 = Mathf.Clamp01(Mathf.Lerp(from, to, sd) + (toTip ? 0.04f : -0.04f) * life);
            // (a bow's limbs are both brush strokes frayed into fibres, as the concept's: half the flames on the lower one
            // - its line runs grip, upper limb, string, lower limb back to the grip, so there the tip lies behind)
            bool lowerLimb = form == VeilForm.Bow && r1 > 0.5f;
            if (lowerLimb) s0 = Mathf.Clamp01(1f - Mathf.Lerp(from, to, sd) - 0.04f * life);
            Vector3 at0 = At(s0 * total, count, out Vector3 dir0);
            Vector3 up = new Vector3(-dir0.y, dir0.x, 0f) * fs;
            if (up.y < 0f && form != VeilForm.Shield) up = -up;
            Vector3 across = up * side;
            Vector3 back = toTip != lowerLimb ? dir0 : -dir0;   // (the way it streams along the weapon)
            bool weave = form == VeilForm.Spear && r4 < 0.55f;
            float L = lengthOf * Mathf.Lerp(0.45f, 1f, r3) * Mathf.Lerp(0.35f, 1f, grow);
            // (streaming to the tip it ends by it, not out past the point into the air)
            if (toTip && !lowerLimb) L = Mathf.Min(L, Mathf.Max(0.08f, (1f - s0) * total));
            // (how high it rises off the weapon: the concept's flames are long open arcs, a fountain of ink over it)
            float rise = Mathf.Lerp(0.5f, 1.5f, r2) * Mathf.Clamp01(reach / Mathf.Max(0.05f, lengthOf) * 2.2f);
            bool loop = r4 > 0.9f;   // (one in ten: more, and the loops ringed the blade in circles)
            float sway = 0.18f * Mathf.Sin(time * (1.3f + 0.9f * sd) + sd * 17f);
            float heading = Mathf.Atan2(rise, 1f) + sway;   // away from the weapon, back along it
            float wobble = Mathf.Lerp(2f, 3.2f, r5);
            // the body: all of a weaving flame, the arc before the whorl of the others
            int bodyEnd = weave ? FibreSamples - 1 : FibreSamples - 1 - CurlSamples;
            float step = L * (weave ? 1f : 1f - CurlShare) / bodyEnd;
            Vector3 p = at0 + across * 0.012f;
            line[0] = new Vector3(p.x, p.y, at0.z - 0.02f);
            Vector3 d = back;
            for (int i = 1; i <= bodyEnd; i++)
            {
                float u = (float)i / bodyEnd;
                // (gentle S-curves round the shaft: weaving harder, they coiled round it like a spring)
                float a = weave ? 0.5f * Mathf.Sin(u * Mathf.PI * wobble + sd * 6f + time * 0.8f) + sway * 0.5f
                                : heading - (form == VeilForm.Sword ? SwordBend : FlameBend) * heading * u;   // up in one open arc, easing back along the weapon
                d = back * Mathf.Cos(a) + across * Mathf.Sin(a);
                p += d * step;
                line[i] = new Vector3(p.x, p.y, at0.z - 0.02f);
            }
            if (!weave)
            {
                // the end winds into the scarf's whorl, turning on the way the arc turns - down towards the weapon
                float cross = back.x * across.y - back.y * across.x;
                float sign = cross >= 0f ? -1f : 1f;
                float turns = (loop ? LoopTurns : HookTurns) * Mathf.Lerp(0.8f, 1.2f, r2) * Mathf.Lerp(0.6f, 1f, grow);
                VeilRenderer.BuildCurl(line[bodyEnd], Mathf.Atan2(d.y, d.x), sign, L * CurlShare, turns, CurlSamples, curl);
                for (int c = 1; c <= CurlSamples; c++) line[bodyEnd + c] = curl[c];
            }
            float gapAt = Mathf.Lerp(0.45f, 0.72f, r1);
            // a brush stroke as the scarf's hairlines: fine where it leaves the weapon, swelling, thinning through its
            // whorl to a fine end; dying down it thins as it fades
            for (int i = 0; i < FibreSamples; i++)
            {
                float u = (float)i / (FibreSamples - 1);
                float body = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(u, 0.02f, 0.98f)), 0.6f);
                lineW[i] = width * (0.3f + 0.9f * body) * Mathf.Lerp(0.5f, 1f, fade);
                lineA[i] = FlameAlpha * fade * Mathf.SmoothStep(0f, 1f, u / 0.08f);
                // (the concept's flames are broken strokes: a dash, a gap, the rest of it - most break once)
                if (!weave && r5 > 0.35f && Mathf.Abs(u - gapAt) < 0.03f) lineA[i] = 0f;
            }
            // a drop of ink flung on past its end (the scarf's drops: a round head, a thinning tail)
            bool drop = !weave && r3 > 0.5f;
            Vector3 end = line[FibreSamples - 1], before = line[FibreSamples - 3];
            Vector3 flow = end - before;
            flow.z = 0f;
            flow = flow.sqrMagnitude > 1e-10f ? flow.normalized : back;
            float flung = Mathf.Lerp(0.02f, 0.06f, r5) + 0.05f * life;
            dropAt = end + flow * flung;
            dropFlow = flow;
            dropSize = drop ? width * Mathf.Lerp(0.8f, 1.3f, r1) : 0f;
            dropAlpha = drop ? fade * Mathf.SmoothStep(0f, 1f, (life - 0.2f) / 0.15f) : 0f;
        }

        /// <summary>Lays stroke <paramref name="k"/> along <see cref="line"/> with the widths and opacities of
        /// <see cref="lineW"/> and <see cref="lineA"/> - never thinner than a pixel, fainter instead (as the scarf's).</summary>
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
                float hw = lineW[j] * 0.5f, a = i >= samples ? 0f : lineA[j] * shown, cs = 1f;
                if (MinHalfWidth > 0f) VeilRenderer.VisibleHalf(ref cs, ref hw, ref a, MinHalfWidth);
                verts[v] = p + across * hw;
                verts[v + 1] = p - across * hw;
                colors[v] = colors[v + 1] = new Color(tint.r, tint.g, tint.b, a);
            }
        }

        /// <summary>Lays flame <paramref name="k"/>'s drop (from <see cref="Flame"/>) as the scarf lays its drops.</summary>
        void LayDrop(int k, float shown)
        {
            if (dropMesh == null) return;
            int v = k * 4;
            float a = dropAlpha * shown;
            if (a <= 0.001f || dropSize <= 0f)
            {
                dropVerts[v] = dropVerts[v + 1] = dropVerts[v + 2] = dropVerts[v + 3] = Vector3.zero;
                dropColors[v] = dropColors[v + 1] = dropColors[v + 2] = dropColors[v + 3] = Color.clear;
                return;
            }
            // (VeilDrops: a round head of radius r on a quad 2.2-3.2 r long, its tail trailing back along its flight)
            float length = dropSize * 2.6f, head = dropSize / length;
            Vector3 front = dropAt + dropFlow * (length * 0.5f), tail = dropAt - dropFlow * (length * 0.5f);
            Vector3 w = new Vector3(-dropFlow.y, dropFlow.x, 0f) * (head * length);
            dropVerts[v] = tail - w; dropVerts[v + 1] = tail + w; dropVerts[v + 2] = front - w; dropVerts[v + 3] = front + w;
            dropColors[v] = dropColors[v + 1] = dropColors[v + 2] = dropColors[v + 3] = new Color(1f, 1f, 1f, a);
            dropShapes[v] = dropShapes[v + 1] = dropShapes[v + 2] = dropShapes[v + 3] = new Vector2(head, 0f);
        }

        /// <summary>Whether <paramref name="form"/>'s flames stream from the grip out to its tip (the sword, the whip, the
        /// bow - the concept's) rather than back from its point to the hero (the spear).</summary>
        public static bool FlowsToTip(VeilForm form) => form == VeilForm.Sword || form == VeilForm.Whip || form == VeilForm.Bow;

        /// <summary>The share of the flames that burn on <paramref name="form"/>.</summary>
        public static float Burning(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Sword: return 0.65f;
                case VeilForm.Spear: return 0.7f;
                case VeilForm.Whip: return 0.7f;
                case VeilForm.Bow: return 0.8f;
                default: return 1f;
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
                case VeilForm.Sword: from = 0.04f; to = 0.75f; reach = 0.3f; length = 0.62f; upShare = 0.92f; width = 0.009f; return;
                case VeilForm.Spear: from = 0.22f; to = 0.86f; reach = 0.24f; length = 0.8f; upShare = 0.55f; width = 0.012f; return;
                case VeilForm.Whip: from = 0.1f; to = 0.98f; reach = 0.12f; length = 0.35f; upShare = 0.5f; width = 0.01f; return;
                case VeilForm.Bow: from = 0.03f; to = 0.28f; reach = 0.14f; length = 0.35f; upShare = 0.5f; width = 0.01f; return;   // (on the limb: laid on the string they flew off it as wedges)
                case VeilForm.Shield: from = 0f; to = 1f; reach = 0.24f; length = 0.6f; upShare = 0.5f; width = 0.01f; return;
                default: from = 0f; to = 1f; reach = 0.1f; length = 0.3f; upShare = 0.5f; width = 0.01f; return;
            }
        }

        /// <summary>How far (m) the bands of ink stand off the arm's bones, and their width.</summary>
        // (the user: fibres that lightly wind round the arm - not bands of ink)
        public const float WrapRadius = 0.07f, WrapWidth = 0.011f;

        /// <summary>
        /// One brush stroke laid along the weapon, over its body (the concept: the bow's limbs, the whip's band and the
        /// shield's rim are each a few strokes of crimson laid over one another, darker and lighter, a little off each
        /// other, crossing): it follows the weapon's line between two points, wanders across it and tapers at its ends.
        /// </summary>
        void Layer(int k, int j, VeilForm form, int count, float total, float time, float shown)
        {
            if (!LayerSpec(form, j, out float a, out float b, out float o0, out float o1, out float w, out float alpha, out float tint, out int limb))
            {
                Lay(k, WrapSamples, 0f, 0f, Color.white);
                return;
            }
            // (the bow: a limb's fraction from the grip (0) to its tip (1) along the weapon's line)
            float g = VeilFormLibrary.GripFraction(VeilForm.Bow);
            Vector2 s = VeilFormLibrary.BowStringRange;
            float upTip = Mathf.Clamp01((s.x - g) / Mathf.Max(1e-3f, 1f - g)), lowTip = Mathf.Clamp01((s.y - g) / Mathf.Max(1e-3f, 1f - g));
            float sd = 0.37f * j + 0.11f;
            for (int i = 0; i < WrapSamples; i++)
            {
                float u = (float)i / (WrapSamples - 1);
                float f = Mathf.Lerp(a, b, u);
                if (limb == 0) f *= upTip;
                else if (limb == 1) f = 1f - f * (1f - lowTip);
                float d = Mathf.Clamp01(f) * total;
                Vector3 at = At(d, count, out Vector3 dir);
                float half = HalfAt(d, count);
                Vector3 across = new Vector3(-dir.y, dir.x, 0f);
                // (it wanders across the weapon, slowly, as a brush laid by hand)
                float off = Mathf.Lerp(o0, o1, u) + 0.15f * Mathf.Sin(u * 5f + sd * 9f + time * 0.4f);
                Vector3 p = at + across * (half * off);
                line[i] = new Vector3(p.x, p.y, at.z - 0.01f - 0.002f * j);
                lineW[i] = 2f * half * w * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(u, 0.03f, 0.97f)), 0.5f);
                lineA[i] = alpha * Mathf.SmoothStep(0f, 1f, u / 0.08f) * Mathf.SmoothStep(0f, 1f, (1f - u) / 0.08f);
            }
            LayShaped(k, WrapSamples, shown, new Color(tint, tint, tint));
        }

        /// <summary>
        /// Brush stroke <paramref name="j"/> over <paramref name="form"/>: from <paramref name="a"/> to <paramref name="b"/>
        /// along it (its line's fraction; on the bow a <paramref name="limb"/>'s, 0 upper, 1 lower, from the grip to the
        /// tip), across it from <paramref name="o0"/> to <paramref name="o1"/> (in its half widths), its width (of the
        /// weapon's), how opaque and its tint (below 1 a deeper crimson, above a lighter).
        /// </summary>
        public static bool LayerSpec(VeilForm form, int j, out float a, out float b, out float o0, out float o1, out float w,
            out float alpha, out float tint, out int limb)
        {
            a = b = o0 = o1 = w = alpha = 0f; tint = 1f; limb = -1;
            switch (form)
            {
                case VeilForm.Bow:
                {
                    // three strokes a limb: a deep one down its back, a light one along its belly, a third crossing them
                    if (j >= 6) return false;
                    limb = j / 3;
                    switch (j % 3)
                    {
                        case 0: a = 0.08f; b = 1f; o0 = -0.35f; o1 = 0.25f; w = 0.5f; alpha = 0.8f; tint = 0.78f; return true;
                        case 1: a = 0.12f; b = 0.9f; o0 = 0.45f; o1 = -0.3f; w = 0.35f; alpha = 0.65f; tint = 1.18f; return true;
                        default: a = 0.3f; b = 1f; o0 = -0.6f; o1 = 0.55f; w = 0.25f; alpha = 0.75f; tint = 0.9f; return true;
                    }
                }
                case VeilForm.Whip:
                    // the concept's whip: a band of strokes, plaited loosely, darker and lighter
                    switch (j)
                    {
                        case 0: a = 0.02f; b = 0.85f; o0 = -0.4f; o1 = 0.35f; w = 0.45f; alpha = 0.75f; tint = 0.78f; return true;
                        case 1: a = 0.08f; b = 0.78f; o0 = 0.45f; o1 = -0.4f; w = 0.35f; alpha = 0.65f; tint = 1.12f; return true;
                        case 2: a = 0.2f; b = 0.85f; o0 = -0.6f; o1 = 0.6f; w = 0.25f; alpha = 0.7f; tint = 0.9f; return true;
                        case 3: a = 0.4f; b = 0.8f; o0 = 0.7f; o1 = -0.2f; w = 0.22f; alpha = 0.6f; tint = 1.1f; return true;
                        default: return false;
                    }
                case VeilForm.Shield:
                    // the rim: concentric strokes a little off each other, inside and outside the ring (from where the
                    // line has come round from the hand onto the ring - before it they crossed him)
                    switch (j)
                    {
                        case 0: a = 0.2f; b = 0.8f; o0 = -1.3f; o1 = -1.1f; w = 0.28f; alpha = 0.8f; tint = 0.8f; return true;
                        case 1: a = 0.3f; b = 0.98f; o0 = 1.25f; o1 = 1.4f; w = 0.22f; alpha = 0.75f; tint = 0.9f; return true;
                        case 2: a = 0.55f; b = 1f; o0 = -1.6f; o1 = -1.5f; w = 0.16f; alpha = 0.6f; tint = 1.1f; return true;
                        case 3: a = 0.18f; b = 0.5f; o0 = 1.6f; o1 = 1.5f; w = 0.15f; alpha = 0.6f; tint = 0.85f; return true;
                        default: return false;
                    }
                default: return false;
            }
        }

        /// <summary>Turns, length (m) and width (m) of the bow's hooked tips: each limb runs on past the string and winds
        /// up as the scarf's ends do (the concept, panel 6).</summary>
        public const float HookTurns2 = 1.05f, HookLength = 0.34f, HookWidth = 0.055f;

        /// <summary>The bow's limb tip <paramref name="h"/> (0 upper, 1 lower) hooked: the limb runs on past where the string
        /// is tied and winds up, away from the bow, into the scarf's whorl (VeilRenderer.BuildCurl).</summary>
        void Hook(int k, int h, VeilForm form, int count, float total, float facing, float time, float shown)
        {
            if (form != VeilForm.Bow) { Lay(k, WrapSamples, 0f, 0f, Color.white); return; }
            float g = VeilFormLibrary.GripFraction(VeilForm.Bow);
            Vector2 s = VeilFormLibrary.BowStringRange;
            float tipF = Mathf.Clamp01(((h == 0 ? s.x : s.y) - g) / Mathf.Max(1e-3f, 1f - g));
            float dTip = tipF * total;
            // the limb's way out at its tip (towards the tip from a little down the limb)
            const float back = 0.1f;
            Vector3 tip = At(dTip, count, out _);
            Vector3 before = At(h == 0 ? Mathf.Max(0f, dTip - back) : Mathf.Min(total, dTip + back), count, out _);
            Vector3 grip = path[0];
            Vector3 dir = tip - before; dir.z = 0f;
            dir = dir.sqrMagnitude > 1e-10f ? dir.normalized : Vector3.left;
            // it winds away from the bow: to the side the grip is not on
            Vector3 toGrip = grip - tip;
            float cross = dir.x * toGrip.y - dir.y * toGrip.x;
            float sign = cross >= 0f ? -1f : 1f;
            // the stroke: from a little down the limb, through the tip, on into the whorl
            int lead = 10, curlN = WrapSamples - 1 - lead;
            for (int i = 0; i <= lead; i++) line[i] = Vector3.Lerp(before, tip, (float)i / lead);
            float sway = 0.06f * Mathf.Sin(time * 1.1f + h * 2f);
            var whorl = hookCurl;
            VeilRenderer.BuildCurl(tip, Mathf.Atan2(dir.y, dir.x) + sway, sign, HookLength, HookTurns2, curlN, whorl);
            for (int c = 1; c <= curlN; c++) line[lead + c] = whorl[c];
            for (int i = 0; i < WrapSamples; i++)
            {
                line[i].z = tip.z - 0.012f;
                float u = (float)i / (WrapSamples - 1);
                // (as broad as the limb's tip where it leaves it, thinning through its whorl to a fine end)
                lineW[i] = HookWidth * Mathf.Lerp(1f, 0.15f, Mathf.Pow(u, 0.8f));
                lineA[i] = 0.92f * Mathf.SmoothStep(0f, 1f, u / 0.1f) * Mathf.SmoothStep(0f, 1f, (1f - u) / 0.06f);
            }
            LayShaped(k, WrapSamples, shown, new Color(0.9f, 0.9f, 0.9f));
        }

        float HalfAt(float d, int count)
        {
            int i = 1;
            while (i < count - 1 && pathAt[i] < d) i++;
            float span = Mathf.Max(1e-5f, pathAt[i] - pathAt[i - 1]);
            return Mathf.Lerp(pathHalf[i - 1], pathHalf[i], Mathf.Clamp01((d - pathAt[i - 1]) / span));
        }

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
