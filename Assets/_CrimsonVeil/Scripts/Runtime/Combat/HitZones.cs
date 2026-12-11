using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// A temporary debugging overlay: the outline of every hit test the game makes, as it makes it - the hero's blows
    /// (cyan), the creatures' and the bosses' attacks (orange), red where a test struck something. F3 turns it on and
    /// off, in the editor and in a built game. Each outline lingers a moment (<see cref="Linger"/>) so even the crack
    /// of a whip is seen. Nothing is recorded while it is off.
    /// </summary>
    public static class HitZones
    {
        /// <summary>Whether the outlines are drawn (F3).</summary>
        public static bool Visible;

        /// <summary>Seconds an outline stays after its test.</summary>
        public const float Linger = 0.35f;

        public static readonly Color Hero = new Color(0.35f, 0.95f, 1f), Foe = new Color(1f, 0.62f, 0.12f), Struck = new Color(1f, 0.08f, 0.12f);

        enum Kind { Capsule, Circle, Box, Line }

        struct Shape { public Kind kind; public Vector3 a, b; public float r; public Color color; public float at; }

        static readonly List<Shape> shapes = new List<Shape>();

        /// <summary>A capsule from <paramref name="a"/> to <paramref name="b"/> of radius <paramref name="r"/> (drawn in
        /// the picture plane).</summary>
        public static void Capsule(Vector3 a, Vector3 b, float r, Color color)
        {
            if (Visible) shapes.Add(new Shape { kind = Kind.Capsule, a = a, b = b, r = r, color = color, at = Time.unscaledTime });
        }

        /// <summary>A circle (a sphere seen side on) round <paramref name="centre"/>.</summary>
        public static void Circle(Vector3 centre, float r, Color color)
        {
            if (Visible) shapes.Add(new Shape { kind = Kind.Circle, a = centre, r = r, color = color, at = Time.unscaledTime });
        }

        /// <summary>A rectangle round <paramref name="centre"/>, <paramref name="half"/> its half width and height.</summary>
        public static void Box(Vector3 centre, Vector2 half, Color color)
        {
            if (Visible) shapes.Add(new Shape { kind = Kind.Box, a = centre, b = half, color = color, at = Time.unscaledTime });
        }

        /// <summary>A rectangle from its lower left <paramref name="min"/> to its upper right <paramref name="max"/>.</summary>
        public static void Rect(Vector3 min, Vector3 max, Color color)
            => Box(0.5f * (min + max), new Vector2(0.5f * Mathf.Abs(max.x - min.x), 0.5f * Mathf.Abs(max.y - min.y)), color);

        /// <summary>A line (a ray, a reach) from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public static void Line(Vector3 a, Vector3 b, Color color)
        {
            if (Visible) shapes.Add(new Shape { kind = Kind.Line, a = a, b = b, color = color, at = Time.unscaledTime });
        }

        /// <summary>How many outlines are drawn now (for tests).</summary>
        public static int Count => shapes.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            shapes.Clear();
            RenderPipelineManager.endCameraRendering -= Draw;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            // (v0.247.0: hidden, but not kept: kept, one stayed behind in the editor after every game played in it)
            var go = new GameObject("HitZones") { hideFlags = HideFlags.HideInHierarchy };
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Toggle>();
            RenderPipelineManager.endCameraRendering -= Draw;
            RenderPipelineManager.endCameraRendering += Draw;
        }

        sealed class Toggle : MonoBehaviour
        {
            void Update()
            {
                var kb = Keyboard.current;
                if (kb != null && kb.f3Key.wasPressedThisFrame) { Visible = !Visible; if (!Visible) shapes.Clear(); }
                float now = Time.unscaledTime;
                shapes.RemoveAll(s => now - s.at > Linger);
            }
        }

        static Material material;

        static void Draw(ScriptableRenderContext context, Camera cam)
        {
            if (!Visible || shapes.Count == 0 || cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            if (material == null)
            {
                var shader = Shader.Find("Hidden/Internal-Colored") ?? Shader.Find("Sprites/Default");
                if (shader == null) return;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                if (material.HasProperty("_ZTest")) material.SetInt("_ZTest", (int)CompareFunction.Always);
                if (material.HasProperty("_Cull")) material.SetInt("_Cull", (int)CullMode.Off);
                if (material.HasProperty("_ZWrite")) material.SetInt("_ZWrite", 0);
            }
            GL.PushMatrix();
            GL.LoadProjectionMatrix(cam.projectionMatrix);
            GL.modelview = cam.worldToCameraMatrix;
            material.SetPass(0);
            GL.Begin(GL.LINES);
            float now = Time.unscaledTime;
            foreach (var s in shapes)
            {
                var c = s.color;
                c.a = 1f - Mathf.Clamp01((now - s.at) / Linger) * 0.7f;
                GL.Color(c);
                switch (s.kind)
                {
                    case Kind.Capsule: Capsule(s.a, s.b, s.r); break;
                    case Kind.Circle: Arc(s.a, s.r, 0f, 360f); break;
                    case Kind.Box:
                        Vector3 h = new Vector3(s.b.x, s.b.y, 0f), v = new Vector3(s.b.x, -s.b.y, 0f);
                        Seg(s.a - h, s.a + v); Seg(s.a + v, s.a + h); Seg(s.a + h, s.a - v); Seg(s.a - v, s.a - h);
                        break;
                    case Kind.Line: Seg(s.a, s.b); break;
                }
            }
            GL.End();
            GL.PopMatrix();
        }

        static void Seg(Vector3 a, Vector3 b) { GL.Vertex(a); GL.Vertex(b); }

        static void Arc(Vector3 centre, float r, float from, float to)
        {
            const int steps = 24;
            Vector3 last = centre + Dir(from) * r;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 p = centre + Dir(Mathf.Lerp(from, to, (float)i / steps)) * r;
                Seg(last, p);
                last = p;
            }
        }

        static Vector3 Dir(float degrees) => new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad), 0f);

        static void Capsule(Vector3 a, Vector3 b, float r)
        {
            Vector3 d = b - a; d.z = 0f;
            if (d.sqrMagnitude < 1e-8f) { Arc(a, r, 0f, 360f); return; }
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Vector3 side = Dir(ang + 90f) * r;
            Seg(a + side, b + side);
            Seg(a - side, b - side);
            Arc(b, r, ang - 90f, ang + 90f);
            Arc(a, r, ang + 90f, ang + 270f);
        }
    }
}
