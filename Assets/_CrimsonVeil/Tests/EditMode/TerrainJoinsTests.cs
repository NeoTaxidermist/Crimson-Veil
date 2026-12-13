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
    /// What a terrain block knows of the blocks beside it (<see cref="TerrainJoins"/>).
    /// (v0.259.0, step B of the stones and the bricks) Where rock met masonry the joins were worked: teeth of bricks
    /// into the rock, the rock's stones between them, a foundation under a wall on rock, fallen bricks.
    /// (v0.260.0) The user on the stills before and after: "Tyvlo to je jak pest na oko ty prechody" - and chose the
    /// straight seams back. What is left and tested here: two blocks side by side close their seam (the haze
    /// behind showed through it as a white hairline), rock sets no stone of its own where masonry stands in
    /// it, and a wall has lost some of its bricks. A wall ends straight and nothing lies on the rock.
    /// </summary>
    [Category("World")]
    public class TerrainJoinsTests
    {
        const float Depth = 4f, Hz = Depth * 0.5f;
        const string ScenePath = "Assets/_CrimsonVeil/Scenes/Prototype_Ruins.unity";

        readonly List<Object> made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
        }

        Mesh Made(Mesh m) { made.Add(m); return m; }

        static TerrainBox Box(float left, float right, float bottom, float top, TerrainStyle style)
            => new TerrainBox { left = left, right = right, bottom = bottom, top = top, style = style };

        // A wall 2 m wide from y -20 to 10, and rock to its right from x 2 to 14 with its top at y 4.
        static TerrainBox Wall() => Box(0f, 2f, -20f, 10f, TerrainStyle.Ruin);
        static TerrainBox Rock() => Box(2f, 14f, -12f, 4f, TerrainStyle.Rock);

        /// <summary>So proud of the face lies a seam's strip (the one over, the one under): it is the face itself.</summary>
        static bool IsStrip(float proud)
            => Mathf.Abs(proud - ProceduralMeshes.SeamProud) < 1e-5f || Mathf.Abs(proud - ProceduralMeshes.SeamProudUnder) < 1e-5f;

        /// <summary>So proud of the face: a stone or a brick (its front, its chamfer).</summary>
        static bool IsStone(float proud) => proud > 1e-3f && !IsStrip(proud);

        /// <summary>The corners of the strips over its seams (four a strip).</summary>
        static int CoverCorners(Mesh m, float hz) => m.vertices.Count(v => IsStrip(-hz - v.z));

        [Test]
        public void OfTwoBlocksSideBySide_EachLaysItsOwnFaceOutToTheSeam_OneStripUnderTheOthers()
        {
            // rock and masonry: the masonry's strip lies over, the rock's goes under it
            var ofWall = TerrainJoins.Of(Wall(), new[] { Rock() }); var ofRock = TerrainJoins.Of(Rock(), new[] { Wall() });
            Assert.AreEqual(1, ofWall.seams.Count); Assert.AreEqual(1, ofRock.seams.Count);
            var s = ofWall.seams[0]; var r = ofRock.seams[0];
            Assert.AreEqual(1f, s.edge, 1e-4f, "the wall's right side, from its middle"); Assert.AreEqual(+1, s.side);
            Assert.IsFalse(s.under, "the masonry's lies over"); Assert.AreEqual(0f, s.reach, 1e-6f, "and ends at the wall's own side");
            Assert.AreEqual(-6f, r.edge, 1e-4f, "the rock's left side, from its middle"); Assert.AreEqual(-1, r.side);
            Assert.IsTrue(r.under, "the rock's lies under"); Assert.AreEqual(ProceduralMeshes.SeamLap, r.reach, 1e-6f, "and goes on a little, beneath the wall's");
            Assert.AreEqual(-12f + ProceduralMeshes.SeamOverFoot - 10f, s.from, 1e-4f, "from over the rock's cut-off corner (its foot at -12)");
            Assert.AreEqual(4f - ProceduralMeshes.SeamUnderTop - 10f, s.to, 1e-4f, "to under the rock's chipped corner (its top at 4)");
            Assert.AreEqual(s.from + 10f, r.from + 4f, 1e-4f, "the same stretch, each from its own top"); Assert.AreEqual(s.to + 10f, r.to + 4f, 1e-4f);
            Assert.AreEqual(0, ofWall.clear.Count); Assert.AreEqual(0, ofRock.clear.Count);
            Assert.Greater(ProceduralMeshes.SeamCover, ProceduralMeshes.SideRelief + 0.01f, "from further inside than a side wanders");
            Assert.Less(ProceduralMeshes.SeamProud, ProceduralMeshes.CopingProud - 0.01f - 0.0003f, "under the coping's chamfer (1 cm deep), the flattest there is");
            Assert.Less(ProceduralMeshes.SeamProudUnder, ProceduralMeshes.SeamProud - 0.0005f, "the strip under lies clear of the one over");
            Assert.Greater(ProceduralMeshes.SeamProudUnder, 0.0005f, "and of the face");
            Assert.That(ProceduralMeshes.SeamLap, Is.InRange(0.003f, ProceduralMeshes.SeamCover - 0.02f), "beneath the other's strip, never past it");
            // mirrored: the rock to the left of the wall
            var leftRock = Box(-12f, 0f, -12f, 4f, TerrainStyle.Rock);
            var mirrored = TerrainJoins.Of(Wall(), new[] { leftRock }).seams[0];
            Assert.AreEqual(-1, mirrored.side); Assert.AreEqual(-1f, mirrored.edge, 1e-4f); Assert.IsFalse(mirrored.under);
            var mirroredRock = TerrainJoins.Of(leftRock, new[] { Wall() }).seams[0];
            Assert.AreEqual(+1, mirroredRock.side); Assert.AreEqual(6f, mirroredRock.edge, 1e-4f); Assert.IsTrue(mirroredRock.under);
            // not quite touching, or a little into one another: the strip under goes to the other block's side
            Assert.AreEqual(0.03f + ProceduralMeshes.SeamLap, TerrainJoins.Of(Rock(), new[] { Box(0f, 1.97f, -20f, 10f, TerrainStyle.Ruin) }).seams[0].reach, 1e-5f, "3 cm apart");
            Assert.AreEqual(-0.03f + ProceduralMeshes.SeamLap, TerrainJoins.Of(Rock(), new[] { Box(0f, 2.03f, -20f, 10f, TerrainStyle.Ruin) }).seams[0].reach, 1e-5f, "3 cm into one another");

            // of one make: the left one's strip lies over, whichever is asked first
            foreach (var style in new[] { TerrainStyle.Rock, TerrainStyle.Ruin })
            {
                var left = Box(-10f, 0f, -6f, 2f, style); var right = Box(0f, 9f, -9f, 0f, style);
                var pair = new[] { left, right };
                var ofLeft = TerrainJoins.Of(left, pair, 0); var ofRight = TerrainJoins.Of(right, pair, 1);
                Assert.AreEqual(1, ofLeft.seams.Count, style.ToString()); Assert.AreEqual(1, ofRight.seams.Count, style.ToString());
                Assert.AreEqual(5f, ofLeft.seams[0].edge, 1e-4f); Assert.AreEqual(+1, ofLeft.seams[0].side); Assert.IsFalse(ofLeft.seams[0].under, style.ToString());
                Assert.AreEqual(-4.5f, ofRight.seams[0].edge, 1e-4f); Assert.AreEqual(-1, ofRight.seams[0].side); Assert.IsTrue(ofRight.seams[0].under, style.ToString());
                Assert.AreEqual(-6f + ProceduralMeshes.SeamOverFoot - 2f, ofLeft.seams[0].from, 1e-4f, "the higher of the two feet");
                Assert.AreEqual(0f - ProceduralMeshes.SeamUnderTop - 2f, ofLeft.seams[0].to, 1e-4f, "the lower of the two tops");
                Assert.AreEqual(0, ofLeft.clear.Count + ofRight.clear.Count, "of one make: nothing to keep off");
                var low = Box(0f, 9f, -9f, -5.4f, style);
                Assert.IsNull(TerrainJoins.Of(left, new[] { low }), "too short a seam: none"); Assert.IsNull(TerrainJoins.Of(low, new[] { left }), "from neither side");
            }

            // blocks that do not stand side by side
            Assert.IsNull(TerrainJoins.Of(Wall(), new[] { Box(2.5f, 14f, -12f, 4f, TerrainStyle.Rock) }), "half a metre apart");
            Assert.IsNull(TerrainJoins.Of(Wall(), new[] { Box(2f, 14f, 10f, 14f, TerrainStyle.Rock) }), "corner to corner");
            Assert.IsNull(TerrainJoins.Of(Wall(), new[] { Box(-6f, 8f, 10f, 14f, TerrainStyle.Ruin) }), "one on the other");
            Assert.IsNull(TerrainJoins.Of(Wall(), new[] { Box(-6f, 8f, 10f, 14f, TerrainStyle.Rock) }), "rock lying on the wall");
            var onRock = Box(4f, 10f, 0f, 4f, TerrainStyle.Ruin); var under = Box(0f, 16f, -8f, 0f, TerrainStyle.Rock);
            Assert.IsNull(TerrainJoins.Of(onRock, new[] { under }), "a wall standing on rock"); Assert.IsNull(TerrainJoins.Of(under, new[] { onRock }), "and the rock under it");
        }

        [Test]
        public void TheStampOfABlocksJoins_DoesNotAskInWhichOrderItsNeighboursWereFound()
        {
            var leftRock = Box(-12f, 0f, -12f, 4f, TerrainStyle.Rock);
            var one = TerrainJoins.Of(Wall(), new[] { leftRock, Rock() }); var other = TerrainJoins.Of(Wall(), new[] { Rock(), leftRock });
            Assert.AreEqual(2, one.seams.Count, "a wall with rock on both its sides covers both seams");
            Assert.AreNotEqual(one.seams[0].side, other.seams[0].side, "(the joins stand in the order the blocks were found in)");
            Assert.AreEqual(one.Stamp(), other.Stamp(), "the stamp does not ask in which order the blocks were found");
            Assert.AreNotEqual(0, one.Stamp(), "joins have a stamp");
            var onlyRight = TerrainJoins.Of(Wall(), new[] { Rock() });
            Assert.AreNotEqual(one.Stamp(), onlyRight.Stamp(), "other joins, another stamp");
            Assert.AreNotEqual(onlyRight.Stamp(), TerrainJoins.Of(Wall(), new[] { Box(2f, 14f, -12f, 5f, TerrainStyle.Rock) }).Stamp(), "a neighbour a metre taller: another stamp");
            // itself in the list, told where: left out
            var both = new[] { Wall(), Rock() };
            Assert.AreEqual(onlyRight.Stamp(), TerrainJoins.Of(both[0], both, 0).Stamp());
            Assert.AreEqual(TerrainJoins.Of(Rock(), new[] { Wall() }).Stamp(), TerrainJoins.Of(both[1], both, 1).Stamp());
            Assert.AreNotEqual(onlyRight.Stamp(), TerrainJoins.Of(both[1], both, 1).Stamp(), "the rock's strip is another than the wall's");
            Assert.IsNull(TerrainJoins.Of(both[0], new[] { Wall() }, 0), "alone in the list: no joins");
        }

        [Test]
        public void AStripOverASeam_IsTheBlocksOwnFace_LaidOutToItsSide_OrALittlePastItUnderTheOthers()
        {
            foreach (var style in new[] { TerrainStyle.Rock, TerrainStyle.Ruin })
                foreach (bool under in new[] { false, true })
                {
                    // the block built: 10 wide, 8 tall, its top at 2 - the left one of two of a make (its strip lies
                    // over) or the right one (under)
                    var self = under ? Box(0f, 10f, -6f, 2f, style) : Box(-10f, 0f, -6f, 2f, style);
                    var other = under ? Box(-9f, 0f, -9f, 0f, style) : Box(0f, 9f, -9f, 0f, style);
                    var joins = TerrainJoins.Of(self, new[] { other });
                    string who = style + (under ? " under" : " over");
                    Assert.AreEqual(under, joins.seams[0].under, who);
                    float proud = under ? ProceduralMeshes.SeamProudUnder : ProceduralMeshes.SeamProud;
                    // (in the block's own space its sides are at -5 and 5)
                    float left = under ? -5f - ProceduralMeshes.SeamLap : 5f - ProceduralMeshes.SeamCover;
                    float right = under ? -5f + ProceduralMeshes.SeamCover : 5f;
                    var alone = Made(ProceduralMeshes.Terrain(10f, 8f, Depth, style, 0.7f, 5));
                    var mesh = Made(ProceduralMeshes.Terrain(10f, 8f, Depth, style, 0.7f, 5, joins));
                    Assert.AreEqual(alone.vertexCount + 4, mesh.vertexCount, who + ": four corners more, and nothing else is other");
                    Assert.AreEqual(alone.triangles.Length + 6, mesh.triangles.Length, who + ": two triangles");
                    Assert.AreEqual(0, CoverCorners(alone, Hz), who + ": alone it has none");
                    var v = mesh.vertices; var n = mesh.normals; var col = mesh.colors; var tris = mesh.triangles;
                    var cover = new List<int>();
                    for (int i = 0; i < v.Length; i++) if (Mathf.Abs(-Hz - v[i].z - proud) < 1e-5f) cover.Add(i);
                    Assert.AreEqual(4, cover.Count, who);
                    Assert.AreEqual(left, cover.Min(i => v[i].x), 1e-4f, who + ": from"); Assert.AreEqual(right, cover.Max(i => v[i].x), 1e-4f, who + ": to");
                    Assert.AreEqual(joins.seams[0].from, cover.Min(i => v[i].y), 1e-4f, who); Assert.AreEqual(joins.seams[0].to, cover.Max(i => v[i].y), 1e-4f, who);
                    // it is drawn as the face it lies on is: the same flag, the same tone, facing the camera
                    int face = -1;
                    for (int i = 0; i < v.Length && face < 0; i++) if (n[i].z < -0.99f && Mathf.Abs(v[i].z + Hz) < 1e-5f) face = i;
                    foreach (int i in cover)
                    {
                        Assert.Less(n[i].z, -0.99f, who);
                        Assert.AreEqual(col[face].a, col[i].a, who + ": the face's flag"); Assert.AreEqual(col[face].r, col[i].r, 1e-4f, who + ": the face's tone");
                    }
                    Assert.AreEqual(style == TerrainStyle.Rock ? ProceduralMeshes.GroundFlag : ProceduralMeshes.GroundPlainFlag, col[cover[0]].a, who);
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (!cover.Contains(tris[t])) continue;
                        var turn = Vector3.Cross(v[tris[t + 1]] - v[tris[t]], v[tris[t + 2]] - v[tris[t]]);
                        Assert.Less(turn.z, 0f, who + ": its triangles face the camera");
                    }
                    // no stone of the block stands out past its end, joined or not: its end is a straight line
                    foreach (var p in v) if (IsStone(-Hz - p.z)) Assert.LessOrEqual(Mathf.Abs(p.x), 5f + 0.02f, who + ": a stone past the block's end");
                }
        }

        [Test]
        public void WhereMasonryStandsInTheRock_TheRockSetsNoStoneOfItsOwnThere()
        {
            // (as at the start of the ruins: a wall 2 m wide let a metre into the rock's end, both fronts in one plane)
            var rock = Box(-14f, 11f, -12f, 0f, TerrainStyle.Rock); var wall = Box(-15f, -13f, -5.5f, 4.5f, TerrainStyle.Ruin);
            var joins = TerrainJoins.Of(rock, new[] { wall });
            Assert.AreEqual(1, joins.clear.Count); Assert.AreEqual(0, joins.seams.Count, "their sides do not meet");
            var c = joins.clear[0];
            // (in the rock's space: x from its middle at -1.5, y from its top)
            Assert.AreEqual(-12.5f - 0.06f, c.xMin, 1e-4f); Assert.AreEqual(-11.5f + 0.06f, c.xMax, 1e-4f, "the metre of it the wall stands in");
            Assert.AreEqual(-5.5f - 0.06f, c.yMin, 1e-4f, "down to the wall's foot"); Assert.AreEqual(0.06f, c.yMax, 1e-4f, "up to the rock's top");
            Assert.IsNull(TerrainJoins.Of(wall, new[] { rock }), "the wall is built as ever");
            Assert.IsNull(TerrainJoins.Of(rock, new[] { Box(-15f, -13f, -5.5f, 4.5f, TerrainStyle.Rock) }), "rock in rock: nothing to keep off");

            int there = 0;
            foreach (int seed in new[] { 1, 3, 8, 21, 34 })
            {
                var alone = Made(ProceduralMeshes.Terrain(25f, 12f, Depth, TerrainStyle.Rock, 0.7f, seed)).vertices;
                var joined = Made(ProceduralMeshes.Terrain(25f, 12f, Depth, TerrainStyle.Rock, 0.7f, seed, joins)).vertices;
                bool In(Vector3 v) => IsStone(-Hz - v.z) && v.x < c.xMax && v.y > c.yMin;
                there += alone.Count(In);
                Assert.AreEqual(0, joined.Count(In), "seed " + seed + ": no stone of the rock's where the wall stands");
                // (a stone is at most 1.3 m long: further off, the face is as it was)
                Assert.AreEqual(alone.Count(v => v.x > c.xMax + 1.5f), joined.Count(v => v.x > c.xMax + 1.5f), "seed " + seed);
                Assert.AreEqual(alone.Count(v => v.y < c.yMin - 0.8f), joined.Count(v => v.y < c.yMin - 0.8f), "seed " + seed);
            }
            Assert.Greater(there, 0, "(alone, the rock had stones there)");
        }

        /// <summary>The fronts of a wall's bricks, course by course: each one's reach from left to right.</summary>
        static Dictionary<int, List<Vector2>> BrickFronts(Mesh m)
        {
            var v = m.vertices; var n = m.normals;
            var rows = new Dictionary<int, List<Vector2>>();
            // (a brick stands 6 to 11 cm proud, the coping 1.2; its front is the first quad it is built of)
            var fronts = new List<int>();
            for (int i = 0; i < v.Length; i++) if (n[i].z < -0.99f && -Hz - v[i].z > 0.055f) fronts.Add(i);
            Assert.AreEqual(0, fronts.Count % 4, "four corners a brick");
            for (int k = 0; k < fronts.Count; k += 4)
            {
                Assert.AreEqual(fronts[k] + 3, fronts[k + 3], "(a front's corners stand together)");
                float x0 = float.MaxValue, x1 = float.MinValue, y = 0f;
                for (int c = 0; c < 4; c++) { var p = v[fronts[k + c]]; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y += p.y * 0.25f; }
                // (a course's bricks have their middles 0.24 under its line: the lines 0.4, 0.88, 1.36... under the top)
                int row = Mathf.RoundToInt((-ProceduralMeshes.MasonryFirstCourse - ProceduralMeshes.MasonryCourse * 0.5f - y) / ProceduralMeshes.MasonryCourse);
                if (!rows.TryGetValue(row, out var list)) rows[row] = list = new List<Vector2>();
                list.Add(new Vector2(x0, x1));
            }
            return rows;
        }

        [Test]
        public void AWall_HasLostSomeOfItsBricks_AboutOneInSixteen_NeverTwoSideBySide()
        {
            const float width = 14f, height = 12f, hw = width * 0.5f;
            int bricks = 0, holes = 0, wallsWithHoles = 0;
            float widest = 0f;
            for (int seed = 1; seed <= 10; seed++)
            {
                var rows = BrickFronts(Made(ProceduralMeshes.Terrain(width, height, Depth, TerrainStyle.Ruin, 0.7f, seed)));
                int lowest = rows.Keys.Max(), before = holes;
                Assert.Greater(lowest, 18, "seed " + seed + ": courses down the wall");
                foreach (var row in rows)
                {
                    // (the last courses are cut to the wall's foot)
                    if (row.Key > lowest - 2) continue;
                    var list = row.Value.OrderBy(b => b.x).ToList();
                    bricks += list.Count;
                    // Between two bricks' fronts lie the joint and their two chamfers (0.26 m at most); a course
                    // begins up to 0.48 from the wall's end. A gap of 0.75 m or more is a brick that is not there.
                    float at = -hw;
                    foreach (var b in list) { if (b.x - at > 0.75f) holes++; widest = Mathf.Max(widest, b.x - at); at = b.y; }
                    if (hw - at > 0.75f) holes++;
                    widest = Mathf.Max(widest, hw - at);
                }
                if (holes > before) wallsWithHoles++;
            }
            Assert.Greater(bricks, 2500);
            float share = (float)holes / (holes + bricks);
            Assert.That(share, Is.InRange(0.035f, 0.085f), "the share of bricks gone (MasonryMissing: " + ProceduralMeshes.MasonryMissing + ")");
            Assert.AreEqual(10, wallsWithHoles, "every wall of that size has lost some");
            // A hole is one brick wide: 1.3 m at most, with the joint and chamfers beside it 1.56, at a course's end
            // 1.8. Two bricks gone side by side leave 2.26 m on average; without the rule about ten such pairs are
            // to be expected in these ten walls (in the ruins a course at eye level had three of its six gone: a
            // bare patch of wall).
            Assert.Less(widest, 2f, "never two bricks side by side are gone");
            // which brick is gone is told by the wall's seed, the course and the brick's place alone
            Assert.AreEqual(ProceduralMeshes.Hash01(3, 7, 2), ProceduralMeshes.Hash01(3, 7, 2));
            Assert.AreNotEqual(ProceduralMeshes.Hash01(3, 7, 2), ProceduralMeshes.Hash01(3, 7, 3));
            int under = 0;
            for (int i = 0; i < 20000; i++) if (ProceduralMeshes.Hash01(i / 200, i % 200, i % 7) < 0.25f) under++;
            Assert.That(under / 20000f, Is.InRange(0.23f, 0.27f), "evenly from 0 to 1");
        }

        GameObject Block(Vector3 top, float width, float height, TerrainStyle style, int seed)
        {
            var go = LevelKitFactory.Terrain(top, width, height, style, seed);
            made.Add(go);
            return go;
        }

        static Mesh Body(TerrainBlock block) => block.transform.Find("__Generated/Body").GetComponent<MeshFilter>().sharedMesh;

        [Test]
        public void Blocks_FindWhatTheyMeet_AndANeighbourBuiltBeforeIsBuiltAgain()
        {
            // far from anything a test or an open scene may hold
            var at = new Vector3(4000f, 300f, 0f);
            var wall = Block(at + new Vector3(1f, 10f, 0f), 2f, 30f, TerrainStyle.Ruin, 7).GetComponent<TerrainBlock>();
            Assert.AreEqual(0, wall.JoinsBuilt, "alone: no joins");
            Assert.AreEqual(0, CoverCorners(Body(wall), Hz));

            var rock = Block(at + new Vector3(8f, 4f, 0f), 12f, 16f, TerrainStyle.Rock, 3).GetComponent<TerrainBlock>();
            Assert.AreNotEqual(0, wall.JoinsBuilt, "the wall, built before the rock stood beside it, was built again: its face is laid out to their seam");
            Assert.AreEqual(4, CoverCorners(Body(wall), Hz));
            Assert.AreNotEqual(0, rock.JoinsBuilt, "and so is the rock's"); Assert.AreEqual(4, CoverCorners(Body(rock), Hz));
            Assert.AreEqual(rock.JoinsNow(), rock.JoinsBuilt); Assert.AreEqual(wall.JoinsNow(), wall.JoinsBuilt);
            Assert.AreEqual(new Vector3(2f, 30f, 4f), wall.GetComponent<BoxCollider>().size, "what the hero touches is the block as it was");
            Assert.LessOrEqual(Body(wall).bounds.max.x, 1f + 1e-3f, "the wall ends straight, at its own side");
            Assert.GreaterOrEqual(Body(rock).bounds.min.x, -6f - ProceduralMeshes.SideRelief - 1e-3f, "and the rock no further out than its side wanders");
            Assert.LessOrEqual(Body(rock).bounds.max.y, 0.05f, "nothing lies on the rock");

            // moved away (the editor tells it): both are as if alone
            wall.transform.position += new Vector3(-40f, 0f, 0f);
            wall.Moved();
            Assert.AreEqual(0, wall.JoinsBuilt); Assert.AreEqual(0, CoverCorners(Body(wall), Hz));
            Assert.AreEqual(0, rock.JoinsBuilt, "and the rock it left was built again"); Assert.AreEqual(0, CoverCorners(Body(rock), Hz));

            // back, but with its front in another plane, or turned: no join
            wall.transform.position += new Vector3(40f, 0f, 1f);
            wall.Moved();
            Assert.AreEqual(0, wall.JoinsBuilt, "its front lies a metre behind the rock's");
            wall.transform.position += new Vector3(0f, 0f, -1f);
            wall.transform.rotation = Quaternion.Euler(0f, 0f, 3f);
            wall.Rebuild();
            Assert.AreEqual(0, wall.JoinsBuilt, "turned: it joins nothing");
            wall.transform.rotation = Quaternion.identity;
            wall.Rebuild();
            Assert.AreNotEqual(0, wall.JoinsBuilt, "square again: joined again");

            // the rock moved away instead: the wall it left is built again
            rock.transform.position += new Vector3(30f, 0f, 0f);
            rock.Moved();
            Assert.AreEqual(0, wall.JoinsBuilt, "the neighbour left: the wall is as if alone"); Assert.AreEqual(0, CoverCorners(Body(wall), Hz));
        }

        /// <summary>The level as saved: its blocks are built for one another when it opens - every seam of two blocks
        /// side by side is closed from both its sides - and no join is worked: a wall ends straight, nothing lies on
        /// the rock.</summary>
        [Test]
        public void InTheRuins_AsSaved_EverySeamIsClosedFromBothSides_AWallEndsStraight_NothingLiesOnTheRock()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var blocks = new List<TerrainBlock>();
                foreach (var root in scene.GetRootGameObjects()) blocks.AddRange(root.GetComponentsInChildren<TerrainBlock>());
                var boxes = blocks.Select(b => b.Box().Value).ToList();
                int covered = 0, under = 0, sideBySide = 0, cleared = 0, covers = 0;
                for (int a = 0; a < boxes.Count; a++)
                    for (int c = 0; c < boxes.Count; c++)
                        if (a != c && Mathf.Abs(boxes[a].right - boxes[c].left) <= TerrainJoins.Touch
                            && Mathf.Min(boxes[a].top, boxes[c].top) - ProceduralMeshes.SeamUnderTop - Mathf.Max(boxes[a].bottom, boxes[c].bottom) - ProceduralMeshes.SeamOverFoot >= ProceduralMeshes.SeamLeast)
                            sideBySide++;
                for (int i = 0; i < blocks.Count; i++)
                {
                    var b = blocks[i];
                    if (b.transform.Find("__Generated") == null) b.Rebuild();
                    string who = b.name + " at x " + b.transform.position.x.ToString("F1");
                    Assert.AreEqual(b.JoinsNow(), b.JoinsBuilt, who + ": built with the joins it has");
                    var mesh = Body(b);
                    float hz = b.depth * 0.5f, hw = b.width * 0.5f;
                    covers += CoverCorners(mesh, hz) / 4;
                    foreach (var v in mesh.vertices)
                    {
                        if (IsStone(-hz - v.z)) Assert.LessOrEqual(Mathf.Abs(v.x), hw + 0.02f, who + ": a stone past its end at y " + v.y.ToString("F2"));
                        Assert.LessOrEqual(v.y, 0.05f, who + ": something on its top at x " + v.x.ToString("F2"));
                    }
                    var joins = TerrainJoins.Of(boxes[i], boxes, i);
                    if (joins == null) { Assert.AreEqual(0, b.JoinsBuilt, who); continue; }
                    Assert.AreEqual(joins.Stamp(), b.JoinsBuilt, who);
                    covered += joins.seams.Count; under += joins.seams.Count(s => s.under); cleared += joins.clear.Count;
                    if (b.style == TerrainStyle.Ruin) Assert.AreEqual(0, joins.clear.Count, who + ": that is the rock's");
                }
                Assert.Greater(sideBySide, 20, "blocks side by side");
                Assert.AreEqual(2 * sideBySide, covered, "each of their seams is closed from both its sides");
                Assert.AreEqual(sideBySide, under, "one of the two strips under the other");
                Assert.AreEqual(covered, covers, "and the strips are in the meshes");
                Assert.GreaterOrEqual(cleared, 1, "the wall let into the rock at the level's start");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
