using UnityEngine;

namespace CrimsonVeil.Veil
{
    /// <summary>
    /// The scarf's strands as cloth of their own: each tongue that comes off the band (VeilRenderer.Strands) is a chain
    /// of nodes rooted on the scarf where it branches, carried by the same air (the vortices), held loosely in its
    /// place in the bundle - a place that winds round the band in a slow helix, so the strands wrap round it and
    /// round each other - rubbing against the others (they slide round each other instead of passing through) and
    /// falling against the body. Where the scarf hardens into a weapon the strands are laid back on their places.
    /// Pure C#, stepped after the scarf (<see cref="VeilSimulation"/>).
    /// </summary>
    public sealed class VeilStrands
    {
        /// <summary>A strand: where it runs along the scarf (0 neck .. 1 tip), which side of the band and how far
        /// out, its phase, how far behind the band (m) it lies.</summary>
        public struct Def
        {
            public float start, end, side, spread, phase, depth;
        }

        /// <summary>Nodes in each strand.</summary>
        public const int Nodes = 14;
        /// <summary>How far (m) a strand reaches out from the band at most (times its side).</summary>
        public const float Reach = 0.3f;
        /// <summary>The farthest side (times <see cref="Reach"/>) a strand's cloth keeps from the band.</summary>
        public const float MaxSide = 1.5f;
        /// <summary>A strand shorter than this (of the scarf) is a torn-off bit (VeilRenderer.Strands).</summary>
        public const float TornBit = 0.3f;
        /// <summary>Turns a strand's place makes round the band over its length (a gentle twist: the tongues fan out like a flame
        /// rather than winding into a tangle), how fast (rad/s) the fan sways round the band and how far (rad).</summary>
        public const float BraidTurns = 0.15f, BraidSpeed = 0.35f, BraidSway = 0.3f;
        /// <summary>Pull (1/s²) towards its place in the bundle, at the root and at the tail (the tail swirls freely).</summary>
        // (the concept's layers all run the one flowing S: held loosely at the tail they waved each its own way)
        public const float HoldRoot = 60f, HoldTail = 55f;
        /// <summary>Air drag (1/s) and gravity's share on a strand.</summary>
        public const float Drag = 5f, GravityScale = 0.06f;
        /// <summary>How close (m) two strands come before they push apart (they rub, slide round each other).</summary>
        public const float Rub = 0.05f;
        /// <summary>How strongly (per iteration) a strand is straightened at each node: its stiffness against bending.</summary>
        public const float Bend = 0.3f;
        /// <summary>How closely (1/s) a strand keeps its place by the band while the scarf is led through a turn.</summary>
        public const float LeadRate = 60f;
        /// <summary>How far (m) a strand's node may stray from its place in the bundle.</summary>
        public const float MaxStray = 0.35f;
        /// <summary>How far (m) the band's strands hang below its centre line (as drawn).</summary>
        public const float HangBelow = 0.08f;
        /// <summary>The scarf fraction a strand starts at, at least: off the wrap round the neck.</summary>
        public const float MinStart = 0.12f;

        public Def[] Defs { get; }
        public int Count => Defs.Length;
        /// <summary>Node positions, by strand, then node.</summary>
        public Vector3[][] Positions { get; }
        /// <summary>Where each node would lie in its place in the bundle (this step).</summary>
        public Vector3[][] Homes { get; }

        readonly Vector3[][] previous;
        readonly float[] rest;
        float time;
        bool started;

        public VeilStrands(Def[] defs)
        {
            Defs = defs;
            Positions = new Vector3[defs.Length][];
            Homes = new Vector3[defs.Length][];
            previous = new Vector3[defs.Length][];
            rest = new float[defs.Length];
            for (int s = 0; s < defs.Length; s++)
            {
                Positions[s] = new Vector3[Nodes];
                Homes[s] = new Vector3[Nodes];
                previous[s] = new Vector3[Nodes];
            }
        }

        /// <summary>The strands of the drawing (all but the band itself, which is the scarf).</summary>
        /// <summary>How far (m) the tongues fan out in depth behind the band towards their tails.</summary>
        public const float DepthFan = 0.4f;

