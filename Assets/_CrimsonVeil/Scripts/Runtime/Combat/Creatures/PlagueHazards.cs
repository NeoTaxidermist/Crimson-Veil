using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// (v0.239.0) The bosses' waves painted like the hero's scarf - in deep and light strokes - out of whatever material the
    /// boss's own crimson is: on the silhouette shader its texture and its plain lighting (the own-colours check) are turned
    /// off, so a hazard built of plain shapes never shows as a dark lump. One of each kind for each material.
    /// </summary>
    public static class HazardPaint
    {
        static readonly Dictionary<Material, Material> bloods = new Dictionary<Material, Material>(), inks = new Dictionary<Material, Material>();
        static readonly Dictionary<Material, Material> steels = new Dictionary<Material, Material>(), woods = new Dictionary<Material, Material>();

        /// <summary>(v0.243.0) Grey steel with pale strokes (the Executioner's guillotine blades).</summary>
        public static Material Steel(Material crimson)
            => Painted(crimson, steels, "Steel", new Color(0.44f, 0.44f, 0.46f, 1f), new Color(0.37f, 0.37f, 0.39f, 1f), new Color(0.6f, 0.6f, 0.62f, 1f));

        /// <summary>(v0.243.0) Dark weathered wood (the Executioner's stakes).</summary>
        public static Material Wood(Material crimson)
            => Painted(crimson, woods, "Wood", new Color(0.17f, 0.15f, 0.14f, 1f), new Color(0.05f, 0.045f, 0.04f, 1f), new Color(0.38f, 0.34f, 0.31f, 1f));

        /// <summary>(v0.245.0) The Ent's bark as the ink draws it: smooth charcoal, a little darker in its furrows (its roots
        /// and boughs).</summary>
        public static Material Bark(Material crimson)
            // (v0.247.0) in its own colours (TrueColours, temporary) the grey of its own limbs, not the ink's charcoal
            => TrueColours.On ? Painted(crimson, trueBarks, "BarkTrue", new Color(0.34f, 0.33f, 0.32f, 1f), new Color(0.15f, 0.145f, 0.14f, 1f), new Color(0.5f, 0.49f, 0.47f, 1f))
                : Painted(crimson, barks, "Bark", new Color(0.21f, 0.205f, 0.2f, 1f), new Color(0.1f, 0.095f, 0.09f, 1f), new Color(0.3f, 0.29f, 0.28f, 1f));

        /// <summary>(v0.247.0) Its bark on what stands up (its roots): the furrows run up along them, as on its own trunk.
        /// On <see cref="Bark"/> the strokes lie level - right for a bough that lies, bands round a root that stands.</summary>
        public static Material RootBark(Material crimson)
            => TrueColours.On ? Painted(crimson, trueRootBarks, "RootBarkTrue", new Color(0.34f, 0.33f, 0.32f, 1f), new Color(0.15f, 0.145f, 0.14f, 1f), new Color(0.5f, 0.49f, 0.47f, 1f), true)
                : Painted(crimson, rootBarks, "RootBark", new Color(0.21f, 0.205f, 0.2f, 1f), new Color(0.1f, 0.095f, 0.09f, 1f), new Color(0.3f, 0.29f, 0.28f, 1f), true);
        static readonly Dictionary<Material, Material> rootBarks = new Dictionary<Material, Material>(), trueRootBarks = new Dictionary<Material, Material>();

        /// <summary>(v0.245.0) The Ent's leaves as the ink draws them: (v0.247.0) near black as its own crown's, a breath of crimson in their strokes - their edges are the crimson.</summary>
        public static Material Leaf(Material crimson)
            // (in its own colours the dull rust-red of its crown's)
            => TrueColours.On ? Painted(crimson, trueLeaves, "LeafTrue", new Color(0.47f, 0.22f, 0.18f, 1f), new Color(0.3f, 0.12f, 0.1f, 1f), new Color(0.6f, 0.33f, 0.27f, 1f))
                : Painted(crimson, leaves, "Leaf", new Color(0.085f, 0.06f, 0.06f, 1f), new Color(0.02f, 0.014f, 0.014f, 1f), new Color(0.26f, 0.09f, 0.08f, 1f));

        /// <summary>(v0.247.0) The fold at a leaf's edge that the ink draws crimson; in its own colours it is the leaf's.</summary>
        public static Material LeafFold(Material crimson) => TrueColours.On ? Leaf(crimson) : Blood(crimson);
        static readonly Dictionary<Material, Material> barks = new Dictionary<Material, Material>(), leaves = new Dictionary<Material, Material>();
        static readonly Dictionary<Material, Material> trueBarks = new Dictionary<Material, Material>(), trueLeaves = new Dictionary<Material, Material>();

        /// <summary>(v0.248.0) Old bone (the Reaper's hands up out of the floor): pale against the dark, its strokes along
        /// it; in its own colours (TrueColours, temporary) the ivory of his own skull and hands.</summary>
        public static Material Bone(Material crimson)
            => TrueColours.On ? Painted(crimson, trueBones, "BoneTrue", new Color(0.74f, 0.7f, 0.6f, 1f), new Color(0.6f, 0.56f, 0.47f, 1f), new Color(0.86f, 0.83f, 0.74f, 1f), true)
                : Painted(crimson, bones, "Bone", new Color(0.5f, 0.49f, 0.47f, 1f), new Color(0.37f, 0.36f, 0.34f, 1f), new Color(0.66f, 0.65f, 0.62f, 1f), true);

        /// <summary>(v0.248.0) A gravestone (the Reaper's falling stones): dark slate with paler strokes; in its own
        /// colours weathered grey.</summary>
        public static Material Stone(Material crimson)
            => TrueColours.On ? Painted(crimson, trueStones, "StoneTrue", new Color(0.4f, 0.4f, 0.39f, 1f), new Color(0.22f, 0.22f, 0.22f, 1f), new Color(0.56f, 0.56f, 0.54f, 1f))
                : Painted(crimson, stones, "Stone", new Color(0.19f, 0.19f, 0.2f, 1f), new Color(0.07f, 0.07f, 0.075f, 1f), new Color(0.34f, 0.34f, 0.36f, 1f));
        static readonly Dictionary<Material, Material> bones = new Dictionary<Material, Material>(), trueBones = new Dictionary<Material, Material>();
        static readonly Dictionary<Material, Material> stones = new Dictionary<Material, Material>(), trueStones = new Dictionary<Material, Material>();

        /// <summary>Crimson blood (the Butcher's geysers, a plague's eyes and seeping floor).</summary>
        public static Material Blood(Material crimson)
            => Painted(crimson, bloods, "Blood", new Color(0.62f, 0.02f, 0.03f, 1f), new Color(0.26f, 0.01f, 0.015f, 1f), new Color(0.9f, 0.1f, 0.08f, 1f));

        /// <summary>Black ink with grey strokes (a plague's rats).</summary>
        public static Material Ink(Material crimson)
            => Painted(crimson, inks, "Ink", new Color(0.07f, 0.065f, 0.07f, 1f), new Color(0.015f, 0.012f, 0.015f, 1f), new Color(0.26f, 0.24f, 0.25f, 1f));

        /// <summary><paramref name="along"/>: its strokes run along what stands up, fine and side by side - bark's furrows
        /// (v0.247.0; the others' run round it in broad bands, as on the scarf).</summary>
        static Material Painted(Material source, Dictionary<Material, Material> made, string name, Color colour, Color deep, Color light, bool along = false)
        {
            if (source == null) return null;
            if (made.TryGetValue(source, out var m) && m != null) return m;
            // (v0.247.0) what was painted for a material that is gone - a hall left behind, its materials unloaded - goes
            // with it; kept, each visit to a boss left a few more behind for good
            List<Material> gone = null;
            foreach (var kv in made)
                if (kv.Key == null)
                {
                    (gone ?? (gone = new List<Material>())).Add(kv.Key);
                    if (kv.Value != null) { if (Application.isPlaying) Object.Destroy(kv.Value); else Object.DestroyImmediate(kv.Value); }
                }
            if (gone != null) foreach (var k in gone) made.Remove(k);
            m = new Material(source) { name = name };
            if (m.HasProperty("_InkStreaks"))
            {
                m.DisableKeyword("_ALBEDO_ON");
                m.SetFloat("_AlbedoMix", 0f);
                m.SetFloat("_FormShade", 0f);
                m.SetFloat("_FormLift", 0f);
                m.SetFloat("_RimLight", 0f);
                m.SetFloat("_FootShade", 0f);
                m.SetFloat("_EdgeLight", 0.12f);
                m.SetFloat("_HitFlash", 0f);
                m.SetColor("_BaseColor", colour);
                m.SetFloat("_InkStreaks", 1f);
                m.SetColor("_StreakDeep", deep);
                m.SetColor("_StreakLight", light);
                if (m.HasProperty("_StreakAlong")) m.SetFloat("_StreakAlong", along ? 1f : 0f);
                m.SetFloat("_Cull", 0f);
            }
            else if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
            made[source] = m;
            return m;
        }
    }

    /// <summary>
    /// (v0.239.0, the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd.")
    /// A pack of the Plague Doctor's rats: they pour out from under his coat (<see cref="ArenaWaves.Warning"/> s, squirming at
    /// his feet), then run along the floor to the wall quicker than the hero runs, low - <see cref="Height"/> - and bite
    /// whoever stands in their way. Jumped over or dashed through; no shield holds off the plague.
    /// </summary>
    public sealed class RatRun : MonoBehaviour
    {
        public const float Speed = 8.5f, HalfLength = 0.85f, Height = 0.45f, Damage = 0.5f;
        public const int Count = 5;
        static readonly List<RatRun> all = new List<RatRun>();
        public static IReadOnlyList<RatRun> All => all;

        /// <summary>The middle of the pack.</summary>
        public float X => x;
        public int Dir => dir;
        public bool Running { get; private set; }
        public bool Struck { get; private set; }

        float x, endX, floorY, z, age, delay;
        int dir;
        bool shown;
        GameObject thrower;
        Transform[] rats;
        RatGait[] gaits;
        Vector3[] offs;
        float[] phases;

        /// <summary>The rats of the pack (its model's, moved by their bones, or plain shapes).</summary>
        public Transform[] Rats => rats;

        /// <summary>A pack let loose at <paramref name="fromX"/> running to <paramref name="toX"/> (a rat model to copy -
        /// the doctor's <c>PlagueRat</c>, moved by its <see cref="RatGait"/> - or none: plain shapes).</summary>
        public static RatRun Loose(float fromX, float toX, float floorY, float delay, GameObject thrower, Material crimson, Transform template = null)
        {
            var go = new GameObject("RatRun");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            go.transform.position = new Vector3(fromX, floorY, z);
            var r = go.AddComponent<RatRun>();
            r.x = fromX; r.endX = toX; r.dir = toX >= fromX ? 1 : -1; r.floorY = floorY; r.z = z; r.delay = delay; r.thrower = thrower;
            var ink = HazardPaint.Ink(crimson);
            var eyes = HazardPaint.Blood(crimson);
            r.rats = new Transform[Count];
            r.gaits = new RatGait[Count];
            r.offs = new Vector3[Count];
            r.phases = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                Transform rat;
                if (template != null)
                {
                    rat = Instantiate(template.gameObject, go.transform).transform;
                    rat.gameObject.SetActive(true);
                }
                else rat = BuildRat(go.transform, ink, eyes);
                rat.name = "Rat" + i;
                rat.localRotation = Quaternion.Euler(0f, r.dir > 0 ? 0f : 180f, 0f);
                rat.localScale *= 0.88f + 0.06f * (i % 4);   // (each its own size)
                rat.gameObject.SetActive(false);
                r.rats[i] = rat;
                r.gaits[i] = rat.GetComponent<RatGait>();
                if (r.gaits[i] != null) r.gaits[i].Clock = i * 0.37f + Mathf.Abs(fromX) * 0.13f;   // (each its own stride)
                // strung out along the pack, each its own, in front of whoever let them loose (not behind his boots)
                float f = Count > 1 ? i / (Count - 1f) : 0.5f;
                r.offs[i] = new Vector3((f * 2f - 1f) * (HalfLength - 0.22f), 0f, -0.24f + (i % 2 == 0 ? -0.06f : 0.06f));
                r.phases[i] = i * 1.7f + fromX;
            }
            return r;
        }

        /// <summary>A rat of plain shapes, nose along +x, about 0.45 m long without its tail.</summary>
        static Transform BuildRat(Transform parent, Material ink, Material eyes)
        {
            var root = CreatureParts.Group(parent, "Rat", Vector3.zero);
            CreatureParts.Part(root, PrimitiveType.Sphere, "Body", new Vector3(-0.02f, 0.12f, 0f), new Vector3(0.34f, 0.17f, 0.16f), ink);
            CreatureParts.Part(root, PrimitiveType.Sphere, "Haunch", new Vector3(-0.12f, 0.12f, 0f), new Vector3(0.2f, 0.18f, 0.17f), ink);
            CreatureParts.Part(root, PrimitiveType.Sphere, "Head", new Vector3(0.16f, 0.13f, 0f), new Vector3(0.15f, 0.11f, 0.1f), ink);
            CreatureParts.Part(root, PrimitiveType.Sphere, "Snout", new Vector3(0.25f, 0.11f, 0f), new Vector3(0.1f, 0.055f, 0.055f), ink);
            CreatureParts.Part(root, PrimitiveType.Sphere, "EarL", new Vector3(0.14f, 0.2f, -0.035f), new Vector3(0.05f, 0.06f, 0.015f), ink);
            CreatureParts.Part(root, PrimitiveType.Sphere, "EarR", new Vector3(0.14f, 0.2f, 0.035f), new Vector3(0.05f, 0.06f, 0.015f), ink);
            CreatureParts.Part(root, PrimitiveType.Sphere, "EyeL", new Vector3(0.21f, 0.15f, -0.04f), Vector3.one * 0.024f, eyes);
            CreatureParts.Part(root, PrimitiveType.Sphere, "EyeR", new Vector3(0.21f, 0.15f, 0.04f), Vector3.one * 0.024f, eyes);
            for (int i = 0; i < 4; i++)
                CreatureParts.Part(root, PrimitiveType.Capsule, "Leg" + i, new Vector3(i < 2 ? 0.09f : -0.11f, 0.04f, i % 2 == 0 ? -0.05f : 0.05f), new Vector3(0.03f, 0.04f, 0.03f), ink);
            var tail = CreatureParts.Group(root, "Tail", new Vector3(-0.2f, 0.1f, 0f));
            CreatureParts.Part(tail, PrimitiveType.Cube, "Tail0", new Vector3(-0.12f, -0.02f, 0f), new Vector3(0.24f, 0.018f, 0.018f), ink, new Vector3(0f, 0f, 10f));
            CreatureParts.Part(tail, PrimitiveType.Cube, "Tail1", new Vector3(-0.33f, -0.05f, 0f), new Vector3(0.2f, 0.012f, 0.012f), ink, new Vector3(0f, 0f, -6f));
            return root;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Their master fell: the rats scatter into the cracks, biting no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var r = all[i];
                if (r == null || r.thrower != thrower) continue;
                if (r.shown) CombatFx.Burst(new Vector3(r.x, r.floorY + 0.2f, r.z), Vector2.up, CombatFx.Ink, 10, 2.5f);
                Destroy(r.gameObject);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            float t = age - delay;
            if (t < 0f) return;
            if (!shown)
            {
                // out from under his coat: a squirming heap at his feet, a glint of their eyes
                shown = true;
                foreach (var r in rats) r.gameObject.SetActive(true);
                CombatFx.Telegraph(new Vector3(x, floorY + 0.5f, z));
                CombatFx.Burst(new Vector3(x, floorY + 0.15f, z), Vector2.up, CombatFx.Ink, 8, 2f);
                GameSound.Play(Cue.StepRun, 0.6f);
            }
            if (t < ArenaWaves.Warning)
            {
                float spread = Mathf.Lerp(0.5f, 1f, t / ArenaWaves.Warning);
                Place(spread, 0.04f, t);
                return;
            }
            if (!Running)
            {
                Running = true;
                GameSound.Play(Cue.StepRun, 0.8f);
                foreach (var g in gaits) if (g != null) g.Running = true;
            }
            x += dir * Speed * dt;
            Place(1f, 0f, t);
            HitZones.Rect(new Vector3(x - HalfLength, floorY - 0.3f, 0f), new Vector3(x + HalfLength, floorY + Height, 0f), HitZones.Foe);
            if (!Struck && ArenaWaves.HeroIn(x - HalfLength, x + HalfLength, floorY - 0.3f, floorY + Height))
            {
                Struck = true;
                var tg = CombatTarget.Find();
                tg.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(dir * 4f, 5f),
                                                          point = new Vector3(tg.Position.x, floorY + 0.3f, z), kind = DamageKind.Poison, source = thrower });
            }
            if ((x - endX) * dir >= 0f)
            {
                // into the cracks at the foot of the wall
                CombatFx.Burst(new Vector3(endX, floorY + 0.2f, z), Vector2.up, CombatFx.Ink, 10, 2.5f);
                Destroy(gameObject);
            }
        }

        /// <summary>The rats along the pack, <paramref name="spread"/> of their places apart, scurrying (a gallop's bob, a
        /// twitch in place while <paramref name="twitch"/>).</summary>
        void Place(float spread, float twitch, float t)
        {
            for (int i = 0; i < rats.Length; i++)
            {
                float p = phases[i];
                var g = gaits[i];
                bool legs = g != null && g.Rigged;
                // (a rat with legs bounds by its own stride; plain shapes bob)
                float bob = legs ? g.Lift * 0.045f : Mathf.Abs(Mathf.Sin(t * 22f + p)) * 0.05f;
                if (twitch <= 0f && i % 2 == 1) bob += Mathf.Max(0f, Mathf.Sin(t * 11f + p)) * (legs ? 0.08f : 0.12f);   // (bounding over the others)
                float jitter = twitch > 0f ? Mathf.Sin(t * 31f + p * 3f) * twitch * (legs ? 1.5f : 3f) : 0f;
                rats[i].position = new Vector3(x + offs[i].x * spread + jitter, floorY + bob, z + offs[i].z);
                float pitch = legs ? Mathf.Cos(g.Clock * Mathf.PI * 2f + 0.6f) * 4f * (Running ? 1f : 0.3f) : Mathf.Cos(t * 22f + p) * 8f;
                rats[i].localRotation = Quaternion.Euler(0f, dir > 0 ? 0f : 180f, pitch);
            }
        }
    }

    /// <summary>
    /// (v0.239.0) A row of the Plague Doctor's crows across his hall at head height: they gather cawing at the wall behind
    /// him (<see cref="Gather"/> s), then sweep the whole hall from wall to wall between <see cref="Low"/> and
    /// <see cref="High"/> over the floor - over a crouching or sliding hero, into a standing or jumping one.
    /// </summary>
    public sealed class CrowSweep : MonoBehaviour
    {
        public const float Gather = ArenaWaves.Warning, Speed = 10f, Low = 1.35f, High = 2.05f, HalfLength = 0.9f, Damage = 0.5f;
        public const int Count = 6;
        static readonly List<CrowSweep> all = new List<CrowSweep>();
        public static IReadOnlyList<CrowSweep> All => all;

        public float X => x;
        public int Dir => dir;
        public bool Sweeping { get; private set; }
        public bool Struck { get; private set; }

        float x, startX, endX, floorY, z, age, delay;
        int dir;
        bool shown;
        GameObject thrower;
        Crow[] crows;
        Vector3[] offs;

        /// <summary>A row gathering at <paramref name="fromX"/> and sweeping to <paramref name="toX"/>: crows copied from
        /// <paramref name="swarm"/> (his swarm's), or plain ones.</summary>
        public static CrowSweep Send(float fromX, float toX, float floorY, float delay, GameObject thrower, GameObject swarm, Material ink, Material accent)
        {
            var go = new GameObject("CrowSweep");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            go.transform.position = new Vector3(fromX, floorY, z);
            var s = go.AddComponent<CrowSweep>();
            s.x = s.startX = fromX; s.endX = toX; s.dir = toX >= fromX ? 1 : -1; s.floorY = floorY; s.z = z; s.delay = delay; s.thrower = thrower;
            Crow template = swarm != null ? swarm.GetComponentInChildren<Crow>(true) : null;
            s.crows = new Crow[Count];
            s.offs = new Vector3[Count];
            for (int i = 0; i < Count; i++)
            {
                GameObject c;
                if (template != null) c = Instantiate(template.gameObject, go.transform);
                else
                {
                    c = new GameObject("Crow");
                    c.transform.SetParent(go.transform, false);
                    Crow.BuildVisual(c.transform, ink, accent);
                    c.AddComponent<Crow>();
                }
                c.name = "SweepCrow" + i;
                // (not a crow of a swarm: no blow downs it, it is the wave)
                var col = c.GetComponent<Collider>();
                if (col != null) col.enabled = false;
                c.SetActive(false);
                s.crows[i] = c.GetComponent<Crow>();
                float f = Count > 1 ? i / (Count - 1f) : 0.5f;
                s.offs[i] = new Vector3((f * 2f - 1f) * (HalfLength - 0.15f), (i % 3 - 1) * 0.2f, (i % 2 == 0 ? -0.25f : 0.25f));
            }
            return s;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Their master fell: the crows scatter, striking no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var s = all[i];
                if (s == null || s.thrower != thrower) continue;
                if (s.shown) CombatFx.Burst(new Vector3(s.x, s.floorY + (Low + High) * 0.5f, s.z), Vector2.up, CombatFx.Ink, 14, 3f);
                Destroy(s.gameObject);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            float t = age - delay;
            if (t < 0f) return;
            float mid = floorY + (Low + High) * 0.5f;
            if (!shown)
            {
                shown = true;
                foreach (var c in crows) if (c != null) c.gameObject.SetActive(true);
                CombatFx.Telegraph(new Vector3(startX, mid, z));
                GameSound.Play(Cue.CrowCaw);
            }
            if (t < Gather)
            {
                // wheeling in to the wall, hovering on the spot, all turned the way they will go
                for (int i = 0; i < crows.Length; i++)
                {
                    if (crows[i] == null) continue;
                    float p = i * 1.3f;
                    crows[i].transform.position = new Vector3(startX + offs[i].x * 0.6f + Mathf.Sin(t * 7f + p) * 0.15f,
                                                              mid + offs[i].y + Mathf.Sin(t * 9f + p) * 0.08f, z + offs[i].z);
                    crows[i].Velocity = new Vector3(dir * 1.5f, Mathf.Cos(t * 9f + p) * 0.7f, 0f);
                }
                if (t > Gather * 0.5f && Random.value < dt * 3f) GameSound.Play(Cue.CrowCaw, 0.5f);
                return;
            }
            if (!Sweeping) { Sweeping = true; GameSound.Play(Cue.RopeSwoosh, 0.6f); }
            x += dir * Speed * dt;
            for (int i = 0; i < crows.Length; i++)
            {
                if (crows[i] == null) continue;
                crows[i].transform.position = new Vector3(x + offs[i].x, mid + offs[i].y + Mathf.Sin(age * 6f + i) * 0.05f, z + offs[i].z);
                crows[i].Velocity = new Vector3(dir * Speed, 0f, 0f);
            }
            HitZones.Rect(new Vector3(x - HalfLength, floorY + Low, 0f), new Vector3(x + HalfLength, floorY + High, 0f), HitZones.Foe);
            if (!Struck && ArenaWaves.HeroIn(x - HalfLength, x + HalfLength, floorY + Low, floorY + High))
            {
                Struck = true;
                var tg = CombatTarget.Find();
                tg.Damageable.ReceiveHit(new DamageInfo { amount = Damage, knockback = new Vector2(dir * 5f, 2f),
                                                          point = new Vector3(tg.Position.x, floorY + 1.6f, z), kind = DamageKind.Poison, source = thrower });
            }
            if ((x - endX) * dir >= 0f)
            {
                CombatFx.Burst(new Vector3(endX, mid, z), new Vector2(dir, 0.5f), CombatFx.Ink, 14, 3f);
                Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// (v0.239.0) A strip of the Plague Doctor's miasma welling up out of the floor: the floor seeps crimson along it for
    /// <see cref="ArenaWaves.Warning"/> s, then a low mist - <see cref="Height"/> - stands over it for a while, stinging
    /// whoever is in it and slowing him; then it sinks. Laid in alternating strips (<see cref="ArenaWaves.Alternate"/>), the
    /// clear strip is the safe one - until it wells up next.
    /// </summary>
    public sealed class MiasmaTide : MonoBehaviour
    {
        public const float Height = 1.0f, RiseTime = 0.25f, Sink = 0.35f, Damage = 0.3f, Tick = 0.5f, Pace = 0.7f;
        static readonly List<MiasmaTide> all = new List<MiasmaTide>();
        public static IReadOnlyList<MiasmaTide> All => all;
        /// <summary>(one sting at a time, however many strips he straddles)</summary>
        static float nextTick;

        public float X => x;
        public float HalfWidth => halfWidth;
        /// <summary>Standing over its strip (risen and not yet sinking).</summary>
        public bool Up { get; private set; }

        float x, halfWidth, floorY, z, age, delay, stand;
        bool risen, sunk;
        GameObject thrower;
        LineRenderer seep;
        ParticleSystem mist;

        public static MiasmaTide Rise(float atX, float halfWidth, float floorY, float delay, float stand, GameObject thrower, Material crimson)
        {
            var go = new GameObject("MiasmaTide");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            go.transform.position = new Vector3(atX, floorY, z);
            var m = go.AddComponent<MiasmaTide>();
            m.x = atX; m.halfWidth = halfWidth; m.floorY = floorY; m.z = z; m.delay = delay; m.stand = stand; m.thrower = thrower;
            if (nextTick > Time.time + Tick) nextTick = 0f;   // (left from an earlier play)
            // a ragged seam of crimson along the floor's front edge
            m.seep = go.AddComponent<LineRenderer>();
            const int n = 9;
            m.seep.positionCount = n;
            m.seep.useWorldSpace = true;
            m.seep.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float j = Mathf.Repeat(atX * 5.13f, 1f);
            for (int i = 0; i < n; i++)
                m.seep.SetPosition(i, new Vector3(atX - halfWidth * 0.95f + i * halfWidth * 1.9f / (n - 1), floorY + 0.015f + (i % 2 == 1 ? 0.02f + 0.02f * j : 0f), z - 0.36f - 0.05f * ((i + j * 3f) % 2f)));
            m.seep.widthMultiplier = 0f;
            m.seep.enabled = false;
            var blood = HazardPaint.Blood(crimson);
            if (blood != null) m.seep.sharedMaterial = blood;
            m.mist = m.MakeMist();
            return m;
        }

        ParticleSystem MakeMist()
        {
            var ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            // (a deeper, denser crimson than the drowned hall's mist, which it wells up through)
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.04f, 0.08f, 0.75f), new Color(0.42f, 0.01f, 0.05f, 0.85f));
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var em = ps.emission;
            em.rateOverTime = 70f * halfWidth / 1.6f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.RoundToInt(40f * halfWidth / 1.6f)) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(halfWidth * 1.7f, 0.35f, 0.5f);
            shape.position = new Vector3(0f, 0.45f, -0.2f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = CombatFx.BurstMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sortingFudge = 2f;
            return ps;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>How fast the hero can wade with his chest at <paramref name="chest"/> (1 outside any risen strip).</summary>
        public static float PaceAt(Vector3 chest)
        {
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m.Up && Mathf.Abs(chest.x - m.x) < m.halfWidth && chest.y < m.floorY + Height + 0.3f && chest.y > m.floorY - 0.3f) return Pace;
            }
            return 1f;
        }

        bool calm;

        /// <summary>Its master fell: the strips sink back, stinging no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var m = all[i];
                if (m == null || m.thrower != thrower || m.calm) continue;
                m.calm = true;
                m.Up = false;
                m.seep.enabled = false;
                m.mist.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(m.gameObject, 1.4f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || calm) return;
            age += dt;
            float t = age - delay;
            if (t < 0f) return;
            if (t < ArenaWaves.Warning)
            {
                // the floor seeps, the seam widening, a breath of it curling up
                seep.enabled = true;
                seep.widthMultiplier = 0.02f + 0.045f * t / ArenaWaves.Warning;
                if (Random.value < dt * 6f)
                    CombatFx.Burst(new Vector3(x + (Random.value - 0.5f) * halfWidth * 1.6f, floorY + 0.05f, z), Vector2.up, new Color(0.45f, 0.02f, 0.05f, 0.6f), 2, 1f);
                return;
            }
            float u = t - ArenaWaves.Warning;
            if (!risen)
            {
                risen = true;
                mist.Play();
                GameSound.Play(Cue.CenserSwing, 0.4f);
            }
            Up = u < RiseTime + stand;
            seep.widthMultiplier = 0.065f * (1f - Mathf.Clamp01((u - RiseTime - stand) / Sink));
            if (!Up && !sunk)
            {
                sunk = true;
                mist.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (Up && u > RiseTime * 0.5f)
            {
                HitZones.Rect(new Vector3(x - halfWidth, floorY - 0.3f, 0f), new Vector3(x + halfWidth, floorY + Height, 0f), HitZones.Foe);
                if (Time.time >= nextTick && ArenaWaves.HeroIn(x - halfWidth, x + halfWidth, floorY - 0.3f, floorY + Height))
                {
                    nextTick = Time.time + Tick;
                    var tg = CombatTarget.Find();
                    tg.Damageable.ReceiveHit(new DamageInfo { amount = Damage, point = new Vector3(tg.Position.x, floorY + 0.5f, z), kind = DamageKind.Poison, source = thrower });
                }
            }
            if (u > RiseTime + stand + Sink + 1.4f) Destroy(gameObject);   // (the last of the mist faded)
        }
    }
}
