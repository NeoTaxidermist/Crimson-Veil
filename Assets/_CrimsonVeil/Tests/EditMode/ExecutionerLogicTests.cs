using CrimsonVeil.Combat;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>The Executioner's rules (v0.138): what he starts, what he takes, his wrath, his phases.</summary>
    [Category("Combat")]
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

        /// <summary>(v0.243.0) His decrees by turns - guillotines, stakes - more often as his life runs low, under a fifth
        /// always both.</summary>
        [Test]
        public void HisDecrees_ByTurns_BothUnderAFifth()
        {
            Assert.AreEqual(Executioner.Wave.Guillotines, ExecutionerLogic.WaveFor(1, 0));
            Assert.AreEqual(Executioner.Wave.Stakes, ExecutionerLogic.WaveFor(1, 1));
            Assert.AreEqual(Executioner.Wave.Guillotines, ExecutionerLogic.WaveFor(1, 2));
            for (int turn = 0; turn < 3; turn++)
            {
                Assert.That(ExecutionerLogic.WaveFor(3, turn).ToString(), Does.Contain("Then"), "under a fifth, both");
                Assert.AreNotEqual(ExecutionerLogic.WaveFor(2, turn), ExecutionerLogic.WaveFor(2, turn + 1), "never the same twice running");
            }
            Assert.That(ExecutionerLogic.WaveEvery(2), Is.LessThan(ExecutionerLogic.WaveEvery(1)));
            Assert.That(ExecutionerLogic.WaveEvery(3), Is.LessThan(ExecutionerLogic.WaveEvery(2)));
        }

        /// <summary>(v0.243.0) Each row of blades leaves its gap a step further on from the last - toward him, never into
        /// his reach, never out of the hall - so the hero must run from gap to gap.</summary>
        [Test]
        public void TheGuillotinesGaps_WalkFromRowToRow_TowardHim_NeverIntoHisReach()
        {
            foreach (var (hero, boss) in new[] { (-10f, 6f), (-17f, 0f), (12f, -4f), (2f, 0f), (-2f, 0f), (17f, 15f), (15f, 17f), (0f, -18f) })
            {
                var gaps = ExecutionerLogic.GuillotineGaps(hero, -19.5f, 19.5f, boss);
                Assert.AreEqual(Executioner.Rows, gaps.Length);
                Assert.That(UnityEngine.Mathf.Abs(gaps[0] - hero), Is.GreaterThan(Executioner.GapHalf), $"hero {hero}, him {boss}: the first gap is not where he stands");
                for (int i = 0; i < gaps.Length; i++)
                {
                    Assert.That(gaps[i], Is.InRange(-19.5f + Executioner.GapHalf, 19.5f - Executioner.GapHalf), $"hero {hero}, him {boss}: gap {i} within the hall");
                    if (i > 0)
                    {
                        float step = UnityEngine.Mathf.Abs(gaps[i] - gaps[i - 1]);
                        Assert.That(step, Is.GreaterThan(2f * Executioner.GapHalf - 0.01f), $"hero {hero}, him {boss}: gap {i} moved on ({gaps[i - 1]:0.0} -> {gaps[i]:0.0})");
                        Assert.That(UnityEngine.Mathf.Abs(gaps[i] - boss), Is.GreaterThanOrEqualTo(UnityEngine.Mathf.Min(Executioner.GapNearHim, UnityEngine.Mathf.Abs(gaps[0] - boss)) - 0.01f),
                                    $"hero {hero}, him {boss}: gap {i} not into his reach");
                    }
                }
            }
        }

        [Test]
        public void HisPhases_BladesUnderHalf_TheLastUnderAFifth()
        {
            Assert.AreEqual(1, ExecutionerLogic.PhaseAt(1f));
            Assert.AreEqual(2, ExecutionerLogic.PhaseAt(0.5f));
            Assert.AreEqual(3, ExecutionerLogic.PhaseAt(0.2f));
        }

        [Test]
        public void HisBladesAndStakes_NeverTheSameBesideEachOther_AllKindsShown()
        {
            // (v0.244.0, the user: "ať ty ostří vypadají různorodě")
            foreach (var (kinds, spacing) in new[] { (ExecutionerShapes.BladeKinds, Executioner.BladeSpacing), (ExecutionerShapes.StakeKinds, Executioner.StakeSpacing) })
                for (int row = 0; row < Executioner.Rows; row++)
                {
                    var seen = new System.Collections.Generic.HashSet<int>();
                    for (int i = -12; i < 12; i++)
                    {
                        float x = 3.4f + i * spacing;
                        int a = ExecutionerShapes.Pick(x, spacing, row, kinds), b = ExecutionerShapes.Pick(x + spacing, spacing, row, kinds);
                        Assert.That(a, Is.InRange(0, kinds - 1));
                        Assert.AreNotEqual(a, b, $"{kinds} kinds, row {row}: the same at {x} and beside it");
                        seen.Add(a);
                    }
                    Assert.AreEqual(kinds, seen.Count, $"{kinds} kinds, row {row}: not all shown");
                }
            Assert.AreEqual(0, ExecutionerShapes.Pick(5f, 1f, 0, 1));
        }
    }
}
