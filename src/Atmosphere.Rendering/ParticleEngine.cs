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
    public int LayerCount => _layers.Count;

    public void Render(PixelCanvas canvas, EffectKind active, float dt, double density, double speed, double opacity)
    {
        if (active != EffectKind.None && !_layers.Exists(l => l.Kind == active)
            && ParticleSystem.For(active, random) is { } created)
            _layers.Add(new(active, created));

        canvas.Clear();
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
