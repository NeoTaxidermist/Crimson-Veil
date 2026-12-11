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
    /// (v0.245.0, the Backlog: "Ent: kořeny jako běžící vlna a hřeben místo jednotlivých bodců; z koruny padají větve") The
    /// Ent's waves on the real hero: the low roots strike him standing - a jump clears them, a dash goes through them as
    /// they burst; the tall roots of its comb are lived through only in the gap; the boughs strike him standing or
    /// crouched, stepping from beat to beat he is never struck; its roots and its shaken crown let them loose across the
    /// whole hall, and a hero standing off and shooting is struck again and again.
    /// </summary>
    [Category("Hero")]
    public class EntWavesPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        const float Left = -19.55f, Right = 19.55f;
        GameObject root, player, entGo;
        ScriptedInput input;
        PlayerHealth health;
        PlayerController controller;
        Ent ent;
        int hits;

        void Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
        }

        /// <summary>A floor between two walls (open above, as its hall) and the hero at <paramref name="heroX"/>, with or
        /// without the Ent at 0 (all it does held).</summary>
        IEnumerator Hall(float heroX, bool withIt)
        {
            Time.timeScale = 1f;
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            yield return null;
            DormancyWatch.Enabled = false;
            root = new GameObject("EntWavesHall");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(42f, 1f, 4f));
            Box("wall left", new Vector3(-20.5f, 6f, 0f), new Vector3(1f, 12f, 4f));
            Box("wall right", new Vector3(20.5f, 6f, 0f), new Vector3(1f, 12f, 4f));
            var holder = new GameObject("Holder"); holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            controller = player.GetComponent<PlayerController>();
            controller.InputSource = input;
            player.transform.position = new Vector3(heroX, 0.05f, 0f);
            if (withIt)
            {
                entGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Ent.prefab"), holder.transform);
                entGo.transform.position = Vector3.zero;
                entGo.transform.SetParent(null, true);
            }
            player.transform.SetParent(null, true);
            Object.Destroy(holder);
            Time.maximumDeltaTime = 1f / 30f;
            player.SetActive(true);
            if (entGo != null)
            {
                entGo.SetActive(true);
                ent = entGo.GetComponent<Ent>();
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

        /// <summary>All it does held (what is looked at is its waves).</summary>
        void Hold() { foreach (var t in new[] { "rootsTimer", "sweepTimer", "summonTimer", "nooseTimer" }) Set(t, 99f); }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            DormancyWatch.Enabled = true;
            if (player != null) Object.Destroy(player);
            if (root != null) Object.Destroy(root);
            foreach (var e in Object.FindObjectsByType<Ent>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
            foreach (var g in Object.FindObjectsByType<RootSurge>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<FallingBough>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<RootSpike>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<HangedMan>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<DroppedNoose>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        float HeroX => player.transform.position.x;

        void Set(string field, object value) =>
            typeof(Ent).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(ent, value);

        /// <summary>The time a bough takes from 8.7 m to the floor.</summary>
        static float Fall => FallingBough.FallTime(8.7f);

        [UnityTest]
        public IEnumerator TheLowRoots_StrikeAStandingHero_AJumpClearsThem_ADashGoesThroughThemAsTheyBurst()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            RootSurge.Burst(HeroX, 0f, 0f, false, 0, null, null);
            yield return Wait(ArenaWaves.Warning + 0.25f);
            Assert.AreEqual(1, hits, "bursting under him, they strike him");

            yield return Wait(1.2f);
            hits = 0;
            RootSurge.Burst(HeroX, 0f, 0f, false, 0, null, null);
            yield return Wait(ArenaWaves.Warning - 0.2f);
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.6f);
            input.jumpHeld = false;
            yield return Wait(0.6f);
            Assert.AreEqual(0, hits, "jumped, they burst up under him");

            // turned to the right, a clump bursting just ahead: dashed into as it bursts
            yield return Wait(0.6f);
            input.moveX = 0.01f;
            yield return Wait(0.2f);
            input.moveX = 0f;
            hits = 0;
            int dodged = health.DashDodges;
            var ahead = RootSurge.Burst(HeroX + 1.0f, 0f, 0f, false, 0, null, null);
            yield return Until(() => ahead.Sprung, ArenaWaves.Warning + 0.2f);
            input.dash = true;
            yield return Wait(0.5f);
            Assert.That(HeroX, Is.GreaterThan(ahead.X), "he dashed through them");
            Assert.AreEqual(0, hits, "dashing as they burst, they do not strike him");
            Assert.That(health.DashDodges, Is.GreaterThan(dodged), "the dash slipped through them, not round them");
        }

        /// <summary>The tall roots strike him standing, crouched, even jumping as they burst; its combs with their gaps a
        /// step apart are lived through running from gap to gap, and staying in the first he is struck by the next.</summary>
        [UnityTest]
        public IEnumerator TheTallRoots_StrikeHimStandingCrouchedOrJumping_TheCombsAreLivedThroughFromGapToGap()
        {
            yield return Hall(-8f, false);
            Time.captureFramerate = 60;
            RootSurge.Burst(HeroX, 0f, 0f, true, 0, null, null);
            yield return Wait(RootSurge.WarningFor(true) + 0.25f);
            Assert.AreEqual(1, hits, "standing, they strike him");

            yield return Wait(1.6f);
            hits = 0;
            input.aimY = -1f;   // (down held: crouched)
            yield return Wait(0.2f);
            Assert.IsTrue(controller.IsLow, "crouched");
            RootSurge.Burst(HeroX, 0f, 0f, true, 0, null, null);
            yield return Wait(RootSurge.WarningFor(true) + 0.25f);
            Assert.AreEqual(1, hits, "crouched, they still strike him");
            input.aimY = 0f;

            yield return Wait(1.6f);
            hits = 0;
            RootSurge.Burst(HeroX, 0f, 0f, true, 0, null, null);
            yield return Wait(RootSurge.WarningFor(true) - 0.2f);
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.6f);
            input.jumpHeld = false;
            yield return Wait(0.6f);
            Assert.AreEqual(1, hits, "a jump does not clear them");

            // its combs, the gaps a step apart: running from gap to gap he is never struck
            foreach (var g in RootSurge.All.ToArray()) Object.Destroy(g.gameObject);
            yield return Wait(1.6f);
            hits = 0;
            const float it = 6f;
            var gaps = EntLogic.CombGaps(2, HeroX, Left, Right, it);
            var roots = new List<RootSurge>();
            for (int row = 0; row < gaps.Length; row++)
                foreach (var c in ArenaWaves.Comb(Left, Right, Ent.CombSpacing, gaps[row], Ent.GapHalf, row * Ent.RowEvery))
                    roots.Add(RootSurge.Burst(c.x, 0f, c.delay, true, row, null, null));
            int aim = 0;
            float clearAt = -1f, end = Time.time + gaps.Length * Ent.RowEvery + RootSurge.WarningFor(true) + 0.6f;
            while (Time.time < end)
            {
                // on to the next gap once the comb he is in has burst and stood and strikes no more
                if (aim < gaps.Length - 1)
                {
                    if (clearAt < 0f && roots.Where(r => r != null && r.Row == aim).All(r => r.Sprung)) clearAt = Time.time + RootSurge.StrikesFor(true) + 0.03f;
                    if (clearAt >= 0f && Time.time >= clearAt) { aim++; clearAt = -1f; }
                }
                float d = gaps[aim] - HeroX;
                input.moveX = Mathf.Abs(d) > 0.3f ? Mathf.Sign(d) : 0f;
                yield return null;
            }
            input.moveX = 0f;
            Assert.AreEqual(0, hits, $"running from gap to gap ({string.Join(" -> ", gaps.Select(g => g.ToString("0.0")))}) he was never struck");

            // the same again from where he stands now, but he stays in the first gap
            foreach (var g in RootSurge.All.ToArray()) Object.Destroy(g.gameObject);
            yield return Wait(1f);
            var again = EntLogic.CombGaps(2, HeroX, Left, Right, it);
            float stop = Time.time + 3f;
            while (Time.time < stop && Mathf.Abs(again[0] - HeroX) > 0.3f) { input.moveX = Mathf.Sign(again[0] - HeroX); yield return null; }
            input.moveX = 0f;
            yield return Wait(0.5f);
            hits = 0;
            for (int row = 0; row < again.Length; row++)
                foreach (var c in ArenaWaves.Comb(Left, Right, Ent.CombSpacing, again[row], Ent.GapHalf, row * Ent.RowEvery))
                    RootSurge.Burst(c.x, 0f, c.delay, true, row, null, null);
            yield return Wait(RootSurge.WarningFor(true) + 0.2f);
            Assert.AreEqual(0, hits, "in the first gap the first comb misses him");
            yield return Wait(Ent.RowEvery);
            Assert.That(hits, Is.GreaterThanOrEqualTo(1), "staying there, the next comb strikes him");
        }

        /// <summary>A bough strikes him standing or crouched, not one beside him; its beats are lived through stepping to
        /// where the last ones fell, and standing still he is struck.</summary>
        [UnityTest]
        public IEnumerator TheBoughs_StrikeHimStandingOrCrouched_SteppingFromBeatToBeatHeIsNeverStruck()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            FallingBough.Drop(HeroX, 8.7f, 0f, 0f, 0, null, null);
            yield return Wait(ArenaWaves.Warning + Fall + 0.15f);
            Assert.AreEqual(1, hits, "it comes down on his head");

            yield return Wait(1f);
            hits = 0;
            input.aimY = -1f;
            yield return Wait(0.2f);
            Assert.IsTrue(controller.IsLow, "crouched");
            FallingBough.Drop(HeroX, 8.7f, 0f, 0f, 0, null, null);
            yield return Wait(ArenaWaves.Warning + Fall + 0.15f);
            Assert.AreEqual(1, hits, "crouched, it still comes down on him");
            input.aimY = 0f;

            yield return Wait(1f);
            hits = 0;
            var beside = FallingBough.Drop(HeroX + FallingBough.HalfWidth + 0.5f, 8.7f, 0f, 0f, 0, null, null);
            yield return Wait(ArenaWaves.Warning + Fall + 0.05f);
            Assert.AreEqual(FallingBough.Stage.Landed, beside.Now, "it fell to the floor");
            Assert.AreEqual(0, hits, "one beside him misses him");

            // its beats: he steps to where the last ones fell as they land
            yield return Wait(1f);
            hits = 0;
            var cells = ArenaWaves.Alternate(Left, Right, Ent.BoughSpacing, Ent.BoughBeat, Ent.RagingBoughBeats);
            var boughs = cells.Select(c => FallingBough.Drop(c.x, 8.7f, 0f, c.delay, Mathf.RoundToInt(c.delay / Ent.BoughBeat), null, null)).ToList();
            float end = Time.time + Ent.RagingBoughBeats * Ent.BoughBeat + ArenaWaves.Warning + Fall + 0.5f;
            while (Time.time < end)
            {
                // the next beat to come; once the one before it has all landed, to the nearest of where it fell
                int next = boughs.Where(b => b != null && b.Now != FallingBough.Stage.Landed).Select(b => b.Beat).DefaultIfEmpty(99).Min();
                bool lastDown = next == 0 || boughs.Where(b => b != null && b.Beat == next - 1).All(b => b.Now == FallingBough.Stage.Landed);
                int set = next == 0 ? 1 : next - 1;
                float target = cells.Where(c => Mathf.RoundToInt(c.delay / Ent.BoughBeat) % 2 == set % 2).Select(c => c.x).OrderBy(x => Mathf.Abs(x - HeroX)).First();
                float d = target - HeroX;
                input.moveX = lastDown && Mathf.Abs(d) > 0.2f ? Mathf.Sign(d) : 0f;
                yield return null;
            }
            input.moveX = 0f;
            Assert.AreEqual(0, hits, "stepping from beat to beat he was never struck");

            // standing still through them, he is
            foreach (var b in FallingBough.All.ToArray()) Object.Destroy(b.gameObject);
            yield return Wait(0.5f);
            hits = 0;
            foreach (var c in ArenaWaves.Alternate(Left, Right, Ent.BoughSpacing, Ent.BoughBeat, Ent.BoughBeats))
                FallingBough.Drop(c.x, 8.7f, 0f, c.delay, Mathf.RoundToInt(c.delay / Ent.BoughBeat), null, null);
            yield return Wait(Ent.BoughBeats * Ent.BoughBeat + ArenaWaves.Warning + Fall + 0.3f);
            Assert.That(hits, Is.GreaterThanOrEqualTo(1), "standing still, a bough comes down on him");
        }

        /// <summary>Its arms driven into the earth: a great root where they went in, low roots running out from it to both
        /// walls, none under itself, and its bark turns no blow meanwhile; next a comb of tall roots with its gap away
        /// from the hero; next its crown shaken and boughs down over the whole hall in beats.</summary>
        [UnityTest]
        public IEnumerator ItsRoots_RunTheLengthOfTheHall_ThenItsComb_ThenItsShakenCrownsBoughs()
        {
            yield return Hall(-9f, true);
            health.Model.GrantInvulnerability(60f);   // (what is looked at is the waves, not what strikes meanwhile)
            yield return Wait(0.3f);
            Set("fightOn", true); Set("waveTurn", 0); Set("rootsTimer", 0f);
            yield return Until(() => ent.Current == Ent.State.Roots, 3f);
            Assert.AreEqual(Ent.State.Roots, ent.Current, "its arms driven into the earth");
            yield return Wait(0.3f);
            Assert.AreEqual(Ent.Wave.Run, ent.LastWave);
            float x = entGo.transform.position.x;
            Assert.AreEqual(x - Ent.BiteAhead, ent.LastBite, 0.3f, "before it, toward the hero");
            Assert.AreEqual(1, RootSpike.All.Count, "a great root where its arms went in");
            Assert.AreEqual(ent.LastBite, RootSpike.All[0].X, 0.01f);
            var run = RootSurge.All.ToArray();
            Assert.That(run.Length, Is.GreaterThan(35), "low roots the length of the hall");
            Assert.That(run.All(r => !r.Tall));
            Assert.That(run.Min(r => r.X), Is.LessThan(-18f)); Assert.That(run.Max(r => r.X), Is.GreaterThan(18f));
            Assert.That(run.All(r => Mathf.Abs(r.X - x) >= Ent.RootClear + RootSurge.LowHalf - 0.01f), "none up through its own feet");
            var near = run.OrderBy(r => Mathf.Abs(r.X - ent.LastBite)).First();
            var far = run.OrderBy(r => Mathf.Abs(r.X - ent.LastBite)).Last();
            Assert.That(near.BurstsAt, Is.LessThan(far.BurstsAt - 1f), "they run out from where its arms went in");
            var share = typeof(Ent).GetMethod("DamageMultiplier", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            float open = (float)share.Invoke(ent, new object[] { new DamageInfo { amount = 1f, point = entGo.transform.position + new Vector3(-1f, 1.5f, 0f) } });
            Assert.AreEqual(Ent.BackShare, open, 1e-4f, "its arms in the earth, its bark turns nothing");

            // the next: a comb of tall roots
            yield return Until(() => ent.Current == Ent.State.Walk, 4f);
            foreach (var g in RootSurge.All.ToArray()) Object.Destroy(g.gameObject);
            Hold(); Set("rootsTimer", 0f);
            yield return Until(() => ent.Current == Ent.State.Roots, 3f);
            yield return Wait(0.3f);
            Assert.AreEqual(Ent.Wave.Comb, ent.LastWave);
            var comb = RootSurge.All.ToArray();
            Assert.That(comb.Length, Is.GreaterThan(20), "tall roots the length of the hall");
            Assert.That(comb.All(r => r.Tall && r.Row == 0), "one comb while it is whole");
            Assert.That(comb.Any(r => Mathf.Abs(r.X - HeroX) < 0.7f), "the gap is not where he stands");
            var xs = comb.Select(r => r.X).OrderBy(v => v).ToArray();
            float widest = 0f;
            for (int i = 1; i < xs.Length; i++)
                if (!(xs[i - 1] < x && xs[i] > x)) widest = Mathf.Max(widest, xs[i] - xs[i - 1]);
            Assert.That(widest, Is.GreaterThan(2f * Ent.GapHalf - 0.01f), "but a gap he can run to");

            // the next: its crown shaken, boughs from above
            yield return Until(() => ent.Current == Ent.State.Walk, 4f);
            foreach (var g in RootSurge.All.ToArray()) Object.Destroy(g.gameObject);
            Hold(); Set("rootsTimer", 0f);
            yield return Until(() => ent.Current == Ent.State.ShakeWindup, 3f);
            Assert.AreEqual(Ent.State.ShakeWindup, ent.Current, "the boughs next: its crown is shaken");
            yield return Until(() => ent.Current == Ent.State.Shake, 2f);
            yield return Wait(0.3f);
            Assert.AreEqual(Ent.Wave.Boughs, ent.LastWave);
            Assert.AreEqual(0, RootSpike.All.Count, "no great root for the boughs");
            var boughs = FallingBough.All.ToArray();
            Assert.That(boughs.Length, Is.GreaterThan(30), "boughs the length of the hall");
            Assert.That(boughs.Select(b => b.Beat).Distinct().Count(), Is.EqualTo(Ent.BoughBeats), "in its beats");
            Assert.That(boughs.All(b => Mathf.Abs(b.X - x) >= Ent.BoughClear + FallingBough.HalfWidth - 0.01f), "none on its own crown");
            Assert.That(boughs.Min(b => b.X), Is.LessThan(-17f)); Assert.That(boughs.Max(b => b.X), Is.GreaterThan(17f));
            open = (float)share.Invoke(ent, new object[] { new DamageInfo { amount = 1f, point = entGo.transform.position + new Vector3(-1f, 1.5f, 0f) } });
            Assert.AreEqual(Ent.BackShare, open, 1e-4f, "shaking its crown, it is open too");
        }

        /// <summary>Under half its life its running roots come back from the walls.</summary>
        [UnityTest]
        public IEnumerator UnderHalf_ItsRunningRootsComeBackFromTheWalls()
        {
            yield return Hall(-9f, true);
            health.Model.GrantInvulnerability(60f);
            ent.Health.TryDamage(new DamageInfo { amount = Ent.MaxHealth * 0.55f });
            yield return Until(() => ent.Phase == 2 && ent.Current == Ent.State.Walk, 4f);
            Assert.AreEqual(2, ent.Phase);
            Hold();
            Set("fightOn", true); Set("waveTurn", 0); Set("rootsTimer", 0f);
            yield return Until(() => ent.Current == Ent.State.Roots, 3f);
            yield return Wait(0.3f);
            Assert.AreEqual(Ent.Wave.RunAndBack, ent.LastWave);
            var out_ = RootSurge.All.Where(r => r.Row == 0).ToArray();
            var back = RootSurge.All.Where(r => r.Row == 1).ToArray();
            Assert.That(back.Length, Is.GreaterThan(30), "and back again");
            foreach (var b in back)
            {
                var o = out_.FirstOrDefault(r => Mathf.Abs(r.X - b.X) < 0.01f);
                if (o != null) Assert.That(b.BurstsAt - o.BurstsAt, Is.GreaterThanOrEqualTo(Ent.EchoPause - 0.01f), $"at {b.X:0.0} not too soon after it went by");
            }
        }

        /// <summary>Felled as its roots run, its wave dies with it: nothing it called strikes the hero after it.</summary>
        [UnityTest]
        public IEnumerator FelledAsItsRootsRun_NothingStrikesAfterIt()
        {
            yield return Hall(-12f, true);
            yield return Wait(0.3f);
            Set("fightOn", true); Set("waveTurn", 0); Set("rootsTimer", 0f);
            yield return Until(() => ent.Current == Ent.State.Roots, 3f);
            yield return Wait(0.2f);
            Assert.That(RootSurge.All.Count, Is.GreaterThan(0), "its roots called");
            hits = 0;
            ent.Kill();
            yield return Wait(3f);
            Assert.AreEqual(0, RootSurge.All.Count(r => !r.Sprung), "none burst after it");
            Assert.AreEqual(0, hits, "nothing struck the hero after the Ent fell");
        }

        /// <summary>
        /// (the Backlog: "hrdina, který stojí na 8 m a jen střílí, do minuty padne") A hero standing off and doing nothing but
        /// shoot is struck again and again: its waves find him wherever he stands.
        /// </summary>
        [UnityTest]
        public IEnumerator AHeroStandingOffAndShooting_IsStruckAgainAndAgain()
        {
            yield return Hall(-8f, true);
            Set("rootsTimer", Ent.WaveFirst); Set("sweepTimer", 0f); Set("summonTimer", 3f); Set("nooseTimer", 5f);
            float taken = 0f; string kinds = "";
            health.Model.Damaged += d => { taken += d.amount; kinds += d.kind + " "; };
            health.Absorbed += () => kinds += "(scarf) ";
            hits = 0;
            // turned to face it, then still
            input.moveX = 1f;
            yield return null; yield return null;
            input.moveX = 0f;
            Time.timeScale = 2f;
            float start = Time.time, nextShot = 0f;
            float itsLife = ent.Health.Current;
            int waves = 0; bool waving = false;
            while (health.IsAlive && ent != null && !ent.IsDead && Time.time - start < 60f)
            {
                if (Time.time - start >= nextShot) { input.cast = VeilForm.Bow; nextShot += 0.9f; }
                bool now = ent.Current == Ent.State.Roots || ent.Current == Ent.State.Shake;
                if (now && !waving) waves++;
                waving = now;
                yield return null;
            }
            Time.timeScale = 1f;
            float lasted = Time.time - start;
            Debug.Log($"[standoff] hero {(health.IsAlive ? "stood" : "fell")} after {lasted:0.0} s, {hits} hits ({taken:0.00} of life: {kinds}), {waves} waves, "
                      + $"the Ent lost {itsLife - (ent != null ? ent.Health.Current : 0f):0.0} of {Ent.MaxHealth:0}");
            Assert.That(waves, Is.GreaterThan(0), "its waves came");
            Assert.That(!health.IsAlive, $"standing off and shooting he was struck {hits} times ({taken:0.00} of life) in {lasted:0.0} s and still stood");
        }

        float Get(string field) =>
            (float)typeof(Ent).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(ent);

        /// <summary>(v0.247.0, the user: "někdy dokonce oboje pošle přímo proti sobě. A to je fakt nehratelné") Torn from the
        /// earth, what it lets loose comes one after the other: its running roots say so only once its thickets have
        /// sunk, and only once its boughs lie on the floor - never roots underfoot and boughs overhead together; each row
        /// of thickets shows as the one before strikes no more; while its wave is in the hall its count to the next
        /// waits, no noose comes down on the hero, and it begins nothing else with its wave at him.</summary>
        [UnityTest]
        public IEnumerator TornFromTheEarth_ItsRootsComeOnlyOnceItsThicketsOrItsBoughsAreDown_AndNothingElseOfItsMeanwhile()
        {
            yield return Hall(-9f, true);
            health.Model.GrantInvulnerability(180f);   // (what is looked at is what it lets loose, not what it does)
            ent.Health.TryDamage(new DamageInfo { amount = ent.Health.Current - Ent.MaxHealth * 0.15f });
            yield return Until(() => ent.Phase == 3 && ent.Current == Ent.State.Walk, 8f);
            Assert.AreEqual(3, ent.Phase, "torn from the earth");
            for (int turn = 0; turn < 2; turn++)
            {
                Set("sweepTimer", 99f); Set("summonTimer", 99f); Set("nooseTimer", 0f);
                Set("fightOn", true); Set("waveTurn", turn); Set("rootsTimer", 0f);
                yield return Until(() => RootSurge.All.Any(r => !r.Tall) && (turn == 0 ? RootSurge.All.Any(r => r.Tall) : FallingBough.All.Count > 0), 8f);
                float firstOver, runSays = RootSurge.All.Where(r => !r.Tall).Min(r => r.BurstsAt) - RootSurge.WarningFor(false);
                if (turn == 0)
                {
                    Assert.AreEqual(Ent.Wave.CombThenRun, ent.LastWave);
                    firstOver = RootSurge.All.Where(r => r.Tall).Max(r => r.BurstsAt) + RootSurge.Lasts(true);
                    float row0 = RootSurge.All.Where(r => r.Tall && r.Row == 0).Max(r => r.BurstsAt), row1 = RootSurge.All.Where(r => r.Tall && r.Row == 1).Min(r => r.BurstsAt);
                    Assert.That(row1 - RootSurge.WarningFor(true), Is.GreaterThanOrEqualTo(row0 + RootSurge.StrikesFor(true) - 0.01f), "its second row of thickets shows only once the first strikes no more");
                }
                else
                {
                    Assert.AreEqual(Ent.Wave.BoughsThenRun, ent.LastWave);
                    firstOver = FallingBough.All.Max(b => b.LandsBy(0f)) + FallingBough.Lie;
                }
                Assert.That(runSays, Is.GreaterThanOrEqualTo(firstOver + ArenaWaves.Breather - 0.01f),
                            $"turn {turn}: its running roots' first warning {runSays:0.00} s after its call, what came before over at {firstOver:0.00} s");
                var watch = new WaveWatch();
                Time.timeScale = 2f;
                yield return watch.Through(ent.Waves, () => ent.Current.ToString(), () => Get("rootsTimer"), () => DroppedNoose.All.Count, () => HeroX);
                Time.timeScale = 1f;
                Assert.IsEmpty(watch.Faults, $"turn {turn}: {watch}");
                foreach (var g in RootSurge.All.ToArray()) Object.Destroy(g.gameObject);
                foreach (var g in FallingBough.All.ToArray()) Object.Destroy(g.gameObject);
                foreach (var g in DroppedNoose.All.ToArray()) Object.Destroy(g.gameObject);
                Set("nooseTimer", 99f);
                yield return Until(() => ent.Current == Ent.State.Walk, 6f);
            }
        }
    }
}
