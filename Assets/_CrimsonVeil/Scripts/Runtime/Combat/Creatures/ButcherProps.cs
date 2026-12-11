using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// A lump of meat the Butcher throws at a hero who keeps away from him (v0.118): it flies in an arc, strikes him if
    /// it finds him, and where it lands it bursts into a slick (<see cref="SlickPuddle"/>).
    /// </summary>
    public sealed class ButcherMeat : MonoBehaviour
    {
        public const float Gravity = 20f, Damage = 0.75f, HitRadius = 0.6f;
        Vector3 velocity;
        GameObject thrower;
        Material slickMaterial;
        float life;
        public bool Landed { get; private set; }

        /// <summary>The flight that lands at <paramref name="to"/> after <paramref name="time"/> s from <paramref name="from"/>.</summary>
        public static Vector3 Aim(Vector3 from, Vector3 to, float time)
        {
            Vector3 d = to - from;
            return new Vector3(d.x / time, (d.y + 0.5f * Gravity * time * time) / time, 0f);
        }

        public static ButcherMeat Throw(Transform template, Vector3 from, Vector3 velocity, GameObject thrower, Material slick)
        {
            GameObject go;
            if (template != null)
            {
                go = Instantiate(template.gameObject);
                go.SetActive(true);
                go.transform.localScale = template.lossyScale;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(go.GetComponent<Collider>());
                go.transform.localScale = Vector3.one * 0.35f;
                if (slick != null) go.GetComponent<Renderer>().sharedMaterial = slick;
            }
            go.name = "ButcherMeat";
            go.transform.position = from;
            var m = go.AddComponent<ButcherMeat>();
            m.velocity = velocity;
            m.thrower = thrower;
            m.slickMaterial = slick;
            return m;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Landed) return;
            life += dt;
            velocity.y -= Gravity * dt;
            Vector3 p = transform.position, next = p + velocity * dt;
            transform.Rotate(new Vector3(0f, 0f, -540f * dt), Space.World);
            var t = CombatTarget.Find();
            if (t.IsValid && t.IsAlive)
            {
                Vector3 c = t.Position + Vector3.up * 0.9f - next; c.z = 0f;
                HitZones.Circle(next, HitRadius, HitZones.Foe);
                if (c.sqrMagnitude < HitRadius * HitRadius)
                {
                    t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(Mathf.Sign(velocity.x) * 7f, 4f), point = next, kind = DamageKind.Bash, source = thrower });
                    Splat(new Vector3(t.Position.x, t.Position.y, p.z), true);
                    return;
                }
            }
            if (Physics.Linecast(p, next, out var hit, ~0, QueryTriggerInteraction.Ignore) && (thrower == null || !hit.collider.transform.IsChildOf(thrower.transform)))
            {
                Splat(hit.point, hit.normal.y > 0.5f);
                return;
            }
            transform.position = next;
            if (life > 4f) Destroy(gameObject);
        }

        void Splat(Vector3 at, bool onFloor)
        {
            Landed = true;
            CombatFx.Burst(at + Vector3.up * 0.2f, Vector2.up, CombatFx.Crimson, 26, 4f);
            GameSound.Play(Cue.MeatSplat);
            // the slick lies on the floor under where it burst
            Vector3 from = at + Vector3.up * 0.5f;
            if (Physics.Raycast(from, Vector3.down, out var floor, 6f, ~0, QueryTriggerInteraction.Ignore))
                SlickPuddle.Spill(floor.point, slickMaterial);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// A slick of meat and blood on the floor (v0.118): the hero's feet hardly hold on it (<see cref="GripAt"/>), so he
    /// can scarcely start, stop or turn - the place to fight from is lost. It dries away after <see cref="Life"/> s.
    /// </summary>
    public sealed class SlickPuddle : MonoBehaviour
    {
        public const float HalfWidth = 1.15f, Life = 7f, SlickGrip = 0.12f;
        static readonly List<SlickPuddle> all = new List<SlickPuddle>();
        public static IReadOnlyList<SlickPuddle> All => all;
        float age;

        public static SlickPuddle Spill(Vector3 at, Material material)
        {
            // a splash, not a disc: a broad smear and smaller blots flung round it, each its own size and place
            var go = new GameObject("MeatSlick");
            go.transform.position = at + Vector3.up * 0.005f;
            var rng = new System.Random(Mathf.RoundToInt(at.x * 97f));
            for (int i = 0; i < 6; i++)
            {
                var blot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(blot.GetComponent<Collider>());
                blot.transform.SetParent(go.transform, false);
                float f = (float)rng.NextDouble(), g = (float)rng.NextDouble();
                float size = i == 0 ? 1.5f : 0.25f + 0.45f * f;
                float off = i == 0 ? 0f : (g * 2f - 1f) * (HalfWidth - size * 0.4f);
                blot.transform.localPosition = new Vector3(off, 0.002f * i, (f - 0.5f) * 0.5f);
                blot.transform.localScale = new Vector3(size, 0.03f, size * (0.55f + 0.4f * g));
                blot.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 60f - 30f, 0f);
                var r = blot.GetComponent<Renderer>();
                if (material != null) r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return go.AddComponent<SlickPuddle>();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>How well the ground at <paramref name="feet"/> holds (1: firm).</summary>
        public static float GripAt(Vector3 feet)
        {
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i].transform.position;
                if (Mathf.Abs(feet.x - p.x) < HalfWidth && Mathf.Abs(feet.y - p.y) < 0.35f) return SlickGrip;
            }
            return 1f;
        }

        void Update()
        {
            age += Time.deltaTime;
            float left = Life - age;
            if (left < 1f) transform.localScale = new Vector3(Mathf.Max(0.05f, left), 1f, Mathf.Max(0.05f, left));   // (dries away)
            if (left <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// A hook let fall on its chain from the rail over the arena (v0.118, the Butcher in his rage, under half his
    /// life): a crimson mark on the floor says where, a moment before it drops; it strikes whoever is under it and
    /// sticks in the floor a while.
    /// </summary>
    public sealed class FallingHook : MonoBehaviour
    {
        public const float Warning = ArenaWaves.Warning, Speed = 20f, Damage = 0.75f, HitRadius = 0.55f, StuckFor = 1.2f;
        float top, floor, age, y;
        bool fell, struck;
        GameObject thrower;
        LineRenderer chain;
        Transform visual;
        static readonly List<FallingHook> all = new List<FallingHook>();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>(v0.239.0) Its boss fell: a hook not yet down never falls.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null && all[i].thrower == thrower && !all[i].fell) Destroy(all[i].gameObject);
        }

        public bool HasLanded => fell;

        public static FallingHook Drop(float x, float z, float ceiling, float floorY, Transform template, Material ink, GameObject thrower)
        {
            var go = new GameObject("FallingHook");
            go.transform.position = new Vector3(x, ceiling, z);
            var h = go.AddComponent<FallingHook>();
            h.top = ceiling; h.floor = floorY; h.y = ceiling; h.thrower = thrower;
            if (template != null)
            {
                var v = Instantiate(template.gameObject, go.transform);
                v.SetActive(true);
                v.transform.localScale = template.lossyScale;
                v.transform.localPosition = Vector3.zero;
                HangDown(v.transform);   // (its point down)
                h.visual = v.transform;
            }
            h.chain = go.AddComponent<LineRenderer>();
            h.chain.positionCount = 2;
            h.chain.widthMultiplier = 0.045f;
            h.chain.useWorldSpace = true;
            h.chain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (ink != null) h.chain.sharedMaterial = ink;
            CombatFx.Telegraph(new Vector3(x, floorY + 0.3f, z));
            return h;
        }

        /// <summary>
        /// Turns a part made in Blender (its origin where it hangs from, the mesh running out along its longest axis)
        /// so that it hangs straight down, whatever axes the import gave it.
        /// </summary>
        public static void HangDown(Transform t)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var b = mf.sharedMesh.bounds;
            var e = b.extents;
            int k = e.x >= e.y && e.x >= e.z ? 0 : (e.y >= e.z ? 1 : 2);
            var axis = Vector3.zero; axis[k] = b.center[k] < 0f ? -1f : 1f;
            t.rotation = Quaternion.FromToRotation(t.TransformDirection(axis), Vector3.down) * t.rotation;
        }

        /// <summary>Degrees a side of meat is turned on its hook at most, its ribs still to the camera.</summary>
        public const float MeatTurn = 30f;

        /// <summary>
        /// (v0.241.1, the user: "nemělo by to být vždycky nějak lehce pootočené? Když jsou všechny totožné, je to rušivý
        /// opakující se vzor") A side of meat already hanging down (<see cref="HangDown"/>) made unlike the ones beside it:
        /// turned on its hook by its own angle - in a row a whole <see cref="Butcher.MeatSpacing"/> apart the next is
        /// always over a third of the way round the range from it - some mirrored, a little wider or narrower, longer
        /// or shorter (from its hook: what hangs lower is reckoned from its outline afterwards). Its middle stays where
        /// it was, under its chain. All from <paramref name="seed"/> (its place), so a place always shows the same meat.
        /// </summary>
        public static void Vary(Transform t, float seed)
        {
            var r = t.GetComponentInChildren<Renderer>();
            Vector3 was = r != null ? r.bounds.center : t.position;
            // (the golden ratio per row step: neighbours land far apart in the range, never in step)
            float turn = Mathf.Repeat(seed * 0.618034f / Butcher.MeatSpacing + 0.31f, 1f);
            float mirror = Mathf.Repeat(Mathf.Sin(seed * 12.9898f + 1.7f) * 43758.5453f, 1f);
            float wide = Mathf.Repeat(Mathf.Sin(seed * 78.233f + 0.4f) * 24634.6345f, 1f);
            float tall = Mathf.Repeat(Mathf.Sin(seed * 37.719f + 2.9f) * 15731.7431f, 1f);
            var s = t.localScale;
            int across = Most(t, Vector3.right), along = Most(t, Vector3.up);
            if (mirror > 0.5f) s[across] = -s[across];
            s[across] *= Mathf.Lerp(0.9f, 1.1f, wide);
            if (along != across) s[along] *= Mathf.Lerp(0.95f, 1.05f, tall);
            t.localScale = s;
            t.rotation = Quaternion.AngleAxis(Mathf.Lerp(-MeatTurn, MeatTurn, turn), Vector3.up) * t.rotation;
            if (r != null) { var now = r.bounds.center; t.position += new Vector3(was.x - now.x, 0f, was.z - now.z); }
        }

        /// <summary>The local axis of <paramref name="t"/> lying most along the world's <paramref name="world"/>.</summary>
        static int Most(Transform t, Vector3 world)
        {
            int best = 0; float most = -1f;
            for (int i = 0; i < 3; i++)
            {
                var a = Vector3.zero; a[i] = 1f;
                float d = Mathf.Abs(Vector3.Dot(t.rotation * a, world));
                if (d > most) { most = d; best = i; }
            }
            return best;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            var p = transform.position;
            if (age > Warning && !fell)
            {
                y -= Speed * dt;
                if (!struck)
                {
                    var t = CombatTarget.Find();
                    if (t.IsValid && t.IsAlive)
                    {
                        Vector3 c = t.Position + Vector3.up * 0.9f - new Vector3(p.x, y, p.z); c.z = 0f;
                        HitZones.Circle(new Vector3(p.x, y, p.z), HitRadius, HitZones.Foe);
                        if (c.sqrMagnitude < HitRadius * HitRadius || (Mathf.Abs(c.x) < HitRadius && t.Position.y + 1.6f > y && t.Position.y < y))
                        {
                            struck = true;
                            t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(Mathf.Sign(t.Position.x - p.x + 0.01f) * 6f, 2f), point = new Vector3(p.x, y, p.z), kind = DamageKind.Pierce, source = thrower });
                        }
                    }
                }
                if (y <= floor + 0.05f)
                {
                    y = floor + 0.05f;
                    fell = true;
                    age = Warning;
                    CombatFx.Burst(new Vector3(p.x, floor + 0.1f, p.z), Vector2.up, CombatFx.Ink, 14, 3f);
                    GameSound.Play(Cue.BossChain, 0.8f);
                }
            }
            if (fell && age > Warning + StuckFor) { Destroy(gameObject); return; }
            transform.position = new Vector3(p.x, y, p.z);
            chain.SetPosition(0, new Vector3(p.x, top, p.z));
            chain.SetPosition(1, new Vector3(p.x, y + 0.3f, p.z));
        }
    }

    /// <summary>
    /// The chain the Butcher tears off his belt in his first roar of rage (v0.134): flung at the hero, its hook first,
    /// the links trailing after it; it strikes once in flight, then lies clanking on the floor and is gone.
    /// </summary>
    public sealed class FlungChain : MonoBehaviour
    {
        public const float Gravity = 22f, FlightTime = 0.55f, Damage = 0.5f, HitRadius = 0.55f, Link = 0.07f, LieFor = 4f;
        const int Links = 8;
        static readonly List<FlungChain> all = new List<FlungChain>();
        public static IReadOnlyList<FlungChain> All => all;

        public bool Landed { get; private set; }
        public bool Struck { get; private set; }
        readonly Vector3[] pts = new Vector3[Links], prev = new Vector3[Links];
        Vector3 vel;
        float age, lying;
        GameObject thrower;
        LineRenderer line, hookLine;

        public static FlungChain Fling(Vector3 from, Vector3 to, GameObject thrower, Material ink)
        {
            var go = new GameObject("FlungChain");
            go.transform.position = from;
            var c = go.AddComponent<FlungChain>();
            c.thrower = thrower;
            // thrown in an arc that reaches the hero at the flight's end
            Vector3 d = to - from; d.z = 0f;
            c.vel = new Vector3(d.x / FlightTime, d.y / FlightTime + 0.5f * Gravity * FlightTime, 0f);
            for (int i = 0; i < Links; i++) { c.pts[i] = c.prev[i] = from + Vector3.down * Link * i; }
            c.line = Line(go, "Links", 0.035f, Links, ink);
            c.hookLine = Line(go, "Hook", 0.05f, 5, ink);
            return c;
        }

        static LineRenderer Line(GameObject on, string name, float width, int count, Material ink)
        {
            var g = new GameObject(name);
            g.transform.SetParent(on.transform, false);
            var l = g.AddComponent<LineRenderer>();
            l.positionCount = count;
            l.widthMultiplier = width;
            l.useWorldSpace = true;
            l.numCapVertices = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            if (ink != null) l.sharedMaterial = ink;
            return l;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            if (!Landed)
            {
                // the hook leads, flying on its arc
                vel.y -= Gravity * dt;
                Vector3 next = pts[0] + vel * dt;
                if (Floor(pts[0], next, out float fy)) { next.y = fy + 0.04f; Landed = true; GameSound.Play(Cue.BossChain, 0.7f); CombatFx.Burst(next, Vector2.up, CombatFx.Ink, 12, 3f); }
                pts[0] = next;
                if (!Struck)
                {
                    var t = CombatTarget.Find();
                    if (t.IsValid && t.IsAlive)
                    {
                        Vector3 c = t.Position + Vector3.up * 0.9f - pts[0]; c.z = 0f;
                        HitZones.Circle(pts[0], HitRadius, HitZones.Foe);
                        if (c.sqrMagnitude < HitRadius * HitRadius)
                        {
                            Struck = true;
                            t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(Mathf.Sign(vel.x + 0.01f) * 6f, 3f), point = pts[0], kind = DamageKind.Slash, source = thrower });
                        }
                    }
                }
            }
            else lying += dt;
            // the links trail after it (and settle on the floor once it lies)
            for (int i = 1; i < Links; i++)
            {
                Vector3 p = pts[i], v = (p - prev[i]) * 0.98f;
                prev[i] = p;
                p += v + Vector3.down * Gravity * dt * dt;
                Vector3 dir = p - pts[i - 1];
                if (dir.sqrMagnitude > Link * Link) p = pts[i - 1] + dir.normalized * Link;
                if (Floor(prev[i] + Vector3.up * 0.3f, p, out float fy) && p.y < fy + 0.03f) p.y = fy + 0.03f;
                pts[i] = p;
            }
            line.SetPositions(pts);
            // the hook at the chain's head: a little curve turned back from the way it flies
            Vector3 along = (pts[0] - pts[1]).sqrMagnitude > 1e-6f ? (pts[0] - pts[1]).normalized : Vector3.down;
            Vector3 side = Vector3.Cross(along, Vector3.forward).normalized;
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.PI * k / 4f;
                hookLine.SetPosition(k, pts[0] + along * (0.03f + 0.06f * Mathf.Sin(a)) + side * 0.06f * (1f - Mathf.Cos(a)));
            }
            if (lying > LieFor || age > 10f) Destroy(gameObject);
        }

        /// <summary>The first solid floor (not the hero, not a creature) between two points.</summary>
        static bool Floor(Vector3 a, Vector3 b, out float y)
        {
            y = 0f;
            Vector3 d = b - a;
            if (d.y >= 0f) return false;
            float best = float.MaxValue; bool hit = false;
            foreach (var h in Physics.RaycastAll(a, d.normalized, d.magnitude + 0.05f, ~0, QueryTriggerInteraction.Ignore))
                if (CreatureMotion.IsObstacle(h.collider, null) && h.distance < best) { best = h.distance; y = h.point.y; hit = true; }
            return hit;
        }
    }
}
