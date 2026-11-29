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
    /// The Jester, the third boss (v0.122), on the real hero and his own prefab: his knives strike, and a held shield
    /// throws them back at him; pressed close he flips over the hero and stabs him from behind; his laugh runs along
    /// the floor and strikes a hero standing on it, not one up on a crate; two shadows step out of him and a blow
    /// scatters one; the first blow he cartwheels away from, the next lands.
    /// </summary>
    [Category("Hero")]
    public class JesterPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, jesterGo;
        ScriptedInput input;
        PlayerController controller;
        PlayerHealth health;
        VeilController veil;
        Jester jester;

        void Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
        }

        IEnumerator Arena(float heroX, float heroY = 0.05f, Action build = null)
        {
            Time.timeScale = 1f;
            // (a scene an earlier test loaded may still stand with its own hero and creatures: cleared first)
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            yield return null;
            DormancyWatch.Enabled = false;
            root = new GameObject("JesterArena");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 4f));
            Box("wall", new Vector3(18f, 6f, 0f), new Vector3(1f, 12f, 4f));
            Box("wall", new Vector3(-18f, 6f, 0f), new Vector3(1f, 12f, 4f));
            build?.Invoke();
            var holder = new GameObject("Holder"); holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            controller = player.GetComponent<PlayerController>();
            controller.InputSource = input;
            player.transform.position = new Vector3(heroX, heroY, 0f);
            jesterGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Jester.prefab"), holder.transform);
            jesterGo.transform.position = Vector3.zero;
            player.transform.SetParent(null, true);
            jesterGo.transform.SetParent(null, true);
            Object.Destroy(holder);
            player.SetActive(true);
            jesterGo.SetActive(true);
            veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            health = player.GetComponent<PlayerHealth>();
            jester = jesterGo.GetComponent<Jester>();
            Hold("knivesTimer", "flipTimer", "stabTimer", "laughTimer", "splitTimer");
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            DormancyWatch.Enabled = true;
            if (player != null) Object.Destroy(player);
            if (root != null) Object.Destroy(root);
            foreach (var j in Object.FindObjectsByType<Jester>(FindObjectsSortMode.None)) Object.Destroy(j.gameObject);
            foreach (var k in Object.FindObjectsByType<JesterKnife>(FindObjectsSortMode.None)) Object.Destroy(k.gameObject);
            foreach (var r in Object.FindObjectsByType<LaughRing>(FindObjectsSortMode.None)) Object.Destroy(r.gameObject);
        }

        bool Struck(float life, float charge) => health.Model.Current < life || veil.Charge.Value < charge;

        [UnityTest]
        public IEnumerator HisKnives_FlyInAFan_AndStrike()
        {
            yield return Arena(6f);
            float life = health.Model.Current, charge = veil.Charge.Value;
            Set("knivesTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.KnivesWindup, 2f);
            Assert.AreEqual(Jester.State.KnivesWindup, jester.Current, "he crouches to spring");
            yield return Until(() => Object.FindObjectsByType<JesterKnife>(FindObjectsSortMode.None).Length > 0, 2f);
            Assert.AreEqual(3, Object.FindObjectsByType<JesterKnife>(FindObjectsSortMode.None).Length, "three knives in a fan");
            yield return Until(() => Struck(life, charge), 1.5f);
            Assert.IsTrue(Struck(life, charge), "one struck: a wound, or the scarf took it");
        }

        [UnityTest]
        public IEnumerator AHeldShield_ThrowsHisKnivesBack_AtHim()
        {
            yield return Arena(-6f);
            input.cast = VeilForm.Shield; input.held = VeilForm.Shield;
            yield return Until(() => veil.Form == VeilForm.Shield && veil.Hardness >= 0.75f, 1.1f);
            float life = health.Model.Current;
            Set("knivesTimer", 0f);
            yield return Until(() => jester.Health.Current < Jester.MaxHealth, 3f);
            Assert.Less(jester.Health.Current, Jester.MaxHealth, "his own knife came back at him");
            Assert.AreEqual(life, health.Model.Current, 1e-4f, "and none got through the shield");
        }

        [UnityTest]
        public IEnumerator PressedClose_HeFlipsOverTheHero_AndStabsHimFromBehind()
        {
            yield return Arena(1.3f);
            float life = health.Model.Current, charge = veil.Charge.Value;
            Set("flipTimer", 0f); Set("stabTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.Flip, 2f);
            Assert.AreEqual(Jester.State.Flip, jester.Current, "over him he goes");
            yield return Until(() => jester.Current == Jester.State.StabWindup, 2f);
            Assert.Greater(jester.transform.position.x, player.transform.position.x + 1f, "landed behind him");
            Assert.AreEqual(-1, jester.Facing, "turned on him");
            yield return Until(() => Struck(life, charge), 1f);
            Assert.IsTrue(Struck(life, charge), "the stab in his back");
        }

        [UnityTest]
        public IEnumerator HisLaugh_RunsAlongTheFloor_AndStrikesAHeroStandingOnIt()
        {
            yield return Arena(5f);
            float life = health.Model.Current, charge = veil.Charge.Value;
            Set("laughTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.LaughWindup, 2f);
            Assert.AreEqual(Jester.State.LaughWindup, jester.Current, "the marotte raised");
            yield return Until(() => Struck(life, charge), 2.5f);
            Assert.IsTrue(Struck(life, charge), "the din struck him");
        }

        [UnityTest]
        public IEnumerator HisLaugh_PassesUnderAHeroUpOnACrate()
        {
            yield return Arena(5f, 0.95f, () => Box("crate", new Vector3(5f, 0.45f, 0f), new Vector3(2f, 0.9f, 4f)));
            yield return Wait(0.3f);
            float life = health.Model.Current, charge = veil.Charge.Value;
            Set("laughTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.Laugh, 2f);
            Assert.AreEqual(Jester.State.Laugh, jester.Current);
            yield return Wait(1.3f);
            Assert.IsFalse(Struck(life, charge), "it ran by under him");
        }

        [UnityTest]
        public IEnumerator UnderALowCeiling_HisFlip_DoesNotGoThroughTheStone()
        {
            const float ceilingBottom = 3.3f;
            yield return Arena(1.3f, 0.05f, () => Box("ceiling", new Vector3(0f, ceilingBottom + 0.25f, 0f), new Vector3(20f, 0.5f, 4f)));
            float top = 0f;
            Set("flipTimer", 0f); Set("stabTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.Flip, 2f);
            Assert.AreEqual(Jester.State.Flip, jester.Current);
            while (jester.Current == Jester.State.Flip) { top = Mathf.Max(top, jester.transform.position.y + 2.4f); yield return null; }
            Assert.LessOrEqual(top, ceilingBottom + 0.05f, "his head stayed under the ceiling");
            Assert.Greater(jester.transform.position.x, player.transform.position.x, "and he still got over to the far side");
        }

        [UnityTest]
        public IEnumerator TwoShadowsStepOutOfHim_AndABlowScattersOne()
        {
            yield return Arena(7f);
            Set("splitTimer", 0f);
            yield return Until(() => Shadows() == Jester.Decoys, 2f);
            Assert.AreEqual(Jester.Decoys, Shadows(), "two shadows");
            Jester shadow = null;
            foreach (var j in Jester.All) if (j.IsDecoy) { shadow = j; break; }
            Assert.IsNull(shadow.BossName, "no name of their own on the boss bar");
            Assert.AreEqual(0, shadow.CrimsonWorth);
            shadow.ReceiveHit(new DamageInfo { amount = 1f, point = shadow.transform.position + Vector3.up, source = player });
            yield return null;
            yield return null;
            Assert.AreEqual(Jester.Decoys - 1, Shadows(), "one blow and it is smoke");
            Assert.AreEqual(Jester.MaxHealth, jester.Health.Current, 1e-4f, "he is untouched");
        }

        [UnityTest]
        public IEnumerator TheFirstBlow_HeCartwheelsAwayFrom_TheNextLands()
        {
            yield return Arena(6f);
            yield return Wait(0.3f);
            Hit();
            Assert.AreEqual(Jester.State.Dodge, jester.Current, "away he cartwheels");
            Assert.AreEqual(Jester.MaxHealth, jester.Health.Current, 1e-4f, "missed");
            yield return Until(() => jester.Current != Jester.State.Dodge, 1f);
            Hit();
            Assert.Less(jester.Health.Current, Jester.MaxHealth, "the next one lands");
        }

        void Hit() => jester.ReceiveHit(new DamageInfo { amount = 1f, point = jester.transform.position + Vector3.up * 1.2f, source = player, kind = DamageKind.Slash });

        static int Shadows()
        {
            int n = 0;
            foreach (var j in Jester.All) if (j != null && j.IsDecoy && !j.IsDead) n++;
            return n;
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        void Hold(params string[] timers) { foreach (var t in timers) Set(t, 99f); }

        void Set(string field, object value) =>
            typeof(Jester).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(jester, value);
    }
}
