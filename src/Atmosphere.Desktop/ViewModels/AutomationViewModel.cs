using System.Windows.Input;
using System.Windows.Threading;
using Atmosphere.Core;
using CommunityToolkit.Mvvm.Input;

namespace Atmosphere.Desktop.ViewModels;

public sealed class AutomationViewModel : PageViewModel
{
    private readonly IThemeManager _themes;
    private readonly IWeatherProvider _weather;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMinutes(1) };
    private AutomationMode _mode;
    private SeasonRegion _region = SeasonRegion.India;
    private string _city = "", _status = "You choose the theme in Discover.";
    private bool _applying;
    private int _version;

    public AutomationViewModel(IThemeManager themes, IWeatherProvider weather, MusicViewModel music) : base("Automation")
    {
        (_themes, _weather, Music) = (themes, weather, music);
        UpdateCommand = new AsyncRelayCommand(RefreshAsync);
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();
        // Picking a theme by hand takes over from automation.
        themes.CurrentChanged += (_, _) => { if (!_applying) Mode = AutomationMode.Manual; };
    }

    public MusicViewModel Music { get; }
    private CombinePriority _priority;
    public CombinePriority[] Priorities { get; } = Enum.GetValues<CombinePriority>();
    public CombinePriority Priority
    {
        get => _priority;
        set { if (SetProperty(ref _priority, value)) _ = RefreshAsync(); }
    }
    public AutomationMode[] Modes { get; } = Enum.GetValues<AutomationMode>();
    public SeasonRegion[] Regions { get; } = Enum.GetValues<SeasonRegion>();
    public ICommand UpdateCommand { get; }
    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    public string City { get => _city; set => SetProperty(ref _city, value); }

    public AutomationMode Mode
    {
        get => _mode;
        set { if (SetProperty(ref _mode, value)) _ = RefreshAsync(); }
    }

    public SeasonRegion Region
    {
        get => _region;
        set { if (SetProperty(ref _region, value)) _ = RefreshAsync(); }
    }

    private async Task RefreshAsync()
    {
        int version = ++_version; // results from an older request are ignored
        try
        {
            if (Mode == AutomationMode.Manual) Status = "You choose the theme in Discover.";
            else if (Mode == AutomationMode.Season)
            {
                var name = AutomationRules.ForSeason(DateTime.Now, Region);
                Apply(name);
                Status = $"Season theme: {name}";
            }
            else if (Mode == AutomationMode.Combined && string.IsNullOrWhiteSpace(City))
            {
                Apply(AutomationRules.ForSeason(DateTime.Now, Region));
                Status = "Using the season. Enter a city to add weather.";
            }
            else if (string.IsNullOrWhiteSpace(City)) Status = "Enter your city, then select Update weather.";
            else
            {
                var w = await _weather.GetAsync(City);
                if (version != _version) return;
                var theme = AutomationRules.ForWeather(w.Code, w.IsDay);
                if (Mode == AutomationMode.Combined)
                    theme = AutomationRules.Combine(theme, AutomationRules.ForSeason(DateTime.Now, Region), Priority);
                Apply(theme);
                Status = $"{w.Place}: {w.Temperature:0}°C, {_themes.Current.Name}. Sunrise {w.Sunrise}, sunset {w.Sunset}.";
            }
        }
        catch (Exception ex)
        {
            if (version == _version) Status = "Weather is unavailable, keeping the current theme. " + ex.Message;
        }
    }

    private void Apply(string name)
    {
        _applying = true;
        try { _themes.Current = _themes.Themes.First(t => t.Name == name); }
        finally { _applying = false; }
    }
}