        /// <summary>
        /// 0..1: how far back in depth strand <paramref name="s"/> of <paramref name="count"/> fans out. They used to lie within
        /// 0.2 m of one another: from above or behind the scarf was a thin flat sheet; now it has a flame's volume.
        /// (The under-layer, strand 0, stays just in front of the band.)
        /// </summary>
        public static float DepthShare(int s, int count) => s <= VeilRenderer.MainStrand ? 0f : (float)(s - VeilRenderer.MainStrand) / Mathf.Max(1, count - 1 - VeilRenderer.MainStrand);

        /// <summary>Depth (m, + away from the camera) of strand <paramref name="s"/>'s tail behind the band.</summary>
        public static float DepthOf(int s, int count) => s == 0 ? -0.03f : DepthShare(s, count) * DepthFan * DepthSide(s);

        /// <summary>
        /// Which side of the band strand <paramref name="s"/> fans to: in turn towards the camera and away from it, so
        /// seen from the front the scarf opens out to both sides (all behind it, it showed as a thin fin over his head).
        /// </summary>
        public static float DepthSide(int s) => s <= VeilRenderer.MainStrand ? 0f : ((s - VeilRenderer.MainStrand) % 2 == 0 ? -1f : 1f);

        public static Def[] FromDrawing()
        {
            var all = VeilRenderer.Strands;
            var list = new System.Collections.Generic.List<Def>();
            int cloth = 0;
            foreach (var a in all) if (!a.drawnOnly) cloth++;
            for (int s = 0; s < all.Length; s++)
            {
                // (the band is the scarf itself; a drawn-only wash has no cloth of its own: as cloth, two more broad
                // washes crowded the bundle and rubbed the others into folds)
                if (s == VeilRenderer.MainStrand || all[s].drawnOnly) continue;
                var st = all[s];
                bool torn = st.end - st.start < TornBit;
                list.Add(new Def
                {
                    // (a torn-off bit is a piece of the sheaf only as drawn on the spine, VeilSpine: as cloth it is a
                    // whole strand down the scarf, of which the bit is drawn - short, its 14 nodes 5 cm apart folded
                    // over themselves wherever another strand rubbed them)
                    start = torn ? MinStart : Mathf.Max(MinStart, st.start), end = torn ? 1f : st.end,
                    side = Mathf.Clamp(st.side, -MaxSide, MaxSide), spread = st.spread, phase = st.phase,
                    // (the fan in depth spread over the cloth's strands alone - counted with the drawn-only washes, it
                    // was laid out anew and two strands folded)
                    depth = DepthOf(s, cloth),
                });
            }
            return list.ToArray();
        }

        /// <summary>The scarf's centre line at fraction <paramref name="f"/>, and its direction there.</summary>
        public static Vector3 Along(VeilSimulation sim, float f, out Vector3 tangent, out float hardness)
        {
            int n = sim.Count;
            float fi = Mathf.Clamp01(f) * (n - 1);
            int i0 = Mathf.Min(Mathf.FloorToInt(fi), n - 2);
            float fr = fi - i0;
            var p = sim.Positions;
            tangent = p[Mathf.Min(i0 + 2, n - 1)] - p[Mathf.Max(i0 - 1, 0)];
            if (tangent.sqrMagnitude < 1e-8f) tangent = Vector3.down;
            tangent.Normalize();
            float h0 = sim.UseNodeHardness ? sim.NodeHardness[i0] : sim.Hardness;
            float h1 = sim.UseNodeHardness ? sim.NodeHardness[i0 + 1] : sim.Hardness;
            hardness = Mathf.Clamp01(Mathf.Lerp(h0, h1, fr));
            return Vector3.Lerp(p[i0], p[i0 + 1], fr);
        }

