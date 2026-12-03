using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>The hero's fingers: both hands have finger bones and close round what they hold.</summary>
    [Category("Hero")]
    public class HeroHandsTests
    {
        [Test]
        public void EachHand_ClosesRoundWhatItHolds()
        {
            HeroHands.Targets(VeilForm.Sword, 1f, false, out float r, out float l);
            Assert.AreEqual(1f, r, 1e-4f, "the sword hand clenches round the hilt");
            Assert.AreEqual(0f, l, 1e-4f, "the free hand stays relaxed");
            HeroHands.Targets(VeilForm.Shield, 1f, false, out r, out l);
            Assert.That(r, Is.InRange(0.3f, 0.6f), "under the floating shield the palm is half open");
            HeroHands.Targets(VeilForm.Bow, 1f, true, out r, out l);
            Assert.AreEqual(1f, r, 1e-4f, "the bow hand grips the bow");
            Assert.That(l, Is.InRange(0.45f, 0.75f), "the drawing hand's fingers hook round the string, not a fist");
            Assert.Less(HeroHands.LooseGrip, l, "let go, they loosen");
            HeroHands.Targets(VeilForm.Flow, 0f, false, out r, out l);
            Assert.AreEqual(0f, r, 1e-4f); Assert.AreEqual(0f, l, 1e-4f);
        }

        /// <summary>
        /// The skin of every finger is bound to all three of its joints (on the left hand the middle and end joints held
        /// 8 points of 1300: a finger swung whole at the knuckle, a rigid rod - a claw, a hook on the string, whatever
        /// the grip), and the hand curls without tearing (bound to bones beside the skin's fingers, the skin of a
        /// curled hand stretched out in spikes).
        /// </summary>
        [Test]
        public void EveryFingersSkin_BendsAtAllThreeJoints_AndACurledHandDoesNotTear()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CrimsonVeil/Art/Hero/Hero.fbx");
            var hero = Object.Instantiate(prefab);
            var rest = new Mesh();
            var curled = new Mesh();
            try
            {
                var smr = hero.GetComponentInChildren<SkinnedMeshRenderer>();
                var mesh = smr.sharedMesh;
                var bones = smr.bones;
                var bw = mesh.boneWeights;
                int Index(string n) { for (int i = 0; i < bones.Length; i++) if (bones[i] != null && bones[i].name == n) return i; return -1; }
                float On(BoneWeight w, int b) => (w.boneIndex0 == b ? w.weight0 : 0f) + (w.boneIndex1 == b ? w.weight1 : 0f) + (w.boneIndex2 == b ? w.weight2 : 0f) + (w.boneIndex3 == b ? w.weight3 : 0f);
                foreach (var side in new[] { "L", "R" })
                    for (int f = 0; f < 3; f++)   // (the little finger is short: most of it past its end joint)
                        for (int k = 0; k < 3; k++)
                        {
                            int b = Index($"Finger.{side}.{f}.{k}");
                            int held = 0;
                            foreach (var w in bw) if (On(w, b) >= 0.5f) held++;
                            Assert.GreaterOrEqual(held, 15, $"Finger.{side}.{f}.{k} carries its part of the finger's skin");
                        }

                Transform Find(string n) { foreach (var t in hero.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
                var hands = new HeroHands(hero.transform, Find("Hips"));
                smr.BakeMesh(rest, true);
                var a = rest.vertices; var tris = mesh.triangles;
                float Worst()
                {
                    smr.BakeMesh(curled, true);
                    var c = curled.vertices;
                    float worst = 0f;
                    for (int i = 0; i < tris.Length; i += 3)
                        for (int e = 0; e < 3; e++)
                        {
                            int p = tris[i + e], q = tris[i + (e + 1) % 3];
                            string n = bones[bw[p].boneIndex0].name;
                            if (!n.StartsWith("Finger") && !n.StartsWith("Thumb") && !n.StartsWith("Hand")) continue;
                            float r0 = (a[p] - a[q]).magnitude;
                            if (r0 < 1e-5f) continue;
                            worst = Mathf.Max(worst, (c[p] - c[q]).magnitude / r0);
                        }
                    return worst;
                }
                hands.Apply(HeroHands.DrawGrip, HeroHands.DrawGrip, 10f);
                Assert.Less(Worst(), 2.75f, "no edge of a hand's skin stretches out of the curled hand (5.2 times it was)");
                hands.Apply(1f, 1f, 10f);
                Assert.Less(Worst(), 3f, "nor out of a full fist (3.5 times it was, the right thumb's tip fused with the palm)");
            }
            finally
            {
                Object.DestroyImmediate(rest); Object.DestroyImmediate(curled); Object.DestroyImmediate(hero);
            }
        }

        [Test]
        public void TheHeroModel_HasFingerBonesInBothHands_AndTheyCurlIntoAFist()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CrimsonVeil/Art/Hero/Hero.fbx");
            Assert.IsNotNull(prefab);
            var hero = Object.Instantiate(prefab);
            try
            {
                Transform Find(string n) { foreach (var t in hero.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
                foreach (var side in new[] { "L", "R" })
                {
                    for (int i = 0; i < 4; i++)
                        for (int k = 0; k < 3; k++)
                            Assert.IsNotNull(Find($"Finger.{side}.{i}.{k}"), $"Finger.{side}.{i}.{k}");
                    Assert.IsNotNull(Find($"Thumb.{side}.0")); Assert.IsNotNull(Find($"Thumb.{side}.1"));
                }
                var hands = new HeroHands(hero.transform, Find("Hips"));
                Assert.IsTrue(hands.IsReady);
                foreach (var side in new[] { "L", "R" })
                {
                    var hand = Find("Hand." + side);
                    var tip = Find($"Finger.{side}.1.2");
                    hands.Apply(0f, 0f, 10f);
                    float open = Vector3.Distance(tip.position, hand.position);
                    hands.Apply(1f, 1f, 10f);
                    float fist = Vector3.Distance(tip.position, hand.position);
                    Assert.Less(fist, open * 0.8f, $"the {side} hand's fingers fold in");
                    // towards the palm, which faces the body: the fingertips come in towards the hips
                    var hips = Find("Hips");
                    hands.Apply(0f, 0f, 10f);
                    float openToBody = Mathf.Abs(tip.position.x - hips.position.x);
                    hands.Apply(1f, 1f, 10f);
                    Assert.Less(Mathf.Abs(tip.position.x - hips.position.x), openToBody, $"the {side} fingers curl into the palm, not out");
                    // the thumb's tip joint bends too in a fist
                    var thumbTip = Find($"Thumb.{side}.2");
                    hands.Apply(0f, 0f, 10f);
                    var tipRest = thumbTip.localRotation;
                    hands.Apply(1f, 1f, 10f);
                    Assert.Greater(Quaternion.Angle(tipRest, thumbTip.localRotation), HeroHands.ThumbTipCurl * 0.9f, $"the {side} thumb's tip curls");
                }
            }
            finally
            {
                Object.DestroyImmediate(hero);
            }
        }
    }
}
