using UnityEngine;
using UnityEngine.UI;

namespace CrimsonVeil.UI
{
    /// <summary>
    /// The hero dead (v0.251.0): the picture goes dark - the deep wine of the scarf's ink - while the scarf lifts him
    /// away, and clears as it winds into the cocoon where he last rested (the camera crosses the level under it). On the
    /// HUD, made by <see cref="ScarfHud"/>; its level is set by PlayerHealth through a death.
    /// </summary>
    public sealed class DeathCurtain : MonoBehaviour
    {
        /// <summary>How dark the picture goes at its darkest (alpha).</summary>
        public const float Deepest = 0.97f;

        static DeathCurtain instance;
        static float level;
        RawImage image;

        /// <summary>How far the picture is drawn over (0 clear .. 1 dark).</summary>
        public static float Level { get => level; set => level = Mathf.Clamp01(value); }

        /// <summary>The curtain's opacity on screen now (0 when there is no HUD).</summary>
        public static float Shown => instance != null && instance.image.enabled ? instance.image.color.a : 0f;

        public static DeathCurtain Create(Transform hud)
        {
            var rt = MenuKit.Fill(MenuKit.Rect("DeathCurtain", hud));
            rt.SetAsFirstSibling();   // (under the gauge and the map: his life is seen to fill again)
            var c = rt.gameObject.AddComponent<DeathCurtain>();
            c.image = rt.gameObject.AddComponent<RawImage>();
            c.image.color = new Color(0.075f, 0.004f, 0.012f, 0f);
            c.image.raycastTarget = false;
            c.image.enabled = false;
            instance = c;
            level = 0f;   // (a scene left in the middle of a death: the next one starts clear)
            return c;
        }

        void LateUpdate()   // (after PlayerHealth has set the level this frame: the picture is not a frame behind it)
        {
            var c = image.color;
            c.a = Deepest * level * level * (3f - 2f * level);
            image.color = c;
            // (not drawn at all when clear: a screen-sized quad drawn at nothing is still the whole picture blended over)
            image.enabled = c.a > 0.001f;
        }

        void OnDestroy() { if (instance == this) { instance = null; level = 0f; } }
    }
}
