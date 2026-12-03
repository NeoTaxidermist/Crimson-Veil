using CrimsonVeil.Veil;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>The chain of blows: one weapon pressed again and again, the reset after a pause or another weapon, the finisher.</summary>
    [Category("Veil")]
    [Category("Combat")]
    public class VeilComboTests
    {
        static VeilCombo.Blow Strike(VeilCombo c, VeilForm form, float pauseAfter = 0.1f)
        {
            var b = c.Begin(form);
            c.Tick(0.3f);   // the blow plays (no time counts towards the pause while it does)
            c.End();
            c.Tick(pauseAfter);
            return b;
        }

        [Test]
        public void ThreeBlows_TheThirdIsTheFinisher_ThenItStartsAgain()
        {
            var c = new VeilCombo();
            var a = Strike(c, VeilForm.Sword);
            var b = Strike(c, VeilForm.Sword);
            var f = Strike(c, VeilForm.Sword);
            Assert.AreEqual(0, a.step); Assert.AreEqual(1, b.step); Assert.AreEqual(2, f.step);
            Assert.IsFalse(a.finisher || b.finisher);
            Assert.IsTrue(f.finisher);
            Assert.AreEqual(1f, a.DamageScale, 1e-5f, "an ordinary blow");
            Assert.AreEqual(VeilCombo.FinisherDamage, f.DamageScale, 1e-5f, "the finisher hits harder");
            Assert.Greater(f.KnockbackScale, 1f, "and throws further");
            // (0.5 until v0.199: the user wanted the blows to hit harder - knocked back along the blow, the foe is still
            // within the next one's reach)
            Assert.Less(a.KnockbackScale, 1f, "the blows before it knock the enemy back less than the finisher throws it");
            Assert.Less(b.KnockbackScale, 1f);
            Assert.Greater(f.ExtraRecovery, 0f, "and leaves the body longer to recover");
            Assert.AreEqual(0, Strike(c, VeilForm.Sword).step, "after the finisher a new chain");
        }

        [Test]
        public void APause_StartsTheChainAgain_SoALoneBlowIsAlwaysTheFirst()
        {
            var c = new VeilCombo();
            Strike(c, VeilForm.Sword, VeilCombo.ResetAfter + 0.1f);
            Assert.AreEqual(0, Strike(c, VeilForm.Sword, VeilCombo.ResetAfter + 0.1f).step);
            Assert.AreEqual(0, Strike(c, VeilForm.Sword).step);
            Assert.AreEqual(1, Strike(c, VeilForm.Sword).step, "in rhythm it goes on");
        }

        // The user: "kombo jen opakováním stejné zbraně ... jiná zbraň začne nové kombo". (Until v0.199 the chain went on
        // across weapons - a morph strike, a finisher harder for each different weapon.)
        [Test]
        public void AnotherWeapon_BeginsANewChain_OnlyTheSameOneGoesOn()
        {
            var c = new VeilCombo();
            Strike(c, VeilForm.Sword);
            Strike(c, VeilForm.Sword);
            var w = Strike(c, VeilForm.Whip);
            Assert.AreEqual(0, w.step, "sword, sword, whip: the whip begins a chain of its own");
            Assert.IsFalse(w.finisher);
            Assert.IsFalse(w.morph, "no morph strike");
            Assert.AreEqual(1f, w.Speed);
            Assert.AreEqual(1f, w.DamageScale, 1e-5f);
            Assert.AreEqual(1, Strike(c, VeilForm.Whip).step, "the whip again goes on");
            var f = Strike(c, VeilForm.Whip);
            Assert.IsTrue(f.finisher, "and the third whip is its finisher");
            Assert.AreEqual(VeilCombo.FinisherDamage, f.DamageScale, 1e-5f, "no bonus for variety: one weapon");
        }

        [Test]
        public void ThePauseCountsOnlyAfterTheBlow()
        {
            var c = new VeilCombo();
            c.Begin(VeilForm.Whip);
            c.Tick(VeilCombo.ResetAfter * 2f);   // a long blow, no pause
            c.End();
            Assert.AreEqual(1, c.Begin(VeilForm.Whip).step);
            c.Reset();
            Assert.AreEqual(0, c.Step);
            Assert.AreEqual(0, c.Begin(VeilForm.Sword).step);
        }
    }
}
