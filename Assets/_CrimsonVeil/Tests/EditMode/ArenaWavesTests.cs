using System.Linq;
using CrimsonVeil.Combat;
using CrimsonVeil.Player;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// (v0.238.0, the user: "ty mechaniky musí vynucovat pohyb po aréně") The shapes of the bosses' waves without the
    /// engine: each leaves the hero one way out by moving, and none lets him stand.
    /// </summary>
    [Category("Combat")]
    public class ArenaWavesTests
    {
        const float Left = -19.5f, Right = 19.5f;

        [Test]
        public void ARun_ReachesBothWalls_LaterTheFurther_QuickerThanTheHeroRuns()
        {
            var cells = ArenaWaves.Run(Left, Right, 3f, Butcher.BloodSpacing, Butcher.BloodSpeed);
            Assert.That(cells.Min(c => c.x), Is.LessThan(Left + Butcher.BloodSpacing));
            Assert.That(cells.Max(c => c.x), Is.GreaterThan(Right - Butcher.BloodSpacing));
            Assert.That(cells.All(c => c.x >= Left - 1e-3f && c.x <= Right + 1e-3f));
            foreach (var c in cells) Assert.AreEqual(Mathf.Abs(c.x - 3f) / Butcher.BloodSpeed, c.delay, 1e-4f);
            // no gap a hero could stand in between two bursts
            var xs = cells.Select(c => c.x).OrderBy(x => x).ToArray();
            for (int i = 1; i < xs.Length; i++) Assert.That(xs[i] - xs[i - 1] - 2f * BloodGeyser.HalfWidth, Is.LessThan(2f * 0.28f - 0.3f));
            // it cannot be outrun: a jump or a dash it is
            Assert.That(Butcher.BloodSpeed, Is.GreaterThan(new MotorSettings().maxRunSpeed));
        }

        [Test]
        public void AComb_LeavesItsGapAwayFromTheHero_WithinReachBeforeItFalls()
        {
            foreach (float hero in new[] { -18f, -6f, 0f, 2.5f, 11f, 18.5f })
            {
                float gap = ArenaWaves.GapFor(hero, Left, Right, Butcher.MeatGapHalf, Butcher.MeatGapReach, 0f);
                var cells = ArenaWaves.Comb(Left, Right, Butcher.MeatSpacing, gap, Butcher.MeatGapHalf);
                Assert.That(cells.All(c => Mathf.Abs(c.x - gap) >= Butcher.MeatGapHalf), $"hero at {hero}: meat in the gap");
                // the place he stands in is not safe: the meat comes down on (or right by) him
                Assert.That(cells.Any(c => Mathf.Abs(c.x - hero) < HangingCarcass.HalfWidth + 0.28f + Butcher.MeatSpacing * 0.5f), $"hero at {hero}: left standing safe");
                // a curtain: nowhere between two sides of meat (but in the gap) does a standing hero fit untouched
                var xs = cells.Select(c => c.x).OrderBy(x => x).ToArray();
                for (int i = 1; i < xs.Length; i++)
                    if (!(xs[i - 1] < gap && xs[i] > gap))
                        Assert.That((xs[i] - xs[i - 1]) * 0.5f, Is.LessThan(HangingCarcass.HalfWidth + 0.28f - 0.08f), $"hero at {hero}: room to stand between {xs[i - 1]:0.00} and {xs[i]:0.00}");
                // but the gap (his whole body in it, clear of the meat at its sides) is reached at a run before it falls
                float nearest = cells.Min(c => Mathf.Abs(c.x - gap));
                Assert.That(nearest - HangingCarcass.HalfWidth, Is.GreaterThan(0.28f + 0.3f), $"hero at {hero}: too narrow a gap");
                float run = Mathf.Abs(gap - hero);
                Assert.That(run / new MotorSettings().maxRunSpeed, Is.LessThan(HangingCarcass.Warning + 0.3f), $"hero at {hero}: the gap out of reach");
            }
        }

        /// <summary>(v0.245.0) A run coming back from the walls strikes every place of the run again, from the walls in,
        /// and never sooner than its pause after the run went by - a hero who jumped it has landed before he must jump
        /// again.</summary>
        [Test]
        public void AnEcho_ComesBackFromTheWalls_NeverSoonerThanItsPauseAfterTheRunWentBy()
        {
            foreach (float from in new[] { -17f, -3f, 0f, 6f, 18f })
            {
                var run = ArenaWaves.Run(Left, Right, from, Ent.RunSpacing, Ent.RunSpeed, 0.4f);
                var back = ArenaWaves.Echo(Left, Right, from, Ent.RunSpacing, Ent.RunSpeed, Ent.EchoPause, 0.4f);
                Assert.AreEqual(run.Count - 1, back.Count, $"from {from}: every place again but where it began");
                foreach (var c in back)
                {
                    var out_ = run.Single(r => Mathf.Abs(r.x - c.x) < 1e-3f);
                    Assert.That(c.delay - out_.delay, Is.GreaterThanOrEqualTo(Ent.EchoPause - 1e-3f), $"from {from}: back at {c.x:0.0} too soon after it went by");
                }
                // from the walls in: on each side the nearer the wall, the sooner
                foreach (int side in new[] { -1, 1 })
                {
                    var xs = back.Where(c => Mathf.Sign(c.x - from) == side).OrderBy(c => Mathf.Abs(c.x - from)).ToArray();
                    for (int i = 1; i < xs.Length; i++) Assert.That(xs[i].delay, Is.LessThan(xs[i - 1].delay), $"from {from}: it comes in from the wall");
                }
            }
        }

        [Test]
        public void AlternateBeats_StrikeWhereItWasSafe_AndLeaveWhereItStruck()
        {
            var cells = ArenaWaves.Alternate(Left, Right, Butcher.FrenzySpacing, Butcher.FrenzyBeat, 4);
            for (int b = 0; b < 4; b++)
            {
                var now = cells.Where(c => Mathf.Approximately(c.delay, b * Butcher.FrenzyBeat)).Select(c => c.x).ToArray();
                Assert.That(now.Length, Is.GreaterThan(8));
                if (b == 0) continue;
                var before = cells.Where(c => Mathf.Approximately(c.delay, (b - 1) * Butcher.FrenzyBeat)).Select(c => c.x).ToArray();
                Assert.That(now.Intersect(before).Any(), Is.False, "the same place struck twice running");
                // between two bursts of a beat a hero stands clear
                Assert.That(Butcher.FrenzySpacing * 2f - 2f * BloodGeyser.HalfWidth, Is.GreaterThan(2f * 0.28f + 0.4f));
            }
        }

        [Test]
        public void TheMeat_HangsOverACrouch_AndIntoAStandingHero_AndTheBloodIsJumped()
        {
            // the hero's capsule: 1.9 m standing, 1.2 m crouched or sliding (Player.prefab, PlayerController.crouchHeight)
            Assert.That(HangingCarcass.HangBottom, Is.GreaterThan(1.2f + 0.1f));
            Assert.That(HangingCarcass.HangBottom, Is.LessThan(1.9f - 0.3f));
            Assert.That(BloodGeyser.Height, Is.LessThan(new MotorSettings().jumpHeight - 0.8f));
            // every warning is long enough to be read and answered
            Assert.That(ArenaWaves.Warning, Is.GreaterThanOrEqualTo(0.6f));
            Assert.That(HangingCarcass.Warning, Is.GreaterThanOrEqualTo(0.6f));
        }
    }
}
