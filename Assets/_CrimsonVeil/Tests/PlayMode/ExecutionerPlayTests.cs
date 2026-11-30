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
    /// The Executioner, the fourth boss (v0.138), on the real hero and his own prefab: the verdict goes through the shield
    /// and the axe sticks; the sweep is held by the shield; the sentence follows the hero, locks, and the blade falls
    /// where it locked; the charge into a wall stuns him; blows fill his wrath, he rages, and left alone he burns out and
    /// kneels spent, taking double; under half his life the blades fall on their own; his hooded head takes more.
    /// </summary>
    [Category("Hero")]
    public class ExecutionerPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, execGo;
        ScriptedInput input;
        PlayerHealth health;
        Executioner exec;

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
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            yield return null;
            DormancyWatch.Enabled = false;
            root = new GameObject("ExecutionerArena");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 4f));
            Box("wall", new Vector3(16f, 6f, 0f), new Vector3(1f, 12f, 4f));
            Box("wall", new Vector3(-16f, 6f, 0f), new Vector3(1f, 12f, 4f));
            extra?.Invoke();
            var holder = new GameObject("Holder"); holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            player.GetComponent<PlayerController>().InputSource = input;
            player.transform.position = new Vector3(heroX, 0.05f, 0f);
            execGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Executioner.prefab"), holder.transform);
            execGo.transform.position = Vector3.zero;
            player.transform.SetParent(null, true);
            execGo.transform.SetParent(null, true);
            Object.Destroy(holder);
            // (the frame the hero and the boss appear in is long - loading the hero's skin, his first pose: 0.3 s on the DELL -
            // and with the usual cap on a frame the boss walked 0.5-0.7 m in it before the test began: capped short for it)
            Time.maximumDeltaTime = 1f / 30f;
            player.SetActive(true);
            execGo.SetActive(true);
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            health = player.GetComponent<PlayerHealth>();
            exec = execGo.GetComponent<Executioner>();
            yield return null;
            Time.maximumDeltaTime = 1f / 3f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            DormancyWatch.Enabled = true;
            if (player != null) Object.Destroy(player);
            if (execGo != null) Object.Destroy(execGo);
            if (root != null) Object.Destroy(root);
            foreach (var m in Object.FindObjectsByType<SentenceMark>(FindObjectsSortMode.None)) Object.Destroy(m.gameObject);
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        void Set(string field, object value) =>
            typeof(Executioner).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(exec, value);

        void HoldShield() { input.cast = VeilForm.Shield; input.held = VeilForm.Shield; }

        void LifeTo(float share) => exec.Health.TryDamage(new DamageInfo { amount = exec.Health.Current - Executioner.MaxHealth * share });

        /// <summary>A blow at his front (or back), at <paramref name="height"/> over his feet.</summary>
        void Strike(float amount, float height = 1.2f, bool front = true) => exec.ReceiveHit(new DamageInfo
        {
            amount = amount, point = exec.transform.position + new Vector3((front ? 0.5f : -0.5f) * exec.Facing, height, 0f), kind = DamageKind.Slash,
        });

        /// <summary>The hero struck: his life or his scarf's charge (which takes a blow for him) went down.</summary>
        bool Struck(float life, float charge) => health.Model.Current < life - 1e-4f || player.GetComponent<VeilController>().Charge.Value < charge - 1e-4f;

        [UnityTest]
        public IEnumerator HeTurnsToTheHero_HisBodyWithHim()
        {
            // (v0.145, the user: "kat se nějak neobrací a vlastně útočí otočený na blbou stranu")
            yield return Arena(-6f);
            Set("sentenceTimer", 99f); Set("chargeTimer", 99f);
            health.Model.GrantInvulnerability(30f);
            yield return Until(() => exec.Facing == -1, 3f);
            Assert.AreEqual(-1, exec.Facing, "he turns to the hero");
            yield return Wait(0.6f);
            var visual = execGo.transform.Find("Visual");
            Assert.Less(visual.TransformDirection(Vector3.right).x, -0.9f, "his body faces him too (it stayed facing away)");
        }

        [UnityTest]
        public IEnumerator TheVerdict_GoesThroughTheShield_AndTheAxeSticks()
        {
            yield return Arena(2.6f);
            Set("sentenceTimer", 99f); Set("chargeTimer", 99f);
            HoldShield();
            float before = health.Model.Current;
            yield return Until(() => exec.Current == Executioner.State.VerdictWindup, 3f);
            Assert.AreEqual(Executioner.State.VerdictWindup, exec.Current, "within the axe's reach: he raises it");
            yield return Until(() => exec.Current == Executioner.State.Stuck, 3f);
            Assert.AreEqual(Executioner.State.Stuck, exec.Current, "the axe bites the floor");
            Assert.Less(health.Model.Current, before, "the shield did not hold it");
            yield return Wait(Executioner.StuckTime * 0.7f);
            Assert.AreEqual(Executioner.State.Stuck, exec.Current, "it stays stuck a while: the opening");
        }

        [UnityTest]
        public IEnumerator TheSweep_IsHeldByTheShield()
        {
            yield return Arena(3.9f);
            Set("sentenceTimer", 99f); Set("chargeTimer", 99f);
            HoldShield();
            var veil = player.GetComponent<VeilController>();
            yield return Until(() => veil.Form == VeilForm.Shield && veil.Hardness >= 0.75f, 2f);
            Set("nextHeavy", 1);
            float before = health.Model.Current;
            int blocks = health.BlockCount;
            yield return Until(() => exec.Current == Executioner.State.Sweep, 4f);
            Assert.AreEqual(Executioner.State.Sweep, exec.Current, "the sweep");
            yield return Until(() => exec.Current != Executioner.State.Sweep, 2f);
            Assert.AreEqual(before, health.Model.Current, 1e-4f, "held on the shield");
            Assert.Greater(health.BlockCount, blocks, "it was a block");
        }

        [UnityTest]
        public IEnumerator TheSentence_StandingStill_TheBladeFallsOnTheHero()
        {
            yield return Arena(7f);
            Set("chargeTimer", 99f); Set("sentenceTimer", 0f);
            float before = health.Model.Current, charge = player.GetComponent<VeilController>().Charge.Value;
            yield return Until(() => SentenceMark.All.Count > 0, 3f);
            Assert.AreEqual(1, SentenceMark.All.Count, "from afar he passes his sentence");
            var mark = SentenceMark.All[0];
            Assert.Less(Mathf.Abs(mark.X - player.transform.position.x), 1f, "the mark under the hero");
            yield return Until(() => mark == null || mark.Fallen, Executioner.SentenceFollow + Executioner.SentenceLock + 1f);
            Assert.IsTrue(mark != null && mark.Struck, "the blade fell on him");
            Assert.IsTrue(Struck(before, charge), "and hurt him");
        }

        [UnityTest]
        public IEnumerator TheSentence_MovingAfterTheLock_TheBladeFallsBehindHim()
        {
            yield return Arena(7f);
            Set("chargeTimer", 99f); Set("sentenceTimer", 0f);
            yield return Until(() => SentenceMark.All.Count > 0, 3f);
            var mark = SentenceMark.All[0];
            yield return Until(() => mark.Locked, Executioner.SentenceFollow + 0.5f);
            Assert.IsTrue(mark.Locked, "it locks");
            float lockedAt = mark.X;
            float before = health.Model.Current;
            input.moveX = 1f;
            yield return Until(() => mark == null || mark.Fallen, Executioner.SentenceLock + 0.5f);
            input.moveX = 0f;
            Assert.IsTrue(mark != null && mark.Fallen);
            Assert.AreEqual(lockedAt, mark.X, 1e-3f, "it fell where it locked");
            Assert.IsFalse(mark.Struck, "the hero had moved on");
            Assert.AreEqual(before, health.Model.Current, 1e-4f);
        }

        [UnityTest]
        public IEnumerator TheCharge_IntoAWall_StunsHim()
        {
            yield return Arena(7.5f, () => Box("near wall", new Vector3(9.5f, 6f, 0f), new Vector3(1f, 12f, 4f)));
            health.Model.GrantInvulnerability(10f);
            Set("sentenceTimer", 99f); Set("chargeTimer", 0f);
            yield return Until(() => exec.Current == Executioner.State.Charge, 3f);
            Assert.AreEqual(Executioner.State.Charge, exec.Current, "from afar on the level he charges");
            yield return Until(() => exec.Current == Executioner.State.Stunned, 3f);
            Assert.AreEqual(Executioner.State.Stunned, exec.Current, "into the wall: stunned");
            float life = exec.Health.Current;
            Strike(1f);
            Assert.AreEqual(Executioner.OpenShare, life - exec.Health.Current, 1e-3f, "and open");
        }

        [UnityTest]
        public IEnumerator Blows_FillHisWrath_HeRages_AndLeftAloneHeKneelsSpent()
        {
            yield return Arena(-12f);
            Set("sentenceTimer", 99f); Set("chargeTimer", 99f);
            for (int i = 0; i < 8 && !exec.Raging; i++) { Strike(0.5f); yield return Wait(0.35f); }   // (each lands: a creature shrugs blows a moment after one)
            Assert.IsTrue(exec.Raging, "his wrath full: he rages");
            Assert.Greater(exec.Tempo, 1f, "quicker");
            yield return Wait(0.35f);
            float rage = exec.RageLeft;
            Strike(0.5f);
            Assert.Greater(exec.RageLeft, rage + 0.3f, "a blow while he rages keeps it burning");
            yield return Until(() => exec.Current == Executioner.State.Spent, Executioner.RageLongest + 1f);
            Assert.AreEqual(Executioner.State.Spent, exec.Current, "left alone it burns out: he kneels spent");
            Assert.IsFalse(exec.Raging);
            yield return Wait(0.35f);
            float life = exec.Health.Current;
            Strike(1f);
            Assert.AreEqual(Executioner.SpentShare, life - exec.Health.Current, 1e-3f, "spent, he takes double");
        }

        [UnityTest]
        public IEnumerator UnderHalfHisLife_HeRoars_AndBladesFallOnTheHero()
        {
            yield return Arena(8f);
            health.Model.GrantInvulnerability(30f);
            Set("sentenceTimer", 99f); Set("chargeTimer", 99f);
            LifeTo(0.45f);
            yield return Until(() => exec.Current == Executioner.State.Roar, 3f);
            Assert.AreEqual(Executioner.State.Roar, exec.Current, "he roars");
            Assert.AreEqual(2, exec.Phase);
            yield return Until(() => SentenceMark.All.Count > 0, 4f);
            Assert.Greater(SentenceMark.All.Count, 0, "a blade's mark under the hero, without a sentence passed");
        }

        [UnityTest]
        public IEnumerator HisHoodedHead_TakesMore()
        {
            yield return Arena(-12f);
            Set("sentenceTimer", 99f); Set("chargeTimer", 99f);
            float life = exec.Health.Current;
            Strike(1f, ExecutionerLogic.HeadHeight + 0.3f);
            Assert.AreEqual(Executioner.HeadShare, life - exec.Health.Current, 1e-3f);
        }
    }
}
