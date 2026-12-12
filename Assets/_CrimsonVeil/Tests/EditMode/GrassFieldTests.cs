using System.Collections.Generic;
using System.Linq;
using CrimsonVeil.EditorTools;
using CrimsonVeil.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// (v0.253.0, the user: "Ta trava vyrusta divne z boku prostredi. A je si necridka a jen ve trech pruzich.")
    /// The grass of a top is one field of tufts over its whole breadth and depth, rooted on the top behind its lip, and
    /// the plants of the foreground stand on the top with their whole foot. Until then it was three rows - the front one
    /// on the lip itself, its roots sunk 12 cm - and the foreground's clumps were sunk 10-26 cm in the lip: a tenth of
    /// the row's blades and 80 of the level's 81 clumps hung over the front face, plain to see since the stone under
    /// the top edge is lit (v0.252.0).
    /// </summary>
    [Category("World")]
    public class GrassFieldTests
    {
        const string ScenePath = "Assets/_CrimsonVeil/Scenes/Prototype_Ruins.unity";
        const float Width = 12f, Depth = 4f, Density = 12f, Height = 0.6f;
        const float From = -Depth * 0.5f + TerrainBlock.GrassLipInset, To = Depth * 0.5f - TerrainBlock.GrassBackInset;

        readonly List<Object> made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
        }

        struct BladeOf
        {
            /// <summary>Its first vertex, and how many rings (two vertices each) it has.</summary>
            public int at, rings;
            public Vector3 foot, tip;
            /// <summary>The tone of its tip's lit edge.</summary>
            public float tone;
        }

        /// <summary>The blades of a grass mesh: each starts with a ring whose uv.y is 0, the left vertex first.</summary>
        static List<BladeOf> Blades(Mesh m)
        {
            var v = m.vertices;
            var uv = m.uv;
            var col = m.colors;
            var blades = new List<BladeOf>();
            int start = -1;
            for (int i = 0; i <= v.Length; i += 2)
            {
                bool foot = i < v.Length && uv[i].y < 1e-6f;
                if ((foot || i == v.Length) && start >= 0)
                {
                    int last = i - 2;
                    blades.Add(new BladeOf
                    {
                        at = start, rings = (i - start) / 2,
                        foot = (v[start] + v[start + 1]) * 0.5f, tip = (v[last] + v[last + 1]) * 0.5f,
                        tone = (col[last + 1].r + col[last + 1].g + col[last + 1].b) / 3f,
                    });
                }
                if (foot) start = i;
            }
            return blades;
        }

        /// <summary>The pieces of the grass over a top, as a terrain block and a boss's hall grow it.</summary>
        List<Mesh> Field(float width = Width, float pathZ = 0f, int seed = 5)
        {
            var meshes = new List<Mesh>();
            TerrainBlock.GrassOver(seed, width, Depth, Density, Height, pathZ, (name, mesh, at) =>
            {
                made.Add(mesh);
                Assert.AreEqual("Grass" + meshes.Count, name);
                Assert.AreEqual(Vector3.zero, at, name + ": its vertices are given from the top's middle");
                meshes.Add(mesh);
            });
            return meshes;
        }

        [Test]
        public void TheGrassOfATop_StandsOnTheTop_BehindItsLip()
        {
            float minZ = float.MaxValue, maxZ = float.MinValue, minY = float.MaxValue, maxX = 0f, tallest = 0f;
            int blades = 0;
            foreach (var m in Field())
            {
                foreach (var v in m.vertices)
                {
                    minZ = Mathf.Min(minZ, v.z); maxZ = Mathf.Max(maxZ, v.z);
                    minY = Mathf.Min(minY, v.y); maxX = Mathf.Max(maxX, Mathf.Abs(v.x));
                    tallest = Mathf.Max(tallest, v.y);
                }
                foreach (var b in Blades(m))
                {
                    Assert.AreEqual(-ProceduralMeshes.GrassRootSink, b.foot.y, 1e-4f, "every blade is rooted just under the top");
                    blades++;
                }
            }
            Assert.Greater(blades, 0);
            Assert.GreaterOrEqual(minZ, From - 1e-4f, "no blade before the lip's inset: none can grow out of the front face");
            Assert.Greater(TerrainBlock.GrassLipInset, 0.1f, "(a clear step behind the lip)");
            Assert.LessOrEqual(maxZ, To + 1e-4f, "nor behind the back edge");
            Assert.AreEqual(-ProceduralMeshes.GrassRootSink, minY, 1e-4f, "no root deeper than the sink");
            Assert.Less(ProceduralMeshes.GrassRootSink, 0.05f, "(the roots sat 12 cm deep before)");
            Assert.LessOrEqual(maxX, Width * 0.5f - 0.1f + 1e-4f, "never over the top's ends");
            Assert.That(tallest, Is.InRange(Height, Height * TerrainBlock.GrassBackHeight + 0.001f), "as tall as it was");
        }

        [Test]
        public void ItCoversTheWholeTop_NotThreeRows_AndIsDenserThanTheRowsWere()
        {
            var all = Field().SelectMany(Blades).ToList();
            Assert.Greater(all.Count / (Width - 0.2f), 75f, "blades to a metre of the top's breadth (the three rows: 37)");

            // in depth: every quarter metre has its share - of three rows most of them were bare
            int bins = Mathf.FloorToInt((To - From) / 0.25f);
            var inBin = new int[bins];
            foreach (var b in all) inBin[Mathf.Clamp((int)((b.foot.z - From) / (To - From) * bins), 0, bins - 1)]++;
            float mean = (float)all.Count / bins;
            Assert.Greater(inBin.Min(), mean * 0.45f, "no bare strip along the top");
            Assert.Less(inBin.Max(), mean * 1.7f, "and no row");

            // over the top: no bare patch
            const float square = 0.9f;
            int nx = Mathf.FloorToInt((Width - 0.2f) / square), nz = Mathf.FloorToInt((To - From) / square);
            var inSquare = new int[nx, nz];
            foreach (var b in all)
                inSquare[Mathf.Clamp((int)((b.foot.x + (Width - 0.2f) * 0.5f) / square), 0, nx - 1), Mathf.Clamp((int)((b.foot.z - From) / square), 0, nz - 1)]++;
            int bare = 0;
            foreach (int n in inSquare) if (n < 4) bare++;
            Assert.AreEqual(0, bare, "every square of " + square + " m of the top has its tufts");
        }

        [Test]
        public void ItIsLowerAndDarkerAtTheFront_TallerAndLighterAtTheBack_AndLowerWhereTheHeroWalks()
        {
            // (clear of the top's ends, where it thins out)
            var all = Field().SelectMany(Blades).Where(b => Mathf.Abs(b.foot.x) < Width * 0.5f - 1.2f).ToList();
            var front = all.Where(b => b.foot.z < From + 0.8f).ToList();
            var back = all.Where(b => b.foot.z > To - 0.8f).ToList();
            Assert.Less(front.Average(b => b.tone), back.Average(b => b.tone) * 0.8f, "the field parts in depth: the front is the darkest");
            Assert.Less(front.Average(b => b.tip.y), back.Average(b => b.tip.y) * 0.85f, "and the lowest");

            var path = all.Where(b => Mathf.Abs(b.foot.z) < 0.2f).ToList();
            var before = all.Where(b => b.foot.z > -1.2f && b.foot.z < -0.8f).ToList();
            var behind = all.Where(b => b.foot.z > 0.8f && b.foot.z < 1.2f).ToList();
            Assert.Greater(path.Count, 20, "he walks in the grass, not along a bare strip");
            Assert.Less(path.Average(b => b.tip.y), before.Average(b => b.tip.y) * 0.85f, "where he walks it is lower than before him");
            Assert.Less(path.Average(b => b.tip.y), behind.Average(b => b.tip.y) * 0.75f, "and than behind him");

            // the lower grass goes where the hero walks, wherever the top's middle lies
            var moved = Field(pathZ: 1f).SelectMany(Blades).Where(b => Mathf.Abs(b.foot.x) < Width * 0.5f - 1.2f).ToList();
            float there = moved.Where(b => Mathf.Abs(b.foot.z - 1f) < 0.2f).Average(b => b.tip.y);
            float middle = moved.Where(b => Mathf.Abs(b.foot.z) < 0.2f).Average(b => b.tip.y);
            Assert.Less(there, middle * 0.85f);
        }

        [Test]
        public void ABladeOfTheField_BendsSmoothly_FromNoMorePiecesThanItsLeanNeeds()
        {
            int verts = 0, blades = 0;
            float worst = 0f;
            foreach (var m in Field())
            {
                var v = m.vertices;
                foreach (var b in Blades(m))
                {
                    blades++;
                    verts += b.rings * 2;
                    Assert.That(b.rings - 1, Is.InRange(ProceduralMeshes.GrassFewestSegments, ProceduralMeshes.GrassSegments));
                    for (int s = 1; s < b.rings - 1; s++)
                    {
                        Vector3 before = (v[b.at + s * 2 - 2] + v[b.at + s * 2 - 1]) * 0.5f;
                        Vector3 here = (v[b.at + s * 2] + v[b.at + s * 2 + 1]) * 0.5f;
                        Vector3 after = (v[b.at + s * 2 + 2] + v[b.at + s * 2 + 3]) * 0.5f;
                        worst = Mathf.Max(worst, Vector3.Angle(here - before, after - here));
                    }
                    float footWide = v[b.at + 1].x - v[b.at].x, tipWide = v[b.at + b.rings * 2 - 1].x - v[b.at + b.rings * 2 - 2].x;
                    Assert.Less(tipWide, footWide * 0.05f, "drawn to a point");
                }
            }
            Assert.Less(worst, 7f, "no joint of a blade turns more than that (degrees)");
            Assert.Greater(worst, 2f, "and the blades do lean");
            Assert.Less((float)verts / blades, (ProceduralMeshes.GrassSegments + 1) * 2 * 0.75f,
                "most blades stand nearly upright: they are bent from fewer pieces than the most leaning one");

            Assert.AreEqual(ProceduralMeshes.GrassFewestSegments, ProceduralMeshes.GrassSegmentsFor(0f, 1f), "an upright blade");
            Assert.AreEqual(ProceduralMeshes.GrassSegments, ProceduralMeshes.GrassSegmentsFor(0.45f, 1f), "the most leaning one");
            int last = 0;
            for (float lean = 0f; lean <= 0.451f; lean += 0.05f)
            {
                int n = ProceduralMeshes.GrassSegmentsFor(-lean, 1f);
                Assert.GreaterOrEqual(n, last, "the more it leans, the more pieces (to either side)");
                last = n;
            }
        }

        [Test]
        public void ALongTop_IsGrownInPieces_ThatMeet()
        {
            var meshes = Field(30f);
            Assert.AreEqual(4, meshes.Count, "29.8 m of grass in pieces no broader than " + TerrainBlock.GrassPieceWidth + " m");
            float edge = -14.9f;
            foreach (var m in meshes)
            {
                var feet = Blades(m).Select(b => b.foot.x).ToList();
                Assert.That(feet.Min(), Is.InRange(edge - 0.15f, edge + 0.5f), "it starts where the one before it ended");
                edge += 29.8f / 4f;
                Assert.That(feet.Max(), Is.InRange(edge - 0.5f, edge + 0.15f), "and ends where the next starts");
                Assert.Less(m.bounds.size.x, TerrainBlock.GrassPieceWidth + 1.5f, "a piece is drawn only when it is in view");
            }
        }

        [Test]
        public void ATerrainBlock_GrowsItsGrassOnItsTop_NoBladeOutOfItsFrontFace()
        {
            var go = LevelKitFactory.Terrain(new Vector3(20f, 3f, 0f), 12f, 2f);
            made.Add(go);
            var block = go.GetComponent<TerrainBlock>();
            var gen = block.transform.Find("__Generated");
            var grass = gen.Cast<Transform>().Where(t => t.name.StartsWith("Grass")).ToList();
            Assert.AreEqual(2, grass.Count, "11.8 m of grass: two pieces");
            Assert.IsNull(gen.Find("GrassFront"), "no row on the lip any more");
            float face = block.transform.position.z - block.depth * 0.5f;
            int hanging = 0, blades = 0;
            var bounds = new Bounds(grass[0].position, Vector3.zero);
            foreach (var g in grass)
            {
                var m = g.GetComponent<MeshFilter>().sharedMesh;
                blades += Blades(m).Count;
                foreach (var v in m.vertices)
                {
                    var w = g.TransformPoint(v);
                    bounds.Encapsulate(w);
                    if (w.z < face && w.y < block.TopY) hanging++;
                }
            }
            Assert.AreEqual(0, hanging, "vertices of grass before the front face and under the top");
            Assert.GreaterOrEqual(bounds.min.z, face + TerrainBlock.GrassLipInset - 1e-3f, "its first roots a step behind the lip");
            Assert.That(bounds.min.y, Is.InRange(block.TopY - 0.05f, block.TopY), "rooted in the top");
            Assert.GreaterOrEqual(bounds.min.x, block.LeftX);
            Assert.LessOrEqual(bounds.max.x, block.RightX);
            Assert.Greater(blades, 11.8f * 75f);
        }

        /// <summary>A clump of grass or a fern of the foreground, placed from the level kit: on the top right behind the
        /// lip, its whole foot behind the front face (a clump's blades stand 15 cm each way in depth, a fern's fronds 20).</summary>
        [Test]
        public void AForegroundPlant_StandsOnTheTop_ItsWholeFootBehindTheFrontFace()
        {
            var floor = LevelKitFactory.Terrain(new Vector3(60f, 2f, 0f), 6f, 2f);
            made.Add(floor);
            Physics.SyncTransforms();
            foreach (string id in new[] { "Grass", "Fern", "Weeds", "Bramble" })
            {
                var plant = LevelKitCatalog.Place(LevelKitCatalog.Find(id), new Vector3(60f, 4f, 0f), LevelLayer.Foreground, null);
                made.Add(plant);
                var anchor = plant.GetComponent<GroundAnchor>();
                Assert.IsTrue(anchor.OnGround, id);
                Assert.AreEqual(GroundAnchor.RootSink, anchor.sink, 1e-4f, id + ": its roots just under the top");
                Assert.AreEqual(2f - anchor.sink, plant.transform.position.y, 1e-3f, id);
                Hanging(plant, -2f, 2f, out float worst, out float nearest);
                Assert.AreEqual(0f, worst, id + ": hangs over the front face (m under the top)");
                Assert.That(nearest, Is.InRange(GroundAnchor.LipMargin - 1e-3f, GroundAnchor.LipMargin + 1e-3f), id + ": the nearest of its foot right behind the lip");
                Assert.AreEqual(-2f + GroundAnchor.LipMargin + anchor.FootReach(), plant.transform.position.z, 1e-3f, id);
                // (and it stays there: snapped again it does not creep)
                float z = plant.transform.position.z;
                anchor.Snap();
                Assert.AreEqual(z, plant.transform.position.z, 1e-4f, id);
            }
        }

        /// <summary>How far under <paramref name="top"/> a plant's vertices before the front face at <paramref name="face"/>
        /// reach (0 = none), and how near its foot comes to the face from behind.</summary>
        static void Hanging(GameObject plant, float face, float top, out float worst, out float nearest)
        {
            worst = 0f;
            nearest = float.MaxValue;
            foreach (var mf in plant.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var m = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = m.MultiplyPoint3x4(v);
                    if (w.y - plant.transform.position.y < GroundAnchor.FootHeight) nearest = Mathf.Min(nearest, w.z - face);
                    if (w.z < face && w.y < top - 0.005f) worst = Mathf.Max(worst, top - w.y);
                }
            }
        }

        /// <summary>The level as saved: none of its foreground's plants grows out of a front face.</summary>
        [Test]
        public void InTheRuins_AsSaved_NoPlantOfTheForeground_HangsOverAFrontFace()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var blocks = new List<TerrainBlock>();
                var anchors = new List<GroundAnchor>();
                foreach (var root in scene.GetRootGameObjects())
                {
                    blocks.AddRange(root.GetComponentsInChildren<TerrainBlock>());
                    anchors.AddRange(root.GetComponentsInChildren<GroundAnchor>());
                }
                int plants = 0, grass = 0;
                foreach (var a in anchors)
                {
                    var tag = a.GetComponent<DepthLayer>();
                    if (tag == null || tag.layer != LevelLayer.Foreground) continue;
                    var p = a.transform.position;
                    string who = a.name + " at x " + p.x.ToString("F1");
                    // (the block it stands on: the one under it whose top is where its roots say)
                    TerrainBlock block = null;
                    foreach (var b in blocks)
                        if (p.x >= b.LeftX && p.x <= b.RightX && Mathf.Abs(b.TopY - a.sink - p.y) < 0.01f) block = b;
                    Assert.IsNotNull(block, who + ": stands on no top");
                    Hanging(a.gameObject, block.transform.position.z - block.depth * 0.5f, block.TopY, out float worst, out float nearest);
                    Assert.AreEqual(0f, worst, who + ": hangs over the front face (m under the top)");
                    Assert.GreaterOrEqual(nearest, GroundAnchor.LipMargin - 0.01f, who + ": its foot behind the lip");
                    Assert.LessOrEqual(a.sink, 0.081f, who + ": its roots just under the top");
                    plants++;
                    if (a.GetComponent<GrassProp>() != null)
                    {
                        Assert.AreEqual(GroundAnchor.RootSink, a.sink, 1e-4f, who);
                        grass++;
                    }
                }
                Assert.Greater(grass, 70, "the level's foreground clumps of grass");
                Assert.Greater(plants, grass + 20, "and its ferns, brambles and weeds");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>The roots that hang down a block's front face hang from its lip and stay before the face. Until
        /// v0.253.0 they began 12 cm under the lip and wandered 5 cm each way in depth: on the lit stone they showed
        /// as dashes that began nowhere and broke off where they dipped into it.</summary>
        [Test]
        public void ABlocksRoots_HangFromItsLip_AndNeverDipIntoItsFrontFace()
        {
            var mesh = ProceduralMeshes.HangingRoots(2, 30, 6f, new Vector2(0.2f, 1f));
            made.Add(mesh);
            Assert.LessOrEqual(mesh.bounds.max.z, 1e-5f, "no strand behind the plane it hangs in");
            Assert.That(mesh.bounds.max.y, Is.EqualTo(0f).Within(1e-5f), "they begin at their top");

            var go = LevelKitFactory.Terrain(new Vector3(20f, 3f, 0f), 12f, 2f);
            made.Add(go);
            var block = go.GetComponent<TerrainBlock>();
            Assert.IsTrue(block.hangingRoots);
            var roots = block.transform.Find("__Generated/Roots");
            Assert.IsNotNull(roots, "a low block has its roots");
            float face = block.transform.position.z - block.depth * 0.5f;
            float relief = ProceduralMeshes.ReliefProud(block.style, block.roughness);
            int strands = 0, lower = 0;
            var m = roots.GetComponent<MeshFilter>().sharedMesh;
            var v = m.vertices;
            var uv = m.uv;
            for (int i = 0; i < v.Length; i++)
            {
                var w = roots.TransformPoint(v[i]);
                Assert.Less(w.z, face, "before the front face, every vertex of them");
                // (v0.255.0: close to it at the lip, over its proud stones lower down - a long root ended behind
                // the first slab it met)
                if (w.y > block.TopY - 0.1f) Assert.Greater(w.z, face - 0.08f, "and close to it at the lip");
                else if (w.y < block.TopY - 0.3f) { lower++; Assert.Less(w.z, face - relief, "over the face's proud stones"); }
                Assert.Greater(w.z, face - relief - 0.09f, "and nowhere far before it");
                Assert.LessOrEqual(w.y, block.TopY + 1e-4f);
                // (a strand's first ring: uv.y 0)
                if (uv[i].y < 1e-4f && uv[i].x < 0.5f)
                {
                    strands++;
                    Assert.That(w.y, Is.EqualTo(block.TopY).Within(1e-4f), "a strand begins at the lip, not in the middle of the stone");
                }
            }
            Assert.Greater(strands, 10);
            Assert.Greater(lower, 10, "some reach down among the stones");
        }
    }
}
