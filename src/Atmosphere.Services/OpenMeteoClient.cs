using System.Globalization;
using System.Text.Json;
using Atmosphere.Core;

namespace Atmosphere.Services;

/// Open-Meteo: no API key. Results are cached for 30 minutes per city.
public sealed class OpenMeteoClient(HttpClient http) : IWeatherProvider
{
    private (string City, DateTime At, Weather Data)? _cache;

    public async Task<Weather> GetAsync(string city, CancellationToken token = default)
    {
        city = city.Trim();
        if (_cache is { } c && c.City == city && DateTime.UtcNow - c.At < TimeSpan.FromMinutes(30)) return c.Data;

        using var geo = await Json($"https://geocoding-api.open-meteo.com/v1/search?count=1&name={Uri.EscapeDataString(city)}", token);
        if (!geo.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
            throw new InvalidOperationException($"No place called '{city}' was found.");
        var place = results[0];
        string lat = place.GetProperty("latitude").GetDouble().ToString(CultureInfo.InvariantCulture);
        string lon = place.GetProperty("longitude").GetDouble().ToString(CultureInfo.InvariantCulture);
        string name = place.GetProperty("name").GetString()!;
        if (place.TryGetProperty("country", out var country)) name += ", " + country.GetString();

        using var doc = await Json($"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
            "&current=temperature_2m,weather_code,is_day&daily=sunrise,sunset&timezone=auto&forecast_days=1", token);
        var now = doc.RootElement.GetProperty("current");
        var daily = doc.RootElement.GetProperty("daily");
        string Time(string key) => daily.GetProperty(key)[0].GetString()!.Split('T')[^1];

        var weather = new Weather(name, now.GetProperty("temperature_2m").GetDouble(),
            now.GetProperty("weather_code").GetInt32(), now.GetProperty("is_day").GetInt32() == 1,
            Time("sunrise"), Time("sunset"));
        _cache = (city, DateTime.UtcNow, weather);
        return weather;
    }

    private async Task<JsonDocument> Json(string url, CancellationToken token) =>
        JsonDocument.Parse(await http.GetStringAsync(url, token));
}
