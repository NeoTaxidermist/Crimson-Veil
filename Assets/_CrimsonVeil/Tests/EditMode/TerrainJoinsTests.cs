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
    /// (v0.259.0, step B of the stones and the bricks; the user, 2026-12-12: "nejak mi nesedi ty prechody mez kameny
    /// a cihlamy", and to step A on 2026-12-13: "ano") Where rock meets masonry the seam was a straight line. Now the
    /// wall's courses stand out into the rock in teeth and the rock fits its stones between them, a wall standing on
    /// rock has a foundation of large rough stones, and bricks that fell lie under a wall's side.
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

        static TerrainBox Box(float left, float right, float bottom, float top, TerrainStyle style, int seed)
            => new TerrainBox { left = left, right = right, bottom = bottom, top = top, style = style, seed = seed };

        // A wall 2 m wide from y -20 to 10, and rock to its right from x 2 to 14 with its top at y 4.
        static TerrainBox Wall(int seed = 7) => Box(0f, 2f, -20f, 10f, TerrainStyle.Ruin, seed);
        static TerrainBox Rock(int seed = 3) => Box(2f, 14f, -12f, 4f, TerrainStyle.Rock, seed);

        /// <summary>So proud of the face: a stone or a brick (its front, its chamfer) - the cover over a seam lies
        /// <see cref="ProceduralMeshes.SeamProud"/> proud and is the face itself.</summary>
        static bool IsStone(float proud) => proud > 1e-3f && Mathf.Abs(proud - ProceduralMeshes.SeamProud) > 1e-5f;

        /// <summary>What stands proud of a block's front face (the stones' fronts, chamfers and sides).</summary>
        static List<Vector3> Proud(Mesh m)
        {
            var list = new List<Vector3>();
            foreach (var v in m.vertices) if (IsStone(-Hz - v.z)) list.Add(v);
            return list;
        }

        static ProceduralMeshes.ToothRow? RowAt(List<ProceduralMeshes.ToothRow> rows, float y, float slack)
        {
            foreach (var r in rows) if (y >= r.foot - slack && y <= r.top + slack) return r;
            return null;
        }

        [Test]
        public void RockBesideMasonry_BothCarryTheJoin_AndWorkOutTheSameTeeth()
        {
            var ofWall = TerrainJoins.Of(Wall(), new[] { Rock() });
            var ofRock = TerrainJoins.Of(Rock(), new[] { Wall() });
            Assert.IsNotNull(ofWall); Assert.IsNotNull(ofRock);
            Assert.AreEqual(1, ofWall.teeth.Count, "the wall's join");
            Assert.AreEqual(1, ofRock.teeth.Count, "the rock's");
            var a = ofWall.teeth[0]; var b = ofRock.teeth[0];
            Assert.AreEqual(+1, a.side, "the rock lies to the right of the wall's end");
            Assert.AreEqual(1f, a.edge, 1e-4f, "the wall's right end, from its middle");
            Assert.AreEqual(0f, a.courses, 1e-4f, "its courses hang from its own top");
            Assert.AreEqual(-6f, b.edge, 1e-4f, "the same end, from the rock's middle");
            Assert.AreEqual(6f, b.courses, 1e-4f, "the wall's top stands 6 m over the rock's");
            Assert.AreEqual(a.side, b.side); Assert.AreEqual(a.seed, b.seed); Assert.AreEqual(7, a.seed, "the masonry's seed");
            Assert.AreEqual(a.from, b.from, "both work from the same numbers"); Assert.AreEqual(a.to, b.to);
            Assert.AreEqual(4f - ProceduralMeshes.TeethBelowTop - 10f, a.to, 1e-4f, "from under the lower top (the rock's, at 4)");
            Assert.AreEqual(-12f + ProceduralMeshes.TeethOverRockFoot - 10f, a.from, 1e-4f, "to over the rock's ragged foot (at -12)");

            var rows = ProceduralMeshes.ToothRows(a); var again = ProceduralMeshes.ToothRows(b);
            Assert.That(rows.Count, Is.InRange(29, 32), "a course every 0.48 m along 15 m");
            Assert.AreEqual(rows.Count, again.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                Assert.AreEqual(rows[i].row, again[i].row); Assert.AreEqual(rows[i].length, again[i].length);
                Assert.AreEqual(rows[i].missing, again[i].missing); Assert.AreEqual(rows[i].top, again[i].top);
                Assert.LessOrEqual(rows[i].top, a.to); Assert.GreaterOrEqual(rows[i].foot, a.from);
                Assert.AreEqual(ProceduralMeshes.MasonryCourse - ProceduralMeshes.MasonryJoint, rows[i].top - rows[i].foot, 1e-4f);
                if (i > 0) Assert.AreEqual(rows[i - 1].row + 1, rows[i].row, "course after course");
            }

            Assert.AreEqual(0, ofWall.clear.Count, "the masonry clears nothing");
            Assert.AreEqual(1, ofRock.clear.Count, "the rock keeps its own stones off the strip the teeth lie in");
            var strip = ofRock.clear[0];
            Assert.AreEqual(-6f - TerrainJoins.Touch, strip.xMin, 1e-4f); Assert.AreEqual(-6f + ProceduralMeshes.TeethStrip, strip.xMax, 1e-4f);
            Assert.AreEqual(-16f, strip.yMin, 1e-4f, "down to its foot"); Assert.AreEqual(0f, strip.yMax, 1e-4f, "up to its top");

            // mirrored: the rock to the left of the wall
            var left = TerrainJoins.Of(Wall(), new[] { Box(-12f, 0f, -12f, 4f, TerrainStyle.Rock, 3) });
            Assert.AreEqual(-1, left.teeth[0].side); Assert.AreEqual(-1f, left.teeth[0].edge, 1e-4f);
        }

        [Test]
        public void BlocksThatDoNotMeet_JoinNothing_AndBlocksOfOneMakeOnlyCoverTheirSeam()
        {
            Assert.IsNull(TerrainJoins.Of(Wall(), new[] { Box(2.5f, 14f, -12f, 4f, TerrainStyle.Rock, 3) }), "half a metre apart");
            Assert.IsNull(TerrainJoins.Of(Wall(), new[] { Box(2f, 14f, 10f, 14f, TerrainStyle.Rock, 3) }), "corner to corner");
            Assert.IsNull(TerrainJoins.Of(Wall(), new[] { Box(-6f, 8f, 10f, 14f, TerrainStyle.Ruin, 3) }), "masonry on masonry");
            // blocks of one make, side by side: a seam to cover (the one on the left does), and no more
            var beside = TerrainJoins.Of(Wall(), new[] { Box(2f, 14f, -12f, 4f, TerrainStyle.Ruin, 3) });
            Assert.AreEqual(1, beside.seams.Count, "masonry beside masonry");
            Assert.AreEqual(0, beside.teeth.Count + beside.clear.Count + beside.footings.Count + beside.rubble.Count);
            Assert.IsNull(TerrainJoins.Of(Rock(), new[] { Box(0f, 2f, -20f, 10f, TerrainStyle.Rock, 7) }), "rock beside rock: the one on the right");
            // (rock too narrow to take a tooth: nothing stands out past it)
            var narrow = TerrainJoins.Of(Wall(), new[] { Box(2f, 2.6f, -12f, 4f, TerrainStyle.Rock, 3) });
            Assert.AreEqual(0, narrow.teeth.Count); Assert.AreEqual(1, narrow.seams.Count);
            // itself in the list, told where: left out
            var both = new[] { Wall(), Rock() };
            Assert.AreEqual(1, TerrainJoins.Of(both[0], both, 0).teeth.Count);
            Assert.AreEqual(1, TerrainJoins.Of(both[1], both, 1).teeth.Count);
            Assert.AreNotEqual(0, TerrainJoins.Of(both[1], both, 1).Stamp(), "a join has a stamp");
            Assert.AreEqual(TerrainJoins.Of(both[1], both, 1).Stamp(), TerrainJoins.Of(Rock(), new[] { Wall() }).Stamp(), "the same joins, the same stamp");
            // a wall with rock on both its sides: whichever is found first
            var leftRock = Box(-12f, 0f, -12f, 4f, TerrainStyle.Rock, 5);
            var one = TerrainJoins.Of(Wall(), new[] { leftRock, Rock() }); var other = TerrainJoins.Of(Wall(), new[] { Rock(), leftRock });
            Assert.AreEqual(2, one.teeth.Count);
            Assert.AreNotEqual(one.teeth[0].side, other.teeth[0].side, "(the joins stand in the order the blocks were found in)");
            Assert.AreEqual(one.Stamp(), other.Stamp(), "the stamp does not ask in which order the blocks were found");
            Assert.AreNotEqual(one.Stamp(), TerrainJoins.Of(Wall(), new[] { Rock() }).Stamp(), "other joins, another stamp");
        }

        [Test]
        public void AJoinsTeeth_AreAlternatelyLongAndShort_NotStrictly_AndSomeBricksAreGone()
        {
            int rows = 0, longs = 0, shorts = 0, missing = 0, pairs = 0, steps = 0;
            for (int seed = 0; seed < 200; seed++)
                for (int side = -1; side <= 1; side += 2)
                {
                    var t = new TerrainJoins.Teeth { seed = seed, side = side, from = -20f, to = -0.3f };
                    bool? before = null;
                    foreach (var r in ProceduralMeshes.ToothRows(t))
                    {
                        rows++;
                        if (r.missing) { missing++; Assert.AreEqual(0f, r.length); before = null; continue; }
                        bool isLong = r.length >= ProceduralMeshes.ToothLongLeast;
                        if (isLong) { longs++; Assert.LessOrEqual(r.length, ProceduralMeshes.ToothLongMost); }
                        else { shorts++; Assert.LessOrEqual(r.length, ProceduralMeshes.ToothShortMost); }
                        if (before.HasValue) { pairs++; if (before.Value != isLong) steps++; }
                        before = isLong;
                    }
                }
            Assert.Greater(rows, 10000);
            Assert.That((float)missing / rows, Is.InRange(0.12f, 0.2f), "about one course in six has lost its last brick");
            Assert.That((float)longs / (longs + shorts), Is.InRange(0.45f, 0.55f), "as many long as short");
            Assert.That((float)steps / pairs, Is.InRange(0.6f, 0.76f), "mostly in step, one after the other - and not always");
            Assert.Less(ProceduralMeshes.ToothLongMost, ProceduralMeshes.TeethStrip - 0.2f, "the longest tooth leaves room for a stone of the rock's beyond it");
        }

        [Test]
        public void TheWallsBricks_StandOutIntoTheRock_AlongTheJoinOnly()
        {
            const float width = 2f, height = 30f, hw = width * 0.5f;
            foreach (int seed in new[] { 1, 3, 8, 21 })
            {
                var joins = TerrainJoins.Of(Wall(seed), new[] { Rock() });
                var rows = ProceduralMeshes.ToothRows(joins.teeth[0]);
                var alone = Proud(Made(ProceduralMeshes.Terrain(width, height, Depth, TerrainStyle.Ruin, 0.7f, seed)));
                var joined = Proud(Made(ProceduralMeshes.Terrain(width, height, Depth, TerrainStyle.Ruin, 0.7f, seed, joins)));
                string who = "seed " + seed;
                Assert.LessOrEqual(alone.Max(v => v.x), hw + 1e-3f, who + ": alone, nothing of it stands past its end");
                Assert.GreaterOrEqual(joined.Min(v => v.x), alone.Min(v => v.x) - 1e-3f, who + ": its other end is as it was");

                int beyond = 0;
                foreach (var v in joined)
                {
                    if (v.x <= hw + 5e-3f) continue;
                    beyond++;
                    var row = RowAt(rows, v.y, 0.03f);
                    Assert.IsTrue(row.HasValue, who + ": a brick past the end at y " + v.y + " lies in one of the join's courses");
                    Assert.IsFalse(row.Value.missing, who + ": not where the course lost its brick");
                    Assert.LessOrEqual(v.x, hw + row.Value.length + 0.01f, who + ": no further than its tooth");
                }
                Assert.Greater(beyond, 8 * rows.Count(r => r.length >= ProceduralMeshes.ToothLongLeast), who + ": the long teeth are there");

                foreach (var r in rows)
                {
                    float reach = float.MinValue;
                    // (a brick's corners lie on its course's lines; it is tilted by up to a degree)
                    foreach (var v in joined) if (v.y > r.foot - 0.02f && v.y < r.top + 0.02f) reach = Mathf.Max(reach, v.x);
                    string course = who + " course " + r.row;
                    if (r.missing) Assert.Less(reach, hw - 0.25f, course + ": its last brick is gone, the bed shows");
                    else Assert.That(reach, Is.InRange(hw + r.length - 0.07f, hw + r.length + 0.01f), course + ": its last brick ends where its tooth does");
                }
            }
        }

        [Test]
        public void TheRock_KeepsItsOwnStonesOffTheTeeth_AndFitsItsStonesBetweenThem()
        {
            const float width = 12f, height = 16f;
            foreach (int seed in new[] { 1, 3, 8, 21 })
            {
                var joins = TerrainJoins.Of(Rock(seed), new[] { Wall() });
                var t = joins.teeth[0];
                var rows = ProceduralMeshes.ToothRows(t);
                var alone = Proud(Made(ProceduralMeshes.Terrain(width, height, Depth, TerrainStyle.Rock, 0.7f, seed)));
                var joined = Proud(Made(ProceduralMeshes.Terrain(width, height, Depth, TerrainStyle.Rock, 0.7f, seed, joins)));
                string who = "seed " + seed;
                float strip = t.edge + ProceduralMeshes.TeethStrip;
                Assert.Greater(alone.Count(v => v.x < strip), 0, who + ": alone it has stones of its own there");

                int fitted = 0, intoTheWall = 0;
                foreach (var v in joined)
                {
                    if (v.x > strip + 1e-3f) continue;
                    fitted++;
                    var row = RowAt(rows, v.y - t.courses, 0.03f);
                    Assert.IsTrue(row.HasValue, who + ": in the strip, a stone at y " + v.y + " lies in one of the wall's courses");
                    Assert.LessOrEqual(-Hz - v.z, ProceduralMeshes.JoinStoneProud + 1e-4f, who + ": no prouder than the wall's ivy lies");
                    if (row.Value.missing) { if (v.x < t.edge) intoTheWall++; }
                    else Assert.GreaterOrEqual(v.x, t.edge + row.Value.length + 0.03f, who + ": clear of the course's tooth");
                    Assert.GreaterOrEqual(v.x, t.edge - 0.4f, who + ": and no deeper into the wall than the hole a brick left");
                }
                Assert.Greater(fitted, 20 * 10, who + ": stones between the teeth (at least ten of them)");
                if (rows.Any(r => r.missing)) Assert.Greater(intoTheWall, 0, who + ": one reaches into the hole a missing brick left");

                // the rest of the face is as it was
                float far = strip + 1.7f;
                Assert.AreEqual(alone.Count(v => v.x > far), joined.Count(v => v.x > far), who + ": beyond the join nothing changed");
            }
        }

        [Test]
        public void WhereTwoBlocksStandSideBySide_OneOfThemCoversTheSeam()
        {
            // rock and masonry: the masonry covers, over the height they share
            var ofWall = TerrainJoins.Of(Wall(), new[] { Rock() });
            Assert.AreEqual(1, ofWall.seams.Count);
            Assert.AreEqual(0, TerrainJoins.Of(Rock(), new[] { Wall() }).seams.Count, "not the rock");
            var s = ofWall.seams[0];
            Assert.AreEqual(1f, s.edge, 1e-4f); Assert.AreEqual(+1, s.side);
            Assert.AreEqual(-12f + ProceduralMeshes.SeamOverFoot - 10f, s.from, 1e-4f, "from over the rock's cut-off corner (its foot at -12)");
            Assert.AreEqual(4f - ProceduralMeshes.SeamUnderTop - 10f, s.to, 1e-4f, "to under the rock's chipped corner (its top at 4)");
            Assert.Greater(ProceduralMeshes.SeamCover, ProceduralMeshes.SideRelief + 0.01f, "wider than a side wanders");
            Assert.Less(ProceduralMeshes.SeamProud, ProceduralMeshes.CopingProud - 0.01f - 0.0003f, "under the coping's chamfer (1 cm deep), the flattest there is");

            // of one make: the one on the left, whichever is asked first
            var left = Box(-10f, 0f, -6f, 2f, TerrainStyle.Rock, 5); var right = Box(0f, 9f, -9f, 0f, TerrainStyle.Rock, 6);
            var ofLeft = TerrainJoins.Of(left, new[] { left, right }, 0);
            Assert.AreEqual(1, ofLeft.seams.Count); Assert.IsNull(TerrainJoins.Of(right, new[] { left, right }, 1));
            Assert.AreEqual(5f, ofLeft.seams[0].edge, 1e-4f); Assert.AreEqual(+1, ofLeft.seams[0].side);
            Assert.AreEqual(-6f + ProceduralMeshes.SeamOverFoot - 2f, ofLeft.seams[0].from, 1e-4f, "the higher of the two feet");
            Assert.AreEqual(0f - ProceduralMeshes.SeamUnderTop - 2f, ofLeft.seams[0].to, 1e-4f, "the lower of the two tops");
            Assert.IsNull(TerrainJoins.Of(left, new[] { Box(0f, 9f, -9f, -5.4f, TerrainStyle.Rock, 6) }), "too short a seam: none");

            // the cover: a strip of the block's own face over the seam, under every stone
            foreach (var style in new[] { TerrainStyle.Rock, TerrainStyle.Ruin })
            {
                var joins = TerrainJoins.Of(Box(-10f, 0f, -6f, 2f, style, 5), new[] { Box(0f, 9f, -9f, 0f, style, 6) });
                var alone = Made(ProceduralMeshes.Terrain(10f, 8f, Depth, style, 0.7f, 5));
                var mesh = Made(ProceduralMeshes.Terrain(10f, 8f, Depth, style, 0.7f, 5, joins));
                string who = style.ToString();
                Assert.AreEqual(alone.vertexCount + 4, mesh.vertexCount, who + ": four corners more");
                Assert.AreEqual(alone.triangles.Length + 6, mesh.triangles.Length, who + ": two triangles");
                var v = mesh.vertices; var n = mesh.normals; var col = mesh.colors; var tris = mesh.triangles;
                var cover = new List<int>();
                for (int i = 0; i < v.Length; i++) if (Mathf.Abs(v[i].z - (-Hz - ProceduralMeshes.SeamProud)) < 1e-5f) cover.Add(i);
                Assert.AreEqual(4, cover.Count, who);
                Assert.AreEqual(5f - ProceduralMeshes.SeamCover, cover.Min(i => v[i].x), 1e-4f, who); Assert.AreEqual(5f + ProceduralMeshes.SeamCover, cover.Max(i => v[i].x), 1e-4f, who);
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
            }
        }

        /// <summary>The centres of the stones built as fans (an irregular stone: 8 to 10 corners round a middle); a
        /// brick's front is a plain quad.</summary>
        static List<Vector3> RoughStones(Mesh m)
        {
            var v = m.vertices; var n = m.normals; var tris = m.triangles;
            var uses = new int[v.Length];
            for (int i = 0; i < tris.Length; i += 3)
            {
                if (n[tris[i]].z > -0.99f || n[tris[i + 1]].z > -0.99f || n[tris[i + 2]].z > -0.99f) continue;
                uses[tris[i]]++; uses[tris[i + 1]]++; uses[tris[i + 2]]++;
            }
            var list = new List<Vector3>();
            for (int i = 0; i < v.Length; i++) if (uses[i] >= 8 && v[i].z < -Hz - 1e-3f) list.Add(v[i]);
            return list;
        }

        [Test]
        public void AWallOnRock_StandsOnAFoundationOfLargeRoughStones_SetALittleIntoTheRocksEdge()
        {
            const float width = 6f, height = 4f, hw = width * 0.5f;
            var rock = Box(0f, 16f, -8f, 0f, TerrainStyle.Rock, 3);
            // (the foot of the lowest course that clears the foundation: courses from 0.4 under the top, 0.48 apart)
            float bricksFrom = float.MinValue;
            for (float y = -ProceduralMeshes.MasonryFirstCourse; ; y -= ProceduralMeshes.MasonryCourse)
            {
                float foot = y - ProceduralMeshes.MasonryJoint * 0.5f - (ProceduralMeshes.MasonryCourse - ProceduralMeshes.MasonryJoint);
                if (foot < -height + ProceduralMeshes.FoundationLeast) break;
                bricksFrom = foot;
            }
            Assert.That(bricksFrom + height, Is.InRange(ProceduralMeshes.FoundationLeast, ProceduralMeshes.FoundationLeast + ProceduralMeshes.MasonryCourse));
            foreach (int seed in new[] { 1, 3, 8, 21 })
            {
                var wall = Box(4f, 10f, 0f, 4f, TerrainStyle.Ruin, seed);
                var joins = TerrainJoins.Of(wall, new[] { rock });
                string who = "seed " + seed;
                Assert.AreEqual(1, joins.footings.Count, who);
                Assert.AreEqual(-hw, joins.footings[0].from, 1e-4f, who + ": all of it stands on the rock"); Assert.AreEqual(hw, joins.footings[0].to, 1e-4f);
                Assert.AreEqual(0, joins.teeth.Count, who + ": it stands on the rock, not beside it");

                var aloneMesh = Made(ProceduralMeshes.Terrain(width, height, Depth, TerrainStyle.Ruin, 0.7f, seed));
                var joinedMesh = Made(ProceduralMeshes.Terrain(width, height, Depth, TerrainStyle.Ruin, 0.7f, seed, joins));
                var alone = Proud(aloneMesh); var joined = Proud(joinedMesh);
                Assert.AreEqual(0, RoughStones(aloneMesh).Count, who + ": alone, all its stones are bricks");
                Assert.GreaterOrEqual(alone.Min(v => v.y), -height + ProceduralMeshes.MasonryFootClear - 0.02f, who + ": alone, its bricks end over its foot");

                var rough = RoughStones(joinedMesh);
                Assert.That(rough.Count, Is.InRange(4, 8), who + ": a foundation of large stones (6 m: 0.8 to 1.5 m each)");
                foreach (var c in rough)
                    Assert.That(c.y, Is.InRange(-height - 0.05f, bricksFrom - 0.2f), who + ": they lie at the foot, under the bricks");
                float lowest = joined.Min(v => v.y);
                Assert.Less(lowest, -height - 0.01f, who + ": set into the rock's edge (the lip's straight line is broken)");
                Assert.GreaterOrEqual(lowest, -height - ProceduralMeshes.FoundationDip - 0.03f, who + ": a little");
                Assert.AreEqual(0, joined.Count(v => v.y > bricksFrom - ProceduralMeshes.MasonryJoint + 0.005f && v.y < bricksFrom - 0.015f),
                    who + ": a joint between the foundation and the first course of bricks");
                Assert.LessOrEqual(joined.Max(v => -Hz - v.z), ProceduralMeshes.ReliefProud(TerrainStyle.Ruin, 0.7f) + 1e-4f, who + ": no prouder than its bricks");
                // (the bricks over the foundation are as they were)
                Assert.AreEqual(alone.Count(v => v.y > bricksFrom + 0.05f), joined.Count(v => v.y > bricksFrom + 0.05f), who);

                var ofRock = TerrainJoins.Of(rock, new[] { wall });
                Assert.AreEqual(0, ofRock.footings.Count, who + ": the foundation is the wall's work");
                Assert.AreEqual(0, ofRock.clear.Count, who);
                Assert.AreEqual(2, ofRock.rubble.Count, who + ": bricks fell at both its ends");
            }
        }

        [Test]
        public void BricksThatFell_LieOnTheRocksTop_UnderTheWallsSide_AndNowhereAnotherBlockStands()
        {
            const float width = 12f, height = 16f;
            var ofRock = TerrainJoins.Of(Rock(), new[] { Wall() });
            Assert.AreEqual(1, ofRock.rubble.Count, "the wall's side rises from the rock's top");
            var heap = ofRock.rubble[0];
            Assert.AreEqual(-6f, heap.x, 1e-4f, "at the wall's end"); Assert.AreEqual(+1, heap.dir, "lying away from the wall");
            Assert.AreEqual(TerrainJoins.RubbleFurthest, heap.room, 1e-4f);
            Assert.AreEqual(0, TerrainJoins.Of(Wall(), new[] { Rock() }).rubble.Count, "it lies on the rock: the rock's work");

            // a wall no higher than the rock, a top that ends at once, a place taken by another block: none
            Assert.AreEqual(0, TerrainJoins.Of(Rock(), new[] { Box(0f, 2f, -20f, 4f, TerrainStyle.Ruin, 7) }).rubble.Count, "the wall's top level with the rock's");
            Assert.AreEqual(0, TerrainJoins.Of(Box(2f, 3.2f, -12f, 4f, TerrainStyle.Rock, 3), new[] { Wall() }).rubble.Count, "no room on the top");
            var taken = TerrainJoins.Of(Rock(), new[] { Wall(), Box(2f, 5f, 4f, 9f, TerrainStyle.Ruin, 11) });
            Assert.AreEqual(1, taken.rubble.Count, "masonry stands in the corner: nothing fell there - but at its own free end");
            Assert.AreEqual(5f - 8f, taken.rubble[0].x, 1e-4f);
            var takenByRock = TerrainJoins.Of(Rock(), new[] { Wall(), Box(2f, 5f, 4f, 9f, TerrainStyle.Rock, 11) });
            Assert.AreEqual(0, takenByRock.rubble.Count, "rock stands in the corner");

            foreach (int seed in new[] { 1, 3, 8 })
            {
                var joins = TerrainJoins.Of(Rock(seed), new[] { Wall(seed + 40) });
                var aloneMesh = Made(ProceduralMeshes.Terrain(width, height, Depth, TerrainStyle.Rock, 0.7f, seed));
                var mesh = Made(ProceduralMeshes.Terrain(width, height, Depth, TerrainStyle.Rock, 0.7f, seed, joins));
                string who = "seed " + seed;
                Assert.AreEqual(0, aloneMesh.vertices.Count(p => p.y > 0.05f), who + ": alone, nothing lies on its top");
                var v = mesh.vertices; var col = mesh.colors;
                int pieces = 0;
                for (int i = 0; i < v.Length; i++)
                {
                    if (v[i].y <= 0.05f) continue;
                    pieces++;
                    Assert.That(v[i].x, Is.InRange(heap.x, heap.x + heap.room + 0.15f), who + ": in the corner, within reach of the wall");
                    Assert.That(v[i].z, Is.InRange(-Hz, -Hz + ProceduralMeshes.RubbleDeepest + 0.45f), who + ": on the top, at its front (the hero walks behind it)");
                    Assert.LessOrEqual(v[i].y, 0.45f, who + ": low");
                    Assert.AreEqual(ProceduralMeshes.GroundPlainFlag, col[i].a, who + ": each piece is one stone");
                }
                // (a piece: 24 vertices; half of them or more over the top)
                Assert.That(pieces, Is.InRange(12, 7 * 24), who + ": four to seven pieces, each partly sunk");
            }
        }

        GameObject Block(Vector3 top, float width, float height, TerrainStyle style, int seed)
        {
            var go = LevelKitFactory.Terrain(top, width, height, style, seed);
            made.Add(go);
            return go;
        }

        static Bounds BodyBounds(GameObject block) => block.transform.Find("__Generated/Body").GetComponent<MeshFilter>().sharedMesh.bounds;

        [Test]
        public void Blocks_FindWhatTheyMeet_AndANeighbourBuiltBeforeIsBuiltAgain()
        {
            // far from anything a test or an open scene may hold
            var at = new Vector3(4000f, 300f, 0f);
            var rock = Block(at + new Vector3(8f, 4f, 0f), 12f, 16f, TerrainStyle.Rock, 3).GetComponent<TerrainBlock>();
            Assert.AreEqual(0, rock.JoinsBuilt, "alone: no joins");
            Assert.LessOrEqual(BodyBounds(rock.gameObject).max.y, 0.05f);

            var wall = Block(at + new Vector3(1f, 10f, 0f), 2f, 30f, TerrainStyle.Ruin, 7).GetComponent<TerrainBlock>();
            Assert.AreNotEqual(0, wall.JoinsBuilt, "the wall found the rock beside it");
            Assert.AreNotEqual(0, rock.JoinsBuilt, "and the rock, built before the wall stood there, was built again");
            Assert.AreEqual(rock.JoinsNow(), rock.JoinsBuilt); Assert.AreEqual(wall.JoinsNow(), wall.JoinsBuilt);
            Assert.Greater(BodyBounds(wall.gameObject).max.x, 1f + ProceduralMeshes.ToothLongLeast - 0.1f, "its teeth stand out past its end");
            Assert.Greater(BodyBounds(rock.gameObject).max.y, 0.05f, "bricks lie on the rock's top");
            var box = wall.GetComponent<BoxCollider>();
            Assert.AreEqual(new Vector3(2f, 30f, 4f), box.size, "what the hero touches is the block as it was");

            // moved away (the editor tells it): both are as if alone
            wall.transform.position += new Vector3(-40f, 0f, 0f);
            wall.Moved();
            Assert.AreEqual(0, wall.JoinsBuilt); Assert.AreEqual(0, rock.JoinsBuilt);
            Assert.LessOrEqual(BodyBounds(wall.gameObject).max.x, 1f + 1e-3f);
            Assert.LessOrEqual(BodyBounds(rock.gameObject).max.y, 0.05f);

            // back, but with its front in another plane, or turned: no join
            wall.transform.position += new Vector3(40f, 0f, 1f);
            wall.Moved();
            Assert.AreEqual(0, wall.JoinsBuilt, "its front lies a metre behind the rock's"); Assert.AreEqual(0, rock.JoinsBuilt);
            wall.transform.position += new Vector3(0f, 0f, -1f);
            wall.transform.rotation = Quaternion.Euler(0f, 0f, 3f);
            wall.Rebuild();
            Assert.AreEqual(0, wall.JoinsBuilt, "turned: it joins nothing"); Assert.AreEqual(0, rock.JoinsBuilt);
            wall.transform.rotation = Quaternion.identity;
            wall.Rebuild();
            Assert.AreNotEqual(0, wall.JoinsBuilt); Assert.AreNotEqual(0, rock.JoinsBuilt, "square again: joined again");
        }

        /// <summary>The level as saved: its blocks are built for one another when it opens, no tooth hangs in the air
        /// and no rubble lies in a wall.</summary>
        [Test]
        public void InTheRuins_AsSaved_TheJoinsAreBuilt_NoToothInTheAir_NoRubbleInAWall()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var blocks = new List<TerrainBlock>();
                foreach (var root in scene.GetRootGameObjects()) blocks.AddRange(root.GetComponentsInChildren<TerrainBlock>());
                var boxes = blocks.Select(b => b.Box().Value).ToList();
                int toothed = 0, founded = 0, heaps = 0, cleared = 0, covered = 0, sideBySide = 0;
                // every seam of two blocks side by side is covered by one of them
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
                    var joins = TerrainJoins.Of(boxes[i], boxes, i);
                    if (joins == null) { Assert.AreEqual(0, b.JoinsBuilt, who); continue; }
                    Assert.AreEqual(joins.Stamp(), b.JoinsBuilt, who);
                    covered += joins.seams.Count;
                    var p = b.transform.position;
                    var mesh = b.transform.Find("__Generated/Body").GetComponent<MeshFilter>().sharedMesh;
                    if (b.style == TerrainStyle.Ruin)
                    {
                        toothed += joins.teeth.Count; founded += joins.footings.Count;
                        Assert.AreEqual(0, joins.rubble.Count + joins.clear.Count, who + ": those are the rock's");
                        // a brick past its end has rock behind it
                        foreach (var v in mesh.vertices)
                        {
                            if (!IsStone(-b.depth * 0.5f - v.z) || Mathf.Abs(v.x) <= b.width * 0.5f + 5e-3f) continue;
                            float wx = p.x + v.x, wy = p.y + v.y;
                            bool held = false;
                            for (int k = 0; k < boxes.Count && !held; k++)
                                held = boxes[k].style == TerrainStyle.Rock && wx > boxes[k].left && wx < boxes[k].right && wy < boxes[k].top - 0.25f && wy > boxes[k].bottom + 0.45f;
                            Assert.IsTrue(held, who + ": a tooth at " + wx.ToString("F2") + ", " + wy.ToString("F2") + " lies on rock");
                        }
                    }
                    else
                    {
                        heaps += joins.rubble.Count; cleared += joins.clear.Count;
                        Assert.AreEqual(0, joins.footings.Count, who);
                        foreach (var v in mesh.vertices)
                        {
                            if (v.y <= 0.05f) continue;
                            float wx = p.x + v.x, wy = p.y + v.y;
                            Assert.That(wx, Is.InRange(boxes[i].left, boxes[i].right), who + ": rubble on its own top");
                            for (int k = 0; k < boxes.Count; k++)
                                Assert.IsFalse(k != i && boxes[k].Holds(wx, wy), who + ": rubble at " + wx.ToString("F2") + ", " + wy.ToString("F2") + " lies in " + blocks[k].name);
                        }
                    }
                }
                // (2026-12-13: 17 pairs of a rock block and a masonry one touch; 10 of them side by side)
                Assert.AreEqual(ExpectedTeeth, toothed, "walls with teeth into the rock beside them");
                Assert.AreEqual(3, founded, "walls standing on rock");
                Assert.AreEqual(ExpectedHeaps, heaps, "corners where bricks fell");
                Assert.Greater(cleared, toothed, "the rock keeps its stones off every join, and off the wall that stands in it");
                Assert.Greater(sideBySide, 20, "blocks side by side");
                Assert.AreEqual(sideBySide, covered, "each of their seams is covered once");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        const int ExpectedTeeth = 9, ExpectedHeaps = 8;
    }
}
