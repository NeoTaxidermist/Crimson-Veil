using System.Collections.Generic;
using CrimsonVeil.World;
using UnityEditor;
using UnityEngine;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// (v0.259.0) A terrain block moved in the editor (Scene view drag, Inspector, scripts) takes its joins along:
    /// where rock meets masonry the two blocks are built for each other (<see cref="TerrainJoins"/>), so a block
    /// that leaves or arrives has itself and its neighbours built again. Resizing already rebuilds the block; a
    /// move changes no field of it, and nothing would tell it. (As <see cref="GroundAnchorWatcher"/> does for the
    /// plants.)
    /// </summary>
    [InitializeOnLoad]
    static class TerrainJoinWatcher
    {
        static readonly List<TerrainBlock> blocks = new List<TerrainBlock>();
        static readonly Dictionary<TerrainBlock, Vector3> stood = new Dictionary<TerrainBlock, Vector3>();
        static bool dirty = true;

        static TerrainJoinWatcher()
        {
            EditorApplication.hierarchyChanged += () => dirty = true;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (dirty)
            {
                blocks.Clear();
                blocks.AddRange(Object.FindObjectsByType<TerrainBlock>(FindObjectsSortMode.None));
                // (a block seen for the first time has not moved)
                var gone = new List<TerrainBlock>();
                foreach (var known in stood.Keys) if (known == null) gone.Add(known);
                foreach (var g in gone) stood.Remove(g);
                dirty = false;
            }
            List<TerrainBlock> moved = null;
            foreach (var b in blocks)
            {
                if (b == null) { dirty = true; continue; }
                var p = b.transform.position;
                if (stood.TryGetValue(b, out var was) && (was - p).sqrMagnitude > 1e-8f) (moved ?? (moved = new List<TerrainBlock>())).Add(b);
                stood[b] = p;
            }
            if (moved == null) return;
            foreach (var b in moved) b.Moved();
        }
    }
}
