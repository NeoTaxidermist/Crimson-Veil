using System;
using System.Collections.Generic;
using System.IO;
using CrimsonVeil.Combat;
using CrimsonVeil.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CrimsonVeil.World
{
    /// <summary>What a saved game holds (JSON in <see cref="SaveGame.FilePath"/>).</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = SaveGame.Version;
        public string savedAt;
        /// <summary>The chapter's scene and the checkpoint he rested at last.</summary>
        public string scene;
        public float spawnX, spawnY;
        public int crimson, shards;
        public float mend;
        public int[] levels = new int[3];
        /// <summary>The weapons learnt from relics (bits by VeilForm; v0.215: before it a save kept none of them).</summary>
        public int weapons;
        public int startWeapons;
        /// <summary>As he came into the chapter (for "Začít kapitolu znovu").</summary>
        public bool hasStart;
        public string startScene;
        public int startCrimson, startShards;
        public float startMend;
        public int[] startLevels = new int[3];
        /// <summary>Foes slain and shards taken, for good ("scene/name@x,y").</summary>
        public List<string> gone = new List<string>();
        /// <summary>The crimson he left where he died, if it still lies there.</summary>
        public bool hasCache;
        public float cacheX, cacheY;
        public int cacheWorth;
    }

    /// <summary>
    /// The saved game (v0.114.13, the user: "3", saving - before it the game kept nothing past quitting). It saves
    /// itself where the hero rests: each time he comes to a checkpoint, and after he buys at its altar (the HUD says
    /// "uloženo"). Kept: the chapter and that checkpoint, his crimson, shards, knot and upgrades, how he came into the
    /// chapter (so restarting it still takes back what was gathered in it), every foe slain and shard taken there
    /// (slain foes stay slain - else saving and loading would breed crimson, the grinding the chapters were made to
    /// stop) and the crimson he left where he died. What happened after the last checkpoint is not kept - as in the
    /// games of its kind. The title screen's Pokračovat loads it; a new game deletes it. Not in the test room (no
    /// chapter). The editor keeps its own file, so playing in it never touches the built game's save.
    /// </summary>
    public static class SaveGame
    {
        public const int Version = 1;

        static string overridePath;
        /// <summary>Where the save lives (tests point it elsewhere).</summary>
        public static string FilePath
        {
            get => overridePath ?? (!CrimsonVeil.Core.GameSettings.Persist
                ? System.IO.Path.Combine(Application.temporaryCachePath, "save_tests.json")   // (tests never touch a real save)
                : System.IO.Path.Combine(Application.persistentDataPath, Application.isEditor ? "save_editor.json" : "save.json"));
            set => overridePath = value;
        }

        /// <summary>A save there is, and it can be read.</summary>
        public static bool Exists => Read() != null;

        /// <summary>When it last saved (unscaled time; the HUD's "uloženo"); -1 never this run.</summary>
        public static float LastSaved { get; private set; } = -1f;

        // foes and shards of the loaded scenes, by their key; what is gone for good
        static readonly Dictionary<int, string> keys = new Dictionary<int, string>();
        static readonly HashSet<string> gone = new HashSet<string>();
        // waiting for the scene that is loading: where he stands, the crimson he left
        static bool pendingSpawn, pendingCache;
        static Vector3 spawnAt, cacheAt;
        static int cacheWorth;
        static string pendingScene;

        /// <summary>A thing's key: the scene, its name and where it stood as the scene was loaded.</summary>
        public static string Key(string scene, string name, Vector3 at) =>
            scene + "/" + name + "@" + at.x.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)
            + "," + at.y.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>A foe slain or a shard taken: gone for good once the game is saved.</summary>
        public static void MarkGone(UnityEngine.Object thing)
        {
            if (thing != null && keys.TryGetValue(thing.GetInstanceID(), out var k)) gone.Add(k);
        }

        public static bool IsGone(string key) => gone.Contains(key);

        /// <summary>Restarting a chapter: its foes and shards are all back.</summary>
        public static void ForgetScene(string scene)
        {
            gone.RemoveWhere(k => k.StartsWith(scene + "/", StringComparison.Ordinal));
        }

        /// <summary>Saves the game as it is, the hero to rise at <paramref name="spawn"/> in <paramref name="scene"/>.</summary>
        public static bool Save(string scene, Vector3 spawn)
        {
            if (HeroProgress.ChapterOf(scene) <= 0) return false;   // (the test room keeps nothing)
            var d = new SaveData
            {
                savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                scene = scene, spawnX = spawn.x, spawnY = spawn.y,
                crimson = HeroProgress.Crimson, shards = HeroProgress.Shards, mend = HeroProgress.Mend,
                levels = HeroProgress.Levels,
                weapons = HeroProgress.Weapons,
            };
            if (HeroProgress.GetChapterStart(out var s, out var c, out var sh, out var m, out var lv))
            {
                d.hasStart = true; d.startScene = s; d.startCrimson = c; d.startShards = sh; d.startMend = m; d.startLevels = lv;
                d.startWeapons = HeroProgress.ChapterStartWeapons;
            }
            d.gone.AddRange(gone);
            var cache = CrimsonCache.Current;
            if (cache != null)
            {
                d.hasCache = true; d.cacheX = cache.transform.position.x; d.cacheY = cache.transform.position.y; d.cacheWorth = cache.Worth;
            }
            try
            {
                string path = FilePath, tmp = path + ".tmp";
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                File.WriteAllText(tmp, JsonUtility.ToJson(d, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);   // (written whole first: a crash mid-write never leaves half a save)
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveGame] could not save: " + e.Message);
                return false;
            }
            LastSaved = Time.unscaledTime;
            return true;
        }

        /// <summary>The save, or null (none, unreadable, or of another version).</summary>
        public static SaveData Read()
        {
            try
            {
                string path = FilePath;
                if (!File.Exists(path)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (d == null || d.version != Version || string.IsNullOrEmpty(d.scene)) return null;
                return d;
            }
            catch (Exception) { return null; }
        }

        /// <summary>A new game: the old save is gone, nothing carried over.</summary>
        public static void Delete()
        {
            gone.Clear();
            pendingSpawn = pendingCache = false;
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch (Exception) { }
        }

        /// <summary>
        /// Takes up the saved game: his progress as it was, the chapter's start, what is gone for good; then loads its
        /// scene with him at the checkpoint. False with no save.
        /// </summary>
        public static bool Continue(bool loadScene = true)
        {
            var d = Read();
            if (d == null) return false;
            HeroProgress.Reset();
            HeroProgress.Apply(d.crimson, d.shards, d.mend, d.levels);
            HeroProgress.ApplyWeapons(d.weapons);
            if (d.hasStart)
            {
                HeroProgress.SetChapterStart(d.startScene, d.startCrimson, d.startShards, d.startMend, d.startLevels);
                HeroProgress.ChapterStartWeapons = d.startWeapons;
            }
            HeroProgress.Loading = true;
            gone.Clear();
            foreach (var k in d.gone) gone.Add(k);
            pendingScene = d.scene;
            pendingSpawn = true; spawnAt = new Vector3(d.spawnX, d.spawnY, 0f);
            pendingCache = d.hasCache; cacheAt = new Vector3(d.cacheX, d.cacheY, 0f); cacheWorth = d.cacheWorth;
            if (loadScene) SceneManager.LoadScene(d.scene);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnLoad()
        {
            keys.Clear(); gone.Clear();
            pendingSpawn = pendingCache = false; pendingScene = null;
            LastSaved = -1f; overridePath = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            keys.Clear();
            // every foe and shard gets its key where it stands now; what is gone for good does not come back
            Register<CreatureBase>(scene.name);
            Register<Enemy>(scene.name);
            Register<HeartShard>(scene.name);
            foreach (var swarm in UnityEngine.Object.FindObjectsByType<CrowSwarm>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var crows = swarm.GetComponentsInChildren<Crow>(true);
                for (int i = 0; i < crows.Length; i++)
                {
                    string k = Key(scene.name, swarm.name + "/crow" + i, swarm.transform.position);
                    keys[crows[i].GetInstanceID()] = k;
                    if (gone.Contains(k)) swarm.Forget(crows[i]);
                }
            }
            if (pendingScene != scene.name) { pendingSpawn = pendingCache = false; return; }
            pendingScene = null;
            if (pendingSpawn || pendingCache)
                new GameObject("SaveGame.Rise").AddComponent<Rise>().Set(pendingSpawn, spawnAt, pendingCache, cacheAt, cacheWorth);
            pendingSpawn = pendingCache = false;
        }

        static void Register<T>(string scene) where T : Component
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string k = Key(scene, t.name, t.transform.position);
                keys[t.GetInstanceID()] = k;
                if (gone.Contains(k)) UnityEngine.Object.Destroy(t.gameObject);
            }
        }

        /// <summary>After the scene's own start (its spawn point placed him): to the checkpoint, and the crimson left.</summary>
        sealed class Rise : MonoBehaviour
        {
            bool spawn, cache; Vector3 at, cacheAt; int worth;

            public void Set(bool spawn, Vector3 at, bool cache, Vector3 cacheAt, int worth)
            {
                this.spawn = spawn; this.at = at; this.cache = cache; this.cacheAt = cacheAt; this.worth = worth;
            }

            System.Collections.IEnumerator Start()
            {
                yield return null;   // (PlayerSpawn.Start has put him at the level's start by now)
                var player = FindFirstObjectByType<PlayerController>();
                if (spawn && player != null)
                {
                    player.Teleport(at);
                    player.SetSpawnPoint(at);
                }
                if (cache && worth > 0) CrimsonCache.Leave(cacheAt, worth);
                Destroy(gameObject);
            }
        }
    }
}
