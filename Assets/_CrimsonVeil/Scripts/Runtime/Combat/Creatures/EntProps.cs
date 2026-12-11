using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Ent's root (v0.141): the floor cracks where the hero stood (ink spurting, the telegraph), and after
    /// <see cref="Warning"/> s a root spike bursts out there, throwing up whoever is on it.
    /// (v0.245.0) No longer under the hero: one great root where the Ent drove its arms into the earth, its waves of roots
    /// (<see cref="RootSurge"/>) running out from it.
    /// </summary>
    public sealed class RootSpike : MonoBehaviour
    {
        public const float Warning = ArenaWaves.Warning, Rise = 0.12f, Stand = 0.8f, Sink = 0.4f, HalfWidth = 0.75f, Height = 3.4f;
        static readonly List<RootSpike> all = new List<RootSpike>();
        public static IReadOnlyList<RootSpike> All => all;

        public bool Burst { get; private set; }
        public bool Struck { get; private set; }
        public float X => x;

        float x, floorY, age, damage, delay;
        GameObject thrower;
        Transform visual;

        public static RootSpike Raise(float atX, float heroY, Transform template, GameObject thrower, float damage, float extraDelay = 0f)
        {
            var go = new GameObject("RootSpike");
            var r = go.AddComponent<RootSpike>();
            r.x = atX; r.thrower = thrower; r.damage = damage; r.delay = extraDelay;
            r.floorY = Floor(atX, heroY + 1f, heroY);
            go.transform.position = new Vector3(atX, r.floorY, 0f);
            if (template != null)
            {
                var v = Instantiate(template.gameObject, go.transform);
                v.SetActive(false);
                v.transform.localScale = template.lossyScale;   // (the model's own size: the Ent is built 1.6x, its spike with it)
                v.transform.localPosition = Vector3.zero;
                // standing up along its length, whatever axes the import gave it (pointed down, then turned over)
                FallingHook.HangDown(v.transform);
                v.transform.rotation = Quaternion.AngleAxis(180f, Vector3.forward) * v.transform.rotation;
                r.visual = v.transform;
            }
            CombatFx.Telegraph(new Vector3(atX, r.floorY + 0.3f, 0f));
            return r;
        }

        static float Floor(float x, float fromY, float fallback)
        {
            float best = float.MaxValue, y = fallback;
            foreach (var h in Physics.RaycastAll(new Vector3(x, fromY, 0f), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                if (CreatureMotion.IsObstacle(h.collider, null) && h.distance < best) { best = h.distance; y = h.point.y; }
            return y;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>(v0.245.0) Its Ent fell: the root that has not burst never does.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null && all[i].thrower == thrower && !all[i].Burst) Destroy(all[i].gameObject);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            float t = age - delay;
            if (t < 0f) return;
            if (t < Warning)
            {
                // the cracking floor: ink spurting from it, ever more
                if (Random.value < dt * (6f + 20f * t)) CombatFx.Burst(new Vector3(x + (Random.value - 0.5f) * 0.8f, floorY + 0.05f, 0f), Vector2.up, CombatFx.Ink, 3, 2f);
                return;
            }
            if (!Burst)
            {
                Burst = true;
                if (visual != null) visual.gameObject.SetActive(true);
                CombatFx.Shake(0.4f);
                CombatFx.Burst(new Vector3(x, floorY + 0.1f, 0f), Vector2.up, CombatFx.Ink, 34, 6f);
                GameSound.Play(Cue.RootBurst);
            }
            float u = t - Warning;
            float h = u < Rise ? u / Rise : (u < Rise + Stand ? 1f : 1f - (u - Rise - Stand) / Sink);
            if (visual != null) visual.localPosition = new Vector3(0f, -Height * (1f - Mathf.Clamp01(h)), 0f);   // (out of the floor and back into it)
            if (!Struck && u < Rise + 0.2f)
            {
                var tg = CombatTarget.Find();
                HitZones.Rect(new Vector3(x - HalfWidth, floorY - 0.5f, 0f), new Vector3(x + HalfWidth, floorY + Height * Mathf.Max(h, 0.5f), 0f), HitZones.Foe);
                if (tg.IsValid && tg.IsAlive && Mathf.Abs(tg.Position.x - x) < HalfWidth && tg.Position.y < floorY + Height * Mathf.Max(h, 0.5f) && tg.Position.y > floorY - 0.5f)
                {
                    Struck = true;
                    tg.Damageable.ReceiveHit(new DamageInfo { amount = damage, knockback = new Vector2(Mathf.Sign(tg.Position.x - x + 0.01f) * 4f, 13f),
                                                              point = new Vector3(x, floorY + 0.8f, 0f), kind = DamageKind.Crush, source = thrower });
                }
            }
            if (u > Rise + Stand + Sink) Destroy(gameObject);
        }
    }

    /// <summary>A hanged man torn off the Ent's bough and flung at the hero (v0.141): flies on its arc, strikes once,
    /// lies a while and is gone.</summary>
    public sealed class ThrownBody : MonoBehaviour
    {
        public const float Gravity = 20f, FlightTime = 0.75f, Damage = 1f, HitRadius = 0.7f, LieFor = 3f;
        static readonly List<ThrownBody> all = new List<ThrownBody>();
        public static IReadOnlyList<ThrownBody> All => all;
        public bool Landed { get; private set; }
        public bool Struck { get; private set; }

        Vector3 vel;
        float lying, spin;
        GameObject thrower;

        public static ThrownBody Fling(Transform body, Vector3 from, Vector3 to, GameObject thrower)
        {
            var go = new GameObject("ThrownBody");
            go.transform.position = from;
            var b = go.AddComponent<ThrownBody>();
            b.thrower = thrower;
            // the body's look, cloned (its renderers only)
            var vis = CreatureParts.Find(body, "Visual");
            if (vis != null)
            {
                var v = Instantiate(vis.gameObject, go.transform);
                foreach (var c in v.GetComponentsInChildren<Component>(true))
                    if (!(c is Transform) && !(c is Renderer) && !(c is MeshFilter)) Destroy(c);
                v.transform.localPosition = new Vector3(0f, -0.9f, 0f);
                v.transform.localRotation = Quaternion.identity;
            }
            Vector3 d = to - from; d.z = 0f;
            b.vel = new Vector3(d.x / FlightTime, d.y / FlightTime + 0.5f * Gravity * FlightTime, 0f);
            b.spin = -Mathf.Sign(d.x) * 420f;
            return b;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Landed) { lying += dt; if (lying > LieFor) Destroy(gameObject); return; }
            vel.y -= Gravity * dt;
            var p = transform.position;
            var next = p + vel * dt;
            transform.Rotate(0f, 0f, spin * dt);
            if (!Struck)
            {
                var t = CombatTarget.Find();
                if (t.IsValid && t.IsAlive)
                {
                    Vector3 c = t.Position + Vector3.up * 0.9f - next; c.z = 0f;
                    HitZones.Circle(next, HitRadius, HitZones.Foe);
                    if (c.sqrMagnitude < HitRadius * HitRadius)
                    {
                        Struck = true;
                        t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(Mathf.Sign(vel.x + 0.01f) * 8f, 4f), point = next, kind = DamageKind.Crush, source = thrower });
                    }
                }
            }
            foreach (var h in Physics.RaycastAll(p, (next - p).normalized, (next - p).magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!CreatureMotion.IsObstacle(h.collider, null) || vel.y > 0f) continue;
                next = h.point + Vector3.up * 0.25f;
                Landed = true;
                transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                CombatFx.Burst(next, Vector2.up, CombatFx.Ink, 22, 4f);
                CombatFx.Shake(0.3f);
                GameSound.Play(Cue.MeatSplat, 0.9f);
                break;
            }
            transform.position = next;
        }
    }

    /// <summary>
    /// The Ent's noose (v0.141): let down from a bough over where the hero stands; it falls to his neck's height in
    /// <see cref="FallTime"/> s. Still under it then, he is yanked up into the air; it is drawn back up after.
    /// </summary>
    public sealed class DroppedNoose : MonoBehaviour
    {
        // (v0.247.0, the user: "věci co padají ze stropu ... mi nedávají moc šanci se jim vyhnout") it comes down in 1 s
        // (0.55 s till then), following him only for the first 0.2 s of it: 0.8 s to step out from under it
        public const float From = 5f, FallTime = 1.0f, Track = 0.2f, HalfWidth = 0.6f, Damage = 0.5f, Hold = 0.4f, Rise = 0.5f;
        static readonly List<DroppedNoose> all = new List<DroppedNoose>();
        public static IReadOnlyList<DroppedNoose> All => all;
        public bool Caught { get; private set; }
        public bool Fell { get; private set; }

        float x, top, low, age;
        GameObject thrower;
        LineRenderer rope, loop;

        public static DroppedNoose Drop(float atX, float heroY, GameObject thrower, Material mat)
        {
            var go = new GameObject("DroppedNoose");
            var n = go.AddComponent<DroppedNoose>();
            n.x = atX; n.thrower = thrower;
            n.top = heroY + From; n.low = heroY + 1.5f;
            n.rope = Line(go, "Rope", 0.05f, 2, mat, false);
            n.loop = Line(go, "Loop", 0.05f, 16, mat, true);
            CombatFx.Telegraph(new Vector3(atX, heroY + 2.6f, 0f));
            GameSound.Play(Cue.RopeCreak, 0.9f);
            return n;
        }

        static LineRenderer Line(GameObject on, string name, float width, int count, Material mat, bool isLoop)
        {
            var g = new GameObject(name);
            g.transform.SetParent(on.transform, false);
            var l = g.AddComponent<LineRenderer>();
            l.positionCount = count; l.widthMultiplier = width; l.useWorldSpace = true; l.loop = isLoop;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
            if (mat != null) l.sharedMaterial = mat;
            return l;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            var t = CombatTarget.Find();
            if (age < Track && t.IsValid) x = Mathf.MoveTowards(x, t.Position.x, 4f * dt);   // (it follows him only at first)
            float y;
            if (age < FallTime) y = Mathf.Lerp(top, low, age / FallTime);
            else
            {
                if (!Fell)
                {
                    Fell = true;
                    HitZones.Rect(new Vector3(x - HalfWidth, low - 2.7f, 0f), new Vector3(x + HalfWidth, low - 0.3f, 0f), HitZones.Foe);
                    if (t.IsValid && t.IsAlive && Mathf.Abs(t.Position.x - x) < HalfWidth && Mathf.Abs(t.Position.y + 1.5f - low) < 1.2f)
                    {
                        Caught = true;
                        t.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = Vector2.zero, point = new Vector3(x, low, 0f), kind = DamageKind.Crush, source = thrower });
                        var pc = t.Health.GetComponent<CrimsonVeil.Player.PlayerController>();
                        if (pc != null && pc.Motor != null) pc.Motor.ApplyKnockback(new Vector2(0f, 14f), 0.8f);   // (yanked up by the neck)
                        GameSound.Play(Cue.RopeLatch);
                    }
                }
                float u = age - FallTime;
                y = u < Hold ? low : Mathf.Lerp(low, top, (u - Hold) / Rise);
                if (u > Hold + Rise) { Destroy(gameObject); return; }
            }
            rope.SetPosition(0, new Vector3(x, top + 3f, 0f));
            rope.SetPosition(1, new Vector3(x, y + 0.25f, 0f));
            for (int i = 0; i < loop.positionCount; i++)
            {
                float a = 2f * Mathf.PI * i / loop.positionCount;
                loop.SetPosition(i, new Vector3(x + Mathf.Sin(a) * 0.2f, y + Mathf.Cos(a) * 0.25f, Mathf.Cos(a) * 0.05f));
            }
        }
    }
}
