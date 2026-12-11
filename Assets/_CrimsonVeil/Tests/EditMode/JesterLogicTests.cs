using CrimsonVeil.Combat;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>The Jester's rules without the engine (v0.122).</summary>
    [Category("Combat")]
    public class JesterLogicTests
    {
        static Jester.State Pick(float d, out int step, bool knives = true, bool flip = true, bool stab = true, bool laugh = true, bool split = true, bool faces = true, float above = 0f)
            => JesterLogic.Choose(new JesterLogic.Situation
            {
                sees = true, facesHero = faces, distance = d, heroAbove = above,
                knivesReady = knives, flipReady = flip, stabReady = stab, laughReady = laugh, splitReady = split,
            }, out step);

        /// <summary>(v0.242.0) His stage by turns - trapdoors, sandbags, puppets - more often as his life runs low, and
        /// under half of it two at a time.</summary>
        [Test]
        public void HisWaves_ByTurns_AndTwoAtATimeUnderHalf()
        {
            Assert.AreEqual(Jester.Wave.Trapdoors, JesterLogic.WaveFor(1, 0));
            Assert.AreEqual(Jester.Wave.Sandbags, JesterLogic.WaveFor(1, 1));
            Assert.AreEqual(Jester.Wave.Puppets, JesterLogic.WaveFor(1, 2));
            Assert.AreEqual(Jester.Wave.Trapdoors, JesterLogic.WaveFor(1, 3));
            for (int turn = 0; turn < 3; turn++)
            {
                Assert.That(JesterLogic.WaveFor(3, turn).ToString(), Does.Contain("Then"), "in the dark, two at a time");
                Assert.AreNotEqual(JesterLogic.WaveFor(2, turn), JesterLogic.WaveFor(2, turn + 1), "never the same twice running");
            }
            Assert.That(JesterLogic.WaveEvery(2), Is.LessThan(JesterLogic.WaveEvery(1)));
            Assert.That(JesterLogic.WaveEvery(3), Is.LessThan(JesterLogic.WaveEvery(2)));
        }

        [Test]
        public void PressedClose_HeFlipsOverTheHero_ElseStabs()
        {
            Assert.AreEqual(Jester.State.FlipWindup, Pick(1f, out _));
            Assert.AreEqual(Jester.State.FlipWindup, Pick(1f, out _, faces: false), "even with his back to him");
            Assert.AreEqual(Jester.State.StabWindup, Pick(1f, out _, flip: false));
            Assert.AreEqual(Jester.State.StabWindup, Pick(1.9f, out _));
        }

        [Test]
        public void FurtherOff_ShadowsFirst_ThenTheLaugh_ThenTheKnives()
        {
            Assert.AreEqual(Jester.State.Split, Pick(5f, out _));
            Assert.AreEqual(Jester.State.LaughWindup, Pick(5f, out _, split: false));
            Assert.AreEqual(Jester.State.KnivesWindup, Pick(5f, out _, split: false, laugh: false));
            Assert.AreEqual(Jester.State.KnivesWindup, Pick(10f, out _, split: false), "beyond the laugh's run: knives");
        }

        [Test]
        public void AHeroUpOnALedge_IsNotLaughedAt_ButKnifed()
        {
            Assert.AreEqual(Jester.State.KnivesWindup, Pick(5f, out _, split: false, above: 2f));
        }

        [Test]
        public void NothingReady_HeKeepsHisDistance()
        {
            Assert.AreEqual(Jester.State.Walk, Pick(2.5f, out int back, false, false, false, false, false));
            Assert.AreEqual(-1, back, "too near: he skips back");
            Pick(5f, out int stay, false, false, false, false, false);
            Assert.AreEqual(0, stay);
            Pick(8f, out int on, false, false, false, false, false);
            Assert.AreEqual(1, on, "too far: he skips in");
        }

        [Test]
        public void TheJackInTheBox_BeforeTheKnives_AfterTheLaugh()
        {
            var s = new JesterLogic.Situation { sees = true, facesHero = true, distance = 5f, knivesReady = true, boxReady = true };
            Assert.AreEqual(Jester.State.BoxWindup, JesterLogic.Choose(s, out _));
            s.laughReady = true;
            Assert.AreEqual(Jester.State.LaughWindup, JesterLogic.Choose(s, out _));
            s.laughReady = false; s.heroAbove = 2f;
            Assert.AreEqual(Jester.State.KnivesWindup, JesterLogic.Choose(s, out _), "the hero up on a ledge: no box at his feet");
        }

        [Test]
        public void HisPhases_ShadowsWithHimUnderHalf_TheDarkUnderAFifth()
        {
            Assert.AreEqual(1, JesterLogic.PhaseAt(1f));
            Assert.AreEqual(2, JesterLogic.PhaseAt(0.5f));
            Assert.AreEqual(2, JesterLogic.PhaseAt(0.21f));
            Assert.AreEqual(3, JesterLogic.PhaseAt(0.2f));
        }

        [Test]
        public void HisMask_AndHisBack_TakeMore()
        {
            Assert.AreEqual(1f, JesterLogic.Share(true, false), 1e-4f);
            Assert.AreEqual(Jester.BackShare, JesterLogic.Share(false, false), 1e-4f);
            Assert.AreEqual(Jester.HeadShare * Jester.BackShare, JesterLogic.Share(false, true), 1e-4f);
        }
    }
}
