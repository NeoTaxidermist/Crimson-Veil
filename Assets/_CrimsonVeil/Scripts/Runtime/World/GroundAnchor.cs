using UnityEngine;

namespace CrimsonVeil.World
{
    /// <summary>
    /// Keeps a ground plant (grass, fern, bramble, weeds, fallen leaves) rooted in the terrain under it while
    /// you edit the level. Whenever it is moved or changes layer it drops onto the topmost terrain block
    /// below and takes that block's depth:
    /// <list type="bullet">
    /// <item><b>Popředí</b>: on the block's top right behind its front lip - its whole foot behind the front
    /// face (<see cref="FootReach"/>) - so it moves with the rock in parallax instead of sliding along it or
    /// floating over a pit, and grows from the top, not out of the wall under it. (Until v0.253.0 it was rooted
    /// 10 cm behind the face whatever its foot's depth, its roots sunk 10-26 cm: with the stone lit under its top
    /// edge the grass and the ferns hung over the front face - the user: "Ta trava vyrusta divne z boku prostredi".)</item>
    /// <item><b>Hrací plocha</b>: stays on the block's top surface (depth clamped inside the block).</item>
    /// <item>Other layers have no terrain: left alone.</item>
    /// </list>
    /// Over a pit it is flagged (red in the Scene view, reported by the Level Editor's check).
    /// Edit-time only; at runtime it does nothing.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class GroundAnchor : MonoBehaviour
    {
        [Tooltip("Jak hluboko jsou kořeny zapuštěné pod horní plochu terénu (m).")]
        [Min(0f)] public float sink = RootSink;

        /// <summary>How deep a plant's roots sit under the top it stands on (m): in the stone, not on a line along it.</summary>
        public const float RootSink = 0.03f;
        /// <summary>How far behind the block's front face (and before its back) the nearest of a plant's foot stands (m).</summary>
        public const float LipMargin = 0.08f;
        /// <summary>A plant's foot: what of it lies lower than this above its roots (m).</summary>
        public const float FootHeight = 0.3f;

        /// <summary>False when the last snap found no terrain under the plant.</summary>
        public bool OnGround { get; private set; } = true;

        const float SearchAbove = 1.5f;

        void OnEnable()
        {
            if (!Application.isPlaying) transform.hasChanged = true;
        }

        void Update()
        {
            if (Application.isPlaying || !transform.hasChanged) return;
            if (!gameObject.scene.IsValid()) return; // prefab assets on disk are never snapped
            Snap();
            transform.hasChanged = false;
        }

        /// <summary>Drops the plant onto the terrain under it. Returns false over a pit.</summary>
        public bool Snap()
        {
            var tag = GetComponent<DepthLayer>();
            var layer = tag != null ? tag.layer : LevelLayer.Foreground;
            if (layer != LevelLayer.Foreground && layer != LevelLayer.Playfield) return OnGround = true;

            Physics.SyncTransforms();
            var p = transform.position;
            if (!FindGround(p.x, p.y + SearchAbove, out float top, out var block)) return OnGround = false;
            float front = LipZ(block) + FootReach();
            float z = layer == LevelLayer.Foreground ? front : Mathf.Clamp(p.z, front, Mathf.Max(front, BackZ(block)));
            transform.position = new Vector3(p.x, top - sink, z);
            return OnGround = true;
        }

        /// <summary>
        /// How far the plant's foot reaches towards the camera from its origin (m, never negative): the nearest of its
        /// meshes' vertices that lie lower than <see cref="FootHeight"/> above its roots. A clump of grass scatters
        /// its blades 15 cm each way in depth, a fern its fronds 20 cm: rooted by its origin alone a plant near the lip
        /// stood partly before the front face.
        /// </summary>
        public float FootReach()
        {
            float reach = 0f;
            var origin = transform.position;
            foreach (var mf in GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var m = mf.transform.localToWorldMatrix;
                foreach (var v in mesh.vertices)
                {
                    var w = m.MultiplyPoint3x4(v);
                    if (w.y - origin.y < FootHeight) reach = Mathf.Max(reach, origin.z - w.z);
                }
            }
            return reach;
        }

        /// <summary>Topmost terrain block surface at x that lies below <paramref name="fromY"/>.</summary>
        public static bool FindGround(float x, float fromY, out float top, out TerrainBlock block)
        {
            top = float.NegativeInfinity;
            block = null;
            foreach (var hit in Physics.RaycastAll(new Vector3(x, fromY, 0f), Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore))
            {
                var b = hit.collider.GetComponentInParent<TerrainBlock>();
                if (b == null || hit.point.y <= top) continue;
                top = hit.point.y;
                block = b;
            }
            return block != null;
        }

        /// <summary>Depth just behind the block's front face: the nearest a foreground plant's foot comes to it.</summary>
        public static float LipZ(TerrainBlock b) => b.transform.position.z - b.depth * 0.5f + LipMargin;

        static float BackZ(TerrainBlock b) => b.transform.position.z + b.depth * 0.5f - LipMargin;

        void OnDrawGizmos()
        {
            if (OnGround) return;
            Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.9f);
            var p = transform.position;
            Gizmos.DrawWireSphere(p, 0.4f);
            Gizmos.DrawLine(p, p + Vector3.down * 3f);
        }
    }
}
