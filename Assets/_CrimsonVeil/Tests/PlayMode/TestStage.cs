using System.Collections;
using UnityEngine.SceneManagement;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// The stage between tests (v0.251.0). A test that loads one of the game's scenes leaves it loaded, and the classes
    /// run after it then play in it: their hero beside the scene's own hero (so GameObject.Find("VeilCloth") found the
    /// wrong scarf), on its ground, among its creatures, at its frame rate. Ten tests failed in the whole run for it
    /// and passed when their classes were run alone. Every class that loads a scene clears the stage after each test.
    /// </summary>
    public static class TestStage
    {
        static int made;

        /// <summary>Leaves one empty scene, unloading whatever a test loaded (call from a [UnityTearDown]).</summary>
        public static IEnumerator Clear()
        {
            var empty = SceneManager.CreateScene("TestStage" + (++made));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene == empty || !scene.isLoaded) continue;
                var unloading = SceneManager.UnloadSceneAsync(scene);
                if (unloading != null) yield return unloading;
            }
            yield return null;
        }

        /// <summary>How many of the game's scenes are loaded besides the empty stage (0 on a clear stage).</summary>
        public static int ScenesLeft
        {
            get
            {
                int n = 0;
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var scene = SceneManager.GetSceneAt(i);
                    if (scene.isLoaded && scene.buildIndex >= 0) n++;
                }
                return n;
            }
        }
    }
}
