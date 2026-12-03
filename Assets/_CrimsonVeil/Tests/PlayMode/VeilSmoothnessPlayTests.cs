using System.Collections;
using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CrimsonVeil.Tests
{
    /// <summary>The user: "no strand may break sharply, it must always stay smooth". The real hero is put through his
    /// moves and every frame the sharpest bend of every strand of his scarf is measured (VeilRenderer.SharpestKink).</summary>
    [Category("Veil")]
    public class VeilSmoothnessPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        /// <summary>The sharpest break allowed (m off the smooth curve through its neighbours, VeilRenderer.SharpestKink):
        /// on the spine (standing, walking, running - the concept's S) and while the cloth's physics carries the scarf
        /// (a fall, a landing, a turn), where it whips about far faster.</summary>
        public const float MaxKinkOnSpine = 0.012f, MaxKinkInPhysics = 0.05f;

        GameObject root, player;
        ScriptedInput input;
        VeilRenderer renderer;
        float worst, worstPhysics;
        string worstAt, worstPhysicsAt;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            root = new GameObject("SmoothRoom");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(400f, 1f, 4f);
            var holder = new GameObject("Holder");
            holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            player.GetComponent<PlayerController>().InputSource = input;
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            player.transform.SetParent(null, true);
            Object.Destroy(holder);
            player.SetActive(true);
            renderer = player.GetComponent<VeilRenderer>();
            worst = worstPhysics = 0f;
            worstAt = worstPhysicsAt = "";
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(player);
            Object.Destroy(root);
        }

        IEnumerator Watch(string phase, float seconds)
        {
            float end = Time.time + seconds;
            float phaseWorst = 0f; string pw = "";
            using var rec = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts, "CV.VeilRenderer", 600);
            while (Time.time < end)
            {
                yield return new WaitForEndOfFrame();
                float k = renderer.SharpestBodyKink(out int strand, out int sample);
                if (k > phaseWorst) { phaseWorst = k; pw = $"strand {strand} sample {sample} on the spine {renderer.SpineWeight:F2}"; }
                bool spine = renderer.SpineWeight > 0.9f;
                if (spine && k > worst) { worst = k; worstAt = $"{phase}, strand {strand}, sample {sample}"; }
                if (!spine && k > worstPhysics) { worstPhysics = k; worstPhysicsAt = $"{phase}, strand {strand}, sample {sample}"; }
            }
            double sum = 0; int cnt = rec.Count; for (int i = 0; i < cnt; i++) sum += rec.GetSample(i).Value;
            Debug.Log($"[smooth] {phase}: sharpest break {phaseWorst * 1000f:F1} mm, {pw}; drawing {(cnt > 0 ? sum / cnt * 1e-6 : 0):F2} ms");
        }

        [UnityTest]
        public IEnumerator TheScarf_FlingsDropsOfInk_BesideItsSheaf()
        {
            yield return Watch("idle", 2.5f);
            var go = GameObject.Find("VeilDrops");
            Assert.IsNotNull(go, "the drops are drawn");
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            var cols = mesh.colors;
            var verts = mesh.vertices;
            int shown = 0;
            float neckX = player.transform.position.x;
            for (int v = 0; v < cols.Length; v += 4)
            {
                if (cols[v].a < 0.05f) continue;
                shown++;
                Vector3 c = (verts[v] + verts[v + 1] + verts[v + 2] + verts[v + 3]) * 0.25f;
                Assert.Greater(Mathf.Abs(c.x - neckX), 0.4f, "flung off the sheaf, not at the neck");
                Assert.Greater(c.y, 0.05f, "above the floor");
            }
            Assert.GreaterOrEqual(shown, VeilDrops.Count / 3, "a good scatter of drops out at once");
        }

        [UnityTest]
        public IEnumerator WithAWeaponInHand_HeHasNoScarf_OnlyFibresRoundHisArm()
        {
            // the user: the scarf becomes the weapon - with it in hand he has only his collar, fibres lightly wound
            // round his arm and the weapon (the concept's scarf beside the weapons is its mistake)
            yield return Watch("idle", 1f);
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in System.Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            foreach (var form in new[] { VeilForm.Sword, VeilForm.Spear, VeilForm.Bow })
            {
                veil.SetForm(form);
                yield return Watch(form.ToString(), 1.4f);
                Assert.IsNull(GameObject.Find("VeilNeckScarf"), "no scarf drawn at the neck");
                var cloth = GameObject.Find("VeilCloth").GetComponent<MeshFilter>().sharedMesh;
                var verts = cloth.vertices;
                var cols = cloth.colors;
                float neckX = veil.Anchor.position.x;
                int behind = 0;
                for (int v = 0; v < verts.Length; v++)
                    if (cols[v].a > 0.15f && (verts[v].x - neckX) * veil.Facing < -0.35f) behind++;
                Assert.AreEqual(0, behind, $"{form}: nothing of the veil streams behind him");
                var ink = GameObject.Find("VeilWeaponInk");
                Assert.IsNotNull(ink, "the fibres round his arm and the weapon");
                Assert.IsTrue(ink.activeSelf, $"{form}: shown while he holds it");
                veil.SetForm(VeilForm.Flow);
                yield return Watch("loose again", 1.5f);
                Assert.IsFalse(ink.activeSelf, "gone once the veil is the scarf again");
            }
        }

        [UnityTest]
        public IEnumerator ShotAfterShot_TheNockedArrow_StaysOnTheStringAsHeDraws()
        {
            // the user: "nějak problikávají šípy" - shot after shot from the bow held, a press while the next arrow was
            // being nocked hid it again for a moment (the wait for a bow to form, meant for a shot out of the cloth)
            yield return Watch("idle", 1f);
            var veil = player.GetComponent<VeilController>();
            veil.Unlock(VeilForm.Bow);
            input.cast = VeilForm.Bow;
            float first = Time.time + 3f;
            while (Time.time < first && !(veil.ShapeForm == VeilForm.Bow && Time.time - veil.LastArrowAt < 0.1f)) yield return null;
            Assert.Less(Time.time - veil.LastArrowAt, 0.1f, "the first arrow is loosed");
            // the next arrow is nocked a moment later; press while it is still coming onto the string
            float looseAt = veil.LastArrowAt, wait = Time.time + 2f;
            while (Time.time < wait && renderer.ArrowShown < 0.35f) yield return null;
            Assert.That(renderer.ArrowShown, Is.InRange(0.35f, 0.99f), "caught as it is nocked");
            float atPress = renderer.ArrowShown, least = atPress;
            input.cast = VeilForm.Bow;
            float until = Time.time + 1.5f;
            while (Time.time < until && Mathf.Approximately(veil.LastArrowAt, looseAt))
            {
                yield return new WaitForEndOfFrame();
                if (Mathf.Approximately(veil.LastArrowAt, looseAt)) least = Mathf.Min(least, renderer.ArrowShown);
                yield return null;
            }
            Debug.Log($"[arrow] shown {atPress:F2} at the press, least {least:F2} until it flew");
            Assert.AreNotEqual(looseAt, veil.LastArrowAt, "the second arrow is loosed");
            Assert.GreaterOrEqual(least, atPress - 0.05f, "it stays on the string until it flies");
        }

        [UnityTest]
        public IEnumerator TheShield_IsASphereOfSwirlingInk_NotAHoop()
        {
            // the concept (veil_forms_v1, panel 5): translucent washes swirl inside the ring, round the hero
            yield return Watch("idle", 1f);
            var veil = player.GetComponent<VeilController>();
            veil.Unlock(VeilForm.Shield);
            input.held = VeilForm.Shield;
            input.cast = VeilForm.Shield;
            yield return Watch("shield", 1.2f);
            var orb = GameObject.Find("VeilShieldOrb");
            Assert.IsNotNull(orb, "the inside of the shield is drawn");
            Assert.IsTrue(orb.activeSelf, "shown while the shield is up");
            var verts = orb.GetComponent<MeshFilter>().sharedMesh.vertices;
            var cols = orb.GetComponent<MeshFilter>().sharedMesh.colors;
            Vector3 centre = Vector3.zero; int n = 0; float inner = float.MaxValue, outer = 0f;
            foreach (var v in verts) { centre += v; n++; }
            centre /= Mathf.Max(1, n);
            for (int i = 0; i < verts.Length; i++)
            {
                if (cols[i].a < 0.1f) continue;
                Assert.IsFalse(float.IsNaN(verts[i].x) || float.IsNaN(verts[i].y), "no broken geometry");
                float r = Vector2.Distance(verts[i], centre);
                inner = Mathf.Min(inner, r); outer = Mathf.Max(outer, r);
            }
            Assert.Less(inner, VeilFormLibrary.ShieldRadius * 0.45f, "the ink swirls in near the middle");
            Assert.Greater(outer, VeilFormLibrary.ShieldRadius * 0.75f, "and out to the ring");
            input.held = null;
            yield return Watch("down", 1.5f);
            Assert.IsFalse(orb.activeSelf, "gone once the shield is down");
        }

        [UnityTest]
        public IEnumerator NoStrandOfTheScarf_EverBendsSharply()
        {
            yield return Watch("settle", 1f);
            yield return Watch("idle", 3f);
            input.moveX = 0.45f;
            yield return Watch("walk", 2f);
            input.moveX = 1f;
            yield return Watch("run", 2f);
            input.moveX = 0f;
            yield return Watch("stop", 1.5f);
            input.jump = true; input.jumpHeld = true;
            yield return Watch("jump", 0.4f);
            input.jumpHeld = false;
            yield return Watch("fall", 1.2f);
            input.moveX = -1f;
            yield return Watch("turn and run back", 2f);
            input.jump = true; input.jumpHeld = true;
            yield return Watch("running jump", 0.5f);
            input.jumpHeld = false;
            yield return Watch("landing", 1.2f);
            input.moveX = 0f;
            yield return Watch("idle again", 3f);
            Assert.Less(worst, MaxKinkOnSpine, $"a strand broke sharply on the spine ({worst * 1000f:F1} mm) - {worstAt}");
            Assert.Less(worstPhysics, MaxKinkInPhysics, $"a strand broke sharply in the cloth's physics ({worstPhysics * 1000f:F1} mm) - {worstPhysicsAt}");
        }
    }
}
