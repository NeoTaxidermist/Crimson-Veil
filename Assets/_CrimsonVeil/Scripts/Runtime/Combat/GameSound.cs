using System.Collections;
using System.Collections.Generic;
using CrimsonVeil.Core;
using CrimsonVeil.Veil;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>The game's sounds (made in code by <see cref="SoundSynth"/>).</summary>
    public enum Cue
    {
        // the fight
        SwingSword, SwingSpear, SwingWhip, SwingShield, Hit, HitHeavy, Hurt, Block, Parry, Dissolve, WhipCrack, BowLoose,
        ArrowHit, Absorb,
        // moving
        StepWalk, StepRun, Jump, AirJump, Land, LandHard, Dash, Roll, LedgeGrab, Mantle, WallJump, RopeLatch, RopeLetGo, RopeSwoosh, RopeCreak,
        // the Butcher (v0.118): the cleaver into the floor, his roar, the chain, thrown meat bursting, his footfalls
        BossChop, BossRoar, BossChain, MeatSplat, BossStep,
        // the Jester (v0.122): his bells
        Bells,
        // (v0.134) the Jester's cackle and his jack-in-the-box; the Plague Doctor's own: cane, censer, vial, cough,
        // crows, vanishing
        JesterLaugh, JackInBox, DoctorCane, CenserSwing, VialBreak, Cough, CrowCaw, DoctorVanish,
        // (v0.140) the Executioner's own: the axe's swing and its bite into the floor, the sentence's toll, the phantom
        // blade's fall, his wrath, his spent breath
        AxeSwing, AxeBite, SentenceToll, PhantomBlade, ExecutionerRage, SpentGasp,
        // (v0.141) the Ent: its groan, a bough swept, its bark split by a blow, a root bursting from the floor
        TreeGroan, BoughSweep, BarkSplit, RootBurst,
        // (v0.150) the Reaper: his scythe singing through the air, its point hooking, the hourglass turned, his whisper
        // (fading and coming out of the dark), a soul's wail, the grave bell (a phase, the last reap), the clock's tick
        ScytheSwing, ScytheHook, HourglassTurn, ReaperWhisper, SoulWail, GraveToll, ClockTick,
    }

    /// <summary>Sounds that run on while something lasts.</summary>
    public enum Loop { Slide, WallSlide, Glide, Ambience }

    /// <summary>
    /// Plays the game's sounds: a few voices made on first use (kept across scenes). Each cue has several variants and
    /// one of them is picked at random (never the same twice running), a little higher or lower each time; loops run
    /// while something lasts and fade in and out. As loud as the settings' effects volume (the overall volume is the
    /// listener's). Works without any setup.
    /// </summary>
    public sealed class GameSound : MonoBehaviour
    {
        const int Voices = 14;
        static GameSound instance;
        static readonly Dictionary<(Cue, int), AudioClip> clips = new Dictionary<(Cue, int), AudioClip>();
        static readonly Dictionary<(Cue, int), float> gains = new Dictionary<(Cue, int), float>();
        static readonly Dictionary<Loop, float> loopGains = new Dictionary<Loop, float>();
        static readonly Dictionary<Cue, int> lastVariant = new Dictionary<Cue, int>();
        AudioSource[] voices;
        Cue[] voiceCue;
        float[] voiceFade;
        int nextVoice;
        readonly Dictionary<Loop, AudioSource> loops = new Dictionary<Loop, AudioSource>();
        readonly Dictionary<Loop, float> loopWanted = new Dictionary<Loop, float>();

        /// <summary>The last cue played and how many have been (for tests).</summary>
        public static Cue? Last { get; private set; }
        public static int Played { get; private set; }
        /// <summary>How many times each cue was played (for tests).</summary>
        public static readonly Dictionary<Cue, int> Count = new Dictionary<Cue, int>();

        /// <summary>
        /// How loud each cue is heard (LUFS at full volume): the mix. Measured loudness, not peak - a step peaks as high
        /// as a blow. The fight sits around -23, the hero's moving well under it (steps -39 to -36, as in a film, where
        /// they are felt more than heard), nothing near the -14 the first sets were played at.
        /// </summary>
        public static float Level(Cue cue) => BaseLevel(cue) + MixTrim;

        /// <summary>
        /// The whole mix taken down by this (dB): at full volume it was too loud (the user, after v0.93). The balance
        /// between the sounds is <see cref="BaseLevel"/>'s.
        /// </summary>
        public const float MixTrim = -4f;

        static float BaseLevel(Cue cue)
        {
            switch (cue)
            {
                case Cue.SwingSword: case Cue.SwingSpear: case Cue.SwingShield: return -30f;
                case Cue.SwingWhip: return -31f;
                case Cue.Hit: return -24f;
                case Cue.HitHeavy: return -22f;
                case Cue.Hurt: return -22f;
                case Cue.Block: return -25f;
                case Cue.Parry: return -24f;
                case Cue.Dissolve: return -27f;
                case Cue.WhipCrack: return -30f;   // (a crack is all peak: heard well at this)
                case Cue.BowLoose: return -29f;
                case Cue.ArrowHit: return -27f;
                case Cue.Absorb: return -29f;
                case Cue.StepWalk: return -39f;
                case Cue.StepRun: return -36f;
                case Cue.Jump: return -37f;
                case Cue.AirJump: return -34f;
                case Cue.Land: return -34f;
                case Cue.LandHard: return -30f;
                case Cue.Dash: return -32f;
                case Cue.Roll: return -33f;
                case Cue.LedgeGrab: return -34f;
                case Cue.Mantle: return -35f;
                case Cue.WallJump: return -35f;
                case Cue.RopeLatch: return -32f;
                case Cue.RopeLetGo: return -36f;
                case Cue.RopeSwoosh: return -35f;
                case Cue.RopeCreak: return -42f;   // (under the rush: louder, the swing read less as swinging)
                case Cue.BossChop: return -20f;    // (the heaviest blow of the game)
                case Cue.BossRoar: return -22f;
                case Cue.BossChain: return -29f;
                case Cue.MeatSplat: return -28f;
                case Cue.BossStep: return -33f;    // (a giant's tread: well over the hero's steps)
                case Cue.Bells: return -30f;
                case Cue.JesterLaugh: return -25f;
                case Cue.JackInBox: return -27f;
                case Cue.DoctorCane: return -29f;
                case Cue.CenserSwing: return -31f;
                case Cue.VialBreak: return -27f;
                case Cue.Cough: return -24f;
                case Cue.CrowCaw: return -29f;
                case Cue.DoctorVanish: return -30f;
                case Cue.AxeSwing: return -25f;
                case Cue.AxeBite: return -20f;
                case Cue.SentenceToll: return -23f;
                case Cue.PhantomBlade: return -22f;
                case Cue.ExecutionerRage: return -21f;
                case Cue.SpentGasp: return -27f;
                case Cue.TreeGroan: return -21f;
                case Cue.BoughSweep: return -24f;
                case Cue.BarkSplit: return -26f;
                case Cue.RootBurst: return -21f;
                case Cue.ScytheSwing: return -25f;
                case Cue.ScytheHook: return -27f;
                case Cue.HourglassTurn: return -27f;
                case Cue.ReaperWhisper: return -28f;
                case Cue.SoulWail: return -27f;
                case Cue.GraveToll: return -22f;
                case Cue.ClockTick: return -31f;
                default: return -30f;
            }
        }

        /// <summary>How loud each loop is heard at its fullest (LUFS).</summary>
        public static float Level(Loop loop) => MixTrim + (loop == Loop.Slide ? -33f : loop == Loop.WallSlide ? -35f : loop == Loop.Glide ? -40f : -46f);

        /// <summary>The volume that plays <paramref name="samples"/> at <paramref name="lufs"/> (never past full scale).</summary>
        public static float GainFor(float[] samples, float lufs)
        {
            float g = Mathf.Pow(10f, (lufs - SoundSynth.Loudness(samples)) / 20f);
            float peak = 0f;
            foreach (var v in samples) peak = Mathf.Max(peak, Mathf.Abs(v));
            return peak > 0f ? Mathf.Min(g, 0.9f / peak) : g;
        }

        /// <summary>How many variants a cue has (steps the most: they are heard the most).</summary>
        public static int Variants(Cue cue) => cue == Cue.StepWalk || cue == Cue.StepRun ? 8 : 4;

        /// <summary>
        /// When (attack progress 0..1) a weapon's swing is heard: so that the whoosh swells as the blade is SEEN to cut
        /// the air. The blade is cloth and lags the arm - measured on the hero, the sword's tip is fastest 0.2 s after
        /// the press, 0.1 s after the whoosh played from the press had peaked.
        /// </summary>
        public static float SwingSoundAt(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Sword: return 0.2f;
                case VeilForm.Spear: return 0.12f;
                case VeilForm.Whip: return 0.28f;
                case VeilForm.Shield: return 0.03f;
                default: return 0f;
            }
        }

        /// <summary>The swing of each weapon.</summary>
        public static Cue SwingOf(VeilForm form)
        {
            switch (form)
            {
                case VeilForm.Spear: return Cue.SwingSpear;
                case VeilForm.Whip: return Cue.SwingWhip;
                case VeilForm.Shield: return Cue.SwingShield;
                default: return Cue.SwingSword;
            }
        }

        /// <summary>The samples of a cue's variant.</summary>
        public static float[] Make(Cue cue, int variant = 0)
        {
            int v = variant;
            switch (cue)
            {
                case Cue.SwingSword: return SoundSynth.Swing(1500f, 0.22f, 11, v);
                case Cue.SwingSpear: return SoundSynth.Swing(1100f, 0.26f, 12, v);
                case Cue.SwingWhip: return SoundSynth.Swing(2400f, 0.18f, 13, v);
                case Cue.SwingShield: return SoundSynth.Swing(650f, 0.32f, 14, v);
                case Cue.Hit: return SoundSynth.Hit(1f, 21, v);
                case Cue.HitHeavy: return SoundSynth.Hit(1.7f, 22, v);
                case Cue.Hurt: return SoundSynth.Hurt(31, v);
                case Cue.Block: return SoundSynth.Clank(520f, 1f, 41, v);
                case Cue.Parry: return SoundSynth.Clank(780f, 1.7f, 42, v);
                case Cue.Dissolve: return SoundSynth.Dissolve(51, v);
                case Cue.WhipCrack: return SoundSynth.Crack(61, v);
                case Cue.BowLoose: return SoundSynth.Pluck(196f, 0.4f, 71, v);
                case Cue.ArrowHit: return SoundSynth.Thunk(81, v);
                case Cue.Absorb: return SoundSynth.Swing(420f, 0.35f, 91, v);
                case Cue.StepWalk: return SoundSynth.Step(0.6f, 101, v);
                case Cue.StepRun: return SoundSynth.Step(1f, 102, v);
                case Cue.Jump: return SoundSynth.PushOff(103, v);
                case Cue.AirJump: return SoundSynth.Rush(800f, 0.35f, 104, v);
                case Cue.Land: return SoundSynth.Land(0.8f, 105, v);
                case Cue.LandHard: return SoundSynth.Land(1.5f, 106, v);
                case Cue.Dash: return SoundSynth.Rush(1300f, 0.28f, 107, v);
                case Cue.Roll: return SoundSynth.Roll(108, v);
                case Cue.LedgeGrab: return SoundSynth.Grab(109, v);
                case Cue.Mantle: return SoundSynth.Mantle(110, v);
                case Cue.WallJump: return SoundSynth.PushOff(111, v);
                case Cue.RopeLatch: return SoundSynth.Latch(112, v);
                case Cue.RopeLetGo: return SoundSynth.Rush(700f, 0.3f, 113, v);
                case Cue.RopeSwoosh: return SoundSynth.Rush(550f, 0.45f, 114, v);
                case Cue.RopeCreak: return SoundSynth.Creak(115, v);
                case Cue.BossChop: return Mix(SoundSynth.Land(3f, 131, v), SoundSynth.Clank(210f, 0.5f, 132, v), 0.35f);
                case Cue.BossRoar: return Roar(v);
                case Cue.BossChain: return Mix(SoundSynth.Latch(134, v), SoundSynth.Clank(330f, 0.6f, 135, v), 0.5f);
                case Cue.MeatSplat: return Mix(SoundSynth.Thunk(136, v), SoundSynth.Land(0.7f, 137, v), 0.6f);
                case Cue.BossStep: return SoundSynth.Step(2.6f, 138, v);
                case Cue.Bells: return Mix(SoundSynth.Pluck(1568f + 40f * v, 0.45f, 139, v), SoundSynth.Pluck(2349f - 30f * v, 0.4f, 140, v), 0.8f);   // (two little bells, a fifth apart)
                case Cue.JesterLaugh: return Laugh(v);
                case Cue.JackInBox: return Mix(SoundSynth.Pluck(392f + 20f * v, 0.12f, 151, v), Boing(v), 0.9f);
                case Cue.DoctorCane: return Mix(SoundSynth.Swing(900f, 0.2f, 152, v), SoundSynth.Thunk(153, v), 0.25f);   // (a thin rod's whip and its knock)
                case Cue.CenserSwing: return Mix(SoundSynth.Swing(480f, 0.42f, 154, v), SoundSynth.Latch(155, v), 0.55f);   // (the swing, the chain's rattle)
                case Cue.VialBreak: return Mix(SoundSynth.Clank(2600f + 150f * v, 1.3f, 156, v), SoundSynth.Crack(157, v), 0.7f);   // (glass, bright, shattering)
                case Cue.Cough: return Cough(v);
                case Cue.CrowCaw: return Caw(v);
                case Cue.DoctorVanish: return Mix(SoundSynth.Rush(260f, 0.6f, 158, v), SoundSynth.Dissolve(159, v), 0.4f);   // (a low hiss into nothing)
                case Cue.AxeSwing: return Mix(SoundSynth.Swing(300f + 20f * v, 0.55f, 163, v), SoundSynth.Rush(170f, 0.5f, 164, v), 0.55f);   // (a heavy blade through the air, low)
                case Cue.AxeBite: return Mix(Mix(SoundSynth.Land(2.8f, 165, v), SoundSynth.Clank(150f, 0.7f, 166, v), 0.45f), SoundSynth.Crack(167, v), 0.35f);   // (iron into stone, the stone cracking)
                case Cue.SentenceToll: return Toll(v);
                case Cue.PhantomBlade: return Mix(Pitched(SoundSynth.Rush(1100f, 0.4f, 168, v), 0.8f, 0.4f), SoundSynth.Clank(230f, 0.65f, 169, v), 0.6f);   // (a falling hiss, then the blade)
                case Cue.ExecutionerRage: return Faded(Pitched(Roar(v), 0.78f, 1.7f), 0.2f);   // (deeper than the Butcher's)
                case Cue.SpentGasp: return Gasp(v);
                case Cue.TreeGroan: return Faded(Pitched(Mix(SoundSynth.Creak(171, v), Roar(v), 0.45f), 0.62f, 1.75f), 0.25f);   // (wood straining, a voice in it)
                case Cue.BoughSweep: return Mix(SoundSynth.Swing(210f + 15f * v, 0.6f, 172, v), SoundSynth.Rush(140f, 0.55f, 173, v), 0.6f);   // (a heavy bough through the air)
                case Cue.BarkSplit: return Mix(SoundSynth.Crack(174, v), SoundSynth.Thunk(175, v), 0.6f);   // (bark split, wet wood)
                case Cue.RootBurst: return Mix(Mix(SoundSynth.Land(2.4f, 176, v), SoundSynth.Crack(177, v), 0.6f), SoundSynth.Rush(400f, 0.3f, 178, v), 0.3f);   // (the floor broken from below)
                case Cue.ScytheSwing: return Mix(SoundSynth.Swing(620f + 25f * v, 0.62f, 192, v), SoundSynth.Clank(2200f + 60f * v, 0.35f, 193, v), 0.16f);   // (a long thin blade singing through the air, a faint ring of steel)
                case Cue.ScytheHook: return Mix(Mix(SoundSynth.Latch(194, v), SoundSynth.Clank(950f + 30f * v, 0.9f, 195, v), 0.7f), SoundSynth.Rush(1500f, 0.2f, 196, v), 0.3f);   // (the point bites, iron rings)
                case Cue.HourglassTurn: return Mix(Sand(v), SoundSynth.Pluck(1760f + 40f * v, 0.5f, 197, v), 0.55f);   // (glass knocked, the sand running)
                case Cue.ReaperWhisper: return Whisper(v);
                case Cue.SoulWail: return Wail(v);
                case Cue.GraveToll: return Faded(Pitched(Toll(v), 0.74f, 1.7f), 0.3f);   // (the sentence's bell, deeper: a grave's)
                case Cue.ClockTick: return Mix(Pitched(SoundSynth.Thunk(198, v), 2.4f - 0.35f * (v % 2), 0.2f), SoundSynth.Clank(3100f - 300f * (v % 2), 0.12f, 199, v), 0.35f);   // (tick - tock: a clock's wooden knock)
                default: return SoundSynth.Hit(1f, 1, v);
            }
        }

        /// <summary>The Reaper's whisper: breath through teeth, three syllables without a voice in them, hissing and
        /// dying away - heard as he fades and as he comes out of the dark.</summary>
        static float[] Whisper(int v)
        {
            int n = (int)(0.95f * SoundSynth.Rate);
            var noise = SoundSynth.Noise(n, 200 + v);
            var o = new float[n];
            float lp = 0f, lp2 = 0f;
            var r = new System.Random(201 + v);
            float[] at = { 0.02f, 0.3f + 0.03f * v, 0.58f }, len = { 0.22f, 0.25f, 0.33f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SoundSynth.Rate;
                // the hiss band: high-passed (the slow average taken off) and softened above
                lp += (noise[i] - lp) * 0.08f;
                float hp = noise[i] - lp;
                lp2 += (hp - lp2) * 0.55f;
                float env = 0f;
                for (int k = 0; k < 3; k++)
                {
                    float u = (t - at[k]) / len[k];
                    if (u > 0f && u < 1f) env = Mathf.Max(env, Mathf.Sin(Mathf.PI * u) * (1f - 0.25f * k));
                }
                // a breathy "h" formant under the hiss, wavering
                float formant = 0.35f * Mathf.Sin(2f * Mathf.PI * (900f + 120f * Mathf.Sin(t * 5f)) * t) * (float)(r.NextDouble() * 0.6 + 0.4);
                o[i] = (lp2 + formant * 0.15f) * env;
            }
            return SoundSynth.Normalise(Faded(o, 0.15f));
        }

        /// <summary>A soul's wail: two thin voices, a fifth apart, rising and falling slow and wavering, a breath under
        /// them - risen from the floor.</summary>
        static float[] Wail(int v)
        {
            int n = (int)(1.45f * SoundSynth.Rate);
            var noise = SoundSynth.Noise(n, 210 + v);
            var o = new float[n];
            double p1 = 0, p2 = 0;
            float lp = 0f;
            float f0 = 190f + 18f * v;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SoundSynth.Rate, u = i / (float)n;
                float glide = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.15f))), 1.5f);   // (sin(pi) is a hair below 0: its power was NaN)
                float vib = 1f + 0.03f * Mathf.Sin(2f * Mathf.PI * 5.3f * t) * Mathf.Min(1f, t / 0.3f);
                float f = (f0 + 170f * glide) * vib;
                p1 += 2 * System.Math.PI * f / SoundSynth.Rate;
                p2 += 2 * System.Math.PI * f * 1.498 / SoundSynth.Rate;
                lp += (noise[i] - lp) * 0.05f;
                float voice = (float)(System.Math.Sin(p1) + 0.3 * System.Math.Sin(2 * p1) + 0.45 * System.Math.Sin(p2));
                float env = Mathf.SmoothStep(0f, 1f, u / 0.25f) * (1f - Mathf.SmoothStep(0.65f, 1f, u));
                o[i] = (voice * 0.8f + lp * 1.6f) * env;
            }
            return SoundSynth.Normalise(o);
        }

        /// <summary>Sand running down through the hourglass's neck: a fine grainy trickle, thinning as it runs out.</summary>
        static float[] Sand(int v)
        {
            int n = (int)(1.1f * SoundSynth.Rate);
            var r = new System.Random(220 + v);
            var o = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                // grains: sparse clicks, ever fewer
                float density = 0.5f * (1f - u) + 0.05f;
                float g = r.NextDouble() < density ? (float)(r.NextDouble() * 2.0 - 1.0) : 0f;
                lp += (g - lp) * 0.35f;
                o[i] = (g - lp) * Mathf.SmoothStep(0f, 1f, u / 0.05f) * (1f - Mathf.SmoothStep(0.55f, 1f, u));
            }
            return SoundSynth.Normalise(o);
        }

        /// <summary><paramref name="src"/> played <paramref name="pitch"/> times faster (higher), for <paramref name="seconds"/>.</summary>
        static float[] Pitched(float[] src, float pitch, float seconds)
        {
            int n = Mathf.Min((int)(seconds * SoundSynth.Rate), (int)((src.Length - 2) / pitch));
            var o = new float[Mathf.Max(1, n)];
            for (int i = 0; i < o.Length; i++)
            {
                float f = i * pitch;
                int k = (int)f;
                float u = f - k;
                o[i] = src[k] * (1f - u) + src[k + 1] * u;
            }
            return o;
        }

        /// <summary>Lays <paramref name="part"/> into <paramref name="into"/> at <paramref name="at"/> s, its edges eased.</summary>
        static void Lay(float[] into, float[] part, float at, float gain)
        {
            int start = (int)(at * SoundSynth.Rate), n = part.Length, edge = Mathf.Max(1, Mathf.Min(n / 4, SoundSynth.Rate / 200));
            for (int i = 0; i < n && start + i < into.Length; i++)
            {
                float e = Mathf.Min(1f, Mathf.Min(i, n - 1 - i) / (float)edge);
                into[start + i] += part[i] * gain * e;
            }
        }

        /// <summary>The Jester's cackle: six quick "ha"s from a voice pitched high, each a little lower and softer -
        /// shrill, mocking, dying off.</summary>
        static float[] Laugh(int v)
        {
            var voice = SoundSynth.Hurt(160, v);
            var o = new float[(int)(1.05f * SoundSynth.Rate)];
            for (int i = 0; i < 6; i++)
            {
                var ha = Pitched(voice, 2.1f - 0.11f * i + 0.05f * v, 0.1f + 0.008f * i);
                for (int k = 0; k < ha.Length; k++) ha[k] *= Mathf.Exp(-k / (0.06f * SoundSynth.Rate));   // (a clipped syllable)
                Lay(o, ha, 0.03f + i * (0.15f + 0.01f * i), 1f - 0.1f * i);
            }
            return SoundSynth.Normalise(o);
        }

        /// <summary>A spring let go: a low twang wobbling fast and dying, under the lid's click.</summary>
        static float[] Boing(int v)
        {
            int n = (int)(0.75f * SoundSynth.Rate);
            var o = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SoundSynth.Rate;
                float f = 170f + 25f * v + 95f * Mathf.Sin(2f * Mathf.PI * 11f * t) * Mathf.Exp(-4f * t);
                ph += 2 * System.Math.PI * f / SoundSynth.Rate;
                o[i] = (float)System.Math.Sin(ph) * Mathf.Exp(-3.2f * t) * Mathf.Min(1f, t / 0.004f) + 0.3f * (float)System.Math.Sin(ph * 2.01) * Mathf.Exp(-5f * t);
            }
            return o;
        }

        /// <summary>The Plague Doctor's cough behind his mask: three harsh, hacking bursts, the last weakest.</summary>
        static float[] Cough(int v)
        {
            var voice = SoundSynth.Hurt(161, v);
            var o = new float[(int)(0.95f * SoundSynth.Rate)];
            for (int i = 0; i < 3; i++)
            {
                var b = Pitched(voice, 0.85f + 0.08f * i, 0.16f);
                float peak = 1e-6f;
                foreach (var x in b) peak = Mathf.Max(peak, Mathf.Abs(x));
                for (int k = 0; k < b.Length; k++) b[k] = (float)System.Math.Tanh(5f * b[k] / peak) * Mathf.Exp(-k / (0.07f * SoundSynth.Rate));
                Lay(o, b, 0.02f + i * 0.27f, 1f - 0.22f * i);
            }
            return SoundSynth.Normalise(o);
        }

        /// <summary><paramref name="a"/> eased out over its last <paramref name="seconds"/> (no click where it is cut).</summary>
        static float[] Faded(float[] a, float seconds)
        {
            int n = Mathf.Max(1, (int)(seconds * SoundSynth.Rate));
            for (int i = 0; i < n && i < a.Length; i++) a[a.Length - 1 - i] *= i / (float)n;
            return a;
        }

        /// <summary>The sentence's toll: one deep bell - inharmonic partials over a low hum, ringing out.</summary>
        static float[] Toll(int v)
        {
            int n = (int)(1.6f * SoundSynth.Rate);   // (all sounds under 2 s with the room's tail)
            var o = new float[n];
            float f0 = 98f + 4f * v;
            float[] ratio = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.52f, 3.01f };
            float[] gain = { 0.5f, 1f, 0.6f, 0.45f, 0.4f, 0.25f, 0.18f };
            float[] decay = { 2.2f, 2.6f, 3.2f, 3.6f, 4.2f, 5.5f, 6.5f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SoundSynth.Rate, x = 0f;
                for (int k = 0; k < ratio.Length; k++)
                    x += gain[k] * Mathf.Sin(2f * Mathf.PI * f0 * ratio[k] * t + k) * Mathf.Exp(-decay[k] * t);
                o[i] = x * Mathf.Min(1f, t / 0.003f) * Mathf.Min(1f, (n - i) / (0.25f * SoundSynth.Rate));   // (faded out at its end)
            }
            return SoundSynth.Normalise(o);
        }

        /// <summary>Spent: two heavy breaths drawn through the hood, low and ragged.</summary>
        static float[] Gasp(int v)
        {
            var voice = SoundSynth.Hurt(170, v);
            var o = new float[(int)(1.4f * SoundSynth.Rate)];
            for (int i = 0; i < 2; i++)
            {
                var b = Pitched(voice, 0.55f - 0.04f * i, 0.45f);
                for (int k = 0; k < b.Length; k++)
                {
                    float t = k / (float)b.Length;
                    b[k] *= Mathf.Sin(Mathf.PI * t);   // (swelling and fading, a breath)
                }
                Lay(o, b, 0.05f + i * 0.62f, 1f - 0.25f * i);
            }
            return SoundSynth.Normalise(o);
        }

        /// <summary>A crow's caw: a harsh, high, rasping cry, twice.</summary>
        static float[] Caw(int v)
        {
            var voice = SoundSynth.Hurt(162, v);
            var o = new float[(int)(0.55f * SoundSynth.Rate)];
            for (int i = 0; i < 2; i++)
            {
                var c = Pitched(voice, 2.6f + 0.15f * v - 0.2f * i, 0.17f);
                float peak = 1e-6f;
                foreach (var x in c) peak = Mathf.Max(peak, Mathf.Abs(x));
                for (int k = 0; k < c.Length; k++) c[k] = (float)System.Math.Tanh(7f * c[k] / peak);
                Lay(o, c, 0.02f + i * 0.26f, 1f - 0.25f * i);
            }
            return SoundSynth.Normalise(o);
        }

        /// <summary><paramref name="a"/> with <paramref name="b"/> laid over it at <paramref name="gainB"/>.</summary>
        static float[] Mix(float[] a, float[] b, float gainB)
        {
            var o = new float[Mathf.Max(a.Length, b.Length)];
            for (int i = 0; i < a.Length; i++) o[i] = a[i];
            for (int i = 0; i < b.Length; i++) o[i] += b[i] * gainB;
            return SoundSynth.Normalise(o);
        }

        /// <summary>
        /// The Butcher's roar: a hurt cry slowed to half its pitch and drawn out, so a man's grunt becomes a
        /// giant's bellow muffled by the sack - swelling, then dying away.
        /// </summary>
        static float[] Roar(int v)
        {
            var src = SoundSynth.Hurt(133, v);
            const float slow = 1.9f;   // (under the 2 s every cue keeps)
            int n = (int)(src.Length * slow);
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                float f = i / slow;
                int k = (int)f;
                float u = f - k;
                float x = k + 1 < src.Length ? src[k] * (1f - u) + src[k + 1] * u : 0f;
                float t = i / (float)n;
                o[i] = x * Mathf.SmoothStep(0f, 1f, t / 0.15f) * (1f - Mathf.SmoothStep(0.6f, 1f, t));
            }
            // a bellow is dense, not a spike: driven into a soft saturation, it holds its loudness under its peak
            float peak = 1e-6f;
            foreach (var x in o) peak = Mathf.Max(peak, Mathf.Abs(x));
            for (int i = 0; i < n; i++) o[i] = (float)System.Math.Tanh(4f * o[i] / peak);
            return SoundSynth.Normalise(o);
        }

        /// <summary>The samples of a loop (seamless).</summary>
        public static float[] Make(Loop loop)
        {
            switch (loop)
            {
                case Loop.Slide: return SoundSynth.ScrapeLoop(750f, 1.6f, 121, 0.9f);
                case Loop.WallSlide: return SoundSynth.ScrapeLoop(600f, 1.6f, 122, 0.7f);
                case Loop.Glide: return SoundSynth.WindLoop(420f, 2.5f, 124);
                default: return SoundSynth.AmbienceLoop(12f, 125);
            }
        }

        static readonly Dictionary<Loop, AudioClip> loopClips = new Dictionary<Loop, AudioClip>();

        /// <summary>Every cue's variants and every loop have been made (for tests).</summary>
        public static bool Warm { get; private set; }

        /// <summary>
        /// Makes every sound ahead, from the moment the sounds are first needed: the samples on a worker thread (the
        /// synthesis is plain arithmetic; the ruin's 12 s alone take over half a second), the clips from them on the
        /// main thread, a few a frame. Made on first use, a sound cost a hitch and its garbage in the middle of play.
        /// </summary>
        public static void WarmUp() { var _ = Instance; }

        readonly struct Made
        {
            public readonly bool isLoop; public readonly Cue cue; public readonly int variant; public readonly Loop loop;
            public readonly float[] samples; public readonly float gain;
            public Made(bool isLoop, Cue cue, int variant, Loop loop, float[] samples, float gain)
            { this.isLoop = isLoop; this.cue = cue; this.variant = variant; this.loop = loop; this.samples = samples; this.gain = gain; }
        }

        IEnumerator MakeAhead()
        {
            var made = new System.Collections.Concurrent.ConcurrentQueue<Made>();
            var work = System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    // (the ruin first: it is heard the moment he is in it; then what is heard most)
                    foreach (Loop l in new[] { Loop.Ambience, Loop.Slide, Loop.WallSlide, Loop.Glide })
                    {
                        var x = Make(l);
                        made.Enqueue(new Made(true, default, 0, l, x, GainFor(x, Level(l))));
                    }
                    foreach (Cue c in System.Enum.GetValues(typeof(Cue)))
                        for (int v = 0; v < Variants(c); v++)
                        {
                            var x = Make(c, v);
                            made.Enqueue(new Made(false, c, v, default, x, GainFor(x, Level(c))));
                        }
                }
                catch (System.Exception e) { Debug.LogException(e); }
            });
            var clock = new System.Diagnostics.Stopwatch();
            while (true)
            {
                clock.Restart();
                while (clock.ElapsedMilliseconds < 2 && made.TryDequeue(out var m))
                {
                    if (m.isLoop)
                    {
                        if (!loopClips.ContainsKey(m.loop)) { loopClips[m.loop] = ToClip("cv_loop_" + m.loop, m.samples); loopGains[m.loop] = m.gain; }
                    }
                    else if (!clips.ContainsKey((m.cue, m.variant)))
                    {
                        clips[(m.cue, m.variant)] = ToClip("cv_" + m.cue + "_" + m.variant, m.samples);
                        gains[(m.cue, m.variant)] = m.gain;
                    }
                }
                if (work.IsCompleted && made.IsEmpty) break;
                yield return null;
            }
            if (work.IsFaulted) Debug.LogException(work.Exception);
            Warm = true;
        }

        static AudioClip LoopClip(Loop loop)
        {
            if (loopClips.TryGetValue(loop, out var c) && c != null) return c;
            var x = Make(loop);   // (not made ahead yet: made now)
            c = ToClip("cv_loop_" + loop, x);
            loopClips[loop] = c;
            loopGains[loop] = GainFor(x, Level(loop));
            return c;
        }

        static AudioClip Clip(Cue cue, int variant)
        {
            if (clips.TryGetValue((cue, variant), out var c) && c != null) return c;
            var x = Make(cue, variant);   // (not made ahead yet: made now)
            c = ToClip("cv_" + cue + "_" + variant, x);
            clips[(cue, variant)] = c;
            gains[(cue, variant)] = GainFor(x, Level(cue));
            return c;
        }

        static AudioClip ToClip(string name, float[] data)
        {
            var c = AudioClip.Create(name, data.Length, 1, SoundSynth.Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static GameSound Instance
        {
            get
            {
                if (instance != null) return instance;
                var go = new GameObject("GameSound");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<GameSound>();
                instance.voices = new AudioSource[Voices];
                for (int i = 0; i < Voices; i++) instance.voices[i] = instance.NewSource(false);
                instance.voiceCue = new Cue[Voices];
                instance.voiceFade = new float[Voices];
                instance.StartCoroutine(instance.MakeAhead());
                return instance;
            }
        }

        AudioSource NewSource(bool loop)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;   // (a side-on game: the fight is heard in front, not placed in space)
            return src;
        }

        /// <summary>A variant other than the one last played, at random.</summary>
        static int PickVariant(Cue cue)
        {
            int n = Variants(cue);
            lastVariant.TryGetValue(cue, out int last);
            int v = Random.Range(0, n);
            if (n > 1 && v == last) v = (v + 1 + Random.Range(0, n - 1)) % n;
            lastVariant[cue] = v;
            return v;
        }

        /// <summary>Plays <paramref name="cue"/> (<paramref name="loudness"/> 0..1 scales it further).</summary>
        public static void Play(Cue cue, float loudness = 1f)
        {
            Last = cue;
            Played++;
            Count.TryGetValue(cue, out int k);
            Count[cue] = k + 1;
            float volume = GameSettings.EffectsLevel * Mathf.Clamp01(loudness);
            if (volume <= 0.001f) return;
            var self = Instance;
            var src = self.voices[self.nextVoice];
            self.nextVoice = (self.nextVoice + 1) % Voices;
            int v = PickVariant(cue);
            self.voiceCue[self.nextVoice == 0 ? Voices - 1 : self.nextVoice - 1] = cue;
            self.voiceFade[self.nextVoice == 0 ? Voices - 1 : self.nextVoice - 1] = 0f;
            src.clip = Clip(cue, v);
            // (a little louder or softer each time, within 1.5 dB: no two steps alike)
            src.volume = Mathf.Min(1f, volume * gains[(cue, v)] * Random.Range(0.84f, 1f));
            src.pitch = Random.Range(0.95f, 1.05f);
            src.Play();
        }

        /// <summary>
        /// Keeps a loop going at <paramref name="loudness"/> (0..1; 0 lets it fade out) and <paramref name="pitch"/>.
        /// Call it every frame while the thing lasts.
        /// </summary>
        public static void SetLoop(Loop loop, float loudness, float pitch = 1f)
        {
            if (loudness <= 0f && instance == null) return;
            var self = Instance;
            if (!self.loops.TryGetValue(loop, out var src))
            {
                src = self.NewSource(true);
                src.clip = LoopClip(loop);
                src.volume = 0f;
                self.loops[loop] = src;
            }
            self.loopWanted[loop] = Mathf.Min(1f, Mathf.Clamp01(loudness) * loopGains[loop] * GameSettings.EffectsLevel);
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            if (loudness > 0f && !src.isPlaying)
            {
                src.time = Random.Range(0f, src.clip.length * 0.9f);   // (never from the same place)
                src.Play();
            }
        }

        /// <summary>
        /// Lets <paramref name="cue"/> die away within <paramref name="seconds"/> wherever it is playing: a blade that
        /// strikes something stops cutting the air (its whoosh ran on under the blow, as if pasted on).
        /// </summary>
        public static void Cut(Cue cue, float seconds = 0.05f)
        {
            if (instance == null) return;
            for (int i = 0; i < Voices; i++)
                if (instance.voiceCue[i] == cue && instance.voices[i].isPlaying)
                    instance.voiceFade[i] = instance.voices[i].volume / Mathf.Max(0.005f, seconds);
        }

        /// <summary>Is <paramref name="cue"/> sounding now, and how loud (for tests).</summary>
        public static float Sounding(Cue cue)
        {
            if (instance == null) return 0f;
            float v = 0f;
            for (int i = 0; i < Voices; i++)
                if (instance.voiceCue[i] == cue && instance.voices[i].isPlaying) v = Mathf.Max(v, instance.voices[i].volume);
            return v;
        }

        /// <summary>How loud a loop is now (for tests).</summary>
        public static float LoopLevel(Loop loop) => instance != null && instance.loops.TryGetValue(loop, out var s) && s.isPlaying ? s.volume : 0f;

        void Update()
        {
            for (int i = 0; i < Voices; i++)
            {
                if (voiceFade[i] <= 0f) continue;
                var s = voices[i];
                s.volume = Mathf.MoveTowards(s.volume, 0f, voiceFade[i] * Time.unscaledDeltaTime);
                if (s.volume <= 0.0005f) { s.Stop(); voiceFade[i] = 0f; }
            }
            foreach (var kv in loops)
            {
                loopWanted.TryGetValue(kv.Key, out float want);
                var src = kv.Value;
                // (fade in fast, out a little slower: a scrape stops with the slide, not with a click)
                float rate = want > src.volume ? 8f : 5f;
                src.volume = Mathf.MoveTowards(src.volume, want, rate * Time.unscaledDeltaTime);
                if (src.volume <= 0.001f && want <= 0f && src.isPlaying) src.Stop();
                loopWanted[kv.Key] = 0f;   // (kept only while someone keeps asking for it)
            }
        }

        /// <summary>Tests: forget what was played.</summary>
        public static void ResetCount() { Last = null; Played = 0; Count.Clear(); }

        void OnDestroy() { if (instance == this) instance = null; }
    }
}
