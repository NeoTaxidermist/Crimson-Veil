param([string]$Dir, [string]$Out, [int]$Width = 400, [int]$Step = 2, [int]$Delay = 7)
# PNG frame folder -> looping GIF: one median-cut palette (255 colours) for the whole clip, pixels that did not change
# since the last frame written as transparent (index 255) so the background compresses away.
Add-Type -AssemblyName System.Drawing
if (-not ('GifMaker' -as [type])) {
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class GifMaker
{
    static byte[] Pixels(Bitmap src, int w, int h)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.DrawImage(src, 0, 0, w, h);
            }
            var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            var row = new byte[d.Stride * h];
            Marshal.Copy(d.Scan0, row, 0, row.Length);
            bmp.UnlockBits(d);
            var px = new byte[w * h * 3];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int s = y * d.Stride + x * 3, t = (y * w + x) * 3;
                px[t] = row[s + 2]; px[t + 1] = row[s + 1]; px[t + 2] = row[s];
            }
            return px;
        }
    }

    class Box { public List<int> bins; }

    static int[][] MedianCut(long[] hist, int colours)
    {
        var all = new List<int>();
        for (int i = 0; i < hist.Length; i++) if (hist[i] > 0) all.Add(i);
        var boxes = new List<Box> { new Box { bins = all } };
        while (boxes.Count < colours)
        {
            Box best = null; int bestAxis = 0; double bestScore = -1;
            foreach (var b in boxes)
            {
                if (b.bins.Count < 2) continue;
                int[] mn = { 99, 99, 99 }, mx = { -1, -1, -1 }; double w = 0;
                foreach (var i in b.bins)
                {
                    int[] c = { i >> 10, (i >> 5) & 31, i & 31 };
                    for (int k = 0; k < 3; k++) { mn[k] = Math.Min(mn[k], c[k]); mx[k] = Math.Max(mx[k], c[k]); }
                    w += Math.Sqrt(hist[i]);
                }
                int axis = 0; for (int k = 1; k < 3; k++) if (mx[k] - mn[k] > mx[axis] - mn[axis]) axis = k;
                double score = (mx[axis] - mn[axis]) * Math.Sqrt(w);
                if (score > bestScore) { bestScore = score; best = b; bestAxis = axis; }
            }
            if (best == null) break;
            int sh = bestAxis == 0 ? 10 : bestAxis == 1 ? 5 : 0;
            best.bins.Sort((a, c) => ((a >> sh) & 31).CompareTo((c >> sh) & 31));
            double total = 0; foreach (var i in best.bins) total += Math.Sqrt(hist[i]);
            double acc = 0; int cut = 1;
            for (int j = 0; j < best.bins.Count - 1; j++) { acc += Math.Sqrt(hist[best.bins[j]]); if (acc >= total / 2) { cut = j + 1; break; } }
            var lo = best.bins.GetRange(0, cut); var hi = best.bins.GetRange(cut, best.bins.Count - cut);
            boxes.Remove(best); boxes.Add(new Box { bins = lo }); boxes.Add(new Box { bins = hi });
        }
        var pal = new int[boxes.Count][];
        for (int b = 0; b < boxes.Count; b++)
        {
            double r = 0, g = 0, bl = 0, n = 0;
            foreach (var i in boxes[b].bins) { double c = hist[i]; r += ((i >> 10) * 8 + 4) * c; g += (((i >> 5) & 31) * 8 + 4) * c; bl += ((i & 31) * 8 + 4) * c; n += c; }
            pal[b] = new[] { (int)(r / n), (int)(g / n), (int)(bl / n) };
        }
        return pal;
    }

    class Bits
    {
        public List<byte> data = new List<byte>(); int cur, n;
        public void Write(int code, int size) { cur |= code << n; n += size; while (n >= 8) { data.Add((byte)cur); cur >>= 8; n -= 8; } }
        public void Flush() { if (n > 0) data.Add((byte)cur); cur = 0; n = 0; }
    }

    static void Lzw(BinaryWriter o, byte[] idx)
    {
        const int min = 8; int clear = 1 << min, eoi = clear + 1;
        var bits = new Bits();
        var dict = new Dictionary<int, int>();
        int size = min + 1, next = eoi + 1;
        bits.Write(clear, size);
        int prefix = idx[0];
        for (int i = 1; i < idx.Length; i++)
        {
            int k = idx[i], key = (prefix << 8) | k, code;
            if (dict.TryGetValue(key, out code)) { prefix = code; continue; }
            bits.Write(prefix, size);
            if (next < 4096) { dict[key] = next++; if (next > (1 << size) && size < 12) size++; }
            else { bits.Write(clear, size); dict.Clear(); size = min + 1; next = eoi + 1; }
            prefix = k;
        }
        bits.Write(prefix, size);
        bits.Write(eoi, size);
        bits.Flush();
        o.Write((byte)min);
        for (int p = 0; p < bits.data.Count; p += 255)
        {
            int len = Math.Min(255, bits.data.Count - p);
            o.Write((byte)len); o.Write(bits.data.GetRange(p, len).ToArray());
        }
        o.Write((byte)0);
    }

    public static string Make(string[] files, string outPath, int w, int delay)
    {
        int h = 0; var frames = new List<byte[]>();
        foreach (var f in files)
            using (var src = new Bitmap(f)) { h = (int)Math.Round(w * src.Height / (double)src.Width); frames.Add(Pixels(src, w, h)); }
        var hist = new long[32768];
        foreach (var px in frames) for (int i = 0; i < px.Length; i += 3) hist[((px[i] >> 3) << 10) | ((px[i + 1] >> 3) << 5) | (px[i + 2] >> 3)]++;
        var pal = MedianCut(hist, 255);
        var lut = new byte[32768];
        for (int i = 0; i < 32768; i++)
        {
            if (hist[i] == 0 && false) continue;
            int r = (i >> 10) * 8 + 4, g = ((i >> 5) & 31) * 8 + 4, b = (i & 31) * 8 + 4, best = 0, bd = int.MaxValue;
            for (int p = 0; p < pal.Length; p++)
            {
                int dr = r - pal[p][0], dg = g - pal[p][1], db = b - pal[p][2], d = 3 * dr * dr + 4 * dg * dg + 2 * db * db;
                if (d < bd) { bd = d; best = p; }
            }
            lut[i] = (byte)best;
        }
        using (var o = new BinaryWriter(File.Create(outPath)))
        {
            o.Write(new[] { (byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a' });
            o.Write((ushort)w); o.Write((ushort)h);
            o.Write((byte)0xF7); o.Write((byte)0); o.Write((byte)0);
            for (int p = 0; p < 256; p++)
                if (p < pal.Length) { o.Write((byte)pal[p][0]); o.Write((byte)pal[p][1]); o.Write((byte)pal[p][2]); }
                else { o.Write((byte)0); o.Write((byte)0); o.Write((byte)0); }
            o.Write(new byte[] { 0x21, 0xFF, 0x0B }); o.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
            o.Write(new byte[] { 3, 1, 0, 0, 0 });
            byte[] shown = null;
            foreach (var px in frames)
            {
                var idx = new byte[w * h];
                for (int i = 0; i < idx.Length; i++) idx[i] = lut[((px[i * 3] >> 3) << 10) | ((px[i * 3 + 1] >> 3) << 5) | (px[i * 3 + 2] >> 3)];
                var outIdx = (byte[])idx.Clone();
                if (shown != null) for (int i = 0; i < idx.Length; i++) if (idx[i] == shown[i]) outIdx[i] = 255;
                shown = idx;
                o.Write(new byte[] { 0x21, 0xF9, 4, (byte)(0x04 | 0x01) }); o.Write((ushort)delay); o.Write((byte)255); o.Write((byte)0);
                o.Write((byte)0x2C); o.Write((ushort)0); o.Write((ushort)0); o.Write((ushort)w); o.Write((ushort)h); o.Write((byte)0);
                Lzw(o, outIdx);
            }
            o.Write((byte)0x3B);
        }
        return w + "x" + h + " " + frames.Count + " frames " + new FileInfo(outPath).Length / 1024 + " KB";
    }
}
'@
}
$files = @(Get-ChildItem $Dir -Filter f*.png | Sort-Object Name | ForEach-Object { $_.FullName })
$pick = @(for ($i = 0; $i -lt $files.Count; $i += $Step) { $files[$i] })
[GifMaker]::Make($pick, $Out, $Width, $Delay)
