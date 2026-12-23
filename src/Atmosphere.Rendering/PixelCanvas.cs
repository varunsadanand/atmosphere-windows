namespace Atmosphere.Rendering;

/// Draws into a premultiplied BGRA buffer and remembers which pixels to erase.
public sealed unsafe class PixelCanvas(uint* pixels, int width, int height)
{
    private readonly List<int> _drawn = [];
    public int Width => width;
    public int Height => height;

    public void Clear()
    {
        foreach (int i in _drawn) pixels[i] = 0;
        _drawn.Clear();
        if (!_glowing) return;
        int rows = Math.Min(Band, height);
        new Span<uint>(pixels + (height - rows) * width, rows * width).Clear();
        _glowing = false;
    }

    private const int Band = 140;
    private bool _glowing;

    /// Soft light along the bottom edge.
    public void DrawGlow(uint color, float alpha)
    {
        int rows = Math.Min(Band, height);
        for (int r = 0; r < rows; r++)
        {
            float t = (r + 1f) / rows;
            uint a = (uint)(Math.Clamp(alpha, 0, 0.35f) * t * t * 255);
            uint Channel(int shift) => ((color >> shift) & 255) * a / 255;
            new Span<uint>(pixels + (height - rows + r) * width, width)
                .Fill(a << 24 | Channel(16) << 16 | Channel(8) << 8 | Channel(0));
        }
        _glowing = true;
    }

    public void Draw(in Particle p, float opacity)
    {
        float reach = p.Size + 2, cos = MathF.Cos(p.Angle), sin = MathF.Sin(p.Angle);
        float length = MathF.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy);
        float ux = length > 0 ? p.Vx / length : 0, uy = length > 0 ? p.Vy / length : 1;

        for (int y = Math.Max(0, (int)(p.Y - reach)); y <= Math.Min(height - 1, (int)(p.Y + reach)); y++)
        for (int x = Math.Max(0, (int)(p.X - reach)); x <= Math.Min(width - 1, (int)(p.X + reach)); x++)
        {
            float dx = x + 0.5f - p.X, dy = y + 0.5f - p.Y, cover;
            uint color = p.Color;
            switch (p.Shape)
            {
                case Shape.Dot:
                    cover = p.Size + 0.5f - MathF.Sqrt(dx * dx + dy * dy);
                    break;
                case Shape.Soft:
                    float d = MathF.Sqrt(dx * dx + dy * dy * 6) / p.Size;
                    cover = d < 1 ? (1 - d) * (1 - d) : 0;
                    break;
                case Shape.Streak:
                    float along = dx * ux + dy * uy, side = MathF.Abs(dy * ux - dx * uy);
                    cover = MathF.Abs(along) <= p.Size ? (1.1f - side) * (0.6f + 0.4f * along / p.Size) : 0;
                    break;
                default:
                    float u = (dx * cos + dy * sin) / p.Size, v = dy * cos - dx * sin;
                    if (MathF.Abs(u) > 1) continue;
                    float half = p.Shape == Shape.Leaf
                        ? p.Size * 0.55f * (1 - u * u) * (1 + 0.18f * MathF.Cos(u * 9))
                        : p.Size * 0.65f * MathF.Sqrt(1 - u * u) * (0.7f + 0.3f * u);
                    cover = half - MathF.Abs(v) + 0.5f;
                    if (p.Shape == Shape.Leaf && MathF.Abs(v) < 0.6f) color = (color >> 1) & 0x7F7F7F; // midrib
                    break;
            }

            uint a = (uint)(Math.Clamp(cover, 0, 1) * p.Alpha * opacity * 255);
            if (a == 0) continue;
            int i = y * width + x;
            uint under = pixels[i], keep = 255 - a;
            uint Mix(int shift) => (((color >> shift) & 255) * a + ((under >> shift) & 255) * keep) / 255;
            uint outA = a + (under >> 24) * keep / 255;
            pixels[i] = outA << 24 | Mix(16) << 16 | Mix(8) << 8 | Mix(0);
            if (under == 0) _drawn.Add(i);
        }
    }
}
