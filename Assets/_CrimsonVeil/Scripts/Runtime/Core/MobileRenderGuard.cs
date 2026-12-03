using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CrimsonVeil.Core
{
    /// <summary>
    /// The phone's post-processing guard (v0.205.5). On the phone every frame of a game scene failed inside URP's
    /// post-processing (a NullReferenceException in PostProcessPassRenderGraph), so no frame was presented and the
    /// menu's last picture stayed on screen while the game ran under it. The menu drew: its camera has no post-processing.
    /// <para>The two things that pass reads without a check: the post-processing shaders' materials (the uber pass's,
    /// the final pass's, SMAA's) and the volume stack's components. On a phone they are checked once each scene, the
    /// result is logged (the development build's log reaches the computer, <see cref="PhoneLog"/>), and if one is
    /// missing the cameras draw without post-processing - the game without its grade is better than no game.</para>
    /// </summary>
    public static class MobileRenderGuard
    {
        static readonly string[] Shaders =
        {
            "Hidden/Universal Render Pipeline/UberPost",
            "Hidden/Universal Render Pipeline/FinalPost",
            "Hidden/Universal Render Pipeline/LutBuilderHdr",
            "Hidden/Universal Render Pipeline/LutBuilderLdr",
            "Hidden/Universal Render Pipeline/SubpixelMorphologicalAntialiasing",
            "Hidden/Universal Render Pipeline/Bloom",
            "Hidden/Universal Render Pipeline/Stop NaN",
            "Hidden/Universal Render Pipeline/Scaling Setup",
        };

        static readonly System.Type[] Components =
        {
            typeof(DepthOfField), typeof(MotionBlur), typeof(PaniniProjection), typeof(Bloom), typeof(ScreenSpaceLensFlare),
            typeof(LensDistortion), typeof(ChromaticAberration), typeof(Vignette), typeof(ColorLookup), typeof(ColorAdjustments),
            typeof(Tonemapping), typeof(FilmGrain),
        };

        /// <summary>True when the check found something missing and post-processing is off on this device.</summary>
        public static bool PostOff { get; private set; }

        /// <summary>For the tests: run the guard outside a phone.</summary>
        public static bool Forced;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Application.isMobilePlatform && !Forced) return;
            SceneManager.sceneLoaded += (s, m) => Check(s.name);
            RenderPipelineManager.beginCameraRendering += (ctx, cam) =>
            {
                if (PostOff && cam.TryGetComponent<UniversalAdditionalCameraData>(out var d) && d.renderPostProcessing)
                    d.renderPostProcessing = false;
            };
        }

        /// <summary>Checks the shaders and the volume stack, logs what is missing, and turns post-processing off if anything is.</summary>
        public static string Check(string where)
        {
            var missing = new StringBuilder();
            foreach (var name in Shaders)
            {
                var s = Shader.Find(name);
                if (s == null) missing.Append(" shader-missing:").Append(name);
                else if (!s.isSupported) missing.Append(" shader-unsupported:").Append(name);
            }
            // (no stack yet at the first scene's load: the pipeline makes it at its first frame - not a fault)
            var stack = VolumeManager.instance.isInitialized ? VolumeManager.instance.stack : null;
            if (stack != null)
                foreach (var t in Components)
                    if (stack.GetComponent(t) == null) missing.Append(" volume-missing:").Append(t.Name);
            string result = missing.Length == 0 ? "all present" : missing.ToString();
            Debug.Log($"[render-guard] {where}: {result} | pipeline {(GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "none")}");
            if (missing.Length > 0 && !PostOff)
            {
                PostOff = true;
                Debug.LogWarning("[render-guard] post-processing off on this device");
            }
            return result;
        }
    }
}
