using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>(v0.243.0) The shapes of the Executioner's waves, made once and shared: a guillotine's blade under its
    /// iron weight, and a cluster of sharpened stakes.</summary>
    public static class ExecutionerShapes
    {
        /// <summary>A guillotine blade from the lowest point of its edge to the ring on its weight; half its width (a
        /// little air between the blades of a row - too little for the hero).</summary>
        public const float BladeTall = 1.04f, BladeHalf = 0.42f;
        /// <summary>The tallest stake of a cluster, from the floor to its point.</summary>
        public const float StakeTall = 1.6f;

        static Mesh blade, stakes;

        /// <summary>A guillotine blade: a slab of bright steel with its edge slanted, crimson along the edge, a dark iron
        /// weight over it (the third submesh) - its origin at the lowest point of the edge.</summary>
        public static Mesh BladeMesh()
        {
            if (blade != null) return blade;
            var b = new HazardMesh();
            // (the edge slanted steeply, as a guillotine's is: a gentle slant read as a squat pail)
            const float h = BladeHalf, low = 0f, high = 0.42f, strip = 0.07f, top = 0.8f, weight = 0.16f;
            // (built BladeAside back in its own space, and set that far forward again where it hangs: the material's
            // streaks run round its own up, and about the middle of a flat blade they broke into a seam down the steel)
            var o = new Vector3(0f, 0f, BladeAside);
            // the edge, honed thin and red from its work
            b.Prism(1, o, new[] { new Vector2(-h, low), new Vector2(h, high), new Vector2(h, high + strip), new Vector2(-h, low + strip) }, 0.02f);
            // the blade
            b.Prism(0, o, new[] { new Vector2(-h, low + strip), new Vector2(h, high + strip), new Vector2(h, top), new Vector2(-h, top) }, 0.04f);
            // the iron weight bolted over it (narrower than the blade), its crimson rivets, the ring it hangs by
            const float wh = h - 0.07f;
            b.Prism(2, o, new[] { new Vector2(-wh, top), new Vector2(wh, top), new Vector2(wh - 0.03f, top + weight), new Vector2(-wh + 0.03f, top + weight) }, 0.09f);
            for (int i = -1; i <= 1; i += 2) b.Ball(1, o + new Vector3(i * 0.22f, top + weight * 0.5f, -0.05f), 0.024f, 6);
            b.Lathe(2, o + new Vector3(0f, BladeTall - 0.045f, 0f), Quaternion.Euler(90f, 0f, 0f),
                    new[] { new Vector2(0.032f, -0.012f), new Vector2(0.045f, 0f), new Vector2(0.032f, 0.012f) }, 8);
            blade = b.Build("GuillotineBlade");
            return blade;
        }

        /// <summary>How far back in its own space the blade is built (<see cref="BladeMesh"/>).</summary>
        public const float BladeAside = 3f;

        /// <summary>A cluster of three sharpened stakes, the tallest in the middle, their points crimson - its origin on
        /// the floor under them (their feet run on below it).</summary>
        public static Mesh StakesMesh()
        {
            if (stakes != null) return stakes;
            var b = new HazardMesh();
            void One(Vector3 at, float tilt, float tall, float r, float seed)
            {
                var rot = Quaternion.Euler(0f, seed * 40f, tilt);
                float point = tall * 0.17f;
                b.Lathe(0, at, rot, new[] { new Vector2(r, -0.9f), new Vector2(r * 0.97f, tall * 0.5f), new Vector2(r * 0.94f, tall - point) }, 8, 1f, 1f, 0.1f, seed);
                b.Lathe(1, at, rot, new[] { new Vector2(r * 0.94f, tall - point), new Vector2(r * 0.55f, tall - point * 0.45f), new Vector2(0.003f, tall) }, 8, 1f, 1f, 0.06f, seed);
            }
            One(Vector3.zero, 0f, StakeTall, 0.085f, 1f);
            One(new Vector3(-0.15f, 0f, 0.06f), 13f, StakeTall * 0.66f, 0.065f, 2.3f);
            One(new Vector3(0.14f, 0f, -0.05f), -16f, StakeTall * 0.52f, 0.06f, 3.7f);
            stakes = b.Build("Stakes");
            return stakes;
        }

        // ------------------------------------------------------------------ (v0.244.0) the models from TRELLIS

        /// <summary>How many guillotine blades and kinds of stakes his model carries (ArtSource/ai_hazards.py: objects
        /// Guillotine1..5 and Stakes1..3 beside him, hidden).</summary>
        public const int BladeKinds = 5, StakeKinds = 3;
        /// <summary>A cluster of stakes is never wider than this (the widest, charred one is squeezed in).</summary>
        public const float StakeWidest = 0.8f;

        /// <summary>
        /// (v0.244.0, the user: "ať ty ostří vypadají různorodě") A hazard's model from TRELLIS hidden in the boss's model
        /// (its concept: ArtSource/ref/weapons/exec_guillotines.png, exec_stakes.png): the template, and its turn and
        /// scale in the model's own space - so a copy stands as it was made, whichever way he faces.
        /// </summary>
        public struct Model
        {
            public Transform template;
            public Quaternion rest;
            public Vector3 scale;
        }

        /// <summary>The models <paramref name="prefix"/>1..<paramref name="kinds"/> found under <paramref name="model"/>
        /// (hidden there); those missing left out, so none at all without the model (the shapes from code then).</summary>
        public static Model[] Models(Transform model, string prefix, int kinds)
        {
            var found = new List<Model>();
            if (model == null) return found.ToArray();
            for (int i = 1; i <= kinds; i++)
            {
                var t = CreatureParts.Find(model, prefix + i);
                if (t == null || t.GetComponentInChildren<Renderer>(true) == null) continue;
                var s = t.lossyScale;
                found.Add(new Model { template = t, rest = Quaternion.Inverse(model.rotation) * t.rotation,
                                      scale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) });
                t.gameObject.SetActive(false);
            }
            return found.ToArray();
        }

        /// <summary>Which of <paramref name="kinds"/> models stands in the cell at <paramref name="x"/> (cells
        /// <paramref name="spacing"/> apart) of row <paramref name="row"/>: the golden ratio per cell, so the one beside it
        /// is always another (its share moves on by 0.38 or 0.62, more than one kind's share for up to five kinds), and the
        /// same place in the next row shows another again.</summary>
        public static int Pick(float x, float spacing, int row, int kinds)
        {
            if (kinds <= 1) return 0;
            float u = Mathf.Repeat(x / spacing * 0.618034f + row * 0.381966f + 0.11f, 1f);
            return Mathf.Clamp((int)(u * kinds), 0, kinds - 1);
        }

        /// <summary>A copy of <paramref name="m"/> under <paramref name="parent"/>: upright, its face (the concept's front)
        /// to the camera, the middle of its foot at the parent's origin; <paramref name="wide"/> wide (or, that 0,
        /// <paramref name="tall"/> tall), squeezed in to <paramref name="widest"/> if wider. Returns its height.</summary>
        public static float Copy(Model m, Transform parent, float wide, float tall, float widest = 0f)
            => Copy(m, parent, wide, tall, out _, widest);

        /// <summary>(v0.249.1) That, and <paramref name="under"/>: how much of the copy is under the model's own ground
        /// line - its origin, where it is not at its lowest point (<c>ai_hazards.py</c>'s <c>g</c>). A gravestone torn
        /// out with its earth and roots stands on the stone's foot; what is under it goes into the floor.</summary>
        public static float Copy(Model m, Transform parent, float wide, float tall, out float under, float widest = 0f)
        {
            var fit = new GameObject(m.template.name).transform;
            var v = Object.Instantiate(m.template.gameObject, fit);
            v.name = m.template.name;
            // (Blender's front, -y, is the model's +z, as his own body's: turned round to face the camera, down +z)
            v.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * m.rest;
            v.transform.localScale = m.scale;
            v.transform.localPosition = Vector3.zero;
            v.SetActive(true);
            var r = v.GetComponentInChildren<Renderer>();
            var b = r.bounds;   // (the fit still at the origin, unturned and unscaled: its own space)
            float k = wide > 0f ? wide / Mathf.Max(0.01f, b.size.x) : tall / Mathf.Max(0.01f, b.size.y);
            float kx = widest > 0f ? Mathf.Min(k, widest / Mathf.Max(0.01f, b.size.x)) : k;
            under = Mathf.Max(0f, -b.min.y) * k;   // (the model's origin was at the fit's: its ground line)
            v.transform.localPosition = -new Vector3(b.center.x, b.min.y, b.center.z);
            fit.localScale = new Vector3(kx, k, k);
            fit.SetParent(parent, false);
            return b.size.y * k;
        }

        /// <summary>A sound played at most once in <paramref name="gap"/> s, however many of a row ask for it at once.</summary>
        public static void Sound(Cue cue, float loudness, ref float last, float gap = 0.06f)
        {
            if (Time.time - last < gap && Time.time >= last) return;
            last = Time.time;
            GameSound.Play(cue, loudness);
        }
    }

    /// <summary>
    /// (v0.243.0, the Backlog: "Kat: ze stropu padají ostří gilotin v hřebenu s mezerou") A guillotine blade dropped from
    /// over the Executioner's hall, one cell of one of his rows of blades (<see cref="ArenaWaves.Comb"/>): it shows at the
    /// ceiling on its chain, trembling, dust sifting from it and its shadow darkening below, for
    /// <see cref="Warning"/> s; then it drops and bites into the floor - no crouching under it - and is hauled
    /// up again. Each of his rows leaves its gap further on: run from gap to gap.
    /// </summary>
    public sealed class GuillotineBlade : MonoBehaviour
    {
        public const float DropSpeed = 26f, Bite = 0.35f, Sunk = 0.1f, HoistSpeed = 12f, HalfWidth = ExecutionerShapes.BladeHalf, Damage = 0.75f;
        /// <summary>(v0.247.0) How long it says so before it drops (a comb: its gap has to be run to); how long its fall
        /// takes at most; how long it is in the way once let go - its fall, its bite, hauled out of a man's way.</summary>
        public const float Warning = ArenaWaves.CombWarning, Fall = 9f / DropSpeed, Lasts = Fall + Bite + 0.25f;
        static readonly List<GuillotineBlade> all = new List<GuillotineBlade>();
        public static IReadOnlyList<GuillotineBlade> All => all;
        static float lastChain, lastBite;

        public enum Stage { Waiting, Warning, Falling, Bitten, Hoisting }
        public Stage Now { get; private set; }
        public float X => x;
        /// <summary>(v0.247.0) When it strikes, s after it was called.</summary>
        public float StrikesAt => delay + Warning;
        /// <summary>The lowest point of its edge.</summary>
        public float Bottom => bottomY;
        /// <summary>Which of his rows it is in (0 the first).</summary>
        public int Row { get; private set; }
        public bool Struck { get; private set; }

        float x, z, ceiling, floorY, bottomY, age, delay, stageTime, tall = ExecutionerShapes.BladeTall;
        GameObject thrower;
        /// <summary>From the lowest point of its edge to the top of its ring (its chain's end).</summary>
        public float Tall => tall;
        Executioner owner;
        LineRenderer chain, shadow;

        /// <summary>His own blades spare him: none comes down on him or on his axe, wherever he has walked meanwhile.</summary>
        bool SparesHim => owner != null && owner.Spares(x, Executioner.BladeClear, HalfWidth);
        Transform blade;

        public static GuillotineBlade Release(float atX, float ceilingY, float floorY, float delay, int row, GameObject thrower, Material crimson)
        {
            var go = new GameObject("GuillotineBlade");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            var g = go.AddComponent<GuillotineBlade>();
            g.x = atX; g.z = z; g.ceiling = ceilingY; g.floorY = floorY; g.delay = delay; g.thrower = thrower; g.Row = row;
            g.owner = thrower != null ? thrower.GetComponent<Executioner>() : null;
            var models = g.owner != null ? g.owner.BladeModels : null;
            bool modelled = models != null && models.Length > 0;
            if (modelled)
            {
                // (v0.244.0, the user: "ať ty ostří vypadají různorodě") one of his five blades from TRELLIS, never the
                // same as the one beside it; all as wide as they strike, each as tall as it was made
                g.blade = new GameObject("Blade").transform;
                g.blade.SetParent(go.transform, false);
                g.tall = ExecutionerShapes.Copy(models[ExecutionerShapes.Pick(atX, Executioner.BladeSpacing, row, models.Length)], g.blade, 2f * HalfWidth, 0f);
            }
            else
                g.blade = JesterShapes.Shape("Blade", go.transform, ExecutionerShapes.BladeMesh(), HazardPaint.Steel(crimson), HazardPaint.Blood(crimson) ?? crimson,
                                             HazardPaint.Ink(crimson));
            g.bottomY = ceilingY - g.tall;
            go.transform.position = new Vector3(atX, g.bottomY, z);
            // (no two alike in the row: its edge slanted one way or the other, turned a little - its face still to the eye)
            float h = Mathf.Repeat(atX * 0.7548777f + 0.27f, 1f);
            g.blade.localScale = new Vector3(h < 0.5f ? -1f : 1f, 1f, 1f);
            g.blade.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-7f, 7f, Mathf.Repeat(atX * 0.4142f + 0.6f, 1f)), 0f);
            if (!modelled) g.blade.localPosition = -(g.blade.localRotation * new Vector3(0f, 0f, ExecutionerShapes.BladeAside));
            g.chain = JesterShapes.Line(go, HazardPaint.Ink(crimson) ?? crimson, 2, 0.03f, true);
            g.shadow = JesterShapes.FloorShadow(go.transform, atX, floorY, z, HalfWidth, crimson);
            g.blade.gameObject.SetActive(false);
            g.chain.enabled = false;
            return g;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Go(Stage st) { Now = st; stageTime = 0f; }

        /// <summary>Its Executioner fell: what has not yet fallen never does, what has bitten is hauled away, striking
        /// no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var g = all[i];
                if (g == null || g.thrower != thrower) continue;
                if (g.Now == Stage.Waiting || g.Now == Stage.Warning || g.Now == Stage.Falling) { Destroy(g.gameObject); continue; }
                g.Go(Stage.Hoisting);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt; stageTime += dt;
            float tremble = 0f;
            switch (Now)
            {
                case Stage.Waiting:
                    if (age < delay) return;
                    if (SparesHim) { Destroy(gameObject); return; }
                    Go(Stage.Warning);
                    blade.gameObject.SetActive(true);
                    chain.enabled = shadow.enabled = true;
                    ExecutionerShapes.Sound(Cue.BossChain, 0.45f, ref lastChain);
                    break;
                case Stage.Warning:
                {
                    // trembling on its chain at the top, dust sifting off it, its shadow darkening on the floor
                    float w = stageTime / Warning;
                    shadow.widthMultiplier = 0.08f + 0.22f * w;
                    tremble = Mathf.Sin(stageTime * 47f + x * 3f) * 0.012f * w;
                    if (Random.value < dt * 6f) CombatFx.Burst(new Vector3(x + (Random.value - 0.5f) * 0.6f, bottomY + 0.3f, z), Vector2.down, JesterShapes.Sand, 2, 1.2f);
                    if (stageTime >= Warning)
                    {
                        // (he stepped in under it meanwhile: it is hauled back up)
                        if (SparesHim) { Go(Stage.Hoisting); shadow.enabled = false; }
                        else Go(Stage.Falling);
                    }
                    break;
                }
                case Stage.Falling:
                {
                    float was = bottomY;
                    bottomY = Mathf.Max(floorY - Sunk, bottomY - DropSpeed * dt);
                    // whoever is under it as it comes down is struck, crouched or not: it comes down into the floor
                    if (!Struck && ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, bottomY, was + tall))
                    {
                        Struck = true;
                        JesterShapes.Strike(Damage, DamageKind.Slash, new Vector2(JesterShapes.HeroSide(x) * 4f, 3f), new Vector3(x, Mathf.Max(bottomY, floorY) + 0.6f, z), thrower);
                    }
                    if (bottomY <= floorY - Sunk)
                    {
                        Go(Stage.Bitten);
                        shadow.enabled = false;
                        CombatFx.Burst(new Vector3(x, floorY + 0.05f, z), Vector2.up, CombatFx.Spark, 5, 4f);
                        CombatFx.Burst(new Vector3(x, floorY + 0.05f, z), Vector2.up, CombatFx.Ink, 6, 2.5f);
                        if (Time.time - lastBite > 0.06f || Time.time < lastBite) CombatFx.Shake(0.15f);
                        ExecutionerShapes.Sound(Cue.PhantomBlade, 0.4f, ref lastBite);
                    }
                    break;
                }
                case Stage.Bitten:
                    // quivering where it bit
                    tremble = Mathf.Sin(stageTime * 60f) * 0.02f * Mathf.Exp(-10f * stageTime);
                    if (stageTime >= Bite) Go(Stage.Hoisting);
                    break;
                case Stage.Hoisting:
                    bottomY += HoistSpeed * dt;
                    if (bottomY > ceiling) { Destroy(gameObject); return; }
                    break;
            }
            transform.position = new Vector3(x + tremble, bottomY, z);
            chain.SetPosition(0, new Vector3(x, ceiling + 0.3f, z));
            chain.SetPosition(1, transform.position + Vector3.up * (tall - 0.02f));
        }
    }

    /// <summary>
    /// (v0.243.0, the Backlog: "z podlahy vyrážejí kůly ve vlně od místa úderu sekerou") A cluster of sharpened stakes
    /// bursting up through the floor, one cell of the wave running out from where the Executioner's axe bit
    /// (<see cref="ArenaWaves.Run"/>): the floor cracks and glows crimson for <see cref="ArenaWaves.Warning"/> s, then
    /// the stakes shoot up to a man's head and sink again. Jumped over, or dashed through as they burst.
    /// </summary>
    public sealed class Stake : MonoBehaviour
    {
        /// <summary>How long they rise, stand and sink; how long after bursting they still strike (then they stand
        /// harmless); how wide and how high they strike.</summary>
        public const float Rise = 0.07f, Stand = 0.3f, Sink = 0.3f, StrikeFor = 0.08f, HalfWidth = 0.3f, Damage = 0.75f;
        /// <summary>(v0.247.0) How long it strikes (<see cref="Live"/>) and how long it is in the way once burst (<see cref="Lasts"/>).</summary>
        public const float Live = Rise * 0.6f + StrikeFor, Lasts = Rise + Stand + Sink;
        static readonly List<Stake> all = new List<Stake>();
        public static IReadOnlyList<Stake> All => all;
        static float lastBurst;

        public float X => x;
        public bool Sprung { get; private set; }
        public bool Struck { get; private set; }
        /// <summary>The top of the stakes over the floor now.</summary>
        public float Top { get; private set; }
        /// <summary>When it bursts, s after it was called.</summary>
        public float BurstsAt => delay + ArenaWaves.Warning;

        float x, floorY, z, age, delay, tall;
        GameObject thrower;
        Executioner owner;
        LineRenderer crack;
        Transform stakes;

        /// <summary>His own stakes spare him: none bursts up under him or through his axe on the floor.</summary>
        bool SparesHim => owner != null && owner.Spares(x, Executioner.StakeClear, HalfWidth);

        public static Stake Burst(float atX, float floorY, float delay, GameObject thrower, Material crimson)
        {
            var go = new GameObject("Stake");
            float z = thrower != null ? thrower.transform.position.z : 0f;
            go.transform.position = new Vector3(atX, floorY, z);
            var s = go.AddComponent<Stake>();
            s.x = atX; s.floorY = floorY; s.z = z; s.delay = delay; s.thrower = thrower;
            s.owner = thrower != null ? thrower.GetComponent<Executioner>() : null;
            var blood = HazardPaint.Blood(crimson) ?? crimson;
            // the floor's crack: a jagged line across where they will burst
            var c = new GameObject("Crack");
            c.transform.SetParent(go.transform, false);
            s.crack = JesterShapes.Line(c, blood, 6, 0f, true);
            float j = Mathf.Repeat(atX * 0.7071f + 0.13f, 1f);
            for (int i = 0; i < 6; i++)
                s.crack.SetPosition(i, new Vector3(atX - 0.38f + i * 0.152f + (i % 2 == 1 ? 0.04f * (j - 0.5f) : 0f), floorY + 0.015f,
                                                   z - 0.3f + ((i + (int)(j * 3f)) % 2 == 0 ? 0.05f : -0.04f)));
            s.crack.enabled = false;
            // (no two alike: each cluster turned its own way, a little taller or shorter)
            s.tall = Mathf.Lerp(0.93f, 1.07f, Mathf.Repeat(atX * 0.4142f + 0.2f, 1f));
            var models = s.owner != null ? s.owner.StakeModels : null;
            if (models != null && models.Length > 0)
            {
                // (v0.244.0) one of his three kinds of stakes from TRELLIS - squared and banded, barked and iron-capped,
                // charred and split - never the same as the cluster beside it
                s.stakes = new GameObject("Stakes").transform;
                s.stakes.SetParent(go.transform, false);
                ExecutionerShapes.Copy(models[ExecutionerShapes.Pick(atX, Executioner.StakeSpacing, 0, models.Length)], s.stakes, 0f,
                                       ExecutionerShapes.StakeTall, ExecutionerShapes.StakeWidest);
            }
            else
                s.stakes = JesterShapes.Shape("Stakes", go.transform, ExecutionerShapes.StakesMesh(), HazardPaint.Wood(crimson) ?? crimson, blood);
            s.stakes.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-40f, 40f, j), 0f);
            s.stakes.localScale = new Vector3(1f, s.tall, 1f);
            s.stakes.gameObject.SetActive(false);
            return s;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Its Executioner fell: the floor falls still, striking no one.</summary>
        public static void Calm(GameObject thrower)
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null && all[i].thrower == thrower) Destroy(all[i].gameObject);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            float t = age - delay;
            if (t < 0f) return;
            if (!Sprung && SparesHim) { Destroy(gameObject); return; }
            if (t < ArenaWaves.Warning)
            {
                // the floor cracks ever wider, glowing; grit jumps from it
                float w = t / ArenaWaves.Warning;
                crack.enabled = true;
                crack.widthMultiplier = 0.02f + 0.05f * w;
                if (Random.value < dt * 5f * w) CombatFx.Burst(new Vector3(x, floorY + 0.05f, z), Vector2.up, CombatFx.Ink, 2, 1.5f);
                return;
            }
            float u = t - ArenaWaves.Warning;
            if (!Sprung)
            {
                Sprung = true;
                stakes.gameObject.SetActive(true);
                CombatFx.Burst(new Vector3(x, floorY + 0.1f, z), Vector2.up, CombatFx.Ink, 10, 6f);
                CombatFx.Burst(new Vector3(x, floorY + 0.1f, z), Vector2.up, CombatFx.Crimson, 6, 4f);
                ExecutionerShapes.Sound(Cue.RootBurst, 0.5f, ref lastBurst, 0.08f);
            }
            float h = u < Rise ? u / Rise : u < Rise + Stand ? 1f : 1f - (u - Rise - Stand) / Sink;
            h = Mathf.Clamp01(h);
            Top = ExecutionerShapes.StakeTall * tall * h;
            stakes.localPosition = new Vector3(0f, Top - ExecutionerShapes.StakeTall * tall, 0f);
            crack.widthMultiplier = 0.07f * h;
            // they strike as they burst; standing, they only stand
            if (!Struck && h > 0.4f && u < Rise + StrikeFor)
            {
                HitZones.Rect(new Vector3(x - HalfWidth, floorY - 0.3f, 0f), new Vector3(x + HalfWidth, floorY + Top, 0f), HitZones.Foe);
                if (ArenaWaves.HeroIn(x - HalfWidth, x + HalfWidth, floorY - 0.3f, floorY + Top))
                {
                    Struck = true;
                    JesterShapes.Strike(Damage, DamageKind.Pierce, new Vector2(JesterShapes.HeroSide(x) * 3f, 9f), new Vector3(x, floorY + Top - 0.3f, z), thrower);
                }
            }
            if (u > Rise + Stand + Sink + 0.1f) Destroy(gameObject);
        }
    }
}
