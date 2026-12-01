using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// A throwing knife of the Jester's (v0.122): it flies straight. A held shield throws it back, and then it is
    /// the Jester it seeks. A decoy's knives are only shadows: they vanish on whatever they strike.
    /// </summary>
    public sealed class JesterKnife : MonoBehaviour
    {
        public const float Damage = 0.75f, BackDamage = 1.5f, HitRadius = 0.45f, Life = 3f;
        Vector3 velocity;
        Jester thrower;
        bool thrownBack, illusory;
        float age;
        public bool ThrownBack => thrownBack;

        public static JesterKnife Throw(Transform template, Vector3 from, Vector3 velocity, Jester thrower, bool illusory)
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
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.transform.localScale = new Vector3(0.05f, 0.3f, 0.02f);
            }
            go.name = illusory ? "JesterKnife (shadow)" : "JesterKnife";
            go.transform.position = from;
            var k = go.AddComponent<JesterKnife>();
            k.velocity = velocity; k.thrower = thrower; k.illusory = illusory;
            k.Point();
            return k;
        }

        void Point()
        {
            var mf = GetComponent<MeshFilter>();
            Vector3 axis = Vector3.up;
            if (mf != null && mf.sharedMesh != null)
            {
                var e = mf.sharedMesh.bounds.extents;
                int k = e.x >= e.y && e.x >= e.z ? 0 : (e.y >= e.z ? 1 : 2);
                axis = Vector3.zero; axis[k] = mf.sharedMesh.bounds.center[k] < 0f ? -1f : 1f;
            }
            transform.rotation = Quaternion.FromToRotation(axis, velocity.normalized);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            Vector3 p = transform.position, next = p + velocity * dt;
            if (!thrownBack)
            {
                var t = CombatTarget.Find();
                if (t.IsValid && t.IsAlive)
                {
                    Vector3 c = t.Position + Vector3.up * 0.9f - next; c.z = 0f;
                    HitZones.Circle(next, HitRadius, HitZones.Foe);
                    if (c.sqrMagnitude < HitRadius * HitRadius)
                    {
                        if (illusory) { CombatFx.Burst(next, Vector2.up, CombatFx.Ink, 8, 2f); Destroy(gameObject); return; }
                        int blocks = t.Health.BlockCount;
                        t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(Mathf.Sign(velocity.x) * 4f, 1.5f), point = next, kind = DamageKind.Slash, source = thrower != null ? thrower.gameObject : gameObject });
                        if (t.Health.BlockCount > blocks)
                        {
                            // turned by the shield: back the way it came, faster - at him
                            thrownBack = true;
                            // (straight at his chest: back along its own path it would sail over him, landed by now)
                            float speed = velocity.magnitude * 1.15f;
                            Vector3 home = thrower != null && !thrower.IsDead ? thrower.transform.position + Vector3.up * 1.3f - next : -velocity;
                            home.z = 0f;
                            velocity = (home.sqrMagnitude > 0.01f ? home.normalized : -velocity.normalized) * speed;
                            CombatFx.Burst(next, new Vector2(Mathf.Sign(velocity.x), 0.3f), CombatFx.Spark, 10, 4f);
                            GameSound.Play(Cue.Block);
                            Point();
                        }
                        else { Destroy(gameObject); return; }
                    }
                }
            }
            else
            {
                // thrown back: it finds the Jester - or one of his shadows
                foreach (var j in Jester.All)
                {
                    if (j == null || j.IsDead) continue;
                    Vector3 c = j.transform.position + Vector3.up * 1.3f - next; c.z = 0f;
                    if (c.sqrMagnitude < 0.6f * 0.6f)
                    {
                        j.ReceiveHit(new DamageInfo { amount = BackDamage, knockback = new Vector2(Mathf.Sign(velocity.x) * 5f, 2f), point = next, kind = DamageKind.Pierce, source = gameObject });
                        Destroy(gameObject);
                        return;
                    }
                }
            }
            if (Physics.Linecast(p, next, out var hit, ~0, QueryTriggerInteraction.Ignore)
                && (thrower == null || !hit.collider.transform.IsChildOf(thrower.transform)))
            {
                CombatFx.Burst(hit.point, hit.normal, CombatFx.Ink, 6, 2f);
                Destroy(gameObject);
                return;
            }
            transform.position = next;
            if (age > Life) Destroy(gameObject);
        }
    }

    /// <summary>
    /// The Jester's laugh (v0.122): the little head on his marotte cackles and a ring of sound runs out along the floor
    /// both ways. It strikes and stuns whoever stands on the floor as it passes - it is jumped over.
    /// </summary>
    public sealed class LaughRing : MonoBehaviour
    {
        public const float Speed = 8f, Reach = 11f, Damage = 0.5f, Stun = 0.8f, Height = 0.6f, Width = 0.45f;
        float floorY, travelled;
        bool struckLeft, struckRight, illusory;
        GameObject source;
        Transform left, right;

        public float Travelled => travelled;

        public static LaughRing Spawn(Vector3 at, float floorY, GameObject source, Material crimson, bool illusory = false)
        {
            var go = new GameObject("LaughRing");
            go.transform.position = new Vector3(at.x, floorY, at.z);
            var r = go.AddComponent<LaughRing>();
            r.floorY = floorY; r.source = source; r.illusory = illusory;   // (a shadow's: seen, harmless)
            r.left = r.Front(crimson); r.right = r.Front(crimson);
            return r;
        }

        /// <summary>One front of the ring: a low wall of crimson sparks, licking up as it runs (a particle stream, so
        /// it reads as sound and not as a solid thing).</summary>
        Transform Front(Material crimson)
        {
            var f = new GameObject("Front");
            f.transform.SetParent(transform, false);
            var ps = f.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 5f; main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.26f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.05f, 0.1f, 0.95f), new Color(0.45f, 0.02f, 0.05f, 0.8f));
            main.gravityModifier = -0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var em = ps.emission; em.rateOverTime = 480f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.15f, 0.1f, 0.5f);
            shape.position = new Vector3(0f, -Height * 0.45f, 0f);
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            var rr = f.GetComponent<ParticleSystemRenderer>();
            rr.sharedMaterial = CombatFx.BurstMaterial;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return f.transform;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            travelled += Speed * dt;
            var o = transform.position;
            left.position = new Vector3(o.x - travelled, floorY + Height * 0.5f, o.z);
            right.position = new Vector3(o.x + travelled, floorY + Height * 0.5f, o.z);
            var t = CombatTarget.Find();
            if (t.IsValid && t.IsAlive && !illusory)
            {
                Vector3 feet = t.Position;
                bool onFloor = feet.y < floorY + Height;
                if (!struckLeft) HitZones.Rect(new Vector3(left.position.x - Width, floorY - 1f, 0f), new Vector3(left.position.x + Width, floorY + Height, 0f), HitZones.Foe);
                if (!struckRight) HitZones.Rect(new Vector3(right.position.x - Width, floorY - 1f, 0f), new Vector3(right.position.x + Width, floorY + Height, 0f), HitZones.Foe);
                if (!struckLeft && onFloor && Mathf.Abs(feet.x - left.position.x) < Width) { struckLeft = true; Strike(t, -1f); }
                if (!struckRight && onFloor && Mathf.Abs(feet.x - right.position.x) < Width) { struckRight = true; Strike(t, 1f); }
            }
            if (travelled >= Reach)
            {
                // (the sparks already out die away where they are)
                foreach (var f in new[] { left, right })
                {
                    f.SetParent(null, true);
                    var ps = f.GetComponent<ParticleSystem>();
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    Destroy(f.gameObject, 0.6f);
                }
                Destroy(gameObject);
            }
        }

        void Strike(CombatTarget t, float dir)
        {
            t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(dir * 3f, 3f), point = t.Position, kind = DamageKind.Crush, source = source != null ? source : gameObject });
            var pc = t.Health.GetComponent<CrimsonVeil.Player.PlayerController>();
            if (pc != null) pc.Motor.ApplyKnockback(new Vector2(dir * 3f, 3f), Stun);   // (stunned by the din)
        }
    }

    /// <summary>
    /// The Jester's jack-in-the-box (v0.134): tossed to land at the hero's feet, it rattles while it winds itself up
    /// (<see cref="ArmTime"/>), then waits; whoever comes near it (<see cref="TriggerReach"/>) springs it - a grinning
    /// head on a spring shoots up and throws him into the air. One blow breaks it first.
    /// </summary>
    public sealed class JackInBox : MonoBehaviour, IDamageable
    {
        public const float Gravity = 20f, ArmTime = 0.7f, TriggerReach = 0.95f, PopReach = 1.1f, Damage = 1f, Life = 14f, Size = 0.34f;
        static readonly List<JackInBox> all = new List<JackInBox>();
        public static IReadOnlyList<JackInBox> All => all;

        public bool Landed { get; private set; }
        public bool Armed => Landed && armTimer >= ArmTime;
        public bool Popped { get; private set; }
        public bool Broken { get; private set; }

        Vector3 velocity;
        Jester thrower;
        float armTimer, life, popTime, rattle;
        Transform lid, spring, head;

        public static JackInBox Toss(Vector3 from, float toX, Jester thrower, Material crimson, Material ink)
        {
            var go = new GameObject("JackInBox");
            go.transform.position = from;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(Size * 1.6f, Size * 1.6f, Size * 2f);   // (generous: a blow finds it)
            col.center = new Vector3(0f, Size * 0.5f, 0f);
            var b = go.AddComponent<JackInBox>();
            b.thrower = thrower;
            Part(PrimitiveType.Cube, go.transform, new Vector3(0f, Size * 0.5f, 0f), new Vector3(Size, Size, Size), ink);
            for (int i = 0; i < 2; i++)    // crimson diamonds on its faces, a harlequin's box
            {
                var d = Part(PrimitiveType.Cube, go.transform, new Vector3(0f, Size * 0.5f, (i == 0 ? -1 : 1) * Size * 0.51f), new Vector3(Size * 0.5f, Size * 0.5f, 0.01f), crimson);
                d.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            Part(PrimitiveType.Cylinder, go.transform, new Vector3(Size * 0.6f, Size * 0.55f, 0f), new Vector3(0.04f, 0.06f, 0.04f), ink).localRotation = Quaternion.Euler(0f, 0f, 90f);   // the crank
            b.lid = Part(PrimitiveType.Cube, go.transform, new Vector3(0f, Size + 0.01f, 0f), new Vector3(Size * 1.06f, 0.03f, Size * 1.06f), crimson);
            b.spring = Part(PrimitiveType.Cylinder, go.transform, new Vector3(0f, Size, 0f), new Vector3(0.08f, 0.001f, 0.08f), crimson);
            b.head = Part(PrimitiveType.Sphere, go.transform, new Vector3(0f, Size * 0.6f, 0f), Vector3.one * 0.2f, ink);
            for (int sx = -1; sx <= 1; sx += 2)
                Part(PrimitiveType.Sphere, b.head, new Vector3(sx * 0.18f, 0.12f, -0.42f), Vector3.one * 0.18f, crimson);   // its grinning eyes
            b.spring.gameObject.SetActive(false);
            b.head.gameObject.SetActive(false);
            // its flight: an arc landing at the hero's feet
            float time = Mathf.Clamp(Mathf.Abs(toX - from.x) / 8f, 0.45f, 0.9f);
            float floorY = from.y - 1.5f;
            float bestFloor = float.MaxValue;   // (the floor under the hero, not the hero: the box aimed at his head flew past him)
            foreach (var rh in Physics.RaycastAll(new Vector3(toX, from.y + 1f, from.z), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore))
                if (rh.distance < bestFloor && CreatureMotion.IsObstacle(rh.collider, thrower != null ? thrower.transform : null)) { bestFloor = rh.distance; floorY = rh.point.y; }
            b.velocity = new Vector3((toX - from.x) / time, (floorY - from.y + 0.5f * Gravity * time * time) / time, 0f);
            return b;
        }

        static Transform Part(PrimitiveType type, Transform parent, Vector3 at, Vector3 size, Material m)
        {
            var p = GameObject.CreatePrimitive(type);
            Object.Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = at;
            p.transform.localScale = size;
            var r = p.GetComponent<Renderer>();
            if (m != null) r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p.transform;
        }

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        /// <summary>A blow breaks it (sprung or not).</summary>
        public bool ReceiveHit(in DamageInfo info)
        {
            if (Broken) return false;
            Break();
            return true;
        }

        void Break()
        {
            Broken = true;
            CombatFx.Burst(transform.position + Vector3.up * Size * 0.5f, Vector2.up, CombatFx.Ink, 18, 3.5f);
            CombatFx.Burst(transform.position + Vector3.up * Size * 0.5f, Vector2.up, CombatFx.Crimson, 8, 3f);
            GameSound.Play(Cue.Block, 0.6f);
            Destroy(gameObject);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Broken) return;
            life += dt;
            if (!Landed)
            {
                velocity.y -= Gravity * dt;
                Vector3 p = transform.position, next = p + velocity * dt;
                // (the level stops it - not the hero or a creature: landing on his head it sat out of his reach)
                Vector3 step = next - (p + Vector3.up * 0.05f);
                RaycastHit hit = default;
                bool struck = false;
                float best = float.MaxValue;
                foreach (var rh in Physics.RaycastAll(p + Vector3.up * 0.05f, step.normalized, step.magnitude, ~0, QueryTriggerInteraction.Ignore))
                    if (rh.distance < best && CreatureMotion.IsObstacle(rh.collider, thrower != null ? thrower.transform : null)) { best = rh.distance; hit = rh; struck = true; }
                if (struck)
                {
                    next = hit.point;
                    if (hit.normal.y > 0.5f) { Landed = true; GameSound.Play(Cue.Land, 0.5f); }
                    else velocity.x = 0f;
                }
                transform.position = next;
                if (life > 3f && !Landed) Landed = true;
                return;
            }
            if (!Popped)
            {
                armTimer += dt;
                // winding itself up: it rattles and jingles (the warning)
                if (armTimer < ArmTime)
                {
                    rattle += dt;
                    lid.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(rattle * 60f) * 6f);
                    if (rattle > 0.25f) { rattle = 0f; GameSound.Play(Cue.Bells, 0.3f); }
                }
                else lid.localRotation = Quaternion.identity;
                var t = CombatTarget.Find();
                if (Armed && t.IsValid && t.IsAlive)
                {
                    Vector3 d = t.Position - transform.position;
                    if (Mathf.Abs(d.x) < TriggerReach && d.y > -0.5f && d.y < 1.5f) Pop(t);
                }
                if (life > Life) Break();
                return;
            }
            // sprung: the head shoots up on its spring, wobbles, then the box falls apart
            popTime += dt;
            float u = Mathf.Clamp01(popTime / 0.12f);
            float h = 1.1f * u + 0.08f * Mathf.Sin(popTime * 30f) * Mathf.Exp(-5f * popTime);
            spring.localScale = new Vector3(0.08f, h * 0.5f, 0.08f);
            spring.localPosition = new Vector3(0f, Size + h * 0.5f, 0f);
            head.localPosition = new Vector3(0f, Size + h + 0.08f, 0f);
            if (popTime > 1.4f) Break();
        }

        void Pop(CombatTarget t)
        {
            Popped = true;
            lid.localRotation = Quaternion.Euler(0f, 0f, 110f);
            lid.localPosition = new Vector3(-Size * 0.5f, Size + 0.1f, 0f);
            spring.gameObject.SetActive(true);
            head.gameObject.SetActive(true);
            GameSound.Play(Cue.JackInBox);
            CombatFx.Burst(transform.position + Vector3.up * Size, Vector2.up, CombatFx.Crimson, 16, 5f);
            Vector3 d = t.Position - transform.position;
            HitZones.Rect(transform.position + new Vector3(-PopReach, -1f, 0f), transform.position + new Vector3(PopReach, 1.6f, 0f), HitZones.Foe);
            if (Mathf.Abs(d.x) < PopReach && d.y < 1.6f)
            {
                float side = d.x >= 0f ? 1f : -1f;
                t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(side * 4f, 10f), point = transform.position + Vector3.up * Size, kind = DamageKind.Crush, source = thrower != null ? thrower.gameObject : gameObject });
                var pc = t.Health.GetComponent<CrimsonVeil.Player.PlayerController>();
                if (pc != null) pc.Motor.ApplyKnockback(new Vector2(side * 4f, 10f), 0.5f);   // (flung up into the air)
            }
        }
    }

    /// <summary>
    /// The dark of the Jester's last phase (v0.134): the light goes out but for a ring round the hero; beyond it only
    /// the Jester's eyes glow (and his shadows' - which is he?), and his bells are heard. It lifts when he falls.
    /// </summary>
    public sealed class JesterDark : MonoBehaviour
    {
        public const float Darkness = 0.88f, FadeIn = 1.6f, FadeOut = 1.2f, LightRadius = 3.2f;
        public static JesterDark Current { get; private set; }
        public float Level { get; private set; }
        bool lifting;
        UnityEngine.UI.RawImage veil;
        readonly List<(Jester j, RectTransform l, RectTransform r)> eyes = new List<(Jester, RectTransform, RectTransform)>();
        Canvas canvas;
        static Texture2D hole, dot;

        public static JesterDark Begin()
        {
            if (Current != null) { Current.lifting = false; return Current; }
            var go = new GameObject("JesterDark");
            Current = go.AddComponent<JesterDark>();
            return Current;
        }

        /// <summary>The light comes back (he fell).</summary>
        public static void Lift() { if (Current != null) Current.lifting = true; }

        void Awake()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;   // (under the HUD's 50: the hero's scarf and life stay readable)
            if (hole == null) hole = MakeHole(256);
            if (dot == null) dot = MakeDot(64);
            var v = new GameObject("Dark", typeof(RectTransform));
            v.transform.SetParent(transform, false);
            veil = v.AddComponent<UnityEngine.UI.RawImage>();
            veil.texture = hole;
            veil.raycastTarget = false;
            veil.color = new Color(0f, 0f, 0f, 0f);
            var rt = (RectTransform)v.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        static Texture2D MakeHole(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) * 6f;   // (the light's ring is a sixth of the image: the rest is dark to its edges)
                    t.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, (r - 0.55f) / 0.6f)));
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeDot(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    t.SetPixel(x, y, new Color(1f, 0.06f, 0.06f, a * a));
                }
            t.Apply();
            return t;
        }

        RectTransform Eye()
        {
            var e = new GameObject("Eye", typeof(RectTransform));
            e.transform.SetParent(transform, false);
            var img = e.AddComponent<UnityEngine.UI.RawImage>();
            img.texture = dot;
            img.raycastTarget = false;
            var rt = (RectTransform)e.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = new Vector2(22f, 14f);
            return rt;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Level = Mathf.MoveTowards(Level, lifting ? 0f : 1f, dt / (lifting ? FadeOut : FadeIn));
            if (lifting && Level <= 0f) { Destroy(gameObject); return; }
            var cam = Camera.main;
            var t = CombatTarget.Find();
            if (cam == null) return;
            float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            Vector3 heroAt = t.IsValid ? t.Position + Vector3.up * 1f : cam.transform.position + cam.transform.forward * 10f;
            Vector3 c = cam.WorldToScreenPoint(heroAt);
            Vector3 edge = cam.WorldToScreenPoint(heroAt + cam.transform.right * LightRadius);
            float ring = Mathf.Max(40f, (edge - c).magnitude);
            var rt = veil.rectTransform;
            rt.anchoredPosition = new Vector2(c.x, c.y) / scale;
            float size = ring * 12f / 0.85f / scale;   // (the ring sits at 0.85/6 of the half-image)
            rt.sizeDelta = new Vector2(size, size);
            veil.color = new Color(0f, 0f, 0f, Darkness * Level);
            // the eyes of every Jester glow through the dark
            for (int i = eyes.Count - 1; i >= 0; i--)
                if (eyes[i].j == null || eyes[i].j.IsDead) { Destroy(eyes[i].l.gameObject); Destroy(eyes[i].r.gameObject); eyes.RemoveAt(i); }
            foreach (var j in Jester.All)
            {
                if (j == null || j.IsDead) continue;
                bool known = false;
                foreach (var e in eyes) if (e.j == j) { known = true; break; }
                if (!known) eyes.Add((j, Eye(), Eye()));
            }
            foreach (var e in eyes)
            {
                Vector3 head = e.j.transform.position + new Vector3(e.j.Facing * 0.12f, 2.32f + e.j.Airborne, 0f);
                for (int k = 0; k < 2; k++)
                {
                    var eye = k == 0 ? e.l : e.r;
                    Vector3 sp = cam.WorldToScreenPoint(head + new Vector3(0f, 0f, (k == 0 ? -1f : 1f) * 0.05f) + cam.transform.right * ((k == 0 ? -1f : 1f) * 0.06f));
                    eye.anchoredPosition = new Vector2(sp.x, sp.y) / scale;
                    eye.GetComponent<UnityEngine.UI.RawImage>().color = new Color(1f, 1f, 1f, Level * (0.75f + 0.25f * Mathf.Sin(Time.time * 7f + k)));
                }
            }
        }
    }
}
