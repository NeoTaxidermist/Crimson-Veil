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
            Set("waveTimer", 99f);   // (v0.243.0: his decrees held - their own tests let them loose)
            yield return null;
            Time.maximumDeltaTime = 1f / 3f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            DormancyWatch.Enabled = true;
            if (player != null) Object.Destroy(player);
            if (execGo != null) Object.Destroy(execGo);
            if (root != null) Object.Destroy(root);
            foreach (var m in Object.FindObjectsByType<SentenceMark>(FindObjectsSortMode.None)) Object.Destroy(m.gameObject);
            foreach (var g in Object.FindObjectsByType<GuillotineBlade>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<Stake>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        /// <summary>
        /// (v0.243.0, the user: "teď víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane") A hero
        /// standing 12 m off and doing nothing but shoot is struck again and again: the Executioner's decrees find him where
        /// he stands (rows of guillotine blades, stakes from the floor), his sentences too.
        /// </summary>
        [UnityTest]
        public IEnumerator AHeroStandingOffAndShooting_IsStruckAgainAndAgain()
        {
            yield return Arena(-12f);
            Set("waveTimer", Executioner.WaveFirst);
            int hits = 0; float taken = 0f; string kinds = "";
            health.Model.Damaged += d => { hits++; taken += d.amount; kinds += d.kind + " "; };
            health.Absorbed += () => { hits++; kinds += "(scarf) "; };
            // turned to face him, then still
            input.moveX = 1f;
            yield return null; yield return null;
            input.moveX = 0f;
            Time.timeScale = 2f;
            float start = Time.time, nextShot = 0f, fell = -1f;
            float hisLife = exec.Health.Current;
            int decrees = 0; bool decreeing = false;
            while (health.IsAlive && exec != null && !exec.IsDead && Time.time - start < 60f)
            {
                if (Time.time - start >= nextShot) { input.cast = VeilForm.Bow; nextShot += 0.9f; }
                if (exec.Current == Executioner.State.Decree && !decreeing) decrees++;
                decreeing = exec.Current == Executioner.State.Decree;
                yield return null;
            }
            if (exec != null && exec.IsDead) fell = Time.time - start;
            Time.timeScale = 1f;
            float lasted = Time.time - start;
            Debug.Log($"[standoff] hero {(health.IsAlive ? "stood" : "fell")} after {lasted:0.0} s, {hits} hits ({taken:0.00} of life: {kinds}), {decrees} decrees, "
                      + $"the Executioner lost {hisLife - (exec != null ? exec.Health.Current : 0f):0.0} of {Executioner.MaxHealth:0}"
                      + (fell >= 0f ? $", shot dead after {fell:0.0} s" : ""));
            Assert.That(decrees, Is.GreaterThan(0), "he passed his decree");
            // (his blows are heavy: the hero may fall before he is struck that often - that is punished enough)
            Assert.That(!health.IsAlive || hits >= StandoffHits,
                        $"standing off and shooting he was struck {hits} times ({taken:0.00} of life) in {lasted:0.0} s and still stood");
        }

        /// <summary>How many times at the least a hero standing off and shooting is struck, unless he falls first, before
        /// he fells the Executioner.</summary>
        const int StandoffHits = 6;

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        void Set(string field, object value) =>
            typeof(Executioner).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(exec, value);

        void HoldShield() { input.cast = VeilForm.Shield; input.held = VeilForm.Shield; }

        // ---- (v0.216.7, the user: "teď vylepši další bosse") the axe in his fist, its edge as one cuts

        Transform Part(string name)
        {
            foreach (var t in execGo.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        HeldProp.Handle AxeHandle => (HeldProp.Handle)typeof(Executioner).GetField("axeHandle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(exec);

        /// <summary>(v0.216.7) Through his walk, the verdict's wind-up and the verdict the axe is in his fist by its handle -
        /// near the end of its long haft, across the fist, not laid on along the forearm - and in the verdict its edge
        /// leads the way its head travels.</summary>
        [UnityTest]
        public IEnumerator TheAxe_IsHeldInHisFistByItsHandle_AndItsEdgeLeadsTheVerdict()
        {
            yield return Arena(-3f);
            var axe = Part("Axe");
            Transform handL = Part("Hand.L"), handR = Part("Hand.R"), foreL = Part("LowerArm.L"), foreR = Part("LowerArm.R");
            Transform fL0 = Part("Finger.L.0.1"), fL3 = Part("Finger.L.3.1"), fR0 = Part("Finger.R.0.1"), fR3 = Part("Finger.R.3.1");
            var h = AxeHandle;
            Assert.IsTrue(h.found, "the axe's handle is measured (kept in the prefab)");
            Time.captureFramerate = 60;
            float gripFar = 0f, worstOff = 90f, leadSum = 0f; int frames = 0, fast = 0; bool struck = false;
            float end = Time.time + 6f;
            while (Time.time < end && exec.Current != Executioner.State.Stuck)
            {
                yield return null;
                var st = exec.Current;
                if (st == Executioner.State.Verdict) struck = true;
                if (exec.HandingOver || exec.AxeSettling || (st != Executioner.State.Walk && st != Executioner.State.VerdictWindup && st != Executioner.State.Verdict)) continue;
                Vector3 grip = axe.TransformPoint(h.grip);
                bool left = Vector3.Distance(handL.position, grip) < Vector3.Distance(handR.position, grip);
                Vector3 fist = left ? Vector3.Lerp(fL0.position, fL3.position, 0.5f) : Vector3.Lerp(fR0.position, fR3.position, 0.5f);
                gripFar = Mathf.Max(gripFar, Vector3.Distance(grip, fist));
                Vector3 arm = ((left ? handL : handR).position - (left ? foreL : foreR).position).normalized;
                worstOff = Mathf.Min(worstOff, 90f - Mathf.Abs(90f - Vector3.Angle(exec.AxeHaftNow, arm)));
                frames++;
                Vector3 v = exec.AxeHeadVelocity;
                if (st == Executioner.State.Verdict && v.magnitude > 3f) { leadSum += Vector3.Angle(exec.AxeEdgeNow, v); fast++; }
            }
            Time.captureFramerate = 0;
            Debug.Log($"[axe] {frames} frames, grip off the fist {gripFar:F3} m, haft at the least {worstOff:F0} deg off the forearm, verdict lead mean {leadSum / Mathf.Max(1, fast):F0} over {fast}");
            Assert.IsTrue(struck, "he brought the verdict down");
            Assert.Greater(frames, 30, "frames walking, winding up and striking");
            Assert.Less(gripFar, 0.06f, "the axe's handle stays in his fist (between his curled fingers)");
            Assert.Greater(worstOff, 25f, "the haft runs across the fist, never on along the forearm (degrees off its line)");
            Assert.Greater(fast, 2, "the axe's head moves fast in the verdict");
            // (the long haft swung from the shoulder: the head travels partly along it as the arm reaches - 45 measured)
            Assert.Less(leadSum / fast, 50f, "in the verdict the edge leads the way the head travels (mean degrees off it)");
        }

        /// <summary>(v0.216.7) Between the blows - walking, winding up, stuck, pulling the axe out, pointing it at the
        /// condemned - its edge faces away from him, never back at his own head.</summary>
        [UnityTest]
        public IEnumerator BetweenTheBlows_TheAxesEdge_NeverFacesHisHead()
        {
            yield return Arena(-3f);
            var head = Part("Head");
            Time.captureFramerate = 60;
            float least = 180f; int frames = 0; bool recovered = false;
            int overhead = 0, back = 0; string backAt = "";
            float end = Time.time + 9f;
            while (Time.time < end)
            {
                yield return null;
                var st = exec.Current;
                if (st == Executioner.State.Recover) recovered = true;
                if (exec.HandingOver || Executioner.Cuts(st)) continue;
                if (st == Executioner.State.Charge || st == Executioner.State.ChargeWindup) continue;   // (dragged behind him, edge down)
                // (v0.224.0) measured in the world: about the haft, held up behind his head, the edge to the foe
                // counted as "at his head" and it was turned back, away from the foe
                Vector3 toHead = head.position - exec.AxeHeadNow;
                if (toHead.sqrMagnitude < 0.01f) continue;
                least = Mathf.Min(least, Vector3.Angle(exec.AxeEdgeNow, toHead));
                frames++;
                // (v0.224.0, the user: "proc ma zase sekeru obracene") raised over his head the edge is to the foe
                if (exec.AxeHeadNow.y > head.position.y)
                {
                    overhead++;
                    if (exec.AxeEdgeNow.x * exec.Facing < -0.3f) { back++; backAt += $" {st} t{Time.time:F2} x{exec.AxeEdgeNow.x * exec.Facing:F2} haft{exec.AxeHaftNow};"; }
                }
            }
            Time.captureFramerate = 0;
            Debug.Log($"[axe away] {frames} frames, the edge at the least {least:F0} deg off his head; raised {overhead} frames, edge back {back}:{backAt}");
            Assert.IsTrue(recovered, "he struck, got stuck and pulled the axe out");
            Assert.Greater(frames, 100, "frames between the blows");
            Assert.Greater(least, 50f, "the edge never faces his head (degrees off the way to it)");
            Assert.Greater(overhead, 20, "frames with the axe raised over his head");
            // (as the haft swings up over his head into the verdict's wind-up the wrist turns the edge round with it: a frame or
            // three, 0.05 s, it passes through - turned faster, the axe leapt from hand to hand as he turned)
            Assert.LessOrEqual(back, overhead / 100, "raised over his head, the edge faces the foe, not back (frames)");
        }

        /// <summary>(v0.216.8, the user: "tak to dodělej, když to nesedí") In the sweep the axe's edge leads the way its
        /// head travels - it trailed, 75 deg off on average: the wrist let the wind-up's turn and the snap go at once and
        /// the head whipped round spine first.</summary>
        [UnityTest]
        public IEnumerator InTheSweep_TheAxesEdge_LeadsTheWayItsHeadTravels()
        {
            yield return Arena(-3f);
            yield return Wait(0.3f);
            Time.captureFramerate = 60;
            typeof(Executioner).GetMethod("Enter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(exec, new object[] { Executioner.State.SweepWindup });
            float lead = 0f; int fast = 0; bool swept = false;
            float end = Time.time + 2f;
            while (Time.time < end && !(swept && exec.Current != Executioner.State.Sweep))
            {
                yield return null;
                if (health.Model != null && health.Model.Current < health.Model.Max) health.Model.Restore();
                if (exec.Current != Executioner.State.Sweep) continue;
                swept = true;
                Vector3 v = exec.AxeHeadVelocity;
                if (v.magnitude > 3f) { lead += Vector3.Angle(exec.AxeEdgeNow, v); fast++; }
            }
            Time.captureFramerate = 0;
            Debug.Log($"[axe sweep] lead mean {lead / Mathf.Max(1, fast):F0} over {fast}");
            Assert.IsTrue(swept, "he swept the axe through");
            Assert.Greater(fast, 5, "the axe's head moves fast in the sweep");
            Assert.Less(lead / fast, 35f, "in the sweep the edge leads the way the head travels (mean degrees off it)");
        }

        /// <summary>(v0.216.7) As he turns, the axe passes from hand to hand before him - it swapped hands in one frame,
        /// leaping over a metre.</summary>
        [UnityTest]
        public IEnumerator AsHeTurns_TheAxePassesFromHandToHand_WithoutALeap()
        {
            yield return Arena(-4f);
            var axe = Part("Axe");
            yield return Wait(0.5f);
            Time.captureFramerate = 60;
            float inR0 = exec.AxeInRight;
            player.transform.position = new Vector3(exec.transform.position.x + 4f * -exec.Facing, 0.05f, 0f);
            typeof(Executioner).GetProperty("Facing").SetValue(exec, -exec.Facing);
            Vector3 last = axe.position;
            float leap = 0f; int passing = 0;
            for (int n = 0; n < 90; n++)
            {
                yield return null;
                if (health.Model != null && health.Model.Current < health.Model.Max) health.Model.Restore();
                if (exec.HandingOver) passing++;
                if (!Executioner.Cuts(exec.Current)) leap = Mathf.Max(leap, Vector3.Distance(axe.position, last));
                last = axe.position;
            }
            Time.captureFramerate = 0;
            Debug.Log($"[axe turn] passing {passing} frames, worst step {leap:F2} m, in the right hand {inR0:F2} -> {exec.AxeInRight:F2}");
            Assert.Greater(Mathf.Abs(exec.AxeInRight - inR0), 0.9f, "the axe went to his other hand");
            Assert.GreaterOrEqual(passing, 15, "passed over at least a quarter of a second");
            Assert.Less(leap, 0.45f, "never leaping from hand to hand (worst step a frame, m)");
        }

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
