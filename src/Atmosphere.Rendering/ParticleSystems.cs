using Atmosphere.Core;

namespace Atmosphere.Rendering;

public enum Shape { Dot, Streak, Leaf, Petal, Soft }

public struct Particle
{
    public float X, Y, Vx, Vy, Size, Alpha, Angle, Spin, Phase;
    public uint Color;
    public Shape Shape;
}

/// Movement and recycling shared by all effects. Count is per 1920x1080.
public abstract class ParticleSystem(int count, float sway, Random random)
{
    private Particle[] _items = [];
    private int _width, _height;
    private float _time;

    public ReadOnlySpan<Particle> Particles => _items;
    protected float Range(float min, float max) => min + random.NextSingle() * (max - min);
    protected uint Pick(params ReadOnlySpan<uint> colors) => colors[random.Next(colors.Length)];
    protected bool Chance(float p) => random.NextSingle() < p;
    protected abstract Particle Create();

    public void Update(float dt, int width, int height, double density, double speed)
    {
        if (width != _width || height != _height) (_items, _width, _height) = ([], width, height);
        int target = (int)(count * density * width * height / (1920.0 * 1080));
        if (target != _items.Length)
        {
            int old = _items.Length;
            Array.Resize(ref _items, target);
            for (int i = old; i < target; i++) _items[i] = Spawn(Range(0, height));
        }

        _time += dt;
        float move = dt * (float)speed;
        for (int i = 0; i < _items.Length; i++)
        {
            ref var p = ref _items[i];
            float wave = MathF.Sin(_time * 0.9f + p.Phase);
            p.X += (p.Vx + wave * sway) * move;
            p.Y += p.Vy * move;
            p.Angle += (p.Spin + wave * p.Spin * 0.5f) * move;
            float edge = p.Size * 2;
            if (p.Y > height + edge) p = Spawn(-edge);
            if (p.X < -edge) p.X += width + edge * 2;
            else if (p.X > width + edge) p.X -= width + edge * 2;
        }
    }

    private Particle Spawn(float y)
    {
        var p = Create();
        (p.X, p.Y, p.Phase) = (Range(0, _width), y, Range(0, MathF.Tau));
        return p;
    }

    public static ParticleSystem? For(EffectKind kind, Random random) => kind switch
    {
        EffectKind.Snow => new SnowSystem(random),
        EffectKind.Leaves => new LeafSystem(random),
        EffectKind.Rain => new RainSystem(false, random),
        EffectKind.HeavyRain => new RainSystem(true, random),
        EffectKind.Petals => new PetalSystem(random),
        EffectKind.Dust => new DustSystem(random),
        EffectKind.Cloud => new CloudSystem(random),
        _ => null
    };
}

public sealed class SnowSystem(Random r) : ParticleSystem(120, 9, r)
{
    protected override Particle Create() => new()
        { Vy = Range(18, 42), Size = Range(0.6f, 1.5f), Alpha = Range(0.5f, 1), Color = 0xFFFFFF };
}

public sealed class LeafSystem(Random r) : ParticleSystem(35, 24, r)
{
    protected override Particle Create() => new()
    {
        Shape = Shape.Leaf, Vx = Range(-6, 14), Vy = Range(24, 48), Size = Range(5, 9), Alpha = Range(0.7f, 1),
        Angle = Range(0, MathF.Tau), Spin = Range(-1.2f, 1.2f), Color = Pick(0xC66A2B, 0x8B5A33, 0xD89A35, 0xB8912F)
    };
}

public sealed class PetalSystem(Random r) : ParticleSystem(40, 18, r)
{
    protected override Particle Create()
    {
        bool leaf = Chance(0.1f);
        return new()
        {
            Shape = leaf ? Shape.Leaf : Shape.Petal, Vx = Range(-4, 10), Vy = Range(16, 32), Size = Range(3, 5.5f),
            Alpha = Range(0.6f, 0.95f), Angle = Range(0, MathF.Tau), Spin = Range(-0.7f, 0.7f),
            Color = leaf ? 0x9DBB7Au : Pick(0xF4BFD0, 0xFFF4F6, 0xE9CCEB)
        };
    }
}

public sealed class RainSystem(bool heavy, Random r) : ParticleSystem(heavy ? 420 : 180, 0, r)
{
    protected override Particle Create()
    {
        float fall = heavy ? Range(850, 1150) : Range(550, 800);
        return new()
        {
            Shape = Shape.Streak, Vx = fall * 0.12f, Vy = fall, Size = heavy ? Range(8, 15) : Range(5, 10),
            Alpha = Range(0.35f, 0.75f), Color = 0xB9D4EA
        };
    }
}

public sealed class DustSystem(Random r) : ParticleSystem(30, 6, r)
{
    protected override Particle Create() => new()
        { Vx = Range(-5, 8), Vy = Range(2, 8), Size = Range(0.7f, 1.6f), Alpha = Range(0.25f, 0.6f), Color = 0xF2D9A6 };
}

public sealed class CloudSystem(Random r) : ParticleSystem(10, 2, r)
{
    protected override Particle Create() => new()
        { Shape = Shape.Soft, Vx = Range(6, 14), Size = Range(40, 70), Alpha = Range(0.05f, 0.1f), Color = 0xD5DEE8 };
}
