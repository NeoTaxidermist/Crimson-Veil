using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// A swarm of ink crows that wheels around one point, scatters when struck and closes in again.
    /// It shadows the hero from above and every few seconds dives straight through him.
    /// Every crow is its own target: the whip's long lash downs several at once, a sword one at a time.
    /// </summary>
    public sealed class CrowSwarm : MonoBehaviour, IHostile
    {
        [SerializeField] float sightRange = 13f;
        [SerializeField] float hoverHeight = 2.6f;
        [SerializeField] float diveInterval = 3.6f;
        [SerializeField] float diveTime = 1.1f;
        [SerializeField] float peckDamage = 0.25f;

        public int Alive => crows.Count;
        public bool IsDiving => diveClock >= 0f;
        /// <summary>Seconds before a dive that the swarm gathers tight over the hero and beats harder (the telegraph).</summary>
        public const float DiveWarning = 0.7f;
        /// <summary>0..1 through the telegraph before the dive.</summary>
        public float DiveWindup => diveClock < 0f && hunting ? Mathf.Clamp01(1f - diveTimer / DiveWarning) : 0f;
        bool hunting;
        public System.Action Destroyed;

        readonly List<Crow> crows = new List<Crow>();
        CombatTarget target;
        Vector3 centre, home;
        float diveTimer, diveClock = -1f, scatter, contactCooldown;
        Vector3 diveFrom, diveTo;

        void Awake()
        {
            Dormancy.Track(gameObject);   // (asleep far out of the picture: a chapter holds hundreds)
            home = centre = transform.position;
            foreach (var c in GetComponentsInChildren<Crow>())
            {
                c.Swarm = this;
                c.Phase = Random.value * Mathf.PI * 2f;
                c.Radius = Random.Range(0.7f, 1.4f);
                c.Speed = Random.Range(2.2f, 3.4f) * (Random.value < 0.5f ? -1f : 1f);
                crows.Add(c);
            }
            diveTimer = diveInterval;
        }

        void Start() => target = CombatTarget.Find();

        /// <summary>Hunting: it shadows the hero from above and dives at him.</summary>
        public bool EngagedWithHero => hunting && crows.Count > 0;
        public bool IsAlive => crows.Count > 0;
        public Vector3 HostilePosition => centre;
        void OnEnable() => Hostiles.Register(this);
        void OnDisable() => Hostiles.Unregister(this);

        /// <summary>The hero's chest (where the swarm pecks), or its centre with no hero.</summary>
        public Vector3 HeroChest => target.IsValid ? target.Position + Vector3.up * 0.9f : centre;

        /// <summary>Seconds no crow pecks after one hit the hero's shield (the swarm scatters).</summary>
        public const float ShieldPause = 1f;

        /// <summary>A crow's peck hit the hero's shield: the swarm scatters and holds off a moment.</summary>
        public void OnCrowStaggered(Crow c)
        {
            scatter = 1f;
            contactCooldown = Mathf.Max(contactCooldown, ShieldPause);
        }

        /// <summary>A crow slain in a saved game: it is not there at all (no drop, no scatter).</summary>
        public void Forget(Crow c)
        {
            if (c == null) return;
            crows.Remove(c);
            Destroy(c.gameObject);
            if (crows.Count == 0) Destroy(gameObject);
        }

        public void OnCrowDown(Crow c)
        {
            crows.Remove(c);
            scatter = 1f; // the rest scatter for a moment
            if (crows.Count == 0)
            {
                Destroyed?.Invoke();
                Destroy(gameObject, 3f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || crows.Count == 0) return;
            if (!target.IsValid) target = CombatTarget.Find();
            hunting = target.IsValid && target.IsAlive && Vector3.Distance(target.Position, centre) < sightRange;
            Vector3 chest = hunting ? target.Position + Vector3.up * 0.9f : home;
            scatter = Mathf.MoveTowards(scatter, 0f, dt * 0.8f);
            contactCooldown -= dt;

            // The swarm centre: shadow the hero from above, then dive through him and climb out the far side.
            if (diveClock >= 0f)
            {
                diveClock += dt;
                float u = Mathf.Clamp01(diveClock / diveTime);
                centre = CrowSwarmLogic.DivePath(diveFrom, diveTo, u);
                if (u >= 1f) diveClock = -1f;
            }
            else
            {
                Vector3 want = hunting ? chest + new Vector3(Mathf.Sin(Time.time * 0.6f) * 1.5f * (1f - DiveWindup), hoverHeight + 0.9f * DiveWindup, 0f) : home;   // climbing to stoop
                centre = Vector3.Lerp(centre, want, 1f - Mathf.Exp(-1.6f * dt));
                if (hunting)
                {
                    // (the same sign every foe gives, as the swarm gathers to stoop)
                    if (diveTimer > DiveWarning && diveTimer - dt <= DiveWarning) CombatFx.Telegraph(centre);
                    diveTimer -= dt;
                    if (diveTimer <= 0f)
                    {
                        diveTimer = diveInterval;
                        diveClock = 0f;
                        diveFrom = centre;
                        diveTo = chest + new Vector3(Mathf.Sign(chest.x - centre.x + 1e-3f) * 4f, 2.5f, 0f);
                    }
                }
            }

            // Each crow wheels around the centre on its own orbit; scattering throws them wide.
            // (gathering for the dive they close in tight; struck, they scatter wide)
            float spread = (1f + scatter * 2.2f) * (1f - 0.55f * DiveWindup);
            foreach (var c in crows)
            {
                c.Phase += c.Speed * dt;
                Vector3 orbit = new Vector3(Mathf.Cos(c.Phase) * c.Radius * 1.4f, Mathf.Sin(c.Phase * 1.3f) * c.Radius * 0.7f, Mathf.Sin(c.Phase) * 0.3f) * spread;
                Vector3 want = centre + orbit + c.Fling;   // (a crow flung off the shield flies back to its place)
                c.Fling = Vector3.MoveTowards(c.Fling, Vector3.zero, 2.2f * dt);
                Vector3 pos = c.transform.position;
                Vector3 next = CreatureMotion.Slide(pos, Vector3.Lerp(pos, want, 1f - Mathf.Exp(-4f * dt)) - pos, 0.15f, c.transform);
                c.Velocity = (next - pos) / dt;
                c.transform.position = next;

                if (hunting) HitZones.Circle(next, 0.45f, HitZones.Foe);
                if (hunting && contactCooldown <= 0f && (chest - next).sqrMagnitude < 0.45f * 0.45f)
                {
                    contactCooldown = 0.5f;
                    target.Damageable.ReceiveHit(new DamageInfo
                    {
                        amount = peckDamage,
                        knockback = new Vector2(Mathf.Sign(c.Velocity.x + 1e-3f) * 3f, 2f),
                        point = next,
                        kind = DamageKind.Contact,
                        source = c.gameObject,
                    });
                }
            }
        }

        /// <param name="crowVisual">Builds one crow's look under its transform (default: primitive silhouette).</param>
        public static void BuildVisual(Transform root, Material ink, Material accent, int count = 8, System.Action<Transform> crowVisual = null)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Crow" + i);
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3(Mathf.Cos(i * 0.8f) * 1.1f, Mathf.Sin(i * 1.1f) * 0.6f, 0f);
                var col = go.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.28f;
                go.AddComponent<Crow>();
                if (crowVisual != null) crowVisual(go.transform);
                else Crow.BuildVisual(go.transform, ink, accent);
            }
        }
    }

    /// <summary>Crow swarm rules, engine independent.</summary>
    public static class CrowSwarmLogic
    {
        /// <summary>Dive: swoop down through the target (lowest at the middle) and climb out the other side.</summary>
        public static Vector3 DivePath(Vector3 from, Vector3 to, float u)
        {
            u = Mathf.Clamp01(u);
            Vector3 straight = Vector3.Lerp(from, to, u);
            float lowest = Mathf.Min(from.y, to.y) - 2.6f;
            float dip = Mathf.Sin(u * Mathf.PI);
            straight.y = Mathf.Lerp(straight.y, lowest, dip);
            return straight;
        }
    }
}
