using CrimsonVeil.Combat;
using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// The hero's death and rebirth (v0.251.0), the parts that are plain arithmetic: the kneel and the rise out of it,
    /// the cocoon's shape and how it winds and comes undone, the shroud and the cocoon PlayerHealth asks for, how long
    /// it all takes, which captured fall is played.
    /// </summary>
    [Category("Hero")]
    [Category("Veil")]
    [Category("Combat")]
    public class HeroRebirthTests
    {
        static HeroPose Stand() => new HeroPose { spine = 2f, head = 1f, armL = 8f, armR = 6f, elbowL = 12f, elbowR = 14f };

        [Test]
        public void Kneeling_OneKneeIsDown_TheOtherUp_TheHeadBowed_TheArmsCrossed()
        {
            var k = HeroPoseSolver.KneelPose(0f);
            Assert.IsTrue(k.IsFinite());
            // the raised leg: the knee up before his chest, the shin upright under it, the sole flat
            Assert.That(k.thighL, Is.InRange(90f, 110f));
            Assert.That(k.thighL - k.kneeL, Is.InRange(-12f, 12f), "the shin stands upright");
            Assert.AreEqual(HeroPoseSolver.FlatFoot(k.thighL, k.kneeL), k.footL, 1e-4f);
            // the leg knelt on, tucked in: he sits back over its heel - the thigh forward and down to the knee, the shin
            // back along the ground under him (laid out behind him it stuck out of the cocoon), the toes tucked under
            Assert.That(k.thighR, Is.InRange(20f, 40f));
            Assert.That(k.thighR - k.kneeR, Is.InRange(-100f, -80f), "the shin lies back along the ground");
            Assert.Greater(k.toeR, 30f);
            Assert.Less(k.bob, -0.35f, "the hips are down");
            Assert.Greater(k.spine + k.chest, 25f, "curled forward");
            Assert.Greater(k.head, 20f, "the head bowed");
            Assert.Greater(k.elbowL, 100f); Assert.Greater(k.elbowR, 100f);
            Assert.Less(k.armOutL, 0f); Assert.Less(k.armOutR, 0f);
        }

        [Test]
        public void Rising_StartsKneeling_EndsStanding_TheHeadComesUpFirst()
        {
            var stand = Stand();
            var k = HeroPoseSolver.KneelPose(1.3f);
            var at0 = HeroPoseSolver.RisePose(stand, 0f, 1.3f);
            Assert.AreEqual(k.thighL, at0.thighL, 1e-4f); Assert.AreEqual(k.bob, at0.bob, 1e-5f); Assert.AreEqual(k.head, at0.head, 1e-4f);
            var at1 = HeroPoseSolver.RisePose(stand, 1f, 1.3f);
            Assert.AreEqual(stand.thighL, at1.thighL, 1e-3f); Assert.AreEqual(stand.bob, at1.bob, 1e-4f);
            Assert.AreEqual(stand.head, at1.head, 1e-3f); Assert.AreEqual(stand.elbowR, at1.elbowR, 1e-3f);
            // the hips only ever go up, the knee knelt on only ever straightens
            float bob = k.bob, knee = k.kneeR;
            for (int i = 1; i <= 40; i++)
            {
                var p = HeroPoseSolver.RisePose(stand, i / 40f, 1.3f);
                Assert.IsTrue(p.IsFinite());
                Assert.GreaterOrEqual(p.bob, bob - 1e-4f, "at " + i);
                Assert.LessOrEqual(p.kneeR, knee + 1e-3f, "at " + i);
                bob = p.bob; knee = p.kneeR;
            }
            // by a third of the way the head is nearly up while the hips have hardly left the ground
            var early = HeroPoseSolver.RisePose(stand, HeroPoseSolver.RiseHeadUp, 1.3f);
            Assert.Less(early.head, k.head * 0.45f, "the head is up");
            Assert.Less(early.bob, k.bob * 0.5f, "the hips are still low");
        }

        [Test]
        public void TheCocoon_StandsOnABroadFoot_IsBroadestLow_AndClosesInADomeOverHim()
        {
            Assert.AreEqual(0f, VeilCocoon.Girth(1f), 1e-4f, "closed at the top");
            // (a ball's point at the ground left his feet out)
            Assert.AreEqual(VeilCocoon.AtTheFoot, VeilCocoon.Girth(-1f), 1e-4f);
            Assert.Greater(VeilCocoon.AtTheFoot, 0.8f, "a broad foot: his feet are inside it");
            Assert.AreEqual(1f, VeilCocoon.Girth(VeilCocoon.Broadest * 2f - 1f), 1e-4f);
            Assert.Less(VeilCocoon.Broadest, 0.4f, "broadest low");
            Assert.Greater(VeilCocoon.Girth(-0.6f), VeilCocoon.Girth(0.6f));
            Assert.Greater(VeilCocoon.Girth(0.8f), 0.5f, "a full dome: his bowed head is inside");
            float last = VeilCocoon.Girth(-1f);
            for (int i = 1; i <= 40; i++)
            {
                float h = -1f + 2f * i / 40f, g = VeilCocoon.Girth(h);
                Assert.That(g, Is.InRange(0f, 1f + 1e-5f));
                // one swell and no more: out to the broadest, then only in
                if (h > VeilCocoon.Broadest * 2f - 1f + 0.05f) Assert.LessOrEqual(g, last + 1e-5f, "at " + h);
                else if (h < VeilCocoon.Broadest * 2f - 1f) Assert.GreaterOrEqual(g, last - 1e-5f, "at " + h);
                last = g;
            }
        }

        [Test]
        public void TheCocoon_WindsFromTheFootUp_AndComesUndoneFromTheTopDown()
        {
            // nothing of the wash at first, all of it wound; coming undone, it sinks to nothing
            Assert.AreEqual(-1f, VeilCocoon.FillTop(0f, 0f), 1e-4f);
            Assert.AreEqual(1f, VeilCocoon.FillTop(1f, 0f), 1e-4f);
            Assert.AreEqual(-1f, VeilCocoon.FillTop(1f, 1f), 1e-4f);
            float last = -1f;
            for (int i = 0; i <= 20; i++) { float t = VeilCocoon.FillTop(i / 20f, 0f); Assert.GreaterOrEqual(t, last - 1e-5f); last = t; }
            // the wash comes up behind bands already laid before it, never ahead of them (there it showed: a dark sheet
            // with a hard edge): none of it until the lowest band has run its whole length, and at any moment a band
            // that starts where its edge is has run at least half its own
            Assert.AreEqual(-1f, VeilCocoon.FillTop(0.5f, 0f), 1e-4f);
            for (int i = 1; i <= 20; i++)
            {
                float wrap = i / 20f, top = VeilCocoon.FillTop(wrap, 0f);
                if (top > -1f && top < 1f) Assert.GreaterOrEqual(VeilCocoon.Wound(top - 0.3f, wrap), 0.99f, "at " + wrap);
            }
            // the low bands are wound before the high ones; wound, every band is whole
            Assert.Greater(VeilCocoon.Wound(-0.9f, 0.4f), VeilCocoon.Wound(0.5f, 0.4f));
            foreach (float from in new[] { -1f, -0.5f, 0f, 0.5f, 1f }) Assert.AreEqual(1f, VeilCocoon.Wound(from, 1f), 1e-4f, "from " + from);
            Assert.AreEqual(0f, VeilCocoon.Wound(0.5f, 0f), 1e-5f);
            // the top is drawn off before the foot; in the end all of it
            Assert.Greater(VeilCocoon.Drawn(0.9f, 0.4f), VeilCocoon.Drawn(-0.9f, 0.4f));
            foreach (float h in new[] { -1f, 0f, 1f }) { Assert.AreEqual(0f, VeilCocoon.Drawn(h, 0f), 1e-5f); Assert.AreEqual(1f, VeilCocoon.Drawn(h, 1f), 1e-5f); }
        }

        [Test]
        public void TheCocoonsBands_AreNotThereBeforeTheyAreWound_AndWholeOnceLaid()
        {
            // The mesh as it is drawn. Mathf.SmoothStep(a, b, t) eases from the value a to the value b - read as the
            // shaders' smoothstep it left every band standing whole and faint before it was wound (a ghost of the
            // whole cocoon as it began to form), and at under half its opacity once laid: he showed through it.
            Assert.AreEqual(0f, VeilCocoon.Edge(0.3f, 0.6f, 0.2f), 1e-5f);
            Assert.AreEqual(1f, VeilCocoon.Edge(0.3f, 0.6f, 0.7f), 1e-5f);
            Assert.AreEqual(0.5f, VeilCocoon.Edge(0.3f, 0.6f, 0.45f), 1e-4f);

            var material = new Material(Shader.Find("Sprites/Default"));
            var cocoon = new VeilCocoon(material);
            try
            {
                var feet = new Vector3(3f, 2f, 0f);
                float height = 2f * PlayerHealth.CocoonHalfHeight;
                void Lay(float wrap, float open, out int seen, out int solid, out float lowest, out float highest)
                {
                    cocoon.Update(PlayerHealth.CocoonLook(feet, 1, wrap, open, feet + Vector3.up), 0f);
                    seen = solid = 0; lowest = float.MaxValue; highest = float.MinValue;
                    if (!cocoon.Visible) return;
                    var at = cocoon.Mesh.vertices; var colour = cocoon.Mesh.colors;
                    for (int i = 0; i < at.Length; i++)
                    {
                        if (colour[i].a > 0.85f) solid++;
                        if (colour[i].a < 0.2f) continue;
                        seen++; lowest = Mathf.Min(lowest, at[i].y); highest = Mathf.Max(highest, at[i].y);
                    }
                }

                Lay(0.03f, 0f, out int seen, out int solid, out float lowest, out float highest);
                Assert.AreEqual(0, seen, "nothing of it stands before its first band is wound");

                Lay(0.3f, 0f, out seen, out solid, out lowest, out highest);
                Assert.Greater(seen, 0, "the first bands, at the foot");
                Assert.Less(lowest, feet.y + 0.15f * height);
                Assert.Less(highest, feet.y + 0.67f * height, "its upper third is not wound yet");

                int last = 0;
                for (int i = 1; i <= 10; i++)
                {
                    Lay(i / 10f, 0f, out seen, out solid, out lowest, out highest);
                    Assert.GreaterOrEqual(seen, last, "more of it with every turn, at " + i / 10f);
                    last = seen;
                }
                Assert.Less(lowest, feet.y + 0.1f * height, "wound, it stands from the ground");
                Assert.Greater(highest, feet.y + 0.9f * height, "to over his head");
                Assert.Greater(solid, seen / 2, "and its bands are whole, not a faint half of themselves: nothing of him shows through");

                Lay(1f, 1f, out seen, out solid, out lowest, out highest);
                Assert.AreEqual(0, seen, "undone, nothing of it is left");
                Assert.IsFalse(cocoon.Visible);
            }
            finally
            {
                cocoon.Destroy();
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void TheCocoonAskedFor_StandsOnTheGround_RoundHim_AndIsTheScarfUntilItOpens()
        {
            var feet = new Vector3(3f, 2f, 0f);
            var neck = feet + Vector3.up;
            var look = PlayerHealth.CocoonLook(feet, 1, 1f, 0f, neck);
            Assert.IsTrue(look.Shown);
            Assert.IsTrue(look.hidesScarf, "wound, it is the scarf");
            Assert.That(look.centre.y - look.halfHeight, Is.InRange(feet.y - 0.12f, feet.y + 0.02f), "it stands on the ground");
            Assert.Greater(look.centre.x, feet.x, "its middle is a little ahead of his feet, the way he faces");
            Assert.Less(PlayerHealth.CocoonLook(feet, -1, 1f, 0f, neck).centre.x, feet.x);
            // a man kneeling fits: his hips, his raised knee ahead, his foot behind, his bowed head
            Assert.IsTrue(VeilCocoon.Covers(look, feet + new Vector3(0f, 0.45f, 0f)));
            Assert.IsTrue(VeilCocoon.Covers(look, feet + new Vector3(0.42f, 0.5f, 0f)));
            Assert.IsTrue(VeilCocoon.Covers(look, feet + new Vector3(-0.3f, 0.1f, 0f)), "the foot tucked under him");
            Assert.IsTrue(VeilCocoon.Covers(look, feet + new Vector3(0.7f, 0.05f, 0f)), "the toes of the foot set ahead");
            Assert.IsTrue(VeilCocoon.Covers(look, feet + new Vector3(0.45f, 1f, 0f)), "his bowed head, his hair");
            Assert.IsTrue(VeilCocoon.Covers(look, feet + new Vector3(0.2f, 1.1f, 0f)));
            Assert.IsFalse(VeilCocoon.Covers(look, feet + new Vector3(0f, 1.6f, 0f)), "no taller than a kneeling man");
            // not yet wound it hides nothing; coming undone the scarf is drawn again and his head is out first
            Assert.IsFalse(PlayerHealth.CocoonLook(feet, 1, 0f, 0f, neck).Shown);
            var opening = PlayerHealth.CocoonLook(feet, 1, 1f, 0.5f, neck);
            Assert.IsFalse(opening.hidesScarf);
            Assert.IsFalse(VeilCocoon.Covers(opening, feet + new Vector3(0.2f, 1.1f, 0f)), "his head is out");
            Assert.IsFalse(PlayerHealth.CocoonLook(feet, 1, 1f, 1f, neck).Shown, "undone, it is gone");
            Assert.AreEqual(neck, opening.gather, "it goes into the scarf's knot at his neck");
        }

        [Test]
        public void TheShroudAskedFor_LiesOverHim_AndLiftsAway()
        {
            var hips = new Vector3(-2f, 0.2f, 0f);
            var look = PlayerHealth.ShroudLook(hips, 0f, 1f, 0f);
            Assert.IsTrue(look.Shown);
            Assert.Greater(look.halfWidth, look.halfHeight * 2.5f, "long and low: he lies");
            Assert.That(look.centre.y - look.halfHeight, Is.InRange(-0.12f, 0.02f), "it lies on the ground");
            Assert.IsTrue(VeilCocoon.Covers(look, new Vector3(-2.8f, 0.15f, 0f)), "his head");
            Assert.IsTrue(VeilCocoon.Covers(look, new Vector3(-1.2f, 0.15f, 0f)), "his feet");
            Assert.Greater(look.gather.y, 2.5f, "lifted, it goes up and away");
            // (his arms lie flung out towards the camera and away from it: at a kneeling man's depth they stuck out)
            Assert.Greater(look.depth, VeilCocoon.Depth + 0.3f, "deep enough for a man lying with his arms out");
            Assert.AreEqual(0f, PlayerHealth.CocoonLook(Vector3.zero, 1, 1f, 0f, Vector3.up).depth, "(the cocoon keeps its own)");
            // on his back his feet are out ahead of where he stood, on his face his head is
            Assert.Greater(PlayerHealth.LiesAheadOnHisBack, 0f);
            Assert.Less(PlayerHealth.LiesAheadOnHisFace, 0f);
            Assert.IsFalse(PlayerHealth.ShroudLook(hips, 0f, 0.1f, 0f).hidesScarf, "the scarf is still his while it begins");
            Assert.IsTrue(PlayerHealth.ShroudLook(hips, 0f, 0.6f, 0f).hidesScarf);
            Assert.IsFalse(PlayerHealth.ShroudLook(hips, 0f, 1f, 1f).Shown);
        }

        [Test]
        public void ADeath_IsNotALongWait()
        {
            // (it was 1.4 s of nothing: gone at the blow, back on his feet where he rested)
            Assert.That(PlayerHealth.DeathSeconds, Is.InRange(1.5f, 2.2f), "the fall, the shroud, the dark");
            Assert.That(PlayerHealth.RebirthSeconds, Is.InRange(1.3f, 2f), "the cocoon, the rise");
            Assert.Less(PlayerHealth.DeathSeconds + PlayerHealth.RebirthSeconds, 4f);
            Assert.That(PlayerHealth.RiseFrom, Is.InRange(0.4f, 0.8f), "he is seen kneeling as the bands come off him, then rises");
            Assert.Greater(PlayerHealth.FallLongest, PlayerHealth.FallTime);
            Assert.GreaterOrEqual(PlayerHealth.FallTime, HeroMocap.DownAfter, "he lies before the scarf winds over him");
            Assert.Greater(PlayerHealth.InTheCocoonAt, 0.9f, "he is in the cocoon only once it hides him");
        }

        /// <summary>The captured falls stand reeling for a second and more before they go down; played as
        /// <see cref="HeroMocap.DeathClipTime"/> has them, he lies on the ground by <see cref="HeroMocap.DownAfter"/> and
        /// stays lying - nothing of him left in the air (the fall on his face kicks a leg up behind him for a second).</summary>
        [Test]
        public void TheCapturedFalls_HaveHimLyingOnTheGround_ByTheTimeTheScarfComes()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CrimsonVeil/LevelKit/Prefabs/Player.prefab");
            Assert.IsNotNull(prefab);
            var go = Object.Instantiate(prefab);
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var model = go.GetComponentInChildren<HeroAnimator>(true).Model;
                var library = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroMocapLibrary>("Assets/_CrimsonVeil/Animations/Hero/HeroMocapLibrary.asset");
                Assert.IsNotNull(library);
                foreach (bool forward in new[] { false, true })
                {
                    string key = forward ? HeroMocap.DeathForward : HeroMocap.Death;
                    Assert.IsTrue(library.TryGet(key, out var entry), key);
                    Assert.IsNotNull(entry.clip, key);
                    Assert.Greater(entry.clip.length, HeroMocap.DeathClipTime(HeroMocap.DownAfter, forward) - 0.01f, key + ": the clip is that long");
                    // standing at the blow
                    entry.clip.SampleAnimation(model.gameObject, HeroMocap.DeathClipTime(0f, forward));
                    Assert.Greater(Top(model, out _), 1.4f, key + " starts on his feet");
                    // lying by then, and for as long as he lies there
                    for (float t = HeroMocap.DownAfter; t <= PlayerHealth.FallTime + PlayerHealth.ShroudTime + 0.01f; t += 0.05f)
                    {
                        entry.clip.SampleAnimation(model.gameObject, Mathf.Min(HeroMocap.DeathClipTime(t, forward), entry.clip.length));
                        float top = Top(model, out string which);
                        Assert.Less(top, 0.6f, $"{key} at {t:F2} s: {which} is {top:F2} m up");
                    }
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        static float Top(Transform model, out string which)
        {
            float top = -99f; which = "";
            foreach (var b in model.GetComponentsInChildren<Transform>(true))
            {
                if (b.GetComponent<Renderer>() != null) continue;
                float y = b.position.y - model.position.y;
                if (y > top) { top = y; which = b.name; }
            }
            return top;
        }

        [Test]
        public void Dead_TheFallIsPlayed_OnHisBackOrOnHisFace_AndKneelingNothingCaptured()
        {
            var s = new HeroState { grounded = true, maxSpeed = 8f, attackT = -1f, somersault = -1f };
            var c = HeroMocap.Context.Default; c.dead = true; c.sinceDeath = 0.4f;
            var pick = HeroMocap.Choose(s, c);
            Assert.AreEqual(HeroMocap.Death, pick.body.key);
            Assert.AreEqual(1f, pick.body.weight, 1e-5f);
            Assert.IsTrue(pick.body.bySeconds);
            Assert.AreEqual(HeroMocap.DeathClipTime(0.4f, false), pick.body.seconds, 1e-5f);
            Assert.IsTrue(pick.upper.IsNone);
            c.deathForward = true;
            pick = HeroMocap.Choose(s, c);
            Assert.AreEqual(HeroMocap.DeathForward, pick.body.key);
            Assert.AreEqual(HeroMocap.DeathClipTime(0.4f, true), pick.body.seconds, 1e-5f);
            // the clip only ever runs on
            Assert.Greater(HeroMocap.DeathClipTime(1f, false), HeroMocap.DeathClipTime(0.5f, false));
            Assert.Greater(HeroMocap.DeathClipTime(1f, true), HeroMocap.DeathClipTime(0.5f, true));
            // kneeling in the cocoon and rising out of it: the game's own pose, nothing captured over it - standing
            // still that long the idle would have come in over the kneel
            c = HeroMocap.Context.Default; c.kneel = 1f; c.stillTime = 5f; c.sinceRespawn = 0.2f;
            pick = HeroMocap.Choose(s, c);
            Assert.IsTrue(pick.body.IsNone); Assert.IsTrue(pick.upper.IsNone);
            c.kneel = 0.3f;
            Assert.IsTrue(HeroMocap.Choose(s, c).body.IsNone);
            // on his feet again the idle is back; he does not get up off his back any more
            c.kneel = 0f;
            Assert.AreEqual(HeroMocap.Idle, HeroMocap.Choose(s, c).body.key);
        }
    }
}
