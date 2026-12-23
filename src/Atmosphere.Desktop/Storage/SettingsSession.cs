using Atmosphere.Core;
using Atmosphere.Desktop.ViewModels;
using Microsoft.Extensions.Logging;

namespace Atmosphere.Desktop.Storage;

/// Copies saved settings into the view models and back.
public sealed class SettingsSession(ISettingsStore store, MainViewModel main, IThemeManager themes, ILogger<SettingsSession> log)
{
    private T Page<T>() => main.Pages.OfType<T>().Single();

    public void Load()
    {
        try
        {
            var s = store.Load();
            var (home, custom, auto) = (Page<HomeViewModel>(), Page<CustomizeViewModel>(), Page<AutomationViewModel>());
            themes.Current = themes.Themes.FirstOrDefault(t => t.Name == s.Theme) ?? themes.Current;
            Page<SettingsViewModel>().UseLightTheme = s.LightTheme;
            (custom.Density, custom.Speed, custom.Opacity) = (s.Density, s.Speed, s.Opacity);
            (auto.City, auto.Region, auto.Priority, auto.Mode) = (s.City, s.Region, s.Priority, s.Mode);
            (auto.Music.Sensitivity, auto.Music.Intensity) = (s.Sensitivity, s.Intensity);
            home.EffectChoice = s.Effect;
            home.IsRunning = s.EffectsOn;
            auto.Music.IsEnabled = s.Music;
        }
        catch (Exception ex) { log.LogWarning(ex, "Settings could not be loaded; using defaults"); }
    }

    public void Save()
    {
        try
        {
            var (home, custom, auto) = (Page<HomeViewModel>(), Page<CustomizeViewModel>(), Page<AutomationViewModel>());
            store.Save(new(themes.Current.Name, auto.Mode, auto.Region, auto.City, auto.Priority, home.EffectChoice,
                home.IsRunning, custom.Density, custom.Speed, custom.Opacity, auto.Music.IsEnabled,
                auto.Music.Sensitivity, auto.Music.Intensity, Page<SettingsViewModel>().UseLightTheme));
        }
        catch (Exception ex) { log.LogWarning(ex, "Settings could not be saved"); }
    }
}
