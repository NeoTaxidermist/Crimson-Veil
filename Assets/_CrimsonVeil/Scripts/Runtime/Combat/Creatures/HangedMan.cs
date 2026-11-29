using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// A hanged man swinging on a crimson rope. He swings himself at a hero who comes near (contact hurts);
    /// blows to the body only push him. Cut the rope (arrow or any veil weapon) and he drops — his body stays,
    /// a solid weight to stand on or to load a puzzle with.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class HangedMan : CreatureBase
    {
        [SerializeField] float ropeLength = 3.2f;
        [SerializeField] float reach = 4.5f;
        [SerializeField] float pump = 0.9f;
        [SerializeField] float damping = 0.25f;

        public bool Fallen { get; private set; }

        /// <summary>He swings himself at the hero while the hero is within his reach.</summary>
        public override bool EngagedWithHero => !Fallen && !IsDead && HasTarget && Mathf.Abs(target.Position.x - pivot.x) < reach;
        public float Angle => angle;

        Vector3 pivot;
        float angle, omega, fallVelocity;
        Transform anchor;

        /// <summary>
        /// (v0.141) Hung from a moving point - the Ent's bough: the rope's top follows it. (v0.144, the user: "a oběšenci?
        /// to tam jen tak vlají?") A body on a tree is a dead weight: it sways heavily, a little only, and now and then
        /// jerks on the rope; the rope a thin cord, not a hawser.
        /// </summary>
        public void Hang(Transform from, float length, float floor = float.NaN)
        {
            anchor = from; ropeLength = length; floorY = floor;
            // (never asleep on their own: one asleep stood where it was made, off its bough - they are the tree's, 4 of them)
            Dormancy.Release(gameObject);
            pump = 0.3f; damping = 0.7f; maxAngle = 0.5f;
            angle = 0.08f;
            twitchIn = Random.Range(1.5f, 4f);
            var line = GetComponentInChildren<LineRenderer>();
            if (line != null) { line.startWidth = 0.035f; line.endWidth = 0.03f; }
        }
        float maxAngle = 1.2f, twitchIn, twitch, floorY = float.NaN;
        public Transform Anchor => anchor;

        /// <summary>(v0.141) His rope parted from above (the Ent shakes them off): he drops as if it were cut.</summary>
        public void CutDown()
        {
            if (Fallen) return;
            if (rope != null && !rope.IsCut) rope.ReceiveHit(new DamageInfo { amount = 1f, kind = DamageKind.Slash });
            if (!Fallen) Drop();
        }
        CreatureThread rope;
        Transform visual;
        bool landed;

        protected override void Awake()
        {
            maxHealth = 1f;
            contactDamage = 0.5f;
            base.Awake();
            var cap = GetComponent<CapsuleCollider>();
            cap.isTrigger = true;
            visual = CreatureParts.Find(transform, "Visual");
            // Built standing (feet at the root) for the editor; at runtime the root is his neck.
            cap.center = new Vector3(0f, -0.85f, 0f);
            if (visual != null) visual.localPosition = new Vector3(0f, -1.7f, 0f);
            rope = GetComponentInChildren<CreatureThread>();
            if (rope != null) rope.Cut += Drop;
            // The spawn point is where his feet hang; the rope is tied above.
            pivot = transform.position + Vector3.up * (ropeLength + 1.7f);
            angle = 0.25f;
        }

        protected override void Tick(float dt)
        {
            if (Fallen) { FallDown(dt); return; }

            if (anchor != null) pivot = new Vector3(anchor.position.x, anchor.position.y, transform.position.z);   // (in the play's plane)
            // Pendulum (small-angle-free), pumped towards the hero when he is near.
            float g = 9.81f;
            float alpha = HangedManLogic.Acceleration(angle, omega, ropeLength, g, damping);
            if (HasTarget)
            {
                float dx = target.Position.x - pivot.x;
                if (Mathf.Abs(dx) < reach && Mathf.Abs(angle) < 0.75f) alpha += HangedManLogic.Pump(angle, omega, dx) * pump;
            }
            omega += alpha * dt;
            angle += omega * dt;
            if (anchor != null)
            {
                twitchIn -= dt;
                if (twitchIn <= 0f)      // a jerk on the rope: the legs kick, the swing is shoved
                {
                    twitchIn = Random.Range(2.5f, 6f);
                    twitch = 1f;
                    omega += Random.Range(-0.5f, 0.5f);
                }
                twitch = Mathf.MoveTowards(twitch, 0f, dt * 2.5f);
            }
            angle = Mathf.Clamp(angle, -maxAngle, maxAngle);
            if (Mathf.Abs(angle) >= maxAngle) omega *= 0.5f;

            // (v0.145) On a moving bough the rope draws up as the bough bows (the Ent leans, turns, walks): his feet never
            // touch the floor - he knelt on it.
            float len = ropeLength;
            if (!float.IsNaN(floorY)) len = Mathf.Clamp(pivot.y - floorY - 2f, 0.3f, ropeLength);
            Vector3 neck = pivot + new Vector3(Mathf.Sin(angle), -Mathf.Cos(angle), 0f) * len;
            transform.position = neck; // the root is at his neck, so he swings from the noose
            transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            if (rope != null) rope.Set(pivot, neck);

            TouchDamage(neck + Vector3.down * 0.7f, 0.7f, contactDamage, new Vector2(Mathf.Sign(omega + 1e-4f) * 6f, 3f));
            // (the body turns a little on the rope)
            if (visual != null)
            {
                float jerk = twitch * twitch * Mathf.Sin(twitch * 40f);
                visual.localRotation = Quaternion.Euler(jerk * 10f, Mathf.Sin(Time.time * 0.5f) * 25f, jerk * 6f);
            }
        }

        /// <summary>Blows to the body don't hurt a dead man; they shove the swing.</summary>
        protected override bool AcceptHit(in DamageInfo info)
        {
            if (!Fallen) omega += Mathf.Clamp(info.knockback.x, -8f, 8f) * 0.18f;
            return false;
        }

        void Drop()
        {
            if (Fallen) return;
            Fallen = true;
            fallVelocity = 0f;
            // From now on the root is at his feet.
            transform.rotation = Quaternion.identity;
            transform.position += Vector3.down * 1.7f;
            if (visual != null) { visual.localPosition = Vector3.zero; visual.localRotation = Quaternion.identity; }
            CombatFx.Shake(0.15f);
        }

        BoxCollider corpse;

        void FallDown(float dt)
        {
            if (landed)
            {
                // Lying where the hero stands, the body stays passable until he steps out — never pins him.
                if (corpse != null && corpse.isTrigger && !OverlapsHero()) corpse.isTrigger = false;
                return;
            }
            var pos = transform.position;
            fallVelocity -= 25f * dt;
            // The body falls through the hero (it lands on the ground, not on his head).
            float g = SolidGroundBelow(pos + Vector3.up * 0.5f, 0.5f - fallVelocity * dt + 0.1f);
            if (!float.IsNaN(g) && pos.y + fallVelocity * dt <= g)
            {
                pos.y = g;
                landed = true;
                // The body becomes a solid lump: something to stand on or to weigh down a plate.
                var cap = GetComponent<CapsuleCollider>();
                cap.enabled = false;
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.3f, 0f);
                box.size = new Vector3(1.6f, 0.6f, 0.8f);
                corpse = box;
                transform.position = pos;
                Physics.SyncTransforms();
                box.isTrigger = OverlapsHero();
                if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, 90f);
                if (visual != null) visual.localPosition = new Vector3(0.85f, 0.2f, 0f); // lying across the box
                CombatFx.Burst(pos + Vector3.up * 0.3f, Vector2.up, CombatFx.Ink, 20, 3f);
                CombatFx.Shake(0.25f);
            }
            else pos.y += fallVelocity * dt;
            transform.position = pos;
        }

        /// <summary>Ground under <paramref name="from"/>, ignoring the hero, triggers and the body itself.</summary>
        float SolidGroundBelow(Vector3 from, float maxDistance)
        {
            float best = float.NaN;
            foreach (var hit in Physics.RaycastAll(from, Vector3.down, maxDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider is CharacterController || hit.collider.GetComponentInParent<CrimsonVeil.Player.PlayerController>() != null) continue;
                if (float.IsNaN(best) || hit.point.y > best) best = hit.point.y;
            }
            return best;
        }

        /// <summary>Does the lying body overlap the hero?</summary>
        bool OverlapsHero()
        {
            if (corpse == null) return false;
            var b = corpse.bounds;
            foreach (var c in Physics.OverlapBox(b.center, b.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (c is CharacterController || c.GetComponentInParent<CrimsonVeil.Player.PlayerController>() != null) return true;
            return false;
        }

        public static void BuildVisual(Transform root, Material ink, Material accent, Material ropeMaterial)
        {
            // Hangs from the noose: the root is the neck, the body below it.
            var v = CreatureParts.Group(root, "Visual", Vector3.zero); // standing in the editor; hung from the neck at runtime
            CreatureParts.Part(v, PrimitiveType.Capsule, "Body", new Vector3(0f, 1.05f, 0f), new Vector3(0.42f, 0.5f, 0.32f), ink);
            CreatureParts.Part(v, PrimitiveType.Sphere, "Head", new Vector3(0.08f, 1.68f, 0f), new Vector3(0.3f, 0.34f, 0.3f), ink, new Vector3(0f, 0f, -28f));
            CreatureParts.Part(v, PrimitiveType.Capsule, "ArmL", new Vector3(0.2f, 1.0f, -0.05f), new Vector3(0.1f, 0.38f, 0.1f), ink, new Vector3(0f, 0f, 6f));
            CreatureParts.Part(v, PrimitiveType.Capsule, "ArmR", new Vector3(-0.2f, 1.0f, 0.05f), new Vector3(0.1f, 0.38f, 0.1f), ink, new Vector3(0f, 0f, -4f));
            CreatureParts.Part(v, PrimitiveType.Capsule, "LegL", new Vector3(0.08f, 0.36f, 0f), new Vector3(0.13f, 0.38f, 0.13f), ink, new Vector3(0f, 0f, 3f));
            CreatureParts.Part(v, PrimitiveType.Capsule, "LegR", new Vector3(-0.08f, 0.38f, 0f), new Vector3(0.13f, 0.38f, 0.13f), ink, new Vector3(0f, 0f, -5f));
            CreatureParts.Part(v, PrimitiveType.Cylinder, "Noose", new Vector3(0f, 1.52f, 0f), new Vector3(0.26f, 0.03f, 0.26f), accent);
            BuildRope(root, ropeMaterial);
        }

        /// <summary>The cuttable crimson rope (works with any visual, e.g. the Blender model).</summary>
        public static void BuildRope(Transform root, Material ropeMaterial)
        {
            var rope = new GameObject("Rope");
            rope.transform.SetParent(root, false);
            rope.AddComponent<CapsuleCollider>();
            var thread = rope.AddComponent<CreatureThread>();
            thread.Bind(CreatureParts.Line(root, "RopeLine", ropeMaterial, 0.06f, 10));
        }
    }

    /// <summary>Hanged man pendulum, engine independent.</summary>
    public static class HangedManLogic
    {
        /// <summary>Angular acceleration of a damped pendulum.</summary>
        public static float Acceleration(float angle, float omega, float length, float g, float damping)
            => -(g / Mathf.Max(0.1f, length)) * Mathf.Sin(angle) - damping * omega;

        /// <summary>
        /// Pumping like a child on a swing, but towards the hero: push in the direction of motion while the swing
        /// heads his way, so each pass reaches further towards <paramref name="dxToHero"/>.
        /// </summary>
        public static float Pump(float angle, float omega, float dxToHero)
        {
            float towards = Mathf.Sign(dxToHero);
            return Mathf.Sign(omega) == towards ? towards : 0f;
        }
    }
}
