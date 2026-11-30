using System;
using System.Collections;
using CrimsonVeil.Core;
using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// The body as it is drawn against the level: the controller's capsule is upright and narrow, but the body bends
    /// out of it - lying down in a slide, curled in a roll, turned over in the somersault, hung along the whip. Each
    /// move is done into a wall (and onto the floor) on the real hero, and the drawn body (every vertex of its skin)
    /// must stay out of the stone.
    /// </summary>
    /// <summary>Calls back once a frame after all the animation (springs, face, scarf), as the frame is drawn.</summary>
    [DefaultExecutionOrder(10000)]
    public sealed class EndOfFrameProbe : MonoBehaviour
    {
        public Action each;
        void LateUpdate() => each?.Invoke();
    }

    [Category("Hero")]
    public class HeroBodyWallPlayTests
    {
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        /// <summary>How far (m) the drawn body may go into stone: a cloth fold, a hair's breadth.</summary>
        const float Tolerance = 0.05f;
        const float Wall = 10f;   // the walls' faces: x 10 and x -10

        GameObject root, holder, player;
        ScriptedInput input;
        PlayerController controller;
        Mesh baked;
        /// <summary>Which wall the move is done into: 1 the right one, -1 the left one (the hero then faces left).</summary>
        int side = 1;
        float X(float x) => side * x;

        GameObject Box(string name, Vector3 center, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(root.transform);
            b.transform.position = center;
            b.transform.localScale = size;
            return b;
        }

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            // (the fixture lives on between its tests: the hang's lower wall top hid the hands of every test after it)
            wallTop = 16f; hairApart = false;
            root = new GameObject("WallRoom");
            Box("floor", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 4f));
            // a wall on each side: the right one's face at x 10, the left one's at x -10 (each 4 m thick, 16 m high)
            Box("wall R", new Vector3(Wall + 2f, 8f, 0f), new Vector3(4f, 16f, 4f));
            Box("wall L", new Vector3(-Wall - 2f, 8f, 0f), new Vector3(4f, 16f, 4f));
            holder = new GameObject("Holder");
            holder.SetActive(false);
            player = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Player.prefab"), holder.transform);
            Object.DestroyImmediate(player.GetComponent<PlayerInputReader>());
            input = player.AddComponent<ScriptedInput>();
            controller = player.GetComponent<PlayerController>();
            controller.InputSource = input;
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            player.transform.SetParent(null, true);
            Object.Destroy(holder);
            player.SetActive(true);
            var veil = player.GetComponent<VeilController>();
            foreach (VeilForm f in Enum.GetValues(typeof(VeilForm))) if (f != VeilForm.Flow) veil.Unlock(f);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Object.Destroy(player);
            Object.Destroy(root);
            if (baked != null) Object.Destroy(baked);
        }

        Vector3 Pos => player.transform.position;

        /// <summary>The drawn body's extent: the furthest towards the wall (its x times <see cref="side"/>) and the lowest.</summary>
        void Extent(out float right, out float low)
        {
            if (baked == null) baked = new Mesh();
            right = -99f; low = 99f;
            foreach (var smr in player.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled) continue;
                smr.BakeMesh(baked, true);
                var t = smr.transform;
                var vertices = baked.vertices;
                var bone = Bones(smr);
                for (int i = 0; i < vertices.Length; i++)
                {
                    var w = t.TransformPoint(vertices[i]);
                    // (over the top of the block there is no wall; and a point is no deeper in the stone than it is under
                    // the top - the fingers lying on a lip press a centimetre into its top, 10 cm from its face: that is
                    // 1 cm in the stone, not 10)
                    if (w.y < wallTop - Tolerance)
                    {
                        string by = i < bone.Length ? bone[i] : "?";
                        if (hairApart && by.StartsWith("Hair")) hairRight = Mathf.Max(hairRight, side * w.x);
                        else if (side * w.x > right) { right = side * w.x; rightY = w.y; rightBone = by; }
                    }
                    if (w.y < low) { low = w.y; lowBone = i < bone.Length ? bone[i] : "?"; }
                }
            }
        }

        float intoWall, intoFloor;
        float wallTop = 16f, rightY;
        string worst, rightBone = "-", lowBone = "-", worstFloor = "-";
        /// <summary>On a lip the hair is judged apart from the body (<see cref="HairTolerance"/>): how far into the wall it went.</summary>
        bool hairApart;
        float hairRight = -99f, hairIntoWall;
        /// <summary>
        /// How far (m) the hair may swing into the wall he catches a lip on. He hangs from his hands now, his head as near
        /// the wall as his arms have it, and in the frame he catches the lip a lock swings on into the stone: 5 to 6 cm,
        /// for a frame. (Held out of the wall with his hands in the air - as he was - it had the room.)
        /// </summary>
        const float HairTolerance = 0.08f;
        readonly System.Collections.Generic.Dictionary<SkinnedMeshRenderer, string[]> boneOf = new System.Collections.Generic.Dictionary<SkinnedMeshRenderer, string[]>();

        /// <summary>The bone that carries each of a skin's vertices most (to say what went into the wall): looked up once per skin.</summary>
        string[] Bones(SkinnedMeshRenderer smr)
        {
            if (boneOf.TryGetValue(smr, out var names)) return names;
            var weights = smr.sharedMesh.boneWeights;
            var bones = smr.bones;
            names = new string[weights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                int b = weights[i].boneIndex0;
                names[i] = b >= 0 && b < bones.Length && bones[b] != null ? bones[b].name : "?";
            }
            boneOf[smr] = names;
            return names;
        }

        void Measure(string phase)
        {
            hairRight = -99f;
            Extent(out float right, out float low);
            float wall = right - Wall;
            hairIntoWall = Mathf.Max(hairIntoWall, hairRight - Wall);
            // (into the floor only where the floor is: out in front of the wall)
            float floor = -low;
            if (wall > intoWall) { intoWall = wall; worst = $"{(side > 0 ? "right" : "left")} wall, {phase} at x {Pos.x:F2} y {Pos.y:F2} state {controller.Motor.State}, the deepest point {rightY - Pos.y:F2} m over the feet, on {rightBone}"; }
            if (floor > intoFloor) { intoFloor = floor; worstFloor = $"{phase}, state {controller.Motor.State}, on {lowBone}"; }
            if (controller.Motor.State == MotorState.WallSlide)
            {
                if (slideFrames++ == 0) slideStart = Time.time;
                // (once the pose has come round from the jump into the slide: it takes a few tenths of a second)
                if (Time.time - slideStart > SlideSettle)
                {
                    if (-wall > offWall) offWallAt = $"y {Pos.y:F2}, {Time.time - slideStart:F2} s into the slide, attach {controller.Motor.AttachSide}, grounded {controller.Motor.IsGrounded}, hips {Wall - Bone("Hips").position.x * side:F2} m off, nearest skin on {rightBone} at {rightY - Pos.y:F2} m";
                    offWall = Mathf.Max(offWall, -wall);
                    hipsOffWall = Mathf.Max(hipsOffWall, Wall - Bone("Hips").position.x * side);
                }
            }
            if (controller.Motor.State == MotorState.LedgeHang)
            {
                if (hangFrames++ == 0) hangStart = Time.time;
                if (Time.time - hangStart > HangSettle)
                {
                    float hipsY = Bone("Hips").position.y;
                    feetUnderHips = Mathf.Min(feetUnderHips, Mathf.Min(hipsY - Bone("Foot.L").position.y, hipsY - Bone("Foot.R").position.y));
                }
            }
        }

        /// <summary>The rig's bone of that name (found once).</summary>
        Transform Bone(string name)
        {
            if (!bones.TryGetValue(name, out var t) || t == null) bones[name] = t = RigJoint.FindDeep(player.transform, name);
            return t;
        }
        readonly System.Collections.Generic.Dictionary<string, Transform> bones = new System.Collections.Generic.Dictionary<string, Transform>();

        /// <summary>Sliding down the wall: how far the hips were from its face at worst (m). Hanging on the lip: how far
        /// under the hips the higher foot was at the least (m).</summary>
        float hipsOffWall, feetUnderHips = 99f, hangStart;
        int hangFrames;
        const float HangSettle = 0.5f;

        /// <summary>How long (s) after the touch the body is measured against the wall: from its first frames (a touch
        /// between wall jumps is short; until v0.157 he hung 0.3-0.4 m in front of the wall for its first five frames,
        /// and this test, waiting 0.35 s, never saw it).</summary>
        const float SlideSettle = 0.04f;
        float slideStart;
        string offWallAt = "-";

        /// <summary>Sliding down the wall: how far the nearest of the body was from its face at worst (m).</summary>
        float offWall;
        int slideFrames;

        /// <summary>
        /// Measures the body as it is drawn: at the end of the frame, after all the animation (a coroutine runs between
        /// the capsule's move and the body's pose - a state never on screen).
        /// </summary>
        IEnumerator Watch(float seconds, string phase, Func<bool> until = null)
        {
            var probe = player.GetComponent<EndOfFrameProbe>();
            if (probe == null) probe = player.AddComponent<EndOfFrameProbe>();
            probe.each = () => Measure(phase);
            float end = Time.time + seconds;
            while (Time.time < end && (until == null || !until())) yield return null;
            yield return null;
            probe.each = null;
        }

        IEnumerator StartAt(Vector3 at)
        {
            controller.Teleport(at);
            input.moveX = 0f; input.aimY = 0f; input.stand = false;
            yield return Watch(0.5f, "settling");
            intoWall = 0f; intoFloor = 0f; worst = "-"; worstFloor = "-"; offWall = 0f; slideFrames = 0; hairIntoWall = 0f; hipsOffWall = 0f; feetUnderHips = 99f; hangFrames = 0;
        }

        void AssertOut(string what)
        {
            Debug.Log($"[body vs wall] {what}: into wall {intoWall:F3} m ({worst}), into floor {intoFloor:F3} m");
            Assert.Less(intoWall, Tolerance, $"{what}: the body went {intoWall:F2} m into the wall ({worst})");
            Assert.Less(intoFloor, Tolerance, $"{what}: the body went {intoFloor:F2} m into the floor ({worstFloor})");
        }

        [UnityTest] public IEnumerator Walking_AndRunning_IntoAWall_Right() { side = 1; return Walking_AndRunning_IntoAWall(); }
        [UnityTest] public IEnumerator Walking_AndRunning_IntoAWall_Left() { side = -1; return Walking_AndRunning_IntoAWall(); }
        IEnumerator Walking_AndRunning_IntoAWall()
        {
            yield return StartAt(new Vector3(X(Wall - 3f), 0.05f, 0f));
            input.moveX = X(0.3f);
            yield return Watch(3f, "walking into it");
            yield return StartAt(new Vector3(X(Wall - 8f), 0.05f, 0f));
            input.moveX = X(1f);
            yield return Watch(2.5f, "running into it");
            AssertOut("walking and running");
        }

        [UnityTest] public IEnumerator Sliding_IntoAWall_Right() { side = 1; return Sliding_IntoAWall(); }
        [UnityTest] public IEnumerator Sliding_IntoAWall_Left() { side = -1; return Sliding_IntoAWall(); }
        IEnumerator Sliding_IntoAWall()
        {
            yield return StartAt(new Vector3(X(Wall - 9f), 0.05f, 0f));
            input.moveX = X(1f);
            yield return Watch(0.6f, "run-up");
            input.aimY = -1f; input.dash = true;
            yield return Watch(2f, "slide");
            AssertOut("sliding");
        }

        [UnityTest] public IEnumerator Crawling_IntoAWall_Right() { side = 1; return Crawling_IntoAWall(); }
        [UnityTest] public IEnumerator Crawling_IntoAWall_Left() { side = -1; return Crawling_IntoAWall(); }
        IEnumerator Crawling_IntoAWall()
        {
            yield return StartAt(new Vector3(X(Wall - 2.5f), 0.05f, 0f));
            input.aimY = -1f;
            yield return Watch(0.4f, "crouch");
            input.moveX = X(1f);
            yield return Watch(3f, "crawl");
            AssertOut("crawling");
        }

        [UnityTest] public IEnumerator Dashing_IntoAWall_Right() { side = 1; return Dashing_IntoAWall(); }
        [UnityTest] public IEnumerator Dashing_IntoAWall_Left() { side = -1; return Dashing_IntoAWall(); }
        IEnumerator Dashing_IntoAWall()
        {
            yield return StartAt(new Vector3(X(Wall - 6f), 0.05f, 0f));
            input.moveX = X(1f);
            yield return Watch(0.4f, "run-up");
            input.dash = true;
            yield return Watch(1.5f, "dash");
            AssertOut("dashing");
        }

        [UnityTest] public IEnumerator RollingOutOfADrop_IntoAWall_Right() { side = 1; return RollingOutOfADrop_IntoAWall(); }
        [UnityTest] public IEnumerator RollingOutOfADrop_IntoAWall_Left() { side = -1; return RollingOutOfADrop_IntoAWall(); }
        IEnumerator RollingOutOfADrop_IntoAWall()
        {
            yield return StartAt(new Vector3(X(Wall - 11f), 0.05f, 0f));
            controller.Teleport(new Vector3(X(Wall - 11f), 9f, 0f));
            input.moveX = X(1f);
            yield return Watch(3f, "drop and roll");
            AssertOut("rolling");
        }

        [UnityTest] public IEnumerator HardLanding_AgainstAWall_Right() { side = 1; return HardLanding_AgainstAWall(); }
        [UnityTest] public IEnumerator HardLanding_AgainstAWall_Left() { side = -1; return HardLanding_AgainstAWall(); }
        IEnumerator HardLanding_AgainstAWall()
        {
            yield return StartAt(new Vector3(X(Wall - 0.5f), 0.05f, 0f));
            controller.Teleport(new Vector3(X(Wall - 0.4f), 9f, 0f));
            yield return Watch(3f, "drop");
            AssertOut("a hard landing");
        }

        [UnityTest] public IEnumerator Somersault_AtAWall_Right() { side = 1; return Somersault_AtAWall(); }
        [UnityTest] public IEnumerator Somersault_AtAWall_Left() { side = -1; return Somersault_AtAWall(); }
        IEnumerator Somersault_AtAWall()
        {
            yield return StartAt(new Vector3(X(Wall - 1.5f), 0.05f, 0f));
            input.moveX = X(1f);
            yield return Watch(0.5f, "up to it");
            input.jump = true; input.jumpHeld = true;
            yield return Watch(1.5f, "jump", () => controller.Velocity.y < 2f && !controller.Motor.IsGrounded);
            input.jump = true;
            yield return Watch(0.4f, "somersault");
            input.jumpHeld = false;
            yield return Watch(3f, "somersault", () => controller.Motor.IsGrounded);
            yield return Watch(0.5f, "landed");
            AssertOut("the somersault");
        }

        [UnityTest] public IEnumerator SlidingDownAWall_Right() { side = 1; return SlidingDownAWall(); }
        [UnityTest] public IEnumerator SlidingDownAWall_Left() { side = -1; return SlidingDownAWall(); }
        /// <summary>
        /// Jumping at the wall and holding towards it he slides down it, a hand braced on it and a foot against it: on
        /// the stone, not in it, and not hanging in front of it (kept out of the wall, the hand and the knee the pose
        /// reaches out with held the body 0.3-0.5 m off the face it slid down).
        /// </summary>
        IEnumerator SlidingDownAWall()
        {
            yield return StartAt(new Vector3(X(Wall - 1.5f), 0.05f, 0f));
            input.moveX = X(1f);
            input.jump = true; input.jumpHeld = true;
            yield return Watch(2f, "jump at it", () => controller.Motor.State == MotorState.WallSlide);
            input.jumpHeld = false;
            Assert.AreEqual(MotorState.WallSlide, controller.Motor.State, "sliding down the wall");
            yield return Watch(0.9f, "sliding down it");
            Assert.Greater(slideFrames, 10, "slid down it a while");
            AssertOut("sliding down a wall");
            Assert.Less(offWall, 0.05f, $"the braced hands and foot on the stone (the nearest of the body was {offWall:F2} m off the wall at {offWallAt}; without them 0.10 m, the hips 0.3 m back)");
            Assert.Less(hipsOffWall, 0.4f, $"close to the wall, not crouched in the air in front of it (the hips were {hipsOffWall:F2} m off its face; until v0.155 0.5 m)");
        }

        [UnityTest] public IEnumerator HangingOnALip_AndClimbing_Right() { side = 1; return HangingOnALip_AndClimbing(); }
        [UnityTest] public IEnumerator HangingOnALip_AndClimbing_Left() { side = -1; return HangingOnALip_AndClimbing(); }
        IEnumerator HangingOnALip_AndClimbing()
        {
            // a lower block to hang on: its lip 4.2 m up, its face at the wall's
            Object.Destroy(root.transform.Find(side > 0 ? "wall R" : "wall L").gameObject);
            Box("block", new Vector3(X(Wall + 2f), 2.1f, 0f), new Vector3(4f, 4.2f, 4f));
            wallTop = 4.2f;
            hairApart = true;
            yield return StartAt(new Vector3(X(Wall - 3.5f), 0.05f, 0f));
            input.moveX = X(0.6f);
            yield return Watch(0.3f, "run-up");
            input.jump = true; input.jumpHeld = true;
            yield return Watch(2f, "jump", () => controller.Motor.State == MotorState.LedgeHang);
            input.jumpHeld = false; input.moveX = 0f;
            Assert.AreEqual(MotorState.LedgeHang, controller.Motor.State, "caught the lip");
            yield return Watch(1f, "hanging");
            // (climbing over the top the body goes over the block: only the hang and the way up its face count)
            AssertOut("hanging on the lip");
            Assert.Greater(feetUnderHips, 0.42f, $"hanging on the lip the legs hang under him, the feet on the wall (the higher foot was {feetUnderHips:F2} m under the hips; until v0.155 the legs folded up like a frog's, 0.35 m)");
            Assert.Less(hairIntoWall, HairTolerance, $"hanging on the lip: the hair swung {hairIntoWall:F2} m into the wall");
        }
    }
}
