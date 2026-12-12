using CrimsonVeil.Core;
using UnityEngine;

namespace CrimsonVeil.Player
{
    /// <summary>
    /// 2.5D player: 3D CharacterController locked to the XY plane, driven by <see cref="MotorLogic"/>.
    /// Probes walls and ledges with raycasts so wall slides and ledge grabs are stable.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] MotorSettings settings = new MotorSettings();
        [SerializeField] Transform visualRoot;
        [SerializeField] float turnSharpness = 22f;
        [SerializeField] float squashRecover = 12f;
        [SerializeField] float killY = -25f;
        [SerializeField] LayerMask environment = ~0;

        [Header("Ledge")]
        [Tooltip("Feet are this far below the ledge top while hanging.")]
        [SerializeField] float hangDrop = 1.95f;
        [SerializeField] float minLedgeHeight = 1.2f;
        [SerializeField] float maxLedgeHeight = 2.1f;

        [Header("Whip swing")]
        [Tooltip("Height of the hands holding the whip above the feet while hanging (arms up).")]
        [SerializeField] float gripHeight = 2.05f;

        /// <summary>Where the hands hold the whip (world).</summary>
        public Vector3 GripPosition => transform.position + Vector3.up * gripHeight;

        /// <summary>Latches the whip onto <paramref name="anchor"/> and starts swinging. False if out of reach.</summary>
        public bool TryGrapple(Vector3 anchor) => Motor.BeginSwing(anchor, GripPosition);

        // (Only the hands catch a ledge: the scarf grapples rings - the whip - never lips.)
        /// <summary>The hero fell out of the level (below the kill plane) and is put back at the last checkpoint.</summary>
        public event System.Action Fell;

        public MotorLogic Motor { get; private set; }

        /// <summary>
        /// Held (the Butcher's hook, v0.118): while set, the body hangs where it says - the keys do not move him, the
        /// weapons still strike - and each press of jump or dash is a struggle (<see cref="Struggles"/>). Null: free.
        /// </summary>
        public System.Func<Vector3> Holder { get => holder; set { holder = value; Struggles = 0; } }
        /// <summary>
        /// Helpless (v0.251.0): dying, and kneeling in the cocoon until he has risen - the keys do nothing, the body is
        /// still the world's (it is thrown, it falls, it lands). Fallen out of the level so, he is not put back by the
        /// fall: PlayerHealth takes him to where he last rested.
        /// </summary>
        public bool Helpless { get; set; }
        /// <summary>Below this height he has fallen out of the level.</summary>
        public float KillY => killY;
        System.Func<Vector3> holder;
        /// <summary>Presses of jump or dash since he was taken hold of.</summary>
        public int Struggles { get; private set; }
        public IPlayerInput InputSource { get; set; }
        public Vector3 Velocity => new Vector3(Motor.Velocity.x, Motor.Velocity.y, 0f);
        public bool IsGrounded => Motor.IsGrounded;
        public MotorSettings Settings => settings;

        /// <summary>0..1 through the double jump's somersault, -1 when not flipping.</summary>
        public float FlipProgress => flipTime < 0f ? -1f : Mathf.Clamp01(flipTime / Somersault.Duration);
        /// <summary>0..1 how strongly the scarf is wound round the body by the somersault.</summary>
        public float FlipWrap => Somersault.Wrap(FlipProgress, sinceFlip);
        /// <summary>Which way the somersault turns (the facing when it began).</summary>
        public int FlipFacing { get; private set; } = 1;
        float flipTime = -1f, sinceFlip = -1f;
        /// <summary>The turn (degrees) the body was at when a blow cut the somersault short, and how long ago (s; -1 none).</summary>
        float straightenFrom, straightenTime = -1f;

        /// <summary>How long (s) the body takes to come upright when a blow cuts the somersault short.</summary>
        public const float StraightenTime = 0.06f;

