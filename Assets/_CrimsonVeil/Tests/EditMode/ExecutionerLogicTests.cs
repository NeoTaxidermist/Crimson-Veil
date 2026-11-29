using CrimsonVeil.Combat;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>The Executioner's rules (v0.138): what he starts, what he takes, his wrath, his phases.</summary>
    public class ExecutionerLogicTests
    {
        static Executioner.State Choose(ExecutionerLogic.Situation s) { int n = 0; return ExecutionerLogic.Choose(s, ref n); }

        [Test]
        public void InTheAxesReach_TheVerdictAndTheSweepInTurn_UpCloseTheSweep()
        {
            var s = new ExecutionerLogic.Situation { facesHero = true, distance = 2.5f };
            int n = 0;
            Assert.AreEqual(Executioner.State.VerdictWindup, ExecutionerLogic.Choose(s, ref n));
            Assert.AreEqual(Executioner.State.SweepWindup, ExecutionerLogic.Choose(s, ref n));
            s.distance = 1f;
            Assert.AreEqual(Executioner.State.SweepWindup, Choose(s));
        }

        [Test]
        public void FromAfar_TheSentence_ElseTheChargeOnTheLevel()
        {
            var s = new ExecutionerLogic.Situation { facesHero = true, distance = 8f, sentenceReady = true, chargeReady = true };
            Assert.AreEqual(Executioner.State.SentenceWindup, Choose(s));
            s.sentenceReady = false;
            Assert.AreEqual(Executioner.State.ChargeWindup, Choose(s));
            s.heroAbove = 2f;
            Assert.AreEqual(Executioner.State.Walk, Choose(s), "the hero up on a ledge: no charge");
            s.heroAbove = 0f; s.facesHero = false;
            Assert.AreEqual(Executioner.State.Walk, Choose(s), "turned away he must turn first");
        }

        [Test]
        public void HisHead_AndHisBack_TakeMore_SpentDouble()
        {
            Assert.AreEqual(1f, ExecutionerLogic.Share(true, false, false, false));
            Assert.AreEqual(Executioner.BackShare, ExecutionerLogic.Share(false, false, false, false));
            Assert.AreEqual(Executioner.HeadShare, ExecutionerLogic.Share(true, true, false, false));
            Assert.AreEqual(Executioner.OpenShare, ExecutionerLogic.Share(true, false, true, false), 1e-5f);
            Assert.AreEqual(Executioner.SpentShare, ExecutionerLogic.Share(true, false, false, true), 1e-5f);
        }

        [Test]
        public void EachBlow_FeedsHisWrath_AHeavyOneMore()
        {
            Assert.AreEqual(1f, ExecutionerLogic.Fed(0f, 1f), 1e-5f);
            Assert.AreEqual(2f, ExecutionerLogic.Fed(0f, 3f), 1e-5f);
            Assert.AreEqual(Executioner.WrathMax, ExecutionerLogic.Fed(Executioner.WrathMax - 0.2f, 1f), 1e-5f);
        }

        [Test]
        public void HisPhases_BladesUnderHalf_TheLastUnderAFifth()
        {
            Assert.AreEqual(1, ExecutionerLogic.PhaseAt(1f));
            Assert.AreEqual(2, ExecutionerLogic.PhaseAt(0.5f));
            Assert.AreEqual(3, ExecutionerLogic.PhaseAt(0.2f));
        }
    }
}
