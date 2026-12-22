namespace Atmosphere.Core;

public record AtmosphereTheme(string Name, string Description, string SkyTop, string SkyBottom);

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
        new("Winter", "Quiet snowfall under a cold evening sky", "#1B2A44", "#6E8BAE"),
        new("Christmas", "Gentle snow with warm pine tones", "#102A2A", "#7A4B45"),
        new("Autumn", "Small drifting leaves in muted amber", "#3A2A2E", "#B07A4F"),
        new("Spring", "Soft petals in clear morning light", "#4C6480", "#D3A6B1"),
        new("Summer", "Warm, still ambient light", "#2F6C8F", "#E0B57A"),
        new("Rain", "Fine rain and cool greys", "#202B35", "#5C7480"),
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
