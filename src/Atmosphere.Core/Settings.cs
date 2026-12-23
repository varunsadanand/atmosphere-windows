namespace Atmosphere.Core;

public enum CombinePriority { RainAndSnowFirst, WeatherFirst, SeasonFirst }

public record AppSettings(string Theme = "Winter", AutomationMode Mode = AutomationMode.Manual,
    SeasonRegion Region = SeasonRegion.India, string City = "", CombinePriority Priority = CombinePriority.RainAndSnowFirst,
    string Effect = "Follow theme", bool EffectsOn = false, double Density = 1, double Speed = 1, double Opacity = 0.6,
    bool Music = false, double Sensitivity = 1, double Intensity = 0.5, bool LightTheme = false);

public interface ISettingsStore
{
    AppSettings Load();
    void Save(AppSettings settings);
}
