using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DS5Ambilight.Services;

public static class ColorAlgorithm
{
    private const int KmeansK = 8;
    private const int SampleWidth = 96;
    private const int SampleHeight = 54;
    private const float FilterBlackLuma = 0.10f;
    private const float FilterWhiteLuma = 0.95f;
    private const float WSat = 3.0f;
    private const float WLuma = 6.0f;
    private const float WPop = 1.0f;
    private const float TargetLuma = 0.5f;

    public static (byte r, byte g, byte b) DominantColor(Bitmap bmp)
    {
        var pixels = SamplePixels(bmp);
        var centers = KMeans(pixels, KmeansK);
        var populations = new int[KmeansK];

        foreach (var p in pixels)
        {
            int best = NearestCenter(p, centers);
            populations[best]++;
        }

        float bestScore = -1f;
        int bestIdx = -1;

        for (int i = 0; i < KmeansK; i++)
        {
            if (populations[i] == 0) continue;
            var (h, s, l) = RgbToHsl(centers[i]);
            if (l < FilterBlackLuma || l > FilterWhiteLuma) continue;

            float score = WSat * s
                        + WLuma * (1f - MathF.Abs(l - TargetLuma) * 2f)
                        + WPop * ((float)populations[i] / pixels.Length);

            if (score > bestScore)
            {
                bestScore = score;
                bestIdx = i;
            }
        }

        if (bestIdx < 0)
            bestIdx = Array.IndexOf(populations, populations.Max());

        var c = centers[bestIdx];
        return ((byte)c.r, (byte)c.g, (byte)c.b);
    }

    public static float[] FrameThumbnail(Bitmap bmp)
    {
        using var thumb = new Bitmap(bmp, 32, 18);
        var result = new float[32 * 18 * 3];
        int idx = 0;
        for (int y = 0; y < 18; y++)
            for (int x = 0; x < 32; x++)
            {
                var px = thumb.GetPixel(x, y);
                var (l, a, b2) = RgbToLab(px.R, px.G, px.B);
                result[idx++] = l;
                result[idx++] = a;
                result[idx++] = b2;
            }
        return result;
    }

    public static float SceneDelta(float[] a, float[] b)
    {
        float sum = 0;
        int pixels = a.Length / 3;
        for (int i = 0; i < a.Length; i += 3)
        {
            float dl = a[i] - b[i], da = a[i + 1] - b[i + 1], db = a[i + 2] - b[i + 2];
            sum += MathF.Sqrt(dl * dl + da * da + db * db);
        }
        return sum / pixels;
    }

    private static (int r, int g, int b)[] SamplePixels(Bitmap bmp)
    {
        using var small = new Bitmap(bmp, SampleWidth, SampleHeight);
        var pixels = new (int r, int g, int b)[SampleWidth * SampleHeight];
        int idx = 0;
        for (int y = 0; y < SampleHeight; y++)
            for (int x = 0; x < SampleWidth; x++)
            {
                var px = small.GetPixel(x, y);
                pixels[idx++] = (px.R, px.G, px.B);
            }
        return pixels;
    }

    private static (int r, int g, int b)[] KMeans((int r, int g, int b)[] pixels, int k)
    {
        var rng = new Random(42);
        var centers = pixels.OrderBy(_ => rng.Next()).Take(k).ToArray();

        for (int iter = 0; iter < 10; iter++)
        {
            var sums = new (long r, long g, long b)[k];
            var counts = new int[k];

            foreach (var p in pixels)
            {
                int c = NearestCenter(p, centers);
                sums[c].r += p.r;
                sums[c].g += p.g;
                sums[c].b += p.b;
                counts[c]++;
            }

            bool changed = false;
            for (int i = 0; i < k; i++)
            {
                if (counts[i] == 0) continue;
                var nr = (int)(sums[i].r / counts[i]);
                var ng = (int)(sums[i].g / counts[i]);
                var nb = (int)(sums[i].b / counts[i]);
                if (centers[i] != (nr, ng, nb)) changed = true;
                centers[i] = (nr, ng, nb);
            }
            if (!changed) break;
        }
        return centers;
    }

    private static int NearestCenter((int r, int g, int b) p, (int r, int g, int b)[] centers)
    {
        int best = 0;
        long bestDist = long.MaxValue;
        for (int i = 0; i < centers.Length; i++)
        {
            long dr = p.r - centers[i].r, dg = p.g - centers[i].g, db = p.b - centers[i].b;
            long d = dr * dr + dg * dg + db * db;
            if (d < bestDist) { bestDist = d; best = i; }
        }
        return best;
    }

    private static (float h, float s, float l) RgbToHsl((int r, int g, int b) c)
    {
        float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f;
        float max = MathF.Max(r, MathF.Max(g, b));
        float min = MathF.Min(r, MathF.Min(g, b));
        float l = (max + min) / 2f;
        if (max == min) return (0, 0, l);
        float d = max - min;
        float s = l > 0.5f ? d / (2f - max - min) : d / (max + min);
        float h = max == r ? (g - b) / d + (g < b ? 6 : 0)
                : max == g ? (b - r) / d + 2
                :             (r - g) / d + 4;
        return (h / 6f, s, l);
    }

    private static (float l, float a, float b) RgbToLab(byte r, byte g, byte b2)
    {
        float fr = r / 255f, fg = g / 255f, fb = b2 / 255f;
        fr = fr > 0.04045f ? MathF.Pow((fr + 0.055f) / 1.055f, 2.4f) : fr / 12.92f;
        fg = fg > 0.04045f ? MathF.Pow((fg + 0.055f) / 1.055f, 2.4f) : fg / 12.92f;
        fb = fb > 0.04045f ? MathF.Pow((fb + 0.055f) / 1.055f, 2.4f) : fb / 12.92f;

        float x = (fr * 0.4124f + fg * 0.3576f + fb * 0.1805f) / 0.95047f;
        float y = (fr * 0.2126f + fg * 0.7152f + fb * 0.0722f) / 1.00000f;
        float z = (fr * 0.0193f + fg * 0.1192f + fb * 0.9505f) / 1.08883f;

        static float F(float t) => t > 0.008856f ? MathF.Cbrt(t) : 7.787f * t + 16f / 116f;
        float fx = F(x), fy = F(y), fz = F(z);
        return (116f * fy - 16f, 500f * (fx - fy), 200f * (fy - fz));
    }
}
