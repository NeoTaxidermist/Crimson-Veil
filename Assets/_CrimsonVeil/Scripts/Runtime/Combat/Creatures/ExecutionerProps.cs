using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Executioner's sentence (v0.138): a crimson ring on the floor under the hero that follows him for a while,
    /// then locks where he stands (it flares and rings); a moment later a phantom blade falls on that spot from above.
    /// Whoever is still there when it lands is struck (a <see cref="DamageKind.Crush"/> blow: no shield holds it).
    /// </summary>
    public sealed class SentenceMark : MonoBehaviour
    {
        public const float Radius = 0.75f, FallFrom = 7f, FallTime = 0.16f, HitHalfWidth = 0.8f, HitHeight = 1.7f, Linger = 0.5f;
        static readonly List<SentenceMark> all = new List<SentenceMark>();
        public static IReadOnlyList<SentenceMark> All => all;

        public bool Locked { get; private set; }
        public bool Fallen { get; private set; }
        public bool Struck { get; private set; }
        public float X => x;

        float follow, lockTime, damage, offset, age, x, floorY, lockedAt = -1f, fellAt = -1f;
        GameObject thrower;
        LineRenderer ring, beam;
        Transform blade;

        /// <summary>Passes a sentence on the hero: the mark follows him <paramref name="followTime"/> s (offset along x by
        /// <paramref name="offsetX"/>), locks, and <paramref name="lockTime"/> s later the blade falls.</summary>
        public static SentenceMark Pass(float followTime, float lockTime, float damage, GameObject thrower, Material crimson, float offsetX = 0f)
        {
            var t = CombatTarget.Find();
            if (!t.IsValid) return null;
            var go = new GameObject("SentenceMark");
            var m = go.AddComponent<SentenceMark>();
            m.follow = followTime; m.lockTime = lockTime; m.damage = damage; m.thrower = thrower; m.offset = offsetX;
            m.x = t.Position.x + offsetX;
            m.floorY = Floor(m.x, t.Position.y + 1f, t.Position.y);
            m.ring = Line(go, "Ring", 0.05f, 33, crimson, true);
            m.beam = Line(go, "Beam", 0.03f, 2, crimson, false);
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(b.GetComponent<Collider>());
            b.name = "PhantomBlade";
            b.transform.SetParent(go.transform, false);
            b.transform.localScale = new Vector3(1.5f, 0.9f, 0.05f);   // (a broad blade, edge down)
            var r = b.GetComponent<Renderer>();
            if (crimson != null) r.sharedMaterial = crimson;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.SetActive(false);
            m.blade = b.transform;
            m.Place();
            CombatFx.Telegraph(new Vector3(m.x, m.floorY + 0.3f, 0f));
            return m;
        }

        static LineRenderer Line(GameObject on, string name, float width, int count, Material mat, bool loop)
        {
            var g = new GameObject(name);
            g.transform.SetParent(on.transform, false);
            var l = g.AddComponent<LineRenderer>();
            l.positionCount = count;
            l.widthMultiplier = width;
            l.useWorldSpace = true;
            l.loop = loop;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            if (mat != null) l.sharedMaterial = mat;
            return l;
        }

        /// <summary>The floor under x (solid, not the hero nor a creature), or <paramref name="fallback"/>.</summary>
        static float Floor(float x, float fromY, float fallback)
        {
            float best = float.MaxValue, y = fallback;
            foreach (var h in Physics.RaycastAll(new Vector3(x, fromY, 0f), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                if (CreatureMotion.IsObstacle(h.collider, null) && h.distance < best) { best = h.distance; y = h.point.y; }
            return y;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            if (!Locked)
            {
                var t = CombatTarget.Find();
                if (t.IsValid)
                {
                    x = Mathf.MoveTowards(x, t.Position.x + offset, 9f * dt);
                    floorY = Floor(x, t.Position.y + 1f, floorY);
                }
                if (age >= follow)
                {
                    Locked = true; lockedAt = age;
                    GameSound.Play(Cue.SentenceToll);
                    CombatFx.Burst(new Vector3(x, floorY + 0.1f, 0f), Vector2.up, CombatFx.Crimson, 16, 3f);
                }
            }
            else if (!Fallen)
            {
                float u = (age - lockedAt) / lockTime;
                if (u >= 1f - FallTime / Mathf.Max(lockTime, 0.01f)) blade.gameObject.SetActive(true);
                if (age - lockedAt >= lockTime) Land();
            }
            else if (age - fellAt > Linger) { Destroy(gameObject); return; }
            Place();
        }

        void Land()
        {
            Fallen = true; fellAt = age;
            CombatFx.Shake(0.45f);
            CombatFx.Burst(new Vector3(x, floorY + 0.05f, 0f), Vector2.up, CombatFx.Ink, 30, 5f);
            GameSound.Play(Cue.PhantomBlade);
            var t = CombatTarget.Find();
            HitZones.Rect(new Vector3(x - HitHalfWidth, floorY - 0.5f, 0f), new Vector3(x + HitHalfWidth, floorY + HitHeight, 0f), HitZones.Foe);
            if (t.IsValid && t.IsAlive && Mathf.Abs(t.Position.x - x) < HitHalfWidth && t.Position.y < floorY + HitHeight && t.Position.y > floorY - 0.5f)
            {
                Struck = true;
                t.Damageable.ReceiveHit(new DamageInfo { amount = damage, knockback = new Vector2(Mathf.Sign(t.Position.x - x + 0.01f) * 6f, 8f),
                                                         point = new Vector3(x, floorY + 0.8f, 0f), kind = DamageKind.Crush, source = thrower });
            }
        }

        void Place()
        {
            // the ring flat on the floor (an ellipse: the floor seen at a slant), brighter and wider once locked
            float r = Radius * (Locked ? 1f : 0.85f + 0.1f * Mathf.Sin(age * 10f));
            ring.widthMultiplier = Locked ? 0.09f : 0.05f;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = 2f * Mathf.PI * i / (ring.positionCount - 1);
                ring.SetPosition(i, new Vector3(x + Mathf.Cos(a) * r, floorY + 0.04f, Mathf.Sin(a) * r * 0.5f));
            }
            beam.enabled = Locked && !Fallen;
            beam.SetPosition(0, new Vector3(x, floorY + 0.05f, 0f));
            beam.SetPosition(1, new Vector3(x, floorY + FallFrom, 0f));
            if (blade != null && blade.gameObject.activeSelf)
            {
                float u = Fallen ? 1f : Mathf.Clamp01(1f - (lockTime - (age - lockedAt)) / FallTime);
                blade.position = new Vector3(x, Mathf.Lerp(floorY + FallFrom, floorY + 0.45f, u * u), 0f);
                blade.rotation = Quaternion.Euler(0f, 0f, 0f);
            }
        }
    }
}
