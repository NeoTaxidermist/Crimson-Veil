using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.CameraSystem
{
    /// <summary>Something too big for the usual picture (the Ent, ~10 m): the follow camera draws back to show it whole.</summary>
    public interface ICameraSubject
    {
        /// <summary>Wants framing now (alive, awake).</summary>
        bool WantsFrame { get; }
        /// <summary>Its foot.</summary>
        Vector3 FrameBase { get; }
        /// <summary>How tall it stands over its foot (m).</summary>
        float FrameHeight { get; }
        /// <summary>Within this many metres (x) of it the camera frames the hero and it together.</summary>
        float FrameRange { get; }
    }

    /// <summary>
    /// (v0.145, the user: "ano, tu kameru oprav") Near a subject too big for the picture the camera draws back and up
    /// until the hero and the whole of it fit, centred between them; easing in as he comes within its range.
    /// Engine independent maths (<see cref="Frame"/>) and a registry the subjects join.
    /// </summary>
    public static class CameraFraming
    {
        static readonly List<ICameraSubject> subjects = new List<ICameraSubject>();
        public static IReadOnlyList<ICameraSubject> Subjects => subjects;

        public static void Join(ICameraSubject s) { if (!subjects.Contains(s)) subjects.Add(s); }
        public static void Leave(ICameraSubject s) => subjects.Remove(s);

        /// <summary>Metres kept round the hero and the subject in the picture.</summary>
        public const float Margin = 1.2f, SideRoom = 4f, Farthest = 32f;

        /// <summary>
        /// The camera's offset from <paramref name="focus"/> (the hero's framing point) so that he and a subject standing
        /// at <paramref name="foot"/>, <paramref name="height"/> tall, are both in the picture; <paramref name="usual"/>
        /// blended in as he leaves <paramref name="range"/>.
        /// </summary>
        public static Vector3 Frame(Vector3 usual, Vector2 focus, Vector3 foot, float height, float range, float fovDeg, float aspect)
        {
            float dx = Mathf.Abs(foot.x - focus.x);
            float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(range - 6f, range, dx));
            if (w <= 0f) return usual;
            float tan = Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad);
            float bottom = Mathf.Min(focus.y - 1.5f, foot.y - 0.3f) - Margin * 0.5f;
            float top = foot.y + height + Margin;
            float midX = (focus.x + foot.x) * 0.5f;
            float halfH = (top - bottom) * 0.5f, halfW = dx * 0.5f + SideRoom;
            float d = Mathf.Min(Farthest, Mathf.Max(-usual.z, halfH / tan, halfW / (tan * Mathf.Max(0.5f, aspect))));
            var framed = new Vector3(midX - focus.x, (top + bottom) * 0.5f - focus.y, -d);
            return Vector3.Lerp(usual, framed, w);
        }

        /// <summary>The nearest subject wanting framing applied to <paramref name="usual"/>.</summary>
        public static Vector3 Apply(Vector3 usual, Vector2 focus, float fovDeg, float aspect)
        {
            ICameraSubject best = null;
            float bestD = float.MaxValue;
            for (int i = subjects.Count - 1; i >= 0; i--)
            {
                var s = subjects[i];
                if (s == null || (s is Object o && o == null)) { subjects.RemoveAt(i); continue; }
                if (!s.WantsFrame) continue;
                float d = Mathf.Abs(s.FrameBase.x - focus.x);
                if (d < s.FrameRange && d < bestD) { bestD = d; best = s; }
            }
            return best == null ? usual : Frame(usual, focus, best.FrameBase, best.FrameHeight, best.FrameRange, fovDeg, aspect);
        }
    }
}
