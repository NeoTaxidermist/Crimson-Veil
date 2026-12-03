using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// Sets the hero's hands right as Hero.fbx is imported. In the model the hand's bones lie 5.5 cm beyond the hand's
    /// skin: the wrist bone in the middle of the palm, the fingers' first joints out at the fingertips - and the
    /// fingers' skin was bound to the hand bone alone. So the fingers could never close and every weapon, set at the
    /// hand bone, lay out at the fingertips of an open hand (the user: "the weapons don't sit in the hands - the bow
    /// above all").
    /// Here the hand's bones move back along the forearm onto the skin's wrist (their bind poses with them, so the
    /// body is unchanged at rest); then the four fingers and the thumb are found in the skin itself, each one's joints
    /// are set along it and its skin is bound to them.
    /// (The finger and thumb bones lay beside the skin's: on the left hand a finger's breadth off, its middle and end
    /// joints holding 8 points of 1300 - a finger could only swing whole at the knuckle, a rigid rod, and every grip
    /// read as a claw or a hook on the string; on the right the thumb's first bone lay in the index finger and took its
    /// root. Bound by position alone to bones that far off, a curled finger tore.)
    /// </summary>
    public class HeroHandRigFix : AssetPostprocessor
    {
        /// <summary>How far (m) the hand's bones move back along the forearm, onto the skin's wrist and knuckles
        /// (measured on the mesh: its fingers part at 0.905 m up, its fingertips at 0.845, its wrist at about 1.0; the
        /// bones had the wrist at 0.94, the knuckles at 0.85).</summary>
        public const float HandShift = 0.055f;

        /// <summary>Where a finger's joints sit, as fractions of its length from the knuckle to the tip (a real
        /// finger's three bones are about 45, 30 and 25 percent of it), and the thumb's end joint.</summary>
        public const float MiddleJointAt = 0.45f, EndJointAt = 0.75f, ThumbEndJointAt = 0.55f;

        /// <summary>How far (m) behind the skin's web between the fingers the knuckle lies (in a hand about 2 cm); how
        /// far behind its own web the thumb's middle joint, and its root (in the palm, by the wrist).</summary>
        public const float KnuckleBehindWeb = 0.018f, ThumbJointBehindWeb = 0.01f, ThumbRootBehindWeb = 0.035f;

        /// <summary>The widest (m) a finger's skin is across the palm (wider, it is still the palm with fingers on it),
        /// the furthest (m) apart the middles of a finger's two shells lie, and how far (m) round its line a finger's and
        /// the thumb's skin reach below their webs.</summary>
        public const float FingerWidth = 0.04f, ShellsApart = 0.012f, FingerRadius = 0.011f, ThumbRadius = 0.013f;

        /// <summary>How far (m) behind the knuckles the palm starts to go with them, and how wide (m, each way) the soft
        /// step of the skin across a joint is.</summary>
        public const float PalmBlend = 0.015f, JointBlend = 0.006f;

        /// <summary>How far (m) past the web a finger's skin still goes partly with the finger beside it, and how far
        /// (m) behind its root, towards the wrist, the palm round the thumb still goes partly with it.</summary>
        public const float WebReach = 0.012f, ThumbRootFade = 0.02f;

        public override uint GetVersion() => 18;

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.EndsWith("Art/Hero/Hero.fbx")) return;
            var smr = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null || smr.sharedMesh == null) return;
            var mesh = smr.sharedMesh;
            var bones = smr.bones;
            var bind = mesh.bindposes;
            var index = new Dictionary<Transform, int>();
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null) index[bones[i]] = i;
            Matrix4x4 meshToWorld = smr.transform.localToWorldMatrix;

            var weights = mesh.boneWeights;
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            foreach (var side in new[] { "R", "L" })
            {
                var hand = Find(root.transform, "Hand." + side);
                var lower = Find(root.transform, "LowerArm." + side);
                if (hand == null || lower == null || !index.ContainsKey(hand)) continue;
                // the hand's bones back along the forearm onto the skin's wrist; their bind poses follow, so at rest
                // the skin stays where it is
                // (worked out in the mesh's own space - its metres - where the bind poses put the bones)
                if (!index.ContainsKey(lower)) continue;
                Vector3 handM = bind[index[hand]].inverse.MultiplyPoint3x4(Vector3.zero), lowerM = bind[index[lower]].inverse.MultiplyPoint3x4(Vector3.zero);
                // (the hierarchy must stand in its bind pose here, or the bind poses below would be off)
                Vector3 restM = meshToWorld.inverse.MultiplyPoint3x4(hand.position);
                if ((restM - handM).sqrMagnitude > 1e-6f) { Debug.LogWarning($"HeroHandRigFix: Hand.{side} is not in its bind pose ({restM} vs {handM}) - left as it is"); continue; }
                hand.position += meshToWorld.MultiplyVector((lowerM - handM).normalized * HandShift);
                Rebind(side, hand, index, meshToWorld, verts, tris, weights);
                foreach (var b in hand.GetComponentsInChildren<Transform>(true))
                    if (index.TryGetValue(b, out int bi)) bind[bi] = b.worldToLocalMatrix * meshToWorld;
            }
            mesh.bindposes = bind;
            mesh.boneWeights = weights;
            CutBridges(mesh, bones, weights);
        }

        /// <summary>
        /// Drops the triangles that join a finger or the thumb to the sleeve or the body: the generated surface fused
        /// the right thumb's tip with the cuff it touched, and in a fist that triangle stretched out of the hand in a
        /// spike. (A finger's skin meets only its hand's.)
        /// </summary>
        static void CutBridges(Mesh mesh, Transform[] bones, BoneWeight[] weights)
        {
            string Side(int b)
            {
                var n = bones[b] != null ? bones[b].name : "";
                return n.StartsWith("Hand.") || n.StartsWith("Finger.") || n.StartsWith("Thumb.") ? n.Split('.')[1] : null;
            }
            bool Digit(int b)
            {
                var n = bones[b] != null ? bones[b].name : "";
                return n.StartsWith("Finger.") || (n.StartsWith("Thumb.") && !n.EndsWith(".0"));
            }
            int cut = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var t = mesh.GetTriangles(s);
                var kept = new List<int>(t.Length);
                for (int i = 0; i < t.Length; i += 3)
                {
                    string digitSide = null; bool stranger = false;
                    for (int e = 0; e < 3; e++) { int b = weights[t[i + e]].boneIndex0; if (Digit(b)) digitSide = Side(b); }
                    if (digitSide != null)
                        for (int e = 0; e < 3; e++) if (Side(weights[t[i + e]].boneIndex0) != digitSide) stranger = true;
                    if (stranger) { cut++; continue; }
                    kept.Add(t[i]); kept.Add(t[i + 1]); kept.Add(t[i + 2]);
                }
                if (kept.Count != t.Length) mesh.SetTriangles(kept, s);
            }
            if (cut > 0) Debug.Log($"HeroHandRigFix: {cut} triangles joining a finger to the sleeve or body dropped");
        }

        /// <summary>A digit found in the skin: its points past its web, and the line it lies along.</summary>
        sealed class Digit
        {
            public List<int> points = new List<int>();
            public Vector3 centre, dir, root;   // root: where the line leaves the palm (its first joint)
            public float length;                 // from the root to the tip
            public float lateral, width;
        }

        /// <summary>
        /// Finds the four fingers and the thumb in the skin (cut across the hand past the knuckles, the skin falls apart
        /// into one piece per digit), sets each one's joints along it and binds its skin to them. Moves the finger and
        /// thumb bones (in the hierarchy; the caller then sets their bind poses).
        /// </summary>
        static void Rebind(string side, Transform hand, Dictionary<Transform, int> index, Matrix4x4 meshToWorld,
            Vector3[] verts, int[] tris, BoneWeight[] weights)
        {
            Matrix4x4 worldToMesh = meshToWorld.inverse;
            Vector3 M(Transform t) => worldToMesh.MultiplyPoint3x4(t.position);   // (the hand already moved: by the hierarchy)
            int handI = index[hand];
            var fingerBones = new List<Transform[]>();
            for (int f = 0; f < 8; f++)
            {
                var j = new Transform[3];
                for (int k = 0; k < 3; k++) j[k] = Find(hand, $"Finger.{side}.{f}.{k}");
                if (j[0] == null || j[1] == null || j[2] == null || !index.ContainsKey(j[0]) || !index.ContainsKey(j[1]) || !index.ContainsKey(j[2])) break;
                fingerBones.Add(j);
            }
            var thumb = new[] { Find(hand, $"Thumb.{side}.0"), Find(hand, $"Thumb.{side}.1"), Find(hand, $"Thumb.{side}.2") };
            bool hasThumb = thumb[0] != null && thumb[1] != null && thumb[2] != null && index.ContainsKey(thumb[0]) && index.ContainsKey(thumb[1]) && index.ContainsKey(thumb[2]);
            int fingers = fingerBones.Count;
            if (fingers < 2) return;

            Vector3 wrist = M(hand), knuckles = Vector3.zero;
            foreach (var j in fingerBones) knuckles += M(j[0]);
            knuckles /= fingers;
            Vector3 along = (knuckles - wrist).normalized;
            Vector3 lat = M(fingerBones[fingers - 1][0]) - M(fingerBones[0][0]);
            lat = (lat - along * Vector3.Dot(lat, along)).normalized;
            // (finger 0 is the index: the thumb lies on its side)
            const float thumbSide = -1f;

            // the hand's skin: what the model bound to the hand, a finger or the thumb, near the wrist
            var own = new HashSet<int> { handI };
            foreach (var j in fingerBones) foreach (var b in j) own.Add(index[b]);
            if (hasThumb) foreach (var b in thumb) own.Add(index[b]);
            var digitBones = new HashSet<int>(own); digitBones.Remove(handI);

            // the skin held together by its triangles (points at one place are one: the import splits them at seams)
            var weld = new Dictionary<Vector3Int, int>();
            var key = new Dictionary<int, int>();
            for (int v = 0; v < verts.Length; v++)
            {
                if (!own.Contains(weights[v].boneIndex0) || (verts[v] - wrist).sqrMagnitude > 0.05f) continue;   // (22 cm)
                var q = Vector3Int.RoundToInt(verts[v] * 5000f);   // (0.2 mm)
                if (!weld.TryGetValue(q, out int w)) { w = weld.Count; weld[q] = w; }
                key[v] = w;
            }
            var links = new List<(int a, int b)>();
            for (int i = 0; i < tris.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = tris[i + e], b = tris[i + (e + 1) % 3];
                    if (key.TryGetValue(a, out int ka) && key.TryGetValue(b, out int kb) && ka != kb) links.Add((ka, kb));
                }
            float At(int v) => Vector3.Dot(verts[v] - wrist, along);
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var kv in key) { float t = At(kv.Key); lo = Mathf.Min(lo, t); hi = Mathf.Max(hi, t); }

            // The digits past a cut across the hand. (Each digit of the skin is two shells, its back and its palm side,
            // not joined: pieces lying together are one digit.)
            List<Digit> DigitsPast(float cut)
            {
                var got = Pieces(key, links, v => At(v) > cut, weld.Count);
                var digits = new List<Digit>();
                foreach (var p in got)
                {
                    if (p.Count < 12) continue;
                    Vector3 c = Vector3.zero; foreach (int v in p) c += verts[v]; c /= p.Count;
                    Digit into = null;
                    foreach (var d in digits)
                    {
                        Vector3 gap = c - d.centre;
                        if ((gap - along * Vector3.Dot(gap, along)).magnitude < ShellsApart) { into = d; break; }
                    }
                    if (into == null) { into = new Digit { centre = c }; digits.Add(into); }
                    into.points.AddRange(p);
                }
                foreach (var d in digits)
                {
                    float a = float.MaxValue, b = float.MinValue, s = 0f;
                    Vector3 c = Vector3.zero;
                    foreach (int v in d.points) { float l = Vector3.Dot(verts[v] - wrist, lat); a = Mathf.Min(a, l); b = Mathf.Max(b, l); s += l; c += verts[v]; }
                    d.centre = c / d.points.Count; d.lateral = s / d.points.Count; d.width = b - a;
                }
                return digits;
            }

            // cut across the hand ever further out until the skin past it is the four fingers (and maybe the thumb), each
            // apart: the cut then lies at the web between the fingers
            List<Digit> found = null;
            Digit thumbDigit = null;
            float web = 0f;
            for (float cut = lo + 0.02f; cut < hi - 0.02f && found == null; cut += 0.002f)
            {
                var ds = DigitsPast(cut);
                if (ds.Count != fingers && ds.Count != fingers + 1) continue;
                bool apart = true;
                foreach (var d in ds) if (d.width > FingerWidth) { apart = false; break; }
                if (!apart) continue;
                ds.Sort((a, b) => (a.lateral * thumbSide).CompareTo(b.lateral * thumbSide));
                if (ds.Count == fingers + 1) { thumbDigit = ds[ds.Count - 1]; ds.RemoveAt(ds.Count - 1); }
                ds.Reverse();   // index first
                found = ds; web = cut;
            }
            if (found == null) { Debug.LogWarning($"HeroHandRigFix: the {side} hand's fingers could not be told apart in the skin - left as they are"); return; }
            // the thumb parts from the palm before the fingers do: the first piece out beyond the index finger
            float thumbWeb = web;
            if (hasThumb)
                for (float cut = lo + 0.01f; cut < web; cut += 0.002f)
                {
                    Digit best = null;
                    foreach (var d in DigitsPast(cut))
                        if (d.width <= FingerWidth && d.points.Count >= 20 && (d.lateral - found[0].lateral) * thumbSide > ShellsApart
                            && (best == null || d.lateral * thumbSide > best.lateral * thumbSide)) best = d;
                    if (best != null) { thumbDigit = best; thumbWeb = cut; break; }
                }

            // the fingers' lines, their knuckles back in the palm behind the web, and their joints along them (the parent
            // first: a child moves with it)
            float knuckleT = web - KnuckleBehindWeb;
            foreach (var d in found) Fit(d, verts, along);
            for (int k = 0; k < fingers; k++)
            {
                var d = found[k];
                d.root = d.centre + d.dir * ((knuckleT - Vector3.Dot(d.centre - wrist, along)) / Mathf.Max(0.3f, Vector3.Dot(d.dir, along)));
                d.length = 0f; foreach (int v in d.points) d.length = Mathf.Max(d.length, Vector3.Dot(verts[v] - d.root, d.dir));
                var j = fingerBones[k];
                j[0].position = meshToWorld.MultiplyPoint3x4(d.root);
                j[1].position = meshToWorld.MultiplyPoint3x4(d.root + d.dir * (d.length * MiddleJointAt));
                j[2].position = meshToWorld.MultiplyPoint3x4(d.root + d.dir * (d.length * EndJointAt));
                Debug.Log($"HeroHandRigFix: Finger.{side}.{k}: {d.points.Count} points past the web, {d.length * 100f:F1} cm from the knuckle");
            }
            // the thumb's line, from its root in the palm by the wrist out to its tip
            if (thumbDigit != null && hasThumb)
            {
                Fit(thumbDigit, verts, thumbDigit.centre - wrist);
                float near = float.MaxValue, far = float.MinValue;
                foreach (int v in thumbDigit.points) { float s = Vector3.Dot(verts[v] - thumbDigit.centre, thumbDigit.dir); near = Mathf.Min(near, s); far = Mathf.Max(far, s); }
                thumbDigit.root = thumbDigit.centre + thumbDigit.dir * (near - ThumbJointBehindWeb);
                thumbDigit.length = far - near + ThumbJointBehindWeb;
                thumb[0].position = meshToWorld.MultiplyPoint3x4(thumbDigit.root - thumbDigit.dir * (ThumbRootBehindWeb - ThumbJointBehindWeb));
                thumb[1].position = meshToWorld.MultiplyPoint3x4(thumbDigit.root);
                thumb[2].position = meshToWorld.MultiplyPoint3x4(thumbDigit.root + thumbDigit.dir * (thumbDigit.length * ThumbEndJointAt));
                Debug.Log($"HeroHandRigFix: Thumb.{side}: {thumbDigit.points.Count} points past its web, {thumbDigit.length * 100f:F1} cm from its middle joint");
            }
            else if (hasThumb) Debug.LogWarning($"HeroHandRigFix: the {side} thumb was not found in the skin - its bones left as they are");

            // the skin: a digit's past its web, or round its line below the web; the palm's otherwise (going half with
            // the nearest finger at the knuckles: the knuckle bends there)
            var inFinger = new Dictionary<int, int>();
            for (int k = 0; k < fingers; k++) foreach (int v in found[k].points) inFinger[v] = k;
            var inThumb = thumbDigit != null ? new HashSet<int>(thumbDigit.points) : new HashSet<int>();
            // A finger's skin at its root, by the web, goes partly with the finger beside it (bound to its own alone, the
            // web between two curled fingers stretched); the further from its own line and the nearer the other's, the
            // more - up to half, at the middle between them.
            BoneWeight FingerSkin(Vector3 p, float t, int own)
            {
                var w = BindFinger(p, found[own], fingerBones[own], index, handI);
                float fade = 1f - Mathf.Clamp01((t - web) / WebReach);
                if (fade <= 0f) return w;
                float dOwn = Off(p, found[own]), dNext = float.MaxValue; int next = -1;
                for (int i = 0; i < fingers; i++) { if (i == own) continue; float d = Off(p, found[i]); if (d < dNext) { dNext = d; next = i; } }
                if (next < 0 || dNext > 2f * FingerRadius) return w;
                float share = dOwn / Mathf.Max(1e-5f, dOwn + dNext) * fade;
                return Mix(w, BindFinger(p, found[next], fingerBones[next], index, handI), share);
            }
            float back = ThumbRootBehindWeb - ThumbJointBehindWeb;
            foreach (var kv in key)
            {
                int v = kv.Key;
                Vector3 p = verts[v];
                float t = At(v);
                if (inFinger.TryGetValue(v, out int fk)) { weights[v] = FingerSkin(p, t, fk); continue; }
                if (inThumb.Contains(v)) { weights[v] = BindThumb(p, thumbDigit, thumb, index, handI); continue; }
                int k = 0; float bd = float.MaxValue;
                for (int i = 0; i < fingers; i++) { float dd = Off(p, found[i]); if (dd < bd) { bd = dd; k = i; } }
                // round the thumb's root the palm goes with it a little further back towards the wrist, fading out
                float tAlongThumb = thumbDigit != null ? Vector3.Dot(p - thumbDigit.root, thumbDigit.dir) : float.MinValue;
                float thumbFade = 1f - Mathf.Clamp01((-back - tAlongThumb) / ThumbRootFade);
                // (the palm round the thumb goes only with the thumb's root: the palm under its tip lies against it
                // without following it)
                Vector3 pRoot = thumbDigit != null ? p - thumbDigit.dir * Mathf.Max(0f, tAlongThumb - ThumbFreeAt * thumbDigit.length) : p;
                float dt = thumbFade > 0f ? Off(p, thumbDigit) : float.MaxValue;
                if (dt < ThumbRadius && dt < bd && tAlongThumb > -back) { weights[v] = BindThumb(p, thumbDigit, thumb, index, handI); continue; }
                if (bd < FingerRadius && t > knuckleT) { weights[v] = FingerSkin(p, t, k); continue; }
                // the palm (going half with the nearest finger at the knuckles: the knuckle bends there)
                BoneWeight palm;
                if (t > knuckleT - PalmBlend)
                {
                    float s = 0.5f * Mathf.Clamp01((t - (knuckleT - PalmBlend)) / PalmBlend);
                    palm = Two(handI, 1f - s, index[fingerBones[k][0]], s);
                }
                else if (digitBones.Contains(weights[v].boneIndex0)) palm = Two(handI, 1f, handI, 0f);   // (once bound to a misplaced digit)
                else palm = weights[v];
                // and its skin round the edge of a digit's goes partly with the digit: bound to the palm alone, the edge
                // of the thumb's skin stretched out of the fist in spikes
                if (dt < 2f * ThumbRadius && dt <= bd)
                    palm = Mix(palm, BindThumb(pRoot, thumbDigit, thumb, index, handI), Mathf.Clamp01(1f - (dt - ThumbRadius) / ThumbRadius) * thumbFade);
                else if (bd < 2f * FingerRadius && t > knuckleT)
                    palm = Mix(palm, BindFinger(p, found[k], fingerBones[k], index, handI), 1f - (bd - FingerRadius) / FingerRadius);
                weights[v] = palm;
            }

            // Last, the weights are smoothed over the skin where the digits meet the palm (the webs, the knuckles, the
            // thumb's root): bound by regions, neighbouring points there went with different bones and in a fist the
            // edge between them tore into slivers.
            var nodeVerts = new List<int>[weld.Count];
            foreach (var kv in key) (nodeVerts[kv.Value] ??= new List<int>()).Add(kv.Key);
            var linked = new List<int>[weld.Count];
            foreach (var (a, b) in links)
            {
                (linked[a] ??= new List<int>()).Add(b);
                (linked[b] ??= new List<int>()).Add(a);
            }
            var at = new Dictionary<int, float>[weld.Count];
            var smooth = new bool[weld.Count];
            int thumbRootI = hasThumb ? index[thumb[0]] : -1;
            for (int n = 0; n < weld.Count; n++)
            {
                if (nodeVerts[n] == null) continue;
                int v0 = nodeVerts[n][0];
                at[n] = new Dictionary<int, float>();
                Add(at[n], weights[v0], 1f);
                int top = weights[v0].boneIndex0;
                // (round the thumb's root only: smoothed, the knuckles' skin lagged behind the curling fingers)
                bool rootish = top == thumbRootI
                    || (top == handI && thumbDigit != null && Off(verts[v0], thumbDigit) < ThumbSmoothReach);
                smooth[n] = rootish;
            }
            // (not from a digit's outer joints: where the thumb's tip lay fused to the palm it dragged the palm along)
            var outer = new HashSet<int>();
            foreach (var j in fingerBones) { outer.Add(index[j[1]]); outer.Add(index[j[2]]); }
            if (hasThumb) outer.Add(index[thumb[2]]);
            bool Feeds(int m) => !outer.Contains(weights[nodeVerts[m][0]].boneIndex0);
            for (int pass = 0; pass < SmoothPasses; pass++)
            {
                var next = (Dictionary<int, float>[])at.Clone();
                for (int n = 0; n < weld.Count; n++)
                {
                    if (!smooth[n] || linked[n] == null) continue;
                    int count = 0;
                    foreach (int m in linked[n]) if (Feeds(m)) count++;
                    if (count == 0) continue;
                    var sum = new Dictionary<int, float>();
                    foreach (var kv in at[n]) sum[kv.Key] = 0.5f * kv.Value;
                    float share = 0.5f / count;
                    foreach (int m in linked[n])
                        if (Feeds(m))
                        foreach (var kv in at[m]) { sum.TryGetValue(kv.Key, out float s); sum[kv.Key] = s + share * kv.Value; }
                    next[n] = sum;
                }
                at = next;
            }
            for (int n = 0; n < weld.Count; n++)
            {
                if (!smooth[n]) continue;
                var w = Top4(at[n]);
                foreach (int v in nodeVerts[n]) weights[v] = w;
            }
        }

        public const int SmoothPasses = 4;
        public const float ThumbSmoothReach = 0.03f, ThumbFreeAt = 0.3f;

        static void Add(Dictionary<int, float> into, BoneWeight w, float f)
        {
            void One(int b, float x) { if (x <= 0f) return; into.TryGetValue(b, out float s); into[b] = s + f * x; }
            One(w.boneIndex0, w.weight0); One(w.boneIndex1, w.weight1); One(w.boneIndex2, w.weight2); One(w.boneIndex3, w.weight3);
        }

        /// <summary>The four heaviest bones, heaviest first, adding up to one.</summary>
        static BoneWeight Top4(Dictionary<int, float> ws)
        {
            var list = new List<KeyValuePair<int, float>>(ws);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            float total = 0f;
            for (int i = 0; i < list.Count && i < 4; i++) total += list[i].Value;
            if (total <= 0f) total = 1f;
            var r = new BoneWeight();
            if (list.Count > 0) { r.boneIndex0 = list[0].Key; r.weight0 = list[0].Value / total; }
            if (list.Count > 1) { r.boneIndex1 = list[1].Key; r.weight1 = list[1].Value / total; }
            if (list.Count > 2) { r.boneIndex2 = list[2].Key; r.weight2 = list[2].Value / total; }
            if (list.Count > 3) { r.boneIndex3 = list[3].Key; r.weight3 = list[3].Value / total; }
            return r;
        }

        /// <summary>Two bones' weights, the heavier first (as the skinning reads them).</summary>
        static BoneWeight Two(int a, float wa, int b, float wb)
        {
            return wa >= wb ? new BoneWeight { boneIndex0 = a, weight0 = wa, boneIndex1 = b, weight1 = wb }
                            : new BoneWeight { boneIndex0 = b, weight0 = wb, boneIndex1 = a, weight1 = wa };
        }

        /// <summary><paramref name="a"/> blended a share <paramref name="f"/> of the way to <paramref name="b"/>: the four
        /// heaviest bones, heaviest first, adding up to one.</summary>
        static BoneWeight Mix(BoneWeight a, BoneWeight b, float f)
        {
            f = Mathf.Clamp01(f);
            var w = new Dictionary<int, float>();
            void Add(int i, float x) { if (x <= 0f) return; w.TryGetValue(i, out float o); w[i] = o + x; }
            Add(a.boneIndex0, a.weight0 * (1f - f)); Add(a.boneIndex1, a.weight1 * (1f - f)); Add(a.boneIndex2, a.weight2 * (1f - f)); Add(a.boneIndex3, a.weight3 * (1f - f));
            Add(b.boneIndex0, b.weight0 * f); Add(b.boneIndex1, b.weight1 * f); Add(b.boneIndex2, b.weight2 * f); Add(b.boneIndex3, b.weight3 * f);
            var list = new List<KeyValuePair<int, float>>(w);
            list.Sort((x, y) => y.Value.CompareTo(x.Value));
            float sum = 0f; for (int i = 0; i < list.Count && i < 4; i++) sum += list[i].Value;
            var r = new BoneWeight();
            if (list.Count > 0) { r.boneIndex0 = list[0].Key; r.weight0 = list[0].Value / sum; }
            if (list.Count > 1) { r.boneIndex1 = list[1].Key; r.weight1 = list[1].Value / sum; }
            if (list.Count > 2) { r.boneIndex2 = list[2].Key; r.weight2 = list[2].Value / sum; }
            if (list.Count > 3) { r.boneIndex3 = list[3].Key; r.weight3 = list[3].Value / sum; }
            return r;
        }

        /// <summary>The digit's line: through the middle of its skin, along its greatest spread, pointing as
        /// <paramref name="outward"/>.</summary>
        static void Fit(Digit d, Vector3[] verts, Vector3 outward)
        {
            Vector3 c = Vector3.zero; foreach (int v in d.points) c += verts[v]; c /= d.points.Count;
            Vector3 dir = outward.normalized;
            for (int it = 0; it < 24; it++)
            {
                Vector3 next = Vector3.zero;
                foreach (int v in d.points) { Vector3 g = verts[v] - c; next += g * Vector3.Dot(g, dir); }
                if (next.sqrMagnitude < 1e-12f) break;
                dir = next.normalized;
            }
            if (Vector3.Dot(dir, outward) < 0f) dir = -dir;
            d.centre = c; d.dir = dir;
        }

        /// <summary>How far (m) a point lies off a digit's line.</summary>
        static float Off(Vector3 p, Digit d)
        {
            Vector3 g = p - d.centre;
            return (g - d.dir * Vector3.Dot(g, d.dir)).magnitude;
        }

        static BoneWeight BindFinger(Vector3 p, Digit d, Transform[] j, Dictionary<Transform, int> index, int handI)
        {
            float t = Vector3.Dot(p - d.root, d.dir);
            float a1 = d.length * MiddleJointAt, a2 = d.length * EndJointAt;
            int lo, hi; float on;
            if (t < a1 * 0.5f) { lo = handI; hi = index[j[0]]; on = 0.5f + 0.5f * Mathf.Clamp01(t / KnuckleBehindWeb); }
            else if (t < (a1 + a2) * 0.5f) { lo = index[j[0]]; hi = index[j[1]]; on = Mathf.SmoothStep(0f, 1f, (t - (a1 - JointBlend)) / (2f * JointBlend)); }
            else { lo = index[j[1]]; hi = index[j[2]]; on = Mathf.SmoothStep(0f, 1f, (t - (a2 - JointBlend)) / (2f * JointBlend)); }
            return Two(hi, on, lo, 1f - on);
        }

        static BoneWeight BindThumb(Vector3 p, Digit d, Transform[] j, Dictionary<Transform, int> index, int handI)
        {
            float t = Vector3.Dot(p - d.root, d.dir);
            float back = ThumbRootBehindWeb - ThumbJointBehindWeb, a2 = d.length * ThumbEndJointAt;
            int lo, hi; float on;
            if (t < -JointBlend) { lo = handI; hi = index[j[0]]; on = 0.5f + 0.5f * Mathf.Clamp01((t + back) / (back - JointBlend)); }
            else if (t < a2 * 0.5f) { lo = index[j[0]]; hi = index[j[1]]; on = Mathf.SmoothStep(0f, 1f, (t + JointBlend) / (2f * JointBlend)); }
            else { lo = index[j[1]]; hi = index[j[2]]; on = Mathf.SmoothStep(0f, 1f, (t - (a2 - JointBlend)) / (2f * JointBlend)); }
            return Two(hi, on, lo, 1f - on);
        }

        /// <summary>The pieces the kept skin falls into (vertex indices; welded points count as one).</summary>
        static List<List<int>> Pieces(Dictionary<int, int> key, List<(int a, int b)> links, System.Func<int, bool> keep, int count)
        {
            var parent = new int[count];
            for (int i = 0; i < count; i++) parent[i] = i;
            int Root(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            var kept = new bool[count];
            foreach (var kv in key) if (keep(kv.Key)) kept[kv.Value] = true;
            foreach (var (a, b) in links) if (kept[a] && kept[b]) parent[Root(a)] = Root(b);
            var groups = new Dictionary<int, List<int>>();
            foreach (var kv in key)
            {
                if (!kept[kv.Value]) continue;
                int r = Root(kv.Value);
                if (!groups.TryGetValue(r, out var g)) groups[r] = g = new List<int>();
                g.Add(kv.Key);
            }
            return new List<List<int>>(groups.Values);
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
