using System;
using System.Collections;
using System.Linq;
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
    /// The Ent, the fifth boss (v0.141), on the real hero and its own prefab: it calls up the hanged on ropes beside the
    /// hero (v0.168), three at most; its roots burst under the hero; its bough sweeps him; its
    /// noose yanks him up; its bark turns blows from the front but a bleeding wound takes more; under half it shakes the
    /// hanged off, under a fifth it tears itself out and walks.
    /// </summary>
    [Category("Hero")]
    public class EntPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, entGo;
        ScriptedInput input;
        PlayerHealth health;
        Ent ent;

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
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            yield return null;
            DormancyWatch.Enabled = false;
            root = new GameObject("EntArena");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 4f));
            Box("wall", new Vector3(18f, 6f, 0f), new Vector3(1f, 12f, 4f));
            Box("wall", new Vector3(-18f, 6f, 0f), new Vector3(1f, 12f, 4f));
            var holder = new GameObject("Holder"); holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            player.GetComponent<PlayerController>().InputSource = input;
            player.transform.position = new Vector3(heroX, 0.05f, 0f);
            entGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Ent.prefab"), holder.transform);
            entGo.transform.position = Vector3.zero;
            player.transform.SetParent(null, true);
            entGo.transform.SetParent(null, true);
            Object.Destroy(holder);
            player.SetActive(true);
            entGo.SetActive(true);
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            health = player.GetComponent<PlayerHealth>();
            ent = entGo.GetComponent<Ent>();
            yield return null;
            Hold();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            DormancyWatch.Enabled = true;
            if (player != null) Object.Destroy(player);
            if (entGo != null) Object.Destroy(entGo);
            if (root != null) Object.Destroy(root);
            foreach (var h in Object.FindObjectsByType<HangedMan>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var r in Object.FindObjectsByType<RootSpike>(FindObjectsSortMode.None)) Object.Destroy(r.gameObject);
            foreach (var r in Object.FindObjectsByType<RootSurge>(FindObjectsSortMode.None)) Object.Destroy(r.gameObject);
            foreach (var r in Object.FindObjectsByType<FallingBough>(FindObjectsSortMode.None)) Object.Destroy(r.gameObject);
            foreach (var b in Object.FindObjectsByType<ThrownBody>(FindObjectsSortMode.None)) Object.Destroy(b.gameObject);
            foreach (var n in Object.FindObjectsByType<DroppedNoose>(FindObjectsSortMode.None)) Object.Destroy(n.gameObject);
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        void Set(string field, object value) =>
            typeof(Ent).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(ent, value);

        void Hold() { foreach (var t in new[] { "rootsTimer", "sweepTimer", "summonTimer", "nooseTimer" }) Set(t, 99f); }

        void LifeTo(float share) => ent.Health.TryDamage(new DamageInfo { amount = ent.Health.Current - Ent.MaxHealth * share });

        bool Struck(float life, float charge) => health.Model.Current < life - 1e-4f || player.GetComponent<VeilController>().Charge.Value < charge - 1e-4f;

        void Strike(float amount, bool front = true) => ent.ReceiveHit(new DamageInfo
        {
            amount = amount, point = ent.transform.position + new Vector3((front ? 0.7f : -0.7f) * ent.Facing, 1.5f, 0f), kind = DamageKind.Slash,
        });

        IEnumerator SummonOne()
        {
            int before = ent.Hanged.Count;
            Set("summonTimer", 0f);
            yield return Until(() => ent.Hanged.Count > before, 3f);
            Set("summonTimer", 99f);
        }

        [UnityTest]
        public IEnumerator ItCallsUpTheHanged_OnRopesBesideTheHero_ThreeAtMost()
        {
            // (v0.168, the user: "na entovi nebudou viset ti oběšenci ... on je prostě bude vyvolávat")
            yield return Arena(-9f);
            health.Model.GrantInvulnerability(30f);
            yield return Wait(0.3f);
            Assert.AreEqual(0, ent.Hanged.Count, "none hangs from its boughs");
            yield return SummonOne();
            Assert.AreEqual(1, ent.StillHanging, "a hanged man called up");
            var h = ent.Hanged[0];
            Assert.Less(Mathf.Abs(h.Anchor.position.x - player.transform.position.x), 3f, "let down beside the hero");
            Assert.Greater(h.Anchor.position.y, player.transform.position.y + 5f, "out of the dark above");
            for (int i = 0; i < 4; i++)
            {
                Set("summonTimer", 0f);
                yield return Wait(1.4f);
            }
            Assert.AreEqual(Ent.MaxSummoned, ent.StillHanging, "three at most");
            float life = ent.Health.Current - 5f;
            ent.Health.TryDamage(new DamageInfo { amount = 5f });
            yield return Wait(1f);
            Assert.AreEqual(life, ent.Health.Current, 1e-3f, "they heal it no more");
        }

        [UnityTest]
        public IEnumerator ItsRoots_RunToTheHero_AndBurstUnderHim()
        {
            // (v0.245.0: a running wave of roots, no longer one spike under him)
            yield return Arena(-8f);
            health.Model.GrantInvulnerability(0.01f);
            float life = health.Model.Current, charge = player.GetComponent<VeilController>().Charge.Value;
            Set("rootsTimer", 0f);
            yield return Until(() => RootSurge.All.Count > 0, 3f);
            Assert.Greater(RootSurge.All.Count, 0, "the floor cracks across the hall");
            var r = RootSurge.All.OrderBy(k => Mathf.Abs(k.X - player.transform.position.x)).First();
            Assert.Less(Mathf.Abs(r.X - player.transform.position.x), RootSurge.LowHalf + 0.2f, "under the hero too");
            yield return Until(() => r == null || r.Struck, 3f);
            Assert.IsTrue(r != null && r.Struck, "the roots burst out under him");
            Assert.IsTrue(Struck(life, charge));
        }

        [UnityTest]
        public IEnumerator ItsBough_SweepsTheHero()
        {
            yield return Arena(-3f);
            float life = health.Model.Current, charge = player.GetComponent<VeilController>().Charge.Value;
            Set("sweepTimer", 0f);
            yield return Until(() => ent.Current == Ent.State.Sweep, 3f);
            Assert.AreEqual(Ent.State.Sweep, ent.Current, "within the bough's reach it sweeps");
            yield return Until(() => ent.Current != Ent.State.Sweep, 2f);
            Assert.IsTrue(Struck(life, charge), "the bough struck him");
        }

        [UnityTest]
        public IEnumerator ItsNoose_YanksTheHeroUp()
        {
            yield return Arena(-6f);
            Set("nooseTimer", 0f);
            yield return Until(() => DroppedNoose.All.Count > 0, 3f);
            Assert.AreEqual(1, DroppedNoose.All.Count, "a noose let down over him");
            var n = DroppedNoose.All[0];
            float startY = player.transform.position.y, top = startY;
            float end = Time.time + 1.5f;
            while (Time.time < end) { top = Mathf.Max(top, player.transform.position.y); yield return null; }
            Assert.IsTrue(n == null || n.Caught, "still under it, he is caught");
            Assert.Greater(top, startY + 1f, "and yanked up");
        }

        [UnityTest]
        public IEnumerator ItsBark_TurnsBlowsFromTheFront_ButABleedingWoundTakesMore()
        {
            yield return Arena(-9f);
            yield return Wait(1.6f);
            float life = ent.Health.Current;
            Strike(1f);
            Assert.AreEqual(Ent.BarkShare, life - ent.Health.Current, 1e-3f, "the bark");
            Assert.IsTrue(ent.Bleeding, "cut, it bleeds");
            yield return Wait(0.35f);
            life = ent.Health.Current;
            Strike(1f);
            Assert.AreEqual(Ent.BleedShare, life - ent.Health.Current, 1e-3f, "the open wound takes more");
        }

        [UnityTest]
        public IEnumerator ItsHanged_NeverFallAsleep_OffTheirRopes()
        {
            // (v0.145: the dormancy watch put two to sleep before their dormancy was gone - they stood where they were made)
            yield return Arena(-9f);
            health.Model.GrantInvulnerability(30f);
            yield return SummonOne();
            yield return SummonOne();
            yield return null;   // (a component destroyed goes at the end of the frame it was destroyed in)
            DormancyWatch.Enabled = true;
            foreach (var h in ent.Hanged) Assert.IsNull(h.GetComponent<Dormancy>(), "out of the watch");
            yield return Wait(1f);
            foreach (var h in ent.Hanged)
            {
                Assert.IsTrue(h.enabled, h.name + " awake");
                Assert.Less(Mathf.Abs(h.transform.position.x - h.Anchor.position.x), 3f, h.name + " under his rope");
            }
        }

        [UnityTest]
        public IEnumerator ItWalksAfterTheHero_FromTheStart()
        {
            // (v0.145, the user: "čekal bych, že i ent bude schopný chůze")
            yield return Arena(-12f);
            health.Model.GrantInvulnerability(30f);
            float x = ent.transform.position.x;
            yield return Wait(3f);
            Assert.AreEqual(1, ent.Phase, "whole, still rooted");
            Assert.Less(ent.transform.position.x, x - 1.5f, "it lumbers towards him");
        }

        [UnityTest]
        public IEnumerator ItTurnsRound_WhenTheHeroGoesBehindIt()
        {
            yield return Arena(8f);
            health.Model.GrantInvulnerability(30f);
            yield return Until(() => ent.Facing == 1, 4f);
            Assert.AreEqual(1, ent.Facing, "it turns to him");
            yield return Wait(1.2f);
            var visual = entGo.transform.Find("Visual");
            Assert.Greater(visual.TransformDirection(Vector3.right).x, 0.9f, "and its body turns with it (it stood facing away)");
        }

        [UnityTest]
        public IEnumerator StruckFromAfar_ItSeesTheHero_AndItsRootsReachHim()
        {
            // (v0.145, the user: "když jsem daleko, můžu útočit z dálky a on mě nezraní")
            yield return Arena(-16f);
            entGo.transform.position = new Vector3(10f, 0f, 0f);
            health.Model.GrantInvulnerability(30f);
            yield return Wait(0.3f);
            Assert.IsFalse(ent.EngagedWithHero, "26 m off: beyond its sight");
            ent.ReceiveHit(new DamageInfo { amount = 0.5f, point = ent.transform.position + new Vector3(-0.7f, 2f, 0f), kind = DamageKind.Pierce, source = player });
            Assert.IsTrue(ent.Alerted && ent.EngagedWithHero, "the arrow told it where he is");
            Set("rootsTimer", 0f);
            yield return Until(() => RootSurge.All.Count > 0, 3f);
            Assert.Greater(RootSurge.All.Count, 0, "its roots come for him");
            Assert.Less(RootSurge.All.Min(k => Mathf.Abs(k.X - player.transform.position.x)), 1f, "under him, however far");
        }

        [UnityTest]
        public IEnumerator UnderHalf_ItCutsDownItsHanged_UnderAFifth_ItTearsItselfOutAndWalks()
        {
            yield return Arena(-10f);
            health.Model.GrantInvulnerability(30f);
            yield return Wait(0.3f);
            yield return SummonOne();
            Assert.AreEqual(1, ent.StillHanging);
            LifeTo(0.45f);
            yield return Until(() => ent.StillHanging == 0, 3f);
            Assert.AreEqual(2, ent.Phase);
            Assert.AreEqual(0, ent.StillHanging, "the hanged it called cut down");
            yield return Until(() => ent.Current == Ent.State.Walk, 3f);
            LifeTo(0.15f);
            yield return Until(() => ent.Uprooted && ent.Current == Ent.State.Walk, 4f);
            Assert.IsTrue(ent.Uprooted, "torn out of the earth");
            float x = ent.transform.position.x;
            yield return Wait(2f);
            Assert.Less(ent.transform.position.x, x - 0.5f, "it walks after the hero");
        }
    }
}
