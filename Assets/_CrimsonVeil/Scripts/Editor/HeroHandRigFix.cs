using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// Sets the hero's hands right as Hero.fbx is imported. In the model the hand's bones lie 5.5 cm beyond the hand's
    /// skin: the wrist bone in the middle of the palm, the fingers' first joints out at the fingertips - and the
    /// fingers' skin was bound to the hand bone alone (1351 of its points; 25 on a finger). So the fingers could never
    /// close (HeroHands curled bones with no skin on them) and every weapon, set at the hand bone, lay out at the
    /// fingertips of an open hand (the user: "the weapons don't sit in the hands - the bow above all").
    /// Here the hand's bones move back along the forearm onto the skin's wrist (their bind poses with them, so the
    /// body is unchanged at rest) and the skin of each finger and of the thumb is bound to its own bones.
    /// </summary>
    public class HeroHandRigFix : AssetPostprocessor
    {
        /// <summary>How far (m) the hand's bones move back along the forearm, onto the skin's wrist and knuckles
        /// (measured on the mesh: its fingers part at 0.905 m up, its fingertips at 0.845, its wrist at about 1.0; the
        /// bones had the wrist at 0.94, the knuckles at 0.85).</summary>
        public const float HandShift = 0.055f;

        public override uint GetVersion() => 1;

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.EndsWith("Art/Hero/Hero.fbx")) return;
            var smr = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null || smr.sharedMesh == null) return;
            var mesh = smr.sharedMesh;
            var bones = smr.bones;
            var bind = mesh.bindposes;
            var index = new Dictionary<Transform, int>();
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null) index[bones[i]] = i;
            Matrix4x4 meshToWorld = smr.transform.localToWorldMatrix;

            var weights = mesh.boneWeights;
            var verts = mesh.vertices;
            foreach (var side in new[] { "R", "L" })
            {
                var hand = Find(root.transform, "Hand." + side);
                var lower = Find(root.transform, "LowerArm." + side);
                if (hand == null || lower == null || !index.ContainsKey(hand)) continue;
                // the hand's bones back along the forearm onto the skin's wrist; their bind poses follow, so at rest
                // the skin stays where it is
                // (worked out in the mesh's own space - its metres - where the bind poses put the bones)
                if (!index.ContainsKey(lower)) continue;
                Vector3 handM = bind[index[hand]].inverse.MultiplyPoint3x4(Vector3.zero), lowerM = bind[index[lower]].inverse.MultiplyPoint3x4(Vector3.zero);
                // (the hierarchy must stand in its bind pose here, or the bind poses below would be off)
                Vector3 restM = meshToWorld.inverse.MultiplyPoint3x4(hand.position);
                if ((restM - handM).sqrMagnitude > 1e-6f) { Debug.LogWarning($"HeroHandRigFix: Hand.{side} is not in its bind pose ({restM} vs {handM}) - left as it is"); continue; }
                hand.position += meshToWorld.MultiplyVector((lowerM - handM).normalized * HandShift);
                foreach (var b in hand.GetComponentsInChildren<Transform>(true))
                    if (index.TryGetValue(b, out int bi)) bind[bi] = b.worldToLocalMatrix * meshToWorld;

                Rebind(side, root.transform, bones, index, bind, verts, weights);
            }
            mesh.bindposes = bind;
            mesh.boneWeights = weights;
        }

        /// <summary>Binds the skin of each finger and of the thumb to its own bones (it was all on the hand bone).</summary>
        static void Rebind(string side, Transform root, Transform[] bones, Dictionary<Transform, int> index, Matrix4x4[] bind,
            Vector3[] verts, BoneWeight[] weights)
        {
            Vector3 At(Transform t) => bind[index[t]].inverse.MultiplyPoint3x4(Vector3.zero);
            var hand = Find(root, "Hand." + side);
            int handI = index[hand];
            // the chains: four fingers and the thumb, each three bones and the tip beyond the last one
            var chains = new List<int[]>();
            var points = new List<Vector3[]>();
            for (int f = 0; f < 8; f++)
            {
                var j = new Transform[3];
                for (int k = 0; k < 3; k++) j[k] = Find(hand, $"Finger.{side}.{f}.{k}");
                if (j[0] == null || j[1] == null || j[2] == null) break;
                AddChain(j, index, At, chains, points);
            }
            var thumb = new[] { Find(hand, $"Thumb.{side}.0"), Find(hand, $"Thumb.{side}.1"), Find(hand, $"Thumb.{side}.2") };
            if (thumb[0] != null && thumb[1] != null && thumb[2] != null) AddChain(thumb, index, At, chains, points);
            int fingers = chains.Count - 1;
            if (fingers < 2) return;
            // the knuckle line: a finger's skin starts past it (towards its tip), the palm's skin stays on the hand
            Vector3 wrist = At(hand), knuckles = Vector3.zero;
            for (int c = 0; c < fingers; c++) knuckles += points[c][0];
            knuckles /= fingers;
            Vector3 along = (knuckles - wrist).normalized;
            float knuckleAt = Vector3.Dot(knuckles - wrist, along);

            var ownBones = new HashSet<int> { handI };
            foreach (var ch in chains) foreach (var b in ch) ownBones.Add(b);
            for (int v = 0; v < verts.Length; v++)
            {
                if (!ownBones.Contains(weights[v].boneIndex0)) continue;
                Vector3 p = verts[v];
                if ((p - wrist).sqrMagnitude > 0.05f) continue;   // (within 22 cm of the wrist)
                float best = float.MaxValue; int bc = -1, bs = 0; float bt = 0f;
                for (int c = 0; c < chains.Count; c++)
                    for (int s = 0; s < 3; s++)
                    {
                        float d = SegmentDistance(p, points[c][s], points[c][s + 1], out float t);
                        if (d < best) { best = d; bc = c; bs = s; bt = t; }
                    }
                float palm = SegmentDistance(p, wrist, knuckles, out _);
                bool isThumb = bc == fingers;
                // a finger's skin lies past the knuckle line; the thumb's wherever it is nearer the thumb than the palm
                bool onFinger = isThumb ? best < palm * 0.8f : Vector3.Dot(p - wrist, along) > knuckleAt - 0.006f && best < palm;
                if (!onFinger) continue;
                int bone = chains[bc][bs];
                // a soft joint: near the start of a bone it shares with the bone before (the hand for the first)
                int prev = bs > 0 ? chains[bc][bs - 1] : handI;
                float share = bs == 0 && !isThumb ? Mathf.SmoothStep(0.5f, 1f, bt / 0.35f) : Mathf.SmoothStep(0.5f, 1f, bt / 0.25f);
                weights[v] = new BoneWeight { boneIndex0 = bone, weight0 = share, boneIndex1 = prev, weight1 = 1f - share };
            }
        }

        static void AddChain(Transform[] j, Dictionary<Transform, int> index, System.Func<Transform, Vector3> at,
            List<int[]> chains, List<Vector3[]> points)
        {
            if (!index.ContainsKey(j[0]) || !index.ContainsKey(j[1]) || !index.ContainsKey(j[2])) return;
            Vector3 a = at(j[0]), b = at(j[1]), c = at(j[2]);
            chains.Add(new[] { index[j[0]], index[j[1]], index[j[2]] });
            points.Add(new[] { a, b, c, c + (c - b) * 1.2f });
        }

        static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b, out float t)
        {
            Vector3 ab = b - a;
            t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude));
            return Vector3.Distance(p, a + ab * t);
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
