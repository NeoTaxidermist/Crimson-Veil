using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// The loose scarf's spine (VeilSpine) is the concept's S (ArtSource/ref/veil/veil_forms_v1.png): down behind the
    /// shoulder, up again to about the neck, down into the whorls - smooth, slow, and only gently moved by the hero.
    /// </summary>
    [Category("Veil")]
    public class VeilSpineTests
    {
        [Test]
        public void TheSpine_IsTheConceptsS()
        {
            float dip = VeilSpine.ProfileAt(0.3f), swell = VeilSpine.ProfileAt(0.65f), tail = VeilSpine.ProfileAt(1f);
            Assert.Less(dip, -0.15f, "down behind the shoulder");
            Assert.Greater(swell, dip + 0.15f, "up again past the middle");
            Assert.That(swell, Is.InRange(-0.1f, 0.15f), "to about the neck's height, not over the head");
            Assert.Less(tail, swell - 0.15f, "down again into the whorls");
            Assert.Greater(tail, -0.5f, "ending at the waist, not on the floor");
            Assert.AreEqual(0f, VeilSpine.ProfileAt(0f), 1e-5f, "rooted at the neck");
        }

        [Test]
        public void TheSpine_IsSmooth_AndStreamsBehindTheHero()
        {
            Vector2 prev = VeilSpine.Point(0f, 3.5f, 1f, Vector2.zero, -1f), prevDir = Vector2.zero;
            for (int i = 1; i <= 100; i++)
            {
                Vector2 p = VeilSpine.Point(i / 100f, 3.5f, 1f, Vector2.zero, -1f);
                Vector2 d = (p - prev).normalized;
                Assert.Less(d.x, 0f, "always further back, never folding over");
                if (i > 1) Assert.Less(Vector2.Angle(prevDir, d), 12f, "no corners in its S");
                prev = p; prevDir = d;
            }
            Assert.Greater(VeilSpine.Point(1f, 3.5f, 0f, Vector2.zero, 1f).x, 0f, "the other way when he faces left");
        }

        [Test]
        public void TheSpine_WavesSlowly_AndAnswersTheHeroGently()
        {
            Assert.Less(VeilSpine.WaveSpeed, 0.5f, "a slow wave, not a flutter");
            float still = VeilSpine.Point(1f, 3.5f, 0f, Vector2.zero, -1f).y;
            float rising = VeilSpine.Point(1f, 3.5f, 0f, new Vector2(0f, 10f), -1f).y;
            float running = VeilSpine.Point(0.3f, 3.5f, 0f, new Vector2(8f, 0f), -1f).y;
            Assert.Less(rising, still, "the tail lags a jump");
            Assert.LessOrEqual(still - rising, VeilSpine.MaxLag + 1e-4f, "only so far");
            Assert.Greater(running, VeilSpine.Point(0.3f, 3.5f, 0f, Vector2.zero, -1f).y, "a run flattens the S a little");
        }
    }
}
