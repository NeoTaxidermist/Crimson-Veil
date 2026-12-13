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
        /// <summary>(v0.255.0, the user: "Muzem udelat nejake popinave veci na bok tech kamenych bloku? Neco jako
        /// brectan?") Ivy on its front face: the chance that a stretch of its lip carries a plant (0: none).
        /// The kit's prefabs carry it written down (<see cref="DefaultIvy"/>): a field a prefab leaves out is filled
        /// in when the prefab is imported, from what the script says that day, and stays so in the Library.</summary>
        [Range(0f, 1f)] public float ivy = DefaultIvy;
        public const float DefaultIvy = 0.4f;
        public bool solid = true;

        [Header("Materials")]
        public Material bodyMaterial;
        public Material grassMaterial;
        /// <summary>(v0.257.0) The ivy's leaves: the grass's ink with a leaf's round shape cut out of each card
        /// (<see cref="ProceduralMeshes.IvyLeafEdge"/>). A block without it grows no ivy. Like <see cref="ivy"/>, the
        /// kit's prefabs carry it written down.</summary>
        public Material ivyLeafMaterial;

        const string GeneratedName = "__Generated";

        /// <summary>(v0.247.0) The meshes it has made. They are kept from unloading (DontSave), so nothing frees them but
        /// the block itself: see <see cref="OnDestroy"/>.</summary>
        readonly System.Collections.Generic.List<Mesh> made = new System.Collections.Generic.List<Mesh>();

        /// <summary>(v0.259.0) Whether it has been built, and with which joins (<see cref="TerrainJoins.Stamp"/>; 0: none).</summary>
        bool built;
        int builtStamp;
        /// <summary>A block building its neighbours again does not have them build theirs.</summary>
        static bool refreshing;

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

            // (v0.259.0) what its front face meets: the blocks beside it and in it (TerrainJoins)
            var plane = InItsPlane();
            var boxes = BoxesOf(plane);
            var joins = plane.Count > 1 ? TerrainJoins.Of(Box().Value, boxes, plane.IndexOf(this)) : null;
            built = true;
            builtStamp = joins != null ? joins.Stamp() : 0;

            Part(gen, "Body", ProceduralMeshes.Terrain(width, height, depth, style, roughness, seed, joins), bodyMaterial, Vector3.zero);

            if (grassOnTop && grassDensity > 0f && width > 0.8f)
                GrassOver(seed, width, depth, grassDensity, grassHeight, -transform.position.z, (name, mesh, at) => Part(gen, name, mesh, grassMaterial, at));

            if (hangingRoots && height > 0.6f)
            {
                int strands = Mathf.Max(3, Mathf.RoundToInt(width * 2.5f));
                Part(gen, "Roots", ProceduralMeshes.HangingRoots(seed * 17 + 3, strands, width * 0.9f, new Vector2(0.15f, Mathf.Min(1.2f, height * 0.5f)),
                        IvyLookOf(style, roughness, height, 0f)),
                    // (from the lip itself: begun 12 cm under it they started in the middle of the stone)
                    grassMaterial, new Vector3(0f, 0f, -depth * 0.5f));
            }

            if (ivy > 0f && ivyLeafMaterial != null && height > IvyLowest && width > IvyNarrowest)
            {
                var face = ProceduralMeshes.TerrainOutline(width, height, style, roughness, seed);
                var mesh = ProceduralMeshes.Ivy(seed * 29 + 11, face, width, height, IvyLookOf(style, roughness, height, ivy));
                // (its stems in the grass's ink, its leaves in their own)
                if (mesh.vertexCount > 0) Part(gen, "Ivy", mesh, grassMaterial, new Vector3(0f, 0f, -depth * 0.5f), ivyLeafMaterial);
                else if (Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
            }

            RefreshNeighbours(plane, boxes);
        }

        /// <summary>(v0.259.0) Its box in the level, as its neighbours see it. Null when it does not stand square
        /// (turned or scaled): such a block joins nothing.</summary>
        public TerrainBox? Box()
        {
            var t = transform;
            if (Quaternion.Angle(t.rotation, Quaternion.identity) > 0.5f) return null;
            var s = t.lossyScale;
            if (Mathf.Abs(s.x - 1f) > 0.01f || Mathf.Abs(s.y - 1f) > 0.01f || Mathf.Abs(s.z - 1f) > 0.01f) return null;
            var p = t.position;
            return new TerrainBox { left = p.x - width * 0.5f, right = p.x + width * 0.5f, top = p.y, bottom = p.y - height, style = style };
        }

        float FrontZ => transform.position.z - depth * 0.5f;

        /// <summary>The blocks of its scene that stand square with their fronts in one plane with its own - itself
        /// among them; none if it does not stand square. (Asked of the scene, not of a list the blocks keep: when a
        /// level loads, the first block is built before the others have woken, and it has to know them already.)</summary>
        System.Collections.Generic.List<TerrainBlock> InItsPlane()
        {
            var list = new System.Collections.Generic.List<TerrainBlock>();
            if (Box() == null) return list;
            float front = FrontZ;
            foreach (var o in AllBlocks())
            {
                if (o == null || !o.enabled || !o.gameObject.activeInHierarchy || o.gameObject.scene != gameObject.scene) continue;
                if (Mathf.Abs(o.FrontZ - front) > 0.02f || o.Box() == null) continue;
                list.Add(o);
            }
            return list;
        }

        static TerrainBlock[] found;
        static int foundFrame = -1;

        /// <summary>
        /// Every terrain block there is. When a level loads, each of its blocks asks in the same frame, and the
        /// first answer already holds them all (also those that have not woken yet): in the game it is kept for
        /// the frame (66 searches of the ruins took 12 ms in the editor). A block made later in the frame is not
        /// in it and asks again. Only who there is is kept - where each stands is read every time.
        /// </summary>
        TerrainBlock[] AllBlocks()
        {
            if (Application.isPlaying && found != null && foundFrame == Time.frameCount && System.Array.IndexOf(found, this) >= 0) return found;
            found = FindObjectsByType<TerrainBlock>(FindObjectsSortMode.None);
            foundFrame = Time.frameCount;
            return found;
        }

        static System.Collections.Generic.List<TerrainBox> BoxesOf(System.Collections.Generic.List<TerrainBlock> blocks)
        {
            var boxes = new System.Collections.Generic.List<TerrainBox>(blocks.Count);
            foreach (var o in blocks) boxes.Add(o.Box().Value);
            return boxes;
        }

        /// <summary>The joins it would be built with now (<see cref="TerrainJoins.Stamp"/>; 0: none).</summary>
        public int JoinsNow()
        {
            var plane = InItsPlane();
            if (plane.Count < 2) return 0;
            var joins = TerrainJoins.Of(Box().Value, BoxesOf(plane), plane.IndexOf(this));
            return joins != null ? joins.Stamp() : 0;
        }

        /// <summary>The joins it was built with (0: none, or not built yet).</summary>
        public int JoinsBuilt => built ? builtStamp : 0;

        /// <summary>
        /// The blocks near it that were built before it stood here as it does now are built again: a seam is
        /// closed by both its blocks. (When a level loads this finds nothing to do: every block is built knowing all
        /// the others, and one that has not been built yet builds itself.)
        /// </summary>
        void RefreshNeighbours(System.Collections.Generic.List<TerrainBlock> plane, System.Collections.Generic.List<TerrainBox> boxes)
        {
            if (refreshing || plane.Count < 2) return;
            int me = plane.IndexOf(this);
            if (me < 0) return;
            refreshing = true;
            try
            {
                var own = boxes[me];
                for (int i = 0; i < plane.Count; i++)
                {
                    var o = plane[i];
                    if (i == me || !o.built) continue;
                    var b = boxes[i];
                    // (only one near enough to meet it - or one that has joins, which may have been with it)
                    const float reach = 1f;
                    bool far = b.left > own.right + reach || b.right < own.left - reach || b.bottom > own.top + reach || b.top < own.bottom - reach;
                    if (far && o.builtStamp == 0) continue;
                    var theirs = TerrainJoins.Of(b, boxes, i);
                    if ((theirs != null ? theirs.Stamp() : 0) != o.builtStamp) o.Rebuild();
                }
            }
            finally { refreshing = false; }
        }

        /// <summary>(v0.259.0) It was moved (the editor tells it): if its joins are others now it is built again, and
        /// so are the neighbours whose joins changed.</summary>
        public void Moved()
        {
            if (!built || !gameObject.scene.IsValid()) return;
            if (JoinsNow() != builtStamp) { Rebuild(); return; }
            var plane = InItsPlane();
            RefreshNeighbours(plane, BoxesOf(plane));
        }

        /// <summary>The ivy of a front face (v0.255.0): how far down its leaders creep on a block and on a wall (m),
        /// its largest leaves (m), and the lowest and the narrowest block that carries any (m).</summary>
        public const float IvyReach = 1.9f, IvyWallReach = 2.8f, IvyLeaf = 0.18f, IvyLowest = 0.8f, IvyNarrowest = 1.2f;
        /// <summary>A block at least this high is a wall: its ivy creeps further down (m).</summary>
        public const float IvyWallFrom = 6f;
        /// <summary>How far before the face the ivy and the roots lie at the lip (m), and how much clear of the
        /// face's proud stones lower down.</summary>
        public const float FaceProudAtLip = 0.02f, FaceProudClear = 0.03f;

        /// <summary>How ivy (and the hanging roots) lie on the front face of a block of this make: close to it at the
        /// lip, over its proud stones lower down.</summary>
        public static ProceduralMeshes.IvyLook IvyLookOf(TerrainStyle style, float roughness, float height, float cover)
        {
            return new ProceduralMeshes.IvyLook
            {
                cover = cover,
                reach = height >= IvyWallFrom ? IvyWallReach : IvyReach,
                leaf = IvyLeaf,
                proudAtLip = FaceProudAtLip,
                proudOverRelief = ProceduralMeshes.ReliefProud(style, roughness) + FaceProudClear,
                // (a tilted slab's corner stands up to 9 cm over where its band begins)
                reliefFrom = ProceduralMeshes.ReliefBelowTop - 0.26f,
                reliefBy = ProceduralMeshes.ReliefBelowTop - 0.1f,
            };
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

        void Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Material second = null)
        {
            made.Add(mesh);
            var go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            mesh.hideFlags = HideFlags.DontSave;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            if (second != null) r.sharedMaterials = new[] { mat, second };
            else r.sharedMaterial = mat;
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
