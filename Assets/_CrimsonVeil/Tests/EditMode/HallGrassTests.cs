using System.IO;
using System.Linq;
using CrimsonVeil.Core;
using CrimsonVeil.EditorTools;
using CrimsonVeil.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// (v0.250.0, the user: "dej mi volitelnou moznost zapnout travu v mistostech bosu") The grass of a boss's hall:
    /// off unless switched on, grown over the hall's floor as a level's ground grows it, gone again when switched off -
    /// and every boss's room has it, with the levels' grass material.
    /// </summary>
    [Category("World")]
    public class HallGrassTests
    {
        GameObject hall;

        [SetUp] public void SetUp() { GameSettings.BeginTests(); }

        [TearDown]
        public void TearDown()
        {
            if (hall != null) Object.DestroyImmediate(hall);
            GameSettings.EndTests();
        }

        HallGrass Hall(Vector3 floorAt, Vector3 floorSize)
        {
            hall = new GameObject("PlagueHall");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = HallGrass.FloorName;
            floor.transform.SetParent(hall.transform, false);
            floor.transform.position = floorAt;
            floor.transform.localScale = floorSize;
            var g = hall.AddComponent<HallGrass>();
            g.grassMaterial = AssetDatabase.LoadAssetAtPath<Material>(ChapterScenes.GrassMaterialPath);
            Assert.IsNotNull(g.grassMaterial, "the levels' grass material");
            return g;
        }

        [Test]
        public void TheHallsGrass_IsOffTillSwitchedOn_AndTheSwitchIsHeardAtOnce()
        {
            Assert.IsFalse(GameSettings.BossGrass, "off unless the player switches it on");
            int heard = 0;
            System.Action count = () => heard++;
            GameSettings.Changed += count;
            try
            {
                GameSettings.SetBossGrass(true);
                Assert.IsTrue(GameSettings.BossGrass);
                Assert.AreEqual(1, heard, "the halls hear of it at once");
                GameSettings.SetBossGrass(false);
                Assert.IsFalse(GameSettings.BossGrass);
                Assert.AreEqual(2, heard);
            }
            finally { GameSettings.Changed -= count; }
        }

        [Test]
        public void SwitchedOn_ItGrowsOverTheFloor_AsALevelsGroundGrowsIt_AndIsGoneWhenOff()
        {
            var g = Hall(new Vector3(0f, -3f, 0f), new Vector3(40f, 6f, 4f));
            g.Sync();
            Assert.IsFalse(g.Grown, "off: no grass");
            Assert.AreEqual(1, hall.transform.childCount, "nothing but the floor");

            GameSettings.SetBossGrass(true);
            g.Sync();
            Assert.IsTrue(g.Grown, "on: grown");
            var pieces = g.Pieces.GetComponentsInChildren<MeshRenderer>();
            CollectionAssert.AreEquivalent(new[] { "Grass0", "Grass1", "Grass2", "Grass3", "Grass4" }, pieces.Select(r => r.name).ToArray(), "the field of a level's ground: 40 m of it in five pieces");
            var meshes = pieces.Select(r => r.GetComponent<MeshFilter>().sharedMesh).ToArray();
            var all = new Bounds(pieces[0].bounds.center, Vector3.zero);
            foreach (var r in pieces)
            {
                Assert.AreSame(g.grassMaterial, r.sharedMaterial, r.name + ": the levels' grass");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, r.shadowCastingMode, r.name);
                var b = r.bounds;
                all.Encapsulate(b);
                Assert.That(b.min.y, Is.InRange(-0.05f, 0.001f), r.name + ": rooted in the floor's top");
                Assert.That(b.max.y, Is.InRange(0.3f, 0.6f * 1.4f + 0.01f), r.name + ": as tall as a level's grass");
                Assert.That(b.min.z, Is.InRange(-2f + TerrainBlock.GrassLipInset - 0.001f, -1.5f), r.name + ": from a step behind the floor's front lip (none over it)");
                Assert.That(b.max.z, Is.InRange(1.2f, 2f - TerrainBlock.GrassBackInset + 0.001f), r.name + ": to its back");
            }
            Assert.That(all.min.x, Is.GreaterThanOrEqualTo(-20f) & Is.LessThan(-19.5f), "from one wall");
            Assert.That(all.max.x, Is.LessThanOrEqualTo(20f) & Is.GreaterThan(19.5f), "to the other");
            Assert.IsNull(g.Pieces.GetComponentInChildren<Collider>(), "only drawn: nothing to stand on or to be struck");
            // no bare patch: each metre of the floor's length has its blades in the front half and in the back half
            // (a blade's root: the vertex with uv (0, 0))
            var perMetre = new int[40, 2];
            foreach (var r in pieces)
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var v = mesh.vertices;
                var uv = mesh.uv;
                for (int i = 0; i < v.Length; i++)
                    if (uv[i].y < 0.001f && uv[i].x < 0.5f) perMetre[Mathf.Clamp((int)(v[i].x + 20f), 0, 39), v[i].z < 0f ? 0 : 1]++;
            }
            int fewest = int.MaxValue;
            foreach (int n in perMetre) fewest = Mathf.Min(fewest, n);
            Assert.That(fewest, Is.GreaterThanOrEqualTo(12), "no metre of the floor bare, before the hero or behind him (the three rows: 5 blades a metre of a row)");

            // as a level's block of the same top grows it
            var block = new GameObject("block").AddComponent<TerrainBlock>();
            try
            {
                int n = 0;
                TerrainBlock.GrassOver(g.seed, 40f, 4f, block.grassDensity, block.grassHeight, 0f, (name, mesh, at) =>
                {
                    var mine = pieces.First(r => r.name == name);
                    Assert.AreEqual(mesh.vertexCount, mine.GetComponent<MeshFilter>().sharedMesh.vertexCount, name + ": the same blades");
                    Assert.That(Vector3.Distance(at, mine.transform.position), Is.LessThan(0.001f), name + ": in the same place over the top");
                    Object.DestroyImmediate(mesh);
                    n++;
                });
                Assert.AreEqual(5, n);
            }
            finally { Object.DestroyImmediate(block.gameObject); }

            g.Sync();
            Assert.AreEqual(5, g.Pieces.childCount, "asked again: not grown twice");

            GameSettings.SetBossGrass(false);
            g.Sync();
            Assert.IsFalse(g.Grown, "off again: gone");
            Assert.AreEqual(1, hall.transform.childCount, "nothing left but the floor");
            foreach (var m in meshes) Assert.IsTrue(m == null, "and its meshes with it");
        }

        [Test]
        public void ItGrowsOnTheFloorsTop_WhereverTheFloorIs()
        {
            var g = Hall(new Vector3(7f, 2f, 1f), new Vector3(12f, 2f, 3f));
            GameSettings.SetBossGrass(true);
            g.Sync();
            Assert.IsTrue(g.Grown);
            foreach (var r in g.Pieces.GetComponentsInChildren<MeshRenderer>())
            {
                var b = r.bounds;
                Assert.That(b.min.x, Is.GreaterThanOrEqualTo(1f), r.name);
                Assert.That(b.max.x, Is.LessThanOrEqualTo(13f), r.name);
                Assert.That(b.min.y, Is.InRange(3f - 0.05f, 3.001f), r.name + ": on the floor's top");
                Assert.That(b.min.z, Is.GreaterThanOrEqualTo(-0.5f + TerrainBlock.GrassLipInset - 0.001f), r.name + ": behind the floor's front lip");
                Assert.That(b.max.z, Is.LessThanOrEqualTo(2.5f), r.name + ": before its back");
            }
        }

        [Test]
        public void NoFloorOrNoMaterial_NothingGrows_AndNothingBreaks()
        {
            var g = Hall(new Vector3(0f, -3f, 0f), new Vector3(40f, 6f, 4f));
            g.grassMaterial = null;
            GameSettings.SetBossGrass(true);
            g.Sync();
            Assert.IsFalse(g.Grown);
        }

        /// <summary>Each boss's room, as saved: its hall has the grass's component with the levels' grass material.</summary>
        [Test]
        public void EveryBossRoom_HasItsHallsGrass_WithTheLevelsGrassMaterial()
        {
            string script = AssetDatabase.AssetPathToGUID("Assets/_CrimsonVeil/Scripts/Runtime/World/HallGrass.cs");
            string material = AssetDatabase.AssetPathToGUID(ChapterScenes.GrassMaterialPath);
            Assert.IsNotEmpty(script);
            Assert.IsNotEmpty(material);
            Assert.AreEqual(6, ChapterScenes.BossRoomPaths.Length, "the six bosses' rooms");
            foreach (var path in ChapterScenes.BossRoomPaths)
            {
                string text = File.ReadAllText(path);
                StringAssert.Contains("m_Script: {fileID: 11500000, guid: " + script + ", type: 3}", text, path + ": the hall's grass");
                StringAssert.Contains("grassMaterial: {fileID: 2100000, guid: " + material + ", type: 2}", text, path + ": with the levels' grass material");
            }
        }
    }
}
