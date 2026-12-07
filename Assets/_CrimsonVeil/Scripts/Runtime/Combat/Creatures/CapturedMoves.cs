using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>(v0.221.0) A measured beat of a captured move (<see cref="BakedMotion"/>).</summary>
    public enum Beat { Start, LeadIn, MoveFrom, StrikeFrom, StrikeAt, StrikeTo, MoveTo, End }

    /// <summary>(v0.221.0) Which captured move a creature's state plays, from which beat to which, and how much of it the
    /// arms take (0: the creature's own arms, its weapon kept in sight).</summary>
    public struct MoveCue
    {
        public string state, move;
        public Beat from, to;
        public float arms, weight;
        public MoveCue(string state, string move, Beat from, Beat to, float arms = 1f, float weight = 1f)
        { this.state = state; this.move = move; this.from = from; this.to = to; this.arms = arms; this.weight = weight; }
    }

    /// <summary>
    /// (v0.221.0, the user: "pokračuj u ostatních") The captured moves of a creature played by its states, as the
    /// Executioner's (v0.220.0) but from a table: each state names a move and the span of it between two of its beats;
    /// the recovery runs on the last move a little way and lets go. Call <see cref="Restore"/> before the body is posed
    /// each frame and <see cref="Play"/> after it, before the hands and the weapon.
    /// </summary>
    public sealed class CapturedMoves
    {
        readonly MotionTrack track;
        readonly Dictionary<string, MoveCue> cues = new Dictionary<string, MoveCue>();
        readonly HashSet<string> recover = new HashSet<string>();
        string lastMove; float lastT, lastArms = 1f;
        /// <summary>How far on through the move a recovery runs, s.</summary>
        public float RunOn = 0.25f;
        /// <summary>Whether any creature plays its captured moves (tests and clips compare them off).</summary>
        public static bool On = true;

        public CapturedMoves(Transform model, BakedMotion[] moves, IEnumerable<MoveCue> table, float twist = 0.6f, float spread = 0.4f, params string[] recoverStates)
        {
            track = new MotionTrack(model, moves, twist, spread);
            if (table != null) foreach (var c in table) cues[c.state] = c;
            foreach (var r in recoverStates) recover.Add(r);
        }

        public bool Ready => track.Count > 0;
        /// <summary>The move on the body now (its name), or null.</summary>
        public string Now => track.Current != null && track.Weight > 0f ? track.Current.name : null;
        /// <summary>How much of the move is on the body, and how much of it the arms take, 0-1.</summary>
        public float Weight => track.Weight;
        public float ArmWeight => track.Weight * track.Arms;

        public void Restore() => track.Restore();

        /// <summary>Where in the move the beat falls, s.</summary>
        public static float At(BakedMotion m, Beat b)
        {
            switch (b)
            {
                case Beat.LeadIn: return m.leadIn;
                case Beat.MoveFrom: return m.moveFrom;
                case Beat.StrikeFrom: return m.strikeFrom;
                case Beat.StrikeAt: return m.strikeAt;
                case Beat.StrikeTo: return m.strikeTo;
                case Beat.MoveTo: return m.moveTo;
                case Beat.End: return m.Length;
                default: return 0f;
            }
        }

        /// <summary>The state's move at <paramref name="progress"/> (0-1 through the state) laid on the body.</summary>
        public void Play(string state, float progress, bool mirror, float dt)
        {
            if (!Ready) return;
            BakedMotion m = null; float t = 0f, want = 0f, arms = 1f;
            progress = Mathf.Clamp01(progress);
            if (state != null && cues.TryGetValue(state, out var c) && (m = track[c.move]) != null)
            {
                t = Mathf.Lerp(At(m, c.from), At(m, c.to), progress);
                want = c.weight; arms = c.arms;
                lastMove = c.move; lastT = t; lastArms = arms;
            }
            else if (state != null && recover.Contains(state) && (m = track[lastMove]) != null)
            {
                t = Mathf.Lerp(lastT, Mathf.Min(m.Length, lastT + RunOn), progress);
                want = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, progress));
                arms = lastArms;
            }
            else lastMove = null;   // (a state played some other way: its recovery is not this table's)
            if (!On) m = null;
            track.DriveArms(arms, dt);
            track.Drive(m, t, m != null ? want : 0f, mirror, dt);
            track.Apply();
        }
    }
}
