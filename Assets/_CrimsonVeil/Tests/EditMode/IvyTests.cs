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
    /// (v0.255.0, the user: "Muzem udelat nejake popinave veci na bok tech kamenych bloku? Neco jako brectan?")
    /// Ivy on the front faces of the terrain's blocks: plants that come over the lip and creep down the face, their
    /// stems forking, leaves on both sides. It keeps to the face, lies over its proud stones, and only its leaves
    /// flutter in the wind.
    /// </summary>
    [Category("World")]
    public class IvyTests
    {
        const string ScenePath = "Assets/_CrimsonVeil/Scenes/Prototype_Ruins.unity";
        const float Width = 14f, Height = 3f, Rough = 0.7f;

        readonly List<Object> made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
        }

        Mesh Grow(float cover, int seed = 3, float width = Width, float height = Height, TerrainStyle style = TerrainStyle.Rock)
        {
            var outline = ProceduralMeshes.TerrainOutline(width, height, style, Rough, seed);
            var m = ProceduralMeshes.Ivy(seed * 29 + 11, outline, width, height, TerrainBlock.IvyLookOf(style, Rough, height, cover));
            made.Add(m);
            return m;
        }

        static bool IsLeaf(Vector2 uv) => uv.y > ProceduralMeshes.IvyLeafMark - 0.5f;

        /// <summary>A leaf as it is laid (<see cref="ProceduralMeshes.IvyLeafVertices"/>): its stalk, then its left
        /// half (foot, the lobe at its base, a notch, the lobe at its side, a notch, the tip) and its right half the
        /// other way round.</summary>
        struct LeafOf
        {
            public Vector3 stem, foot, tip, baseL, notchL, sideL, notch2L, baseR, notchR, sideR, notch2R;
            public float footToneL, sideToneL, tipToneL, footToneR, sideToneR, tipToneR, stalkTone;

            public Vector2 Along => ((Vector2)(tip - foot)).normalized;
            public float Length => Vector2.Distance(foot, tip);
            /// <summary>The half whose lobe stands towards the moon (up and to +x), and the other one.</summary>
            public bool LeftToTheMoon => Vector2.Dot((Vector2)(sideL - sideR), new Vector2(0.55f, 0.835f)) > 0f;
            public float Lit => LeftToTheMoon ? sideToneL : sideToneR;
            public float Shaded => LeftToTheMoon ? sideToneR : sideToneL;
            public float LitFoot => LeftToTheMoon ? footToneL : footToneR;
        }

        static List<LeafOf> Leaves(Mesh m)
        {
            var v = m.vertices; var uv = m.uv; var col = m.colors;
            var leaves = new List<LeafOf>();
            for (int i = 0; i < v.Length;)
            {
                if (!IsLeaf(uv[i])) { i++; continue; }
                Assert.LessOrEqual(i + ProceduralMeshes.IvyLeafVertices, v.Length, "a whole leaf");
                for (int k = 0; k < ProceduralMeshes.IvyLeafVertices; k++) Assert.IsTrue(IsLeaf(uv[i + k]), "a leaf's vertices lie together");
                leaves.Add(new LeafOf
                {
                    stem = (v[i] + v[i + 1]) * 0.5f, stalkTone = col[i].r,
                    foot = v[i + 3], baseL = v[i + 4], notchL = v[i + 5], sideL = v[i + 6], notch2L = v[i + 7], tip = v[i + 8],
                    notch2R = v[i + 10], sideR = v[i + 11], notchR = v[i + 12], baseR = v[i + 13],
                    footToneL = col[i + 3].r, sideToneL = col[i + 6].r, tipToneL = col[i + 8].r,
                    tipToneR = col[i + 9].r, sideToneR = col[i + 11].r, footToneR = col[i + 14].r,
                });
                i += ProceduralMeshes.IvyLeafVertices;
            }
            return leaves;
        }

        [Test]
        public void Ivy_ComesOverTheLip_AndKeepsToTheFace()
        {
            foreach (var style in new[] { TerrainStyle.Rock, TerrainStyle.Ruin })
                foreach (int seed in new[] { 1, 3, 8, 21 })
                {
                    var outline = ProceduralMeshes.TerrainOutline(Width, Height, style, Rough, seed);
                    var m = Grow(1f, seed, Width, Height, style);
                    string who = style + " seed " + seed;
                    Assert.Greater(m.vertexCount, 500, who);
                    var v = m.vertices; var uv = m.uv;
                    for (int i = 0; i < v.Length; i++)
                    {
                        Assert.Less(v[i].y, -0.004f, who + ": nothing of it over the lip");
                        Assert.That(Mathf.Abs(v[i].x), Is.LessThan(Width * 0.5f + 0.05f), who + ": nothing of it past the block's ends");
                    }
                    // a stem is laid as pairs of vertices (its two edges), a leaf as fifteen: the middle of every pair is
                    // on the face (right under the lip the top's own unevenness, 2 cm, is let be)
                    int pairs = 0;
                    for (int i = 0; i + 1 < v.Length;)
                    {
                        if (IsLeaf(uv[i])) { i += ProceduralMeshes.IvyLeafVertices; continue; }
                        var mid = (v[i] + v[i + 1]) * 0.5f;
                        if (mid.y < -0.05f)
                            Assert.IsTrue(ProceduralMeshes.PointInPolygon(new Vector2(mid.x, mid.y), outline), who + ": a stem on the face, not in the air at " + mid);
                        pairs++;
                        i += 2;
                    }
                    Assert.Greater(pairs, 300, who);
                    Assert.Greater(m.bounds.max.y, -0.06f, who + ": it comes over the lip");
                    Assert.Less(m.bounds.min.y, -0.9f, who + ": and creeps well down the face");
                    Assert.Greater(m.bounds.min.y, -(TerrainBlock.IvyReach + TerrainBlock.IvyLeaf * 1.5f), who + ": no further than its reach and a leaf on its stalk");
                }
        }

        /// <summary>The numbers the ivy trusts: nothing of a face's relief stands prouder than <see cref="ProceduralMeshes.ReliefProud"/>
        /// or begins higher than <see cref="ProceduralMeshes.ReliefBelowTop"/> less a tilted slab's corner.</summary>
        [Test]
        public void TheFacesRelief_IsNoProuderThanTheIvyIsToldItIs()
        {
            const float depth = 4f;
            foreach (var style in new[] { TerrainStyle.Rock, TerrainStyle.Ruin })
                foreach (float rough in new[] { 0.3f, 0.7f, 1f })
                    for (int seed = 1; seed <= 12; seed++)
                    {
                        var body = ProceduralMeshes.Terrain(Width, Height, depth, style, rough, seed);
                        made.Add(body);
                        string who = style + " rough " + rough + " seed " + seed;
                        float told = ProceduralMeshes.ReliefProud(style, rough);
                        float highest = float.NegativeInfinity, proudest = 0f;
                        foreach (var p in body.vertices)
                        {
                            float proud = -depth * 0.5f - p.z;
                            if (proud < 1e-3f) continue;
                            proudest = Mathf.Max(proudest, proud);
                            highest = Mathf.Max(highest, p.y);
                        }
                        Assert.LessOrEqual(proudest, told + 1e-3f, who);
                        if (proudest > 0f) Assert.Less(highest, -(ProceduralMeshes.ReliefBelowTop - 0.1f), who + ": the highest of its proud stones");
                    }
        }

        [Test]
        public void Ivy_LiesOverTheFacesProudStones_AndCloseToTheFaceAtTheLip()
        {
            foreach (var style in new[] { TerrainStyle.Rock, TerrainStyle.Ruin })
            {
                var m = Grow(1f, 5, Width, Height, style);
                float relief = ProceduralMeshes.ReliefProud(style, Rough);
                int low = 0, high = 0;
                foreach (var p in m.vertices)
                {
                    Assert.Less(p.z, -TerrainBlock.FaceProudAtLip + 1e-4f, style + ": never in the face");
                    if (p.y < -(ProceduralMeshes.ReliefBelowTop - 0.1f))
                    {
                        low++;
                        Assert.Less(p.z, -relief - 0.02f, style + ": over the proud stones at " + p);
                    }
                    else if (p.y > -0.1f)
                    {
                        high++;
                        Assert.Greater(p.z, -0.08f, style + ": close to the face where it comes over the lip, at " + p);
                    }
                    Assert.Greater(p.z, -relief - 0.1f, style + ": and nowhere far before it");
                }
                Assert.Greater(low, 100, style.ToString());
                Assert.Greater(high, 10, style.ToString());
            }
        }

        [Test]
        public void ItsLeaves_HaveFiveLobesOnAStalk_AreLargerNearTheLip_AndOnlyTheyFlutter()
        {
            var m = Grow(1f);
            var v = m.vertices; var uv = m.uv; var wind = m.uv2; var col = m.colors;
            var leaves = Leaves(m);
            Assert.Greater(leaves.Count, 8 * 30, "eight plants on 14 m, each with its leaves");

            for (int i = 0; i < v.Length; i++)
            {
                Assert.AreEqual(1f, col[i].a, 1e-4f, "not flagged as ground");
                if (IsLeaf(uv[i]))
                {
                    if (uv[i].x < 0.25f) Assert.AreEqual(0f, wind[i].y, 1e-5f, "a leaf's stalk and foot hold to the stem");
                    else if (uv[i].x > 0.75f) Assert.AreEqual(ProceduralMeshes.IvyTipWind, wind[i].y, 1e-5f, "its tip flutters most");
                    else Assert.AreEqual(ProceduralMeshes.IvyLobeWind, wind[i].y, 1e-5f);
                }
                else Assert.AreEqual(0f, wind[i].y, 1e-5f, "a stem clings to the stone: the wind does not move it");
            }

            int hanging = 0;
            foreach (var l in leaves)
            {
                var along = l.Along;
                var across = new Vector2(-along.y, along.x);
                float Side(Vector3 p) => Vector2.Dot((Vector2)(p - l.foot), across);
                float Far(Vector3 p) => Vector2.Dot((Vector2)(p - l.foot), along);
                // the long lobe at its tip, one to each side, a small one each side of its foot
                Assert.Greater(l.Length, Vector2.Distance(l.foot, l.sideL), "the lobe at its tip is the longest");
                Assert.Greater(l.Length, Vector2.Distance(l.foot, l.sideR));
                Assert.Less(Side(l.sideL), -0.3f * l.Length, "a lobe to its left");
                Assert.Greater(Side(l.sideR), 0.3f * l.Length, "and one to its right");
                Assert.Less(Far(l.baseL), 0f, "the lobes at its foot reach back past it: a heart-shaped foot");
                Assert.Less(Far(l.baseR), 0f);
                Assert.Less(Side(l.baseL), -0.25f * l.Length);
                Assert.Greater(Side(l.baseR), 0.25f * l.Length);
                // and between its lobes it is cut in
                Assert.Greater(Side(l.notchL), Mathf.Max(Side(l.baseL), Side(l.sideL)) + 0.015f * l.Length, "a notch between the lobes of its left half");
                Assert.Less(Side(l.notchR), Mathf.Min(Side(l.baseR), Side(l.sideR)) - 0.015f * l.Length);
                Assert.Greater(Side(l.notch2L), Side(l.sideL) + 0.15f * l.Length, "and a deep one before its tip");
                Assert.Less(Side(l.notch2R), Side(l.sideR) - 0.15f * l.Length);
                Assert.That(Vector2.Distance(l.sideL, l.sideR) / l.Length, Is.InRange(0.8f, 1.45f), "about as broad as it is long");
                Assert.That(l.Length, Is.InRange(TerrainBlock.IvyLeaf * 0.15f, TerrainBlock.IvyLeaf * 1.3f));
                // on a stalk, off its stem
                Assert.That(Vector2.Distance(l.stem, l.foot), Is.InRange(0.1f * l.Length, 1.3f * l.Length), "it stands off its stem on a stalk");
                if (l.tip.y < l.foot.y) hanging++;
            }
            Assert.Greater(hanging, leaves.Count * 0.85f, "the leaves hang with their tips to the ground");

            var near = leaves.Where(l => l.foot.y > -0.5f).ToList();
            var far = leaves.Where(l => l.foot.y < -0.9f).ToList();
            Assert.Greater(near.Count, 30); Assert.Greater(far.Count, 20);
            Assert.Greater(near.Average(l => l.Length), far.Average(l => l.Length) * 1.15f, "the old leaves near the lip are the large ones");
        }

        /// <summary>(v0.256.0, the user: "Brectan tmavsi a hezci.") A leaf is folded along its midrib: the half turned
        /// from the moon is ink, darker than the stone of the face (0.5 to 1.2 of the material's colour); the half
        /// turned to the moon is no paler than the darkest leaf of v0.255.0 was (2.2).</summary>
        [Test]
        public void ItsLeaves_AreDark_FoldedAlongTheMidrib_TheHalfToTheMoonTheLighter()
        {
            var m = Grow(1f);
            var uv = m.uv; var col = m.colors;
            var leaves = Leaves(m);

            float stemTone = 0f; int stems = 0;
            for (int i = 0; i < uv.Length; i++)
            {
                if (IsLeaf(uv[i])) Assert.Less(col[i].r, 2.2f, "no part of a leaf as pale as the leaves were");
                else { stemTone += col[i].r; stems++; }
            }
            Assert.Greater(stems, 500);

            foreach (var l in leaves)
            {
                Assert.Less(l.Shaded, 0.4f, "the half turned from the moon is ink: darker than the stone");
                Assert.Greater(l.Lit, l.Shaded * 2f, "the half turned to the moon is clearly the lighter");
                Assert.Less(l.LitFoot, l.Lit * 0.6f, "a leaf is dark at its heart, where its veins meet");
                Assert.Less(l.stalkTone, 0.2f, "its stalk is ink");
            }
            Assert.Greater(leaves.Max(l => l.Lit) - leaves.Min(l => l.Lit), 0.8f, "the leaves at the back are darker than those in front");
            Assert.That(leaves.Average(l => l.Lit), Is.InRange(1.1f, 1.8f), "on the whole a little lighter than the stone, no more");
            Assert.Less(stemTone / stems, leaves.Average(l => l.Shaded) * 0.75f, "the stems are the darkest of it");

            // the lit half is the one whose lobe stands towards the moon: to +x on a leaf that hangs straight down
            int down = 0, rightLit = 0;
            foreach (var l in leaves)
            {
                if (Vector2.Angle(l.Along, Vector2.down) > 25f) continue;
                down++;
                if (l.sideToneR > l.sideToneL) rightLit++;
            }
            Assert.Greater(down, 40);
            Assert.AreEqual(down, rightLit, "the moon stands to the right");
        }

        [Test]
        public void ItsCover_SaysHowMuchOfTheLipCarriesIvy_AndThePlantsThatAreThereStay()
        {
            Assert.AreEqual(0, Grow(0f).vertexCount, "none asked for, none grown");
            var all = Grow(1f);
            var some = Grow(0.35f);
            Assert.Greater(some.vertexCount, 0);
            Assert.Less(some.vertexCount, all.vertexCount);
            var where = new HashSet<Vector3>(all.vertices);
            foreach (var p in some.vertices) Assert.IsTrue(where.Contains(p), "a plant of the thinner cover stands where it stood in the full one");

            // over many blocks about that share of the full cover
            long thin = 0, full = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                thin += Grow(0.35f, seed).vertexCount;
                full += Grow(1f, seed).vertexCount;
            }
            Assert.That((float)thin / full, Is.InRange(0.25f, 0.45f));
        }

        [Test]
        public void ATerrainBlock_WearsItsIvyOnItsFrontFace_AndNoneWhenToldSo()
        {
            var go = LevelKitFactory.Terrain(new Vector3(20f, 3f, 0f), Width, Height);
            made.Add(go);
            var block = go.GetComponent<TerrainBlock>();
            Assert.AreEqual(TerrainBlock.DefaultIvy, block.ivy, 1e-5f, "a block has some by itself");
            Assert.That(TerrainBlock.DefaultIvy, Is.InRange(0.2f, 0.6f));
            block.ivy = 1f;
            block.Rebuild();
            var ivy = block.transform.Find("__Generated/Ivy");
            Assert.IsNotNull(ivy);
            Assert.That(Vector3.Distance(ivy.localPosition, new Vector3(0f, 0f, -block.depth * 0.5f)), Is.LessThan(1e-4f), "on the front face");
            var r = ivy.GetComponent<MeshRenderer>();
            var grass = block.transform.Find("__Generated/Grass0");
            Assert.IsNotNull(grass);
            Assert.AreSame(grass.GetComponent<MeshRenderer>().sharedMaterial, r.sharedMaterial, "in the grass's ink: it has its tones and sways in its wind");
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, r.shadowCastingMode);
            Assert.IsNull(ivy.GetComponent<Collider>(), "only drawn");
            float face = block.transform.position.z - block.depth * 0.5f;
            foreach (var p in ivy.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                var w = ivy.TransformPoint(p);
                Assert.Less(w.z, face, "before the face");
                Assert.Less(w.y, block.TopY, "under the top: the grass is the top's");
                Assert.That(w.x, Is.InRange(block.LeftX, block.RightX));
            }

            block.ivy = 0f;
            block.Rebuild();
            Assert.IsNull(block.transform.Find("__Generated/Ivy"), "told to carry none");

            // too low or too narrow for it
            foreach (var size in new[] { new Vector2(Width, 0.7f), new Vector2(1f, Height) })
            {
                var small = LevelKitFactory.Terrain(new Vector3(40f, 3f, 0f), size.x, size.y);
                made.Add(small);
                var sb = small.GetComponent<TerrainBlock>();
                sb.ivy = 1f;
                sb.Rebuild();
                Assert.IsNull(small.transform.Find("__Generated/Ivy"), size.ToString());
            }
        }

        /// <summary>The kit's blocks carry their ivy written down. A field left out of a prefab is filled in when the
        /// prefab is imported, from whatever the script says that day, and stays so in the Library: the first stills
        /// were shot with 0.35 of cover while the script said 0.4.</summary>
        [Test]
        public void TheKitsBlocks_CarryTheirIvyWrittenDown()
        {
            foreach (var name in new[] { "Cliff", "Ledge", "Platform", "Wall" })
            {
                string path = "Assets/_CrimsonVeil/LevelKit/Prefabs/" + name + ".prefab";
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, path);
                var block = prefab.GetComponentInChildren<TerrainBlock>(true);
                Assert.IsNotNull(block, name);
                Assert.AreEqual(TerrainBlock.DefaultIvy, block.ivy, 1e-5f, name);
                StringAssert.Contains("ivy: ", System.IO.File.ReadAllText(path), name + ": written in the prefab itself");
            }
        }

        /// <summary>The level as saved: a good part of its blocks carry ivy, and all of it is a small share of the
        /// level's grass (374 thousand triangles).</summary>
        [Test]
        public void InTheRuins_ManyBlocksCarryIvy_AndItCostsLittle()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                int blocks = 0, with = 0; long tris = 0;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var block in root.GetComponentsInChildren<TerrainBlock>())
                    {
                        blocks++;
                        if (block.transform.Find("__Generated") == null) block.Rebuild();
                        var ivy = block.transform.Find("__Generated/Ivy");
                        if (ivy == null) continue;
                        with++;
                        tris += ivy.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
                    }
                Assert.Greater(blocks, 40);
                Assert.Greater(with, blocks / 3, "blocks with ivy");
                Assert.Less(tris, 90000, "triangles of ivy in the whole level");
                Assert.Greater(tris, 15000);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
