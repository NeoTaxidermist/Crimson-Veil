using CrimsonVeil.Player;
using NUnit.Framework;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// (v0.215) Against a wall the hero is drawn on the wall's outline: the walls are 4 m deep and he moves in their
    /// middle. With the camera over the wall its front edge is the outline and hides him: he is moved out onto it.
    /// (v0.215.2) With the camera off on his side it sees the wall's side face, which he is on: he stays.
    /// </summary>
    [Category("Hero")]
    public class WallEdgeParallaxTests
    {
        const float D = 15f, H = 2f;

        [Test]
        public void TheCameraOverTheWall_PutsHimOnItsFrontEdge_OnBothSides()
        {
            foreach (int wallSide in new[] { -1, 1 })
                foreach (float off in new[] { 0.5f, 1.1f, 3f })
                {
                    float face = -wallSide * off;   // the camera over the wall: past the face, into it
                    float shift = HeroAnimator.EdgeParallax(face, 0f, D, H, wallSide);
                    Assert.AreEqual(face / (D - H), (face + shift) / D, 1e-5f, "wall side " + wallSide + " off " + off);
                    Assert.Less(shift * wallSide, 0f, "out of the wall");
                }
        }

        [Test]
        public void TheCameraOnHisSide_LeavesHimWhereHeIs_NeverIntoTheWall()
        {
            // a wall on his right, the camera 1.1 m left of its face (v0.215.1 drew him 0.17 m into it)
            Assert.AreEqual(0f, HeroAnimator.EdgeParallax(1.1f, 0f, D, H, 1), 1e-6f);
            Assert.AreEqual(0f, HeroAnimator.EdgeParallax(-1.1f, 0f, D, H, -1), 1e-6f);
        }

        [Test]
        public void ItIsTheSameOnBothSides_AndNoneStraightBeforeTheCamera()
        {
            Assert.AreEqual(-HeroAnimator.EdgeParallax(2f, 0f, 21f, H, -1), HeroAnimator.EdgeParallax(-2f, 0f, 21f, H, 1), 1e-6f);
            Assert.AreEqual(0f, HeroAnimator.EdgeParallax(0f, 0f, 21f, H, 1), 1e-6f, "a wall straight before the camera shows no side");
            Assert.AreEqual(0f, HeroAnimator.EdgeParallax(3f, 0f, 21f, 0f, -1), 1e-6f, "a wall not reaching out of his plane");
        }
    }
}
