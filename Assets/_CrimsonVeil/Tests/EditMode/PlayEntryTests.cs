using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// v0.114.10: entering Play in the editor without reloading the code. A menu closed late in the last run kept the
    /// hero deaf at the start of the next (Time.frameCount starts again at 1), and a slow frame made the scarf's
    /// simulation take ever more substeps, so the editor sank to 19-25 fps.
    /// </summary>
    [Category("UI")]
    [Category("Veil")]
    public class PlayEntryTests
    {
        [TearDown] public void TearDown() => InputBindings.ResetForPlay();

        [Test]
        public void ANewPlay_HearsTheHeroAtOnce_WhateverTheLastRunLeft()
        {
            InputBindings.GameplayBlocked = true;
            InputBindings.GameplayBlocked = false;   // (a menu closed: the next frame or two ignore the press that closed it)
            Assert.IsTrue(InputBindings.JustUnblocked);
            InputBindings.GameplayBlocked = true;    // (and a run stopped with a menu open)
            InputBindings.ResetForPlay();
            Assert.IsFalse(InputBindings.GameplayBlocked, "no menu open");
            Assert.IsFalse(InputBindings.JustUnblocked, "nothing just closed");
        }

        [Test]
        public void ASlowFrame_TakesLongerSubsteps_NotMoreOfThem()
        {
            const float sub = 1f / 120f;
            Assert.AreEqual(2, VeilSimulation.Substeps(1f / 60f, sub), "60 fps: two");
            Assert.AreEqual(VeilSimulation.MaxSubsteps, VeilSimulation.Substeps(VeilSimulation.MaxStepTime, sub), "a slow frame: no more than the cap");
            Assert.AreEqual(VeilSimulation.MaxSubsteps, VeilSimulation.Substeps(0.1f, sub));
            Assert.LessOrEqual(VeilSimulation.MaxStepTime / VeilSimulation.MaxSubsteps, 0.0101f, "a substep never longer than 10 ms");
        }
    }
}
