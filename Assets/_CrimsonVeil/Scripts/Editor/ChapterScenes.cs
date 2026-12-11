using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// The game's chapters as scenes (v0.112, the user: "teď vlastně budeme mít jednu pro testovací místnost a pak
    /// druhou pro to, co máme. Budeš to muset rozdělit."): the test room, once a wing left of the ruins' start, is a
    /// scene of its own; chapter 1 (the ruins) loses it and the way to it is walled up. Run after
    /// <see cref="PrototypeSceneBuilder.Build"/> (it calls this), or from the menu.
    /// </summary>
    public static class ChapterScenes
    {
        public const string RuinsPath = "Assets/_CrimsonVeil/Scenes/Prototype_Ruins.unity";
        public const string TestRoomPath = "Assets/_CrimsonVeil/Scenes/TestRoom.unity";
        /// <summary>Where the hero starts in the test room (by its right wall).</summary>
        public static readonly Vector3 TestRoomSpawn = new Vector3(-19f, 0.05f, 0f);

        [MenuItem("Crimson Veil/Split Test Room Scene")]
        public static void Split()
        {
            if (!AssetDatabase.CopyAsset(RuinsPath, TestRoomPath))
            {
                AssetDatabase.DeleteAsset(TestRoomPath);
                AssetDatabase.CopyAsset(RuinsPath, TestRoomPath);
            }
            StripTestRoom();
            KeepOnlyTestRoom();
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == TestRoomPath)) list.Add(new EditorBuildSettingsScene(TestRoomPath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[CrimsonVeil] Chapters: the test room is its own scene, the ruins walled off to the left.");
        }

        /// <summary>The ruins without the test room: its wing is gone and the passage under the wall left of the start is shut.</summary>
        static void StripTestRoom()
        {
            var scene = EditorSceneManager.OpenScene(RuinsPath, OpenSceneMode.Single);
            var level = GameObject.Find("Level");
            var room = level != null ? level.transform.Find("TestRoom") : null;
            if (room != null) Object.DestroyImmediate(room.gameObject);
            PlugTheWall(level);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>The wall left of the start stands from 4 m up; under it was the way to the test room: a copy of
        /// it closes the gap down to the floor.</summary>
        static void PlugTheWall(GameObject level)
        {
            var terrain = level != null ? level.transform.Find("Terén") : null;
            if (terrain == null) return;
            foreach (Transform t in terrain)
            {
                if (t.name != "Wall") continue;
                var col = t.GetComponentInChildren<Collider>();
                if (col == null || Mathf.Abs(col.bounds.center.x + 14f) > 1.5f) continue;
                if (terrain.Find("Wall (plug)") != null) return;
                var plug = Object.Instantiate(t.gameObject, terrain);
                plug.name = "Wall (plug)";
                plug.transform.position = t.position + Vector3.down * 9.5f;
                return;
            }
        }

        /// <summary>The test room alone: the hero, the scene's essentials, the room, a wall shutting its right side, a
        /// checkpoint (to try the altar) and two sleeping wraiths for recording blows (the clip recorder wakes them).</summary>
        static void KeepOnlyTestRoom()
        {
            var scene = EditorSceneManager.OpenScene(TestRoomPath, OpenSceneMode.Single);
            var level = GameObject.Find("Level");
            Transform wall = null, wraithA = null, wraithB = null;
            var terrain = level.transform.Find("Terén");
            foreach (Transform t in terrain)
                if (t.name == "Wall" && t.GetComponentInChildren<Collider>() is Collider c && Mathf.Abs(c.bounds.center.x + 14f) < 1.5f) wall = t;
            foreach (var e in Object.FindObjectsByType<CrimsonVeil.Combat.Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (wraithA == null) wraithA = e.transform; else if (wraithB == null) wraithB = e.transform;
            }
            Transform checkpoint = null;
            foreach (var cp in Object.FindObjectsByType<CrimsonVeil.World.Checkpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { checkpoint = cp.transform; break; }
            // keep: the room, the wall (and its plug), the wraiths, a checkpoint - everything else of the level goes
            var keep = new GameObject("TestRoomLevel").transform;
            keep.SetParent(level.transform, false);
            var room = level.transform.Find("TestRoom");
            if (room != null) room.SetParent(keep, true);
            if (wall != null)
            {
                wall.SetParent(keep, true);
                var plug = Object.Instantiate(wall.gameObject, keep);
                plug.name = "Wall (plug)";
                plug.transform.position = wall.position + Vector3.down * 9.5f;
            }
            if (wraithA != null) { wraithA.SetParent(keep, true); wraithA.position = new Vector3(-17f, 0f, 0f); wraithA.gameObject.SetActive(false); }
            if (wraithB != null) { wraithB.SetParent(keep, true); wraithB.position = new Vector3(-16f, 0f, 0f); wraithB.gameObject.SetActive(false); }
            if (checkpoint != null) { checkpoint.SetParent(keep, true); checkpoint.position = new Vector3(-16.5f, 0f, 0f); }
            var spawnPoint = GameObject.Find("PlayerSpawn");
            if (spawnPoint != null && spawnPoint.transform.IsChildOf(level.transform)) spawnPoint.transform.SetParent(keep, true);
            foreach (Transform t in level.transform)
                if (t != keep) Object.DestroyImmediate(t.gameObject);
            // (DestroyImmediate while iterating skips some: sweep again)
            for (int i = level.transform.childCount - 1; i >= 0; i--)
                if (level.transform.GetChild(i) != keep) Object.DestroyImmediate(level.transform.GetChild(i).gameObject);
            BuildButcherArena(keep);
            var spawn = GameObject.Find("PlayerSpawn");
            if (spawn != null) spawn.transform.position = TestRoomSpawn;
            var player = GameObject.Find("Player");
            if (player != null) player.transform.position = TestRoomSpawn;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Where the Butcher stands in his arena, right of the test room.</summary>
        public static readonly Vector3 ButcherAt = new Vector3(2f, 0f, 0f);

        /// <summary>Where the sides of meat hang in his arena (their hooks; the meat hangs some 1.8 m below).</summary>
        public static readonly Vector3[] ArenaMeat = { new Vector3(-8f, 4.2f, 0f), new Vector3(7f, 4.2f, 0f) };

        /// <summary>
        /// The Butcher's arena (v0.117): the plug under the test room's right wall is taken out, and past it a floor of
        /// 22 m, a wall at its end (where his missed hook bites) and a beam over it; the Butcher in the middle. Run on
        /// the open test room from the menu, or by <see cref="Split"/>.
        /// </summary>
        [MenuItem("Crimson Veil/Build Butcher Arena (Test Room)")]
        public static void BuildButcherArenaInTestRoom()
        {
            var scene = EditorSceneManager.OpenScene(TestRoomPath, OpenSceneMode.Single);
            var keep = GameObject.Find("Level")?.transform.Find("TestRoomLevel");
            if (keep == null) { Debug.LogWarning("[CrimsonVeil] No TestRoomLevel in the test room."); return; }
            BuildButcherArena(keep);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void BuildButcherArena(Transform keep)
        {
            var old = keep.Find("ButcherArena");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var plug = keep.Find("Wall (plug)");
            if (plug != null) Object.DestroyImmediate(plug.gameObject);   // (the way to him, under the wall)
            var arena = new GameObject("ButcherArena").transform;
            arena.SetParent(keep, false);
            var floorMat = GameObject.Find("test floor")?.GetComponent<Renderer>()?.sharedMaterial;
            void Block(string name, Vector3 centre, Vector3 size)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = name;
                b.transform.SetParent(arena, false);
                b.transform.position = centre;
                b.transform.localScale = size;
                if (floorMat != null) b.GetComponent<Renderer>().sharedMaterial = floorMat;
            }
            Block("arena floor", new Vector3(-2f, -3f, 0f), new Vector3(22f, 6f, 4f));
            Block("arena end wall", new Vector3(9.5f, 8f, 0f), new Vector3(1f, 16f, 4f));
            Block("arena beam", new Vector3(-1f, 8.6f, 0f), new Vector3(20f, 0.6f, 1.2f));
            var entry = LevelKitCatalog.Entries.Find(e => e.id == "Butcher");
            var prefab = entry != null ? AssetDatabase.LoadAssetAtPath<GameObject>(entry.PrefabPath) : null;
            if (prefab == null) { Debug.LogWarning("[CrimsonVeil] No Butcher prefab: make it first."); return; }
            var butcher = (GameObject)PrefabUtility.InstantiatePrefab(prefab, arena);
            butcher.transform.position = ButcherAt;
            // v0.118: two sides of meat hanging from the beam - where he feeds (cut them down first)
            foreach (var at in ArenaMeat)
            {
                var meat = new GameObject("arena meat");
                meat.transform.SetParent(arena, false);
                meat.transform.position = at;
                meat.AddComponent<CrimsonVeil.Combat.ButcherCarcass>();
            }
        }

        // ------------------------------------------------------------------ the Plague Doctor's own room (v0.120)

        public const string PlagueRoomPath = "Assets/_CrimsonVeil/Scenes/PlagueRoom.unity";
        public static readonly Vector3 PlagueRoomSpawn = new Vector3(-11f, 0.05f, 0f);
        public static readonly Vector3 PlagueDoctorAt = new Vector3(5f, 0f, 0f);

        /// <summary>
        /// The Plague Doctor's test room (v0.120, the user: "postav ho ve vlastní testovací místnosti"), a scene of its
        /// own made from the test room's: its essentials (light, camera, atmosphere, the hero), its backdrop and its
        /// checkpoint kept, the rest replaced by a hall 40 m long - a floor, a wall at each end, a beam over it, two
        /// ledges to get up out of his miasma - and the Plague Doctor in it. Chosen in the menu as a card of its own.
        /// </summary>
        [MenuItem("Crimson Veil/Build Plague Room")]
        public static void BuildPlagueRoom() => BuildBossRoom(PlagueRoomPath, "PlagueRoomLevel", "PlagueDoctor", PlagueRoomSpawn, PlagueDoctorAt);

        public const string JesterRoomPath = "Assets/_CrimsonVeil/Scenes/JesterRoom.unity";

        /// <summary>The Jester's test room (v0.122): the same hall as the Plague Doctor's, he in it.</summary>
        [MenuItem("Crimson Veil/Build Jester Room")]
        public static void BuildJesterRoom() => BuildBossRoom(JesterRoomPath, "JesterRoomLevel", "Jester", PlagueRoomSpawn, PlagueDoctorAt);

        public const string ExecutionerRoomPath = "Assets/_CrimsonVeil/Scenes/ExecutionerRoom.unity";

        /// <summary>The Executioner's test room (v0.138): the same hall, he in it.</summary>
        [MenuItem("Crimson Veil/Build Executioner Room")]
        public static void BuildExecutionerRoom() => BuildBossRoom(ExecutionerRoomPath, "ExecutionerRoomLevel", "Executioner", PlagueRoomSpawn, PlagueDoctorAt);

        public const string ButcherRoomPath = "Assets/_CrimsonVeil/Scenes/ButcherRoom.unity";

        /// <summary>
        /// The Butcher's own test room (v0.145, the user: "kde je testovací místnost pro řezníka"): the same hall as the
        /// others', he in it, two sides of meat hanging where he feeds. (His arena in the test room stays.)
        /// </summary>
        [MenuItem("Crimson Veil/Build Butcher Room")]
        public static void BuildButcherRoom() => BuildBossRoom(ButcherRoomPath, "ButcherRoomLevel", "Butcher", PlagueRoomSpawn, PlagueDoctorAt, extra: hall =>
        {
            foreach (var x in new[] { PlagueDoctorAt.x - 13f, PlagueDoctorAt.x + 8f })
            {
                var meat = new GameObject("hall meat");
                meat.transform.SetParent(hall, false);
                meat.transform.position = new Vector3(x, 4.2f, 0f);
                meat.AddComponent<CrimsonVeil.Combat.ButcherCarcass>();
            }
        });

        public const string ReaperRoomPath = "Assets/_CrimsonVeil/Scenes/ReaperRoom.unity";

        /// <summary>The Reaper's test room (v0.148): the same hall, he in it.</summary>
        [MenuItem("Crimson Veil/Build Reaper Room")]
        public static void BuildReaperRoom() => BuildBossRoom(ReaperRoomPath, "ReaperRoomLevel", "Reaper", PlagueRoomSpawn, PlagueDoctorAt);

        public const string EntRoomPath = "Assets/_CrimsonVeil/Scenes/EntRoom.unity";

        /// <summary>The Ent's test room (v0.141): the same hall, it in it.</summary>
        [MenuItem("Crimson Veil/Build Ent Room")]
        public static void BuildEntRoom() => BuildBossRoom(EntRoomPath, "EntRoomLevel", "Ent", PlagueRoomSpawn, PlagueDoctorAt + new Vector3(4f, 0f, 0f), tall: true);

        /// <summary>The bosses' rooms: all of them the same hall.</summary>
        public static readonly string[] BossRoomPaths = { PlagueRoomPath, JesterRoomPath, ExecutionerRoomPath, ButcherRoomPath, ReaperRoomPath, EntRoomPath };
        /// <summary>The levels' grass (the one a <see cref="CrimsonVeil.World.TerrainBlock"/> grows on its top).</summary>
        public const string GrassMaterialPath = LevelKitMaterials.MatDir + "/GrassInk.mat";

        /// <summary>The hall's grass (<see cref="CrimsonVeil.World.HallGrass"/>) with the levels' grass material; whether anything was changed.</summary>
        static bool AddHallGrass(Transform hall)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GrassMaterialPath);
            if (mat == null) { Debug.LogWarning("[CrimsonVeil] No grass material at " + GrassMaterialPath); return false; }
            var grass = hall.GetComponent<CrimsonVeil.World.HallGrass>();
            if (grass != null && grass.grassMaterial == mat) return false;
            if (grass == null) grass = hall.gameObject.AddComponent<CrimsonVeil.World.HallGrass>();
            grass.grassMaterial = mat;
            EditorUtility.SetDirty(grass);
            return true;
        }

        /// <summary>
        /// (v0.250.0) Gives each boss's room, as it is, its hall's grass - the rooms are not built anew for it (that
        /// would put each boss and the hero back where the build puts them). A room built anew gets it in
        /// <see cref="BuildBossRoom"/>.
        /// </summary>
        [MenuItem("Crimson Veil/Add Grass Switch To Boss Rooms")]
        public static void AddGrassToBossRooms()
        {
            foreach (var path in BossRoomPaths)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var hall = GameObject.Find("PlagueHall");
                if (hall == null) { Debug.LogWarning("[CrimsonVeil] No hall in " + path); continue; }
                if (!AddHallGrass(hall.transform)) continue;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        /// <summary>A boss's own test room: the hall (see <see cref="BuildPlagueRoom"/>) with the catalog's
        /// <paramref name="bossId"/> in it, added to the build's scenes.</summary>
        static void BuildBossRoom(string path, string levelName, string bossId, Vector3 spawnAt, Vector3 bossAt, bool tall = false, System.Action<Transform> extra = null)
        {
            // (rebuilt over the old file, not deleted and copied anew: that would give the scene a new GUID, out of
            // step with the build's list of scenes)
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Copy(TestRoomPath, path, true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            else AssetDatabase.CopyAsset(TestRoomPath, path);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var level = GameObject.Find("Level").transform;
            var keep = level.Find("TestRoomLevel");
            keep.name = levelName;
            var floorMat = keep.Find("TestRoom/test floor")?.GetComponent<Renderer>()?.sharedMaterial;
            var backdrop = keep.Find("TestRoom/test backdrop");
            var hall = new GameObject("PlagueHall").transform;
            hall.SetParent(keep, false);
            // (a test room: the hero knows every weapon in it, as in the Test Room - whose own TestRoom is deleted below)
            var arm = hall.gameObject.AddComponent<CrimsonVeil.World.TestRoom>();
            arm.minX = -21f; arm.maxX = 21f;
            if (backdrop != null)
            {
                backdrop.SetParent(hall, true);
                backdrop.position = new Vector3(0f, 12f, 3f);
                backdrop.localScale = new Vector3(46f, 34f, 0.2f);
            }
            for (int i = keep.childCount - 1; i >= 0; i--)
            {
                var c = keep.GetChild(i);
                if (c != hall && c.name != "Checkpoint" && c.name != "PlayerSpawn") Object.DestroyImmediate(c.gameObject);
            }
            void Block(string name, Vector3 centre, Vector3 size)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = name;
                b.transform.SetParent(hall, false);
                b.transform.position = centre;
                b.transform.localScale = size;
                if (floorMat != null) b.GetComponent<Renderer>().sharedMaterial = floorMat;
            }
            Block("hall floor", new Vector3(0f, -3f, 0f), new Vector3(40f, 6f, 4f));
            Block("hall wall left", new Vector3(-20.5f, 8f, 0f), new Vector3(1f, 16f, 4f));
            Block("hall wall right", new Vector3(20.5f, 8f, 0f), new Vector3(1f, 16f, 4f));
            // (v0.143: the Ent's hall is open above - its crown, some 10 m, would stand through the beam and the high ledge)
            if (!tall) Block("hall beam", new Vector3(0f, 8.8f, 0f), new Vector3(40f, 0.6f, 1.2f));
            // (v0.168: no ledges in the hall - the user: "odstraň ty plošiny, bossové se o ně zasekávají")
            // (v0.250.0: grass over the floor that the pause menu switches on, for trying the look)
            AddHallGrass(hall);
            var cp = keep.Find("Checkpoint");
            if (cp != null) cp.position = new Vector3(-14f, 0f, 0f);
            var spawn = GameObject.Find("PlayerSpawn");
            if (spawn != null) spawn.transform.position = spawnAt;
            var player = GameObject.Find("Player");
            if (player != null) player.transform.position = spawnAt;
            var entry = LevelKitCatalog.Entries.Find(e => e.id == bossId);
            var prefab = entry != null ? AssetDatabase.LoadAssetAtPath<GameObject>(entry.PrefabPath) : null;
            if (prefab != null)
            {
                var boss = (GameObject)PrefabUtility.InstantiatePrefab(prefab, hall);
                boss.transform.position = bossAt;
            }
            else Debug.LogWarning("[CrimsonVeil] No " + bossId + " prefab: make it first.");
            extra?.Invoke(hall);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int at = list.FindIndex(s => s.path == path);
            if (at >= 0) list[at] = new EditorBuildSettingsScene(path, true);   // (its GUID as it is now)
            else list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
        }
    }
}
