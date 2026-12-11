using CrimsonVeil.Combat;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>The Butcher's rules without the engine (v0.118): what he chooses, his phases, what a blow does to him.</summary>
    [Category("Combat")]
    public class ButcherLogicTests
    {
        static Butcher.State Pick(float d, bool hook = true, bool grab = true, bool meat = true, bool spin = true, int phase = 1, float above = 0f, bool faces = true, bool behind = false)
        {
            int heavy = 0;
            return ButcherLogic.Choose(new ButcherLogic.Situation
            {
                facesHero = faces, heroBehind = behind, distance = d, heroAbove = above,
                hookReady = hook, grabReady = grab, meatReady = meat, spinReady = spin, phase = phase,
            }, ref heavy);
        }

        /// <summary>(v0.241.1, the user: "když jsou všechny totožné, je to rušivý opakující se vzor") Sides of meat hung in a
        /// row are each turned their own way on their hooks, well apart from the one beside them, some mirrored, none
        /// turned its back to the camera; each stays where it hung, and a place always shows the same meat.</summary>
        [Test]
        public void TheMeatInARow_IsNeverTwiceAlike()
        {
            var made = new System.Collections.Generic.List<GameObject>();
            try
            {
                float Yaw(Transform t) => Vector3.SignedAngle(Vector3.forward, Vector3.ProjectOnPlane(t.forward, Vector3.up), Vector3.up);
                Transform Hang(float x)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    made.Add(g);
                    g.transform.localScale = new Vector3(0.7f, 1.9f, 0.3f);   // (a side of meat: long, flat to the camera)
                    g.transform.position = new Vector3(x, 0f, 0f);
                    FallingHook.Vary(g.transform, x);
                    return g.transform;
                }
                int mirrored = 0;
                float lastYaw = 0f;
                for (int i = 0; i < 12; i++)
                {
                    float x = -6f + i * Butcher.MeatSpacing;
                    var t = Hang(x);
                    float yaw = Yaw(t);
                    var r = t.GetComponent<Renderer>();
                    Assert.That(Mathf.Abs(yaw), Is.LessThanOrEqualTo(FallingHook.MeatTurn + 0.01f), $"at {x:0.00}: its face to the camera");
                    Assert.AreEqual(x, r.bounds.center.x, 1e-3f, $"at {x:0.00}: still under its chain");
                    if (i > 0) Assert.That(Mathf.Abs(yaw - lastYaw), Is.GreaterThan(FallingHook.MeatTurn * 0.6f), $"at {x:0.00}: unlike the one beside it ({lastYaw:0} and {yaw:0} degrees)");
                    if (t.localScale.x < 0f) mirrored++;
                    lastYaw = yaw;
                    var again = Hang(x);
                    Assert.AreEqual(t.rotation, again.rotation, $"at {x:0.00}: the same place, the same meat");
                    Assert.AreEqual(t.localScale, again.localScale);
                }
                Assert.That(mirrored, Is.InRange(3, 9), "some, not all, mirrored");
            }
            finally { foreach (var g in made) Object.DestroyImmediate(g); }
        }

        /// <summary>(v0.216.6, the user: "vždyť ten nahoře je dobře, ostřím dopředu, a ten spodní blbě") The cleaver's edge,
        /// as measured and kept in the prefab, is the thin side of its blade - ground to nothing - not its thick back:
        /// its handle sits in the middle of the blade's height, and by reach alone the back was taken for the edge.</summary>
        [Test]
        public void TheCleaversEdge_IsTheThinSideOfItsBlade_NotItsBack()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CrimsonVeil/LevelKit/Prefabs/Butcher.prefab");
            Assert.IsNotNull(prefab, "the Butcher's prefab");
            Transform cleaver = null;
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true)) if (t.name == "Cleaver") cleaver = t;
            Assert.IsNotNull(cleaver, "the cleaver");
            var so = new UnityEditor.SerializedObject(prefab.GetComponentInChildren<Butcher>(true));
            var hp = so.FindProperty("cleaverHandle");
            Vector3 grip = hp.FindPropertyRelative("grip").vector3Value, haft = hp.FindPropertyRelative("haft").vector3Value, edge = hp.FindPropertyRelative("edge").vector3Value;
            Assert.IsTrue(hp.FindPropertyRelative("found").boolValue, "its handle is measured");
            Vector3 thin = Vector3.Cross(haft, edge);
            var v = cleaver.GetComponent<MeshFilter>().sharedMesh.vertices;
            float reach = 0f, eMin = float.MaxValue, eMax = float.MinValue;
            foreach (var q in v) reach = Mathf.Max(reach, Vector3.Dot(q - grip, haft));
            foreach (var q in v)
            {
                if (Vector3.Dot(q - grip, haft) < reach * 0.45f) continue;
                float e = Vector3.Dot(q - grip, edge); eMin = Mathf.Min(eMin, e); eMax = Mathf.Max(eMax, e);
            }
            float Thickness(bool edgeSide)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (var q in v)
                {
                    if (Vector3.Dot(q - grip, haft) < reach * 0.45f) continue;
                    float e = Vector3.Dot(q - grip, edge);
                    if (edgeSide ? e < eMax - 0.15f * (eMax - eMin) : e > eMin + 0.15f * (eMax - eMin)) continue;
                    float th = Vector3.Dot(q - grip, thin); lo = Mathf.Min(lo, th); hi = Mathf.Max(hi, th);
                }
                return hi - lo;
            }
            float atEdge = Thickness(true), atBack = Thickness(false);
            Assert.Less(atEdge, atBack * 0.5f, $"the edge side ({atEdge:F3} m thick) is the thin one, the back ({atBack:F3} m) the thick one");
        }

        [Test]
        public void HuggedClose_InFrontOrBehind_TheBelly()
        {
            Assert.AreEqual(Butcher.State.BellyWindup, Pick(1f));
            Assert.AreEqual(Butcher.State.BellyWindup, Pick(1f, faces: false, behind: true));
        }

        [Test]
        public void StandingBeforeHim_TheGrab_ThenTheCleaver()
        {
            Assert.AreEqual(Butcher.State.GrabWindup, Pick(1.9f));
            Assert.AreEqual(Butcher.State.ChopWindup, Pick(1.9f, grab: false), "the grab not ready: the cleaver");
            Assert.AreEqual(Butcher.State.ChopWindup, Pick(1.9f, above: 1.5f), "out of the grab's reach above: the cleaver");
        }

        [Test]
        public void InTheCleaversReach_ChopAndSweepInTurn()
        {
            int heavy = 0;
            var s = new ButcherLogic.Situation { facesHero = true, distance = 3f, phase = 1 };
            Assert.AreEqual(Butcher.State.ChopWindup, ButcherLogic.Choose(s, ref heavy));
            Assert.AreEqual(Butcher.State.SweepWindup, ButcherLogic.Choose(s, ref heavy));
            Assert.AreEqual(Butcher.State.ChopWindup, ButcherLogic.Choose(s, ref heavy));
        }

        [Test]
        public void FurtherOff_TheHook_BeyondItTheMeat()
        {
            Assert.AreEqual(Butcher.State.HookWindup, Pick(6f));
            Assert.AreEqual(Butcher.State.MeatWindup, Pick(6f, hook: false), "the hook not back: meat");
            Assert.AreEqual(Butcher.State.MeatWindup, Pick(10f), "out of the hook's reach: meat");
            Assert.AreEqual(Butcher.State.MeatWindup, Pick(3f, above: 3f), "up above him: meat");
            Assert.AreEqual(Butcher.State.Walk, Pick(10f, meat: false), "nothing ready: he walks on");
            Assert.AreEqual(Butcher.State.Walk, Pick(20f));
        }

        [Test]
        public void InAFrenzy_NearEnough_TheSpin()
        {
            Assert.AreEqual(Butcher.State.SpinWindup, Pick(4f, phase: 3));
            Assert.AreNotEqual(Butcher.State.SpinWindup, Pick(4f, phase: 2), "only in the frenzy");
            Assert.AreEqual(Butcher.State.BellyWindup, Pick(1f, phase: 3), "hugged, still the belly");
        }

        [Test]
        public void ThePhases_ByHisLife()
        {
            Assert.AreEqual(1, ButcherLogic.PhaseAt(1f));
            Assert.AreEqual(1, ButcherLogic.PhaseAt(0.51f));
            Assert.AreEqual(2, ButcherLogic.PhaseAt(0.5f));
            Assert.AreEqual(2, ButcherLogic.PhaseAt(0.21f));
            Assert.AreEqual(3, ButcherLogic.PhaseAt(0.2f));
        }

        [Test]
        public void TheApron_TheBack_TheHead_AndOpenedUp()
        {
            Assert.AreEqual(Butcher.FrontShare, ButcherLogic.Share(true, false, false, false), 1e-5f);
            Assert.AreEqual(Butcher.BackShare, ButcherLogic.Share(false, false, false, false), 1e-5f);
            Assert.AreEqual(Butcher.FrontShare * Butcher.HeadShare, ButcherLogic.Share(true, true, false, false), 1e-5f);
            Assert.AreEqual(Butcher.BackShare, ButcherLogic.Share(true, false, true, false), 1e-5f, "opened up: the front as the back");
        }

        [Test]
        public void ASpear_FillsHisPoiseMost_AWhipLeast()
        {
            float spear = ButcherLogic.PoiseOf(new DamageInfo { amount = 1f, kind = DamageKind.Pierce });
            float sword = ButcherLogic.PoiseOf(new DamageInfo { amount = 1f, kind = DamageKind.Slash });
            float whip = ButcherLogic.PoiseOf(new DamageInfo { amount = 1f, kind = DamageKind.Lash });
            Assert.Greater(spear, sword);
            Assert.Greater(sword, whip);
        }

        [Test]
        public void ThrownMeat_LandsWhereItIsAimed()
        {
            Vector3 from = new Vector3(0f, 2.5f, 0f), to = new Vector3(9f, 0.5f, 0f);
            const float time = 0.8f;
            Vector3 v = ButcherMeat.Aim(from, to, time);
            Vector3 at = from + v * time + 0.5f * Vector3.down * ButcherMeat.Gravity * time * time;
            Assert.Less((at - to).magnitude, 1e-3f);
        }
    }
}
