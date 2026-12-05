using CrimsonVeil.Player;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// (v0.216.0, the user: "vylepši pohyby bossů a nepřátel") The Butcher's captured moves - Meshy's motions from text,
    /// baked onto his own bones (Editor BossMocapBaker) - and which of them a state plays, where in it, so the clip's
    /// blow lands when the game's does. Until then he moved by sine curves and hinges: no load, no follow-through, no
    /// weight. Engine independent.
    /// </summary>
    public static class ButcherMoves
    {
        /// <summary>The clips' keys ("HeavyWalk", not "Walk": the hero's walk is paced by his own speed).</summary>
        public const string Chop = "Chop", Sweep = "Sweep", Walk = "HeavyWalk";
        /// <summary>The mirrored clip's key ending: the cleaver in his left hand.</summary>
        public const string LeftHand = "_L";

        /// <summary>A span of a clip a state is played over (0..1 of the clip).</summary>
        public struct Span
        {
            public string key;
            public float from, to;
            /// <summary>How much of him the clip poses (the rest: the procedural pose).</summary>
            public float weight;
            public Span(string key, float from, float to, float weight = 1f) { this.key = key; this.from = from; this.to = to; this.weight = weight; }
            public float At(float t) => Mathf.Lerp(from, to, Mathf.Clamp01(t));
        }

        // The overhead chop (4 s): the cleaver up over his head by 0.15-0.25, down through 0.30-0.45 (the hand on the
        // floor at 0.45), bent over it to 0.75, up again by 0.95. Captured, he squats right down over the blade - his head
        // a metre off the floor: blended with the procedural stoop over it he stays the giant he is.
        public static readonly Span ChopWindup = new Span(Chop, 0.04f, 0.24f), ChopBlow = new Span(Chop, 0.26f, 0.45f, 0.8f),
                                    ChopStuck = new Span(Chop, 0.45f, 0.62f, 0.65f), ChopRecover = new Span(Chop, 0.78f, 1f, 0.8f);
        // The sweep (3.5 s): drawn back low by 0.15, round and forward high by 0.25-0.32, through and down by 0.45, out to
        // his side by 0.65, back up by 0.85.
        public static readonly Span SweepWindup = new Span(Sweep, 0.02f, 0.20f), SweepBlow = new Span(Sweep, 0.20f, 0.62f),
                                    SweepRecover = new Span(Sweep, 0.62f, 0.9f);

        /// <summary>The span a state plays (false: the procedural pose alone). <paramref name="lastBlow"/>: the clip of
        /// the blow he recovers from.</summary>
        public static bool SpanOf(Butcher.State s, string lastBlow, out Span span)
        {
            switch (s)
            {
                case Butcher.State.ChopWindup: span = ChopWindup; return true;
                case Butcher.State.Chop: span = ChopBlow; return true;
                case Butcher.State.Stuck: span = ChopStuck; return true;
                case Butcher.State.SweepWindup: span = SweepWindup; return true;
                case Butcher.State.Sweep: span = SweepBlow; return true;
                case Butcher.State.Recover:
                    if (lastBlow == Chop) { span = ChopRecover; return true; }
                    if (lastBlow == Sweep) { span = SweepRecover; return true; }
                    break;
            }
            span = default;
            return false;
        }

        /// <summary>Whether the state is a walk (the heavy gait clip, paced by the ground covered).</summary>
        public static bool Walks(Butcher.State s) => s == Butcher.State.Walk || s == Butcher.State.FeedWalk;

        /// <summary>What his captured motion plays this frame: a blow's span by the state's progress, else the heavy walk
        /// by how fast he goes, else nothing (the procedural pose). <paramref name="leftHand"/>: the mirrored clips.</summary>
        public static HeroMocap.Choice Choose(Butcher.State s, float progress, string lastBlow, float moving, float speed, bool leftHand)
        {
            string side = leftHand ? LeftHand : "";
            if (SpanOf(s, lastBlow, out var span))
                return new HeroMocap.Choice { key = span.key + side, driven = true, time01 = span.At(progress), weight = span.weight };
            if (Walks(s) && moving > 0.05f)
                return new HeroMocap.Choice { key = Walk + side, key2 = Walk + side, gait = true, speed = speed, weight = Mathf.Clamp01(moving * 1.5f) };
            return HeroMocap.Choice.None;
        }
    }
}
