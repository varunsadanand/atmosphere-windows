namespace Atmosphere.Core;

public record Palette(uint Primary, uint Secondary, uint Accent, uint Background);

public static class PaletteExtractor
{
    public static Palette Extract(ReadOnlySpan<byte> bgra)
    {
        var buckets = new Dictionary<int, (long R, long G, long B, int N)>();
        for (int i = 0; i + 3 < bgra.Length; i += 4)
        {
            int b = bgra[i], g = bgra[i + 1], r = bgra[i + 2], key = (r >> 4) << 8 | (g >> 4) << 4 | b >> 4;
            var v = buckets.GetValueOrDefault(key);
            buckets[key] = (v.R + r, v.G + g, v.B + b, v.N + 1);
        }
        var all = buckets.Values.Select(v => (R: (int)(v.R / v.N), G: (int)(v.G / v.N), B: (int)(v.B / v.N), v.N)).ToList();
        static int Max((int R, int G, int B, int N) c) => Math.Max(c.R, Math.Max(c.G, c.B));
        static double Sat((int R, int G, int B, int N) c) => Max(c) == 0 ? 0 : 1 - Math.Min(c.R, Math.Min(c.G, c.B)) / (double)Max(c);
        static uint Lift((int R, int G, int B, int N) c)
        {
            double k = Math.Max(1, 170.0 / Math.Max(1, Max(c)));
            return (uint)((int)(c.R * k) << 16 | (int)(c.G * k) << 8 | (int)(c.B * k));
        }

        // skips near-black, grey and near-white colours
        var vivid = all.Where(c => Max(c) > 40 && Sat(c) > 0.25).OrderByDescending(c => c.N * Sat(c)).ToList();
        var main = vivid.Count > 0 ? vivid[0] : (R: 108, G: 127, B: 153, N: 1);
        bool Differs((int R, int G, int B, int N) c) => Math.Abs(c.R - main.R) + Math.Abs(c.G - main.G) + Math.Abs(c.B - main.B) > 90;
        var others = vivid.Where(Differs).ToList();
        var second = others.Count > 0 ? others[0] : (R: main.R * 3 / 4, G: main.G * 3 / 4, B: Math.Min(255, main.B + 40), N: 1);
        var accent = others.Count > 1 ? others.Skip(1).MaxBy(Sat) : (R: Math.Min(255, main.R + 40), main.G, main.B, N: 1);
        var common = all.Count > 0 ? all.MaxBy(c => c.N) : main;
        uint back = (uint)((common.R / 3) << 16 | (common.G / 3) << 8 | common.B / 3);
        return new(Lift(main), Lift(second), Lift(accent), back);
    }
}
