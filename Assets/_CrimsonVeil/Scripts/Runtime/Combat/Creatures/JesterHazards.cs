using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// (v0.242.0; shared since v0.243.0) A low mesh built of a few solids - turned on a lathe, balls, cones, flat diamonds
    /// and prisms - two submeshes: 0 the dark (ink, steel, wood), 1 the crimson; a third, 2, where a hazard has a second
    /// dark (the iron over a guillotine's steel). The bosses' wave hazards are made of it.
    /// </summary>
    public sealed class HazardMesh
    {
        readonly List<Vector3> verts = new List<Vector3>();
        // (0 dark, 1 crimson, 2 a second dark - earth, leaves; v0.247.0: 3 a second crimson - what is crimson only in ink)
        readonly List<int>[] subs = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };

        /// <summary>A solid turned about its own up (<paramref name="profile"/>: radius, height - bottom to top),
        /// at <paramref name="at"/> turned by <paramref name="rot"/>; flattened by <paramref name="sx"/>/<paramref name="sz"/>,
        /// lumpy by <paramref name="lumps"/>.</summary>
        public void Lathe(int sub, Vector3 at, Quaternion rot, Vector2[] profile, int seg = 10, float sx = 1f, float sz = 1f, float lumps = 0f, float seed = 0f)
        {
            int first = verts.Count;
            for (int i = 0; i < profile.Length; i++)
                for (int k = 0; k < seg; k++)
                {
                    float a = k * Mathf.PI * 2f / seg + (seg == 4 ? 0f : 0.3f);
                    float r = profile[i].x * (1f + lumps * Mathf.Sin(a * 3f + i * 1.7f + seed) * Mathf.Sin(i * 2.3f + seed * 0.7f + 0.5f));
                    verts.Add(at + rot * new Vector3(Mathf.Cos(a) * r * sx, profile[i].y, Mathf.Sin(a) * r * sz));
                }
            var t = subs[sub];
            for (int i = 0; i < profile.Length - 1; i++)
                for (int k = 0; k < seg; k++)
                {
                    int a = first + i * seg + k, b = first + i * seg + (k + 1) % seg, c = a + seg, d = b + seg;
                    t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d);
                }
        }

        public void Ball(int sub, Vector3 at, float r, int seg = 8, float sx = 1f, float sz = 1f)
        {
            var p = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float phi = Mathf.Lerp(-90f, 90f, i / 5f) * Mathf.Deg2Rad;
                p[i] = new Vector2(Mathf.Max(0.002f, Mathf.Cos(phi) * r), Mathf.Sin(phi) * r);
            }
            Lathe(sub, at, Quaternion.identity, p, seg, sx, sz);
        }

        /// <summary>A cone from <paramref name="at"/> along <paramref name="dir"/>, <paramref name="r"/> wide at its foot.</summary>
        public void Cone(int sub, Vector3 at, Vector3 dir, float r, float length, int seg = 7)
            => Lathe(sub, at, Quaternion.FromToRotation(Vector3.up, dir.normalized),
                     new[] { new Vector2(r, 0f), new Vector2(r * 0.7f, length * 0.45f), new Vector2(0.002f, length) }, seg);

        /// <summary>A flat crimson diamond facing the camera (-z) at <paramref name="at"/>.</summary>
        public void Diamond(int sub, Vector3 at, float half)
            => Lathe(sub, at, Quaternion.Euler(-90f, 0f, 0f), new[] { new Vector2(0.001f, 0f), new Vector2(half, 0.004f), new Vector2(0.001f, 0.008f) }, 4);

        /// <summary>(v0.243.0) A flat slab: the convex <paramref name="outline"/> (x, y; counter-clockwise) at
        /// <paramref name="at"/>, <paramref name="depth"/> thick along z - every face its own (sharp edges, as steel).</summary>
        public void Prism(int sub, Vector3 at, Vector2[] outline, float depth)
        {
            var t = subs[sub];
            int n = outline.Length;
            float f = -depth * 0.5f, b = depth * 0.5f;
            // the face to the camera (-z) and the back
            for (int side = 0; side < 2; side++)
            {
                int first = verts.Count;
                for (int i = 0; i < n; i++) verts.Add(at + new Vector3(outline[i].x, outline[i].y, side == 0 ? f : b));
                for (int i = 1; i < n - 1; i++)
                {
                    if (side == 0) { t.Add(first); t.Add(first + i + 1); t.Add(first + i); }
                    else { t.Add(first); t.Add(first + i); t.Add(first + i + 1); }
                }
            }
            // its edges round about
            for (int i = 0; i < n; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % n];
                int a = verts.Count;
                verts.Add(at + new Vector3(p.x, p.y, f)); verts.Add(at + new Vector3(q.x, q.y, f));
                verts.Add(at + new Vector3(q.x, q.y, b)); verts.Add(at + new Vector3(p.x, p.y, b));
                t.Add(a); t.Add(a + 1); t.Add(a + 3); t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
            }
        }

        /// <summary>(v0.245.0) A tube along <paramref name="path"/>, <paramref name="radius"/> wide at each of its points
        /// (the last as fine as a point), its segments from <paramref name="crimsonFrom"/> on crimson; lumpy by
        /// <paramref name="lumps"/> - a bent root, a bough. Its rings carried along the path, so it does not twist where it
        /// bends.</summary>
        public void Tube(Vector3[] path, float[] radius, int seg = 7, int crimsonFrom = int.MaxValue, float lumps = 0f, float seed = 0f)
        {
            int first = verts.Count, n = path.Length;
            Vector3 side = Vector3.forward;
            for (int i = 0; i < n; i++)
            {
                Vector3 t = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 u = Vector3.Cross(t, side);
                if (u.sqrMagnitude < 1e-6f) u = Vector3.Cross(t, Vector3.up);
                u.Normalize();
                side = Vector3.Cross(u, t).normalized;
                for (int k = 0; k < seg; k++)
                {
                    float a = k * Mathf.PI * 2f / seg;
                    float r = radius[i] * (1f + lumps * Mathf.Sin(a * 3f + i * 1.7f + seed) * Mathf.Sin(i * 2.3f + seed * 0.7f + 0.5f));
                    verts.Add(path[i] + (u * Mathf.Cos(a) + side * Mathf.Sin(a)) * r);
                }
            }
            for (int i = 0; i < n - 1; i++)
            {
                var tri = subs[i >= crimsonFrom ? 1 : 0];
                for (int k = 0; k < seg; k++)
                {
                    int a = first + i * seg + k, b = first + i * seg + (k + 1) % seg, c = a + seg, d = b + seg;
                    tri.Add(a); tri.Add(c); tri.Add(b); tri.Add(b); tri.Add(c); tri.Add(d);
                }
            }
        }

        /// <summary>(v0.247.0) A crumpled leaf: flat faces from its <paramref name="middle"/> out to an
        /// <paramref name="inner"/> ring and on to its <paramref name="rim"/> (as many points each, every point where it is
        /// given: folded, not flat; each face its own, so the folds show). The <paramref name="patch"/> outer faces from
        /// <paramref name="patchFrom"/> on are of <paramref name="patchSub"/> - the Ent's leaves, dark, crimson in a fold
        /// at their edge.</summary>
        public void Crumpled(int sub, int patchSub, Vector3 middle, Vector3[] inner, Vector3[] rim, int patchFrom, int patch)
        {
            int n = rim.Length;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Tri(subs[sub], middle, inner[i], inner[j]);
                var t = subs[((i - patchFrom) % n + n) % n < patch ? patchSub : sub];
                Tri(t, inner[i], rim[i], rim[j]);
                Tri(t, inner[i], rim[j], inner[j]);
            }
        }

        void Tri(List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            int at = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            t.Add(at); t.Add(at + 1); t.Add(at + 2);
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.subMeshCount = subs[3].Count > 0 ? 4 : subs[2].Count > 0 ? 3 : 2;
            for (int i = 0; i < m.subMeshCount; i++) m.SetTriangles(subs[i], i);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>
    /// (v0.242.0) The shapes of the Jester's waves, made once and shared: low solids turned on a lathe, a few to a mesh,
    /// ink on the first submesh and crimson on the second - a harlequin's colours.
    /// </summary>
    public static class JesterShapes
    {
        /// <summary>How tall the jack's head is, from the bottom of its ruff to its cap's bells.</summary>
        public const float JackHead = 0.56f;
        /// <summary>How tall a sandbag is, from its bottom to the top of its gathered neck.</summary>
        public const float Sack = 0.84f;
        /// <summary>A marionette's shoulders and hips over its feet, its arms' and legs' length.</summary>
        public const float Shoulder = 0.52f, ShoulderX = 0.115f, Hip = 0.3f, HipX = 0.05f, ArmLength = 0.22f, LegLength = 0.3f, HeadTop = 0.7f;

        static Mesh jackHead, sack, puppet, armMesh, legInk, legCrimson;

        /// <summary>A fool's cap of <paramref name="points"/> crimson points, each tipped with an ink bell, over a head of
        /// radius <paramref name="r"/> at <paramref name="head"/>.</summary>
        static void Cap(HazardMesh b, Vector3 head, float r, int points)
        {
            b.Lathe(1, head + Vector3.up * r * 0.45f, Quaternion.identity,
                    new[] { new Vector2(r * 1.04f, 0f), new Vector2(r * 1.08f, r * 0.12f), new Vector2(r * 0.9f, r * 0.3f), new Vector2(r * 0.5f, r * 0.62f) }, 10);
            for (int i = 0; i < points; i++)
            {
                float a = points == 1 ? 0f : Mathf.Lerp(-48f, 48f, i / (points - 1f));
                var dir = Quaternion.Euler(0f, 0f, -a) * Vector3.up;
                Vector3 foot = head + Vector3.up * r * 0.75f + dir * r * 0.2f;
                float len = r * (points == 3 && i == 1 ? 1.5f : 1.9f);
                // (drooping: two cones, the second bent down outwards)
                b.Cone(1, foot, dir, r * 0.32f, len * 0.6f);
                var droop = Quaternion.Euler(0f, 0f, -Mathf.Sign(a + 0.001f) * (points == 3 && i == 1 ? 0f : 55f)) * dir;
                Vector3 bend = foot + dir * len * 0.55f;
                b.Cone(1, bend, droop, r * 0.2f, len * 0.55f);
                b.Ball(0, bend + droop * len * 0.55f, r * 0.13f, 6);
            }
        }

        /// <summary>The jack's head: a ruff, a white-eyed grinning ink face and a fool's cap - its origin under the ruff.</summary>
        public static Mesh JackHeadMesh()
        {
            if (jackHead != null) return jackHead;
            var b = new HazardMesh();
            const float r = 0.15f;
            // the ruff: a pleated crimson collar
            b.Lathe(1, Vector3.zero, Quaternion.identity, new[] { new Vector2(0.05f, 0f), new Vector2(0.21f, 0.04f), new Vector2(0.2f, 0.07f), new Vector2(0.06f, 0.1f) }, 14, 1f, 0.8f, 0.18f, 1f);
            var head = new Vector3(0f, 0.1f + r * 0.95f, 0f);
            b.Ball(0, head, r, 10, 1f, 0.92f);
            // its eyes and its grinning mouth, crimson on the face turned to the camera
            for (int s = -1; s <= 1; s += 2) b.Ball(1, head + new Vector3(s * 0.055f, 0.035f, -r * 0.86f), 0.028f, 6);
            for (int i = -2; i <= 2; i++) b.Ball(1, head + new Vector3(i * 0.028f, -0.055f + 0.009f * i * i, -r * 0.88f + 0.004f * i * i), 0.017f, 5);
            Cap(b, head, r, 2);
            jackHead = b.Build("JackHead");
            return jackHead;
        }

        /// <summary>A sandbag: a lumpy sack tied at its neck with crimson cord, a crimson diamond stamped on it - its origin
        /// at its bottom.</summary>
        public static Mesh SackMesh()
        {
            if (sack != null) return sack;
            var b = new HazardMesh();
            b.Lathe(0, Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.002f, 0f), new Vector2(0.25f, 0.03f), new Vector2(0.37f, 0.15f), new Vector2(0.39f, 0.32f),
                new Vector2(0.34f, 0.5f), new Vector2(0.21f, 0.62f), new Vector2(0.085f, 0.67f),
            }, 12, 1f, 0.82f, 0.07f, 2f);
            b.Lathe(1, Vector3.zero, Quaternion.identity, new[] { new Vector2(0.08f, 0.655f), new Vector2(0.1f, 0.685f), new Vector2(0.08f, 0.715f) }, 10);
            b.Lathe(0, Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.07f, 0.7f), new Vector2(0.12f, 0.76f), new Vector2(0.15f, 0.81f), new Vector2(0.06f, Sack), new Vector2(0.002f, Sack - 0.01f),
            }, 9, 1f, 0.8f, 0.2f, 5f);
            b.Diamond(1, new Vector3(0f, 0.33f, -0.33f), 0.11f);
            sack = b.Build("Sandbag");
            return sack;
        }

        /// <summary>A marionette's body without its arms and legs: a ruffed ink tunic with a crimson diamond, its head in
        /// a three-pointed fool's cap - its origin under its feet.</summary>
        public static Mesh PuppetMesh()
        {
            if (puppet != null) return puppet;
            var b = new HazardMesh();
            b.Lathe(0, Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.06f, Hip - 0.02f), new Vector2(0.1f, Hip + 0.03f), new Vector2(0.105f, Hip + 0.12f), new Vector2(0.1f, Shoulder - 0.03f), new Vector2(0.05f, Shoulder + 0.02f),
            }, 10, 1f, 0.7f);
            b.Lathe(1, Vector3.zero, Quaternion.identity, new[] { new Vector2(0.03f, Shoulder - 0.005f), new Vector2(0.13f, Shoulder + 0.015f), new Vector2(0.125f, Shoulder + 0.035f), new Vector2(0.03f, Shoulder + 0.05f) }, 14, 1f, 0.75f, 0.2f, 3f);
            b.Diamond(1, new Vector3(0f, Hip + 0.13f, -0.075f), 0.05f);
            var head = new Vector3(0f, Shoulder + 0.05f + 0.075f, 0f);
            b.Ball(0, head, 0.075f, 9);
            for (int s = -1; s <= 1; s += 2) b.Ball(1, head + new Vector3(s * 0.027f, 0.012f, -0.066f), 0.013f, 5);
            Cap(b, head, 0.075f, 3);
            puppet = b.Build("Marionette");
            return puppet;
        }

        /// <summary>A marionette's arm hanging from its shoulder (origin), a ball of a hand at its end.</summary>
        public static Mesh ArmMesh()
        {
            if (armMesh != null) return armMesh;
            var b = new HazardMesh();
            b.Lathe(0, Vector3.zero, Quaternion.identity, new[] { new Vector2(0.018f, -ArmLength), new Vector2(0.022f, -ArmLength * 0.5f), new Vector2(0.026f, 0f) }, 7);
            b.Ball(1, new Vector3(0f, -ArmLength - 0.02f, 0f), 0.028f, 6);
            armMesh = b.Build("MarionetteArm");
            return armMesh;
        }

        /// <summary>A marionette's leg hanging from its hip (origin), in ink or crimson (a harlequin's hose), a pointed
        /// shoe at its end.</summary>
        public static Mesh LegMesh(bool crimson)
        {
            if (crimson ? legCrimson != null : legInk != null) return crimson ? legCrimson : legInk;
            var b = new HazardMesh();
            int sub = crimson ? 1 : 0;
            b.Lathe(sub, Vector3.zero, Quaternion.identity, new[] { new Vector2(0.02f, -LegLength), new Vector2(0.026f, -LegLength * 0.45f), new Vector2(0.033f, 0f) }, 7);
            b.Cone(1 - sub, new Vector3(-0.02f, -LegLength - 0.01f, 0f), new Vector3(1f, 0.25f, 0f), 0.025f, 0.09f, 6);
            var m = b.Build(crimson ? "MarionetteLegCrimson" : "MarionetteLeg");
            if (crimson) legCrimson = m; else legInk = m;
            return m;
        }

        /// <summary>A plain shape without its collider.</summary>
        public static Transform Part(PrimitiveType type, Transform parent, Vector3 at, Vector3 size, Material m)
        {
            var p = GameObject.CreatePrimitive(type);
            // (at once, not at the frame's end: the next trapdoor of the row looks for the floor in the same frame and
            // would stand on this one's box, left at the world's middle - a board hanging in the air)
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = at;
            p.transform.localScale = size;
            var r = p.GetComponent<Renderer>();
            if (m != null) r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p.transform;
        }

        /// <summary>A mesh of these shapes under <paramref name="parent"/>, painted ink and crimson.</summary>
        public static Transform Shape(string name, Transform parent, Mesh mesh, Material ink, Material crimson, Material third = null, Material fourth = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mesh.subMeshCount > 3 ? new[] { ink, crimson, third ?? ink, fourth ?? crimson }
                : mesh.subMeshCount > 2 ? new[] { ink, crimson, third ?? ink } : new[] { ink, crimson };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        public static LineRenderer Line(GameObject on, Material m, int points, float width, bool world)
        {
            var lr = on.AddComponent<LineRenderer>();
            lr.positionCount = points;
            lr.useWorldSpace = world;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (m != null) lr.sharedMaterial = m;
            return lr;
        }

        /// <summary>A soft shadow on the floor under something about to come down (the bursts' soft dot drawn out long).</summary>
        public static LineRenderer FloorShadow(Transform parent, float x, float floorY, float z, float half, Material fallback)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(parent, false);
            var lr = Line(go, CombatFx.BurstMaterial != null ? CombatFx.BurstMaterial : fallback, 2, 0f, true);
            if (CombatFx.BurstMaterial != null) lr.startColor = lr.endColor = new Color(0f, 0f, 0f, 0.8f);
            lr.SetPosition(0, new Vector3(x - half - 0.15f, floorY + 0.02f, z - 0.3f));
            lr.SetPosition(1, new Vector3(x + half + 0.15f, floorY + 0.02f, z - 0.3f));
            lr.enabled = false;
            return lr;
        }

        /// <summary>Strikes the hero, if he is there and alive.</summary>
        public static void Strike(float amount, DamageKind kind, Vector2 knockback, Vector3 point, GameObject source)
        {
            var tg = CombatTarget.Find();
            if (!tg.IsValid || !tg.IsAlive) return;
            tg.Damageable.ReceiveHit(new DamageInfo { amount = amount, knockback = knockback, point = point, kind = kind, source = source });
        }

        /// <summary>Which way from <paramref name="x"/> the hero is (+1 or -1).</summary>
        public static float HeroSide(float x)
        {
            var tg = CombatTarget.Find();
            return tg.IsValid ? Mathf.Sign(tg.Position.x - x + 0.01f) : 1f;
        }

        /// <summary>The colour of trickling sand.</summary>
        public static readonly Color Sand = new Color(0.72f, 0.68f, 0.6f, 0.9f);
    }

    /// <summary>
    /// (v0.242.0, the user: "ty mechaniky musí vynucovat pohyb po aréně" - the Backlog: "z propadel v jevišti vyskakují
    /// krabičky s pérem a nožem (střídání)") A trapdoor in the Jester's stage, one cell of his trapdoor wave
    /// (<see cref="ArenaWaves.Alternate"/>): its seams glow crimson and it rattles, jingling, for
    /// <see cref="ArenaWaves.Warning"/> s; then it flies open and a jack shoots up out of it on its spring - a grinning
    /// head in a fool's cap with a knife - to the hero's chest, wobbles a moment and sinks back. Step to the trapdoor that
    /// just sprang (the other set's turn is next), or jump it.
    /// </summary>
    public sealed class TrapdoorJack : MonoBehaviour
    {
        public const float Rise = 0.08f, Stand = 0.3f, Sink = 0.3f, HalfWidth = 0.55f, Height = 1.5f, Damage = 0.5f, Door = 1.0f, DoorDeep = 0.7f;
        /// <summary>(v0.247.0) How long it is in the way once sprung.</summary>
        public const float Lasts = Rise + Stand + Sink;
        const int CoilPoints = 126;   // (18 to a coil: round, not a zigzag)
        const float Coils = 7f, CoilRadius = 0.1f;
        static readonly List<TrapdoorJack> all = new List<TrapdoorJack>();
        public static IReadOnlyList<TrapdoorJack> All => all;

        public float X => x;
        /// <summary>(v0.247.0) When it strikes, s after it was called.</summary>
        public float StrikesAt => delay + ArenaWaves.Warning;
        public bool Sprung { get; private set; }
        public bool Struck { get; private set; }
        /// <summary>The top of the jack over the floor now.</summary>
        public float Top { get; private set; }

        float x, floorY, z, age, delay, hinge;
        int jingles;
        GameObject thrower;
        LineRenderer outline, coil;
        Transform door, jack;

        public static TrapdoorJack Open(float atX, float floorY, float delay, GameObject thrower, Material ink, Material crimson, Transform knife)
        {
            var go = new GameObject("TrapdoorJack");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            go.transform.position = new Vector3(atX, floorY, z);
            var t = go.AddComponent<TrapdoorJack>();
            t.x = atX; t.floorY = floorY; t.z = z; t.delay = delay; t.thrower = thrower;
            var dark = HazardPaint.Ink(crimson) ?? ink;
            var blood = HazardPaint.Blood(crimson) ?? crimson;
            // the board, flush with the floor, hinged on its own side
            t.hinge = Mathf.Repeat(atX * 0.731f + 0.2f, 1f) < 0.5f ? -1f : 1f;
            var pivot = new GameObject("Hinge").transform;
            pivot.SetParent(go.transform, false);
            pivot.localPosition = new Vector3(t.hinge * Door * 0.5f, 0f, 0f);
            JesterShapes.Part(PrimitiveType.Cube, pivot, new Vector3(-t.hinge * Door * 0.5f, -0.012f, 0f), new Vector3(Door, 0.035f, DoorDeep), dark);
            t.door = pivot;
            // its seams
            // (a closed loop with rounded corners: an open line's two ends met in a notch at one corner)
            t.outline = JesterShapes.Line(go, blood, 4, 0f, false);
            t.outline.loop = true;
            float hx = Door * 0.5f + 0.02f, hz = DoorDeep * 0.5f + 0.02f;
            t.outline.SetPositions(new[] { new Vector3(-hx, 0.012f, -hz), new Vector3(hx, 0.012f, -hz), new Vector3(hx, 0.012f, hz), new Vector3(-hx, 0.012f, hz) });
            t.outline.enabled = false;
            // the jack: its head on its spring, a knife in its fist
            t.jack = new GameObject("Jack").transform;
            t.jack.SetParent(go.transform, false);
            JesterShapes.Shape("Head", t.jack, JesterShapes.JackHeadMesh(), dark, blood);
            float side = -t.hinge;   // (the knife on the side away from the door)
            Transform k;
            if (knife != null)
            {
                k = Instantiate(knife.gameObject, t.jack).transform;
                k.gameObject.SetActive(true);
                k.localScale = knife.lossyScale;
                var mf = k.GetComponent<MeshFilter>();
                Vector3 axis = Vector3.up;
                if (mf != null && mf.sharedMesh != null)
                {
                    var e = mf.sharedMesh.bounds.extents;
                    int a = e.x >= e.y && e.x >= e.z ? 0 : (e.y >= e.z ? 1 : 2);
                    axis = Vector3.zero; axis[a] = mf.sharedMesh.bounds.center[a] < 0f ? -1f : 1f;
                }
                k.localRotation = Quaternion.FromToRotation(axis, new Vector3(side * 0.55f, 1f, 0f).normalized);
            }
            else
            {
                k = JesterShapes.Part(PrimitiveType.Cube, t.jack, Vector3.zero, new Vector3(0.04f, 0.3f, 0.015f), dark);
                k.localRotation = Quaternion.Euler(0f, 0f, -side * 28f);
            }
            k.name = "Knife";
            k.localPosition = new Vector3(side * 0.2f, 0.16f, -0.02f);
            t.jack.gameObject.SetActive(false);
            var spring = new GameObject("Spring");
            spring.transform.SetParent(go.transform, false);
            t.coil = JesterShapes.Line(spring, blood, CoilPoints, 0.032f, false);
            t.coil.enabled = false;
            return t;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Its Jester fell: his stage falls still, striking no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null && all[i].thrower == thrower) Destroy(all[i].gameObject);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            float t = age - delay;
            if (t < 0f) return;
            if (t < ArenaWaves.Warning)
            {
                // its seams glow ever brighter; the board rattles, lifted from below; the bells inside jingle
                float w = t / ArenaWaves.Warning;
                outline.enabled = true;
                outline.widthMultiplier = 0.02f + 0.05f * w;
                door.localRotation = Quaternion.Euler(0f, 0f, -hinge * Mathf.Abs(Mathf.Sin(t * 38f)) * 6f * w);
                if (jingles < 2 && t > 0.15f + jingles * 0.3f) { jingles++; GameSound.Play(Cue.Bells, 0.3f); }
                return;
            }
            float u = t - ArenaWaves.Warning;
            if (!Sprung)
            {
                Sprung = true;
                jack.gameObject.SetActive(true);
                coil.enabled = true;
                GameSound.Play(Cue.JackInBox, 0.5f);
                CombatFx.Burst(new Vector3(x, floorY + 0.15f, z), Vector2.up, CombatFx.Crimson, 10, 6f);
                CombatFx.Burst(new Vector3(x, floorY + 0.1f, z), Vector2.up, CombatFx.Ink, 8, 3f);
            }
            bool up = u < Rise + Stand;
            float h = u < Rise ? u / Rise : up ? 1f : 1f - (u - Rise - Stand) / Sink;
            h = Mathf.Clamp01(h);
            // the spring overshoots and wobbles as it stands
            float wob = up ? 0.05f * Mathf.Sin(u * 36f) * Mathf.Exp(-5f * Mathf.Max(0f, u - Rise)) : 0f;
            Top = Mathf.Lerp(-0.2f, Height, h) + wob;
            float headAt = Top - JesterShapes.JackHead;
            jack.localPosition = new Vector3(0f, headAt, 0f);
            jack.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * 22f) * 9f * h);
            float open = up ? 112f * Mathf.Clamp01(u / (Rise * 0.6f)) : 112f * Mathf.Clamp01(h / 0.25f);
            door.localRotation = Quaternion.Euler(0f, 0f, -hinge * open);
            jack.gameObject.SetActive(Top > 0.02f);
            coil.enabled = Top > 0.02f;
            if (coil.enabled)
                for (int i = 0; i < CoilPoints; i++)
                {
                    float s = i / (CoilPoints - 1f), a = s * Coils * Mathf.PI * 2f + u * 3f;
                    coil.SetPosition(i, new Vector3(Mathf.Cos(a) * CoilRadius + Mathf.Sin(u * 22f) * 0.09f * h * s, Mathf.Lerp(-0.25f, headAt + 0.02f, s), Mathf.Sin(a) * CoilRadius * 0.8f));
                }
            outline.widthMultiplier = 0.07f * (up ? 1f : h);
            if (!Struck && h > 0.4f && up)
            {
                HitZones.Rect(new Vector3(x - HalfWidth, floorY - 0.3f, 0f), new Vector3(x + HalfWidth, floorY + Top, 0f), HitZones.Foe);
                if (ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, floorY - 0.3f, floorY + Top))
                {
                    Struck = true;
                    JesterShapes.Strike(Damage, DamageKind.Pierce, new Vector2(JesterShapes.HeroSide(x) * 3f, 8f), new Vector3(x, floorY + Top - 0.3f, z), thrower);
                }
            }
            if (u > Rise + Stand + Sink + 0.1f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// (v0.242.0, the Backlog: "ze stropu sjíždějí pytle s pískem") A sandbag let fall from the flies over the Jester's
    /// stage, one cell of his row of sandbags (<see cref="ArenaWaves.Comb"/>, a gap away from the hero): it shows at the
    /// ceiling swinging on its rope, sand trickling from it, its shadow darkening below, for <see cref="Warning"/> s; then
    /// it drops to the floor - no crouching under it - lies there a moment and is hauled up again. Run to the gap.
    /// </summary>
    public sealed class Sandbag : MonoBehaviour
    {
        public const float Warning = ArenaWaves.CombWarning, DropSpeed = 22f, Lie = 0.45f, HoistSpeed = 9f, HalfWidth = 0.42f, Damage = 0.75f;
        /// <summary>(v0.247.0) How long it is in the way once let go: its fall, its lying, hauled out of a man's way.</summary>
        public const float Lasts = 0.4f + Lie + 0.3f;
        static readonly List<Sandbag> all = new List<Sandbag>();
        public static IReadOnlyList<Sandbag> All => all;

        public enum Stage { Waiting, Warning, Falling, Lying, Hoisting }
        public Stage Now { get; private set; }
        public float X => x;
        /// <summary>(v0.247.0) When it strikes, s after it was called.</summary>
        public float StrikesAt => delay + Warning;
        /// <summary>Its bottom.</summary>
        public float Bottom => bottomY;
        public bool Struck { get; private set; }

        float x, z, ceiling, floorY, bottomY, age, delay, stageTime, wide = 1f;
        GameObject thrower;
        LineRenderer rope, shadow;
        Transform bag;

        public static Sandbag Drop(float atX, float ceilingY, float floorY, float delay, GameObject thrower, Material ink, Material crimson)
        {
            var go = new GameObject("Sandbag");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            var s = go.AddComponent<Sandbag>();
            s.x = atX; s.z = z; s.ceiling = ceilingY; s.floorY = floorY; s.delay = delay; s.thrower = thrower;
            s.bottomY = ceilingY - JesterShapes.Sack;
            // (its object at the top of the bag, on the rope: it swings from there)
            go.transform.position = new Vector3(atX, ceilingY, z);
            s.bag = JesterShapes.Shape("Bag", go.transform, JesterShapes.SackMesh(), HazardPaint.Ink(crimson) ?? ink, HazardPaint.Blood(crimson) ?? crimson);
            s.bag.localPosition = new Vector3(0f, -JesterShapes.Sack, 0f);
            // (no two alike in the row: each turned its own way and a little fuller or slimmer)
            s.wide = Mathf.Lerp(0.9f, 1.1f, Mathf.Repeat(atX * 0.4142f + 0.3f, 1f));
            s.bag.localScale = new Vector3(s.wide, 1f, s.wide);
            s.bag.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-35f, 35f, Mathf.Repeat(atX * 0.618034f + 0.1f, 1f)), 0f);
            s.rope = JesterShapes.Line(go, ink, 2, 0.035f, true);
            s.shadow = JesterShapes.FloorShadow(go.transform, atX, floorY, z, HalfWidth, ink);
            s.bag.gameObject.SetActive(false);
            s.rope.enabled = false;
            return s;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Go(Stage st) { Now = st; stageTime = 0f; }

        /// <summary>Its Jester fell: what has not yet fallen never does, what lies is hauled away, striking no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var s = all[i];
                if (s == null || s.thrower != thrower) continue;
                if (s.Now == Stage.Waiting || s.Now == Stage.Warning || s.Now == Stage.Falling) { Destroy(s.gameObject); continue; }
                s.Go(Stage.Hoisting);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt; stageTime += dt;
            switch (Now)
            {
                case Stage.Waiting:
                    if (age < delay) return;
                    Go(Stage.Warning);
                    bag.gameObject.SetActive(true);
                    rope.enabled = shadow.enabled = true;
                    CombatFx.Telegraph(new Vector3(x, floorY + 0.3f, z));
                    GameSound.Play(Cue.RopeCreak, 0.5f);
                    break;
                case Stage.Warning:
                {
                    // swinging at the flies on its rope, sand trickling from it, its shadow darkening on the floor
                    float w = stageTime / Warning;
                    shadow.widthMultiplier = 0.08f + 0.22f * w;
                    if (Random.value < dt * 8f) CombatFx.Burst(new Vector3(x + (Random.value - 0.5f) * 0.2f, bottomY + 0.05f, z), Vector2.down, JesterShapes.Sand, 2, 1.2f);
                    transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(stageTime * 9f + x) * 5f * w);
                    if (stageTime >= Warning) { Go(Stage.Falling); transform.rotation = Quaternion.identity; }
                    break;
                }
                case Stage.Falling:
                {
                    float was = bottomY;
                    bottomY = Mathf.Max(floorY, bottomY - DropSpeed * dt);
                    // whoever is under it as it comes down is struck, crouched or not: it comes down to the floor
                    if (!Struck && ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, bottomY, was + JesterShapes.Sack))
                    {
                        Struck = true;
                        JesterShapes.Strike(Damage, DamageKind.Crush, new Vector2(JesterShapes.HeroSide(x) * 4f, 3f), new Vector3(x, bottomY + 0.4f, z), thrower);
                    }
                    if (bottomY <= floorY)
                    {
                        Go(Stage.Lying);
                        shadow.enabled = false;
                        CombatFx.Shake(0.12f);
                        CombatFx.Burst(new Vector3(x, floorY + 0.08f, z), Vector2.left, JesterShapes.Sand, 8, 3f);
                        CombatFx.Burst(new Vector3(x, floorY + 0.08f, z), Vector2.right, JesterShapes.Sand, 8, 3f);
                        GameSound.Play(Cue.LandHard, 0.55f);
                    }
                    break;
                }
                case Stage.Lying:
                {
                    // slumped where it fell, settling
                    float squash = 0.16f * Mathf.Exp(-12f * stageTime);
                    bag.localScale = new Vector3(wide * (1f + squash * 0.6f), 1f - squash, wide * (1f + squash * 0.6f));
                    if (stageTime >= Lie) { bag.localScale = new Vector3(wide, 1f, wide); Go(Stage.Hoisting); GameSound.Play(Cue.RopeSwoosh, 0.35f); }
                    break;
                }
                case Stage.Hoisting:
                    bottomY += HoistSpeed * dt;
                    if (bottomY > ceiling) { Destroy(gameObject); return; }
                    break;
            }
            transform.position = new Vector3(x, bottomY + JesterShapes.Sack, z);
            rope.SetPosition(0, new Vector3(x, ceiling + 0.3f, z));
            rope.SetPosition(1, transform.position + Vector3.down * 0.02f);
        }
    }

    /// <summary>
    /// (v0.242.0, the Backlog: "ze stropu sjíždějí ... loutky na provázcích") A marionette let down on its strings, one
    /// cell of the Jester's dance of puppets running out from him to both walls (<see cref="ArenaWaves.Run"/>): it slides
    /// down from the flies as its warning, then dances, kicking and flailing, between <see cref="Low"/> and
    /// <see cref="High"/> over the floor for <see cref="Dance"/> s - into a standing hero, over a crouching or sliding one -
    /// and is snatched up again.
    /// </summary>
    public sealed class Marionette : MonoBehaviour
    {
        public const float Dance = 0.6f, Lift = 0.5f, Low = 1.35f, High = 2.1f, HalfWidth = 0.38f, Damage = 0.5f;
        /// <summary>(v0.247.0) How long it is in the way once it dances.</summary>
        public const float Lasts = Dance + Lift * 0.6f;
        static readonly List<Marionette> all = new List<Marionette>();
        public static IReadOnlyList<Marionette> All => all;

        public enum Stage { Waiting, Lowering, Dancing, Lifting }
        public Stage Now { get; private set; }
        public float X => x;
        /// <summary>(v0.247.0) When it strikes, s after it was called.</summary>
        public float StrikesAt => delay + ArenaWaves.Warning;
        /// <summary>Its feet over the floor.</summary>
        public float Bottom => bottomY - floorY;
        public bool Struck { get; private set; }

        float x, z, ceiling, floorY, bottomY, age, delay, stageTime, liftFrom;
        GameObject thrower;
        LineRenderer[] strings;
        Transform body, armL, armR, legL, legR;

        public static Marionette Lower(float atX, float ceilingY, float floorY, float delay, GameObject thrower, Material ink, Material crimson)
        {
            var go = new GameObject("Marionette");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            var m = go.AddComponent<Marionette>();
            m.x = atX; m.z = z; m.ceiling = ceilingY; m.floorY = floorY; m.delay = delay; m.thrower = thrower;
            m.bottomY = ceilingY;
            go.transform.position = new Vector3(atX, ceilingY, z);
            var dark = HazardPaint.Ink(crimson) ?? ink;
            var blood = HazardPaint.Blood(crimson) ?? crimson;
            m.body = JesterShapes.Shape("Body", go.transform, JesterShapes.PuppetMesh(), dark, blood);
            m.armL = JesterShapes.Shape("ArmL", m.body, JesterShapes.ArmMesh(), dark, blood);
            m.armR = JesterShapes.Shape("ArmR", m.body, JesterShapes.ArmMesh(), dark, blood);
            m.legL = JesterShapes.Shape("LegL", m.body, JesterShapes.LegMesh(true), dark, blood);
            m.legR = JesterShapes.Shape("LegR", m.body, JesterShapes.LegMesh(false), dark, blood);
            m.armL.localPosition = new Vector3(-JesterShapes.ShoulderX, JesterShapes.Shoulder, 0f);
            m.armR.localPosition = new Vector3(JesterShapes.ShoulderX, JesterShapes.Shoulder, 0f);
            m.legL.localPosition = new Vector3(-JesterShapes.HipX, JesterShapes.Hip, 0f);
            m.legR.localPosition = new Vector3(JesterShapes.HipX, JesterShapes.Hip, 0f);
            m.legL.localScale = new Vector3(-1f, 1f, 1f);   // (its shoes point out to both sides)
            // (each its own: turned a little, and some face the other way)
            m.body.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-25f, 25f, Mathf.Repeat(atX * 0.618034f + 0.4f, 1f)), 0f);
            m.strings = new LineRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                var s = new GameObject("String" + i);
                s.transform.SetParent(go.transform, false);
                m.strings[i] = JesterShapes.Line(s, ink, 2, 0.012f, true);
            }
            go.SetActive(true);
            m.body.gameObject.SetActive(false);
            foreach (var s in m.strings) s.enabled = false;
            return m;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Go(Stage st) { Now = st; stageTime = 0f; }

        /// <summary>Its Jester fell: his puppets are snatched up, striking no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var m = all[i];
                if (m == null || m.thrower != thrower) continue;
                if (m.Now == Stage.Waiting) { Destroy(m.gameObject); continue; }
                if (m.Now != Stage.Lifting) { m.liftFrom = m.bottomY; m.Go(Stage.Lifting); }
                m.Struck = true;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt; stageTime += dt;
            float dancing = floorY + Low;
            float kick = 0f, flail = 0f, bob = 0f, twist = 0f;
            switch (Now)
            {
                case Stage.Waiting:
                    if (age < delay) return;
                    Go(Stage.Lowering);
                    body.gameObject.SetActive(true);
                    foreach (var s in strings) s.enabled = true;
                    GameSound.Play(Cue.Bells, 0.25f);
                    break;
                case Stage.Lowering:
                {
                    // slid down from the flies, limp on its strings, stopping with a jerk
                    float w = Mathf.Clamp01(stageTime / ArenaWaves.Warning);
                    bottomY = Mathf.Lerp(ceiling, dancing, 1f - (1f - w) * (1f - w) * (1f - w));
                    flail = Mathf.Sin(stageTime * 7f + x) * 12f;
                    kick = Mathf.Sin(stageTime * 6f + x) * 8f;
                    if (stageTime >= ArenaWaves.Warning) { Go(Stage.Dancing); GameSound.Play(Cue.Bells, 0.35f); }
                    break;
                }
                case Stage.Dancing:
                {
                    // jerked about on its strings: kicking, flailing, bobbing - in snatches, as a puppet moves
                    float q = Mathf.Floor(stageTime * 10f) / 10f + x;
                    kick = Mathf.Sin(q * 13f) * 55f;
                    flail = 55f + Mathf.Sin(q * 11f + 1f) * 45f;
                    bob = Mathf.Abs(Mathf.Sin(q * 13f)) * 0.06f;
                    twist = Mathf.Sin(q * 7f) * 22f;
                    bottomY = dancing + bob;
                    HitZones.Rect(new Vector3(x - HalfWidth, floorY + Low, 0f), new Vector3(x + HalfWidth, floorY + High, 0f), HitZones.Foe);
                    if (!Struck && ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, floorY + Low, floorY + High))
                    {
                        Struck = true;
                        JesterShapes.Strike(Damage, DamageKind.Slash, new Vector2(JesterShapes.HeroSide(x) * 4f, 2f), new Vector3(x, floorY + (Low + High) * 0.5f, z), thrower);
                    }
                    if (stageTime >= Dance) { liftFrom = bottomY; Go(Stage.Lifting); }
                    break;
                }
                case Stage.Lifting:
                {
                    float w = stageTime / Lift;
                    bottomY = Mathf.Lerp(liftFrom, ceiling + 0.2f, w * w);
                    flail = 20f; kick = -15f;
                    if (w >= 1f) { Destroy(gameObject); return; }
                    break;
                }
            }
            transform.position = new Vector3(x, bottomY, z);
            body.localRotation = Quaternion.Euler(0f, twist + Mathf.Lerp(-25f, 25f, Mathf.Repeat(x * 0.618034f + 0.4f, 1f)), Mathf.Sin(age * 3f + x) * 4f);
            armL.localRotation = Quaternion.Euler(0f, 0f, -flail);
            armR.localRotation = Quaternion.Euler(0f, 0f, flail);
            legL.localRotation = Quaternion.Euler(0f, 0f, kick);
            legR.localRotation = Quaternion.Euler(0f, 0f, -kick * 0.8f);
            // its strings from the flies: to its head and to both hands
            Vector3 head = body.TransformPoint(new Vector3(0f, JesterShapes.HeadTop, 0f));
            Vector3 handL = armL.TransformPoint(new Vector3(0f, -JesterShapes.ArmLength - 0.02f, 0f));
            Vector3 handR = armR.TransformPoint(new Vector3(0f, -JesterShapes.ArmLength - 0.02f, 0f));
            float top = ceiling + 0.3f;
            strings[0].SetPosition(0, new Vector3(x, top, z)); strings[0].SetPosition(1, head);
            strings[1].SetPosition(0, new Vector3(x - 0.25f, top, z)); strings[1].SetPosition(1, handL);
            strings[2].SetPosition(0, new Vector3(x + 0.25f, top, z)); strings[2].SetPosition(1, handR);
        }
    }
}
