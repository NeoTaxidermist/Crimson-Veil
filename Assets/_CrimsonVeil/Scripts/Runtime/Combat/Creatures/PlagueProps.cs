using System.Collections.Generic;
using CrimsonVeil.Veil;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Plague Doctor's miasma (v0.120): a slow cloud of dark crimson swung out of his censer. In it the hero's scarf
    /// withers (<see cref="Drain"/> of its strength a second) and he wades (<see cref="Pace"/> of his speed). A blow of
    /// the whip or the shield scatters it - a blade or an arrow passes through (<see cref="IArrowTransparent"/>).
    /// </summary>
    public sealed class MiasmaCloud : MonoBehaviour, IDamageable, IArrowTransparent
    {
        public const float HalfWidth = 2.6f, Height = 2.8f, Life = 5f, Drain = 0.3f, Pace = 0.55f;
        static readonly List<MiasmaCloud> all = new List<MiasmaCloud>();
        public static IReadOnlyList<MiasmaCloud> All => all;
        public bool Scattered { get; private set; }
        float age, halfWidth = HalfWidth, life = Life, drain = Drain, pace = Pace;
        bool scatterable = true;
        /// <summary>The whole hall (the Plague Doctor's last phase, v0.122): it lasts, no blow scatters it, it weighs less.</summary>
        public bool IsHall => !scatterable;
        ParticleSystem ps;

        /// <summary>
        /// The Plague Doctor's last phase (v0.122): his miasma drowns the whole hall - dark, lasting until he falls, too
        /// much for any blow to scatter; lighter than his clouds (a slower wither, a lighter wade), but there is no
        /// stepping out of it.
        /// </summary>
        public static MiasmaCloud SpawnHall(Vector3 floorCentre, float halfWidth)
        {
            var c = Spawn(floorCentre, halfWidth, 9999f, dense: true);
            c.scatterable = false;
            c.drain = 0.08f;
            c.pace = 0.8f;
            return c;
        }

        public static MiasmaCloud Spawn(Vector3 floorCentre, float halfWidth = HalfWidth, float life = Life, bool dense = false)
        {
            var go = new GameObject("Miasma");
            go.transform.position = floorCentre;
            var c = go.AddComponent<MiasmaCloud>();
            c.halfWidth = halfWidth;
            c.life = life;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, Height * 0.5f, 0f);
            box.size = new Vector3(halfWidth * 2f, Height, 2f);
            c.MakeMist(dense);
            return c;
        }

        void MakeMist(bool dense = false)
        {
            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = life;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            // (dark crimson, not grey: read as his plague against the pale mist and the black rock alike)
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 0.03f, 0.08f, 0.38f), new Color(0.3f, 0.01f, 0.05f, 0.46f));
            main.gravityModifier = -0.02f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = dense ? 520 : 160;   // (the hall's: few, big, slow - it stands over the whole fight)
            if (dense)
            {
                main.loop = true;
                main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4f);
                main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.02f, 0.05f, 0.42f), new Color(0.12f, 0.01f, 0.03f, 0.55f));
            }
            var em = ps.emission;
            em.rateOverTime = dense ? 120f : 30f * halfWidth / HalfWidth;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(dense ? 260 : Mathf.RoundToInt(30 * halfWidth / HalfWidth))) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(halfWidth * 1.7f, 1.4f, 0.8f);
            shape.position = new Vector3(0f, 1.1f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.3f));
            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = CombatFx.BurstMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sortingFudge = 2f;
            ps.Play();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Is <paramref name="chest"/> inside the cloud.</summary>
        public bool Holds(Vector3 chest)
        {
            if (Scattered) return false;
            var p = transform.position;
            return Mathf.Abs(chest.x - p.x) < halfWidth && chest.y > p.y - 0.3f && chest.y < p.y + Height;
        }

        /// <summary>How fast the hero can run with his chest at <paramref name="chest"/> (1 outside any cloud).</summary>
        public static float PaceAt(Vector3 chest)
        {
            float least = MiasmaTide.PaceAt(chest);   // (v0.239.0: and the strips of his tide)
            for (int i = 0; i < all.Count; i++) if (all[i].Holds(chest)) least = Mathf.Min(least, all[i].pace);
            return least;
        }

        /// <summary>The whip's lash or the shield's swing scatters it; anything else passes through.</summary>
        public bool ReceiveHit(in DamageInfo info)
        {
            if (Scattered || !scatterable || (info.kind != DamageKind.Lash && info.kind != DamageKind.Bash)) return false;
            Scatter();
            return true;
        }

        public void Scatter()
        {
            if (Scattered) return;
            Scattered = true;
            GetComponent<Collider>().enabled = false;
            if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            CombatFx.Burst(transform.position + Vector3.up * 1.3f, Vector2.up, new Color(0.3f, 0.03f, 0.05f, 0.6f), 24, 5f);
            Destroy(gameObject, 1.2f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (!Scattered)
            {
                var t = CombatTarget.Find();
                if (t.IsValid && t.IsAlive && Holds(t.Position + Vector3.up * 0.9f))
                {
                    var veil = t.Health.GetComponent<VeilController>();
                    if (veil != null) veil.Charge.Drain(drain, dt);
                }
            }
            if (age >= life && !Scattered) { Scattered = true; GetComponent<Collider>().enabled = false; Destroy(gameObject, 2.7f); }
        }
    }

    /// <summary>
    /// A vial of the Plague Doctor's crimson (v0.120), thrown in an arc: where it breaks it leaves a pool of poison
    /// (<see cref="PlaguePool"/>). An arrow (or a blade) breaks it in the air - over him, it is he who is splashed.
    /// </summary>
    public sealed class PlagueVial : MonoBehaviour, IDamageable
    {
        public const float Gravity = 20f, HitRadius = 0.5f, SplashOnHim = 1.8f, SplashDamage = 1.5f;
        Vector3 velocity;
        PlagueDoctor thrower;
        Material crimson;
        public bool Broken { get; private set; }
        float life;

        public static Vector3 Aim(Vector3 from, Vector3 to, float time)
        {
            Vector3 d = to - from;
            return new Vector3(d.x / time, (d.y + 0.5f * Gravity * time * time) / time, 0f);
        }

        public static PlagueVial Throw(Vector3 from, Vector3 velocity, PlagueDoctor thrower, Material crimson)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "PlagueVial";
            go.transform.position = from;
            go.transform.localScale = new Vector3(0.1f, 0.11f, 0.1f);
            var col = go.GetComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.radius = 2.5f;   // (in its own scale: some 0.25 m, so an arrow finds it)
            var r = go.GetComponent<Renderer>();
            if (crimson != null) r.sharedMaterial = crimson;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var v = go.AddComponent<PlagueVial>();
            v.velocity = velocity; v.thrower = thrower; v.crimson = crimson;
            return v;
        }

        public bool ReceiveHit(in DamageInfo info)
        {
            if (Broken) return false;
            Break(transform.position);
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Broken) return;
            life += dt;
            velocity.y -= Gravity * dt;
            Vector3 p = transform.position, next = p + velocity * dt;
            transform.Rotate(new Vector3(0f, 0f, 720f * dt), Space.World);
            var t = CombatTarget.Find();
            if (t.IsValid && t.IsAlive)
            {
                Vector3 c = t.Position + Vector3.up * 0.9f - next; c.z = 0f;
                if (c.sqrMagnitude < HitRadius * HitRadius) { Break(next); return; }
            }
            if (Physics.Linecast(p, next, out var hit, ~0, QueryTriggerInteraction.Ignore)
                && (thrower == null || !hit.collider.transform.IsChildOf(thrower.transform)))
            {
                Break(hit.point);
                return;
            }
            transform.position = next;
            if (life > 4f) Destroy(gameObject);
        }

        void Break(Vector3 at)
        {
            Broken = true;
            CombatFx.Burst(at, Vector2.up, CombatFx.Crimson, 20, 4f);
            GameSound.Play(Cue.VialBreak);
            // broken over him (shot down in the air near him): it is he who is splashed
            if (thrower != null && !thrower.IsDead)
            {
                Vector3 d = thrower.transform.position + Vector3.up * 1.4f - at; d.z = 0f;
                if (d.magnitude < SplashOnHim)
                    thrower.ReceiveHit(new DamageInfo { amount = SplashDamage, point = at, kind = DamageKind.Poison, source = gameObject });
            }
            if (Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var floor, 8f, ~0, QueryTriggerInteraction.Ignore))
                PlaguePool.Spill(floor.point, crimson, thrower != null ? thrower.gameObject : null);
            Destroy(gameObject);
        }
    }

    /// <summary>A pool of poison on the floor (v0.120): it eats at whoever stands in it, the shield is no help.</summary>
    public sealed class PlaguePool : MonoBehaviour
    {
        public const float HalfWidth = 1.2f, Life = 3f, Tick = 0.7f, Damage = 0.5f;
        static readonly List<PlaguePool> all = new List<PlaguePool>();
        public static IReadOnlyList<PlaguePool> All => all;
        float age, tick;
        GameObject source;

        public static PlaguePool Spill(Vector3 at, Material material, GameObject source)
        {
            var go = new GameObject("PlaguePool");
            go.transform.position = at + Vector3.up * 0.006f;
            var rng = new System.Random(Mathf.RoundToInt(at.x * 131f));
            for (int i = 0; i < 5; i++)
            {
                var blot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(blot.GetComponent<Collider>());
                blot.transform.SetParent(go.transform, false);
                float f = (float)rng.NextDouble(), g = (float)rng.NextDouble();
                float size = i == 0 ? 1.6f : 0.3f + 0.5f * f;
                blot.transform.localPosition = new Vector3(i == 0 ? 0f : (g * 2f - 1f) * (HalfWidth - size * 0.4f), 0.002f * i, (f - 0.5f) * 0.4f);
                blot.transform.localScale = new Vector3(size, 0.025f, size * 0.6f);
                var r = blot.GetComponent<Renderer>();
                if (material != null) r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var p = go.AddComponent<PlaguePool>();
            p.source = source;
            return p;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public bool Holds(Vector3 feet)
        {
            var p = transform.position;
            return Mathf.Abs(feet.x - p.x) < HalfWidth && Mathf.Abs(feet.y - p.y) < 0.5f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt; tick -= dt;
            var t = CombatTarget.Find();
            { var hp = transform.position; HitZones.Rect(hp + new Vector3(-HalfWidth, -0.5f, 0f), hp + new Vector3(HalfWidth, 0.5f, 0f), HitZones.Foe); }
            if (tick <= 0f && t.IsValid && t.IsAlive && Holds(t.Position))
            {
                tick = Tick;
                t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, point = t.Position, kind = DamageKind.Poison, source = source != null ? source : gameObject });
            }
            if (Random.value < dt * 4f)   // it bubbles
                CombatFx.Burst(transform.position + new Vector3(Random.Range(-HalfWidth, HalfWidth) * 0.8f, 0.05f, 0f), Vector2.up, new Color(0.45f, 0.02f, 0.05f, 0.7f), 2, 1.2f);
            float left = Life - age;
            if (left < 0.6f) transform.localScale = new Vector3(Mathf.Max(0.05f, left / 0.6f), 1f, Mathf.Max(0.05f, left / 0.6f));
            if (left <= 0f) Destroy(gameObject);
        }
    }
}
