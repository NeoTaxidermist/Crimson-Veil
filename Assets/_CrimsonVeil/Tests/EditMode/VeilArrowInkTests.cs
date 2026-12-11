using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>The nocked arrow keeps its width whichever way it is aimed (v0.204, the user: "nějak problikávají
    /// šípy" - its width was laid up and down, so an arrow aimed up thinned to nothing and came and went with the aim).</summary>
    [Category("Veil")]
    public class VeilArrowInkTests
    {
        [Test]
        public void TheNockedArrow_HasItsWidth_AcrossIt_WhicheverWayItIsAimed()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            var ink = new VeilWeaponInk(material);
            try
            {
                var path = ink.Path;
                for (int i = 0; i < 10; i++) path[i] = new Vector3(0.3f, 0.6f + 0.12f * i, 0f);   // the bow's line
                foreach (var dir in new[] { Vector3.right, Vector3.up, new Vector3(1f, 1f, 0f).normalized, Vector3.down })
                {
                    ink.ArrowDir = dir;
                    ink.Update(10, VeilForm.Bow, Vector3.zero, Vector3.zero, Vector3.zero, false, 1f, 0f, 1f, true, new Vector3(0f, 1.2f, 0f));
                    var verts = ink.Mesh.vertices;
                    int first = VeilWeaponInk.ArrowFirstVertex, n = VeilWeaponInk.ArrowSamples;
                    float widest = 0f;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 a = verts[first + i * 2], b = verts[first + i * 2 + 1];
                        Vector3 span = a - b;
                        Assert.Less(Mathf.Abs(Vector3.Dot(span, dir)), 1e-4f, $"aimed {dir}: its width lies across it, not along it");
                        widest = Mathf.Max(widest, span.magnitude);
                        if (i == n / 2) Assert.AreEqual(VeilWeaponInk.ArrowShaft, span.magnitude, 1e-4f, $"aimed {dir}: the shaft is as thick as ever");
                    }
                    Assert.That(widest, Is.InRange(VeilWeaponInk.ArrowHeadWidth * 0.6f, VeilWeaponInk.ArrowHeadWidth + 1e-4f), $"aimed {dir}: the head is as broad as ever");
                }
            }
            finally
            {
                foreach (var name in new[] { "VeilWeaponInk", "VeilWeaponInkDrops" })
                {
                    var go = GameObject.Find(name);
                    if (go != null) Object.DestroyImmediate(go);
                }
                Object.DestroyImmediate(ink.Mesh);
                Object.DestroyImmediate(material);
            }
        }
    }
}
