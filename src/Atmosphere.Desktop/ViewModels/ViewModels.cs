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

    private readonly ParticleOverlay _overlay;
    private bool _snowing;
    private string _status = "Effects are off.";

    public HomeViewModel(IThemeManager themes, ParticleOverlay overlay) : base("Home")
    {
        _overlay = overlay;
        overlay.Failed += ex => Application.Current.Dispatcher.BeginInvoke(() =>
        {
            IsRunning = false;
            Status = "Effects could not start: " + ex.Message;
        });
        _themes = themes;
        _overlay.Effect = themes.Current.Effect;
        _themes.CurrentChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(Theme));
            ApplyEffect();
        };
    }

    public AtmosphereTheme Theme => _themes.Current;

    public string Status { get => _status; private set => SetProperty(ref _status, value); }

    public string[] EffectChoices { get; } = ["Follow theme", .. Enum.GetNames<EffectKind>()];
    private string _choice = "Follow theme";

    public string EffectChoice
    {
        get => _choice;
        set { if (SetProperty(ref _choice, value)) ApplyEffect(); }
    }

    private void ApplyEffect() => _overlay.Effect =
        Enum.TryParse<EffectKind>(_choice, out var manual) ? manual : _themes.Current.Effect;

    public bool IsRunning
    {
        get => _snowing;
        set
        {
            if (value && !SystemParameters.ClientAreaAnimation)
            {
                Status = "Turn on Windows animation effects to use this.";
                OnPropertyChanged();
                return;
            }
            if (!SetProperty(ref _snowing, value)) return;
            if (value) _overlay.Start(); else _overlay.Stop();
            Status = value ? "Effects are running on your main display." : "Effects are off.";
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

public sealed class CustomizeViewModel(ParticleOverlay overlay) : PageViewModel("Customize")
{
    public double Density
    {
        get => overlay.Settings.Density;
        set { overlay.Settings = overlay.Settings with { Density = value }; OnPropertyChanged(); }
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

    public MainViewModel(IThemeManager themes, ParticleOverlay overlay)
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
