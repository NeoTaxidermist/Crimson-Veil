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
    /// (v0.243.0, the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd.") The
    /// Executioner's waves on the real hero: a guillotine blade strikes him standing or crouched, the rows of blades are
    /// lived through only by running from gap to gap, the stakes strike him standing - a jump clears them, a dash goes
    /// through them as they burst - and his decree lets them loose.
    /// </summary>
    [Category("Hero")]
    public class ExecutionerWavesPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, execGo;
        ScriptedInput input;
        PlayerHealth health;
        PlayerController controller;
        Executioner exec;
        int hits;

        void Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
        }

        /// <summary>A floor and the hero at <paramref name="heroX"/>, with or without the Executioner at 0 (his own blows
        /// held, his decrees too).</summary>
        IEnumerator Hall(float heroX, bool withHim)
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
            if (withHim)
            {
                execGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Executioner.prefab"), holder.transform);
                execGo.transform.position = Vector3.zero;
                execGo.transform.SetParent(null, true);
            }
            player.transform.SetParent(null, true);
            Object.Destroy(holder);
            Time.maximumDeltaTime = 1f / 30f;
            player.SetActive(true);
            if (execGo != null)
            {
                execGo.SetActive(true);
                exec = execGo.GetComponent<Executioner>();
                HoldHim();
                Set("waveTimer", 99f);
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

        /// <summary>His own blows from afar held off (what is looked at is his decree).</summary>
        void HoldHim() { Set("sentenceTimer", 99f); Set("chargeTimer", 99f); }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            DormancyWatch.Enabled = true;
            if (player != null) Object.Destroy(player);
            if (root != null) Object.Destroy(root);
            foreach (var e in Object.FindObjectsByType<Executioner>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
            foreach (var g in Object.FindObjectsByType<GuillotineBlade>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<Stake>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<SentenceMark>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        float HeroX => player.transform.position.x;

        void Set(string field, object value) =>
            typeof(Executioner).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(exec, value);

        /// <summary>The time a blade takes from the ceiling at 8.4 m to the floor.</summary>
        static float Fall => (8.4f - ExecutionerShapes.BladeTall) / GuillotineBlade.DropSpeed;

        [UnityTest]
        public IEnumerator TheGuillotine_StrikesAStandingAndACrouchingHero_ButNotOneBesideIt()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            GuillotineBlade.Release(HeroX, 8.4f, 0f, 0f, 0, null, null);
            yield return Wait(GuillotineBlade.Warning + Fall + 0.15f);
            Assert.AreEqual(1, hits, "it comes down on his head");

            foreach (var g in GuillotineBlade.All.ToArray()) Object.Destroy(g.gameObject);
            yield return Wait(1f);
            hits = 0;
            input.aimY = -1f;   // (down held: crouched)
            yield return Wait(0.2f);
            Assert.IsTrue(controller.IsLow, "crouched");
            GuillotineBlade.Release(HeroX, 8.4f, 0f, 0f, 0, null, null);
            yield return Wait(GuillotineBlade.Warning + Fall + 0.15f);
            Assert.AreEqual(1, hits, "crouched, it still comes down on him - into the floor");

            foreach (var g in GuillotineBlade.All.ToArray()) Object.Destroy(g.gameObject);
            yield return Wait(1f);
            hits = 0;
            input.aimY = 0f;
            var beside = GuillotineBlade.Release(HeroX + GuillotineBlade.HalfWidth + 0.6f, 8.4f, 0f, 0f, 0, null, null);
            yield return Wait(GuillotineBlade.Warning + Fall + 0.1f);
            Assert.AreEqual(GuillotineBlade.Stage.Bitten, beside.Now, $"it bit the floor ({beside.Bottom:0.00} m)");
            Assert.That(beside.Bottom, Is.LessThan(0f), "into it");
            Assert.AreEqual(0, hits, "one beside him misses him");
        }

        /// <summary>His rows of blades with their gaps a step apart: a hero who runs from gap to gap as each row bites is
        /// never struck; one who stays in the first gap is struck by the next row.</summary>
        [UnityTest]
        public IEnumerator TheRowsOfBlades_FollowingTheGaps_HeIsNeverStruck_StayingPutHeIs()
        {
            const float him = 6f, left = -19.55f, right = 19.55f;
            yield return Hall(-8f, false);
            Time.captureFramerate = 60;
            var gaps = ExecutionerLogic.GuillotineGaps(HeroX, left, right, him);
            List<GuillotineBlade> Rows(float[] at)
            {
                var made = new List<GuillotineBlade>();
                for (int row = 0; row < at.Length; row++)
                    foreach (var c in ArenaWaves.Comb(left, right, Executioner.BladeSpacing, at[row], Executioner.GapHalf, row * Executioner.RowEvery))
                        made.Add(GuillotineBlade.Release(c.x, 8.4f, 0f, c.delay, row, null, null));
                return made;
            }
            var blades = Rows(gaps);
            // he runs to each gap as the row before it has bitten
            int aim = 0;
            float end = Time.time + Executioner.Rows * Executioner.RowEvery + GuillotineBlade.Warning + Fall + 0.6f;
            while (Time.time < end)
            {
                if (aim < gaps.Length - 1 && blades.Where(b => b != null && b.Row == aim).All(b => b.Now == GuillotineBlade.Stage.Bitten || b.Now == GuillotineBlade.Stage.Hoisting)) aim++;
                float d = gaps[aim] - HeroX;
                input.moveX = Mathf.Abs(d) > 0.3f ? Mathf.Sign(d) : 0f;
                yield return null;
            }
            input.moveX = 0f;
            Assert.AreEqual(0, hits, $"running from gap to gap ({string.Join(" -> ", gaps.Select(g => g.ToString("0.0")))}) he was never struck");
            Assert.That(Mathf.Abs(HeroX - gaps[gaps.Length - 1]), Is.LessThan(Executioner.GapHalf), "he ended in the last gap");

            // the same again from where he stands now, but he walks into the first gap before they come and stays there
            foreach (var g in GuillotineBlade.All.ToArray()) Object.Destroy(g.gameObject);
            yield return Wait(1f);
            var again = ExecutionerLogic.GuillotineGaps(HeroX, left, right, him);
            float stop = Time.time + 3f;
            while (Time.time < stop && Mathf.Abs(again[0] - HeroX) > 0.3f) { input.moveX = Mathf.Sign(again[0] - HeroX); yield return null; }
            input.moveX = 0f;
            yield return Wait(0.5f);
            hits = 0;
            Rows(again);
            yield return Wait(GuillotineBlade.Warning + Fall + 0.2f);
            Assert.AreEqual(0, hits, "in the first gap the first row misses him");
            yield return Wait(Executioner.RowEvery);
            Assert.That(hits, Is.GreaterThanOrEqualTo(1), "staying there, the next row strikes him");
        }

        [UnityTest]
        public IEnumerator TheStakes_StrikeAStandingHero_AJumpClearsThem_ADashGoesThroughThemAsTheyBurst()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            Stake.Burst(HeroX, 0f, 0f, null, null);
            yield return Wait(ArenaWaves.Warning + 0.25f);
            Assert.AreEqual(1, hits, "bursting under him, they strike him");

            yield return Wait(1.2f);
            hits = 0;
            Stake.Burst(HeroX, 0f, 0f, null, null);
            yield return Wait(ArenaWaves.Warning - 0.2f);
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.6f);
            input.jumpHeld = false;
            yield return Wait(0.6f);
            Assert.AreEqual(0, hits, "jumped, they burst up under him");

            // turned to the right, a cluster bursting just ahead: dashed into as it bursts
            yield return Wait(0.6f);
            input.moveX = 0.01f;
            yield return Wait(0.2f);
            input.moveX = 0f;
            hits = 0;
            int dodged = health.DashDodges;
            var ahead = Stake.Burst(HeroX + 1.0f, 0f, 0f, null, null);
            yield return Until(() => ahead.Sprung, ArenaWaves.Warning + 0.2f);
            input.dash = true;
            yield return Wait(0.5f);
            Assert.That(HeroX, Is.GreaterThan(ahead.X), "he dashed through them");
            Assert.AreEqual(0, hits, "dashing as they burst, they do not strike him");
            Assert.That(health.DashDodges, Is.GreaterThan(dodged), "the dash slipped through them, not round them");
        }

        [UnityTest]
        public IEnumerator HisDecree_LetsLooseRowsOfBlades_ThenStakesFromWhereHisAxeBit()
        {
            yield return Hall(-9f, true);
            health.Model.GrantInvulnerability(60f);   // (what is looked at is the waves, not what strikes meanwhile)
            yield return Wait(1.3f);   // (he turns to the hero)
            Set("fightOn", true); Set("waveTimer", 0f);
            yield return Until(() => exec.Current == Executioner.State.Decree, 3f);
            Assert.AreEqual(Executioner.State.Decree, exec.Current, "he passes his decree once the fight is on");
            Assert.AreEqual(-1, exec.Facing, "facing the hero");
            yield return Wait(Executioner.DecreeAt + 0.1f);
            Assert.AreEqual(Executioner.Wave.Guillotines, exec.LastWave);
            float x = execGo.transform.position.x;
            for (int row = 0; row < Executioner.Rows; row++)
            {
                var xs = GuillotineBlade.All.Where(b => b.Row == row).Select(b => b.X).OrderBy(v => v).ToArray();
                Assert.That(xs.Length, Is.GreaterThan(25), $"row {row} the length of the hall");
                Assert.That(xs.Min(), Is.LessThan(-18f)); Assert.That(xs.Max(), Is.GreaterThan(18f));
                Assert.That(xs.All(v => Mathf.Abs(v - x) >= Executioner.BladeClear - 0.01f), "none on his own head");
            }
            // (the first row's gap is not where the hero stands: a blade over him)
            Assert.That(GuillotineBlade.All.Any(b => b.Row == 0 && Mathf.Abs(b.X - HeroX) < 0.6f), "the first row's gap is not where he stands");
            Assert.That(exec.Health.Current, Is.EqualTo(Executioner.MaxHealth));
            // with his axe in the floor he is open
            var share = typeof(Executioner).GetMethod("DamageMultiplier", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            float open = (float)share.Invoke(exec, new object[] { new DamageInfo { amount = 1f, point = execGo.transform.position + new Vector3(-1f, 1.2f, 0f) } });
            Assert.AreEqual(Executioner.OpenShare, open, 1e-4f, "his axe in the floor, he is open");

            // the next: stakes running out from where the axe bit
            foreach (var g in GuillotineBlade.All.ToArray()) Object.Destroy(g.gameObject);
            yield return Until(() => exec.Current != Executioner.State.Decree, 3f);
            HoldHim(); Set("waveTimer", 0f);
            yield return Until(() => exec.Current == Executioner.State.Decree, 4f);
            yield return Wait(Executioner.DecreeAt + 0.1f);
            Assert.AreEqual(Executioner.Wave.Stakes, exec.LastWave);
            x = execGo.transform.position.x;
            Assert.AreEqual(x + exec.Facing * Executioner.DecreeBite, exec.LastBite, 0.3f, "the axe bit before him");
            var stakes = Stake.All.ToArray();
            Assert.That(stakes.Length, Is.GreaterThan(35), "stakes the length of the hall");
            Assert.That(stakes.Min(s => s.X), Is.LessThan(-18f)); Assert.That(stakes.Max(s => s.X), Is.GreaterThan(18f));
            Assert.That(stakes.All(s => Mathf.Abs(s.X - x) >= Executioner.StakeClear - 0.01f), "none up through his own feet");
            var near = stakes.OrderBy(s => Mathf.Abs(s.X - exec.LastBite)).First();
            var far = stakes.OrderBy(s => Mathf.Abs(s.X - exec.LastBite)).Last();
            Assert.That(near.BurstsAt, Is.LessThan(far.BurstsAt - 1f), "they run out from where it bit");
        }

        /// <summary>Felled as he decrees, his decree dies with him: nothing he called strikes the hero after him.</summary>
        [UnityTest]
        public IEnumerator FelledAsHeDecrees_NothingStrikesAfterHim()
        {
            yield return Hall(-7f, true);
            yield return Wait(1.3f);
            Set("fightOn", true); Set("waveTimer", 0f);
            yield return Until(() => exec.Current == Executioner.State.Decree, 3f);
            yield return Wait(Executioner.DecreeAt + 0.1f);
            Assert.That(GuillotineBlade.All.Count, Is.GreaterThan(0), "his blades called");
            hits = 0;
            exec.Kill();
            yield return Wait(4f);
            Assert.That(GuillotineBlade.All.All(b => b.Now == GuillotineBlade.Stage.Hoisting), "none fell after him");
            Assert.AreEqual(0, hits, "nothing struck the hero after the Executioner fell");
        }

        float Get(string field) =>
            (float)typeof(Executioner).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(exec);

        /// <summary>(v0.247.0, the user: "někdy dokonce oboje pošle přímo proti sobě. A to je fakt nehratelné") Under half
        /// his life his blades say so only once his stakes are back in the floor - never blades over the stakes; his
        /// second wave of stakes comes when the hero has landed from the first; while his decree is in the hall his count
        /// to the next waits, no blade of his own follows the hero, and he begins no blow with his decree at him; the
        /// following blade comes again only a while after the hall is clear.</summary>
        [UnityTest]
        public IEnumerator UnderHalf_HisBladesComeOnlyOnceHisStakesAreBackInTheFloor_AndNothingElseOfHisMeanwhile()
        {
            yield return Hall(-9f, true);
            health.Model.GrantInvulnerability(120f);   // (what is looked at is what he lets loose, not what it does)
            yield return Wait(1.3f);   // (he turns to the hero)
            exec.Health.TryDamage(new DamageInfo { amount = exec.Health.Current - Executioner.MaxHealth * 0.4f });
            yield return Until(() => exec.Phase == 2 && exec.Current == Executioner.State.Walk, 10f);
            Assert.AreEqual(2, exec.Phase, "under half his life");
            HoldHim();   // (his own sentence held: what is looked for is the blade that follows the hero of itself)
            Set("fightOn", true); Set("waveTurn", 0); Set("waveTimer", 0f);
            yield return Until(() => Stake.All.Count > 0, 8f);
            float decreed = Time.time;
            Assert.AreEqual(Executioner.Wave.StakesThenGuillotines, exec.LastWave);
            // (v0.248.0) his blades are placed only once his stakes are over: their gap by where the hero stands then
            Assert.AreEqual(0, GuillotineBlade.All.Count, "no blade is placed while his stakes run");
            Assert.IsTrue(exec.Waves.Live, "but the hall is held for them");
            float stakesOver = Stake.All.Max(s => s.BurstsAt) + Stake.Lasts;
            // his two waves of stakes: at any place the second a jump and a landing after the first
            var first = Stake.All.OrderBy(s => s.BurstsAt).First();
            var again = Stake.All.Where(s => Mathf.Abs(s.X - first.X) < 0.01f).OrderBy(s => s.BurstsAt).ToArray();
            Assert.AreEqual(2, again.Length, "two waves of stakes under half his life");
            Assert.AreEqual(Executioner.StakeSecond, again[1].BurstsAt - again[0].BurstsAt, 0.01f);
            // meanwhile the hero runs off, far from where he stood at the decree
            float stoodAt = HeroX;
            input.moveX = -1f;
            yield return Until(() => HeroX < -17.5f, 3f);
            input.moveX = 0f;
            Assert.That(Mathf.Abs(HeroX - stoodAt), Is.GreaterThan(7f), "he ran off");
            Assert.AreEqual(0, GuillotineBlade.All.Count, "still no blade");
            yield return Until(() => GuillotineBlade.All.Count > 0, stakesOver + 3f);
            float bladesSay = Time.time - decreed + GuillotineBlade.All.Min(b => b.StrikesAt) - GuillotineBlade.Warning;
            Assert.That(bladesSay, Is.GreaterThanOrEqualTo(stakesOver + ArenaWaves.Breather - 0.05f),
                        $"the blades' first warning {bladesSay:0.00} s after his decree, the stakes back in the floor at {stakesOver:0.00} s");
            ArenaWaves.Hall(execGo.transform.position, out float hallLeft, out float hallRight);
            float gap = ExecutionerLogic.GuillotineGaps(HeroX, hallLeft, hallRight, execGo.transform.position.x)[0];
            Assert.That(Mathf.Abs(gap - HeroX), Is.LessThanOrEqualTo(Executioner.GapReach + 0.2f), "their gap is by where he stands now");
            Assert.That(GuillotineBlade.All.Where(b => b.Row == 0).All(b => Mathf.Abs(b.X - gap) >= Executioner.GapHalf - 0.01f),
                        $"the first row leaves its gap at {gap:0.0}, the hero at {HeroX:0.0}");
            float oldGap = ExecutionerLogic.GuillotineGaps(stoodAt, hallLeft, hallRight, execGo.transform.position.x)[0];
            Assert.That(GuillotineBlade.All.Any(b => b.Row == 0 && Mathf.Abs(b.X - oldGap) < 0.6f),
                        $"where their gap would have been by his place at the decree ({oldGap:0.0}), blades fall");
            for (int row = 1; row < Executioner.Rows; row++)
            {
                float last = GuillotineBlade.All.Where(b => b.Row == row - 1).Max(b => b.StrikesAt), next = GuillotineBlade.All.Where(b => b.Row == row).Min(b => b.StrikesAt);
                Assert.That(next - GuillotineBlade.Warning, Is.GreaterThanOrEqualTo(last + GuillotineBlade.Fall - 0.01f), $"row {row} says so only once the row before has fallen");
            }

            Set("bladeTimer", 0f);
            var watch = new WaveWatch();
            Time.timeScale = 2f;
            yield return watch.Through(exec.Waves, () => exec.Current.ToString(), () => Get("waveTimer"), () => SentenceMark.All.Count, () => HeroX);
            Assert.IsEmpty(watch.Faults, watch.ToString());
            yield return Until(() => SentenceMark.All.Count > 0, 6f);
            Time.timeScale = 1f;
            Assert.That(SentenceMark.All.Count, Is.GreaterThan(0), "the hall clear, his blade follows the hero again");
            Assert.That(Time.time - watch.Over, Is.GreaterThanOrEqualTo(ArenaWaves.AloneAfter - 0.15f), "but only a while after his decree was over");
        }
    }
}
