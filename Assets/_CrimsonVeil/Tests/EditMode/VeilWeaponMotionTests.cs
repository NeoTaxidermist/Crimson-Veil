using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>How each weapon is held and moves: level spear, visible bow, a whip that really lashes.</summary>
    [Category("Veil")]
    public class VeilWeaponMotionTests
    {
        static Vector2[] StraightWhip(int n, int handIndex)
        {
            var rest = new Vector2[n];
            for (int i = 0; i < n; i++) rest[i] = new Vector2(Mathf.Max(0, i - handIndex) * 0.15f, 0f);
            return rest;
        }

        [Test]
        public void Whip_AtRest_FollowsTheHandleAsOnePiece()
        {
            var rest = StraightWhip(24, 4);
            var outp = new Vector2[24];
            VeilWeaponPose.WhipChain(rest, 4, _ => 30f, 0.16f, outp);
            Vector2 dir = (outp[23] - outp[4]).normalized;
            Assert.AreEqual(30f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 0.5f, "no swing: the whole lash is turned with the handle");
        }

        [Test]
        public void Whip_SwingThatStops_RollsALoopDownTheLash()
        {
            // The handle swung from up-and-back (160°) to forward (0°) during the last 0.12 s, then stopped.
            float TurnAgo(float s) => s < 0.04f ? 0f : Mathf.Lerp(0f, 160f, Mathf.InverseLerp(0.04f, 0.16f, s));
            var rest = StraightWhip(24, 4);
            var outp = new Vector2[24];
            VeilWeaponPose.WhipChain(rest, 4, TurnAgo, 0.16f, outp);

            Vector2 first = outp[6] - outp[5], lastSeg = outp[23] - outp[22];
            Assert.Greater(Vector2.Angle(first, lastSeg), 120f, "near the hand it points ahead, at the tip it still points back: a loop");
            float straight = 19 * 0.15f;
            Assert.Less(Vector2.Distance(outp[4], outp[23]), straight * 0.8f, "the loop shortens the reach until it rolls out");
        }

        [Test]
        public void Whip_CracksAfterTheHandStops()
        {
            var keys = HeroAttackChoreography.For(VeilForm.Whip);
            float stop = 0f;
            foreach (var k in keys) if (k.armR > 80f && k.armR < 110f && k.elbowR < 15f) { stop = k.t; break; }
            Assert.Greater(stop, 0f, "the hand drives forward and stops at arm's length");
            Assert.Greater(VeilWeaponPose.WhipCrackAt, stop, "the crack comes after the stop, when the loop reaches the tip");
            var window = CrimsonVeil.Combat.VeilCombatProfile.ActiveWindow(VeilForm.Whip);
            Assert.IsTrue(VeilWeaponPose.WhipCrackAt >= window.x && VeilWeaponPose.WhipCrackAt <= window.y, "the crack hits");
        }

        [Test]
        public void TheLash_IsQuick_BackOverTheShoulder_Thrown_CrackedAThirdOfASecondAfterThePress()
        {
            float d = VeilFormLibrary.AttackDuration(VeilForm.Whip);
            Assert.That(d, Is.InRange(0.4f, 0.5f), "a lash, not a slow swing of a rope (it took 0.8 s; 0.62 until v0.202, twice the sword's strike)");
            Assert.Less(VeilWeaponPose.WhipWoundAt, VeilWeaponPose.WhipThrownAt);
            Assert.Less((VeilWeaponPose.WhipThrownAt - VeilWeaponPose.WhipWoundAt) * d, 0.1f, "the throw is a snap: the hand stops within a tenth of a second");
            // the stop sends the loop down the lash: it cracks when the loop has run out, and is held taut after it
            Assert.AreEqual(VeilWeaponPose.WhipThrownAt * d + VeilWeaponPose.WhipLag, VeilWeaponPose.WhipCrackAt * d, 0.02f, "the crack: the stop and the loop's run");
            Assert.That(VeilWeaponPose.WhipCrackAt * d, Is.InRange(0.2f, 0.3f), "a quarter of a second after the press (it was over half a second, a third until v0.202)");
            Assert.Greater(VeilWeaponPose.WhipHeldTo, VeilWeaponPose.WhipCrackAt + 0.08f, "held taut for a moment");
            var window = CrimsonVeil.Combat.VeilCombatProfile.ActiveWindow(VeilForm.Whip);
            Assert.LessOrEqual(window.y, VeilWeaponPose.WhipHeldTo + 0.03f, "it hits while it is thrown out, not as it falls");

            // thrown out, the lash is all but a straight line to its tip
            var pts = VeilFormLibrary.ControlPoints(VeilForm.Whip, out _);
            Vector2 stock = pts[pts.Count - 4], tip = pts[pts.Count - 1];
            Assert.Greater(tip.x - stock.x, 3f, "over three metres of it");
            Assert.Less(Mathf.Abs(tip.y - stock.y), 0.2f, "drooping 0.4 m it reached the floor before the target");
        }

        [Test]
        public void TheLash_IsThrownFromBehindHim_AndGoesWithItsHandleWhileItIsThrown()
        {
            // as the blow begins the lash lies out behind him - where the scarf it forms from is - whatever the arm does
            Assert.AreEqual(VeilWeaponPose.WhipBack, VeilWeaponPose.WhipLashTurn(0f, -40f, 0f), 1e-3f, "level: up and back over the shoulder");
            Assert.AreEqual(90f + VeilWeaponPose.WhipBack, VeilWeaponPose.WhipLashTurn(0.05f, -40f, 90f), 1e-3f, "aimed up: down behind the hip");
            // it joins the arm as the hand arrives back there, and is the arm's from then on
            float joining = VeilWeaponPose.WhipLashTurn(0.8f * VeilWeaponPose.WhipWoundAt, 120f, 0f);
            Assert.That(joining, Is.InRange(120f, VeilWeaponPose.WhipBack));
            Assert.AreEqual(10f, VeilWeaponPose.WhipLashTurn(VeilWeaponPose.WhipWoundAt, 10f, 0f), 1e-3f);
            Assert.AreEqual(-5f, VeilWeaponPose.WhipLashTurn(VeilWeaponPose.WhipThrownAt, -5f, 0f), 1e-3f, "the throw is the arm's");
            Assert.AreEqual(-70f, VeilWeaponPose.WhipLashTurn(-1f, -70f, 0f), 1e-3f, "not lashing: it hangs from the hand");

            // from the throw to the end of the hold the whole whip follows its handle exactly; before and after it is supple
            Assert.IsFalse(VeilWeaponPose.WhipDriven(-1f), "held in the hand");
            Assert.IsFalse(VeilWeaponPose.WhipDriven(0.02f), "forming out of the scarf");
            Assert.IsTrue(VeilWeaponPose.WhipDriven(VeilWeaponPose.WhipWoundAt), "wound up");
            Assert.IsTrue(VeilWeaponPose.WhipDriven(VeilWeaponPose.WhipCrackAt), "the crack");
            Assert.IsFalse(VeilWeaponPose.WhipDriven(VeilWeaponPose.WhipHeldTo + 0.05f), "let fall");
            Assert.Greater(VeilController.WhipCoilDelay, 0.15f, "between the blows of a combo it stays out: it is not coiled and thrown again");
        }

        [Test]
        public void TheLashLetGo_FallsFromTheStockInARopesCurve_AndLiesOnTheFloor()
        {
            // (after the crack the lash was the cloth's: it stood out level in the air and the scarf's own shape, pulling
            // its soft end back behind his neck, crumpled it into ripples - up to 19 bends in 30 nodes)
            Assert.IsFalse(VeilWeaponPose.WhipFalls(-1f), "between blows it holds its flourish in the air (the concept)");
            Assert.IsFalse(VeilWeaponPose.WhipFalls(VeilWeaponPose.WhipCrackAt), "thrown: taut");
            Assert.IsFalse(VeilWeaponPose.WhipFalls(VeilWeaponPose.WhipHeldTo));
            Assert.IsTrue(VeilWeaponPose.WhipFalls(VeilWeaponPose.WhipHeldTo + 0.01f), "cracked and held: let fall");
            Assert.AreEqual(0f, VeilWeaponPose.WhipSlackAt(0f, 1f), 1e-5f);
            Assert.AreEqual(1f, VeilWeaponPose.WhipSlackAt(1f, 0f), 1e-4f, "wholly slack: right up to the stock");
            Assert.Greater(VeilWeaponPose.WhipSlackAt(0.5f, 1f), VeilWeaponPose.WhipSlackAt(0.5f, 0f) + 0.1f, "the tip, which nothing holds, goes first");

            const int n = 30, hand = 4;
            var lash = StraightWhip(n, hand);   // thrown out level, 3.75 m of it, the hand a metre over the floor
            var outp = new Vector2[n];
            System.Func<Vector2, float> floor = _ => -1f;
            float lies = -1f + VeilWeaponPose.WhipOnFloor;
            VeilWeaponPose.WhipSlack(lash, hand, 0f, floor, null, outp);
            for (int i = 0; i < n; i++) Assert.Less(Vector2.Distance(lash[i], outp[i]), 1e-4f, "taut: as it was thrown");
            foreach (float slack in new[] { 0.25f, 0.5f, 0.75f, 1f })
            {
                VeilWeaponPose.WhipSlack(lash, hand, slack, floor, null, outp);
                float length = 0f, sharpest = 0f;
                for (int i = hand + 1; i < n; i++)
                {
                    length += Vector2.Distance(outp[i - 1], outp[i]);
                    Assert.GreaterOrEqual(outp[i].y, lies - 1e-3f, $"never under the floor ({slack})");
                    if (i < n - 1) sharpest = Mathf.Max(sharpest, Vector2.Angle(outp[i] - outp[i - 1], outp[i + 1] - outp[i]));
                }
                Assert.AreEqual(0.15f * (n - 1 - hand), length, 0.02f, $"it keeps its length ({slack})");
                Assert.Less(sharpest, VeilWeaponPose.WhipSlackBend + 12f, $"one curve, no corner in it ({slack})");
            }
            // wholly slack it curves down from the stock, comes down onto the floor and lies along it, the way it was thrown
            Assert.Less(outp[hand + 3].y, -0.1f, "down from the stock");
            Assert.AreEqual(lies, outp[n - 1].y, 1e-3f, "its end on the floor");
            Assert.Greater(outp[n - 1].x, 1.5f, "ahead of him");
            int lying = 0;
            for (int i = hand + 1; i < n; i++) if (Mathf.Abs(outp[i].y - lies) < 1e-3f) lying++;
            Assert.Greater(lying, 8, "a good length of it lies on the floor");
            Assert.AreEqual(-90f, VeilWeaponPose.WhipHang(5f, 1f), 1e-3f, "high up it hangs straight down");
            Assert.AreEqual(-VeilWeaponPose.WhipLandAngle, VeilWeaponPose.WhipHang(0f, 1f), 1e-3f, "at the floor it runs along it, still a little down: it is laid onto it - no corner where it lands");
            Assert.AreEqual(-180f + VeilWeaponPose.WhipLandAngle, VeilWeaponPose.WhipHang(0f, -1f), 1e-3f, "...the way it was going");
            Assert.That(VeilWeaponPose.WhipLandAngle, Is.InRange(3f, VeilWeaponPose.WhipSlackBend), "down enough to land, less than one piece's bend");
        }

        [Test]
        public void TheSlackLash_MeetingAWall_DropsDownItsFace_AndGoesIntoItAtItsFoot()
        {
            // (v0.215.2, the user: "ten bic se pri mavnuti u zdi brutalne zalomi o zem a zahne se za postavu" - it ran
            // back from the wall's foot along the floor, behind him)
            const int n = 30, hand = 4;
            var lash = StraightWhip(n, hand);
            var outp = new Vector2[n];
            System.Func<Vector2, float> floor = _ => -1f;
            System.Func<Vector2, bool> wall = p => p.x > 1.5f;
            VeilWeaponPose.WhipSlack(lash, hand, 1f, floor, wall, outp);
            float furthest = 0f, length = 0f;
            for (int i = hand + 1; i < n; i++)
            {
                length += Vector2.Distance(outp[i - 1], outp[i]);
                bool inStone = outp[i].x > 1.5f + 1e-3f;
                if (!inStone) furthest = Mathf.Max(furthest, outp[i].x);
                else Assert.LessOrEqual(outp[i].y, -1f + VeilWeaponPose.WhipOnFloor + 1e-3f, "only at the wall's foot it goes into it, out of sight");
                Assert.GreaterOrEqual(outp[i].x, lash[hand].x - 1e-3f, "never back behind his hand");
            }
            Assert.Greater(furthest, 1.3f, "up to the wall");
            Assert.AreEqual(0.15f * (n - 1 - hand), length, 0.16f, "all of it still there (but a piece at the foot)");
            for (int i = hand + 2; i < n; i++)
            {
                Vector2 d0 = outp[i - 1] - outp[i - 2], d1 = outp[i] - outp[i - 1];
                if (d0.sqrMagnitude > 1e-6f && d1.sqrMagnitude > 1e-6f)
                    Assert.Less(Vector2.Angle(d0, d1), 95f, "no fold back on itself, piece " + i);
            }
            // thrown, taut, it meets the wall just the same: what the wall stops falls down its face
            VeilWeaponPose.WhipSlack(lash, hand, 0f, floor, wall, outp);
            float thrown = 0f, kept = 0f;
            for (int i = hand + 1; i < n; i++)
            {
                if (outp[i].y > -1f + VeilWeaponPose.WhipOnFloor + 1e-3f) thrown = Mathf.Max(thrown, outp[i].x);
                kept += Vector2.Distance(outp[i - 1], outp[i]);
            }
            Assert.LessOrEqual(thrown, 1.5f + 1e-3f, "thrown at a wall it does not go through it (over its foot)");
            Assert.AreEqual(0.15f * (n - 1 - hand), kept, 0.16f);
            for (int i = hand + 1; i < n && lash[i].x < 1.4f; i++)
                Assert.Less(Vector2.Distance(lash[i], outp[i]), 1e-3f, "and short of the wall it is as it was thrown");
            // with no wall in its way the thrown lash is untouched
            VeilWeaponPose.WhipSlack(lash, hand, 0f, floor, _ => false, outp);
            for (int i = 0; i < n; i++) Assert.Less(Vector2.Distance(lash[i], outp[i]), 1e-3f);
        }

        [Test]
        public void HangingStraightUnderTheRing_TheRopeDoesNotLeapFromSideToSide()
        {
            // (its sag went to whichever side was the lower: hanging still, a hair's breadth either way, the middle of
            // the rope leapt 6 cm from one side to the other)
            var ring = new Vector2(0f, 6f);
            for (float along = 0.05f; along <= 1f; along += 0.05f)
            {
                Vector2 left = VeilWeaponPose.WhipOnRing(new Vector2(-0.001f, 2f), ring, along, 0f);
                Vector2 right = VeilWeaponPose.WhipOnRing(new Vector2(0.001f, 2f), ring, along, 0f);
                Assert.Less(Vector2.Distance(left, right), 0.004f, $"at {along:F2} of the lash");
            }
            // straight under the ring the rope does not sag; lying across, it sags down
            Vector2 mid = VeilWeaponPose.WhipOnRing(new Vector2(0f, 2f), ring, VeilWeaponPose.RopeTaut * 0.5f, 0f);
            Assert.AreEqual(VeilWeaponPose.RingWind * 0.5f, Mathf.Abs(mid.x), 0.002f, "straight: only on its way to the side of the iron");
            Vector2 a = new Vector2(-4f, 4f), b = new Vector2(4f, 4f);
            foreach (var grip in new[] { a, b })
            {
                Vector2 dir = (ring - grip).normalized;
                Vector2 chord = Vector2.Lerp(grip, ring - dir * VeilWeaponPose.RingRim + new Vector2(-dir.y, dir.x) * VeilWeaponPose.RingWind, 0.5f);
                Assert.Less(VeilWeaponPose.WhipOnRing(grip, ring, VeilWeaponPose.RopeTaut * 0.5f, 0f).y, chord.y - 0.01f, "across: it sags down, from either side");
            }
        }

        [Test]
        public void RoundARing_TheWhipRunsTautToTheIron_IsWoundRoundIt_AndItsEndHangsFromTheKnot()
        {
            // (its line used to end in the middle of the ring's hole, and the cloth did not keep to it: its end hung up to
            // 2 m short of the ring, and close under the ring the rope - a metre longer than the way there - rippled)
            foreach (var grip in new[] { new Vector2(0.5f, 1.4f), new Vector2(3.5f, 2f), new Vector2(2.1f, 5f) })
            {
                var ring = new Vector2(2f, 6f);
                Vector2 dir = (ring - grip).normalized;
                Vector2 iron = ring - dir * VeilWeaponPose.RingRim;
                Assert.Less(Vector2.Distance(grip, VeilWeaponPose.WhipOnRing(grip, ring, 0f, 0f)), 1e-4f, "from the hand");
                float gone = -1f;
                for (float along = 0f; along <= VeilWeaponPose.RopeTaut; along += 0.02f)
                {
                    Vector2 p = VeilWeaponPose.WhipOnRing(grip, ring, along, 0f) - grip;
                    Assert.Less(Mathf.Abs(p.x * dir.y - p.y * dir.x), VeilWeaponPose.RingWind + 0.04f, "taut: on the straight line, barely a sag");
                    float on = Vector2.Dot(p, dir);
                    Assert.Greater(on, gone, "running on towards the ring all the way");
                    gone = on;
                }
                Vector2 touch = VeilWeaponPose.WhipOnRing(grip, ring, VeilWeaponPose.RopeTaut, 0f);
                Assert.AreEqual(VeilWeaponPose.RingWind, Vector2.Distance(touch, iron), 1e-3f, "it meets the ring's iron (not the air in its middle)");
                for (float along = VeilWeaponPose.RopeTaut; along <= VeilWeaponPose.RopeWound; along += 0.01f)
                    Assert.AreEqual(VeilWeaponPose.RingWind, Vector2.Distance(VeilWeaponPose.WhipOnRing(grip, ring, along, 0f), iron), 1e-3f, "wound round the iron");
                Vector2 before = touch - VeilWeaponPose.WhipOnRing(grip, ring, VeilWeaponPose.RopeTaut - 0.01f, 0f);
                Vector2 after = VeilWeaponPose.WhipOnRing(grip, ring, VeilWeaponPose.RopeTaut + 0.01f, 0f) - touch;
                Assert.Less(Vector2.Angle(before, after), 35f, "no corner where it goes round");
                Vector2 knot = VeilWeaponPose.WhipOnRing(grip, ring, VeilWeaponPose.RopeWound, 0f), end = VeilWeaponPose.WhipOnRing(grip, ring, 1f, 0f);
                Assert.AreEqual(VeilWeaponPose.RopeEnd, knot.y - end.y, 1e-3f, "its end hangs down from the knot");
                Assert.AreEqual(knot.x, end.x, 1e-3f);
                Assert.AreEqual(0.08f, VeilWeaponPose.WhipOnRing(grip, ring, 1f, 0.08f).x - end.x, 1e-3f, "swayed by his swing");
            }
            Assert.That(VeilWeaponPose.RingRim, Is.InRange(0.28f, 0.4f), "the ring's iron (its rim runs from 0.28 to 0.40 m)");
        }

        [Test]
        public void LetGoOfTheRing_TheRopeIsReeledInAlongItsOwnLine_AndNothingLeaps()
        {
            // (unrolled into the scarf neck first, like the short weapons, the first pieces to turn swung the whole rope
            // round with them: its tip leapt 3 to 5 m in a frame)
            const int n = 30;
            var dir = new Vector2(0.6f, 0.8f);
            var rope = new Vector2[n];
            var behind = new Vector2[n];   // (the line the scarf is laid on: up behind him, as he drops from the ring)
            var up = new Vector2(-0.8f, 0.6f);
            for (int i = 0; i < n; i++)
            {
                rope[i] = dir * (5f * i / (n - 1));
                behind[i] = up * (3f * i / (n - 1));
            }
            var was = new Vector2[n];
            var now = new Vector2[n];
            var guide = new float[n];
            VeilTransform.ReelIn(rope, behind, 0f, was, guide);
            for (int i = 0; i < n; i++) Assert.Less(Vector2.Distance(was[i], rope[i]), 1e-3f, "it starts where the rope hangs");
            Assert.AreEqual(1f, guide[n - 1], 1e-4f, "led all the way");
            Assert.AreEqual(0f, guide[0], "the neck is the neck");
            float worst = 0f;
            for (float melt = 0.02f; melt <= 1.0001f; melt += 0.02f)
            {
                VeilTransform.ReelIn(rope, behind, melt, now, guide);
                for (int i = 0; i < n; i++)
                {
                    worst = Mathf.Max(worst, Vector2.Distance(was[i], now[i]));
                    // every node keeps to the one path: on the rope's own line, or on the scarf's
                    float offRope = Mathf.Abs(now[i].x * dir.y - now[i].y * dir.x), offScarf = Mathf.Abs(now[i].x * up.y - now[i].y * up.x);
                    Assert.Less(Mathf.Min(offRope, offScarf), 0.02f, $"node {i} at {melt:F2}: on the path");
                    was[i] = now[i];
                }
            }
            Assert.Less(worst, 0.45f, "no node leaps (8 m of path in 35 fiftieths of the melt: a third of a metre a step at most)");
            for (int i = 0; i < n; i++)
                Assert.Less(Vector2.Distance(now[i], behind[i]), 1e-3f, "at the end every node is on its own place in the scarf's line: the cloth takes it over where it lies");
            Assert.AreEqual(0f, guide[n - 1], 1e-4f, "handed over to the cloth");
            VeilTransform.ReelIn(rope, behind, 0.9f, now, guide);
            Assert.That(guide[n - 1], Is.InRange(0.5f, 1f), "still led as it arrives (a guide of an eighth let the cloth's springs have it)");
            Assert.Less(Vector2.Distance(new Vector2(1.5f, 2f), VeilTransform.AlongLine(rope, 2.5f)), 1e-3f);
            Assert.Less(Vector2.Distance(rope[n - 1], VeilTransform.AlongLine(rope, 99f)), 1e-4f, "past its end: its end");
        }

        [Test]
        public void Spear_IsLevel_AndDoesNotTiltWithTheArm()
        {
            var pts = VeilFormLibrary.ControlPoints(VeilForm.Spear, out int start);
            Assert.AreEqual(pts[start].y, pts[pts.Count - 1].y, 1e-4f, "the shaft points straight ahead");
            Assert.AreEqual(0f, VeilWeaponPose.ForearmFollow(VeilForm.Spear), "the arm pushes it, it doesn't rotate it");
            Assert.AreEqual(0f, VeilWeaponPose.CarryFactor(VeilForm.Spear));
        }

        [Test]
        public void Spear_IsHeldAlongTheShaft_RunningOnFromTheFist()
        {
            // the concept (veil_forms_v1 panel 4): the spear runs on ahead from his fist, a stub of it behind
            var pts = VeilFormLibrary.ControlPoints(VeilForm.Spear, out int start);
            Vector2 butt = pts[start], tip = pts[pts.Count - 1], hand = VeilFormLibrary.Hand;
            Assert.That(hand.x - butt.x, Is.InRange(0.15f, 0.5f), "a stub of the shaft behind the fist");
            Assert.Greater(tip.x - hand.x, 1.8f, "most of the shaft is in front");
            Assert.IsTrue(pts.Contains(hand), "the shaft passes through the fist");
        }

        [Test]
        public void Bow_HeldInItsUpperThird_StringIsVisible()
        {
            var range = VeilFormLibrary.BowStringRange;
            var pts = new Vector2[64];
            float hf = VeilFormLibrary.BuildShape(VeilForm.Bow, pts);
            // Held in its upper third, as the concept's bow: the lower limb (lower tip → grip) is the longer.
            Assert.Greater(1f - range.y, range.x - hf, "the lower limb is the longer");
            Assert.Greater(VeilFormLibrary.BowBraceHeight, 0.15f, "a clear gap between grip and string");
            Assert.Less(VeilFormLibrary.Width(VeilForm.Bow), VeilFormLibrary.BowBraceHeight, "limbs thinner than the gap: it reads as a bow");
        }

        [Test]
        public void Bow_IsHeldOutInFront_NotHiddenByTheBody()
        {
            Assert.Greater(HeroPoseSolver.HoldArmFor(VeilForm.Bow), 65f, "bow arm extended forward");
            HeroPoseSolver.WeaponHold(VeilForm.Bow, 0f, out _, out float elbow);
            Assert.Less(elbow, 15f, "arm nearly straight");
            // (the concept's limbs sweep 0.4 m back from the fist; his torso is some 0.5 m behind it)
            Assert.Less(VeilFormLibrary.BowLimbReachBack, 0.45f, "the limbs don't curl back into the torso");
            Assert.AreEqual(0f, VeilWeaponPose.ForearmFollow(VeilForm.Bow), "stays upright");
        }

        [Test]
        public void Bow_IsARecurveBowWithAString()
        {
            var pts = VeilFormLibrary.ControlPoints(VeilForm.Bow, out int grip);
            Assert.AreEqual(VeilFormLibrary.Hand, pts[grip], "the scarf runs from the neck to the hand first");
            Assert.AreEqual(VeilFormLibrary.Hand + VeilFormLibrary.BowGripOffset, pts[pts.Count - 1], "the lower limb ends back in the grip");
            float top = float.MinValue, bottom = float.MaxValue;
            foreach (var p in pts) { top = Mathf.Max(top, p.y); bottom = Mathf.Min(bottom, p.y); }
            // (held in its upper third, as the concept's: 0.57 m over the fist, 0.73 m under it)
            Assert.That(top - VeilFormLibrary.Hand.y, Is.InRange(0.5f, 0.65f), "upper limb: a bow, not a pole");
            Assert.That(VeilFormLibrary.Hand.y - bottom, Is.InRange(0.65f, 0.8f), "lower limb, the longer");
            // the string drawn back into a V to his chest, the arrow nocked at its point (the concept's)
            float back = float.MaxValue;
            for (int i = grip; i < pts.Count; i++) back = Mathf.Min(back, pts[i].x);
            Assert.Less(back, VeilFormLibrary.Hand.x - 0.4f, "the string's V reaches back to his chest");

            var range = VeilFormLibrary.BowStringRange;
            Assert.That(range.x, Is.InRange(0.2f, 0.6f));
            Assert.Greater(range.y - range.x, 0.25f, "the string spans tip to tip");
            Assert.AreEqual(1f, VeilFormLibrary.BowStringWeight((range.x + range.y) * 0.5f), 1e-4f);
            Assert.AreEqual(0f, VeilFormLibrary.BowStringWeight(range.x * 0.5f), 1e-4f, "limbs are not string");
        }

        [Test]
        public void Bow_StringIsDrawnThenSnapsBack()
        {
            Assert.AreEqual(0f, VeilWeaponPose.BowDraw(-1f));
            Assert.AreEqual(0f, VeilWeaponPose.BowDraw(0.02f), 1e-4f);
            Assert.AreEqual(0f, VeilWeaponPose.BowDraw(VeilWeaponPose.BowDrawFrom), 1e-4f, "the string is taken once the bow has formed");
            Assert.AreEqual(1f, VeilWeaponPose.BowDraw(VeilWeaponPose.BowLooseAt - 0.01f), 1e-4f, "full draw before the release");
            Assert.AreEqual(0f, VeilWeaponPose.BowDraw(VeilWeaponPose.BowLooseAt + 0.05f), 1e-4f, "snapped straight after the release");
        }

        [Test]
        public void Bow_IsLoosedOnceItHasFormed_AndDrawnForAQuarterSecondBefore()
        {
            // (the user: the drawing must be seen - loosed at 0.22 s, the arrow left while the bow was still forming)
            float duration = VeilFormLibrary.AttackDuration(VeilForm.Bow);
            float loose = VeilWeaponPose.BowLooseAt * duration, from = VeilWeaponPose.BowDrawFrom * duration;
            Assert.GreaterOrEqual(from, VeilTransform.FormMorphTime(VeilForm.Bow, 0f) - 0.05f, "the string is taken as the bow is formed");
            Assert.GreaterOrEqual(loose - from, 0.22f, "the draw is long enough to be seen");
            Assert.LessOrEqual(loose, 0.5f, "the arrow still leaves within half a second of the press");
        }

        [Test]
        public void Whip_RestsAsTheConceptsFlourish_InTheAir()
        {
            // the concept (veil_forms_v1 panel 3): out of the fist, a dip, then up into a loop winding into a spiral
            var extended = new Vector2[64];
            var rest = new Vector2[64];
            float hfExt = VeilFormLibrary.BuildShape(VeilForm.Whip, extended);
            float hfRest = VeilFormLibrary.BuildWhipCoil(rest);
            Assert.AreEqual(hfExt, hfRest, 0.01f, "same ribbon, same length: the hand sits at the same place");
            int hand = Mathf.CeilToInt(hfExt * 63);
            float lowest = float.MaxValue, highest = float.MinValue;
            for (int i = hand; i < 64; i++) { lowest = Mathf.Min(lowest, rest[i].y); highest = Mathf.Max(highest, rest[i].y); }
            Assert.Greater(lowest, VeilFormLibrary.Hand.y - 0.45f, "in the air, never down on the floor");
            Assert.Greater(highest, VeilFormLibrary.Hand.y + 0.4f, "its loop rises above the fist");
            // the end winds inside the loop: nearer its middle than the loop's reach
            Vector2 mid = Vector2.zero; int n = 0;
            for (int i = hand + (64 - hand) / 2; i < 64; i++) { mid += rest[i]; n++; }
            mid /= n;
            Assert.Less(Vector2.Distance(rest[63], mid), 0.35f, "the end winds into the spiral");
        }

        [Test]
        public void Whip_UncoilsDuringTheWindUp_FromTheHandOut()
        {
            Assert.AreEqual(0f, VeilWeaponPose.WhipUncoil(-1f), "coiled when not attacking");
            Assert.AreEqual(1f, VeilWeaponPose.WhipUncoil(0.42f), 1e-4f, "fully out before the throw");
            Assert.Greater(VeilWeaponPose.WhipNodeOpen(0.4f, 0.1f), VeilWeaponPose.WhipNodeOpen(0.4f, 0.9f), "pays out from the hand");
            Assert.AreEqual(1f, VeilWeaponPose.WhipNodeOpen(1f, 1f), 1e-4f);
            Assert.Greater(VeilController.WhipCoilTime, 0.2f, "coils back smoothly, not instantly");
        }

        [Test]
        public void Weapon_IsInFrontOfTheHero_ClothBehind()
        {
            Assert.AreEqual(0f, VeilSimulation.WeaponDepthBlend(0f), 1e-4f);
            Assert.AreEqual(1f, VeilSimulation.WeaponDepthBlend(VeilFormLibrary.Hardness(VeilForm.Bow) * 0.9f), 1e-4f);
            Assert.Greater(new VeilSettings().weaponDepth, 0.15f);
        }

        // The user (a clip of a game whose cuts read at a glance): "rychlý, predikovatelný, nechává za sebou stopu útoku".
        [Test]
        public void TheSword_WindsUpInAFlash_CutsInATenth_AndHoldsItsFollowThrough()
        {
            float d = VeilFormLibrary.AttackDuration(VeilForm.Sword);
            var window = CrimsonVeil.Combat.VeilCombatProfile.ActiveWindow(VeilForm.Sword);
            // the clock's cut is the active window, exactly
            Assert.AreEqual(window.x, VeilWeaponPose.PoseTime(VeilForm.Sword, VeilWeaponPose.SwordCutFrom), 1e-4f);
            Assert.AreEqual(window.y, VeilWeaponPose.PoseTime(VeilForm.Sword, VeilWeaponPose.SwordCutTo), 1e-4f);
            float last = -1f;
            for (int i = 0; i <= 100; i++)
            {
                float t = VeilWeaponPose.PoseTime(VeilForm.Sword, i / 100f);
                Assert.GreaterOrEqual(t, last, "the poses never run back");
                last = t;
            }
            Assert.AreEqual(1f, last, 1e-4f);
            Assert.LessOrEqual(VeilController.CastStartup + VeilWeaponPose.SwordCutFrom * d, 0.13f, "it cuts a tenth of a second after the press");
            Assert.LessOrEqual((VeilWeaponPose.SwordCutTo - VeilWeaponPose.SwordCutFrom) * d, 0.11f, "the whole cut in about a tenth");
            Assert.GreaterOrEqual((VeilWeaponPose.SwordHeldTo - VeilWeaponPose.SwordCutTo) * d, 0.2f, "the follow-through is held to be seen");
            // the whip keeps its clock (its crack runs down the lash in seconds); the spear and the shield are paced
            Assert.AreEqual(0.4f, VeilWeaponPose.PoseTime(VeilForm.Whip, 0.4f), 1e-6f);
            foreach (var form in new[] { VeilForm.Spear, VeilForm.Shield })
            {
                var w = CrimsonVeil.Combat.VeilCombatProfile.ActiveWindow(form);
                Assert.IsTrue(VeilWeaponPose.Paced(form, out var pace));
                Assert.AreEqual(w.x, VeilWeaponPose.PoseTime(form, pace.from), 1e-4f);
                Assert.LessOrEqual(VeilController.CastStartup + pace.from * VeilFormLibrary.AttackDuration(form), 0.13f, $"{form}: it strikes at once");
            }
        }

        // The user: "meč má tři různé oblouky: shora dopředu, zespodu nahoru a jako třetí otočku kolem sebe".
        [Test]
        public void TheSwordsChain_CutsDown_ThenUp_ThenOnceRoundHim()
        {
            float Swept(int step) => VeilWeaponPose.SwordArc(0.6f, step) - VeilWeaponPose.SwordArc(0.2f, step);
            Assert.Less(Swept(0), -120f, "the first cuts down, from over the head");
            Assert.Greater(VeilWeaponPose.SwordArc(0.2f, 0), 90f);
            Assert.Greater(Swept(1), 150f, "the second up, from below");
            Assert.Less(VeilWeaponPose.SwordArc(0.2f, 1), -80f, "(from down at his feet)");
            Assert.Greater(VeilWeaponPose.SwordArc(0.6f, 1), 45f, "(to high before him)");
            Assert.Less(VeilWeaponPose.SwordArc(0.6f, 1), 85f, "(not over and behind his head: the user, v0.202)");
            Assert.Less(Swept(2), -280f, "the finisher round him, behind, over and down");
            Assert.Greater(VeilWeaponPose.SwordArc(0.2f, 2), 250f, "(from straight down at his feet, not ahead: it strikes as it ends)");
            Assert.AreEqual(-30f, VeilWeaponPose.SwordArc(0.56f, 2), 1f, "(ending low far before him)");
            // each sweeps smoothly: no step of more than a few degrees between two frames at 120 fps
            for (int s = 0; s < 3; s++)
                for (int i = 1; i <= 120; i++)
                {
                    float a = VeilWeaponPose.SwordArc((i - 1) / 120f, s), b = VeilWeaponPose.SwordArc(i / 120f, s);
                    Assert.Less(Mathf.Abs(b - a), 40f, $"cut {s} at {i / 120f:F2}");
                }
        }

        // The spear's and the whip's chains have their three ways too, like the sword's (v0.201). Since v0.204 each of the
        // spear's is a straight thrust along its own line, never turned round the fist through it (the shaft broke at the
        // hand): straight, rising, straight and furthest.
        [Test]
        public void TheSpearsChain_Straight_ThenRising_ThenStraightAndFurthest_NeverTurnedThroughAThrust()
        {
            for (int s = 0; s < 3; s++)
                for (int i = 0; i <= 100; i++) Assert.AreEqual(0f, VeilWeaponPose.SpearTurn(i / 100f, s), $"thrust {s} is not turned through");
            Assert.AreEqual(0f, VeilWeaponPose.SpearChainAim(0), "the first goes straight");
            Assert.Greater(VeilWeaponPose.SpearChainAim(1), 15f, "the second rises");
            Assert.Less(VeilWeaponPose.SpearChainAim(1), CrimsonVeil.Veil.VeilController.SwordWrittenAim, "still a level blow");
            Assert.AreEqual(0f, VeilWeaponPose.SpearChainAim(2), "the finisher straight");
            Assert.Greater(VeilWeaponPose.SpearReach(2), 1.2f, "furthest");
            Assert.AreEqual(1f, VeilWeaponPose.SpearReach(0));
        }

        [Test]
        public void TheWhipsChain_OverTheTop_ThenUnderhand_ThenAGreatLashDownOntoTheFloor()
        {
            float wound = VeilWeaponPose.WhipWoundAt - 0.01f, thrown = VeilWeaponPose.WhipThrownAt + 0.01f;
            for (int i = 0; i <= 100; i++)
                Assert.AreEqual(VeilWeaponPose.WhipBlowTurn(i / 100f, 0f), VeilWeaponPose.WhipBlowTurn(i / 100f, 0f, 0), 1e-4f, "the first as ever");
            Assert.Less(VeilWeaponPose.WhipBlowTurn(wound, 0f, 1), -90f, "the second wound low behind him");
            Assert.Greater(VeilWeaponPose.WhipBlowTurn(thrown, 0f, 1), 10f, "thrown up a little over the aim");
            Assert.Greater(VeilWeaponPose.WhipBlowTurn(wound, 0f, 2), 180f, "the finisher wound further round behind");
            Assert.Less(VeilWeaponPose.WhipBlowTurn(thrown, 0f, 2), -10f, "brought down onto the floor ahead");
            // it goes over the top: half way through the throw it is up over his head
            float mid = (VeilWeaponPose.WhipWoundAt + VeilWeaponPose.WhipThrownAt) * 0.5f;
            Assert.Greater(VeilWeaponPose.WhipBlowTurn(mid, 0f, 2), 45f);
            Assert.AreEqual(VeilWeaponPose.WhipBlowTurn(0.3f, 60f), VeilWeaponPose.WhipBlowTurn(0.3f, 60f, 2), 1e-4f, "aimed steeply up, always the first");
        }

        // The user: "hlavně při útoku nad hlavu musí jakoby opsat hezký oblouk, aby se to dalo používat třeba na hejno vran"
        [Test]
        public void TheWhipAimedUp_SweepsOneArcFromBehindOverHisHeadToBeforeHim()
        {
            float aim = 90f;
            Assert.AreEqual(aim + VeilWeaponPose.WhipOverheadBack, VeilWeaponPose.WhipBlowTurn(0.1f, aim), 1e-3f, "wound up behind him");
            Assert.That(VeilWeaponPose.WhipBlowTurn(0.1f, aim), Is.InRange(145f, 175f), "behind him, a little over his shoulder");
            float prev = VeilWeaponPose.WhipBlowTurn(VeilWeaponPose.WhipOverheadSetOff, aim);
            for (int i = 1; i <= 20; i++)
            {
                float t = Mathf.Lerp(VeilWeaponPose.WhipOverheadSetOff, VeilWeaponPose.WhipOverheadThrownAt, i / 20f);
                float turn = VeilWeaponPose.WhipBlowTurn(t, aim);
                Assert.LessOrEqual(turn, prev + 1e-3f, "one way round, over the top: never back");
                prev = turn;
            }
            float mid = (VeilWeaponPose.WhipOverheadSetOff + VeilWeaponPose.WhipOverheadThrownAt) * 0.5f;
            // (the user: "nemůže to být až takový půlkruh", "nemá tu eleganci biče": eased in and stopped short, up
            // before him, not swept evenly down to the level)
            Assert.Greater(VeilWeaponPose.WhipBlowTurn(mid, aim), aim + 20f, "eased in: half way through the time it is still behind");
            Assert.That(VeilWeaponPose.WhipBlowTurn(VeilWeaponPose.WhipOverheadThrownAt, aim), Is.InRange(30f, 60f), "it stops up before him");
            for (int step = 0; step < 3; step++)
                Assert.AreEqual(VeilWeaponPose.WhipBlowTurn(mid, aim), VeilWeaponPose.WhipBlowTurn(mid, aim, step), 1e-4f, "every blow of a chain aimed up is the same arc");
            // (the user: "to pole nad hlavou je malé": the lash still reaches out far - a loop rolls up it, but shorter
            // than the level lash's, which curled it into a hook over his head)
            Assert.That(VeilWeaponPose.WhipLagFor(aim) / VeilWeaponPose.WhipLag, Is.InRange(0.35f, 0.75f), "a loop rolls up the overhead lash");
            Assert.AreEqual(VeilWeaponPose.WhipLag, VeilWeaponPose.WhipLagFor(0f), 1e-6f, "the level one keeps its loop and crack");
        }

        [Test]
        public void TheSwordsCut_IsWritten_FromOverTheHead_DownToTheFloorAhead_TheSameEveryTime()
        {
            var window = CrimsonVeil.Combat.VeilCombatProfile.ActiveWindow(VeilForm.Sword);
            Assert.GreaterOrEqual(VeilWeaponPose.SwordArc(window.x), 100f, "it starts over the head");
            Assert.LessOrEqual(VeilWeaponPose.SwordArc(window.y), -20f, "and ends low ahead");
            Assert.Greater(VeilWeaponPose.SwordArc(window.y), -45f, "not into the floor");
            float last = 999f;
            for (int i = 0; i <= 40; i++)
            {
                float t = Mathf.Lerp(window.x, window.y, i / 40f);
                float a = VeilWeaponPose.SwordArc(t);
                Assert.LessOrEqual(a, last, "one sweep, forward and down");
                last = a;
                Assert.AreEqual(1f, VeilWeaponPose.SwordArcWeight(t), 1e-4f, "all through the cut the blade is on its arc");
            }
            Assert.AreEqual(0f, VeilWeaponPose.SwordArcWeight(0f), 1e-4f, "it starts from the arm's own hold");
            Assert.AreEqual(0f, VeilWeaponPose.SwordArcWeight(1f), 1e-4f, "and is given back to it");
        }
    }
}
