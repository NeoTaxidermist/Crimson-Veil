using System.Collections.Generic;
using System.IO;
using System.Linq;
using CrimsonVeil.EditorTools;
using CrimsonVeil.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// (v0.252.0, the user: "A taky chci aby vylepsi textury travy a obecne terenu. Prijde mi to takove ploche. Tim
    /// myslim i v te testovaci mistnosti.") The ground is fitted stone with a moonlit lip, not one flat value; the
    /// grass is blades with a dark root, a lighter tip and a lit edge, not one black cut-out. What the meshes and the
    /// materials carry for it; how it renders is in GroundLookPlayTests.
    /// </summary>
    [Category("World")]
    public class GroundLookTests
    {
        const int PerBlade = (ProceduralMeshes.GrassSegments + 1) * 2;

        static float Tone(Color c) => (c.r + c.g + c.b) / 3f;
        static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(LevelKitMaterials.MatDir + "/" + name + ".mat");

        [Test]
        public void ABladeOfGrass_RunsFromADarkRootToALighterTip_ItsEdgeToTheMoonLighter()
        {
            const int blades = 40;
            var m = ProceduralMeshes.Grass(7, blades, 3f, new Vector2(0.5f, 1f));
            var col = m.colors;
            var v = m.vertices;
            Assert.AreEqual(blades * PerBlade, v.Length, "a blade's vertices, two a ring");
            Assert.AreEqual(v.Length, col.Length, "every vertex has its tone");
            var tips = new List<float>();
            for (int b = 0; b < blades; b++)
            {
                int at = b * PerBlade;
                float root = Tone(col[at + 1]), tip = Tone(col[at + PerBlade - 1]);
                Assert.Less(root, tip * 0.3f, "blade " + b + ": its root lies in the clump's shade");
                tips.Add(tip);
                for (int s = 0; s <= ProceduralMeshes.GrassSegments; s++)
                {
                    Color left = col[at + s * 2], right = col[at + s * 2 + 1];
                    Assert.Less(v[at + s * 2].x, v[at + s * 2 + 1].x, "the first of a ring is the left one");
                    Assert.AreEqual(Tone(right) * ProceduralMeshes.GrassShadedEdge, Tone(left), 1e-4f, "the edge turned from the moon is darker");
                    Assert.AreEqual(1f, left.a, "grass is not ground");
                    Assert.AreEqual(1f, right.a, "grass is not ground");
                    Assert.LessOrEqual(Tone(right), 1f + 1e-4f, "the material's colour is the palest tip");
                    if (s > 0) Assert.Greater(Tone(right), Tone(col[at + (s - 1) * 2 + 1]), "lighter with every ring up the blade");
                }
            }
            Assert.Greater(tips.Max() - tips.Min(), 0.3f, "each blade its own tone: some dry and pale, most darker");
            Assert.Greater(tips.Count(t => t > 0.85f), 1, "a few pale ones");
            Assert.Greater(tips.Count(t => t < 0.85f), blades / 2, "most are darker");
        }

        /// <summary>Bent from five pieces a leaning blade's joints turned ten degrees each and showed as kinks.</summary>
        [Test]
        public void ABladeOfGrass_BendsSmoothly()
        {
            var m = ProceduralMeshes.Grass(11, 200, 6f, new Vector2(0.4f, 1.2f), 0.05f, 0.8f, 0.1f);
            var v = m.vertices;
            float worst = 0f;
            for (int at = 0; at < v.Length; at += PerBlade)
                for (int s = 1; s < ProceduralMeshes.GrassSegments; s++)
                {
                    Vector3 before = (v[at + s * 2 - 2] + v[at + s * 2 - 1]) * 0.5f;
                    Vector3 here = (v[at + s * 2] + v[at + s * 2 + 1]) * 0.5f;
                    Vector3 after = (v[at + s * 2 + 2] + v[at + s * 2 + 3]) * 0.5f;
                    worst = Mathf.Max(worst, Vector3.Angle(here - before, after - here));
                }
            Assert.Less(worst, 7f, "no joint of a blade turns more than that (degrees)");
            Assert.Greater(worst, 2f, "and the blades do lean");
        }

        [Test]
        public void ABladeOfGrass_ComesToAPoint()
        {
            var m = ProceduralMeshes.Grass(3, 60, 4f, new Vector2(0.3f, 1f), 0.05f, 0.8f, 0.1f);
            var v = m.vertices;
            for (int at = 0; at < v.Length; at += PerBlade)
            {
                float foot = v[at + 1].x - v[at].x, tip = v[at + PerBlade - 1].x - v[at + PerBlade - 2].x;
                int half = ProceduralMeshes.GrassSegments / 2 * 2;   // (the ring half-way up: its left vertex)
                float middle = v[at + half + 1].x - v[at + half].x;
                Assert.Less(tip, foot * 0.05f, "a point, not a cut-off end");
                Assert.Greater(middle, foot * 0.5f, "full in its lower half");
            }
        }

        [Test]
        public void TheGrassOfATop_GetsLighterFromTheFrontToTheBack()
        {
            // (one field over the whole top since v0.253.0 - GrassFieldTests; three rows before)
            var front = new List<float>();
            var back = new List<float>();
            TerrainBlock.GrassOver(5, 12f, 4f, 14f, 1f, 0f, (name, mesh, at) =>
            {
                var v = mesh.vertices;
                var col = mesh.colors;
                for (int i = 0; i < v.Length; i++) (v[i].z < -1f ? front : v[i].z > 1f ? back : null)?.Add(Tone(col[i]));
                Object.DestroyImmediate(mesh);
            });
            Assert.Greater(front.Count, 100);
            Assert.Greater(back.Count, 100);
            Assert.Less(front.Average(), back.Average() * 0.8f, "the front is the darkest, the back the lightest: the field parts in depth");
        }

        [Test]
        public void ATerrainsBody_SaysItIsGround_ThePlantsOnItDoNot()
        {
            foreach (TerrainStyle style in System.Enum.GetValues(typeof(TerrainStyle)))
            {
                var body = ProceduralMeshes.Terrain(8f, 3f, 4f, style, 0.5f, 3);
                var col = body.colors;
                Assert.AreEqual(body.vertexCount, col.Length, style + ": every vertex has its tone");
                Assert.IsTrue(col.All(c => c.a == ProceduralMeshes.GroundFlag), style + ": the whole body flags itself for the shader's ground look");
            }
            var ruin = ProceduralMeshes.Terrain(8f, 3f, 4f, TerrainStyle.Ruin, 0.5f, 3);
            Assert.IsTrue(ruin.colors.Any(c => c.r < 0.9f), "the mortar and the stones' shades are still there");
            var plants = new[]
            {
                ProceduralMeshes.Grass(7, 30, 2f, new Vector2(0.4f, 1f)),
                ProceduralMeshes.Fern(4, 6, 1f),
                ProceduralMeshes.HangingRoots(2, 10, 3f, new Vector2(0.2f, 0.8f)),
            };
            foreach (var p in plants)
                Assert.IsTrue(p.colors.All(c => c.a == 1f), p.name + " is not ground");
        }

        /// <summary>The grass material reads vertex tones now: a mesh that wears it without any would be its palest grey.</summary>
        [Test]
        public void FernsAndHangingRoots_CarryTonesToo()
        {
            var fern = ProceduralMeshes.Fern(4, 6, 1f);
            var tones = fern.colors.Select(Tone).ToArray();
            Assert.AreEqual(fern.vertexCount, tones.Length);
            Assert.Greater(tones.Max() - tones.Min(), 0.4f, "a frond runs from a dark root to lighter leaflets");
            Assert.LessOrEqual(tones.Max(), 1f + 1e-4f);
            var roots = ProceduralMeshes.HangingRoots(2, 10, 3f, new Vector2(0.2f, 0.8f));
            var rootTones = roots.colors.Select(Tone).ToArray();
            Assert.AreEqual(roots.vertexCount, rootTones.Length);
            Assert.LessOrEqual(rootTones.Max(), 0.5f + 1e-4f, "roots under the lip stay dark");
            Assert.Greater(rootTones.Min(), 0.05f);
        }

        static void AssertWears(Material m, LevelKitMaterials.GroundLook g)
        {
            Assert.IsNotNull(m);
            Assert.IsTrue(m.IsKeywordEnabled("_GROUND_ON"), m.name + ": the shader's ground variant");
            Assert.AreEqual(g.everyFace ? 1f : 0f, m.GetFloat("_GroundAll"), m.name);
            Assert.AreEqual(g.topY, m.GetFloat("_GroundTopY"), 1e-5f, m.name);
            Assert.AreEqual(g.scale, m.GetFloat("_GroundScale"), 1e-5f, m.name);
            Assert.AreEqual(g.beds.x, m.GetVector("_GroundBeds").x, 1e-5f, m.name);
            Assert.AreEqual(g.beds.y, m.GetVector("_GroundBeds").y, 1e-5f, m.name);
            Assert.AreEqual(g.wash, m.GetFloat("_GroundWash"), 1e-5f, m.name);
            Assert.AreEqual(g.emboss, m.GetFloat("_GroundEmboss"), 1e-5f, m.name);
            Assert.AreEqual(g.bevel, m.GetFloat("_GroundBevel"), 1e-5f, m.name);
            Assert.AreEqual(g.glint, m.GetFloat("_GroundGlint"), 1e-5f, m.name);
            Assert.AreEqual(g.lip, m.GetFloat("_GroundLip"), 1e-5f, m.name);
            Assert.AreEqual(g.lipDepth, m.GetFloat("_GroundLipDepth"), 1e-5f, m.name);
            Assert.AreEqual(g.lipTail, m.GetFloat("_GroundLipTail"), 1e-5f, m.name);
            Assert.AreEqual(g.deep, m.GetFloat("_GroundDeep"), 1e-5f, m.name);
            Assert.AreEqual(g.deepDepth, m.GetFloat("_GroundDeepDepth"), 1e-5f, m.name);
        }

        [Test]
        public void TheWalkableRock_AndTheTestRoomsBlocksAndBackdrop_WearTheGroundLook()
        {
            AssertWears(Mat("InkPlay"), LevelKitMaterials.PlayGround);
            AssertWears(Mat("TestBlock"), LevelKitMaterials.TestGround);
            AssertWears(Mat("TestBackdrop"), LevelKitMaterials.TestWall);
            // the rock's material is worn by urns, plinths and posts too: only what flags itself is ground
            Assert.IsFalse(LevelKitMaterials.PlayGround.everyFace);
            Assert.AreEqual(0f, LevelKitMaterials.PlayGround.topY, "a terrain body's top is at its origin");
            // the test room's blocks are plain unit cubes, scaled
            Assert.IsTrue(LevelKitMaterials.TestGround.everyFace);
            Assert.AreEqual(0.5f, LevelKitMaterials.TestGround.topY, "a unit cube's top");
            Assert.IsTrue(LevelKitMaterials.TestWall.everyFace);
            // near-black rock (0.075): its light has to be added - a multiply shows nothing there
            Assert.Less(Mat("InkPlay").GetColor("_BaseColor").r, 0.1f);
            Assert.Greater(LevelKitMaterials.PlayGround.lip, 0.1f, "the lip under the top edge is added light");
            Assert.Greater(LevelKitMaterials.PlayGround.glint, 0.03f, "and so are the stones' lit rims");
            // the wall behind the characters stays calm: faint joints, no lip
            Assert.Less(LevelKitMaterials.TestWall.emboss, LevelKitMaterials.TestGround.emboss * 0.5f);
            Assert.AreEqual(0f, LevelKitMaterials.TestWall.lip);
            // the ground's own joints stand in for the old crack lines on the test room's blocks
            Assert.AreEqual(0f, Mat("TestBlock").GetFloat("_Cracks"));
        }

        /// <summary>The three more reads of the baked textures are paid only where the ground is.</summary>
        [Test]
        public void NothingElse_PaysForTheGroundLook()
        {
            foreach (var other in new[] { "InkForeground", "InkNear", "InkMid", "InkFar", "InkSky", "GrassInk", "HeroInk", "WraithInk", "BannerCrimson" })
            {
                var m = Mat(other);
                Assert.IsNotNull(m, other);
                Assert.IsFalse(m.IsKeywordEnabled("_GROUND_ON"), other);
            }
        }

        [Test]
        public void TheGrassMaterial_ReadsItsBladesTones()
        {
            var m = Mat("GrassInk");
            Assert.IsNotNull(m);
            Assert.AreEqual(1f, m.GetFloat("_VertexTint"), "the tones come from the mesh");
            Assert.AreEqual(LevelKitMaterials.GrassTip.r, m.GetColor("_BaseColor").r, 1e-4f);
            Assert.Greater(LevelKitMaterials.GrassTip.r, 0.2f, "a pale tip is a clear grey (the whole clump was 0.02 before)");
            float darkestRoot = LevelKitMaterials.GrassTip.r * TerrainBlock.GrassFrontTone * 0.5f * ProceduralMeshes.GrassRootTone * ProceduralMeshes.GrassShadedEdge;
            Assert.Less(darkestRoot, 0.02f, "and the foot of the grass at the front is still ink-black");
        }

        [Test]
        public void TheShader_HasTheGroundLook_AndCompiles()
        {
            var s = Shader.Find("CrimsonVeil/Silhouette");
            Assert.IsNotNull(s);
            Assert.IsFalse(ShaderUtil.ShaderHasError(s), "no shader errors");
            foreach (var p in new[] { "_Ground", "_GroundAll", "_GroundScale", "_GroundBeds", "_GroundWash", "_GroundEmboss", "_GroundBevel",
                         "_GroundGlint", "_GroundLip", "_GroundLipDepth", "_GroundLipTail", "_GroundDeep", "_GroundDeepDepth", "_GroundTopY" })
                Assert.GreaterOrEqual(s.FindPropertyIndex(p), 0, p);
        }

        /// <summary>The test room and the six bosses' halls are built from cubes that wear those two materials.</summary>
        [Test]
        public void TheTestRoom_AndEveryBossRoom_WearTheStoneMaterials()
        {
            string block = AssetDatabase.AssetPathToGUID(LevelKitMaterials.MatDir + "/TestBlock.mat");
            string backdrop = AssetDatabase.AssetPathToGUID(LevelKitMaterials.MatDir + "/TestBackdrop.mat");
            Assert.IsNotEmpty(block);
            Assert.IsNotEmpty(backdrop);
            foreach (var path in ChapterScenes.BossRoomPaths.Concat(new[] { ChapterScenes.TestRoomPath }))
            {
                string text = File.ReadAllText(path);
                StringAssert.Contains("guid: " + block, text, path + ": its blocks");
                StringAssert.Contains("guid: " + backdrop, text, path + ": its backdrop");
            }
        }
    }
}
