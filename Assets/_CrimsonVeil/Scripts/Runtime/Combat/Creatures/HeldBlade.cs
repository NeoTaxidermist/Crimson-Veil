using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// (v0.216.7, the user: "teď vylepši další bosse") A bladed weapon held in a boss's fist by its measured handle, its
    /// edge turned as one cuts - taken out of the Butcher's cleaver (v0.216.2-v0.216.6) for every boss with a blade:
    /// in a blow the wrist snaps the haft square to the swing and the edge leads the way the head travels; between the
    /// blows the edge faces away from him (from his head out to the blade), never back at his own head; stuck in the
    /// floor or held up in a guard, a fixed way. Call <see cref="Lead"/> each frame after the prop is put in the fist.
    /// </summary>
    public sealed class HeldBlade
    {
        /// <summary>How far the wrist may snap the blade into the line of the blow, degrees (v0.216.2).</summary>
        public const float WristSnapMax = 85f;
        /// <summary>The least a held haft keeps off the forearm's line, degrees (v0.216.2): a wrist bends only so far.</summary>
        public const float HaftOffForearm = 35f;
        /// <summary>How far forward (his facing) the edge leans between the blows, against away from his head (v0.216.5).</summary>
        public const float AwayForward = 0.4f;
        /// <summary>How fast the wrist lets the snap go after a blow, 1/s (v0.216.8; it snaps in at 25).</summary>
        public const float SnapRelease = 5f;
        /// <summary>How far, degrees about the haft, the edge may trail the way it should face in a blow (v0.228.0).</summary>
        public const float CutLagMost = 50f;
        /// <summary>Within this of the way it travels, degrees, the haft is snapped square to it faster (v0.228.0).</summary>
        public const float HaftNearWay = 35f;

        public readonly Transform Prop;
        public readonly HeldProp.Handle Handle;
        public readonly bool EdgeBack;
        /// <summary>How far along the haft (from the grip, in the prop's measure) the head is taken: where it cuts.</summary>
        public readonly float HeadAt;

        float roll, snap;
        Vector3 lastWrist, headAt, snapAim;
        bool hasLastWrist, hasHeadAt;

        public HeldBlade(Transform prop, HeldProp.Handle handle, bool edgeBack = false, float headAt = 0.7f)
        {
            Prop = prop; Handle = handle; EdgeBack = edgeBack; HeadAt = headAt;
        }

        /// <summary>(v0.218.3) Between the blows its edge never faces up.</summary>
        public bool NoEdgeUp;
        /// <summary>(v0.218.5) As the wrist turns the edge, the arm follows so the fist stays where it held the weapon - for a
        /// fist far out from the wrist (the Butcher's, 40 cm), where turned about the wrist it swung the weapon half a
        /// metre. (The Executioner's arm so turned flicked from pose to pose as his haft neared his forearm's line.)</summary>
        public bool KeepFistInPlace;
                public bool Ready => Prop != null && Handle.found;
        /// <summary>The edge, as it now points.</summary>
        public Vector3 EdgeNow => Ready ? Prop.TransformDirection(Handle.edge).normalized : Vector3.zero;
        /// <summary>From the handle to the head, as it now points.</summary>
        public Vector3 HaftNow => Ready ? Prop.TransformDirection(Handle.haft).normalized : Vector3.zero;
        /// <summary>Where it cuts: a point on the haft's line, out at the head (the roll does not move it).</summary>
        public Vector3 HeadNow => Ready ? Prop.TransformPoint(Handle.grip + Handle.haft * HeadAt) : Vector3.zero;
        /// <summary>Where the head travels, m/s.</summary>
        public Vector3 HeadVelocity { get; private set; }
        /// <summary>Where the wrist that holds it travels, m/s.</summary>
        public Vector3 WristVelocity { get; private set; }
        /// <summary>How far the wrist snaps the blade into the blow, 0-1.</summary>
        public float Snap => snap;

        /// <summary>Away from him, across the haft: from his head out to the blade's head, and a little forward.</summary>
        public Vector3 AwayFrom(Vector3 head, int facing)
        {
            if (!Ready) return Vector3.zero;
            Vector3 away = (HeadNow - head).normalized + new Vector3(facing, 0f, 0f) * AwayForward;
            return Vector3.ProjectOnPlane(away, HaftNow).normalized;
        }

        /// <summary>Its measures start afresh (passed to the other hand, or put down).</summary>
        public void Reset()
        {
            hasLastWrist = hasHeadAt = false; snap = 0f; roll = 0f; snapAim = Vector3.zero; aimHand = null;
        }

        /// <summary>
        /// Turns the blade, already held in <paramref name="hand"/>'s fist by its handle: <paramref name="cuts"/> in a blow
        /// (the wrist snaps it square to the swing, the edge leads), else the edge to <paramref name="fixedEdge"/> when it
        /// is given (stuck down, a guard up), else away from <paramref name="head"/> (or forward and up when
        /// <paramref name="away"/> is off).
        /// </summary>
        /// <summary>(v0.220.0) How fast the edge turns about the haft between the blows, 1/s: 14 kept pace with posed arms,
        /// but under a captured move the wrist turns faster and the edge lagged round towards the holder's head.</summary>
        public float CalmRollRate = 14f;

        /// <summary>(v0.225.0) The edge is turned by the haft rolling in the closed fist, not by the hand.</summary>
        public static bool RollInFist = true;

        /// <summary>(v0.220.0) Between the blows the edge to the ground and the foe, never towards the holder's head.</summary>
        public bool TowardFoe;
        /// <summary>(v0.224.0, the user: "proc ma zase sekeru obracene") The least the edge stays off the way to the holder's
        /// head between the blows, degrees - measured in the world, not about the haft: about the haft, held up behind or over
        /// his head, the edge to the foe counted as "at his head" and it turned back, away from the foe.</summary>
        public const float HeadCone = 55f;
        /// <summary>(v0.227.2) How much <see cref="FoeWay"/> prefers an edge across the picture to one into its depth
        /// (0: not at all; the Executioner's axe raised overhead showed the camera its edge, a bare stick).</summary>
        public float FaceView;

        /// <summary>(v0.220.0) Across <paramref name="haft"/>, the way nearest down and to the foe that keeps
        /// <see cref="HeadCone"/> off the way to <paramref name="head"/> (or the furthest off it where none does).</summary>
        public Vector3 FoeWay(Vector3 head, Vector3 haft, Vector3 front)
        {
            Vector3 goal = (front + Vector3.down).normalized;
            Vector3 toHead = head - HeadNow;
            bool hanging = HeadNow.y < head.y - 1f;   // (v0.227.3) the axe's head well below his own: hanging, not raised
            Vector3 start = Vector3.ProjectOnPlane(goal, haft);
            if (start.sqrMagnitude < 1e-4f) start = Vector3.ProjectOnPlane(Vector3.up, haft);
            if (start.sqrMagnitude < 1e-4f) start = Vector3.ProjectOnPlane(Vector3.right, haft);
            start.Normalize();
            Vector3 best = start, furthest = start; float bestScore = float.MinValue, furthestOff = -1f;
            for (float deg = 0f; deg < 360f; deg += 5f)
            {
                Vector3 e = Quaternion.AngleAxis(deg, haft) * start;
                float off = toHead.sqrMagnitude > 1e-4f ? Vector3.Angle(e, toHead) : 180f;
                if (off > furthestOff) { furthestOff = off; furthest = e; }
                if (off < HeadCone) continue;
                // (v0.227.2) where asked, a way across the picture beats one into its depth (the face shows, not the edge
                // as a bare stick) - yet never one turned back from the foe
                if (NoEdgeUp && FaceView > 0f && e.y > EdgeUpMost) continue;   // (v0.227.3) nor up, where that is asked
                float backOff = FaceView > 0f && Vector3.Dot(e, front) < -0.2f && (e.y > -0.5f || !hanging) ? 2f : 0f;   // (down to the ground and a little back is how a hanging axe hangs)
                float score = Vector3.Dot(e, goal) - FaceView * Mathf.Abs(e.z) - backOff;
                if (score > bestScore) { bestScore = score; best = e; }
            }
            return bestScore > float.MinValue ? best : furthest;
        }

        public void Lead(BossRig rig, Transform hand, Transform fore, float dt, Vector3 front, bool cuts, Vector3 fixedEdge, Vector3 head, int facing, bool away = true)
        {
            if (!Ready || hand == null) return;
            Vector3 grip = Prop.TransformPoint(Handle.grip);
            // the wrist's own travel - not the head's nor the fist's, which the snap and the roll themselves move
            Vector3 vel = hasLastWrist && dt > 1e-5f ? (hand.position - lastWrist) / dt : Vector3.zero;
            lastWrist = hand.position; hasLastWrist = true;
            WristVelocity = vel;
            float speed = vel.magnitude;
            Vector3 way = speed > 1e-3f ? vel / speed : front;
            float cutting = cuts ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, 5f, speed)) : 0f;
            // (let go slower than it snaps: let go at once, the wrist whipped the head back 30 m/s, spine first -
            // but not when it is stuck fast or held up: there it settles at once, else the stuck axe wandered in the floor)
            bool release = cutting <= snap && fixedEdge.sqrMagnitude < 0.5f;
            snap = Mathf.Lerp(snap, cutting, 1f - Mathf.Exp(-(release ? SnapRelease : 25f) * dt));

            Vector3 haft = Prop.TransformDirection(Handle.haft).normalized;
            if (snap <= 0.01f) snapAim = Vector3.zero;
            Transform shoulder = fore != null ? fore.parent : null;
            if (snap > 0.01f && shoulder != null && rig.HasFist(hand))
            {
                // out from the shoulder, square to the blow - yet a wrist bends only so far: kept off the forearm's line
                Vector3 outward = BlowHaft(grip - shoulder.position, way, (hand.position - fore.position).normalized, haft);
                // (eased: as the swing turns, or the arm reaches along it, the way square to it swings fast - it flicked)
                if (snapAim.sqrMagnitude < 0.5f) snapAim = haft;
                // (v0.228.0) faster where the haft lies near the way it travels - there no roll of the edge leads it: the
                // Butcher's re-skinned arm drew the cleaver along its haft for a frame as the sweep curled round and down
                // (by the wrist's way, as the snap is aimed: by the head's, a frame late, the cleaver still led with its flat)
                float along = Vector3.Angle(haft, way), aimRate = along < HaftNearWay || along > 180f - HaftNearWay ? 70f : 28f;
                if (outward.sqrMagnitude > 1e-4f) snapAim = Vector3.Slerp(snapAim, outward, 1f - Mathf.Exp(-aimRate * dt)).normalized;
                if (snapAim.sqrMagnitude > 0.5f)
                {
                    Quaternion turn = Quaternion.FromToRotation(haft, snapAim);
                    turn.ToAngleAxis(out float angle, out Vector3 axis);
                    if (angle > 180f) angle -= 360f;
                    angle = Mathf.Clamp(angle, -WristSnapMax, WristSnapMax) * snap;
                    hand.rotation = Quaternion.AngleAxis(angle, axis) * hand.rotation;
                    HeldProp.HoldByHandle(Prop, Handle, rig.Grip(hand), rig.Fist(hand), Handle.haft, Handle.edge, EdgeBack);
                    grip = Prop.TransformPoint(Handle.grip);
                    haft = Prop.TransformDirection(Handle.haft).normalized;
                }
            }
            Vector3 edgeW = Prop.TransformDirection(Handle.edge).normalized;
            Vector3 at = HeadNow;
            HeadVelocity = hasHeadAt && dt > 1e-5f ? (at - headAt) / dt : Vector3.zero;
            headAt = at; hasHeadAt = true;
            if (HeadVelocity.sqrMagnitude > 1f) way = HeadVelocity.normalized;

            Vector3 want = (front + Vector3.up * 0.5f).normalized;
            if (away) { Vector3 a = AwayFrom(head, facing); if (a.sqrMagnitude > 0.5f) want = a; }
            // (v0.218.3) never up between the blows, where it is asked (the Butcher's cleaver: raised overhead, away from
            // his head was straight up - held upside down)
            if (NoEdgeUp && want.y > 0f)
            {
                want.y = 0f;
                want = want.sqrMagnitude > 0.04f ? want.normalized : front;
            }
            // (v0.220.0, the user: "proč si ostřím zase míří k hlavě a ne k zemi (k protivníkovi)?") between the blows the
            // edge to the ground and the foe as far as it goes - never within HeadCone of his head: away from it and a
            // little forward turned it back at him wherever a captured move held the axe behind him
            bool toFoe = TowardFoe && away && !cuts && fixedEdge.sqrMagnitude < 0.5f;
            if (toFoe) want = FoeWay(head, haft, front);
            float leading = 0f;
            if (fixedEdge.sqrMagnitude > 0.5f) want = fixedEdge;
            else if (cuts)
            {
                // (as the wrist slows at the blow's end the head still travels on: the edge leads it while it does)
                leading = Mathf.Max(cutting, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 8f, HeadVelocity.magnitude)));
                want = Vector3.Slerp(want, way, leading);
            }
            // (v0.218.4, the user: "žádný krátký záblesk nechci") in the blows too: as the sweep and the spin ran out the
            // head rose, and the edge leading it faced up
            if (NoEdgeUp && want.y > 0f)
            {
                want.y = 0f;
                want = want.sqrMagnitude > 0.04f ? want.normalized : front;
            }
            Vector3 across = Vector3.ProjectOnPlane(want, haft);
            // (v0.218.4) where the haft runs near the way wanted, the edge has no say there: turned down, never up
            if (NoEdgeUp && across.sqrMagnitude <= 0.04f) across = Vector3.ProjectOnPlane(want - Vector3.up, haft);
            if (across.sqrMagnitude > 0.04f)
            {
                float target = roll + Vector3.SignedAngle(Quaternion.AngleAxis(roll, haft) * edgeW, across, haft);
                // (fast too while the wrist still lets a blow's snap go: the haft swings back, the edge must keep away)
                // (v0.218.3) and fast where the edge is held one way: raised for the chop the cleaver showed its edge up as it turned
                float rate = cuts || snap > 0.05f ? 60f : NoEdgeUp && fixedEdge.sqrMagnitude > 0.5f ? 45f : CalmRollRate;                roll = Mathf.LerpAngle(roll, target, 1f - Mathf.Exp(-rate * dt));
                // (v0.228.0) in a blow never the flat first: where the head's path turns faster than the eased wrist follows
                // (the Butcher's re-skinned arm swept the cleaver round and down within a frame, the edge 88 degrees off its
                // way) it trails the way it should face by CutLagMost at the most
                if (cuts && leading > 0.5f)
                {
                    float lag = Mathf.DeltaAngle(target, roll);
                    if (Mathf.Abs(lag) > CutLagMost) roll = target + Mathf.Sign(lag) * CutLagMost;
                }
                // (v0.218.4, the user: "žádný krátký záblesk nechci") eased, the edge still faced up for a few frames as it
                // turned: where it would, the wrist turns it at once
                if (NoEdgeUp && (Quaternion.AngleAxis(roll, haft) * edgeW).y > EdgeUpMost) roll = target;
                // and never eased round past his head: where it would face him the wrist turns it at once
                if (toFoe)
                {
                    Vector3 toHead = head - HeadNow;
                    if (toHead.sqrMagnitude > 1e-4f && Vector3.Angle(Quaternion.AngleAxis(roll, haft) * edgeW, toHead) < HeadCone) roll = target;
                }
            }
            TurnWrist(rig, hand, Quaternion.AngleAxis(roll, haft));
        }

        /// <summary>(v0.218.4) Passed between the fists, no one fist holding it: turned about its haft at
        /// <paramref name="at"/> as little as keeps its edge from facing up.</summary>
        public void EdgeNotUp(Vector3 at)
        {
            if (!Ready) return;
            Vector3 haft = HaftNow, edge = EdgeNow;
            if (edge.y <= EdgeUpMost) return;
            float best = 0f, bestCost = float.MaxValue;
            for (float deg = -180f; deg < 180f; deg += 3f)
            {
                Vector3 e = Quaternion.AngleAxis(deg, haft) * edge;
                if (e.y > EdgeUpMost) continue;
                float cost = Mathf.Abs(deg);
                if (cost < bestCost) { bestCost = cost; best = deg; }
            }
            if (bestCost == float.MaxValue) return;
            Quaternion q = Quaternion.AngleAxis(best, haft);
            Prop.SetPositionAndRotation(at + q * (Prop.position - at), q * Prop.rotation);
        }

        /// <summary>(v0.218.4) The most the edge faces up between the blows, where <see cref="NoEdgeUp"/> is asked.</summary>
        public const float EdgeUpMost = 0.2f;

        /// <summary>(v0.218.4, the user: "přece násadu zbraně držím v prstech napevno. A pohybuje se jen zápěstí a ruka.
        /// Tak jak se ti může u toho otáčet zbraň") The blade turned as the fist turns it: the hand turned by
        /// <paramref name="q"/> and the blade held again, fast in its fist - it was turned about its haft on its own, the
        /// fist standing still round it.</summary>
        void TurnWrist(BossRig rig, Transform hand, Quaternion q)
        {
            // (v0.225.0, the user: "to nejsou ruce ale pahýly") in a fist the haft turns in the closed hand - the hand stays:
            // turned with the edge, the wrist twisted half round on the forearm and the skin wrung into a spiral
            if (hand == null || !rig.HasFist(hand) || RollInFist)
            {
                if (hand != null && rig.HasFist(hand)) HeldProp.HoldByHandle(Prop, Handle, rig.Grip(hand), rig.Fist(hand), Handle.haft, Handle.edge, EdgeBack);
                Vector3 g = Prop.TransformPoint(Handle.grip);
                Prop.SetPositionAndRotation(g + q * (Prop.position - g), q * Prop.rotation);
                return;
            }
            // (v0.218.5) turned about the haft where the fist holds it, the arm following: turned about the wrist, a fist
            // 40 cm out from it (the Butcher's) swung the weapon half a metre as the edge turned
            Vector3 at = rig.Grip(hand);
            Quaternion want = q * hand.rotation;
            Transform lower = KeepFistInPlace ? hand.parent : null, upper = lower != null ? lower.parent : null;
            Quaternion upper0 = upper != null ? upper.localRotation : Quaternion.identity, lower0 = lower != null ? lower.localRotation : Quaternion.identity;
            for (int pass = 0; pass < 3; pass++)
            {
                hand.rotation = want;
                if (upper == null) break;
                Vector3 wristOff = hand.position - rig.Grip(hand);
                CrimsonVeil.Player.LimbReach.Solve(upper, lower, hand, at + wristOff, lower.position + Vector3.down * 0.4f, 1f);
            }
            hand.rotation = want;
            // (the arm so turned may not bring the forearm on along the haft - a wrist bends only so far: then about the
            // wrist as before, the arm as the pose had it)
            if (upper != null)
            {
                Vector3 haft = rig.Fist(hand) * Vector3.up, arm = (hand.position - lower.position).normalized;
                float a = Vector3.Angle(haft, arm);
                if (Mathf.Min(a, 180f - a) < HaftOffForearm)
                {
                    upper.localRotation = upper0; lower.localRotation = lower0;
                    hand.rotation = want;
                }
            }
            HeldProp.HoldByHandle(Prop, Handle, rig.Grip(hand), rig.Fist(hand), Handle.haft, Handle.edge, EdgeBack);
        }

        /// <summary>(v0.216.2) The haft's way in a blow: square to the way it travels, as near to out from the shoulder
        /// as it goes, yet at least <see cref="HaftOffForearm"/> off the forearm's line - and of two ways as good, the one
        /// nearer where the haft now lies (else it flicked from side to side of the forearm frame by frame).</summary>
        public static Vector3 BlowHaft(Vector3 fromShoulder, Vector3 way, Vector3 forearm, Vector3 now)
        {
            Vector3 a = Vector3.ProjectOnPlane(fromShoulder, way);
            if (a.sqrMagnitude < 1e-6f) a = Vector3.ProjectOnPlane(forearm, way);
            if (a.sqrMagnitude < 1e-6f) return Vector3.zero;
            a.Normalize();
            Vector3 b = Vector3.Cross(way, a);
            float minDot = Mathf.Cos(HaftOffForearm * Mathf.Deg2Rad);
            Vector3 best = Vector3.zero; float bestScore = -2f;
            for (int i = 0; i < 72; i++)
            {
                float t = i * (Mathf.PI * 2f / 72f);
                Vector3 d = a * Mathf.Cos(t) + b * Mathf.Sin(t);
                float score = Vector3.Dot(d, a) + 0.5f * Vector3.Dot(d, now);
                if (Vector3.Dot(d, forearm) > minDot) continue;
                if (score > bestScore) { bestScore = score; best = d; }
            }
            return best;
        }

        /// <summary>(v0.216.7) Without a captured move to turn the wrist: the hand turned so the haft runs the way the
        /// pose wants it - but only as far as a wrist turns (<paramref name="maxDegrees"/>), so it stays across the fist,
        /// not glued on along the forearm. Call with the wrist at its rest; the prop is then held again by its handle.</summary>
        public void AimHaft(BossRig rig, Transform hand, Transform fore, Vector3 dir, float maxDegrees, float dt, float rate = 10f)
        {
            if (!Ready || hand == null || !rig.HasFist(hand)) return;
            if (dir.sqrMagnitude > 1e-6f) TurnTowards(rig, hand, fore, dir, maxDegrees);
            // (eased: from one pose's way to the next the axe swung round in a frame, 0.8 m at its head)
            Quaternion want = hand.localRotation;
            if (aimHand != hand) { aimHand = hand; aimLocal = want; }
            else aimLocal = Quaternion.Slerp(aimLocal, want, 1f - Mathf.Exp(-rate * dt));
            hand.localRotation = aimLocal;
            // (as the arm swings faster than the eased wrist follows, the forearm caught up with the haft: kept off it still)
            if (fore != null)
            {
                Vector3 haft = rig.Fist(hand) * Vector3.up, arm = (hand.position - fore.position).normalized;
                float a = Vector3.Angle(haft, arm), lineOff = Mathf.Min(a, 180f - a);
                if (lineOff < HaftOffForearm)
                {
                    Vector3 lineDir = a <= 90f ? arm : -arm;
                    Vector3 axis = Vector3.Cross(lineDir, haft);
                    if (axis.sqrMagnitude < 1e-8f) axis = Vector3.Cross(lineDir, Vector3.forward);
                    // (pushed off at a wrist's pace, and kept: pushed off at once the head leapt half a metre)
                    float push = Mathf.Min(HaftOffForearm - lineOff, PushOffSpeed * dt);
                    hand.rotation = Quaternion.AngleAxis(push, axis.normalized) * hand.rotation;
                    aimLocal = hand.localRotation;
                }
            }
        }

        /// <summary>
        /// (v0.218.0) The fist and what it holds turned together toward the screen's plane, keeping
        /// <paramref name="depthKeep"/> (0-1) of its way into the scene's depth - and then rolled about its haft so its
        /// edge lies near that plane too: held as the pose wanted, a knife's thrust pointed into the depth and was seen
        /// as a stub (the Reaper's scythe, v0.217.1, the same).
        /// </summary>
        public void KeepInPlane(BossRig rig, Transform hand, float depthKeep)
        {
            if (!Ready || hand == null) return;
            Vector3 haft = HaftNow;
            Vector3 want = new Vector3(haft.x, haft.y, haft.z * depthKeep);
            if (want.sqrMagnitude < 1e-6f) return;
            Quaternion r = Quaternion.FromToRotation(haft, want.normalized);
            Vector3 before = rig.Grip(hand);
            hand.rotation = r * hand.rotation;
            Vector3 after = rig.Grip(hand);
            Prop.SetPositionAndRotation(after + r * (Prop.position - before), r * Prop.rotation);
            haft = HaftNow;
            Vector3 edge = EdgeNow;
            Vector3 flat = Vector3.ProjectOnPlane(new Vector3(edge.x, edge.y, edge.z * depthKeep), haft);
            if (flat.sqrMagnitude < 1e-4f) return;
            float roll = Vector3.SignedAngle(Vector3.ProjectOnPlane(edge, haft), flat, haft);
            // (v0.218.4) the fist turns it, not the blade in it on its own
            TurnWrist(rig, hand, Quaternion.AngleAxis(roll, haft));
        }

        /// <summary>How fast the forearm pushes a haft it catches up with off its line, degrees a second (v0.216.7).</summary>
        public const float PushOffSpeed = 720f;

        Transform aimHand;
        Quaternion aimLocal = Quaternion.identity;

        void TurnTowards(BossRig rig, Transform hand, Transform fore, Vector3 dir, float maxDegrees)
        {
            Vector3 haft = rig.Fist(hand) * Vector3.up;
            // never on along the forearm's line: kept at least HaftOffForearm off it, on the side the haft now lies
            if (fore != null)
            {
                Vector3 arm = (hand.position - fore.position).normalized;
                dir = dir.normalized;
                float a = Vector3.Angle(dir, arm), lineOff = Mathf.Min(a, 180f - a);
                if (lineOff < HaftOffForearm)
                {
                    Vector3 lineDir = a <= 90f ? arm : -arm;
                    Vector3 side = Vector3.ProjectOnPlane(dir, arm);
                    if (side.sqrMagnitude < 1e-4f) side = Vector3.ProjectOnPlane(haft, arm);
                    if (side.sqrMagnitude > 1e-6f)
                        dir = Quaternion.AngleAxis(HaftOffForearm, Vector3.Cross(lineDir, side.normalized)) * lineDir;
                }
            }
            Quaternion turn = Quaternion.FromToRotation(haft, dir.normalized);
            turn.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (Mathf.Abs(angle) < 1e-3f || axis.sqrMagnitude < 1e-6f) return;
            hand.rotation = Quaternion.AngleAxis(Mathf.Clamp(angle, -maxDegrees, maxDegrees), axis) * hand.rotation;
        }
    }

    /// <summary>
    /// (v0.216.4, the Butcher; v0.216.7 shared) A boss's weapon passing from hand to hand as he turns: it is in the hand
    /// on the camera's side, and rather than swapping hands in one frame as he turns it is carried across before him, at
    /// no less than <see cref="Time"/> from hand to hand.
    /// </summary>
    public sealed class HandOver
    {
        /// <summary>Over how much of his turn (the visual's right side, -1..1 along x) the weapon passes.</summary>
        public const float Band = 0.9f;
        /// <summary>The least time it takes from hand to hand, seconds.</summary>
        public const float Time = 0.35f;
        /// <summary>How far before him (towards the camera) it passes, metres.</summary>
        public const float Reach = 0.45f;

        float value = -1f;

        /// <summary>Follows his turn (<paramref name="side"/>: the visual's right, along x), no faster than <see cref="Time"/>;
        /// off (<paramref name="passes"/> false) it swaps at once, as it did.</summary>
        public void Step(float side, float dt, bool passes = true)
        {
            float want = passes ? Mathf.InverseLerp(-Band, Band, side) : side >= 0f ? 1f : 0f;
            value = value < 0f || !passes ? want : Mathf.MoveTowards(value, want, dt / Time);
        }

        /// <summary>How far the weapon is in his right hand, 0-1 (before the first step: by <paramref name="side"/>).</summary>
        public float InRight(float side) => value >= 0f ? Mathf.SmoothStep(0f, 1f, value) : side >= 0f ? 1f : 0f;

        /// <summary>Whether it is passing now.</summary>
        public bool Passing { get { float h = InRight(1f); return h > 0.001f && h < 0.999f; } }

        /// <summary>The prop on its way from one fist to the other: held in each, placed between the two holds by
        /// <paramref name="inRight"/> (0 the left fist, 1 the right), swung out before him (towards the camera) so it does not
        /// pass through his belly. False without two fists or a measured handle.</summary>
        public static bool PassAcross(BossRig rig, Transform prop, in HeldProp.Handle h, float inRight, bool edgeBack, out Vector3 between)
        {
            between = default;
            if (!h.found || rig.HandL == null || rig.HandR == null || !rig.HasFist(rig.HandL) || !rig.HasFist(rig.HandR)) return false;
            HeldProp.HoldByHandle(prop, h, rig.Grip(rig.HandL), rig.Fist(rig.HandL), Vector3.forward, Vector3.up, edgeBack);
            Vector3 pL = prop.position; Quaternion rL = prop.rotation;
            HeldProp.HoldByHandle(prop, h, rig.Grip(rig.HandR), rig.Fist(rig.HandR), Vector3.forward, Vector3.up, edgeBack);
            Vector3 pR = prop.position; Quaternion rR = prop.rotation;
            between = Vector3.Lerp(rig.Grip(rig.HandL), rig.Grip(rig.HandR), inRight);
            var cam = Camera.main;
            Vector3 toCam = cam != null ? cam.transform.position - between : Vector3.back;
            toCam.y = 0f;
            toCam = toCam.sqrMagnitude > 1e-4f ? toCam.normalized : Vector3.back;
            Vector3 swing = toCam * (Mathf.Sin(inRight * Mathf.PI) * Reach);
            between += swing;
            prop.SetPositionAndRotation(Vector3.Lerp(pL, pR, inRight) + swing, Quaternion.Slerp(rL, rR, inRight));
            return true;
        }
    }
}
