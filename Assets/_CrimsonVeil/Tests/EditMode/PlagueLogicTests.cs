using CrimsonVeil.Combat;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>The Plague Doctor's rules without the engine (v0.120).</summary>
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
