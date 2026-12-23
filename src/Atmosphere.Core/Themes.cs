namespace Atmosphere.Core;

public record AtmosphereTheme(string Name, string Description, string SkyTop, string SkyBottom, EffectKind Effect = EffectKind.None);

public interface IThemeManager
{
    IReadOnlyList<AtmosphereTheme> Themes { get; }
    AtmosphereTheme Current { get; set; }
    event EventHandler? CurrentChanged;
}

public sealed class ThemeManager : IThemeManager
{
    private AtmosphereTheme _current;

    public ThemeManager() => _current = Themes[0];

    public IReadOnlyList<AtmosphereTheme> Themes { get; } =
    [
        new("Winter", "Quiet snowfall under a cold evening sky", "#1B2A44", "#6E8BAE", EffectKind.Snow),
        new("Christmas", "Gentle snow with warm pine tones", "#102A2A", "#7A4B45", EffectKind.Snow),
        new("Autumn", "Small drifting leaves in muted amber", "#3A2A2E", "#B07A4F", EffectKind.Leaves),
        new("Spring", "Soft petals in clear morning light", "#4C6480", "#D3A6B1", EffectKind.Petals),
        new("Summer", "Warm, still ambient light", "#2F6C8F", "#E0B57A", EffectKind.Dust),
        new("Rain", "Fine rain and cool greys", "#202B35", "#5C7480", EffectKind.Rain),
        new("Heavy Rain", "Dense, fast rain", "#141B24", "#3E505E", EffectKind.HeavyRain),
        new("Clear", "No precipitation", "#2D6397", "#9CC3E0"),
        new("Cloudy", "Soft drifting haze", "#46525F", "#94A0AC", EffectKind.Cloud),
        new("Night", "Deep blue calm", "#070B18", "#27365C")
    ];

    public AtmosphereTheme Current
    {
        get => _current;
        set
        {
            if (value is null || value == _current) return;
            _current = value;
            CurrentChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? CurrentChanged;
}
