using System.Windows.Threading;
using Atmosphere.Core;
using Atmosphere.Desktop.Media;
using Atmosphere.Rendering;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Atmosphere.Desktop.ViewModels;

public sealed class MusicViewModel : ObservableObject
{
    private readonly LoopbackListener _listener;
    private readonly NowPlaying _playing;
    private readonly ParticleOverlay _overlay;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private bool _enabled;
    private int _ticks, _beats;
    private bool _reading, _playing2, _session;
    private int _misses;
    private Artwork? _art;
    private float _level;
    private string _status = "Music glow is off.";

    public MusicViewModel(LoopbackListener listener, NowPlaying playing, ParticleOverlay overlay)
    {
        (_listener, _playing, _overlay) = (listener, playing, overlay);
        _timer.Tick += async (_, _) => await TickAsync();
    }

    public double Sensitivity { get; set; } = 1;
    public double Intensity { get; set; } = 0.5;
    public System.Windows.Media.ImageSource? Artwork => _art?.Image;
    public string[] Swatches => _art is { Colors: var c }
        ? [Hex(c.Primary), Hex(c.Secondary), Hex(c.Accent), Hex(c.Background)] : [];
    public bool IsPlaying { get => _playing2; private set => SetProperty(ref _playing2, value); }
    public float Level { get => _level; private set => SetProperty(ref _level, value); }
    private static string Hex(uint color) => $"#{color:X6}";

    private void Show(Artwork? art)
    {
        if (_art == art) return;
        _art = art;
        OnPropertyChanged(nameof(Artwork));
        OnPropertyChanged(nameof(Swatches));
    }
    public string Status { get => _status; private set => SetProperty(ref _status, value); }

    public bool IsEnabled
    {
        get => _enabled;
        set
        {
            if (!SetProperty(ref _enabled, value)) return;
            try
            {
                if (value) { _listener.Start(); _timer.Start(); Status = "Listening. Turn on desktop effects on Home."; }
                else { Off(); Status = "Music glow is off."; }
            }
            catch (Exception ex)
            {
                Off();
                _enabled = false;
                OnPropertyChanged();
                Status = "Audio capture failed: " + ex.Message;
            }
        }
    }

    private void Off()
    {
        _timer.Stop();
        _listener.Stop();
        _overlay.Glow = null;
        (IsPlaying, Level, _session) = (false, 0, false);
        Show(null);
    }

    private async Task TickAsync()
    {
        var a = _listener.Latest;
        bool silent = a is null || DateTime.UtcNow - a.At > TimeSpan.FromMilliseconds(500) || a.Energy * Sensitivity < 0.005;
        Level = silent ? 0 : (float)Math.Min(1, a!.Energy * Sensitivity * 4);
        if (silent || (_session && !IsPlaying)) _overlay.Glow = null; // paused or silent: fade out
        else
        {
            // album colours when there is artwork, mood colours otherwise
            uint color = _art is { } art ? (a!.Bass > 0.05f ? art.Colors.Primary : art.Colors.Secondary)
                : a!.Mood switch { "Calm" => 0x5F7FA8u, "Upbeat" => 0xB070C0u, _ => 0xE0605Au };
            bool beat = a!.Beats != _beats && a.Mood != "Calm";
            if (beat && _art is { } lit) color = lit.Colors.Accent;
            _beats = a.Beats;
            _overlay.Glow = new(color, (float)Intensity * (0.08f + 0.2f * Level + (beat ? 0.06f : 0)));
            Status = a.Bpm > 0 ? $"{a.Mood}, about {a.Bpm} BPM" : a.Mood;
        }

        if (_ticks++ % 10 != 0 || _reading) return;
        _reading = true;
        var media = await _playing.ReadAsync();
        _reading = false;
        if (!IsEnabled) return;
        (_session, IsPlaying) = (media.HasSession, media.HasSession ? media.Playing : !silent);
        if (media.Art is not null) { _misses = 0; Show(media.Art); }
        else if (++_misses >= 3) Show(null); // keep the old cover while the next one loads
    }
}