        /// <summary>
        /// A strand's place in the bundle: out from the band (on its side, growing from nothing where it branches) and
        /// turned round it by <paramref name="angle"/> (0: in the picture plane, as drawn flat; then behind the band,
        /// out on the other side, in front of it).
        /// </summary>
        public static Vector3 Place(Vector3 centre, Vector3 tangent, float side, float u, float angle, float depth)
        {
            var normal = new Vector3(-tangent.y, tangent.x, 0f);
            if (normal.sqrMagnitude < 1e-6f) normal = Vector3.up;
            normal.Normalize();
            // mirror-true: a positive side is below the band whichever way it streams. Where the band stands upright
            // the strand closes up on it and comes out on the other side beyond. (Flipped over at once there, its place
            // leapt from one side of the band to the other - up to 0.6 m - every time the band passed upright: all down
            // the scarf as it swung over in a turn, and the tongues were torn across it.)
            float below = BelowBand(normal);
            Vector3 bi = Vector3.Cross(tangent, normal).normalized;
            float r = side * Reach * Mathf.SmoothStep(0f, 1f, u) * below;
            Vector3 off = (normal * Mathf.Cos(angle) + bi * Mathf.Sin(angle)) * r;
            return centre + off + Vector3.down * (HangBelow * Mathf.SmoothStep(0f, 1f, u * 3f)) + new Vector3(0f, 0f, depth * Mathf.SmoothStep(0f, 1f, u * 3f));
        }

        /// <summary>Which way a strand's side lies along the band's in-picture <paramref name="normal"/> (the left of
        /// its course): -1 where that points up, +1 where it points down, through 0 where the band stands upright.</summary>
        public static float BelowBand(Vector3 normal) => Mathf.Clamp(-normal.y * 4f, -1f, 1f);

        /// <summary>The helix turn of strand node <paramref name="u"/> (0 root .. 1 tail) at <paramref name="t"/>.</summary>
        public static float BraidAngle(float u, float t, float phase) => BraidTurns * Mathf.PI * 2f * u + BraidSway * Mathf.Sin(BraidSpeed * t + phase) + phase * 0.05f;

        public void Step(float dt, VeilSimulation sim)
        {
            if (dt <= 0f || float.IsNaN(dt)) return;
            dt = Mathf.Min(dt, VeilSimulation.MaxStepTime);
            int steps = VeilSimulation.Substeps(dt, sim.Settings.maxSubstep);
            float h = dt / steps;
            for (int k = 0; k < steps; k++) SubStep(h, sim);
        }

        /// <summary>Lays every strand on its place (a start, a teleport).</summary>
        public void Reset(VeilSimulation sim)
        {
            UpdateHomes(sim, out _);
            for (int s = 0; s < Count; s++)
                for (int j = 0; j < Nodes; j++) Positions[s][j] = previous[s][j] = Homes[s][j];
            started = true;
        }

        float[][] hard;

        void UpdateHomes(VeilSimulation sim, out float length)
        {
            length = sim.Settings.length * sim.LengthScale;
            if (hard == null || hard.Length != Count) { hard = new float[Count][]; for (int s = 0; s < Count; s++) hard[s] = new float[Nodes]; }
            for (int s = 0; s < Count; s++)
            {
                var d = Defs[s];
                rest[s] = (d.end - d.start) * length / (Nodes - 1);
                for (int j = 0; j < Nodes; j++)
                {
                    float u = (float)j / (Nodes - 1);
                    float f = Mathf.Lerp(d.start, d.end, u);
                    Vector3 c = Along(sim, f, out var tan, out float hd);
                    hard[s][j] = hd;
                    Homes[s][j] = Place(c, tan, d.side, u, BraidAngle(u, time, d.phase), d.depth);
                }
            }
        }

