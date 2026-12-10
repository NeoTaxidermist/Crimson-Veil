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
    /// The Plague Doctor, the second boss (v0.120), on the real hero and his own prefab: the cane thrust hurts, a held
    /// shield bounces it and he reels open; his miasma withers the scarf and slows the hero, and a shield swing scatters
    /// it; a vial leaves a pool of poison the shield does not keep off; an arrow breaks a vial in the air; crowded he
    /// vanishes and rises behind the hero; two quick blows and he hops back; the censer broken, no more miasma.
    /// </summary>
    [Category("Hero")]
    public class PlagueDoctorPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, docGo;
        ScriptedInput input;
        PlayerController controller;
        PlayerHealth health;
        VeilController veil;
        PlagueDoctor doc;

        void Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
        }

        IEnumerator Arena(float heroX)
        {
            Time.timeScale = 1f;
            // (a scene an earlier test loaded - the ruins, a test room - may still stand with its own hero and creatures:
            // he would be the one found as the target. Cleared first.)
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            yield return null;
            // (nor may a camera an earlier test left far away put him to sleep as out of the picture)
            DormancyWatch.Enabled = false;
            root = new GameObject("PlagueArena");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 4f));
            Box("wall", new Vector3(18f, 6f, 0f), new Vector3(1f, 12f, 4f));
            Box("wall", new Vector3(-18f, 6f, 0f), new Vector3(1f, 12f, 4f));
            var holder = new GameObject("Holder"); holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            controller = player.GetComponent<PlayerController>();
            controller.InputSource = input;
            player.transform.position = new Vector3(heroX, 0.05f, 0f);
            docGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "PlagueDoctor.prefab"), holder.transform);
            docGo.transform.position = Vector3.zero;
            player.transform.SetParent(null, true);
            docGo.transform.SetParent(null, true);
            Object.Destroy(holder);
            player.SetActive(true);
            docGo.SetActive(true);
            veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            health = player.GetComponent<PlayerHealth>();
            doc = docGo.GetComponent<PlagueDoctor>();
            Set("crowTimer", 99f);   // (the crows held back but where a test lets them out)
            Set("waveTimer", 99f);   // (v0.239.0: and his waves - their own tests let them loose)
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            DormancyWatch.Enabled = true;
            if (player != null) Object.Destroy(player);
            if (docGo != null) Object.Destroy(docGo);
            if (root != null) Object.Destroy(root);
            foreach (var g in Object.FindObjectsByType<MiasmaCloud>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<PlagueVial>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<PlaguePool>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<CrowSwarm>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<RatRun>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<CrowSweep>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<MiasmaTide>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        /// <summary>Takes his life down to <paramref name="share"/> without a blow.</summary>
        void LifeTo(float share) => doc.Health.TryDamage(new DamageInfo { amount = doc.Health.Current - PlagueDoctor.MaxHealth * share });

        // ---------------------------------------------------------------- v0.122

        [UnityTest]
        public IEnumerator HisCoatFlungOpen_CrowsBurstOut_AtTheHero()
        {
            yield return Arena(6f);
            Set("caneTimer", 99f); Set("miasmaTimer", 99f); Set("vialTimer", 99f); Set("vanishTimer", 99f); Set("crowTimer", 0f);
            yield return Until(() => doc.Current == PlagueDoctor.State.CrowWindup, 2f);
            Assert.AreEqual(PlagueDoctor.State.CrowWindup, doc.Current, "his coat flung open");
            yield return Until(() => doc.Swarm != null, 2f);
            Assert.IsNotNull(doc.Swarm, "a swarm of crows let out");
            Assert.Greater(doc.Swarm.Alive, 0);
            yield return Wait(1f);
            Assert.IsTrue(doc.Swarm.EngagedWithHero, "and it goes for the hero");
        }

        [UnityTest]
        public IEnumerator UnderHalf_HisMaskCracks_HeIsQuicker_AndLeavesMiasmaBehind()
        {
            yield return Arena(5f);
            Set("caneTimer", 99f); Set("miasmaTimer", 99f); Set("vialTimer", 99f); Set("vanishTimer", 99f);
            LifeTo(0.45f);
            yield return Until(() => doc.Current == PlagueDoctor.State.Cough, 2f);
            Assert.AreEqual(PlagueDoctor.State.Cough, doc.Current, "he doubles up, coughing");
            Assert.AreEqual(2, doc.Phase, "his mask cracked");
            Assert.AreEqual(PlagueDoctor.RageTempo, doc.Tempo, 1e-4f, "every wind-up quicker");
            yield return Until(() => MiasmaCloud.All.Count > 0, PlagueDoctor.CoughTime + 1.5f);
            Assert.Greater(MiasmaCloud.All.Count, 0, "his plague leaks out of the cracked mask");
        }

        [UnityTest]
        public IEnumerator UnderAFifth_HisMiasmaDrownsTheHall_AndNoBlowScattersIt()
        {
            yield return Arena(12f);
            Set("caneTimer", 99f); Set("miasmaTimer", 99f); Set("vialTimer", 99f); Set("vanishTimer", 99f);
            LifeTo(0.15f);
            yield return Until(() => doc.HallMist != null, 3f);
            Assert.AreEqual(3, doc.Phase);
            Assert.IsNotNull(doc.HallMist, "the hall drowned");
            Assert.IsTrue(doc.HallMist.IsHall);
            Assert.IsFalse(doc.HallMist.ReceiveHit(new DamageInfo { amount = 1f, kind = DamageKind.Bash }), "no shield swing scatters it");
            yield return Wait(0.3f);
            Assert.Less(controller.Motor.Pace, 1f, "there is no stepping out of it: he wades");
            doc.Kill();
            yield return Wait(0.2f);
            Assert.IsTrue(doc.HallMist == null || doc.HallMist.Scattered, "it lifts when he falls");
        }

        [UnityTest]
        public IEnumerator ALedgeLowerThanHisHat_StopsHim_NotHisHeadPassingThroughIt()
        {
            yield return Arena(11f);   // (within his sight)
            Box("low ledge", new Vector3(3f, 2.55f, 0f), new Vector3(2f, 0.5f, 4f));   // (its underside at 2.3 m: he stands 2.85)
            Physics.SyncTransforms();
            Set("caneTimer", 99f); Set("miasmaTimer", 99f); Set("vialTimer", 99f); Set("vanishTimer", 99f);
            yield return Wait(3f);
            Assert.Less(docGo.transform.position.x, 2f - 0.42f + 0.05f, "he walked up to the ledge and no further");
            Assert.Greater(docGo.transform.position.x, 1f, "but he did come on");
        }

        /// <summary>
        /// (v0.239.0, the user: "teď víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane") A hero
        /// standing 14 m off and doing nothing but shoot is struck again and again: the doctor's waves find him where he
        /// stands (rats along the floor, crows at head height, his miasma in strips). (Before them: not one hit in the
        /// minute, and the doctor shot dead where he stood.)
        /// </summary>
        [UnityTest]
        public IEnumerator AHeroStandingOffAndShooting_IsStruckAgainAndAgain()
        {
            yield return Arena(14f);
            Set("crowTimer", 0f);   // (as he is met in the game: his crows ready)
            Set("waveTimer", PlagueDoctor.WaveFirst);
            int hits = 0; float taken = 0f; string kinds = "";
            health.Model.Damaged += d => { hits++; taken += d.amount; kinds += d.kind + " "; };
            health.Absorbed += () => { hits++; kinds += "(scarf) "; };
            // turned to face him, then still
            input.moveX = -1f;
            yield return null; yield return null;
            input.moveX = 0f;
            Time.timeScale = 2f;
            float start = Time.time, nextShot = 0f, docFell = -1f;
            float hisLife = doc.Health.Current;
            while (health.IsAlive && doc != null && !doc.IsDead && Time.time - start < 60f)
            {
                if (Time.time - start >= nextShot) { input.cast = VeilForm.Bow; nextShot += 0.9f; }
                yield return null;
            }
            if (doc != null && doc.IsDead) docFell = Time.time - start;
            Time.timeScale = 1f;
            float lasted = Time.time - start;
            Debug.Log($"[standoff] hero {(health.IsAlive ? "stood" : "fell")} after {lasted:0.0} s, {hits} hits ({taken:0.00} of life: {kinds}), "
                      + $"the doctor lost {hisLife - (doc != null ? doc.Health.Current : 0f):0.0} of {PlagueDoctor.MaxHealth:0}"
                      + (docFell >= 0f ? $", shot dead after {docFell:0.0} s" : ""));
            Assert.That(hits, Is.GreaterThanOrEqualTo(StandoffHits),
                        $"standing off and shooting he was struck {hits} times ({taken:0.00} of life) in {lasted:0.0} s");
        }

        /// <summary>How many times at the least a hero standing off and shooting is struck before he fells the doctor
        /// (v0.239.0 measured: 11 hits, and he fell after 23.6 s with the doctor at 2.2 of his 18).</summary>
        const int StandoffHits = 6;

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        void Set(string field, object value) =>
            typeof(PlagueDoctor).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(doc, value);

        /// <summary>Only the cane: the rest of what he does held back.</summary>
        void OnlyTheCane() { Set("miasmaTimer", 99f); Set("vialTimer", 99f); Set("vanishTimer", 99f); }

        [UnityTest]
        public IEnumerator TheCaneThrust_HurtsAnUnguardedHero()
        {
            yield return Arena(2.2f);
            OnlyTheCane();
            float before = health.Model.Current;
            yield return Until(() => doc.Current == PlagueDoctor.State.CaneWindup, 2f);
            Assert.AreEqual(PlagueDoctor.State.CaneWindup, doc.Current, "in the cane's reach: he draws it back");
            yield return Until(() => doc.Current == PlagueDoctor.State.Recover, 2f);
            Assert.IsTrue(health.Model.Current < before || !veil.Charge.IsFull, "it struck: a wound, or the scarf took it");
        }

        [UnityTest]
        public IEnumerator AHeldShield_BouncesTheCane_AndHeReelsOpen()
        {
            yield return Arena(2.2f);
            OnlyTheCane();
            Set("caneTimer", 1.2f);
            input.cast = VeilForm.Shield; input.held = VeilForm.Shield;
            yield return Until(() => veil.Form == VeilForm.Shield && veil.Hardness >= 0.75f, 1.1f);
            float before = health.Model.Current;
            yield return Until(() => doc.Current == PlagueDoctor.State.CaneBounced, 3f);
            Assert.AreEqual(PlagueDoctor.State.CaneBounced, doc.Current, "the cane bounced off the shield");
            Assert.AreEqual(before, health.Model.Current, 1e-4f, "held");
            Assert.AreEqual(PlagueDoctor.OpenShare, PlagueLogic.Share(true, false, true), 1e-4f, "and he is open from the front");
        }

        [UnityTest]
        public IEnumerator HisMiasma_WithersTheScarf_SlowsTheHero_AndAShieldSwingScattersIt()
        {
            yield return Arena(4.2f);
            Set("caneTimer", 99f); Set("vialTimer", 99f); Set("vanishTimer", 99f);
            yield return Until(() => MiasmaCloud.All.Count > 0, 3f);
            Assert.Greater(MiasmaCloud.All.Count, 0, "the censer swung: a cloud");
            var cloud = MiasmaCloud.All[0];
            Assert.IsTrue(cloud.Holds(player.transform.position + Vector3.up * 0.9f), "over the hero");
            float charge = veil.Charge.Value;
            yield return Wait(1f);
            Assert.Less(veil.Charge.Value, charge, "the scarf withers in it");
            Assert.Less(controller.Motor.Pace, 1f, "and he wades");
            // a swing of the shield scatters it
            input.cast = VeilForm.Shield;
            yield return Until(() => cloud == null || cloud.Scattered, 1.5f);
            Assert.IsTrue(cloud == null || cloud.Scattered, "scattered by the shield");
            yield return null;
            Assert.AreEqual(1f, controller.Motor.Pace, 1e-4f, "free to run again");
        }

        [UnityTest]
        public IEnumerator AVial_LeavesAPoolOfPoison_TheShieldDoesNotKeepOff()
        {
            yield return Arena(8f);
            Set("caneTimer", 99f); Set("miasmaTimer", 99f); Set("vanishTimer", 99f);
            yield return Until(() => PlaguePool.All.Count > 0, 4f);
            Assert.Greater(PlaguePool.All.Count, 0, "the vial broke into a pool");
            var pool = PlaguePool.All[0];
            Assert.Less(Mathf.Abs(pool.transform.position.x - player.transform.position.x), 1.5f, "at the hero's feet");
            // stand in it with the shield up: it eats in all the same
            health.Model.GrantInvulnerability(0f);
            player.transform.position = new Vector3(pool.transform.position.x, 0.05f, 0f);
            input.cast = VeilForm.Shield; input.held = VeilForm.Shield;
            float before = health.Model.Current;
            bool fullScarf = veil.Charge.IsFull;
            yield return Wait(PlaguePool.Tick * 2.2f);
            Assert.IsTrue(health.Model.Current < before || fullScarf, "poison: the shield is no help");
        }

        [UnityTest]
        public IEnumerator AnArrow_BreaksAVialInTheAir()
        {
            yield return Arena(8f);
            Set("caneTimer", 99f); Set("miasmaTimer", 99f); Set("vanishTimer", 99f);
            PlagueVial vial = null;
            yield return Until(() => (vial = Object.FindFirstObjectByType<PlagueVial>()) != null, 3f);
            Assert.IsNotNull(vial, "a vial in the air");
            yield return null;
            Vector3 at = vial.transform.position;
            Assert.IsTrue(vial.ReceiveHit(new DamageInfo { amount = 1f, point = at, kind = DamageKind.Arrow }), "an arrow breaks it");
            yield return null;
            Assert.Greater(PlaguePool.All.Count, 0, "its poison spilt below");
            Assert.Less(Mathf.Abs(PlaguePool.All[0].transform.position.x - at.x), 0.3f, "under where it broke");
        }

        [UnityTest]
        public IEnumerator Crowded_HeVanishes_AndRisesBehindTheHero()
        {
            yield return Arena(1.2f);
            Set("caneTimer", 99f); Set("miasmaTimer", 99f); Set("vialTimer", 99f);
            yield return Until(() => doc.Current == PlagueDoctor.State.Vanish, 2f);
            Assert.AreEqual(PlagueDoctor.State.Vanish, doc.Current, "pressed close: he sinks away");
            yield return Until(() => doc.Hidden, 1f);
            float h = doc.Health.Current;
            Assert.IsFalse(doc.ReceiveHit(new DamageInfo { amount = 1f, point = doc.transform.position + Vector3.up, kind = DamageKind.Slash }), "nothing to strike");
            float heroX = player.transform.position.x;
            int heroFacing = controller.Motor.Facing;
            yield return Until(() => doc.Current == PlagueDoctor.State.Appear, 2f);
            Assert.AreEqual(PlagueDoctor.State.Appear, doc.Current, "he rises");
            Assert.AreEqual(-heroFacing, Math.Sign(doc.transform.position.x - heroX), "behind the hero");
            yield return Until(() => doc.Current == PlagueDoctor.State.CaneWindup, 1f);
            Assert.AreEqual(PlagueDoctor.State.CaneWindup, doc.Current, "the cane already drawn back");
        }

        [UnityTest]
        public IEnumerator TwoQuickBlows_HeHopsBackOutOfReach()
        {
            yield return Arena(12f);
            var src = new GameObject("Blow"); src.transform.position = new Vector3(1.2f, 1.4f, 0f);
            doc.ReceiveHit(new DamageInfo { amount = 0.5f, point = src.transform.position, kind = DamageKind.Slash, source = src });
            yield return Wait(0.2f);
            float x = doc.transform.position.x;
            doc.ReceiveHit(new DamageInfo { amount = 0.5f, point = src.transform.position, kind = DamageKind.Slash, source = src });
            Object.Destroy(src);
            Assert.AreEqual(PlagueDoctor.State.Hop, doc.Current, "two blows in a breath: he hops");
            yield return Wait(PlagueDoctor.HopTime);
            Assert.Less(doc.transform.position.x, x - 1.2f, "back, away from the blows");
        }

        [UnityTest]
        public IEnumerator TheCenser_BrokenInThreeBlows_NoMoreMiasma()
        {
            yield return Arena(12f);
            var target = docGo.GetComponentInChildren<CenserTarget>(true);
            Assert.IsNotNull(target, "the censer can be struck");
            for (int i = 0; i < PlagueDoctor.CenserHits; i++)
            {
                Assert.IsFalse(doc.CenserBroken);
                target.ReceiveHit(new DamageInfo { amount = 1f, point = target.transform.position, kind = DamageKind.Slash });
            }
            Assert.IsTrue(doc.CenserBroken, "broken");
            player.transform.position = new Vector3(4.2f, 0.05f, 0f);
            Set("caneTimer", 99f); Set("vialTimer", 99f); Set("vanishTimer", 99f);
            yield return Wait(2.5f);
            Assert.AreEqual(0, MiasmaCloud.All.Count, "no more miasma");
        }
    }
}
