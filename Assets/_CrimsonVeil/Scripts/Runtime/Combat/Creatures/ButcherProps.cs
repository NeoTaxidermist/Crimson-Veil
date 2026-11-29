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
        public const float Warning = 0.8f, Speed = 20f, Damage = 0.75f, HitRadius = 0.55f, StuckFor = 1.2f;
        float top, floor, age, y;
        bool fell, struck;
        GameObject thrower;
        LineRenderer chain;
        Transform visual;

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

    /// <summary>
    /// A side of meat hanging on its chain in the Butcher's arena (v0.118): where he goes to feed when his life runs
    /// low (gluttony, Dante's third circle). Each one feeds him <see cref="Meat"/>; struck <see cref="CutHits"/> times
    /// the chain parts and it falls - spoiled, he cannot feed from it.
    /// </summary>
    public sealed class ButcherCarcass : MonoBehaviour, IDamageable
    {
        public const float Meat = 5f, Hang = 4.1f;
        public const int CutHits = 3;
        static readonly List<ButcherCarcass> all = new List<ButcherCarcass>();
        public static IReadOnlyList<ButcherCarcass> All => all;

        public float Left { get; private set; } = Meat;
        public bool IsCut { get; private set; }
        public bool CanFeed => !IsCut && Left > 0.05f;
        int hits;
        float fall, top, eatPulse;
        LineRenderer chain;
        Transform visual;
        Vector3 rest, baseScale = Vector3.one;

        void Awake()
        {
            top = transform.position.y + Hang;
            if (!TryGetComponent<BoxCollider>(out var box)) box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, -1.05f, 0f);
            box.size = new Vector3(0.8f, 1.6f, 0.8f);
            chain = gameObject.AddComponent<LineRenderer>();
            chain.positionCount = 2;
            chain.widthMultiplier = 0.045f;
            chain.useWorldSpace = true;
            chain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rest = transform.position;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Start()
        {
            // the meat itself: the Butcher's model holds it (one carcass made in Blender, cloned here)
            var b = Butcher.Active;
            var template = b != null ? b.CarcassTemplate : null;
            if (template != null && visual == null)
            {
                var v = Instantiate(template.gameObject, transform);
                v.SetActive(true);
                v.transform.localScale = template.lossyScale;
                v.transform.localPosition = Vector3.zero;
                v.transform.localRotation = Quaternion.identity;
                FallingHook.HangDown(v.transform);
                visual = v.transform;
                baseScale = v.transform.localScale;
                if (b.InkMaterial != null) chain.sharedMaterial = b.InkMaterial;
            }
        }

        /// <summary>He tears at it: up to <paramref name="want"/> of its meat (what it had left).</summary>
        public float Eat(float want)
        {
            if (!CanFeed) return 0f;
            float got = Mathf.Min(want, Left);
            Left -= got;
            eatPulse = 1f;
            if (visual != null) visual.localScale = baseScale * Mathf.Lerp(0.45f, 1f, Left / Meat);
            return got;
        }

        public bool ReceiveHit(in DamageInfo info)
        {
            if (IsCut) return false;
            hits++;
            CombatFx.Burst(info.point, info.knockback.normalized, CombatFx.Crimson, 12, 3f);
            HitFlash.Flash(gameObject, HitFlash.Pale, HitFlash.FoeSeconds);
            if (hits >= CutHits)
            {
                IsCut = true;
                GameSound.Play(Cue.BossChain);
                GetComponent<Collider>().enabled = false;
            }
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var p = transform.position;
            if (IsCut)
            {
                // the chain parted: it drops to the floor and lies there, spoiled
                float g = float.NaN;
                if (Physics.Raycast(p + Vector3.up * 0.2f, Vector3.down, out var hit, 30f, ~0, QueryTriggerInteraction.Ignore)) g = hit.point.y;
                if (float.IsNaN(g) || p.y - 0.6f > g) { fall -= 25f * dt; p.y += fall * dt; transform.position = p; }
                else transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, 0f, 90f), 360f * dt);
                chain.enabled = false;
                return;
            }
            // it sways on its chain, jerked as he tears at it
            eatPulse = Mathf.MoveTowards(eatPulse, 0f, dt * 2f);
            float sway = Mathf.Sin(Time.time * 1.3f + rest.x) * 3f + Mathf.Sin(Time.time * 14f) * 6f * eatPulse;
            transform.rotation = Quaternion.Euler(0f, 0f, sway);
            chain.SetPosition(0, new Vector3(p.x, top, p.z));
            chain.SetPosition(1, p);
        }
    }
}