        /// <summary>
        /// A blow cuts the somersault short: the body comes upright at once (within <see cref="StraightenTime"/>, the
        /// shorter way round) and the blow is struck from it - not upside down part way through the turn (the user: "a
        /// ještě horší je to, když zavolám útok během kotoulu ... doanimovat postavu, aby se narovnala, a pak provedla
        /// útok? Tím by se nestávalo, že útočí hlavou dolů"). Other games cut the flip the same way, in a few frames.
        /// </summary>
        public void CutSomersault()
        {
            if (flipTime < 0f) return;
            straightenFrom = Mathf.DeltaAngle(0f, Somersault.Angle(FlipProgress, FlipFacing));
            straightenTime = 0f;
            flipTime = -1f;
            // (the whirl lets go of the scarf at once: wound round him it held the weapon in at his body through the
            // wind-up - the lash began at his hip instead of from up behind him as from a leap)
            sinceFlip = Somersault.LetGo;
        }

        /// <summary>The body's turn (degrees) as it comes upright after a blow cut the somersault short (0: upright).</summary>
        public float StraightenAngle => straightenTime < 0f ? 0f
            : straightenFrom * (1f - Mathf.SmoothStep(0f, 1f, straightenTime / StraightenTime));

        CharacterController controller;
        CollisionFlags lastFlags;
        float planeZ;
        Vector3 spawnPoint;
        Vector3 squash = Vector3.one;
        float yaw = 90f;
        float roll;
        Vector3 visualRest;

        // Ledge bookkeeping
        float probedLedgeTop, probedWallX;
        int probedLedgeSide;
        Vector3 climbStart, climbTarget;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            Motor = new MotorLogic(settings);
            planeZ = transform.position.z;
            spawnPoint = transform.position;
            if (InputSource == null) InputSource = GetComponent<IPlayerInput>();
            if (visualRoot != null) visualRest = visualRoot.localPosition;
            Motor.SwingReleased += () => squash = new Vector3(0.84f, 1.18f, 0.84f);

