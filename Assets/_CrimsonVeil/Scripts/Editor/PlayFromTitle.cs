using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// Play in the editor starts at the title menu, as the built game does, whichever scene is open (v0.118.4). Until
    /// then it started in the open scene: after the Butcher's arena was built the test room stayed open, and the user
    /// pressing Play landed straight in it - no menu, no choice of chapter ("v menu nefunguje to, že bych si mohl
    /// místnost vybrat"). The PlayMode tests keep their own scene (the runner's InitTestScene is open when they
    /// start). Turned off with <b>Crimson Veil → Play From Title Menu</b> to try out the open scene directly.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromTitle
    {
        const string Pref = "CrimsonVeil.PlayFromTitle";
        const string MenuPath = "Crimson Veil/Play From Title Menu";
        public const string TitleScene = "Assets/_CrimsonVeil/Scenes/MainMenu.unity";

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(Pref, true);
            set => EditorPrefs.SetBool(Pref, value);
        }

        static PlayFromTitle()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.delayCall += () => Menu.SetChecked(MenuPath, Enabled);
        }

        /// <summary>A test run's own scene is open (the runner made it): play it, not the title.</summary>
        public static bool IsTestScene(string sceneName) => sceneName != null && sceneName.StartsWith("InitTestScene");

        static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Apply(SceneManager.GetActiveScene().name);
            else if (change == PlayModeStateChange.EnteredEditMode) EditorSceneManager.playModeStartScene = null;
        }

        /// <summary>Sets where Play begins, for a Play pressed with <paramref name="openScene"/> open.</summary>
        public static void Apply(string openScene)
        {
            EditorSceneManager.playModeStartScene = Enabled && !IsTestScene(openScene)
                ? AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScene)
                : null;
        }

        [MenuItem(MenuPath)]
        static void Toggle()
        {
            Enabled = !Enabled;
            Menu.SetChecked(MenuPath, Enabled);
        }

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }
    }
}
