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

        /// <summary>(v0.220.0) A biped boss on his own legs: the trunk, the head and both arms, but not the hips - the
        /// legs hang from them, and a clip's hips pitched for a bow (its knees bent under it) tipped him over whole,
        /// near flat. The trunk's lean is carried by the spine, turned in his own space.</summary>
        public static readonly Map[] Body = System.Array.FindAll(Upper, m => m.bone != "Hips");

        /// <summary>The Reaper's reap (Meshy text-to-motion task 01a247d9-0d47-7344-9329-50dd80ee6b4c, 10 credits).</summary>
        /// <remarks>(v0.222.0) Kept as baked (v0.217): rebaked since v0.220.0 its hips' yaw is taken off and the reap's hand
        /// leapt 0.32 m a frame - its own tests were tuned on the first bake.</remarks>
        public static BakedMotion ReaperReap() => AssetDatabase.LoadAssetAtPath<BakedMotion>(Folder + "ReaperReap.asset")
                                                  ?? Bake(Folder + "ReaperReapMotion.fbx", Folder + "ReaperReap.asset", Upper);

        public static BakedMotion Bake(string fbx, string asset, Map[] maps)
        {
            KeepGeneric(fbx);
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
                byName.TryGetValue("L_Hip", out var hipL); byName.TryGetValue("R_Hip", out var hipR);
                Vector3 across0 = Vector3.right;
                for (int f = 0; f < frames; f++)
                {
                    clip.SampleAnimation(go, Mathf.Min(f / fps, clip.length));
                    // (v0.220.0) about his own facing: the source turned whole (its hips round) - the Executioner's sweep
                    // turned him his back to the camera, the axe hidden - is taken off every bone; his trunk's turn
                    // against his hips stays
                    Quaternion unturn = Quaternion.identity;
                    if (hipL != null && hipR != null)
                    {
                        Vector3 across = toRoot * (hipL.position - hipR.position); across.y = 0f;
                        if (f == 0) across0 = across;
                        if (across.sqrMagnitude > 1e-6f && across0.sqrMagnitude > 1e-6f) unturn = Quaternion.FromToRotation(across, across0);
                    }
                    for (int b = 0; b < n; b++)
                    {
                        if (!byName.TryGetValue(maps[b].src, out var s)) { m.turn[f * n + b] = Quaternion.identity; continue; }
                        Quaternion w = unturn * toRoot * s.rotation;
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
                            m.dir[f * n + b] = (unturn * toRoot * (c.position - s.position)).normalized;
                    }
                }
                Beats(clip, go, byName, m);
                m.name = System.IO.Path.GetFileNameWithoutExtension(asset);   // (v0.220.0: the moves are found by it)
                var old = AssetDatabase.LoadAssetAtPath<BakedMotion>(asset);
                if (old != null) { EditorUtility.CopySerialized(m, old); EditorUtility.SetDirty(old); AssetDatabase.SaveAssets(); return old; }
                AssetDatabase.CreateAsset(m, asset);
                AssetDatabase.SaveAssets();
                return m;
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>(v0.220.0) How slow the hands go (m/s, four frames on end) for a clip's lead-in to be over.</summary>
        public const float LeadInStill = 1.2f;

        /// <summary>(v0.220.0) The move's beats from how fast the source's wrists travel (see <see cref="BakedMotion.strikeAt"/>).</summary>
        static void Beats(AnimationClip clip, GameObject go, Dictionary<string, Transform> byName, BakedMotion m)
        {
            byName.TryGetValue("L_Wrist", out var wl); byName.TryGetValue("R_Wrist", out var wr);
            int frames = m.frames;
            m.handSpeed = new float[frames];
            if (wl == null || wr == null || frames < 4) { m.moveFrom = m.strikeFrom = 0f; m.strikeAt = m.strikeTo = m.moveTo = m.Length; return; }
            Quaternion toRoot = Quaternion.Inverse(go.transform.rotation);
            var pl = new Vector3[frames]; var pr = new Vector3[frames];
            for (int f = 0; f < frames; f++)
            {
                clip.SampleAnimation(go, Mathf.Min(f / m.fps, clip.length));
                pl[f] = toRoot * (wl.position - go.transform.position); pr[f] = toRoot * (wr.position - go.transform.position);
            }
            var sl = new float[frames]; var sr = new float[frames];
            for (int f = 0; f < frames; f++)
            {
                int a = Mathf.Max(0, f - 1), b = Mathf.Min(frames - 1, f + 1);
                float span = (b - a) / m.fps;
                sl[f] = (pl[b] - pl[a]).magnitude / span; sr[f] = (pr[b] - pr[a]).magnitude / span;
                m.handSpeed[f] = Mathf.Max(sl[f], sr[f]);
            }
            // (v0.220.0) the lead-in: every Meshy clip starts from its rest with half a second of the figure snapping into
            // the move's first pose (the hands at 5-8 m/s) - faster than most blows; the move starts once it is still
            int lead = 0;
            for (int f = 0; f < frames / 3; f++)
            {
                bool still = true;
                for (int g = f; g < Mathf.Min(frames, f + 4); g++) if (m.handSpeed[g] > LeadInStill) still = false;
                if (still) { lead = f; break; }
            }
            m.leadIn = lead / m.fps;
            int peak = Mathf.Min(frames - 1, lead + 1);
            for (int f = peak; f < frames - 2; f++) if (m.handSpeed[f] > m.handSpeed[peak]) peak = f;
            float top = Mathf.Max(1e-4f, m.handSpeed[peak]);
            m.rightLeads = sr[peak] >= sl[peak];
            int from = peak, to = peak;
            while (from > 0 && m.handSpeed[from] >= top * 0.5f) from--;
            // (the blow's end: the hands slowed to a quarter - at half the Executioner's axe was still level, not yet down)
            while (to < frames - 1 && m.handSpeed[to] >= top * 0.25f) to++;
            int first = lead, last = frames - 1;
            from = Mathf.Max(from, lead);
            while (first < peak && m.handSpeed[first] < top * 0.15f) first++;
            while (last > peak && m.handSpeed[last] < top * 0.15f) last--;
            m.moveFrom = first / m.fps; m.strikeFrom = from / m.fps; m.strikeAt = peak / m.fps; m.strikeTo = to / m.fps; m.moveTo = last / m.fps;
        }

        /// <summary>(v0.220.0) Where a creature's raw moves are (Meshy downloads, kept out of git: 16 MB each with the
        /// figure) and where its baked moves go (in git).</summary>
        public const string RawFolder = "Assets/_CrimsonVeil/Art/Mocap/meshy/";

        /// <summary>(v0.244.1) Whether <paramref name="path"/> is a boss's raw move (RawFolder/&lt;creature&gt;/&lt;key&gt;/motion.fbx),
        /// not one of the hero's sources beside them (RawFolder/&lt;key&gt;/motion.fbx).</summary>
        public static bool IsBossRaw(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith(RawFolder)) return false;
            return path.Substring(RawFolder.Length).Split('/').Length == 3;
        }

        /// <summary>(v0.244.1) A boss's raw move is baked from its own generic import, as all the committed moves were
        /// (v0.220.0-v0.227). Since 2026-12-09 the hero's humanoid set-up (<see cref="HeroMocapBaker.ConfigureSources"/>,
        /// run by <see cref="BossMocapBaker.BakeButcher"/>) took them in too: sampled through a humanoid avatar each rebuilt
        /// prefab baked other turns and other beats (the Executioner's roar began 0.27 s in, not 0.8). The Butcher's
        /// chop, sweep and walk stay humanoid (<see cref="BossMocapBaker.IsSource"/>: his clips are retargeted from them,
        /// and so were their baked moves, which he does not play). Returns whether it had to be set back.</summary>
        public static bool KeepGeneric(string fbx)
        {
            if (!IsBossRaw(fbx) || BossMocapBaker.IsSource(fbx)) return false;
            var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (imp == null || imp.animationType == ModelImporterAnimationType.Generic) return false;
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.SaveAndReimport();
            return true;
        }

        /// <summary>(v0.220.0) Bakes every raw move of <paramref name="creature"/> (Art/Mocap/meshy/&lt;creature&gt;/&lt;key&gt;/motion.fbx)
        /// into Art/Enemy/Motion/&lt;Creature&gt;/&lt;key&gt;.asset; then returns all its baked moves (also on a computer
        /// without the raw ones).</summary>
        public static BakedMotion[] BakeCreature(string creature, Map[] maps = null)
        {
            string outDir = Folder + Cap(creature);
            if (!AssetDatabase.IsValidFolder(outDir)) AssetDatabase.CreateFolder(Folder.TrimEnd('/'), Cap(creature));
            string raw = RawFolder + creature.ToLowerInvariant();
            if (AssetDatabase.IsValidFolder(raw))
                foreach (var dir in AssetDatabase.GetSubFolders(raw))
                {
                    string key = dir.Substring(dir.LastIndexOf('/') + 1);
                    string fbx = dir + "/motion.fbx";
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null) continue;
                    Bake(fbx, outDir + "/" + key + ".asset", maps ?? Upper);
                }
            return Moves(creature);
        }

        /// <summary>(v0.220.0) The creature's baked moves, as they are.</summary>
        public static BakedMotion[] Moves(string creature)
        {
            string outDir = Folder + Cap(creature);
            var list = new List<BakedMotion>();
            if (AssetDatabase.IsValidFolder(outDir))
                foreach (var g in AssetDatabase.FindAssets("t:BakedMotion", new[] { outDir }))
                {
                    var m = AssetDatabase.LoadAssetAtPath<BakedMotion>(AssetDatabase.GUIDToAssetPath(g));
                    if (m != null) list.Add(m);
                }
            return list.ToArray();
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