            Motor.Jumped += () => squash = new Vector3(0.82f, 1.2f, 0.82f);
            Motor.AirJumped += () =>
            {
                flipTime = 0f;
                sinceFlip = -1f;
                straightenTime = -1f;
                FlipFacing = Motor.Facing;
                squash = new Vector3(0.9f, 1.1f, 0.9f);
            };
            // (kicking off a wall he turns his back on it at once: turned round smoothly, he swung through facing the
            // camera, arms still up from the wall - for a few frames he seemed to jump at the player, v0.154)
            Motor.WallJumped += () => { squash = new Vector3(0.8f, 1.22f, 0.8f); snapTurn = true; };
            Motor.Landed += () => squash = new Vector3(1.18f, 0.84f, 1.18f);
            Motor.Dashed += () => squash = new Vector3(1.25f, 0.85f, 1f);
            Motor.LedgeGrabbed += OnLedgeGrabbed;
            Motor.ClimbStarted += OnClimbStarted;
            Motor.ClimbFinished += OnClimbFinished;
            if (GetComponent<HeroSounds>() == null) gameObject.AddComponent<HeroSounds>();
        }

        void Update() => Simulate(Time.deltaTime);

        public void Simulate(float dt)
        {
            if (dt <= 0f) return;
            using var marker = CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.Player);
            dt = Mathf.Min(dt, 1f / 30f);

            var input = new MotorInput();
            if (InputSource != null)
            {
                input.moveX = InputSource.MoveX;
                lastMoveX = input.moveX;
                input.aimY = InputSource.AimY;
                input.jumpPressed = InputSource.JumpPressed;
                input.jumpHeld = InputSource.JumpHeld;
                input.dashPressed = InputSource.DashPressed;
                input.stand = InputSource.StandHeld;
            }

            if (Helpless) input = new MotorInput();

            if (holder != null)
            {
                if (input.jumpPressed || input.dashPressed) Struggles++;
                Motor.Velocity = Vector2.zero;
                var held = holder();
                held.z = planeZ;
                SetPosition(held);
                UpdateFlip(dt);
                UpdateVisual(dt);
                return;
            }
            Motor.Grip = CrimsonVeil.Combat.SlickPuddle.GripAt(transform.position);
            // (v0.148: and the Reaper's hourglass turned - time slow for him)
            Motor.Pace = Mathf.Min(CrimsonVeil.Combat.MiasmaCloud.PaceAt(transform.position + Vector3.up * 0.9f), CrimsonVeil.Combat.ReaperTime.Pace);
            // (v0.248.0: and his hands up out of the floor hold him by the legs - a dash or a slide tears him free)
            Motor.Held = CrimsonVeil.Combat.ReaperGrasp.Tend(transform.position, Motor.IsDashing || Motor.IsSliding);

            var state = Motor.State;
            bool attached =state == MotorState.LedgeHang || state == MotorState.Climbing || state == MotorState.Swinging;
            int wall = attached ? 0 : ProbeWall(input.moveX);
            int ledge = 0;
            // (thrown by a blow - torn in on the Butcher's chain - he flies helpless: no lip is caught until it wears off, v0.120)
            if (!attached && !controller.isGrounded && Motor.Velocity.y <= 2f && !Motor.IsStunned)
            {
                int dir = Mathf.Abs(input.moveX) > 0.1f ? (input.moveX > 0f ? 1 : -1) : Motor.Facing;
                if (ProbeLedge(dir, out probedLedgeTop, out probedWallX)) ledge = dir;
            }
            probedLedgeSide = ledge;

            var contacts = new MotorContacts
            {
                grounded = (!attached || state == MotorState.Swinging) && controller.isGrounded,
                ceiling = (lastFlags & CollisionFlags.Above) != 0,
                wallSide = wall,
                ledgeSide = ledge,
                gripPosition = GripPosition,
                lowCeiling = controller.isGrounded && !attached && HeadBlocked(),
            };

            Vector2 v = Motor.Tick(dt, input, contacts);
            SetLow(Motor.IsCrouching || Motor.IsSliding || Motor.IsRolling);

            if (Motor.State == MotorState.Climbing)
            {
                SetPosition(ClimbPath(climbStart, climbTarget, Motor.ClimbProgress));
            }
            else if (Motor.State != MotorState.LedgeHang)
            {
                Vector3 step = new Vector3(v.x, v.y, 0f) * dt;
                StepUnderTheRoof(step.x);
                if (Motor.IsSwinging)
                {
                    float free = SwingStepFree(step);
                    if (free < 1f) { step *= free; Motor.BlockSwing(GripPosition + step); }
                }
                lastFlags = controller.Move(step);
            }

            var p = transform.position;
            if (Mathf.Abs(p.z - planeZ) > 0.0001f)
            {
                p.z = planeZ;
                SetPosition(p);
            }
            // (helpless - dying - he is not put back by the fall: PlayerHealth sees him gone and takes him on.
            // Alive, the fall is his death since v0.254.0: PlayerHealth hears Fell and makes him helpless; a bare
            // controller, with no one to take him on, is put back at once as before)
            if (p.y < killY && !Helpless) { Fell?.Invoke(); if (!Helpless) Respawn(); }

            UpdateFlip(dt);
            UpdateVisual(dt);
        }

        /// <summary>
        /// The body on the whip hangs along the rope from the hands (<see cref="UpdateVisual"/> turns it round them), but
        /// the controller's capsule stays upright under them: swung out high, the body stuck out sideways through a wall
        /// the capsule never touched. This capsule lies along the rope from below the hands to the shins.
        /// </summary>
        public const float SwingBodyTop = 0.3f, SwingBodyEnd = 0.45f, SwingBodyRadius = 0.22f;
        /// <summary>Below this tilt of the rope (degrees) the upright capsule is the body well enough.</summary>
        public const float SwingBodyTilt = 15f;
        readonly Collider[] overlap = new Collider[16];

        /// <summary>Does the body hanging along the rope from hands at <paramref name="grip"/> run into the level?</summary>
        public bool SwingBodyBlocked(Vector3 grip)
        {
            Vector3 anchor = new Vector3(Motor.SwingAnchor.x, Motor.SwingAnchor.y, grip.z);
            Vector3 dir = grip - anchor;
            if (dir.sqrMagnitude < 1e-4f) return false;
            dir.Normalize();
            if (Vector3.Angle(dir, Vector3.down) < SwingBodyTilt) return false;
            int n = Physics.OverlapCapsuleNonAlloc(grip + dir * SwingBodyTop, grip + dir * (gripHeight - SwingBodyEnd), SwingBodyRadius,
                                                   overlap, environment, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = overlap[i];
                if (c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<CrimsonVeil.Combat.IHostile>() != null) continue;   // creatures are no walls
                return true;
            }
            return false;
        }

        /// <summary>How much (0..1) of this step on the whip the body can take before it runs into the level.</summary>
        float SwingStepFree(Vector3 step)
        {
            Vector3 grip = GripPosition;
            if (!SwingBodyBlocked(grip + step)) return 1f;
            if (SwingBodyBlocked(grip)) return 1f;   // already against it (caught the ring there): don't stick fast
            float lo = 0f, hi = 1f;
            for (int i = 0; i < 5; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (SwingBodyBlocked(grip + step * mid)) hi = mid; else lo = mid;
            }
            return lo;
        }

        [Header("Crouch")]
        [Tooltip("Height of the body crouched or sliding (it passes under anything higher). The crouched hero is up to 1.24 m to the top of his hair: at 1 m he crawled under a 1.1 m roof with his hair through it.")]
        [SerializeField] float crouchHeight = 1.2f;
        float standHeight = -1f, standCenterY, standStep;

        /// <summary>
        /// The step the body climbs while low (m). The controller lifts the body by its step offset to try a step: low,
        /// under a ceiling hardly higher than the body (a 1.1 m tunnel), that lifted him into the tunnel's face and he
        /// stuck at its mouth - a slide stopped dead, a crawl crept in a millimetre a frame.
        /// </summary>
        public const float LowStep = 0.04f;

        /// <summary>Is the body crouched low (crouching or sliding)?</summary>
        public bool IsLow { get; private set; }
        public float CrouchHeight => crouchHeight;

        /// <summary>Is there something over the hero that leaves no room to stand up?</summary>
        public bool HeadBlocked()
        {
            float stand = standHeight > 0f ? standHeight : controller.height;
            float r = controller.radius * 0.9f;
            // (from inside the crouched body: a cast starting inside a collider doesn't hit it, the hero's own included)
            var origin = transform.position + Vector3.up * (crouchHeight * 0.6f);
            float dist = stand - crouchHeight * 0.6f - r + 0.02f;
            return Physics.SphereCast(origin, r, Vector3.up, out _, dist, environment, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// The step the controller may lift the body by, no more than there is room over the head - here and a little
        /// ahead. To try a step the controller lifts the capsule first: walking upright under a wall hanging 2 m over
        /// the floor (0.07 m over the head) that lift put him into the wall's lower edge and he stood still against it
        /// for a sixth of a second at full run (the user: "kratky zaskub", v0.215.6).
        /// </summary>
        void StepUnderTheRoof(float stepX)
        {
            if (standHeight < 0f) return;
            float full = IsLow ? Mathf.Min(standStep, LowStep) : standStep;
            float r = controller.radius * 0.95f;
            float topSphere = controller.center.y + controller.height * 0.5f - controller.radius;
            float room = full;
            float ahead = Mathf.Abs(stepX) > 1e-5f ? Mathf.Sign(stepX) * (controller.radius + RoofLookAhead) : 0f;
            for (int i = 0; i < 2; i++)
            {
                var origin = transform.position + new Vector3(i == 0 ? 0f : ahead, topSphere, 0f);
                if (i == 1 && ahead == 0f) break;
                // (from the top of the capsule's own sphere: a cast starting inside a collider doesn't hit it)
                if (Physics.SphereCast(origin, r, Vector3.up, out var hit, full + controller.radius + controller.skinWidth, environment, QueryTriggerInteraction.Ignore))
                    room = Mathf.Min(room, hit.distance - (controller.radius - r) - controller.skinWidth - 0.01f);
            }
            controller.stepOffset = Mathf.Clamp(room, 0f, full);
        }

        /// <summary>How far (m) past the capsule the room over the head is looked for when stepping (where it goes next).</summary>
        public const float RoofLookAhead = 0.35f;

        /// <summary>Shrinks the body to the crouch height (feet where they are) or stands it up again.</summary>
        void SetLow(bool low)
        {
            if (standHeight < 0f) { standHeight = controller.height; standCenterY = controller.center.y; standStep = controller.stepOffset; }
            if (low == IsLow) return;
            IsLow = low;
            float h = low ? crouchHeight : standHeight;
            controller.stepOffset = low ? Mathf.Min(standStep, LowStep) : standStep;
            controller.height = h;
            controller.center = new Vector3(controller.center.x, low ? standCenterY - (standHeight - h) * 0.5f : standCenterY, controller.center.z);
        }

        /// <summary>Wall in contact on the side we push towards (or either side), measured at two heights.</summary>
        int ProbeWall(float moveX)
        {
            int preferred = Mathf.Abs(moveX) > 0.1f ? (moveX > 0f ? 1 : -1) : 0;
            if (preferred != 0 && WallAt(preferred)) return preferred;
            if (WallAt(1)) return 1;
            if (WallAt(-1)) return -1;
            return 0;
        }

        bool WallAt(int dir)
        {
            float reach = controller.radius + 0.08f;
            Vector3 d = new Vector3(dir, 0f, 0f);
            Vector3 p = transform.position;
            return Hit(p + Vector3.up * 0.45f, d, reach, out var low) && Mathf.Abs(low.normal.y) < 0.4f
                && Hit(p + Vector3.up * 1.35f, d, reach, out var high) && Mathf.Abs(high.normal.y) < 0.4f;
        }

        /// <summary>
        /// A grabbable ledge: wall at chest height, free space above it, a flat top within hand reach
        /// and room to stand on it.
        /// </summary>
        public bool ProbeLedge(int dir, out float top, out float wallX) => ProbeLedge(dir, maxLedgeHeight, out top, out wallX);

        /// <summary>As above, for ledges up to <paramref name="maxHeight"/> above the feet.</summary>
        public bool ProbeLedge(int dir, float maxHeight, out float top, out float wallX)
        {
            float maxLedgeHeight = maxHeight;
            top = wallX = 0f;
            Vector3 p = transform.position;
            Vector3 d = new Vector3(dir, 0f, 0f);
            float reach = controller.radius + 0.35f;

            if (!Hit(p + Vector3.up * 1.3f, d, reach, out var wallHit) || Mathf.Abs(wallHit.normal.y) > 0.4f) return false;
            if (Hit(p + Vector3.up * (maxLedgeHeight + 0.15f), d, reach + 0.2f, out _)) return false;

            Vector3 down = new Vector3(wallHit.point.x + dir * 0.25f, p.y + maxLedgeHeight + 0.15f, p.z);
            if (!Hit(down, Vector3.down, maxLedgeHeight + 0.15f - minLedgeHeight + 0.05f, out var topHit) || topHit.normal.y < 0.7f) return false;

            float h = topHit.point.y - p.y;
            if (h < minLedgeHeight || h > maxLedgeHeight) return false;

            Vector3 standBottom = new Vector3(wallHit.point.x + dir * 0.5f, topHit.point.y + 0.35f, p.z);
            if (Physics.CheckCapsule(standBottom, standBottom + Vector3.up * 1.2f, 0.25f, environment, QueryTriggerInteraction.Ignore)) return false;

            top = topHit.point.y;
            wallX = wallHit.point.x;
            return true;
        }

        bool Hit(Vector3 origin, Vector3 dir, float dist, out RaycastHit hit)
        {
            return Physics.Raycast(origin, dir, out hit, dist, environment, QueryTriggerInteraction.Ignore);
        }

        void OnLedgeGrabbed()
        {
            int dir = probedLedgeSide != 0 ? probedLedgeSide : Motor.AttachSide;
            // The hands go where the lip really is - measured just under the top, not where the wall was hit at chest
            // height (a rounded or undercut rock's lip can be well away from its side lower down).
            float lipX = MeasureLip(dir, probedLedgeTop, probedWallX);
            LipPoint = new Vector3(lipX, probedLedgeTop, planeZ);
            var hang = new Vector3(HangX(dir, lipX, probedWallX, controller.radius), probedLedgeTop - hangDrop, planeZ);
            climbTarget = new Vector3(lipX + dir * 0.45f, probedLedgeTop + 0.02f, planeZ);
            squash = new Vector3(0.9f, 1.12f, 0.9f);
            SetPosition(hang);
        }

        /// <summary>How far in front of the hero the hands hold the lip while hanging (the hang pose reaches this far).</summary>
        public const float HangReach = 0.3f;

        /// <summary>The lip the hands hold (world), set on grabbing a ledge.</summary>
        public Vector3 LipPoint { get; private set; }

        /// <summary>
        /// Where the hero hangs (x) for a lip at <paramref name="lipX"/>: the hands' reach behind it - but never into the
        /// wall below it, if that bulges out further than the lip.
        /// </summary>
        public static float HangX(int dir, float lipX, float wallX, float radius)
        {
            float byLip = lipX - dir * HangReach;
            float byWall = wallX - dir * (radius + 0.03f);
            return dir > 0 ? Mathf.Min(byLip, byWall) : Mathf.Max(byLip, byWall);
        }

        /// <summary>The x of the ledge's edge just under its top (falls back to the wall hit if nothing is found).</summary>
        float MeasureLip(int dir, float top, float wallX)
        {
            // (cast from behind the hero towards the ledge: his own collider is in the way and must not count)
            var from = new Vector3(wallX - dir * 0.8f, top - 0.06f, planeZ);
            float best = float.MaxValue, lip = wallX;
            foreach (var hit in Physics.RaycastAll(from, new Vector3(dir, 0f, 0f), 1.6f, environment, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform) || Mathf.Abs(hit.normal.y) >= 0.8f) continue;
                if (hit.distance < best) { best = hit.distance; lip = hit.point.x; }
            }
            return lip;
        }

        void OnClimbStarted()
        {
            climbStart = transform.position;
        }

        void OnClimbFinished()
        {
            SetPosition(climbTarget);
            squash = new Vector3(1.12f, 0.9f, 1.12f);
        }

        /// <summary>Up first, then over the lip — a mantle, not a diagonal slide.</summary>
        public static Vector3 ClimbPath(Vector3 start, Vector3 target, float t)
        {
            // (keyed with the mantle pose: pull up, press over the lip, knee on top, then over and stand)
            var k = HeroPoseSolver.ClimbRiseOver(t);
            return new Vector3(Mathf.Lerp(start.x, target.x, k.y), Mathf.Lerp(start.y, target.y, k.x), Mathf.Lerp(start.z, target.z, k.y));
        }

        void SetPosition(Vector3 p)
        {
            controller.enabled = false;
            transform.position = p;
            controller.enabled = true;
        }

        public void Teleport(Vector3 position, bool keepVelocity = false)
        {
            SetPosition(position);
            if (!keepVelocity) Motor.ResetState();
        }

        public void Respawn() => Teleport(spawnPoint);

        public void SetSpawnPoint(Vector3 point) => spawnPoint = point;

        void UpdateFlip(float dt)
        {
            if (flipTime >= 0f)
            {
                flipTime += dt;
                // Done, or cut short: landing, grabbing a ledge, a wall, the whip, a dash.
                bool interrupted = Motor.IsGrounded || Motor.State != MotorState.Normal || Motor.IsDashing;
                if (flipTime >= Somersault.Duration || interrupted)
                {
                    flipTime = -1f;
                    sinceFlip = 0f;
                }
            }
            else if (sinceFlip >= 0f)
            {
                sinceFlip += dt;
                if (sinceFlip > 1f) sinceFlip = -1f;
            }
        }

        int bodyFacing = 1;
        /// <summary>The body turns to the game's facing at once this frame (off a wall), not smoothly.</summary>
        bool snapTurn;
        float lastMoveX;
        /// <summary>On the whip: the way of the last arrow he pumped with (0: none yet) - he turns that way as he swings
        /// that way, even with the arrow let go before the swing came round.</summary>
        int swingWant;
        bool wasSwinging;
        /// <summary>Which way the body faces (the game's facing, except on the whip: see <see cref="MotorLogic.SwingFacing"/>).</summary>
        public int BodyFacing => bodyFacing;

        void UpdateVisual(float dt)
        {
            if (visualRoot == null) return;
            // on the whip he faces the way he pumps (the body only: the game's facing - and the whip - stay)
            if (Motor.IsSwinging)
            {
                if (!wasSwinging) swingWant = 0;
                if (Mathf.Abs(lastMoveX) > 0.3f) swingWant = lastMoveX > 0f ? 1 : -1;
                bodyFacing = MotorLogic.SwingFacing(swingWant, Motor.SwingVelocity.x, bodyFacing);
            }
            else
            {
                // letting go of the whip he keeps the way he faces (the game's facing was the one he caught the ring with:
                // he turned round as he let go)
                if (wasSwinging) Motor.FaceTo(bodyFacing);
                bodyFacing = Motor.Facing;
            }
            wasSwinging = Motor.IsSwinging;
            float targetYaw = bodyFacing > 0 ? 90f : -90f;
            yaw = snapTurn ? targetYaw : Mathf.LerpAngle(yaw, targetYaw, MovementMath.Damp(turnSharpness, dt));
            snapTurn = false;
            // On the whip the whole body hangs along it, pivoting round the hands.
            float targetRoll = Motor.IsSwinging ? Motor.SwingAngle * Mathf.Rad2Deg : 0f;
            roll = Mathf.LerpAngle(roll, targetRoll, MovementMath.Damp(Motor.IsSwinging ? 20f : 10f, dt));
            var tilt = Quaternion.AngleAxis(roll, Vector3.forward);
            visualRoot.localRotation = tilt * Quaternion.Euler(0f, yaw, 0f);
            var grip = Vector3.up * gripHeight;
            visualRoot.localPosition = visualRest + grip - tilt * grip;

            // The somersault turns the whole body round its hips (and, cut short by a blow, it comes upright the same way).
            float flip = Somersault.Angle(FlipProgress, FlipFacing);
            if (straightenTime >= 0f)
            {
                straightenTime += dt;
                flip = StraightenAngle;
                if (straightenTime >= StraightenTime) straightenTime = -1f;
            }
            if (flip != 0f)
            {
                var turn = Quaternion.AngleAxis(flip, Vector3.forward);
                var hips = Vector3.up * Somersault.Pivot;
                visualRoot.localPosition = hips + turn * (visualRoot.localPosition - hips);
                visualRoot.localRotation = turn * visualRoot.localRotation;
            }

            squash = Vector3.Lerp(squash, Vector3.one, MovementMath.Damp(squashRecover, dt));
            visualRoot.localScale = UnderTheRoof(squash);
        }

        /// <summary>How far (m) under a roof the stretched body's top is kept.</summary>
        public const float RoofClearance = 0.03f;

        /// <summary>
        /// The stretch of a jump stops at a roof. Taking off, the body is drawn a fifth taller for a moment; under a low
        /// roof that put the head 0.37 m into the stone. It is stretched only as far as there is room over him
        /// (never squeezed below his own height: the capsule has that much room).
        /// </summary>
        Vector3 UnderTheRoof(Vector3 scale)
        {
            if (scale.y <= 1f || controller == null) return scale;
            float height = controller.height;
            float r = controller.radius * 0.9f;
            var origin = transform.position + Vector3.up * (height * 0.5f);
            float reach = height * (scale.y - 0.5f) - r + 0.05f;   // (up to where the stretched head would be)
            if (reach <= 0f || !Physics.SphereCast(origin, r, Vector3.up, out var hit, reach, environment, QueryTriggerInteraction.Ignore))
                return scale;
            scale.y = StretchUnder(scale.y, height, height * 0.5f + hit.distance + r);
            return scale;
        }

        /// <summary>The stretch (the body's scale up, 1 = his own height) that a roof <paramref name="room"/> m over his
        /// feet leaves a body <paramref name="height"/> m tall, of the <paramref name="stretch"/> asked for.</summary>
        public static float StretchUnder(float stretch, float height, float room)
            => stretch <= 1f ? stretch : Mathf.Clamp((room - RoofClearance) / Mathf.Max(0.01f, height), 1f, stretch);
    }
}
