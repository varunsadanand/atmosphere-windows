namespace Atmosphere.Core;

public enum AutomationMode { Manual, Weather, Season, Combined }
public enum SeasonRegion { NorthernTemperate, SouthernTemperate, India, Tropical }

public record Weather(string Place, double Temperature, int Code, bool IsDay, string Sunrise, string Sunset);

public interface IWeatherProvider
{
    Task<Weather> GetAsync(string city, CancellationToken token = default);
}

/// Each rule returns the name of a theme in ThemeManager.
public static class AutomationRules
{
    // WMO weather codes, as returned by Open-Meteo
    public static string ForWeather(int code, bool isDay) => code switch
    {
        0 or 1 => isDay ? "Clear" : "Night",
        2 or 3 or 45 or 48 => "Cloudy",
        65 or 67 or 82 or 95 or 96 or 99 => "Heavy Rain",
        >= 51 and <= 64 or 66 or 80 or 81 => "Rain",
        >= 71 and <= 77 or 85 or 86 => "Winter",
        _ => "Clear"
    };

    public static string Combine(string weather, string season, CombinePriority priority) => priority switch
    {
        CombinePriority.WeatherFirst => weather,
        CombinePriority.SeasonFirst => season,
        _ => weather is "Rain" or "Heavy Rain" or "Winter" ? weather : season
    };

    public static string ForSeason(DateTime date, SeasonRegion region)
    {
        int m = date.Month;
        if (region == SeasonRegion.India)
            return m switch { >= 3 and <= 5 => "Summer", >= 6 and <= 9 => "Rain", 10 or 11 => "Cloudy", _ => "Clear" };
        if (region == SeasonRegion.Tropical) return "Clear";
        if (region == SeasonRegion.SouthernTemperate) m = (m + 5) % 12 + 1;
        return m switch { >= 3 and <= 5 => "Spring", >= 6 and <= 8 => "Summer", >= 9 and <= 11 => "Autumn", _ => "Winter" };
    }
}
