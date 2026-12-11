using System;
using System.Collections.Generic;
using CrimsonVeil.Core;
using CrimsonVeil.Player;
using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// Owns the <see cref="VeilSimulation"/>, switches forms (toggle) and drives attacks.
    /// Transformations are choreographed: hardening runs neck → tip as a wave, shapes morph with a
    /// winding swirl, and turning around squashes the weapon through its profile instead of snapping.
    /// Runs in LateUpdate after the hero is posed (<c>HeroAnimator</c>, order 0), so a weapon grows out of
    /// the hand where it is drawn this frame — never a frame behind in a fast swing.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class VeilController : MonoBehaviour
    {
        [SerializeField] VeilSettings settings = new VeilSettings();
        [SerializeField] Transform anchor;
        [SerializeField] PlayerController player;
        [Tooltip("Smoothing time of hardening / softening.")]
        [SerializeField] float transformTime = 0.36f;
        [Tooltip("Seconds for one weapon shape to morph into another.")]
        [SerializeField] float morphTime = 0.42f;
        [Tooltip("Which way the scarf winds into the palm: -1 swings the cloth up over the shoulder into the hand " +
                 "(+1 would sweep it down past the feet).")]
        [SerializeField] float spiralDirection = -1f;
        [SerializeField] float turnSpeed = 7f;
        [SerializeField] float idleDriftSpeed = 0.75f;
        [SerializeField] Vector2 wind = new Vector2(-0.3f, 0.05f);
        [SerializeField] Material arrowMaterial;
        [SerializeField] float arrowSpeed = 26f;
        [Tooltip("The hero's hand bone. When set, weapons grow out of the real hand instead of a fixed point.")]
        [SerializeField] Transform hand;
        [Tooltip("Forearm angle (degrees, facing space) at which the weapon shapes were designed.")]
        [SerializeField] float canonicalForearmAngle = -15f;
        [Tooltip("Extra blade turn while running at full speed (degrees, + = tip up). The blade leads in a forward guard.")]
        [SerializeField] float runGuardAngle = -25f;
        float forearmTurn;
        float forearmRaw;   // the forearm's own turn off the canonical, without the run's carry guard
        readonly WhipRod whipRod = new WhipRod();
        float carry;
        float swordGuard; // 0..1: how far the sword is laid into its low guard (see UpdateTargets)
        const float SwordGuardBlend = 0.1f;
        bool morphFromCloth;
        bool lunged;
        bool riseAwaited;
        /// <summary>This blow's swing has been heard (it is heard as the blade cuts: <see cref="CrimsonVeil.Combat.GameSound.SwingSoundAt"/>).</summary>
        bool swingHeard;
        float releaseTime = 99f;

        [Header("Whip")]
        bool whipCracked;
        Vector2[] restBuf, whipBuf, whipCoil, whipTaut, meltTaut;
        float whipOpen;
        float whipSlack;
        float meltSlack;
        float whipHold;
        bool meltRope;
        Vector2[] meltWorld, meltBack, ropeWorld;
        float ropeFromAt;
        /// <summary>Seconds over which the whip is taken onto its line (out of the scarf, off a ring it has let go).</summary>
        public const float WhipHoldEase = 0.1f;
        /// <summary>By when (blow progress) a written lash is wholly on its line.</summary>
        public const float WhipTakenUpBy = 0.08f;
        /// <summary>0 = the lash thrown and taut, 1 = hanging slack from the hand.</summary>
        public float WhipSlack => whipSlack;
        Func<Vector2, float> slackFloor;
        Func<Vector2, bool> slackBlocked;
        Vector3 slackAnchor;
        float slackScale = 1f;

        /// <summary>The floor's height under a point of the whip's shape (in the shape's own space).</summary>
        /// <summary>How far (m) over the floor a sword's point is kept (<see cref="LiftOffTheFloor"/>).</summary>
        public const float SwordOverFloor = 0.18f;   // (the springs carry the point a little past where it is laid, its ink is wide)

        /// <summary>
        /// The sword's blade (restBuf from the fist out) turned up round the fist, if its point would go into the floor,
        /// until the point is <see cref="SwordOverFloor"/> over it. (A cut ends low before him in the deep stance, and
        /// with the lunge's dip the first one ended with its point in the floor.)
        /// </summary>
        void LiftOffTheFloor(Vector3 a, Vector2 grip, int n)
        {
            float sx = Mathf.Abs(facingScale) < 0.3f ? Facing : facingScale;
            Vector2 tip = restBuf[n - 1], v = tip - grip;
            float length = v.magnitude;
            if (length < 0.1f) return;
            float floor = Simulation.FloorUnder(a.x + tip.x * sx, a.y + grip.y, 0.05f);
            if (float.IsNegativeInfinity(floor)) return;
            float lowest = floor - a.y + SwordOverFloor;
            if (tip.y >= lowest) return;
            float s = Mathf.Clamp((lowest - grip.y) / length, -1f, 1f);
            float now = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            float lifted = Mathf.Asin(s) * Mathf.Rad2Deg;
            if (v.x < 0f) lifted = 180f - lifted;   // (the point stays on its side of the fist)
            float turn = Mathf.DeltaAngle(now, lifted);
            int from = Mathf.Clamp(Mathf.CeilToInt(HandFraction * (n - 1)), 0, n - 1);
            for (int i = from; i < n; i++) restBuf[i] = VeilWeaponPose.Rotate(restBuf[i], grip, turn);
        }

        /// <summary>How high (m) over the floor a canted bow's lower tip stays (<see cref="CantOffTheFloor"/>), as it is
        /// seen against the floor he kneels on.</summary>
        public const float BowOverFloor = 0.2f;

        /// <summary>
        /// How much lower (m) a point of the weapon at <paramref name="x"/> just over the floor looks, set in the weapon's
        /// depth before him, than the same point at his own depth: the camera looks down, the nearer point is drawn
        /// lower. (The kneeling bow's tip was 0.25 m over the floor and was drawn on the floor's line, "luk při
        /// pokleknutí prochází podlahou".)
        /// </summary>
        float FloorParallax(float x, float floor, float bodyZ)
        {
            var cam = Camera.main;
            float plane = Simulation.WeaponPlane;
            if (cam == null || float.IsNaN(plane) || Mathf.Abs(plane - bodyZ) < 1e-3f) return 0f;
            Vector3 near = cam.WorldToScreenPoint(new Vector3(x, floor + 0.3f, plane));
            Vector3 at = cam.WorldToScreenPoint(new Vector3(x, floor, bodyZ));
            Vector3 up = cam.WorldToScreenPoint(new Vector3(x, floor + 1f, bodyZ));
            if (near.z <= 0f || at.z <= 0f || Mathf.Abs(up.y - at.y) < 1e-3f) return 0f;
            float looks = (near.y - at.y) / (up.y - at.y);   // how high the near point looks, at his depth
            return Mathf.Clamp(0.3f - looks, 0f, 0.5f);
        }

        /// <summary>
        /// The bow's limbs drawn in towards the grip along the bow (it is canted, turned about the arrow) until its lowest
        /// point is <see cref="BowOverFloor"/> over the floor; the arrow's line is kept.
        /// </summary>
        void CantOffTheFloor(Vector3 a, Vector2 grip, int n)
        {
            float sx = Mathf.Abs(facingScale) < 0.3f ? Facing : facingScale;
            float floor = Simulation.FloorUnder(a.x + grip.x * sx, a.y + grip.y, 0.05f);
            if (float.IsNegativeInfinity(floor)) return;
            float lowest = floor - a.y + BowOverFloor + FloorParallax(a.x + grip.x * sx, floor, a.z);
            int from = Mathf.Clamp(Mathf.CeilToInt(HandFraction * (n - 1)), 0, n - 1);
            float rad = aimTilt * Mathf.Deg2Rad;
            var axis = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));   // along the bow, across the arrow
            float k = 1f;
            for (int i = from; i < n; i++)
            {
                Vector2 d = restBuf[i] - grip;
                float along = Vector2.Dot(d, axis);
                float drop = grip.y - lowest;                    // how far under the grip the bow may reach
                float under = -(d.y);                             // how far under the grip this point is
                if (under <= 1e-3f || restBuf[i].y >= lowest) continue;
                // the part of its depth under the grip that comes from the bow's length (along), drawn in
                float fromAlong = -along * axis.y;
                if (fromAlong <= 1e-3f) continue;
                float rest = under - fromAlong;
                k = Mathf.Min(k, Mathf.Clamp01((drop - rest) / fromAlong));
            }
            if (k >= 1f) return;
            for (int i = from; i < n; i++)
            {
                Vector2 d = restBuf[i] - grip;
                float along = Vector2.Dot(d, axis);
                restBuf[i] = grip + d - axis * along * (1f - k);
            }
        }

        /// <summary>The top (m) of the ground the hero stands on, or last stood on - jumped or fell from (-infinity before
        /// he has stood anywhere). Only it, and what lies lower, is a floor to the whip: the undersides of what is over
        /// him are not (the lash thrown up into a ledge bounced off its underside and broke down: "reálně jde o ten, na
        /// kterém stojím, nebo jsem z něj vyskočil").</summary>
        float whipGround = float.NegativeInfinity;

        /// <summary>How far (m) over <see cref="whipGround"/> a floor or a wall's foot may be and still count as his.</summary>
        public const float WhipGroundSlop = 0.05f;

        void NoteWhipGround()
        {
            if (player == null || !player.IsGrounded) return;
            Vector3 feet = player.transform.position;
            float under = Simulation.FloorUnder(feet.x, feet.y + 0.1f, 0.3f);
            if (!float.IsNegativeInfinity(under)) whipGround = under;
        }

        /// <summary>The floor's height under a point of the whip's shape (in the shape's own space): the highest top
        /// under it no higher than his ground.</summary>
        float SlackFloor(Vector2 p)
        {
            float x = slackAnchor.x + p.x * slackScale, y = slackAnchor.y + p.y;
            if (float.IsNegativeInfinity(whipGround)) return Simulation.FloorUnder(x, y, 0.25f) - slackAnchor.y;
            float best = float.NegativeInfinity;
            var walls = Simulation.Obstacles;
            for (int o = 0; o < walls.Count; o++)
            {
                var r = walls[o];
                if (x < r.xMin || x > r.xMax || r.yMax > y + 0.25f || r.yMax > whipGround + WhipGroundSlop) continue;
                if (r.yMax > best) best = r.yMax;
            }
            return best - slackAnchor.y;
        }

        /// <summary>Is a point of the whip's shape inside a wall - one rising from his ground (or from lower)? What
        /// hangs over him the lash goes through, as a blow does.</summary>
        bool SlackBlocked(Vector2 p)
        {
            float x = slackAnchor.x + p.x * slackScale, y = slackAnchor.y + p.y;
            var walls = Simulation.Obstacles;
            bool known = !float.IsNegativeInfinity(whipGround);
            for (int o = 0; o < walls.Count; o++)
            {
                var r = walls[o];
                if (known && r.yMin > whipGround + WhipGroundSlop) continue;
                if (x > r.xMin && x < r.xMax && y > r.yMin && y < r.yMax - 0.05f) return true;
            }
            return false;
        }
        float sinceLash = 10f;
        /// <summary>Seconds the whip takes to coil back into the hand after a blow, and how long after the blow it
        /// starts to (a following lash throws it as it lies).</summary>
        public const float WhipCoilTime = 0.5f, WhipCoilDelay = 0.3f;
        /// <summary>How long (s) the cracked lash lies slack after a blow before it rises back into its flourish.</summary>
        public const float WhipLieTime = 1.4f;
        bool lashedOnce;
        /// <summary>0 = coiled in the hand, 1 = fully paid out.</summary>
        public float WhipOpen => whipOpen;
        const int TurnHistory = 128;
        readonly float[] turnTimes = new float[TurnHistory];
        readonly float[] turnValues = new float[TurnHistory];
        int turnHead = -1, turnCount;

        /// <summary>Fired when the whip's loop reaches the tip and it cracks.</summary>
        public event Action WhipCracked;
        /// <summary>Fired when the whip lashes round a grapple ring and the hero starts to swing.</summary>
        public event Action<CrimsonVeil.World.GrapplePoint> WhipLatched;

        /// <summary>The ring the whip is wrapped round (null when not swinging).</summary>
        public CrimsonVeil.World.GrapplePoint Latched { get; private set; }
        /// <summary>The ring an attack would catch right now (lit), or null.</summary>
        public CrimsonVeil.World.GrapplePoint GrappleCandidate { get; private set; }

        void RecordTurn(float at, float turn)
        {
            turnHead = (turnHead + 1) % TurnHistory;
            turnTimes[turnHead] = at;
            turnValues[turnHead] = turn;
            turnCount = Mathf.Min(turnCount + 1, TurnHistory);
        }

        /// <summary>The forearm turn (degrees) <paramref name="secondsAgo"/> seconds ago.</summary>
        Func<float, float> turnAgo, blowTurnAgo;

        /// <summary>Attack progress over which a lash in a blow stops its idle ripple.</summary>
        public const float WhipStillIn = 0.08f;

        /// <summary>The attack progress of the whip's written blow now being laid (<see cref="BlowTurnAgo"/>).</summary>
        float blowAt = -1f;

        /// <summary>
        /// The written lash's turn (degrees) <paramref name="secondsAgo"/> seconds ago: from the blow's own written turn
        /// (VeilWeaponPose.WhipBlowTurn), not from what was recorded frame by frame - the loop that rolls down the lash
        /// is the same every blow, whatever the frame rate or what the hand did before it (the user: "pohyb by měl být
        /// vždycky stejný"). Before the blow began: where it was wound up.
        /// </summary>
        float BlowTurnAgo(float secondsAgo)
        {
            float t = blowAt - secondsAgo / VeilFormLibrary.AttackDuration(VeilForm.Whip);
            return VeilWeaponPose.WhipBlowTurn(Mathf.Max(0f, t), AttackAim, WeaponStep);
        }

        float TurnAgo(float secondsAgo)
        {
            if (turnCount == 0) return forearmTurn;
            float at = time - secondsAgo;
            int idx = turnHead;
            for (int k = 0; k < turnCount - 1; k++)
            {
                int prev = (idx - 1 + TurnHistory) % TurnHistory;
                if (turnTimes[prev] <= at)
                {
                    float span = turnTimes[idx] - turnTimes[prev];
                    float u = span > 1e-6f ? Mathf.Clamp01((at - turnTimes[prev]) / span) : 1f;
                    return Mathf.LerpAngle(turnValues[prev], turnValues[idx], u);
                }
                idx = prev;
            }
            return turnValues[idx];
        }

        [Header("Bow string")]
        [Tooltip("The hand that draws the bow string (the other hand).")]
        [SerializeField] Transform drawHand;
        [SerializeField] Material stringMaterial;
        LineRenderer bowString;

        public VeilSimulation Simulation { get; private set; }
        /// <summary>How much of the scarf's S (VeilRestShape) it keeps at a full run.</summary>
        public const float RunShapeWeight = 0.85f;
        /// <summary>The scarf's strands as cloth of their own (the tongues that come off the band).</summary>
        public VeilStrands Strands { get; private set; }
        /// <summary>Current swing of the weapon in degrees (+ = up) — the arm animation follows it.</summary>
        public float CurrentSwing { get; private set; }
        public Transform Hand { get => hand; set => hand = value; }
        Vector2 handDelta;
        public VeilForm Form { get; private set; }
        /// <summary>Shape used for targets; stays on the last weapon while the veil softens back.</summary>
        public VeilForm ShapeForm { get; private set; }
        /// <summary>Overall hardness (0..1) — per-node values live in the simulation.</summary>
        public float Hardness { get; private set; }
        /// <summary>0..1 progress of the hardening wave.</summary>
        public float TransformProgress { get; private set; }
        public float HandFraction { get; private set; }
        public bool IsAttacking => attackTime >= 0f;
        /// <summary>The bow is formed and held ready between shots: drawn, its string in the drawing hand at his chest
        /// (the user: held in the outstretched hand, the other hand draws the string).</summary>
        public bool BowAtTheReady => ShapeForm == VeilForm.Bow && Form == VeilForm.Bow && TransformProgress > 0.6f && !IsAttacking;
        /// <summary>Normalised progress of the current attack (0..1), or -1 when not attacking.</summary>
        public float AttackProgress { get; private set; } = -1f;
        /// <summary>When (Time.time) the last arrow was loosed: the nocked one on the string is gone until it is
        /// nocked again (VeilRenderer).</summary>
        public float LastArrowAt { get; private set; } = -100f;
        /// <summary>The veil's glow (0..1): dimmed while smothered by ash. (Life itself is shown by the HUD.)</summary>
        public float Vitality { get; set; } = 1f;

        /// <summary>(v0.251.0) The scarf wound round him: a shroud over where he fell, the cocoon he kneels in reborn.
        /// Set by PlayerHealth each frame of a death, drawn by VeilRenderer (<see cref="VeilCocoon"/>).</summary>
        public VeilCocoon.Look Cocoon { get; set; }

        /// <summary>How much of the loose scarf there is (0..1): the lesser of its glow and its strength.</summary>
        public float LooseReach => Mathf.Min(Mathf.Clamp01(Vitality), Mathf.Lerp(0.3f, 1f, Charge != null ? Charge.Value : 1f));

        /// <summary>The loose scarf's length as a share of its full length, for a reach (torn short it is still a scarf).</summary>
        public static float LooseLength(float reach) => Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(reach));
        public int Facing => player != null && player.Motor != null ? player.Motor.Facing : 1;
        /// <summary>Smoothed facing (-1..1): passes through 0 while the hero turns round.</summary>
        public float FacingBlend => facingScale;
        public VeilSettings Settings => settings;

        /// <summary>Where the veil is tied (the neck). Setting it re-seats the cloth.</summary>
        public Transform Anchor
        {
            get => anchor;
            set
            {
                anchor = value != null ? value : transform;
                Simulation?.Reset(anchor.position);
            }
        }

        public event Action<VeilForm> FormChanged;
        public event Action<VeilForm> Attacked;
        /// <summary>A cast that could not happen (weapon not unlocked yet, or the scarf too short): the cloth flinches.</summary>
        public event Action<VeilForm> CastFizzled;
        public event Action<VeilForm> WeaponUnlocked;

        [Header("Casting")]
        [Tooltip("Weapons the hero has from the start; the rest are unlocked by relics found in the level.")]
        public VeilForm[] startUnlocked = { VeilForm.Sword, VeilForm.Spear, VeilForm.Whip, VeilForm.Shield, VeilForm.Bow };
        readonly System.Collections.Generic.HashSet<VeilForm> unlocked = new System.Collections.Generic.HashSet<VeilForm>();

        /// <summary>The scarf's strength — its length. Casts spend it, it grows back; full, it takes a hit for the hero.</summary>
        public VeilCharge Charge { get; } = new VeilCharge();
        /// <summary>True while the spear is thrust straight down from the air (it bounces the hero off what it hits).</summary>
        public bool ThrustingDown { get; private set; }
        /// <summary>True while the bow is held drawn. (Never, since the bow looses on the press; the drawn poses wait
        /// for a hold, should one come back.)</summary>
        public bool Drawing { get; private set; }
        /// <summary>The shield is raised and held (guarding, on the ground and in the air alike).</summary>
        public bool ShieldHeld { get; private set; }
        /// <summary>The shield was raised a moment ago: a blow landing now is parried.</summary>
        public bool InParryWindow => Form == VeilForm.Shield && sinceShieldRaised < VeilCasting.ParryWindow;
        /// <summary>The current weapon came from a cast (it melts back into cloth after the blow).</summary>
        public bool IsCast => castMode;

        Vector2[] shape, fromShape, current, meltFrom, meltPath, meltSpun;
        VeilForm meltForm;
        int meltRingStart;
        float morph = 1f;
        float meltT = -1f;
        /// <summary>0..1 how far the veil has morphed into the current weapon's shape.</summary>
        public float ShapeMorph => morph;
        /// <summary>True while a released weapon is being led back into the streaming scarf.</summary>
        public bool Melting => meltT >= 0f;
        float progressVel;
        float facingScale = 1f;
        float attackTime = -1f;
        bool arrowFired;
        float aimTilt, aimTiltTarget;
        /// <summary>How far (degrees, + up) the weapon is turned onto its aim right now: the bow and its nocked arrow
        /// point this way.</summary>
        public float AimTilt => aimTilt;
        float time;
        IPlayerInput input;
        bool castMode;
        VeilForm? pendingAttack, buffered;
        float lingerTimer = -1f, sinceShieldRaised = 99f, recoverTimer;
        /// <summary>True while the body recovers from a blow (no new blow can begin).</summary>
        public bool Recovering => recoverTimer > 0f;

        void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
            if (anchor == null) anchor = transform;
            Simulation = new VeilSimulation(settings, anchor.position) { UseNodeHardness = true };
            Strands = new VeilStrands(VeilStrands.FromDrawing());
            shape = new Vector2[Simulation.Count];
            fromShape = new Vector2[Simulation.Count];
            current = new Vector2[Simulation.Count];
            meltFrom = new Vector2[Simulation.Count];
            facingScale = Facing;
            foreach (var f in startUnlocked) unlocked.Add(f);
            // ...and the weapons he has learnt on the way (kept in the save: v0.215 - a continued game had lost them)
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm)))
                if (CrimsonVeil.Combat.HeroProgress.KnowsWeapon((int)f)) unlocked.Add(f);
        }

        public bool IsUnlocked(VeilForm form) => unlocked.Contains(form);

        /// <summary>A relic was found: the veil learns a new weapon.</summary>
        public void Unlock(VeilForm form)
        {
            if (form == VeilForm.Flow) return;
            CrimsonVeil.Combat.HeroProgress.LearnWeapon((int)form);
            if (!unlocked.Add(form)) return;
            WeaponUnlocked?.Invoke(form);
        }

        /// <summary>Replaces the set of known weapons (level start, tests).</summary>
        public void SetUnlocked(params VeilForm[] forms)
        {
            unlocked.Clear();
            foreach (var f in forms) unlocked.Add(f);
        }

        /// <summary>
        /// Casts a weapon like a spell: the scarf whirls into it (the transformation is the wind-up), strikes at
        /// once, and melts back into cloth after <see cref="VeilCasting.Linger"/> unless pressed again (combo) or
        /// another weapon is cast (the veil pours from one weapon straight into the next). Held weapons stay:
        /// the shield guards while its button is down, the bow stays drawn. The whip, cast at a lit ring, lashes
        /// round it. Costs scarf strength (<see cref="VeilCasting.Cost"/>).
        /// </summary>
        /// <summary>
        /// Hanging on a lip and coming up over it both his hands are on the stone: no weapon is cast there, and one in
        /// his hand when he catches the lip melts back into the scarf. (He could wield one hanging by one hand: at the
        /// wall he hung on, in front of his face.)
        /// </summary>
        public bool HandsOnALip => player != null && (player.Motor.State == MotorState.LedgeHang || player.Motor.State == MotorState.Climbing);

        public bool Cast(VeilForm form)
        {
            if (form == VeilForm.Flow || Disarmed) return false;
            if (HandsOnALip) return PressedOnALip(form);   // both hands are on the stone
            afterLip = null;
            if (!IsUnlocked(form)) { CastFizzled?.Invoke(form); return false; }
            if (Latched != null) return false;
            float cost = VeilCasting.Cost(form);

            // A blow is committed: nothing cuts it short (not even the whip's grapple). A press in the blow's last
            // moments (FollowWindow, with its recovery) follows it at once. One earlier is kept only while its button
            // stays held: held into the last moments it follows like one pressed there; let go before, it is let go too.
            // (Every press used to be remembered and follow the blow: a bow pressed during a shot loosed late, when it
            // was no longer expected, and pressed again then loosed twice. Then every early one was dropped, and a
            // chain felt unpredictable - v0.109 widened the window and carries a held press.)
            if (attackTime >= 0f || pendingAttack.HasValue || recoverTimer > 0f)
            {
                if (FreeIn() > FollowWindow) { heldEarly = form; return false; }
                buffered = form;
                return true;
            }

            if (form == VeilForm.Whip && GrappleCandidate != null && player != null)
            {
                if (!Charge.CanCast(cost)) { Fizzle(form); return false; }
                var ring = GrappleCandidate;
                BeginCast(form);
                if (player.TryGrapple(ring.transform.position))
                {
                    Charge.TryCast(cost);
                    Latched = ring;
                    whipOpen = 1f;
                    whipSlack = 0f;
                    pendingAttack = null;
                    WhipLatched?.Invoke(Latched);
                    return true;
                }
            }

            if (!Charge.TryCast(cost)) { Fizzle(form); return false; }
            if (Form != form || !castMode) BeginCast(form);
            pendingAttack = form;
            pendingTime = 0f;
            // (the press itself cuts a somersault short: he is upright by the time the weapon has formed)
            if (form != VeilForm.Shield && player != null) player.CutSomersault();
            if (form == VeilForm.Shield) sinceShieldRaised = 0f;
            return true;
        }

        VeilForm? afterLip;
        float afterLipAge;

        /// <summary>The weapon pressed while he climbed over a lip, cast as soon as he is up (null: none).</summary>
        public VeilForm? CastAfterLip => afterLip;

        /// <summary>A weapon pressed on a lip (hanging or climbing), whatever became of it: kept for the top, or refused.</summary>
        public event Action<VeilForm, bool> PressedOnLip;

        /// <summary>How long (s) a press made climbing over a lip waits for him to be up (the climb takes 0.8 s).</summary>
        public const float AfterLipMemory = 1.2f;

        /// <summary>
        /// A weapon pressed with both hands on the stone must not be lost without a sign (the user's rule: a press is
        /// never dropped silently). Climbing over the lip it is kept and cast the moment he is up - the climb is a
        /// committed move, like a blow, and a press during it follows it. Hanging, nothing he does next is certain
        /// (he may hang on, drop, climb), so it is refused visibly: a puff of ink at the hand, as a cast the scarf
        /// cannot make.
        /// </summary>
        bool PressedOnALip(VeilForm form)
        {
            if (player != null && player.Motor.State == MotorState.Climbing)
            {
                afterLip = form;
                afterLipAge = 0f;
                PressedOnLip?.Invoke(form, true);
                return true;
            }
            Fizzle(form);
            PressedOnLip?.Invoke(form, false);
            return false;
        }

        /// <summary>The press kept from the climb: cast once he is off the lip (or let go of when it is too old).</summary>
        void CastKeptFromLip(float dt)
        {
            if (!afterLip.HasValue) return;
            afterLipAge += dt;
            if (afterLipAge > AfterLipMemory) { afterLip = null; return; }
            if (HandsOnALip) return;
            var form = afterLip.Value;
            afterLip = null;
            Cast(form);
        }

        /// <summary>A press this close (s) to the end of a blow and its recovery follows it at once; an earlier one
        /// follows only if its button is still held here (0.15 s until v0.109: chains felt unheard).</summary>
        public const float FollowWindow = 0.3f;

        /// <summary>
        /// Seconds from a press to the blow, the same for every press: a weapon in hand and one still to form alike.
        /// (Until v0.109 the blow came when the weapon was half hard: at once with it in hand, a few frames later when
        /// it formed - one press struck sooner than another.)
        /// </summary>
        public const float CastStartup = 0.05f;

        VeilForm? heldEarly;
        float pendingTime;

        /// <summary>
        /// The blow pins the hero now (<see cref="MotorLogic.AttackPinned"/>): from the press until its cut is done -
        /// the end of its active part, or the arrow leaving the bow. Not on the whip's rope.
        /// </summary>
        public bool PinnedNow => Latched == null && (pendingAttack.HasValue || (attackTime >= 0f && AttackProgress < PinUntil(ShapeForm)));

        /// <summary>The share of a blow (0..1) until which it pins the hero.</summary>
        public static float PinUntil(VeilForm form)
            => form == VeilForm.Bow ? BowPinUntil : CrimsonVeil.Combat.VeilCombatProfile.ActiveWindow(form).y;

        /// <summary>The bow pins him until just after the arrow leaves (VeilWeaponPose.BowLooseAt).</summary>
        public const float BowPinUntil = VeilWeaponPose.BowLooseAt + 0.1f;

        /// <summary>Seconds until the blow under way and the body's recovery from it are over (0: free now).</summary>
        public float FreeIn()
        {
            if (pendingAttack.HasValue)
                return Mathf.Max(0f, CastStartup - pendingTime)
                       + VeilFormLibrary.AttackDuration(pendingAttack.Value) / Mathf.Max(0.01f, Combo.Current.Speed)
                       + VeilCasting.Recovery(pendingAttack.Value);
            if (attackTime < 0f) return Mathf.Max(0f, recoverTimer);
            float duration = VeilFormLibrary.AttackDuration(ShapeForm) / Mathf.Max(0.01f, Combo.Current.Speed);
            return Mathf.Max(0f, duration - attackTime) + VeilCasting.Recovery(ShapeForm) + Combo.Current.ExtraRecovery;
        }

        /// <summary>
        /// The scarf is spent: nothing to make the weapon of. It is shown - a puff of ink at the hand - and told
        /// (<see cref="CastFizzled"/>): a cast that fails must not look like a press that was not heard.
        /// </summary>
        void Fizzle(VeilForm form)
        {
            CastFizzled?.Invoke(form);
            Vector3 at = hand != null ? hand.position : transform.position + Vector3.up;
            CrimsonVeil.Combat.CombatFx.Burst(at, new Vector2(Facing * 0.4f, 0.6f), CrimsonVeil.Combat.CombatFx.Ink, 7, 2.5f);
        }

        void BeginCast(VeilForm form)
        {
            SetForm(form);
            castMode = true;
            lingerTimer = VeilCasting.Linger;
        }

        /// <summary>
        /// The hero was struck: the blow under way is broken off, a press waiting to follow it is lost and the combo
        /// starts again from the first blow. The weapon stays in the hand (it melts back as usual if not used).
        /// </summary>
        public void Interrupt(float recover)
        {
            bool broke = attackTime >= 0f || pendingAttack.HasValue || buffered.HasValue || Combo.Current.step >= 0;
            attackTime = -1f;
            AttackProgress = -1f;
            pendingAttack = null;
            buffered = null;
            heldEarly = null;
            Drawing = false;
            ThrustingDown = false;
            DownStrike = false;
            EndLowAndRise();
            aimTiltTarget = 0f;
            recoverTimer = Mathf.Max(recoverTimer, recover);
            Combo.Reset();
            if (broke) Interrupted?.Invoke();
        }

        /// <summary>
        /// The hero is dead (until he respawns): the veil casts nothing. (Hidden with the body, it used to go on
        /// striking - a blade floating where he fell cut an enemy down.)
        /// </summary>
        public bool Disarmed { get; set; }

        /// <summary>A hit broke off the hero's blow or combo.</summary>
        public event Action Interrupted;

        /// <summary>A blow of the veil landed: the scarf feeds on it; a downward spear bounces the hero up.</summary>
        public void NotifyHitLanded()
        {
            Charge.OnHitLanded();
            CrimsonVeil.Combat.HeroProgress.BlowLanded();   // (the knot of crimson a wound is bound with: v0.110)
            if ((ThrustingDown || DownStrike) && player != null && player.Motor != null)
            {
                player.Motor.Bounce();
                ThrustingDown = false;
                DownStrike = false;
            }
        }

        void Start()
        {
            input = player != null && player.InputSource != null ? player.InputSource : GetComponent<IPlayerInput>();
            FindBody();
        }

        // --- the body the cloth falls against (3D) -----------------------------------------------------------------

        /// <summary>A capsule of the body between two bones (or round one, b == a), its radius, and how far past each bone it runs.</summary>
        struct BodyPart { public Transform a, b; public float radius, overA, overB; }

        BodyPart[] bodyParts;
        Transform bodyModel, neckBone, headBone;

        /// <summary>
        /// The hero's body for the cloth, as capsules round his bones: the trunk (hips to chest), the shoulders (across
        /// them), the head, the arms, the legs. Found once (a search by name reads every bone's name).
        /// </summary>
        void FindBody()
        {
            var animator = GetComponentInChildren<CrimsonVeil.Player.HeroAnimator>();
            bodyModel = animator != null && animator.Model != null ? animator.Model : null;
            if (bodyModel == null) { bodyParts = new BodyPart[0]; return; }
            Transform F(string n) => RigJoint.FindDeep(bodyModel, n);
            neckBone = F("Neck"); headBone = F("Head");
            var list = new List<BodyPart>();
            void Add(string a, string b, float radius, float overA = 0f, float overB = 0f)
            {
                var ta = F(a); var tb = b == null ? ta : F(b);
                if (ta != null && tb != null) list.Add(new BodyPart { a = ta, b = tb, radius = radius, overA = overA, overB = overB });
            }
            Add("Hips", "Chest", BodyTrunk);
            Add("UpperArm.L", "UpperArm.R", BodyShoulders);
            Add("Head", null, BodyHead);
            Add("UpperArm.L", "LowerArm.L", BodyArm); Add("UpperArm.R", "LowerArm.R", BodyArm);
            Add("LowerArm.L", "Hand.L", BodyForearm); Add("LowerArm.R", "Hand.R", BodyForearm);
            Add("UpperLeg.L", "LowerLeg.L", BodyThigh); Add("UpperLeg.R", "LowerLeg.R", BodyThigh);
            Add("LowerLeg.L", "Foot.L", BodyShin); Add("LowerLeg.R", "Foot.R", BodyShin);
            bodyParts = list.ToArray();
        }

        /// <summary>Radii (m) of the body's capsules for the cloth.</summary>
        public const float BodyTrunk = 0.14f, BodyShoulders = 0.07f, BodyHead = 0.12f, BodyArm = 0.055f, BodyForearm = 0.045f,
                           BodyThigh = 0.075f, BodyShin = 0.055f;

        /// <summary>How far (m) the head's sphere sits up from the head bone.</summary>
        public const float HeadUp = 0.1f;

        /// <summary>Hands the simulation the body as it stands this frame, and the neck the scarf is wound round.</summary>
        void UpdateBody()
        {
            var body = Simulation.Body;
            body.Clear();
            if (bodyParts == null) FindBody();
            foreach (var p in bodyParts)
            {
                if (p.a == null || p.b == null) continue;
                Vector3 a = p.a.position, b = p.b.position;
                if (p.a == p.b)
                {
                    // the head: a sphere a little up from the bone
                    Vector3 up = headBone != null && neckBone != null ? (headBone.position - neckBone.position).normalized : Vector3.up;
                    a = b = a + up * HeadUp;
                }
                body.Add(new VeilSimulation.BodyCapsule(a, b, p.radius));
            }
            if (neckBone != null && headBone != null)
            {
                Vector3 up = headBone.position - neckBone.position;
                if (up.sqrMagnitude > 1e-6f) Simulation.NeckUp = up.normalized;
            }
            Simulation.NeckForward = bodyModel != null ? bodyModel.forward : new Vector3(Facing, 0f, 0f);
            Simulation.TowardsCamera = Vector3.back;
        }

        public void SetForm(VeilForm form)
        {
            if (form == Form) return;
            if (Latched != null && player != null) player.Motor.ReleaseSwing(); // the whip melts: the hero drops
            castMode = false;
            pendingAttack = null;
            ThrustingDown = false;
            DownStrike = false;
            EndLowAndRise();
            Drawing = false;
            aimTiltTarget = 0f;
            if (form == VeilForm.Flow && TransformProgress > 0.05f) releaseTime = 0f; // start exhaling
            // Back to cloth: the weapon's shape is led, neck first, into the streaming scarf.
            if (form == VeilForm.Flow && TransformProgress > 0.05f && ShapeForm != VeilForm.Flow)
            {
                Array.Copy(current, meltFrom, current.Length);
                meltT = 0f;
                meltRope = false;
                meltForm = ShapeForm;
                // (the slack whip is reeled in from where it lies: see UpdateMelt)
                meltSlack = ShapeForm == VeilForm.Whip && Latched == null && whipTaut != null && morph >= 1f ? whipSlack : 0f;
                if (meltSlack > 0f)
                {
                    if (meltTaut == null || meltTaut.Length != whipTaut.Length) meltTaut = new Vector2[whipTaut.Length];
                    Array.Copy(whipTaut, meltTaut, whipTaut.Length);
                }
                meltRingStart = Mathf.Clamp(Mathf.CeilToInt(HandFraction * (Simulation.Count - 1)), 1, Simulation.Count - 1);
            }
            Form = form;
            if (form != VeilForm.Flow)
            {
                StopMelt();
                // Morph from what the veil looks like right now: the previous weapon, or the loose cloth.
                morphFromCloth = !(TransformProgress > 0.05f && ShapeForm != VeilForm.Flow);
                if (!morphFromCloth) Array.Copy(current, fromShape, current.Length);
                else CaptureClothAsShape(fromShape);
                ShapeForm = form;
                HandFraction = VeilFormLibrary.BuildShape(form, shape);
                morph = 0f;
            }
            attackTime = -1f;
            Combo.End();
            FormChanged?.Invoke(form);
        }

        public void ToggleForm(VeilForm form) => SetForm(Form == form ? VeilForm.Flow : form);

        /// <summary>Seconds the veil keeps exhaling after a weapon is released.</summary>
        public const float ReleaseBreathDuration = 0.9f;

        /// <summary>
        /// Acceleration (m/s²) lifting the veil up and back after a weapon melts back into cloth,
        /// for release phase 0..1 (zero outside it).
        /// </summary>
        public static Vector2 ReleaseBreath(float phase, int facing)
        {
            if (phase <= 0f || phase >= 1f) return Vector2.zero;
            float k = Mathf.Sin(phase * Mathf.PI);
            return new Vector2(-facing * 9f, 16f) * k;
        }

        public bool Attack()
        {
            if (Disarmed || IsAttacking || recoverTimer > 0f) return false; // a blow plays to its end, then the body recovers
            if (Form == VeilForm.Flow || Hardness < 0.5f * VeilFormLibrary.Hardness(Form)) return false;
            if (Latched != null) return false;
            // The whip lashes round a ring in reach instead of cracking.
            if (Form == VeilForm.Whip && GrappleCandidate != null && player != null && player.TryGrapple(GrappleCandidate.transform.position))
            {
                Latched = GrappleCandidate;
                whipOpen = 1f;
                whipSlack = 0f;
                attackTime = -1f;
                WhipLatched?.Invoke(Latched);
                return true;
            }
            StartAttack();
            return true;
        }

        void StartAttack()
        {
            var blow = Combo.Begin(ShapeForm);
            swingHeard = ShapeForm == VeilForm.Bow;   // (the bow is heard when its string is let go, not when it is drawn)
            if (blow.morph)
            {
                // the morph strike: the scarf flares where it pours into the new weapon
                Vector3 at = hand != null ? hand.position : transform.position + Vector3.up;
                CrimsonVeil.Combat.CombatFx.Burst(at, new Vector2(Facing, 0.3f), CrimsonVeil.Combat.CombatFx.Crimson, 14);
            }
            ComboBlow?.Invoke(blow);
            attackTime = 0f;
            arrowFired = false;
            lunged = false;
            whipCracked = false;
            // (a blow with the whip throws it from wherever it is: out of the scarf it is not coiled first - the coil
            // hung at the fist as a knot of loops before every lash)
            if (ShapeForm == VeilForm.Whip) whipOpen = 1f;
            Drawing = false;
            // (a blow in the somersault cuts it short: he comes upright and strikes from there - PlayerController.CutSomersault)
            if (player != null && ShapeForm != VeilForm.Shield) player.CutSomersault();
            bool airborne = player != null && player.Motor != null && !player.IsGrounded;
            var motor = player != null ? player.Motor : null;
            // From the crouch: a low blow, played out in it. Just up out of it with up held: a rising strike.
            LowBlow = motor != null && VeilAim.LowBlow(player.IsGrounded, motor.IsCrouching, motor.IsSliding);
            Rising = motor != null && !LowBlow && !motor.IsCrouching && input != null
                     && VeilAim.RisingStrike(player.IsGrounded, sinceCrouched, input.AimY, ShapeForm);
            AttackAim = Rising ? AimNow(ShapeForm, false, 90f) : AimNow(ShapeForm, airborne);
            // (the whip's rising strike leaps once its lash has come over the top: VeilWeaponPose.WhipRiseAt)
            riseAwaited = Rising && ShapeForm == VeilForm.Whip;
            if (Rising && !riseAwaited && !motor.Rise()) Rising = false;
            if (LowBlow) motor.HoldLow = true;
            // (a level cut of the sword is written: VeilWeaponPose.SwordArc - aimed, low and rising blows keep the arm's)
            SwordCutWritten = ShapeForm == VeilForm.Sword && !LowBlow && !Rising && Mathf.Abs(AttackAim) < SwordWrittenAim;
            // (each blow of the chain its own cut: VeilWeaponPose.SwordArcs)
            ChainStep = Mathf.Max(0, blow.step);
            ThrustingDown = ShapeForm == VeilForm.Spear && airborne && AttackAim <= -80f;
            // (the spear's and the whip's level blows have their three ways too: VeilWeaponPose.SpearTurn, WhipLashes;
            // low, rising and steeply aimed ones are always the first)
            ChainWritten = (ShapeForm == VeilForm.Spear || ShapeForm == VeilForm.Whip) && !LowBlow && !Rising && !ThrustingDown
                           && Mathf.Abs(AttackAim) < SwordWrittenAim;
            // (the spear's second thrust is driven up at a slant - aimed so, the arm and the shaft in one line: turned
            // through the thrust round the fist, the shaft broke at the hand - the user: "proč zalamuješ při útoku kopí")
            if (ShapeForm == VeilForm.Spear && ChainWritten) AttackAim += VeilWeaponPose.SpearChainAim(ChainStep);
            // A strike under the feet in the air (sword or spear) bounces the hero up off what it hits.
            DownStrike = airborne && AttackAim <= -60f && (ShapeForm == VeilForm.Sword || ShapeForm == VeilForm.Spear);
            // The sword, spear and whip are aimed by the arm (HeroAttackChoreography); the bow turns itself.
            // (Without an arm rig, e.g. a bare test body, the weapon itself is turned instead.)
            // The spear and the bow don't turn with the forearm (VeilFormLibrary.ForearmFollow): they turn themselves,
            // the arm only reaches that way.
            bool armDriven = hand != null && hand.parent != null;
            bool turnsItself = ShapeForm == VeilForm.Bow || ShapeForm == VeilForm.Spear || !armDriven;
            aimTiltTarget = ThrustingDown ? VeilCasting.DownThrustTilt : turnsItself ? AttackAim : 0f;
            // A sword driven down turns the wrist too, so the point goes straight down (the blade otherwise sits
            // well up off the forearm, as it is gripped); it turns over the wind-up.
            if (armDriven && ShapeForm == VeilForm.Sword && AttackAim < 0f)
                aimTiltTarget = SwordDownWrist * Mathf.Clamp01(-AttackAim / 90f);
            // Low, the spear's point dips to the ankles.
            if (LowBlow && ShapeForm == VeilForm.Spear) aimTiltTarget = AttackAim + SpearLowDip;
            // (the spear swings round onto its line during the draw-back instead of jumping there)
            if (ThrustingDown || (turnsItself && ShapeForm != VeilForm.Spear)) aimTilt = aimTiltTarget;
            Attacked?.Invoke(Form);
        }

        /// <summary>The blow under way is a level cut of the sword, laid on its written arc (VeilWeaponPose.SwordArc).</summary>
        public bool SwordCutWritten { get; private set; }
        /// <summary>Which blow of its chain the blow under way is (the sword: 0 down, 1 up, 2 round him; the spear:
        /// straight, rising, twirled; the whip: over the top, underhand, the great overhead lash).</summary>
        public int ChainStep { get; private set; }
        /// <summary>The spear's or whip's blow under way is a level one, which goes the chain step's own way.</summary>
        public bool ChainWritten { get; private set; }
        /// <summary>The chain step the spear's or whip's blow under way goes by (0 when it is not a level one).</summary>
        int WeaponStep => ChainWritten ? ChainStep : 0;

        /// <summary>Up to how steep an aim (degrees) a sword's cut is the written level one.</summary>
        public const float SwordWrittenAim = 35f;

        /// <summary>Wrist turn (degrees) of a sword driven straight down: the point goes under the feet.</summary>
        public const float SwordDownWrist = -40f;

        /// <summary>How far (degrees) a low thrust's point dips below level: it runs just over the floor.</summary>
        public const float SpearLowDip = -3f;

        /// <summary>The blow under way was struck from the crouch: low, and he stays down for it (VeilAim.LowBlow).</summary>
        public bool LowBlow { get; private set; }

        /// <summary>The blow under way is a rising strike out of the crouch: it carried him up (VeilAim.RisingStrike).</summary>
        public bool Rising { get; private set; }

        /// <summary>Seconds since the hero was last crouched on the ground (0 while crouched).</summary>
        float sinceCrouched = 99f;

        /// <summary>0..1 how far the shield's ring has drawn in round the crouched body (it fits a tunnel).</summary>
        public float ShieldLow { get; private set; }

        /// <summary>
        /// The shield's ring round the crouched body: this share of its size across and up (an oval, as the crouched
        /// body is taller than it is wide: round the whole of it, the head too, and still within a 1.35 m tunnel).
        /// </summary>
        // (the same ring round the crouched body as before the shield was drawn after the concept: its centre and
        // radius changed, these keep the crouched ring where it was)
        public static readonly Vector2 LowShieldScale = new Vector2(0.707f, 0.769f);

        /// <summary>How far (m) the crouched ring's centre rides up from the standing one's (to the crouched body's middle).</summary>
        public const float LowShieldLift = 0.27f;

        /// <summary>The shield ring's centre from the neck (facing right): it rides up round the crouched body.</summary>
        public Vector2 ShieldCentre => VeilFormLibrary.ShieldCenter + new Vector2(0f, LowShieldLift * Mathf.SmoothStep(0f, 1f, ShieldLow));

        /// <summary>Share of the usual lunge a low blow steps in with.</summary>
        public const float LowLunge = 0.5f;

        /// <summary>A rising strike throws what it hits up: this upward knock (m/s).</summary>
        public const float RiseKnock = 8f;

        void EndLowAndRise()
        {
            LowBlow = false;
            Rising = false;
            riseAwaited = false;
            if (player != null && player.Motor != null) player.Motor.HoldLow = false;
        }

        /// <summary>Direction (degrees from the facing, +up) the current blow is aimed in, aim assist included.</summary>
        public float AttackAim { get; private set; }

        /// <summary>The chain of blows: where the current blow stands in it, the finisher, the morph strike.</summary>
        public VeilCombo Combo { get; } = new VeilCombo();
        /// <summary>A blow began, with its place in the chain (sound, effects).</summary>
        public event Action<VeilCombo.Blow> ComboBlow;
        /// <summary>The current blow is a strike under the feet in the air (it bounces the hero off a hit).</summary>
        public bool DownStrike { get; private set; }

        readonly Collider[] aimBuffer = new Collider[32];
        readonly List<Vector2> aimTargets = new List<Vector2>();

        float aimKeyed; // the eight-way direction chosen for the current blow (before the assist)

        /// <summary>The eight-way aim from the direction keys / stick, turned onto a target in the assist cone.</summary>
        float AimNow(VeilForm form, bool airborne, float? keyed = null)
        {
            float limit = VeilAim.Limit(form);
            if (limit <= 0f || input == null) return 0f;
            float angle = Mathf.Clamp(keyed ?? VeilAim.Direction(input.MoveX, input.AimY, airborne, form, LowBlow), -limit, limit);
            aimKeyed = angle;
            float reach = VeilAim.Reach(form);
            Vector3 a = anchor != null ? anchor.position : transform.position;
            aimTargets.Clear();
            int count = Physics.OverlapSphereNonAlloc(a, reach, aimBuffer, ~0, QueryTriggerInteraction.Collide);
            var root = transform.root;
            for (int i = 0; i < count; i++)
            {
                var c = aimBuffer[i];
                if (c == null || !c.enabled || c.transform.IsChildOf(root)) continue;
                if (c.GetComponentInParent<CrimsonVeil.Combat.IDamageable>() == null) continue;
                aimTargets.Add(c.bounds.center);
            }
            int facing = Facing;
            if (Mathf.Abs(input.MoveX) > 0.3f) facing = input.MoveX > 0f ? 1 : -1; // the hero turns into the blow
            // Aim from where the blow leaves: an arrow flies from the bow hand, not the neck.
            Vector3 from = form == VeilForm.Bow ? ArrowOrigin(a, facing) : a;
            return VeilAim.Assist(angle, from, facing, aimTargets, reach, limit, VeilAim.ConeOf(form));
        }

        /// <summary>Pending blows, held weapons, follow-ups, and melting back into cloth after a cast.</summary>
        void UpdateCasting(float dt)
        {
            sinceShieldRaised += dt;
            // The blow comes the moment the weapon is firm: the transformation is its wind-up.
            if (pendingAttack.HasValue) pendingTime += dt;
            if (pendingAttack.HasValue && Form == pendingAttack.Value && pendingTime >= CastStartup)
            {
                pendingAttack = null;
                bool guard = Form == VeilForm.Shield && input != null && input.CastHeld(VeilForm.Shield);
                if (!guard) StartAttack();
            }
            // (The bow looses on the press, held or not, aimed the way he holds as it looses - as every weapon strikes
            // on the press. Held, it used to stay drawn until let go: a press held a moment too long did not shoot.)
            Drawing = false;
            // Shield held: it guards (and drains the scarf) - in the air too, where he falls as ever: only the scarf glides.
            bool shieldHeld = Form == VeilForm.Shield && castMode && input != null && input.CastHeld(VeilForm.Shield)
                              && Charge.Drain(VeilCasting.ShieldHoldDrain, dt);
            ShieldHeld = shieldHeld;
            if (player != null && player.Motor != null)
            {
                var m = player.Motor;
                m.AttackPinned = PinnedNow;
                Charge.Capacity = CrimsonVeil.Combat.HeroProgress.ScarfCapacity;   // (a longer scarf, bought at an altar)
                m.ScarfGlide = Form == VeilForm.Flow && Charge.Value > 0.02f;
                if (m.IsGliding && m.GlideTime <= 0f && Form == VeilForm.Flow) Charge.Drain(VeilCasting.GlideDrain, dt);
                bool low = VeilAim.LowBlow(m.IsGrounded, m.IsCrouching, m.IsSliding);
                sinceCrouched = low ? 0f : sinceCrouched + dt;
                // the ring round the crouched body draws in (round the standing one it went into the floor)
                ShieldLow = Mathf.MoveTowards(ShieldLow, ShapeForm == VeilForm.Shield && low ? 1f : 0f, dt / 0.15f);
                // (a low blow keeps him down until it ends; a drawn bow too, while it is held)
                if (LowBlow && attackTime < 0f) EndLowAndRise();
            }
            if (recoverTimer > 0f) recoverTimer -= dt;
            Combo.Tick(dt);
            // A press late in a blow follows it up once it is spent and the body has recovered (combo, or pour
            // into another weapon).
            // A press made early in the blow, its button still held now its last moments are here, follows it.
            if (heldEarly.HasValue && FreeIn() <= FollowWindow)
            {
                if (!buffered.HasValue && input != null && input.CastHeld(heldEarly.Value)) buffered = heldEarly;
                heldEarly = null;
            }
            if (buffered.HasValue && attackTime < 0f && !pendingAttack.HasValue && recoverTimer <= 0f)
            {
                var next = buffered.Value;
                buffered = null;
                Cast(next);
            }
            // A cast weapon lingers for a follow-up, then melts back into cloth.
            if (castMode && Form != VeilForm.Flow)
            {
                if (attackTime >= 0f || pendingAttack.HasValue || shieldHeld || Drawing || Latched != null
                    || (buffered.HasValue && recoverTimer > 0f)) lingerTimer = VeilCasting.Linger;
                else
                {
                    lingerTimer -= dt;
                    if (lingerTimer <= 0f) SetForm(VeilForm.Flow);
                }
            }
            aimTilt = Mathf.MoveTowardsAngle(aimTilt, aimTiltTarget, 480f * dt);
            Charge.Tick(dt);
        }

        void LateUpdate() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            using var marker = CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.Veil);
            time += dt;

            UpdateGrapple();
            if (HandsOnALip && Latched == null && (Form != VeilForm.Flow || IsAttacking || pendingAttack.HasValue || buffered.HasValue))
            {
                Interrupt(0f);
                SetForm(VeilForm.Flow);
            }
            CastKeptFromLip(dt);
            if (input != null)
            {
                var cast = input.CastPressed;
                if (cast.HasValue) Cast(cast.Value);
            }

            float goal = Form == VeilForm.Flow ? 0f : 1f;
            // A cast snaps into shape (the transformation is the blow's wind-up) and melts back into cloth quickly.
            float tTime = Form == VeilForm.Flow ? VeilCasting.MeltTime
                : castMode ? VeilTransform.FormHardenTime(Form, VeilCasting.CastTransformTime) : transformTime;
            float mTime = VeilTransform.FormMorphTime(ShapeForm, castMode ? VeilCasting.CastMorphTime : morphTime);
            TransformProgress = Mathf.SmoothDamp(TransformProgress, goal, ref progressVel, tTime * 0.4f, Mathf.Infinity, dt);
            if (Mathf.Abs(TransformProgress - goal) < 0.002f) { TransformProgress = goal; progressVel = 0f; }
            Hardness = VeilFormLibrary.Hardness(ShapeForm) * TransformProgress;
            morph = Mathf.Min(1f, morph + dt / Mathf.Max(0.01f, mTime));
            UpdateCasting(dt);

            int facing = Facing;
            facingScale = Mathf.MoveTowards(facingScale, facing, dt * turnSpeed);
            Vector3 a = anchor.position;

            // Releasing a weapon, the flame exhales back over the shoulder instead of pooling at the feet.
            UpdateSenses(dt, a);
            // Danger near: the scarf bristles — quick, nervous gusts.
            Simulation.Wind = wind + new Vector2(Mathf.Sin(time * 23f), Mathf.Sin(time * 31f + 1.3f)) * (2.4f * Danger);
            releaseTime += dt;
            Simulation.Breath = Form == VeilForm.Flow ? ReleaseBreath(releaseTime / ReleaseBreathDuration, facing) : Vector2.zero;
            // Horizontal: the veil streams behind, it doesn't rise — unless it senses a secret and leans towards it.
            Vector2 flow = new Vector2(-facing, 0f) * idleDriftSpeed;
            if (Form == VeilForm.Flow && HintPull > 0f) flow = Vector2.Lerp(flow, HintDirection * idleDriftSpeed * 2.4f, Mathf.SmoothStep(0f, 1f, HintPull));
            Simulation.AmbientFlow = flow;
            // The somersault: the scarf is swept round with the body and winds about it, then unwinds.
            float wrap = player != null ? player.FlipWrap : 0f;
            Simulation.SwirlWeight = wrap;
            if (wrap > 0f)
            {
                Simulation.SwirlCenter = (Vector2)player.transform.position + Vector2.up * Somersault.Pivot;
                // Whirl with the body as it turns (slow-fast-slow), and run down smoothly as it lets go.
                float bodySpin = Somersault.AngularVelocity(player.FlipProgress, player.FlipFacing);
                Simulation.SwirlSpeed = Mathf.Lerp(Simulation.SwirlSpeed, bodySpin, 1f - Mathf.Exp(-14f * dt));
                // the cloth trails the turn: facing right the body turns clockwise, the scarf winds anticlockwise
                Simulation.WrapTrail = player.FlipFacing;
            }
            else Simulation.SwirlSpeed = 0f;

            UpdateNodeHardness();
            NoteWhipGround();
            if (TransformProgress > 0f && ShapeForm != VeilForm.Flow) UpdateTargets(a, dt);
            UpdateMelt(a, dt);
            if (attackTime < 0f) { AttackProgress = -1f; CurrentSwing = 0f; }

            Simulation.Hardness = Hardness;
            // The hilt / handle / grip is in the fist from the moment of the cast; the rest of the weapon grows out of it.
            if (ShapeForm != VeilForm.Flow && VeilFormLibrary.HeldSpan(ShapeForm, out float heldFrom, out float heldTo))
            {
                Simulation.HeldFrom = heldFrom; Simulation.HeldTo = heldTo;
                Simulation.HeldWeight = Mathf.SmoothStep(0f, 1f, TransformProgress / 0.12f);
            }
            else Simulation.HeldWeight = 0f;
            // The whip lies exactly on its line: thrown it goes with its handle (VeilWeaponPose.WhipDriven), let go it
            // falls slack from the stock (WhipSlack), round a ring it is taut under his weight (WhipOnRing). Only while
            // it is still forming out of the scarf for a blow, and melting back into it, is it the cloth's. (Left supple
            // after the crack and on the ring, the scarf's own shape pulled its soft end back behind his neck: it
            // crumpled into ripples, stood out level in the air, and round a ring its end hung up to 2 m short of the
            // iron. Held on while it melted, it was swung round the hand by the unwinding and the scarf fell in a heap
            // at his feet.) The hold comes on over a moment, so nothing jumps onto the line.
            // A written lash is taken onto its line from its first frame, fully within WhipTakenUpBy of the blow: the
            // scarf it is formed from (fluttering, whirled by a somersault, dragged by a run) is forgotten at once, so
            // the wind-up is the same every time. (Left to the cloth until an eighth of the blow and eased on over 0.1 s
            // more, the wind-up went up to 0.7 m another way out of a somersault.)
            bool lashing = ShapeForm == VeilForm.Whip && Form == VeilForm.Whip && Latched == null && AttackProgress >= 0f && !LowBlow;
            bool onItsLine = ShapeForm == VeilForm.Whip && Form == VeilForm.Whip
                             && (Latched != null || morph >= 1f || lashing || !(AttackProgress >= 0f && AttackProgress < VeilWeaponPose.WhipWoundAt * 0.5f));
            whipHold = onItsLine ? Mathf.MoveTowards(whipHold, 1f, dt / WhipHoldEase) : 0f;
            if (lashing) whipHold = Mathf.Max(whipHold, Mathf.Clamp01(AttackProgress / WhipTakenUpBy));
            Simulation.HeldBeyond = Mathf.SmoothStep(0f, 1f, whipHold);
            // The shield's ring, once it has been thrown round him, is held on its circle the same way. (Left to the
            // cloth's springs its free end could not keep up with a body running at 8 m/s, and least of all with one
            // turning round from it: it trailed in to the body - to a tenth of the ring's radius - and a gap of 0.8 m
            // opened in the ring for half a second after every turn.)
            bool ringFormed = ShapeForm == VeilForm.Shield && Form == VeilForm.Shield && morph >= 1f;
            shieldHold = ringFormed ? Mathf.MoveTowards(shieldHold, 1f, dt / ShieldHoldEase) : 0f;
            if (shieldHold > 0f)
            {
                float hold = Mathf.SmoothStep(0f, 1f, shieldHold);
                Simulation.HeldFrom = HandFraction;
                Simulation.HeldTo = HandFraction;
                Simulation.HeldWeight = hold;
                Simulation.HeldBeyond = 1f;
            }
            Simulation.DriftDirection = -Facing;
            // The animation sheet's S-shape (VeilRestShape): held firmly at rest, eased off at a run, while turning
            // round, in a somersault, when it senses a secret or bristles at danger.
            float bodySpeed = Mathf.Abs(Simulation.AnchorVelocity.x);
            // (at a run it keeps most of its S: eased off further, the wind drew it out into a straight streamer)
            // (turning round it is not dropped all at once: the simulation swings it over from the neck to the tip)
            Simulation.RestShapeWeight = (1f - wrap) * Mathf.Lerp(1f, RunShapeWeight, Mathf.Clamp01(bodySpeed / 7f))
                                         * (1f - Mathf.SmoothStep(0f, 1f, HintPull)) * (1f - 0.5f * Danger);
            // Falling or leaping, the S streams against the motion (up behind him in a fall), eased in and out.
            float tiltWanted = TrailTiltFor(Simulation.AnchorVelocity) * (1f - wrap);
            // (it settles back level more slowly than it tilts: landing, the scarf sinks down behind him - swung down
            // within an eighth of a second it slapped onto the floor and crumpled)
            bool settling = Mathf.Abs(tiltWanted) < Mathf.Abs(Simulation.TrailTilt);
            Simulation.TrailTilt = Mathf.MoveTowards(Simulation.TrailTilt, tiltWanted, dt * (settling ? TrailTiltSettle : TrailTiltRate));
            // The shield's ring circles round the body on its own: once it has formed it is not tied to the hand.
            // (Only once the ring has been thrown round: cut loose earlier, the scarf hung torn off the neck.)
            Simulation.DetachedAfter = ShapeForm == VeilForm.Shield && TransformProgress > 0.3f && morph > 0.6f
                ? Mathf.Clamp(Mathf.CeilToInt(HandFraction * (Simulation.Count - 1)) - 1, 0, Simulation.Count - 2) : -1;
            GatherObstacles(a);
            UpdateBody();
            // the loose scarf is as long as its strength: it shrinks quickly when spent or torn and grows back with it
            Simulation.LengthScale = Mathf.MoveTowards(Simulation.LengthScale, LooseLength(LooseReach), dt * 1.5f);
            Simulation.Step(dt, a);
            Strands?.Step(dt, Simulation);
            UpdateBowString();
            UpdateWhipHandle();
        }

        /// <summary>Radians per second the scarf's tilt into a fall or leap follows the motion.</summary>
        public const float TrailTiltRate = 10f;
        /// <summary>Radians per second the tilt settles back level at (landing, coming out of a leap).</summary>
        public const float TrailTiltSettle = 4f;
        /// <summary>The steepest the S tilts: up behind a falling hero, down behind a rising one.</summary>
        public const float MaxTiltUp = 1.25f, MaxTiltDown = 0.5f;

        /// <summary>
        /// How far (radians, + = tail up) the sheet's S tilts for the hero moving at <paramref name="v"/>: it streams
        /// opposite the motion, but only fast vertical motion counts (a hop or a step down leaves it level), and the
        /// horizontal run and its breeze keep it from standing straight up.
        /// </summary>
        public static float TrailTiltFor(Vector3 v)
        {
            float vy = v.y;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 4f, Mathf.Abs(vy)));
            float angle = Mathf.Atan2(-vy, Mathf.Abs(v.x) + 3f);
            return Mathf.Clamp(angle * k, -MaxTiltDown, MaxTiltUp);
        }

        /// <summary>0..1: how close a living enemy is (the scarf bristles).</summary>
        public float Danger { get; private set; }

        /// <summary>
        /// The hero is in a fight (<see cref="CrimsonVeil.Combat.CombatState"/>): a hostile is after him and can see him, or
        /// blows were exchanged a moment ago. In a fight the rings are left alone - they are for getting about and for
        /// puzzles - so the whip always strikes and no ring lights up; the scarf bristles.
        /// </summary>
        public bool InCombat => Fight.InCombat;
        /// <summary>The hero's sense of a fight: hostiles after him and in sight, blows exchanged.</summary>
        public CrimsonVeil.Combat.CombatState Fight { get; } = new CrimsonVeil.Combat.CombatState();
        int seenExchanges = -1;
        bool engagedInSight, hostileNear;
        /// <summary>0..1 pull of a secret nearby, and the direction to it (the loose scarf leans that way).</summary>
        public float HintPull { get; private set; }
        public Vector2 HintDirection { get; private set; }
        const float DangerRadius = 6f;
        float senseTimer, dangerTarget;
        readonly RaycastHit[] sightHits = new RaycastHit[8];

        /// <summary>Is a hostile after the hero and in his sight, is any living one near at all?</summary>
        void SenseFight(Vector3 a)
        {
            engagedInSight = false;
            hostileNear = false;
            var all = CrimsonVeil.Combat.Hostiles.All;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h == null || (h as UnityEngine.Object) == null || !h.IsAlive) continue;
                Vector3 p = h.HostilePosition;
                float d = Vector2.Distance(p, a);
                if (d > CrimsonVeil.Combat.CombatState.NearRadius) continue;
                hostileNear = true;
                if (engagedInSight || d > CrimsonVeil.Combat.CombatState.EngageRadius || !h.EngagedWithHero) continue;
                if (InSight(a, p, h.transform)) engagedInSight = true;
            }
        }

        /// <summary>No wall between the hero's neck and the hostile (its own colliders and his don't count).</summary>
        bool InSight(Vector3 from, Vector3 to, Transform hostile)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            int n = Physics.RaycastNonAlloc(from, d / len, sightHits, len, ~0, QueryTriggerInteraction.Ignore);
            var root = transform.root;
            for (int i = 0; i < n; i++)
            {
                var t = sightHits[i].collider.transform;
                if (t.IsChildOf(root) || t.IsChildOf(hostile)) continue;
                return false;
            }
            return true;
        }
        bool relicsChecked;
        readonly Collider[] senseBuffer = new Collider[24];

        /// <summary>The scarf as a mute companion: it leans towards secrets and bristles when enemies are near.</summary>
        void UpdateSenses(float dt, Vector3 a)
        {
            // Relics already behind the hero when play starts (play from here, a checkpoint) are his.
            if (!relicsChecked && time > 0.05f)
            {
                relicsChecked = true;
                foreach (var r in VeilRelic.All)
                    if (r != null && !r.Collected && (r.transform.position.x < transform.position.x - 1f || IsUnlocked(r.form))) r.Collect(this, quiet: true);
            }
            HintDirection = CrimsonVeil.World.VeilHint.Pull(a, out float pull);
            HintPull = pull;

            senseTimer -= dt;
            if (senseTimer <= 0f)
            {
                senseTimer = 0.25f;
                dangerTarget = 0f;
                int count = Physics.OverlapSphereNonAlloc(a, DangerRadius, senseBuffer, ~0, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; i++)
                {
                    var c = senseBuffer[i];
                    if (c == null || c.transform.IsChildOf(transform)) continue;
                    bool alive = false;
                    var who = Being(c);
                    if (who is CrimsonVeil.Combat.CreatureBase creature) alive = !creature.IsDead;
                    else if (who is CrimsonVeil.Combat.Enemy enemy) alive = enemy.Health != null && !enemy.Health.IsDead;
                    if (!alive) continue;
                    float d = Vector2.Distance(c.ClosestPoint(a), a);
                    dangerTarget = Mathf.Max(dangerTarget, 1f - d / DangerRadius);
                }
                SenseFight(a);
                if (Fight.InCombat) dangerTarget = Mathf.Max(dangerTarget, 0.45f);   // in a fight the scarf bristles
            }
            int exchanges = CrimsonVeil.Combat.Hostiles.Exchanges;
            if (seenExchanges >= 0 && exchanges != seenExchanges) Fight.Exchange();
            seenExchanges = exchanges;
            Fight.Tick(dt, engagedInSight, hostileNear);
            Danger = Mathf.MoveTowards(Danger, dangerTarget, dt * 3f);
        }

        /// <summary>Lights the ring the whip would catch; lets go of the ring when the swing has ended.</summary>
        void UpdateGrapple()
        {
            if (Latched != null && (player == null || !player.Motor.IsSwinging))
            {
                Latched = null;
                whipHold = 0f;
                // Let go of the ring, the whip melts back into the scarf at once, from the taut rope it was. (Kept in
                // the hand for a moment more, it sprang back to its own length and was whirled about by the somersault
                // he leaves the ring with: its tip leapt up to 2.8 m in a frame.)
                if (castMode && Form == VeilForm.Whip)
                {
                    SetForm(VeilForm.Flow);
                    if (meltT >= 0f)
                    {
                        // (it is reeled in from where it hangs in the world - see UpdateMelt: its shape kept in his own
                        // left-and-right was thrown over to his other side as he turned round letting go)
                        meltRope = true;
                        int n = Simulation.Count;
                        if (meltWorld == null || meltWorld.Length != n) meltWorld = new Vector2[n];
                        for (int i = 0; i < n; i++) meltWorld[i] = Simulation.Positions[i];
                    }
                }
            }
            CrimsonVeil.World.GrapplePoint candidate = null;
            // Any ring in reach lights up once the hero knows the whip and has the strength to cast it.
            // (not in a fight: there the whip is a weapon)
            if (Latched == null && player != null && !InCombat && IsUnlocked(VeilForm.Whip) && Charge.CanCast(VeilCasting.Cost(VeilForm.Whip)))
                candidate = CrimsonVeil.World.GrapplePoint.FindBest(player.GripPosition, Facing, ~0);
            if (candidate != GrappleCandidate)
            {
                if (GrappleCandidate != null) GrappleCandidate.SetHighlighted(false);
                if (candidate != null) candidate.SetHighlighted(true);
                GrappleCandidate = candidate;
            }
        }

        /// <summary>A thin crimson string between the bow tips, pulled back by the drawing hand.</summary>
        void UpdateBowString()
        {
            bool show = ShapeForm == VeilForm.Bow && Hardness > 0.5f * VeilFormLibrary.Hardness(VeilForm.Bow);
            if (!show)
            {
                if (bowString != null) bowString.enabled = false;
                BowStringMiddle = null;
                BowBraceMiddle = null;
                return;
            }
            if (bowString == null)
            {
                var go = new GameObject("BowString");
                go.transform.SetParent(transform, false);
                bowString = go.AddComponent<LineRenderer>();
                bowString.positionCount = 3;
                bowString.widthMultiplier = BowStringWidth;
                bowString.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bowString.sharedMaterial = stringMaterial;
                // (a taut thread of the scarf's own deep crimson: pure red at full strength, it glowed beside the bow)
                bowString.startColor = bowString.endColor = BowStringColour;
            }
            bowString.enabled = true;
            bowString.gameObject.layer = gameObject.layer;
            // A crisp core for the string section of the ribbon: upper tip → its middle (pulled when drawn) → lower tip.
            var p = Simulation.Positions;
            int n = Simulation.Count;
            var range = VeilFormLibrary.BowStringRange;
            // On the bow as it is drawn (VeilRenderer): the cloth's physics lies elsewhere once it is a weapon, and
            // the string taken from it ran through his fist as a dark bar beside the bow.
            var drawn = GetComponent<VeilRenderer>();
            if (drawn != null
                && drawn.DrawnPoint(VeilRenderer.MainStrand, range.x, true, out var top3, out _, out _, out _, out _)
                && drawn.DrawnPoint(VeilRenderer.MainStrand, (range.x + range.y) * 0.5f, true, out var mid3, out _, out _, out _, out _)
                && drawn.DrawnPoint(VeilRenderer.MainStrand, range.y, true, out var bottom3, out _, out _, out _, out _))
            {
                bowString.SetPosition(0, top3);
                // drawn, its middle is in the drawing fingers (the cloth's pull only reaches the hand across the screen,
                // not in depth)
                float held = BowPull;
                mid3 = 0.5f * (top3 + bottom3);
                BowBraceMiddle = mid3;
                if (held > 0f) mid3 = Vector3.Lerp(mid3, PalmPoint(drawHand), held);
                BowStringMiddle = held > 0.5f ? mid3 : (Vector3?)null;
                bowString.SetPosition(1, mid3);
                bowString.SetPosition(2, bottom3);
                return;
            }
            int top = Mathf.Clamp(Mathf.RoundToInt(range.x * (n - 1)), 0, n - 1);
            int bottom = Mathf.Clamp(Mathf.RoundToInt(range.y * (n - 1)), 0, n - 1);
            int mid = Mathf.Clamp(Mathf.RoundToInt((range.x + range.y) * 0.5f * (n - 1)), 0, n - 1);
            bowString.SetPosition(0, p[top]);
            bowString.SetPosition(1, p[mid]);
            bowString.SetPosition(2, p[bottom]);
        }

        /// <summary>How far the bow's string is drawn (0 braced straight .. 1 in the hand at his chest).</summary>
        public float BowPull { get; private set; }
        /// <summary>The middle of the braced string, straight between the bow's tips (where the hand takes it).</summary>
        public Vector3? BowBraceMiddle { get; private set; }
        float bowPrevT = -1f;
        bool bowShotFromDrawn;

        /// <summary>How long (s) the string takes to be drawn again once a new arrow is on it, and how long after the
        /// arrow is nocked the hand starts drawing.</summary>
        public const float BowRedrawTime = 0.35f, BowRedrawAfterNock = 0.1f;

        float BowPullNow(float t, float dt)
        {
            bool starting = t >= 0f && bowPrevT < 0f;
            bowPrevT = t;
            if (ShapeForm != VeilForm.Bow || drawHand == null) return 0f;
            if (starting) bowShotFromDrawn = BowPull > 0.9f;
            if (t >= 0f)
                // held drawn, it is loosed from the draw; formed out of the cloth, it is drawn first
                return bowShotFromDrawn && t < VeilWeaponPose.BowLooseAt ? 1f : VeilWeaponPose.BowDraw(t);
            if (!BowAtTheReady) return 0f;
            // after a shot: the string straight until a new arrow is nocked, then drawn back
            if (Time.time - LastArrowAt < VeilRenderer.ArrowRenockFrom + BowRedrawAfterNock) return 0f;
            return Mathf.MoveTowards(BowPull, 1f, dt / BowRedrawTime);
        }

        /// <summary>Where the bow string's middle was drawn last frame while it is held drawn (in the drawing fingers),
        /// else null: the arrow is nocked there.</summary>
        public Vector3? BowStringMiddle { get; private set; }

        /// <summary>The bow string's colour over the rope's red: the scarf's deep crimson.</summary>
        public static readonly Color BowStringColour = new Color(0.3f, 0.55f, 0.5f, 0.95f);

        /// <summary>The bow string's width (m): a taut thread, as the concept's (at 4 cm it read as a bar).</summary>
        public const float BowStringWidth = 0.014f;

        LineRenderer whipHandle;

        /// <summary>
        /// The whip's handle is a solid thing in the fist, not ink: a dark straight stock with a knob behind the little
        /// finger and a crimson collar where the lash begins. (The ink of the veil is not drawn over it, see
        /// VeilRenderer.)
        /// </summary>
        void UpdateWhipHandle()
        {
            bool show = ShapeForm == VeilForm.Whip && Form == VeilForm.Whip
                        && Hardness > 0.5f * VeilFormLibrary.Hardness(VeilForm.Whip);
            if (!show)
            {
                if (whipHandle != null) whipHandle.enabled = false;
                return;
            }
            if (whipHandle == null)
            {
                var go = new GameObject("WhipHandle");
                go.transform.SetParent(transform, false);
                whipHandle = go.AddComponent<LineRenderer>();
                whipHandle.positionCount = 4;
                whipHandle.numCapVertices = 4;
                whipHandle.widthMultiplier = WhipHandleWidth;
                whipHandle.widthCurve = new AnimationCurve(
                    new Keyframe(0f, 1.55f), new Keyframe(0.12f, 1f), new Keyframe(0.86f, 0.92f), new Keyframe(0.93f, 1.3f), new Keyframe(1f, 1.3f));
                whipHandle.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // its own copy of the string material, white, so the stock's colours are its own (dark wood, crimson collar)
                var mat = stringMaterial != null ? new Material(stringMaterial) : null;
                if (mat != null && mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                whipHandle.sharedMaterial = mat;
                // dark stock right up to a crisp crimson collar (blended, the stock smeared into the lash's red)
                var g = new Gradient { mode = GradientMode.Fixed };
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(0.04f, 0.025f, 0.025f), 0.9f), new GradientColorKey(new Color(0.85f, 0.05f, 0.06f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                whipHandle.colorGradient = g;
            }
            whipHandle.enabled = true;
            whipHandle.gameObject.layer = gameObject.layer; // drawn wherever the hero is (and by any camera that sees him)
            VeilFormLibrary.WhipHandleSpan(out float butt, out float fist, out float stockEnd);
            float z = hand != null ? hand.position.z + 0.015f : Simulation.Positions[0].z; // just behind the fingers
            whipHandle.SetPosition(0, OnVeil(butt, z));
            whipHandle.SetPosition(1, OnVeil(fist, z));
            whipHandle.SetPosition(2, OnVeil(Mathf.Lerp(fist, stockEnd, 0.85f), z));
            whipHandle.SetPosition(3, OnVeil(stockEnd, z));
        }

        /// <summary>Width (m) of the whip's handle: a hand's grip.</summary>
        public const float WhipHandleWidth = 0.042f;

        Vector3 OnVeil(float fraction, float z)
        {
            var p = Simulation.Positions;
            float f = Mathf.Clamp01(fraction) * (Simulation.Count - 1);
            int i0 = Mathf.Min(Mathf.FloorToInt(f), Simulation.Count - 2);
            Vector3 v = Vector3.Lerp(p[i0], p[i0 + 1], f - i0);
            v.z = z;
            return v;
        }

        public Transform DrawHand { get => drawHand; set => drawHand = value; }

        /// <summary>How far (m) along the hand bone, from the wrist, the palm is where a weapon is gripped.</summary>
        public const float PalmOffset = 0.075f;

        /// <summary>The middle of the palm of <paramref name="hand"/> (its bone runs from the wrist along +Y).</summary>
        public static Vector3 PalmPoint(Transform hand) => hand.position + hand.up * PalmOffset;

        void UpdateNodeHardness()
        {
            var nh = Simulation.NodeHardness;
            int n = Simulation.Count;
            float h = VeilFormLibrary.Hardness(ShapeForm);
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                nh[i] = h * VeilTransform.Wave(TransformProgress, f) * (ShapeForm == VeilForm.Bow || ShapeForm == VeilForm.Sword || ShapeForm == VeilForm.Spear || ShapeForm == VeilForm.Shield ? 1f : VeilTransform.TipSoftness(f)); // bows end in a limb, blades and spears in a firm point, the shield's ring runs firm all round (its soft end, drawn as loose smoke, opened a gap of some 50 degrees in it)
            }
        }

        readonly Collider[] obstacleBuffer = new Collider[48];

        /// <summary>
        /// The walls, floors and pillars in reach of the scarf, as rectangles in the picture plane: solid level
        /// geometry in the hero's plane. Triggers, characters (the hero, enemies) and moving bodies are ignored.
        /// </summary>
        void GatherObstacles(Vector3 a)
        {
            var list = Simulation.Obstacles;
            list.Clear();
            // (the whip lies out ahead of the hand: the floor under its far end counts as well)
            float reach = Simulation.Settings.length + (ShapeForm == VeilForm.Whip ? 1.6f : 0.6f);
            int count = Physics.OverlapBoxNonAlloc(a, new Vector3(reach, reach, 0.6f), obstacleBuffer, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = obstacleBuffer[i];
                if (!IsObstacle(c, transform.root, IsEnemy)) continue;
                var b = c.bounds;
                if (a.z < b.min.z - 0.2f || a.z > b.max.z + 0.2f) continue; // not in the hero's plane (background)
                list.Add(Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y));
            }
        }

        /// <summary>Is this collider solid level geometry the scarf should drape against?</summary>
        public static bool IsObstacle(Collider c, Transform hero) => IsObstacle(c, hero, null);

        static bool IsObstacle(Collider c, Transform hero, Func<Collider, bool> isEnemy)
        {
            if (c == null || c.isTrigger || !c.enabled) return false;
            if (c is CharacterController) return false; // the hero, walking creatures
            if (hero != null && c.transform.IsChildOf(hero)) return false;
            var body = c.attachedRigidbody;
            if (body != null && !body.isKinematic) return false; // loose props, arrows
            if (isEnemy != null ? isEnemy(c) : c.GetComponentInParent<CrimsonVeil.Combat.Enemy>() != null) return false;
            return true;
        }

        readonly Dictionary<Collider, Component> beings = new Dictionary<Collider, Component>();

        /// <summary>
        /// The creature or wraith a collider belongs to (null: none), looked up once per collider and then remembered
        /// (the senses ask it of everything near four times a second: in the editor every miss was garbage).
        /// </summary>
        Component Being(Collider c)
        {
            if (!beings.TryGetValue(c, out var who) || (who == null && !ReferenceEquals(who, null)))
            {
                who = c.GetComponentInParent<CrimsonVeil.Combat.CreatureBase>();
                if (who == null) who = c.GetComponentInParent<CrimsonVeil.Combat.Enemy>();
                if (who == null) who = null;   // (not Unity's "missing" stand-in: a plain null)
                if (beings.Count > 512) beings.Clear();
                beings[c] = who;
            }
            return who;
        }

        readonly Dictionary<Collider, bool> enemyColliders = new Dictionary<Collider, bool>();
        Func<Collider, bool> isEnemy;

        /// <summary>
        /// An enemy's collider: looked up once per collider, then remembered (asked of every collider in the scarf's
        /// reach every frame, the search up the hierarchy cost time - and in the editor garbage).
        /// </summary>
        Func<Collider, bool> IsEnemy => isEnemy ??= c =>
        {
            if (!enemyColliders.TryGetValue(c, out bool enemy))
            {
                enemy = c.GetComponentInParent<CrimsonVeil.Combat.Enemy>() != null;
                if (enemyColliders.Count > 512) enemyColliders.Clear();
                enemyColliders[c] = enemy;
            }
            return enemy;
        };

        // Where each node is on a weapon being reeled back in (VeilTransform.ReelIn: m along its line from the neck,
        // + on the weapon's side, - out behind him), how far out behind each node's place in the scarf lies, and where
        // the hand is on the weapon's line.
        float[] meltAlong, meltBackArc;
        float meltArmEnd;
        bool meltReeling;

        float MeltNode(float[] values, float t)
        {
            float fi = Mathf.Clamp01(t) * (values.Length - 1);
            int i0 = Mathf.Min(Mathf.FloorToInt(fi), values.Length - 2);
            return Mathf.Lerp(values[i0], values[i0 + 1], fi - i0);
        }

        /// <summary>0..1 how far the part of the scarf at fraction <paramref name="t"/> is still on a weapon being reeled
        /// back into the scarf (ahead of the neck), not yet out behind him.</summary>
        public float MeltAhead(float t)
            => meltReeling && meltAlong != null ? Mathf.SmoothStep(0f, 1f, (MeltNode(meltAlong, t) + 0.05f) / 0.1f) : 0f;

        /// <summary>0..1 how far the part of the scarf at <paramref name="t"/> is on the stretch from the neck down the arm to
        /// the hand as a weapon is reeled in: it runs inside the sleeve, it is not drawn. (Drawn, the scarf came back as a
        /// band from the collar down to the hand at his hip - "se zhmotní o něco níž" - and rose to the collar after.)</summary>
        public float MeltOnArm(float t)
        {
            if (!meltReeling || meltAlong == null) return 0f;
            float at = MeltNode(meltAlong, t);
            return Mathf.SmoothStep(0f, 1f, (at + 0.03f) / 0.06f) * (1f - Mathf.SmoothStep(0f, 1f, (at - meltArmEnd + 0.03f) / 0.06f));
        }

        /// <summary>0..1 how far out behind him the part of the scarf at <paramref name="t"/> has been reeled, of its place in
        /// the scarf (1 when nothing is being reeled in): the scarf's drawn S grows out from the collar with it.</summary>
        public float MeltOut(float t)
        {
            if (!meltReeling || meltAlong == null) return 1f;
            float at = MeltNode(meltAlong, t), back = MeltNode(meltBackArc, t);
            return at >= 0f ? 0f : back < 1e-4f ? 1f : Mathf.Clamp01(-at / back);
        }

        void StopMelt()
        {
            meltT = -1f;
            meltRope = false;
            meltReeling = false;
            Simulation.MeltLead = 0f;
            Array.Clear(Simulation.GuideWeight, 0, Simulation.GuideWeight.Length);
        }

        /// <summary>Leads a released weapon back into the scarf: each node travels from where it was in the weapon
        /// to its place on the streaming scarf's centre line, neck first, and is handed to the cloth on arrival.</summary>
        void UpdateMelt(Vector3 a, float dt)
        {
            if (meltT < 0f) return;
            bool shield = meltForm == VeilForm.Shield;
            meltT += dt / (shield ? VeilTransform.ShieldMeltTime : VeilTransform.MeltGuideTime);
            if (meltT >= 1f) { StopMelt(); return; }
            Simulation.MeltLead = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, meltT));
            float s = Mathf.Abs(facingScale) < 0.3f ? Facing : facingScale;
            int n = Simulation.Count;
            float length = Simulation.Settings.length;
            var gt = Simulation.GuideTargets;
            if (meltPath == null || meltPath.Length != n) { meltPath = new Vector2[n]; meltSpun = new Vector2[n]; }
            if (meltRope && meltWorld != null && meltWorld.Length == n)
            {
                // The rope let go of a ring is reeled in along its own line (VeilTransform.ReelIn). Its far end stays
                // where it hung in the world, at the ring, while its near end goes with him as he flies off: the line
                // between them is what the cloth runs back along.
                for (int i = 0; i < n; i++)
                {
                    float far = Mathf.SmoothStep(0f, 1f, (float)i / (n - 1));
                    meltSpun[i] = Vector2.Lerp(meltWorld[i] - meltWorld[0], meltWorld[i] - (Vector2)a, far);
                }
                if (meltBack == null || meltBack.Length != n) meltBack = new Vector2[n];
                for (int i = 0; i < n; i++) meltBack[i] = Simulation.PlaceOf(i) - (Vector2)a;   // (where the cloth is laid)
                VeilTransform.ReelIn(meltSpun, meltBack, meltT, meltPath, Simulation.GuideWeight);
                for (int i = 1; i < n; i++) gt[i] = a + new Vector3(meltPath[i].x, meltPath[i].y, 0f);
                return;
            }
            var from = meltFrom;
            float chainT = meltT;
            if (shield)
            {
                // The ring first spins on round the body until it opens at the hero's back, then the scarf runs out
                // of it backwards (unrolled from the front, it hung down across the body).
                float spin = VeilTransform.ShieldOpenSpin(meltFrom, meltRingStart, VeilFormLibrary.ShieldCenter);
                VeilTransform.SpinRing(meltFrom, meltSpun, meltRingStart, VeilFormLibrary.ShieldCenter,
                    spin * Mathf.SmoothStep(0f, 1f, meltT / VeilTransform.ShieldSpinShare));
                from = meltSpun;
                chainT = Mathf.Clamp01((meltT - VeilTransform.ShieldSpinShare * 0.7f) / (1f - VeilTransform.ShieldSpinShare * 0.7f));
            }
            // (v0.215.7, the user: the bow melts back "skvěle plynule a sedne hned na první dobrou na límec", the other
            // weapons "se zhmotní o něco níž a pak jakoby poskočí k límci") The sword and the spear are reeled in as the
            // whip is: back through the hand to the neck and straight out behind him along the scarf's line. (Unrolled
            // neck first, their long chain swung over his head and down behind his back: the scarf came out of it up to
            // a quarter of a metre under its line, and rose to it after.) The bow lies at his chest: it unrolls well.
            if ((VeilTransform.ReelsIn(meltForm) || shield) && meltFrom != null && meltFrom.Length == n)
            {
                // (the shield too, from its ring spun open at his back - meltSpun, above: unrolled, it fell 0.7 m under
                // the collar)
                // The whip is reeled in along its own line - from where it lies, through the hand, up the arm and out
                // behind him as the scarf - as the rope let go of a ring is. (Unrolled neck first like the other
                // weapons and led only lightly, its 3 m of cloth rippled on the floor and the scarf's springs balled
                // it up before him: "bič se při přeměně v šálu nehezky zmuchlá".)
                if (meltSlack > 0f && meltTaut != null && meltTaut.Length == n)
                {
                    VeilFormLibrary.WhipHandleSpan(out _, out _, out float stockEnd);
                    int handIndex = Mathf.Clamp(Mathf.CeilToInt(stockEnd * (n - 1)), 0, n - 1);
                    slackAnchor = a;
                    slackScale = s;
                    VeilWeaponPose.WhipSlack(meltTaut, handIndex, meltSlack, slackFloor ??= SlackFloor, slackBlocked ??= SlackBlocked, meltSpun);
                }
                else if (!shield) Array.Copy(meltFrom, meltSpun, n);
                for (int i = 0; i < n; i++) meltSpun[i].x *= s;   // (in the world's left-and-right)
                if (meltBack == null || meltBack.Length != n) meltBack = new Vector2[n];
                for (int i = 0; i < n; i++) meltBack[i] = Simulation.PlaceOf(i) - (Vector2)a;
                if (meltAlong == null || meltAlong.Length != n) { meltAlong = new float[n]; meltBackArc = new float[n]; }
                VeilTransform.ReelIn(meltSpun, meltBack, chainT, meltPath, Simulation.GuideWeight, meltAlong, VeilTransform.ReelSpread);
                for (int i = 0; i < n; i++) meltBackArc[i] = i == 0 ? 0f : meltBackArc[i - 1] + Vector2.Distance(meltBack[i - 1], meltBack[i]);
                meltArmEnd = VeilTransform.ArcTo(meltSpun, meltRingStart);
                meltReeling = true;
                for (int i = 1; i < n; i++) gt[i] = a + new Vector3(meltPath[i].x, meltPath[i].y, 0f);
                return;
            }
            // (onto the line the cloth is laid on, in his own left-and-right)
            if (meltBack == null || meltBack.Length != n) meltBack = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 place = Simulation.PlaceOf(i);
                meltBack[i] = new Vector2((place.x - a.x) / s, place.y - a.y);
            }
            VeilTransform.MeltChain(from, chainT, length, time, meltPath, Simulation.GuideWeight, VeilTransform.MeltSpread(meltForm), meltBack);
            for (int i = 1; i < n; i++) gt[i] = a + new Vector3(meltPath[i].x * s, meltPath[i].y, 0f);
        }

        void UpdateTargets(Vector3 a, float dt)
        {
            float t = -1f;
            if (attackTime >= 0f)
            {
                attackTime += dt;
                // (the morph strike is quicker: the transformation carries it)
                t = attackTime / Mathf.Max(0.01f, VeilFormLibrary.AttackDuration(ShapeForm) / Combo.Current.Speed);
                // (the clock as the blow's progress: the sword is wound up in a flash and holds its follow-through; the
                // thrust from the crouch keeps its even pace - the wrist that lays it level could not keep up with it)
                if (t < 1f && !LowBlow) t = VeilWeaponPose.PoseTime(ShapeForm, t);
                if (ShapeForm == VeilForm.Bow && !arrowFired && t >= VeilWeaponPose.BowLooseAt)
                {
                    arrowFired = true;
                    // The hero may have moved since the draw began: settle the assist from where the arrow leaves now.
                    if (!Drawing && Mathf.Abs(aimTiltTarget - AttackAim) < 0.01f)
                    {
                        AttackAim = AimNow(VeilForm.Bow, player != null && player.Motor != null && !player.IsGrounded, aimKeyed);
                        aimTiltTarget = AttackAim;
                    }
                    FireArrow(a, Facing);
                }
                if (!swingHeard && t >= CrimsonVeil.Combat.GameSound.SwingSoundAt(ShapeForm))
                {
                    swingHeard = true;
                    CrimsonVeil.Combat.GameSound.Play(CrimsonVeil.Combat.GameSound.SwingOf(ShapeForm));
                }
                // Step into the blow (not when planted: Ctrl held, he strikes from the spot).
                if (!lunged && player != null && player.Motor != null
                    && HeroAttackChoreography.Lunge(ShapeForm, out float lungeSpeed, out float lungeAt) && t >= lungeAt)
                {
                    lunged = true;
                    // (from the crouch a short shuffle into it, not a stride)
                    // (the finisher of a chain steps further into it: its blow ends far before him)
                    float further = Combo.Current.finisher ? HeroAttackChoreography.FinisherLunge : 1f;
                    if (!(input != null && input.StandHeld && player.IsGrounded)) player.Motor.Lunge(lungeSpeed * further * (LowBlow ? LowLunge : 1f));
                }
                if (riseAwaited && t >= VeilWeaponPose.WhipRiseAt)
                {
                    riseAwaited = false;
                    if (player == null || player.Motor == null || !player.Motor.Rise()) Rising = false;
                }
                if (t >= 1f)
                {
                    attackTime = -1f;
                    t = -1f;
                    recoverTimer = VeilCasting.Recovery(ShapeForm) + Combo.Current.ExtraRecovery;
                    Combo.End();
                    ThrustingDown = false;
                    DownStrike = false;
                    aimTiltTarget = 0f;
                    EndLowAndRise();
                }
                AttackProgress = t;
            }
            CurrentSwing = VeilWeaponPose.SwingAngle(ShapeForm, t);

            // Where is the real hand, in the shape's local space? Grow the weapon from there.
            if (hand != null)
            {
                float s = Mathf.Abs(facingScale) < 0.3f ? Facing : facingScale;
                // The weapon is held in the palm: the hand bone starts at the wrist, the fist is a little way along it.
                Vector3 palm = PalmPoint(hand);
                var lh = new Vector2((palm.x - a.x) / s, palm.y - a.y);
                var wanted = lh - VeilFormLibrary.Hand;
                if (wanted.sqrMagnitude > 1f) wanted = wanted.normalized; // guard against a bad first frame
                handDelta = wanted; // rigid in the hand: any smoothing here lags a fast swing

                // The weapon is an extension of the forearm: it turns with it (swings, stance, running).
                var forearm = hand.parent;
                if (forearm != null)
                {
                    Vector3 d = hand.position - forearm.position;
                    float angle = Mathf.Atan2(d.y, d.x / s) * Mathf.Rad2Deg;
                    forearmRaw = Mathf.DeltaAngle(canonicalForearmAngle, angle);
                    float wantedTurn = forearmRaw * VeilWeaponPose.ForearmFollow(ShapeForm);
                    // Running: the blade leads in a forward guard — never dragged behind the hero.
                    float run = player != null && player.Motor != null
                        ? Mathf.Clamp01(Mathf.Abs(player.Velocity.x) / Mathf.Max(0.1f, player.Settings.maxRunSpeed)) : 0f;
                    carry = Mathf.Lerp(carry, IsAttacking ? 0f : run, 1f - Mathf.Exp(-6f * dt));
                    wantedTurn += carry * runGuardAngle * VeilWeaponPose.CarryFactor(ShapeForm);
                    forearmTurn = wantedTurn;
                }
            }
            bool armDriven = hand != null && hand.parent != null;
            // Between blows the sword is held low, its point diagonally down and ahead (as the concept holds it), not
            // laid level at the foe like a stick. The written cut starts from this guard and settles back into it; any
            // other blow (aimed, rising, from the crouch) lets it go at its start and takes it up again after it.
            // Running, the forward carry guard takes over.
            bool guardHeld = ShapeForm == VeilForm.Sword && armDriven && (t < 0f || SwordCutWritten);
            swordGuard = Mathf.MoveTowards(swordGuard, guardHeld ? 1f : 0f, dt / SwordGuardBlend);
            float baseTurn = forearmTurn;
            if (ShapeForm == VeilForm.Sword && armDriven && swordGuard > 0f)
            {
                Vector2 blade = shape[shape.Length - 1] - VeilFormLibrary.Hand;
                float held = Mathf.Atan2(blade.y, blade.x) * Mathf.Rad2Deg;
                baseTurn = Mathf.LerpAngle(forearmTurn, VeilWeaponPose.SwordGuard - held,
                    Mathf.SmoothStep(0f, 1f, swordGuard) * (1f - carry));
            }
            // the blow sweeps through depth about the hand
            Simulation.WeaponTilt = VeilWeaponPose.SweepTilt(ShapeForm, t);
            Simulation.WeaponPivot = hand != null ? PalmPoint(hand) : a;
            // ... and stands in the palm's depth, not a fixed way in front of the body
            Simulation.WeaponPlane = hand != null ? VeilSimulation.WeaponPlaneFor(PalmPoint(hand).z, a.z) : float.NaN;
            Vector2 grip = VeilFormLibrary.Hand + handDelta;
            // (the whip's lash takes up what is recorded here a moment later, all down its length: WhipChain)
            // (in a blow the lash flies its own written way, the same every time, along the blow's aim:
            // VeilWeaponPose.WhipBlowTurn - the captured throws move the arm three different ways; from the crouch the
            // arm still lays it low along the floor. AttackAim: the whip is aimed by the arm, its own tilt stays 0)
            bool written = t >= 0f && !LowBlow;
            RecordTurn(time, ShapeForm == VeilForm.Whip
                ? (written ? VeilWeaponPose.WhipBlowTurn(t, AttackAim, WeaponStep) : VeilWeaponPose.WhipLashTurn(t, forearmTurn, aimTilt))
                : forearmTurn);

            var targets = Simulation.Targets;
            int n = Simulation.Count;
            if (restBuf == null || restBuf.Length != n) { restBuf = new Vector2[n]; whipBuf = new Vector2[n]; }
            // The shield's ring keeps the side it was thrown round on until it melts (see ShieldRingMirror).
            if (ShapeForm != VeilForm.Shield || TransformProgress < 0.01f) shieldRingSide = Facing >= 0 ? 1f : -1f;
            // From the crouch the sword is thrust: the wrist lays the blade level along the thrust all through it,
            // whatever arc the arm itself makes. (Gripped, the blade stands some 50 degrees up off the forearm: going
            // with the arm its point rose to 1.1 m and came down onto the floor - a chop, a tap on the ground.)
            if (LowBlow && ShapeForm == VeilForm.Sword && armDriven && attackTime >= 0f)
            {
                Vector2 blade = shape[n - 1] - VeilFormLibrary.Hand;
                float raw = Mathf.Atan2(blade.y, blade.x) * Mathf.Rad2Deg + baseTurn;
                // (a blade pointing down, as the concept holds it, is kept level all through the low blow: let back
                // to its guard at the start and the end of it, it ran into the floor)
                float level = Mathf.DeltaAngle(0f, raw);
                aimTilt = aimTiltTarget = -level * (level < 0f ? 1f : VeilWeaponPose.LowThrust(t));
            }
            bool whip = ShapeForm == VeilForm.Whip && armDriven && Latched == null;
            float whipStill = whip && written ? Mathf.SmoothStep(0f, 1f, t / WhipStillIn) : 0f;
            // The whip hangs coiled in the hand; it pays out during the wind-up and coils back after the blow.
            if (ShapeForm == VeilForm.Whip)
            {
                if (whipCoil == null || whipCoil.Length != n) { whipCoil = new Vector2[n]; VeilFormLibrary.BuildWhipCoil(whipCoil); }
                // (it is coiled again only once he has stopped lashing: between the blows of a combo it stays out)
                sinceLash = t >= 0f || Latched != null ? 0f : sinceLash + dt;
                whipOpen = Latched != null ? 1f
                    : t >= 0f ? Mathf.Max(whipOpen, VeilWeaponPose.WhipUncoil(t))
                    : sinceLash < WhipCoilDelay ? whipOpen : Mathf.MoveTowards(whipOpen, 0f, dt / WhipCoilTime);
                // (once it has cracked and been held the lash falls slack; the next blow takes it up from where it lies)
                // (turning round with it he takes it up - it goes round with his hand - and it falls again on the other
                // side: lying slack on the floor it was mirrored through him to his other side)
                // (after a crack it lies slack a moment longer, then rises back into its flourish in the air)
                // (in the air it is not let fall: hanging straight down from the fist, it was dragged onto the floor as he
                // landed and lay there in a crumpled S - "bič se nějak deformuje, když se zavolá útok během skoku"; it
                // stays out on its line and is coiled)
                bool falls = Latched == null && (VeilWeaponPose.WhipFalls(t) || (t < 0f && sinceLash < WhipLieTime && lashedOnce))
                             && Mathf.Abs(facingScale) > 0.98f && (player == null || player.IsGrounded || whipSlack > 0.5f);
                if (t >= 0f) lashedOnce = true;
                // (a written lash takes up whatever lay slack from the one before at once: the line it is thrown along is
                // then the same for the first lash and the tenth - the cloth is brought onto it over WhipTakenUpBy)
                if (t >= 0f && !LowBlow && t < VeilWeaponPose.WhipWoundAt) whipSlack = 0f;
                whipSlack = Mathf.MoveTowards(whipSlack, falls ? 1f : 0f, dt / (falls ? VeilWeaponPose.WhipSlackTime : VeilWeaponPose.WhipTakeUpTime));
            }
            // A level cut of the sword goes its own written way, the same every time (VeilWeaponPose.SwordArc): the
            // blade is laid onto the arc whatever the arm does, so the cut, its trail and what it hits read at a glance.
            float bladeTurn = baseTurn;
            if (SwordCutWritten && ShapeForm == VeilForm.Sword && armDriven && t >= 0f)
            {
                Vector2 blade = shape[n - 1] - VeilFormLibrary.Hand;
                float held = Mathf.Atan2(blade.y, blade.x) * Mathf.Rad2Deg;
                bladeTurn = Mathf.LerpAngle(baseTurn, VeilWeaponPose.SwordArc(t, ChainStep) + AttackAim - held, VeilWeaponPose.SwordArcWeight(t));
            }
            float spearTurn = 0f, spearMore = 0f;
            Vector2 spearPivot = default;
            VeilFormLibrary.WhipHandleSpan(out _, out _, out float stockEndAt);
            stockEndAt = (float)Mathf.Clamp(Mathf.CeilToInt(stockEndAt * (n - 1)), 0, n - 1) / (n - 1);
            // (the wrist cocks the stock towards the way the lash is thrown, as far as a wrist goes)
            float stockTurn = forearmRaw;
            // (in every written blow: the stiff lash bends out of the stock only in a wide curve, so the stock must point
            // about where the lash goes (left level as it lies, the lash thrown back behind him would have looped out
            // before him first. The forearm is the written one the arm is laid on (VeilWhipGrip), not the bone's: in the
            // wind-up the captured arm is not yet wholly on it and differs standing, running, in a leap - and the stiff
            // lash carries any turn of its stock out to its tip, 6 cm apart.)
            bool stockWithArm = written && ShapeForm == VeilForm.Whip;
            if (stockWithArm)
            {
                VeilWhipGrip.Sample(Mathf.Max(0f, t), AttackAim, out Vector2 wristAt, out _, out Vector2 elbowAt);
                Vector2 fore = wristAt - elbowAt;
                if (fore.sqrMagnitude > 1e-6f)
                    stockTurn = Mathf.DeltaAngle(canonicalForearmAngle, Mathf.Atan2(fore.y, fore.x) * Mathf.Rad2Deg);
                float lash = VeilWeaponPose.WhipBlowTurn(t, AttackAim, WeaponStep);
                stockTurn += VeilWeaponPose.WhipCock(Mathf.DeltaAngle(stockTurn, lash));
            }
            if (ShapeForm == VeilForm.Spear && t >= 0f && WeaponStep > 0)
            {
                float slide = VeilWeaponPose.SpearSlide(t);
                spearTurn = VeilWeaponPose.SpearTurn(t, WeaponStep);
                spearMore = slide * (VeilWeaponPose.SpearReach(WeaponStep) - 1f);
                // (it turns about the hand: turned about the shaft's middle, the shaft left the fist)
                spearPivot = VeilFormLibrary.Hand + new Vector2(slide + spearMore, 0f);
            }
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                bool weapon = f >= HandFraction;
                Vector2 basePoint = shape[i];
                if (ShapeForm == VeilForm.Whip && weapon)
                {
                    VeilFormLibrary.WhipHandleSpan(out _, out _, out float lashFrom);
                    float along = Mathf.Max(0f, f - lashFrom) / Mathf.Max(1e-3f, 1f - lashFrom); // the handle stays put
                    basePoint = Vector2.Lerp(whipCoil[i], shape[i], VeilWeaponPose.WhipNodeOpen(whipOpen, along));
                }
                // Pose around the canonical grip, move onto the real hand, turn with the forearm.
                Vector2 rest = VeilWeaponPose.Idle(ShapeForm, basePoint, weapon, time);
                // (a lash in a blow does not ripple: its idle wave, at whatever phase the blow caught it, bent the thrown
                // lash up to a quarter of a metre a different way every time)
                if (whipStill > 0f && weapon) rest = Vector2.Lerp(rest, basePoint, whipStill);
                rest = VeilWeaponPose.Apply(ShapeForm, rest, weapon, t, armDriven);
                // the spear's chain: the second thrust rises, the finisher comes down from high and reaches further
                if (weapon && (spearTurn != 0f || spearMore != 0f))
                {
                    rest.x += spearMore;
                    rest = VeilWeaponPose.Rotate(rest, spearPivot, spearTurn);
                }
                // Crouched, the shield's ring draws in round the low body.
                if (weapon && ShapeForm == VeilForm.Shield && ShieldLow > 0f)
                {
                    float k = Mathf.SmoothStep(0f, 1f, ShieldLow);
                    rest = ShieldCentre + Vector2.Scale(rest - VeilFormLibrary.ShieldCenter, Vector2.Lerp(Vector2.one, LowShieldScale, k));
                }
                // The shield bubble sits round the body: only its root follows the hand.
                float follow = weapon && ShapeForm == VeilForm.Shield ? 1f - VeilFormLibrary.BubbleWeight(basePoint) : 1f;
                rest += weapon ? handDelta * follow : handDelta * (HandFraction > 0f ? f / HandFraction : 1f);
                if (weapon && armDriven && !whip) rest = VeilWeaponPose.Rotate(rest, grip, bladeTurn);
                // the whip's stock is the forearm's: it turns with it in a blow, the lash runs on from its end (left
                // as it lies at rest, it stood level out of a fist raised over his head - the wrist broken a right
                // angle: "má špatně protočené zápěstí")
                if (weapon && whip && stockWithArm && f <= stockEndAt) rest = VeilWeaponPose.Rotate(rest, grip, stockTurn);
                // Aim: the bow follows up/down, the spear turns straight down for a thrust from the air.
                // The band from the neck turns along, more towards the weapon, so it always ends at the weapon's butt:
                // left behind, its last stretch was pulled into a long half-faded line across the head.
                if (!whip && Mathf.Abs(aimTilt) > 0.01f)
                {
                    float share = weapon ? 1f : Mathf.SmoothStep(0f, 1f, HandFraction > 0f ? f / HandFraction : 1f);
                    if (share > 0f) rest = VeilWeaponPose.Rotate(rest, grip, aimTilt * share);
                }
                // A downward thrust is driven straight under the hero (both hands on the shaft at the belly).
                if (weapon && ThrustingDown) rest += new Vector2(-grip.x, -0.25f) * Mathf.Clamp01(Mathf.Abs(aimTilt) / 80f);
                restBuf[i] = rest;
            }
            // A sword's cut ends low before him, in the deep stance: never into the floor - the blade is lifted round
            // the fist until its point is just over it (the user: "první sek meče vletí do podlahy").
            if (ShapeForm == VeilForm.Sword && armDriven && t >= 0f) LiftOffTheFloor(a, grip, n);
            // Kneeling, the bow is canted (turned about the arrow into the picture) until its lower tip clears the
            // floor, as a kneeling archer holds it (the user: "luk při pokleknutí prochází podlahou").
            if (ShapeForm == VeilForm.Bow && armDriven) CantOffTheFloor(a, grip, n);
            if (Latched != null)
            {
                // Lashed round the ring: the whip runs taut from the hand to the ring's iron, is wound round it, and
                // its end hangs from the knot (VeilWeaponPose.WhipOnRing).
                float sx = Mathf.Abs(facingScale) < 0.3f ? Facing : facingScale;
                Vector3 r = Latched.transform.position;
                var ring = new Vector2((r.x - a.x) / sx, r.y - a.y);
                VeilFormLibrary.WhipHandleSpan(out _, out _, out float ropeFrom);
                // (the end trails his swing a little)
                float sway = player != null ? Mathf.Clamp(-player.Velocity.x * 0.015f, -0.1f, 0.1f) : 0f;
                Vector2 from = grip;
                if (ropeWorld == null || ropeWorld.Length != n) ropeWorld = new Vector2[n];
                ropeFromAt = ropeFrom;
                // It is laid in the world's own left-and-right, from where the stock is drawn to where the ring is: in
                // his (which is squeezed flat and turned over as he turns round) the rope let go of the ring for the turn.
                var ringWorld = new Vector2(r.x - a.x, r.y - a.y);
                for (int i = 0; i < n; i++)
                {
                    float f = (float)i / (n - 1);
                    if (f < ropeFrom) { from = restBuf[i]; continue; } // the handle stays in the fist; the lash runs on from its end
                    float along = (f - ropeFrom) / Mathf.Max(1e-3f, 1f - ropeFrom);
                    ropeWorld[i] = VeilWeaponPose.WhipOnRing(new Vector2(from.x * facingScale, from.y), ringWorld, along, sway);
                    restBuf[i] = new Vector2(ropeWorld[i].x / sx, ropeWorld[i].y);
                }
            }
            if (whip)
            {
                // A whip is not a stick: every bit of it repeats the handle's motion a moment later, so a
                // swing sends a loop rolling down to the tip, which cracks when the loop runs out.
                VeilFormLibrary.WhipHandleSpan(out _, out _, out float stockEnd);
                int handIndex = Mathf.Clamp(Mathf.CeilToInt(stockEnd * (n - 1)), 0, n - 1); // the stiff handle, then the lash
                Array.Copy(restBuf, whipBuf, n);
                // (the delegate made once: passing the method itself made a new one every frame of the whip)
                blowAt = written ? t : -1f;
                VeilWeaponPose.WhipChain(restBuf, handIndex, written ? (blowTurnAgo ??= BlowTurnAgo) : (turnAgo ??= TurnAgo),
                    written ? VeilWeaponPose.WhipLagFor(AttackAim) : VeilWeaponPose.WhipLag, whipBuf,
                    written);
                Array.Copy(whipBuf, restBuf, n);
                // In a blow the lash is a rod of its own driven by the stock (WhipRod): its motion comes from the fist
                // and the wrist and runs out along it; the written lash above only guides it, firmly in the wind-up,
                // lightly through the throw and the crack.
                if (written)
                {
                    whipRod.Overhead = Mathf.InverseLerp(0f, 60f, AttackAim);
                    whipRod.Tick(restBuf, handIndex, whipBuf, VeilWeaponPose.WhipGuideRate(t, AttackAim), dt);
                    // held out after the crack it settles onto its written line, so it is let fall from one clean curve
                    float settled = VeilWeaponPose.WhipRodSettled(t);
                    if (settled > 0f) whipRod.Settle(restBuf, handIndex, whipBuf, settled);
                }
                else whipRod.Stop();
                if (whipTaut == null || whipTaut.Length != n) whipTaut = new Vector2[n];
                Array.Copy(restBuf, whipTaut, n);   // (the line it was thrown along: a melt takes it up onto this)
                // ...and let go, it falls from the stock and lies on the floor; thrown or slack, it does not go into a wall
                slackAnchor = a;
                slackScale = Mathf.Abs(facingScale) < 0.3f ? Facing : facingScale;
                // A thrown lash goes through the walls and the floor, as a blow does in other games (the user: "ostatní
                // hry útoky zbraněmi nechávají projít do textur"): it is the drawing of the blow. Only falling slack and
                // lying is it laid on the floor and stopped by a wall. (Bent by them while it was thrown, it doubled back
                // down a wall's face and was laid along the floor as he landed - "bič se nějak deformuje, když se zavolá
                // útok během skoku".) A low blow from the crouch still runs along the floor.
                bool throughTheWorld = written && whipSlack <= 1e-3f;
                VeilWeaponPose.WhipSlack(restBuf, handIndex, whipSlack,
                    throughTheWorld ? null : (slackFloor ??= SlackFloor), throughTheWorld ? null : (slackBlocked ??= SlackBlocked), whipBuf);
                Array.Copy(whipBuf, restBuf, n);
                if (t >= 0f && !whipCracked && t >= VeilWeaponPose.WhipCrackAt)
                {
                    whipCracked = true;
                    WhipCracked?.Invoke();
                    CrimsonVeil.Combat.GameSound.Play(CrimsonVeil.Combat.Cue.WhipCrack);
                }
            }

            // Drawing the bow: braced, the string runs straight from tip to tip; the drawing hand takes it in the middle
            // and pulls it back into a V (the user: the string drawn, and held in the hand). (Until v0.194 the bow's
            // shape had the string drawn to the chest whatever the hand did: there was nothing to see drawn.)
            BowPull = BowPullNow(t, dt);
            if (ShapeForm == VeilForm.Bow)
            {
                var range = VeilFormLibrary.BowStringRange;
                int top = Mathf.Clamp(Mathf.RoundToInt(range.x * (n - 1)), 0, n - 1);
                int bottom = Mathf.Clamp(Mathf.RoundToInt(range.y * (n - 1)), 0, n - 1);
                Vector2 tipTop = restBuf[top], tipBottom = restBuf[bottom], draw = 0.5f * (tipTop + tipBottom);
                if (drawHand != null && BowPull > 0f)
                {
                    float sx = Mathf.Abs(facingScale) < 0.3f ? Facing : facingScale;
                    Vector3 drawPalm = PalmPoint(drawHand); // the string is pulled by the fingers, not the wrist
                    draw = Vector2.Lerp(draw, new Vector2((drawPalm.x - a.x) / sx, drawPalm.y - a.y), BowPull);
                }
                for (int i = top + 1; i < bottom; i++)
                {
                    float u = (float)(i - top) / (bottom - top);
                    restBuf[i] = u < 0.5f ? Vector2.Lerp(tipTop, draw, 2f * u) : Vector2.Lerp(draw, tipBottom, 2f * u - 1f);
                }
            }

            // The shield is thrown round the body from the hand like a loop, not conjured whole.
            if (ShapeForm == VeilForm.Shield && morph < 1f)
                VeilTransform.SweepRing(restBuf, Mathf.Clamp(Mathf.CeilToInt(HandFraction * (n - 1)), 0, n - 1),
                    VeilFormLibrary.ShieldCenter, grip, Mathf.SmoothStep(0f, 1f, morph));
            bool lashWritten = whip && written && Latched == null;

            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                bool weapon = f >= HandFraction;
                Vector2 rest = restBuf[i];

                Vector2 l;
                // (a written lash is its own shape from its first frame: grown out of the scarf, its wind-up took the
                // scarf's flutter - wherever the scarf was, up to 2 m another way out of a somersault)
                if (morph < 1f && !(weapon && lashWritten))
                {
                    float m = VeilTransform.MorphProgress(morph, f);
                    // From loose cloth the blade *grows* out of the palm, overshooting a touch before it settles.
                    if (weapon && morphFromCloth)
                        rest = grip + (rest - grip) * Mathf.Lerp(0.05f, 1f, MovementMath.EaseOutBack(m, 1.7f));
                    l = VeilTransform.MorphNode(fromShape[i], rest, m, f, time, morphFromCloth ? 0.22f : 0.14f);
                    // The scarf is sucked into the palm as a vortex, then the weapon grows out of it.
                    // Like a real vortex it spins fastest near the palm, far cloth only drifts in.
                    if (morphFromCloth)
                        l = VeilWeaponPose.Rotate(l, grip, VeilTransform.SpiralIn(m) * spiralDirection * VeilTransform.VortexFalloff(Vector2.Distance(l, grip)));
                }
                else l = rest;
                // Back to cloth: the weapon unwinds the same way as it melts, tip first.
                if (Form == VeilForm.Flow && weapon)
                    l = VeilWeaponPose.Rotate(l, grip, -0.6f * VeilTransform.SpiralIn(1f - TransformProgress) * spiralDirection);
                current[i] = l;
                float mirror = facingScale;
                if (weapon && ShapeForm == VeilForm.Shield && Form == VeilForm.Shield)
                    mirror = ShieldRingMirror(facingScale, shieldRingSide, VeilFormLibrary.BubbleWeight(shape[i]));
                targets[i] = a + new Vector3(l.x * mirror, l.y, 0f);
                if (Latched != null && ropeWorld != null && ropeWorld.Length == n && f >= ropeFromAt)
                {
                    // (the rope: as it forms out of the scarf it comes onto its line in the world)
                    float formed = morph < 1f ? VeilTransform.MorphProgress(morph, f) : 1f;
                    targets[i] = Vector3.Lerp(targets[i], a + new Vector3(ropeWorld[i].x, ropeWorld[i].y, 0f), formed);
                }
            }
            Simulation.RecomputeTargetRest();
        }

        float shieldRingSide = 1f, shieldHold;
        /// <summary>The side (+1 / -1) the shield's ring was thrown round on: it keeps it, tilt and all, while he turns
        /// round inside it.</summary>
        public float ShieldRingSide => shieldRingSide;
        /// <summary>Seconds over which the formed shield's ring comes onto its circle (nothing jumps onto it).</summary>
        public const float ShieldHoldEase = 0.12f;

        /// <summary>
        /// How a node of the shield is mirrored to the side he faces: the root at the hand goes round with him, the
        /// ring (<paramref name="bubble"/> 1) keeps the side it was thrown round on (<paramref name="ringSide"/>) until
        /// it melts. A ring round the whole body looks the same from either side; mirrored with him as he turned, every
        /// node of it crossed to the far side of the circle - up to 2.4 m in a quarter of a second - and halfway
        /// through it was squashed into two upright bars, then trailed back together with a gap and a loose end.
        /// </summary>
        public static float ShieldRingMirror(float facingScale, float ringSide, float bubble)
            => Mathf.Lerp(facingScale, ringSide, Mathf.Clamp01(bubble));

        /// <summary>Current cloth positions in the local (facing-normalised) shape space.</summary>
        void CaptureClothAsShape(Vector2[] into)
        {
            var p = Simulation.Positions;
            Vector3 a = anchor.position;
            float s = Mathf.Abs(facingScale) < 0.2f ? Facing : facingScale;
            for (int i = 0; i < into.Length; i++)
                into[i] = new Vector2((p[i].x - a.x) / s, p[i].y - a.y);
        }

        /// <summary>Where an arrow leaves: the bow hand (raised with the aim), or the canonical grip without a rig.</summary>
        Vector3 ArrowOrigin(Vector3 a, int facing)
        {
            if (hand != null)
            {
                Vector3 p = PalmPoint(hand);
                return new Vector3(p.x, p.y, a.z);
            }
            var grip = VeilFormLibrary.Hand;
            return a + new Vector3((grip.x + 0.35f) * facing, grip.y, 0f);
        }

        void FireArrow(Vector3 a, int facing)
        {
            var pos = ArrowOrigin(a, facing);
            // Aimed in eight directions (held or at the moment of the cast), turned onto a target by the aim assist.
            float aim = Mathf.Abs(aimTiltTarget) > 1f ? aimTiltTarget * Mathf.Deg2Rad : 0.06f;
            Vector3 dir = new Vector3(facing * Mathf.Cos(aim), Mathf.Sin(aim), 0f);
            VeilArrow.Spawn(pos, dir.normalized * arrowSpeed, arrowMaterial, gameObject);
            LastArrowAt = Time.time;
            CrimsonVeil.Combat.GameSound.Play(CrimsonVeil.Combat.Cue.BowLoose);
        }

        void OnDrawGizmosSelected()
        {
            if (Simulation == null) return;
            foreach (var v in Simulation.Vortices)
            {
                Gizmos.color = v.circulation > 0f ? new Color(1f, 0.2f, 0.2f, v.Fade) : new Color(0.2f, 0.6f, 1f, v.Fade);
                Gizmos.DrawWireSphere(new Vector3(v.position.x, v.position.y, anchor.position.z), v.CoreRadius);
            }
        }
    }
}
