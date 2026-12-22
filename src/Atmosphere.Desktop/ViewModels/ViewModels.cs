using System.Windows;
using Atmosphere.Core;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Atmosphere.Desktop.ViewModels;

public abstract class PageViewModel(string title) : ObservableObject
{
    public string Title { get; } = title;
}

public sealed class HomeViewModel : PageViewModel
{
    private readonly IThemeManager _themes;

    public HomeViewModel(IThemeManager themes) : base("Home")
    {
        _themes = themes;
        _themes.CurrentChanged += (_, _) => OnPropertyChanged(nameof(Theme));
    }

    public AtmosphereTheme Theme => _themes.Current;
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

    public MainViewModel(IThemeManager themes)
    {
        Pages =
        [
            new HomeViewModel(themes),
            new DiscoverViewModel(themes),
            new UpcomingViewModel("Customize", "Particle controls arrive with the snow overlay in Phase 2."),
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
