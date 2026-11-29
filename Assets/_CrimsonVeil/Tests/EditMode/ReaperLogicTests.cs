using CrimsonVeil.Combat;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>The Reaper's rules (v0.148): what he starts, when blows land on him, his phases, the countdown's clock.</summary>
    public class ReaperLogicTests
    {
        static ReaperLogic.Situation At(float d) => new ReaperLogic.Situation { sees = true, facesHero = true, distance = d, phase = 1 };

        [Test]
        public void WithinReach_HeReaps_FromAfar_HeHooks_FarOff_HeFades()
        {
            int last = 0;
            Assert.AreEqual(Reaper.State.ReapWindup, ReaperLogic.Choose(At(2f), ref last));
            var s = At(7f); s.hookReady = true;
            Assert.AreEqual(Reaper.State.HookWindup, ReaperLogic.Choose(s, ref last));
            s = At(12f); s.fadeReady = true;
            Assert.AreEqual(Reaper.State.Fade, ReaperLogic.Choose(s, ref last));
            Assert.AreEqual(Reaper.State.Float, ReaperLogic.Choose(At(7f), ref last), "nothing ready: he floats on");
            s = At(7f); s.sees = false; s.hookReady = true;
            Assert.AreEqual(Reaper.State.Float, ReaperLogic.Choose(s, ref last));
        }

        [Test]
        public void Cracked_TheThrowAndTheHook_TakeTurns()
        {
            int last = 0;
            var s = At(7f); s.hookReady = true; s.throwReady = true; s.phase = 2;
            Assert.AreEqual(Reaper.State.ThrowWindup, ReaperLogic.Choose(s, ref last));
            Assert.AreEqual(Reaper.State.HookWindup, ReaperLogic.Choose(s, ref last));
        }

        [Test]
        public void HeIsSolid_OnlyOutOfHisFloating()
        {
            Assert.IsFalse(ReaperLogic.SolidIn(Reaper.State.Float));
            Assert.IsFalse(ReaperLogic.SolidIn(Reaper.State.Fade));
            Assert.IsTrue(ReaperLogic.SolidIn(Reaper.State.Reap));
            Assert.IsTrue(ReaperLogic.SolidIn(Reaper.State.Recover));
            Assert.IsTrue(ReaperLogic.SolidIn(Reaper.State.Stunned));
        }

        [Test]
        public void Phases_AndTheClock()
        {
            Assert.AreEqual(1, ReaperLogic.PhaseAt(0.8f));
            Assert.AreEqual(2, ReaperLogic.PhaseAt(0.4f));
            Assert.AreEqual(3, ReaperLogic.PhaseAt(0.1f));
            Assert.AreEqual("0:30", ReaperLogic.Clock(30f));
            Assert.AreEqual("0:05", ReaperLogic.Clock(4.2f));
            Assert.AreEqual("0:00", ReaperLogic.Clock(-1f));
        }
    }
}
