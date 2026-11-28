using CrimsonVeil.Combat;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>The Butcher's rules without the engine (v0.118): what he chooses, his phases, what a blow does to him.</summary>
    public class ButcherLogicTests
    {
        static Butcher.State Pick(float d, bool hook = true, bool grab = true, bool meat = true, bool spin = true, int phase = 1, float above = 0f, bool faces = true, bool behind = false)
        {
            int heavy = 0;
            return ButcherLogic.Choose(new ButcherLogic.Situation
            {
                facesHero = faces, heroBehind = behind, distance = d, heroAbove = above,
                hookReady = hook, grabReady = grab, meatReady = meat, spinReady = spin, phase = phase,
            }, ref heavy);
        }

        [Test]
        public void HuggedClose_InFrontOrBehind_TheBelly()
        {
            Assert.AreEqual(Butcher.State.BellyWindup, Pick(1f));
            Assert.AreEqual(Butcher.State.BellyWindup, Pick(1f, faces: false, behind: true));
        }

        [Test]
        public void StandingBeforeHim_TheGrab_ThenTheCleaver()
        {
            Assert.AreEqual(Butcher.State.GrabWindup, Pick(1.9f));
            Assert.AreEqual(Butcher.State.ChopWindup, Pick(1.9f, grab: false), "the grab not ready: the cleaver");
            Assert.AreEqual(Butcher.State.ChopWindup, Pick(1.9f, above: 1.5f), "out of the grab's reach above: the cleaver");
        }

        [Test]
        public void InTheCleaversReach_ChopAndSweepInTurn()
        {
            int heavy = 0;
            var s = new ButcherLogic.Situation { facesHero = true, distance = 3f, phase = 1 };
            Assert.AreEqual(Butcher.State.ChopWindup, ButcherLogic.Choose(s, ref heavy));
            Assert.AreEqual(Butcher.State.SweepWindup, ButcherLogic.Choose(s, ref heavy));
            Assert.AreEqual(Butcher.State.ChopWindup, ButcherLogic.Choose(s, ref heavy));
        }

        [Test]
        public void FurtherOff_TheHook_BeyondItTheMeat()
        {
            Assert.AreEqual(Butcher.State.HookWindup, Pick(6f));
            Assert.AreEqual(Butcher.State.MeatWindup, Pick(6f, hook: false), "the hook not back: meat");
            Assert.AreEqual(Butcher.State.MeatWindup, Pick(10f), "out of the hook's reach: meat");
            Assert.AreEqual(Butcher.State.MeatWindup, Pick(3f, above: 3f), "up above him: meat");
            Assert.AreEqual(Butcher.State.Walk, Pick(10f, meat: false), "nothing ready: he walks on");
            Assert.AreEqual(Butcher.State.Walk, Pick(20f));
        }

        [Test]
        public void InAFrenzy_NearEnough_TheSpin()
        {
            Assert.AreEqual(Butcher.State.SpinWindup, Pick(4f, phase: 3));
            Assert.AreNotEqual(Butcher.State.SpinWindup, Pick(4f, phase: 2), "only in the frenzy");
            Assert.AreEqual(Butcher.State.BellyWindup, Pick(1f, phase: 3), "hugged, still the belly");
        }

        [Test]
        public void ThePhases_ByHisLife()
        {
            Assert.AreEqual(1, ButcherLogic.PhaseAt(1f));
            Assert.AreEqual(1, ButcherLogic.PhaseAt(0.51f));
            Assert.AreEqual(2, ButcherLogic.PhaseAt(0.5f));
            Assert.AreEqual(2, ButcherLogic.PhaseAt(0.21f));
            Assert.AreEqual(3, ButcherLogic.PhaseAt(0.2f));
        }

        [Test]
        public void TheApron_TheBack_TheHead_AndOpenedUp()
        {
            Assert.AreEqual(Butcher.FrontShare, ButcherLogic.Share(true, false, false, false), 1e-5f);
            Assert.AreEqual(Butcher.BackShare, ButcherLogic.Share(false, false, false, false), 1e-5f);
            Assert.AreEqual(Butcher.FrontShare * Butcher.HeadShare, ButcherLogic.Share(true, true, false, false), 1e-5f);
            Assert.AreEqual(Butcher.BackShare, ButcherLogic.Share(true, false, true, false), 1e-5f, "opened up: the front as the back");
        }

        [Test]
        public void ASpear_FillsHisPoiseMost_AWhipLeast()
        {
            float spear = ButcherLogic.PoiseOf(new DamageInfo { amount = 1f, kind = DamageKind.Pierce });
            float sword = ButcherLogic.PoiseOf(new DamageInfo { amount = 1f, kind = DamageKind.Slash });
            float whip = ButcherLogic.PoiseOf(new DamageInfo { amount = 1f, kind = DamageKind.Lash });
            Assert.Greater(spear, sword);
            Assert.Greater(sword, whip);
        }

        [Test]
        public void ThrownMeat_LandsWhereItIsAimed()
        {
            Vector3 from = new Vector3(0f, 2.5f, 0f), to = new Vector3(9f, 0.5f, 0f);
            const float time = 0.8f;
            Vector3 v = ButcherMeat.Aim(from, to, time);
            Vector3 at = from + v * time + 0.5f * Vector3.down * ButcherMeat.Gravity * time * time;
            Assert.Less((at - to).magnitude, 1e-3f);
        }
    }
}
