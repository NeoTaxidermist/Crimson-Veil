using System;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    public enum DamageKind
    {
        Slash,
        Pierce,
        Bash,
        Arrow,
        Contact,
        /// <summary>The whip's lash: wraps around and pulls (e.g. tears a shield away).</summary>
        Lash,
        /// <summary>A crushing blow (the Butcher's chop, v0.117): no shield holds it nor turns it - it must be dodged.</summary>
        Crush,
        /// <summary>Poison eating in (the Plague Doctor's pools, v0.120): no shield holds it off - step out of it.</summary>
        Poison,
        /// <summary>The Reaper's last reap (v0.148): the sand ran out - no shield holds it and the scarf cannot take it.</summary>
        Doom,
    }

    /// <summary>A boss: the HUD shows his name and his life at the top while he fights the hero (v0.120).</summary>
    public interface IBoss
    {
        string BossName { get; }
        HealthModel Health { get; }
        bool IsDead { get; }
        bool EngagedWithHero { get; }
        /// <summary>Shares of his life where a new phase of the fight begins (drawn as hooks on the bar).</summary>
        float[] PhaseMarks { get; }
        /// <summary>1 at first, then each phase begun.</summary>
        int Phase { get; }
    }

    /// <summary>Struck by blades, flown through by arrows (a cloud of miasma, v0.120).</summary>
    public interface IArrowTransparent { }

    public struct DamageInfo
    {
        public float amount;
        /// <summary>Velocity (m/s) to push the receiver with.</summary>
        public Vector2 knockback;
        public Vector3 point;
        public DamageKind kind;
        public GameObject source;
        /// <summary>The finisher of a chain: it throws the receiver up along <see cref="knockback"/> and floors it (a
        /// foe that can fall lies a moment before it rises).</summary>
        public bool floors;
    }

    /// <summary>Anything the veil, arrows or enemies can hit.</summary>
    public interface IDamageable
    {
        /// <summary>Returns true when the hit registered (not blocked/invulnerable/dead).</summary>
        bool ReceiveHit(in DamageInfo info);
    }

    /// <summary>Things that can be knocked off-balance (e.g. an enemy whose strike hits a shield).</summary>
    public interface IStaggerable
    {
        void Stagger();
    }

    /// <summary>
    /// A hit was stopped by a shield (ReceiveHit said no because it was blocked, not because the target was out of
    /// reach of harm): the one who struck learns of it and recoils. (Until v0.109 the hero's blow on a monk's shield
    /// went on through it as through smoke - a few sparks, nothing else.)
    /// </summary>
    public static class Deflection
    {
        /// <summary>The blocker, and the hit it stopped (its <see cref="DamageInfo.source"/> is who struck).</summary>
        public static event Action<GameObject, DamageInfo> Blocked;

        public static void Report(GameObject blocker, in DamageInfo info) => Blocked?.Invoke(blocker, info);
    }

    /// <summary>Hit points with invulnerability frames. Engine independent.</summary>
    public sealed class HealthModel
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public float InvulnerableTime { get; set; }
        public bool IsDead => Current <= 0f;
        public bool IsInvulnerable => invulnerableTimer > 0f;
        public float Fraction => Max > 0f ? Current / Max : 0f;

        public event Action<DamageInfo> Damaged;
        public event Action Died;

        float invulnerableTimer;

        public HealthModel(float max, float invulnerableTime = 0f)
        {
            Max = Mathf.Max(0.01f, max);
            Current = Max;
            InvulnerableTime = invulnerableTime;
        }

        /// <summary>The most it can hold becomes <paramref name="max"/> (what it holds now is kept, at most the new most).</summary>
        public void SetMax(float max)
        {
            Max = Mathf.Max(0.01f, max);
            Current = Mathf.Min(Current, Max);
        }

        /// <summary>A moment of grace (e.g. after the scarf took a hit for the hero).</summary>
        public void GrantInvulnerability(float seconds) => invulnerableTimer = Mathf.Max(invulnerableTimer, seconds);

        public bool TryDamage(in DamageInfo info)
        {
            if (IsDead || IsInvulnerable || info.amount <= 0f) return false;
            Current = Mathf.Max(0f, Current - info.amount);
            invulnerableTimer = InvulnerableTime;
            Damaged?.Invoke(info);
            if (IsDead) Died?.Invoke();
            return true;
        }

        /// <summary>Dead at once, whatever grace it had (a fall out of the level, v0.254.0).</summary>
        public void Kill()
        {
            if (IsDead) return;
            var info = new DamageInfo { amount = Current };
            Current = 0f;
            Damaged?.Invoke(info);
            Died?.Invoke();
        }

        public void Tick(float dt) => invulnerableTimer = Mathf.Max(0f, invulnerableTimer - dt);

        public void Heal(float amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(Max, Current + Mathf.Max(0f, amount));
        }

        public void Restore()
        {
            Current = Max;
            invulnerableTimer = 0f;
        }
    }
}
