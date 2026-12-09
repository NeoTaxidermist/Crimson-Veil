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
    /// <item><b>Comb</b>: the whole row at once but for a gap away from the hero - reached within the warning.</item>
    /// <item><b>Alternate</b>: every other cell, then the others, in a beat - stepped from one to the next.</item>
    /// </list>
    /// </summary>
    public static class ArenaWaves
    {
        /// <summary>How long before it strikes each cell says so.</summary>
        public const float Warning = 0.7f;
        /// <summary>How near the hall's walls cells reach.</summary>
        public const float WallMargin = 0.45f;
        /// <summary>The hall as far as it is looked for either way (beyond that the wave stops).</summary>
        public const float FarthestWall = 24f;

        public readonly struct Cell
        {
            public readonly float x, delay;
            public Cell(float x, float delay) { this.x = x; this.delay = delay; }
            public override string ToString() => $"({x:0.00} @{delay:0.00})";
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
