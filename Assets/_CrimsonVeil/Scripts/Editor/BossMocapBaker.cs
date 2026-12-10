using System.Collections.Generic;
using System.IO;
using CrimsonVeil.Player;
using UnityEditor;
using UnityEngine;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// (v0.216.0, the user: "vylepši pohyby bossů a nepřátel ... obecně ty zbraně v rukou jsou divné", the Butcher the
    /// pilot) Captured motion onto a boss: Meshy's motions from text (ArtSource/mocap/meshy/&lt;boss&gt;, copied to
    /// Art/Mocap/meshy/&lt;boss&gt; - outside git like every source) baked onto the boss's own bones the way the hero's
    /// are (<see cref="HeroMocapBaker"/>: the bosses' skeletons carry the hero's bone names). Each clip twice: as
    /// captured (the cleaver in the right hand) and mirrored (in the left: the Butcher holds it on the camera's side).
    /// </summary>
    public static class BossMocapBaker
    {
        public const string ButcherModel = "Assets/_CrimsonVeil/Art/Enemy/Butcher.fbx";
        public const string ButcherOut = "Assets/_CrimsonVeil/Animations/Butcher";
        public const string ButcherLibrary = ButcherOut + "/ButcherMocapLibrary.asset";
        /// <summary>The mirrored clip's key: the same key with this ending.</summary>
        public const string Mirrored = "_L";

        public struct Item
        {
            public string key, source;
            public bool loop, gait;
            public HeroMocapBaker.HipsMode hips;
            public float from, to;
        }

        static Item I(string key, string source, bool loop = false, HeroMocapBaker.HipsMode hips = HeroMocapBaker.HipsMode.Absolute,
                      float from = 0f, float to = 1f, bool gait = false)
            => new Item { key = key, source = source, loop = loop, hips = hips, from = from, to = to, gait = gait };

        /// <summary>The Butcher's clips (keys: see <see cref="CrimsonVeil.Combat.ButcherMoves"/>).</summary>
        public static readonly Item[] Butcher =
        {
            I(CrimsonVeil.Combat.ButcherMoves.Chop, "meshy/butcher/chop/motion.fbx", hips: HeroMocapBaker.HipsMode.Grounded),
            I(CrimsonVeil.Combat.ButcherMoves.Sweep, "meshy/butcher/sweep/motion.fbx", hips: HeroMocapBaker.HipsMode.Grounded),
            I(CrimsonVeil.Combat.ButcherMoves.Walk, "meshy/butcher/walk/motion.fbx", true, gait: true),
        };

        /// <summary>(v0.244.1) Whether a raw move is one of these recipes' sources: those are taken through a humanoid
        /// avatar (<see cref="HeroMocapBaker.Bake"/>) and so stay humanoid; every other boss's raw move stays generic
        /// (<see cref="MotionBaker.KeepGeneric"/>).</summary>
        public static bool IsSource(string path)
        {
            foreach (var r in Butcher) if (path == HeroMocapBaker.SourceDir + "/" + r.source) return true;
            return false;
        }

        [MenuItem("Crimson Veil/Mocap/Bake Butcher clips")]
        public static string BakeButcher() => Bake(Butcher, ButcherModel, ButcherOut, ButcherLibrary);

        public static string Bake(Item[] recipe, string modelPath, string outDir, string libraryPath)
        {
            HeroMocapBaker.ConfigureSources();
            Directory.CreateDirectory(outDir);
            AssetDatabase.Refresh();
            var lib = AssetDatabase.LoadAssetAtPath<HeroMocapLibrary>(libraryPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<HeroMocapLibrary>(); AssetDatabase.CreateAsset(lib, libraryPath); }
            var before = new Dictionary<string, HeroMocapLibrary.Entry>();
            if (lib.entries != null) foreach (var e in lib.entries) if (e.clip != null) before[e.key] = e;
            var entries = new List<HeroMocapLibrary.Entry>();
            var log = new System.Text.StringBuilder();
            foreach (var r in recipe)
            {
                string src = HeroMocapBaker.SourceDir + "/" + r.source;
                foreach (bool mirror in new[] { false, true })
                {
                    string key = r.key + (mirror ? Mirrored : "");
                    if (AssetDatabase.LoadMainAssetAtPath(src) == null)
                    {
                        if (before.TryGetValue(key, out var kept)) { entries.Add(kept); log.Append("kept " + key + " (no source here)\n"); }
                        else log.Append("missing " + r.source + "\n");
                        continue;
                    }
                    HeroMocapBaker.SetClip(src, mirror, r.hips != HeroMocapBaker.HipsMode.Relative);
                    var source = HeroMocapBaker.SourceClip(src);
                    if (source == null) { log.Append("no clip in " + r.source + "\n"); continue; }
                    var clip = HeroMocapBaker.Bake(source, key, r.loop, r.hips, r.from, r.to, out float impact, out var m, modelPath);
                    string outPath = outDir + "/" + key + ".anim";
                    var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
                    if (existing != null) { EditorUtility.CopySerialized(clip, existing); clip = existing; }
                    else AssetDatabase.CreateAsset(clip, outPath);
                    entries.Add(new HeroMocapLibrary.Entry
                    {
                        key = key, clip = clip, loop = r.loop, impact = 0f,
                        stride = r.gait ? m.stride : 0f, sync = r.gait ? m.sync : 0f,
                    });
                    log.Append(key + " " + clip.length.ToString("F2") + "s fastest right hand at " + impact.ToString("F2")
                               + (r.gait ? " stride " + m.stride.ToString("F2") + " sync " + m.sync.ToString("F2") : "") + "\n");
                }
                HeroMocapBaker.SetClip(src, false, r.hips != HeroMocapBaker.HipsMode.Relative);
            }
            lib.entries = entries.ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return log.ToString();
        }
    }
}
