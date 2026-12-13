using System.Collections;
using System.Collections.Generic;
using CrimsonVeil.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// (v0.252.0, the user: the terrain's textures look flat, in the test room too) The ground as the game draws it: a
    /// block that wears the shader's ground look is fitted stone - dark joints, lit rims - with a lighter lip under its
    /// top edge and shade below; without it the same block is one flat value. A terrain's body gets the look by its own
    /// flag, and a plain mesh that only wears the same material (an urn, a plinth) stays as it was.
    /// (What the meshes and the saved materials carry is in the edit-mode GroundLookTests.)
    /// </summary>
    [Category("World")]
    public class GroundLookPlayTests
    {
        const int Wide = 320, High = 240;
        const float HalfHeight = 3f, TopY = 1f;

        readonly List<Object> made = new List<Object>();
        Camera cam;

        [SetUp]
        public void SetUp()
        {
            var go = new GameObject("GroundLookCamera");
            made.Add(go);
            cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = HalfHeight;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.enabled = false;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
        }

        /// <summary>The test room's stone (LevelKitMaterials.TestGround) or the walkable rock (PlayGround), made by hand:
        /// play-mode tests do not see the editor's material kit.</summary>
        Material Stone(float value, bool ground, bool everyFace, float topY)
        {
            var m = new Material(Shader.Find("CrimsonVeil/Silhouette"));
            made.Add(m);
            m.SetColor("_BaseColor", new Color(value, value, value));
            m.SetFloat("_GrainStrength", 0f);
            m.SetFloat("_MistStrength", 0f);
            m.SetFloat("_EdgeLight", 0f);
            m.SetFloat("_VertexTint", 1f);
            if (!ground) return m;
            m.EnableKeyword("_GROUND_ON");
            m.SetFloat("_GroundAll", everyFace ? 1f : 0f);
            m.SetFloat("_GroundTopY", topY);
            m.SetFloat("_GroundScale", 1f);
            m.SetVector("_GroundBeds", new Vector4(0.75f, 1.5f, 0f, 0f));
            m.SetFloat("_GroundWash", 0.3f);
            m.SetFloat("_GroundEmboss", 0.9f);
            m.SetFloat("_GroundBevel", 0.07f);
            m.SetFloat("_GroundGlint", 0.06f);
            m.SetFloat("_GroundLip", 0.14f);
            m.SetFloat("_GroundLipDepth", 0.3f);
            m.SetFloat("_GroundLipTail", 0.4f);
            m.SetFloat("_GroundDeep", 0.4f);
            m.SetFloat("_GroundDeepDepth", 3f);
            return m;
        }

        /// <summary>A block 12 m broad and 4 m tall with its top at <see cref="TopY"/>, face on to the camera.</summary>
        GameObject Cube(Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            made.Add(go);
            go.transform.position = new Vector3(0f, TopY - 2f, 0f);
            go.transform.localScale = new Vector3(12f, 4f, 2f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>A frame, and then the block's shader ready for a still. The editor compiles a shader's variant in
        /// the background the first time it is drawn and draws a plain placeholder until it has it; after a switch of
        /// platform (an Android build) or an import of the shader every variant is new again. A still taken then shows
        /// one flat value and no stone: so the block is drawn once and the compiler waited for.
        /// (<c>ShaderUtil.allowAsyncCompilation = false</c> round <c>Camera.Render</c> does not help under URP.)</summary>
        IEnumerator Drawn()
        {
            yield return null;
#if UNITY_EDITOR
            Shoot();
            for (int i = 0; i < 600 && UnityEditor.ShaderUtil.anythingCompiling; i++) yield return null;
#endif
        }

        /// <summary>A face 12 m broad and 4 m tall with its top at <see cref="TopY"/>, every vertex of it with the same
        /// ground flag in its colour's alpha (a terrain body's way of telling the shader what it is).</summary>
        GameObject Face(Material m, float flag)
        {
            var mesh = new Mesh();
            made.Add(mesh);
            mesh.vertices = new[] { new Vector3(-6f, -4f, 0f), new Vector3(6f, -4f, 0f), new Vector3(6f, 0f, 0f), new Vector3(-6f, 0f, 0f) };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            var tone = new Color(1f, 1f, 1f, flag);
            mesh.colors = new[] { tone, tone, tone, tone };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            var go = new GameObject("Face");
            made.Add(go);
            go.transform.position = new Vector3(0f, TopY, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>The picture's brightness, row by row from the bottom.</summary>
        float[,] Shoot()
        {
            var rt = RenderTexture.GetTemporary(Wide, High, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels32();
            Object.DestroyImmediate(tex);
            var lum = new float[High, Wide];
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Wide; x++)
                    lum[y, x] = px[y * Wide + x].r / 255f;
            return lum;
        }

        /// <summary>The picture's row at a depth under the block's top.</summary>
        static int Row(float under) => Mathf.RoundToInt((TopY - under + HalfHeight) / (2f * HalfHeight) * High);

        /// <summary>The brightness of the face between two depths under its top (its middle, clear of the ends).</summary>
        static List<float> Band(float[,] lum, float fromUnder, float toUnder)
        {
            var all = new List<float>();
            for (int y = Row(toUnder); y <= Row(fromUnder); y++)
                for (int x = Wide / 8; x < Wide * 7 / 8; x++)
                    all.Add(lum[y, x]);
            all.Sort();
            return all;
        }

        static float Mean(List<float> sorted) { float s = 0f; foreach (float f in sorted) s += f; return s / sorted.Count; }
        static float Spread(List<float> sorted) => sorted[sorted.Count * 95 / 100] - sorted[sorted.Count * 5 / 100];

        [UnityTest]
        public IEnumerator ABlockOfTheTestRoom_IsFittedStone_WithAMoonlitLip_NotOneFlatValue()
        {
            var flat = Cube(Stone(0.34f, false, false, 0.5f));
            yield return Drawn();
            var before = Shoot();
            flat.SetActive(false);
            Cube(Stone(0.34f, true, true, 0.5f));
            yield return Drawn();
            var after = Shoot();

            float flatSpread = Spread(Band(before, 0.8f, 2.4f)), stoneSpread = Spread(Band(after, 0.8f, 2.4f));
            Assert.Less(flatSpread, 0.06f, "without the look the face is one value (and the paper's grain)");
            Assert.Greater(stoneSpread, 0.1f, "with it: dark joints and lit rims between the stones' faces");
            Assert.Greater(stoneSpread, flatSpread * 2.5f);

            float flatLip = Mean(Band(before, 0.03f, 0.25f)), flatDeep = Mean(Band(before, 3.2f, 3.9f));
            Assert.AreEqual(flatLip, flatDeep, 0.03f, "without the look the face is as light at its top as at its foot");
            float lip = Mean(Band(after, 0.03f, 0.25f)), middle = Mean(Band(after, 1.2f, 2f)), deep = Mean(Band(after, 3.2f, 3.9f));
            Assert.Greater(lip, middle + 0.05f, "the moon lies on the lip under the top edge");
            Assert.Greater(middle, deep + 0.02f, "and the face falls into shade with depth");
        }

        /// <summary>(v0.258.0) The user, 2026-12-12: the stones and the bricks did not sit together - the shader's fitted
        /// stones ran across the masonry's bricks. A brick, its bed, a stone standing proud of the rock are one stone
        /// already and say so (<see cref="ProceduralMeshes.GroundPlainFlag"/>): no joints across them, the lip and the
        /// shade as on any ground.</summary>
        [UnityTest]
        public IEnumerator AFaceThatIsOneStone_HasNoJointsAcrossIt_ButKeepsTheLipAndTheShade()
        {
            var stone = Stone(0.34f, true, false, 0f);
            var fittedFace = Face(stone, ProceduralMeshes.GroundFlag);
            yield return Drawn();
            var fitted = Shoot();
            fittedFace.SetActive(false);
            var plainFace = Face(stone, ProceduralMeshes.GroundPlainFlag);
            yield return Drawn();
            var plain = Shoot();
            plainFace.SetActive(false);
            Face(stone, 1f);
            yield return Drawn();
            var none = Shoot();

            // (a strip at one depth under the top: the lip and the shade are even along it, what differs is the stone.
            // Measured 2026-12-13: the fitted stones spread 0.16, one stone 0.05; its lip 0.53, middle 0.31, foot 0.23)
            float joints = Spread(Band(fitted, 1.2f, 1.5f)), oneStone = Spread(Band(plain, 1.2f, 1.5f));
            Assert.Greater(joints, 0.1f, "the fitted stones: dark joints and lit rims");
            Assert.Less(oneStone, joints * 0.5f, "one stone: its washes, and no joint across it");
            float lip = Mean(Band(plain, 0.03f, 0.25f)), middle = Mean(Band(plain, 1.2f, 2f)), deep = Mean(Band(plain, 3.2f, 3.9f));
            Assert.Greater(lip, middle + 0.05f, "the moon lies on its lip all the same");
            Assert.Greater(middle, deep + 0.02f, "and it falls into shade with depth");
            Assert.AreEqual(Mean(Band(none, 0.03f, 0.25f)), Mean(Band(none, 3.2f, 3.9f)), 0.03f, "a mesh that does not flag itself is no ground, as before");
        }

        [UnityTest]
        public IEnumerator TheWalkableRock_NearBlack_StillShowsItsStones_ItsLightIsAdded()
        {
            var body = new GameObject("TerrainBody");
            made.Add(body);
            body.transform.position = new Vector3(0f, TopY, 0f);   // (a terrain body's top is at its origin)
            var mesh = ProceduralMeshes.Terrain(12f, 4f, 2f, TerrainStyle.Rock, 0.2f, 3);
            made.Add(mesh);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = body.AddComponent<MeshRenderer>();
            r.sharedMaterial = Stone(0.075f, false, false, 0f);
            yield return Drawn();
            var before = Shoot();
            r.sharedMaterial = Stone(0.075f, true, false, 0f);
            yield return Drawn();
            var after = Shoot();

            float darkLip = Mean(Band(before, 0.1f, 0.35f)), lip = Mean(Band(after, 0.1f, 0.35f)), deep = Mean(Band(after, 2.2f, 2.9f));
            Assert.Greater(lip, darkLip + 0.05f, "light under the top edge where the slab was near-black");
            Assert.Greater(lip, deep + 0.05f, "and it dies away with depth");
            Assert.Greater(Spread(Band(after, 0.15f, 1f)), Spread(Band(before, 0.15f, 1f)) + 0.06f, "the stones read in that light");
        }

        /// <summary>An urn, a plinth or a post wears the rock's material too: it has no flag and stays as it was.</summary>
        [UnityTest]
        public IEnumerator APlainMeshInTheRocksMaterial_IsNotGround()
        {
            var flat = Cube(Stone(0.34f, false, false, 0.5f));
            yield return Drawn();
            var before = Shoot();
            flat.SetActive(false);
            Cube(Stone(0.34f, true, false, 0.5f));   // (the look only for what flags itself: a cube does not)
            yield return Drawn();
            var after = Shoot();
            Assert.AreEqual(Mean(Band(before, 0.03f, 0.25f)), Mean(Band(after, 0.03f, 0.25f)), 0.02f, "no lip");
            Assert.AreEqual(Mean(Band(before, 0.8f, 2.4f)), Mean(Band(after, 0.8f, 2.4f)), 0.02f, "the same value");
            Assert.Less(Spread(Band(after, 0.8f, 2.4f)), 0.06f, "no stones");
        }
    }
}
