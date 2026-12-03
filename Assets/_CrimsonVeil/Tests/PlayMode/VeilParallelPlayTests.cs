using System.Collections;
using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// The scarf's strands drawn side by side on the worker threads (v0.205.6, the user: optimise, but the scarf's
    /// quality must stay) draw exactly what they drew one after another: in the same frame both ways, every vertex,
    /// normal, colour and datum of the cloth the same to the bit - loose, running, jumping, and set into each weapon.
    /// </summary>
    [Category("Veil")]
    public class VeilParallelPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        GameObject root, player;
        ScriptedInput input;
        VeilRenderer renderer;
        int compared;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            VeilRenderer.ParallelStrands = true;
            root = new GameObject("ParallelRoom");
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
            compared = 0;
        }

        [TearDown]
        public void TearDown()
        {
            VeilRenderer.ParallelStrands = true;
            Object.Destroy(player);
            Object.Destroy(root);
        }

        /// <summary>This frame's strands drawn again one after another and side by side, from the same state.</summary>
        void Compare(string phase)
        {
            var t = typeof(VeilRenderer);
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var heading = (float[])t.GetField("curlHeading", Any).GetValue(renderer);
            var turns = (float[])t.GetField("curlTurnsNow", Any).GetValue(renderer);
            var verts = (Vector3[])t.GetField("vertices", Any).GetValue(renderer);
            var normals = (Vector3[])t.GetField("normals", Any).GetValue(renderer);
            var colors = (Color[])t.GetField("colors", Any).GetValue(renderer);
            var uv2 = (Vector2[])t.GetField("uv2", Any).GetValue(renderer);
            float[] h0 = (float[])heading.Clone(), t0 = (float[])turns.Clone();

            System.Array.Clear(verts, 0, verts.Length);
            VeilRenderer.ParallelStrands = false;
            renderer.DrawStrands();
            var vS = (Vector3[])verts.Clone(); var nS = (Vector3[])normals.Clone(); var cS = (Color[])colors.Clone(); var uS = (Vector2[])uv2.Clone();
            float[] hS = (float[])heading.Clone(), tS = (float[])turns.Clone();

            System.Array.Copy(h0, heading, h0.Length);
            System.Array.Copy(t0, turns, t0.Length);
            System.Array.Clear(verts, 0, verts.Length);   // (all of it written again, or the test would see the old)
            VeilRenderer.ParallelStrands = true;
            renderer.DrawStrands();

            for (int i = 0; i < verts.Length; i++)
            {
                if (verts[i] != vS[i] || verts[i].x != vS[i].x || verts[i].y != vS[i].y || verts[i].z != vS[i].z)
                    Assert.Fail($"{phase}: vertex {i} {verts[i]:F6} side by side, {vS[i]:F6} one after another");
                if (normals[i].x != nS[i].x || normals[i].y != nS[i].y || normals[i].z != nS[i].z) Assert.Fail($"{phase}: normal {i}");
                if (colors[i] != cS[i]) Assert.Fail($"{phase}: colour {i}");
                if (uv2[i].x != uS[i].x || uv2[i].y != uS[i].y) Assert.Fail($"{phase}: datum {i}");
            }
            for (int s = 0; s < heading.Length; s++)
                if (heading[s] != hS[s] || turns[s] != tS[s]) Assert.Fail($"{phase}: whorl {s}");
            compared++;
        }

        IEnumerator Phase(string phase, float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return new WaitForEndOfFrame();
                Compare(phase);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SideBySide_DrawsTheSame_ToTheBit()
        {
            yield return new WaitForSeconds(0.5f);
            yield return Phase("standing", 0.5f);
            input.moveX = 1f;
            yield return Phase("running", 0.8f);
            input.jump = true; input.jumpHeld = true;
            yield return Phase("jumping", 0.6f);
            input.jumpHeld = false; input.moveX = -1f;
            yield return Phase("turning round", 0.8f);
            input.moveX = 0f;
            foreach (var form in new[] { VeilForm.Sword, VeilForm.Spear, VeilForm.Whip, VeilForm.Bow, VeilForm.Shield })
            {
                input.held = form;
                input.cast = form;
                yield return Phase(form.ToString(), 0.7f);
                input.held = null;
                yield return Phase(form + " released", 0.4f);
            }
            Debug.Log($"[parallel] {compared} frames compared, every one the same to the bit");
            Assert.Greater(compared, 40, "frames compared");
        }
    }
}
