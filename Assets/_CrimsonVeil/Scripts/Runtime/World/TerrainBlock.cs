using UnityEngine;

namespace CrimsonVeil.World
{
    /// <summary>
    /// The main level-building block: a platform, ledge, wall or cliff.
    /// The transform position is the <b>centre of the walkable top edge</b>; the block hangs down by
    /// <see cref="height"/>. Collision is an exact box (clean gameplay), while the visual silhouette,
    /// grass on top and hanging roots are generated and always stay inside the block's edges.
    /// Resize it with the scene-view handles; everything regenerates.
    /// </summary>
    [ExecuteAlways]
    [SelectionBase]
    [DisallowMultipleComponent]
    public sealed class TerrainBlock : MonoBehaviour
    {
        [Header("Shape")]
        [Min(0.5f)] public float width = 6f;
        [Min(0.5f)] public float height = 2f;
        [Min(0.5f)] public float depth = 4f;
        public TerrainStyle style = TerrainStyle.Rock;
        [Range(0f, 1f)] public float roughness = 0.7f;
        public int seed = 1;

        [Header("Dressing")]
        public bool grassOnTop = true;
        [Range(0f, 30f)] public float grassDensity = 12f;
        [Range(0.1f, 2f)] public float grassHeight = 0.6f;
        public bool hangingRoots = true;
        public bool solid = true;

        [Header("Materials")]
        public Material bodyMaterial;
        public Material grassMaterial;

        const string GeneratedName = "__Generated";

        /// <summary>(v0.247.0) The meshes it has made. They are kept from unloading (DontSave), so nothing frees them but
        /// the block itself: see <see cref="OnDestroy"/>.</summary>
        readonly System.Collections.Generic.List<Mesh> made = new System.Collections.Generic.List<Mesh>();

        public Bounds TopBounds => new Bounds(transform.position + Vector3.down * height * 0.5f, new Vector3(width, height, depth));
        public float TopY => transform.position.y;
        public float LeftX => transform.position.x - width * 0.5f;
        public float RightX => transform.position.x + width * 0.5f;

        void OnEnable() => Rebuild();

