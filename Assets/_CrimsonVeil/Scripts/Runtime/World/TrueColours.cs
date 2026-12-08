using UnityEngine;

namespace CrimsonVeil
{
    /// <summary>
    /// (v0.226.0, TEMPORARY - the user: "dočasně vypni ve hře to obarvení na černo, ať se líp rozpoznávají pohyby a to,
    /// jak model vypadá") The characters drawn in their own generated texture, plainly lit, instead of the ink
    /// silhouette (Silhouette.shader's _CV_TrueColour). The environment is unchanged. Set <see cref="On"/> false to bring
    /// the ink back.
    /// </summary>
    public static class TrueColours
    {
        public static bool On = true;

        public static void Apply() => Shader.SetGlobalFloat("_CV_TrueColour", On ? 1f : 0f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AtStart() => Apply();

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void InEditor() => Apply();
#endif
    }
}