        void SubStep(float h, VeilSimulation sim)
        {
            time += h;
            if (!started || (Positions.Length > 0 && (Positions[0][0] - Along(sim, Defs[0].start, out _, out _)).sqrMagnitude > 25f)) { Reset(sim); return; }
            UpdateHomes(sim, out _);
            var settings = sim.Settings;
            Vector3 g = new Vector3(0f, -9.81f * GravityScale, 0f);
            Vector3 anchorVel = sim.AnchorVelocity;
            float zRest = sim.Positions[0].z + settings.depthOffset;
            // Turning round, the band is led along its fold (VeilSimulation.TurnGuide) and the tongues go with it, each
            // in its place by the band: left to trail it on their own they were flung about and folded up.
            // So too while a weapon melts back: left to trail the band as it was reeled in from a sword's tip or a whip
            // lying on the floor, they were flung down to the floor behind him and curled up over his head.
            float lead = 1f - Mathf.Exp(-LeadRate * Mathf.Max(sim.TurnLead, sim.MeltLead) * h);

            for (int s = 0; s < Count; s++)
            {
                var pos = Positions[s];
                var prev = previous[s];
                var home = Homes[s];
                // the root rides on the scarf where the strand branches off it
                pos[0] = home[0];
                prev[0] = home[0] - anchorVel * h;
                for (int j = 1; j < Nodes; j++)
                {
                    float u = (float)j / (Nodes - 1);
                    Vector3 p = pos[j];
                    Vector3 vel = (p - prev[j]) / h;
                    float loose = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.7f, hard[s][j]));
                    // carried by the scarf's air (its vortices: felt relative to the hero only up to a point, as the
                    // band feels them) and its breeze streaming it back, held in its place in the bundle
                    float f = Mathf.Lerp(Defs[s].start, Defs[s].end, u);
                    Vector2 air = sim.SampleAirVelocity(p) - new Vector2(anchorVel.x, anchorVel.y);
                    if (air.sqrMagnitude > settings.maxRelativeWind * settings.maxRelativeWind) air = air.normalized * settings.maxRelativeWind;
                    Vector3 airV = anchorVel + new Vector3(air.x, air.y, 0f);
                    if (sim.DriftDirection != 0f) airV += new Vector3(sim.DriftAt(f) * settings.drift, settings.driftLift, 0f) * Mathf.SmoothStep(0f, 1f, f * 4f);
                    float hold = Mathf.Lerp(HoldRoot, HoldTail, u);
                    Vector3 acc = (airV - vel) * Drag + (home[j] - p) * hold + g;
                    // (towards its own depth in the fan, DepthFan - pulled to the band's plane it fought its place and
                    // strayed from it)
                    acc.z += (home[j].z - p.z) * settings.depthStiffness * 0.3f;
                    Vector3 next = p + (p - prev[j]) * 0.985f + acc * (h * h);
                    if (lead > 0f) next = Vector3.Lerp(next, home[j], lead * loose);
                    // hardening into a weapon, the strand is laid back on its place
                    next = Vector3.Lerp(home[j], next, loose);
                    prev[j] = Vector3.Lerp(home[j] - anchorVel * h, p, loose);
                    pos[j] = next;
                }
            }

