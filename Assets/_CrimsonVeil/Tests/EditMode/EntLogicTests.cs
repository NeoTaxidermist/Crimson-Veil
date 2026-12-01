using CrimsonVeil.Combat;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>The Ent's rules (v0.141): what it starts, what it takes, its phases.</summary>
    public class EntLogicTests
    {
        [Test]
        public void Near_TheSweep_FurtherTheSummon_ThenTheRoots_ThenTheNoose()
        {
            var s = new EntLogic.Situation { sees = true, facesHero = true, distance = 3f, sweepReady = true, summonReady = true, rootsReady = true, nooseReady = true };
            Assert.AreEqual(Ent.State.SweepWindup, EntLogic.Choose(s));
            s.distance = 7f;
            Assert.AreEqual(Ent.State.SummonWindup, EntLogic.Choose(s));
            s.summonReady = false;
            Assert.AreEqual(Ent.State.RootsWindup, EntLogic.Choose(s));
            s.rootsReady = false;
            Assert.AreEqual(Ent.State.NooseWindup, EntLogic.Choose(s));
            s.nooseReady = false;
            Assert.AreEqual(Ent.State.Walk, EntLogic.Choose(s));
        }

        [Test]
        public void BehindIt_OnlyTheRootsFindTheHero()
        {
            var s = new EntLogic.Situation { sees = true, facesHero = false, distance = 3f, sweepReady = true, summonReady = true, rootsReady = true, nooseReady = true };
            Assert.AreEqual(Ent.State.RootsWindup, EntLogic.Choose(s));
            s.rootsReady = false;
            Assert.AreEqual(Ent.State.Walk, EntLogic.Choose(s));
        }

        [Test]
        public void ItsBark_TheBack_AndABleedingWound()
        {
            Assert.AreEqual(Ent.BarkShare, EntLogic.Share(true, false));
            Assert.AreEqual(Ent.BackShare, EntLogic.Share(false, false));
            Assert.AreEqual(Ent.BleedShare, EntLogic.Share(true, true));
        }

        [Test]
        public void ItsPhases()
        {
            Assert.AreEqual(1, EntLogic.PhaseAt(1f));
            Assert.AreEqual(2, EntLogic.PhaseAt(0.5f));
            Assert.AreEqual(3, EntLogic.PhaseAt(0.2f));
        }
    }
}
