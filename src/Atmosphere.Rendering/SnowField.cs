namespace Atmosphere.Rendering;

/// <param name="Density">Flakes per 1920x1080 screen.</param>
public sealed record SnowSettings(int Density = 120, double Speed = 1.0, double Opacity = 0.6);

public struct Flake
{
    public float X, Y, Radius, Fall, Phase, Alpha;
}

public sealed class SnowField(Random random)
{
    private Flake[] _flakes = [];
    private int _width, _height;
    private double _time;

    public ReadOnlySpan<Flake> Flakes => _flakes;

    public void Update(double seconds, int width, int height, SnowSettings settings)
    {
        int count = (int)(settings.Density * ((double)width * height / (1920 * 1080)));
        if (width != _width || height != _height) _flakes = [];
        (_width, _height) = (width, height);

        if (count != _flakes.Length)
        {
            int old = _flakes.Length;
            Array.Resize(ref _flakes, count);
            for (int i = old; i < count; i++) _flakes[i] = Spawn(random.NextSingle() * height);
        }

        _time += seconds;
        for (int i = 0; i < _flakes.Length; i++)
        {
            ref var f = ref _flakes[i];
            f.Y += (float)(f.Fall * settings.Speed * seconds);
            f.X += (float)(Math.Sin(_time * 0.6 + f.Phase) * 8 * seconds);
            if (f.Y > height) f = Spawn(-2);
            if (f.X < 0) f.X += width;
            if (f.X >= width) f.X -= width;
        }
    }

    private Flake Spawn(float y) => new()
    {
        X = random.NextSingle() * _width,
        Y = y,
        Radius = 0.6f + random.NextSingle() * 0.9f,   // 1.2 to 3 px wide
        Fall = 18 + random.NextSingle() * 24,          // px per second
        Phase = random.NextSingle() * MathF.Tau,
        Alpha = 0.5f + random.NextSingle() * 0.5f
    };
}
