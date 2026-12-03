using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// Rules of casting weapons like spells: what each costs of the scarf's strength, how long a weapon
    /// lingers for a follow-up blow, the parry window, the cast transformation speed.
    /// </summary>
    public static class VeilCasting
    {
        /// <summary>Seconds a cast weapon keeps its shape after the blow — another press continues the combo.</summary>
        public const float Linger = 0.25f;
        /// <summary>Melting back into cloth once a weapon is let go: quick, so the scarf is back at once.</summary>
        public const float MeltTime = 0.16f;
        /// <summary>Hardening / morph time of a cast: the transformation *is* the wind-up, so it must be quick.</summary>
        public const float CastTransformTime = 0.12f;
        public const float CastMorphTime = 0.14f;
        /// <summary>Raising the shield this long before a blow lands parries it.</summary>
        public const float ParryWindow = 0.2f;
        /// <summary>The spear thrust turned straight down (pogo), degrees.</summary>
        public const float DownThrustTilt = -82f;
        /// <summary>Furthest the bow aims up or down, degrees.</summary>
        public const float BowAimRange = 55f;

        /// <summary>Fraction of the scarf's strength a cast costs. The sword — the hero's own blade — is free.</summary>
        public static float Cost(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Whip: return 0.15f;
                case VeilForm.Spear: return 0.25f;
                case VeilForm.Shield: return 0.2f;
                case VeilForm.Bow: return 0.3f;
                default: return 0f;
            }
        }

        /// <summary>
        /// The least of the scarf (its share) a cast needs: a stub one can see. With that much there any weapon can be
        /// cast - it takes what it costs, or all that is left. (Each weapon needing its whole cost, a scarf a quarter
        /// long threw the whip but not the bow, with nothing to tell which: "the bow sometimes does not shoot".)
        /// </summary>
        public const float MinToCast = 0.1f;

        /// <summary>Seconds after a blow before the next can begin: the body recovers from the swing.</summary>
        public static float Recovery(VeilForm form)
        {
            switch (form)
            {
                // (all a little quicker since v0.196, the user: "všechny útoky rychleji" - 0.12/0.16/0.2/0.22 until then)
                case VeilForm.Sword: return 0.1f;
                case VeilForm.Shield: return 0.12f;
                case VeilForm.Whip: return 0.14f;
                case VeilForm.Spear: return 0.14f;
                // (the shot has its own follow-through, the last half of its second: with 0.22 s more on top a bow
                // pressed every 1.2 s fell ever later behind the presses until one came too early and was lost, v0.194)
                case VeilForm.Bow: return 0.08f;
                default: return 0f;
            }
        }

        /// <summary>Strength drained per second while the shield is held up or the scarf glides.</summary>
        public const float ShieldHoldDrain = 0.18f;
        public const float GlideDrain = 0.3f;
    }

    /// <summary>
    /// The scarf's strength (0..1): its length. Casting spends it — the scarf visibly shortens — and it
    /// grows back after a breath; landing blows feeds it. At full length it can take one hit for the hero,
    /// after which it is torn short and must grow back.
    /// </summary>
    public sealed class VeilCharge
    {
        public float Value { get; private set; } = 1f;
        public float RegrowDelay = 0.6f;
        public float RegrowPerSecond = 0.38f;
        public float HitRefund = 0.08f;
        float sinceSpend = 99f;

        public bool IsFull => Value >= 0.999f;

        /// <summary>How long the scarf is against its first length (bought longer at an altar, v0.110): every cost and
        /// drain takes that much less of it.</summary>
        public float Capacity = 1f;
        float Scaled(float cost) => cost / Mathf.Max(0.1f, Capacity);

        public bool CanAfford(float cost) => Value + 1e-4f >= Scaled(cost);

        /// <summary>Can a weapon costing <paramref name="cost"/> be cast: there is a stub of scarf to make it of
        /// (<see cref="VeilCasting.MinToCast"/>), or all it costs if that is less. The sword is always there.</summary>
        public bool CanCast(float cost) => cost <= 0f || Value + 1e-4f >= Mathf.Min(Scaled(cost), VeilCasting.MinToCast);

        /// <summary>Casts: takes the weapon's cost of the scarf, or all that is left of it. False (and nothing taken)
        /// when there is not even a stub.</summary>
        public bool TryCast(float cost)
        {
            if (!CanCast(cost)) return false;
            if (cost <= 0f) return true;
            Value = Mathf.Max(0f, Value - Scaled(cost));
            sinceSpend = 0f;
            return true;
        }

        public bool TrySpend(float cost)
        {
            if (cost <= 0f) return true;
            if (!CanAfford(cost)) return false;
            Value = Mathf.Max(0f, Value - cost);
            sinceSpend = 0f;
            return true;
        }

        /// <summary>Continuous drain (shield held, gliding). Returns false once empty.</summary>
        public bool Drain(float perSecond, float dt)
        {
            if (Value <= 0f) return false;
            Value = Mathf.Max(0f, Value - Scaled(perSecond) * dt);
            sinceSpend = 0f;
            return Value > 0f;
        }

        public void Refund(float amount) => Value = Mathf.Min(1f, Value + amount);

        /// <summary>A blow landed: the veil feeds on it.</summary>
        public void OnHitLanded() => Refund(HitRefund);

        /// <summary>The full-length scarf takes a hit instead of the hero, and is torn short.</summary>
        public bool TryAbsorbHit()
        {
            if (!IsFull) return false;
            Value = 0f;
            sinceSpend = -0.6f; // torn: it takes a little longer before it starts growing back
            return true;
        }

        public void Tick(float dt)
        {
            sinceSpend += dt;
            if (sinceSpend >= RegrowDelay) Value = Mathf.Min(1f, Value + RegrowPerSecond * dt);
        }

        public void Restore() { Value = 1f; sinceSpend = 99f; }
    }
}
