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
        public IEnumerator WithAWeaponInHand_AScarfStillStreamsFromHisNeck()
        {
            // the concept (veil_forms_v1, panels 2-6): whatever weapon he holds, a scarf of ink still streams back
            yield return Watch("idle", 1f);
            var neck = GameObject.Find("VeilNeckScarf");
            Assert.IsTrue(neck == null || !neck.activeSelf, "no second scarf while the veil is the scarf itself");
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in System.Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
            veil.SetForm(VeilForm.Sword);
            yield return Watch("sword", 1.2f);
            neck = GameObject.Find("VeilNeckScarf");
            Assert.IsNotNull(neck, "a scarf at his neck");
            Assert.IsTrue(neck.activeSelf, "shown while he holds the sword");
            var mesh = neck.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices;
            var cols = mesh.colors;
            float neckX = veil.Anchor.position.x, farthest = 0f, maxA = 0f;
            for (int v = 0; v < verts.Length; v++)
            {
                if (cols[v].a < 0.05f) continue;
                maxA = Mathf.Max(maxA, cols[v].a);
                farthest = Mathf.Max(farthest, (verts[v].x - neckX) * -veil.Facing);
            }
            Assert.Greater(maxA, 0.5f, "drawn, not a ghost");
            Assert.Greater(farthest, 1.2f, "it streams back behind him");
            veil.SetForm(VeilForm.Flow);
            yield return Watch("loose again", 1.5f);
            Assert.IsFalse(neck.activeSelf, "gone once the veil is the scarf again");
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
