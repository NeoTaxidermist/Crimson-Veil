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

        /// <summary>A leaf's vertices carry <see cref="ProceduralMeshes.IvyLeafMark"/> in uv2.x (a stem's is 0).</summary>
        static bool IsLeaf(Vector2 uv2) => uv2.x > ProceduralMeshes.IvyLeafMark - 0.5f;

        const float SideLobe = ProceduralMeshes.IvyLeafSideLobe, FootLobe = ProceduralMeshes.IvyLeafFootLobe;
        static readonly float[] Lobes = { 0f, SideLobe, -SideLobe, FootLobe, -FootLobe };

        /// <summary>A leaf as it is laid (<see cref="ProceduralMeshes.IvyLeafVertices"/>): its stalk, then the two
        /// halves of its card, from whose corners any point of the leaf's shape can be found on the face.</summary>
        struct LeafOf
        {
            public Vector3 stem, stalkEnd, bottomL, bottomMid, topMid, topL, bottomR, topR;
            public float stalkTone, toneBottomL, toneBottomMidL, toneTopMidL, toneTopL, toneBottomMidR, toneBottomR, toneTopR, toneTopMidR;

            /// <summary>A point of the leaf's square (x across it, y to its tip, both -1..1) on the face.</summary>
            public Vector3 At(float x, float y)
            {
                float t = y * 0.5f + 0.5f;
                var mid = Vector3.LerpUnclamped(bottomMid, topMid, t);
                var outer = x < 0f ? Vector3.LerpUnclamped(bottomL, topL, t) : Vector3.LerpUnclamped(bottomR, topR, t);
                return Vector3.LerpUnclamped(mid, outer, Mathf.Abs(x));
            }
            public Vector3 Foot => At(0f, ProceduralMeshes.IvyLeafFootAt);
            public Vector3 Tip => At(0f, ProceduralMeshes.IvyLeafTipAt);
            /// <summary>Where the leaf's edge lies, so many degrees from its tip.</summary>
            public Vector3 Edge(float degrees) { var p = ProceduralMeshes.IvyLeafOutline(degrees); return At(p.x, p.y); }
            public Vector3[] Corners => new[] { bottomL, bottomMid, topMid, topL, bottomR, topR };
            public Vector2 Along => ((Vector2)(Tip - Foot)).normalized;
            public float Length => Vector2.Distance(Foot, Tip);
            /// <summary>The half that stands towards the moon (up and to +x), and the other one.</summary>
            public bool LeftToTheMoon => Vector2.Dot((Vector2)(topL - topR), new Vector2(0.55f, 0.835f)) > 0f;
            /// <summary>The tone of its edge to the moon and of its other edge, at its far end.</summary>
            public float Lit => LeftToTheMoon ? toneTopL : toneTopR;
            public float Shaded => LeftToTheMoon ? toneTopR : toneTopL;
        }

        static List<LeafOf> Leaves(Mesh m)
        {
            var v = m.vertices; var mark = m.uv2; var col = m.colors;
            var leaves = new List<LeafOf>();
            for (int i = 0; i < v.Length;)
            {
                if (!IsLeaf(mark[i])) { i++; continue; }
                Assert.LessOrEqual(i + ProceduralMeshes.IvyLeafVertices, v.Length, "a whole leaf");
                for (int k = 0; k < ProceduralMeshes.IvyLeafVertices; k++) Assert.IsTrue(IsLeaf(mark[i + k]), "a leaf's vertices lie together");
                Assert.That(Vector3.Distance(v[i + 4], v[i + 7]), Is.LessThan(1e-5f), "the two halves meet at the midrib");
                Assert.That(Vector3.Distance(v[i + 5], v[i + 10]), Is.LessThan(1e-5f));
                leaves.Add(new LeafOf
                {
                    stem = (v[i] + v[i + 1]) * 0.5f, stalkEnd = v[i + 2], stalkTone = col[i].r,
                    bottomL = v[i + 3], bottomMid = v[i + 4], topMid = v[i + 5], topL = v[i + 6], bottomR = v[i + 8], topR = v[i + 9],
                    toneBottomL = col[i + 3].r, toneBottomMidL = col[i + 4].r, toneTopMidL = col[i + 5].r, toneTopL = col[i + 6].r,
                    toneBottomMidR = col[i + 7].r, toneBottomR = col[i + 8].r, toneTopR = col[i + 9].r, toneTopMidR = col[i + 10].r,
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
                    var v = m.vertices; var mark = m.uv2;
                    for (int i = 0; i < v.Length; i++)
                    {
                        Assert.Less(v[i].y, -0.004f, who + ": nothing of it over the lip");
                        if (!IsLeaf(mark[i])) Assert.That(Mathf.Abs(v[i].x), Is.LessThan(Width * 0.5f + 0.05f), who + ": no stem past the block's ends");
                    }
                    // a leaf is a card with its shape cut out of it: the leaf itself - its tip, its lobes - keeps to
                    // the face (right under the lip its place is tried 5 cm under it: the top is uneven by 2 cm)
                    foreach (var l in Leaves(m))
                        foreach (float at in Lobes)
                        {
                            var e = l.Edge(at);
                            Assert.IsTrue(ProceduralMeshes.PointInPolygon(new Vector2(e.x, Mathf.Min(e.y, -0.05f)), outline), who + ": a leaf on the face, not in the air at " + e);
                        }
                    // a stem is laid as pairs of vertices (its two edges): the middle of every pair is on the face
                    int pairs = 0;
                    for (int i = 0; i + 1 < v.Length;)
                    {
                        if (IsLeaf(mark[i])) { i += ProceduralMeshes.IvyLeafVertices; continue; }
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
        /// or begins higher than <see cref="ProceduralMeshes.ReliefBelowTop"/> less a tilted slab's corner. (v0.258.0) But for
        /// masonry's coping under the lip, which is all but flush: the ivy at the lip lies before it.</summary>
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
                        int coping = 0;
                        foreach (var p in body.vertices)
                        {
                            float proud = -depth * 0.5f - p.z;
                            if (proud < 1e-3f) continue;
                            proudest = Mathf.Max(proudest, proud);
                            if (style == TerrainStyle.Ruin && p.y > -ProceduralMeshes.MasonryFirstCourse && proud <= ProceduralMeshes.CopingProud + 1e-4f)
                            {
                                coping++;
                                continue;
                            }
                            highest = Mathf.Max(highest, p.y);
                        }
                        Assert.Less(ProceduralMeshes.CopingProud, TerrainBlock.FaceProudAtLip, "the ivy at the lip lies before the coping");
                        if (style == TerrainStyle.Ruin) Assert.Greater(coping, 0, who + ": masonry has its coping");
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
                var v = m.vertices; var mark = m.uv2;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = v[i];
                    Assert.Less(p.z, -TerrainBlock.FaceProudAtLip + 1e-4f, style + ": never in the face");
                    if (p.y < -(ProceduralMeshes.ReliefBelowTop - 0.1f))
                    {
                        low++;
                        Assert.Less(p.z, -relief - 0.02f, style + ": over the proud stones at " + p);
                    }
                    // (a leaf's card is flat and hangs over the stones under it: the stems are what clings to the face)
                    else if (p.y > -0.1f && !IsLeaf(mark[i]))
                    {
                        high++;
                        Assert.Greater(p.z, -0.08f, style + ": close to the face where it comes over the lip, at " + p);
                    }
                    Assert.Greater(p.z, -relief - 0.1f, style + ": and nowhere far before it");
                }
                // a leaf that hangs down among the proud stones is before them, all of it: not through a stone's corner
                int hanging = 0;
                foreach (var l in Leaves(m))
                {
                    if (l.Corners.Min(c => c.y) >= -(ProceduralMeshes.ReliefBelowTop - 0.1f)) continue;
                    hanging++;
                    foreach (var c in l.Corners) Assert.Less(c.z, -relief - 0.02f, style + ": the whole leaf before the stones, at " + c);
                }
                Assert.Greater(hanging, 50, style.ToString());
                Assert.Greater(low, 100, style.ToString());
                Assert.Greater(high, 10, style.ToString());
            }
        }

        /// <summary>(v0.257.0, the user on the leaves of v0.256.0, ten triangles each: "Nechci aby byli hranate") The
        /// leaf's outline is a curve: five lobes, each a smooth swell, smooth bays between, a heart-shaped foot - and
        /// nowhere a corner. The polygon it replaces turned by 27 to 118 degrees at its ten corners.</summary>
        [Test]
        public void TheLeafsOutline_IsRound_FiveLobes_AHeartShapedFoot_AndNoCorner()
        {
            // its lobes and the bays between them
            var lobes = new List<float>(); var bays = new List<float>();
            for (int i = 0; i < 720; i++)
            {
                float a = i * 0.5f, here = ProceduralMeshes.IvyLeafEdge(a), before = ProceduralMeshes.IvyLeafEdge(a - 0.5f), after = ProceduralMeshes.IvyLeafEdge(a + 0.5f);
                if (here > before && here >= after) lobes.Add(a);
                if (here < before && here <= after) bays.Add(a);
            }
            CollectionAssert.AreEqual(new[] { 0f, SideLobe, FootLobe, 360f - FootLobe, 360f - SideLobe }, lobes, "five lobes");
            Assert.AreEqual(5, bays.Count, "and five bays between them");
            Assert.Contains(180f, bays, "one of them at its foot, between the lobes there: a heart-shaped foot");
            float tip = ProceduralMeshes.IvyLeafEdge(0f), side = ProceduralMeshes.IvyLeafEdge(SideLobe), foot = ProceduralMeshes.IvyLeafEdge(FootLobe);
            Assert.Greater(tip, side * 1.2f, "the lobe at its tip is the longest");
            Assert.Greater(side, foot, "those at its foot the smallest");
            foreach (float a in bays) Assert.That(ProceduralMeshes.IvyLeafEdge(a), Is.InRange(tip * 0.48f, tip * 0.72f), "its bays are shallow: lobes, not fingers");
            // a full leaf, not a star: it fills well over half of the box it stands in (the polygon of v0.256.0: half)
            float area = 0f, xMax = 0f, yMin = 0f, yMax = 0f;
            for (int i = 0; i < 720; i++)
            {
                float r = ProceduralMeshes.IvyLeafEdge(i * 0.5f);
                area += 0.5f * r * r * (0.5f * Mathf.Deg2Rad);
                var e = ProceduralMeshes.IvyLeafOutline(i * 0.5f);
                xMax = Mathf.Max(xMax, Mathf.Abs(e.x)); yMin = Mathf.Min(yMin, e.y); yMax = Mathf.Max(yMax, e.y);
            }
            Assert.Greater(area / (2f * xMax * (yMax - yMin)), 0.6f, "a full leaf");
            Assert.Less(xMax, 0.9f, "the leaf whole in its square"); Assert.Greater(yMin, -0.95f); Assert.Less(yMax, 0.95f);
            Assert.Less(ProceduralMeshes.IvyLeafOutline(FootLobe).y, ProceduralMeshes.IvyLeafFootAt - 0.05f, "the lobes at its foot reach back past where the stalk joins it");
            Assert.AreEqual(ProceduralMeshes.IvyLeafEdge(40f), ProceduralMeshes.IvyLeafEdge(-40f), 1e-6f, "the same to both sides");

            // no corner: going round its edge in steps of one degree, it never turns by more than 15 degrees
            float greatest = 0f;
            for (int i = 0; i < 360; i++)
            {
                Vector2 a = ProceduralMeshes.IvyLeafOutline(i - 1), b = ProceduralMeshes.IvyLeafOutline(i), c = ProceduralMeshes.IvyLeafOutline(i + 1);
                greatest = Mathf.Max(greatest, Vector2.Angle(b - a, c - b));
            }
            Assert.Less(greatest, 15f, "its edge is a curve");

            // its shape for the texture: the leaf whole in its square (a card shows all of it), a soft edge
            Assert.AreEqual(1f, ProceduralMeshes.IvyLeafAlpha(0f, ProceduralMeshes.IvyLeafMiddle), 1e-5f, "full in its middle");
            for (int i = 0; i <= 200; i++)
            {
                float t = i / 100f - 1f;
                foreach (var p in new[] { new Vector2(t, -1f), new Vector2(t, 1f), new Vector2(-1f, t), new Vector2(1f, t) })
                    Assert.AreEqual(0f, ProceduralMeshes.IvyLeafAlpha(p.x, p.y), 1e-5f, "nothing of the leaf at its square's border " + p);
            }
            for (int a = 0; a < 360; a += 5)
            {
                Vector2 on = ProceduralMeshes.IvyLeafOutline(a), mid = new Vector2(0f, ProceduralMeshes.IvyLeafMiddle);
                Assert.AreEqual(0.5f, ProceduralMeshes.IvyLeafAlpha(on.x, on.y), 0.01f, "the shader cuts at a half: on its edge");
                var inside = Vector2.Lerp(mid, on, 0.97f); var outside = Vector2.LerpUnclamped(mid, on, 1.03f);
                Assert.Greater(ProceduralMeshes.IvyLeafAlpha(inside.x, inside.y), 0.55f);
                Assert.Less(ProceduralMeshes.IvyLeafAlpha(outside.x, outside.y), 0.45f);
            }
            Assert.That(ProceduralMeshes.IvyLeafTipAt, Is.InRange(0.85f, 0.97f), "its tip near the top of its square, clear of the border");
        }

        /// <summary>The kit's material for the leaves: the grass's ink, tones from the mesh, swaying in its wind, with
        /// the leaf's shape cut out.</summary>
        [Test]
        public void TheLeavesMaterial_IsTheGrasssInk_WithTheLeafCutOut()
        {
            var kit = LevelKitMaterials.Get();
            Assert.IsNotNull(kit.ivyLeaf);
            Assert.AreSame(kit.grass.shader, kit.ivyLeaf.shader);
            Assert.AreEqual(kit.grass.GetColor("_BaseColor"), kit.ivyLeaf.GetColor("_BaseColor"), "the same ink: the tones are multiples of it");
            Assert.AreEqual(1f, kit.ivyLeaf.GetFloat("_VertexTint"), 1e-5f, "its tones come from the mesh");
            Assert.AreEqual(1f, kit.ivyLeaf.GetFloat("_Wind"), 1e-5f, "it flutters");
            Assert.AreEqual(kit.grass.GetFloat("_WindWeight"), kit.ivyLeaf.GetFloat("_WindWeight"), 1e-5f, "in the grass's wind");
            Assert.AreEqual(0f, kit.ivyLeaf.GetFloat("_Cull"), 1e-5f, "seen from both sides");
            Assert.IsTrue(kit.ivyLeaf.IsKeywordEnabled("_ALPHACLIP_ON"), "the shape is cut out");
            // its veins: the same texture's colours, laid on the ink as light and shade only
            Assert.IsTrue(kit.ivyLeaf.IsKeywordEnabled("_ALBEDO_ON"), "its veins are painted on");
            Assert.AreSame(kit.ivyLeaf.GetTexture("_MainTex"), kit.ivyLeaf.GetTexture("_AlbedoMap"));
            Assert.AreEqual(1f, kit.ivyLeaf.GetFloat("_AlbedoInk"), 1e-5f, "none of the texture's colour: the ink stays ink");
            Assert.AreEqual(1f, kit.ivyLeaf.GetFloat("_AlbedoMix"), 1e-5f);
            Assert.IsFalse(kit.grass.IsKeywordEnabled("_ALBEDO_ON"));
            // the grey written into the texture comes out of the shader as the multiple it was written for
            foreach (float multiple in new[] { 1f, ProceduralMeshes.IvyVeinTone, 0.7f })
            {
                float luminance = Mathf.GammaToLinearSpace(LevelKitMaterials.InkedGrey(multiple));
                float seen = Mathf.Lerp(LevelKitMaterials.InkedDark, LevelKitMaterials.InkedLight, Mathf.Clamp01(luminance * LevelKitMaterials.InkedGain));
                Assert.AreEqual(multiple, seen, 0.01f);
            }
            StringAssert.Contains("lerp(0.45, 1.8, saturate(lum * 1.6))", System.IO.File.ReadAllText("Assets/_CrimsonVeil/Shaders/Silhouette.shader"), "the shader's own numbers");
            Assert.IsFalse(kit.grass.IsKeywordEnabled("_ALPHACLIP_ON"), "the grass and the stems are not cut");
            var shape = kit.ivyLeaf.GetTexture("_MainTex") as Texture2D;
            Assert.IsNotNull(shape, "the leaf's shape");
            Assert.GreaterOrEqual(shape.width, 256, "fine enough to stay round when a leaf is seen large");
            Assert.AreEqual(TextureWrapMode.Clamp, shape.wrapMode);
        }

        [Test]
        public void ItsLeaves_AreRoundCardsOnAStalk_LargerNearTheLip_AndOnlyTheyFlutter()
        {
            var m = Grow(1f);
            var v = m.vertices; var uv = m.uv; var wind = m.uv2; var col = m.colors;
            var leaves = Leaves(m);
            Assert.Greater(leaves.Count, 8 * 30, "eight plants on 14 m, each with its leaves");
            Assert.AreEqual(2, m.subMeshCount, "its stems and stalks, and its leaves");
            Assert.AreEqual(leaves.Count * 4 * 3, m.GetTriangles(1).Length, "a leaf is four triangles: a card in two halves");

            var corners = new[] { new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f) };
            for (int i = 0; i < v.Length;)
            {
                Assert.AreEqual(1f, col[i].a, 1e-4f, "not flagged as ground");
                if (!IsLeaf(wind[i]))
                {
                    Assert.AreEqual(0f, wind[i].y, 1e-5f, "a stem clings to the stone: the wind does not move it");
                    i++;
                    continue;
                }
                for (int k = 0; k < 3; k++) Assert.AreEqual(0f, wind[i + k].y, 1e-5f, "a leaf's stalk holds to the stem");
                for (int k = 0; k < 8; k++)
                {
                    Assert.That(Vector2.Distance(corners[k], uv[i + 3 + k]), Is.LessThan(1e-5f), "each half of the card shows its half of the leaf");
                    Assert.AreEqual(corners[k].y > 0.5f ? ProceduralMeshes.IvyTipWind : 0f, wind[i + 3 + k].y, 1e-5f, "the leaf's far end flutters, its near end holds");
                }
                i += ProceduralMeshes.IvyLeafVertices;
            }
            foreach (int index in m.GetTriangles(0)) Assert.That(IsLeaf(wind[index]) ? uv[index] : Vector2.zero, Is.EqualTo(Vector2.zero), "stems and stalks are in the grass's ink: no card among them");

            int hanging = 0;
            foreach (var l in leaves)
            {
                Assert.That(l.Length, Is.InRange(TerrainBlock.IvyLeaf * 0.15f, TerrainBlock.IvyLeaf * 1.3f));
                Assert.That(Vector2.Distance(l.Edge(SideLobe), l.Edge(-SideLobe)) / l.Length, Is.InRange(0.7f, 1.25f), "about as broad as it is long");
                // on a stalk, off its stem; the stalk ends in the leaf, just past its foot
                Assert.That(Vector2.Distance(l.stem, l.Foot), Is.InRange(0.1f * l.Length, 1.3f * l.Length), "it stands off its stem on a stalk");
                Assert.That(Vector2.Distance(l.stalkEnd, l.Foot), Is.LessThan(0.12f * l.Length), "the stalk joins the leaf at its foot");
                if (l.Tip.y < l.Foot.y) hanging++;
            }
            Assert.Greater(hanging, leaves.Count * 0.85f, "the leaves hang with their tips to the ground");

            var near = leaves.Where(l => l.Foot.y > -0.5f).ToList();
            var far = leaves.Where(l => l.Foot.y < -0.9f).ToList();
            Assert.Greater(near.Count, 30); Assert.Greater(far.Count, 20);
            Assert.Greater(near.Average(l => l.Length), far.Average(l => l.Length) * 1.15f, "the old leaves near the lip are the large ones");
        }

        /// <summary>The leaf's veins, painted into its texture: pale, from its foot into each of its five lobes, thinning
        /// and fading towards their ends; the blade between them untouched.</summary>
        [Test]
        public void TheLeafsVeins_RunFromItsFootIntoEachLobe_PaleAndThinning()
        {
            var foot = new Vector2(0f, ProceduralMeshes.IvyLeafFootAt);
            foreach (float lobe in Lobes)
            {
                var tip = ProceduralMeshes.IvyLeafOutline(lobe);
                var near = Vector2.Lerp(foot, tip, 0.15f); var far = Vector2.Lerp(foot, tip, 0.7f); var end = Vector2.Lerp(foot, tip, 0.97f);
                float atRoot = ProceduralMeshes.IvyLeafVeins(near.x, near.y), along = ProceduralMeshes.IvyLeafVeins(far.x, far.y);
                Assert.Greater(atRoot, 1.25f, "a vein into the lobe at " + lobe);
                Assert.Greater(along, 1.05f, "it reaches well into the lobe at " + lobe);
                Assert.Less(along, atRoot, "and fades towards its end");
                Assert.AreEqual(1f, ProceduralMeshes.IvyLeafVeins(end.x, end.y), 1e-4f, "it stops short of the lobe's edge");
            }
            int blade = 0, veined = 0;
            for (int ix = 0; ix < 64; ix++)
                for (int iy = 0; iy < 64; iy++)
                {
                    float x = (ix + 0.5f) / 32f - 1f, y = (iy + 0.5f) / 32f - 1f;
                    float v = ProceduralMeshes.IvyLeafVeins(x, y);
                    Assert.That(v, Is.InRange(1f, ProceduralMeshes.IvyVeinTone), "pale, never darker than the blade");
                    Assert.AreEqual(v, ProceduralMeshes.IvyLeafVeins(-x, y), 1e-5f, "the same on both halves");
                    if (ProceduralMeshes.IvyLeafAlpha(x, y) < 0.99f) continue;
                    blade++;
                    if (v > 1.02f) veined++;
                }
            Assert.That(veined / (float)blade, Is.InRange(0.04f, 0.2f), "fine lines: most of the blade is its own tone");
            Assert.That(ProceduralMeshes.IvyVeinTone, Is.InRange(1.2f, 1.7f));
        }

        /// <summary>(v0.256.0, the user: "Brectan tmavsi a hezci.") The moon's light falls across a leaf: its edge
        /// turned from the moon is ink, darker than the stone of the face (0.5 to 1.2 of the material's colour); its
        /// edge turned to the moon is no paler than the darkest leaf of v0.255.0 was (2.2). (v0.257.0, "Nechci aby
        /// byli hranate") Between the two the tone falls smoothly: the two halves of the card meet in one tone at the
        /// midrib - no straight line down the leaf between a dark half and a light one.</summary>
        [Test]
        public void ItsLeaves_AreDark_TheLightFallsSmoothlyAcrossThem_FromTheMoonsSide()
        {
            var m = Grow(1f);
            var mark = m.uv2; var col = m.colors;
            var leaves = Leaves(m);

            float stemTone = 0f; int stems = 0;
            for (int i = 0; i < mark.Length; i++)
            {
                if (IsLeaf(mark[i])) Assert.Less(col[i].r, 2.2f, "no part of a leaf as pale as the leaves were");
                else { stemTone += col[i].r; stems++; }
            }
            Assert.Greater(stems, 500);

            foreach (var l in leaves)
            {
                Assert.Less(l.Shaded, 0.3f, "its edge turned from the moon is ink: darker than the stone");
                Assert.Greater(l.Lit, l.Shaded * 2f, "its edge turned to the moon is clearly the lighter");
                // no hard line down the leaf: the two halves have the same tone where they meet
                Assert.AreEqual(l.toneTopMidL, l.toneTopMidR, 1e-5f, "the halves meet in one tone at the midrib");
                Assert.AreEqual(l.toneBottomMidL, l.toneBottomMidR, 1e-5f);
                Assert.That(l.toneTopMidL, Is.InRange(l.Shaded, l.Lit), "the midrib's tone between its two edges'");
                Assert.Less(l.toneTopMidL, (l.Shaded + l.Lit) * 0.5f, "nearer the dark one: a soft valley along the midrib");
                // dark at its heart, where its veins meet
                Assert.Less(l.toneBottomMidL, l.toneTopMidL * 0.8f, "darker behind its foot than at its far end");
                Assert.Less(l.toneBottomL, l.toneTopL * 0.8f);
                Assert.Less(l.toneBottomR, l.toneTopR * 0.8f);
                Assert.Less(l.stalkTone, 0.2f, "its stalk is ink");
            }
            Assert.Greater(leaves.Max(l => l.Lit) - leaves.Min(l => l.Lit), 0.8f, "the leaves at the back are darker than those in front");
            Assert.Less(leaves.Min(l => l.Lit), 0.7f, "a leaf at the back is dark all over: a shape of ink on the stone");
            Assert.That(leaves.Average(l => l.Lit), Is.InRange(0.9f, 1.5f), "on the whole their lit edges are about the stone's lightest, no more");
            Assert.Less(stemTone / stems, leaves.Average(l => l.Shaded) * 0.75f, "the stems are the darkest of it");

            // the lit edge is the one that stands towards the moon: to +x on a leaf that hangs straight down
            int down = 0, rightLit = 0;
            foreach (var l in leaves)
            {
                if (Vector2.Angle(l.Along, Vector2.down) > 25f) continue;
                down++;
                if (l.toneTopR > l.toneTopL) rightLit++;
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
            Assert.AreEqual(2, r.sharedMaterials.Length);
            Assert.AreSame(grass.GetComponent<MeshRenderer>().sharedMaterial, r.sharedMaterials[0], "its stems in the grass's ink");
            Assert.IsNotNull(block.ivyLeafMaterial, "the kit gives a block its leaves' material");
            // (the same asset: the field and the renderer may hand out two wrappers of it)
            Assert.AreEqual(block.ivyLeafMaterial, r.sharedMaterials[1], "its leaves in their own: the leaf shape cut out");
            Assert.AreEqual("IvyLeafInk", block.ivyLeafMaterial.name);
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, r.shadowCastingMode);
            Assert.IsNull(ivy.GetComponent<Collider>(), "only drawn");
            float face = block.transform.position.z - block.depth * 0.5f;
            var ivyMesh = ivy.GetComponent<MeshFilter>().sharedMesh;
            var marks = ivyMesh.uv2; var points = ivyMesh.vertices;
            for (int i = 0; i < points.Length; i++)
            {
                var w = ivy.TransformPoint(points[i]);
                Assert.Less(w.z, face, "before the face");
                Assert.Less(w.y, block.TopY, "under the top: the grass is the top's");
                if (!IsLeaf(marks[i])) Assert.That(w.x, Is.InRange(block.LeftX, block.RightX));
            }
            foreach (var l in Leaves(ivyMesh))
                foreach (float at in Lobes) Assert.That(ivy.TransformPoint(l.Edge(at)).x, Is.InRange(block.LeftX, block.RightX), "a leaf between the block's ends");

            block.ivy = 0f;
            block.Rebuild();
            Assert.IsNull(block.transform.Find("__Generated/Ivy"), "told to carry none");

            // and none without the leaves' material: a card with nothing cut out of it would be a dark square
            block.ivy = 1f;
            var leafInk = block.ivyLeafMaterial;
            block.ivyLeafMaterial = null;
            block.Rebuild();
            Assert.IsNull(block.transform.Find("__Generated/Ivy"), "no leaves' material, no ivy");
            block.ivyLeafMaterial = leafInk;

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
                string text = System.IO.File.ReadAllText(path);
                StringAssert.Contains("ivy: ", text, name + ": written in the prefab itself");
                // (v0.257.0) and the leaves' material: without it a block grows no ivy
                Assert.IsNotNull(block.ivyLeafMaterial, name);
                Assert.AreEqual("IvyLeafInk", block.ivyLeafMaterial.name, name);
                StringAssert.Contains("ivyLeafMaterial: {fileID: 2100000, guid: ", text, name + ": written in the prefab itself");
            }
        }

        /// <summary>(v0.257.0) A block kept in a scene itself, not as an instance of the kit's prefabs, carries the
        /// leaves' material written down too: a field a scene does not have is empty when the scene is loaded, and a
        /// block without the leaves' material grows no ivy. The ruins keep one such block.</summary>
        [Test]
        public void BlocksKeptInAScene_CarryTheLeavesMaterialWrittenDown()
        {
            string script = UnityEditor.AssetDatabase.AssetPathToGUID("Assets/_CrimsonVeil/Scripts/Runtime/World/TerrainBlock.cs");
            Assert.IsNotEmpty(script);
            int blocks = 0;
            foreach (var path in System.IO.Directory.GetFiles("Assets/_CrimsonVeil/Scenes", "*.unity"))
            {
                var documents = System.IO.File.ReadAllText(path).Split(new[] { "\n--- " }, System.StringSplitOptions.None);
                foreach (var d in documents)
                {
                    if (!d.Contains("guid: " + script)) continue;
                    blocks++;
                    StringAssert.Contains("ivyLeafMaterial: {fileID: 2100000, guid: ", d, path + ": a block without its leaves' material");
                }
            }
            Assert.Greater(blocks, 0, "the ruins keep one");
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
