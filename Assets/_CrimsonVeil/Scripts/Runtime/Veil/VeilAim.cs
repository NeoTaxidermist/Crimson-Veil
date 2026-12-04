using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// Aiming without a mouse, the same on a keyboard and a gamepad: the direction keys / stick give one of eight
    /// directions, and a gentle aim assist turns the blow onto the target in a narrow cone around it. Angles are
    /// in degrees relative to the hero's facing: 0 ahead, +90 straight up, -90 straight down.
    /// </summary>
    public static class VeilAim
    {
        /// <summary>Half-angle (degrees) of the cone in which the aim assist finds a target.</summary>
        public const float AssistCone = 22f;

        /// <summary>
        /// The cone of the sword's, spear's and whip's assist: a hair, so a blow goes where it was aimed (the user: "pořád
        /// mi nepřijde pohyb totožný a predikovatelný" - turned 22 degrees onto whatever stood near the line, the same
        /// press struck differently from blow to blow). The bow keeps <see cref="AssistCone"/>.
        /// </summary>
        public const float MeleeAssistCone = 6f;

        /// <summary>The assist cone of a weapon.</summary>
        public static float ConeOf(VeilForm form) => form == VeilForm.Bow ? AssistCone : MeleeAssistCone;

        /// <summary>
        /// The aimed direction from the inputs. The sword, spear and whip: up is straight up, ahead is level and, in
        /// the air, down is straight under the feet - whether he runs or not (a run turned "up" into a slant ahead and
        /// "down" in a leap into a slant: the same key struck two ways, the user: "pořád mi nepřijde pohyb totožný a
        /// predikovatelný. Hlavně v pohybu. A při míření, například nahoru"). The bow, aimed, still takes the slants
        /// from the run. On the ground "down" means low and ahead for the bow and whip, and a level blow for the sword
        /// and spear (a cut into the floor is no use). Crouched, "down" is the crouch itself: the blow goes level, low
        /// along the ground from the low body (see <see cref="LowBlow"/>).
        /// </summary>
        public static float Direction(float moveX, float aimY, bool airborne, VeilForm form, bool crouched = false)
        {
            if (crouched && !airborne) return 0f;
            bool moving = form == VeilForm.Bow && Mathf.Abs(moveX) > 0.3f;
            if (aimY > 0.5f) return moving ? 45f : 90f;
            if (aimY < -0.5f)
            {
                if (airborne) return moving ? -45f : -90f;
                return form == VeilForm.Bow || form == VeilForm.Whip ? -45f : 0f;
            }
            return 0f;
        }

        /// <summary>
        /// A blow struck from the crouch (on the ground, crouched, not sliding) is a low blow: he stays down and it
        /// sweeps low over the floor - the ankles, things on the ground, a tunnel's height.
        /// </summary>
        public static bool LowBlow(bool grounded, bool crouching, bool sliding) => grounded && crouching && !sliding;

        /// <summary>Seconds after leaving the crouch in which up + a blow is still a rising strike out of it.</summary>
        public const float RiseWindow = 0.4f;

        /// <summary>
        /// A rising strike: just up out of the crouch (within <see cref="RiseWindow"/>), on the ground, up held, a
        /// sword, spear or whip - the blow carries the hero up into the air with it.
        /// </summary>
        public static bool RisingStrike(bool grounded, float sinceCrouched, float aimY, VeilForm form)
            => grounded && sinceCrouched <= RiseWindow && aimY > 0.5f
               && (form == VeilForm.Sword || form == VeilForm.Spear || form == VeilForm.Whip);

        /// <summary>Furthest a weapon can be aimed up / down (degrees). The shield is a ring round the body: not aimed.</summary>
        public static float Limit(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Sword:
                case VeilForm.Spear:
                case VeilForm.Whip:
                case VeilForm.Bow: return 90f;
                default: return 0f;
            }
        }

        /// <summary>How far a weapon's aim assist looks for a target (m).</summary>
        public static float Reach(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Sword: return 2.6f;
                case VeilForm.Spear: return 3.2f;
                case VeilForm.Whip: return 4.6f;
                case VeilForm.Bow: return 14f;
                default: return 0f;
            }
        }

        /// <summary>
        /// Aim assist: the target nearest to the aimed direction (within <paramref name="cone"/>, within reach,
        /// in front of the hero), the closer the better; the blow turns onto it. No target: the aim as given.
        /// <paramref name="targets"/> are world positions, <paramref name="origin"/> where the blow starts.
        /// </summary>
        public static float Assist(float angle, Vector2 origin, int facing, IReadOnlyList<Vector2> targets, float reach, float limit, float cone = AssistCone)
        {
            if (targets == null || targets.Count == 0 || reach <= 0f) return angle;
            float best = float.MaxValue, bestAngle = angle;
            for (int i = 0; i < targets.Count; i++)
            {
                Vector2 d = targets[i] - origin;
                float dist = d.magnitude;
                if (dist < 1e-3f || dist > reach) continue;
                if (d.x * facing < -0.2f) continue; // behind the hero
                float a = Mathf.Atan2(d.y, Mathf.Abs(d.x)) * Mathf.Rad2Deg;
                float off = Mathf.Abs(Mathf.DeltaAngle(angle, a));
                if (off > cone) continue;
                float score = off / cone + dist / reach; // on the line first, then near
                if (score < best) { best = score; bestAngle = a; }
            }
            return Mathf.Clamp(bestAngle, -limit, limit);
        }
    }
}
