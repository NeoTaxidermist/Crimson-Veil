using System;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// Ink wraith: hovers along the ground, patrols, chases, telegraphs and lunges.
    /// Uses a trigger capsule so the hero can pass through it (contact still hurts).
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class Enemy : MonoBehaviour, IDamageable, IStaggerable, IHostile
    {
        [SerializeField] EnemyBrainSettings brain = new EnemyBrainSettings();
        [SerializeField] float maxHealth = 3f;
        [SerializeField] float strikeDamage = 1f;
        [SerializeField] float contactDamage = 0.5f;
        [SerializeField] float strikeReach = 1.5f;
        [SerializeField] float strikeKnockback = 7f;
        [SerializeField] float knockbackDrag = 18f;
        [SerializeField] float killY = -25f;

        public EnemyBrain Brain { get; private set; }
        public HealthModel Health { get; private set; }
        public int Facing => Brain.Facing;
        public bool IsDead => Health.IsDead;
        /// <summary>0..1 during the wind-up, for the telegraph (eyes flare, arms rise).</summary>
        public float WindupProgress => Brain.State == EnemyState.Windup ? Mathf.Clamp01(Brain.StateTime / Brain.Settings.windupTime) : 0f;

        public event Action<DamageInfo> Hurt;
        public event Action Died;

        CombatTarget target;
        float knockX;
        float lift, liftVelocity, floorTime, floorTotal;
        int fallSide = 1;

        /// <summary>Seconds a finisher leaves it on the floor once it has landed (lying, back up).</summary>
        public const float FlooredTime = 1.0f;
        /// <summary>Gravity (m/s²) on a thrown body.</summary>
        public const float ThrowGravity = 25f;

        /// <summary>Seconds a body thrown up at <paramref name="v"/> from <paramref name="h"/> m flies before it lands.</summary>
        public static float Flight(float v, float h, float g = ThrowGravity)
            => (v + Mathf.Sqrt(Mathf.Max(0f, v * v + 2f * g * h))) / g;
        /// <summary>The fastest (m/s) a finisher throws it up.</summary>
        public const float MaxLift = 7f;

        /// <summary>How far it has fallen over (0 upright .. 1 lying), floored by a finisher.</summary>
        public float Floored
        {
            get
            {
                if (floorTime <= 0f || IsDead) return 0f;
                float down = Mathf.SmoothStep(0f, 1f, (floorTotal - floorTime) / 0.18f);
                float up = Mathf.SmoothStep(0f, 1f, floorTime / 0.3f);
                return Mathf.Min(down, up);
            }
        }
        /// <summary>Which way (+1 / -1 in x) it falls: the way it was thrown.</summary>
        public int FallSide => fallSide;
        /// <summary>How high (m) a finisher has thrown it off the ground.</summary>
        public float Lift => lift;
        float fallVelocity;
        bool strikeLanded;
        CapsuleCollider body;

        void Awake()
        {
            body = GetComponent<CapsuleCollider>();
            body.isTrigger = true;
            Dormancy.Track(gameObject);   // (asleep far out of the picture: a chapter holds hundreds)
            Brain = new EnemyBrain(brain, transform.position.x);
            Health = new HealthModel(maxHealth, 0.1f);
            Brain.StateChanged += s => { if (s == EnemyState.Strike) strikeLanded = false; };
        }

        void Start() => target = CombatTarget.Find();

        /// <summary>It has noticed the hero: chasing, winding up, striking, recovering, reeling from his blow.</summary>
        public bool EngagedWithHero
        {
            get
            {
                if (Health == null || Health.IsDead) return false;
                var s = Brain.State;
                return s == EnemyState.Chase || s == EnemyState.Windup || s == EnemyState.Strike
                       || s == EnemyState.Recover || s == EnemyState.Hurt;
            }
        }
        public bool IsAlive => Health != null && !Health.IsDead;
        public Vector3 HostilePosition => transform.position + Vector3.up;
        void OnEnable() => Hostiles.Register(this);
        void OnDisable() => Hostiles.Unregister(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Health.Tick(dt);

            var pos = transform.position;
            pos.y -= lift;   // (the throw is laid over where it hovers)
            if (floorTime > 0f) floorTime -= dt;
            bool hasTarget = target.IsValid;
            var senses = new EnemySenses
            {
                selfX = pos.x,
                playerX = hasTarget ? target.Position.x : pos.x + 1000f,
                playerDeltaY = hasTarget ? target.Position.y - pos.y : 0f,
                playerAlive = hasTarget && target.IsAlive,
                pathClear = PathClear(Brain.Facing),
            };
            var before = Brain.State;
            var intent = Brain.Tick(dt, senses);
            // (the same sign every foe gives, as its eyes flare and its arms rise)
            if (Brain.State == EnemyState.Windup && before != EnemyState.Windup) CombatFx.Telegraph(pos + new Vector3(Facing * 0.3f, 1.7f, 0f));

            // Horizontal motion: own intent + decaying knockback, never through walls or off ledges on purpose.
            knockX = Mathf.MoveTowards(knockX, 0f, knockbackDrag * dt);
            float vx = intent.velocityX + knockX;
            if (Mathf.Abs(vx) > 0.01f && !WallClear(Math.Sign(vx))) { vx = 0f; knockX = 0f; }
            pos.x += vx * dt;

            // Hover on the ground; fall if knocked off a ledge.
            if (Physics.Raycast(pos + Vector3.up * 1.2f, Vector3.down, out var hit, 2.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                pos.y = Mathf.MoveTowards(pos.y, hit.point.y, 12f * dt);
                fallVelocity = 0f;
            }
            else
            {
                fallVelocity -= 25f * dt;
                pos.y += fallVelocity * dt;
            }
            if (lift > 0f || liftVelocity > 0f)
            {
                lift += liftVelocity * dt;
                liftVelocity -= ThrowGravity * dt;
                if (lift <= 0f) { lift = 0f; liftVelocity = 0f; }
            }
            pos.y += lift;
            transform.position = pos;
            if (pos.y < killY && !IsDead) Kill();

            if (!hasTarget || IsDead || !target.IsAlive) return;

            Vector3 toTarget = target.Position - pos;
            if (HitZones.Visible)
            {
                // (the hero's point the tests are made against, the strike in front and the touch round the body)
                HitZones.Circle(target.Position, 0.06f, HitZones.Foe);
                if (intent.strikeActive && !strikeLanded) HitZones.Box(pos + new Vector3(Facing * strikeReach * 0.5f, 0f, 0f), new Vector2(strikeReach * 0.5f, 1.4f), HitZones.Foe);
                if (Brain.State != EnemyState.Hurt) HitZones.Box(pos, new Vector2(0.55f, 1.4f), HitZones.Foe);
            }
            if (intent.strikeActive && !strikeLanded && Mathf.Sign(toTarget.x) == Facing && Mathf.Abs(toTarget.x) < strikeReach && Mathf.Abs(toTarget.y) < 1.4f)
            {
                strikeLanded = true;
                HitZones.Box(pos + new Vector3(Facing * strikeReach * 0.5f, 0f, 0f), new Vector2(strikeReach * 0.5f, 1.4f), HitZones.Struck);
                target.Damageable.ReceiveHit(new DamageInfo
                {
                    amount = strikeDamage,
                    knockback = new Vector2(Facing * strikeKnockback, 4f),
                    point = pos + Vector3.up * 1.1f,
                    kind = DamageKind.Slash,
                    source = gameObject,
                });
            }
            else if (Brain.State != EnemyState.Hurt && Mathf.Abs(toTarget.x) < 0.55f && Mathf.Abs(toTarget.y) < 1.4f)
            {
                target.Damageable.ReceiveHit(new DamageInfo
                {
                    amount = contactDamage,
                    knockback = new Vector2(Mathf.Sign(toTarget.x) * 5f, 3f),
                    point = pos + Vector3.up,
                    kind = DamageKind.Contact,
                    source = gameObject,
                });
            }
        }

        bool WallClear(int dir)
        {
            // The hero's CharacterController is not a wall — the wraith drifts through.
            if (Physics.Raycast(transform.position + Vector3.up * 0.8f, new Vector3(dir, 0f, 0f), out var h, 0.6f, ~0, QueryTriggerInteraction.Ignore))
                return h.collider is CharacterController;
            return true;
        }

        bool PathClear(int dir)
        {
            if (!WallClear(dir)) return false;
            Vector3 ahead = transform.position + new Vector3(dir * 0.7f, 0.6f, 0f);
            return Physics.Raycast(ahead, Vector3.down, 1.6f, ~0, QueryTriggerInteraction.Ignore);
        }

        public bool ReceiveHit(in DamageInfo info)
        {
            if (IsDead || !Health.TryDamage(info)) return false;
            knockX = info.knockback.x;
            Brain.OnHurt(Health.IsDead);
            // a finisher throws it up along the blow and floors it (slain, it flies as it dissolves)
            if (info.floors)
            {
                liftVelocity = Mathf.Clamp(info.knockback.y, 0f, MaxLift);
                fallSide = info.knockback.x >= 0f ? 1 : -1;
                // (it lies its FlooredTime once it is down: the flight comes first, v0.199.1 - before, it rose again
                // just as it landed)
                floorTotal = FlooredTime + Flight(liftVelocity, lift);
                if (!Health.IsDead) { floorTime = floorTotal; Brain.OnFloored(floorTotal); }
            }
            Hurt?.Invoke(info);
            HitFlash.Flash(gameObject, HitFlash.Pale, HitFlash.FoeSeconds);
            CombatFx.Burst(info.point, info.knockback.normalized, CombatFx.Ink, 20, 5f);
            if (Health.IsDead) Kill();
            return true;
        }

        /// <summary>Drops of crimson a slain wraith sheds.</summary>
        public const int CrimsonWorth = 4;

        public void Stagger()
        {
            if (IsDead) return;
            Brain.OnStaggered();
            knockX = -Facing * 6f;
        }

        void Kill()
        {
            if (!Health.IsDead) Health.TryDamage(new DamageInfo { amount = 9999f });
            Brain.OnHurt(true);
            body.enabled = false;
            CrimsonVeil.World.SaveGame.MarkGone(this);
            Died?.Invoke();
            CombatFx.Burst(transform.position + Vector3.up * 1.1f, Vector2.up, CombatFx.Ink, 40, 5f);
            GameSound.Play(Cue.Dissolve);
            // slain, it sheds its crimson (v0.110); fallen out of the world, none
            if (transform.position.y > killY) CrimsonDrop.Spill(transform.position + Vector3.up * 1f, CrimsonWorth);
            Destroy(gameObject, 1.6f);
        }
    }

    /// <summary>Cached reference to the hero as a combat target.</summary>
    public struct CombatTarget
    {
        public PlayerHealth Health;
        public IDamageable Damageable => Health;
        public bool IsValid => Health != null;
        public bool IsAlive => Health != null && Health.IsAlive && Health.isActiveAndEnabled;
        public Vector3 Position => Health.transform.position;

        public static CombatTarget Find() => new CombatTarget { Health = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>() };
    }
}
