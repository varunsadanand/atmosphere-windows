using System.Windows;
using Atmosphere.Core;
using Atmosphere.Rendering;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Atmosphere.Desktop.ViewModels;

public abstract class PageViewModel(string title) : ObservableObject
{
    public string Title { get; } = title;
}

public sealed class HomeViewModel : PageViewModel
{
    private readonly IThemeManager _themes;

    private readonly SnowOverlay _overlay;
    private bool _snowing;
    private string _status = "Snowfall is off.";

    public HomeViewModel(IThemeManager themes, SnowOverlay overlay) : base("Home")
    {
        _overlay = overlay;
        overlay.Failed += ex => Application.Current.Dispatcher.BeginInvoke(() =>
        {
            IsSnowing = false;
            Status = "Snowfall could not start: " + ex.Message;
        });
        _themes = themes;
        _themes.CurrentChanged += (_, _) => OnPropertyChanged(nameof(Theme));
    }

    public AtmosphereTheme Theme => _themes.Current;

    public string Status { get => _status; private set => SetProperty(ref _status, value); }

    public bool IsSnowing
    {
        get => _snowing;
        set
        {
            if (!SetProperty(ref _snowing, value)) return;
            if (value) _overlay.Start(); else _overlay.Stop();
            Status = value ? "Snow is falling on your main display." : "Snowfall is off.";
        }
    }
}

public sealed class DiscoverViewModel(IThemeManager themes) : PageViewModel("Discover")
{
    public IReadOnlyList<AtmosphereTheme> Themes => themes.Themes;

    public AtmosphereTheme Selected
    {
        get => themes.Current;
        set { themes.Current = value; OnPropertyChanged(); }
    }
}

public sealed class UpcomingViewModel(string title, string message) : PageViewModel(title)
{
    public string Message { get; } = message;
}

public sealed class CustomizeViewModel(SnowOverlay overlay) : PageViewModel("Customize")
{
    public double Density
    {
        get => overlay.Settings.Density;
        set { overlay.Settings = overlay.Settings with { Density = (int)value }; OnPropertyChanged(); }
    }

    public double Speed
    {
        get => overlay.Settings.Speed;
        set { overlay.Settings = overlay.Settings with { Speed = value }; OnPropertyChanged(); }
    }

    public double Opacity
    {
        get => overlay.Settings.Opacity;
        set { overlay.Settings = overlay.Settings with { Opacity = value }; OnPropertyChanged(); }
    }
}

public sealed class SettingsViewModel() : PageViewModel("Settings")
{
    private bool _light;

    public bool UseLightTheme
    {
        get => _light;
        set
        {
            if (!SetProperty(ref _light, value)) return;
            var name = value ? "Light" : "Dark";
            Application.Current.Resources.MergedDictionaries[0] =
                new ResourceDictionary { Source = new Uri($"Themes/{name}.xaml", UriKind.Relative) };
        }
    }
}

public sealed class MainViewModel : ObservableObject
{
    private PageViewModel _page;

    public MainViewModel(IThemeManager themes, SnowOverlay overlay)
    {
        Pages =
        [
            new HomeViewModel(themes, overlay),
            new DiscoverViewModel(themes),
            new CustomizeViewModel(overlay),
            new UpcomingViewModel("Automation", "Weather and season rules arrive in Phase 3."),
            new SettingsViewModel()
        ];
        _page = Pages[0];
    }

    public IReadOnlyList<PageViewModel> Pages { get; }

    public PageViewModel CurrentPage
    {
        get => _page;
        set => SetProperty(ref _page, value);
    }
}
