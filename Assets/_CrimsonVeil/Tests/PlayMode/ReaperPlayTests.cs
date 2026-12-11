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
    /// The Reaper, the sixth boss (v0.148), on the real hero and his own prefab: the reap strikes low and drags the hero
    /// in; blows pass through him while he floats and land while he strikes; the hook drags the hero in, a blow knocks it
    /// off and leaves him open; the hourglass slows the hero, an arrow stops it; through the dark he comes out on the
    /// hero's other side; the souls rise and each one slain gives life back; cracked he throws the scythe and it comes
    /// back; under a fifth the great hourglass runs out into the last reap.
    /// </summary>
    [Category("Hero")]
    public class ReaperPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, reaperGo;
        ScriptedInput input;
        PlayerHealth health;
        Reaper reaper;

        GameObject Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
            return b;
        }

        IEnumerator Arena(float heroX)
        {
            Time.timeScale = 1f;
            ReaperTime.Clear();
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
            yield return null;
            DormancyWatch.Enabled = false;
            root = new GameObject("ReaperArena");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 4f));
            Box("wall", new Vector3(18f, 6f, 0f), new Vector3(1f, 12f, 4f));
            Box("wall", new Vector3(-18f, 6f, 0f), new Vector3(1f, 12f, 4f));
            var holder = new GameObject("Holder"); holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            player.GetComponent<PlayerController>().InputSource = input;
            player.transform.position = new Vector3(heroX, 0.05f, 0f);
            reaperGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Reaper.prefab"), holder.transform);
            reaperGo.transform.position = Vector3.zero;
            player.transform.SetParent(null, true);
            reaperGo.transform.SetParent(null, true);
            Object.Destroy(holder);
            player.SetActive(true);
            reaperGo.SetActive(true);
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            health = player.GetComponent<PlayerHealth>();
            reaper = reaperGo.GetComponent<Reaper>();
            Hold();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            DormancyWatch.Enabled = true;
            ReaperTime.Clear();
            if (player != null) Object.Destroy(player);
            if (reaperGo != null) Object.Destroy(reaperGo);
            if (root != null) Object.Destroy(root);
            foreach (var h in Object.FindObjectsByType<ReaperHook>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var s in Object.FindObjectsByType<ThrownScythe>(FindObjectsSortMode.None)) Object.Destroy(s.gameObject);
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        void Set(string field, object value) =>
            typeof(Reaper).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(reaper, value);

        void Enter(Reaper.State s) =>
            typeof(Reaper).GetMethod("Enter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(reaper, new object[] { s });

        void Hold() { foreach (var t in new[] { "hookTimer", "glassTimer", "fadeTimer", "soulsTimer", "throwTimer", "waveTimer" }) Set(t, 99f); }

        void LifeTo(float share) => reaper.Health.TryDamage(new DamageInfo { amount = reaper.Health.Current - Reaper.MaxHealth * share });

        bool Struck(float life, float charge) => health.Model.Current < life - 1e-4f || player.GetComponent<VeilController>().Charge.Value < charge - 1e-4f;

        bool Strike(float amount, float height = 1.5f, DamageKind kind = DamageKind.Slash) => reaper.ReceiveHit(new DamageInfo
        {
            amount = amount, point = reaper.transform.position + new Vector3(0.5f * reaper.Facing, height, 0f), kind = kind, source = player,
        });

        [UnityTest]
        public IEnumerator TheReap_StrikesLow_AndDragsTheHeroIn()
        {
            yield return Arena(-2.8f);
            float life = health.Model.Current, charge = player.GetComponent<VeilController>().Charge.Value;
            yield return Until(() => reaper.Current == Reaper.State.Reap, 3f);
            Assert.AreEqual(Reaper.State.Reap, reaper.Current, "within the scythe's reach he reaps");
            float x = player.transform.position.x;
            yield return Until(() => reaper.Current != Reaper.State.Reap, 2f);
            yield return Wait(0.15f);
            Assert.IsTrue(Struck(life, charge), "the blade found him");
            Assert.Greater(player.transform.position.x, x + 0.1f, "and dragged him in towards the Reaper");
        }

        [UnityTest]
        public IEnumerator Blows_PassThroughHim_WhileHeFloats_AndLand_WhileHeStrikes()
        {
            yield return Arena(-13f);
            yield return Wait(0.3f);
            Assert.AreEqual(Reaper.State.Float, reaper.Current);
            float life = reaper.Health.Current;
            Assert.IsFalse(Strike(1f), "a shade: the blow passes through");
            Assert.AreEqual(life, reaper.Health.Current, 1e-4f);
            Enter(Reaper.State.Recover);
            Assert.IsTrue(reaper.Solid, "after his own attack he is solid");
            Assert.IsTrue(Strike(1f), "and the blow lands");
            Assert.AreEqual(life - 1f, reaper.Health.Current, 1e-3f);
            yield return Wait(0.35f);
            life = reaper.Health.Current;
            Enter(Reaper.State.Recover);
            Strike(1f, ReaperLogic.HeadHeight + 0.2f);
            Assert.AreEqual(Reaper.HeadShare, life - reaper.Health.Current, 1e-3f, "the skull takes more");
        }

        [UnityTest]
        public IEnumerator TheHook_DragsTheHeroIn()
        {
            yield return Arena(-7f);
            Set("hookTimer", 0f);
            yield return Until(() => ReaperHook.All.Count > 0, 3f);
            Assert.AreEqual(1, ReaperHook.All.Count, "from afar he reaches out with the hook");
            var h = ReaperHook.All[0];
            float x = player.transform.position.x;
            yield return Until(() => h == null || h.Caught, 2f);
            Assert.IsTrue(h == null || h.Caught, "it caught him");
            yield return Wait(0.4f);
            Assert.Greater(player.transform.position.x, x + 1.2f, "and dragged him in");
        }

        [UnityTest]
        public IEnumerator ABlowOnTheHook_KnocksItOff_AndLeavesHimOpen()
        {
            yield return Arena(-9f);
            Set("hookTimer", 0f);
            yield return Until(() => ReaperHook.All.Count > 0, 3f);
            var h = ReaperHook.All[0];
            Assert.IsTrue(h.ReceiveHit(new DamageInfo { amount = 1f, kind = DamageKind.Slash, point = h.transform.position }));
            Assert.IsTrue(h.KnockedOff);
            Assert.AreEqual(Reaper.State.Stunned, reaper.Current, "knocked off, he reels");
            Assert.IsTrue(reaper.Solid, "open to a blow");
        }

        [UnityTest]
        public IEnumerator TheHourglass_SlowsTheHero_AndAnArrowStopsIt()
        {
            yield return Arena(-6f);
            Set("glassTimer", 0f);
            yield return Until(() => ReaperTime.Slowed, 3f);
            Assert.IsTrue(ReaperTime.Slowed, "the hourglass turned: time slow for him");
            yield return Wait(0.1f);
            Assert.AreEqual(Reaper.SlowPace, player.GetComponent<PlayerController>().Motor.Pace, 1e-3f, "he moves at half his speed");
            yield return Wait(Reaper.SlowTime + 0.2f);
            Assert.IsFalse(ReaperTime.Slowed, "and then time runs again");
            // again, and an arrow into it as he turns it
            ReaperTime.Clear();
            yield return Until(() => reaper.Current == Reaper.State.Float, 3f);
            Enter(Reaper.State.GlassWindup);     // (by now he may have floated within the scythe's reach: turned on cue)
            yield return null;
            Assert.AreEqual(Reaper.State.GlassWindup, reaper.Current);
            Assert.IsTrue(Strike(0.5f, 1.4f, DamageKind.Arrow), "the arrow strikes the hourglass");
            Assert.AreEqual(Reaper.State.Stunned, reaper.Current, "he reels");
            yield return Wait(Reaper.GlassWindupTime + 0.2f);
            Assert.IsFalse(ReaperTime.Slowed, "the hourglass was never turned");
        }

        [UnityTest]
        public IEnumerator ThroughTheDark_HeComesOut_OnTheHerosOtherSide()
        {
            yield return Arena(-9f);
            health.Model.GrantInvulnerability(30f);
            Set("fadeTimer", 0f);
            yield return Until(() => reaper.Current == Reaper.State.Fade, 3f);
            Assert.AreEqual(Reaper.State.Fade, reaper.Current, "a hero far off: he fades");
            yield return Until(() => reaper.Current == Reaper.State.ReapWindup, 2f);
            Assert.Less(reaper.transform.position.x, player.transform.position.x, "out on the hero's other side");
            Assert.Less(Mathf.Abs(reaper.transform.position.x - player.transform.position.x), Reaper.EmergeOff + 0.6f, "close to him");
            Assert.AreEqual(1, reaper.Facing, "facing him");
        }

        [UnityTest]
        public IEnumerator TheSouls_Rise_AndEachOneSlain_GivesTheHeroLifeBack()
        {
            yield return Arena(-8f);
            health.Model.TryDamage(new DamageInfo { amount = 2f });     // (wounded first: no life to give back to a whole one)
            health.Model.GrantInvulnerability(30f);
            float life = health.Model.Current;
            Set("soulsTimer", 0f);
            yield return Until(() => reaper.Souls.Count > 0, 3f);
            Assert.AreEqual(Reaper.SoulCount, reaper.Souls.Count, "two souls risen by the hero");
            var soul = reaper.Souls[0];
            soul.ReceiveHit(new DamageInfo { amount = 999f, kind = DamageKind.Slash, point = soul.transform.position });
            yield return Wait(0.2f);
            Assert.AreEqual(life + Reaper.SoulHeal, health.Model.Current, 1e-3f, "a breath of life back");
        }

        [UnityTest]
        public IEnumerator Cracked_HeThrowsTheScythe_AndItComesBack()
        {
            yield return Arena(-7f);
            health.Model.GrantInvulnerability(30f);
            LifeTo(0.45f);
            yield return Until(() => reaper.Phase == 2 && reaper.Current == Reaper.State.Float, 3f);
            Assert.AreEqual(2, reaper.Phase, "the hourglass cracked");
            Set("throwTimer", 0f);
            yield return Until(() => ThrownScythe.All.Count > 0, 3f);
            Assert.AreEqual(1, ThrownScythe.All.Count, "the scythe thrown");
            var s = ThrownScythe.All[0];
            yield return Until(() => s == null, 4f);
            Assert.IsTrue(s == null, "and back in his hand");
            yield return Wait(0.1f);
            Assert.AreNotEqual(Reaper.State.Throw, reaper.Current);
        }

        [UnityTest]
        public IEnumerator UnderAFifth_TheGreatHourglassRunsOut_IntoTheLastReap()
        {
            yield return Arena(-9f);
            LifeTo(0.15f);
            yield return Until(() => reaper.Phase == 3, 2f);
            Assert.AreEqual(3, reaper.Phase);
            yield return Until(() => reaper.Current == Reaper.State.Float, 3f);
            StringAssert.Contains("0:", reaper.BossName, "the bar counts it down");
            float life = health.Model.Current, charge = player.GetComponent<VeilController>().Charge.Value;
            Set("countdown", 0.3f);
            yield return Until(() => reaper.Current == Reaper.State.Final, 3f);
            yield return Wait(0.1f);
            Assert.IsTrue(Struck(life, charge), "the last reap took its due, far as he stood");
            Assert.LessOrEqual(health.Model.Current, life - 1f + 1e-3f, "a heavy one");
        }

        /// <summary>(v0.217.0, the user: "zkusit Meshy na jednom útoku" - "Ano, nech vygenerovat") His reap is the captured
        /// move (Meshy text-to-motion, baked for his bones): in the wind-up his fists go up over his head, in the reap they
        /// come down low before him, after it the move lets him go - and never a leap of his hands.</summary>
        [UnityTest]
        public IEnumerator HisReap_IsTheCapturedMove_UpOverHisHead_DownLowBeforeHim_AndLetGo()
        {
            yield return Arena(-2.5f);
            Assert.IsNotNull(reaper.ReapMotion, "the captured reap is baked into his prefab");
            Transform hand = null;
            foreach (var t in reaperGo.GetComponentsInChildren<Transform>(true)) if (t.name == "Hand.R") hand = t;
            Time.captureFramerate = 60;
            float weight = 0f, high = -9f, low = 9f, leap = 0f, lead = 0f; int fast = 0; bool reaped = false, letGo = false;
            Vector3 last = hand.position; int n = 0;
            float end = Time.time + 5f;
            while (Time.time < end && !letGo)
            {
                yield return null; n++;
                if (health.Model != null && health.Model.Current < health.Model.Max) health.Model.Restore();
                var st = reaper.Current;
                float y = hand.position.y - reaper.transform.position.y;
                if (st == Reaper.State.ReapWindup) { weight = Mathf.Max(weight, reaper.ReapMotionWeight); high = Mathf.Max(high, y); }
                if (st == Reaper.State.Reap)
                {
                    reaped = true; low = Mathf.Min(low, y);
                    Vector3 v = reaper.ScytheHeadVelocity;
                    // (v0.217.1: as seen - in the screen's plane; the scythe is kept near it, its head's way into the
                    // depth is not)
                    Vector3 e = reaper.ScytheEdgeNow; e.z = 0f; v.z = 0f;
                    if (v.magnitude > 3f && e.sqrMagnitude > 0.01f) { lead += Vector3.Angle(e, v); fast++; }
                }
                else if (n > 1) leap = Mathf.Max(leap, Vector3.Distance(hand.position, last));                if (reaped && st != Reaper.State.Reap && reaper.ReapMotionWeight <= 0f) letGo = true;
                last = hand.position;
            }
            Time.captureFramerate = 0;
            Debug.Log($"[reap motion] weight {weight:F2}, hand high {high:F2} low {low:F2} m, worst step {leap:F2} m, blade lead mean {lead / Mathf.Max(1, fast):F0} over {fast}");
            Assert.Greater(weight, 0.99f, "the captured move carries his wind-up");
            Assert.Greater(high, 3.0f, "in the wind-up his fist goes up over his head (m over his feet)");
            Assert.IsTrue(reaped, "he reaped");
            Assert.Less(low, 2.3f, "in the reap his fist comes down low before him");
            Assert.IsTrue(letGo, "after the reap the move lets him go");
            Assert.Less(leap, 0.3f, "his hand never leaps outside the reap (m a frame)");
            Assert.Greater(fast, 5, "the scythe's head moves fast in the reap");
            Assert.Less(lead / fast, 45f, "in the reap the blade leads the way the scythe's head travels (mean degrees off it)");
        }
    }
}
