using System.Collections;
using CrimsonVeil.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CrimsonVeil.Tests
{
    /// <summary>Wall slide / wall jump / ledge climb against real colliders.</summary>
    [Category("Motor")]
    public class TraversalPlayTests
    {
        GameObject root, player;
        ScriptedInput input;
        PlayerController controller;

        GameObject Box(Vector3 center, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.transform.SetParent(root.transform);
            b.transform.position = center;
            b.transform.localScale = size;
            return b;
        }

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("TraversalLevel");
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 4f));       // floor
            Box(new Vector3(4.5f, 2.3f, 0f), new Vector3(2f, 4.6f, 4f));     // ledge, top at y=4.6 (above a plain jump)
            Box(new Vector3(-6f, 6f, 0f), new Vector3(1f, 12f, 4f));         // tall wall on the left

            player = new GameObject("TestPlayer");
            player.SetActive(false);
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.28f; cc.center = new Vector3(0f, 0.9f, 0f);
            input = player.AddComponent<ScriptedInput>();
            controller = player.AddComponent<PlayerController>();
            player.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(player);
            Object.Destroy(root);
        }

        static IEnumerator Wait(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return null;
        }

        [UnityTest]
        public IEnumerator HangingFromALedge_TheHandsAreOnTheLip_NotInTheAir()
        {
            yield return Wait(0.3f);
            input.moveX = 1f;
            yield return Wait(0.25f);
            input.jump = true;
            input.jumpHeld = true;
            float end = Time.time + 1.2f;
            while (Time.time < end && controller.Motor.State != MotorState.LedgeHang) yield return null;
            Assert.AreEqual(MotorState.LedgeHang, controller.Motor.State, "grabbed the ledge");
            // the ledge box's near face is at x = 3.5, its top at 4.6
            Assert.AreEqual(3.5f, controller.LipPoint.x, 0.02f, "the lip measured on the ledge (not on the hero's own collider)");
            Assert.AreEqual(4.6f, controller.LipPoint.y, 0.02f);
            float reach = controller.LipPoint.x - player.transform.position.x;
            Assert.That(reach, Is.InRange(0.25f, 0.4f), "hanging just behind the lip, within the arms' reach");
            input.jumpHeld = false;
        }

        [UnityTest]
        public IEnumerator JumpAtLedge_GrabsAndClimbsOnTop()
        {
            yield return Wait(0.3f);
            input.moveX = 1f;
            yield return Wait(0.25f);
            input.jump = true;
            input.jumpHeld = true;
            bool grabbed = false;
            float end = Time.time + 1.2f;
            while (Time.time < end)
            {
                if (controller.Motor.State == MotorState.LedgeHang || controller.Motor.State == MotorState.Climbing) grabbed = true;
                if (controller.Motor.State == MotorState.LedgeHang) input.jump = true; // climb up
                if (controller.Motor.State == MotorState.Climbing) input.moveX = 0f;   // don't run off the far side
                yield return null;
            }
            input.moveX = 0f;
            input.jumpHeld = false;
            yield return Wait(0.4f);
            Assert.IsTrue(grabbed, "the ledge is higher than a jump, so it must be grabbed");
            Assert.Greater(player.transform.position.y, 4.5f, "standing on top of the ledge");
            Assert.Greater(player.transform.position.x, 3.5f);
        }

        [UnityTest]
        public IEnumerator Shaft_CanBeClimbedByAlternatingWallJumps()
        {
            // Second wall 3.2 m to the right of the tall left wall: a shaft like the one in the level.
            Box(new Vector3(-2.3f, 6f, 0f), new Vector3(1f, 12f, 4f));
            player.transform.position = new Vector3(-4f, 0.05f, 0f);
            controller.Teleport(new Vector3(-4f, 0.05f, 0f));
            yield return Wait(0.2f);

            int dir = -1;
            input.moveX = dir;
            input.jump = true; input.jumpHeld = true;
            float maxY = 0f;
            float end = Time.time + 5f;
            while (Time.time < end)
            {
                var m = controller.Motor;
                if (m.State == MotorState.WallSlide && m.AttachSide == dir)
                {
                    dir = -dir;           // kick off and steer to the other wall
                    input.jump = true;
                    input.moveX = dir;
                }
                maxY = Mathf.Max(maxY, player.transform.position.y);
                yield return null;
            }
            Assert.Greater(maxY, 7f, "a 3.2 m shaft must be climbable");
        }

        /// <summary>
        /// (v0.215.6, the user: walking upright in under a wall hanging over the floor "dojde jakoby ke kratkemu
        /// zaskubu") A wall hanging 2 m over the floor, 7 cm over the head of the game's capsule: run in under it, he
        /// never stops at its lower edge. The controller lifted the capsule by its step offset (0.3 m) to try a step and
        /// put it into that edge: at full run he stood still against it for ten frames.
        /// </summary>
        [UnityTest]
        public IEnumerator RunningUnderAWallHangingJustOverHisHead_HeNeverStopsAtItsEdge()
        {
            var cc = player.GetComponent<CharacterController>();
            cc.height = 1.9f; cc.center = new Vector3(0f, 0.95f, 0f);   // (the game's hero)
            Box(new Vector3(-3f, 2f + 2f, 0f), new Vector3(1f, 4f, 4f));   // -3.5 .. -2.5, from 2 m over the floor up
            controller.Teleport(new Vector3(0f, 0.05f, 0f));
            yield return Wait(0.3f);
            input.moveX = -1f;
            int stalled = 0;
            float lastX = player.transform.position.x;
            float end = Time.time + 1.2f;
            while (Time.time < end && player.transform.position.x > -4.6f)
            {
                yield return null;
                float x = player.transform.position.x;
                // once at full run, near the wall and under it: every frame a good part of the run's step
                if (x < -1.5f && lastX - x < 0.4f * controller.Motor.Velocity.x * -Time.deltaTime) stalled++;
                lastX = x;
            }
            input.moveX = 0f;
            Assert.Less(player.transform.position.x, -4.5f, "he went through under the wall");
            Assert.AreEqual(0, stalled, "and never stood against its lower edge on the way");
        }

        [UnityTest]
        public IEnumerator WallJump_GainsHeightOnTallWall()
        {
            yield return Wait(0.3f);
            input.moveX = -1f;
            yield return Wait(0.6f);
            input.jump = true; input.jumpHeld = true;
            yield return Wait(0.45f);
            // Now airborne against the wall: kick off it.
            float startY = player.transform.position.y;
            input.jump = true;
            yield return Wait(0.05f);
            Assert.Greater(controller.Motor.Velocity.x, 0f, "pushed away from the left wall");
            Assert.Greater(controller.Motor.Velocity.y, 0f);
            float maxY = startY;
            float end = Time.time + 0.5f;
            while (Time.time < end) { maxY = Mathf.Max(maxY, player.transform.position.y); yield return null; }
            Assert.Greater(maxY, startY + 1f);
        }
    }
}
