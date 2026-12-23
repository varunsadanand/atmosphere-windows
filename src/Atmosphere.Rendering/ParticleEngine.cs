using Atmosphere.Core;

namespace Atmosphere.Rendering;

/// Keeps the active effect running and cross-fades when it changes.
public sealed class ParticleEngine(Random random)
{
    private sealed class Layer(EffectKind kind, ParticleSystem system)
    {
        public readonly EffectKind Kind = kind;
        public readonly ParticleSystem System = system;
        public float Fade;
    }

    private readonly List<Layer> _layers = [];
    private readonly float[] _rgb = new float[3];
    private float _alpha;
    public int LayerCount => _layers.Count;

    public void Render(PixelCanvas canvas, EffectKind active, float dt, double density, double speed, double opacity, Glow? glow = null)
    {
        if (active != EffectKind.None && !_layers.Exists(l => l.Kind == active)
            && ParticleSystem.For(active, random) is { } created)
            _layers.Add(new(active, created));

        canvas.Clear();
        // ease colour and brightness so nothing flashes
        float ease = Math.Min(1, dt * 1.5f), target = glow?.Alpha ?? 0;
        _alpha += (target - _alpha) * Math.Min(1, dt * (target > _alpha ? 6 : 2));
        if (glow is not null)
            for (int c = 0; c < 3; c++) _rgb[c] += (((glow.Color >> (c * 8)) & 255) - _rgb[c]) * ease;
        if (_alpha > 0.005f)
            canvas.DrawGlow((uint)_rgb[2] << 16 | (uint)_rgb[1] << 8 | (uint)_rgb[0], _alpha);
        for (int i = _layers.Count - 1; i >= 0; i--)
        {
            var layer = _layers[i];
            layer.Fade = Math.Clamp(layer.Fade + (layer.Kind == active ? dt : -dt), 0, 1); // 1 s fade
            if (layer.Fade <= 0 && layer.Kind != active) { _layers.RemoveAt(i); continue; }
            layer.System.Update(dt, canvas.Width, canvas.Height, density, speed);
            foreach (ref readonly var p in layer.System.Particles) canvas.Draw(p, (float)opacity * layer.Fade);
        }
    }
}
