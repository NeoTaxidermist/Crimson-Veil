using CrimsonVeil.Combat;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    [Category("Combat")]
    public class HitZonesTests
    {
        [TearDown]
        public void TearDown() => HitZones.Visible = false;

        [Test]
        public void HitZones_AreRecordedOnlyWhileShown()
        {
            // (the overlay costs nothing while it is off: the tests made every frame are not recorded)
            HitZones.Visible = false;
            int before = HitZones.Count;
            HitZones.Capsule(Vector3.zero, Vector3.right, 0.2f, HitZones.Hero);
            HitZones.Circle(Vector3.zero, 0.5f, HitZones.Foe);
            Assert.AreEqual(before, HitZones.Count, "off: nothing recorded");
            HitZones.Visible = true;
            HitZones.Capsule(Vector3.zero, Vector3.right, 0.2f, HitZones.Hero);
            HitZones.Circle(Vector3.zero, 0.5f, HitZones.Foe);
            HitZones.Rect(Vector3.zero, Vector3.one, HitZones.Struck);
            HitZones.Line(Vector3.zero, Vector3.up, HitZones.Foe);
            Assert.AreEqual(before + 4, HitZones.Count, "on: every test is outlined");
        }
    }
}
