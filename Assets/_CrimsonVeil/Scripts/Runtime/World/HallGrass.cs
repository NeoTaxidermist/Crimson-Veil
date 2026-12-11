using System.Collections.Generic;
using CrimsonVeil.Core;
using UnityEngine;

namespace CrimsonVeil.World
{
    /// <summary>
    /// (v0.250.0, the user: "dej mi volitelnou moznost zapnout travu v mistostech bosu ... zapnout a vypnout i na
    /// telefonu") Grass over the floor of a boss's hall, for trying the look: the rows a <see cref="TerrainBlock"/>
    /// grows on its top (<see cref="TerrainBlock.GrassRows"/>) in the levels' grass material, grown when
    /// <see cref="GameSettings.BossGrass"/> is on and taken away when it is off - at once, the game paused or not (the
    /// pause menu's switch). Only drawn: nothing collides with it, no hazard and no hero reads it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HallGrass : MonoBehaviour
    {
        /// <summary>The floor's block among the hall's children: the grass grows on its top, as broad and as deep as it.</summary>
        public const string FloorName = "hall floor";
        public const string GrownName = "HallGrass (grown)";

        public Material grassMaterial;
        [Range(0f, 30f)] public float density = 12f;
        [Range(0.1f, 2f)] public float height = 0.6f;
        /// <summary>53: of the first sixty seeds the one whose rows are the most even over a floor 40 m long - no metre of a
        /// row with fewer than five blades (7 left a metre nearly bare, in all three rows at the same place).</summary>
        public int seed = 53;

        Transform grown;
        readonly List<Mesh> made = new List<Mesh>();

        /// <summary>The grass is there now.</summary>
        public bool Grown => grown != null;
        /// <summary>Its rows' parent (null while it is off).</summary>
        public Transform Rows => grown;

        void OnEnable() { GameSettings.Changed += Sync; Sync(); }
        void OnDisable() { GameSettings.Changed -= Sync; Clear(); }

        /// <summary>Grown or taken away, as the setting says now.</summary>
        public void Sync()
        {
            if (GameSettings.BossGrass == Grown) return;
            if (GameSettings.BossGrass) Grow(); else Clear();
        }

        void Grow()
        {
            var floor = transform.Find(FloorName);
            if (floor == null || grassMaterial == null) return;
            var size = floor.lossyScale;
            grown = new GameObject(GrownName).transform;
            grown.SetParent(transform, false);
            grown.SetPositionAndRotation(floor.position + Vector3.up * (size.y * 0.5f), Quaternion.identity);
            TerrainBlock.GrassRows(seed, size.x, size.z, density, height, (name, mesh, at) =>
            {
                made.Add(mesh);
                var row = new GameObject(name);
                row.transform.SetParent(grown, false);
                row.transform.localPosition = at;
                row.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = row.AddComponent<MeshRenderer>();
                r.sharedMaterial = grassMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            });
        }

        void Clear()
        {
            if (grown != null)
            {
                if (Application.isPlaying) Destroy(grown.gameObject); else DestroyImmediate(grown.gameObject);
                grown = null;
            }
            // (its meshes with it: left behind they would stay in memory at every switch)
            foreach (var m in made)
            {
                if (m == null) continue;
                if (Application.isPlaying) Destroy(m); else DestroyImmediate(m);
            }
            made.Clear();
        }
    }
}
