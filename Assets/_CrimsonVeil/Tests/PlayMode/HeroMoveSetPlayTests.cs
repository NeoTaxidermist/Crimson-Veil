using System;
using System.Collections;
using System.Collections.Generic;
using CrimsonVeil.Combat;
using CrimsonVeil.Core;
using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// The whole move set on the real hero (the game's prefab: the motor, the scarf, the model and its captured motion),
    /// in a room like the test room: walking and running, the turn, the jumps, the landings, the lip, the crouch and the
    /// tunnel, the slide, the dash, the combo on a wraith, the whip, the bow, the shield, blows aimed up and down, the
    /// swing on the whip, and a wraith's blow. Each checks what the game does and what the body plays.
    /// </summary>
    [Category("Hero")]
    [Category("Veil")]
    [Category("Motor")]
    public class HeroMoveSetPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";

        // the room: a floor (top y = 0), a tunnel as low as the level's, a block higher than a jump, a deck 10 m up, a whip ring
        const float TunnelLeft = 20f, TunnelRight = 26f, TunnelBottom = 1.35f;   // (PrototypeSceneBuilder.LowPassage)
        const float LedgeLeft = -20f, LedgeRight = -17f, LedgeTop = 4.2f;
        const float DeckLeft = -40f, DeckRight = -31f, DeckTop = 10f;
        static readonly Vector3 Ring = new Vector3(40f, 7.5f, 0f);

        GameObject root, holder, player;
        ScriptedInput input;
        PlayerController controller;
        VeilController veil;
        PlayerHealth health;
        HeroMocap mocap;
        Transform head, handL, handR;
        readonly HashSet<string> played = new HashSet<string>();
        readonly HashSet<string> playedUpper = new HashSet<string>();

        GameObject Box(string name, Vector3 center, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = center;
            b.transform.localScale = size;
            return b;
        }

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            root = new GameObject("MoveSetRoom");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(140f, 1f, 4f));
            Box("tunnel", new Vector3((TunnelLeft + TunnelRight) * 0.5f, TunnelBottom + 0.75f, 0f), new Vector3(TunnelRight - TunnelLeft, 1.5f, 4f));
            Box("ledge block", new Vector3((LedgeLeft + LedgeRight) * 0.5f, LedgeTop * 0.5f, 0f), new Vector3(LedgeRight - LedgeLeft, LedgeTop, 4f));
            Box("deck", new Vector3((DeckLeft + DeckRight) * 0.5f, DeckTop - 0.5f, 0f), new Vector3(DeckRight - DeckLeft, 1f, 4f));
            var ring = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "GrapplePoint.prefab"), root.transform);
            ring.transform.position = Ring;

            // the game's hero, its keyboard swapped for scripted keys before it wakes
            holder = new GameObject("Holder");
            holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            controller = player.GetComponent<PlayerController>();
            controller.InputSource = input;
            veil = player.GetComponent<VeilController>();
            health = player.GetComponent<PlayerHealth>();
            mocap = player.GetComponent<HeroMocap>();
            player.transform.position = new Vector3(-8f, 0.05f, 0f);
            player.transform.SetParent(null, true);
            Object.Destroy(holder);
            player.SetActive(true);
            // (in the game the weapons are taught by relics: here he has them all)
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            head = RigJoint.FindDeep(player.transform, "Head");
            handL = RigJoint.FindDeep(player.transform, "Hand.L");
            handR = RigJoint.FindDeep(player.transform, "Hand.R");
            played.Clear(); playedUpper.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            foreach (var a in Object.FindObjectsByType<VeilArrow>(FindObjectsSortMode.None)) Object.Destroy(a.gameObject);
            Object.Destroy(player);
            Object.Destroy(root);
        }

        // --- helpers -----------------------------------------------------------------------------------------

        /// <summary>Waits <paramref name="seconds"/> s, noting every clip the body and the upper body play.</summary>
        IEnumerator Wait(float seconds, Action each = null)
        {
            float end = Time.time + seconds;
            while (Time.time < end) { Note(); each?.Invoke(); yield return null; }
        }

        /// <summary>Waits until <paramref name="done"/> (or <paramref name="timeout"/> s), noting the clips.</summary>
        IEnumerator Until(Func<bool> done, float timeout, Action each = null)
        {
            float end = Time.time + timeout;
            while (Time.time < end && !done()) { Note(); each?.Invoke(); yield return null; }
            Note();
        }

        void Note()
        {
            if (mocap.Current != null) played.Add(mocap.Current);
            if (mocap.CurrentUpper != null) playedUpper.Add(mocap.CurrentUpper);
        }

        IEnumerator StartAt(Vector3 at)
        {
            controller.Teleport(at);
            input.moveX = 0f; input.aimY = 0f; input.stand = false; input.held = null;
            yield return Wait(0.5f);
            played.Clear(); playedUpper.Clear();
        }

        Vector3 Pos => player.transform.position;
        float Speed => Mathf.Abs(controller.Velocity.x);
        float HeadHeight => head.position.y - Pos.y;

        Enemy SpawnWraith(Vector3 at, float windup)
        {
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Wraith.prefab"), root.transform);
            go.transform.position = at;
            var e = go.GetComponent<Enemy>();
            e.Brain.Settings.windupTime = windup;
            return e;
        }

        /// <summary>Presses the next weapon once the blow before it is well under way (in the combo's window).</summary>
        IEnumerator Chain(params VeilForm[] blows)
        {
            input.cast = blows[0];
            for (int i = 1; i < blows.Length; i++)
            {
                int step = i - 1;
                // (pressed in the blow's last moments: earlier presses are let go)
                yield return Until(() => veil.Combo.Current.step == step && (veil.IsAttacking || veil.Recovering) && veil.FreeIn() <= VeilController.FollowWindow - 0.03f, 3f);
                Assert.AreEqual(step, veil.Combo.Current.step, $"blow {step + 1} of the combo struck");
                input.cast = blows[i];
            }
            int last = blows.Length - 1;
            yield return Until(() => veil.Combo.Current.step == last && veil.AttackProgress >= 0.95f, 3f);
        }

        // --- moving ------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator WalkThenRun_TheStepsKeepTheirTempo_AndHeBrakesToAStop()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.moveX = 0.3f;
            yield return Wait(1f);
            Assert.That(Speed, Is.InRange(1.8f, 3f), "a walk");
            Assert.AreEqual(HeroMocap.Gait, mocap.Current, "the captured walk");
            input.moveX = 1f;
            yield return Wait(0.6f);
            Assert.AreEqual(8f, Speed, 0.3f, "full speed");
            // the legs' loops at full speed: a runner's, no pattering
            float last = mocap.GaitPhase, loops = 0f, t0 = Time.time;
            yield return Wait(0.6f, () => { loops += Mathf.Repeat(mocap.GaitPhase - last, 1f); last = mocap.GaitPhase; });
            float perSecond = loops / (Time.time - t0);
            Assert.That(perSecond, Is.InRange(1.1f, 1.9f), "about 1.4 loops of steps a second at 8 m/s");
            float stopAt = Pos.x;
            input.moveX = 0f;
            yield return Wait(1f);
            Assert.Less(Speed, 0.05f, "stopped");
            Assert.Less(Pos.x - stopAt, 2.5f, "within a couple of steps");
            Assert.Contains(HeroMocap.RunStop, new List<string>(played), "the last steps brake");
        }

        Mesh baked;

        /// <summary>The top of the hero's body (m over his ground): the skinned mesh as it is drawn, his hair and all.</summary>
        float BodyTop()
        {
            if (baked == null) baked = new Mesh();
            float top = -9f;
            foreach (var smr in player.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.BakeMesh(baked, true);
                var t = smr.transform;
                foreach (var v in baked.vertices) top = Mathf.Max(top, t.TransformPoint(v).y);
            }
            return top - Pos.y;
        }

        /// <summary>The lowest point of the hero's body as it is drawn (world y; the room's floor is at 0).</summary>
        float BodyBottom()
        {
            if (baked == null) baked = new Mesh();
            float low = 9f;
            foreach (var smr in player.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.BakeMesh(baked, true);
                var t = smr.transform;
                foreach (var v in baked.vertices) low = Mathf.Min(low, t.TransformPoint(v).y);
            }
            return low;
        }

        [UnityTest]
        public IEnumerator TheFootThatCarriesHim_StaysWhereItWasSetDown_WalkingAndRunning()
        {
            // The captured steps are shorter than the ground he covers at their tempo: the standing foot slid back under
            // him - 0.25 m a step at a walk, half a metre and more at a run. Planted, it stays where it was set down.
            var anim = player.GetComponent<HeroAnimator>();
            var balls = new[] { RigJoint.FindDeep(player.transform, "Toe.L"), RigJoint.FindDeep(player.transform, "Toe.R") };
            // (Looked at once the frame's pose is solved - at the end of the frame, as it is drawn. Read in the middle of
            // the frame, after he had moved on and before the legs were set again, a planted foot seemed to shake by his
            // speed times the difference between two frames' lengths: 0.2 to 1.4 cm a frame, 3 to 5 cm a footfall - and
            // the test passed or failed with the frame times.)
            var probe = player.GetComponent<EndOfFrameProbe>();
            if (probe == null) probe = player.AddComponent<EndOfFrameProbe>();
            foreach (float move in new[] { 0.3f, 1f })
            {
                yield return StartAt(new Vector3(-12f, 0.05f, 0f));
                input.moveX = move;
                yield return Wait(0.7f);
                var was = new bool[2];
                var last = new float[2];
                var footfalls = new int[2];
                float worst = 0f, slid = 0f;
                float t0 = Time.time, x0 = Pos.x;
                probe.each = () =>
                {
                    for (int k = 0; k < 2; k++)
                    {
                        bool down = anim.FootDown(k);
                        float x = balls[k].position.x;
                        if (down && was[k]) { worst = Mathf.Max(worst, Mathf.Abs(x - last[k])); slid += Mathf.Abs(x - last[k]); }
                        if (down && !was[k]) footfalls[k]++;
                        was[k] = down;
                        last[k] = x;
                    }
                };
                yield return Wait(1.6f);
                probe.each = null;
                float covered = Mathf.Abs(Pos.x - x0);
                Debug.Log($"[footfalls] move {move}: {covered:F1} m in {Time.time - t0:F1} s, footfalls {footfalls[0]}+{footfalls[1]}, planted feet moved {slid * 100f:F1} cm in all, {worst * 100f:F2} cm at most in a frame");
                Assert.GreaterOrEqual(footfalls[0], 2, $"move {move}: the left foot is set down at every step");
                Assert.GreaterOrEqual(footfalls[1], 2, $"move {move}: and the right");
                // (a foot the leg can no longer reach may slip HeroAnimator.FootSlip before it is lifted)
                Assert.Less(worst, 0.01f + HeroAnimator.FootSlip, $"move {move}: a planted foot stays put from frame to frame");
                Assert.Less(slid, (0.01f + HeroAnimator.FootSlip) * (footfalls[0] + footfalls[1]), $"move {move}: and through the whole footfall");
                Assert.Greater(covered, move < 0.5f ? 3f : 10f, "while he covers ground");
            }
            input.moveX = 0f;
        }

        [UnityTest]
        public IEnumerator StandingCrouchingCrawling_TheBodyLiesOnTheFloor_NotInItNorOverIt()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            yield return Wait(0.6f);
            Assert.AreEqual(0f, BodyBottom(), 0.025f, "standing: the soles on the floor (it stood 4 cm over it)");
            input.aimY = -1f;
            yield return Wait(0.6f);
            Assert.AreEqual(0f, BodyBottom(), 0.025f, "crouched on the floor");
            input.moveX = 1f;
            float lo = 9f, hi = -9f;
            yield return Wait(1.5f, () => { float b = BodyBottom(); lo = Mathf.Min(lo, b); hi = Mathf.Max(hi, b); });
            Assert.Greater(lo, -0.03f, "crawling: nothing through the floor");
            Assert.Less(hi, 0.04f, "crawling: always something on the floor (it rose up to 9 cm off it)");
        }

        /// <summary>The lowest of the feet's joints over his ground (m).</summary>
        float FeetLowest()
        {
            float y = 9f;
            foreach (var n in new[] { "Foot.L", "Foot.R", "Toe.L", "Toe.R" }) y = Mathf.Min(y, RigJoint.FindDeep(player.transform, n).position.y);
            return y - Pos.y;
        }

        [UnityTest]
        public IEnumerator StoppingFromARun_AtAnyPointOfTheStride_HeBrakesOnTheFloor()
        {
            // (the brake takes 2-3 frames: played out at a run, a stop in the run's flight left him a moment in the air)
            yield return StartAt(new Vector3(-40f, 0.05f, 0f));
            yield return Wait(0.6f);
            const float standing = 0f;   // (the floor: the drawn body on it)
            foreach (float phase in new[] { 0f, 0.25f, 0.5f, 0.75f })
            {
                yield return StartAt(new Vector3(-40f, 0.05f, 0f));
                input.moveX = 1f;
                yield return Wait(0.7f);
                yield return Until(() => Mathf.Abs(Mathf.DeltaAngle(mocap.GaitPhase * 360f, phase * 360f)) < 20f, 1f);
                input.moveX = 0f;
                // (The brake's first instants are still the run: he is set down within 0.08 s of the stop - the fault held
                // him in the run's flight for a quarter of a second. Looked at from 0.05 s on, the test stood or fell with
                // the frame time: at 7 ms frames its first look came at 0.051 s, his sole still 3.3 to 3.6 cm up and
                // coming down. And he is looked at as the frame is drawn, once its pose is solved.)
                float from = Time.time;
                yield return Wait(0.08f);
                float highest = 0f; string when = "";
                var probe = player.GetComponent<EndOfFrameProbe>();
                if (probe == null) probe = player.AddComponent<EndOfFrameProbe>();
                probe.each = () =>
                {
                    float h = BodyBottom() - standing;
                    if (h > highest) { highest = h; when = $"{Time.time - from:F3}s after, {mocap.Current} w{mocap.Weight:F2}, {Speed:F1} m/s, frame {Time.deltaTime * 1000f:F0} ms"; }
                };
                yield return Wait(0.3f);
                probe.each = null;
                Debug.Log($"[braking] stopped at {phase:F2} of the stride: the lowest of him {highest * 100f:F1} cm over the floor at the most ({when})");
                Assert.Less(highest, 0.03f, $"stopping at {phase:F2} of the stride: a foot stays on the floor as he brakes ({when})");
                Assert.Contains(HeroMocap.RunStop, new List<string>(played), "the last steps brake");
                yield return Wait(0.6f);
            }
        }

        [UnityTest]
        public IEnumerator TurningRoundAtARun_HeSkidsRound_AndRunsBack()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.moveX = 1f;
            yield return Wait(0.8f);
            input.moveX = -1f;
            yield return Wait(0.3f);
            Assert.Contains(HeroMocap.Turn, new List<string>(played), "the skid round");
            yield return Wait(0.6f);
            Assert.Less(controller.Velocity.x, -6f, "running back");
            Assert.AreEqual(-1, controller.BodyFacing, "facing back");
        }

        [UnityTest]
        public IEnumerator TheHair_KeepsItsStyle_LeansBackAtARun_AndSwingsRoundInATurn()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            SpringBones hair = null;
            foreach (var sb in player.GetComponents<SpringBones>()) if (sb.Prefix == "Hair.") hair = sb;
            Assert.IsNotNull(hair, "the hair's springs");
            int locks = hair.ChainCount;
            Assert.GreaterOrEqual(locks, 40, "a chain to every lock");
            // Every lock keeps its place in the hairstyle, whatever he does. (On soft springs with no limit they were
            // flung about by every step: some folded into the skull, some stood forward over the face - the head
            // changed its shape as he ran.)
            var combed = new Vector3[locks];   // each lock's direction (root to last joint) as it is combed, in the head's space
            var clear = new float[locks];      // how far its last joint stands off the middle of the skull, combed
            bool styled = false;
            float furthest = 0f;   // the furthest (degrees) a lock has turned from the way it is combed
            float sunk = 0f;       // the deepest (m) the end of a lock has been inside the skull (0.1 m round its middle; less, if it is combed closer)
            float back = 0f;       // how far back (-x) the locks point, on average
            Action look = () =>
            {
                Vector3 core = head.position + head.up * 0.11f;
                float sum = 0f;
                for (int c = 0; c < locks; c++)
                {
                    var bones = hair.ChainBones(c);
                    Vector3 end = bones[bones.Length - 1].position;
                    Vector3 along = (end - bones[0].position).normalized;
                    Vector3 inHead = head.InverseTransformDirection(along);
                    if (!styled) { combed[c] = inHead; clear[c] = Vector3.Distance(end, core); }
                    furthest = Mathf.Max(furthest, Vector3.Angle(combed[c], inHead));
                    sunk = Mathf.Max(sunk, Mathf.Min(clear[c], 0.1f) - Vector3.Distance(end, core));
                    sum -= along.x;
                }
                styled = true;
                back = sum / locks;
            };
            yield return Wait(0.5f, look);
            float standing = back;
            Assert.Less(furthest, 12f, "standing still the locks only sway");
            input.moveX = 1f;
            yield return Wait(1.3f, look);
            Assert.Greater(Speed, 6f, "at a run");
            Assert.Less(hair.ChainWind(0).x, -4f, "the wind of the run in his hair");
            Assert.Greater(back, standing + 0.08f, "the locks are swept back by it");
            input.moveX = -1f;
            yield return Wait(1.2f, look);
            Assert.Less(controller.Velocity.x, -6f, "running back");
            Assert.Greater(-back, 0.05f, "and swept the other way now");
            // a leap, a somersault and the landing shake them too
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.25f, look);
            input.jump = true;
            yield return Wait(0.5f, look);
            input.jumpHeld = false;
            yield return Until(() => controller.Motor.IsGrounded, 3f, look);
            input.moveX = 0f;
            yield return Wait(0.6f, look);
            Assert.Less(furthest, 80f, "no lock was ever thrown right over (they stood forward over the face)");
            // (a centimetre or two is the bones' aim: they are turned towards where the springs put the next joint)
            Assert.Less(sunk, 0.03f, "nor folded into the skull");
        }

        [UnityTest]
        public IEnumerator TheScarf_IsWoundRoundTheNeck_AndFallsAgainstTheBody_RunningJumpingAndInTheSomersault()
        {
            // the scarf as 3D cloth on the real hero: its body as capsules round his bones (VeilController), the wrap
            // round his neck, the loose cloth free in depth but never inside the body
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            var sim = veil.Simulation;
            var neck = RigJoint.FindDeep(player.transform, "Neck");
            float worstIn = 0f, worstWrap = 0f, zMin = 9f, zMax = -9f;
            string where = "";
            int frames = 0;
            var probe = player.AddComponent<EndOfFrameProbe>();
            probe.each = () =>
            {
                if (sim.Body.Count == 0) return;
                frames++;
                for (int i = 1; i < sim.Count; i++)
                {
                    var p = sim.Positions[i];
                    if (sim.IsWrapped(i))
                    {
                        worstWrap = Mathf.Max(worstWrap, Mathf.Abs(Vector3.Distance(p, sim.Positions[0]) - sim.Settings.neckRadius));
                        continue;
                    }
                    zMin = Mathf.Min(zMin, p.z - Pos.z); zMax = Mathf.Max(zMax, p.z - Pos.z);
                    foreach (var c in sim.Body)
                    {
                        float into = c.radius - Vector3.Distance(p, VeilSimulation.ClosestOnSegment(c.a, c.b, p));
                        if (into > worstIn) { worstIn = into; where = $"node {i} {into:F3} m into a body capsule (r {c.radius:F2}), {mocap.Current}"; }
                    }
                }
                // and its strands (VeilStrands): cloth of their own, off the body too
                var strands = veil.Strands;
                for (int s = 0; s < strands.Count; s++)
                    for (int j = 1; j < VeilStrands.Nodes; j++)
                    {
                        var p = strands.Positions[s][j];
                        foreach (var c in sim.Body)
                        {
                            float into = c.radius - Vector3.Distance(p, VeilSimulation.ClosestOnSegment(c.a, c.b, p));
                            if (into > worstIn) { worstIn = into; where = $"strand {s} node {j} {into:F3} m into a body capsule (r {c.radius:F2}), {mocap.Current}"; }
                        }
                    }
            };
            input.moveX = 1f; yield return Wait(0.8f);
            input.jump = true; input.jumpHeld = true; yield return Wait(0.25f);
            input.jump = true; yield return Wait(0.9f);   // the double jump's somersault: the scarf winds round him
            input.jumpHeld = false; input.moveX = -1f; yield return Wait(0.8f);
            input.moveX = 0f; yield return Wait(0.8f);
            probe.each = null;
            Debug.Log($"[3D scarf] {frames} frames: worst {where}; the wrap off the neck ring by {worstWrap:F3} m; the cloth's depth {zMin:F2}..{zMax:F2} m");
            Assert.Greater(frames, 50);
            Assert.IsNotNull(neck);
            Assert.Less(worstIn, 0.02f, "the loose cloth stays out of the body (within 2 cm)");
            Assert.Less(worstWrap, 0.01f, "the wound part lies round the neck");
            Assert.Greater(zMax - zMin, 0.1f, "the cloth moves in depth");
        }

        [UnityTest]
        public IEnumerator DoubleJump_Somersaults_AndLandsOnHisFeet()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            bool airJumped = false;
            controller.Motor.AirJumped += () => airJumped = true;
            input.jump = true; input.jumpHeld = true;
            yield return Until(() => controller.Velocity.y < 2f && !controller.Motor.IsGrounded, 1.5f);
            input.jump = true;
            float top = 0f;
            yield return Wait(0.3f, () => top = Mathf.Max(top, Pos.y));
            input.jumpHeld = false;
            yield return Until(() => controller.Motor.IsGrounded, 3f, () => top = Mathf.Max(top, Pos.y));
            Assert.IsTrue(airJumped);
            Assert.Contains(HeroMocap.Flip, new List<string>(played), "the somersault");
            Assert.Greater(top, 4.5f, "the second jump rises again");
            yield return Wait(1.6f);
            Assert.IsFalse(played.Contains(HeroMocap.LandRoll) || played.Contains(HeroMocap.HardLanding),
                "an ordinary double jump lands on its feet (no roll on the spot, no hard landing)");
            Assert.Greater(HeadHeight, 1.35f, "on his feet again");
        }

        [UnityTest]
        public IEnumerator DroppingAtARun_HeRollsOutOfIt_ForwardNotOnTheSpot()
        {
            yield return StartAt(new Vector3(DeckLeft + 2f, DeckTop + 0.05f, 0f));
            input.moveX = -0.6f;
            yield return Until(() => !controller.Motor.IsGrounded, 2f);
            yield return Until(() => controller.Motor.IsGrounded, 3f);
            input.moveX = 0f;   // the keys let go as he lands: the roll still carries him
            yield return null;
            Assert.IsTrue(controller.Motor.IsRolling, "a 10 m drop at a run: he rolls out of it");
            float from = Pos.x, lowest = 9f;
            yield return Until(() => !controller.Motor.IsRolling, 2f, () => lowest = Mathf.Min(lowest, HeadHeight));
            Assert.Contains(HeroMocap.LandRoll, new List<string>(played));
            Assert.Greater(from - Pos.x, 1.2f, "the roll carries him on (the way he came)");
            Assert.Less(lowest, 0.9f, "he goes down into the roll");
            yield return Wait(0.5f);
            Assert.Greater(HeadHeight, 1.35f, "and comes up standing");
        }

        /// <summary>A round of the moves: running both ways, jumps and a somersault, the crouch and a crawl, a slide,
        /// blows of the sword and the whip, a slide down a tall wall (one the test puts beyond the ring).</summary>
        IEnumerator MoveRound()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.moveX = 1f; yield return Wait(0.6f);
            input.jump = true; input.jumpHeld = true; yield return Wait(0.25f);
            input.jump = true; yield return Wait(0.6f);   // the double jump: the somersault
            input.jumpHeld = false; input.moveX = -1f; yield return Wait(0.6f);
            input.moveX = 0f; input.aimY = -1f; yield return Wait(0.4f);
            input.moveX = 1f; yield return Wait(0.4f);   // crawling
            input.dash = true; yield return Wait(0.5f);   // a slide
            input.aimY = 0f; input.moveX = 0f; yield return Wait(0.3f);
            yield return Chain(VeilForm.Sword, VeilForm.Sword);
            input.cast = VeilForm.Whip; yield return Wait(0.8f);
            // a slide down the tall wall: jump at it and keep pushing into it
            yield return StartAt(new Vector3(TallWall - 1.5f, 0.05f, 0f));
            input.moveX = 1f; input.jump = true; input.jumpHeld = true;
            yield return Until(() => controller.Motor.State == MotorState.WallSlide, 2f);
            input.jumpHeld = false; yield return Wait(0.8f);
            input.moveX = 0f; yield return Wait(0.3f);
        }

        const float TallWall = 60f;
   // the face of the wall the garbage test slides down

        /// <summary>
        /// The managed memory allocated under each of the hero's profiler markers (Perf), frame by frame as the profiler
        /// records it - exact bytes, the sum over every frame read.
        /// </summary>
        sealed class GarbageMeter
        {
            public readonly Dictionary<string, double> Bytes = new Dictionary<string, double>();
            /// <summary>In how many frames each marker allocated anything.</summary>
            public readonly Dictionary<string, int> Frames = new Dictionary<string, int>();
            int read = -1;

            public void Start()
            {
                UnityEditorInternal.ProfilerDriver.ClearAllFrames();
                UnityEditorInternal.ProfilerDriver.memoryRecordMode = UnityEditorInternal.ProfilerMemoryRecordMode.None;
                UnityEditorInternal.ProfilerDriver.enabled = true;
                UnityEngine.Profiling.Profiler.enabled = true;
                read = -1;
            }

            /// <summary>Reads the frames recorded since the last call (the profiler keeps only the last few hundred).</summary>
            public void ReadNew()
            {
                int last = UnityEditorInternal.ProfilerDriver.lastFrameIndex;
                for (int f = Mathf.Max(read + 1, UnityEditorInternal.ProfilerDriver.firstFrameIndex); f < last; f++)
                {
                    using (var view = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(f, 0,
                               UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.Default, UnityEditor.Profiling.HierarchyFrameDataView.columnGcMemory, false))
                    {
                        if (view == null || !view.valid) continue;
                        Walk(view, view.GetRootItemID());
                    }
                    read = f;
                }
                // Read, the frames go: the editor's profiler keeps every frame it records when its window isn't open, and
                // at hundreds of frames a second the test took tens of gigabytes until the editor stopped responding.
                UnityEditorInternal.ProfilerDriver.ClearAllFrames();
            }

            void Walk(UnityEditor.Profiling.HierarchyFrameDataView view, int id)
            {
                var children = new List<int>();
                view.GetItemChildren(id, children);
                foreach (var c in children)
                {
                    string name = view.GetItemName(c);
                    if (name.StartsWith("CV."))
                    {
                        Bytes.TryGetValue(name, out double v);
                        double here = view.GetItemColumnDataAsDouble(c, UnityEditor.Profiling.HierarchyFrameDataView.columnGcMemory);
                        Bytes[name] = v + here;
                        Frames.TryGetValue(name, out int k);
                        Frames[name] = k + (here > 0 ? 1 : 0);
                    }
                    Walk(view, c);
                }
            }

            public void Stop()
            {
                ReadNew();
                UnityEditorInternal.ProfilerDriver.enabled = false;
            }

            public double Of(Perf.Id id) => Bytes.TryGetValue(Perf.Names[(int)id], out double v) ? v : 0;
        }

        [UnityTest]
        public IEnumerator TheHero_AllocatesNoGarbage_FrameByFrame()
        {
            // The first round warms up (a clip, a move, a path met for the first time may allocate once), the second is
            // measured: each part of the hero must allocate nothing - every byte is garbage the collector must clear
            // later, in a pause. (It was kilobytes a frame: new arrays for every key of a blow's choreography - hundreds
            // of kilobytes a round of blows - a copy of the bones each frame in the motion capture, an array of the two
            // arms and a search by name for the fingers sliding down a wall, an array of the two eyes.)
            Box("tall wall", new Vector3(TallWall + 2f, 8f, 0f), new Vector3(4f, 16f, 4f));
            yield return MoveRound();
            var meter = new GarbageMeter();
            meter.Start();
            bool slid = false, struck = false;
            var probe = player.AddComponent<EndOfFrameProbe>();
            int frames = 0;
            probe.each = () =>
            {
                slid |= controller.Motor.State == MotorState.WallSlide;
                struck |= veil.IsAttacking;
                if (++frames % 60 == 0) meter.ReadNew();
            };
            yield return MoveRound();
            probe.each = null;
            meter.Stop();
            var sb = new System.Text.StringBuilder($"[garbage] a round of the moves ({frames} frames):");
            foreach (var kv in meter.Bytes) sb.Append($" {kv.Key} {kv.Value:F0} B in {meter.Frames[kv.Key]} frames;");
            Debug.Log(sb.ToString());
            Assert.IsTrue(slid, "the round slid down the wall (its brace was measured)");
            Assert.IsTrue(struck, "and struck blows");
            Assert.Greater(meter.Bytes.Count, 5, "the profiler saw the hero's markers");
            foreach (var id in new[] { Perf.Id.Player, Perf.Id.Animator, Perf.Id.TouchUp, Perf.Id.Springs, Perf.Id.Face, Perf.Id.Veil, Perf.Id.VeilDraw })
                Assert.AreEqual(0, meter.Of(id), $"{Perf.Names[(int)id]}: no garbage frame by frame");
        }

        [UnityTest]
        public IEnumerator DroppingStandingStill_IsAHardLanding_NoRoll()
        {
            yield return StartAt(new Vector3(DeckLeft - 2f, DeckTop + 0.05f, 0f));   // in the air beside the deck
            yield return Until(() => controller.Motor.IsGrounded, 3f);
            yield return null;
            Assert.IsFalse(controller.Motor.IsRolling);
            Assert.GreaterOrEqual(controller.Motor.LastFallHeight, 9f);
            yield return Wait(0.3f);
            Assert.Contains(HeroMocap.HardLanding, new List<string>(played), "the knees take it");
        }

        [UnityTest]
        public IEnumerator AtABlockHigherThanAJump_HeCatchesTheLip_AndClimbsUp()
        {
            yield return StartAt(new Vector3(LedgeRight + 3.5f, 0.05f, 0f));
            input.moveX = -0.6f;
            yield return Wait(0.3f);
            input.jump = true; input.jumpHeld = true;
            yield return Until(() => controller.Motor.State == MotorState.LedgeHang, 2f);
            input.jumpHeld = false; input.moveX = 0f;
            Assert.AreEqual(MotorState.LedgeHang, controller.Motor.State, "caught the lip");
            yield return Wait(0.6f);
            Assert.IsTrue(played.Contains(HeroMocap.HangCatch) || played.Contains(HeroMocap.HangIdle), "the captured hang");
            Assert.AreEqual(LedgeTop, handL.position.y, 0.3f, "the left hand on the lip");
            Assert.AreEqual(LedgeTop, handR.position.y, 0.3f, "the right hand on the lip");
            input.aimY = 1f;
            yield return Until(() => controller.Motor.State == MotorState.Normal && controller.Motor.IsGrounded && Pos.y > LedgeTop - 0.2f, 3f);
            input.aimY = 0f;
            Assert.Contains(HeroMocap.Mantle, new List<string>(played), "the captured mantle");
            Assert.AreEqual(LedgeTop, Pos.y, 0.1f, "standing on top");
        }

        [UnityTest]
        public IEnumerator Crouched_HeCrawlsIntoALowTunnel_WithoutStickingAtItsMouth()
        {
            yield return StartAt(new Vector3(TunnelLeft - 2.5f, 0.05f, 0f));
            input.aimY = -1f;
            yield return Wait(0.4f);
            Assert.IsTrue(controller.Motor.IsCrouching);
            Assert.Less(HeadHeight, 1.15f, "crouched low");
            input.moveX = 1f;
            yield return Until(() => Pos.x > TunnelLeft - 1f, 2f);
            float t0 = Time.time, highest = 0f;
            yield return Until(() => Pos.x > TunnelLeft + 1.5f, 3f, () => { if (Pos.x > TunnelLeft - 0.3f) highest = Mathf.Max(highest, BodyTop()); });
            Assert.Greater(Pos.x, TunnelLeft + 1.5f, "in under the tunnel");
            Assert.Less(Time.time - t0, 1.6f, "2.5 m at a crawl - not stuck at the mouth");
            Assert.Less(highest, TunnelBottom - 0.03f, "under the roof, his hair and all (not through it)");
            input.moveX = 0f;
            float still = 0f;
            yield return Wait(0.8f, () => still = Mathf.Max(still, BodyTop()));
            Assert.Less(still, TunnelBottom - 0.03f, "crouched still in the tunnel, his hair under the roof");
            input.aimY = 0f;
            yield return Wait(0.5f);
            Assert.IsTrue(controller.Motor.IsCrouching, "no room to stand: still crouched");
        }

        [UnityTest]
        public IEnumerator ASlideFromARun_GoesStraightIntoTheLowTunnel_LowAllTheWay()
        {
            yield return StartAt(new Vector3(TunnelLeft - 9f, 0.05f, 0f));
            input.moveX = 1f;
            yield return Wait(0.6f);
            bool slid = false;
            controller.Motor.Slid += () => slid = true;
            input.aimY = -1f; input.dash = true;
            yield return Until(() => slid, 0.5f);
            Assert.IsTrue(slid, "down + dash: a slide");
            float t0 = Time.time, highest = 0f, lowest = 9f, rise = 0f, sunk = 9f;
            yield return Until(() => Pos.x > TunnelLeft + 1.5f, 3f, () =>
            {
                float h = HeadHeight;
                if (controller.Motor.IsSliding && Time.time - t0 > 0.05f) sunk = Mathf.Min(sunk, BodyBottom());
                if (Pos.x > TunnelLeft - 0.3f) highest = Mathf.Max(highest, BodyTop());   // under the roof, hair and all
                if (Time.time - t0 > 0.15f && controller.Motor.IsSliding) { lowest = Mathf.Min(lowest, h); rise = Mathf.Max(rise, h - lowest); }
            });
            Assert.Contains(HeroMocap.Slide, new List<string>(played), "the captured slide");
            Assert.Greater(Pos.x, TunnelLeft + 1.5f, "into the tunnel");
            Assert.Less(Time.time - t0, 2f, "the slide doesn't stop dead at the mouth");
            Assert.Less(rise, 0.2f, "once down the slide stays down: the body doesn't get up in it");
            Assert.Greater(sunk, -0.03f, "sliding, the leading foot doesn't go through the floor (it sank 4-17 cm)");
            Assert.Less(highest, TunnelBottom - 0.03f, "under the roof, his hair and all (not through it)");
        }

        [UnityTest]
        public IEnumerator Dash_ABurstOfSpeed_ThenHeRunsOn()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.moveX = 1f;
            yield return Wait(0.4f);
            float fastest = 0f;
            input.dash = true;
            yield return Wait(0.3f, () => fastest = Mathf.Max(fastest, Speed));
            Assert.Greater(fastest, 15f, "the dash");
            Assert.Contains(HeroMocap.Dash, new List<string>(played));
            yield return Wait(0.4f);
            Assert.AreEqual(8f, Speed, 0.5f, "running on");
        }

        // --- fighting ----------------------------------------------------------------------------------------

        [UnityTest]
        // The user: "meč má tři různé oblouky: shora dopředu, zespodu nahoru a jako třetí otočku kolem sebe ... nepřítel
        // odletí ve směru oblouku a po třetím seku padne". (Until v0.199: sword, sword, spear as one chain.)
        public IEnumerator ThreeCutsOnAWraith_DownUpAndRound_TheFinisherThrowsItAndFloorsIt()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            var w = SpawnWraith(new Vector3(-10.7f, 0f, 0f), 10f);
            w.Health.SetMax(10f); w.Health.Restore();
            yield return Wait(0.3f);
            var hits = new List<float>();
            var steps = new List<int>();
            float highest = 0f;
            bool floors = false;
            player.GetComponent<VeilCombat>().Hit += (t, d) =>
            {
                hits.Add(d.amount);
                if (d.floors) { floors = true; highest = d.knockback.y; }
            };
            veil.ComboBlow += b => steps.Add(b.step);
            float x0 = w.transform.position.x, floored = 0f;
            yield return Chain(VeilForm.Sword, VeilForm.Sword, VeilForm.Sword);
            // (how long it lies over on the ground, down: until v0.199.1 it got up just as it landed - it lay over only
            // while in the air)
            float lying = 0f;
            yield return Wait(1.6f, () =>
            {
                if (w == null) return;
                floored = Mathf.Max(floored, w.Floored);
                if (w.Lift <= 0f && w.Floored > 0.9f) lying += Time.deltaTime;
            });
            Debug.Log($"[chain] steps {string.Join(",", steps)}, hits {string.Join(",", hits)}, thrown {(w != null ? w.transform.position.x - x0 : 0f):F2} m, up {highest:F2} m/s, floored {floored:F2}, lying {lying:F2} s");
            Assert.AreEqual(new List<int> { 0, 1, 2 }, steps, "one chain of three cuts");
            Assert.AreEqual(3, hits.Count, "every blow of the combo lands");
            Assert.Greater(hits[2], hits[0] * 1.4f, "the finisher hits hardest");
            Assert.IsTrue(played.Contains(HeroMocap.SlashA) && played.Contains(HeroMocap.SlashB) && played.Contains(HeroMocap.SlashC), "three different cuts");
            Assert.IsTrue(w != null && !w.Health.IsDead, "it lives through it (10 of health)");
            Assert.Greater(w.transform.position.x - x0, 1.2f, "thrown off along the cut");
            Assert.IsTrue(floors, "the finisher floors it");
            Assert.Greater(highest, 3f, "thrown up");
            Assert.Greater(floored, 0.9f, "and lying on the floor");
            Assert.Greater(lying, 0.6f, "it lies there a while once it is down");
        }

        // Between blows the sword is held low, its point diagonally down and ahead (the concept) - not laid level at the
        // foe like a stick.
        [UnityTest]
        public IEnumerator BetweenCuts_TheSwordIsHeldLow_ItsPointDownAndAhead()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.cast = VeilForm.Sword;
            yield return Until(() => veil.IsAttacking, 2f);
            yield return Until(() => veil.AttackProgress < 0f, 2f);
            var log = new System.Text.StringBuilder();
            float most = -999f, least = 999f, end = Time.time + 0.2f;
            while (Time.time < end && veil.ShapeForm == VeilForm.Sword)
            {
                float a = WeaponPitch();
                most = Mathf.Max(most, a); least = Mathf.Min(least, a);
                log.Append($"{a:F0} ");
                yield return null;
            }
            Debug.Log($"[guard] {log}");
            Assert.Less(most, -15f, "the point is held down, not level at the foe");
            Assert.Greater(least, -80f, "and ahead, not hanging");
        }

        // The cut ends in a deep held lunge (the reference): the head goes well down and stays down a moment.
        [UnityTest]
        public IEnumerator TheSwordsCut_EndsInADeepHeldLunge()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            yield return Wait(0.3f);
            float standing = head.position.y - Pos.y;
            input.cast = VeilForm.Sword;
            yield return Until(() => veil.IsAttacking, 2f);
            float low = 9f, lowFor = 0f;
            while (veil.IsAttacking)
            {
                float h = head.position.y - Pos.y;
                low = Mathf.Min(low, h);
                if (h < standing - 0.15f) lowFor += Time.deltaTime;
                yield return null;
            }
            Debug.Log($"[lunge] head {standing:F2} m standing, {low:F2} m at the lowest, {lowFor:F2} s down");
            Assert.Less(low, standing - 0.2f, "the head goes well down into the lunge");
            Assert.Greater(lowFor, 0.12f, "and is held there a moment");
        }

        [UnityTest]
        public IEnumerator TheSwordsCut_SweepsThroughDepth_WoundUpBehindHim_FollowingThroughInFront()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            float behind = -9f, inFront = 9f, firstFront = -1f, lastBehind = -1f;
            input.cast = VeilForm.Sword;
            yield return Until(() => veil.IsAttacking, 2f);
            var sim = veil.Simulation;
            while (veil.IsAttacking)
            {
                // the blade's tip against the hand's own depth, as the cut runs
                float tip = sim.Positions[sim.Count - 1].z - sim.WeaponPivot.z;
                float t = veil.AttackProgress;
                if (tip > 0.3f) lastBehind = t;
                if (tip < -0.3f && firstFront < 0f) firstFront = t;
                behind = Mathf.Max(behind, tip); inFront = Mathf.Min(inFront, tip);
                yield return null;
            }
            Assert.Greater(behind, 0.3f, "wound up with its point behind the hero");
            Assert.Less(inFront, -0.3f, "following through in front of him");
            Assert.Less(lastBehind, firstFront, "behind first, then through the picture, then in front");
        }

        [UnityTest]
        public IEnumerator TheWeapon_IsHeldInThePalm_InDepthToo()
        {
            // (it stood a fixed 0.3 m before the neck: up to 0.36 m off the real palm - from the side it looked held,
            // from three-quarters the sword started at his waist and the spear ran through his body)
            foreach (var form in new[] { VeilForm.Sword, VeilForm.Spear, VeilForm.Whip })
            {
                yield return StartAt(new Vector3(-12f, 0.05f, 0f));
                yield return Wait(0.6f);   // the last blow's recovery
                veil.Charge.Restore();
                input.cast = form;
                yield return Until(() => veil.IsAttacking, 2f);
                var sim = veil.Simulation;
                float worst = 0f;
                int measured = 0;
                while (veil.IsAttacking)
                {
                    if (veil.TransformProgress > 0.95f)
                    {
                        Vector3 palm = VeilController.PalmPoint(veil.Hand);
                        // the bit of the weapon nearest the palm in the picture
                        int near = -1; float best = 9f;
                        for (int i = Mathf.CeilToInt(veil.HandFraction * (sim.Count - 1)) - 2; i < sim.Count; i++)
                        {
                            if (i < 0) continue;
                            float d = Vector2.Distance(sim.Positions[i], palm);
                            if (d < best) { best = d; near = i; }
                        }
                        if (near >= 0 && best < 0.25f)
                        {
                            float want = VeilSimulation.WeaponPlaneFor(palm.z, veil.Anchor.position.z);
                            worst = Mathf.Max(worst, Mathf.Abs(sim.Positions[near].z - want));
                            measured++;
                        }
                    }
                    yield return null;
                }
                Assert.Greater(measured, 5, $"{form}: the weapon passes through the fist");
                Assert.Less(worst, 0.08f, $"{form}: held in the palm's depth, not a fixed way in front of the body");
            }
            Assert.AreEqual(-0.285f, VeilSimulation.WeaponPlaneFor(-0.3f, 0f), 1e-5f, "just behind the fingers");
            Assert.AreEqual(VeilSimulation.WeaponBehindNeck, VeilSimulation.WeaponPlaneFor(0.4f, 0f), 1e-5f, "a hand drawn back behind him: the weapon stays clear of the torso");
        }

        [UnityTest]
        public IEnumerator Whip_TwoLashes_TheSecondLow()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            yield return Chain(VeilForm.Whip, VeilForm.Whip);
            Assert.IsTrue(played.Contains(HeroMocap.WhipA) && played.Contains(HeroMocap.WhipB), "two lashes");
            Assert.AreEqual(1, veil.Combo.Current.step);
            Assert.IsNull(veil.Latched, "no ring near: a blow, not a grapple");
        }

        // The user: "asi ho necháváme moc volný při animaci, chápeme, že by pohyb měl být vždycky stejný", and then "aby
        // pohyby z ran byly vždy stejné". A lash struck standing (at two moments of the whip's idle ripple), running, in a
        // leap and out of a somersault goes the same way about his body to a couple of centimetres, wind-up and all: the
        // arm is set onto its written way (VeilWhipGrip), the lash is its own shape from its first frame.
        [UnityTest]
        public IEnumerator TheWhip_LashesTheSameWay_EveryTime()
        {
            // (frames of a fixed length: the blows are sampled at the same moments of their progress - the tip flies at
            // up to 40 m/s, a frame apart it is a metre apart)
            Time.captureFramerate = 60;
            string[] ways = { "standing", "standing later", "running", "in a leap", "out of a somersault" };
            var paths = new List<List<(float t, Vector2 tip)>>();
            foreach (var way in ways)
            {
                yield return StartAt(new Vector3(-12f, 0.05f, 0f));
                for (int f = 0; f < (way == "standing later" ? 94 : 72); f++) yield return null;
                if (way == "running") { input.moveX = 1f; for (int f = 0; f < 24; f++) yield return null; }
                if (way == "in a leap" || way == "out of a somersault")
                {
                    input.jump = true; input.jumpHeld = true;
                    for (int f = 0; f < 8; f++) yield return null;
                    if (way == "out of a somersault") { input.jump = true; for (int f = 0; f < 8; f++) yield return null; }
                }
                var path = new List<(float, Vector2)>();
                input.cast = VeilForm.Whip;
                for (int f = 0; f < 60; f++)
                {
                    // (at the frame's end, the veil stepped: before it the body has already risen with the leap, the
                    // lash not yet - 0.13 m a frame apart)
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    float t = veil.AttackProgress;
                    // (from the third frame: over the first two the cloth is taken onto the lash - VeilController.WhipTakenUpBy)
                    Assert.Less(VeilController.WhipTakenUpBy, 0.1f, "the lash on its line before the third frame");
                    if (t < 0.1f || t > 0.66f) continue;
                    var p = veil.Simulation.Positions;
                    Vector2 tip = p[veil.Simulation.Count - 1] - veil.Anchor.position;   // (about his body: the knot at his neck)
                    tip.x *= veil.Facing;
                    path.Add((t, tip));
                }
                paths.Add(path);
                input.moveX = 0f; input.jumpHeld = false;
                for (int f = 0; f < 36; f++) yield return null;
            }
            Time.captureFramerate = 0;
            for (int w = 1; w < ways.Length; w++)
            {
                int k = Mathf.Min(paths[0].Count, paths[w].Count);
                Assert.GreaterOrEqual(k, 15, $"the lash {ways[w]} was sampled through the blow");
                float worst = 0f, worstAt = 0f;
                for (int i = 0; i < k; i++)
                {
                    Assert.AreEqual(paths[0][i].t, paths[w][i].t, 1e-3f, "the same moments of the blows");
                    float d = Vector2.Distance(paths[0][i].tip, paths[w][i].tip);
                    if (d > worst) { worst = d; worstAt = paths[0][i].t; }
                }
                var each = new System.Text.StringBuilder();
                for (int i = 0; i < k; i++) each.Append($" {paths[0][i].t:F2}:{Vector2.Distance(paths[0][i].tip, paths[w][i].tip):F2}");
                Debug.Log($"[whip same] {ways[w]}: {k} samples, the most its tip parts from the standing lash's: {worst:F2} m at {worstAt:F2} ({each})");
                Assert.Less(worst, 0.05f, $"the lash {ways[w]} is the standing one, wind-up and all");
            }
        }

        // The user: "to pole nad hlavou je malé, bič má být přece zbraň na větší vzdálenost než meč". Aimed up, the lash
        // sweeps an arc over him its whole length out: from behind him, 3 m and more over his head, to up before him.
        [UnityTest]
        public IEnumerator TheWhipAimedUp_ReachesFarOverHisHead()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            yield return Wait(0.5f);
            input.aimY = 1f;
            input.cast = VeilForm.Whip;
            float high = 0f, behind = 0f, ahead = 0f;
            yield return Until(() => veil.AttackProgress >= 0.7f, 2f, () =>
            {
                if (veil.AttackProgress < VeilWeaponPose.WhipWoundAt) return;
                Vector2 tip = veil.Simulation.Positions[veil.Simulation.Count - 1] - veil.Anchor.position;
                tip.x *= veil.Facing;
                high = Mathf.Max(high, tip.y);
                behind = Mathf.Min(behind, tip.x);
                ahead = Mathf.Max(ahead, tip.x);
            });
            input.aimY = 0f;
            Debug.Log($"[whip up] the tip rose {high:F2} m over his neck, from {behind:F2} m behind to {ahead:F2} m ahead");
            Assert.Greater(high, 3f, "far over his head: the whole lash out");
            Assert.Less(behind, -2f, "from behind him");
            // (then "nemůže to být až takový půlkruh": it stops up before him, not swept down to the level - so it
            // reaches less far ahead than the 2.5 m of v0.209)
            Assert.Greater(ahead, 2f, "to before him");
        }

        // The user: "ještě horší je to, když zavolám útok během kotoulu ... doanimovat postavu, aby se narovnala, a pak
        // provedla útok? Tím by se nestávalo, že útočí hlavou dolů."
        [UnityTest]
        public IEnumerator ABlowInTheSomersault_CutsItShort_HeStrikesUpright()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.3f);
            input.jump = true;
            yield return Until(() => controller.FlipProgress > 0.3f, 1f);
            Assert.Greater(controller.FlipProgress, 0.3f, "turning over in the somersault");
            input.cast = VeilForm.Whip;
            yield return Wait(PlayerController.StraightenTime + 0.05f);
            Assert.Less(controller.FlipProgress, 0f, "the press cut the somersault short");
            Assert.AreEqual(0f, controller.StraightenAngle, 1e-3f, "upright within a few frames");
            float worst = 0f;
            yield return Until(() => veil.AttackProgress >= 0.9f, 2f, () =>
            {
                if (!veil.IsAttacking) return;
                worst = Mathf.Max(worst, Mathf.Abs(Mathf.DeltaAngle(0f, controller.StraightenAngle)));
                Assert.Less(controller.FlipProgress, 0f, "no somersault through the blow");
            });
            input.jumpHeld = false;
            Assert.Less(worst, 1f, "the lash is struck upright, not head down");
        }

        [UnityTest]
        public IEnumerator Bow_LoosedOnThePress_ThenOverheadFromTheSpot()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.held = VeilForm.Bow; input.cast = VeilForm.Bow;   // (held: it looses all the same)
            yield return Wait(0.6f);
            Assert.IsFalse(veil.Drawing, "not held drawn");
            Assert.Contains(HeroMocap.BowAim, new List<string>(playedUpper), "the string hand draws");
            var arrows = Object.FindObjectsByType<VeilArrow>(FindObjectsSortMode.None);
            Assert.AreEqual(1, arrows.Length, "loosed on the press, the key still held");
            input.held = null;
            Assert.Greater(arrows[0].Velocity.x, 5f, "ahead");
            Object.Destroy(arrows[0].gameObject);
            yield return Wait(0.8f);
            input.stand = true; input.aimY = 1f;
            yield return Wait(0.1f);
            float x = Pos.x;
            input.cast = VeilForm.Bow;
            yield return Wait(0.6f);
            arrows = Object.FindObjectsByType<VeilArrow>(FindObjectsSortMode.None);
            Assert.AreEqual(1, arrows.Length);
            Assert.Greater(arrows[0].Velocity.y, Mathf.Abs(arrows[0].Velocity.x), "overhead");
            Assert.AreEqual(x, Pos.x, 0.05f, "planted: he doesn't step");
        }

        [UnityTest]
        public IEnumerator Shield_RaisedWhileHeld_MeltsBackOnRelease()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.held = VeilForm.Shield; input.cast = VeilForm.Shield;
            yield return Wait(0.8f);
            Assert.AreEqual(VeilForm.Shield, veil.Form);
            Assert.AreEqual(VeilForm.Shield, veil.ShapeForm);
            Assert.Greater(veil.TransformProgress, 0.9f, "the ring formed");
            input.held = null;
            yield return Wait(1.2f);
            Assert.AreEqual(VeilForm.Flow, veil.Form, "back to the scarf");
        }

        [UnityTest]
        public IEnumerator BlowsAimedUp_CutAboveTheHead_AndDownFromALeap_UnderTheFeet()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            foreach (var form in new[] { VeilForm.Sword, VeilForm.Spear })
            {
                input.aimY = 1f;
                yield return Wait(0.15f);
                input.cast = form;
                float over = -9f;
                yield return Until(() => veil.AttackProgress >= 0.9f, 2f,
                    () => { if (veil.AttackProgress > 0.3f && veil.AttackProgress < 0.7f) over = Mathf.Max(over, veil.Hand.position.y - head.position.y); });
                Assert.Greater(over, 0.1f, $"{form} aimed up: the weapon hand goes up above the head");
                input.aimY = 0f;
                yield return Wait(1f);
            }
            // a strike under the feet from a leap
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.25f);
            input.aimY = -1f; input.cast = VeilForm.Sword;
            yield return Until(() => controller.Motor.IsGrounded && controller.Velocity.y <= 0f, 2f);
            input.aimY = 0f; input.jumpHeld = false;
            Assert.Contains(HeroMocap.DownStrike, new List<string>(played), "the strike under the feet");
        }

        [UnityTest]
        public IEnumerator StrikingUp_HeLooksAlongTheBlow_AndLeansBackIntoIt_TheWeaponGoingWhereItWent()
        {
            // Cutting and thrusting over his head he looked ahead, even down (the poses nodded the head some 16 degrees:
            // over the body's own motion it looked 5 to 31 degrees under the level), the trunk upright. Now the head goes
            // back to look along the blow and the trunk goes back into it - and the weapon goes where it went.
            var anim = player.GetComponent<HeroAnimator>();
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            // (frames of a fixed length: the whip's blow is a tenth of a second at the top - a stall in a long run of
            // tests left it two frames there, or none)
            Time.captureFramerate = 60;
            yield return Wait(0.5f);
            float restLook = anim.LookPitch, restLean = anim.TrunkLean;
            Assert.That(restLook, Is.InRange(-25f, 10f), "standing he looks ahead");
            Assert.That(restLean, Is.InRange(-8f, 8f), "and stands upright");
            foreach (var form in new[] { VeilForm.Sword, VeilForm.Spear, VeilForm.Whip })
            {
                var look = new float[2]; var lean = new float[2]; var weapon = new float[2];
                for (int on = 0; on < 2; on++)
                {
                    anim.EyesOnTheBlow = on == 1;
                    input.aimY = 1f;
                    yield return Wait(0.15f);
                    input.cast = form;
                    float hi = -99f, back = 99f, x = 0f, y = 0f; int n = 0;
                    yield return Until(() => veil.AttackProgress >= 0.95f, 2f, () =>
                    {
                        float t = veil.AttackProgress;
                        if (t < 0.55f || t > 0.75f) return;
                        hi = Mathf.Max(hi, anim.LookPitch); back = Mathf.Min(back, anim.TrunkLean);
                        float w = WeaponPitch() * Mathf.Deg2Rad;
                        x += Mathf.Cos(w); y += Mathf.Sin(w); n++;
                    });
                    input.aimY = 0f;
                    Assert.Greater(n, 2, $"{form}: the blow was seen");
                    look[on] = hi; lean[on] = back; weapon[on] = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
                    yield return Wait(1.5f);
                }
                Debug.Log($"[eyes on the blow] {form} up: look {look[0]:F0} -> {look[1]:F0}, trunk {lean[0]:F0} -> {lean[1]:F0}, weapon {weapon[0]:F0} -> {weapon[1]:F0}");
                Assert.Less(look[0], 25f, $"{form}: (left to the pose he does not look up at it)");
                Assert.Greater(look[1], 45f, $"{form}: striking straight up he looks up along the blow");
                Assert.Less(look[1], 80f, $"{form}: as far as a neck goes - the head is not laid on his back");
                Assert.Less(lean[1], -5f, $"{form}: the trunk goes back into it");
                Assert.Less(lean[1], lean[0] - 3f, $"{form}: further than the pose had it");
                Assert.Greater(lean[1], -20f, $"{form}: a lean, not a fall");
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(weapon[0], weapon[1])), form == VeilForm.Whip ? 25f : 8f, $"{form}: the weapon goes where it went");
            }
            anim.EyesOnTheBlow = true;
            Assert.AreEqual(restLook, anim.LookPitch, 6f, "after it he looks ahead again");
            Assert.AreEqual(restLean, anim.TrunkLean, 3f, "and stands as he stood: nothing of the turn stays in the bones");

            // the bow drawn at the sky: he looks along the arrow, standing upright (an archer does not lean back)
            input.stand = true; input.aimY = 1f;
            yield return Wait(0.1f);
            input.cast = VeilForm.Bow;
            float lookUp = -99f, leanMin = 99f, leanMax = -99f;
            float shotEnd = Time.time + 0.6f;
            while (Time.time < shotEnd)
            {
                yield return null;
                if (veil.IsAttacking && veil.AttackProgress > 0.2f && veil.AttackProgress < 0.45f)
                {
                    lookUp = Mathf.Max(lookUp, anim.LookPitch);
                    leanMin = Mathf.Min(leanMin, anim.TrunkLean); leanMax = Mathf.Max(leanMax, anim.TrunkLean);
                }
            }
            Assert.Greater(lookUp, 35f, "the bow loosed overhead: he looks up along the arrow");
            Assert.That(leanMin, Is.GreaterThan(-8f), "upright under the bow");
            Assert.That(leanMax, Is.LessThan(8f), "upright under the bow");
            yield return Wait(0.3f);
            foreach (var a in Object.FindObjectsByType<VeilArrow>(FindObjectsSortMode.None)) Object.Destroy(a.gameObject);
            input.stand = false; input.aimY = 0f;
            yield return Wait(1.2f);

            // turned the other way it is the same
            input.moveX = -1f;
            yield return Wait(0.2f);
            input.moveX = 0f;
            yield return Wait(0.9f);
            Assert.AreEqual(-1, controller.BodyFacing, "facing back");
            input.aimY = 1f;
            yield return Wait(0.15f);
            input.cast = VeilForm.Spear;
            float hiBack = -99f, leanBack = 99f;
            yield return Until(() => veil.AttackProgress >= 0.95f, 2f, () =>
            {
                float t = veil.AttackProgress;
                if (t < 0.55f || t > 0.75f) return;
                hiBack = Mathf.Max(hiBack, anim.LookPitch); leanBack = Mathf.Min(leanBack, anim.TrunkLean);
            });
            input.aimY = 0f;
            Assert.Greater(hiBack, 45f, "facing back: he looks up along the spear");
            Assert.Less(leanBack, -4f, "facing back: the trunk goes back (not forward)");
            yield return Wait(1.5f);

            // and a strike under his feet from a leap: he looks down at it
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.25f);
            input.aimY = -1f; input.cast = VeilForm.Sword;
            float lo = 99f;
            yield return Until(() => controller.Motor.IsGrounded && controller.Velocity.y <= 0f, 2f,
                () => { if (veil.AttackProgress > 0.5f && veil.AttackProgress < 0.9f) lo = Mathf.Min(lo, anim.LookPitch); });
            input.aimY = 0f; input.jumpHeld = false;
            Debug.Log($"[eyes on the blow] bow and the spear facing back {hiBack:F0} (trunk {leanBack:F0}), the strike under the feet {lo:F0}");
            Assert.Less(lo, -50f, "striking under his feet he looks down at it");
        }

        /// <summary>Degrees the weapon points above the level, from the hand to its tip (0: ahead, the way he faces).</summary>
        float WeaponPitch()
        {
            var p = veil.Simulation.Positions;
            int n = veil.Simulation.Count;
            int h = Mathf.Clamp(Mathf.CeilToInt(veil.HandFraction * (n - 1)), 0, n - 2);
            Vector3 d = p[n - 1] - p[h];
            return Mathf.Atan2(d.y, d.x * controller.BodyFacing) * Mathf.Rad2Deg;
        }

        /// <summary>A low thing to strike (a trigger: the hero steps into it, not against it); counts the blows.</summary>
        HitDummy LowTarget(float ahead, float height, float bottom = 0f)
        {
            var b = Box("low target", new Vector3(Pos.x + ahead, bottom + height * 0.5f, 0f), new Vector3(0.4f, height, 1f));
            b.GetComponent<Collider>().isTrigger = true;
            return b.AddComponent<HitDummy>();
        }

        /// <summary>The lowest point (m over the floor) of the weapon part of the veil.</summary>
        float WeaponLow()
        {
            var p = veil.Simulation.Positions;
            int n = veil.Simulation.Count;
            int start = Mathf.Clamp(Mathf.FloorToInt(veil.HandFraction * (n - 1)), 0, n - 1);
            float low = 99f;
            for (int i = start; i < n; i++) low = Mathf.Min(low, p[i].y);
            return low;
        }

        static readonly (VeilForm form, float ahead)[] LowBlows =
        {
            (VeilForm.Sword, 1.2f), (VeilForm.Spear, 1.6f), (VeilForm.Whip, 2.4f), (VeilForm.Shield, 0.9f), (VeilForm.Bow, 5f),
        };

        [UnityTest]
        public IEnumerator FromTheCrouch_EveryWeapon_StrikesLow_AndHeStaysDownThroughIt()
        {
            foreach (var (form, ahead) in LowBlows)
            {
                yield return StartAt(new Vector3(-12f, 0.05f, 0f));
                input.aimY = -1f;
                yield return Wait(0.5f);
                Assert.IsTrue(controller.Motor.IsCrouching, "down held: crouched");
                var target = LowTarget(ahead, 0.35f);
                input.cast = form;
                bool started = false, stood = false, low = true, standingClip = false;
                float headTop = 0f, weaponLow = 99f, lowest = 99f, lowestAt = -1f;
                yield return Until(() => started && veil.AttackProgress < 0f, 3f, () =>
                {
                    if (veil.AttackProgress < 0f) return;
                    if (!started) { started = true; low = veil.LowBlow; }
                    // down let go mid-blow: he stays down until it ends
                    if (veil.AttackProgress > 0.2f) input.aimY = 0f;
                    if (!controller.Motor.IsCrouching) stood = true;
                    headTop = Mathf.Max(headTop, HeadHeight);
                    if (veil.AttackProgress > 0.3f && veil.AttackProgress < 0.75f) weaponLow = Mathf.Min(weaponLow, WeaponLow() - Pos.y);
                    if (veil.AttackProgress > 0.1f && WeaponLow() - Pos.y < lowest) { lowest = WeaponLow() - Pos.y; lowestAt = veil.AttackProgress; }
                    if (mocap.Current == HeroMocap.SlashA || mocap.Current == HeroMocap.Stab || mocap.Current == HeroMocap.WhipA
                        || mocap.Current == HeroMocap.ShieldBash) standingClip = true;
                });
                yield return Wait(0.3f);
                Debug.Log($"[low blow] {form}: head {headTop:F2} m, weapon low {weaponLow:F2} m (lowest {lowest:F2} at {lowestAt:F2}), hits {target.Hits}");
                Assert.IsTrue(started, $"{form}: the blow was struck");
                Assert.IsTrue(low, $"{form}: from the crouch it is a low blow");
                Assert.IsFalse(stood, $"{form}: he stays down through the blow, down let go or not");
                Assert.IsFalse(standingClip, $"{form}: not a blow captured standing laid over the crouch");
                Assert.Less(headTop, 1.1f, $"{form}: the head stays low (under a tunnel's roof)");
                Assert.AreEqual(1, target.Hits, $"{form}: it strikes a thing {0.35f} m tall on the floor");
                if (form != VeilForm.Bow && form != VeilForm.Shield)
                    Assert.Less(weaponLow, 0.5f, $"{form}: the weapon sweeps low over the floor");
                // (the whip's lash lies along the floor; the shield's bash bursts the ring out all round, standing too)
                if (form != VeilForm.Whip && form != VeilForm.Shield)
                    Assert.Greater(lowest, -0.12f, $"{form}: over the floor, not into it");
                Assert.IsFalse(controller.Motor.IsCrouching, $"{form}: once it is over, down let go, he stands up");
                foreach (var a in Object.FindObjectsByType<VeilArrow>(FindObjectsSortMode.None)) Object.Destroy(a.gameObject);
                Object.Destroy(target.gameObject);
                yield return Wait(1.5f);   // (the weapon melts back)
            }
        }

        /// <summary>
        /// The shield's ring as drawn - its centre and its half-width and half-height (crouched it is an oval) - and how
        /// far out towards it the drawn body reaches (the scarf and the feet on the floor excluded): 1 on the ring, less inside.
        /// </summary>
        const float FeetOnTheFloor = 0.15f;

        /// <summary>
        /// How far (m) the crouched ring's flame may lick into the floor or a 1.35 m tunnel's roof: the crouched body is
        /// 1.3 m tall, so a ring round it with room over the head reaches a little into the stone.
        /// </summary>
        const float RingIntoStone = 0.15f;

        /// <summary>Widens <paramref name="box"/> (relative to the hero) to the shield ring's points as drawn now.</summary>
        void GrowByRing(ref Rect box)
        {
            var p = veil.Simulation.Positions;
            int n = veil.Simulation.Count;
            for (int i = Mathf.CeilToInt(veil.HandFraction * (n - 1)); i < n; i++)
            {
                float x = (p[i].x - Pos.x) * controller.Motor.Facing, y = p[i].y - Pos.y;
                box = Rect.MinMaxRect(Mathf.Min(box.xMin, x), Mathf.Min(box.yMin, y), Mathf.Max(box.xMax, x), Mathf.Max(box.yMax, y));
            }
        }

        /// <summary>
        /// How far out towards the ring (an oval filling <paramref name="ring"/>, relative to the hero) the drawn body
        /// reaches: 1 on the ring, less inside it (the scarf and the feet on the floor excluded).
        /// </summary>
        float BodyTowardsRing(Rect ring, out Vector2 worstPoint)
        {
            float body = 0f;
            worstPoint = Vector2.zero;
            var mesh = new Mesh();
            foreach (var smr in player.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled) continue;
                smr.BakeMesh(mesh, true);
                var t = smr.transform;
                foreach (var v in mesh.vertices)
                {
                    Vector3 w = t.TransformPoint(v);
                    var l = new Vector2((w.x - Pos.x) * controller.Motor.Facing, w.y - Pos.y);
                    // (the feet stand on the floor: the ring runs along it past them, as standing it goes into it)
                    if (l.y < FeetOnTheFloor) continue;
                    var d = l - ring.center;
                    float e = new Vector2(d.x / (ring.width * 0.5f), d.y / (ring.height * 0.5f)).magnitude;
                    if (e > body) { body = e; worstPoint = l; }
                }
            }
            Object.Destroy(mesh);
            return body;
        }

        [UnityTest]
        public IEnumerator Crouched_TheShieldsRing_GoesRoundTheWholeBody_NotThroughTheHead()
        {
            foreach (bool tunnel in new[] { false, true })
            {
                yield return StartAt(tunnel ? new Vector3((TunnelLeft + TunnelRight) * 0.5f, 0.05f, 0f) : new Vector3(-12f, 0.05f, 0f));
                input.aimY = tunnel ? 0f : -1f;
                yield return Wait(0.4f);
                Assert.IsTrue(controller.Motor.IsCrouching);
                input.held = VeilForm.Shield; input.cast = VeilForm.Shield;
                yield return Wait(0.8f);
                Assert.Greater(veil.ShieldLow, 0.99f);
                var probe = player.GetComponent<EndOfFrameProbe>();
                if (probe == null) probe = player.AddComponent<EndOfFrameProbe>();
                // the ring's shape over a turn of it (it spins, its gap with it), then the body against it
                var ring = Rect.MinMaxRect(99f, 99f, -99f, -99f);
                probe.each = () => GrowByRing(ref ring);
                yield return Wait(0.6f);
                float worst = 0f;
                Vector2 at = Vector2.zero;
                probe.each = () => { float b = BodyTowardsRing(ring, out var w); if (b > worst) { worst = b; at = w; } };
                yield return Wait(0.3f);
                probe.each = null;
                input.held = null; input.aimY = 0f;
                Debug.Log($"[crouched ring{(tunnel ? " in the tunnel" : "")}] ring x {ring.xMin:F2}..{ring.xMax:F2} y {ring.yMin:F2}..{ring.yMax:F2}; the body reaches {worst:F2} of the way to it, at ({at.x:F2}, {at.y:F2})");
                Assert.Less(worst, 0.9f, $"{(tunnel ? "in the tunnel" : "crouched")}: the ring goes round the whole crouched body with room to spare, the head too");
                Assert.Greater(ring.yMin, -RingIntoStone, "not deep in the floor");
                if (tunnel) Assert.Less(ring.yMax + Pos.y, TunnelBottom + RingIntoStone, "nor deep in the tunnel's roof");
                yield return Wait(1.5f);
            }
        }

        [UnityTest]
        public IEnumerator InTheLowTunnel_TheShieldsRingDrawsIn_AndABlowUpStaysLow()
        {
            yield return StartAt(new Vector3((TunnelLeft + TunnelRight) * 0.5f, 0.05f, 0f));
            yield return Wait(0.3f);
            Assert.IsTrue(controller.Motor.IsCrouching, "under the tunnel's roof he is down");
            input.held = VeilForm.Shield; input.cast = VeilForm.Shield;
            float bottom = 99f, top = -99f;
            yield return Wait(1f, () =>
            {
                if (veil.TransformProgress < 0.95f || veil.ShieldLow < 0.99f) return;
                var p = veil.Simulation.Positions;
                int n = veil.Simulation.Count;
                for (int i = Mathf.CeilToInt(veil.HandFraction * (n - 1)); i < n; i++) { bottom = Mathf.Min(bottom, p[i].y); top = Mathf.Max(top, p[i].y); }
            });
            input.held = null;
            Debug.Log($"[low shield] ring {bottom:F2} .. {top:F2} m");
            Assert.Greater(veil.ShieldLow, 0.99f, "crouched, the ring drew in");
            Assert.Greater(bottom, -RingIntoStone, "the ring is not deep in the floor");
            Assert.Less(top, TunnelBottom + RingIntoStone, "nor deep in the tunnel's roof");
            yield return Wait(1.5f);
            // up and a blow under the roof: no rising strike into it, a low blow
            input.aimY = 1f;
            yield return Wait(0.1f);
            input.cast = VeilForm.Sword;
            float blade = -9f, bladeAt = -1f, bladeMorph = 0f;
            yield return Until(() => veil.AttackProgress >= 0.5f, 2f);
            Assert.IsTrue(veil.LowBlow, "a low blow");
            Assert.IsFalse(veil.Rising, "no rising strike under a roof");
            Assert.IsTrue(controller.Motor.IsGrounded, "he stays on the floor");
            input.aimY = 0f;
            // (the whole of the next blow: the cut stays under the roof)
            yield return Wait(1.2f);
            input.cast = VeilForm.Sword;
            yield return Until(() => veil.AttackProgress >= 0.95f, 2f, () =>
            {
                if (veil.AttackProgress < 0.05f || veil.ShapeMorph < 0.95f) return;   // (the formed blade: the scarf pouring into it streams up first)
                var p = veil.Simulation.Positions;
                int n = veil.Simulation.Count;
                for (int i = Mathf.CeilToInt(veil.HandFraction * (n - 1)); i < n; i++) if (p[i].y > blade) { blade = p[i].y; bladeAt = veil.AttackProgress; bladeMorph = veil.ShapeMorph; }
            });
            Debug.Log($"[low cut in the tunnel] blade top {blade:F2} m at t {bladeAt:F2}, morph {bladeMorph:F2}");
            Assert.Less(blade, TunnelBottom + 0.1f, "the low cut stays under the tunnel's roof");
        }

        [UnityTest]
        public IEnumerator UpOutOfTheCrouch_ARisingStrike_CarriesHimUp_AndThrowsTheFoeUp()
        {
            foreach (var form in new[] { VeilForm.Sword, VeilForm.Spear, VeilForm.Whip })
            {
                yield return StartAt(new Vector3(-12f, 0.05f, 0f));
                input.aimY = -1f;
                yield return Wait(0.4f);
                var target = LowTarget(0.3f, 1.2f, 1.6f);   // over him
                float y0 = Pos.y;
                input.aimY = 1f;     // let go of down, up held: and the blow
                yield return null;
                input.cast = form;
                float top = y0;
                bool rising = false;
                yield return Until(() => veil.AttackProgress >= 0.95f, 2f, () => { top = Mathf.Max(top, Pos.y); rising |= veil.Rising; });
                input.aimY = 0f;
                yield return Until(() => controller.Motor.IsGrounded, 3f);
                Debug.Log($"[rising] {form}: rose {top - y0:F2} m, hits {target.Hits}, knock up {target.LastKnock.y:F1}");
                Assert.IsTrue(rising, $"{form}: a rising strike");
                Assert.Greater(top - y0, 1f, $"{form}: it carries him up into the air");
                Assert.AreEqual(1, target.Hits, $"{form}: it strikes what is over him");
                Assert.GreaterOrEqual(target.LastKnock.y, VeilController.RiseKnock * 0.99f, $"{form}: and throws it up");
                Object.Destroy(target.gameObject);
                yield return Wait(1.5f);
            }
            // standing (not just up out of the crouch), up and a blow is the usual cut overhead: no leap
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.aimY = 1f;
            yield return Wait(0.6f);
            input.cast = VeilForm.Sword;
            yield return Until(() => veil.AttackProgress >= 0.5f, 2f);
            Assert.IsFalse(veil.Rising, "standing: no rising strike");
            Assert.IsTrue(controller.Motor.IsGrounded, "he stays on the ground");
            input.aimY = 0f;
        }

        [UnityTest]
        public IEnumerator FromTheCrouch_TheSwordIsThrustLevel_AndTheLashCracksOverTheFloor()
        {
            // "Tapping the ground instead of stabbing": the low sword was a chop at the ankles - the blade came down onto
            // the floor in front of him - and the low lash, thrown from a hand drawn back low behind the hip, flopped
            // onto the floor in front of him and was laid along the ground. Now the sword is thrust, its blade level,
            // and the lash is thrown over the top and cracks over the floor.
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.aimY = -1f;
            yield return Wait(0.5f);
            Assert.IsTrue(controller.Motor.IsCrouching, "down held: crouched");
            input.cast = VeilForm.Sword;
            float steepest = 0f, lowest = 9f, highest = -9f, near = 99f, far = -99f;
            bool started = false;
            yield return Until(() => started && veil.AttackProgress < 0f, 3f, () =>
            {
                float t = veil.AttackProgress;
                if (t < 0f) return;
                started = true;
                if (t < 0.12f || t > 0.7f) return;   // (drawn back, driven out, held)
                if (veil.TransformProgress < 0.99f) return;   // (the blade still growing out of the scarf is no stab)
                var p = veil.Simulation.Positions;
                int n = veil.Simulation.Count;
                float ahead = (p[n - 1].x - Pos.x) * controller.BodyFacing;
                near = Mathf.Min(near, ahead);
                far = Mathf.Max(far, ahead);
                if (t < 0.24f) return;
                steepest = Mathf.Max(steepest, Mathf.Abs(WeaponPitch()));
                lowest = Mathf.Min(lowest, WeaponLow() - Pos.y);
                highest = Mathf.Max(highest, p[n - 1].y - Pos.y);
            });
            Debug.Log($"[low thrust] blade within {steepest:F0} deg of level, between {lowest:F2} and {highest:F2} m over the floor, its point driven {far - near:F2} m forward");
            Assert.IsTrue(started, "the blow was struck");
            Assert.Less(steepest, 12f, "the blade lies level all through the thrust (going with the arm it stood up to 36 degrees up and 24 down)");
            Assert.Greater(lowest, 0.2f, "it does not come down onto the floor");
            Assert.Less(highest, 0.8f, "nor is its point raised (going with the arm it rose to 1.1 m)");
            // (0.5 until v0.197: the blade then still grew out of the scarf as it was measured - formed at once, 0.44)
            Assert.Greater(far - near, 0.4f, "its point is driven forward: a stab");
            yield return Wait(1.5f);

            input.aimY = -1f;
            yield return Wait(0.4f);
            Assert.IsTrue(controller.Motor.IsCrouching);
            input.cast = VeilForm.Whip;
            float crackLow = 9f, reach = 0f, onTheFloor = 0f;
            bool flopped = false;
            started = false;
            yield return Until(() => started && veil.AttackProgress < 0f, 3f, () =>
            {
                float t = veil.AttackProgress;
                if (t < 0f) return;
                started = true;
                var p = veil.Simulation.Positions;
                int n = veil.Simulation.Count;
                float ahead = (p[n - 1].x - Pos.x) * controller.BodyFacing, up = p[n - 1].y - Pos.y;
                // winding up, the lash is behind him and over him - not out on the floor in front of him
                if (t > 0.12f && t < VeilWeaponPose.WhipThrownAt && ahead > 1.5f && up < 0.15f) flopped = true;
                crackLow = Mathf.Min(crackLow, WeaponLow() - Pos.y);
                if (t >= VeilWeaponPose.WhipCrackAt + 0.04f && t <= VeilWeaponPose.WhipHeldTo)
                {
                    reach = Mathf.Max(reach, ahead);
                    int from = Mathf.Clamp(Mathf.CeilToInt(veil.HandFraction * (n - 1)), 0, n - 2), lying = 0;
                    for (int i = from; i < n; i++) if (p[i].y - Pos.y < 0.1f) lying++;
                    onTheFloor = Mathf.Max(onTheFloor, (float)lying / (n - from));
                }
            });
            input.aimY = 0f;
            Debug.Log($"[low lash] {crackLow:F2} m over the floor at the lowest all through the blow, {onTheFloor * 100f:F0} % of it on the floor as it cracks, {reach:F2} m ahead");
            Assert.IsTrue(started, "the lash was thrown");
            Assert.IsFalse(flopped, "winding up, the lash does not flop onto the floor in front of him");
            Assert.Greater(crackLow, -0.02f, "the lash never goes under the floor");
            Assert.Less(onTheFloor, 0.3f, "cracking, the lash is over the floor - not laid along it (all of it lay on the ground from a metre ahead of him)");
            Assert.Greater(reach, 3f, "out ahead of him");
        }

        [UnityTest]
        public IEnumerator HangingStillOnTheRing_TheRopeHoldsStill()
        {
            // Hanging straight under the ring the rope leapt from side to side: its sag went to whichever side was the
            // lower, and straight under the ring that changed with a hair's breadth of sway - 6 cm at its middle.
            yield return StartAt(new Vector3(Ring.x, 0.05f, 0f));
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.2f);
            input.cast = VeilForm.Whip;
            yield return Until(() => controller.Motor.IsSwinging, 1f);
            input.jumpHeld = false;
            Assert.IsNotNull(veil.Latched, "the whip caught the ring");
            yield return Wait(1.2f);   // (caught, drawn taut, come to rest)
            VeilFormLibrary.WhipHandleSpan(out _, out _, out float ropeFrom);
            int count = veil.Simulation.Count;
            int first = Mathf.Clamp(Mathf.CeilToInt(ropeFrom * (count - 1)), 1, count - 2);
            int mid = Mathf.Clamp(Mathf.RoundToInt((ropeFrom + (1f - ropeFrom) * VeilWeaponPose.RopeTaut * 0.5f) * (count - 1)), first + 1, count - 2);
            float least = 9f, most = -9f, leap = 0f, lastOff = float.NaN, swing = 0f;
            var probe = player.GetComponent<EndOfFrameProbe>();
            if (probe == null) probe = player.AddComponent<EndOfFrameProbe>();
            probe.each = () =>
            {
                var p = veil.Simulation.Positions;
                Vector2 from = p[first];
                Vector2 dir = ((Vector2)Ring - from).normalized;
                Vector2 to = (Vector2)p[mid] - from;
                float off = to.x * dir.y - to.y * dir.x;   // (how far the middle of the rope is off the straight line, and to which side)
                least = Mathf.Min(least, off);
                most = Mathf.Max(most, off);
                if (!float.IsNaN(lastOff)) leap = Mathf.Max(leap, Mathf.Abs(off - lastOff));
                lastOff = off;
                swing = Mathf.Max(swing, Mathf.Abs(controller.Motor.SwingAngle));
            };
            yield return Wait(1.5f);
            probe.each = null;
            Debug.Log($"[rope hanging still] its middle {least * 100f:F1} .. {most * 100f:F1} cm off the line, {leap * 100f:F2} cm in a frame at most (swing {swing:F3} rad)");
            Assert.Less(swing, 0.2f, "(he hangs nearly still)");
            Assert.Less(leap, 0.01f, "the rope does not leap from frame to frame");
            Assert.Less(most - least, 0.03f, "nor from side to side (6 cm between the two sides of its old sag)");
            input.jump = true;
            yield return Wait(0.3f);
        }

        [UnityTest]
        public IEnumerator OnTheRing_TheWhipRunsTautToTheIron_AndIsReeledInWhenHeLetsGo()
        {
            // The rope from his hand to the ring was left to the cloth's springs: its end hung up to 2 m short of the ring,
            // and climbed close under it the rope - a metre longer than the way there - rippled. It lies on its line now.
            yield return StartAt(new Vector3(Ring.x - 2.5f, 0.05f, 0f));
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.25f);
            input.cast = VeilForm.Whip;
            yield return Until(() => controller.Motor.IsSwinging, 1f);
            input.jumpHeld = false;
            Assert.IsNotNull(veil.Latched, "the whip caught the ring");
            yield return Wait(0.5f);   // (thrown, caught, drawn taut)
            VeilFormLibrary.WhipHandleSpan(out _, out _, out float ropeFrom);
            float offRing = 0f, bent = 0f, slack = 0f, shortest = 99f;
            Action rope = () =>
            {
                var p = veil.Simulation.Positions;
                int n = veil.Simulation.Count;
                offRing = Mathf.Max(offRing, Vector2.Distance(p[n - 1], Ring));
                int first = -1, last = -1;
                float along = 0f;
                for (int i = 1; i < n; i++)
                {
                    float at = ((float)i / (n - 1) - ropeFrom) / (1f - ropeFrom);
                    if (at < 0.02f || at > VeilWeaponPose.RopeTaut) continue;   // (the share of the lash from the hand to the ring)
                    if (first < 0) first = i;
                    else
                    {
                        along += Vector2.Distance(p[i - 1], p[i]);
                        if (i - 2 >= first) bent = Mathf.Max(bent, Vector2.Angle(p[i - 1] - p[i - 2], p[i] - p[i - 1]));
                    }
                    last = i;
                }
                float straight = Vector2.Distance(p[first], p[last]);
                slack = Mathf.Max(slack, along - straight);
                shortest = Mathf.Min(shortest, straight);
            };
            // hanging, climbing up close under the ring, swinging
            yield return Wait(0.4f, rope);
            input.aimY = 1f;
            yield return Wait(1.2f, rope);
            input.aimY = 0f;
            input.moveX = 1f;
            yield return Wait(0.6f, rope);
            input.moveX = -1f;
            yield return Wait(0.6f, rope);
            input.moveX = 0f;
            Debug.Log($"[rope on the ring] its end {offRing:F2} m from the ring's centre at most, bent {bent:F1} deg, {slack * 100f:F1} cm of slack, shortest {shortest:F2} m");
            Assert.Less(offRing, VeilWeaponPose.RingRim + 2f * VeilWeaponPose.RingWind + VeilWeaponPose.RopeEnd + 0.1f, "its end is at the ring, hanging from the knot (it hung up to 2 m short of it)");
            Assert.Less(bent, 8f, "the rope is straight: no ripples in it");
            Assert.Less(slack, 0.05f, "and taut under his weight");
            Assert.Less(shortest, 2.6f, "(he climbed up close under the ring: there it rippled most)");

            // letting go: the rope runs back to him along its own line and out behind him as the scarf
            int tipNode = veil.Simulation.Count - 1;
            Vector2 tip = veil.Simulation.Positions[tipNode];
            float fastest = 0f, fastestAt = 0f, fastestStep = 0f, fastestDt = 0f, letGo = Time.time;
            input.jump = true;
            yield return Wait(0.7f, () =>
            {
                Vector2 at = veil.Simulation.Positions[tipNode];
                float step = Vector2.Distance(at, tip);
                if (Time.deltaTime > 1e-4f && step / Time.deltaTime > fastest)
                {
                    fastest = step / Time.deltaTime; fastestAt = Time.time - letGo; fastestStep = step; fastestDt = Time.deltaTime;
                }
                tip = at;
            });
            Debug.Log($"[rope let go] its end at {fastest:F0} m/s at most ({fastestStep:F2} m in a frame of {fastestDt * 1000f:F1} ms, {fastestAt:F2} s after he let go)");
            Assert.IsNull(veil.Latched, "let go");
            Assert.AreEqual(VeilForm.Flow, veil.Form, "let go of, the whip melts back into the scarf at once");
            Assert.Less(fastest, 75f, "reeled in: its end does not leap (3 to 5 m in a frame: over 100 m/s)");
        }

        [UnityTest]
        public IEnumerator TheLash_OnceItHasCracked_FallsSlackInOneCurve_WithNoRipples()
        {
            // After the crack the lash was the cloth's again: it stood out level in the air and the scarf's own shape,
            // pulling its soft end back behind his neck, crumpled it into ripples (up to 19 bends in 30 nodes, up to 2 m
            // off its line). It is laid on its line all through: thrown, then let fall from the stock onto the floor.
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            input.cast = VeilForm.Whip;
            yield return Until(() => veil.AttackProgress >= 0f, 1f);
            Assert.GreaterOrEqual(veil.AttackProgress, 0f, "the lash is thrown");
            VeilFormLibrary.WhipHandleSpan(out _, out _, out float stockEnd);
            int most = 0;
            float off = 0f, lowest = 9f, slackest = 0f;
            yield return Until(() => veil.Form == VeilForm.Flow, 3f, () =>
            {
                float t = veil.AttackProgress;
                if (veil.Form != VeilForm.Whip || (t >= 0f && t < VeilWeaponPose.WhipHeldTo + 0.02f)) return;   // (once it has cracked and been held)
                var p = veil.Simulation.Positions;
                var line = veil.Simulation.Targets;
                int n = veil.Simulation.Count;
                int from = Mathf.Clamp(Mathf.CeilToInt(stockEnd * (n - 1)), 1, n - 2);
                int turns = 0;
                float lastSide = 0f;
                for (int i = from + 1; i < n - 1; i++)
                {
                    Vector2 a = p[i] - p[i - 1], b = p[i + 1] - p[i];
                    off = Mathf.Max(off, Vector2.Distance(p[i], line[i]));
                    if (Vector2.Angle(a, b) < 12f) continue;
                    float side = Mathf.Sign(a.x * b.y - a.y * b.x);
                    if (lastSide != 0f && side != lastSide) turns++;
                    lastSide = side;
                }
                most = Mathf.Max(most, turns);
                lowest = Mathf.Min(lowest, p[n - 1].y - Pos.y);
                slackest = Mathf.Max(slackest, veil.WhipSlack);
            });
            Debug.Log($"[the lash let fall] {most} ripples at most, {off * 100f:F1} cm off its line, its end down to {lowest:F2} m, slack {slackest:F2}");
            Assert.Greater(slackest, 0.6f, "it was let fall");
            Assert.LessOrEqual(most, 2, "one curve: no ripples in it (it crumpled into up to 19 bends)");
            Assert.Less(off, 0.1f, "it lies on its own line (the scarf's shape pulled it up to 2 m off it)");
            Assert.Less(lowest, 0.4f, "and comes down to the floor (it stood out level in the air)");
        }

        [UnityTest]
        public IEnumerator TheWhip_CatchesARing_HeSwingsBothFistsOnTheRope_AndLetsGoWithAJump()
        {
            yield return StartAt(new Vector3(Ring.x - 2.5f, 0.05f, 0f));
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.25f);
            input.cast = VeilForm.Whip;
            yield return Until(() => controller.Motor.IsSwinging, 1f);
            input.jumpHeld = false;
            Assert.IsNotNull(veil.Latched, "the whip caught the ring");
            Assert.IsTrue(controller.Motor.IsSwinging);
            int hanging = controller.BodyFacing; bool turnedHanging = false;
            yield return Wait(1.2f, () => turnedHanging |= controller.BodyFacing != hanging);
            Assert.IsFalse(turnedHanging, "hanging still he doesn't twist round");
            float widest = 0f, offRope = 0f, swingStart = Time.time;
            string worst = "";
            Action watch = () =>
            {
                widest = Mathf.Max(widest, Mathf.Abs(controller.Motor.SwingAngle));
                if (Time.time - swingStart < 0.15f) return;   // (the hands reach up for the rope as it catches)
                var grip = controller.GripPosition;
                Vector2 up = ((Vector2)controller.Motor.SwingAnchor - (Vector2)grip).normalized;
                foreach (var h in new[] { handL, handR })
                {
                    Vector2 d = (Vector2)h.position - (Vector2)grip;
                    float off = Mathf.Abs(d.x * up.y - d.y * up.x);
                    if (off > offRope) { offRope = off; worst = $"{h.name} at {Time.time - swingStart:F2}s angle {controller.Motor.SwingAngle:F2} facing {controller.BodyFacing} clip {mocap.Current} hand {(Vector2)h.position} grip {(Vector2)grip}"; }
                }
            };
            for (int i = 0; i < 4; i++)
            {
                input.moveX = i % 2 == 0 ? 1f : -1f;
                yield return Wait(0.8f, watch);
            }
            input.moveX = 0f;
            // swinging out on his own: he comes round to the last arrow's way (once he swings that way) and stays so
            int turnsOnHisOwn = 0, lastFacing = controller.BodyFacing;
            yield return Wait(2.5f, () => { if (controller.BodyFacing != lastFacing) { turnsOnHisOwn++; lastFacing = controller.BodyFacing; } });
            Assert.LessOrEqual(turnsOnHisOwn, 1, "swinging out on his own he doesn't turn round and round");
            Assert.AreEqual(-1, controller.BodyFacing, "he faces the way of the last arrow he pumped with");
            Assert.Greater(widest, 0.35f, "the keys swing him up");
            Assert.Less(offRope, 0.2f, "both fists on the rope: " + worst);
            Assert.Contains(HeroMocap.Swing, new List<string>(played), "the captured swing");
            // let go as he swings back, his back to the way he flies (he turned round to the way he flew as he let go)
            yield return Until(() => controller.Motor.SwingVelocity.x * controller.BodyFacing < -1f, 3f, watch);
            Assert.Less(controller.Motor.SwingVelocity.x * controller.BodyFacing, -1f, "swinging back");
            int beforeLetGo = controller.BodyFacing;
            input.jump = true;
            yield return Wait(0.2f);
            Assert.IsFalse(controller.Motor.IsSwinging, "let go");
            Assert.AreEqual(beforeLetGo, controller.BodyFacing, "letting go he keeps the way he faces (he turned round as he let go)");
            Assert.IsNull(veil.Latched);
        }

        // The whip strikes only before him (v0.203, the user: "opravit všechny tři"): wound back over his shoulder and
        // head it is not yet a blow, and a thing behind him is not struck by it.
        [UnityTest]
        public IEnumerator TheWhip_StrikesBeforeHim_NotWhatIsBehindHim()
        {
            yield return Wait(0.8f);
            float f = veil.Facing;
            var behind = Box("behind", new Vector3(Pos.x - f * 0.8f, Pos.y + 1.7f, 0f), new Vector3(0.9f, 3.2f, 1f));
            behind.GetComponent<Collider>().isTrigger = true;
            var back = behind.AddComponent<HitDummy>();
            var ahead = Box("ahead", new Vector3(Pos.x + f * 2.2f, Pos.y + 1f, 0f), new Vector3(0.4f, 2f, 1f));
            ahead.GetComponent<Collider>().isTrigger = true;
            var front = ahead.AddComponent<HitDummy>();
            input.cast = VeilForm.Whip;
            yield return Wait(1.2f);
            Debug.Log($"[whipback] front {front.Hits}, behind {back.Hits}");
            Assert.Greater(front.Hits, 0, "the lash lands before him");
            Assert.AreEqual(0, back.Hits, "nothing behind him is struck by the wind-up");
        }

        [UnityTest]
        public IEnumerator AWraith_ClosesIn_WindsUpAndStrikes_TheHeroReels()
        {
            yield return StartAt(new Vector3(-12f, 0.05f, 0f));
            var w = SpawnWraith(new Vector3(-8.5f, 0f, 0f), 0.5f);
            var states = new HashSet<EnemyState>();
            int absorbed = health.AbsorbCount, blocked = health.BlockCount;
            float life = health.Model.Current;
            yield return Until(() => health.Model.Current < life || health.AbsorbCount > absorbed, 5f, () => states.Add(w.Brain.State));
            Assert.IsTrue(states.Contains(EnemyState.Chase), "it closes in");
            Assert.IsTrue(states.Contains(EnemyState.Windup), "it winds up first (a telegraph)");
            Assert.IsTrue(health.Model.Current < life || health.AbsorbCount > absorbed, "the blow lands (on him or on the scarf)");
            yield return Wait(0.5f);
            Assert.IsTrue(played.Contains(HeroMocap.Stagger) || playedUpper.Contains(HeroMocap.Hurt), "he reels from it");
        }

        // --- death and rebirth (v0.251.0) ------------------------------------------------------------------------
        // (the user: "Chci abys vylepsil animace smrti hrace. A bude se znovuzrozovat v pokleku jakoby obaleny v kokonu
        // z saly a postavi se.")

        static readonly Vector3 Rest = new Vector3(2f, 0.05f, 0f);

        IEnumerator Face(int dir)
        {
            input.moveX = dir;
            yield return Wait(0.15f);
            input.moveX = 0f;
            yield return Wait(0.7f);
            Assert.AreEqual(dir, controller.Motor.Facing);
            played.Clear(); playedUpper.Clear();
        }

        /// <summary>A blow no scarf takes, that kills: from the front (it throws him back) or from behind.</summary>
        bool Slay(float knockX)
            => health.ReceiveHit(new DamageInfo { amount = 99f, kind = DamageKind.Doom, knockback = new Vector2(knockX, 2.5f), source = root, point = Pos + Vector3.up });

        bool BodyShown => head.gameObject.activeInHierarchy;

        /// <summary>Every bone of his (hair and cloth too).</summary>
        List<Transform> Bones()
        {
            var bones = new List<Transform>();
            foreach (var b in player.GetComponentInChildren<HeroAnimator>(true).Model.GetComponentsInChildren<Transform>(true))
                if (b.GetComponent<Renderer>() == null) bones.Add(b);
            return bones;
        }

        /// <summary>The bone a closed <paramref name="look"/> leaves out, if any.</summary>
        static string LeftOut(VeilCocoon.Look look, List<Transform> bones)
        {
            look.wrap = 1f; look.open = 0f;
            foreach (var b in bones)
                if (!VeilCocoon.Covers(look, b.position))
                    return $"{b.name} at {b.position.x - look.centre.x:F2}, {b.position.y - (look.centre.y - look.halfHeight):F2} from its foot's middle";
            return null;
        }

        [UnityTest]
        public IEnumerator Slain_HeFallsOnHisBack_LiesHelpless_AndTheScarfWindsOverHim()
        {
            yield return StartAt(new Vector3(-8f, 0.05f, 0f));
            controller.SetSpawnPoint(Rest);
            yield return Face(1);
            var cloth = veil.GetComponent<VeilRenderer>();
            var bones = Bones();
            float t0 = Time.time, from = Pos.x;
            Assert.IsTrue(Slay(-5f), "the blow lands");
            Assert.AreEqual(PlayerHealth.LifePhase.Dying, health.Phase);
            Assert.IsFalse(health.IsAlive);
            Assert.IsFalse(health.FellForward);
            Assert.IsTrue(controller.Helpless);
            // he is seen to fall and lie (he was gone at the blow), and no key moves him
            input.moveX = 1f; input.jump = true; input.jumpHeld = true; input.dash = true;
            bool hidden = false; float furthest = Pos.x;
            yield return Until(() => health.Phase != PlayerHealth.LifePhase.Dying, 4f, () => { hidden |= !BodyShown; furthest = Mathf.Max(furthest, Pos.x); });
            float fell = Time.time - t0;
            Assert.AreEqual(PlayerHealth.LifePhase.Shrouded, health.Phase);
            Assert.IsFalse(hidden, "his body is seen all the while");
            Assert.That(fell, Is.InRange(PlayerHealth.FallTime - 0.02f, PlayerHealth.FallTime + 0.4f), "the fall and a moment lying there");
            Assert.IsTrue(played.Contains(HeroMocap.Death), "the captured fall on his back");
            Assert.IsFalse(played.Contains(HeroMocap.DeathForward));
            Assert.Less(HeadHeight, 0.5f, "he lies on the ground");
            Assert.IsTrue(controller.IsGrounded);
            Assert.Less(furthest, from + 0.1f, "thrown back by the blow: the keys walked him nowhere");
            Assert.Less(Pos.x, from - 0.15f, "thrown back by the blow");
            Assert.Less(veil.Vitality, 0.2f, "the scarf has gone dim and drawn in");
            Assert.IsFalse(Slay(-5f), "dead, no blow lands on him");
            // the scarf winds over him where he lies - long and low, on the ground, all of him under it - and there is
            // no other scarf meanwhile; it lifts him away and the picture goes dark
            bool wound = false, scarfGone = false; string leftOut = null; float dark = 0f, drawn = 0f;
            VeilCocoon.Look shroud = default;
            yield return Until(() => health.Phase != PlayerHealth.LifePhase.Shrouded, 3f, () =>
            {
                var look = veil.Cocoon;
                if (look.Shown && look.open <= 0f && BodyShown)
                {
                    wound = true; shroud = look;
                    leftOut = leftOut ?? LeftOut(look, bones);
                    if (look.wrap > 0.5f) scarfGone |= !cloth.ClothDrawn && cloth.Cocoon.Visible;
                }
                dark = Mathf.Max(dark, CrimsonVeil.UI.DeathCurtain.Level);
                drawn = Mathf.Max(drawn, CrimsonVeil.UI.DeathCurtain.Shown);
            });
            Assert.IsTrue(wound, "the scarf winds over him");
            Assert.IsNull(leftOut, "all of him is under it");
            Assert.Greater(shroud.halfWidth, shroud.halfHeight * 2.5f, "long and low");
            Assert.That(shroud.centre.y - shroud.halfHeight, Is.InRange(-0.15f, 0.1f), "it lies on the ground");
            Assert.IsTrue(scarfGone, "it is the scarf: no other is drawn");
            Assert.Greater(dark, 0.85f, "the picture goes dark as it lifts him away");
            Assert.Greater(drawn, 0.6f, "(on the HUD's curtain, the same frame)");
            Assert.AreEqual(PlayerHealth.LifePhase.Cocooned, health.Phase);
        }

        [UnityTest]
        public IEnumerator StruckFromBehind_HeFallsOnHisFace_NoLegLeftInTheAir()
        {
            yield return StartAt(new Vector3(-8f, 0.05f, 0f));
            controller.SetSpawnPoint(Rest);
            yield return Face(1);
            var bones = Bones();
            float from = Pos.x;
            Assert.IsTrue(Slay(5f));
            Assert.IsTrue(health.FellForward, "struck in the back");
            bool hidden = false;
            yield return Until(() => health.Phase != PlayerHealth.LifePhase.Dying, 4f, () => hidden |= !BodyShown);
            Assert.IsFalse(hidden);
            Assert.IsTrue(played.Contains(HeroMocap.DeathForward), "the captured fall on his face");
            Assert.IsFalse(played.Contains(HeroMocap.Death));
            Assert.Less(HeadHeight, 0.45f, "on his face");
            Assert.Greater(Pos.x, from + 0.15f, "thrown forward");
            float top = 0f; string which = "";
            foreach (var b in bones) if (b.position.y > top) { top = b.position.y; which = b.name; }
            Assert.Less(top, 0.6f, "nothing of him is left in the air (the clip's leg, kicked up behind him): " + which);
            // and the shroud takes all of him, lying the other way round
            string leftOut = "never wound";
            yield return Until(() => health.Phase != PlayerHealth.LifePhase.Shrouded, 3f, () =>
            {
                var look = veil.Cocoon;
                if (look.Shown && look.open <= 0f && BodyShown) leftOut = leftOut == "never wound" ? LeftOut(look, bones) : leftOut;
            });
            Assert.IsNull(leftOut, "all of him is under the shroud");
        }

        [UnityTest]
        public IEnumerator Reborn_HeKneelsInTheCocoonWhereHeRested_ItComesUndone_AndHeStandsUp()
        {
            yield return StartAt(new Vector3(-8f, 0.05f, 0f));
            controller.SetSpawnPoint(Rest);
            yield return Face(1);
            var cloth = veil.GetComponent<VeilRenderer>();
            var bones = Bones();
            int reborn = 0;
            health.Respawned += () => reborn++;
            float t0 = Time.time;
            Assert.IsTrue(Slay(-5f));
            yield return Until(() => health.Phase == PlayerHealth.LifePhase.Cocooned, 6f);
            // where he last rested: whole again, kneeling, not yet his own master
            Assert.AreEqual(PlayerHealth.LifePhase.Cocooned, health.Phase);
            Assert.AreEqual(Rest.x, Pos.x, 0.05f, "where he last rested");
            Assert.IsTrue(health.IsAlive);
            Assert.AreEqual(health.Model.Max, health.Model.Current, 1e-3f, "whole again");
            Assert.AreEqual(1f, health.Kneel, 1e-5f);
            Assert.IsTrue(health.Reviving);
            Assert.IsTrue(controller.Helpless);
            input.moveX = 1f; input.jump = true; input.jumpHeld = true;
            // the scarf winds round him and holds a breath, closed: he kneels in it, every bone of his inside, and there
            // is no other scarf; no blow reaches him
            bool held = false, scarfGone = true, struck = false; string leftOut = null; float kneeling = 0f;
            yield return Until(() => health.Phase != PlayerHealth.LifePhase.Cocooned, 3f, () =>
            {
                var look = veil.Cocoon;
                if (!BodyShown || look.wrap < 0.999f) return;   // (still winding: he is not in it yet)
                held = true;
                kneeling = HeadHeight;
                leftOut = leftOut ?? LeftOut(look, bones);
                scarfGone &= !cloth.ClothDrawn && cloth.Cocoon.Visible;
                struck |= Slay(-5f);
            });
            Assert.IsTrue(held, "the cocoon closes round him and holds");
            Assert.IsNull(leftOut, "all of him is inside it");
            Assert.That(kneeling, Is.InRange(0.6f, 1.15f), "he kneels in it");
            Assert.IsTrue(scarfGone, "it is the scarf: no other is drawn");
            Assert.IsFalse(struck, "no blow reaches him in it");
            Assert.Less(CrimsonVeil.UI.DeathCurtain.Level, 0.05f, "the dark has lifted");
            Assert.AreEqual(Rest.x, Pos.x, 0.05f, "the keys do nothing");
            // it comes undone from the top down into the scarf at his neck: he is seen kneeling, then rises - only up
            Assert.AreEqual(PlayerHealth.LifePhase.Rising, health.Phase);
            float last = HeadHeight, sank = 0f; bool kneltBare = false, scarfBack = false;
            yield return Until(() => health.Phase != PlayerHealth.LifePhase.Rising, 3f, () =>
            {
                sank = Mathf.Max(sank, last - HeadHeight); last = HeadHeight;
                var look = veil.Cocoon;
                if (health.Kneel > 0.95f && look.open > 0f && !VeilCocoon.Covers(look, head.position)) kneltBare = true;
                if (look.open > 0.3f) scarfBack |= cloth.ClothDrawn;
            });
            float took = Time.time - t0;
            Assert.AreEqual(PlayerHealth.LifePhase.Alive, health.Phase);
            Assert.IsTrue(kneltBare, "the bands are off his head while he still kneels");
            Assert.IsTrue(scarfBack, "the scarf is his again");
            Assert.Less(sank, 0.03f, "rising, he never sinks back");
            Assert.Greater(HeadHeight, 1.45f, "on his feet");
            Assert.AreEqual(0f, health.Kneel, 1e-5f);
            Assert.IsFalse(controller.Helpless);
            Assert.IsFalse(veil.Disarmed);
            Assert.IsFalse(veil.Cocoon.Shown);
            Assert.AreEqual(1, health.RebirthCount);
            Assert.AreEqual(1, reborn);
            Assert.IsFalse(played.Contains(HeroMocap.GetUp), "he no longer gets up off his back");
            float whole = PlayerHealth.DeathSeconds + PlayerHealth.RebirthSeconds;
            Assert.That(took, Is.InRange(whole - 0.1f, whole + 0.6f), "from the blow to his own master again");
            // the keys are his again
            yield return Wait(0.6f);
            Assert.Greater(Pos.x, Rest.x + 1f, "he runs on");
            Assert.IsFalse(cloth.Cocoon.Visible, "nothing of the cocoon is left");
            Assert.IsTrue(cloth.ClothDrawn);
        }

        [UnityTest]
        public IEnumerator SlainInTheAir_HeComesDownBeforeTheScarfTakesHim()
        {
            yield return StartAt(new Vector3(-8f, 0.05f, 0f));
            controller.SetSpawnPoint(Rest);
            controller.Teleport(new Vector3(-8f, 30f, 0f));
            yield return null;
            float t0 = Time.time;
            Assert.IsTrue(Slay(-5f));
            yield return Until(() => health.Phase != PlayerHealth.LifePhase.Dying, 5f);
            Assert.AreEqual(PlayerHealth.LifePhase.Shrouded, health.Phase);
            Assert.Greater(Time.time - t0, PlayerHealth.FallTime + 0.1f, "a long way down: longer than the fall of a man standing");
            Assert.IsTrue(controller.IsGrounded, "he came down first");
            Assert.Less(Pos.y, 0.3f);
            // the shroud is wound on the floor he came down on
            VeilCocoon.Look shroud = default;
            yield return Until(() => health.Phase != PlayerHealth.LifePhase.Shrouded, 3f, () => { if (veil.Cocoon.Shown && veil.Cocoon.open <= 0f) shroud = veil.Cocoon; });
            Assert.IsTrue(shroud.wrap > 0f, "the scarf winds over him");
            Assert.That(shroud.centre.y - shroud.halfHeight, Is.InRange(-0.15f, 0.3f), "on the floor");
            yield return Until(() => health.Phase == PlayerHealth.LifePhase.Alive, 6f);
            Assert.AreEqual(PlayerHealth.LifePhase.Alive, health.Phase);
            Assert.AreEqual(Rest.x, Pos.x, 0.05f);
        }

        [UnityTest]
        public IEnumerator SlainOverNothing_ThereIsNoBodyToWind_HeIsRebornAllTheSame()
        {
            yield return StartAt(new Vector3(-8f, 0.05f, 0f));
            controller.SetSpawnPoint(Rest);
            int fell = 0;
            controller.Fell += () => fell++;
            // (beyond the floor's end)
            controller.Teleport(new Vector3(80f, 3f, 0f));
            yield return null;
            Assert.IsTrue(Slay(5f));
            bool shroud = false; float dark = 0f;
            yield return Until(() => health.Phase == PlayerHealth.LifePhase.Cocooned, 8f, () =>
            {
                shroud |= health.Phase == PlayerHealth.LifePhase.Shrouded && veil.Cocoon.Shown;
                dark = Mathf.Max(dark, CrimsonVeil.UI.DeathCurtain.Level);
            });
            Assert.AreEqual(PlayerHealth.LifePhase.Cocooned, health.Phase);
            Assert.IsFalse(shroud, "no shroud is wound in the air over nothing");
            Assert.Greater(dark, 0.85f, "the picture goes dark all the same");
            Assert.AreEqual(0, fell, "(dead already, the fall out of the level is not another respawn)");
            Assert.AreEqual(Rest.x, Pos.x, 0.05f);
            yield return Until(() => health.Phase == PlayerHealth.LifePhase.Alive, 5f);
            Assert.AreEqual(PlayerHealth.LifePhase.Alive, health.Phase);
            Assert.IsTrue(controller.IsGrounded);
            Assert.Greater(HeadHeight, 1.45f, "on his feet where he rested");
        }

        /// <summary>
        /// (v0.254.0, the user: "Ano samozrejme ze i pad je smrt.") Alive, fallen out of the level: it is a death like
        /// any other - what he carried is left where he last stood, the picture goes dark (no shroud: there is no
        /// body to wind it over), and he is reborn kneeling in the cocoon where he rested. Until then the fall put
        /// him back at once, whole.
        /// </summary>
        [UnityTest]
        public IEnumerator FallenOutOfTheLevel_ItIsADeath_HisCrimsonStaysWhereHeLastStood_AndHeIsRebornInTheCocoon()
        {
            yield return StartAt(new Vector3(-8f, 0.05f, 0f));
            controller.SetSpawnPoint(Rest);
            Assert.IsTrue(controller.IsGrounded);
            bool leaves = HeroProgress.DeathLeavesCrimson;
            HeroProgress.DeathLeavesCrimson = true;
            HeroProgress.TakeAllCrimson();
            HeroProgress.AddCrimson(7);
            int fell = 0, died = 0, reborn = 0;
            controller.Fell += () => fell++;
            health.Died += () => died++;
            health.Respawned += () => reborn++;
            int rebirths = health.RebirthCount, falls = health.FallDeaths;
            try
            {
                // (beyond the floor's end, a little over the line under which the level ends)
                controller.Teleport(new Vector3(80f, controller.KillY + 1.5f, 0f));
                yield return Until(() => health.Phase != PlayerHealth.LifePhase.Alive, 3f);
                Assert.AreNotEqual(PlayerHealth.LifePhase.Alive, health.Phase, "under the line he is dead, not put back");
                float at = Time.time;
                Assert.AreEqual(1, fell);
                Assert.AreEqual(1, died, "told as a death");
                Assert.AreEqual(falls + 1, health.FallDeaths);
                Assert.IsFalse(health.IsAlive);
                Assert.IsTrue(controller.Helpless);
                Assert.Less(Pos.x, 85f); Assert.Greater(Pos.x, 75f, "(not yet put back where he rested)");
                Assert.AreEqual(0, HeroProgress.Crimson, "what he carried is taken from him");
                Assert.IsTrue(CrimsonCache.Current != null, "and left to be fetched back");
                Assert.AreEqual(7, CrimsonCache.Current.Worth);
                Assert.That(CrimsonCache.Current.transform.position.x, Is.EqualTo(-8f).Within(0.3f), "where he last stood, not under the level");
                Assert.That(CrimsonCache.Current.transform.position.y, Is.EqualTo(0.05f).Within(0.2f));

                bool shroud = false; float dark = 0f;
                yield return Until(() => health.Phase == PlayerHealth.LifePhase.Cocooned, 3f, () =>
                {
                    shroud |= health.Phase == PlayerHealth.LifePhase.Shrouded && veil.Cocoon.Shown;
                    dark = Mathf.Max(dark, CrimsonVeil.UI.DeathCurtain.Level);
                });
                Assert.AreEqual(PlayerHealth.LifePhase.Cocooned, health.Phase);
                Assert.IsFalse(shroud, "no shroud is wound over nothing");
                Assert.Greater(dark, 0.85f, "the picture goes dark");
                Assert.AreEqual(Rest.x, Pos.x, 0.05f, "he is where he rested");

                bool knelt = false;
                yield return Until(() => health.Phase == PlayerHealth.LifePhase.Alive, 4f, () => knelt |= health.Kneel > 0.9f && BodyShown);
                Assert.AreEqual(PlayerHealth.LifePhase.Alive, health.Phase);
                Assert.IsTrue(knelt, "he kneels in the cocoon as after any death");
                Assert.Less(Time.time - at, 2.5f, "with no fall to watch and no shroud it is a short death");
                Assert.AreEqual(rebirths + 1, health.RebirthCount);
                Assert.AreEqual(1, reborn);
                Assert.AreEqual(1, fell, "not put back a second time");
                Assert.IsFalse(controller.Helpless);
                Assert.AreEqual(health.Model.Max, health.Model.Current, "whole again");
                Assert.IsTrue(controller.IsGrounded);
                Assert.Greater(HeadHeight, 1.45f, "on his feet");
            }
            finally
            {
                HeroProgress.DeathLeavesCrimson = leaves;
                HeroProgress.TakeAllCrimson();
                if (CrimsonCache.Current != null) UnityEngine.Object.Destroy(CrimsonCache.Current.gameObject);
            }
        }
    }

    /// <summary>A thing to strike: counts the blows that land on it and keeps the last one's knock.</summary>
    public sealed class HitDummy : MonoBehaviour, IDamageable
    {
        public int Hits { get; private set; }
        public Vector2 LastKnock { get; private set; }

        public bool ReceiveHit(in DamageInfo info)
        {
            Hits++;
            LastKnock = info.knockback;
            return true;
        }
    }
}
