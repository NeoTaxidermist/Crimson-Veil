using System;
using System.Collections;
using System.Collections.Generic;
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
    /// (v0.248.0, the Backlog: "Smrtka: z podlahy vyrážejí kostlivé ruce a chytí stojícího hrdinu (vyprostit kotoulem); ze
    /// stropu padá v pruzích písek z prasklých hodin (zpomalí); padají náhrobky") The Reaper's waves on the real hero: the
    /// hands catch him standing and hold him - a dash or a slide tears him free, held too long they crush him - a jump
    /// clears them, a dash goes through them as they burst; the sand slows and scours whoever stands in it, stepping from
    /// strip to strip he stays quick; the stones strike him standing or crouched and their rows are lived through from gap
    /// to gap; the butt of his scythe and his shaken hourglass let them loose across the whole hall, one after the other,
    /// and felled, nothing of his strikes or holds any more.
    /// </summary>
    [Category("Hero")]
    public class ReaperWavesPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        const float Left = -19.55f, Right = 19.55f;
        /// <summary>The underside of the beam over his hall: what falls, falls from there.</summary>
        const float Top = 8.5f;
        GameObject root, player, reaperGo;
        ScriptedInput input;
        PlayerHealth health;
        PlayerController controller;
        Reaper reaper;
        int hits;

        void Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
        }

        /// <summary>A floor between two walls under a beam (as his hall) and the hero at <paramref name="heroX"/>, with or
        /// without the Reaper at 0 (all he does held).</summary>
        IEnumerator Hall(float heroX, bool withHim)
        {
            Time.timeScale = 1f;
            ReaperTime.Clear();
            ReaperGrasp.Release();
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
            yield return null;
            DormancyWatch.Enabled = false;
            root = new GameObject("ReaperWavesHall");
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
            reaperGo = null; reaper = null;
            if (withHim)
            {
                reaperGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Reaper.prefab"), holder.transform);
                reaperGo.transform.position = Vector3.zero;
                reaperGo.transform.SetParent(null, true);
            }
            player.transform.SetParent(null, true);
            Object.Destroy(holder);
            Time.maximumDeltaTime = 1f / 30f;
            player.SetActive(true);
            if (reaperGo != null)
            {
                reaperGo.SetActive(true);
                reaper = reaperGo.GetComponent<Reaper>();
                Hold();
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

        /// <summary>All he does held (what is looked at is his waves).</summary>
        void Hold() { foreach (var t in new[] { "hookTimer", "glassTimer", "fadeTimer", "soulsTimer", "throwTimer", "waveTimer" }) Set(t, 99f); }

        /// <summary>The scarf torn short: at its full length it takes the next blow for him - and then no hand holds him.</summary>
        void Tear() { var c = player.GetComponent<VeilController>().Charge; c.TrySpend(c.Value * 0.9f); }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            DormancyWatch.Enabled = true;
            ReaperTime.Clear();
            ReaperGrasp.Release();
            if (player != null) Object.Destroy(player);
            if (root != null) Object.Destroy(root);
            foreach (var r in Object.FindObjectsByType<Reaper>(FindObjectsSortMode.None)) Object.Destroy(r.gameObject);
            foreach (var g in Object.FindObjectsByType<GraspingHand>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<SandFall>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<Tombstone>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<ReaperHook>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<ThrownScythe>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        float HeroX => player.transform.position.x;

        void Set(string field, object value) =>
            typeof(Reaper).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(reaper, value);

        float Get(string field) =>
            (float)typeof(Reaper).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(reaper);

        void LifeTo(float share) => reaper.Health.TryDamage(new DamageInfo { amount = reaper.Health.Current - Reaper.MaxHealth * share });

        void ClearWaves()
        {
            foreach (var g in GraspingHand.All.ToArray()) Object.Destroy(g.gameObject);
            foreach (var g in SandFall.All.ToArray()) Object.Destroy(g.gameObject);
            foreach (var g in Tombstone.All.ToArray()) Object.Destroy(g.gameObject);
        }

        /// <summary>The middle of the widest stretch of a row with no stone in it - but the one left about himself.</summary>
        static float GapOf(IEnumerable<float> stones, float him, out float width)
        {
            var xs = stones.OrderBy(v => v).ToArray();
            float at = 0f; width = 0f;
            for (int i = 1; i < xs.Length; i++)
            {
                if (xs[i - 1] < him && xs[i] > him) continue;
                if (xs[i] - xs[i - 1] > width) { width = xs[i] - xs[i - 1]; at = (xs[i] + xs[i - 1]) * 0.5f; }
            }
            return at;
        }

        [UnityTest]
        public IEnumerator TheHands_CatchAStandingHero_ADashTearsHimFree_HeldTooLongTheyCrushHim()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            // his scarf at its full length takes the claw for him: torn short, not held
            var first = GraspingHand.Burst(HeroX, 0f, 0f, 0, null, null);
            yield return Wait(ArenaWaves.Warning + 0.25f);
            Assert.AreEqual(1, hits, "bursting under him, it claws him");
            Assert.IsTrue(first.Struck);
            Assert.IsFalse(first.Caught || ReaperGrasp.Holds, "the scarf took it: he is not held");

            // the scarf torn, the next one catches him
            yield return Wait(1.2f);
            hits = 0; Tear();
            float life = health.Model.Current;
            int caught = ReaperGrasp.Caught, torn = ReaperGrasp.Torn;
            var hand = GraspingHand.Burst(HeroX, 0f, 0f, 0, null, null);
            yield return Until(() => ReaperGrasp.Holds, ArenaWaves.Warning + 0.3f);
            Assert.IsTrue(ReaperGrasp.Holds, "standing, he is caught");
            Assert.IsTrue(hand.Caught && hand.Holding);
            Assert.AreEqual(1, hits);
            Assert.AreEqual(life - GraspingHand.CatchDamage, health.Model.Current, 1e-3f, "clawed a little");
            Assert.AreEqual(caught + 1, ReaperGrasp.Caught);
            // held: no step (once the blow's reeling is over, too), no jump - the hand stays up, gripping
            float x = HeroX;
            input.moveX = 1f;
            yield return Wait(0.45f);
            input.moveX = 0f;
            Assert.AreEqual(x, HeroX, 0.06f, "held, he does not walk");
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.15f);
            input.jumpHeld = false;
            Assert.That(player.transform.position.y, Is.LessThan(0.3f), "nor jump");
            Assert.IsTrue(ReaperGrasp.Holds && hand.Holding && !hand.Sinking, "the hand stays up, gripping");
            Assert.That(hand.Top, Is.GreaterThan(0.8f));
            // a dash tears him free
            input.dash = true;
            yield return Wait(0.4f);
            Assert.IsFalse(ReaperGrasp.Holds, "a dash tears him free");
            Assert.AreEqual(torn + 1, ReaperGrasp.Torn);
            Assert.That(Mathf.Abs(HeroX - x), Is.GreaterThan(1.5f), "and carries him off");
            yield return Wait(ReaperGrasp.GripTime + 0.3f);
            Assert.AreEqual(1, hits, "torn free, they do not crush him");

            // held too long, they crush him and let go
            yield return Wait(0.4f);
            hits = 0; Tear();
            life = health.Model.Current;
            var grip = GraspingHand.Burst(HeroX, 0f, 0f, 0, null, null);
            yield return Until(() => ReaperGrasp.Holds, ArenaWaves.Warning + 0.3f);
            Assert.IsTrue(ReaperGrasp.Holds);
            Tear();   // (it grows back as they hold him: at its full length it would take their crushing too)
            float since = Time.time;
            yield return Until(() => !ReaperGrasp.Holds, ReaperGrasp.GripTime + 0.6f);
            Assert.AreEqual(ReaperGrasp.GripTime, Time.time - since, 0.12f, "they hold for their time");
            Assert.IsTrue(grip.Crushed, "then crush him");
            yield return Wait(0.1f);
            Assert.AreEqual(2, hits, "clawed, then crushed");
            Assert.AreEqual(life - GraspingHand.CatchDamage - GraspingHand.CrushDamage, health.Model.Current, 1e-3f);
            // let go, he walks again
            yield return Wait(0.5f);
            x = HeroX;
            input.moveX = 1f;
            yield return Wait(0.4f);
            input.moveX = 0f;
            Assert.That(HeroX - x, Is.GreaterThan(1f), "let go, he walks again");
        }

        [UnityTest]
        public IEnumerator TheHands_AreJumpedOver_OrDashedThroughAsTheyBurst_AndASlideTearsHimFree()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            Tear();
            GraspingHand.Burst(HeroX, 0f, 0f, 0, null, null);
            yield return Wait(ArenaWaves.Warning - 0.2f);
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.6f);
            input.jumpHeld = false;
            yield return Wait(0.6f);
            Assert.AreEqual(0, hits, "jumped, it bursts up under him");
            Assert.IsFalse(ReaperGrasp.Holds);

            // a run of them, as he sends them: jumped as it comes by
            yield return Wait(0.4f);
            hits = 0; Tear();
            var cells = ArenaWaves.Run(Left, Right, -10f, Reaper.HandSpacing, Reaper.HandSpeed);
            foreach (var c in cells) GraspingHand.Burst(c.x, 0f, c.delay, 0, null, null);
            float by = cells.OrderBy(c => Mathf.Abs(c.x - HeroX)).First().delay + ArenaWaves.Warning;
            yield return Wait(by - 0.22f);
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.6f);
            input.jumpHeld = false;
            yield return Wait(0.8f);
            Assert.AreEqual(0, hits, "the run of them jumped as it came by");
            Assert.IsFalse(ReaperGrasp.Holds);
            Assert.That(GraspingHand.All.All(h => !h.Caught));
            yield return Until(() => GraspingHand.All.Count == 0, 4f);

            // turned to the right, a hand bursting just ahead: dashed into as it bursts
            input.moveX = 0.01f;
            yield return Wait(0.2f);
            input.moveX = 0f;
            hits = 0; Tear();
            int dodged = health.DashDodges;
            var ahead = GraspingHand.Burst(HeroX + 1.0f, 0f, 0f, 0, null, null);
            yield return Until(() => ahead.Sprung, ArenaWaves.Warning + 0.2f);
            input.dash = true;
            yield return Wait(0.5f);
            Assert.That(HeroX, Is.GreaterThan(ahead.X), "he dashed through it");
            Assert.AreEqual(0, hits, "dashing as it bursts, it does not claw him");
            Assert.IsFalse(ReaperGrasp.Holds, "nor catch him");
            Assert.That(health.DashDodges, Is.GreaterThan(dodged), "the dash slipped through it, not round it");

            // caught, a slide tears him free as well
            yield return Wait(0.8f);
            hits = 0; Tear();
            int torn = ReaperGrasp.Torn;
            GraspingHand.Burst(HeroX, 0f, 0f, 0, null, null);
            yield return Until(() => ReaperGrasp.Holds, ArenaWaves.Warning + 0.3f);
            Assert.IsTrue(ReaperGrasp.Holds, "caught");
            float x = HeroX;
            yield return Wait(0.35f);
            input.aimY = -1f;
            yield return Wait(0.15f);
            input.dash = true;
            yield return Wait(0.3f);
            input.aimY = 0f;
            Assert.IsFalse(ReaperGrasp.Holds, "a slide tears him free");
            Assert.AreEqual(torn + 1, ReaperGrasp.Torn);
            Assert.That(Mathf.Abs(HeroX - x), Is.GreaterThan(0.8f), "and carries him off");
            yield return Wait(ReaperGrasp.GripTime);
            Assert.AreEqual(1, hits, "clawed as he was caught, no more");
        }

        /// <summary>The sand slows and scours whoever stands in it - once a strip, and a while after - not one beside it;
        /// its beats are lived through stepping to a strip that has just poured, and standing still he is slowed.</summary>
        [UnityTest]
        public IEnumerator TheSand_SlowsAndScoursWhoeverStandsInIt_SteppingFromStripToStripHeStaysQuick()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            Tear();
            float half = Reaper.SandSpacing * 0.5f, life = health.Model.Current;
            var sand = SandFall.Begin(HeroX, half, Top, 0f, 0f, 0, null, null);
            // what is seen coming down is what strikes: the head of the sand leaves the top of the hall so much before
            // the pour as it takes to fall, and is down on the floor as the pour begins
            Assert.That(sand.FallTime, Is.InRange(0.3f, ArenaWaves.Warning * 0.75f + 1e-3f), "its head falls where it can be seen, within its warning");
            yield return Wait(ArenaWaves.Warning - sand.FallTime - 0.06f);
            Assert.AreEqual(Top, sand.Head, 0.3f, "till then only its trickle");
            yield return Wait(sand.FallTime - 0.06f);
            Assert.That(sand.Head, Is.InRange(0.2f, 2.4f), "its head is nearly down as it is about to pour");
            Assert.IsFalse(sand.Pouring || ReaperTime.Slowed, "its trickle slows no one");
            Assert.AreEqual(0, hits);
            yield return Wait(0.4f);
            Assert.IsTrue(sand.Pouring, "it pours");
            Assert.AreEqual(0f, sand.Head, 0.01f, "its head down on the floor");
            Assert.IsTrue(sand.Slowed && ReaperTime.Slowed, "standing in it, time runs slow for him");
            Assert.AreEqual(SandFall.SlowTo, ReaperTime.Pace, 1e-3f);
            Assert.AreEqual(1, hits, "and it scours him");
            Assert.AreEqual(life - SandFall.Damage, health.Model.Current, 1e-3f);
            yield return Wait(SandFall.Pour);
            Assert.AreEqual(1, hits, "once");
            Assert.IsTrue(ReaperTime.Slowed, "slow a while after it");
            yield return Wait(SandFall.SlowFor);
            Assert.IsFalse(ReaperTime.Slowed, "then his own pace again");

            // one beside him does nothing to him
            hits = 0;
            var beside = SandFall.Begin(HeroX + half + 0.3f, half, Top, 0f, 0f, 0, null, null);
            yield return Wait(ArenaWaves.Warning + SandFall.Pour + 0.1f);
            Assert.IsFalse(beside.Slowed || ReaperTime.Slowed, "beside the strip it does not slow him");
            Assert.AreEqual(0, hits);

            // his beats: stepping to a strip that has just poured, he is never slowed
            yield return Wait(0.6f);
            hits = 0;
            bool slowed = false;
            const int beats = Reaper.CrackedSandBeats;
            var cells = ArenaWaves.Alternate(Left, Right, Reaper.SandSpacing, Reaper.SandBeat, beats);
            foreach (var c in cells) SandFall.Begin(c.x, half, Top, 0f, c.delay, Mathf.RoundToInt(c.delay / Reaper.SandBeat), null, null);
            float start = Time.time, end = start + (beats - 1) * Reaper.SandBeat + ArenaWaves.Warning + SandFall.Pour + 0.4f;
            while (Time.time < end)
            {
                // the set that pours next (or pours now): out of its strips, into the nearest of the others
                int k = 0;
                while (k < beats - 1 && Time.time - start >= k * Reaper.SandBeat + ArenaWaves.Warning + SandFall.Pour) k++;
                float best = float.MaxValue, to = HeroX;
                foreach (var c in cells)
                {
                    if (Mathf.RoundToInt(c.delay / Reaper.SandBeat) % 2 == k % 2) continue;
                    if (Mathf.Abs(c.x - HeroX) < best) { best = Mathf.Abs(c.x - HeroX); to = c.x; }
                }
                input.moveX = best > half - 0.5f ? Mathf.Sign(to - HeroX) : 0f;
                slowed |= ReaperTime.Slowed;
                yield return null;
            }
            input.moveX = 0f;
            Assert.IsFalse(slowed, "stepping from strip to strip he was never slowed");
            Assert.AreEqual(0, hits, "nor scoured");

            // standing still through two beats, the sand pours on him
            foreach (var g in SandFall.All.ToArray()) Object.Destroy(g.gameObject);
            yield return Wait(0.5f);
            hits = 0;
            foreach (var c in ArenaWaves.Alternate(Left, Right, Reaper.SandSpacing, Reaper.SandBeat, 2))
                SandFall.Begin(c.x, half, Top, 0f, c.delay, Mathf.RoundToInt(c.delay / Reaper.SandBeat), null, null);
            slowed = false;
            end = Time.time + Reaper.SandBeat + ArenaWaves.Warning + SandFall.Pour + 0.2f;
            while (Time.time < end) { slowed |= ReaperTime.Slowed; yield return null; }
            Assert.IsTrue(slowed, "standing still, the sand pours on him");
            Assert.AreEqual(1, hits, "and scours him - once: the other set is not over him");
        }

        /// <summary>A stone strikes him standing or crouched, not one beside him; his rows with their gaps a step apart
        /// are lived through running from gap to gap, and staying in the first he is struck by the next.</summary>
        [UnityTest]
        public IEnumerator TheStones_StrikeHimStandingOrCrouched_TheirRowsAreLivedThroughFromGapToGap()
        {
            yield return Hall(-8f, false);
            Time.captureFramerate = 60;
            var over = Tombstone.Drop(HeroX, Top, 0f, 0f, 0, 0, null, null);
            yield return Wait(Tombstone.Warning - 0.1f);
            Assert.AreEqual(Tombstone.Stage.Warning, over.Now, "it hangs over him, saying so");
            Assert.AreEqual(0, hits);
            yield return Wait(0.1f + Tombstone.Fall + 0.15f);
            Assert.AreEqual(1, hits, "it comes down on him");

            yield return Wait(1.2f);
            hits = 0;
            input.aimY = -1f;   // (down held: crouched)
            yield return Wait(0.2f);
            Assert.IsTrue(controller.IsLow, "crouched");
            Tombstone.Drop(HeroX, Top, 0f, 0f, 0, 1, null, null);
            yield return Wait(Tombstone.Warning + Tombstone.Fall + 0.15f);
            Assert.AreEqual(1, hits, "crouched, it still comes down on him");
            input.aimY = 0f;

            yield return Wait(1.2f);
            hits = 0;
            var beside = Tombstone.Drop(HeroX + Tombstone.HalfWidth + 0.55f, Top, 0f, 0f, 0, 2, null, null);
            yield return Wait(Tombstone.Warning + Tombstone.Fall + 0.1f);
            Assert.AreEqual(Tombstone.Stage.Standing, beside.Now, "it stands in the floor, a grave");
            Assert.AreEqual(0, hits, "one beside him misses him");
            yield return Wait(Tombstone.Stand + Tombstone.Sink + 0.3f);
            Assert.AreEqual(0, Tombstone.All.Count, "and the earth takes it back");

            // his rows, the gaps a step apart: running from gap to gap he is never struck
            yield return Wait(0.6f);
            hits = 0;
            const float him = 6f;
            var gaps = ReaperLogic.StoneGaps(2, HeroX, Left, Right, him);
            var stones = new List<Tombstone>();
            for (int row = 0; row < gaps.Length; row++)
                foreach (var c in ArenaWaves.Comb(Left, Right, Reaper.StoneSpacing, gaps[row], Reaper.GapHalf, row * Reaper.RowEvery))
                    stones.Add(Tombstone.Drop(c.x, Top, 0f, c.delay, row, 0, null, null));
            int aim = 0;
            float end = Time.time + gaps.Length * Reaper.RowEvery + Tombstone.Warning + 0.6f;
            while (Time.time < end)
            {
                // on to the next gap once the row he is in has fallen
                if (aim < gaps.Length - 1 && stones.Where(s => s != null && s.Row == aim).All(s => s.Now >= Tombstone.Stage.Standing)) aim++;
                float d = gaps[aim] - HeroX;
                input.moveX = Mathf.Abs(d) > 0.3f ? Mathf.Sign(d) : 0f;
                yield return null;
            }
            input.moveX = 0f;
            Assert.AreEqual(0, hits, $"running from gap to gap ({string.Join(" -> ", gaps.Select(g => g.ToString("0.0")))}) he was never struck");

            // the same again from where he stands now, but he stays in the first gap
            foreach (var g in Tombstone.All.ToArray()) Object.Destroy(g.gameObject);
            yield return Wait(1f);
            var again = ReaperLogic.StoneGaps(2, HeroX, Left, Right, him);
            float stop = Time.time + 3f;
            while (Time.time < stop && Mathf.Abs(again[0] - HeroX) > 0.3f) { input.moveX = Mathf.Sign(again[0] - HeroX); yield return null; }
            input.moveX = 0f;
            yield return Wait(0.5f);
            hits = 0;
            for (int row = 0; row < again.Length; row++)
                foreach (var c in ArenaWaves.Comb(Left, Right, Reaper.StoneSpacing, again[row], Reaper.GapHalf, row * Reaper.RowEvery))
                    Tombstone.Drop(c.x, Top, 0f, c.delay, row, 0, null, null);
            yield return Wait(Tombstone.Warning + Tombstone.Fall + 0.2f);
            Assert.AreEqual(0, hits, "in the first gap the first row misses him");
            yield return Wait(Reaper.RowEvery);
            Assert.That(hits, Is.GreaterThanOrEqualTo(1), "staying there, the next row comes down on him");
        }

        /// <summary>The butt of his scythe on the floor: hands running out from under him to both walls, none spared by
        /// him, and he is solid meanwhile; next a row of stones with its gap away from the hero, none on himself; next
        /// his hourglass shaken and its sand down over the whole hall in beats.</summary>
        [UnityTest]
        public IEnumerator HisCall_SendsHandsTheLengthOfTheHall_ThenStonesWithAGap_ThenHisShakenHourglassItsSand()
        {
            yield return Hall(-9f, true);
            health.Model.GrantInvulnerability(90f);   // (what is looked at is the waves, not what strikes meanwhile)
            yield return Wait(0.3f);
            Set("fightOn", true); Set("waveTurn", 0); Set("waveTimer", 0f);
            yield return Until(() => reaper.Current == Reaper.State.CallWindup, 3f);
            Assert.AreEqual(Reaper.State.CallWindup, reaper.Current, "the butt of his scythe raised over the floor");
            Assert.IsTrue(reaper.Calling);
            Assert.IsTrue(reaper.ReceiveHit(new DamageInfo { amount = 0.1f, point = reaperGo.transform.position + Vector3.up * 1.2f, kind = DamageKind.Slash, source = player }),
                          "calling, he is solid: a blow lands");
            yield return Until(() => reaper.Current == Reaper.State.Call, 2f);
            yield return Wait(0.3f);
            Assert.AreEqual(Reaper.Wave.Hands, reaper.LastWave);
            float x = reaperGo.transform.position.x;
            var hands = GraspingHand.All.ToArray();
            Assert.That(hands.Length, Is.GreaterThan(38), "hands the length of the hall");
            Assert.That(hands.All(h => h.Row == 0));
            Assert.That(hands.Min(h => h.X), Is.LessThan(-18f)); Assert.That(hands.Max(h => h.X), Is.GreaterThan(18f));
            var near = hands.OrderBy(h => Mathf.Abs(h.X - x)).First();
            var far = hands.OrderBy(h => Mathf.Abs(h.X - x)).Last();
            Assert.That(Mathf.Abs(near.X - x), Is.LessThan(Reaper.HandSpacing), "under him too: no place by him is spared");
            Assert.That(near.BurstsAt, Is.LessThan(far.BurstsAt - 1f), "they run out from him");
            Assert.IsTrue(reaper.Waves.Live, "his wave holds the hall");

            // the next: a row of gravestones
            yield return Until(() => !reaper.Waves.Live && reaper.Current == Reaper.State.Float, 10f);
            Assert.IsFalse(reaper.Waves.Live);
            Hold(); Set("waveTimer", 0f);
            yield return Until(() => reaper.Current == Reaper.State.Call, 4f);
            yield return Wait(0.3f);
            Assert.AreEqual(Reaper.Wave.Stones, reaper.LastWave);
            x = reaperGo.transform.position.x;
            var stones = Tombstone.All.ToArray();
            Assert.That(stones.Length, Is.GreaterThan(20), "stones the length of the hall");
            Assert.That(stones.All(s => s.Row == 0), "one row while his hourglass is whole");
            Assert.That(stones.Any(s => Mathf.Abs(s.X - HeroX) < 0.7f), "the gap is not where the hero stands");
            Assert.That(stones.All(s => Mathf.Abs(s.X - x) >= Reaper.StoneClear + Tombstone.HalfWidth - 0.2f), "none on himself");
            float gap = GapOf(stones.Select(s => s.X), x, out float width);
            Assert.That(width, Is.GreaterThan(2f * Reaper.GapHalf - 0.01f), "but a gap he can run to");
            Assert.That(Mathf.Abs(gap - HeroX), Is.LessThanOrEqualTo(Reaper.GapReach + 0.6f), $"a run from him: the gap at {gap:0.0}, the hero at {HeroX:0.0}");
            Assert.That(stones.Select(s => s.Kind).Distinct().Count(), Is.GreaterThan(1), "not every stone the same");
            Assert.That(stones.Min(s => s.X), Is.LessThan(-17f)); Assert.That(stones.Max(s => s.X), Is.GreaterThan(17f));

            // the next: his hourglass shaken, its sand from above
            yield return Until(() => !reaper.Waves.Live && reaper.Current == Reaper.State.Float, 10f);
            Hold(); Set("waveTimer", 0f);
            yield return Until(() => reaper.Current == Reaper.State.SandWindup, 4f);
            Assert.AreEqual(Reaper.State.SandWindup, reaper.Current, "the sand next: his hourglass is shaken");
            yield return Until(() => reaper.Current == Reaper.State.Sand, 2f);
            yield return Wait(0.3f);
            Assert.AreEqual(Reaper.Wave.Sand, reaper.LastWave);
            var sand = SandFall.All.ToArray();
            Assert.That(sand.Length, Is.GreaterThan(20), "strips the length of the hall");
            Assert.AreEqual(Reaper.SandBeats, sand.Select(s => s.Beat).Distinct().Count(), "in its beats");
            Assert.That(sand.Min(s => s.X - s.HalfWidth), Is.LessThan(-19f)); Assert.That(sand.Max(s => s.X + s.HalfWidth), Is.GreaterThan(19f));
            for (int beat = 0; beat < Reaper.SandBeats; beat++)
            {
                var xs = sand.Where(s => s.Beat == beat).Select(s => s.X).OrderBy(v => v).ToArray();
                for (int i = 1; i < xs.Length; i++)
                    Assert.AreEqual(2f * Reaper.SandSpacing, xs[i] - xs[i - 1], 0.01f, $"beat {beat}: every other strip");
            }
            Assert.AreEqual(Reaper.SandBeat, sand.Where(s => s.Beat == 1).Min(s => s.PoursAt) - sand.Where(s => s.Beat == 0).Min(s => s.PoursAt), 0.01f);
        }

        /// <summary>His hourglass cracked, his hands come back from the walls, his stones fall in two rows - the second
        /// showing only once the first has fallen - and his sand pours in more beats.</summary>
        [UnityTest]
        public IEnumerator Cracked_HisHandsComeBackFromTheWalls_HisStonesFallInTwoRows_HisSandPoursInMoreBeats()
        {
            yield return Hall(-9f, true);
            health.Model.GrantInvulnerability(120f);
            LifeTo(0.4f);
            yield return Until(() => reaper.Phase == 2 && reaper.Current == Reaper.State.Float, 6f);
            Assert.AreEqual(2, reaper.Phase, "his hourglass cracked");
            Hold();
            Set("fightOn", true); Set("waveTurn", 0); Set("waveTimer", 0f);
            yield return Until(() => reaper.Current == Reaper.State.Call, 4f);
            yield return Wait(0.3f);
            Assert.AreEqual(Reaper.Wave.HandsAndBack, reaper.LastWave);
            var out_ = GraspingHand.All.Where(h => h.Row == 0).ToArray();
            var back = GraspingHand.All.Where(h => h.Row == 1).ToArray();
            Assert.That(back.Length, Is.GreaterThan(30), "and back again");
            foreach (var b in back)
            {
                var o = out_.FirstOrDefault(h => Mathf.Abs(h.X - b.X) < 0.01f);
                Assert.IsNotNull(o, $"the hand back at {b.X:0.0} is where one went out");
                Assert.That(b.BurstsAt - o.BurstsAt, Is.GreaterThanOrEqualTo(Reaper.HandEcho - 0.01f), $"at {b.X:0.0} not too soon after it went by");
            }

            Time.timeScale = 2f;
            yield return Until(() => !reaper.Waves.Live && reaper.Current == Reaper.State.Float, 14f);
            Time.timeScale = 1f;
            Hold(); Set("waveTimer", 0f);
            yield return Until(() => reaper.Current == Reaper.State.Call, 4f);
            yield return Wait(0.3f);
            Assert.AreEqual(Reaper.Wave.Stones, reaper.LastWave);
            var row0 = Tombstone.All.Where(s => s.Row == 0).ToArray();
            var row1 = Tombstone.All.Where(s => s.Row == 1).ToArray();
            Assert.That(row0.Length, Is.GreaterThan(20)); Assert.That(row1.Length, Is.GreaterThan(20), "two rows");
            Assert.That(row1.Min(s => s.FallsAt) - Tombstone.Warning, Is.GreaterThanOrEqualTo(row0.Max(s => s.FallsAt) + Tombstone.Fall - 0.01f),
                        "the second row shows only once the first has fallen");
            float him = reaperGo.transform.position.x;
            float g0 = GapOf(row0.Select(s => s.X), him, out _), g1 = GapOf(row1.Select(s => s.X), him, out _);
            Assert.That(Mathf.Abs(g1 - g0), Is.InRange(1f, Reaper.GapStep + 0.6f), $"its gap a step on: {g0:0.0} -> {g1:0.0}");

            Time.timeScale = 2f;
            yield return Until(() => !reaper.Waves.Live && reaper.Current == Reaper.State.Float, 14f);
            Time.timeScale = 1f;
            Hold(); Set("waveTimer", 0f);
            yield return Until(() => reaper.Current == Reaper.State.Sand, 5f);
            yield return Wait(0.3f);
            Assert.AreEqual(Reaper.Wave.Sand, reaper.LastWave);
            Assert.AreEqual(Reaper.CrackedSandBeats, SandFall.All.Select(s => s.Beat).Distinct().Count(), "more beats of sand");
        }

        /// <summary>Felled as his hands run, his wave dies with him: nothing he called strikes the hero after him.</summary>
        [UnityTest]
        public IEnumerator FelledAsHisHandsRun_NothingStrikesAfterHim()
        {
            yield return Hall(-12f, true);
            yield return Wait(0.3f);
            Set("fightOn", true); Set("waveTurn", 0); Set("waveTimer", 0f);
            yield return Until(() => reaper.Current == Reaper.State.Call && GraspingHand.All.Count > 0, 4f);
            Assert.That(GraspingHand.All.Count, Is.GreaterThan(0), "his hands called");
            Tear();
            hits = 0;
            reaper.Kill();
            yield return Wait(3f);
            Assert.AreEqual(0, GraspingHand.All.Count, "the floor falls still");
            Assert.AreEqual(0, hits, "nothing struck the hero after the Reaper fell");
            Assert.IsFalse(ReaperGrasp.Holds);
        }

        /// <summary>His hands hold the hero as he falls: they let go, and crush no one.</summary>
        [UnityTest]
        public IEnumerator HeldAsHeFalls_HisHandsLetGo()
        {
            yield return Hall(-6f, true);
            yield return Wait(0.3f);
            Set("fightOn", true); Set("waveTurn", 0); Set("waveTimer", 0f);
            yield return Until(() => GraspingHand.All.Count > 0, 4f);
            Tear();
            yield return Until(() => ReaperGrasp.Holds, 4f);
            Assert.IsTrue(ReaperGrasp.Holds, "standing as his hands run by, the hero is caught");
            Assert.That(new[] { Reaper.State.Call, Reaper.State.Recover, Reaper.State.Float }, Does.Contain(reaper.Current), "and his Reaper begins nothing at him meanwhile");
            // held, the Reaper starts no blow at him: his scythe's reach or not
            float heldFor = Time.time;
            bool began = false;
            while (ReaperGrasp.Holds && Time.time - heldFor < 0.6f)
            {
                began |= reaper.Current.ToString().EndsWith("Windup");
                yield return null;
            }
            Assert.IsFalse(began, "nothing begun at the hero his hands hold");
            Assert.IsTrue(ReaperGrasp.Holds, "still held");
            int was = hits;
            reaper.Kill();
            yield return null; yield return null;
            Assert.IsFalse(ReaperGrasp.Holds, "they let go");
            yield return Wait(ReaperGrasp.GripTime + 0.5f);
            Assert.AreEqual(was, hits, "and crush no one");
            float x = HeroX;
            input.moveX = -1f;
            yield return Wait(0.4f);
            input.moveX = 0f;
            Assert.That(x - HeroX, Is.GreaterThan(1f), "he walks free");
        }

        /// <summary>An arrow into his hourglass as he shakes it stops him, as it does when he turns it: no sand falls, and
        /// the hall rests as after a wave.</summary>
        [UnityTest]
        public IEnumerator AnArrowInHisHourglass_AsHeShakesIt_StopsItsSand()
        {
            yield return Hall(-9f, true);
            health.Model.GrantInvulnerability(60f);
            yield return Wait(0.3f);
            Set("fightOn", true); Set("waveTurn", 2); Set("waveTimer", 0f);
            yield return Until(() => reaper.Current == Reaper.State.SandWindup, 4f);
            Assert.AreEqual(Reaper.State.SandWindup, reaper.Current, "his hourglass shaken");
            yield return Wait(0.2f);
            bool took = reaper.ReceiveHit(new DamageInfo { amount = 0.5f, point = reaperGo.transform.position + Vector3.up * 1.5f, kind = DamageKind.Arrow, source = player });
            Assert.IsTrue(took);
            Assert.AreEqual(Reaper.State.Stunned, reaper.Current, "the arrow in his hourglass stops him");
            yield return Wait(Reaper.SandWindupTime + Reaper.SandTime + 0.5f);
            Assert.AreEqual(0, SandFall.All.Count, "no sand falls");
            Assert.IsFalse(reaper.Waves.Live);
            Assert.That(Get("waveTimer"), Is.InRange(1.5f, ReaperLogic.WaveEvery(1)), "and the hall rests as after a wave");
        }

        /// <summary>(the user: "někdy dokonce oboje pošle přímo proti sobě. A to je fakt nehratelné") Under a fifth of his
        /// life what he lets loose comes one after the other: his stones are placed only once his sand, or his hands, are
        /// over and a breath has passed - their gap by where the hero stands then, however far he has run meanwhile; while
        /// his wave is in the hall his count to the next waits, he throws no hook and no scythe and turns no hourglass,
        /// and he begins no blow with his wave at the hero.</summary>
        [UnityTest]
        public IEnumerator UnderAFifth_HisStonesComeOnlyOnceHisSandOrHisHandsAreOver_TheirGapByWhereTheHeroStandsThen()
        {
            yield return Hall(-9f, true);
            health.Model.GrantInvulnerability(240f);   // (what is looked at is what he lets loose, not what it does)
            LifeTo(0.15f);
            yield return Until(() => reaper.Phase == 3 && reaper.Current == Reaper.State.Float, 8f);
            Assert.AreEqual(3, reaper.Phase, "under a fifth of his life");
            for (int turn = 0; turn < 2; turn++)
            {
                // (his own blows ready the moment the hall allows them; the great hourglass held)
                Set("hookTimer", 0f); Set("throwTimer", 0f); Set("glassTimer", 0f); Set("fadeTimer", 99f); Set("soulsTimer", 99f); Set("countdown", 999f);
                Set("fightOn", true); Set("waveTurn", turn); Set("waveTimer", 0f);
                bool sandFirst = turn == 0;
                yield return Until(() => sandFirst ? SandFall.All.Count > 0 : GraspingHand.All.Count > 0, 10f);
                float called = Time.time;
                Assert.AreEqual(sandFirst ? Reaper.Wave.SandThenStones : Reaper.Wave.HandsThenStones, reaper.LastWave, $"turn {turn}");
                Assert.AreEqual(0, Tombstone.All.Count, "no stone is placed while the first runs");
                float firstOver = sandFirst ? SandFall.All.Max(s => s.PoursAt) + SandFall.Lasts : GraspingHand.All.Max(h => h.BurstsAt) + GraspingHand.Lasts;
                if (sandFirst) Assert.AreEqual(Reaper.LastSandBeats, SandFall.All.Select(s => s.Beat).Distinct().Count(), "fewer beats as the first of two");
                // the hero runs off meanwhile, far from where he stood at the call
                float stoodAt = HeroX, himThen = reaperGo.transform.position.x, to = sandFirst ? 12f : -13f;
                bool placed = false, slowWas = true;
                float stonesSaid = -1f, heroWas = 0f, himWas = 0f, gapWas = 0f, widthWas = 0f, rows = 0f;
                var watch = new WaveWatch();
                Time.timeScale = 2f;
                yield return watch.Through(reaper.Waves, () => reaper.Current.ToString(), () => Get("waveTimer"),
                    () => ReaperHook.All.Count + ThrownScythe.All.Count, () => HeroX, () =>
                    {
                        float d = to - HeroX;
                        input.moveX = Mathf.Abs(d) > 0.4f ? Mathf.Sign(d) : 0f;
                        var now = reaper.Current;
                        if (now == Reaper.State.HookWindup || now == Reaper.State.ThrowWindup || now == Reaper.State.GlassWindup || now == Reaper.State.SoulsWindup)
                            watch.Fault($"he began {now} with his wave in the hall");
                        if (!placed && Tombstone.All.Count > 0)
                        {
                            placed = true;
                            slowWas = ReaperTime.Slowed;
                            stonesSaid = Time.time - called;
                            heroWas = HeroX; himWas = reaperGo.transform.position.x;
                            gapWas = GapOf(Tombstone.All.Where(s => s.Row == 0).Select(s => s.X), himWas, out widthWas);
                            rows = Tombstone.All.Select(s => s.Row).Distinct().Count();
                        }
                    }, 45f, "Float");
                Time.timeScale = 1f;
                input.moveX = 0f;
                Assert.IsEmpty(watch.Faults, $"turn {turn}: {watch}");
                Assert.IsTrue(placed, $"turn {turn}: his stones came");
                Assert.AreEqual(2f, rows, "in two rows");
                Assert.That(stonesSaid, Is.GreaterThanOrEqualTo(firstOver + ArenaWaves.Breather - 0.1f),
                            $"turn {turn}: the stones' first warning {stonesSaid:0.00} s after his call, what came before over at {firstOver:0.00} s");
                // (run through his sand, the hero is slowed a while after it: the stones wait for his own pace - their gap
                // has to be run to within its warning)
                Assert.IsFalse(slowWas, $"turn {turn}: his stones are placed only when time runs at its own pace for the hero");
                Assert.That(stonesSaid, Is.LessThanOrEqualTo(firstOver + ArenaWaves.Breather + 0.4f + (sandFirst ? SandFall.SlowFor : 0f)),
                            $"turn {turn}: and no later than a breath after (or his sand's slowness over)");
                Assert.That(Mathf.Abs(heroWas - stoodAt), Is.GreaterThan(6f), $"turn {turn}: he had run off meanwhile ({stoodAt:0.0} -> {heroWas:0.0})");
                Assert.That(widthWas, Is.GreaterThan(2f * Reaper.GapHalf - 0.01f), $"turn {turn}: a gap to run to");
                Assert.That(Mathf.Abs(gapWas - heroWas), Is.LessThanOrEqualTo(Reaper.GapReach + 0.8f),
                            $"turn {turn}: the gap ({gapWas:0.0}) is a run from where he stands now ({heroWas:0.0}), not from where he stood at the call ({stoodAt:0.0})");
                float stale = ReaperLogic.StoneGaps(2, stoodAt, Left, Right, himThen)[0];
                Assert.That(Mathf.Abs(gapWas - stale), Is.GreaterThan(4f), $"turn {turn}: placed at the call it would have been at {stale:0.0}");
                ClearWaves();
                foreach (var g in ReaperHook.All.ToArray()) Object.Destroy(g.gameObject);
                foreach (var g in ThrownScythe.All.ToArray()) Object.Destroy(g.gameObject);
                Hold();
                yield return Until(() => reaper.Current == Reaper.State.Float, 8f);
            }
        }

        /// <summary>
        /// (v0.249.0, the user: "chci skutecne modely aby to bylo jako u ostatnich") His hands and gravestones are the models
        /// his own model carries (TRELLIS; hidden there): three hands, five stones, never the same one beside it. A hand is
        /// as tall as the hero's jump is measured against and stands on the floor; a stone is as wide as it strikes and is
        /// driven into the floor as deep as its roots reach. And they are seen even when called while he himself is gone
        /// into the dark.
        /// </summary>
        [UnityTest]
        public IEnumerator HisHandsAndStones_AreHisModels_NeverTheSameBesideIt_SeenEvenWhileHeIsInTheDark()
        {
            yield return Hall(-8f, true);
            Assert.AreEqual(ReaperShapes.HandModelKinds, reaper.HandModels.Length, "his hands ride in his model");
            Assert.AreEqual(ReaperShapes.StoneModelKinds, reaper.StoneModels.Length, "his gravestones ride in his model");
            foreach (var m in reaper.HandModels.Concat(reaper.StoneModels))
            {
                Assert.IsFalse(m.template.gameObject.activeInHierarchy, m.template.name + " is not seen beside him");
                // (v0.249.0: the skull's eyes and the wheel cross's arms were too dull a red for the fitting script and
                // would have been black in the ink)
                var mesh = m.template.GetComponentInChildren<MeshFilter>(true).sharedMesh;
                Assert.AreEqual(2, mesh.subMeshCount, m.template.name + ": ink and crimson");
                Assert.That(mesh.GetIndexCount(1) / 3, Is.GreaterThanOrEqualTo(20u), m.template.name + ": its claws, or what is cut into it, crimson in the ink too");
            }
            // gone into the dark, his own body unseen: what his waves copy is seen all the same
            var show = typeof(Reaper).GetMethod("ShowBody", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            show.Invoke(reaper, new object[] { false });
            Renderer Model(Component c) => c.GetComponentsInChildren<Renderer>(true).First(r => !(r is LineRenderer));
            var hands = new List<GraspingHand>();
            var stones = new List<Tombstone>();
            for (int i = 0; i < 8; i++)
            {
                hands.Add(GraspingHand.Burst(4f + i * Reaper.HandSpacing, 0f, 0f, 0, reaperGo, reaper.CrimsonMaterial));
                float x = 4f + i * Reaper.StoneSpacing;
                stones.Add(Tombstone.Drop(x, Top, 0f, 0f, 0, ExecutionerShapes.Pick(x, Reaper.StoneSpacing, 0, reaper.StoneModels.Length), reaperGo, reaper.CrimsonMaterial));
            }
            show.Invoke(reaper, new object[] { true });
            Time.captureFramerate = 60;
            yield return Until(() => hands.All(h => h != null && h.Sprung && !h.Sinking && h.Top > ReaperShapes.HandTall * 0.8f), 3f);
            for (int i = 0; i < hands.Count; i++)
            {
                var h = hands[i];
                Assert.IsTrue(h.Modelled, "a hand of his model");
                var r = Model(h);
                Assert.IsTrue(r.enabled && r.gameObject.activeInHierarchy, r.name + " is seen");
                if (i > 0) Assert.AreNotEqual(Model(hands[i - 1]).name, r.name, "never the same hand beside it");
                var b = r.bounds;
                Assert.That(b.max.y, Is.InRange(ReaperShapes.HandTall * 0.8f, ReaperShapes.HandTall * 1.12f), r.name + ": as tall as the hand a jump clears");
                Assert.That(b.min.y, Is.InRange(-0.12f, 0.12f), r.name + ": its earth on the floor");
                Assert.That(b.size.x, Is.LessThanOrEqualTo(ReaperShapes.HandWidest * 1.06f + 0.2f), r.name + ": within its place in the wave");
            }
            Assert.That(hands.Select(h => Model(h).name).Distinct().Count(), Is.EqualTo(ReaperShapes.HandModelKinds), "every kind of hand among eight");
            yield return Until(() => stones.All(s => s != null && s.Now == Tombstone.Stage.Standing), 3f);
            for (int i = 0; i < stones.Count; i++)
            {
                var s = stones[i];
                Assert.IsTrue(s.Modelled, "a stone of his model");
                var r = Model(s);
                Assert.IsTrue(r.enabled && r.gameObject.activeInHierarchy, r.name + " is seen");
                Assert.AreEqual(reaper.StoneModels[s.Kind].template.name, r.name);
                if (i > 0) Assert.AreNotEqual(Model(stones[i - 1]).name, r.name, "never the same stone beside it");
                Assert.That(s.Tall, Is.InRange(1.5f, 2.1f), r.name + ": a gravestone's height at its strike's width");
                // (v0.249.1, the user: "Ty nahrobky levituji") each model says where the stone's own foot is - a fifth to
                // three tenths up, over its earth and roots; by 15 % of its height it stood on its earth
                Assert.That(s.Roots / s.Tall, Is.InRange(0.18f, 0.32f), r.name + ": its model's ground line is at the stone's foot");
                Assert.That(s.Roots, Is.GreaterThan(s.Tall * ReaperShapes.StoneRoots + 0.08f), r.name + ": deeper than the share guessed before");
                Assert.AreEqual(-s.DrivenIn, s.Bottom, 0.02f, r.name + ": driven in as deep as it says");
                Assert.That(s.DrivenIn, Is.InRange(s.Roots - 0.001f, s.Roots + Tombstone.HalfWidth * 0.16f), r.name + ": to the stone's foot, one that leans a little deeper");
                // (v0.249.1: 1.15-1.5 m of it over the floor, now that its earth and roots are all in it)
                Assert.That(r.bounds.max.y, Is.InRange(1.05f, 1.6f), r.name + ": it stands over the floor, a gravestone's height");
            }
            Assert.That(stones.Select(s => s.Kind).Distinct().Count(), Is.GreaterThanOrEqualTo(4), "nearly every kind of stone among eight");
        }

        /// <summary>
        /// (the Backlog: "hrdina, který stojí na 8 m a jen střílí, do minuty padne") A hero standing off and doing nothing but
        /// shoot is struck again and again: the Reaper's waves find him wherever he stands.
        /// </summary>
        [UnityTest]
        public IEnumerator AHeroStandingOffAndShooting_IsStruckAgainAndAgain()
        {
            yield return Hall(-8f, true);
            Set("hookTimer", 2f); Set("glassTimer", 6f); Set("fadeTimer", 4f); Set("soulsTimer", 8f); Set("throwTimer", 3f); Set("waveTimer", Reaper.WaveFirst);
            float taken = 0f; string kinds = "";
            int byWaves = 0;
            health.Model.Damaged += d => { taken += d.amount; kinds += d.kind + " "; if (d.kind == DamageKind.Crush) byWaves++; };
            health.Absorbed += () => kinds += "(scarf) ";
            hits = 0;
            // turned to face him, then still
            input.moveX = 1f;
            yield return null; yield return null;
            input.moveX = 0f;
            Time.timeScale = 2f;
            float start = Time.time, nextShot = 0f;
            float hisLife = reaper.Health.Current;
            int waves = 0; bool calling = false;
            while (health.IsAlive && reaper != null && !reaper.IsDead && Time.time - start < 60f)
            {
                if (Time.time - start >= nextShot) { input.cast = VeilForm.Bow; nextShot += 0.9f; }
                bool now = reaper.Current == Reaper.State.Call || reaper.Current == Reaper.State.Sand;
                if (now && !calling) waves++;
                calling = now;
                yield return null;
            }
            Time.timeScale = 1f;
            float lasted = Time.time - start;
            Debug.Log($"[standoff] hero {(health.IsAlive ? "stood" : "fell")} after {lasted:0.0} s, {hits} hits ({taken:0.00} of life: {kinds}), {waves} waves ({byWaves} blows of theirs), "
                      + $"caught {ReaperGrasp.Caught}, the Reaper lost {hisLife - (reaper != null ? reaper.Health.Current : 0f):0.0} of {Reaper.MaxHealth:0}");
            Assert.That(waves, Is.GreaterThan(0), "his waves came");
            Assert.That(!health.IsAlive, $"standing off and shooting he was struck {hits} times ({taken:0.00} of life) in {lasted:0.0} s and still stood");
        }
    }
}
