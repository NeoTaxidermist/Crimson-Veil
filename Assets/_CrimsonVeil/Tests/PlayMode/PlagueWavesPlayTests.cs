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
    /// (v0.239.0, the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd." -
    /// "teď víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane") The Plague Doctor's waves on the
    /// real hero: each strikes a hero who stands, and each has its answer in a move - his rats are jumped or dashed
    /// through, his crows crouched under, his tide stepped out of into the clear strip - and his call lets them loose.
    /// </summary>
    [Category("Hero")]
    public class PlagueWavesPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, docGo;
        ScriptedInput input;
        PlayerHealth health;
        PlayerController controller;
        PlagueDoctor doc;
        int hits;

        void Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
        }

        /// <summary>A floor between two walls (the hall 39 m wide) and the hero at <paramref name="heroX"/>, with or
        /// without the doctor at 0.</summary>
        IEnumerator Hall(float heroX, bool withDoctor)
        {
            Time.timeScale = 1f;
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            yield return null;
            DormancyWatch.Enabled = false;
            root = new GameObject("PlagueHall");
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
            if (withDoctor)
            {
                docGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "PlagueDoctor.prefab"), holder.transform);
                docGo.transform.position = Vector3.zero;
                docGo.transform.SetParent(null, true);
            }
            player.transform.SetParent(null, true);
            Object.Destroy(holder);
            Time.maximumDeltaTime = 1f / 30f;
            player.SetActive(true);
            if (docGo != null)
            {
                docGo.SetActive(true);
                doc = docGo.GetComponent<PlagueDoctor>();
                // (only his waves: the rest of what he does held back)
                foreach (var f in new[] { "caneTimer", "miasmaTimer", "vialTimer", "vanishTimer", "crowTimer", "hopTimer" }) Set(f, 99f);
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

        void Set(string field, object value) =>
            typeof(PlagueDoctor).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(doc, value);

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            DormancyWatch.Enabled = true;
            if (player != null) Object.Destroy(player);
            if (docGo != null) Object.Destroy(docGo);
            if (root != null) Object.Destroy(root);
            foreach (var g in Object.FindObjectsByType<RatRun>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<CrowSweep>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<MiasmaTide>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<MiasmaCloud>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<CrowSwarm>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        float HeroX => player.transform.position.x;

        /// <summary>The top of the hero's body over the floor (crouched: low).</summary>
        float HeroTop => player.GetComponent<CharacterController>().bounds.max.y;

        [UnityTest]
        public IEnumerator TheRats_BiteAStandingHero_AndAJumpClearsThem()
        {
            yield return Hall(3f, false);
            Time.captureFramerate = 60;
            var run = RatRun.Loose(0f, 19f, 0f, 0f, null, null);
            yield return Until(() => run == null || run.X - RatRun.HalfLength > HeroX + 1f, 4f);
            Assert.AreEqual(1, hits, "standing in their way, the rats bite him");

            // the next pack: jumped as it comes
            yield return Wait(1f);
            controller.Teleport(new Vector3(3f, 0.05f, 0f));
            yield return Wait(0.4f);
            hits = 0;
            run = RatRun.Loose(0f, 19f, 0f, 0f, null, null);
            yield return Until(() => run.Running && run.X + RatRun.HalfLength > HeroX - 1.4f, 3f);
            input.jump = true; input.jumpHeld = true;
            yield return Until(() => run == null || run.X - RatRun.HalfLength > HeroX + 1f, 2f);
            input.jumpHeld = false;
            yield return Wait(0.6f);
            Assert.AreEqual(0, hits, "jumped, they run on under him");
        }

        /// <summary>(v0.240.0) His rats are his model's - TRELLIS's rat on Meshy's bones - and run on their own legs: a
        /// foot swings through its stride and the tail lashes, about the rat itself (not just carried along).</summary>
        [UnityTest]
        public IEnumerator HisRats_RunOnTheirOwnLegs()
        {
            yield return Hall(-15f, true);
            Set("waveTimer", 99f);
            Assert.IsNotNull(doc.RatPrefab, "his prefab carries his rat");
            Time.captureFramerate = 60;
            var run = RatRun.Loose(0f, 19f, 0f, 0f, docGo, null, doc.RatPrefab.transform);
            yield return Until(() => run.Running, 2f);
            yield return Wait(0.1f);
            var rat = run.Rats[2];
            var gait = rat.GetComponent<RatGait>();
            Assert.IsTrue(gait != null && gait.Rigged, "moved by its bones");
            Assert.IsNotNull(rat.GetComponentInChildren<SkinnedMeshRenderer>(), "the model, not plain shapes");
            var foot = rat.GetComponentsInChildren<Transform>().First(t => t.name == "Leg.FL.4");
            var tip = rat.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Tail.")).OrderBy(t => t.name.Length).ThenBy(t => t.name).Last();
            float footLo = 9f, footHi = -9f, tipLo = 9f, tipHi = -9f;
            for (float end = Time.time + 0.5f; Time.time < end && run != null;)
            {
                yield return null;
                Vector3 f = rat.InverseTransformPoint(foot.position), t = rat.InverseTransformPoint(tip.position);
                footLo = Mathf.Min(footLo, f.x); footHi = Mathf.Max(footHi, f.x);
                tipLo = Mathf.Min(tipLo, t.z); tipHi = Mathf.Max(tipHi, t.z);
            }
            Debug.Log($"[ratgait] foot swings {footHi - footLo:0.000} m along it, the tail tip {tipHi - tipLo:0.000} m to its sides");
            Assert.Greater(footHi - footLo, 0.06f, "a front foot reaches forward and back through its stride");
            Assert.Greater(tipHi - tipLo, 0.02f, "the tail lashes");
        }

        [UnityTest]
        public IEnumerator TheRats_AreDashedThrough()
        {
            yield return Hall(3f, false);
            Time.captureFramerate = 60;
            input.moveX = -1f;   // (turned to face them)
            yield return null; yield return null;
            input.moveX = 0f;
            yield return Wait(0.2f);
            var run = RatRun.Loose(0f, 19f, 0f, 0f, null, null);
            yield return Until(() => run.Running && run.X + RatRun.HalfLength > HeroX - 1.2f, 3f);
            input.dash = true;
            yield return Wait(0.8f);
            Assert.AreEqual(0, hits, "the dash slips through the pack");
            Assert.That(health.DashDodges, Is.GreaterThan(0), "through them, not round them");
        }

        [UnityTest]
        public IEnumerator TheCrows_StrikeAStandingHero_ButPassOverACrouchingOne()
        {
            yield return Hall(2f, false);
            Time.captureFramerate = 60;
            var row = CrowSweep.Send(-19f, 19f, 0f, 0f, null, null, null, null);
            Assert.That(HeroTop, Is.GreaterThan(CrowSweep.Low), "standing, his head is in their way");
            yield return Until(() => row == null || row.X - CrowSweep.HalfLength > HeroX + 1f, 6f);
            Assert.AreEqual(1, hits, "the row sweeps into him");

            yield return Wait(0.6f);
            controller.Teleport(new Vector3(2f, 0.05f, 0f));
            hits = 0;
            input.aimY = -1f;   // (down held: crouched)
            yield return Wait(0.3f);
            Assert.That(HeroTop, Is.LessThan(CrowSweep.Low), "crouched, he is under their way");
            row = CrowSweep.Send(-19f, 19f, 0f, 0f, null, null, null, null);
            yield return Until(() => row == null || row.X - CrowSweep.HalfLength > HeroX + 1f, 6f);
            Assert.AreEqual(0, hits, "crouched, they sweep over him");
        }

        [UnityTest]
        public IEnumerator TheTide_WellsUpInAlternateStrips_TheClearOneIsSafe_UntilItsTurn()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            var cells = ArenaWaves.Alternate(-19f, 19f, PlagueDoctor.TideSpacing, PlagueDoctor.TideBeat, 2);
            foreach (var c in cells) MiasmaTide.Rise(c.x, PlagueDoctor.TideSpacing * 0.5f, 0f, c.delay, PlagueDoctor.TideStand, null, null);
            // in the middle of a strip of the second beat: clear while the first wells up
            float second = cells.Where(c => c.delay > 0f).Select(c => c.x).OrderBy(x => Mathf.Abs(x)).First();
            controller.Teleport(new Vector3(second, 0.05f, 0f));
            yield return Wait(ArenaWaves.Warning + 0.6f);
            Assert.That(MiasmaTide.All.Any(m => m.Up), "the first strips have welled up");
            Assert.IsFalse(MiasmaTide.All.Any(m => m.Up && Mathf.Abs(m.X - HeroX) < m.HalfWidth), "but not his");
            Assert.AreEqual(0, hits, "in the clear strip he is not stung");
            Assert.AreEqual(1f, controller.Motor.Pace, 1e-3f, "nor slowed");
            // staying put, his strip wells up in its turn
            yield return Wait(PlagueDoctor.TideBeat);
            Assert.IsTrue(MiasmaTide.All.Any(m => m.Up && Mathf.Abs(m.X - HeroX) < m.HalfWidth), "now his own strip");
            Assert.That(hits, Is.GreaterThan(0), "and it stings him");
            Assert.That(controller.Motor.Pace, Is.LessThan(1f), "and slows him");
        }

        [UnityTest]
        public IEnumerator HisCall_LetsLooseRatsToBothWalls_ThenCrowsFromBehindHim_ThenHisTide()
        {
            yield return Hall(8f, true);
            health.Model.GrantInvulnerability(60f);   // (what is looked at is the waves, not what they do)
            Set("fightOn", true); Set("waveTimer", 0f);
            yield return Until(() => doc.Current == PlagueDoctor.State.Call, 2f);
            Assert.AreEqual(PlagueDoctor.State.Call, doc.Current, "he calls");
            yield return Wait(PlagueDoctor.CallAt + 0.1f);
            Assert.AreEqual(PlagueDoctor.Wave.Rats, doc.LastWave);
            Assert.AreEqual(2, RatRun.All.Count, "a pack out from under his coat to each wall");
            Assert.That(RatRun.All.Select(r => r.Dir).OrderBy(d => d).ToArray(), Is.EqualTo(new[] { -1, 1 }));

            yield return Until(() => doc.Current != PlagueDoctor.State.Call, 2f);
            Set("waveTimer", 0f);
            yield return Until(() => CrowSweep.All.Count > 0, 3f);
            Assert.AreEqual(PlagueDoctor.Wave.Crows, doc.LastWave);
            Assert.AreEqual(1, CrowSweep.All.Count, "a row of crows");
            Assert.AreEqual(1, CrowSweep.All[0].Dir, "gathered at the wall behind him, sweeping on towards the hero");

            // the hall drowned: his tide by turns with rats-then-crows
            yield return Until(() => doc.Current != PlagueDoctor.State.Call, 2f);
            doc.Health.TryDamage(new DamageInfo { amount = doc.Health.Current - PlagueDoctor.MaxHealth * 0.15f });
            yield return Until(() => doc.Phase == 3 && doc.Current == PlagueDoctor.State.Walk, 4f);
            Set("waveTurn", 1); Set("waveTimer", 0f);
            yield return Until(() => MiasmaTide.All.Count > 0, 3f);
            Assert.AreEqual(PlagueDoctor.Wave.Tide, doc.LastWave);
            Assert.That(MiasmaTide.All.Count, Is.GreaterThan(8), "strips over the whole hall, beat after beat");
        }

        [UnityTest]
        public IEnumerator FelledAsHeCalls_HisPlagueStrikesNoOneAfterHim()
        {
            yield return Hall(6f, true);
            Set("fightOn", true); Set("waveTimer", 0f);
            yield return Until(() => RatRun.All.Count > 0, 3f);
            Assert.That(RatRun.All.Count, Is.GreaterThan(0), "his rats let loose");
            hits = 0;
            doc.Kill();
            yield return Wait(2.5f);
            Assert.AreEqual(0, RatRun.All.Count, "scattered");
            Assert.AreEqual(0, hits, "nothing bit the hero after the doctor fell");
        }

        float Get(string field) =>
            (float)typeof(PlagueDoctor).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(doc);

        /// <summary>(v0.247.0, the user: "někdy dokonce oboje pošle přímo proti sobě. A to je fakt nehratelné") Under half
        /// his life his crows set off only once his rats are at the walls, and the other way round - never rats underfoot
        /// and crows overhead together; while his wave is in the hall his count to the next waits, and he begins nothing
        /// else with his wave at the hero.</summary>
        [UnityTest]
        public IEnumerator UnderHalf_HisCrowsSetOffOnlyOnceHisRatsAreAtTheWalls_AndTheOtherWayRound()
        {
            yield return Hall(8f, true);
            health.Model.GrantInvulnerability(120f);   // (what is looked at is what he lets loose, not what it does)
            doc.Health.TryDamage(new DamageInfo { amount = doc.Health.Current - PlagueDoctor.MaxHealth * 0.4f });
            yield return Until(() => doc.Phase == 2 && doc.Current == PlagueDoctor.State.Walk, 8f);
            Assert.AreEqual(2, doc.Phase, "under half his life");
            for (int turn = 0; turn < 2; turn++)
            {
                Set("fightOn", true); Set("waveTurn", turn); Set("waveTimer", 0f);
                yield return Until(() => RatRun.All.Count > 0 && CrowSweep.All.Count > 0, 8f);
                Assert.AreEqual(turn == 0 ? PlagueDoctor.Wave.RatsThenCrows : PlagueDoctor.Wave.CrowsThenRats, doc.LastWave);
                float ratsFrom = -1f, ratsTill = -1f, crowsFrom = -1f, crowsTill = -1f;
                var watch = new WaveWatch();
                Time.timeScale = 2f;
                yield return watch.Through(doc.Waves, () => doc.Current.ToString(), () => Get("waveTimer"), () => 0, () => HeroX, () =>
                {
                    bool rats = RatRun.All.Any(r => r.Running), crows = CrowSweep.All.Any(c => c.Sweeping);
                    if (rats) { if (ratsFrom < 0f) ratsFrom = Time.time; ratsTill = Time.time; }
                    if (crows) { if (crowsFrom < 0f) crowsFrom = Time.time; crowsTill = Time.time; }
                    if (rats && crows) watch.Fault("his rats ran and his crows swept together");
                });
                Time.timeScale = 1f;
                Assert.IsEmpty(watch.Faults, $"turn {turn}: {watch}");
                Assert.That(ratsFrom, Is.GreaterThan(0f), "his rats ran"); Assert.That(crowsFrom, Is.GreaterThan(0f), "his crows swept");
                if (turn == 0)
                    Assert.That(crowsFrom - ratsTill, Is.GreaterThanOrEqualTo(ArenaWaves.Breather + CrowSweep.Gather - 0.2f), "the crows gather a breather after the rats are at the walls");
                else
                    Assert.That(ratsFrom - crowsTill, Is.GreaterThanOrEqualTo(ArenaWaves.Breather + ArenaWaves.Warning - 0.2f), "the rats pour out a breather after the crows are at the wall");
                yield return Until(() => doc.Current == PlagueDoctor.State.Walk, 6f);
            }
        }
    }
}
