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
        bool struckLeft, struckRight;
        GameObject source;
        Transform left, right;

        public float Travelled => travelled;

        public static LaughRing Spawn(Vector3 at, float floorY, GameObject source, Material crimson)
        {
            var go = new GameObject("LaughRing");
            go.transform.position = new Vector3(at.x, floorY, at.z);
            var r = go.AddComponent<LaughRing>();
            r.floorY = floorY; r.source = source;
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
            if (t.IsValid && t.IsAlive)
            {
                Vector3 feet = t.Position;
                bool onFloor = feet.y < floorY + Height;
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
}
