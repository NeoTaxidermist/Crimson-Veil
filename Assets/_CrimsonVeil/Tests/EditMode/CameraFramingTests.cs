using CrimsonVeil.CameraSystem;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>(v0.145) Near something too big for the picture (the Ent) the camera draws back to show it whole.</summary>
    [Category("Camera")]
    public class CameraFramingTests
    {
        static readonly Vector3 Usual = new Vector3(0f, 2f, -15f);
        const float Fov = 40f, Aspect = 16f / 9f;

        static void Fits(Vector3 offset, Vector2 focus, float x0, float x1, float y0, float y1)
        {
            var cam = new Vector2(focus.x + offset.x, focus.y + offset.y);
            float halfH = -offset.z * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad), halfW = halfH * Aspect;
            Assert.LessOrEqual(cam.y - halfH, y0, "its foot in the picture");
            Assert.GreaterOrEqual(cam.y + halfH, y1, "its crown in the picture");
            Assert.LessOrEqual(cam.x - halfW, x0);
            Assert.GreaterOrEqual(cam.x + halfW, x1);
        }

        [Test]
        public void Near_ATallSubject_TheHeroAndAllOfItAreInThePicture()
        {
            var focus = new Vector2(-4f, 0f);
            var o = CameraFraming.Frame(Usual, focus, new Vector3(5f, 0f, 0f), 10.2f, 22f, Fov, Aspect);
            Assert.Less(o.z, Usual.z - 3f, "drawn back");
            Fits(o, focus, -5f, 8f, 0f, 10.2f);
        }

        [Test]
        public void FarFromIt_TheUsualFraming()
        {
            var o = CameraFraming.Frame(Usual, new Vector2(-30f, 0f), new Vector3(5f, 0f, 0f), 10.2f, 22f, Fov, Aspect);
            Assert.AreEqual(Usual, o);
        }

        [Test]
        public void ComingNearer_ItEasesIn_NotAJump()
        {
            Vector3 last = CameraFraming.Frame(Usual, new Vector2(-20f, 0f), new Vector3(5f, 0f, 0f), 10.2f, 22f, Fov, Aspect);
            Assert.AreEqual(Usual, last, "out of its range: as usual");
            for (float x = -19.5f; x <= 0f; x += 0.5f)
            {
                var o = CameraFraming.Frame(Usual, new Vector2(x, 0f), new Vector3(5f, 0f, 0f), 10.2f, 22f, Fov, Aspect);
                Assert.Less((o - last).magnitude, 2.5f, "no jump in half a metre");
                last = o;
            }
            Assert.Less(last.z, Usual.z - 3f, "near it: drawn back");
        }
    }
}
