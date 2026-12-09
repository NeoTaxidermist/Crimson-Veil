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
    /// The Butcher, the first boss (v0.117), on the real hero and his own prefab: the chop goes through the shield and
    /// the cleaver sticks; the sweep is held by the shield (and he does not reel from it); the apron halves blows from
    /// the front, the back and the head take more; blows fill his poise until he staggers; the hook tears the hero to
    /// him; a missed hook bites into stone and is a ring for the whip; pressed against him, the hero is thrown off.
    /// </summary>
    [Category("Hero")]
    public class ButcherPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, butcherGo;
        ScriptedInput input;
        PlayerController controller;
        PlayerHealth health;
        Butcher butcher;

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
            // (a scene an earlier test loaded - the ruins, a test room - may still stand with its own hero and creatures:
            // he would be the one found as the target. Cleared first.)
            foreach (var h in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)) Object.Destroy(h.gameObject);
            foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            yield return null;
            // (nor may a camera an earlier test left far away put him to sleep as out of the picture)
            DormancyWatch.Enabled = false;
            root = new GameObject("ButcherArena");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 4f));
            Box("wall", new Vector3(16f, 6f, 0f), new Vector3(1f, 12f, 4f));
            extra?.Invoke();
            var holder = new GameObject("Holder"); holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            controller = player.GetComponent<PlayerController>();
            controller.InputSource = input;
            player.transform.position = new Vector3(heroX, 0.05f, 0f);
            butcherGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Butcher.prefab"), holder.transform);
            butcherGo.transform.position = new Vector3(0f, 0f, 0f);
            player.transform.SetParent(null, true);
            butcherGo.transform.SetParent(null, true);
            Object.Destroy(holder);
            // (the frame the hero and the boss appear in is long - loading the hero's skin, his first pose: 0.3 s on the DELL -
            // and with the usual cap on a frame the boss walked 0.5-0.7 m in it before the test began: capped short for it)
            Time.maximumDeltaTime = 1f / 30f;
            player.SetActive(true);
            butcherGo.SetActive(true);
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            health = player.GetComponent<PlayerHealth>();
            butcher = butcherGo.GetComponent<Butcher>();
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
            if (butcherGo != null) Object.Destroy(butcherGo);
            if (root != null) Object.Destroy(root);
            foreach (var g in Object.FindObjectsByType<CrimsonVeil.World.GrapplePoint>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<SlickPuddle>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<FallingHook>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<ButcherMeat>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<FlungChain>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<BloodGeyser>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<HangingCarcass>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        void HoldShield() { input.cast = VeilForm.Shield; input.held = VeilForm.Shield; }

        /// <summary>
        /// (v0.238.0, the user: "Teď víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane") A hero
        /// standing far off in the Butcher's hall, beyond his sight, and only shooting at him - never stepping, jumping,
        /// dashing or crouching - falls within a minute of the game.
        /// </summary>
        [UnityTest, Timeout(150000)]
        public IEnumerator AHeroStandingOffAndShooting_FallsWithinAMinute()
        {
            yield return Arena(14f, () => Box("wall left", new Vector3(-20.5f, 6f, 0f), new Vector3(1f, 12f, 4f)));
            int hits = 0; float taken = 0f; string kinds = "";
            health.Model.Damaged += d => { hits++; taken += d.amount; kinds += d.kind + " "; };
            health.Absorbed += () => { hits++; kinds += "(scarf) "; };
            // turned to face him, then still
            input.moveX = -1f;
            yield return null; yield return null;
            input.moveX = 0f;
            Time.timeScale = 2f;
            float start = Time.time, nextShot = 0f;
            float hisLife = butcher.Health.Current;
            while (health.IsAlive && Time.time - start < 60f)
            {
                if (Time.time - start >= nextShot) { input.cast = VeilForm.Bow; nextShot += 0.9f; }
                yield return null;
            }
            Time.timeScale = 1f;
            float lasted = Time.time - start;
            Debug.Log($"[standoff] hero {(health.IsAlive ? "stood" : "fell")} after {lasted:0.0} s, {hits} hits ({taken:0.00} of life: {kinds}), "
                      + $"the Butcher lost {hisLife - butcher.Health.Current:0.0} of {butcher.Health.Max:0}");
            Assert.IsFalse(health.IsAlive, $"standing off and shooting he lasted the minute: {hits} hits, {taken:0.00} of life");
        }

        /// <summary>(v0.216.0, the user: "řezník drží ten sekáček prapodivně") Through the wind-up and the chop the cleaver
        /// stays in his fist - its haft across the fist, not on along the forearm like a stick glued on - and his captured
        /// move poses him.</summary>
        [UnityTest]
        public IEnumerator TheCleaver_IsHeldAcrossHisFist_AndHisCapturedChopPosesHim()
        {
            yield return Arena(2.3f);
            Transform cleaver = null, handL = null, handR = null, foreL = null, foreR = null, fL0 = null, fL3 = null, fR0 = null, fR3 = null;
            foreach (var t in butcherGo.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Cleaver") cleaver = t;
                else if (t.name == "Hand.L") handL = t; else if (t.name == "Hand.R") handR = t;
                else if (t.name == "LowerArm.L") foreL = t; else if (t.name == "LowerArm.R") foreR = t;
                else if (t.name == "Finger.L.0.1") fL0 = t; else if (t.name == "Finger.L.3.1") fL3 = t;
                else if (t.name == "Finger.R.0.1") fR0 = t; else if (t.name == "Finger.R.3.1") fR3 = t;
            }
            Assert.IsNotNull(cleaver, "the cleaver");
            // (v0.216.1, the user: "vždyť ho ale nedrží za držadlo a chybí mu kus ruky") the handle measured from the mesh:
            // the narrow end beyond the broad blade - the fist closes round its middle, not round the blade
            // (v0.216.2: measured when the prefab is built - in play the model's mesh cannot be read)
            var handle = (HeldProp.Handle)typeof(Butcher).GetField("cleaverHandle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(butcher);
            Assert.IsTrue(handle.found, "the cleaver's handle is found in its mesh");
            var mesh = cleaver.GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(Vector3.Dot(mesh.bounds.center - handle.grip, handle.haft), 0.2f, "the blade lies beyond the handle, the way the haft runs");
            float worst = 90f, gripFar = 0f, posed = 0f;
            int frames = 0;
            float end = Time.time + 4f;
            while (Time.time < end && butcher.Current != Butcher.State.Stuck)
            {
                yield return null;
                if (butcher.Current != Butcher.State.ChopWindup && butcher.Current != Butcher.State.Chop) continue;
                if (butcher.HandingOver) continue;   // (v0.216.4: passing to the other hand, held by both - its own test)
                Vector3 grip = cleaver.TransformPoint(handle.grip);
                bool left = Vector3.Distance(handL.position, grip) < Vector3.Distance(handR.position, grip);
                Transform hand = left ? handL : handR, fore = left ? foreL : foreR;
                Vector3 haft = cleaver.TransformDirection(handle.haft), arm = (hand.position - fore.position).normalized;
                worst = Mathf.Min(worst, 90f - Mathf.Abs(90f - Vector3.Angle(haft, arm)));
                Vector3 fist = left ? Vector3.Lerp(fL0.position, fL3.position, 0.5f) : Vector3.Lerp(fR0.position, fR3.position, 0.5f);
                gripFar = Mathf.Max(gripFar, Vector3.Distance(grip, fist));
                posed = Mathf.Max(posed, butcher.MocapWeight);
                frames++;
            }
            Assert.Greater(frames, 5, "he raised and brought down the cleaver");
            // (laid along the forearm it was 0; across the fist the captured wrist bends it at the least to 38 in the wind-up)
            // (v0.216.4: the wrist snapping the edge forward in the chop - v0.216.2 - lags its aim of 35 by a frame, to 28-29)
            Assert.Greater(worst, 25f, "the haft runs across the fist (degrees off the forearm's line), never on along the arm");
            // (v0.218.3: the wrist turning the cleaver up for the chop sets it 5.1 cm off the fist's knuckles at the most)
            // (v0.218.5: measured from the fingers' middle joints, which close round the haft since v0.218.3 and so move off
            // the grip they were placed by - 6.3 cm at the most, the haft still in the fist)
            Assert.Less(gripFar, 0.065f, "the cleaver's handle stays in his fist (between his curled fingers)");
            Assert.Greater(posed, 0.6f, "his captured chop poses him");
        }

        /// <summary>(v0.216.2, the user: "a čepel má jít vždycky kupředu v tom pohybu, tak se přece seká") In the chop and in the
        /// sweep, wherever the cleaver's head travels fast, its edge leads the way, not its back nor its flat.</summary>
        [UnityTest]
        public IEnumerator TheCleaversEdge_LeadsTheBlade_InTheChopAndTheSweep()
        {
            foreach (bool sweep in new[] { false, true })
            {
                yield return Arena(sweep ? 3.2f : 2.3f);
                Time.captureFramerate = 120;   // (the blow is over in a few frames: sampled finely)
                if (sweep) typeof(Butcher).GetField("nextHeavy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(butcher, 1);
                var blow = sweep ? Butcher.State.Sweep : Butcher.State.Chop;
                yield return Until(() => butcher.Current == blow, 4f);
                Assert.AreEqual(blow, butcher.Current, sweep ? "the sweep" : "the chop");
                float sum = 0f, worst = 0f; int fast = 0;
                while (butcher.Current == blow)
                {
                    yield return null;
                    Vector3 v = butcher.CleaverHeadVelocity, e = butcher.CleaverEdgeNow;
                    if (butcher.Current != blow || v.magnitude < 3f || e == Vector3.zero) continue;
                    float a = Vector3.Angle(e, v);
                    sum += a; worst = Mathf.Max(worst, a); fast++;
                }
                Debug.Log($"[edge] {blow}: {fast} fast frames, mean {sum / Mathf.Max(1, fast):F0} deg, worst {worst:F0} deg");
                Assert.Greater(fast, 1, $"the cleaver's head moves fast in the {blow}");
                Assert.Less(sum / fast, 35f, $"in the {blow} the edge leads the way the head travels (mean degrees off it)");
                Assert.Less(worst, 80f, $"in the {blow} never the back or the flat of the cleaver first");
                TearDown();
                yield return null;
            }
        }

        /// <summary>(v0.216.5, the user: "pořád bych řekl, že si ostřím sekáčku míří k hlavě a ne od sebe") Between the blows -
        /// raised for the chop, pulled back out of the floor, walking - the cleaver's edge faces away from him, never back at
        /// his own head (bent over it after the chop, it faced up into his face).</summary>
        [UnityTest]
        public IEnumerator BetweenTheBlows_TheCleaversEdge_FacesAwayFromHim_NeverAtHisHead()
        {
            foreach (bool on in new[] { false, true })
            {
                Butcher.EdgeAway = on;
                yield return Arena(2.3f);
                Transform cleaver = null, head = null;
                foreach (var t in butcherGo.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Cleaver") cleaver = t;
                    else if (t.name == "Head" && head == null) head = t;
                }
                Assert.IsNotNull(head, "his head");
                var handle = (HeldProp.Handle)typeof(Butcher).GetField("cleaverHandle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(butcher);
                Time.captureFramerate = 60;
                float least = 180f; int frames = 0; bool recovered = false; string leastAt = "";
                float raisedFront = 1f, raisedUp = -1f; int raised = 0, raisedLow = 0; string raisedAt = "";
                int overhead = 0, back = 0;
                float end = Time.time + 6f;
                while (Time.time < end && !(recovered && butcher.Current != Butcher.State.Recover))
                {
                    yield return null;
                    var st = butcher.Current;
                    if (st == Butcher.State.Recover) recovered = true;
                    if (butcher.HandingOver) continue;
                    Vector3 haft = cleaver.TransformDirection(handle.haft).normalized, edge = cleaver.TransformDirection(handle.edge).normalized;
                    // (v0.224.0, the user: "a tady je taky nekdy sekacek obracene") raised over his head, in any move but
                    // the blows themselves, the edge is to the foe, never back
                    if (!Butcher.Cuts(st) && st != Butcher.State.Stuck && cleaver.TransformPoint(handle.grip + handle.haft * 0.7f).y > head.position.y)
                    {
                        overhead++;
                        if (edge.x * butcher.Facing < -0.3f) back++;
                    }
                    if (st != Butcher.State.ChopWindup && st != Butcher.State.Recover && st != Butcher.State.Walk) continue;
                    // (v0.218.3, the user: "řezník pořád u některých útoků má sekáček čepelí nahoru") raised for the chop
                    // the blade stands over his shoulder, behind his head: its edge is to the hero, not away from his head
                    // straight up as it was
                    if (st == Butcher.State.ChopWindup)
                    {
                        if (haft.y > 0.85f)
                        {
                            if (edge.x * butcher.Facing < raisedFront) raisedAt = $"n{raised} haft {haft:F2} edge {edge:F2} t{Time.time:F2}";
                            raisedFront = Mathf.Min(raisedFront, edge.x * butcher.Facing);
                            raisedUp = Mathf.Max(raisedUp, edge.y);
                            if (edge.x * butcher.Facing < 0.6f) raisedLow++;
                            raised++;
                        }
                        continue;
                    }
                    Vector3 blade = cleaver.TransformPoint(handle.grip + handle.haft * 0.7f);
                    Vector3 toHead = head.position - blade;   // (v0.224.0) in the world, not about the haft
                    if (toHead.sqrMagnitude < 0.01f) continue;
                    float ang = Vector3.Angle(edge, toHead);
                    if (ang < least) leastAt = $"{st} t{Time.time:F2} edgeUp {edge.y:F2} haftUp {haft.y:F2}";
                    least = Mathf.Min(least, ang);
                    frames++;
                }
                Debug.Log($"[edge away] {(on ? "on" : "off")}: {frames} frames, the edge at the least {least:F0} deg off his head, at {leastAt}; raised {raised} frames, the edge to the front at the least {raisedFront:F2}, up at most {raisedUp:F2} ({raisedAt}), under 0.6 {raisedLow} frames; over his head {overhead} frames, edge back {back}");
                if (on)
                {
                    Assert.IsTrue(recovered, "he chopped, got stuck and pulled the cleaver out");
                    Assert.Greater(frames, 30, "frames between the blows");
                    Assert.Greater(least, 50f, "the edge never faces his head (degrees off the way to it)");
                    Assert.AreEqual(0, back, "over his head, the edge never faces back, away from the foe");
                    Assert.Greater(raised, 10, "frames with the cleaver raised for the chop");
                    // (v0.218.4: never up even for a frame, it turns aside as it rises - 0.68 at the least)
                    // (v0.225.0: with the finger bones in the fingers the fist meets the raise turned further, and the wrist
                    // turns no faster than SmoothArms lets it - for a few frames the edge faces into the scene, never up or back)
                    Assert.Greater(raisedFront, 0.35f, "raised, the edge faces the hero");
                    Assert.LessOrEqual(raisedLow, 6, "raised, the edge turns to the hero within a tenth of a second");
                    Assert.Less(raisedUp, 0.4f, "raised, the edge never faces up");
                }
                TearDown();
                yield return null;
            }
            Butcher.EdgeAway = true;
        }

        /// <summary>(v0.216.3, the user: "a hák oprav taky") The hook leaves his fist from where he held it, and missed, it is
        /// reeled home on the chain - it leapt 0.7 m out of the fist as it was thrown and was back in it at once from as far
        /// as the chain reaches.</summary>
        [UnityTest]
        public IEnumerator TheHook_LeavesTheFist_AndIsReeledHome_WithoutALeap()
        {
            yield return Arena(7.5f);
            Transform hook = null;
            foreach (var t in butcherGo.GetComponentsInChildren<Transform>(true)) if (t.name == "MeatHook") hook = t;
            Assert.IsNotNull(hook, "the hook");
            yield return Until(() => butcher.Current == Butcher.State.HookWindup, 6f);
            Assert.AreEqual(Butcher.State.HookWindup, butcher.Current, "from afar he throws the hook");
            // (from late in the wind-up: the throw itself is watched)
            yield return Wait(Butcher.HookWindupTime * 0.6f);
            Time.captureFramerate = 60;
            Vector3 last = hook.position;
            float leap = 0f, far = 0f; int reeled = 0, after = 0; bool wasOut = false;
            while (after < 10)
            {
                // (out of its way: it misses and falls back at the chain's end)
                if (butcher.Current == Butcher.State.HookFly) player.transform.position = new Vector3(-25f, 0.05f, 0f);
                yield return null;
                leap = Mathf.Max(leap, Vector3.Distance(hook.position, last));
                last = hook.position;
                far = Mathf.Max(far, Vector3.Distance(hook.position, butcher.transform.position));
                if (butcher.HookReturning) reeled++;
                if (butcher.HookOut) wasOut = true;
                else if (wasOut && !butcher.HookReturning) after++;
                if (reeled + after > 600) break;
            }
            Time.captureFramerate = 0;
            Debug.Log($"[hook] leap {leap:F2} m a frame, far {far:F1} m, reeled {reeled} frames");
            Assert.Greater(far, 5f, "the hook flew out on its chain");
            Assert.Greater(reeled, 10, "missed, it is reeled home on the chain, not back in his fist at once");
            Assert.Less(leap, 0.5f, "no leap of the hook (metres in a frame at 60 fps; it flies at 16 m/s)");
        }

        /// <summary>(v0.216.4) As he turns, he passes the cleaver and the hook from hand to hand before him - they leapt to
        /// the other hand in one frame (1.8 m) as he turned past the camera.</summary>
        [UnityTest]
        public IEnumerator AsHeTurns_TheWeaponsPassFromHandToHand_WithoutALeap()
        {
            yield return Arena(-4f);
            Transform cleaver = null, hook = null;
            foreach (var t in butcherGo.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Cleaver") cleaver = t; else if (t.name == "MeatHook") hook = t;
            }
            yield return Wait(0.5f);
            Time.captureFramerate = 60;
            float before = butcher.CleaverInRight;
            // (turned round at once: the hero behind him)
            typeof(Butcher).GetProperty("Facing").SetValue(butcher, -butcher.Facing);
            player.transform.position = new Vector3(4f * butcher.Facing, 0.05f, 0f);
            Vector3 lc = cleaver.position, lh = hook.position;
            float leap = 0f, leapC = 0f, leapH = 0f; int passing = 0; string leapHAt = "", leapCAt = "";
            for (int n = 0; n < 90; n++)
            {
                yield return null;
                if (butcher.HandingOver)
                {
                    passing++;
                    float dc = Vector3.Distance(cleaver.position, lc);
                    if (dc > leapC) leapCAt = $"n{n} inR {butcher.CleaverInRight:F3}";
                    leapC = Mathf.Max(leapC, dc);
                    float dh = Vector3.Distance(hook.position, lh);
                    if (dh > leapH) leapHAt = $"n{n} inR {butcher.CleaverInRight:F3}";
                    leapH = Mathf.Max(leapH, dh);
                    leap = Mathf.Max(leapC, leapH);
                }
                lc = cleaver.position; lh = hook.position;
            }
            Time.captureFramerate = 0;
            Debug.Log($"[turn] passing {passing} frames, leap {leap:F2} m (cleaver {leapC:F2} at {leapCAt}, hook {leapH:F2} at {leapHAt})");
            Assert.AreNotEqual(Mathf.Round(before), Mathf.Round(butcher.CleaverInRight), "turned, the cleaver is in his other hand");
            Assert.GreaterOrEqual(passing, 15, "passed across over a while, not in a frame");
            Assert.Less(leap, 0.5f, "no leap of either weapon as they pass (metres in a frame at 60 fps)");
        }

        [UnityTest]
        public IEnumerator TheChop_GoesThroughTheShield_AndTheCleaverSticks()
        {
            yield return Arena(2.3f);
            HoldShield();
            float before = health.Model.Current;
            yield return Until(() => butcher.Current == Butcher.State.ChopWindup, 3f);
            Assert.AreEqual(Butcher.State.ChopWindup, butcher.Current, "close in front of him: he raises the cleaver");
            yield return Until(() => butcher.Current == Butcher.State.Stuck, 3f);
            Assert.AreEqual(Butcher.State.Stuck, butcher.Current, "the cleaver bites into the floor");
            Assert.Less(health.Model.Current, before, "the shield did not hold it: a crushing blow");
            yield return Wait(Butcher.StuckTime * 0.8f);
            Assert.AreEqual(Butcher.State.Stuck, butcher.Current, "and it stays stuck a while: the opening");
        }

        [UnityTest]
        public IEnumerator TheSweep_IsHeldByTheShield_AndHeDoesNotReelFromIt()
        {
            // (the shield raised out of his reach and formed first - it holds only once it is hard; then he walks in)
            yield return Arena(3.6f);
            HoldShield();
            var veil = player.GetComponent<VeilController>();
            yield return Until(() => veil.Form == VeilForm.Shield && veil.Hardness >= 0.75f, 2f);
            typeof(Butcher).GetField("nextHeavy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(butcher, 1);
            float before = health.Model.Current;
            int blocks = health.BlockCount;
            yield return Until(() => butcher.Current == Butcher.State.Sweep, 3f);
            Assert.AreEqual(Butcher.State.Sweep, butcher.Current, "the sweep");
            yield return Until(() => butcher.Current != Butcher.State.Sweep, 2f);
            Assert.AreEqual(before, health.Model.Current, 1e-4f, "held on the shield");
            Assert.Greater(health.BlockCount, blocks, "it was a block");
            Assert.IsFalse(butcher.Reeling, "a boss does not reel from a block");
            Assert.Greater(butcher.Poise, 0f, "it filled his poise instead");
        }

        [UnityTest]
        public IEnumerator TheApron_HalvesBlowsFromTheFront_TheBackAndTheHeadTakeMore()
        {
            yield return Arena(12f);
            var src = new GameObject("Blow");
            float Hit(float x, float y)
            {
                src.transform.position = new Vector3(x, y, 0f);
                float h = butcher.Health.Current;
                butcher.ReceiveHit(new DamageInfo { amount = 1f, point = new Vector3(x, y, 0f), kind = DamageKind.Slash, source = src });
                return h - butcher.Health.Current;
            }
            yield return Wait(0.2f);
            float front = Hit(1.2f, 1.2f);
            yield return Wait(0.2f);
            float back = Hit(-1.2f, 1.2f);
            yield return Wait(0.2f);
            float head = Hit(-0.5f, 2.8f);
            Object.Destroy(src);
            Assert.AreEqual(Butcher.FrontShare, front, 1e-3f, "from the front the apron halves it");
            Assert.AreEqual(Butcher.BackShare, back, 1e-3f, "his back is bare");
            Assert.AreEqual(Butcher.BackShare * Butcher.HeadShare, head, 1e-3f, "the sack on his head, double");
            Assert.IsFalse(butcher.Reeling, "no blow makes him reel");
        }

        [UnityTest]
        public IEnumerator Blows_FillHisPoise_UntilHeStaggers()
        {
            yield return Arena(12f);
            var src = new GameObject("Blow");
            src.transform.position = new Vector3(-1.5f, 1.2f, 0f);
            int n = 0;
            while (butcher.Current != Butcher.State.Staggered && n < 10)
            {
                butcher.ReceiveHit(new DamageInfo { amount = 1.25f, point = src.transform.position, kind = DamageKind.Pierce, source = src });
                n++;
                yield return Wait(0.15f);
            }
            Object.Destroy(src);
            Assert.AreEqual(Butcher.State.Staggered, butcher.Current, "his poise broke: he staggers");
            Assert.LessOrEqual(n, 4, "four spear thrusts break it");
            yield return Wait(Butcher.StaggerTime + 0.3f);
            Assert.AreNotEqual(Butcher.State.Staggered, butcher.Current, "and he heaves himself up again");
            Assert.AreEqual(0f, butcher.Poise, 1e-4f);
        }

        [UnityTest]
        public IEnumerator TheHook_TearsTheHeroToHim()
        {
            yield return Arena(6.5f);
            yield return Until(() => butcher.Current == Butcher.State.HookPull, 4f);
            Assert.AreEqual(Butcher.State.HookPull, butcher.Current, "the hook caught him");
            // (v0.120: torn in he flies helpless - once he caught a lip mid-flight and hung there, the pull lost)
            float end = Time.time + 0.5f;
            while (Time.time < end)
            {
                Assert.AreNotEqual(MotorState.LedgeHang, controller.Motor.State, "no lip caught while thrown");
                yield return null;
            }
            Assert.Less(player.transform.position.x, 4.5f, "and tore him in on the chain");
            yield return Until(() => butcher.Current == Butcher.State.ChopWindup || butcher.Current == Butcher.State.Chop, 2f);
            Assert.IsTrue(butcher.Current == Butcher.State.ChopWindup || butcher.Current == Butcher.State.Chop, "a quick chop follows");
        }

        [UnityTest]
        public IEnumerator AMissedHook_BitesTheStone_AndIsARingForTheWhip()
        {
            yield return Arena(6.5f, () => Box("pillar", new Vector3(4f, 2.2f, 0f), new Vector3(0.5f, 2.4f, 4f)));
            yield return Until(() => butcher.Current == Butcher.State.HookStuck, 4f);
            Assert.AreEqual(Butcher.State.HookStuck, butcher.Current, "the hook bit into the pillar");
            Assert.IsNotNull(butcher.HookRing, "a ring for the whip");
            Assert.Less(Mathf.Abs(butcher.HookRing.transform.position.x - 3.75f), 0.4f, "where it struck");
            yield return Wait(Butcher.HookStuckTime + 0.3f);
            Assert.IsNull(butcher.HookRing, "torn free again, no ring");
        }

        // ---------------------------------------------------------------- v0.118

        /// <summary>Takes his life down to <paramref name="share"/> without a blow (no poise, no shrug).</summary>
        void LifeTo(float share)
        {
            float want = Butcher.MaxHealth * share;
            butcher.Health.TryDamage(new DamageInfo { amount = butcher.Health.Current - want });
        }

        [UnityTest]
        public IEnumerator StandingBeforeHim_HeHangsTheHeroOnHisHook_AndStrugglingFreesHim()
        {
            yield return Arena(1.85f);
            yield return Until(() => butcher.Current == Butcher.State.Hold, 3f);
            Assert.AreEqual(Butcher.State.Hold, butcher.Current, "the hook arm shot out and caught him");
            Assert.IsNotNull(controller.Holder, "held");
            yield return Wait(0.2f);
            Assert.Greater(player.transform.position.y, 0.6f, "hanging off the ground before him");
            for (int i = 0; i < Butcher.BreakStruggles + 1 && controller.Holder != null; i++) { input.jump = true; yield return Wait(0.08f); }
            yield return null;
            Assert.IsNull(controller.Holder, "struggled free");
            Assert.AreNotEqual(Butcher.State.Hold, butcher.Current);
        }

        [UnityTest]
        public IEnumerator HeldTooLong_HeIsSlammedDown()
        {
            yield return Arena(1.85f);
            yield return Until(() => butcher.Current == Butcher.State.Hold, 3f);
            Assert.AreEqual(Butcher.State.Hold, butcher.Current);
            float before = health.Model.Current;
            yield return Until(() => butcher.Current == Butcher.State.Recover, Butcher.HoldTime + 1f);
            Assert.IsNull(controller.Holder, "let go of");
            Assert.Less(health.Model.Current, before, "dashed against the floor");
        }

        [UnityTest]
        public IEnumerator BeyondTheHook_HeThrowsMeat_AndItLeavesASlick()
        {
            yield return Arena(10.5f);
            yield return Until(() => butcher.Current == Butcher.State.MeatWindup, 3f);
            Assert.AreEqual(Butcher.State.MeatWindup, butcher.Current, "out of the hook's reach: the meat");
            yield return Until(() => SlickPuddle.All.Count > 0, 3f);
            Assert.Greater(SlickPuddle.All.Count, 0, "it burst into a slick");
            var slick = SlickPuddle.All[0].transform.position;
            Assert.Less(SlickPuddle.GripAt(slick), 0.5f, "where the feet hardly hold");
            Assert.AreEqual(1f, SlickPuddle.GripAt(slick + new Vector3(SlickPuddle.HalfWidth + 0.5f, 0f, 0f)), 1e-4f, "and only there");
        }

        [UnityTest]
        public IEnumerator ShotAtFromTheFront_HeRaisesTheCleaver_AndItTurnsTheArrows()
        {
            yield return Arena(12f);
            var src = new GameObject("Bow"); src.transform.position = new Vector3(6f, 1.5f, 0f);
            bool Shoot(float x) => butcher.ReceiveHit(new DamageInfo { amount = 1f, point = new Vector3(x, 1.6f, 0f), kind = DamageKind.Arrow, source = src });
            yield return Wait(0.2f);
            Assert.IsTrue(Shoot(0.8f), "the first arrow lands");
            Assert.AreEqual(Butcher.State.Guard, butcher.Current, "and up goes the cleaver");
            yield return Wait(0.25f);
            float h = butcher.Health.Current;
            Assert.IsFalse(Shoot(0.8f), "the next is turned");
            Assert.AreEqual(h, butcher.Health.Current, 1e-4f);
            src.transform.position = new Vector3(-6f, 1.5f, 0f);
            Assert.IsTrue(Shoot(-0.8f), "from behind it lands still");
            Object.Destroy(src);
        }

        GameObject Meat(float x) { var m = new GameObject("arena meat"); m.transform.SetParent(root.transform); m.transform.position = new Vector3(x, 4.2f, 0f); m.AddComponent<ButcherCarcass>(); return m; }

        [UnityTest]
        public IEnumerator LowOnLife_HeGoesToFeed_AndABlowToHisHeadTearsHimAway()
        {
            yield return Arena(12f, () => Meat(-4f));
            LifeTo(0.55f);
            yield return Until(() => butcher.Current == Butcher.State.Feed, 8f);
            Assert.AreEqual(Butcher.State.Feed, butcher.Current, "he went to the meat and feeds");
            float h = butcher.Health.Current;
            yield return Wait(0.8f);
            Assert.Greater(butcher.Health.Current, h, "it heals him");
            var src = new GameObject("Blow"); src.transform.position = butcher.transform.position + new Vector3(butcher.Facing * 1.2f, 2.2f, 0f);
            butcher.ReceiveHit(new DamageInfo { amount = 1f, point = src.transform.position, kind = DamageKind.Slash, source = src });
            Object.Destroy(src);
            Assert.AreEqual(Butcher.State.Staggered, butcher.Current, "a blow to his head tears him from it");
        }

        [UnityTest]
        public IEnumerator MeatCutDown_CannotFeedHim()
        {
            GameObject m = null;
            yield return Arena(12f, () => m = Meat(-4f));
            var carcass = m.GetComponent<ButcherCarcass>();
            for (int i = 0; i < ButcherCarcass.CutHits; i++) carcass.ReceiveHit(new DamageInfo { amount = 1f, point = m.transform.position });
            Assert.IsTrue(carcass.IsCut, "the chain parted");
            Assert.IsFalse(carcass.CanFeed);
            LifeTo(0.55f);
            float end = Time.time + 3f;
            bool went = false;
            while (Time.time < end) { went |= butcher.Current == Butcher.State.FeedWalk || butcher.Current == Butcher.State.Feed; yield return null; }
            Assert.IsFalse(went, "nothing to feed on");
        }

        [UnityTest]
        public IEnumerator UnderHalfHisLife_HeRoars_AndHooksFallFromTheRail()
        {
            yield return Arena(6f, () => Box("roof", new Vector3(0f, 9.5f, 0f), new Vector3(60f, 1f, 4f)));
            health.Model.GrantInvulnerability(30f);
            LifeTo(0.45f);
            yield return Until(() => butcher.Current == Butcher.State.Roar, 5f);   // (at once, or once his blow under way is done)
            Assert.AreEqual(Butcher.State.Roar, butcher.Current, "he roars");
            Assert.AreEqual(2, butcher.Phase, "and rages");
            yield return Until(() => Object.FindFirstObjectByType<FallingHook>() != null, 5f);
            var hook = Object.FindFirstObjectByType<FallingHook>();
            Assert.IsNotNull(hook, $"a hook let fall from above (he is {butcher.Current}, phase {butcher.Phase}, engaged {butcher.EngagedWithHero}, hero {player.transform.position - butcher.transform.position:F1})");
            Assert.Less(Mathf.Abs(hook.transform.position.x - player.transform.position.x), 2f, "over the hero");
        }

        [UnityTest]
        public IEnumerator InHisFirstRage_HeTearsAChainOffHisBelt_AndFlingsItAtTheHero()
        {
            yield return Arena(6f);
            float life = health.Model.Current;
            var belt = CrimsonVeil.Core.RigJoint.FindDeep(butcherGo.transform, "Tatter.3.0");
            Assert.IsNotNull(belt, "a chain hangs on his belt");
            Assert.IsFalse(butcher.ChainRipped);
            LifeTo(0.45f);
            yield return Until(() => butcher.ChainRipped, 5f);
            Assert.IsTrue(butcher.ChainRipped, "the roar tears it off");
            Assert.Less(belt.lossyScale.x, 0.01f, "gone from his belt");
            Assert.AreEqual(1, FlungChain.All.Count, "flung");
            var chain = FlungChain.All[0];
            yield return Until(() => chain == null || chain.Landed, 2f);
            Assert.IsTrue(chain != null && chain.Landed, "it falls to the floor");
            Assert.Less(chain.transform.GetComponentInChildren<LineRenderer>().GetPosition(0).y, 0.3f, "and lies on it");
            Assert.IsTrue(chain.Struck || health.Model.Current < life, "it struck the hero on the way");
        }

        [UnityTest]
        public IEnumerator UnderAFifth_HeSpinsWithTheCleaver_ThenReelsDizzy()
        {
            yield return Arena(4.2f);
            health.Model.GrantInvulnerability(30f);
            LifeTo(0.15f);
            yield return Until(() => butcher.Phase == 3, 1f);
            Assert.AreEqual(3, butcher.Phase, "in a frenzy");
            yield return Until(() => butcher.Current == Butcher.State.Spin, 8f);
            Assert.AreEqual(Butcher.State.Spin, butcher.Current, "he spins");
            yield return Until(() => butcher.Current == Butcher.State.Dizzy, Butcher.SpinTime + 1f);
            Assert.AreEqual(Butcher.State.Dizzy, butcher.Current, "and reels dizzy after: open");
        }

        [UnityTest]
        public IEnumerator PressedAgainstHim_TheHeroIsThrownOff()
        {
            yield return Arena(1f);
            yield return Until(() => butcher.Current == Butcher.State.Belly, 3f);
            Assert.AreEqual(Butcher.State.Belly, butcher.Current, "too close: the belly");
            yield return Wait(0.6f);
            Assert.Greater(player.transform.position.x, 2.4f, "thrown off him");
        }
    }
}
