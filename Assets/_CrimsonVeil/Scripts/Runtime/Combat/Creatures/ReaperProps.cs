using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Reaper's hourglass turned (v0.148): for a while time runs slow for the hero - he moves at
    /// <see cref="Pace"/> of his speed (the hero's motor reads it, as it reads the Plague Doctor's miasma).
    /// </summary>
    public static class ReaperTime
    {
        static float until = -1f, pace = 1f;
        /// <summary>No slow lasts this long (s): an end further ahead is a time left over from an earlier play.</summary>
        const float Longest = 60f;

        /// <summary>How fast the hero moves now (1: time runs as ever).</summary>
        public static float Pace => Slowed ? pace : 1f;
        /// <summary>(v0.254.0) Not a time left over: the editor keeps statics from one play to the next, and a slow
        /// whose end lay far ahead of the new play's clock slowed the hero for all of it - 31 tests of a whole PlayMode
        /// run failed at 0.45 of his speed after a run of clips had been cancelled 55 minutes in.</summary>
        public static bool Slowed => Time.time < until && until - Time.time < Longest;

        /// <summary>A new play starts with time running as ever.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Clear();

        /// <summary>(v0.248.0) Slowed already (the hourglass turned, the sand of it poured on him), it runs on as long as
        /// the longer of the two and as slow as the slower.</summary>
        public static void Slow(float seconds, float to)
        {
            to = Mathf.Clamp(to, 0.1f, 1f);
            bool slowed = Slowed;
            pace = slowed ? Mathf.Min(pace, to) : to;
            until = slowed ? Mathf.Max(until, Time.time + seconds) : Time.time + seconds;
        }

        public static void Clear() { until = -1f; pace = 1f; }
    }

    /// <summary>
    /// The Reaper's hook (v0.148): the scythe's point reached out over the floor at the hero; caught, he is dragged in to
    /// the Reaper. A blow on the hook's head knocks it off - and leaves the Reaper open (<see cref="Reaper.HookKnockedOff"/>).
    /// </summary>
    public sealed class ReaperHook : MonoBehaviour, IDamageable
    {
        public const float Speed = 18f, Reach = 10f, CatchRadius = 0.85f, Pull = 15f, Retract = 0.25f;
        static readonly List<ReaperHook> all = new List<ReaperHook>();
        public static IReadOnlyList<ReaperHook> All => all;

        public bool Caught { get; private set; }
        public bool KnockedOff { get; private set; }
        public bool Done { get; private set; }

        Reaper owner;
        Vector3 dir, head, from;
        float out_, back = -1f;
        LineRenderer line;
        Transform tip;

        public static ReaperHook Cast(Reaper owner, Vector3 from, Vector3 to, Material material)
        {
            var go = new GameObject("ReaperHook");
            var h = go.AddComponent<ReaperHook>();
            h.owner = owner;
            // (cast from where it runs out of him each frame: aimed from the raised hand, it passed under the hero)
            if (owner != null) from = Origin(owner);
            h.from = from;
            h.head = from;
            Vector3 d = to - from; d.z = 0f;
            h.dir = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.right;
            h.line = go.AddComponent<LineRenderer>();
            h.line.positionCount = 2;
            h.line.widthMultiplier = 0.05f;
            h.line.useWorldSpace = true;
            h.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material != null) h.line.sharedMaterial = material;
            var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tip.name = "HookHead";
            Destroy(tip.GetComponent<Collider>());
            tip.transform.SetParent(go.transform, false);
            tip.transform.localScale = new Vector3(0.28f, 0.14f, 0.14f);
            if (material != null) tip.GetComponent<Renderer>().sharedMaterial = material;
            h.tip = tip.transform;
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.4f;
            go.transform.position = from;
            return h;
        }

        static Vector3 Origin(Reaper owner) => owner.transform.position + new Vector3(owner.Facing * 0.7f, 1.7f, 0f);

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public bool ReceiveHit(in DamageInfo info)
        {
            if (Done || back >= 0f) return false;
            KnockedOff = true;
            back = 0f;
            CombatFx.Burst(head, Vector2.up, CombatFx.Spark, 20, 5f);
            GameSound.Play(Cue.Parry);
            if (owner != null) owner.HookKnockedOff();
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (owner != null && !owner.IsDead) from = Origin(owner);
            if (back < 0f)
            {
                out_ += Speed * dt;
                head = from + dir * Mathf.Min(out_, Reach);
                var t = CombatTarget.Find();
                if (t.IsValid && t.IsAlive)
                {
                    Vector3 c = t.Position + Vector3.up * 0.9f - head; c.z = 0f;
                    if (c.sqrMagnitude < CatchRadius * CatchRadius)
                    {
                        // caught: dragged in to him
                        Caught = true;
                        float side = owner != null ? Mathf.Sign(owner.transform.position.x - t.Position.x) : -dir.x;
                        var pc = t.Health.GetComponent<CrimsonVeil.Player.PlayerController>();
                        if (pc != null && pc.Motor != null) pc.Motor.ApplyKnockback(new Vector2(side * Pull, 4f), 0.35f);
                        CombatFx.Burst(head, Vector2.up, CombatFx.Crimson, 16, 3f);
                        GameSound.Play(Cue.ScytheHook);
                        back = 0f;
                    }
                }
                if (out_ >= Reach) back = 0f;
            }
            else
            {
                back += dt;
                head = Vector3.Lerp(head, from, Mathf.Clamp01(back / Retract));
                if (back >= Retract) { Done = true; Destroy(gameObject); }
            }
            transform.position = head;
            if (tip != null)
            {
                tip.position = head;
                tip.rotation = Quaternion.FromToRotation(Vector3.right, dir);
            }
            line.SetPosition(0, from);
            line.SetPosition(1, head);
        }
    }

    /// <summary>
    /// The scythe thrown (v0.148, the Reaper's second phase): it spins out over the floor past where the hero stood and
    /// comes back to his hand like a sickle - striking on the way out and on the way back.
    /// </summary>
    public sealed class ThrownScythe : MonoBehaviour
    {
        public const float Speed = 13f, Overshoot = 1.6f, HitRadius = 0.95f, Damage = 1f, Longest = 4f;
        static readonly List<ThrownScythe> all = new List<ThrownScythe>();
        public static IReadOnlyList<ThrownScythe> All => all;

        public bool Caught { get; private set; }
        public int Strikes { get; private set; }

        Reaper owner;
        float turnX, y, age;
        int dir;
        bool returning, struckOut, struckBack;

        public static ThrownScythe Fling(Reaper owner, Transform scythe, Vector3 from, float targetX, float y)
        {
            var go = new GameObject("ThrownScythe");
            go.transform.position = from;
            var s = go.AddComponent<ThrownScythe>();
            s.owner = owner;
            s.dir = targetX >= from.x ? 1 : -1;
            s.turnX = targetX + s.dir * Overshoot;
            s.y = y;
            if (scythe != null)
            {
                var v = Instantiate(scythe.gameObject, go.transform);
                v.SetActive(true);
                v.transform.localScale = scythe.lossyScale;
                // spun about its middle: the snath across, the blade outwards
                v.transform.localPosition = Vector3.zero;
                v.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            GameSound.Play(Cue.ScytheSwing, 0.8f);
            return s;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            var p = transform.position;
            if (!returning)
            {
                p.x += dir * Speed * dt;
                p.y = Mathf.MoveTowards(p.y, y, 6f * dt);
                if ((p.x - turnX) * dir >= 0f) returning = true;
            }
            else
            {
                Vector3 home = owner != null && !owner.IsDead ? owner.transform.position + new Vector3(owner.Facing * 0.6f, 1.6f, 0f) : p;
                p = Vector3.MoveTowards(p, home, Speed * dt);
                if ((p - home).sqrMagnitude < 0.36f || owner == null || owner.IsDead) { Caught = true; Destroy(gameObject); }
            }
            if (age > Longest) { Caught = true; Destroy(gameObject); }
            transform.position = p;
            transform.Rotate(0f, 0f, -dir * 900f * dt, Space.Self);
            // it strikes once going out, once coming back
            var t = CombatTarget.Find();
            if (t.IsValid && t.IsAlive && !(returning ? struckBack : struckOut))
            {
                Vector3 c = t.Position + Vector3.up * 0.9f - p; c.z = 0f;
                HitZones.Circle(p, HitRadius, HitZones.Foe);
                if (c.sqrMagnitude < HitRadius * HitRadius)
                {
                    if (returning) struckBack = true; else struckOut = true;
                    Strikes++;
                    t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2((returning ? -dir : dir) * 7f, 4f), point = p, kind = DamageKind.Slash, source = owner != null ? owner.gameObject : gameObject });
                }
            }
        }
    }
}
