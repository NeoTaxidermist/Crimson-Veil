using CrimsonVeil.Combat;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>The Plague Doctor's rules without the engine (v0.120).</summary>
    [Category("Combat")]
    public class PlagueLogicTests
    {
        static PlagueDoctor.State Pick(float d, out int step, bool cane = true, bool miasma = true, bool vial = true, bool vanish = true, bool faces = true, float above = 0f, bool crows = false)
            => PlagueLogic.Choose(new PlagueLogic.Situation
            {
                sees = true, facesHero = faces, distance = d, heroAbove = above,
                caneReady = cane, miasmaReady = miasma, vialReady = vial, vanishReady = vanish, crowsReady = crows,
            }, out step);

        [Test]
        public void TheCrows_FlyAtAHeroOutOfReach_BeforeTheVial()
        {
            Assert.AreEqual(PlagueDoctor.State.CrowWindup, Pick(6f, out _, crows: true));
            Assert.AreEqual(PlagueDoctor.State.CaneWindup, Pick(2.2f, out _, crows: true), "in the cane's reach: the cane");
            Assert.AreEqual(PlagueDoctor.State.VialWindup, Pick(11f, out _, crows: true), "too far for them: the vial");
        }

        [Test]
        public void HisPhases_TheMaskCracksUnderHalf_TheHallDrownsUnderAFifth()
        {
            Assert.AreEqual(1, PlagueLogic.PhaseAt(1f));
            Assert.AreEqual(1, PlagueLogic.PhaseAt(0.51f));
            Assert.AreEqual(2, PlagueLogic.PhaseAt(0.5f));
            Assert.AreEqual(2, PlagueLogic.PhaseAt(0.21f));
            Assert.AreEqual(3, PlagueLogic.PhaseAt(0.2f));
            Assert.AreEqual(3, PlagueLogic.PhaseAt(0f));
        }

        [Test]
        public void Crowded_OrGotBehind_HeVanishes()
        {
            Assert.AreEqual(PlagueDoctor.State.Vanish, Pick(1f, out _));
            Assert.AreEqual(PlagueDoctor.State.Vanish, Pick(3f, out _, faces: false));
            Assert.AreEqual(PlagueDoctor.State.CaneWindup, Pick(1f, out _, vanish: false), "the vanish not ready: the cane");
        }

        [Test]
        public void InReach_TheCane_NearerTheMiasma_FurtherTheVial()
        {
            Assert.AreEqual(PlagueDoctor.State.CaneWindup, Pick(2.2f, out _));
            Assert.AreEqual(PlagueDoctor.State.MiasmaWindup, Pick(4.5f, out _));
            Assert.AreEqual(PlagueDoctor.State.VialWindup, Pick(4.5f, out _, miasma: false));
            Assert.AreEqual(PlagueDoctor.State.VialWindup, Pick(9f, out _));
        }

        [Test]
        public void NothingReady_HeKeepsTheHeroAtArmsLength()
        {
            Assert.AreEqual(PlagueDoctor.State.Walk, Pick(3f, out int back, cane: false, miasma: false, vial: false));
            Assert.AreEqual(-1, back, "too near: he backs off");
            Pick(5f, out int stay, cane: false, miasma: false, vial: false);
            Assert.AreEqual(0, stay, "between: he stands");
            Pick(15f, out int on, cane: false, miasma: false, vial: false);
            Assert.AreEqual(1, on, "too far: he comes on");
        }

        [Test]
        public void HisBack_HisMask_AndOpenedUp_TakeMore()
        {
            Assert.AreEqual(1f, PlagueLogic.Share(true, false, false), 1e-5f);
            Assert.AreEqual(PlagueDoctor.BackShare, PlagueLogic.Share(false, false, false), 1e-5f);
            Assert.AreEqual(PlagueDoctor.HeadShare, PlagueLogic.Share(true, true, false), 1e-5f);
            Assert.AreEqual(PlagueDoctor.OpenShare, PlagueLogic.Share(true, false, true), 1e-5f);
        }

        [Test]
        public void TwoBlowsInABreath_Crowd_Him()
        {
            Assert.IsTrue(PlagueLogic.Crowded(new[] { 10f, 10.5f }, 10.6f));
            Assert.IsFalse(PlagueLogic.Crowded(new[] { 8f, 10.5f }, 10.6f));
        }

        /// <summary>(v0.239.0) His calls by turns: rats and crows; his mask cracked, the one after the other (a jump, then a
        /// crouch, or the other way); the hall drowned, his tide between.</summary>
        [Test]
        public void HisWaves_ComeByTurns_AndGrowWithHisPhase()
        {
            Assert.AreEqual(PlagueDoctor.Wave.Rats, PlagueLogic.WaveFor(1, 0));
            Assert.AreEqual(PlagueDoctor.Wave.Crows, PlagueLogic.WaveFor(1, 1));
            Assert.AreEqual(PlagueDoctor.Wave.Rats, PlagueLogic.WaveFor(1, 2));
            Assert.AreEqual(PlagueDoctor.Wave.RatsThenCrows, PlagueLogic.WaveFor(2, 0));
            Assert.AreEqual(PlagueDoctor.Wave.CrowsThenRats, PlagueLogic.WaveFor(2, 1));
            Assert.AreEqual(PlagueDoctor.Wave.RatsThenCrows, PlagueLogic.WaveFor(3, 2));
            Assert.AreEqual(PlagueDoctor.Wave.Tide, PlagueLogic.WaveFor(3, 3));
            Assert.Greater(PlagueLogic.WaveEvery(1), PlagueLogic.WaveEvery(2));
            Assert.Greater(PlagueLogic.WaveEvery(2), PlagueLogic.WaveEvery(3));
        }

        /// <summary>(v0.239.0) His crows gather at the wall behind him, so they cross the hall to the hero in sight of him.</summary>
        [Test]
        public void HisCrows_GatherBehindHim()
        {
            Assert.AreEqual(-19f, PlagueLogic.CrowsFrom(0f, 8f, -19f, 19f), 1e-5f, "the hero to his right: from the left wall");
            Assert.AreEqual(19f, PlagueLogic.CrowsFrom(0f, -8f, -19f, 19f), 1e-5f, "to his left: from the right");
            Assert.AreEqual(-19f, PlagueLogic.CrowsFrom(5f, 5.2f, -19f, 19f), 1e-5f, "on top of him: from the farther wall");
        }

        /// <summary>(v0.239.0) His tide's strips, every other one by turns, cover the hall between them - and in each beat
        /// as much is clear as is drowned, so there is always a strip to step to.</summary>
        [Test]
        public void HisTide_LeavesAClearStripEveryBeat_AndTogetherCoversTheHall()
        {
            var cells = ArenaWaves.Alternate(-19f, 19f, PlagueDoctor.TideSpacing, PlagueDoctor.TideBeat, 2);
            float half = PlagueDoctor.TideSpacing * 0.5f;
            for (float x = -17f; x <= 17f; x += 0.25f)
            {
                int inFirst = 0, inSecond = 0;
                foreach (var c in cells)
                    if (Mathf.Abs(x - c.x) < half + 1e-4f) { if (c.delay == 0f) inFirst++; else inSecond++; }
                Assert.That(inFirst + inSecond, Is.GreaterThan(0), $"{x:0.00} is in a strip");
            }
            Assert.Less(MiasmaTide.RiseTime + PlagueDoctor.TideStand, PlagueDoctor.TideBeat - 0.3f, "a strip sinks a while before the next wells up");
        }

        [Test]
        public void AVial_LandsWhereItIsAimed()
        {
            Vector3 from = new Vector3(0f, 2f, 0f), to = new Vector3(7f, 0.2f, 0f);
            const float time = 0.8f;
            Vector3 v = PlagueVial.Aim(from, to, time);
            Vector3 at = from + v * time + 0.5f * Vector3.down * PlagueVial.Gravity * time * time;
            Assert.Less((at - to).magnitude, 1e-3f);
        }
    }
}
