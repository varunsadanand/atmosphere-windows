using System.Windows;
using Atmosphere.Core;
using Atmosphere.Desktop.ViewModels;
using Atmosphere.Rendering;
using Atmosphere.Services;
using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Atmosphere.Desktop;

public partial class App : Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddSingleton<IThemeManager, ThemeManager>();
        builder.Services.AddSingleton<ParticleOverlay>();
        builder.Services.AddSingleton(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(10) });
        builder.Services.AddSingleton<IWeatherProvider, OpenMeteoClient>();
        builder.Services.AddSingleton<Media.LoopbackListener>();
        builder.Services.AddSingleton<Media.NowPlaying>();
        builder.Services.AddSingleton<MusicViewModel>();
        builder.Services.AddSingleton<AutomationViewModel>();
        builder.Services.AddSingleton<MainViewModel>();
        builder.Services.AddSingleton<MainWindow>();
        builder.Services.AddSingleton<ISettingsStore, Storage.SqliteSettingsStore>();
        builder.Services.AddSingleton<Storage.SettingsSession>();
        _host = builder.Build();

        var log = _host.Services.GetRequiredService<ILogger<App>>();
        DispatcherUnhandledException += (_, args) =>
        {
            log.LogError(args.Exception, "Unhandled UI error");
            MessageBox.Show(args.Exception.Message, "Atmosphere stopped unexpectedly");
            args.Handled = true;
            Shutdown(1);
        };

        _host.Services.GetRequiredService<Storage.SettingsSession>().Load();
        _host.Services.GetRequiredService<MainWindow>().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Services.GetRequiredService<Storage.SettingsSession>().Save();
        _host?.Dispose();
        base.OnExit(e);
    }
}
