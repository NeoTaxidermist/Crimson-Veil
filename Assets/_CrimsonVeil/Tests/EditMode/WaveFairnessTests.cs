using System.Collections.Generic;
using System.Linq;
using CrimsonVeil.Combat;
using CrimsonVeil.Player;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// (v0.247.0, the user: "boss fight taky musí být hratelný. Teď mi přijde že věci co padají ze stropu nebo naopak
    /// vyskakují ze země mi nedávají moc šanci se jim vyhnout. Někdy dokonce oboje pošle přímo proti sobě. A to je fakt
    /// nehratelné") Fair play, measured without the engine on every boss's own numbers: what runs along the floor is
    /// cleared by a jump pressed anywhere in a third of a second (the hero's own motor, the jump held); a comb's gap is
    /// reached within its warning with time to read it; its rows and the beats that take turns leave time to move on;
    /// and what a boss's waves hold its hall with (<see cref="ArenaWaves.Schedule"/>) keeps one thing after the other.
    /// </summary>
    public class WaveFairnessTests
    {
        const float Left = -19.5f, Right = 19.5f, HeroHalf = 0.28f;
        const float Step = 1f / 240f;
        /// <summary>How long the hero needs to see a warning and set off.</summary>
        const float Read = 0.6f;
        /// <summary>What getting up to speed costs him, s.</summary>
        const float SetOff = 0.1f;
        static float RunSpeed => new MotorSettings().maxRunSpeed;

        static float[] jump;
        /// <summary>The hero's feet over the floor each <see cref="Step"/> of a jump held from a standstill, till he lands.</summary>
        static float[] Jump
        {
            get
            {
                if (jump != null) return jump;
                var m = new MotorLogic(new MotorSettings());
                m.Tick(Step, new MotorInput(), new MotorContacts { grounded = true });
                var ys = new List<float>();
                float y = 0f;
                for (int i = 0; i < 2000; i++)
                {
                    var v = m.Tick(Step, new MotorInput { jumpPressed = i == 0, jumpHeld = true }, new MotorContacts { grounded = i > 0 && y <= 0f });
                    y += v.y * Step;
                    if (i > 2 && y <= 0f) break;
                    ys.Add(y);
                }
                return jump = ys.ToArray();
            }
        }

        static float Air => Jump.Length * Step;

        /// <summary>From when till when after the press his feet are over <paramref name="height"/>.</summary>
        static void Above(float height, out float from, out float to)
        {
            int a = -1, b = -1;
            for (int i = 0; i < Jump.Length; i++) if (Jump[i] > height) { if (a < 0) a = i; b = i; }
            Assert.That(a, Is.GreaterThanOrEqualTo(0), $"his jump does not reach {height} m");
            from = a * Step; to = (b + 1) * Step;
        }

        /// <summary>How long a span the jump may be pressed in to be over <paramref name="height"/> for the whole of
        /// <paramref name="danger"/> s.</summary>
        static float Window(float height, float danger)
        {
            Above(height, out float from, out float to);
            return to - from - danger;
        }

        /// <summary>How long what runs along the floor strikes at <paramref name="heroX"/>: from the first cell that
        /// reaches his body rising far enough to strike, till the last of them strikes no more (0 with none).</summary>
        static float Danger(IEnumerable<ArenaWaves.Cell> cells, float heroX, float half, float rise, float strikeFor)
        {
            float from = float.MaxValue, to = float.MinValue;
            foreach (var c in cells)
            {
                if (Mathf.Abs(c.x - heroX) >= half + HeroHalf) continue;
                from = Mathf.Min(from, c.delay + rise * 0.4f);
                to = Mathf.Max(to, c.delay + rise + strikeFor);
            }
            return to > from ? to - from : 0f;
        }

        [Test]
        public void TheHerosHeldJump_IsWhatTheWavesAreMeasuredBy()
        {
            Assert.That(Air, Is.InRange(0.6f, 0.9f), "his jump held from a standstill");
            Assert.That(Jump.Max(), Is.GreaterThan(3f));
        }

        [Test]
        public void EveryWarning_IsAFullSecond_ACombsLonger_AndWhatFallsOnHimAloneGivesTimeToStepAside()
        {
            Assert.That(ArenaWaves.Warning, Is.GreaterThanOrEqualTo(1f));
            Assert.That(ArenaWaves.CombWarning, Is.GreaterThanOrEqualTo(ArenaWaves.Warning + 0.3f));
            // the combs: meat, sandbags, blades, the thickets
            Assert.AreEqual(ArenaWaves.CombWarning, HangingCarcass.Warning);
            Assert.AreEqual(ArenaWaves.CombWarning, Sandbag.Warning);
            Assert.AreEqual(ArenaWaves.CombWarning, GuillotineBlade.Warning);
            Assert.AreEqual(ArenaWaves.CombWarning, RootSurge.WarningFor(true));
            Assert.AreEqual(ArenaWaves.Warning, RootSurge.WarningFor(false));
            // what a boss drops on the hero alone
            Assert.That(FallingHook.Warning, Is.GreaterThanOrEqualTo(ArenaWaves.Warning));
            Assert.That(CrowSweep.Gather, Is.GreaterThanOrEqualTo(ArenaWaves.Warning));
            Assert.That(RootSpike.Warning, Is.GreaterThanOrEqualTo(ArenaWaves.Warning));
            float aside = (DroppedNoose.HalfWidth + HeroHalf) / RunSpeed + SetOff;
            Assert.That(DroppedNoose.FallTime - DroppedNoose.Track - aside, Is.GreaterThanOrEqualTo(0.5f), "the noose: time to see it and step out from under it");
            aside = (SentenceMark.HitHalfWidth + HeroHalf) / RunSpeed + SetOff;
            Assert.That(Executioner.SentenceLock + SentenceMark.FallTime - aside, Is.GreaterThanOrEqualTo(0.7f), "the locked mark: time to see it and step out of it");
        }

        [Test]
        public void WhatRunsAlongTheFloor_IsClearedByAJump_PressedAnywhereInAThirdOfASecond()
        {
            const float from = 0f;
            var blood = ArenaWaves.Run(Left, Right, from, Butcher.BloodSpacing, Butcher.BloodSpeed);
            var stakes = ArenaWaves.Run(Left, Right, from, Executioner.StakeSpacing, Executioner.StakeSpeed);
            var roots = ArenaWaves.Run(Left, Right, from, Ent.RunSpacing, Ent.RunSpeed);
            float stakeTall = ExecutionerShapes.StakeTall * 1.07f, rootTall = EntShapes.LowTall * 1.08f;
            for (float x = -15f; x <= 15f; x += 0.07f)
            {
                float d = Danger(blood, x, BloodGeyser.HalfWidth, BloodGeyser.Rise, BloodGeyser.StrikeFor);
                if (d > 0f) Assert.That(Window(BloodGeyser.Height, d), Is.GreaterThanOrEqualTo(ArenaWaves.JumpWindow), $"the blood at {x:0.00}: it strikes there for {d:0.00} s");
                d = Danger(stakes, x, Stake.HalfWidth, Stake.Rise, Stake.StrikeFor);
                if (d > 0f) Assert.That(Window(stakeTall, d), Is.GreaterThanOrEqualTo(ArenaWaves.JumpWindow), $"the stakes at {x:0.00}: they strike there for {d:0.00} s");
                d = Danger(roots, x, RootSurge.LowHalf, RootSurge.Rise, RootSurge.StrikeFor);
                if (d > 0f) Assert.That(Window(rootTall, d), Is.GreaterThanOrEqualTo(ArenaWaves.JumpWindow), $"the roots at {x:0.00}: they strike there for {d:0.00} s");
            }
            // the rats: a pack as long as it is, running by
            float pack = (2f * RatRun.HalfLength + 2f * HeroHalf) / RatRun.Speed;
            Assert.That(Window(RatRun.Height, pack), Is.GreaterThanOrEqualTo(ArenaWaves.JumpWindow), "the rats");
            // and none of them is taller than a jump clears with room to spare
            Assert.That(Mathf.Max(stakeTall, rootTall, BloodGeyser.Height), Is.LessThan(Jump.Max() - 1.5f));
        }

        /// <summary>Where a run comes again (the stakes' second wave, the roots coming back from the walls), the hero has
        /// landed from his jump over the first - even pressed at the last moment - and has the same window for the next.</summary>
        [Test]
        public void WhatRunsAgain_ComesWhenHeHasLanded_WithTheSameWindowToJumpIt()
        {
            float Again(float pause, float tall, float danger)
            {
                Above(tall, out float up, out float down);
                // (times from when the first begins to strike)
                float landed = -up + Air, earliest = pause + danger - down, latest = pause - up;
                return latest - Mathf.Max(earliest, landed);
            }
            float stakes = Stake.Rise * 0.6f + Stake.StrikeFor + Executioner.StakeSpacing / Executioner.StakeSpeed;
            Assert.That(Again(Executioner.StakeSecond, ExecutionerShapes.StakeTall * 1.07f, stakes), Is.GreaterThanOrEqualTo(ArenaWaves.JumpWindow), "his second wave of stakes");
            float roots = RootSurge.Rise * 0.6f + RootSurge.StrikeFor + Ent.RunSpacing / Ent.RunSpeed;
            Assert.That(Again(Ent.EchoPause, EntShapes.LowTall * 1.08f, roots), Is.GreaterThanOrEqualTo(ArenaWaves.JumpWindow), "its roots coming back");
        }

        /// <summary>How far the hero at <paramref name="heroX"/> has to go to stand clear of every cell.</summary>
        static float ToSafety(List<ArenaWaves.Cell> cells, float heroX, float half)
        {
            float best = float.MaxValue;
            for (float x = Left + HeroHalf; x <= Right - HeroHalf; x += 0.05f)
            {
                if (Mathf.Abs(x - heroX) >= best) continue;
                bool clear = true;
                foreach (var c in cells) if (Mathf.Abs(c.x - x) < half + HeroHalf + 0.1f) { clear = false; break; }
                if (clear) best = Mathf.Abs(x - heroX);
            }
            return best;
        }

        [Test]
        public void ACombsGap_IsReachedWithinItsWarning_WithTimeToReadIt()
        {
            foreach (float boss in new[] { -14f, 0f, 9f })
                foreach (float hero in new[] { -18.5f, -11f, -4f, 0.5f, 3f, 7.5f, 13f, 18.5f })
                {
                    string at = $"boss {boss}, hero {hero}";
                    float gap = ArenaWaves.GapFor(hero, Left, Right, Butcher.MeatGapHalf, Butcher.MeatGapReach, boss);
                    float run = ToSafety(ArenaWaves.Comb(Left, Right, Butcher.MeatSpacing, gap, Butcher.MeatGapHalf), hero, HangingCarcass.HalfWidth);
                    Assert.That(run / RunSpeed + SetOff, Is.LessThanOrEqualTo(HangingCarcass.Warning - Read), $"the meat ({at}): {run:0.0} m to its gap");

                    gap = ArenaWaves.GapFor(hero, Left, Right, Jester.BagGapHalf, Jester.BagGapReach, boss);
                    run = ToSafety(ArenaWaves.Comb(Left, Right, Jester.BagSpacing, gap, Jester.BagGapHalf), hero, Sandbag.HalfWidth);
                    Assert.That(run / RunSpeed + SetOff, Is.LessThanOrEqualTo(Sandbag.Warning - Read), $"the sandbags ({at}): {run:0.0} m to their gap");

                    var blades = ExecutionerLogic.GuillotineGaps(hero, Left, Right, boss);
                    run = ToSafety(ArenaWaves.Comb(Left, Right, Executioner.BladeSpacing, blades[0], Executioner.GapHalf), hero, GuillotineBlade.HalfWidth);
                    Assert.That(run / RunSpeed + SetOff, Is.LessThanOrEqualTo(GuillotineBlade.Warning - Read), $"the blades ({at}): {run:0.0} m to their gap");

                    var roots = EntLogic.CombGaps(3, hero, Left, Right, boss);
                    run = ToSafety(ArenaWaves.Comb(Left, Right, Ent.CombSpacing, roots[0], Ent.GapHalf), hero, RootSurge.HighHalf);
                    Assert.That(run / RunSpeed + SetOff, Is.LessThanOrEqualTo(RootSurge.WarningFor(true) - Read), $"the thickets ({at}): {run:0.0} m to their gap");
                }
        }

        [Test]
        public void ACombsRows_ShowOnceTheLastHasStruck_AndLeaveTimeToRunToTheNextGap()
        {
            // a row's warning begins when the one before strikes no more: one gap to run to at a time
            Assert.That(Executioner.RowEvery, Is.GreaterThanOrEqualTo(GuillotineBlade.Warning + GuillotineBlade.Fall), "his blades");
            Assert.That(Ent.RowEvery, Is.GreaterThanOrEqualTo(RootSurge.WarningFor(true) + RootSurge.StrikesFor(true)), "its thickets");
            foreach (float boss in new[] { -14f, 0f, 9f })
                foreach (float hero in new[] { -18.5f, -11f, -4f, 0.5f, 3f, 7.5f, 13f, 18.5f })
                {
                    var blades = ExecutionerLogic.GuillotineGaps(hero, Left, Right, boss);
                    for (int r = 1; r < blades.Length; r++)
                    {
                        // (from the last row fallen to the next let go, less the run from gap to gap)
                        float room = Executioner.RowEvery - GuillotineBlade.Fall - (Mathf.Abs(blades[r] - blades[r - 1]) / RunSpeed + SetOff);
                        Assert.That(room, Is.GreaterThanOrEqualTo(ArenaWaves.RowRoom), $"his blades (boss {boss}, hero {hero}): row {r}");
                    }
                    var roots = EntLogic.CombGaps(3, hero, Left, Right, boss);
                    for (int r = 1; r < roots.Length; r++)
                    {
                        float room = Ent.RowEvery - RootSurge.StrikesFor(true) - (Mathf.Abs(roots[r] - roots[r - 1]) / RunSpeed + SetOff);
                        Assert.That(room, Is.GreaterThanOrEqualTo(ArenaWaves.RowRoom), $"its thickets (boss {boss}, hero {hero}): row {r}");
                    }
                }
        }

        [Test]
        public void BeatsThatTakeTurns_LeaveTimeToStepAcross_OnceWhatStruckIsOver()
        {
            const float margin = 0.3f;
            // (from what struck being over till the other set strikes, less the step across)
            float blood = Butcher.FrenzyBeat - BloodGeyser.Live - (Butcher.FrenzySpacing / RunSpeed + SetOff);
            Assert.That(blood, Is.GreaterThanOrEqualTo(margin), "his blood in a frenzy");
            float traps = Jester.TrapBeat - (TrapdoorJack.Rise + TrapdoorJack.Stand) - (Jester.TrapSpacing / RunSpeed + SetOff);
            Assert.That(traps, Is.GreaterThanOrEqualTo(margin), "his trapdoors");
            float boughs = Ent.BoughBeat - FallingBough.Lasts - (Ent.BoughSpacing / RunSpeed + SetOff);
            Assert.That(boughs, Is.GreaterThanOrEqualTo(margin), "its boughs");
            // the tide: from the middle of the strip that wells up next, out of it whole
            float tide = PlagueDoctor.TideBeat - (MiasmaTide.RiseTime + PlagueDoctor.TideStand) - ((PlagueDoctor.TideSpacing * 0.5f + HeroHalf) / RunSpeed + SetOff);
            Assert.That(tide, Is.GreaterThanOrEqualTo(margin), "his tide");
            // and the next set says so only when the last one's warning is up
            foreach (float beat in new[] { Butcher.FrenzyBeat, Jester.TrapBeat, Ent.BoughBeat, PlagueDoctor.TideBeat })
                Assert.That(beat, Is.GreaterThanOrEqualTo(ArenaWaves.Warning + ArenaWaves.BeatAfter - 1e-4f));
        }

        [Test]
        public void TheHallRestsBetweenCalls_LessTheLowerItsLife_ButAlways()
        {
            Assert.That(ArenaWaves.Rest(1), Is.GreaterThan(ArenaWaves.Rest(2)));
            Assert.That(ArenaWaves.Rest(2), Is.GreaterThan(ArenaWaves.Rest(3)));
            Assert.That(ArenaWaves.Rest(3), Is.GreaterThanOrEqualTo(3f));
            foreach (int phase in new[] { 1, 2, 3 })
            {
                Assert.AreEqual(ArenaWaves.Rest(phase), PlagueLogic.WaveEvery(phase));
                Assert.AreEqual(ArenaWaves.Rest(phase), JesterLogic.WaveEvery(phase));
                Assert.AreEqual(ArenaWaves.Rest(phase), ExecutionerLogic.WaveEvery(phase));
                Assert.AreEqual(ArenaWaves.Rest(phase), EntLogic.WaveEvery(phase));
            }
            Assert.AreEqual(ArenaWaves.Rest(1), Butcher.WaveEvery);
            Assert.AreEqual(ArenaWaves.Rest(2), Butcher.RageWaveEvery);
            Assert.AreEqual(ArenaWaves.Rest(3), Butcher.FrenzyWaveEvery);
        }

        [Test]
        public void TheSchedule_HoldsTheHallTillItsLastCellIsOver_ThenCountsTheQuiet()
        {
            var s = new ArenaWaves.Schedule();
            Assert.IsFalse(s.Live);
            Assert.That(s.Quiet, Is.GreaterThan(1000f), "before its first wave nothing is held");
            var cells = ArenaWaves.Run(Left, Right, 0f, 1f, 10f);
            float end = s.Add(cells, 0.4f, ArenaWaves.Warning, 0.5f);
            Assert.AreEqual(ArenaWaves.Ends(cells, ArenaWaves.Warning, 0.5f), end, 1e-4f);
            Assert.AreEqual(19f / 10f + ArenaWaves.Warning + 0.5f, end, 0.06f, "the farthest cell's delay, its warning, its standing");
            Assert.IsTrue(s.Live);
            Assert.AreEqual(0f, s.Quiet);
            Assert.AreEqual(end, s.Left, 1e-4f);
            float t = 0f;
            while (t < end - 0.05f) { s.Tick(0.02f); t += 0.02f; Assert.IsTrue(s.Live, $"still in the hall at {t:0.00}"); }
            while (s.Live && t < end + 1f) { s.Tick(0.02f); t += 0.02f; }
            Assert.That(t, Is.InRange(end - 0.05f, end + 0.05f), "over when its last cell is");
            Assert.That(s.Quiet, Is.LessThan(0.05f));
            for (int i = 0; i < 50; i++) s.Tick(0.02f);
            Assert.AreEqual(1f, s.Quiet, 0.06f, "the quiet counted from when it was over");
            s.Add(cells, 0.4f, ArenaWaves.Warning, 0.5f);
            Assert.AreEqual(0f, s.Quiet, "and none while the next is in the hall");
            s.Clear();
            Assert.IsFalse(s.Live);
            Assert.That(s.Quiet, Is.GreaterThan(1000f), "its boss fallen, nothing is held");
        }

        [Test]
        public void TheSchedule_PressesOnlyWhereAndWhenItsWaveIsAtTheHero()
        {
            var s = new ArenaWaves.Schedule();
            // one cell at 10 m, striking in 3 s, standing 0.5 s
            s.Add(new[] { new ArenaWaves.Cell(10f, 2f) }, 0.4f, ArenaWaves.Warning, 0.5f);
            Assert.IsFalse(s.Presses(10f), "three seconds off: not yet");
            float t = 0f;
            while (t < 3f - ArenaWaves.PressAhead + 0.05f) { s.Tick(0.02f); t += 0.02f; }
            Assert.IsTrue(s.Presses(10f), "about to strike where he stands");
            Assert.IsTrue(s.Presses(10f + ArenaWaves.PressReach), "and within reach of it");
            Assert.IsFalse(s.Presses(10f + ArenaWaves.PressReach + 0.9f), "not further off");
            Assert.IsFalse(s.Presses(-5f));
            while (t < 3.2f) { s.Tick(0.02f); t += 0.02f; }
            Assert.IsTrue(s.Presses(10f), "striking");
            while (t < 3.6f) { s.Tick(0.02f); t += 0.02f; }
            Assert.IsFalse(s.Presses(10f), "over");
            Assert.IsFalse(s.Live);
        }

        [Test]
        public void TheSchedule_ASweep_IsAtEachPlaceAsItPasses_AndOverAtTheFarWall()
        {
            var s = new ArenaWaves.Schedule();
            float end = s.AddSweep(-19f, 19f, 10f, 0.9f, 1f);
            Assert.AreEqual(1f + 38f / 10f, end, 1e-3f);
            float t = 0f;
            // half way along it is there some 2.9 s in
            while (t < 1.1f) { s.Tick(0.02f); t += 0.02f; }
            Assert.IsTrue(s.Presses(-19f, 1f, 0.2f), "setting off at its wall");
            Assert.IsFalse(s.Presses(0f, 1f, 0.2f), "not yet in the middle");
            while (t < 2.9f) { s.Tick(0.02f); t += 0.02f; }
            Assert.IsTrue(s.Presses(0f, 1f, 0.2f), "in the middle");
            Assert.IsFalse(s.Presses(-19f, 1f, 0.2f), "gone from where it set off");
            while (s.Live && t < 10f) { s.Tick(0.02f); t += 0.02f; }
            Assert.That(t, Is.InRange(end - 0.1f, end + 0.3f), "over at the far wall");
        }

        /// <summary>What a call lets loose one after the other: the second is given the first's end and a breather for its
        /// delay - none of its warnings begins before the first is over, on every boss's own numbers.</summary>
        [Test]
        public void TheSecondOfACall_SaysSoOnlyABreatherAfterTheFirstIsOver()
        {
            void After(List<ArenaWaves.Cell> first, float half, float warning, float lasts, System.Func<float, List<ArenaWaves.Cell>> second, string what)
            {
                var s = new ArenaWaves.Schedule();
                float end = s.Add(first, half, warning, lasts);
                var next = second(end + ArenaWaves.Breather);
                float over = first.Max(c => c.delay + warning + lasts);
                Assert.That(next.Count, Is.GreaterThan(0), what);
                Assert.That(next.Min(c => c.delay), Is.GreaterThanOrEqualTo(over + ArenaWaves.Breather - 1e-3f), what);
            }
            After(ArenaWaves.Comb(Left, Right, Butcher.MeatSpacing, 5f, Butcher.MeatGapHalf), HangingCarcass.HalfWidth, HangingCarcass.Warning, HangingCarcass.Lasts,
                  d => ArenaWaves.Run(Left, Right, 0f, Butcher.BloodSpacing, Butcher.BloodSpeed, d), "the Butcher's blood after his meat");
            After(ArenaWaves.Comb(Left, Right, Jester.BagSpacing, 5f, Jester.BagGapHalf), Sandbag.HalfWidth, Sandbag.Warning, Sandbag.Lasts,
                  d => ArenaWaves.Alternate(Left, Right, Jester.TrapSpacing, Jester.TrapBeat, Jester.TrapBeats, d), "the Jester's trapdoors after his sandbags");
            After(ArenaWaves.Run(Left, Right, 0f, Executioner.StakeSpacing, Executioner.StakeSpeed), Stake.HalfWidth, ArenaWaves.Warning, Stake.Lasts,
                  d => ArenaWaves.Comb(Left, Right, Executioner.BladeSpacing, 5f, Executioner.GapHalf, d), "the Executioner's blades after his stakes");
            After(ArenaWaves.Alternate(Left, Right, Ent.BoughSpacing, Ent.BoughBeat, Ent.BoughBeats), FallingBough.HalfWidth, ArenaWaves.Warning, FallingBough.Lasts,
                  d => ArenaWaves.Run(Left, Right, 0f, Ent.RunSpacing, Ent.RunSpeed, d), "the Ent's roots after its boughs");
        }
    }
}
