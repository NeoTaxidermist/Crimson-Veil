using CrimsonVeil.Player;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// (v0.215) Against a wall the hero is drawn on the wall's seen edge: the walls are 4 m deep and he moves in their
    /// middle, the camera sees their front edge 2 m nearer to it.
    /// </summary>
    [Category("Hero")]
    public class WallEdgeParallaxTests
    {
        [Test]
        public void TheShift_PutsHimWhereTheFrontEdgeIsSeen()
        {
            const float distance = 21f, near = 2f, camX = 0f;
            foreach (float face in new[] { -3f, -1f, 2f, 4f })
            {
                float shift = HeroAnimator.EdgeParallax(face, camX, distance, near);
                // seen from the camera, the face moved by the shift in his plane lies where the front edge does
                float seenShifted = (face + shift - camX) / distance;
                float seenEdge = (face - camX) / (distance - near);
                Assert.AreEqual(seenEdge, seenShifted, 1e-5f, "face " + face);
            }
        }

        [Test]
        public void ItIsTheSameOnBothSides_AndNoneInFrontOfTheCamera()
        {
            Assert.AreEqual(-HeroAnimator.EdgeParallax(-2f, 0f, 21f, 2f), HeroAnimator.EdgeParallax(2f, 0f, 21f, 2f), 1e-6f);
            Assert.AreEqual(0f, HeroAnimator.EdgeParallax(0f, 0f, 21f, 2f), 1e-6f, "a wall straight before the camera shows no side");
            Assert.AreEqual(0f, HeroAnimator.EdgeParallax(3f, 0f, 21f, 0f), 1e-6f, "a wall not reaching before his plane");
        }
    }
}
