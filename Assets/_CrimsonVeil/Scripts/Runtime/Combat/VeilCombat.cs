using System;
using System.Collections.Generic;
using CrimsonVeil.Veil;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// Turns the hardened veil into a weapon: during the active part of a swing, every segment of the
    /// weapon part of the ribbon sweeps a capsule and damages what it touches (once per swing).
    /// Hits use the simulated ribbon, so what you see is what hits.
    /// </summary>
    [DefaultExecutionOrder(55)]
    [RequireComponent(typeof(VeilController))]
    public sealed class VeilCombat : MonoBehaviour
    {
        [SerializeField] LayerMask hitMask = ~0;
        [SerializeField] float upwardKnock = 2.5f;
        [Tooltip("The ink of a cut's crescent (CrimsonVeil/SlashInk).")]
        [SerializeField] Material slashMaterial;

        public const string SlashMaterialPath = "Assets/_CrimsonVeil/Art/Veil/SlashInk.mat";

        public event Action<IDamageable, DamageInfo> Hit;
        public int HitsThisSwing => hitThisSwing.Count;
        /// <summary>How many of the hero's blows cut only air (for tests).</summary>
        public int Missed { get; private set; }

        VeilController veil;
        readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();
        readonly Collider[] buffer = new Collider[16];
        float lastProgress = -1f;

        void Awake()
        {
            veil = GetComponent<VeilController>();
            var ink = slashMaterial;
#if UNITY_EDITOR
            // (a body put together in a test has no material set: the asset's)
            if (ink == null) ink = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(SlashMaterialPath);
#endif
            Trail = SlashTrail.Create(ink);
            Trail.Follow = transform;
        }

        void OnDestroy()
        {
            if (Trail != null) Destroy(Trail.gameObject);
        }

        /// <summary>The trail of a blow: the sword's crescent, the spear's and the whip's streaks - the way the weapon
        /// swept while it could hit (SlashTrail).</summary>
        public SlashTrail Trail { get; private set; }
        bool trailing;

        void OnEnable() => Deflection.Blocked += OnBlocked;
        void OnDisable() => Deflection.Blocked -= OnBlocked;

        /// <summary>Recoil (m/s) the hero is thrown back with when his blow is stopped by a shield, and how long he reels.</summary>
        public const float DeflectRecoil = 4.5f, DeflectReel = 0.18f;

        /// <summary>How many of the hero's blows were stopped by a shield (for tests).</summary>
        public int Deflected { get; private set; }

        /// <summary>
        /// The blow struck a shield: it rings off it, sparks fly back, and the hero is thrown back a step with the blow
        /// broken off (it does not go on through the shield). (Until v0.109: a few sparks and the blade went on.)
        /// </summary>
        void OnBlocked(GameObject blocker, DamageInfo info)
        {
            if (info.source != gameObject) return;
            Deflected++;
            blockedThisSwing = true;
            CombatFx.Deflect(info.point, veil.Facing);
            var player = GetComponent<CrimsonVeil.Player.PlayerController>();
            if (player != null && player.Motor != null)
                player.Motor.ApplyKnockback(new Vector2(-veil.Facing * DeflectRecoil, player.IsGrounded ? 0f : 1.5f), DeflectReel);
            veil.Interrupt(DeflectReel);
        }

        bool blockedThisSwing, whiffChecked;

        // (LateUpdate, after the veil's own (VeilController steps in its LateUpdate, order 50): the weapon tested is the
        // one drawn this frame. Until v0.203 this was Update, a frame behind - the user: "a ty seky opravdu odpovídají
        // hitové zóně?" - and a whip's point was struck with 1.2-1.5 m behind where it was seen.)
        void LateUpdate()
        {
            float t = veil.AttackProgress;
            if (t < 0f)
            {
                lastProgress = -1f;
                EndTrail();
                return;
            }
            bool newSwing = lastProgress < 0f || t < lastProgress;
            if (newSwing) { hitThisSwing.Clear(); blockedThisSwing = false; whiffChecked = false; }
            lastProgress = t;

            var form = veil.ShapeForm;
            var sim = veil.Simulation;
            var p = sim.Positions;
            int n = sim.Count;
            if (!VeilCombatProfile.IsActive(form, t))
            {
                // the cut is over and touched nothing: a miss, shown (not punished) - a streak along the way the tip
                // was going
                if (!whiffChecked && form != VeilForm.Bow && t > VeilCombatProfile.StrikesUntil(form))
                {
                    whiffChecked = true;
                    if (hitThisSwing.Count == 0 && !blockedThisSwing && n > 1)
                    {
                        Vector3 tip = p[n - 1];
                        tip.z = transform.position.z;
                        Vector2 along = sweptValid && swept != null && swept.Length == n
                            ? new Vector2(tip.x - swept[n - 1].x, tip.y - swept[n - 1].y) : Vector2.zero;
                        if (along.sqrMagnitude < 1e-6f) along = new Vector2(veil.Facing, 0f);
                        Missed++;
                        CombatFx.Whiff(tip, along);
                    }
                }
                // (where the blade is kept even out of the window: its first frame in it sweeps from where it was, so a
                // fast cut covers - and its crescent shows - the whole way from the top of its wind-up)
                if (swept == null || swept.Length != n) swept = new Vector3[n];
                for (int i = 0; i < n; i++) swept[i] = p[i];
                sweptValid = n > 1 && form == VeilForm.Sword;   // (a whip wound up behind him would sweep through his back)
                EndTrail();
                return;
            }

            int start = Mathf.Clamp(Mathf.FloorToInt(veil.HandFraction * (n - 1)), 0, n - 2);
            // (a whip strikes - and its streaks are laid - only before him: VeilCombatProfile.WhipBehind)
            bool frontOnly = form == VeilForm.Whip;
            float radius = VeilCombatProfile.HitRadius(form);
            float z = transform.position.z;
            // the blow's trail is laid from the very weapon the hits are tested with (a new swing begins a new one): the
            // sword's crescents round the hand, the spear's and the whip's streaks along the way their points went
            var laid = SlashTrail.ModeOf(form);
            if (laid.HasValue && Trail != null)
            {
                if (!trailing || newSwing)
                {
                    Trail.Begin(z, laid.Value, form);
                    if (laid == SlashTrail.Mode.Arc && sweptValid && !newSwing) Trail.Add(swept[start], swept[n - 1], radius);
                }
                trailing = true;
                if (laid == SlashTrail.Mode.Arc) Trail.Add(p[start], p[n - 1], radius);
                else if (!frontOnly || Before(p[n - 1])) Trail.AddPath(p, start, n);
            }
            if (swept == null || swept.Length != n) { swept = new Vector3[n]; sweptValid = false; }
            // the way the point is going: what it strikes is thrown along it
            cutDirection = sweptValid && !newSwing ? (Vector2)(p[n - 1] - swept[n - 1]) : Vector2.zero;

            // The blade along its length this frame, and - so a fast tip at a low frame rate doesn't pass over a thin
            // foe between two frames - each of its joints along the way it came since the last one.
            for (int i = start; i < n - 1; i++)
            {
                Vector3 a = p[i], b = p[i + 1];
                a.z = z; b.z = z;
                if (frontOnly && !ClipBefore(ref a, ref b, radius)) continue;
                Strike(a, b, radius, form, z);
            }
            if (sweptValid && !newSwing)
                for (int i = start + 1; i < n; i++)
                {
                    Vector3 was = swept[i], now = p[i];
                    was.z = z; now.z = z;
                    if (frontOnly && !ClipBefore(ref was, ref now, radius)) continue;
                    if ((now - was).sqrMagnitude > radius * radius) Strike(was, now, radius, form, z);
                }
            for (int i = 0; i < n; i++) swept[i] = p[i];
            sweptValid = true;
        }

        /// <summary>Is <paramref name="point"/> before him (not further behind his middle than
        /// <see cref="VeilCombatProfile.WhipBehind"/>)?</summary>
        bool Before(Vector3 point) => (point.x - transform.position.x) * veil.Facing > -VeilCombatProfile.WhipBehind;

        /// <summary>The part of <paramref name="a"/>..<paramref name="b"/> before him, its <paramref name="radius"/> round
        /// it too not reaching further back than <see cref="VeilCombatProfile.WhipBehind"/>; false: none of it is. (A
        /// fast lash's way since the last frame is over a metre long: kept or dropped whole by its middle, it struck
        /// up to a metre behind him.)</summary>
        bool ClipBefore(ref Vector3 a, ref Vector3 b, float radius)
        {
            float limit = -VeilCombatProfile.WhipBehind + radius;
            float fa = (a.x - transform.position.x) * veil.Facing - limit, fb = (b.x - transform.position.x) * veil.Facing - limit;
            if (fa < 0f && fb < 0f) return false;
            if (fa < 0f) a = Vector3.Lerp(a, b, fa / (fa - fb));
            else if (fb < 0f) b = Vector3.Lerp(a, b, fa / (fa - fb));
            return true;
        }

        Vector3[] swept;
        bool sweptValid;
        Vector2 cutDirection;

        /// <summary>How much "away from the hero" is mixed into the way of the blow a foe is thrown along (a cut that
        /// meets it going straight up still throws it off him).</summary>
        public const float AwayShare = 0.7f;

        /// <summary>The least share of a throw that goes away from the hero: a blow always sends a foe off him.</summary>
        public const float MinAway = 0.5f;

        /// <summary>The push a blow gives what it strikes at <paramref name="point"/>: along the way the weapon went
        /// (the user: "nepřítel odletí ve směru oblouku"), off the hero; the finisher throws it up too.</summary>
        Vector2 Throw(VeilForm form, in VeilCombo.Blow blow, Vector3 point)
        {
            float side = point.x - transform.position.x;
            var away = new Vector2(Mathf.Abs(side) > 0.05f ? Mathf.Sign(side) : veil.Facing, 0f);
            Vector2 dir = away;
            if (cutDirection.sqrMagnitude > 1e-6f && form != VeilForm.Shield)
            {
                dir = (cutDirection.normalized + away * AwayShare).normalized;
                // (never back past him: the round cut met a foe as its point came back down behind, and threw it over
                // his shoulder - turned onto the foe by the aim assist it had happened to meet it going forward)
                if (dir.x * away.x < MinAway) dir = new Vector2(away.x * MinAway, dir.y).normalized;
            }
            float strength = VeilCombatProfile.Knockback(form) * blow.KnockbackScale;
            float up = upwardKnock * (blow.finisher ? 1.4f : 1f);
            return new Vector2(dir.x * strength, blow.finisher ? Mathf.Max(up, dir.y * strength) : up);
        }

        /// <summary>How far (m) into a wall a foe may be struck still (one pressed to it, its point on the face).</summary>
        public const float WallInset = 0.1f;

        /// <summary>
        /// Does the line from <paramref name="from"/> to <paramref name="to"/> (in the picture plane) pass through one of
        /// the <paramref name="walls"/>, shrunk by <paramref name="inset"/>?
        /// </summary>
        public static bool WallBetween(Vector2 from, Vector2 to, IReadOnlyList<Rect> walls, float inset)
        {
            if (walls == null) return false;
            Vector2 d = to - from;
            for (int w = 0; w < walls.Count; w++)
            {
                Rect r = walls[w];
                float xMin = r.xMin + inset, xMax = r.xMax - inset, yMin = r.yMin + inset, yMax = r.yMax - inset;
                if (xMin >= xMax || yMin >= yMax) continue;
                // (the segment clipped to the box, slab by slab: anything left of it is inside)
                float t0 = 0f, t1 = 1f;
                if (!Clip(-d.x, from.x - xMin, ref t0, ref t1) || !Clip(d.x, xMax - from.x, ref t0, ref t1)
                    || !Clip(-d.y, from.y - yMin, ref t0, ref t1) || !Clip(d.y, yMax - from.y, ref t0, ref t1)) continue;
                if (t0 < t1) return true;
            }
            return false;
        }

        static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Abs(p) < 1e-9f) return q >= 0f;
            float r = q / p;
            if (p < 0f) { if (r > t1) return false; if (r > t0) t0 = r; }
            else { if (r < t0) return false; if (r < t1) t1 = r; }
            return true;
        }

        void EndTrail()
        {
            if (!trailing) return;
            trailing = false;
            if (Trail != null) Trail.End();
        }

        /// <summary>Damages whatever the capsule from <paramref name="a"/> to <paramref name="b"/> touches (once a swing).</summary>
        void Strike(Vector3 a, Vector3 b, float radius, VeilForm form, float z)
        {
            {
                HitZones.Capsule(a, b, radius, HitZones.Hero);
                int count = Physics.OverlapCapsuleNonAlloc(a, b, radius, buffer, hitMask, QueryTriggerInteraction.Collide);
                for (int k = 0; k < count; k++)
                {
                    var col = buffer[k];
                    if (col == null || col.transform.IsChildOf(transform)) continue;
                    var target = col.GetComponentInParent<IDamageable>();
                    if (target == null || hitThisSwing.Contains(target)) continue;

                    Vector3 point = col.ClosestPoint((a + b) * 0.5f);
                    // The drawing of a blow goes through walls, as in other games; what it strikes is only what he can
                    // reach: nothing behind a wall (the user: "kresba projde, ale za zdí nezasáhne"). Not counted as
                    // struck, so the same swing still takes it if it comes into the open.
                    if (veil.Anchor != null && WallBetween(veil.Anchor.position, point, veil.Simulation.Obstacles, WallInset)) continue;
                    hitThisSwing.Add(target);
                    var blow = veil.Combo.Current;
                    var info = new DamageInfo
                    {
                        amount = VeilCombatProfile.Damage(form) * blow.DamageScale * HeroProgress.DamageScale,
                        // (a rising strike out of the crouch throws it up rather than away)
                        knockback = veil.Rising
                            ? new Vector2(veil.Facing * VeilCombatProfile.Knockback(form) * 0.3f, VeilController.RiseKnock * (blow.finisher ? 1.2f : 1f))
                            : Throw(form, blow, point),
                        point = point,
                        kind = VeilCombatProfile.Kind(form),
                        source = gameObject,
                        // (the chain's last blow floors what it strikes: "po třetím seku padne")
                        floors = blow.finisher && form != VeilForm.Bow,
                    };
                    if (target.ReceiveHit(info))
                    {
                        HitZones.Capsule(a, b, radius, HitZones.Struck);
                        veil.NotifyHitLanded(); // feeds the scarf; a downward spear bounces the hero up
                        if (col.GetComponentInParent<IHostile>() != null) Hostiles.NoteExchange();
                        Hit?.Invoke(target, info);
                        // the finisher lands heavier: a longer stop, a harder shake, a bigger spray, a deeper sound
                        float heavy = blow.finisher ? 1.6f : 1f;
                        CombatFx.HitStop(CombatFx.HitStopFor(form, blow.finisher));
                        CombatFx.Shake((form == VeilForm.Shield ? 0.45f : 0.32f) * heavy);
                        // (the spray flies on with the blade, through depth too)
                        CombatFx.Burst(point, new Vector2(veil.Facing, 0.4f), CombatFx.Crimson, blow.finisher ? 56 : 34, 8f,
                                       VeilWeaponPose.SweepDirection(form, veil.AttackProgress));
                        // the cut: a stroke through the point struck, along the blade's way
                        Vector2 along = new Vector2(b.x - a.x, b.y - a.y);
                        Vector2 across = new Vector2(-along.y, along.x);
                        CombatFx.Slash(point, form == VeilForm.Spear ? new Vector2(veil.Facing, 0f) : across,
                                       blow.finisher ? 1.6f : 1.1f, blow.finisher ? 0.16f : 0.11f);
                        GameSound.Cut(GameSound.SwingOf(form));   // (the blade stops in it: no more whoosh)
                        GameSound.Play(blow.finisher ? Cue.HitHeavy : Cue.Hit);
                    }
                }
            }
        }
    }
}
