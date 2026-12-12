using CrimsonVeil.EditorTools;
using CrimsonVeil.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>Foreground grass must grow on the ground, never hang in the air over a pit.</summary>
    [Category("World")]
    public class DecorationPlacementTests
    {
        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Floor from x -3 .. 3 with its top at y = 2; a pit everywhere else.
            LevelKitFactory.Terrain(new Vector3(0f, 2f, 0f), 6f, 2f);
            Physics.SyncTransforms();
        }

        [Test]
        public void Grass_SitsOnTheGround()
        {
            Assert.IsTrue(PrototypeSceneBuilder.GroundSpan(0f, 1.5f, out float y, out float w));
            Assert.AreEqual(2f, y, 0.15f, "foot on the floor top");
            Assert.Greater(w, 1f);
        }

        [Test]
        public void Grass_IsNotPlacedOverAPit()
        {
            Assert.IsFalse(PrototypeSceneBuilder.GroundSpan(10f, 1.5f, out _, out _));
        }

        [Test]
        public void Grass_ShrinksAtAnEdgeInsteadOfOverhangingIt()
        {
            if (PrototypeSceneBuilder.GroundSpan(2.4f, 1.5f, out _, out float w))
                Assert.LessOrEqual(2.4f + w * 0.5f, 3.2f, "clump stays on the block");
        }

        [Test]
        public void ForegroundPlants_AreRootedInTheGroundsFrontLip()
        {
            // Rooted at the rock's own depth they move with it in parallax instead of sliding or floating.
            float z = PrototypeSceneBuilder.LipZ(0f);
            Assert.That(z, Is.InRange(-2f, -1.8f), "just behind the 4 m deep block's front face");
        }

        [Test]
        public void EditorPlacedGrass_InTheForeground_StandsOnTheTopBehindTheLip()
        {
            var grass = LevelKitCatalog.Place(LevelKitCatalog.Find("Grass"), new Vector3(0.5f, 4f, 0f), LevelLayer.Foreground, null);
            var anchor = grass.GetComponent<GroundAnchor>();
            Assert.IsNotNull(anchor, "ground plants carry an anchor");
            Assert.IsTrue(anchor.OnGround);
            Assert.AreEqual(2f - anchor.sink, grass.transform.position.y, 0.02f, "dropped onto the floor top");
            // (behind the lip by its own foot's depth: its blades stand 15 cm each way - see GrassFieldTests)
            Assert.That(grass.transform.position.z, Is.InRange(-2f + GroundAnchor.LipMargin, -1.6f), "on the top behind the front lip, not at the foreground depth");
        }

        [Test]
        public void MovedOverAPit_TheAnchorReportsIt()
        {
            var weeds = LevelKitCatalog.Place(LevelKitCatalog.Find("Weeds"), new Vector3(0f, 3f, 0f), LevelLayer.Foreground, null);
            var anchor = weeds.GetComponent<GroundAnchor>();
            weeds.transform.position = new Vector3(12f, 3f, -1.9f);
            Assert.IsFalse(anchor.Snap(), "nothing to stand on");
            Assert.IsFalse(anchor.OnGround);
        }

        [Test]
        public void ChangingLayer_ReanchorsAndOtherLayersAreLeftAlone()
        {
            var fern = LevelKitCatalog.Place(LevelKitCatalog.Find("Fern"), new Vector3(-1f, 3f, 0f), LevelLayer.Playfield, null);
            fern.transform.position = new Vector3(-1f, 3f, 1.2f);
            var anchor = fern.GetComponent<GroundAnchor>();
            Assert.IsTrue(anchor.Snap());
            Assert.AreEqual(1.2f, fern.transform.position.z, 1e-3f, "behind the play plane it keeps its depth on the top");
            LevelKitFactory.ApplyLayer(fern, LevelLayer.Foreground);
            anchor.Snap();
            Assert.That(fern.transform.position.z, Is.InRange(-2f + GroundAnchor.LipMargin, -1.5f));
            LevelKitFactory.ApplyLayer(fern, LevelLayer.Mid);
            float midZ = fern.transform.position.z;
            anchor.Snap();
            Assert.AreEqual(midZ, fern.transform.position.z, 1e-4f, "no terrain in the mid layer: untouched");
        }

        [Test]
        public void Bramble_FitsOnlyWhereItsCanesStayOnTheBlock()
        {
            Assert.IsTrue(PrototypeSceneBuilder.Fits("Bramble", 0f, 1f, out float y), "centre of a 6 m floor");
            Assert.AreEqual(2f, y, 0.15f);
            Assert.IsFalse(PrototypeSceneBuilder.Fits("Bramble", 2.2f, 1f, out _), "would hang over the edge");
            Assert.IsTrue(PrototypeSceneBuilder.Fits("Weeds", 1.8f, 1f, out _), "narrower weeds still fit");
        }

        [Test]
        public void TerrainGrass_GrowsOnTheTop_BehindTheFrontLip_AndCoversIt()
        {
            var block = LevelKitFactory.Terrain(new Vector3(20f, 0f, 0f), 6f, 2f).GetComponent<TerrainBlock>();
            var gen = block.transform.Find("__Generated");
            Assert.IsNull(gen.Find("GrassFront"), "no row on the lip (until v0.253.0 a tenth of its blades grew out of the front face)");
            var grass = gen.Find("Grass0").GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.That(grass.min.z, Is.InRange(-block.depth * 0.5f + TerrainBlock.GrassLipInset - 1e-3f, -block.depth * 0.5f + 0.4f), "its first roots a step behind the lip");
            Assert.Greater(grass.max.z, block.depth * 0.5f - 0.5f, "and it fills the top to its back");
            Assert.That(grass.min.y, Is.InRange(-0.05f, -0.01f), "roots sink into the top, no seam");
        }
    }
}
