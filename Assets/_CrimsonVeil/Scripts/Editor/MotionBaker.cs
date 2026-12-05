using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CrimsonVeil.Combat;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// (v0.217.0) Bakes a captured move (a Meshy text-to-motion clip on its SMPL skeleton) into a <see cref="BakedMotion"/>
    /// for a boss's own bones: the clip's FBX stays in the project only to bake from.
    /// </summary>
    public static class MotionBaker
    {
        public const string Folder = "Assets/_CrimsonVeil/Art/Enemy/Motion/";

        /// <summary>One boss bone taken from one source bone: (boss bone, source bone, boss child, source child).</summary>
        public struct Map
        {
            public string bone, src, aim, srcAim;
            public Map(string bone, string src, string aim = "", string srcAim = "") { this.bone = bone; this.src = src; this.aim = aim; this.srcAim = srcAim; }
        }

        /// <summary>A biped boss without legs (the Reaper's robe): the trunk, the head and both arms.</summary>
        public static readonly Map[] Upper =
        {
            new Map("Hips", "Pelvis"),
            new Map("Spine", "Spine1"),
            new Map("Chest", "Spine3"),
            new Map("Neck", "Neck"),
            new Map("Head", "Head"),
            new Map("Shoulder.L", "L_Collar"),
            new Map("UpperArm.L", "L_Shoulder", "LowerArm.L", "L_Elbow"),
            new Map("LowerArm.L", "L_Elbow", "Hand.L", "L_Wrist"),
            new Map("Hand.L", "L_Wrist", "Finger.L.1.0", "L_Middle1"),
            new Map("Shoulder.R", "R_Collar"),
            new Map("UpperArm.R", "R_Shoulder", "LowerArm.R", "R_Elbow"),
            new Map("LowerArm.R", "R_Elbow", "Hand.R", "R_Wrist"),
            new Map("Hand.R", "R_Wrist", "Finger.R.1.0", "R_Middle1"),
        };

        /// <summary>The Reaper's reap (Meshy text-to-motion task 01a247d9-0d47-7344-9329-50dd80ee6b4c, 10 credits).</summary>
        public static BakedMotion ReaperReap() => Bake(Folder + "ReaperReapMotion.fbx", Folder + "ReaperReap.asset", Upper);

        public static BakedMotion Bake(string fbx, string asset, Map[] maps)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (src == null) return AssetDatabase.LoadAssetAtPath<BakedMotion>(asset);
            AnimationClip clip = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) clip = c;
            if (clip == null) return null;
            var go = Object.Instantiate(src);
            try
            {
                var byName = new Dictionary<string, Transform>();
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) byName[t.name] = t;
                int n = maps.Length;
                float fps = clip.frameRate > 0f ? clip.frameRate : 30f;
                int frames = Mathf.Max(1, Mathf.RoundToInt(clip.length * fps) + 1);
                var m = ScriptableObject.CreateInstance<BakedMotion>();
                m.fps = fps; m.frames = frames;
                m.bones = new string[n]; m.aimAt = new string[n];
                m.turn = new Quaternion[frames * n]; m.dir = new Vector3[frames * n];
                for (int b = 0; b < n; b++) { m.bones[b] = maps[b].bone; m.aimAt[b] = maps[b].aim; }
                var first = new Quaternion[n];
                Quaternion toRoot = Quaternion.Inverse(go.transform.rotation);
                for (int f = 0; f < frames; f++)
                {
                    clip.SampleAnimation(go, Mathf.Min(f / fps, clip.length));
                    for (int b = 0; b < n; b++)
                    {
                        if (!byName.TryGetValue(maps[b].src, out var s)) { m.turn[f * n + b] = Quaternion.identity; continue; }
                        Quaternion w = toRoot * s.rotation;
                        if (f == 0) first[b] = w;
                        Quaternion q = w * Quaternion.Inverse(first[b]);
                        // (v0.217.1) kept on one cover from frame to frame, so a share of the turn runs on unbroken past
                        // a half turn (else at 180 deg it flipped to the other way round)
                        if (f > 0)
                        {
                            Quaternion prev = m.turn[(f - 1) * n + b];
                            if (prev.x * q.x + prev.y * q.y + prev.z * q.z + prev.w * q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                        }
                        m.turn[f * n + b] = q;
                        if (!string.IsNullOrEmpty(maps[b].srcAim) && byName.TryGetValue(maps[b].srcAim, out var c))
                            m.dir[f * n + b] = (toRoot * (c.position - s.position)).normalized;
                    }
                }
                var old = AssetDatabase.LoadAssetAtPath<BakedMotion>(asset);
                if (old != null) { EditorUtility.CopySerialized(m, old); EditorUtility.SetDirty(old); AssetDatabase.SaveAssets(); return old; }
                AssetDatabase.CreateAsset(m, asset);
                AssetDatabase.SaveAssets();
                return m;
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
