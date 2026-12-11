using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// (v0.238.0, the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd. Teď
    /// víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane" - "můžou vyrážet i věci z podlahy nebo
    /// naopak padat ve vlnách ze stropu") The shapes of a boss's waves over its hall - where along the floor each thing bursts
    /// out or falls, and when - engine independent. A wave is a row of cells, each a place and a delay from the wave's start;
    /// every cell gives its own warning (<see cref="Warning"/>) before it strikes, so the warnings run ahead of the wave.
    /// <list type="bullet">
    /// <item><b>Run</b>: from a point on to both ends of the hall, quicker than the hero runs - jumped or dashed through.</item>
    /// <item><b>Echo</b> (v0.245.0): a run coming back from the ends of the hall, a while after it reached them.</item>
    /// <item><b>Comb</b>: the whole row at once but for a gap away from the hero - reached within the warning.</item>
    /// <item><b>Alternate</b>: every other cell, then the others, in a beat - stepped from one to the next.</item>
    /// </list>
    /// <para><b>Fair play</b> (v0.247.0, the user: "boss fight taky musí být hratelný. Teď mi přijde že věci co padají ze
    /// stropu nebo naopak vyskakují ze země mi nedávají moc šanci se jim vyhnout. Někdy dokonce oboje pošle přímo proti
    /// sobě. A to je fakt nehratelné") - the rules every boss's waves keep:</para>
    /// <list type="bullet">
    /// <item>Each cell says so a full <see cref="Warning"/> s before it strikes; a comb, whose gap has to be run to,
    /// <see cref="CombWarning"/> s.</item>
    /// <item>One thing at a time: what a call lets loose comes one after the other - the next begins
    /// <see cref="Breather"/> s after the last of the one before is over (<see cref="Schedule.Add"/>) - never floor and
    /// ceiling against each other.</item>
    /// <item>Between calls the hall rests: the boss's count to its next wave runs only once the last is over
    /// (<see cref="Rest"/>).</item>
    /// <item>What a boss drops on the hero of its own (a hook, a blade, a noose) waits while a wave is in the hall
    /// (<see cref="Schedule.Live"/>), and it starts no blow at him while its wave is at him
    /// (<see cref="Schedule.Presses"/>).</item>
    /// <item>What bursts from the floor in a run strikes only as it bursts, so a jump a little early or late still clears
    /// it (<see cref="JumpWindow"/> s to press it in); beats that take turns leave <see cref="BeatAfter"/> s to step
    /// across; a comb's rows leave <see cref="RowRoom"/> s to run to the next gap.</item>
    /// </list>
    /// </summary>
    public static class ArenaWaves
    {
        /// <summary>How long before it strikes each cell says so. (v0.247.0: 0.7 s till then - too short to read and
        /// answer, the more so on a phone.)</summary>
        public const float Warning = 1.0f;
        /// <summary>(v0.247.0) How long a comb says so: its gap is some way off and has to be run to.</summary>
        public const float CombWarning = 1.3f;
        /// <summary>(v0.247.0) Between the last of one wave being over and the first warning of the next in the same call.</summary>
        public const float Breather = 0.8f;
        /// <summary>(v0.247.0) In beats that take turns: how long after one set's warning is up the other's begins, so a
        /// beat is <see cref="Warning"/> and this. What struck is over before the other strikes: the time to step across
        /// onto it is the beat less how long a cell is in the hall (measured in WaveFairnessTests).</summary>
        public const float BeatAfter = 0.5f;
        /// <summary>(v0.247.0) In a comb of rows: how long at least to run from one row's gap to the next, once the row
        /// that struck is out of the way.</summary>
        public const float RowRoom = 0.9f;
        /// <summary>(v0.247.0) How long a window at least the hero has to press his jump in, to clear what runs along the
        /// floor (standing where he is, the jump held).</summary>
        public const float JumpWindow = 0.3f;
        /// <summary>(v0.247.0) A boss starts no blow at the hero while a cell within <see cref="PressReach"/> m of him
        /// strikes within <see cref="PressAhead"/> s (or is striking).</summary>
        public const float PressReach = 3.5f, PressAhead = 1.3f;
        /// <summary>(v0.247.0) What a boss drops on the hero of its own waits this long after its wave is over.</summary>
        public const float AloneAfter = 1.2f;

        /// <summary>(v0.247.0) How long the hall rests after a wave is over before the boss calls the next, in each of its
        /// phases (till then counted from the call itself: under a fifth of its life the next wave came while the last
        /// was still in the hall).</summary>
        public static float Rest(int phase) => phase >= 3 ? 3.5f : phase >= 2 ? 4.5f : 6f;
        /// <summary>How near the hall's walls cells reach.</summary>
        public const float WallMargin = 0.45f;
        /// <summary>The hall as far as it is looked for either way (beyond that the wave stops). (v0.245.0: 24 m till then -
        /// a boss by one wall of its 40 m hall left the far end of it out of its waves: now the whole hall from either end.)</summary>
        public const float FarthestWall = 42f;
        /// <summary>(v0.245.0) How far a boss knows the hero once the fight is on: anywhere in its hall (48 m, as it was
        /// since v0.239.0).</summary>
        public const float HallSight = 48f;

        public readonly struct Cell
        {
            public readonly float x, delay;
            public Cell(float x, float delay) { this.x = x; this.delay = delay; }
            public override string ToString() => $"({x:0.00} @{delay:0.00})";
        }

        /// <summary>(v0.247.0) When the last of <paramref name="cells"/> is over, s from the wave's start: each warns for
        /// <paramref name="warning"/> s from its delay, then strikes and is in the way for <paramref name="lasts"/> s.</summary>
        public static float Ends(IReadOnlyList<Cell> cells, float warning, float lasts)
        {
            float end = 0f;
            for (int i = 0; i < cells.Count; i++) end = Mathf.Max(end, cells[i].delay + warning + lasts);
            return end;
        }

        /// <summary>
        /// (v0.247.0, the user: "někdy dokonce oboje pošle přímo proti sobě. A to je fakt nehratelné") What a boss's waves
        /// hold its hall with, engine independent: every cell it let loose, with when it strikes and when it is over, on
        /// the boss's own clock (<see cref="Tick"/>). By it the boss lets its next wave loose only after the last
        /// (<see cref="Add"/> gives when), rests between its calls (<see cref="Live"/>), drops nothing of its own on the
        /// hero meanwhile and starts no blow at him while its wave is at him (<see cref="Presses"/>).
        /// </summary>
        public sealed class Schedule
        {
            struct Entry { public float x, half, strikes, over; }
            readonly List<Entry> entries = new List<Entry>();
            float clock, quiet = Long;
            const float Long = 1e6f;

            /// <summary>Whether anything of its waves is still to come or in the hall.</summary>
            public bool Live => entries.Count > 0;
            /// <summary>How long till the last of it is over (0 with none).</summary>
            public float Left
            {
                get { float end = clock; foreach (var e in entries) end = Mathf.Max(end, e.over); return end - clock; }
            }
            /// <summary>How long the hall has been quiet since its last wave was over (very long before the first).</summary>
            public float Quiet => Live ? 0f : quiet;

            public void Tick(float dt)
            {
                if (dt <= 0f) return;
                bool was = Live;
                clock += dt;
                for (int i = entries.Count - 1; i >= 0; i--) if (entries[i].over <= clock) entries.RemoveAt(i);
                if (Live || was) quiet = 0f;
                else if (quiet < Long) quiet += dt;
            }

            /// <summary>
            /// A wave let loose now: each of <paramref name="cells"/> (struck <paramref name="half"/> m each way) warns
            /// for <paramref name="warning"/> s from its delay, then strikes and is in the way for <paramref name="lasts"/>
            /// s. Gives when the last of them is over, s from now - the delay of whatever comes after it, less its
            /// <see cref="Breather"/>.
            /// </summary>
            public float Add(IReadOnlyList<Cell> cells, float half, float warning, float lasts)
            {
                float end = 0f;
                for (int i = 0; i < cells.Count; i++)
                {
                    var c = cells[i];
                    float strikes = c.delay + warning, over = strikes + lasts;
                    entries.Add(new Entry { x = c.x, half = half, strikes = clock + strikes, over = clock + over });
                    end = Mathf.Max(end, over);
                }
                return end;
            }

            /// <summary>(v0.248.0) The hall held for <paramref name="seconds"/> from now with nothing in it: a wave of the
            /// same call still to come, whose places are chosen only as it begins - a comb's gap by where the hero
            /// stands then, not where he stood at the call. It presses on no one.</summary>
            public void Hold(float seconds)
            {
                if (seconds <= 0f) return;
                entries.Add(new Entry { x = 0f, half = -Long, strikes = clock + seconds, over = clock + seconds });
            }

            /// <summary>Something that sweeps the hall from <paramref name="fromX"/> to <paramref name="toX"/> at
            /// <paramref name="speed"/> m/s (a pack of rats, a row of crows), <paramref name="half"/> m long each way,
            /// setting off <paramref name="startsIn"/> s from now. Gives when it reaches the end, s from now.</summary>
            public float AddSweep(float fromX, float toX, float speed, float half, float startsIn)
            {
                if (speed <= 0f) return startsIn;
                float length = Mathf.Abs(toX - fromX), dir = Mathf.Sign(toX - fromX), pass = 2f * half / speed;
                int n = Mathf.Max(1, Mathf.CeilToInt(length / Mathf.Max(0.5f, half)));
                for (int k = 0; k <= n; k++)
                {
                    float d = length * k / n, at = startsIn + Mathf.Max(0f, d - half) / speed;
                    entries.Add(new Entry { x = fromX + dir * d, half = half, strikes = clock + at, over = clock + at + pass });
                }
                return startsIn + length / speed;
            }

            /// <summary>Whether its wave is at whoever stands at <paramref name="x"/>: a cell within
            /// <paramref name="reach"/> m of him striking now or within <paramref name="ahead"/> s.</summary>
            public bool Presses(float x, float reach = PressReach, float ahead = PressAhead)
            {
                foreach (var e in entries)
                    if (Mathf.Abs(e.x - x) < reach + e.half && e.strikes - clock < ahead && e.over > clock) return true;
                return false;
            }

            /// <summary>Its boss fell, or the fight is over: nothing is held any more.</summary>
            public void Clear() { entries.Clear(); quiet = Long; }
        }

        /// <summary>
        /// A wave running from <paramref name="fromX"/> on to both ends of the hall at <paramref name="speed"/> m/s, a cell
        /// every <paramref name="spacing"/> m (one at <paramref name="fromX"/> itself), each striking as the wave reaches it.
        /// </summary>
        public static List<Cell> Run(float left, float right, float fromX, float spacing, float speed, float startDelay = 0f)
        {
            var cells = new List<Cell>();
            if (spacing <= 0f || speed <= 0f || right <= left) return cells;
            fromX = Mathf.Clamp(fromX, left, right);
            int back = Mathf.FloorToInt((fromX - left) / spacing + 1e-4f), on = Mathf.FloorToInt((right - fromX) / spacing + 1e-4f);
            for (int k = -back; k <= on; k++)
            {
                float x = fromX + k * spacing;
                cells.Add(new Cell(x, startDelay + Mathf.Abs(x - fromX) / speed));
            }
            return cells;
        }

        /// <summary>
        /// (v0.245.0) A run coming back: the cells of <see cref="Run"/> (with the same <paramref name="startDelay"/> and
        /// <paramref name="speed"/>) struck again from the end of the hall in to <paramref name="fromX"/>, each side setting
        /// off <paramref name="pause"/> s after the run out reached its last cell - so at any place it comes back no sooner
        /// than <paramref name="pause"/> s after it went by (the cell at <paramref name="fromX"/> itself it leaves out).
        /// </summary>
        public static List<Cell> Echo(float left, float right, float fromX, float spacing, float speed, float pause, float startDelay = 0f)
        {
            var cells = new List<Cell>();
            if (spacing <= 0f || speed <= 0f || right <= left) return cells;
            fromX = Mathf.Clamp(fromX, left, right);
            int back = Mathf.FloorToInt((fromX - left) / spacing + 1e-4f), on = Mathf.FloorToInt((right - fromX) / spacing + 1e-4f);
            for (int k = -back; k <= on; k++)
            {
                if (k == 0) continue;
                float x = fromX + k * spacing, end = k < 0 ? back * spacing : on * spacing;
                cells.Add(new Cell(x, startDelay + end / speed + pause + (end - Mathf.Abs(x - fromX)) / speed));
            }
            return cells;
        }

        /// <summary>
        /// The whole row at once, a cell every <paramref name="spacing"/> m from end to end, but none within
        /// <paramref name="gapHalf"/> of <paramref name="gapX"/>.
        /// </summary>
        public static List<Cell> Comb(float left, float right, float spacing, float gapX, float gapHalf, float startDelay = 0f)
        {
            var cells = new List<Cell>();
            if (spacing <= 0f || right <= left) return cells;
            int n = Mathf.FloorToInt((right - left) / spacing + 1e-4f);
            float first = left + (right - left - n * spacing) * 0.5f;   // (the row centred in the hall)
            for (int k = 0; k <= n; k++)
            {
                float x = first + k * spacing;
                if (Mathf.Abs(x - gapX) < gapHalf) continue;
                cells.Add(new Cell(x, startDelay));
            }
            return cells;
        }

        /// <summary>
        /// Every other cell, then the others, <paramref name="beats"/> times in all, <paramref name="beat"/> s apart: the
        /// place that was safe is struck next.
        /// </summary>
        public static List<Cell> Alternate(float left, float right, float spacing, float beat, int beats, float startDelay = 0f)
        {
            var cells = new List<Cell>();
            if (spacing <= 0f || right <= left) return cells;
            int n = Mathf.FloorToInt((right - left) / spacing + 1e-4f);
            float first = left + (right - left - n * spacing) * 0.5f;
            for (int b = 0; b < beats; b++)
                for (int k = b % 2; k <= n; k += 2)
                    cells.Add(new Cell(first + k * spacing, startDelay + b * beat));
            return cells;
        }

        /// <summary>
        /// Where a comb leaves its gap: <paramref name="reach"/> m from the hero, so he must move to it, on his side away
        /// from the boss at <paramref name="bossX"/> (not driven into its reach; right by it, the side with more of the
        /// hall), or, with too little room there, the other; within the hall.
        /// </summary>
        public static float GapFor(float heroX, float left, float right, float gapHalf, float reach, float bossX)
        {
            float lo = left + gapHalf, hi = right - gapHalf;
            if (hi <= lo) return (left + right) * 0.5f;
            int side = Mathf.Abs(heroX - bossX) > 0.5f ? (heroX > bossX ? 1 : -1) : (right - heroX >= heroX - left ? 1 : -1);
            float x = heroX + side * reach;
            if (x < lo || x > hi) x = heroX - side * reach;
            return Mathf.Clamp(x, lo, hi);
        }

        /// <summary>
        /// (v0.243.0 the Executioner's rows of blades, shared since v0.245.0) Where each of <paramref name="rows"/> combs
        /// leaves its gap: the first some way from the hero, on his side away from the boss (<see cref="GapFor"/>); each next
        /// one <paramref name="step"/> m on toward the boss - no standing off - but never within <paramref name="nearHim"/> m
        /// of him (then back the other way), and always within the hall.
        /// </summary>
        public static float[] Gaps(int rows, float heroX, float left, float right, float bossX, float gapHalf, float reach, float step, float nearHim)
        {
            var gaps = new float[Mathf.Max(1, rows)];
            float lo = left + WallMargin + gapHalf, hi = right - WallMargin - gapHalf;
            gaps[0] = Mathf.Clamp(GapFor(heroX, left, right, gapHalf, reach, bossX), lo, hi);
            float dir = Mathf.Sign(bossX - gaps[0] + 0.001f);
            for (int i = 1; i < gaps.Length; i++)
            {
                // a step on toward him, else back the other way; cramped between him and a wall, as near a step as the
                // room on this side of him allows (never past him: the hero would have to get by him)
                float prev = gaps[i - 1], side = Mathf.Sign(prev - bossX + 0.001f), best = prev, score = float.MaxValue;
                foreach (float c in new[] { prev + dir * step, prev - dir * step, lo, hi, bossX - nearHim, bossX + nearHim })
                {
                    if (c < lo - 1e-4f || c > hi + 1e-4f || Mathf.Abs(c - bossX) < nearHim - 1e-4f || Mathf.Sign(c - bossX + 0.001f) != side) continue;
                    float s = Mathf.Abs(Mathf.Abs(c - prev) - step) + (Mathf.Sign(c - prev) == dir ? 0f : 0.01f);
                    if (s < score) { score = s; best = c; }
                }
                if (Mathf.Abs(best - prev) > 1e-3f) dir = Mathf.Sign(best - prev);
                gaps[i] = Mathf.Clamp(best, lo, hi);
            }
            return gaps;
        }

        /// <summary>
        /// The hall around <paramref name="at"/>: the nearest solid wall either way at waist height (a creature or the hero
        /// is not one), less <see cref="WallMargin"/>; open to <see cref="FarthestWall"/> where none.
        /// </summary>
        public static void Hall(Vector3 at, out float left, out float right)
        {
            Vector3 from = at + Vector3.up * 1.0f;
            left = at.x - FarthestWall; right = at.x + FarthestWall;
            foreach (var h in Physics.RaycastAll(from, Vector3.left, FarthestWall, ~0, QueryTriggerInteraction.Ignore))
                if (CreatureMotion.IsObstacle(h.collider, null) && h.point.x > left) left = h.point.x;
            foreach (var h in Physics.RaycastAll(from, Vector3.right, FarthestWall, ~0, QueryTriggerInteraction.Ignore))
                if (CreatureMotion.IsObstacle(h.collider, null) && h.point.x < right) right = h.point.x;
            left += WallMargin; right -= WallMargin;
        }

        /// <summary>The floor under <paramref name="x"/>, looked for down from <paramref name="fromY"/>.</summary>
        public static float FloorAt(float x, float fromY, float fallback)
        {
            float best = float.MaxValue, y = fallback;
            foreach (var h in Physics.RaycastAll(new Vector3(x, fromY, 0f), Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore))
                if (CreatureMotion.IsObstacle(h.collider, null) && h.distance < best) { best = h.distance; y = h.point.y; }
            return y;
        }

        /// <summary>The ceiling over <paramref name="x"/> (a beam, a roof), looked for up from <paramref name="fromY"/>.</summary>
        public static float CeilingAt(float x, float fromY, float fallback)
        {
            float best = float.MaxValue, y = fallback;
            foreach (var h in Physics.RaycastAll(new Vector3(x, fromY, 0f), Vector3.up, 16f, ~0, QueryTriggerInteraction.Ignore))
                if (CreatureMotion.IsObstacle(h.collider, null) && h.distance < best) { best = h.distance; y = h.point.y; }
            return y;
        }

        /// <summary>
        /// The hero's body as it stands now - crouched or sliding it is low (the controller's own height): its middle, its
        /// feet, the top of its head and half its width. False with no hero.
        /// </summary>
        public static bool HeroBody(out float x, out float bottom, out float top, out float half)
        {
            x = bottom = top = half = 0f;
            var t = CombatTarget.Find();
            if (!t.IsValid || !t.IsAlive) return false;
            if (t.Health.TryGetComponent<CharacterController>(out var cc) && cc.enabled)
            {
                var b = cc.bounds;
                x = b.center.x; bottom = b.min.y; top = b.max.y; half = b.extents.x;
                return true;
            }
            var p = t.Position;
            x = p.x; bottom = p.y; top = p.y + 1.9f; half = 0.28f;
            return true;
        }

        /// <summary>Whether the hero's body reaches into the box between <paramref name="x0"/>-<paramref name="x1"/> and
        /// <paramref name="y0"/>-<paramref name="y1"/>.</summary>
        public static bool HeroIn(float x0, float x1, float y0, float y1)
        {
            if (!HeroBody(out float x, out float bottom, out float top, out float half)) return false;
            return x + half > x0 && x - half < x1 && top > y0 && bottom < y1;
        }
    }
}
