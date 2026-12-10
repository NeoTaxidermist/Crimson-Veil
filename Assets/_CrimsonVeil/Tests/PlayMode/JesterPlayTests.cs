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
            // (the frame the hero and the boss appear in is long - loading the hero's skin, his first pose: 0.3 s on the DELL -
            // and with the usual cap on a frame the boss walked 0.5-0.7 m in it before the test began: capped short for it)
            Time.maximumDeltaTime = 1f / 30f;
            player.SetActive(true);
            jesterGo.SetActive(true);
            veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            health = player.GetComponent<PlayerHealth>();
            jester = jesterGo.GetComponent<Jester>();
            Hold("knivesTimer", "flipTimer", "stabTimer", "laughTimer", "splitTimer", "boxTimer", "mockTimer");
            Hold("waveTimer");   // (v0.242.0: and his waves - their own tests let them loose)
            yield return null;
            Time.maximumDeltaTime = 1f / 3f;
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
            foreach (var b in Object.FindObjectsByType<JackInBox>(FindObjectsSortMode.None)) Object.Destroy(b.gameObject);
            foreach (var d in Object.FindObjectsByType<JesterDark>(FindObjectsSortMode.None)) Object.Destroy(d.gameObject);
            foreach (var g in Object.FindObjectsByType<TrapdoorJack>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<Sandbag>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<Marionette>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        /// <summary>
        /// (v0.242.0, the user: "teď víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane") A hero
        /// standing 12 m off - beyond his knives - and doing nothing but shoot is struck again and again: the Jester's waves
        /// find him where he stands (jacks out of the trapdoors, sandbags, puppets at head height).
        /// </summary>
        [UnityTest]
        public IEnumerator AHeroStandingOffAndShooting_IsStruckAgainAndAgain()
        {
            yield return Arena(12f);
            // (as he is met in the game: all of it ready)
            foreach (var t in new[] { "knivesTimer", "flipTimer", "stabTimer", "laughTimer", "splitTimer", "mockTimer" }) Set(t, 0f);
            Set("boxTimer", 2f);
            Set("waveTimer", Jester.WaveFirst);
            int hits = 0; float taken = 0f; string kinds = "";
            health.Model.Damaged += d => { hits++; taken += d.amount; kinds += d.kind + " "; };
            health.Absorbed += () => { hits++; kinds += "(scarf) "; };
            // turned to face him, then still
            input.moveX = -1f;
            yield return null; yield return null;
            input.moveX = 0f;
            Time.timeScale = 2f;
            float start = Time.time, nextShot = 0f, fell = -1f;
            float hisLife = jester.Health.Current;
            int waves = 0; bool conducting = false;
            while (health.IsAlive && jester != null && !jester.IsDead && Time.time - start < 60f)
            {
                if (Time.time - start >= nextShot) { input.cast = VeilForm.Bow; nextShot += 0.9f; }
                if (jester.Current == Jester.State.Conduct && !conducting) waves++;
                conducting = jester.Current == Jester.State.Conduct;
                yield return null;
            }
            if (jester != null && jester.IsDead) fell = Time.time - start;
            Time.timeScale = 1f;
            float lasted = Time.time - start;
            Debug.Log($"[standoff] hero {(health.IsAlive ? "stood" : "fell")} after {lasted:0.0} s, {hits} hits ({taken:0.00} of life: {kinds}), {waves} waves, "
                      + $"the Jester lost {hisLife - (jester != null ? jester.Health.Current : 0f):0.0} of {Jester.MaxHealth:0}"
                      + (fell >= 0f ? $", shot dead after {fell:0.0} s" : ""));
            Assert.That(waves, Is.GreaterThan(0), "he conducted his stage");
            Assert.That(hits, Is.GreaterThanOrEqualTo(StandoffHits),
                        $"standing off and shooting he was struck {hits} times ({taken:0.00} of life) in {lasted:0.0} s");
        }

        /// <summary>How many times at the least a hero standing off and shooting is struck before he fells the Jester.</summary>
        const int StandoffHits = 6;

        /// <summary>Takes his life down to <paramref name="share"/> without a blow.</summary>
        void LifeTo(float share) => jester.Health.TryDamage(new DamageInfo { amount = jester.Health.Current - Jester.MaxHealth * share });

        // ---------------------------------------------------------------- v0.134

        [UnityTest]
        public IEnumerator HisJackInTheBox_LandsAtTheHerosFeet_AndSpringsHimIntoTheAir()
        {
            yield return Arena(5f);
            float life = health.Model.Current, charge = veil.Charge.Value, startY = player.transform.position.y, top = startY;
            Set("boxTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.BoxWindup, 2f);
            Assert.AreEqual(Jester.State.BoxWindup, jester.Current, "he draws the box back");
            yield return Until(() => JackInBox.All.Count > 0 && JackInBox.All[0].Landed, 2f);
            Assert.AreEqual(1, JackInBox.All.Count, "a box tossed");
            var box = JackInBox.All[0];
            Assert.Less(Mathf.Abs(box.transform.position.x - player.transform.position.x), JackInBox.TriggerReach, "at his feet");
            float end = Time.time + 2f;
            while (Time.time < end && !box.Popped) yield return null;
            Assert.IsTrue(box.Popped, "wound up, it springs");
            end = Time.time + 0.6f;
            while (Time.time < end) { top = Mathf.Max(top, player.transform.position.y); yield return null; }
            Assert.IsTrue(Struck(life, charge), "the head on its spring struck him");
            Assert.Greater(top, startY + 0.4f, "and threw him up into the air");
        }

        [UnityTest]
        public IEnumerator OneBlow_BreaksTheBox_BeforeItSprings()
        {
            yield return Arena(5f);
            Set("boxTimer", 0f);
            yield return Until(() => JackInBox.All.Count > 0 && JackInBox.All[0].Landed, 3f);
            var box = JackInBox.All[0];
            Assert.IsFalse(box.Popped);
            Assert.IsTrue(box.ReceiveHit(new DamageInfo { amount = 1f, point = box.transform.position, kind = DamageKind.Slash, source = player }), "it takes the blow");
            yield return null; yield return null;
            Assert.AreEqual(0, JackInBox.All.Count, "broken: gone");
        }

        [UnityTest]
        public IEnumerator AMissedBlow_HeLaughsAt_AndComesOnQuicker()
        {
            yield return Arena(1.6f);
            Set("mockTimer", 0f);
            input.moveX = 1f;   // (turned away from him: the blow cuts the air)
            yield return Wait(0.06f);
            input.moveX = 0f;
            yield return Wait(0.1f);
            input.cast = VeilForm.Sword;   // (the scarf becomes the sword...)
            yield return Wait(0.5f);
            input.cast = VeilForm.Sword;   // (...and swings it)
            yield return Until(() => jester.Current == Jester.State.Mock, 2f);
            Assert.AreEqual(Jester.State.Mock, jester.Current, "he laughs at the missed blow");
            Assert.AreEqual(Jester.MaxHealth, jester.Health.Current, 1e-4f, "it was missed");
            yield return Until(() => jester.Current != Jester.State.Mock, 1.5f);
            Assert.IsTrue(jester.Taunted, "and comes on quicker for a while");
        }

        [UnityTest]
        public IEnumerator UnderHalf_HisShadowsAttackTogetherWithHim()
        {
            yield return Arena(7f);
            LifeTo(0.45f);
            yield return Until(() => Shadows() == Jester.Decoys, 3f);
            Assert.AreEqual(2, jester.Phase, "under half his life");
            Assert.AreEqual(Jester.Decoys, Shadows(), "his shadows step out at once");
            foreach (var j in Jester.All)
                if (j.IsDecoy) foreach (var t in new[] { "knivesTimer", "flipTimer", "stabTimer", "laughTimer" })
                        typeof(Jester).GetField(t, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(j, 99f);
            yield return Until(() => jester.Current == Jester.State.Walk, 2f);
            yield return Wait(0.5f);
            Set("knivesTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.KnivesWindup, 2f);
            Assert.AreEqual(Jester.State.KnivesWindup, jester.Current);
            foreach (var j in Jester.All)
                if (j.IsDecoy) Assert.AreEqual(Jester.State.KnivesWindup, j.Current, "a shadow throws with him");
        }

        [UnityTest]
        public IEnumerator UnderAFifth_TheLightGoesOut_AndComesBackWhenHeFalls()
        {
            yield return Arena(7f);
            LifeTo(0.15f);
            yield return Wait(0.2f);
            Assert.AreEqual(3, jester.Phase);
            Assert.IsNotNull(JesterDark.Current, "the dark falls");
            yield return Wait(JesterDark.FadeIn + 0.2f);
            Assert.AreEqual(1f, JesterDark.Current.Level, 1e-3f, "full dark but round the hero");
            jester.Kill();
            yield return Wait(JesterDark.FadeOut + 0.4f);
            Assert.IsTrue(JesterDark.Current == null, "the light comes back when he falls");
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

        // ---------------------------------------------------------------- v0.218.0

        [UnityTest]
        public IEnumerator HisKnife_HeldByItsHandle_PointsAtTheHero_AsHeStabs()
        {
            yield return Arena(-2.4f);
            yield return Wait(0.3f);
            typeof(Jester).GetMethod("Enter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(jester, new object[] { Jester.State.StabWindup });
            yield return Until(() => jester.Current == Jester.State.Stab, 3f);
            Assert.AreEqual(Jester.State.Stab, jester.Current, "he stabs");
            yield return Wait(0.15f);
            float worstAt = 1f, worstDepth = 0f;
            while (jester.Current == Jester.State.Stab)
            {
                Vector3 p = jester.KnifePointNow;
                float at = Vector3.Dot(p, Vector3.right * Mathf.Sign(player.transform.position.x - jester.transform.position.x));
                worstAt = Mathf.Min(worstAt, at); worstDepth = Mathf.Max(worstDepth, Mathf.Abs(p.z));
                yield return null;
            }
            Assert.Greater(worstAt, 0.75f, "the point at the hero all through the thrust");
            Assert.Less(worstDepth, 0.35f, "and not into the scene's depth, where it was seen as a stub");
        }

        [UnityTest]
        public IEnumerator HisMarotte_StandsUpFromHisFist_AsHeLaughs()
        {
            yield return Arena(5f);
            Set("laughTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.LaughWindup, 2f);
            Assert.AreEqual(Jester.State.LaughWindup, jester.Current);
            yield return Wait(0.3f);
            float worst = 1f, back = 0f, high = 0f;
            float end = Time.time + 0.8f;
            var seen = new System.Text.StringBuilder();
            while (Time.time < end)
            {
                Vector3 u = jester.MarotteUpNow;
                worst = Mathf.Min(worst, u.y);
                back = Mathf.Max(back, -u.x * jester.Facing);
                if (jester.Current == Jester.State.Laugh) high = Mathf.Max(high, jester.MarotteHeadNow.y - jester.transform.position.y);
                seen.Append($" {jester.Current}:{u.x:F2},{u.y:F2}");
                yield return null;
            }
            Assert.Greater(worst, 0.5f, "its head up, brandished - not pushed down along his raised forearm:" + seen);
            Assert.Less(back, 0.3f, "and not leant back over his shoulder (v0.218.1):" + seen);
            Assert.Greater(high, Jester.HeadHeight + 0.3f, "raised over his head as he laughs (v0.218.2)");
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
