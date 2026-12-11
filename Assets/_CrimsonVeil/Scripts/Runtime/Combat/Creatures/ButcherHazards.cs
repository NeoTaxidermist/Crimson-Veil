using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// (v0.238.0, the user: "ty mechaniky musí vynucovat pohyb po aréně ... můžou vyrážet i věci z podlahy") Boiling blood
    /// bursting up out of the shambles' floor, one cell of the Butcher's blood wave (<see cref="ArenaWaves"/>): a crimson
    /// crack glows for <see cref="ArenaWaves.Warning"/> s, then a column of blood stands up to the hero's chest for a moment.
    /// Jumped over or dashed through; no shield holds it.
    /// </summary>
    public sealed class BloodGeyser : MonoBehaviour
    {
        public const float Rise = 0.07f, Stand = 0.3f, Sink = 0.22f, HalfWidth = 0.45f, Height = 1.3f, Damage = 0.5f;
        /// <summary>(v0.247.0, the user: "nedávají moc šanci se jim vyhnout") It strikes only as it bursts - this long
        /// after it has risen; standing, it only stands (till then it struck all the while it stood: a jump cleared the
        /// wave only if pressed within a tenth of a second).</summary>
        public const float StrikeFor = 0.08f;
        /// <summary>How long it strikes (<see cref="Live"/>) and how long it is in the hall once burst (<see cref="Lasts"/>).</summary>
        public const float Live = Rise * 0.6f + StrikeFor, Lasts = Rise + Stand + Sink;
        static readonly List<BloodGeyser> all = new List<BloodGeyser>();
        public static IReadOnlyList<BloodGeyser> All => all;
        static Mesh column;

        public float X => x;
        /// <summary>(v0.247.0) When it strikes, s after it was called.</summary>
        public float StrikesAt => delay + ArenaWaves.Warning;
        public bool Burst { get; private set; }
        public bool Struck { get; private set; }

        float x, floorY, age, delay;
        int bubbles;
        GameObject thrower;
        LineRenderer crack;
        Transform visual;

        public static BloodGeyser Raise(float atX, float floorY, float delay, GameObject thrower, Material crimson)
        {
            var go = new GameObject("BloodGeyser");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            go.transform.position = new Vector3(atX, floorY, z);
            var g = go.AddComponent<BloodGeyser>();
            g.x = atX; g.floorY = floorY; g.delay = delay; g.thrower = thrower;
            var blood = BloodOf(crimson);
            g.crack = go.AddComponent<LineRenderer>();
            g.crack.positionCount = 5;
            g.crack.useWorldSpace = true;
            g.crack.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // a jagged split in the floor's front edge, each its own
            float j = Mathf.Repeat(atX * 7.31f, 1f);
            for (int i = 0; i < 5; i++)
                g.crack.SetPosition(i, new Vector3(atX - 0.42f + i * 0.21f + (i % 2 == 1 ? 0.05f * (j - 0.5f) : 0f), floorY + 0.015f + (i % 2 == 1 ? 0.04f + 0.03f * j : 0f), z - 0.36f - 0.04f * ((i + j * 3f) % 2f)));
            g.crack.widthMultiplier = 0f;
            g.crack.enabled = false;
            if (blood != null) g.crack.sharedMaterial = blood;
            var v = new GameObject("Blood");
            v.transform.SetParent(go.transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = Column();
            var mr = v.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (blood != null) mr.sharedMaterial = blood;
            v.SetActive(false);
            g.visual = v.transform;
            return g;
        }

        /// <summary>
        /// The blood painted like the hero's scarf - deep and bright crimson in strokes - whatever the boss's own crimson is
        /// drawn with, so it never shows as a dark lump (v0.239.0: shared with the other bosses' waves).
        /// </summary>
        static Material BloodOf(Material crimson) => HazardPaint.Blood(crimson);

        /// <summary>
        /// The blood, a metre tall: a jet out of the crack with six strands round it gushing up and curling over
        /// outwards as they fall (a fountain, like the strands of the scarf), and a spill of it over the floor at its foot.
        /// </summary>
        static Mesh Column()
        {
            if (column != null) return column;
            var verts = new List<Vector3>(); var tris = new List<int>();
            // the spill: a low lumpy dome over the floor
            const int seg = 14;
            for (int r = 0; r <= 4; r++)
            {
                float v = r / 4f;
                for (int k = 0; k < seg; k++)
                {
                    float a = k * Mathf.PI * 2f / seg;
                    float rad = 0.46f * Mathf.Cos(v * Mathf.PI * 0.5f) * (1f + 0.2f * Mathf.Sin(a * 3f + 0.7f)) + 0.02f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, 0.06f * Mathf.Sin(v * Mathf.PI * 0.5f), Mathf.Sin(a) * rad * 0.75f));
                }
            }
            Ring(tris, 0, 4, seg);
            // the jet: up out of the crack, swaying a little
            Strand(verts, tris, s => new Vector3(0.035f * Mathf.Sin(s * 9f), s * 0.92f, 0.02f * Mathf.Cos(s * 7f)), s => Mathf.Lerp(0.1f, 0.03f, s) * (1f + 0.15f * Mathf.Sin(s * 15f)));
            // the strands: each gushing up and over, out to its own side, and falling back as it ends
            for (int i = 0; i < 6; i++)
            {
                float phi = (i * 60f + 17f) * Mathf.Deg2Rad, spread = 0.32f + 0.06f * ((i * 3) % 5), top = 0.74f + 0.06f * ((i * 2) % 5);
                var dir = new Vector3(Mathf.Cos(phi), 0f, Mathf.Sin(phi) * 0.75f);
                int n = i;
                Strand(verts, tris, s => dir * (0.03f + spread * Mathf.Pow(s, 1.6f)) + Vector3.up * (top * Mathf.Sin(s * 0.85f * Mathf.PI)),   // (up to its top, over and down)
                       s => Mathf.Lerp(0.07f, 0.014f, Mathf.Pow(s, 0.9f)) * (1f + 0.18f * Mathf.Sin(s * 17f + n)));
            }
            column = new Mesh { name = "BloodColumn" };
            column.SetVertices(verts); column.SetTriangles(tris, 0);
            column.RecalculateNormals(); column.RecalculateBounds();
            return column;
        }

        /// <summary>Joins rings <paramref name="from"/>..<paramref name="to"/> (each <paramref name="seg"/> round, from <paramref name="first"/>) facing out.</summary>
        static void Ring(List<int> tris, int from, int to, int seg, int first = 0)
        {
            for (int r = from; r < to; r++)
                for (int k = 0; k < seg; k++)
                {
                    int a = first + r * seg + k, b = first + r * seg + (k + 1) % seg, c = a + seg, d = b + seg;
                    tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
                }
        }

        /// <summary>A tube along <paramref name="path"/> (0..1), <paramref name="radius"/> thick, from just under the floor.</summary>
        static void Strand(List<Vector3> verts, List<int> tris, System.Func<float, Vector3> path, System.Func<float, float> radius)
        {
            const int steps = 14, seg = 8;
            int first = verts.Count;
            for (int r = 0; r <= steps; r++)
            {
                float s = r / (float)steps;
                Vector3 at = path(s) + Vector3.down * (r == 0 ? 0.05f : 0f);
                Vector3 t = (path(Mathf.Min(1f, s + 0.02f)) - path(Mathf.Max(0f, s - 0.02f))).normalized;
                Vector3 nrm = Vector3.Cross(t, Mathf.Abs(t.z) < 0.9f ? Vector3.forward : Vector3.right).normalized;
                Vector3 bin = Vector3.Cross(nrm, t);
                float rad = r == steps ? 0.004f : radius(s);
                for (int k = 0; k < seg; k++)
                {
                    float a = k * Mathf.PI * 2f / seg;
                    verts.Add(at + (nrm * Mathf.Cos(a) + bin * Mathf.Sin(a)) * rad);
                }
            }
            Ring(tris, 0, steps, seg, first);
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>(v0.239.0) Its boss fell: what it let loose dies away, striking no one.</summary>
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
                // the floor cracks, ever wider, and blood bubbles up through it twice
                crack.enabled = true;
                crack.widthMultiplier = 0.025f + 0.05f * t / ArenaWaves.Warning;
                if (bubbles < 2 && t > (bubbles + 1) * 0.3f)
                {
                    bubbles++;
                    CombatFx.Burst(new Vector3(x, floorY + 0.05f, transform.position.z), Vector2.up, CombatFx.Crimson, 4, 2.2f);
                }
                return;
            }
            if (!Burst)
            {
                Burst = true;
                visual.gameObject.SetActive(true);
                CombatFx.Burst(new Vector3(x, floorY + 0.3f, transform.position.z), Vector2.up, CombatFx.Crimson, 12, 7f);
                GameSound.Play(Cue.MeatSplat, 0.45f);
            }
            float u = t - ArenaWaves.Warning;
            float h = u < Rise ? u / Rise : (u < Rise + Stand ? 1f : 1f - (u - Rise - Stand) / Sink);
            h = Mathf.Clamp01(h);
            float wob = 1f + 0.08f * Mathf.Sin(u * 40f + x);
            visual.localScale = new Vector3(wob, Height * Mathf.Max(h, 0.01f), 2f - wob);
            // turning as it gushes, so its lumpy outline boils; drops thrown off its head as it stands
            visual.localRotation = Quaternion.Euler(0f, u * 170f + x * 41f, 0f);
            if (u > Rise && u < Rise + Stand && Random.value < dt * 10f)
                CombatFx.Burst(new Vector3(x + (Random.value - 0.5f) * 0.4f, floorY + Height * h, transform.position.z), Vector2.up, CombatFx.Crimson, 3, 3.5f);
            crack.widthMultiplier = 0.075f * (1f - Mathf.Clamp01((u - Rise - Stand) / Sink));
            if (!Struck && h > 0.4f && u < Rise + StrikeFor)
            {
                HitZones.Rect(new Vector3(x - HalfWidth, floorY - 0.3f, 0f), new Vector3(x + HalfWidth, floorY + Height * h, 0f), HitZones.Foe);
                if (ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, floorY - 0.3f, floorY + Height * h))
                {
                    Struck = true;
                    var tg = CombatTarget.Find();
                    tg.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(Mathf.Sign(tg.Position.x - x + 0.01f) * 3f, 9f),
                                                              point = new Vector3(x, floorY + 0.6f, transform.position.z), kind = DamageKind.Crush, source = thrower });
                }
            }
            if (u > Rise + Stand + Sink) Destroy(gameObject);
        }
    }

    /// <summary>
    /// (v0.238.0, the user: "... nebo naopak padat ve vlnách ze stropu") A side of meat on its hook let fall from the rail
    /// over the shambles, one cell of the Butcher's row of meat (<see cref="ArenaWaves.Comb"/>): it shows at the ceiling,
    /// rattling, for <see cref="Warning"/> s (its shadow on the floor below), drops and strikes whoever stands under it, and
    /// then hangs swaying with its lowest point at <see cref="HangBottom"/> - over a crouching or sliding hero, into a
    /// standing one, who is thrown back from it - until it is hoisted up again.
    /// </summary>
    public sealed class HangingCarcass : MonoBehaviour
    {
        public const float Warning = ArenaWaves.CombWarning, DropSpeed = 24f, HangBottom = 1.4f, HangFor = 2.6f, HoistSpeed = 7f,
                           HalfWidth = 0.4f, DropDamage = 0.75f, BumpDamage = 0.35f, BumpEvery = 0.8f, PushReach = 1.1f, PushSwing = 38f;
        /// <summary>(v0.247.0) How long it is in the hall once let go: its fall, its hanging, hoisted out of a man's way.</summary>
        public const float Lasts = 0.3f + HangFor + 0.4f;
        /// <summary>(v0.241.0) Within this of a side of meat hanging in the hall (x), it hangs this far in front of it (z).</summary>
        public const float HallClear = 0.85f, HallFront = 0.5f;
        /// <summary>Its depth (the wave's own row is at the Butcher's).</summary>
        public float Z => z;
        static readonly List<HangingCarcass> all = new List<HangingCarcass>();
        public static IReadOnlyList<HangingCarcass> All => all;

        public enum Stage { Waiting, Warning, Falling, Hanging, Hoisting }
        public Stage Now { get; private set; }
        public float X => x;
        /// <summary>(v0.247.0) When it strikes, s after it was called.</summary>
        public float StrikesAt => delay + Warning;
        /// <summary>The lowest point of the meat.</summary>
        public float Bottom => hookY - length;
        public bool Struck { get; private set; }

        float x, z, ceiling, floorY, hookY, length = 1.7f, age, delay, stageTime, bumpTimer, shoveTimer, swing, swingVel;
        GameObject thrower;
        LineRenderer chain, shadow;
        Transform visual;

        public static HangingCarcass Drop(float atX, float ceilingY, float floorY, float delay, Transform template, Material ink, GameObject thrower)
        {
            var go = new GameObject("HangingCarcass");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            // (v0.241.0) never through a side of meat that already hangs in his hall at its place: in front of it (what it
            // strikes is reckoned in x and y alone, so only the look changes) - the two racks of ribs crossed each other
            foreach (var hall in ButcherCarcass.All)
                if (hall != null && !hall.IsCut && Mathf.Abs(hall.transform.position.x - atX) < HallClear) { z -= HallFront; break; }
            var c = go.AddComponent<HangingCarcass>();
            c.x = atX; c.z = z; c.ceiling = ceilingY; c.floorY = floorY; c.delay = delay; c.thrower = thrower;
            if (template != null)
            {
                var v = Instantiate(template.gameObject, go.transform);
                v.SetActive(true);
                v.transform.localScale = template.lossyScale;
                v.transform.localPosition = Vector3.zero;
                v.transform.localRotation = Quaternion.identity;
                FallingHook.HangDown(v.transform);
                FallingHook.Vary(v.transform, atX);   // (v0.241.1: no two alike in the row)
                // its top on the hook: the meat's own length below the object's place
                go.transform.position = Vector3.zero;
                var r = v.GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    var b = r.bounds;
                    v.transform.position -= new Vector3(b.center.x, b.max.y, b.center.z);
                    c.length = Mathf.Max(0.6f, b.size.y);
                }
                c.visual = v.transform;
            }
            else
            {
                var v = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(v.GetComponent<Collider>());
                v.transform.SetParent(go.transform, false);
                v.transform.localScale = new Vector3(0.75f, c.length, 0.45f);
                v.transform.localPosition = new Vector3(0f, -c.length * 0.5f, 0f);
                if (ink != null) v.GetComponent<Renderer>().sharedMaterial = ink;
                c.visual = v.transform;
            }
            c.hookY = ceilingY;
            go.transform.position = new Vector3(atX, c.hookY, z);
            c.visual.gameObject.SetActive(false);
            c.chain = MakeLine(go, ink, 0.05f);
            c.shadow = MakeLine(new GameObject("CarcassShadow"), ink, 0f);
            c.shadow.transform.SetParent(go.transform, true);
            // a soft shadow on the floor, darkening as it is about to fall (the bursts' soft dot drawn out long)
            var soft = CombatFx.BurstMaterial;
            if (soft != null) { c.shadow.sharedMaterial = soft; c.shadow.startColor = c.shadow.endColor = new Color(0f, 0f, 0f, 0.8f); }
            c.shadow.SetPosition(0, new Vector3(atX - HalfWidth - 0.15f, floorY + 0.02f, z - 0.3f));
            c.shadow.SetPosition(1, new Vector3(atX + HalfWidth + 0.15f, floorY + 0.02f, z - 0.3f));
            c.shadow.enabled = false;
            c.chain.enabled = false;
            return c;
        }

        static LineRenderer MakeLine(GameObject on, Material m, float width)
        {
            var lr = on.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.widthMultiplier = width;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (m != null) lr.sharedMaterial = m;
            return lr;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Go(Stage s) { Now = s; stageTime = 0f; }

        bool calm;

        /// <summary>(v0.239.0) Its boss fell: what has not yet fallen never does, what hangs is hoisted away, striking no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var c = all[i];
                if (c == null || c.thrower != thrower) continue;
                if (c.Now == Stage.Waiting || c.Now == Stage.Warning) { Destroy(c.gameObject); continue; }
                c.calm = true;
                c.shadow.enabled = false;
                if (c.Now != Stage.Hoisting) c.Go(Stage.Hoisting);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt; stageTime += dt; bumpTimer -= dt; shoveTimer -= dt;
            float hangY = floorY + HangBottom + length;
            switch (Now)
            {
                case Stage.Waiting:
                    if (age >= delay)
                    {
                        Go(Stage.Warning);
                        visual.gameObject.SetActive(true);
                        chain.enabled = shadow.enabled = true;
                        CombatFx.Telegraph(new Vector3(x, floorY + 0.3f, z));
                        GameSound.Play(Cue.BossChain, 0.5f);
                    }
                    break;
                case Stage.Warning:
                {
                    // shown at the rail, rattling on its chain, dust trickling down; its shadow darkening on the floor
                    float w = stageTime / Warning;
                    shadow.widthMultiplier = 0.08f + 0.22f * w;
                    if (Random.value < dt * 5f) CombatFx.Burst(new Vector3(x + (Random.value - 0.5f) * 0.6f, ceiling - 0.1f, z), Vector2.down, CombatFx.Ink, 2, 1.5f);
                    transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(stageTime * 31f) * 3f * w);   // (about the hook)
                    if (stageTime >= Warning) Go(Stage.Falling);
                    break;
                }
                case Stage.Falling:
                    hookY = Mathf.Max(hangY, hookY - DropSpeed * dt);
                    // whatever stands under it as it comes down is struck - crouched below its lowest point, not
                    if (!Struck && ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, Bottom, hookY))
                    {
                        Struck = true;
                        Strike(DropDamage, DamageKind.Crush, 4f, 3f);
                    }
                    if (hookY <= hangY)
                    {
                        Go(Stage.Hanging);
                        shadow.enabled = false;
                        CombatFx.Shake(0.15f);
                        CombatFx.Burst(new Vector3(x, Bottom, z), Vector2.down, CombatFx.Crimson, 8, 3f);
                        GameSound.Play(Cue.MeatSplat, 0.6f);
                    }
                    break;
                case Stage.Hanging:
                    Swing(dt, Mathf.Sin(age * 2.3f + x) * 5f * Mathf.Exp(-stageTime * 0.4f));
                    Bump();
                    if (stageTime >= HangFor) Go(Stage.Hoisting);
                    break;
                case Stage.Hoisting:
                    Swing(dt, 0f);
                    hookY += HoistSpeed * dt;
                    if (Bottom < floorY + 2f && !calm) Bump();
                    if (Bottom > ceiling) { Destroy(gameObject); return; }
                    break;
            }
            transform.position = new Vector3(x, hookY, z);
            chain.SetPosition(0, new Vector3(x, ceiling + 0.3f, z));
            chain.SetPosition(1, new Vector3(x, hookY, z));
        }

        /// <summary>
        /// Swinging on its hook, and shoved aside by the Butcher wading through his own meat (never through it), swinging
        /// back behind him.
        /// </summary>
        void Swing(float dt, float sway)
        {
            float push = 0f;
            if (thrower != null)
            {
                float d = x - thrower.transform.position.x;
                if (Mathf.Abs(d) < PushReach) push = Mathf.Sign(d + 0.001f) * PushSwing * (1f - Mathf.Abs(d) / PushReach * 0.5f);
            }
            swingVel += ((push - swing) * 70f - swingVel * 7f) * dt;
            swing += swingVel * dt;
            transform.rotation = Quaternion.Euler(0f, 0f, swing + sway);
        }

        /// <summary>
        /// A standing hero walking (or jumping, or dashing) into the hanging meat is thrown back from it every time - hurt
        /// or not, he does not pass upright - and now and then struck by it. Crouched or sliding he is under it.
        /// </summary>
        void Bump()
        {
            HitZones.Rect(new Vector3(x - HalfWidth, Bottom, 0f), new Vector3(x + HalfWidth, hookY, 0f), HitZones.Foe);
            if (!ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, Bottom, hookY)) return;
            var tg = CombatTarget.Find();
            float side = Mathf.Sign(tg.Position.x - x + 0.01f);
            if (shoveTimer <= 0f && tg.Health.TryGetComponent<CrimsonVeil.Player.PlayerController>(out var pc) && pc.Motor != null)
            {
                shoveTimer = 0.2f;
                pc.Motor.ApplyKnockback(new Vector2(side * 7f, 2f), 0.2f);
            }
            if (bumpTimer > 0f) return;
            bumpTimer = BumpEvery;
            Strike(BumpDamage, DamageKind.Bash, 7f, 2f);
        }

        void Strike(float amount, DamageKind kind, float push, float up)
        {
            var tg = CombatTarget.Find();
            if (!tg.IsValid || !tg.IsAlive) return;
            tg.Damageable.ReceiveHit(new DamageInfo { amount = amount, knockback = new Vector2(Mathf.Sign(tg.Position.x - x + 0.01f) * push, up),
                                                      point = new Vector3(x, Bottom + 0.3f, z), kind = kind, source = thrower });
        }
    }
}
