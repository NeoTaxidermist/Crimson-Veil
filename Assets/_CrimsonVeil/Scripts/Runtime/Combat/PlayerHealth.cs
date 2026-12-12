using System;
using System.Collections;
using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// Hero's life, shown by the scarf-shaped gauge in the top-left corner (<see cref="CrimsonVeil.UI.ScarfHud"/>).
    /// A hardened shield facing the attacker blocks the hit and staggers it.
    /// <para>Life does not grow back by itself (it did until v0.110 - the user: "ten autoheal je divný"): a checkpoint
    /// fills it, and he can bind a wound with the scarf - hold <c>R</c> standing, the knot of crimson tied by his blows
    /// that land (<see cref="HeroProgress.Mend"/>) full, for <see cref="MendTime"/>; a blow that reaches him breaks it off.
    /// Dying leaves the crimson he carries where he fell (<see cref="CrimsonCache"/>).</para>
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHealth = 5f;
        [SerializeField] float invulnerableTime = 0.9f;
        [SerializeField] float stunTime = 0.3f;
        [SerializeField] Transform visualRoot;

        public HealthModel Model { get; private set; }
        public bool IsAlive => Model != null && !Model.IsDead;
        public int BlockCount { get; private set; }
        public int ParryCount { get; private set; }
        /// <summary>Hits the full-length scarf took for the hero.</summary>
        public int AbsorbCount { get; private set; }

        public event Action Blocked;
        public event Action Parried;
        public event Action Absorbed;
        public event Action Died;
        public event Action Respawned;

        PlayerController player;
        VeilController veil;
        HeroAnimator body;
        float sinceHit = 999f;
        /// <summary>Where he last stood on the ground, alive (a fall out of the level leaves his crimson there).</summary>
        Vector3 lastStood;
        bool hasStood;
        Vector3 lastSeen;
        bool wasGrounded;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            veil = GetComponent<VeilController>();
            Model = new HealthModel(maxHealth, invulnerableTime);
            if (visualRoot == null) visualRoot = transform.Find("Visual");
            body = GetComponentInChildren<HeroAnimator>(true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Model.Tick(dt);
            sinceHit += dt;
            // (on the ground this frame and the last, not carried far between them: moved by a checkpoint, a door
            // or a test, his footing is a frame old and he does not stand where he is)
            bool grounded = Phase == LifePhase.Alive && player.Motor != null && player.IsGrounded;
            if (grounded && wasGrounded && (transform.position - lastSeen).sqrMagnitude < 1f) { lastStood = transform.position; hasStood = true; }
            wasGrounded = grounded;
            lastSeen = transform.position;
            UpdateMending(dt);
            int wanted = Mathf.RoundToInt(maxHealth) + HeroProgress.ExtraLives;
            if (Mathf.RoundToInt(Model.Max) != wanted) Model.SetMax(wanted);
            dimTimer = Mathf.Max(0f, dimTimer - dt);
            float dim = dimTimer > 0f ? dimAmount : 0f;
            // Life is shown by the HUD (top-left), not by the scarf: the scarf only dims when smothered by ash.
            // (wound into the cocoon there is no scarf: it grows out of the bands as they come undone)
            // (dying it goes dim and draws in, as the life leaves him: by the time he lies there it is short)
            if (veil != null)
                veil.Vitality = Phase == LifePhase.Cocooned ? 0f
                    : Phase == LifePhase.Dying || Phase == LifePhase.Shrouded ? Mathf.MoveTowards(veil.Vitality, 0f, dt / FallTime)
                    : Mathf.MoveTowards(veil.Vitality, 1f - dim, dt * 2f);
            PhaseTime += dt;
        }

        void Start() => CrimsonVeil.UI.ScarfHud.Ensure();

        void OnEnable() { if (player != null) player.Fell += OnFell; }

        /// <summary>
        /// (v0.254.0, the user: "Ano samozrejme ze i pad je smrt.") Alive, he fell out of the level: a death like any
        /// other. What he carried is left where he last stood, the picture goes dark - there is no body to wind the
        /// scarf over - and he is reborn in the cocoon where he rested. Until then the fall put him back at once,
        /// whole, as if nothing had happened.
        /// </summary>
        void OnFell()
        {
            if (!IsAlive || Reviving) return;
            Model.Kill();
            FallDeaths++;
            Mending = 0f;
            CrimsonVeil.UI.HurtVignette.Pulse(1f);
            GameSound.Play(Cue.Hurt);
            StartCoroutine(DieAndRespawn(Vector2.zero, true));
        }

        /// <summary>Seconds of binding a wound (held still, the scarf wound round him).</summary>
        public const float MendTime = 0.9f;
        /// <summary>0..1 through binding a wound now (0: not binding).</summary>
        public float Mending { get; private set; }
        /// <summary>Wounds bound (for tests).</summary>
        public int MendCount { get; private set; }
        public event Action Mended;

        /// <summary>
        /// R held, standing on the ground, the knot full and a wound to bind: the scarf winds round him and after
        /// <see cref="MendTime"/> the knot is untied into life. Let go, off the ground or struck, it is broken off and
        /// nothing is spent.
        /// </summary>
        void UpdateMending(float dt)
        {
            var input = player != null ? player.InputSource : null;
            bool want = IsAlive && !Reviving && input != null && input.HealHeld && player.IsGrounded && HeroProgress.Mend >= 1f - 1e-4f
                        && Model.Current < Model.Max - 1e-3f && (veil == null || !veil.IsAttacking);
            if (!want)
            {
                Mending = 0f;
                if (player != null && player.Motor != null) player.Motor.Mending = false;
                return;
            }
            if (Mending <= 0f && veil != null) { veil.Interrupt(0f); }
            player.Motor.Mending = true;   // (he stands still while he binds it)
            Mending = Mathf.Min(1f, Mending + dt / MendTime);
            if (UnityEngine.Random.value < dt * 20f)
                CombatFx.Burst(transform.position + Vector3.up * UnityEngine.Random.Range(0.6f, 1.5f), Vector2.up, CombatFx.Crimson, 2, 1.2f);
            if (Mending < 1f) return;
            Mending = 0f;
            player.Motor.Mending = false;
            if (!HeroProgress.SpendMend()) return;
            Model.Heal(HeroProgress.HealAmount);
            MendCount++;
            CombatFx.Burst(transform.position + Vector3.up * 1.1f, Vector2.up, CombatFx.Crimson, 40, 4f);
            GameSound.Play(Cue.Absorb);
            Mended?.Invoke();
        }

        /// <summary>A checkpoint: life and the scarf full again.</summary>
        public void Refill()
        {
            if (!IsAlive) return;
            Model.Heal(Model.Max);
            if (veil != null) veil.Charge.Restore();
        }

        /// <summary>Four shards made a life: one more, and all of them full.</summary>
        public void GrowByOneLife()
        {
            Model.SetMax(Mathf.RoundToInt(maxHealth) + HeroProgress.ExtraLives);
            Model.Heal(Model.Max);
        }

        float dimTimer, dimAmount;

        /// <summary>Ash and the like smother the veil: its glow (and with it the hero's strength) is dimmed for a while.</summary>
        /// <summary>The shield is raised and held: it keeps the ash of a moth off the scarf (v0.109.1).</summary>
        public bool ShieldHeld => veil != null && veil.ShieldHeld;

        /// <summary>How many times the held shield kept ash off the scarf (for tests).</summary>
        public int AshWardedCount { get; private set; }

        /// <summary>
        /// Ash falls on the hero: it smothers the scarf - unless the shield is held over him, then it slides off it
        /// (a puff of grey off the ring). The held shield drains the scarf as ever, so it is a choice, not free.
        /// </summary>
        public void Ash(float amount, float seconds)
        {
            if (ShieldHeld)
            {
                AshWardedCount++;
                if (UnityEngine.Random.value < 0.15f)
                    CombatFx.Burst(transform.position + Vector3.up * 2f, Vector2.up, new Color(0.35f, 0.35f, 0.36f, 0.8f), 3, 1.5f);
                return;
            }
            Dim(amount, seconds);
        }

        public void Dim(float amount, float seconds)
        {
            dimAmount = Mathf.Clamp01(Mathf.Max(dimTimer > 0f ? dimAmount : 0f, amount));
            dimTimer = Mathf.Max(dimTimer, seconds);
        }

        /// <summary>True while the veil is smothered.</summary>
        public bool IsDimmed => dimTimer > 0f;

        /// <summary>(v0.238.0) The share of a dash (from its start) that no blow lands in: 0.12 s of its 0.16.</summary>
        public const float DashDodgeShare = 0.75f;
        /// <summary>Blows slipped by a dash.</summary>
        public int DashDodges { get; private set; }

        public bool ReceiveHit(in DamageInfo info)
        {
            // (v0.251.0: nor kneeling in the cocoon, nor rising out of it)
            if (!IsAlive || Reviving) return false;

            float attackerX = info.source != null ? info.source.transform.position.x : info.point.x;
            // a blow from a hostile reaching him (taken, blocked, parried or by the scarf) is an exchange: a fight
            if (!Model.IsInvulnerable) Hostiles.NoteHitFrom(info.source);
            int facing = player.Motor != null ? player.Motor.Facing : 1;
            if (Model.IsInvulnerable) return false;
            // (v0.238.0, the user: "uskakování ... dash") the first part of a dash slips through any blow - through a wave
            // bursting from the floor, under a falling thing, past a swing - but the Reaper's last reap
            if (info.kind != DamageKind.Doom && player.Motor != null && player.Motor.IsDashing && player.Motor.DashProgress < DashDodgeShare)
            {
                DashDodges++;
                return false;
            }

            // (a crushing blow - the Butcher's chop - goes through any shield: it must be dodged)
            bool shieldable = info.kind != DamageKind.Crush && info.kind != DamageKind.Poison && info.kind != DamageKind.Doom;
            // Parry: the shield raised just as the blow lands turns it back — the attacker reels, the scarf feeds.
            if (shieldable && veil != null && veil.InParryWindow && VeilCombatProfile.FromFront(facing, transform.position.x, attackerX))
            {
                ParryCount++;
                if (info.source != null && info.source.TryGetComponent<IStaggerable>(out var ps)) ps.Stagger();
                veil.Charge.Refund(0.3f);
                Model.GrantInvulnerability(0.3f);
                CombatFx.HitStop(0.14f);
                CombatFx.Shake(0.35f);
                CombatFx.Burst(transform.position + new Vector3(facing * 0.7f, 1.2f, 0f), new Vector2(facing, 0.6f), CombatFx.Crimson, 30, 6f);
                GameSound.Play(Cue.Parry);
                Parried?.Invoke();
                return false;
            }
            if (shieldable && veil != null && VeilCombatProfile.ShieldBlocks(veil.Form, veil.Hardness, facing, transform.position.x, attackerX))
            {
                BlockCount++;
                player.Motor.ApplyKnockback(new Vector2(-facing * 3.5f, 0f), 0.12f);
                if (info.source != null && info.source.TryGetComponent<IStaggerable>(out var s)) s.Stagger();
                CombatFx.HitStop(0.07f);
                CombatFx.Shake(0.25f);
                CombatFx.Burst(transform.position + new Vector3(facing * 0.6f, 1.1f, 0f), new Vector2(facing, 0.3f), CombatFx.Crimson, 12, 4f);
                GameSound.Play(Cue.Block);
                Blocked?.Invoke();
                return false;
            }

            // The scarf at full length takes the blow for the hero — and is torn short for it.
            // (the Reaper's last reap it cannot: v0.148)
            if (veil != null && veil.Form == VeilForm.Flow && info.amount > 0f && info.kind != DamageKind.Doom && veil.Charge.TryAbsorbHit())
            {
                AbsorbCount++;
                veil.Interrupt(0.12f);   // the chain is broken all the same
                Model.GrantInvulnerability(0.6f);
                player.Motor.ApplyKnockback(info.knockback * 0.5f, 0.12f);
                CombatFx.HitStop(0.08f);
                CombatFx.Shake(0.35f);
                CombatFx.Burst(transform.position + Vector3.up * 1.4f, info.knockback, CombatFx.Crimson, 26, 5f);
                GameSound.Play(Cue.Absorb);
                CrimsonVeil.UI.HurtVignette.Pulse(0.45f);
                Absorbed?.Invoke();
                return false;
            }

            if (!Model.TryDamage(info)) return false;
            sinceHit = 0f;
            Mending = 0f;   // (struck, the binding is broken off)
            player.Motor.ApplyKnockback(info.knockback, stunTime);
            // struck, the hero's blow is broken off and his combo starts again - except a strike under the feet
            // driven down onto an enemy: bumping its body there is the point of it
            if (veil != null && !(info.kind == DamageKind.Contact && (veil.DownStrike || veil.ThrustingDown)))
                veil.Interrupt(stunTime);
            // struck: the world stops a moment longer than for a blow he lands, his body flashes crimson, the edges
            // of the picture run red, and he is heard to be hit
            CombatFx.HitStop(0.13f);
            CombatFx.Shake(0.6f);
            CombatFx.Burst(transform.position + Vector3.up * 1.1f, info.knockback, CombatFx.Crimson, 30, 6f);
            HitFlash.Flash(visualRoot != null ? visualRoot.gameObject : gameObject, HitFlash.Wound, HitFlash.HeroSeconds);
            CrimsonVeil.UI.HurtVignette.Pulse(1f);
            GameSound.Play(Cue.Hurt);

            if (Model.IsDead) StartCoroutine(DieAndRespawn(info.knockback));
            return true;
        }

        /// <summary>Where he is between one life and the next (v0.251.0).</summary>
        public enum LifePhase
        {
            /// <summary>Alive and his own master.</summary>
            Alive,
            /// <summary>Struck down: he falls and lies where the blow threw him.</summary>
            Dying,
            /// <summary>The scarf winds over him - a shroud - and lifts him away; the picture goes dark.</summary>
            Shrouded,
            /// <summary>Where he last rested the scarf winds into a cocoon; he kneels in it, whole again.</summary>
            Cocooned,
            /// <summary>The cocoon comes undone into the scarf at his neck and he stands up.</summary>
            Rising,
        }

        public LifePhase Phase { get; private set; }
        /// <summary>Seconds in <see cref="Phase"/>.</summary>
        public float PhaseTime { get; private set; }
        /// <summary>1 kneeling in the cocoon .. 0 on his feet (the animator's: HeroPoseSolver.RisePose).</summary>
        public float Kneel { get; private set; }
        /// <summary>Struck from behind he falls on his face; else on his back.</summary>
        public bool FellForward { get; private set; }
        /// <summary>From the blow that killed him until he is on his feet again: no blow reaches him, no key moves him.</summary>
        public bool Reviving => Phase != LifePhase.Alive;
        /// <summary>Deaths seen through to the end (for tests).</summary>
        public int RebirthCount { get; private set; }
        /// <summary>Deaths by a fall out of the level (v0.254.0; for tests).</summary>
        public int FallDeaths { get; private set; }

        /// <summary>
        /// The death and the rebirth, in seconds (the user: "Chci abys vylepsil animace smrti hrace. A bude se
        /// znovuzrozovat v pokleku jakoby obaleny v kokonu z saly a postavi se."): he falls and lies (in the air he comes
        /// down first, no longer than <see cref="FallLongest"/>), the scarf winds over him, lifts him away while the
        /// picture goes dark; where he rested it winds into the cocoon, holds a breath, comes undone - and from
        /// <see cref="RiseFrom"/> of that he rises.
        /// </summary>
        public const float FallTime = 1.2f, FallLongest = 3f, ShroudTime = 0.35f, LiftTime = 0.25f,
                           CocoonFormTime = 0.35f, CocoonHoldTime = 0.15f, CocoonOpenTime = 0.55f, RiseTime = 0.65f;
        /// <summary>How far into the cocoon's coming undone he starts to rise (the bands are off his head by then).</summary>
        public const float RiseFrom = 0.6f;
        /// <summary>How far wound the cocoon is when he is in it (seen he is not: it hides him).</summary>
        public const float InTheCocoonAt = 0.96f;
        /// <summary>The world stands still this long at the blow that kills him.</summary>
        public const float DeathHitStop = 0.2f;
        /// <summary>From the blow to the dark, lying on the ground; from the dark to his own master again.</summary>
        public const float DeathSeconds = FallTime + ShroudTime + LiftTime,
                           RebirthSeconds = CocoonFormTime + CocoonHoldTime + CocoonOpenTime * RiseFrom + RiseTime;

        /// <summary>The cocoon he kneels in: half its width and its height (m), and how far ahead of his feet its middle is
        /// (the raised knee reaches further forward than the foot behind does back).</summary>
        public const float CocoonHalfWidth = 0.6f, CocoonHalfHeight = 0.68f, CocoonAhead = 0.22f;
        /// <summary>The shroud over him where he lies: half its length and its height (m).</summary>
        public const float ShroudHalfLength = 1.1f, ShroudHalfHeight = 0.34f, ShroudDepth = 0.9f;
        /// <summary>Where the middle of him lies from where he stood (m, the way he faced): thrown on his back his feet
        /// are out ahead, on his face his head is.</summary>
        public const float LiesAheadOnHisBack = 0.15f, LiesAheadOnHisFace = -0.1f;

        /// <summary>The shroud over a body lying with its hips at <paramref name="hips"/> on a floor at
        /// <paramref name="floorY"/>: <paramref name="wrap"/> 0..1 wound over him, <paramref name="lift"/> 0..1 lifted away.</summary>
        public static VeilCocoon.Look ShroudLook(Vector3 middle, float floorY, float wrap, float lift)
        {
            return new VeilCocoon.Look
            {
                centre = new Vector3(middle.x, floorY + ShroudHalfHeight - 0.08f, middle.z),
                halfWidth = ShroudHalfLength, halfHeight = ShroudHalfHeight, depth = ShroudDepth,
                wrap = wrap, open = lift,
                gather = new Vector3(middle.x, floorY + 3.4f, middle.z),
                hidesScarf = wrap > 0.3f,
            };
        }

        /// <summary>The cocoon round him kneeling at <paramref name="feet"/>, facing <paramref name="facing"/>:
        /// <paramref name="wrap"/> 0..1 wound, <paramref name="open"/> 0..1 come undone into the scarf's knot at
        /// <paramref name="neck"/>.</summary>
        public static VeilCocoon.Look CocoonLook(Vector3 feet, int facing, float wrap, float open, Vector3 neck)
        {
            return new VeilCocoon.Look
            {
                centre = feet + new Vector3(CocoonAhead * facing, CocoonHalfHeight - 0.05f, 0f),
                halfWidth = CocoonHalfWidth, halfHeight = CocoonHalfHeight,
                wrap = wrap, open = open, gather = neck,
                // (the scarf grows out of the bands as they come off him)
                hidesScarf = open < 0.1f,
            };
        }

        void Enter(LifePhase phase) { Phase = phase; PhaseTime = 0f; }

        /// <summary>Dying he fell out of the level: there is no body to wind the scarf over.</summary>
        bool Lost() => transform.position.y < player.KillY + 1f;

        void Wind(in VeilCocoon.Look look) { if (veil != null) veil.Cocoon = look; }

        Vector3 Neck() => body != null && body.IsReady ? body.NeckPosition : transform.position + Vector3.up * 1f;

        void Show(bool shown) { if (visualRoot != null && visualRoot.gameObject.activeSelf != shown) visualRoot.gameObject.SetActive(shown); }

        /// <param name="fell">He fell out of the level alive: no blow stops the world, and what he carried stays
        /// where he last stood.</param>
        IEnumerator DieAndRespawn(Vector2 knockback, bool fell = false)
        {
            int facing = player.Motor != null ? player.Motor.Facing : 1;
            FellForward = knockback.x * facing > 0.5f;
            Enter(LifePhase.Dying);
            Died?.Invoke();
            if (veil != null)
            {
                // dead, the veil lets its weapon go and casts nothing until he is back
                veil.Interrupt(0f);
                veil.SetForm(VeilForm.Flow);
                veil.Disarmed = true;
            }
            // (held - the Butcher's hook - he is let go; the keys do nothing: the body is thrown, falls and lies)
            player.Holder = null;
            player.Helpless = true;
            if (!fell)
            {
                CombatFx.HitStop(DeathHitStop);
                CombatFx.Shake(0.8f);
                CombatFx.Burst(transform.position + Vector3.up * 1f, Vector2.up, CombatFx.Crimson, 60, 7f);
            }
            // the crimson he carried stays where he fell, to be fetched back (dying again first, it is lost);
            // fallen out of the level, where he last stood (nobody could fetch it from under the level)
            if (HeroProgress.DeathLeavesCrimson && (!fell || hasStood))
                CrimsonCache.Leave(fell ? lastStood : transform.position, HeroProgress.TakeAllCrimson());
            Mending = 0f;

            // he falls where the blow throws him, and lies
            while (!Lost() && PhaseTime < FallLongest && !(PhaseTime >= FallTime && player.IsGrounded)) yield return null;
            // (out of the level, or still falling after all that time: there is no body lying to wind it over)
            bool lost = Lost() || !player.IsGrounded;
            Vector3 middle = transform.position + Vector3.right * (facing * (FellForward ? LiesAheadOnHisFace : LiesAheadOnHisBack));
            float floorY = transform.position.y;

            // the scarf winds over him...
            Enter(LifePhase.Shrouded);
            if (!lost)
            {
                GameSound.Play(Cue.Absorb);
                while (PhaseTime < ShroudTime)
                {
                    Wind(ShroudLook(middle, floorY, PhaseTime / ShroudTime, 0f));
                    yield return null;
                }
            }
            // ...and lifts him away; the picture goes dark
            Show(false);
            for (float t = 0f; t < LiftTime; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / LiftTime);
                if (!lost) Wind(ShroudLook(middle, floorY, 1f, k));
                CrimsonVeil.UI.DeathCurtain.Level = k;
                yield return null;
            }
            Wind(default);
            CrimsonVeil.UI.DeathCurtain.Level = 1f;

            // where he last rested: whole again, kneeling, the scarf wound round him
            Enter(LifePhase.Cocooned);
            Kneel = 1f;
            player.Respawn();
            Model.Restore();
            sinceHit = 999f;
            if (veil != null)
            {
                veil.SetForm(VeilForm.Flow);
                veil.Vitality = 0f;
                veil.Charge.Restore();
            }
            Vector3 feet = transform.position;
            facing = player.Motor != null ? player.Motor.Facing : 1;
            bool inIt = false;
            while (PhaseTime < CocoonFormTime + CocoonHoldTime)
            {
                float wrap = Mathf.Clamp01(PhaseTime / CocoonFormTime);
                Wind(CocoonLook(feet, facing, wrap, 0f, feet + Vector3.up * 1f));
                CrimsonVeil.UI.DeathCurtain.Level = 1f - Mathf.Clamp01(PhaseTime / (CocoonFormTime * 0.8f));
                if (!inIt && wrap >= InTheCocoonAt)
                {
                    inIt = true;
                    Show(true);
                    if (veil != null) veil.Simulation.Reset(feet + Vector3.up * 0.9f);
                }
                yield return null;
            }
            CrimsonVeil.UI.DeathCurtain.Level = 0f;
            if (!inIt) { Show(true); if (veil != null) veil.Simulation.Reset(feet + Vector3.up * 0.9f); }

            // it comes undone into the scarf at his neck, and he stands up
            Enter(LifePhase.Rising);
            GameSound.Play(Cue.Absorb);
            CombatFx.Burst(feet + Vector3.up * 0.9f, Vector2.up, CombatFx.Crimson, 30, 4f);
            float riseAt = CocoonOpenTime * RiseFrom;
            while (PhaseTime < riseAt + RiseTime)
            {
                Wind(CocoonLook(feet, facing, 1f, Mathf.Clamp01(PhaseTime / CocoonOpenTime), Neck()));
                Kneel = 1f - Mathf.Clamp01((PhaseTime - riseAt) / RiseTime);
                yield return null;
            }
            Kneel = 0f;
            Wind(default);
            player.Helpless = false;
            if (veil != null) veil.Disarmed = false;
            Enter(LifePhase.Alive);
            RebirthCount++;
            Respawned?.Invoke();
        }

        void OnDisable()
        {
            if (player != null) player.Fell -= OnFell;
            // (the scene left in the middle of a death: nothing of it is carried on)
            if (Phase == LifePhase.Alive) return;
            CrimsonVeil.UI.DeathCurtain.Level = 0f;
            if (veil != null) veil.Cocoon = default;
        }
    }
}
