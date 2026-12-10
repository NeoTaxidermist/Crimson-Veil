using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// A side of meat hanging on its chain in the Butcher's arena (v0.118): where he goes to feed when his life runs
    /// low (gluttony, Dante's third circle). Each one feeds him <see cref="Meat"/>; struck <see cref="CutHits"/> times
    /// the chain parts and it falls - spoiled, he cannot feed from it. (v0.146: in a file of its own name - placed in a
    /// scene by the editor, in ButcherProps.cs its script reference could not be saved and the meat was gone in the game.)
    /// </summary>
    public sealed class ButcherCarcass : MonoBehaviour, IDamageable
    {
        public const float Meat = 5f, Hang = 4.1f;
        public const int CutHits = 3;
        static readonly List<ButcherCarcass> all = new List<ButcherCarcass>();
        public static IReadOnlyList<ButcherCarcass> All => all;

        public float Left { get; private set; } = Meat;
        public bool IsCut { get; private set; }
        public bool CanFeed => !IsCut && Left > 0.05f;
        int hits;
        float fall, top, eatPulse;
        LineRenderer chain;
        Transform visual;
        Vector3 rest, baseScale = Vector3.one;

        void Awake()
        {
            top = transform.position.y + Hang;
            if (!TryGetComponent<BoxCollider>(out var box)) box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, -1.05f, 0f);
            box.size = new Vector3(0.8f, 1.6f, 0.8f);
            chain = gameObject.AddComponent<LineRenderer>();
            chain.positionCount = 2;
            chain.widthMultiplier = 0.045f;
            chain.useWorldSpace = true;
            chain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rest = transform.position;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Start()
        {
            // the meat itself: the Butcher's model holds it (one carcass made in Blender, cloned here)
            var b = Butcher.Active;
            var template = b != null ? b.CarcassTemplate : null;
            if (template != null && visual == null)
            {
                var v = Instantiate(template.gameObject, transform);
                v.SetActive(true);
                v.transform.localScale = template.lossyScale;
                v.transform.localPosition = Vector3.zero;
                v.transform.localRotation = Quaternion.identity;
                FallingHook.HangDown(v.transform);
                FallingHook.Vary(v.transform, rest.x + 101.3f);   // (v0.241.1; not as the wave's meat let down in front of it)
                visual = v.transform;
                baseScale = v.transform.localScale;
                if (b.InkMaterial != null) chain.sharedMaterial = b.InkMaterial;
            }
        }

        /// <summary>He tears at it: up to <paramref name="want"/> of its meat (what it had left).</summary>
        public float Eat(float want)
        {
            if (!CanFeed) return 0f;
            float got = Mathf.Min(want, Left);
            Left -= got;
            eatPulse = 1f;
            if (visual != null) visual.localScale = baseScale * Mathf.Lerp(0.45f, 1f, Left / Meat);
            return got;
        }

        public bool ReceiveHit(in DamageInfo info)
        {
            if (IsCut) return false;
            hits++;
            CombatFx.Burst(info.point, info.knockback.normalized, CombatFx.Crimson, 12, 3f);
            HitFlash.Flash(gameObject, HitFlash.Pale, HitFlash.FoeSeconds);
            if (hits >= CutHits)
            {
                IsCut = true;
                GameSound.Play(Cue.BossChain);
                GetComponent<Collider>().enabled = false;
            }
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var p = transform.position;
            if (IsCut)
            {
                // the chain parted: it drops to the floor and lies there, spoiled
                float g = float.NaN;
                if (Physics.Raycast(p + Vector3.up * 0.2f, Vector3.down, out var hit, 30f, ~0, QueryTriggerInteraction.Ignore)) g = hit.point.y;
                if (float.IsNaN(g) || p.y - 0.6f > g) { fall -= 25f * dt; p.y += fall * dt; transform.position = p; }
                else transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, 0f, 90f), 360f * dt);
                chain.enabled = false;
                return;
            }
            // it sways on its chain, jerked as he tears at it
            eatPulse = Mathf.MoveTowards(eatPulse, 0f, dt * 2f);
            float sway = Mathf.Sin(Time.time * 1.3f + rest.x) * 3f + Mathf.Sin(Time.time * 14f) * 6f * eatPulse;
            transform.rotation = Quaternion.Euler(0f, 0f, sway);
            chain.SetPosition(0, new Vector3(p.x, top, p.z));
            chain.SetPosition(1, p);
        }
    }
}