            // they hang together: each segment its length; strands rub against each other and the body
            for (int it = 0; it < 4; it++)
            {
                for (int s = 0; s < Count; s++)
                {
                    var pos = Positions[s];
                    float r = rest[s];
                    for (int j = 0; j < Nodes - 1; j++)
                    {
                        Vector3 d = pos[j + 1] - pos[j];
                        float len = d.magnitude;
                        if (len < 1e-6f) continue;
                        Vector3 corr = d * ((len - r) / len);
                        if (j == 0) pos[1] -= corr;
                        else { pos[j] += corr * 0.5f; pos[j + 1] -= corr * 0.5f; }
                    }
                    // cloth resists bending: each node is drawn towards the middle of its neighbours, so a strand
                    // curves instead of folding into a sharp V (it broke into pieces that didn't join up)
                    for (int j = 1; j < Nodes - 1; j++)
                        pos[j] += ((pos[j - 1] + pos[j + 1]) * 0.5f - pos[j]) * Bend;
                }
                // a tongue never strays far from its place by the band: it is part of the scarf (left to swing back on
                // its own after he turned round, the tongues hung under the band like the teeth of a comb for a second)
                KeepNearHome();
                RubTogether();
            }
            // (the body last: clamped in depth after it, a strand held close by its place was pushed back into the body)
            ClampDepth(zRest, settings.maxDepth + DepthFan);   // (+ the fan: its farthest tongue lies that much deeper than the band)
            CollideWithBody(sim);
            // nor into walls and low ceilings: there they were hidden in the stone and the drawn tongue fell to pieces
            if (sim.Obstacles.Count > 0)
                for (int s = 0; s < Count; s++)
                    for (int j = 1; j < Nodes; j++)
                    {
                        Vector3 p = Positions[s][j], q = sim.OutOfObstacles(p, VeilSimulation.WallSkin);
                        if (q == p) continue;
                        Positions[s][j] = q;
                        previous[s][j] += q - p;
                    }
            // hardening into a weapon, the strands are laid on their places after all the rest
            for (int s = 0; s < Count; s++)
                for (int j = 1; j < Nodes; j++)
                {
                    float set = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.7f, hard[s][j]));
                    if (set <= 0f) continue;
                    Vector3 shift = (Homes[s][j] - Positions[s][j]) * set;
                    Positions[s][j] += shift;
                    previous[s][j] += shift;
                }
        }

        /// <summary>
        /// Two strands closer than <see cref="Rub"/> push apart (nodes at about the same place along them): they slide
        /// round each other, so as their places turn round the band they wind over and under, not through each other.
        /// </summary>
        void RubTogether()
        {
            float rub2 = Rub * Rub;
            for (int a = 0; a < Count; a++)
                for (int b = a + 1; b < Count; b++)
                {
                    var pa = Positions[a]; var pb = Positions[b];
                    for (int j = 1; j < Nodes; j++)
                        for (int k = Mathf.Max(1, j - 1); k <= Mathf.Min(Nodes - 1, j + 1); k++)
                        {
                            Vector3 d = pb[k] - pa[j];
                            float d2 = d.sqrMagnitude;
                            if (d2 >= rub2 || d2 < 1e-12f) continue;
                            float dist = Mathf.Sqrt(d2);
                            Vector3 push = d * ((Rub - dist) / dist * 0.5f);
                            pa[j] -= push;
                            pb[k] += push;
                        }
                }
        }

        void CollideWithBody(VeilSimulation sim)
        {
            var body = sim.Body;
            if (body.Count == 0) return;
            float skin = sim.Settings.bodySkin;
            // twice: pushed out of one capsule a node can end in its neighbour (the thigh against the trunk)
            for (int pass = 0; pass < 2; pass++)
            for (int s = 0; s < Count; s++)
            {
                var pos = Positions[s];
                for (int j = 1; j < Nodes; j++)
                    for (int c = 0; c < body.Count; c++)
                    {
                        var cap = body[c];
                        Vector3 axis = VeilSimulation.ClosestOnSegment(cap.a, cap.b, pos[j]);
                        Vector3 off = pos[j] - axis;
                        float dist = off.magnitude, reach = cap.radius + skin;
                        if (dist >= reach) continue;
                        Vector3 n = dist > 1e-5f ? off / dist : Vector3.back;
                        pos[j] += n * (reach - dist);
                    }
            }
        }

        void KeepNearHome()
        {
            for (int s = 0; s < Count; s++)
                for (int j = 1; j < Nodes; j++)
                {
                    Vector3 off = Positions[s][j] - Homes[s][j];
                    float m = off.magnitude;
                    if (m <= MaxStray) continue;
                    Vector3 shift = off * (MaxStray / m) - off;
                    Positions[s][j] += shift;
                    previous[s][j] += shift;
                }
        }

        void ClampDepth(float zRest, float maxDepth)
        {
            for (int s = 0; s < Count; s++)
            {
                var pos = Positions[s];
                for (int j = 1; j < Nodes; j++) pos[j].z = Mathf.Clamp(pos[j].z, zRest - maxDepth, zRest + maxDepth);
            }
        }

        /// <summary>Strand <paramref name="s"/> at <paramref name="u"/> (0 root .. 1 tail), smoothly between its nodes.</summary>
        public Vector3 At(int s, float u)
        {
            var pos = Positions[s];
            float fi = Mathf.Clamp01(u) * (Nodes - 1);
            int i1 = Mathf.Min(Mathf.FloorToInt(fi), Nodes - 2);
            float t = fi - i1;
            return VeilRenderer.CentripetalCatmullRom(pos[Mathf.Max(i1 - 1, 0)], pos[i1], pos[i1 + 1], pos[Mathf.Min(i1 + 2, Nodes - 1)], t);
        }
    }
}