        void OnValidate()
        {
#if UNITY_EDITOR
            // Defer: creating objects inside OnValidate is not allowed.
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) Rebuild(); };
#endif
        }

        public void Rebuild()
        {
            if (this == null) return;
            // Prefab assets on disk are never dressed — only instances in a scene or the prefab stage.
            if (!gameObject.scene.IsValid()) return;
            var box = GetComponent<BoxCollider>();
            if (solid)
            {
                if (box == null) box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, -height * 0.5f, 0f);
                box.size = new Vector3(width, height, depth);
                box.isTrigger = false;
            }
            else if (box != null) box.enabled = false;

            var gen = transform.Find(GeneratedName);
            if (gen == null)
            {
                gen = new GameObject(GeneratedName).transform;
                gen.SetParent(transform, false);
            }
            gen.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            for (int i = gen.childCount - 1; i >= 0; i--) DestroySafe(gen.GetChild(i).gameObject);
            made.Clear();

            Part(gen, "Body", ProceduralMeshes.Terrain(width, height, depth, style, roughness, seed), bodyMaterial, Vector3.zero);

            if (grassOnTop && grassDensity > 0f && width > 0.8f)
                GrassOver(seed, width, depth, grassDensity, grassHeight, -transform.position.z, (name, mesh, at) => Part(gen, name, mesh, grassMaterial, at));

            if (hangingRoots && height > 0.6f)
            {
                int strands = Mathf.Max(3, Mathf.RoundToInt(width * 2.5f));
                Part(gen, "Roots", ProceduralMeshes.HangingRoots(seed * 17 + 3, strands, width * 0.9f, new Vector2(0.15f, Mathf.Min(1.2f, height * 0.5f))),
                    // (from the lip itself: begun 12 cm under it they started in the middle of the stone)
                    grassMaterial, new Vector3(0f, 0f, -depth * 0.5f - 0.01f));
            }
        }

        /// <summary>The tones of the grass at a top's front and at its back (see <see cref="ProceduralMeshes.GrassField"/>):
        /// the front darkest, the back lightest - the field parts in depth.</summary>
        public const float GrassFrontTone = 0.62f, GrassBackTone = 1f;
        /// <summary>How far behind the front lip the first roots stand, and how far before the back edge the last (m).
        /// The grass grows on the top: until v0.253.0 its front row stood on the lip itself with its roots sunk 12 cm,
        /// and a tenth of its blades grew out of the front face.</summary>
        public const float GrassLipInset = 0.15f, GrassBackInset = 0.2f;
        /// <summary>Tufts to a square metre for each unit of <see cref="grassDensity"/> (12: about 8 tufts, 24 blades,
        /// to a square metre; about 85 blades to a metre of a top 4 m deep - the three rows had 37).</summary>
        public const float GrassTuftsPerDensity = 0.68f;
        /// <summary>The grass at the back is this much taller than at the front.</summary>
        public const float GrassBackHeight = 1.4f;
        /// <summary>Where the hero walks the grass is this share of its height, to this far each side of him (m).</summary>
        public const float GrassPathHeight = 0.6f, GrassPathHalf = 0.7f;
        /// <summary>A long top's grass is grown in pieces no broader than this (m): each is drawn only when in view.</summary>
        public const float GrassPieceWidth = 8f;

        /// <summary>
        /// The grass over a top <paramref name="width"/> broad and <paramref name="depth"/> deep: one field of tufts
        /// over all of it (<see cref="ProceduralMeshes.GrassField"/>), in pieces along the top, each handed to
        /// <paramref name="piece"/> with its place from the top's middle. <paramref name="pathZ"/>: where the hero
        /// walks, from the top's middle. (Three rows until v0.253.0 - the user: "jen ve trech pruzich".
        /// A method of its own since v0.250.0: a boss's hall grows the same over its floor, <see cref="HallGrass"/>.)
        /// </summary>
        public static void GrassOver(int seed, float width, float depth, float density, float height, float pathZ, System.Action<string, Mesh, Vector3> piece)
        {
            float hw = (width - 0.2f) * 0.5f; // never overhang the ends
            var p = new ProceduralMeshes.GrassPatch
            {
                halfWidth = hw,
                frontZ = -depth * 0.5f + GrassLipInset,
                backZ = Mathf.Max(-depth * 0.5f + GrassLipInset + 0.05f, depth * 0.5f - GrassBackInset),
                tufts = density * GrassTuftsPerDensity,
                height = new Vector2(height * 0.3f, height),
                backHeight = GrassBackHeight,
                frontTone = GrassFrontTone, backTone = GrassBackTone,
                // it thins out towards the (chipped) corners instead of stopping short
                edgeTaper = Mathf.Min(0.9f, hw * 0.5f),
                pathZ = pathZ, pathHalf = GrassPathHalf, pathHeight = GrassPathHeight,
                bladeWidth = 0.05f,
            };
            int pieces = Mathf.Max(1, Mathf.CeilToInt(hw * 2f / GrassPieceWidth));
            for (int i = 0; i < pieces; i++)
            {
                p.fromX = Mathf.Lerp(-hw, hw, (float)i / pieces);
                p.toX = Mathf.Lerp(-hw, hw, (float)(i + 1) / pieces);
                piece("Grass" + i, ProceduralMeshes.GrassField(seed * 31 + 1 + i * 7, p), Vector3.zero);
            }
        }

        void Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            made.Add(mesh);
            var go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            mesh.hideFlags = HideFlags.DontSave;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void DestroySafe(GameObject go)
        {
            var mf = go.GetComponent<MeshFilter>();
            var mesh = mf != null ? mf.sharedMesh : null;
            if (Application.isPlaying) { Destroy(go); if (mesh != null) Destroy(mesh); }
            else { DestroyImmediate(go); if (mesh != null) DestroyImmediate(mesh); }
        }

        /// <summary>
        /// (v0.247.0) Its ground, grass and roots go with it. Left behind they stayed in memory for good - they are kept
        /// from unloading, and the scene takes only their objects with it: every level loaded, and every retry of one,
        /// added all its ground and grass again (4.6 GB of them after a long day in the editor, each reload of the
        /// scripts over four minutes; on a phone the game would run out of memory after enough retries).
        /// </summary>
        void OnDestroy()
        {
            foreach (var m in made)
                if (m != null) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
            made.Clear();
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
            Gizmos.DrawWireCube(TopBounds.center, TopBounds.size);
        }
    }
}
