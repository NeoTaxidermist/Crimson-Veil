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
    /// (v0.238.0, the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd." -
    /// "můžou vyrážet i věci z podlahy nebo naopak padat ve vlnách ze stropu") The Butcher's waves on the real hero: each
    /// strikes a hero who stands, and each has its answer in a move - the blood is jumped or dashed through, the falling
    /// meat is crouched under or run from, the hanging meat is slid under - and his bellow lets them loose.
    /// </summary>
    [Category("Hero")]
    public class ButcherWavesPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player, butcherGo;
        ScriptedInput input;
        PlayerHealth health;
        PlayerController controller;
        Butcher butcher;
        int hits;

        GameObject Box(string name, Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
            return b;
        }

        /// <summary>A floor and the hero at <paramref name="heroX"/>, with or without the Butcher at 0.</summary>
        IEnumerator Hall(float heroX, bool withButcher)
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
            if (withButcher)
            {
                butcherGo = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Butcher.prefab"), holder.transform);
                butcherGo.transform.position = Vector3.zero;
                butcherGo.transform.SetParent(null, true);
            }
            player.transform.SetParent(null, true);
            Object.Destroy(holder);
            Time.maximumDeltaTime = 1f / 30f;
            player.SetActive(true);
            if (butcherGo != null) { butcherGo.SetActive(true); butcher = butcherGo.GetComponent<Butcher>(); }
            health = player.GetComponent<PlayerHealth>();
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            hits = 0;
            // (struck is struck: the first blow the full scarf takes for him, the rest cost his life)
            health.Model.Damaged += _ => hits++;
            health.Absorbed += () => hits++;
            yield return null;
            Time.maximumDeltaTime = 1f / 3f;
            // settled on the floor
            yield return Wait(0.4f);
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
            foreach (var g in Object.FindObjectsByType<BloodGeyser>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<HangingCarcass>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<FallingHook>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<ButcherMeat>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
            foreach (var g in Object.FindObjectsByType<ButcherCarcass>(FindObjectsSortMode.None)) Object.Destroy(g.gameObject);
        }

        /// <summary>(v0.241.0) His wave's meat let down where a side of meat already hangs in the hall hangs in front of it,
        /// not through it - and strikes all the same.</summary>
        [UnityTest]
        public IEnumerator TheFallingMeat_HangsInFrontOfTheHallsOwn_NotThroughIt()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            var hall = new GameObject("HallMeat").AddComponent<ButcherCarcass>();
            hall.transform.position = new Vector3(HeroX + 0.1f, 3.5f, 0f);
            yield return null;
            var at = HangingCarcass.Drop(HeroX, 8.4f, 0f, 0f, null, null, null);
            var away = HangingCarcass.Drop(HeroX + 5f, 8.4f, 0f, 0f, null, null, null);
            Assert.That(at.Z, Is.LessThan(hall.transform.position.z - 0.4f), "in front of the hall's own meat");
            Assert.AreEqual(0f, away.Z, 1e-4f, "away from it, in the wave's own row");
            yield return Wait(HangingCarcass.Warning + 0.6f);
            Assert.AreEqual(1, hits, "and it still comes down on his head");
        }

        static IEnumerator Wait(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !done()) yield return null;
        }

        float HeroX => player.transform.position.x;

        [UnityTest]
        public IEnumerator TheBlood_StrikesAHeroStandingOnIt_AndAJumpClearsIt()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            BloodGeyser.Raise(HeroX, 0f, 0f, null, null);
            yield return Wait(ArenaWaves.Warning + 0.3f);
            Assert.AreEqual(1, hits, "standing on the crack, the blood strikes him");

            // the next: jumped as it cracks open
            yield return Wait(1.2f);
            hits = 0;
            BloodGeyser.Raise(HeroX, 0f, 0f, null, null);
            yield return Wait(ArenaWaves.Warning - 0.2f);
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.6f);
            input.jumpHeld = false;
            yield return Wait(0.5f);
            Assert.AreEqual(0, hits, "jumped, the blood bursts under him");
        }

        [UnityTest]
        public IEnumerator TheBlood_IsDashedThrough()
        {
            yield return Hall(-1.2f, false);
            Time.captureFramerate = 60;
            var g = BloodGeyser.Raise(0f, 0f, 0f, null, null);
            yield return Until(() => g.Burst, ArenaWaves.Warning + 0.2f);
            input.dash = true;   // (facing on, towards it)
            yield return Wait(0.5f);
            Assert.That(HeroX, Is.GreaterThan(BloodGeyser.HalfWidth), "through it to the other side");
            Assert.AreEqual(0, hits, "the dash slips through the blood");
            Assert.That(health.DashDodges, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator TheFallingMeat_StrikesAStandingHero_ButNotACrouchingOne()
        {
            yield return Hall(0f, false);
            Time.captureFramerate = 60;
            HangingCarcass.Drop(HeroX, 8.4f, 0f, 0f, null, null, null);
            yield return Wait(HangingCarcass.Warning + 0.6f);
            Assert.AreEqual(1, hits, "it comes down on his head");

            yield return Wait(1.2f);
            foreach (var c in HangingCarcass.All.ToArray()) Object.Destroy(c.gameObject);
            hits = 0;
            input.aimY = -1f;   // (down held: crouched)
            yield return Wait(0.2f);
            var low = HangingCarcass.Drop(HeroX, 8.4f, 0f, 0f, null, null, null);
            yield return Wait(HangingCarcass.Warning + 0.6f);
            Assert.AreEqual(HangingCarcass.Stage.Hanging, low.Now);
            Assert.AreEqual(0, hits, $"crouched, it stops over him (its lowest point {low.Bottom:0.00} m)");
        }

        [UnityTest]
        public IEnumerator TheHangingMeat_ThrowsBackAStandingHero_ButASlideGoesUnderIt()
        {
            yield return Hall(-2.5f, false);
            Time.captureFramerate = 60;
            var c = HangingCarcass.Drop(0f, 8.4f, 0f, 0f, null, null, null);
            yield return Until(() => c.Now == HangingCarcass.Stage.Hanging, 3f);
            input.moveX = 1f;
            yield return Wait(0.9f);
            input.moveX = 0f;
            Assert.That(hits, Is.GreaterThan(0), "walking upright into the meat");
            Assert.That(HeroX, Is.LessThan(0f), "he is thrown back from it, not through");

            // the next one: slid under
            yield return Wait(1.2f);
            foreach (var k in HangingCarcass.All.ToArray()) Object.Destroy(k.gameObject);
            controller.Teleport(new Vector3(-2.5f, 0.05f, 0f));
            yield return Wait(0.3f);
            hits = 0;
            c = HangingCarcass.Drop(0f, 8.4f, 0f, 0f, null, null, null);
            yield return Until(() => c.Now == HangingCarcass.Stage.Hanging, 3f);
            input.aimY = -1f;
            yield return Wait(0.15f);
            input.dash = true;   // (crouched: the slide)
            yield return Wait(0.7f);
            input.aimY = 0f;
            yield return Wait(0.3f);
            Assert.That(HeroX, Is.GreaterThan(HangingCarcass.HalfWidth), "slid under it to the other side");
            Assert.AreEqual(0, hits, "the slide passes under the meat");
        }

        [UnityTest]
        public IEnumerator TheButcher_ShovesHisHangingMeatAside_AndItSwingsBackBehindHim()
        {
            yield return Hall(-8f, false);
            Time.captureFramerate = 60;
            var him = new GameObject("Butcher stand-in");
            him.transform.position = new Vector3(-3f, 0f, 0f);
            var c = HangingCarcass.Drop(0f, 8.4f, 0f, 0f, null, null, him);
            yield return Until(() => c.Now == HangingCarcass.Stage.Hanging, 3f);
            // wading in from the left: it is pushed off before him (its foot to the right)
            for (float t = 0f; t < 0.8f; t += Time.deltaTime) { him.transform.position = new Vector3(Mathf.Lerp(-3f, -0.3f, t / 0.8f), 0f, 0f); yield return null; }
            float before = Mathf.DeltaAngle(0f, c.transform.eulerAngles.z);
            Assert.That(before, Is.GreaterThan(15f), "shoved aside ahead of him");
            // and through: it falls in behind him, then hangs still again once he has gone on
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { him.transform.position = new Vector3(Mathf.Lerp(-0.3f, 0.5f, t / 0.5f), 0f, 0f); yield return null; }
            float behind = Mathf.DeltaAngle(0f, c.transform.eulerAngles.z);
            Assert.That(behind, Is.LessThan(-10f), "swung behind him as he passes");
            him.transform.position = new Vector3(4f, 0f, 0f);
            yield return Wait(1.6f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, c.transform.eulerAngles.z)), Is.LessThan(8f), "hanging again");
            Object.Destroy(him);
        }

        [UnityTest]
        public IEnumerator HisBellow_LetsDownTheMeat_WithAGapAwayFromTheHero_AndThenTheBlood()
        {
            yield return Hall(7f, true);
            health.Model.GrantInvulnerability(60f);   // (what is looked at is the waves, not his blows meanwhile)
            input.moveX = -0.01f;
            yield return Until(() => butcher.Current == Butcher.State.Bellow, Butcher.WaveFirst + 4f);
            Assert.AreEqual(Butcher.State.Bellow, butcher.Current, "he bellows within a while of seeing the hero");
            yield return Wait(Butcher.BellowCall + 0.1f);
            var meat = HangingCarcass.All.Select(k => k.X).OrderBy(x => x).ToArray();
            Assert.That(meat.Length, Is.GreaterThan(6), "a row of meat over the hall");
            Assert.That(meat.Any(x => Mathf.Abs(x - HeroX) < Butcher.MeatSpacing * 0.5f + HangingCarcass.HalfWidth + 0.3f), "some comes down on or by him");
            // the gap: the widest stretch without meat that is not the room left round the Butcher himself
            float bx = butcher.transform.position.x, widest = 0f, gapAt = 0f;
            for (int i = 1; i < meat.Length; i++)
                if (meat[i] - meat[i - 1] > widest && !(meat[i - 1] < bx && meat[i] > bx))
                { widest = meat[i] - meat[i - 1]; gapAt = (meat[i] + meat[i - 1]) * 0.5f; }
            Assert.That(widest, Is.GreaterThan(2f * Butcher.MeatGapHalf), "a gap in the row");
            Assert.That(Mathf.Abs(gapAt - HeroX), Is.GreaterThan(Butcher.MeatGapHalf), "the gap is not where he stands");
            Assert.That(Mathf.Abs(gapAt - bx), Is.GreaterThan(Mathf.Abs(HeroX - bx)), "the gap is away from the Butcher, not into his reach");

            // the next bellow sends the blood along the floor to both walls
            foreach (var k in HangingCarcass.All.ToArray()) Object.Destroy(k.gameObject);
            yield return Until(() => butcher.Current != Butcher.State.Bellow, 3f);
            // (v0.247.0: the hall rests WaveEvery s once the meat is hoisted again, not from his last bellow)
            yield return Until(() => butcher.Current == Butcher.State.Bellow, HangingCarcass.Warning + HangingCarcass.Lasts + Butcher.WaveEvery + 6f);
            yield return Wait(Butcher.BellowCall + 0.1f);
            var blood = BloodGeyser.All.Select(b => b.X).ToArray();
            Assert.That(blood.Length, Is.GreaterThan(30), "blood the length of the hall");
            Assert.That(blood.Min(), Is.LessThan(-18f)); Assert.That(blood.Max(), Is.GreaterThan(18f));
        }

        /// <summary>(v0.239.0) Felled as he bellows, his shambles fall still: the meat he called never comes down on the
        /// hero after him.</summary>
        [UnityTest]
        public IEnumerator FelledAsHeBellows_NoMeatComesDownAfterHim()
        {
            yield return Hall(7f, true);
            input.moveX = -0.01f;
            yield return Until(() => butcher.Current == Butcher.State.Bellow, Butcher.WaveFirst + 4f);
            yield return Wait(Butcher.BellowCall + 0.1f);
            Assert.That(HangingCarcass.All.Count, Is.GreaterThan(0), "the meat called");
            hits = 0;
            butcher.Kill();
            yield return Wait(3f);
            Assert.AreEqual(0, HangingCarcass.All.Count, "none of it came down");
            Assert.AreEqual(0, BloodGeyser.All.Count);
            Assert.AreEqual(0, hits, "nothing struck the hero after the Butcher fell");
        }

        void Set(string field, object value) =>
            typeof(Butcher).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(butcher, value);

        float Get(string field) =>
            (float)typeof(Butcher).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(butcher);

        static int Hooks => Object.FindObjectsByType<FallingHook>(FindObjectsSortMode.None).Length;

        /// <summary>(v0.247.0, the user: "někdy dokonce oboje pošle přímo proti sobě. A to je fakt nehratelné") Raging, his
        /// blood says so only once the meat is hoisted again - never along the floor under it; while his wave is in the
        /// hall his count to the next waits and no hook falls on the hero, and he begins no blow with his wave at him;
        /// his hook comes again only a while after the hall is clear.</summary>
        [UnityTest]
        public IEnumerator Raging_HisBloodComesOnlyOnceTheMeatIsHoisted_AndNothingElseOfHisMeanwhile()
        {
            yield return Hall(7f, true);
            health.Model.GrantInvulnerability(120f);   // (what is looked at is what he lets loose, not what it does)
            butcher.Health.TryDamage(new DamageInfo { amount = Butcher.MaxHealth * 0.55f });
            yield return Until(() => butcher.Phase == 2 && butcher.Current == Butcher.State.Walk, 10f);
            Assert.AreEqual(2, butcher.Phase, "raging");
            Set("fightOn", true); Set("waveTurn", 0); Set("waveTimer", 0f);
            yield return Until(() => BloodGeyser.All.Count > 0, 8f);
            Assert.That(HangingCarcass.All.Count, Is.GreaterThan(6), "his meat called");
            Assert.That(BloodGeyser.All.Count, Is.GreaterThan(30), "and his blood with the same bellow");
            float meatOver = HangingCarcass.All.Max(k => k.StrikesAt) + HangingCarcass.Lasts;
            float bloodSays = BloodGeyser.All.Min(b => b.StrikesAt) - ArenaWaves.Warning;
            Assert.That(bloodSays, Is.GreaterThanOrEqualTo(meatOver + ArenaWaves.Breather - 0.01f),
                        $"the blood's first warning {bloodSays:0.00} s after the bellow, the meat hoisted at {meatOver:0.00} s");

            Set("rainTimer", 0f);
            var watch = new WaveWatch();
            Time.timeScale = 2f;
            yield return watch.Through(butcher.Waves, () => butcher.Current.ToString(), () => Get("waveTimer"), () => Hooks, () => HeroX);
            Assert.IsEmpty(watch.Faults, watch.ToString());
            yield return Until(() => Hooks > 0, 6f);
            Time.timeScale = 1f;
            Assert.That(Hooks, Is.GreaterThan(0), "the hall clear, his hook falls again");
            Assert.That(Time.time - watch.Over, Is.GreaterThanOrEqualTo(ArenaWaves.AloneAfter - 0.15f), "but only a while after his wave was over");
        }
    }
}
