using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// The scarf's fold limit made faster (v0.205.6, the user: optimise, but the scarf's quality must stay) draws exactly
    /// what it drew before: <see cref="VeilRenderer.ClampFolds"/> against the version it replaced, kept here word for word,
    /// on strands of every kind - curls, kinks, steps of no length, weapon parts - to the bit.
    /// </summary>
    [Category("Veil")]
    public class VeilFoldTests
    {
        [Test]
        public void ClampFolds_IsTheSame_ToTheBit_AsBefore()
        {
            var rng = new System.Random(205);
            int checkedStrands = 0;
            for (int trial = 0; trial < 400; trial++)
            {
                int count = 3 + rng.Next(140);
                int baseV = rng.Next(3) * 2;
                var verts = new Vector3[baseV + count * 2 + 4];
                var data = new Vector2[verts.Length];
                bool withData = trial % 3 != 0;
                // a line that curls (now and then a tight whorl), with its width across it, kinks and repeated points
                float heading = (float)rng.NextDouble() * 6.28f, bend = (float)(rng.NextDouble() - 0.5) * (trial % 5 == 0 ? 2.5f : 0.4f);
                Vector2 at = Vector2.zero;
                for (int k = 0; k < count; k++)
                {
                    float step = rng.Next(12) == 0 ? 0f : 0.02f + (float)rng.NextDouble() * 0.06f;   // (steps of no length)
                    if (rng.Next(15) == 0) heading += (float)(rng.NextDouble() - 0.5) * 3f;            // (kinks)
                    heading += bend;
                    at += new Vector2(Mathf.Cos(heading), Mathf.Sin(heading)) * step;
                    float half = 0.02f + (float)rng.NextDouble() * 0.3f;
                    var across = new Vector3(-Mathf.Sin(heading), Mathf.Cos(heading), (float)(rng.NextDouble() - 0.5) * 0.2f) * half;
                    int v = baseV + k * 2;
                    var mid = new Vector3(at.x, at.y, (float)rng.NextDouble() * 0.1f);
                    verts[v] = mid + across;
                    verts[v + 1] = mid - across;
                    data[v] = data[v + 1] = new Vector2(rng.Next(6) == 0 ? 0.9f : (float)rng.NextDouble() * 0.4f, 0f);
                }
                var expected = (Vector3[])verts.Clone();
                Before(expected, withData ? data : null, baseV, count);
                VeilRenderer.ClampFolds(verts, withData ? data : null, baseV, count);
                for (int i = 0; i < verts.Length; i++)
                {
                    Assert.AreEqual(expected[i].x, verts[i].x, 0f, $"trial {trial}, vertex {i}: x");
                    Assert.AreEqual(expected[i].y, verts[i].y, 0f, $"trial {trial}, vertex {i}: y");
                    Assert.AreEqual(expected[i].z, verts[i].z, 0f, $"trial {trial}, vertex {i}: z");
                }
                checkedStrands++;
            }
            Assert.AreEqual(400, checkedStrands);
        }

        // ---- VeilRenderer.ClampFolds up to v0.205.5, as it was --------------------------------------------------------

        static float[] foldLimit = new float[0];

        static void Before(Vector3[] verts, Vector2[] data, int baseV, int count)
        {
            if (foldLimit.Length < count) foldLimit = new float[count];
            for (int k = 0; k < count; k++) foldLimit[k] = float.MaxValue;
            for (int k = 1; k < count - 1; k++)
            {
                int v = baseV + k * 2;
                if (data != null && data[v].x > 0.5f) continue;
                int reach = Mathf.Max(1, Mathf.Min(VeilRenderer.FoldReach, Mathf.Min(k, count - 1 - k)));
                float turn = 0f, arc = 0f, prevLen = 0f;
                Vector3 prev = Vector3.zero;
                bool havePrev = false;
                for (int j = k - reach; j < k + reach; j++)
                {
                    int ja = baseV + j * 2, jb = ja + 2;
                    Vector3 step = (verts[jb] + verts[jb + 1] - verts[ja] - verts[ja + 1]) * 0.5f;
                    step.z = 0f;
                    float len = step.magnitude;
                    if (len < 1e-6f) continue;
                    if (havePrev)
                    {
                        turn += Mathf.Atan2(prev.x * step.y - prev.y * step.x, prev.x * step.x + prev.y * step.y);
                        arc += 0.5f * (prevLen + len);
                    }
                    prev = step;
                    prevLen = len;
                    havePrev = true;
                }
                turn = Mathf.Abs(turn);
                if (turn < 1e-3f || arc < 1e-5f) continue;
                foldLimit[k] = 0.9f * arc / turn;
            }
            if (count > 2) { foldLimit[0] = foldLimit[1]; foldLimit[count - 1] = foldLimit[count - 2]; }
            for (int k = 0; k < count; k++)
            {
                int v = baseV + k * 2;
                if (data != null && data[v].x > 0.5f) continue;
                float limit = float.MaxValue;
                for (int j = Mathf.Max(0, k - VeilRenderer.FoldSpread); j <= Mathf.Min(count - 1, k + VeilRenderer.FoldSpread); j++)
                    limit = Mathf.Min(limit, foldLimit[j] * (1f + VeilRenderer.FoldEase * Mathf.Abs(k - j)));
                Vector3 half = (verts[v] - verts[v + 1]) * 0.5f;
                float hl = half.magnitude;
                if (hl <= limit) continue;
                Vector3 c1 = (verts[v] + verts[v + 1]) * 0.5f;
                half *= limit / hl;
                verts[v] = c1 + half;
                verts[v + 1] = c1 - half;
            }
        }
    }
}
