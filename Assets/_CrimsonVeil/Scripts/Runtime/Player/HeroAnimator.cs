using System.Collections.Generic;
using CrimsonVeil.Combat;
using CrimsonVeil.Core;
using CrimsonVeil.Veil;
using UnityEngine;

namespace CrimsonVeil.Player
{
    /// <summary>
    /// Applies <see cref="HeroPoseSolver"/> to the hero rig by bone name. Rotation axes and signs are
    /// calibrated at startup from the rig itself (<see cref="RigJoint"/>).
    /// </summary>
    [DefaultExecutionOrder(0)]
    public sealed class HeroAnimator : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] VeilController veil;
        [Tooltip("Root of the imported hero model (child of the player's visual root).")]
        [SerializeField] Transform model;
        /// <summary>The hero's model (its forward is the way the body faces).</summary>
        public Transform Model => model;
        /// <summary>The top of his neck (world): where the scarf is tied.</summary>
        public Vector3 NeckPosition => neck != null ? neck.position : transform.position + Vector3.up * 1.4f;
        [Tooltip("Optional: moved to the neck every frame so the veil follows the body.")]
        [SerializeField] Transform veilAnchor;
        [SerializeField] Vector3 veilAnchorOffset = new Vector3(0f, -0.04f, 0f);

        public HeroPoseSolver Solver { get; } = new HeroPoseSolver();
        public bool IsReady { get; private set; }

        RigJoint spine, chest, head, thighL, kneeL, footL, thighR, kneeR, footR, armL, elbowL, armR, elbowR;
        Transform hips;
        Vector3 hipsRest;
        Transform neck, spineBone;
        Transform[] trunkBones = System.Array.Empty<Transform>();

        void Awake()
        {
            if (player == null) player = GetComponentInParent<PlayerController>();
            if (veil == null && player != null) veil = player.GetComponent<VeilController>();
            if (model == null) model = transform;
            mocap = GetComponent<HeroMocap>();
            health = player != null ? player.GetComponent<PlayerHealth>() : null;
            IsReady = Setup();
            if (IsReady && GetComponent<HeroWallTouchUp>() == null) gameObject.AddComponent<HeroWallTouchUp>().Animator = this;
            if (IsReady)
            {
                var hands = new HeroHands(model, hips); // (in the bind pose: the fingers' rest is measured here)
                Hands = hands.IsReady ? hands : null;
            }
        }

        bool Setup()
        {
            Transform Find(string n) => RigJoint.FindDeep(model, n);
            hips = Find("Hips");
            neck = Find("Neck");
            spineBone = Find("Spine");
            trunkBones = new[] { hips, spineBone };
            var footLT = Find("Foot.L");
            var footRT = Find("Foot.R");
            if (hips == null || neck == null || footLT == null || footRT == null)
            {
                Debug.LogWarning("[HeroAnimator] Rig bones not found under " + model.name);
                return false;
            }

            // Align the model so its forward (heel → toe) matches our forward (+Z of the parent).
            Vector3 up = model.parent != null ? model.parent.up : Vector3.up;
            Vector3 modelForward = Vector3.ProjectOnPlane(footLT.up, up).normalized;
            Vector3 forward = model.parent != null ? model.parent.forward : Vector3.forward;
            if (modelForward.sqrMagnitude > 0.5f)
                model.rotation = Quaternion.FromToRotation(modelForward, forward) * model.rotation;

            Vector3 lateral = Vector3.Cross(up, forward).normalized;
            hipsRest = hips.localPosition;

            RigJoint J(string bone, string child, Vector3 measure)
            {
                var c = Find(child);
                return c == null ? null : RigJoint.Create(Find(bone), lateral, () => c.position, measure);
            }

            spine = J("Spine", "Chest", forward);
            chest = J("Chest", "Neck", forward);
            var headT = Find("Head");
            head = RigJoint.Create(headT, lateral, () => headT.position + headT.up * 0.15f, forward);
            thighL = J("UpperLeg.L", "LowerLeg.L", forward);
            thighR = J("UpperLeg.R", "LowerLeg.R", forward);
            kneeL = J("LowerLeg.L", "Foot.L", -forward);
            kneeR = J("LowerLeg.R", "Foot.R", -forward);
            footL = RigJoint.Create(footLT, lateral, () => footLT.position + footLT.up * 0.15f, up);
            footR = RigJoint.Create(footRT, lateral, () => footRT.position + footRT.up * 0.15f, up);
            armL = J("UpperArm.L", "LowerArm.L", forward);
            armR = J("UpperArm.R", "LowerArm.R", forward);
            elbowL = J("LowerArm.L", "Hand.L", forward);
            elbowR = J("LowerArm.R", "Hand.R", forward);

            // The rest of the body (HeroBodyMotion): each joint calibrated the same way (turn it a little, see which
            // way its probe goes). Second axes: the spine and chest turn round the vertical, the arms swing out.
            var shoulderLT = Find("Shoulder.L");
            var shoulderRT = Find("Shoulder.R");
            var upperL = Find("UpperArm.L");
            var upperR = Find("UpperArm.R");
            var chestT = Find("Chest");
            var legR = Find("UpperLeg.R");
            if (shoulderRT != null)
            {
                spine?.WithSecond(up, () => shoulderRT.position, forward);
                chest?.WithSecond(up, () => shoulderRT.position, forward);
            }
            pelvis = chestT != null ? RigJoint.Create(hips, lateral, () => chestT.position, forward) : null;
            if (pelvis != null && legR != null) pelvis.WithSecond(up, () => legR.position, forward);
            neckJ = headT != null ? RigJoint.Create(neck, lateral, () => headT.position, forward) : null;
            shoulderL = upperL != null ? RigJoint.Create(shoulderLT, lateral, () => upperL.position, forward) : null;
            shoulderR = upperR != null ? RigJoint.Create(shoulderRT, lateral, () => upperR.position, forward) : null;
            Vector3 Outward(Transform t) => t != null && chestT != null ? Vector3.Project(t.position - chestT.position, lateral).normalized : lateral;
            if (armL != null && upperL != null) { var c = Find("LowerArm.L"); var o = Outward(upperL); armL.WithSecond(forward, () => c.position, o); }
            if (armR != null && upperR != null) { var c = Find("LowerArm.R"); var o = Outward(upperR); armR.WithSecond(forward, () => c.position, o); }
            RigJoint Tip(string bone, float reach, Vector3 measure)
            {
                var t = Find(bone);
                return t == null ? null : RigJoint.Create(t, lateral, () => t.position + t.up * reach, measure);
            }
            upperArmL = upperL; upperArmR = upperR; shoulderBoneR = shoulderRT;
            lowerArmL = Find("LowerArm.L"); lowerArmR = Find("LowerArm.R");
            handL = Find("Hand.L"); handR = Find("Hand.R");
            // (for the brace on a wall: found here, as a search reads every bone's name - a new string each)
            palmL = PalmOf(handL, "L"); palmR = PalmOf(handR, "R");
            legUpperL = Find("UpperLeg.L"); legLowerL = Find("LowerLeg.L"); legFootL = Find("Foot.L");
            wristL = Tip("Hand.L", 0.08f, forward);
            wristR = Tip("Hand.R", 0.08f, forward);
            toeL = Tip("Toe.L", 0.05f, up);
            toeR = Tip("Toe.R", 0.05f, up);
            SetupContacts();
            handSkinR = System.Array.IndexOf(ContactBones, "Hand.R"); handSkinL = System.Array.IndexOf(ContactBones, "Hand.L");
            SetupFootfalls();
            lookHead = Find("Head"); lookNeck = Find("Neck"); lookChest = Find("UpperChest");
            // (the way the face looks, in the head's own space: in the pose he is built in the eyes' bones point
            // straight ahead - later the eyes move in the head, so the head is what is measured)
            var eyeL = Find("Eye.L"); var eyeR = Find("Eye.R");
            hasFace = lookHead != null && eyeL != null && eyeR != null;
            if (hasFace)
            {
                Vector3 ahead = ((eyeL.up + eyeR.up) * 0.5f).normalized;
                faceAhead = Quaternion.Inverse(lookHead.rotation) * ahead;
                if (lookChest != null) chestAhead = Quaternion.Inverse(lookChest.rotation) * ahead;
            }
            leanSpine = Find("Spine"); leanChest = Find("Chest");
            if (leanSpine != null && leanChest != null && lookNeck != null)
            {
                // (half the turn is taken at the waist and half at the chest: how far that carries the neck, against
                // the whole of the turn taken at the hips)
                float whole = Vector3.Distance(hips.position, lookNeck.position);
                float above = Vector3.Distance(leanSpine.position, lookNeck.position) + Vector3.Distance(leanChest.position, lookNeck.position);
                leanGain = above > 1e-4f ? Mathf.Clamp(2f * whole / above, 1f, 2.5f) : 1f;
            }
            SetupBodyPoints();
            SetupHandPoints();
            return spine != null && thighL != null && thighR != null && armL != null && armR != null;
        }

        HeroMocap mocap;
        PlayerHealth health;
        float stillTime, lastAttackT = -1f;
        int swing;
        bool wasStriking;
        // what happened lately (for the captured motion: see HeroMocap.Context)
        HeroMocap.Context ctx = HeroMocap.Context.Default;
        bool wasGroundedM = true, wasHangingM, wasWallSliding, wasDead;
        float lastVy, lastHealth = -1f, sinceFast = 99f, airTop, sinceBlow = 99f;
        int lastBlocks, lastAbsorbs, lastFacing;

        /// <summary>Keeps <see cref="ctx"/>: the times since a landing (and how hard), a jump off a wall, a catch of the
        /// lip, a hurt, a block, death and the return to life; the swing's phase, the dash's progress.</summary>
        void Track(in HeroState s, float dt)
        {
            ctx.sinceLanded += dt; ctx.sinceWallJump += dt; ctx.sinceHangStart += dt; ctx.sinceHurt += dt;
            ctx.sinceBlock += dt; ctx.sinceDeath += dt; ctx.sinceRespawn += dt;
            ctx.sinceFlinch += dt; ctx.sinceTurn += dt; ctx.sinceStop += dt;
            // turning round, and pulling up, out of a run
            int facing = player.Motor.Facing;
            if (lastFacing != 0 && facing != lastFacing && s.grounded && sinceFast < 0.25f) ctx.sinceTurn = 0f;
            lastFacing = facing;
            // (the moment the keys let go of a run: the brake is 2-3 frames, and played out at a run its last stride left
            // him a moment in the air - the run's flight - while he stopped; setting off again ends the pull-up)
            bool keys = player.InputSource != null && Mathf.Abs(player.InputSource.MoveX) > 0.1f;
            if (s.grounded && !keys && s.speed < HeroMocap.StopFromSpeed + HeroMocap.StopBrakeMargin && sinceFast < 0.3f && ctx.sinceStop > HeroMocap.StopTime && ctx.sinceTurn > 0.3f) ctx.sinceStop = 0f;
            if (keys && ctx.sinceStop < HeroMocap.StopTime) ctx.sinceStop = 99f;
            sinceBlow = s.attacking ? 0f : sinceBlow + dt;
            sinceFast = s.grounded && s.speed >= HeroMocap.StopFromSpeed && sinceBlow > 0.5f ? 0f : sinceFast + dt;   // (a blow's lunge is no run)
            bool still = s.grounded && s.speed < 0.2f;
            ctx.stillTime = still ? ctx.stillTime + dt : 0f;
            float y = player.transform.position.y;
            if (s.grounded && !wasGroundedM) { ctx.sinceLanded = 0f; ctx.landFallHeight = player != null ? player.Motor.LastFallHeight : airTop - y; ctx.landRunSpeed = s.speed; }
            airTop = s.grounded || s.hanging || s.climbing || s.swinging || s.wallSliding ? y : Mathf.Max(airTop, y);
            if (!s.grounded && wasGroundedM && s.verticalVelocity > 0.5f) ctx.jumpSpeed = s.verticalVelocity;
            if (!s.grounded && wasWallSliding && !s.wallSliding && s.verticalVelocity > 0.5f)
            {
                ctx.sinceWallJump = 0f;
                ctx.jumpSpeed = s.verticalVelocity;
            }
            if (s.hanging && !wasHangingM) ctx.sinceHangStart = 0f;
            wasGroundedM = s.grounded; wasHangingM = s.hanging; wasWallSliding = s.wallSliding;
            if (!s.grounded) lastVy = s.verticalVelocity;
            if (health != null && health.Model != null)
            {
                float hp = health.Model.Current;
                if (lastHealth >= 0f && hp < lastHealth - 1e-4f && health.IsAlive) ctx.sinceHurt = 0f;
                lastHealth = hp;
                ctx.health01 = health.Model.Fraction;
                // (v0.251.0: dead while he falls and lies; taken to where he rested he is whole again, and kneels)
                bool dead = health.Phase == PlayerHealth.LifePhase.Dying || health.Phase == PlayerHealth.LifePhase.Shrouded;
                ctx.deathForward = health.FellForward;
                ctx.kneel = health.Kneel;
                if (dead && !wasDead) ctx.sinceDeath = 0f;
                if (!dead && wasDead) ctx.sinceRespawn = 0f;
                wasDead = dead;
                ctx.dead = dead;
                if (health.BlockCount != lastBlocks) { ctx.sinceBlock = 0f; lastBlocks = health.BlockCount; }
                if (health.AbsorbCount != lastAbsorbs) { ctx.sinceFlinch = 0f; lastAbsorbs = health.AbsorbCount; }
            }
            // (the user: a bow is held in the outstretched hand while the other hand draws the string - so whenever he
            // holds it ready, the drawing hand is on the string at his chest, as the concept's)
            ctx.drawing = veil != null && (veil.Drawing || veil.BowAtTheReady);
            ctx.shieldHeld = veil != null && veil.ShieldHeld;
            ctx.dashProgress = player.Motor.DashProgress;
            if (s.swinging)
            {
                var m = player.Motor;
                float omega = Mathf.Sqrt(m.Settings.SwingGravity / Mathf.Max(0.5f, m.SwingLength));
                ctx.swingPhase = HeroMocap.SwingPhase(m.SwingAngle * player.BodyFacing, m.SwingAngularVelocity * player.BodyFacing, omega);
                ctx.swingAmplitude = HeroMocap.SwingAmplitude(m.SwingAngle, m.SwingAngularVelocity, omega);
            }
            bool striking = s.attacking && s.attackT >= 0f;
            if (striking && (!wasStriking || s.attackT < lastAttackT - 0.3f)) swing++;
            wasStriking = striking;
            lastAttackT = s.attackT;
            // which blow of the chain: the veil's combo (a pause starts it again from the first)
            ctx.swing = veil != null ? veil.Combo.Step : swing;
        }

        RigJoint pelvis, neckJ, shoulderL, shoulderR, wristL, wristR, toeL, toeR;
        Transform upperArmL, upperArmR, lowerArmL, lowerArmR, handL, handR, shoulderBoneR;

        /// <summary>
        /// Hanging and mantling, the hands stay on the lip while the body moves: the pose only roughly places the arms,
        /// a two-bone reach puts the wrists on the stone - hooked over the lip while hanging and pulling up, flat on
        /// the top while pressing over it - until the knee is up and they let go.
        /// </summary>
        void ReachLip(in HeroState s)
        {
            float weight = HeroPoseSolver.LipHold(s.hanging, s.climbing, s.climbProgress);
            HandsOffLip = 0f;
            LipPull = 0f;
            int dir = player.Motor.AttachSide != 0 ? player.Motor.AttachSide : player.Motor.Facing;
            float climb = s.hanging ? 0f : s.climbProgress;
            Vector2 off = HeroPoseSolver.LipHandOffset(climb);
            var lip = player.LipPoint;
            if (weight <= 0f)
            {
                LegsAtTheLip(lip, dir, s.climbing, climb);
                return;
            }
            // hanging with a weapon cast, the right hand has let go of the lip to wield it
            float free = HeroPoseSolver.HangFreeArm(s.hanging, s.weaponHeld);
            float right = weight * (1f - free);

            // The hands hold the lip and the body hangs from them - never the other way round. The catch throws the
            // knees at the wall, and the body, put back out of it (KeepOffWalls), went further from the lip than the
            // arms are long: for the first half second of every hang the hands were 15 to 25 cm off the stone, in the
            // air. So the body comes back as far as the arms need, and under the lip it is the legs that give way.
            Vector3 pull;
            if (s.hanging && handL != null && handR != null)
            {
                // Hanging, the body is aligned to the lip by the pose's own hands (as a motion warp aligns a root to its
                // target): the clip hangs from its hands at its own distance under and off them, the feet on its wall -
                // so the body hangs where the hold puts it, not where the capsule is. (Pulled only as far as the arms
                // needed, the clip's braced feet hung in the air in front of the wall, the knees folded up.)
                Vector3 grip = right > 0.5f ? 0.5f * (handL.position + handR.position) : handL.position;
                pull = new Vector3(lip.x + dir * off.x - grip.x, lip.y + off.y - grip.y, 0f);
            }
            else
            {
                pull = WithinReach(upperArmL, lowerArmL, handL, lip, off, dir);
                if (right > 0.5f)
                {
                    Vector3 other = WithinReach(upperArmR, lowerArmR, handR, lip, off, dir);
                    if (other.sqrMagnitude > pull.sqrMagnitude) pull = other;
                }
            }
            pull *= weight;
            if (pull.sqrMagnitude > 0f) hips.position += pull;
            LipPull = pull.magnitude;
            LegsAtTheLip(lip, dir, s.climbing, climb);
            float press = HeroPoseSolver.LipPress(climb);
            HandsOffLip = Reach(upperArmL, lowerArmL, handL, lip, off, dir, weight, press);
            float offRight = Reach(upperArmR, lowerArmR, handR, lip, off, dir, right, press);
            if (right > 0.5f) HandsOffLip = Mathf.Max(HandsOffLip, offRight);
            LayOnLip(handL, palmL, dir, weight, 1f - press);
            LayOnLip(handR, palmR, dir, right, 1f - press);
            if (free > 0f) KeepHandOffTheFace(upperArmR, lowerArmR, handR, handSkinR, lip, dir, free);
        }

        /// <summary>How far (m) the fingers reach past the hand's own skin (a fist round a grip, an open hand).</summary>
        public const float FingersPastHand = 0.08f;
        int handSkinR = -1;

        /// <summary>
        /// Hanging with a weapon cast, the hand that wields it has let go of the lip - and, wielding it at the wall he
        /// hangs on, went into the stone (up to 19 cm, the forearm after it). Below the lip's top it stays this side of
        /// the face: the arm folds, the elbow back and down. Over the top there is no wall, and the hand is free.
        /// </summary>
        void KeepHandOffTheFace(Transform upper, Transform lower, Transform hand, int skin, Vector3 lip, int dir, float weight)
        {
            if (upper == null || lower == null || hand == null || skin < 0 || contactBones == null) return;
            float ahead = FurthestOf(skin, dir);
            if (float.IsInfinity(ahead)) return;
            float past = ahead + FingersPastHand - lip.x * dir + ToesOffFace;
            float below = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lip.y + 0.1f, lip.y, hand.position.y));
            float back = past * below * weight;
            if (back <= 0f) return;
            Vector3 target = hand.position - new Vector3(dir * back, 0f, 0f);
            Vector3 pole = upper.position + new Vector3(-dir * 0.6f, -0.6f, 0f);
            Quaternion kept = hand.rotation;
            LimbReach.Solve(upper, lower, hand, target, pole, 1f);
            hand.rotation = kept;
        }

        /// <summary>A hand's own frame, found once from the fingers as they were modelled: forward along the hand (wrist
        /// to knuckles), up out of its back - in the hand bone's space.</summary>
        struct Palm { public bool known; public Quaternion frame; }
        Palm palmL, palmR;

        static Palm PalmOf(Transform hand, string side)
        {
            if (hand == null) return default;
            var first = RigJoint.FindDeep(hand, "Finger." + side + ".0.0");
            var last = RigJoint.FindDeep(hand, "Finger." + side + ".3.0");
            var knuckle = RigJoint.FindDeep(hand, "Finger." + side + ".1.0");
            var tip = RigJoint.FindDeep(hand, "Finger." + side + ".1.2");
            if (first == null || last == null || knuckle == null || tip == null) return default;
            Vector3 a = hand.InverseTransformPoint(first.position), b = hand.InverseTransformPoint(last.position);
            Vector3 along = (0.5f * (a + b)).normalized;
            Vector3 palm = Vector3.Cross(along, b - a);
            if (palm.sqrMagnitude < 1e-10f) return default;
            // (the fingers curl towards the palm: that is its side)
            Vector3 curl = hand.InverseTransformPoint(tip.position) - hand.InverseTransformPoint(knuckle.position);
            if (Vector3.Dot(palm, curl) < 0f) palm = -palm;
            return new Palm { known = true, frame = Quaternion.LookRotation(along, -palm.normalized) };
        }

        /// <summary>How far down (degrees) from level the fingers point, lying on a lip's top: onto the stone.</summary>
        public const float LipFingersDown = 0f;

        /// <summary>How far (degrees) the hooked hand leans over the lip from straight up (the fingers towards the ledge).</summary>
        public const float LipHookLean = 25f;

        /// <summary>
        /// The hand on the lip. Hanging and pulling up (<paramref name="hook"/> 1) it hooks over the corner as a climber
        /// holds an edge: the palm against the stone, the hand up the face, the fingers curled over onto the top
        /// (<see cref="HeroPoseSolver.LipHook"/>). Pressing over the lip (<paramref name="hook"/> 0) it lies flat on the
        /// top, the fingers into the ledge. (Until v0.107 the open palm lay flat on the top while he hung too - a hold
        /// no hanging body could keep.)
        /// </summary>
        static void LayOnLip(Transform hand, in Palm palm, int dir, float weight, float hook)
        {
            if (hand == null || !palm.known || weight <= 0f) return;
            float tilt = LipFingersDown * Mathf.Deg2Rad;
            var fingers = new Vector3(dir * Mathf.Cos(tilt), -Mathf.Sin(tilt), 0f);
            Quaternion flat = Quaternion.LookRotation(fingers, Vector3.up);
            float lean = LipHookLean * Mathf.Deg2Rad;
            // up the face and over, the back of the hand away from the stone
            Quaternion hooked = Quaternion.LookRotation(new Vector3(dir * Mathf.Sin(lean), Mathf.Cos(lean), 0f),
                                                        new Vector3(-dir * Mathf.Cos(lean), Mathf.Sin(lean), 0f));
            Quaternion want = Quaternion.Slerp(flat, hooked, Mathf.Clamp01(hook)) * Quaternion.Inverse(palm.frame);
            hand.rotation = Quaternion.Slerp(hand.rotation, want, weight);
        }

        /// <summary>How far (m) the wrists of the hands that hold a lip are from their place on it this frame, the reach
        /// done (0 when he holds none).</summary>
        public float HandsOffLip { get; private set; }

        /// <summary>How far (m) the body was brought back towards the lip this frame so the arms reach it.</summary>
        public float LipPull { get; private set; }

        /// <summary>The share of the arm's length it is stretched to at the most, holding a lip.</summary>
        public const float ArmStretch = 0.98f;

        /// <summary>How near (m) the wall under a lip a knee's joint may come before the leg gives way (the knee's own thickness).</summary>
        public const float LegOffFace = 0.06f;

        /// <summary>How far the shoulder has to come towards the hand's place on the lip for the arm to reach it.</summary>
        static Vector3 WithinReach(Transform upper, Transform lower, Transform hand, Vector3 lip, Vector2 off, int dir)
        {
            if (upper == null || lower == null || hand == null) return Vector3.zero;
            var target = new Vector3(lip.x + dir * off.x, lip.y + off.y, upper.position.z);
            float arm = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position);
            return HeroPoseSolver.PullToReach(upper.position, target, arm * ArmStretch);
        }

        /// <summary>How far (m) clear of the stone the toes are kept beside the wall under a lip; a leg gives way to the
        /// stone fully once it is this far (m) into where it may not be.</summary>
        public const float ToesOffFace = 0.015f, LegGive = 0.03f;
        /// <summary>How far (m) over a lip's top the middle of a knee or of a shin is kept (their own thickness).</summary>
        public const float ShinOverCorner = 0.07f;
        /// <summary>Coming over a lip, a foot over its top and within this (m) above it is set down on it (fully from
        /// half of it).</summary>
        public const float StepDown = 0.25f;

        /// <summary>
        /// The legs at a lip, hanging from it and coming up over it. Under the lip a foot stays off its wall: it is set
        /// back off the face, the knee turned out to the side (as a climber's against a wall), where from the side it
        /// reads as a leg hanging a little bent. Coming up over the lip, a foot the pose has in the stone is set back and
        /// up by as much: so it slides up the face to the corner and from there on along the top, where it stands, the
        /// knee folded up and forward - one unbroken way, whichever part of the stone the pose swings it through. (The
        /// climb sets his place on the top while the body is still low over the hands: a foot that came over the lip hung
        /// under its top, in the stone - or, the body lifted clear of it, he rose over the ledge with nothing under him.)
        /// </summary>
        void LegsAtTheLip(Vector3 lip, int dir, bool climbing, float climb)
        {
            if (footfalls[0] == null || footfalls[1] == null) return;
            if (!climbing)
            {
                // Hanging: with a wall under the lip the soles are set on it (a braced hang), with none the legs hang
                // down from the hips.
                float wall = WallFace(new Vector3(hips.position.x - dir * 0.3f, hips.position.y - HangWallDepth, hips.position.z), dir, HangWallReach);
                if (!float.IsNaN(wall)) FeetOnWall(wall, dir, cling, lip.y, HangFootHigh, HangFootLow);
                else LegsDown();
                for (int k = 0; k < 2; k++) KneeOutOfTheStone(footfalls[k], lip, dir);
                return;
            }
            // Pulling up from the braced hang the feet walk up the wall, on its face, until they come over the top (the
            // pose's feet only roughly reached it: from the side they stepped in the air in front of it)
            float early = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClimbFeetOnWall.x, ClimbFeetOnWall.y, climb));
            if (early > 0f)
            {
                float wall = WallFace(new Vector3(hips.position.x - dir * 0.3f, lip.y - 0.35f, hips.position.z), dir, HangWallReach);
                if (!float.IsNaN(wall)) FeetOnWall(wall, dir, early, lip.y);
            }
            for (int k = 0; k < 2; k++)
            {
                var f = footfalls[k];
                if (f.footPoints < 0 || f.toePoints < 0) continue;
                // (the foot by its skin, not its bones: the toes reach 8 cm past theirs)
                float low = Mathf.Min(LowestOf(f.footPoints), LowestOf(f.toePoints));
                float ahead = Mathf.Max(FurthestOf(f.footPoints, dir), FurthestOf(f.toePoints, dir));
                if (float.IsInfinity(low) || float.IsInfinity(ahead)) continue;
                float under = lip.y - low;                         // how far the foot's lowest point is under the lip's top
                float past = ahead - lip.x * dir + ToesOffFace;    // how far its foremost point is past where it may be at the face
                if (under > 0f && past > 0f)
                {
                    float back = climbing ? Mathf.Min(past, under) : past;
                    float up = climbing ? back : 0f;
                    Vector3 hip = f.upper.position, foot = f.foot.position;
                    var target = new Vector3(foot.x - dir * back, foot.y + up, foot.z);
                    Vector3 mid = 0.5f * (hip + target);
                    // (the knee out to its own side: the left leg's to the left, the right leg's to the right)
                    Vector3 aside = mid + new Vector3(-dir * 0.15f, 0f, hip.z >= hips.position.z ? 1f : -1f);
                    Vector3 ahead3 = mid + new Vector3(dir, 0.3f, 0f);
                    float onTop = climbing ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.06f, 0.06f, past - under)) : 0f;
                    Vector3 pole = Vector3.Lerp(f.lower.position, Vector3.Lerp(aside, ahead3, onTop), Mathf.SmoothStep(0f, 1f, back / LegGive));
                    Quaternion kept = f.foot.rotation;
                    LimbReach.Solve(f.upper, f.lower, f.foot, target, pole, 1f);
                    f.foot.rotation = kept;
                }
                else if (climbing && under <= 0f)
                {
                    // Over the top and close above it, the foot is set down on it: it is that foot that carries him
                    // once the hands let go. (Left where the pose had it - a hand's breadth over the stone while the
                    // body caught up - there was a moment with neither a hand on the lip nor a foot on the top.)
                    float over = (f.foot.position.x - lip.x) * dir;
                    float down = -under;
                    float set = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.1f, over))
                                * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(StepDown, StepDown * 0.5f, down));
                    if (set > 0f && down > 0f)
                    {
                        Vector3 target = f.foot.position + Vector3.down * (down * set);
                        Quaternion kept = f.foot.rotation;
                        LimbReach.Solve(f.upper, f.lower, f.foot, target, f.lower.position, 1f);
                        f.foot.rotation = kept;
                    }
                }
                KneeOutOfTheStone(f, lip, dir);
            }
        }

        /// <summary>The foremost point (world x, times <paramref name="dir"/>) of the skin one contact bone carries.</summary>
        float FurthestOf(int c, int dir)
        {
            var b = contactBones[c];
            if (b == null) return float.NegativeInfinity;
            var m = b.localToWorldMatrix;
            float x = float.NegativeInfinity;
            foreach (var p in contactPoints[c]) x = Mathf.Max(x, m.MultiplyPoint3x4(p).x * dir);
            return x;
        }

        /// <summary>
        /// A knee at the wall under the lip, a knee at the lip's corner not yet clear over it, a shin lying across the
        /// corner (the knee over the top, the foot still out past the edge - the trailing leg, coming up after him): the
        /// knee is turned out to the side, as a hurdler's trailing leg goes over the bar. From the side it reads as the
        /// leg drawn up short, and it is clear of the stone. The foot stays where it is.
        /// </summary>
        void KneeOutOfTheStone(Footfall f, Vector3 lip, int dir)
        {
            Vector3 hip = f.upper.position, knee = f.lower.position, foot = f.foot.position;
            float kx = (knee.x - lip.x) * dir, ax = (foot.x - lip.x) * dir;
            // (how far the knee, with its thickness, is into the stone: past the face and under the top)
            float into = Mathf.Min(kx + LegOffFace, lip.y + ShinOverCorner - knee.y);
            if (kx > 0f && ax < 0f)
            {
                float along = kx / (kx - ax);   // where along the shin (knee to ankle) it is over the face
                into = Mathf.Max(into, lip.y + ShinOverCorner - Mathf.Lerp(knee.y, foot.y, along));
            }
            if (into <= 0f) return;
            Vector3 pole = 0.5f * (hip + foot) + new Vector3(-dir * 0.15f, 0f, hip.z >= hips.position.z ? 1f : -1f);
            Quaternion kept = f.foot.rotation;
            LimbReach.Solve(f.upper, f.lower, f.foot, foot, pole, Mathf.SmoothStep(0f, 1f, into / LegGive));
            f.foot.rotation = kept;
        }

        /// <summary>
        /// On the whip both fists hold the rope - the whip hand at the grip, the other just above it - whichever way
        /// the body turns: the arms are only roughly posed, a two-bone reach closes the hands on the line.
        /// </summary>
        void GripRope()
        {
            var m = player.Motor;
            Vector3 grip = player.GripPosition;
            Vector3 up = HeroPoseSolver.RopeUp(grip, m.SwingAnchor);
            Vector3 forward = model != null ? model.forward : Vector3.right * player.BodyFacing;
            GripRopeHand(upperArmR, lowerArmR, handR, grip + up * HeroPoseSolver.RopeLowHand, up, forward);
            GripRopeHand(upperArmL, lowerArmL, handL, grip + up * HeroPoseSolver.RopeHighHand, up, forward);
        }

        float drawWeight;

        /// <summary>
        /// The bow held as the concept's archer holds it (the user: held in the outstretched hand while the other hand
        /// draws the string): the drawing hand is set on the string back by his chest, level with the bow hand, its
        /// elbow out behind him - whenever the bow is ready or drawn. (The mocap aim held it up by his face, a hand's
        /// breadth behind the bow, and the string was dragged forward to it.)
        /// </summary>
        void DrawTheString(float dt)
        {
            // (through the shot as well: the hand draws the string, looses it and stays by the chest - set only when the
            // bow was ready, the drawing hand was left forward at the bow while the shot drew the string 0.5 m back)
            bool want = veil != null && veil.ShapeForm == VeilForm.Bow && veil.Hand != null
                        && (veil.BowAtTheReady || veil.Drawing || (veil.IsAttacking && veil.Form == VeilForm.Bow));
            drawWeight = Mathf.MoveTowards(drawWeight, want ? 1f : 0f, dt / DrawSetTime);
            if (drawWeight <= 0f || veil == null || veil.Hand == null || veil.DrawHand == null) return;
            bool left = veil.DrawHand == handL;
            Transform upper = left ? upperArmL : upperArmR, lower = left ? lowerArmL : lowerArmR, hand = left ? handL : handR;
            if (upper == null || lower == null || hand == null) return;
            float facing = player.BodyFacing >= 0 ? 1f : -1f;
            BendBackToShootUp(facing, Mathf.SmoothStep(0f, 1f, drawWeight));
            TurnSideOn(upper, facing, Mathf.SmoothStep(0f, 1f, drawWeight));
            Vector3 bow = veil.Hand.position;
            // from the bow's own plane most of the way in to his face (DrawToFace); the string follows the palm there
            float plane = VeilController.PalmPoint(veil.Hand).z;
            if (neck != null) plane = Mathf.Lerp(plane, neck.position.z, DrawToFace);
            // (all along the arrow's line, back from the bow: aimed up the hand draws the string down under the bow - kept
            // level behind it, the string ran off sideways from a bow lying on his head and the arrow left from his crown:
            // "střelba lukem nahoru je nepřirozená, jak postoj, tak to, odkud vyletí šíp")
            float aimRad = veil.AimTilt * Mathf.Deg2Rad;
            var arrowWay = new Vector3(facing * Mathf.Cos(aimRad), Mathf.Sin(aimRad), 0f);
            var arrowOver = new Vector3(-facing * Mathf.Sin(aimRad), Mathf.Cos(aimRad), 0f);
            var target = bow - arrowWay * DrawBack + arrowOver * DrawRise;
            target.z = plane;
            // ...as far as the string is drawn: from where it runs straight between the tips back to the chest
            bool loosed = veil.IsAttacking && veil.AttackProgress >= CrimsonVeil.Veil.VeilWeaponPose.BowLooseAt;
            if (loosed)
                // let go, the hand flies on back past the chin and stays there (it went forward again to the straight
                // string and hung open in front of the bow)
                target += -arrowWay * LooseFollowThrough - arrowOver * LooseDrop;
            else if (veil.BowBraceMiddle is Vector3 brace)
            {
                var braced = bow + arrowWay * Vector3.Dot(brace - bow, arrowWay) + arrowOver * Vector3.Dot(target - bow, arrowOver);
                braced.z = plane;
                target = Vector3.Lerp(braced, target, veil.BowPull);
            }
            // the elbow out behind him, in line with the hand: the forearm in the arrow's line (0.25 m under the shoulder it
            // stood the forearm up and the hand by his face pointed its fingers at the sky; over the head it stood up too)
            var pole = bow + arrowWay * (Vector3.Dot(upper.position - bow, arrowWay) - 0.8f) + arrowOver * (Vector3.Dot(target - bow, arrowOver) + DrawElbowRise);
            pole.z = upper.position.z;
            LimbReach.Solve(upper, lower, hand, target, pole, Mathf.SmoothStep(0f, 1f, drawWeight));
            // The hand as an archer's: the wrist straight, the hand on along the forearm (in depth too - the forearm runs
            // mostly into the picture, to the bow's plane), the palm to his face, the fingers hooked round the string;
            // let go, the same hand, the fingers loosened, by his jaw. (The capture's wrist hung the drawing hand down
            // off the string, and after the loose turned it palm up behind his head; turned only after the loose, and
            // only in the picture's plane, the wrist broke 68 degrees with the fingers hanging off it.)
            var palm = left ? palmL : palmR;
            if (!palm.known || neck == null) return;
            Vector3 along = hand.position - lower.position;
            if (along.sqrMagnitude < 1e-6f) return;
            along.Normalize();
            // (level: the face is over the hand, and turned straight to it the palm lay face up)
            Vector3 face = neck.position - hand.position;
            face.y = 0f;
            Vector3 toFace = face - along * Vector3.Dot(face, along);
            if (toFace.sqrMagnitude < 1e-6f) return;
            var archer = Quaternion.LookRotation(along, -toFace.normalized) * Quaternion.Inverse(palm.frame);
            hand.rotation = Quaternion.Slerp(hand.rotation, archer, Mathf.SmoothStep(0f, 1f, drawWeight));
        }

        /// <summary>
        /// An archer stands side-on to his mark, the shoulders in the arrow's line: the trunk is turned about the upright
        /// so the drawing shoulder goes back and the bow shoulder forward, the arms keep the lines they had (the bow still
        /// out at the mark) and the head is turned back to it. (Square to the picture, the drawing shoulder stood 0.2 m
        /// behind the body in depth and only 0.13 m behind the hand: the arm folded, the forearm ran into the picture and
        /// the hand at the string could not be in line with it.)
        /// </summary>
        void TurnSideOn(Transform drawShoulder, float facing, float weight)
        {
            if (leanSpine == null || leanChest == null || weight <= 0f) return;
            float depth = drawShoulder.position.z - leanSpine.position.z;
            if (Mathf.Abs(depth) < 0.02f) return;
            // (about the upright a point at depth z comes to z sin(angle) along the picture: back, for the drawing one)
            float angle = -facing * Mathf.Sign(depth) * BowSideOn * weight;
            var half = Quaternion.AngleAxis(angle * 0.5f, Vector3.up);
            Quaternion armL = upperArmL != null ? upperArmL.rotation : Quaternion.identity;
            Quaternion armR = upperArmR != null ? upperArmR.rotation : Quaternion.identity;
            Quaternion head = lookNeck != null ? lookNeck.rotation : Quaternion.identity;
            leanSpine.rotation = half * leanSpine.rotation;
            leanChest.rotation = half * leanChest.rotation;
            if (upperArmL != null) upperArmL.rotation = armL;
            if (upperArmR != null) upperArmR.rotation = armR;
            if (lookNeck != null) lookNeck.rotation = head;
        }

        /// <summary>
        /// Aiming the bow up an archer bends back from the waist, the arms carried along in their T with the shoulders
        /// (HeroAttackChoreography.BowUpLean of the aim): the trunk is turned back, the arms and head with it. (The pose's
        /// own lean was lost under the capture: he stood upright, the bow hand 0.3 m over his neck, the bow lying on his
        /// head - "střelba lukem nahoru je nepřirozená".)
        /// </summary>
        void BendBackToShootUp(float facing, float weight)
        {
            if (leanSpine == null || leanChest == null || weight <= 0f || veil.AimTilt <= 0f) return;
            float bend = HeroAttackChoreography.BowUpLean * Mathf.Min(veil.AimTilt, 90f) * weight;
            var half = Quaternion.AngleAxis(facing * bend * 0.5f, Vector3.forward);
            leanSpine.rotation = half * leanSpine.rotation;
            leanChest.rotation = half * leanChest.rotation;
        }

        /// <summary>Degrees the trunk is turned side-on to the mark while the bow is drawn.</summary>
        public const float BowSideOn = 60f;

        /// <summary>How far (0 the bow's plane, 1 the neck's) the drawing hand takes the string in towards his face: an
        /// archer draws to his jaw, the string slanting back from the bow to the hand. (Held in the bow's plane, 0.4 m
        /// before the body, the forearm ran into the picture and the wrist could not be straight with the palm to the
        /// face.) The string is drawn to the palm wherever it is (VeilController.UpdateBowString).</summary>
        public const float DrawToFace = 0.7f;

        /// <summary>How far (m) over the drawing hand its elbow is aimed (behind him): the forearm level, in the arrow's line.</summary>
        public const float DrawElbowRise = 0.05f;

        /// <summary>How far (m) behind the bow hand the drawing hand holds the string, how far above it, and how long (s)
        /// it takes to set it there.</summary>
        public const float DrawBack = 0.48f, DrawRise = 0.04f, DrawSetTime = 0.2f;

        /// <summary>How far (m) past the full draw the drawing hand flies back as it lets the string go.</summary>
        public const float LooseFollowThrough = 0.16f;

        /// <summary>How far (m) the drawing hand drops as it flies back, the forearm level by the jaw (raised, the forearm
        /// stood up and the hand over it read as a hook).</summary>
        public const float LooseDrop = 0.06f;

        static void GripRopeHand(Transform upper, Transform lower, Transform hand, Vector3 onRope, Vector3 up, Vector3 forward)
        {
            if (upper == null) return;
            // the wrist sits just under the fist closed round the rope
            var target = onRope - up * HeroPoseSolver.RopeWristBelow;
            var pole = upper.position + forward * 0.8f - up * 0.3f;   // the elbows bend forward, a little down
            LimbReach.Solve(upper, lower, hand, target, pole, 1f);
        }

        /// <summary>Reaches the hand onto the lip; returns how far (m) the wrist is from its place once that is done.</summary>
        static float Reach(Transform upper, Transform lower, Transform hand, Vector3 lip, Vector2 off, int dir, float weight, float press)
        {
            if (upper == null) return 0f;
            var target = new Vector3(lip.x + dir * off.x, lip.y + off.y, upper.position.z);
            // The elbows bend back, away from the wall: down while he hangs and pulls up; pressing over the lip they are
            // up, over the hands, as in any press (kept down there, the forearm came up to the palm from under the lip).
            var pole = upper.position + new Vector3(-dir * 1f, Mathf.Lerp(-0.6f, 0.8f, press), 0f);
            LimbReach.Solve(upper, lower, hand, target, pole, weight);
            return Vector3.Distance(hand.position, target);
        }

        void LateUpdate()
        {
            if (!IsReady || player == null || player.Motor == null) return;
            using var marker = CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.Animator);
            var s = new HeroState
            {
                speed = Mathf.Abs(player.Velocity.x),
                maxSpeed = player.Motor.Settings.maxRunSpeed,
                verticalVelocity = player.Velocity.y,
                grounded = player.IsGrounded,
                dashing = player.Motor.IsDashing,
                attacking = veil != null && veil.IsAttacking && veil.AttackProgress >= 0f,
                attackForm = veil != null ? veil.ShapeForm : VeilForm.Flow,
                attackT = veil != null ? veil.AttackProgress : -1f,
                attackAim = veil != null ? veil.AttackAim : 0f,
                lowBlow = veil != null && veil.LowBlow,
                wallSliding = player.Motor.State == MotorState.WallSlide,
                hanging = player.Motor.State == MotorState.LedgeHang,
                climbing = player.Motor.State == MotorState.Climbing,
                climbProgress = player.Motor.ClimbProgress,
                swinging = player.Motor.IsSwinging,
                swingSpeed = player.Motor.SwingAngularVelocity * player.BodyFacing,   // (relative to the way the body faces on the whip)
                weaponHeld = veil != null && veil.Form != VeilForm.Flow ? veil.TransformProgress : 0f,
                somersault = player.FlipProgress,
                crouching = player.Motor.IsCrouching,
                sliding = player.Motor.IsSliding,
                slideProgress = player.Motor.SlideProgress,
                rolling = player.Motor.IsRolling,
                rollProgress = player.Motor.RollProgress,
                kneel = health != null ? health.Kneel : 0f,
            };
            if (s.hanging)
            {
                // the arms reach for where the lip really is
                var feet = player.transform.position;
                s.hangArm = HeroPoseSolver.HangArm((player.LipPoint.x - feet.x) * player.Motor.AttachSide, player.LipPoint.y - feet.y);
            }
            HeroPose p;
            using (CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.Pose)) { p = Solver.Step(Time.deltaTime, s); Apply(p); }
            // motion capture over the procedural pose (before the hands are set on the lip, so they stay on it)
            if (mocap != null)
            {
                Track(s, Time.deltaTime);
                stillTime = ctx.stillTime;
                mocap.Apply(HeroMocap.Choose(s, ctx), Time.deltaTime);
            }
            // the body goes with the blow: striking upwards the trunk goes back into it...
            LeanIntoTheBlow(s, Time.deltaTime);
            // ...and his eyes are on it: the neck and the head turn to where it goes
            LookAlongTheBlow(s, Time.deltaTime);
            // on the ground the body lies on it: the sole, a heel, a knee, a hand on the floor - not through it, not over it
            using (CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.Ground))
            {
                KeepOnGround(s, Time.deltaTime);
                // ...and the foot that carries him stays where it was set down
                PlantFeet(s, Time.deltaTime);
            }
            // and out of the walls: the capsule stops at a wall, the body bent out of it (a lean, a slide, a somersault) not
            // sliding down a wall the braced hand and foot are set on the stone (then the rest is kept out of it)
            cling = s.wallSliding || s.hanging ? Mathf.MoveTowards(cling, 1f, Time.deltaTime / ClingTime) : 0f;
            using (CrimsonVeil.Core.Perf.Begin(CrimsonVeil.Core.Perf.Id.Walls)) KeepOffWalls(s, Time.deltaTime);
            // (after the rest is kept out of the stone: the body is then brought back to it, the palms and the soles on it)
            if (s.wallSliding) BraceOnWall();
            OntoTheWallsEdge(s, Time.deltaTime);
            if (s.hanging || s.climbing) ReachLip(s);
            if (s.swinging) GripRope();
            if (!s.hanging && !s.climbing && !s.swinging) DrawTheString(Time.deltaTime);
            if (Hands != null)
            {
                // the drawing hand pinches the string from the moment it reaches it until it lets go
                bool drawing = veil != null && veil.ShapeForm == VeilForm.Bow
                               && (veil.Drawing || veil.BowPull > 0.05f);   // (open on the straight string: loosed, or a new arrow not yet drawn)
                HeroHands.Targets(s.attackForm, s.weaponHeld, drawing, out float r, out float l);
                // off the string (let go, or reaching for it) the drawing hand's fingers stay loosely curled: wide open it
                // reached for the string with the fingers splayed like a claw
                if (!drawing && veil != null && veil.ShapeForm == VeilForm.Bow)
                    l = HeroHands.LooseGrip;   // (the drawing hand is the left one, as in Targets)
                // on the whip both fists are closed round the rope
                if (s.swinging) { r = 1f; l = 1f; }
                // hanging and mantling, both hands grip the lip (then lie flat on the top as he presses over it)
                else if (s.hanging || s.climbing)
                {
                    float grip = HeroPoseSolver.LedgeGrip(s.hanging, s.climbing, s.climbProgress);
                    r = Mathf.Lerp(grip, r, HeroPoseSolver.HangFreeArm(s.hanging, s.weaponHeld));   // the weapon hand
                    l = grip;
                }
                // sliding down a wall the palms lie open on the stone (curled, the fingertips went into it); the hand that
                // wields a weapon keeps it
                else if (s.wallSliding)
                {
                    l = WallPalmGrip;
                    r = Mathf.Lerp(WallPalmGrip, r, s.weaponHeld);
                }
                Hands.Apply(r, l, Time.deltaTime);
                // ...and laid on it again as the fingers now lie (opened after the brace they lifted the hand 2-4 cm off
                // the stone, v0.215.5)
                if (s.wallSliding) PalmsToStoneAgain();
            }

            if (veilAnchor != null)
                veilAnchor.position = neck.position + veilAnchorOffset;
            // the whip hand goes its written way through a lash, whatever the body is doing (after the veil's knot is set:
            // the way is written from it)
            ArmOnTheLash(s);
        }

        /// <summary>
        /// Through a whip's lash the whip arm is set onto its written way (VeilWhipGrip) from the veil's knot at the neck:
        /// the wrist on the way, the elbow bent as it was recorded, the fist turned so the palm is where it was. The lash
        /// follows the fist, so it is the same every time - standing, running, in a leap or out of a somersault. (The arm
        /// was the sum of the captured throw - another in the air - the procedural keys eased in from whatever pose he was
        /// in, and the gait: the fist went up to 0.8 m another way and the lash with it.)
        /// </summary>
        /// <summary>How far (m) the collarbone lets the whip shoulder go towards a fist out of the arm's reach.</summary>
        public const float ShoulderGive = 0.12f;

        void ArmOnTheLash(in HeroState s)
        {
            if (veil == null || veil.Hand == null || upperArmR == null || lowerArmR == null) return;
            if (veil.Hand != handR) return;
            if (!s.attacking || s.attackForm != VeilForm.Whip || s.lowBlow || s.hanging || s.climbing || s.swinging || s.wallSliding) return;
            if (veil.Latched != null) return;
            // (the veil steps the blow on after the body is posed: the arm is set for where the blow is this frame)
            float t = s.attackT + Time.deltaTime / Mathf.Max(0.05f, VeilFormLibrary.AttackDuration(VeilForm.Whip));
            float w = VeilWhipGrip.Weight(t);
            if (w <= 0f) return;
            VeilWhipGrip.Sample(t, s.attackAim, out Vector2 wrist, out Vector2 palm, out Vector2 elbow);
            Vector3 a = veil.Anchor != null ? veil.Anchor.position : neck.position + veilAnchorOffset;
            float f = veil.Facing >= 0f ? 1f : -1f;
            var target = new Vector3(a.x + f * wrist.x, a.y + wrist.y, handR.position.z);
            // (the fist keeps the depth the pose gave it as far as the arm then still reaches its place in the picture: in
            // a leap the pose held it further into the picture, and the straight arm ended 0.1 m short of it)
            {
                Vector3 sh = upperArmR.position;
                float reachAll = Vector3.Distance(sh, lowerArmR.position) + Vector3.Distance(lowerArmR.position, handR.position);
                float flat = new Vector2(target.x - sh.x, target.y - sh.y).magnitude;
                float room = Mathf.Sqrt(Mathf.Max(0f, reachAll * reachAll * 0.98f - flat * flat));
                target.z = sh.z + Mathf.Clamp(target.z - sh.z, -room, room);
            }
            var pole = new Vector3(a.x + f * elbow.x, a.y + elbow.y, lowerArmR.position.z);
            // Out of the arm's reach (in a leap the shoulder rides higher, and the lash ends with the arm straight down
            // before him) the collarbone gives the rest: the shoulder is let down towards the fist.
            if (shoulderBoneR != null)
            {
                float reach = Vector3.Distance(upperArmR.position, lowerArmR.position) + Vector3.Distance(lowerArmR.position, handR.position);
                Vector3 to = target - upperArmR.position;
                float over = to.magnitude - reach * 0.99f;
                Vector3 bone = upperArmR.position - shoulderBoneR.position;
                if (over > 0f && bone.sqrMagnitude > 1e-6f)
                {
                    var turn = Quaternion.FromToRotation(bone, bone + to.normalized * Mathf.Min(over, ShoulderGive));
                    shoulderBoneR.rotation = Quaternion.Slerp(Quaternion.identity, turn, w) * shoulderBoneR.rotation;
                }
            }
            LimbReach.Solve(upperArmR, lowerArmR, handR, target, pole, w);
            // the fist turned about the wrist so the palm (where the whip's stock is held) lies the recorded way from it
            Vector3 now = VeilController.PalmPoint(handR) - handR.position;
            var want = new Vector3(f * (palm.x - wrist.x), palm.y - wrist.y, now.z);
            if (now.sqrMagnitude < 1e-8f || want.sqrMagnitude < 1e-8f) return;
            handR.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, want), w) * handR.rotation;
        }

        // --- ground contact -------------------------------------------------------------------------------------

        /// <summary>The bones whose skin can touch the floor: the soles, heels and toes, the shins and knees, the hands, and the
        /// shoulders (rolled over in a roll: the generated hero's pauldrons went 6 cm into the floor, v0.153).</summary>
        static readonly string[] ContactBones = { "Foot.L", "Foot.R", "Toe.L", "Toe.R", "LowerLeg.L", "LowerLeg.R", "Hand.L", "Hand.R", "UpperArm.L", "UpperArm.R" };
        /// <summary>Points of the skin per contact bone, in the bone's own space (the vertices it carries most).</summary>
        const int PointsPerBone = 96;
        /// <summary>How many of the skin's vertices are looked at to find each contact bone's points (an even spread).</summary>
        const int ContactSample = 30000;
        Transform[] contactBones;
        Vector3[][] contactPoints;
        float groundOffset;
        public const float GroundRunSpeed = 2f;
        /// <summary>How far (m) the body may be put up or down to lie on the floor.</summary>
        public const float GroundMaxLift = 0.35f, GroundMaxDrop = 0.15f;

        /// <summary>How far (m) over the floor the lowest point of the skin was this frame (after the ground contact).</summary>
        public float SkinOverFloor { get; private set; }

        void SetupContacts()
        {
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null || skin.sharedMesh == null) return;
            // the skin as it stands at rest (a baked copy: the model's own mesh is not readable in the game)
            var bakedMesh = new Mesh();
            skin.BakeMesh(bakedMesh, true);
            var local = new List<Vector3>();
            bakedMesh.GetVertices(local);
            Destroy(bakedMesh);
            var toWorld = skin.transform.localToWorldMatrix;
            // each contact bone's stretch of the body: from it to the next joint (the toes and the hands reach on a little)
            Transform F(string n) => RigJoint.FindDeep(model, n);
            contactBones = new Transform[ContactBones.Length];
            var from = new Vector3[ContactBones.Length];
            var to = new Vector3[ContactBones.Length];
            for (int c = 0; c < ContactBones.Length; c++)
            {
                var b = F(ContactBones[c]);
                contactBones[c] = b;
                if (b == null) continue;
                string side = ContactBones[c].EndsWith(".L") ? "L" : "R";
                Transform next = ContactBones[c].StartsWith("Foot") ? F("Toe." + side)
                               : ContactBones[c].StartsWith("LowerLeg") ? F("Foot." + side)
                               : ContactBones[c].StartsWith("Hand") ? F("Finger." + side + ".1.0")
                               : ContactBones[c].StartsWith("UpperArm") ? F("LowerArm." + side) : null;
                from[c] = b.position;
                to[c] = next != null ? next.position : b.position + (b.position - b.parent.position).normalized * 0.1f;
                if (ContactBones[c].StartsWith("Hand") && next != null) to[c] = next.position + (next.position - b.position) * 0.8f;
            }
            var mine = new List<Vector3>[ContactBones.Length];
            for (int c = 0; c < mine.Length; c++) mine[c] = new List<Vector3>();
            // (a sample of the skin: every vertex of the generated hero - 176 thousand - against every contact bone made
            // the frame he appears a fraction of a second long, and everything near him lurched by that much)
            int every = Mathf.Max(1, local.Count / ContactSample);
            for (int vi = 0; vi < local.Count; vi += every)
            {
                var w = toWorld.MultiplyPoint3x4(local[vi]);
                int best = -1; float bestD = 0.16f;   // (only the skin near a contact bone)
                for (int c = 0; c < ContactBones.Length; c++)
                {
                    if (contactBones[c] == null) continue;
                    var seg = to[c] - from[c];
                    float t = Mathf.Clamp01(Vector3.Dot(w - from[c], seg) / Mathf.Max(1e-6f, seg.sqrMagnitude));
                    float d = Vector3.Distance(w, from[c] + seg * t);
                    if (d < bestD) { bestD = d; best = c; }
                }
                if (best >= 0) mine[best].Add(contactBones[best].InverseTransformPoint(w));
            }
            contactPoints = new Vector3[ContactBones.Length][];
            for (int c = 0; c < ContactBones.Length; c++)
            {
                // an even spread of them (enough to find the lowest within a centimetre or so)
                int step = Mathf.Max(1, mine[c].Count / PointsPerBone);
                var pick = new List<Vector3>();
                for (int i = 0; i < mine[c].Count; i += step) pick.Add(mine[c][i]);
                contactPoints[c] = pick.ToArray();
            }
        }

        /// <summary>The lowest point of the skin that can touch the floor (world y), or NaN.</summary>
        public float SkinLowest()
        {
            if (contactBones == null) return float.NaN;
            float y = float.PositiveInfinity;
            for (int c = 0; c < contactBones.Length; c++)
            {
                var b = contactBones[c];
                if (b == null) continue;
                var m = b.localToWorldMatrix;
                foreach (var p in contactPoints[c]) y = Mathf.Min(y, m.MultiplyPoint3x4(p).y);
            }
            return float.IsInfinity(y) ? float.NaN : y;
        }

        /// <summary>
        /// On the ground the body lies on it: the drawn body is put up or down so its lowest point is on the floor. The
        /// pose is a blend - the procedural one and the captured one each on the floor, the two together can put a heel
        /// through it (a slide sank 4-17 cm) or lift it (crawling, standing 4 cm over it). Running only lifts: the run
        /// has its flight.
        /// </summary>
        void KeepOnGround(in HeroState s, float dt)
        {
            float low = SkinLowest();
            bool contact = s.grounded && !s.hanging && !s.climbing && !s.swinging && !float.IsNaN(low);
            float want = 0f;
            onFloor = false;
            if (contact)
            {
                var origin = player.transform.position + Vector3.up * 0.5f;
                if (Physics.Raycast(origin, Vector3.down, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    onFloor = true;
                    floorY = hit.point.y;
                    float gap = hit.point.y - low;   // (the pose is set afresh each frame: no offset in it yet)
                    bool running = s.speed > GroundRunSpeed && !s.crouching && !s.sliding && !s.rolling;
                    want = Mathf.Clamp(gap, running ? 0f : -GroundMaxDrop, GroundMaxLift);
                }
            }
            // up at once (nothing sinks into the floor, not for a frame), down smoothly (nothing drops)
            groundOffset = want > groundOffset ? want : Mathf.Lerp(groundOffset, want, 1f - Mathf.Exp(-30f * dt));
            Vector3 up = model.parent != null ? model.parent.up : Vector3.up;
            hips.position += up * groundOffset;
            if (contact && Physics.Raycast(player.transform.position + Vector3.up * 0.5f, Vector3.down, out var h2, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                SkinOverFloor = SkinLowest() - h2.point.y;
            else SkinOverFloor = float.NaN;
        }

        // --- eyes on the blow -------------------------------------------------------------------------------------

        Transform lookHead, lookNeck, lookChest;
        Vector3 faceAhead, chestAhead;
        bool hasFace;
        float lookWeight;
        float lookAim;

        /// <summary>He looks where he strikes (off: the head as the pose has it - to compare).</summary>
        public bool EyesOnTheBlow { get; set; } = true;

        /// <summary>Degrees his face looks above the level (below: negative), as the head was posed this frame.</summary>
        public float LookPitch { get; private set; }

        /// <summary>The furthest (degrees) the face is turned up off the way the chest faces to look along a blow, and
        /// down off it: as far as a neck goes.</summary>
        public const float LookUpMost = 44f, LookDownMost = 35f;
        /// <summary>The share of the turn the neck takes (the head takes the rest).</summary>
        public const float LookNeckShare = 0.4f;
        /// <summary>How fast (1/s) he turns to look along a blow, and looks ahead again after it.</summary>
        public const float LookIn = 14f, LookOut = 7f;

        /// <summary>How much (0..1) he looks along the blow at attack progress <paramref name="t"/>: from the wind-up, all
        /// through the strike, ahead again as it ends.</summary>
        public static float LookThrough(float t)
            => t < 0f ? 0f : Mathf.SmoothStep(0f, 1f, t / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.78f) / 0.22f));

        /// <summary>How much (0..1) a blow aimed <paramref name="aim"/> degrees off the level turns his head: a level
        /// blow leaves it to the pose (he is looking that way already), a steep one turns it all the way.</summary>
        public static float LookSteep(float aim) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 30f, Mathf.Abs(aim)));

        /// <summary>
        /// The turn (degrees, + = back) that brings a face looking <paramref name="pitch"/> degrees above the level to
        /// look along a blow aimed <paramref name="aim"/> degrees above it, the chest facing <paramref name="chest"/>
        /// degrees above the level - as far as a neck goes off the chest (<see cref="LookUpMost"/>,
        /// <see cref="LookDownMost"/>): striking straight up he looks most of the way up.
        /// </summary>
        public static float LookTurn(float pitch, float aim, float chest)
            => chest + Mathf.Clamp(Mathf.DeltaAngle(chest, aim), -LookDownMost, LookUpMost) - pitch;

        /// <summary>
        /// He looks where he strikes: striking up the head goes back, striking under his feet it goes down, the bow
        /// drawn at the sky he looks along the arrow. (In the poses the head only nodded towards a blow: thrusting a
        /// spear straight up he looked 17 to 31 degrees DOWN.) The neck and the head turn, about the axis across his
        /// body, so it reads in the side view; the trunk has its own part (<see cref="LeanIntoTheBlow"/>). The turn
        /// comes in with the wind-up and goes as the blow ends.
        /// </summary>
        void LookAlongTheBlow(in HeroState s, float dt)
        {
            if (!hasFace) return;
            bool drawing = veil != null && veil.ShapeForm == VeilForm.Bow && veil.Drawing;
            float through = !EyesOnTheBlow ? 0f : drawing ? 1f : s.attacking ? LookThrough(s.attackT) : 0f;
            float aim = drawing || s.attacking ? s.attackAim : lookAim;
            float want = through * LookSteep(aim);
            if (want > 0f) lookAim = aim;
            lookWeight = Mathf.Lerp(lookWeight, want, 1f - Mathf.Exp(-(want > lookWeight ? LookIn : LookOut) * dt));
            if (lookWeight < 1e-3f) lookWeight = 0f;
            // (his facing is the way the body is turned in the picture)
            float facing = player.BodyFacing >= 0 ? 1f : -1f;
            Vector3 look = lookHead.rotation * faceAhead;
            float pitch = Mathf.Atan2(look.y, look.x * facing) * Mathf.Rad2Deg;
            if (lookWeight > 0f && look.x * facing > 0.05f)
            {
                Vector3 front = lookChest != null ? lookChest.rotation * chestAhead : new Vector3(facing, 0f, 0f);
                float chest = Mathf.Atan2(front.y, Mathf.Max(0.05f, front.x * facing)) * Mathf.Rad2Deg;
                float turn = LookTurn(pitch, lookAim, chest) * lookWeight;
                // (about the axis across the body: seen from the side, anticlockwise is back for one facing right)
                Vector3 axis = Vector3.forward * facing;
                float neckShare = lookNeck != null ? LookNeckShare : 0f;
                if (lookNeck != null) lookNeck.rotation = Quaternion.AngleAxis(turn * neckShare, axis) * lookNeck.rotation;
                lookHead.rotation = Quaternion.AngleAxis(turn * (1f - neckShare), axis) * lookHead.rotation;
                look = lookHead.rotation * faceAhead;
                pitch = Mathf.Atan2(look.y, look.x * facing) * Mathf.Rad2Deg;
            }
            LookPitch = pitch;
        }

        // --- the body in the blow ---------------------------------------------------------------------------------

        Transform leanSpine, leanChest;
        float leanGain = 1f;
        float leanWeight;
        float leanAim;

        /// <summary>Degrees his trunk (the line from the hips to the neck) leans forward off the upright (back: negative),
        /// as it was posed this frame.</summary>
        public float TrunkLean { get; private set; }

        /// <summary>Degrees the trunk leans back off the upright striking straight up, and the most its lean is changed
        /// to get there (running he leans forward: he straightens some for the blow, he is not thrown back).</summary>
        public const float LeanBackMost = 12f, LeanTurnMost = 18f;

        /// <summary>How much (0..1) the trunk goes back into a blow upwards at attack progress <paramref name="t"/>: not
        /// in the wind-up (there he coils down for it), back as the blow rises, upright again as it ends.</summary>
        public static float LeanThrough(float t)
            => t < 0f ? 0f : Mathf.SmoothStep(0f, 1f, (t - 0.2f) / 0.25f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.78f) / 0.22f));

        /// <summary>Where (degrees forward off the upright; back: negative) the trunk leans for a blow aimed
        /// <paramref name="aim"/> degrees above the level: back for one going up, the more the steeper; the rest is the
        /// blow's own pose (0).</summary>
        public static float LeanFor(float aim) => -LeanBackMost * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 80f, aim));

        /// <summary>The change of lean (degrees, back: negative) that takes a trunk leaning <paramref name="lean"/>
        /// degrees forward into a blow aimed <paramref name="aim"/> degrees above the level: only ever back, none for
        /// one leaning back that far already, and no more than half as much again as the blow asks of one standing
        /// upright (<see cref="LeanTurnMost"/> for a blow straight up).</summary>
        public static float LeanTurn(float lean, float aim)
        {
            float to = LeanFor(aim);
            return Mathf.Clamp(to - lean, to * (LeanTurnMost / LeanBackMost), 0f);
        }

        /// <summary>
        /// The body goes with the blow: cutting, thrusting, lashing upwards the trunk rises and goes back into it. (The
        /// keys had it lean back; over the legs' own motion it stood upright or a little forward: 1 to 8 degrees forward
        /// thrusting the spear straight up.) Half the turn is taken at the waist and half at the chest, about the axis
        /// across his body; the arms keep the lines the blow gave them, so the weapon goes where it went. Not the bow (an
        /// archer stays upright) nor the shield (he braces under it), and a blow downwards bends him over by itself.
        /// </summary>
        void LeanIntoTheBlow(in HeroState s, float dt)
        {
            if (leanSpine == null || leanChest == null || lookNeck == null) return;
            bool blow = EyesOnTheBlow && s.attacking && !s.lowBlow && s.attackForm != VeilForm.Bow && s.attackForm != VeilForm.Shield
                        && !s.hanging && !s.climbing && !s.swinging && !s.wallSliding && !s.rolling && !s.sliding;
            float want = blow && LeanFor(s.attackAim) < 0f ? LeanThrough(s.attackT) : 0f;
            if (want > 0f) leanAim = s.attackAim;
            leanWeight = Mathf.Lerp(leanWeight, want, 1f - Mathf.Exp(-(want > leanWeight ? LookIn : LookOut) * dt));
            if (leanWeight < 1e-3f) leanWeight = 0f;
            float facing = player.BodyFacing >= 0 ? 1f : -1f;
            Vector3 line = lookNeck.position - hips.position;
            float lean = Mathf.Atan2(line.x * facing, line.y) * Mathf.Rad2Deg;
            // (only on his feet or in a jump: not head down in a somersault)
            if (leanWeight > 0f && line.y > 0.5f * line.magnitude)
            {
                float turn = LeanTurn(lean, leanAim) * leanWeight * leanGain;
                // (about the axis across the body: seen from the side, anticlockwise is back for one facing right)
                var half = Quaternion.AngleAxis(-turn * 0.5f, Vector3.forward * facing);
                Quaternion armL = upperArmL != null ? upperArmL.rotation : Quaternion.identity;
                Quaternion armR = upperArmR != null ? upperArmR.rotation : Quaternion.identity;
                leanSpine.rotation = half * leanSpine.rotation;
                leanChest.rotation = half * leanChest.rotation;
                if (upperArmL != null) upperArmL.rotation = armL;
                if (upperArmR != null) upperArmR.rotation = armR;
                line = lookNeck.position - hips.position;
                lean = Mathf.Atan2(line.x * facing, line.y) * Mathf.Rad2Deg;
            }
            TrunkLean = lean;
        }

        // --- firm footfalls ---------------------------------------------------------------------------------------

        sealed class Footfall
        {
            public Transform upper, lower, foot, ball;
            public int footPoints, toePoints;   // (their skin: indices into contactBones)
            public bool down;
            public float heldX;     // where the ball of the foot was set down (world x)
            public float lag;       // lifted: how far (world x) it still is behind where the pose has it - it catches up
            public float lastRel;   // where the pose had it last frame, from the body (x)
            public float slipped;   // metres it has slipped since it was set down (the leg stretched out)
            public bool early;      // lifted because the leg could hold it no longer (until it has caught up with the pose)
            public bool aloft;      // its sole is off the floor (for the footstep's sound)
            public float stance = 0.08f; // how high its ankle is when it stands on the floor (learnt as he walks)
            public float lastAnkle;  // how high its ankle was last frame
            public float aloftFor;  // seconds it has been lifted
            public float sinceStep; // seconds since its last step was heard
        }

        readonly Footfall[] footfalls = new Footfall[2];
        float floorY;
        bool onFloor;

        /// <summary>A foot counts as set down with its sole within this (m) of the floor, as lifted again over this.
        /// (Generous: the captured left foot steps a few centimetres higher than the right, and at 3 cm it was hardly
        /// ever planted. A foot low over the floor in its swing is not taken for a footfall: it is going forward.)</summary>
        public const float FootDownAt = 0.07f, FootUpAt = 0.11f;
        /// <summary>Seconds in which a lifted foot catches up with where the pose has it.</summary>
        public const float FootCatchUp = 0.06f;
        /// <summary>The share of the leg's length a planted foot may stretch it to: past it the foot slips after him.</summary>
        public const float LegStretch = 0.99f;
        /// <summary>The feet are planted from this speed (m/s); a foot is carrying him while it goes back under him at
        /// this share of his speed at least.</summary>
        public const float FootfallFrom = 0.4f, FootfallBack = 0.25f;
        /// <summary>A planted foot that has slipped this far (m) - the leg at full stretch - is lifted; lifted so, it is
        /// flicked up to this height (m) over where the pose has it while it catches up.</summary>
        public const float FootSlip = 0.03f, FootFlick = 0.05f;

        /// <summary>Firm footfalls on (off: the feet as the pose has them - to compare).</summary>
        public bool FirmFootfalls { get; set; } = true;

        /// <summary>Whether the foot (0 left, 1 right) is planted on the floor right now.</summary>
        public bool FootDown(int side) => footfalls[side] != null && footfalls[side].down;
        /// <summary>How far (m) the planted foot has slipped since it was set down (the leg at full stretch).</summary>
        public float FootSlipped(int side) => footfalls[side] != null ? footfalls[side].slipped : 0f;

        void SetupFootfalls()
        {
            for (int k = 0; k < 2; k++)
            {
                string side = k == 0 ? "L" : "R";
                var f = new Footfall
                {
                    upper = RigJoint.FindDeep(model, "UpperLeg." + side), lower = RigJoint.FindDeep(model, "LowerLeg." + side),
                    foot = RigJoint.FindDeep(model, "Foot." + side), ball = RigJoint.FindDeep(model, "Toe." + side),
                    footPoints = System.Array.IndexOf(ContactBones, "Foot." + side), toePoints = System.Array.IndexOf(ContactBones, "Toe." + side),
                };
                if (f.ball == null) f.ball = f.foot;
                footfalls[k] = f.upper != null && f.lower != null && f.foot != null && contactBones != null ? f : null;
            }
        }

        /// <summary>The lowest point (world y) of the skin one contact bone carries.</summary>
        float LowestOf(int c)
        {
            var b = contactBones[c];
            if (b == null) return float.PositiveInfinity;
            var m = b.localToWorldMatrix;
            float y = float.PositiveInfinity;
            foreach (var p in contactPoints[c]) y = Mathf.Min(y, m.MultiplyPoint3x4(p).y);
            return y;
        }

        /// <summary>
        /// Whether a foot carries him: its sole <paramref name="sole"/> m over the floor, going back under him at
        /// <paramref name="backward"/> m/s in the pose, he moving at <paramref name="speed"/> m/s. Set down
        /// (<paramref name="down"/>) it stays so until it is lifted clear or swings forward again.
        /// </summary>
        public static bool Carries(bool down, float sole, float backward, float speed)
        {
            if (down) return sole <= FootUpAt && backward >= 0f;
            return sole < FootDownAt && backward > FootfallBack * speed;
        }

        /// <summary>
        /// Where (x) a foot planted at <paramref name="held"/> can stay, the hip at <paramref name="hipX"/> and
        /// <paramref name="drop"/> m off it in the other directions, the leg <paramref name="leg"/> m long: where it
        /// was set down while the leg reaches it, else as near as the leg stretches (it slips after him).
        /// </summary>
        public static float PlantedAt(float held, float hipX, float drop, float leg)
        {
            float reach = leg * LegStretch;
            float span = Mathf.Sqrt(Mathf.Max(0f, reach * reach - drop * drop));
            return Mathf.Clamp(held, hipX - span, hipX + span);
        }

        /// <summary>
        /// Firm footfalls: the foot that carries him stays where it was set down, and the leg is turned to reach it.
        /// The captured gait is played at its own tempo whatever his speed (legs pattering at a run looked wrong), so
        /// its steps are shorter than the ground he covers: the standing foot slid back under him by a quarter of the
        /// way - 0.25 m a step at a walk, 0.5 m at a jog. Planted, the step is as long as it needs to be, as far as
        /// the leg reaches; lifted, the foot catches up with the pose in a moment.
        /// </summary>
        /// <summary>
        /// A foot (0 or 1) meets the floor, at this speed (m/s): a footstep. When the ankle comes down to within
        /// <see cref="FootTouch"/> of where it stands - not when the foot starts to carry him (from 7 cm up: the step was
        /// heard 0.08-0.11 s before the foot was seen to land), nor by the skin of the sole (it trembles about the floor:
        /// steps missed and doubled).
        /// </summary>
        public event System.Action<int, float> FootSetDown;
        /// <summary>The ankle this close (m) to its standing height touches down; this far above it, it has been lifted.</summary>
        public const float FootTouch = 0.008f, FootLifted = 0.06f;
        /// <summary>
        /// A foot must have been lifted this long (s) for its touch to be a step, and a step of the same foot is never
        /// heard again sooner than <see cref="StepEvery"/>: the planted sole trembles about the floor, and each tremble
        /// was a step (four in a stride).
        /// </summary>
        public const float AloftAtLeast = 0.1f, StepEvery = 0.25f;

        void PlantFeet(in HeroState s, float dt)
        {
            if (footfalls[0] == null || footfalls[1] == null) return;
            bool walking = FirmFootfalls && onFloor && s.grounded && s.speed > FootfallFrom && !s.dashing && !s.crouching && !s.sliding && !s.rolling
                           && !s.hanging && !s.climbing && !s.swinging && !s.wallSliding;
            float bodyX = player.transform.position.x;
            float going = Mathf.Sign(player.Velocity.x);
            for (int k = 0; k < 2; k++)
            {
                var f = footfalls[k];
                // (the ball of the foot is what stays put: the heel comes down onto it and rolls up off it, as the pose has it)
                Vector3 at = f.foot.position;
                float ballX = f.ball.position.x;
                float rel = ballX - bodyX;
                float backward = dt > 0f ? -(rel - f.lastRel) / dt * going : 0f;   // (> 0: the foot goes back under him)
                f.lastRel = rel;
                float sole = Mathf.Min(LowestOf(f.footPoints), LowestOf(f.toePoints)) - floorY;
                bool carries = walking && Carries(f.down, sole, backward, s.speed);
                f.sinceStep += dt;
                if (f.aloft) f.aloftFor += dt;
                float ankleUp = Mathf.Min(f.foot.position.y, f.ball.position.y) - floorY;
                // (where it stands, learnt: the lowest it comes, creeping up slowly - a slope, a step)
                f.stance = ankleUp < f.stance ? ankleUp : f.stance + 0.003f * dt;
                float lift = ankleUp - f.stance;
                // (down to where it stands, or as low as it comes this time: it has stopped going down)
                if (f.aloft && (lift <= FootTouch || (lift < 0.03f && ankleUp > f.lastAnkle)))
                {
                    f.aloft = false;
                    if (walking && f.aloftFor >= AloftAtLeast && f.sinceStep >= StepEvery)
                    {
                        f.sinceStep = 0f;
                        FootSetDown?.Invoke(k, s.speed);
                    }
                }
                else if (!f.aloft && lift > FootLifted) { f.aloft = true; f.aloftFor = 0f; }
                f.lastAnkle = ankleUp;
                if (carries && !f.down && !f.early)
                {
                    f.down = true;
                    f.heldX = ballX + f.lag;
                    f.slipped = 0f;
                }
                else if (!carries && f.down)
                {
                    f.down = false;
                    f.lag = f.heldX - ballX;
                }
                Vector3 target = at;
                if (f.down)
                {
                    Vector3 hip = f.upper.position;
                    float leg = Vector3.Distance(hip, f.lower.position) + Vector3.Distance(f.lower.position, at);
                    float drop = Mathf.Sqrt((at.y - hip.y) * (at.y - hip.y) + (at.z - hip.z) * (at.z - hip.z));
                    float ankle = at.x + (f.heldX - ballX);   // (the ankle, with the ball where it was set down)
                    float x = PlantedAt(ankle, hip.x, drop, leg);
                    f.slipped += Mathf.Abs(x - ankle);
                    f.heldX += x - ankle;
                    target.x = x;
                    // The leg at full stretch and the foot still down in the pose: it has carried him as far as it can.
                    // It leaves the ground now, a little early, rather than be dragged after him.
                    if (f.slipped > FootSlip)
                    {
                        f.down = false;
                        f.lag = f.heldX - ballX;
                        f.early = true;
                    }
                }
                if (!f.down)
                {
                    f.lag = Mathf.Abs(f.lag) < 1e-4f ? 0f : Mathf.Lerp(f.lag, 0f, 1f - Mathf.Exp(-dt / FootCatchUp));
                    target.x = at.x + f.lag;
                    // (lifted early it is flicked up off the floor as it catches up, not slid along it)
                    if (f.early) target.y += FootFlick * Mathf.Clamp01(Mathf.Abs(f.lag) / 0.25f);
                    if (Mathf.Abs(f.lag) < 0.01f) f.early = false;
                }
                if (Mathf.Abs(target.x - at.x) < 1e-4f && Mathf.Abs(target.y - at.y) < 1e-4f) continue;
                // (the knee keeps bending the way it bends in the pose; the foot keeps its own turn - heel, sole, toe)
                Quaternion kept = f.foot.rotation;
                Vector3 knee = f.lower.position;
                Vector3 bend = knee - 0.5f * (f.upper.position + at);
                Vector3 pole = knee + (bend.sqrMagnitude > 1e-6f ? bend.normalized : new Vector3(going, 0f, 0f)) * 0.6f;
                LimbReach.Solve(f.upper, f.lower, f.foot, target, pole, 1f);
                f.foot.rotation = kept;
            }
        }

        // --- walls -----------------------------------------------------------------------------------------------

        /// <summary>Points of the whole skin (hair and all), each in the space of the bone nearest it at rest.</summary>
        Transform[] bodyBones;
        Vector3[][] bodyPoints;
        /// <summary>Per body bone: a limb or a finger (not what keeps the body off a wall it is set to).</summary>
        bool[] bodyFingers;
        /// <summary>The limbs: set to a wall, the body is kept off it by the rest of it - the trunk, the head with its face and
        /// hair, the cloth - while the palms and the soles are reached onto the stone after, by their skin (and the fingers
        /// lie open on it). (Kept off by the trunk and the head bone alone, the face - its own bones - went 0.15 m into it.)</summary>
        static readonly string[] LimbBones = { "UpperArm.L", "UpperArm.R", "LowerArm.L", "LowerArm.R", "Hand.L", "Hand.R",
            "UpperLeg.L", "UpperLeg.R", "LowerLeg.L", "LowerLeg.R", "Foot.L", "Foot.R", "Toe.L", "Toe.R" };
        const int BodyPointCount = 4000;
        /// <summary>The body is looked at in bands of this height (m): per band only its furthest point each way is cast.</summary>
        const float WallBand = 0.05f;
        const int WallBands = 64;
        readonly float[] bandRight = new float[WallBands], bandLeft = new float[WallBands];
        float wallOffset;
        readonly RaycastHit[] wallHits = new RaycastHit[6];
        /// <summary>How far (m) the drawn body may be pushed back out of a wall.</summary>
        public const float WallMaxPush = 0.6f;
        /// <summary>The body's half width the controller's capsule already keeps out of a wall (m).</summary>
        public const float WallCapsule = 0.2f;
        /// <summary>How far (m) clear of a wall the body is put once it touches one.</summary>
        public const float WallClearance = 0.015f;

        /// <summary>How far (m) the drawn body went into a wall this frame, after it was pushed out (0 = clear of it).</summary>
        public float SkinInWall
        {
            get
            {
                // (measured only when asked: nothing in the game reads it, and measured after every fit the skin's
                // thousands of points and the rays across them were half the walls' cost each frame, v0.205.12)
                if (skinStale)
                {
                    skinStale = false;
                    SkinIntoWalls(out float right, out float left);
                    skinInWall = Mathf.Max(right, left);
                }
                return skinInWall;
            }
        }
        float skinInWall;
        bool skinStale;

        void SetupBodyPoints()
        {
            var bones = new List<Transform>();
            var pts = new List<List<Vector3>>();
            var all = new List<Vector3>();
            var mesh = new Mesh();
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skin.sharedMesh == null || skin.bones == null || skin.bones.Length == 0) continue;
                skin.BakeMesh(mesh, true);
                var local = new List<Vector3>();
                mesh.GetVertices(local);
                var toWorld = skin.transform.localToWorldMatrix;
                foreach (var v in local) all.Add(toWorld.MultiplyPoint3x4(v));
                foreach (var b in skin.bones) if (b != null && !bones.Contains(b)) { bones.Add(b); pts.Add(new List<Vector3>()); }
            }
            Destroy(mesh);
            if (bones.Count == 0 || all.Count == 0) return;
            int step = Mathf.Max(1, all.Count / BodyPointCount);
            for (int i = 0; i < all.Count; i += step)
            {
                var w = all[i];
                int best = 0; float bestD = float.MaxValue;
                for (int b = 0; b < bones.Count; b++)
                {
                    float d = (bones[b].position - w).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = b; }
                }
                pts[best].Add(bones[best].InverseTransformPoint(w));
            }
            var keepB = new List<Transform>(); var keepP = new List<Vector3[]>();
            for (int b = 0; b < bones.Count; b++) if (pts[b].Count > 0) { keepB.Add(bones[b]); keepP.Add(pts[b].ToArray()); }
            bodyBones = keepB.ToArray();
            bodyPoints = keepP.ToArray();
            bodyFingers = new bool[bodyBones.Length];
            for (int b = 0; b < bodyBones.Length; b++) { string n = bodyBones[b].name; bodyFingers[b] = n.StartsWith("Finger") || n.StartsWith("Thumb") || System.Array.IndexOf(LimbBones, n) >= 0; }
            bodyCloth = new bool[bodyBones.Length];
            for (int b = 0; b < bodyBones.Length; b++) bodyCloth[b] = IsClothBone(bodyBones[b].name);
        }

        /// <summary>
        /// How far (m) the drawn body goes into a wall on its right and on its left: from the body's middle (the capsule's
        /// axis) along each point of the skin sticking out of the capsule, the first wall in the way. Floors, roofs and
        /// creatures are no walls.
        /// </summary>
        public void SkinIntoWalls(out float right, out float left)
        {
            right = 0f; left = 0f;
            if (bodyBones == null) return;
            var centre = player.transform.position;
            float bottom = centre.y - 0.6f;   // (bands from below the feet - a somersault, a roll - up over the head)
            for (int i = 0; i < WallBands; i++) { bandRight[i] = WallCapsule; bandLeft[i] = WallCapsule; }
            for (int b = 0; b < bodyBones.Length; b++)
            {
                var m = bodyBones[b].localToWorldMatrix;
                foreach (var lp in bodyPoints[b])
                {
                    var w = m.MultiplyPoint3x4(lp);
                    int band = Mathf.Clamp((int)((w.y - bottom) / WallBand), 0, WallBands - 1);
                    float dx = w.x - centre.x;
                    if (dx > bandRight[band]) bandRight[band] = dx;
                    else if (-dx > bandLeft[band]) bandLeft[band] = -dx;
                }
            }
            for (int i = 0; i < WallBands; i++)
            {
                float y = bottom + (i + 0.5f) * WallBand;
                if (bandRight[i] > WallCapsule) right = Mathf.Max(right, Into(centre, y, 1, bandRight[i]));
                if (bandLeft[i] > WallCapsule) left = Mathf.Max(left, Into(centre, y, -1, bandLeft[i]));
            }
        }

        /// <summary>How far a point <paramref name="reach"/> out from the body's middle at height y goes into a wall that way.</summary>
        float Into(Vector3 centre, float y, int side, float reach)
        {
            var from = new Vector3(centre.x, y, centre.z);
            int n = Physics.RaycastNonAlloc(from, new Vector3(side, 0f, 0f), wallHits, reach, ~0, QueryTriggerInteraction.Ignore);
            float nearest = reach;
            for (int i = 0; i < n; i++)
            {
                var h = wallHits[i];
                if (Mathf.Abs(h.normal.x) < 0.5f) continue;   // a floor's or a roof's face, grazed
                if (h.collider.transform.IsChildOf(player.transform)) continue;
                if (IsCreature(h.collider)) continue;   // creatures are no walls
                if (h.distance < nearest) nearest = h.distance;
            }
            return reach - nearest;
        }

        /// <summary>
        /// The capsule stops at a wall; the body bent out of it does not: leaning into a run or a dash, crawling, sliding,
        /// in the somersault, landing hard, the head, the hands, the knees went up to 0.44 m into the stone. The drawn
        /// body is put back out of it - at once (not into a wall, not for a frame), and back again smoothly. Hanging on a
        /// lip (the knees went 0.24 m into its face) the body is put back too and the hands then reach onto the lip; on
        /// the rope the swing keeps the body clear itself (<see cref="PlayerController.SwingBodyBlocked"/>).
        /// </summary>
        void KeepOffWalls(in HeroState s, float dt)
        {
            float want = 0f;
            // (not on a wall or a lip he holds: there the pose is aligned to it - BraceOnWall, ReachLip; on the rope the
            // swing keeps the body clear)
            // (coming over a lip he is on his way onto that wall's top: there the lip's own rules keep the legs out of the
            // stone - off its face below it, on its top above it)
            bool free = !s.swinging && !s.wallSliding && !s.hanging && bodyBones != null && !(s.climbing && s.climbProgress > HeroPoseSolver.ClimbPressEnd);
            wallFree = free;
            if (free)
            {
                SkinIntoWalls(out float right, out float left);
                // (a little clear of the stone: the hair and the cloth swing on after this)
                if (right > 0f) right += WallClearance;
                if (left > 0f) left += WallClearance;
                want = Mathf.Clamp(left - right, -WallMaxPush, WallMaxPush);
            }
            bool further = Mathf.Abs(want) > Mathf.Abs(wallOffset) || want * wallOffset < 0f;
            wallOffset = further ? want : Mathf.Lerp(wallOffset, want, 1f - Mathf.Exp(-20f * dt));
            hips.position += Vector3.right * wallOffset;
            if (free) skinStale = true;
            else { skinInWall = 0f; skinStale = false; }
        }

        bool wallFree;
        Transform legUpperL, legLowerL, legFootL;
        /// <summary>How far (m, + right) the body is put out of a wall this frame.</summary>
        public float WallOffset => wallOffset;

        /// <summary>How far (m) the wrists of the braced hands are from the wall's face in a wall slide.</summary>
        public const float BraceHand = 0.05f;

        readonly System.Collections.Generic.Dictionary<Collider, bool> creatureColliders = new System.Collections.Generic.Dictionary<Collider, bool>();

        /// <summary>A creature's collider (creatures are no walls): looked up once per collider, then remembered.</summary>
        bool IsCreature(Collider c)
        {
            if (!creatureColliders.TryGetValue(c, out bool creature))
            {
                creature = c.GetComponentInParent<IHostile>() != null;
                if (creatureColliders.Count > 256) creatureColliders.Clear();   // (a level's worth: forget the old ones)
                creatureColliders[c] = creature;
            }
            return creature;
        }

        static void BraceHandOnWall(Transform upper, Transform lower, Transform hand, in Palm palm, float face, int side, Vector3 away, float y, float weight)
        {
            if (upper == null || weight <= 0f) return;
            // (the hand in front of its shoulder: the pose had them spread wide, over the head)
            var target = new Vector3(face - side * BraceHand, y, Mathf.Lerp(hand.position.z, upper.position.z, 0.5f));
            Vector3 to = Vector3.Lerp(hand.position, target, weight);
            // (never into the stone on the way: the body comes to the wall at once, the hands the pose reached out with
            // went 0.13 m into it)
            if ((to.x - target.x) * side > 0f) to.x = target.x;
            LimbReach.Solve(upper, lower, hand, to, upper.position + away * 0.5f + Vector3.down * 0.4f, 1f);
            // the palm flat on the stone, the fingers up it, the back of the hand away from it (reaching straight at it
            // they went 0.17 m into it; turned only by the fingers the palm stood edge-on to the stone)
            if (palm.known)
            {
                Quaternion want = Quaternion.LookRotation(Vector3.up, away) * Quaternion.Inverse(palm.frame);
                hand.rotation = Quaternion.Slerp(hand.rotation, want, Mathf.Clamp01(weight * 3f));   // (flat on it at once: turning slowly, the fingers went into it)
            }
        }

        /// <summary>
        /// Sliding down a wall the pose is set in the wall's own frame, as an animation made for that wall would have
        /// it: the hips <see cref="SlideHipsOff"/> off its face, the far palm over the shoulder and the near one at the
        /// chest, the far leg drawn up and the near one lower, palms and soles on the stone. Then the body is aligned to
        /// the wall by its foremost point (a lean of the head, a knee): touching it, never in it. All at once - the
        /// capsule is at the wall already; the limbs follow within <see cref="ClingTime"/>. (Until v0.157 the capsule
        /// placed him and four corrections fought over the body: for the first five frames of a touch he hung 0.3-0.4 m
        /// in front of the wall - most of a quick touch between wall jumps - and a knee of the pose pushed him off it.
        /// The captured "Jump From Wall" alone, aligned by its contacts, kept the hips 0.65 m off the wall, the arms
        /// pushing it away.)
        /// </summary>
        void BraceOnWall()
        {
            int side = player.Motor.AttachSide;
            if (side == 0) return;
            float face = WallFace(player.transform.position + Vector3.up * 1.2f, side, 1.2f);
            if (float.IsNaN(face)) return;
            hips.position += new Vector3((face - side * SlideHipsOff) - hips.position.x, 0f, 0f);
            // the trunk up along the wall, leaning off it only a little (Meshy's slide leans back from the hands: the
            // chest and head were 0.5 m off the stone, the hips 0.3 m - he seemed to slide down in front of the wall)
            // (the whole body about the hips: the slide's pelvis is tipped back 30 degrees, the knees forward into the
            // wall - only the back straightened, the knees kept the hips off the stone)
            foreach (var bone in trunkBones)
            {
                if (bone == null) continue;
                Vector3 v = neck.position - bone.position;
                float off = -side * v.x;   // how far the neck is out from the wall past the spine
                float excess = off - SlideTrunkLean;
                if (excess > 0f && v.y > 0.1f)
                {
                    var want = new Vector3(v.x + side * excess * cling, v.y, v.z);
                    bone.rotation = Quaternion.FromToRotation(v, want.normalized * v.magnitude) * bone.rotation;
                }
            }
            // ...but the trunk and the head not into the stone (a lean into a dash put the head 0.14 m into it)
            float ahead = ForemostSkin(side);
            float into = ahead - (face * side - WallClearance);
            SlideTrunkGap = float.IsInfinity(ahead) ? float.NaN : Mathf.Max(0f, -into);
            // (only out of it: the body need not touch the stone - the palms and the soles do, the user: "hlava prece nemusi
            // drzet zed, tam slo o chodidla a dlane"; pulled onto it in v0.215.4 the arms had no room to reach)
            if (into > 0f) hips.position -= new Vector3(side * into, 0f, 0f);
            var away = new Vector3(-side, 0f, 0f);
            // (the bones are found at setup: a little array of the two arms, the hand's name and a search for its finger
            // each frame were garbage)
            bool leftFar = handL != null && handR != null && handL.position.z > handR.position.z;
            float shoulder = upperArmL != null ? upperArmL.position.y : hips.position.y + 0.45f;
            BraceHandOnWall(upperArmL, lowerArmL, handL, palmL, face, side, away, shoulder + (leftFar ? SlideHandHigh : SlideHandLow), cling);
            BraceHandOnWall(upperArmR, lowerArmR, handR, palmR, face, side, away, shoulder + (leftFar ? SlideHandLow : SlideHandHigh), cling);
            PalmToStone(upperArmL, lowerArmL, handL, handSkinL, face, side, away);
            PalmToStone(upperArmR, lowerArmR, handR, handSkinR, face, side, away);
            DebugBraced = new Vector2((face - handL.position.x) * side, (face - handR.position.x) * side);
            DebugPalm.z = face * side - HandSkinFurthest(handL, side); DebugPalm.w = face * side - HandSkinFurthest(handR, side);
            FeetOnWall(face, side, cling, float.PositiveInfinity, SlideFootHigh, SlideFootLow);
            skinStale = true;
        }

        void PalmsToStoneAgain()
        {
            int side = player.Motor.AttachSide;
            if (side == 0) return;
            float face = WallFace(player.transform.position + Vector3.up * 1.2f, side, 1.2f);
            if (float.IsNaN(face)) return;
            face += edgeShift;   // (where the body is drawn: OntoTheWallsEdge moved it with the seen edge)
            var away = new Vector3(-side, 0f, 0f);
            PalmToStone(upperArmL, lowerArmL, handL, handSkinL, face, side, away);
            PalmToStone(upperArmR, lowerArmR, handR, handSkinR, face, side, away);
        }

        int handSkinL = -1;
        public Vector2 DebugBraced;
        public Vector4 DebugPalm;
        public string DebugForemost;

        /// <summary>Sliding down a wall: how far (m) the trunk and the head are off its face (0: touching it).</summary>
        public float SlideTrunkGap { get; private set; } = float.NaN;

        /// <summary>A palm laid on a wall the last centimetres onto it by its skin (the heel of the hand is thicker than
        /// the wrist's place on it allows: it went 5 cm into the stone): the hand moved as it is, turned as it is.</summary>
        void PalmToStone(Transform upper, Transform lower, Transform hand, int skin, float face, int side, Vector3 away)
        {
            if (upper == null || skin < 0 || contactBones == null) return;
            Vector3 pole = upper.position + away * 0.5f + Vector3.down * 0.4f;
            for (int pass = 0; pass < 2; pass++)
            {
                float ahead = HandSkinFurthest(hand, side);
                if (float.IsInfinity(ahead)) ahead = FurthestOf(skin, side);
                if (float.IsInfinity(ahead)) return;
                float gap = face * side - WallClearance - ahead;
                if (gap > 0f) gap *= cling;   // (out of the stone at once; onto it as he takes hold)
                if (pass == 0) { if (skin == handSkinL) DebugPalm.x = gap; else DebugPalm.y = gap; }
                if (Mathf.Abs(gap) < 0.003f) return;
                Quaternion kept = hand.rotation;
                LimbReach.Solve(upper, lower, hand, hand.position + new Vector3(side * gap, 0f, 0f), pole, 1f);
                hand.rotation = kept;
            }
        }

        /// <summary>
        /// The foremost point (world x, times <paramref name="side"/>) of the hand's own skin and its fingers', each finger
        /// by its own bones. (v0.215.5, the user: "jak daleko jsou dlane?" - measured on the drawn skin they were 8-10 cm
        /// off the stone: the contact points, taken once as one rigid piece about the hand bone, keep the fingers as
        /// they were at setup and some of the forearm and the sash - their foremost hung in the air 10.5 cm from any
        /// skin, and that was what was laid on the stone.)
        /// </summary>
        float HandSkinFurthest(Transform hand, int side)
        {
            float most = float.NegativeInfinity;
            if (handPtBones == null || hand == null) return most;
            for (int b = 0; b < handPtBones.Length; b++)
            {
                var bone = handPtBones[b];
                if (bone != hand && !bone.IsChildOf(hand)) continue;
                var m = bone.localToWorldMatrix;
                foreach (var lp in handPts[b]) most = Mathf.Max(most, m.MultiplyPoint3x4(lp).x * side);
            }
            return most;
        }

        Transform[] handPtBones;
        Vector3[][] handPts;

        /// <summary>
        /// The hands' own skin, each point in the space of its own bone (the hand's, a finger's). Taken with the arms
        /// held out from the body: as he stands at setup the hands hang by the thighs and the sash, and their skin was
        /// nearer the hand's bone than its own - a hand's breadth of thigh and sash went with the hand (v0.215.5).
        /// </summary>
        void SetupHandPoints()
        {
            var arms = new[] { upperArmL, upperArmR };
            var hands = new[] { handL, handR };
            var kept = new Quaternion[2];
            for (int a = 0; a < 2; a++)
            {
                if (arms[a] == null || hands[a] == null) return;
                kept[a] = arms[a].rotation;
                // the arm straight out sideways and a little forward, away from the hips and the sash
                Vector3 from = hands[a].position - arms[a].position;
                Vector3 outward = (arms[a].position - hips.position); outward.y = 0f;
                Vector3 want = (outward.normalized + model.forward * 0.5f + Vector3.up * 0.3f).normalized;
                arms[a].rotation = Quaternion.FromToRotation(from, want) * arms[a].rotation;
            }
            var bones = new List<Transform>();
            var pts = new List<List<Vector3>>();
            var mesh = new Mesh();
            var handAlong = new Vector3[2];
            for (int a = 0; a < 2; a++)
            {
                var knuckle = RigJoint.FindDeep(model, "Finger." + (a == 0 ? "L" : "R") + ".1.0");
                handAlong[a] = knuckle != null ? (knuckle.position - hands[a].position).normalized : (hands[a].position - arms[a].position).normalized;
            }
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skin.sharedMesh == null || skin.bones == null || skin.bones.Length == 0) continue;
                skin.BakeMesh(mesh, true);
                var local = new List<Vector3>();
                mesh.GetVertices(local);
                var toWorld = skin.transform.localToWorldMatrix;
                var skinBones = skin.bones;
                int step = Mathf.Max(1, local.Count / 40000);
                for (int i = 0; i < local.Count; i += step)
                {
                    var w = toWorld.MultiplyPoint3x4(local[i]);
                    // (only skin near a hand at all; then the nearest of all the bones must be the hand's or a finger's)
                    if ((w - hands[0].position).sqrMagnitude > 0.06f && (w - hands[1].position).sqrMagnitude > 0.06f) continue;
                    Transform best = null; float bestD = float.MaxValue;
                    foreach (var b in skinBones)
                    {
                        if (b == null) continue;
                        float d = (b.position - w).sqrMagnitude;
                        if (d < bestD) { bestD = d; best = b; }
                    }
                    if (best == null || bestD > 0.0144f) continue;
                    int hi = best == hands[0] || best.IsChildOf(hands[0]) ? 0 : best == hands[1] || best.IsChildOf(hands[1]) ? 1 : -1;
                    if (hi < 0) continue;
                    // (past the wrist only: the sleeve's cuff about it turns with the forearm, not with the hand laid flat)
                    if (Vector3.Dot(w - hands[hi].position, handAlong[hi]) < 0.025f) continue;
                    int k = bones.IndexOf(best);
                    if (k < 0) { bones.Add(best); pts.Add(new List<Vector3>()); k = bones.Count - 1; }
                    pts[k].Add(best.InverseTransformPoint(w));
                }
            }
            Destroy(mesh);
            for (int a = 0; a < 2; a++) arms[a].rotation = kept[a];
            handPtBones = bones.ToArray();
            handPts = new Vector3[pts.Count][];
            for (int k = 0; k < pts.Count; k++) handPts[k] = pts[k].ToArray();
        }

        /// <summary>Sliding down a wall: how far (m) the hips are from its face; how far over (+) and under (-) the
        /// shoulder the far and the near palm are set on it; how far under the hips the far and the near sole are.</summary>
        /// <summary>Sliding down a wall: how far (m) the neck may lean out from the wall past the small of the back.</summary>
        public const float SlideTrunkLean = 0.06f;

        public const float SlideHipsOff = 0.3f, SlideHandHigh = 0.22f, SlideHandLow = -0.18f, SlideFootHigh = 0.5f, SlideFootLow = 0.78f;

        /// <summary>The grip of a palm laid on a wall (a little below open: the fingers flat on the stone).</summary>
        public const float WallPalmGrip = -0.1f;

        /// <summary>Hanging on a lip with a wall under it: how far under the hips the far and the near sole are set on the
        /// wall (a braced hang - from the side the legs bent, the knees out, the toes on the stone).</summary>
        public const float HangFootHigh = 0.5f, HangFootLow = 0.82f;

        /// <summary>The sash's and the coat's loose cloth (their own spring bones): soft, it gives against a wall.</summary>
        public static bool IsClothBone(string bone) => bone.StartsWith("Sash") || bone.StartsWith("Cloth");
        static bool IsThighOrShin(string bone) => bone.StartsWith("UpperLeg") || bone.StartsWith("LowerLeg");
        bool[] bodyCloth;

        /// <summary>The foremost point (world x, times <paramref name="side"/>) of the skin but the limbs (<see cref="LimbBones"/>)
        /// and the loose cloth (<see cref="IsClothBone"/>: hanging towards the wall it held him 6-10 cm off it - the
        /// user: "porad spatne"; the springs then lay it along him anyway).</summary>
        float ForemostSkin(int side, bool withLegs = false, float aboveY = float.NegativeInfinity)
        {
            float most = float.NegativeInfinity;
            if (bodyBones == null) return most;
            for (int b = 0; b < bodyBones.Length; b++)
            {
                if (bodyCloth != null && bodyCloth[b]) continue;
                if (bodyFingers[b] && !(withLegs && IsThighOrShin(bodyBones[b].name))) continue;
                var m = bodyBones[b].localToWorldMatrix;
                foreach (var lp in bodyPoints[b])
                {
                    Vector3 wp = m.MultiplyPoint3x4(lp);
                    if (wp.y < aboveY) continue;
                    float v = wp.x * side;
                    if (v > most) { most = v; DebugForemost = bodyBones[b].name; }
                }
            }
            return most;
        }

        /// <summary>Climbing over a lip, the feet are on the wall's face until this share of the climb (x) and let go
        /// of it by this share (y).</summary>
        public static readonly Vector2 ClimbFeetOnWall = new Vector2(0.3f, 0.65f);

        /// <summary>How far (m) under the hips the wall under a lip is looked for (where the feet go), and how far out.</summary>
        const float HangWallDepth = 0.65f, HangWallReach = 1f;

        /// <summary>0 to 1: how far the palms and the soles have been reached onto a wall since he took hold of it.</summary>
        float cling;

        /// <summary>How long (s) the palms and the soles take to be reached onto a wall he has taken hold of (the body is
        /// aligned to it at once).</summary>
        public const float ClingTime = 0.1f;

        /// <summary>The x of the face of the nearest wall that way from <paramref name="from"/> (NaN if none in reach).</summary>
        /// <summary>The wall <see cref="WallFace"/> found last (null if none).</summary>
        Collider wallFound;

        /// <summary>
        /// The body moved sideways (m) so that, sliding down a wall, he is seen against the wall's edge (v0.215).
        /// </summary>
        public float WallEdgeShift => edgeShift;
        float edgeShift;
        /// <summary>How fast (m/s) the body eases onto the seen edge and back off it (letting go: no jump).</summary>
        public const float EdgeShiftSpeed = 4f;

        /// <summary>
        /// (v0.215, the user's video: "nesedi to ani na jedne strane") The walls are 4 m deep and he slides down the
        /// middle of one (the path's plane), but the camera sees the wall's front edge, 2 m nearer to it: off to the
        /// side of the camera that edge is drawn away from him (he hung in the air before the wall, the near half of
        /// the wall's side between them) or over him. The body is moved by the parallax between the two planes,
        /// <c>(face - camera x) * h / (D - h)</c> (h: how far the wall reaches towards the camera, D: the camera's
        /// distance), so in the picture his hands and soles are on the wall's edge. Only drawn: the motor and the
        /// collisions stay on the wall's face.
        /// (v0.215.2) Only when the camera is over the wall and its front edge is the outline. With the camera off on his
        /// side it sees the wall's side face, and he really is on that face, half way back: moved onto the front edge
        /// (as up to v0.215.1) he was drawn 0.17 m into the wall; moved onto the back edge, the outline then, 0.1 m off
        /// it (both measured in the picture). Left where he is, he touches it. <paramref name="wallSide"/>: where the
        /// wall is (+1 right). The shift never goes into the wall.
        /// </summary>
        public static float EdgeParallax(float face, float cameraX, float distance, float nearDepth, int wallSide)
        {
            if (nearDepth <= 0f || distance <= nearDepth + 0.5f) return 0f;
            float s = (face - cameraX) * nearDepth / (distance - nearDepth);
            return s * wallSide < 0f ? s : 0f;
        }

        /// <summary>In the air the body goes onto a wall's seen edge fully this near it (m, from his root to its face)
        /// and not at all from <see cref="EdgeFar"/> (jumping up along a wall he hung before it too).</summary>
        public const float EdgeNear = 0.45f, EdgeFar = 0.9f;

        void OntoTheWallsEdge(in HeroState s, float dt)
        {
            float want = 0f;
            bool inAir = s.wallSliding || (!s.grounded && !s.hanging && !s.climbing && !s.swinging);
            var view = inAir ? Camera.main : null;
            if (view != null && !view.orthographic)
            {
                Vector3 root = player.transform.position;
                int side = s.wallSliding ? player.Motor.AttachSide : 0;
                float face = float.NaN, gap = float.PositiveInfinity;
                Collider wall = null;
                int wallSide = 0;
                for (int k = -1; k <= 1; k += 2)
                {
                    if (side != 0 && k != side) continue;
                    float f = WallFace(root + Vector3.up * 1.2f, k, EdgeFar + 0.3f);
                    if (float.IsNaN(f) || Mathf.Abs(f - root.x) >= gap) continue;
                    face = f; gap = Mathf.Abs(f - root.x); wall = wallFound; wallSide = k;
                }
                if (wall != null)
                {
                    float near = root.z - wall.bounds.min.z;                       // the wall's front, before his plane
                    float distance = root.z - view.transform.position.z;
                    float w = s.wallSliding ? cling : Mathf.InverseLerp(EdgeFar, EdgeNear, gap);
                    want = w * Mathf.Clamp(EdgeParallax(face, view.transform.position.x, distance, near, wallSide), -0.8f, 0.8f);
                }
            }
            edgeShift = Mathf.MoveTowards(edgeShift, want, EdgeShiftSpeed * dt);
            if (Mathf.Abs(edgeShift) < 1e-4f) { edgeShift = 0f; return; }
            hips.position += new Vector3(edgeShift, 0f, 0f);
            skinStale = true;
        }

        float WallFace(Vector3 from, int side, float reach)
        {
            float face = float.NaN, nearest = reach;
            wallFound = null;
            int n = Physics.RaycastNonAlloc(from, new Vector3(side, 0f, 0f), wallHits, reach, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = wallHits[i];
                if (Mathf.Abs(h.normal.x) < 0.5f || h.collider.transform.IsChildOf(player.transform)) continue;
                if (IsCreature(h.collider)) continue;
                if (h.distance < nearest) { nearest = h.distance; face = h.point.x; wallFound = h.collider; }
            }
            return face;
        }

        /// <summary>Hanging from a lip with no wall under it: the legs hang down from the hips, a little bent, the toes down.</summary>
        void LegsDown()
        {
            for (int k = 0; k < 2; k++)
            {
                var f = footfalls[k];
                if (f == null || f.upper == null || f.lower == null || f.foot == null) continue;
                Vector3 hip = f.upper.position;
                float leg = Vector3.Distance(hip, f.lower.position) + Vector3.Distance(f.lower.position, f.foot.position);
                var target = hip + new Vector3(0f, -leg * 0.96f, 0f);
                Vector3 pole = 0.5f * (hip + target) + player.transform.forward;
                Quaternion kept = f.foot.rotation;
                LimbReach.Solve(f.upper, f.lower, f.foot, Vector3.Lerp(f.foot.position, target, cling), pole, 1f);
                f.foot.rotation = kept;
            }
        }

        /// <summary>
        /// The soles on a wall's face. With heights (<paramref name="high"/>, <paramref name="low"/>: how far under the
        /// hips the far and the near foot go) the legs are set there, the toes at the stone, each knee forward and a
        /// little out to its own side as a climber's; without (NaN) each foot stays where the pose has it. Then every
        /// foot is moved as it is (turned as it is) until its skin - the toes reach past their bone - is just off the
        /// stone. Out of the stone at once, onto it as he takes hold (<paramref name="weight"/>); a foot come up to the
        /// wall's <paramref name="top"/> is no longer on its face. (Until v0.155 the pose's feet were only pushed back
        /// out of the stone, the knee thrown aside: the knees came up to the hips, the legs folded like a frog's.)
        /// </summary>
        void FeetOnWall(float face, int dir, float weight, float top = float.PositiveInfinity, float high = float.NaN, float low = float.NaN)
        {
            if (footfalls == null || footfalls[0] == null || footfalls[1] == null) return;
            bool firstFar = footfalls[0].foot.position.z > footfalls[1].foot.position.z;
            for (int k = 0; k < 2; k++)
            {
                var f = footfalls[k];
                if (f.upper == null || f.lower == null || f.foot == null || f.ball == null || f.footPoints < 0 || f.toePoints < 0) continue;
                float w = float.IsInfinity(top) ? weight : weight * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(top - 0.04f, top - 0.2f, f.foot.position.y));
                if (w <= 0f) continue;
                Vector3 pole;
                if (!float.IsNaN(high))
                {
                    bool far = (k == 0) == firstFar;
                    float z = f.upper.position.z >= hips.position.z ? 1f : -1f;
                    Vector3 hip = f.upper.position;
                    var target = new Vector3(face - dir * 0.14f, hips.position.y - (far ? high : low), hip.z + z * 0.05f);
                    pole = 0.5f * (hip + target) + new Vector3(dir * 0.1f, 0.1f, z * 0.6f);
                    LimbReach.Solve(f.upper, f.lower, f.foot, Vector3.Lerp(f.foot.position, target, w), pole, 1f);
                    // the foot pointed at the stone, a little down: the ball of the foot on it
                    Vector3 along = f.ball.position - f.foot.position;
                    if (along.sqrMagnitude > 1e-6f)
                        f.foot.rotation = Quaternion.Slerp(f.foot.rotation, Quaternion.FromToRotation(along, new Vector3(dir, -0.45f, 0f).normalized) * f.foot.rotation, w);
                }
                else pole = f.lower.position + (f.lower.position - 0.5f * (f.upper.position + f.foot.position));
                for (int pass = 0; pass < 2; pass++)
                {
                    float ahead = Mathf.Max(FurthestOf(f.footPoints, dir), FurthestOf(f.toePoints, dir));
                    if (float.IsInfinity(ahead)) break;
                    float gap = face * dir - ToesOffFace - ahead;
                    if (gap > 0f) gap *= w;
                    if (Mathf.Abs(gap) < 0.003f) break;
                    Quaternion kept = f.foot.rotation;
                    LimbReach.Solve(f.upper, f.lower, f.foot, f.foot.position + new Vector3(dir * gap, 0f, 0f), pole, 1f);
                    f.foot.rotation = kept;
                }
            }
        }

        /// <summary>
        /// The last word on the walls, once the hair and the cloth have swung (<see cref="SpringBones"/>), the face and
        /// the fingers are set: whatever of the body they carried into a wall is put back out with the rest. (After the
        /// main fit the hair, a hand, swung on up to 5 cm into the stone.) Not on the lip or the rope: there the hands
        /// hold on.
        /// </summary>
        public void WallTouchUp()
        {
            if (!wallFree || bodyBones == null || player.Motor.State == MotorState.LedgeHang || player.Motor.State == MotorState.Climbing || player.Motor.State == MotorState.WallSlide) return;
            SkinIntoWalls(out float right, out float left);
            if (right <= 0f && left <= 0f) { skinInWall = 0f; skinStale = false; return; }
            if (right > 0f) right += WallClearance;
            if (left > 0f) left += WallClearance;
            float more = Mathf.Clamp(wallOffset + left - right, -WallMaxPush, WallMaxPush) - wallOffset;
            if (Mathf.Abs(more) < 1e-5f) return;
            wallOffset += more;
            var shift = Vector3.right * more;
            hips.position += shift;
            if (veilAnchor != null) veilAnchor.position += shift;
            skinStale = true;
        }

        /// <summary>The fingers (null when the model has no finger bones).</summary>
        public HeroHands Hands { get; private set; }

        /// <summary>The sword hand's grip, 0 relaxed .. 1 a fist.</summary>
        public float Fist => Hands != null ? Hands.RightGrip : 0f;

        void Apply(in HeroPose p)
        {
            // The pelvis tilts under the body: the legs and the spine are measured from it, so they take the tilt back
            // out and keep the key pose's lines (the tilt shows in the hips themselves).
            float tilt = pelvis != null ? p.pelvis : 0f;
            pelvis?.Set(p.pelvis, p.pelvisTurn);
            spine?.Set(p.spine - tilt, p.twist * 0.45f); chest?.Set(p.chest, p.twist * 0.55f);
            neckJ?.Set(p.neck); head?.Set(p.head);
            thighL?.Set(p.thighL + tilt); kneeL?.Set(p.kneeL); footL?.Set(p.footL); toeL?.Set(p.toeL);
            thighR?.Set(p.thighR + tilt); kneeR?.Set(p.kneeR); footR?.Set(p.footR); toeR?.Set(p.toeR);
            shoulderL?.Set(p.shoulderL); shoulderR?.Set(p.shoulderR);
            armL?.Set(p.armL, p.armOutL); elbowL?.Set(p.elbowL); wristL?.Set(p.wristL);
            armR?.Set(p.armR, p.armOutR); elbowR?.Set(p.elbowR); wristR?.Set(p.wristR);

            var parent = hips.parent;
            Vector3 up = model.parent != null ? model.parent.up : Vector3.up;
            hips.localPosition = hipsRest + (parent != null ? parent.InverseTransformVector(up * p.bob) : up * p.bob);
        }
    }
}
