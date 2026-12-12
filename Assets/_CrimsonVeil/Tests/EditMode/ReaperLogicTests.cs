using CrimsonVeil.Combat;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>The Reaper's rules (v0.148): what he starts, when blows land on him, his phases, the countdown's clock.</summary>
    [Category("Combat")]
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

        /// <summary>(v0.248.0) His waves by turns: the hands, the stones, the sand; cracked, the hands come back; under a
        /// fifth always two - the sand or the hands, then the stones. The sand comes of the hourglass shaken.</summary>
        [Test]
        public void HisWaves_TakeTurns_Cracked_TheHandsComeBack_UnderAFifth_TwoOneAfterTheOther()
        {
            Assert.AreEqual(Reaper.Wave.Hands, ReaperLogic.WaveFor(1, 0));
            Assert.AreEqual(Reaper.Wave.Stones, ReaperLogic.WaveFor(1, 1));
            Assert.AreEqual(Reaper.Wave.Sand, ReaperLogic.WaveFor(1, 2));
            Assert.AreEqual(Reaper.Wave.Hands, ReaperLogic.WaveFor(1, 3));
            Assert.AreEqual(Reaper.Wave.HandsAndBack, ReaperLogic.WaveFor(2, 0));
            Assert.AreEqual(Reaper.Wave.Stones, ReaperLogic.WaveFor(2, 4));
            Assert.AreEqual(Reaper.Wave.Sand, ReaperLogic.WaveFor(2, 5));
            Assert.AreEqual(Reaper.Wave.SandThenStones, ReaperLogic.WaveFor(3, 0));
            Assert.AreEqual(Reaper.Wave.HandsThenStones, ReaperLogic.WaveFor(3, 1));
            Assert.AreEqual(Reaper.Wave.SandThenStones, ReaperLogic.WaveFor(3, 2));
            foreach (Reaper.Wave w in System.Enum.GetValues(typeof(Reaper.Wave)))
                Assert.AreEqual(w == Reaper.Wave.Sand || w == Reaper.Wave.SandThenStones, ReaperLogic.Poured(w), w.ToString());
            Assert.That(ReaperLogic.WaveEvery(1), Is.GreaterThan(ReaperLogic.WaveEvery(3)));
        }

        /// <summary>(v0.248.0) His wave's time come, he calls it wherever the hero is - close by too, before his scythe -
        /// by the scythe's butt on the floor, or the hourglass shaken for its sand; never unseen.</summary>
        [Test]
        public void HisWavesTimeCome_HeCallsIt_WhereverTheHeroIs()
        {
            int last = 0;
            foreach (float d in new[] { 1.5f, 7f, 15f, 30f })
            {
                var s = At(d); s.waveReady = true; s.hookReady = true; s.fadeReady = true;
                Assert.AreEqual(Reaper.State.CallWindup, ReaperLogic.Choose(s, ref last), $"at {d} m");
                s.sandNext = true;
                Assert.AreEqual(Reaper.State.SandWindup, ReaperLogic.Choose(s, ref last), $"the sand at {d} m");
                s.sees = false;
                Assert.AreEqual(Reaper.State.Float, ReaperLogic.Choose(s, ref last));
            }
            var none = At(2f); none.sandNext = true;
            Assert.AreEqual(Reaper.State.ReapWindup, ReaperLogic.Choose(none, ref last), "not yet its time: his scythe");
        }

        /// <summary>(v0.248.0) His stones' gaps: away from the hero but within a run of him, the second a step on, each
        /// whole within the hall.</summary>
        [Test]
        public void HisStonesGaps_AreARunFromTheHero_TheNextAStepOn_WithinTheHall()
        {
            const float left = -19.5f, right = 19.5f;
            foreach (float boss in new[] { -12f, 0f, 10f })
                foreach (float hero in new[] { -18f, -6f, 1f, 8f, 18f })
                {
                    var gaps = ReaperLogic.StoneGaps(2, hero, left, right, boss);
                    Assert.AreEqual(2, gaps.Length);
                    Assert.That(UnityEngine.Mathf.Abs(gaps[0] - hero), Is.LessThanOrEqualTo(Reaper.GapReach + 0.01f), $"boss {boss}, hero {hero}");
                    Assert.That(UnityEngine.Mathf.Abs(gaps[1] - gaps[0]), Is.LessThanOrEqualTo(Reaper.GapStep + 0.01f), $"boss {boss}, hero {hero}");
                    foreach (float g in gaps) Assert.That(g, Is.InRange(left + Reaper.GapHalf - 0.01f, right - Reaper.GapHalf + 0.01f));
                }
            Assert.AreEqual(1, ReaperLogic.StoneGaps(1, 3f, left, right, 0f).Length);
        }

        [Test]
        public void HeIsSolid_OnlyOutOfHisFloating()
        {
            // (v0.248.0) calling his waves he is solid: the time to strike him
            foreach (var s in new[] { Reaper.State.CallWindup, Reaper.State.Call, Reaper.State.SandWindup, Reaper.State.Sand })
                Assert.IsTrue(ReaperLogic.SolidIn(s), s.ToString());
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

        /// <summary>(v0.254.0) The editor keeps statics from one play to the next: a slow left over from an earlier play,
        /// its end far ahead of the new play's clock, slowed the hero for all of it (31 tests of a whole PlayMode run
        /// failed at 0.45 of his speed). Such a time is no slow, and a new play starts with none.</summary>
        [Test]
        public void ASlowLeftOverFromAnEarlierPlay_IsNoSlow_AndANewPlayStartsWithNone()
        {
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            var until = typeof(ReaperTime).GetField("until", hidden);
            var pace = typeof(ReaperTime).GetField("pace", hidden);
            try
            {
                ReaperTime.Slow(2.5f, 0.45f);
                Assert.IsTrue(ReaperTime.Slowed);
                Assert.AreEqual(0.45f, ReaperTime.Pace, 1e-5f);

                until.SetValue(null, UnityEngine.Time.time + 2900f);   // (the earlier play ended with its clock at 2900 s)
                pace.SetValue(null, 0.45f);
                Assert.IsFalse(ReaperTime.Slowed, "no slow lasts that long: a time left over");
                Assert.AreEqual(1f, ReaperTime.Pace, 1e-5f);
                ReaperTime.Slow(2.5f, 0.6f);
                Assert.AreEqual(0.6f, ReaperTime.Pace, 1e-5f, "a slow begun now is its own, not the slower of the two");

                var reset = typeof(ReaperTime).GetMethod("ResetOnPlay", hidden);
                Assert.IsNotNull(reset);
                var attr = (UnityEngine.RuntimeInitializeOnLoadMethodAttribute)System.Attribute.GetCustomAttribute(reset, typeof(UnityEngine.RuntimeInitializeOnLoadMethodAttribute));
                Assert.IsNotNull(attr, "called when a play begins");
                Assert.AreEqual(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration, attr.loadType);
                until.SetValue(null, UnityEngine.Time.time + 2f);
                reset.Invoke(null, null);
                Assert.IsFalse(ReaperTime.Slowed);
                Assert.AreEqual(1f, ReaperTime.Pace, 1e-5f);
            }
            finally { ReaperTime.Clear(); }
        }
    }
}
