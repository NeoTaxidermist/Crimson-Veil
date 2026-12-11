using CrimsonVeil.Combat;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>The Ent's rules (v0.141): what it starts, what it takes, its phases.</summary>
    [Category("Combat")]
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
            // (v0.245.0) its arms in the earth or its crown shaken, the bark turns nothing
            Assert.AreEqual(Ent.BackShare, EntLogic.Share(true, false, true));
            Assert.AreEqual(Ent.BleedShare, EntLogic.Share(true, true, true));
        }

        /// <summary>(v0.245.0) With the boughs next its crown is shaken; with the roots its arms go into the earth.</summary>
        [Test]
        public void ItsWave_ItsRootsOrItsCrownShaken_AsTheWaveIs()
        {
            var s = new EntLogic.Situation { sees = true, facesHero = false, distance = 9f, rootsReady = true };
            Assert.AreEqual(Ent.State.RootsWindup, EntLogic.Choose(s));
            s.shakeNext = true;
            Assert.AreEqual(Ent.State.ShakeWindup, EntLogic.Choose(s));
            Assert.IsTrue(EntLogic.Shaken(Ent.Wave.Boughs) && EntLogic.Shaken(Ent.Wave.BoughsThenRun));
            Assert.IsFalse(EntLogic.Shaken(Ent.Wave.Run) || EntLogic.Shaken(Ent.Wave.Comb) || EntLogic.Shaken(Ent.Wave.RunAndBack) || EntLogic.Shaken(Ent.Wave.CombThenRun));
        }

        /// <summary>(v0.245.0) The running roots, the comb and the boughs by turns, never the same twice running; under half
        /// its life the run comes back; under a fifth always two; quicker in each phase.</summary>
        [Test]
        public void ItsWaves_ByTurns_TheRunComesBackUnderHalf_TwoAtOnceUnderAFifth()
        {
            Assert.AreEqual(Ent.Wave.Run, EntLogic.WaveFor(1, 0));
            Assert.AreEqual(Ent.Wave.Comb, EntLogic.WaveFor(1, 1));
            Assert.AreEqual(Ent.Wave.Boughs, EntLogic.WaveFor(1, 2));
            Assert.AreEqual(Ent.Wave.RunAndBack, EntLogic.WaveFor(2, 0));
            for (int turn = 0; turn < 6; turn++)
            {
                Assert.AreNotEqual(EntLogic.WaveFor(1, turn), EntLogic.WaveFor(1, turn + 1), "never the same twice running");
                Assert.AreNotEqual(EntLogic.WaveFor(2, turn), EntLogic.WaveFor(2, turn + 1), "never the same twice running");
                Assert.That(EntLogic.WaveFor(3, turn).ToString(), Does.Contain("Then"), "under a fifth, two at once");
                Assert.AreNotEqual(EntLogic.WaveFor(3, turn), EntLogic.WaveFor(3, turn + 1));
            }
            Assert.That(EntLogic.WaveEvery(2), Is.LessThan(EntLogic.WaveEvery(1)));
            Assert.That(EntLogic.WaveEvery(3), Is.LessThan(EntLogic.WaveEvery(2)));
        }

        /// <summary>(v0.245.0) Each of its waves leaves the hero one way out by moving and none lets him stand: the running
        /// roots outrun him with no room between two clumps (jump or dash); the comb's thickets leave no room but the gap,
        /// reached at a run within the warning; between two boughs of a beat he stands clear.</summary>
        [Test]
        public void ItsWaves_EachHasItsOneWayOut()
        {
            const float body = 0.28f;
            float run = new CrimsonVeil.Player.MotorSettings().maxRunSpeed;
            Assert.That(Ent.RunSpeed, Is.GreaterThan(run), "the running roots outrun him");
            Assert.That(Ent.RunSpacing, Is.LessThanOrEqualTo(2f * RootSurge.LowHalf + 2f * body - 0.1f), "no room to stand between two clumps");
            Assert.That(Ent.CombSpacing, Is.LessThan(2f * RootSurge.HighHalf + 2f * body - 0.1f), "no room to stand between two thickets");
            Assert.That(EntShapes.HighTall, Is.GreaterThan(2.4f), "too tall to jump as they burst");
            // the thickets stand thorny longer than he stays over them with both his jumps (the second at the top of the first)
            var m = new CrimsonVeil.Player.MotorSettings();
            float g = Mathf.Abs(m.Gravity), v = m.JumpVelocity;
            float upTo = (v - Mathf.Sqrt(v * v - 2f * g * EntShapes.HighTall)) / g;
            float over = v / g - upTo + m.AirJumpVelocity / g + Mathf.Sqrt(2f * (m.jumpHeight + m.airJumpHeight - EntShapes.HighTall) / (g * m.fallGravityMultiplier));
            Assert.That(RootSurge.StrikesFor(true), Is.GreaterThan(over + 0.15f), $"over them {over:0.00} s with both jumps: he comes down into them");
            Assert.That(EntShapes.LowTall, Is.LessThan(1.6f), "low enough to jump");
            foreach (float hero in new[] { -18f, -9f, -4f, 4f, 12f, 18.5f })
            {
                var gaps = EntLogic.CombGaps(2, hero, -19.5f, 19.5f, 0f);
                // safe in the gap: his body clear of the thickets at its sides
                float safe = Ent.GapHalf - RootSurge.HighHalf - body;
                Assert.That(Mathf.Abs(gaps[0] - hero), Is.GreaterThan(safe), $"hero {hero}: the gap is not where he stands");
                Assert.That((Mathf.Abs(gaps[0] - hero) - safe + 0.2f) / run, Is.LessThan(ArenaWaves.Warning), $"hero {hero}: the gap within reach");
                Assert.That(Mathf.Abs(gaps[1] - gaps[0]), Is.GreaterThan(2f * Ent.GapHalf - 0.01f), $"hero {hero}: the second gap moved on");
                Assert.That((Mathf.Abs(gaps[1] - gaps[0]) - safe + 0.2f) / run, Is.LessThan(Ent.RowEvery + ArenaWaves.Warning - RootSurge.StrikesFor(true)),
                            $"hero {hero}: the first row done striking, the next gap reached before the next row bursts");
                Assert.That(Mathf.Abs(gaps[1]), Is.GreaterThanOrEqualTo(Mathf.Min(Ent.GapNearHim, Mathf.Abs(gaps[0])) - 0.01f), $"hero {hero}: not into its reach");
            }
            Assert.That(Ent.BoughSpacing * 2f - 2f * FallingBough.HalfWidth, Is.GreaterThan(2f * body + 0.4f), "between two boughs of a beat he stands clear");
            Assert.That(Ent.BoughSpacing - FallingBough.HalfWidth, Is.GreaterThan(body + 0.4f), "where the last fell, the next misses him");
            Assert.That(Ent.BoughBeat, Is.GreaterThan(Ent.BoughSpacing / run + 0.3f), "a beat long enough to step over");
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
