using UnityEditor;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// Every model of the game's foes and ruins is given its simpler forms as it is imported (Unity's Mesh LOD: the
    /// levels are made from the mesh itself and kept in it, no extra models to make or keep in step). A model remade
    /// and imported again gets them again by itself, so the models' work knows nothing of them (the user, v0.205:
    /// LOD for the phone, "zkomplikuje nám to pak práci při předělávkách?").
    /// <para>Which level is drawn is the quality level's to say (QualitySettings.meshLodThreshold): the phone's draws
    /// coarser ones. In this side view everything stands about as far from the camera, so on the PC the full mesh is
    /// almost always the one drawn.</para>
    /// <para>The hero is left out for now: his import rebuilds his hands' skin (HeroHandRigFix) after the mesh is read,
    /// and his simpler forms would need checking close up first. The mocap clips have no mesh worth it.</para>
    /// </summary>
    public class MeshLodImport : AssetPostprocessor
    {
        /// <summary>The folders whose models get their simpler forms.</summary>
        public static readonly string[] Folders = { "Assets/_CrimsonVeil/Art/Enemy/", "Assets/_CrimsonVeil/Art/Ruins/" };

        /// <summary>How many simpler forms at most (each about half the triangles of the one before).</summary>
        public const int Levels = 3;

        // (bumped, every model it covers is imported again)
        public override uint GetVersion() => 1;

        public static bool Covers(string path)
        {
            foreach (var f in Folders) if (path.StartsWith(f)) return true;
            return false;
        }

        void OnPreprocessModel()
        {
            if (!Covers(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            importer.generateMeshLods = true;
            importer.maximumMeshLod = Levels;
        }
    }
}
