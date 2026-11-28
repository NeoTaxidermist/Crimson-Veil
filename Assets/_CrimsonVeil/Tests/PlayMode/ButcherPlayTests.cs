using System;
using System.Collections;
using CrimsonVeil.Combat;
using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// The Butcher, the first boss (v0.117), on the real hero and his own prefab: the chop goes through the shield and
    /// the cleaver sticks; the sweep is held by the shield (and he does not reel from it); the apron halves blows from
    /// the front, the back and the head take more; blows fill his poise until he staggers; the hook tears the hero to
    /// him; a missed hook bites into stone and is a ring for the whip; pressed against him, the hero is thrown off.
    /// </summary>
    [Category("Hero")]
    public class ButcherPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, butcherGo;
        ScriptedInput input;
        PlayerController controller;
        PlayerHealth health;
        Butcher butcher;

        GameObject Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
            return b;
        }

        IEnumerator Arena(float heroX, Action extra = null)
        {
            Time.timeScale = 1f;
            root = new GameObject("ButcherArena");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 4f));
            Box("wall", new Vector3(16f, 6f, 0f), new Vector3(1f, 12f, 4f));
            extra?.Invoke();
            var holder = new GameObject("Holder"); holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            controller = player.GetComponent<PlayerController>();
            controller.InputSource = input;
            player.transform.position = new Vector3(heroX, 0.05f, 0f);
            butcherGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Butcher.prefab"), holder.transform);
            butcherGo.transform.position = new Vector3(0f, 0f, 0f);
            player.transform.SetParent(null, true);
            butcherGo.transform.SetParent(null, true);
            Object.Destroy(holder);
            player.SetActive(true);
            butcherGo.SetActive(true);
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            health = player.GetComponent<PlayerHealth>();
            butcher = butcherGo.GetComponent<Butcher>();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (player != null) Object.Destroy(player);
            if (butcherGo != null) Object.Destroy(butcherGo);
            if (root != null) Object.Destroy(root);
            foreach (var g in Object.FindObjectsByType<CrimsonVeil.World.GrapplePoint>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        void HoldShield() { input.cast = VeilForm.Shield; input.held = VeilForm.Shield; }

        [UnityTest]
        public IEnumerator TheChop_GoesThroughTheShield_AndTheCleaverSticks()
        {
            yield return Arena(2.3f);
            HoldShield();
            float before = health.Model.Current;
            yield return Until(() => butcher.Current == Butcher.State.ChopWindup, 3f);
            Assert.AreEqual(Butcher.State.ChopWindup, butcher.Current, "close in front of him: he raises the cleaver");
            yield return Until(() => butcher.Current == Butcher.State.Stuck, 3f);
            Assert.AreEqual(Butcher.State.Stuck, butcher.Current, "the cleaver bites into the floor");
            Assert.Less(health.Model.Current, before, "the shield did not hold it: a crushing blow");
            yield return Wait(Butcher.StuckTime * 0.8f);
            Assert.AreEqual(Butcher.State.Stuck, butcher.Current, "and it stays stuck a while: the opening");
        }

        [UnityTest]
        public IEnumerator TheSweep_IsHeldByTheShield_AndHeDoesNotReelFromIt()
        {
            // (the shield raised out of his reach and formed first - it holds only once it is hard; then he walks in)
            yield return Arena(3.6f);
            HoldShield();
            var veil = player.GetComponent<VeilController>();
            yield return Until(() => veil.Form == VeilForm.Shield && veil.Hardness >= 0.75f, 2f);
            typeof(Butcher).GetField("nextHeavy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(butcher, 1);
            float before = health.Model.Current;
            int blocks = health.BlockCount;
            yield return Until(() => butcher.Current == Butcher.State.Sweep, 3f);
            Assert.AreEqual(Butcher.State.Sweep, butcher.Current, "the sweep");
            yield return Until(() => butcher.Current != Butcher.State.Sweep, 2f);
            Assert.AreEqual(before, health.Model.Current, 1e-4f, "held on the shield");
            Assert.Greater(health.BlockCount, blocks, "it was a block");
            Assert.IsFalse(butcher.Reeling, "a boss does not reel from a block");
            Assert.Greater(butcher.Poise, 0f, "it filled his poise instead");
        }

        [UnityTest]
        public IEnumerator TheApron_HalvesBlowsFromTheFront_TheBackAndTheHeadTakeMore()
        {
            yield return Arena(12f);
            var src = new GameObject("Blow");
            float Hit(float x, float y)
            {
                src.transform.position = new Vector3(x, y, 0f);
                float h = butcher.Health.Current;
                butcher.ReceiveHit(new DamageInfo { amount = 1f, point = new Vector3(x, y, 0f), kind = DamageKind.Slash, source = src });
                return h - butcher.Health.Current;
            }
            yield return Wait(0.2f);
            float front = Hit(1.2f, 1.2f);
            yield return Wait(0.2f);
            float back = Hit(-1.2f, 1.2f);
            yield return Wait(0.2f);
            float head = Hit(-0.5f, 2.8f);
            Object.Destroy(src);
            Assert.AreEqual(Butcher.FrontShare, front, 1e-3f, "from the front the apron halves it");
            Assert.AreEqual(Butcher.BackShare, back, 1e-3f, "his back is bare");
            Assert.AreEqual(Butcher.BackShare * Butcher.HeadShare, head, 1e-3f, "the sack on his head, double");
            Assert.IsFalse(butcher.Reeling, "no blow makes him reel");
        }

        [UnityTest]
        public IEnumerator Blows_FillHisPoise_UntilHeStaggers()
        {
            yield return Arena(12f);
            var src = new GameObject("Blow");
            src.transform.position = new Vector3(-1.5f, 1.2f, 0f);
            int n = 0;
            while (butcher.Current != Butcher.State.Staggered && n < 10)
            {
                butcher.ReceiveHit(new DamageInfo { amount = 1.25f, point = src.transform.position, kind = DamageKind.Pierce, source = src });
                n++;
                yield return Wait(0.15f);
            }
            Object.Destroy(src);
            Assert.AreEqual(Butcher.State.Staggered, butcher.Current, "his poise broke: he staggers");
            Assert.LessOrEqual(n, 4, "four spear thrusts break it");
            yield return Wait(Butcher.StaggerTime + 0.3f);
            Assert.AreNotEqual(Butcher.State.Staggered, butcher.Current, "and he heaves himself up again");
            Assert.AreEqual(0f, butcher.Poise, 1e-4f);
        }

        [UnityTest]
        public IEnumerator TheHook_TearsTheHeroToHim()
        {
            yield return Arena(6.5f);
            yield return Until(() => butcher.Current == Butcher.State.HookPull, 4f);
            Assert.AreEqual(Butcher.State.HookPull, butcher.Current, "the hook caught him");
            yield return Wait(0.5f);
            Assert.Less(player.transform.position.x, 4.5f, "and tore him in on the chain");
            yield return Until(() => butcher.Current == Butcher.State.ChopWindup || butcher.Current == Butcher.State.Chop, 2f);
            Assert.IsTrue(butcher.Current == Butcher.State.ChopWindup || butcher.Current == Butcher.State.Chop, "a quick chop follows");
        }

        [UnityTest]
        public IEnumerator AMissedHook_BitesTheStone_AndIsARingForTheWhip()
        {
            yield return Arena(6.5f, () => Box("pillar", new Vector3(4f, 2.2f, 0f), new Vector3(0.5f, 2.4f, 4f)));
            yield return Until(() => butcher.Current == Butcher.State.HookStuck, 4f);
            Assert.AreEqual(Butcher.State.HookStuck, butcher.Current, "the hook bit into the pillar");
            Assert.IsNotNull(butcher.HookRing, "a ring for the whip");
            Assert.Less(Mathf.Abs(butcher.HookRing.transform.position.x - 3.75f), 0.4f, "where it struck");
            yield return Wait(Butcher.HookStuckTime + 0.3f);
            Assert.IsNull(butcher.HookRing, "torn free again, no ring");
        }

        [UnityTest]
        public IEnumerator PressedAgainstHim_TheHeroIsThrownOff()
        {
            yield return Arena(1f);
            yield return Until(() => butcher.Current == Butcher.State.Belly, 3f);
            Assert.AreEqual(Butcher.State.Belly, butcher.Current, "too close: the belly");
            yield return Wait(0.6f);
            Assert.Greater(player.transform.position.x, 2.4f, "thrown off him");
        }
    }
}
