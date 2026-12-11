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
    /// (v0.242.0, the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd.") The
    /// Jester's waves on the real hero: each strikes a hero who stands, and each has its answer in a move - a jack out of
    /// its trapdoor is jumped or stepped from (the set that just sprang is safe next), a sandbag is run from (crouching does
    /// not help: it comes down to the floor), a dancing puppet is crouched under - and his conducting lets them loose.
    /// </summary>
    [Category("Hero")]
    public class JesterWavesPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, jesterGo;
        ScriptedInput input;
        PlayerHealth health;
        PlayerController controller;
        Jester jester;
        int hits;

        void Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
        }

        /// <summary>A floor and the hero at <paramref name="heroX"/>, with or without the Jester at 0 (doing nothing of his
        /// own but walk, his waves held).</summary>
        IEnumerator Hall(float heroX, bool withJester)
        {
            Time.timeScale = 1f;
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            yield return null;
            DormancyWatch.Enabled = false;
            root = new GameObject("WavesHall");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(42f, 1f, 4f));
            Box("wall left", new Vector3(-20.5f, 6f, 0f), new Vector3(1f, 12f, 4f));
            Box("wall right", new Vector3(20.5f, 6f, 0f), new Vector3(1f, 12f, 4f));
            Box("beam", new Vector3(0f, 8.8f, 0f), new Vector3(40f, 0.6f, 1.2f));
            var holder = new GameObject("Holder"); holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            controller = player.GetComponent<PlayerController>();
            controller.InputSource = input;
            player.transform.position = new Vector3(heroX, 0.05f, 0f);
            if (withJester)
            {
                jesterGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Jester.prefab"), holder.transform);
                jesterGo.transform.position = Vector3.zero;
                jesterGo.transform.SetParent(null, true);
            }
            player.transform.SetParent(null, true);
            Object.Destroy(holder);
            Time.maximumDeltaTime = 1f / 30f;
            player.SetActive(true);
            if (jesterGo != null)
            {
                jesterGo.SetActive(true);
                jester = jesterGo.GetComponent<Jester>();
                foreach (var t in new[] { "knivesTimer", "flipTimer", "stabTimer", "laughTimer", "splitTimer", "boxTimer", "mockTimer", "waveTimer" }) Set(t, 99f);
            }
            health = player.GetComponent<PlayerHealth>();
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            hits = 0;
            // (struck is struck: the first blow the full scarf takes for him, the rest cost his life)
            health.Model.Damaged += _ => hits++;
            health.Absorbed += () => hits++;
            yield return null;
            Time.maximumDeltaTime = 1f / 3f;
            yield return Wait(0.4f);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            DormancyWatch.Enabled = true;
            if (player != null) Object.Destroy(player);
            if (root != null) Object.Destroy(root);
            foreach (var j in Object.FindObjectsByType<Jester>(FindObjectsSortMode.None)) Object.Destroy(j.gameObject);
            foreach (var g in Object.FindObjectsByType<TrapdoorJack>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<Sandbag>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<Marionette>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<JesterKnife>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<LaughRing>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<JackInBox>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<JesterDark>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        float HeroX => player.transform.position.x;

        void Set(string field, object value) =>
            typeof(Jester).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(jester, value);

        [UnityTest]
        public IEnumerator TheJack_StrikesAHeroStandingOnItsTrapdoor_AndAJumpClearsIt()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            TrapdoorJack.Open(HeroX, 0f, 0f, null, null, null, null);
            yield return Wait(ArenaWaves.Warning + 0.3f);
            Assert.AreEqual(1, hits, "standing on the trapdoor, the jack strikes him");

            yield return Wait(1.2f);
            hits = 0;
            TrapdoorJack.Open(HeroX, 0f, 0f, null, null, null, null);
            yield return Wait(ArenaWaves.Warning - 0.2f);
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.6f);
            input.jumpHeld = false;
            yield return Wait(0.5f);
            Assert.AreEqual(0, hits, "jumped, the jack shoots up under him");
        }

        [UnityTest]
        public IEnumerator TheTrapdoors_SpringInTwoSets_StandingOnTheOtherSetIsSafe_UntilItsTurn()
        {
            // the hero on a trapdoor of the second set, by the middle of the stage
            var cells = ArenaWaves.Alternate(-18f, 18f, Jester.TrapSpacing, Jester.TrapBeat, 2);
            float mine = cells.Where(c => c.delay > 0f).OrderBy(c => Mathf.Abs(c.x)).First().x;
            yield return Hall(mine, false);
            Time.captureFramerate = 60;
            foreach (var c in cells) TrapdoorJack.Open(c.x, 0f, c.delay, null, null, null, null);
            yield return Wait(ArenaWaves.Warning + TrapdoorJack.Rise + TrapdoorJack.Stand + 0.05f);
            Assert.That(TrapdoorJack.All.Where(t => t.Sprung).Select(t => t.X).All(x => Mathf.Abs(x - mine) > 1f), "the first set sprang round him");
            Assert.AreEqual(0, hits, "on a trapdoor of the other set he is safe");
            yield return Wait(Jester.TrapBeat);
            Assert.AreEqual(1, hits, "staying there, his own trapdoor springs next");
        }

        [UnityTest]
        public IEnumerator TheSandbag_StrikesAStandingAndACrouchingHero_ButNotOneBesideIt()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            Sandbag.Drop(HeroX, 8.4f, 0f, 0f, null, null, null);
            yield return Wait(Sandbag.Warning + 0.7f);
            Assert.AreEqual(1, hits, "it comes down on his head");

            foreach (var s in Sandbag.All.ToArray()) Object.Destroy(s.gameObject);
            yield return Wait(1f);
            hits = 0;
            input.aimY = -1f;   // (down held: crouched)
            yield return Wait(0.2f);
            Assert.IsTrue(controller.IsLow, "crouched");
            Sandbag.Drop(HeroX, 8.4f, 0f, 0f, null, null, null);
            yield return Wait(Sandbag.Warning + 0.7f);
            Assert.AreEqual(1, hits, "crouched, it still comes down on him - to the floor");

            foreach (var s in Sandbag.All.ToArray()) Object.Destroy(s.gameObject);
            yield return Wait(1f);
            hits = 0;
            input.aimY = 0f;
            var beside = Sandbag.Drop(HeroX + Sandbag.HalfWidth + 0.6f, 8.4f, 0f, 0f, null, null, null);
            yield return Wait(Sandbag.Warning + 0.7f);
            Assert.AreEqual(Sandbag.Stage.Lying, beside.Now, $"it lies on the floor ({beside.Bottom:0.00} m)");
            Assert.AreEqual(0, hits, "one beside him misses him");
        }

        [UnityTest]
        public IEnumerator ThePuppet_StrikesAStandingHero_ButDancesOverACrouchingOne()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            Marionette.Lower(HeroX, 8.4f, 0f, 0f, null, null, null);
            yield return Wait(ArenaWaves.Warning + 0.3f);
            Assert.AreEqual(1, hits, "dancing at head height, it strikes him standing");

            yield return Wait(1.5f);
            hits = 0;
            input.aimY = -1f;
            yield return Wait(0.2f);
            var m = Marionette.Lower(HeroX, 8.4f, 0f, 0f, null, null, null);
            yield return Wait(ArenaWaves.Warning + 0.2f);
            Assert.AreEqual(Marionette.Stage.Dancing, m.Now);
            yield return Wait(Marionette.Dance);
            Assert.AreEqual(0, hits, $"crouched, it dances over him (its feet {m.Bottom:0.00} m up)");
        }

        [UnityTest]
        public IEnumerator HisConducting_SetsHisStageGoing_TrapdoorsThenSandbagsThenPuppets()
        {
            yield return Hall(7f, true);
            health.Model.GrantInvulnerability(60f);   // (what is looked at is the waves, not what strikes meanwhile)
            input.moveX = -0.01f;
            Set("fightOn", true); Set("waveTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.Conduct, 3f);
            Assert.AreEqual(Jester.State.Conduct, jester.Current, "he conducts once the fight is on");
            yield return Wait(Jester.ConductAt + 0.1f);
            Assert.AreEqual(Jester.Wave.Trapdoors, jester.LastWave);
            var doors = TrapdoorJack.All.Select(t => t.X).ToArray();
            Assert.That(doors.Length, Is.GreaterThan(15), "trapdoors the length of the stage");
            Assert.That(doors.Min(), Is.LessThan(-17f)); Assert.That(doors.Max(), Is.GreaterThan(17f));
            Assert.That(doors.All(x => Mathf.Abs(x - jesterGo.transform.position.x) >= Jester.TrapClear - 0.01f), "none under his own feet");

            // the next: sandbags in a row, a gap away from the hero
            foreach (var t in TrapdoorJack.All.ToArray()) Object.Destroy(t.gameObject);
            yield return Until(() => jester.Current != Jester.State.Conduct, 3f);
            Set("waveTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.Conduct, 3f);
            yield return Wait(Jester.ConductAt + 0.1f);
            Assert.AreEqual(Jester.Wave.Sandbags, jester.LastWave);
            var bags = Sandbag.All.Select(s => s.X).OrderBy(x => x).ToArray();
            Assert.That(bags.Length, Is.GreaterThan(20), "a row of sandbags over the stage");
            float jx = jesterGo.transform.position.x, widest = 0f, gapAt = 0f;
            for (int i = 1; i < bags.Length; i++)
                if (bags[i] - bags[i - 1] > widest && !(bags[i - 1] < jx && bags[i] > jx))
                { widest = bags[i] - bags[i - 1]; gapAt = (bags[i] + bags[i - 1]) * 0.5f; }
            Assert.That(widest, Is.GreaterThan(2f * Jester.BagGapHalf), "a gap in the row");
            Assert.That(Mathf.Abs(gapAt - HeroX), Is.GreaterThan(Jester.BagGapHalf), "the gap is not where he stands");
            Assert.That(Mathf.Abs(gapAt - jx), Is.GreaterThan(Mathf.Abs(HeroX - jx)), "the gap is away from the Jester");

            // the next: his puppets, let down one after another out from him
            foreach (var s in Sandbag.All.ToArray()) Object.Destroy(s.gameObject);
            yield return Until(() => jester.Current != Jester.State.Conduct, 3f);
            Set("waveTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.Conduct, 3f);
            yield return Wait(Jester.ConductAt + 0.5f);
            Assert.AreEqual(Jester.Wave.Puppets, jester.LastWave);
            var puppets = Marionette.All.ToArray();
            Assert.That(puppets.Length, Is.GreaterThan(20), "puppets the length of the stage");
            Assert.That(puppets.Min(m => m.X), Is.LessThan(-17f)); Assert.That(puppets.Max(m => m.X), Is.GreaterThan(17f));
            jx = jesterGo.transform.position.x;
            float lowered = puppets.Where(m => m.Now != Marionette.Stage.Waiting).Select(m => Mathf.Abs(m.X - jx)).DefaultIfEmpty(99f).Max();
            float waiting = puppets.Where(m => m.Now == Marionette.Stage.Waiting).Select(m => Mathf.Abs(m.X - jx)).DefaultIfEmpty(0f).Min();
            Assert.That(lowered, Is.LessThan(waiting), $"the nearest to him come down first ({lowered:0.0} m out, the rest from {waiting:0.0} m)");
        }

        /// <summary>Felled as he conducts, his show stops: nothing he called strikes the hero after him.</summary>
        [UnityTest]
        public IEnumerator FelledAsHeConducts_NothingStrikesAfterHim()
        {
            yield return Hall(7f, true);
            input.moveX = -0.01f;
            Set("fightOn", true); Set("waveTimer", 0f);
            yield return Until(() => jester.Current == Jester.State.Conduct, 3f);
            yield return Wait(Jester.ConductAt + 0.1f);
            Assert.That(TrapdoorJack.All.Count, Is.GreaterThan(0), "his trapdoors called");
            hits = 0;
            jester.Kill();
            yield return Wait(3f);
            Assert.AreEqual(0, TrapdoorJack.All.Count, "none of them sprang");
            Assert.AreEqual(0, hits, "nothing struck the hero after the Jester fell");
        }

        float Get(string field) =>
            (float)typeof(Jester).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(jester);

        /// <summary>(v0.247.0, the user: "někdy dokonce oboje pošle přímo proti sobě. A to je fakt nehratelné") Under half
        /// his life what he conducts comes one after the other: his puppets only once his sandbags are hauled out of the
        /// way, his trapdoors only once his puppets are lifted - never jacks underfoot and bags overhead together; while
        /// his stage is going his count to the next waits, and he begins nothing else with his wave at the hero.</summary>
        [UnityTest]
        public IEnumerator UnderHalf_WhatHeConductsComesOneAfterTheOther_NeverTogether()
        {
            yield return Hall(7f, true);
            health.Model.GrantInvulnerability(120f);   // (what is looked at is what he lets loose, not what it does)
            input.moveX = -0.01f;
            jester.Health.TryDamage(new DamageInfo { amount = jester.Health.Current - Jester.MaxHealth * 0.4f });
            yield return Until(() => jester.Phase == 2 && jester.Current == Jester.State.Walk, 8f);
            Assert.AreEqual(2, jester.Phase, "under half his life");
            for (int turn = 0; turn < 2; turn++)
            {
                Set("fightOn", true); Set("waveTurn", turn); Set("waveTimer", 0f);
                yield return Until(() => Marionette.All.Count > 0 && (turn == 0 ? Sandbag.All.Count > 0 : TrapdoorJack.All.Count > 0), 8f);
                float firstOver, nextSays;
                if (turn == 0)
                {
                    Assert.AreEqual(Jester.Wave.SandbagsThenPuppets, jester.LastWave);
                    firstOver = Sandbag.All.Max(s => s.StrikesAt) + Sandbag.Lasts;
                    nextSays = Marionette.All.Min(m => m.StrikesAt) - ArenaWaves.Warning;
                }
                else
                {
                    Assert.AreEqual(Jester.Wave.PuppetsThenTrapdoors, jester.LastWave);
                    firstOver = Marionette.All.Max(m => m.StrikesAt) + Marionette.Lasts;
                    nextSays = TrapdoorJack.All.Min(t => t.StrikesAt) - ArenaWaves.Warning;
                }
                Assert.That(nextSays, Is.GreaterThanOrEqualTo(firstOver + ArenaWaves.Breather - 0.01f),
                            $"turn {turn}: the second's first warning {nextSays:0.00} s after his conducting, the first over at {firstOver:0.00} s");
                var watch = new WaveWatch();
                Time.timeScale = 2f;
                yield return watch.Through(jester.Waves, () => jester.Current.ToString(), () => Get("waveTimer"), () => 0, () => HeroX);
                Time.timeScale = 1f;
                Assert.IsEmpty(watch.Faults, $"turn {turn}: {watch}");
                foreach (var m in Marionette.All.ToArray()) Object.Destroy(m.gameObject);
                foreach (var s in Sandbag.All.ToArray()) Object.Destroy(s.gameObject);
                foreach (var t in TrapdoorJack.All.ToArray()) Object.Destroy(t.gameObject);
                yield return Until(() => jester.Current == Jester.State.Walk, 6f);
            }
        }
    }
}
