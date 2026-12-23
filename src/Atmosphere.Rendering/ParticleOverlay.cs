using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Atmosphere.Core;
using static Atmosphere.Rendering.Native;

namespace Atmosphere.Rendering;

/// Click-through particle window on the primary monitor, rendered on its own thread.
public sealed class ParticleOverlay : IDisposable
{
    private Thread? _thread;
    private CancellationTokenSource? _stop;
    private volatile OverlaySettings _settings = new();

    public OverlaySettings Settings { get => _settings; set => _settings = value; }
    private volatile EffectKind _effect;
    public EffectKind Effect { get => _effect; set => _effect = value; }
    private volatile Glow? _glow;
    public Glow? Glow { get => _glow; set => _glow = value; }
    public event Action<Exception>? Failed;

    public void Start()
    {
        if (_thread is { IsAlive: true }) return;
        _stop = new CancellationTokenSource();
        var token = _stop.Token;
        _thread = new Thread(() =>
        {
            try { Run(token); }
            catch (Exception ex) { Failed?.Invoke(ex); }
        }) { IsBackground = true, Name = "Particle overlay" };
        _thread.Start();
    }

    public void Stop()
    {
        _stop?.Cancel();
        _thread?.Join(1000);
        _thread = null;
    }

    public void Dispose() => Stop();

    private unsafe void Run(CancellationToken token)
    {
        SetThreadDpiAwarenessContext(-4); // per monitor v2: real pixels
        // LAYERED | TRANSPARENT (click-through) | TOOLWINDOW | NOACTIVATE | TOPMOST
        const int exStyle = 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8;
        const int popup = unchecked((int)0x80000000);

        IntPtr window = 0, dc = 0, bitmap = 0, original = 0;
        int width = 0, height = 0;
        var engine = new ParticleEngine(Random.Shared);
        PixelCanvas? canvas = null;
        using var timer = new FrameTimer();
        var clock = Stopwatch.StartNew();
        double last = 0, nextCheck = 0;
        bool hidden = false;

        try
        {
            window = CreateWindowExW(exStyle, "STATIC", "Atmosphere overlay", popup, 0, 0, 1, 1, 0, 0, 0, 0);
            if (window == 0) throw new Win32Exception();
            dc = CreateCompatibleDC(0);
            SetPropW(window, "NonRudeHWND", 1); // tell the shell this is not a fullscreen app
            ShowWindow(window, 4); // show without activating

            while (!token.IsCancellationRequested)
            {
                while (PeekMessageW(out var msg, 0, 0, 0, 1)) DispatchMessageW(msg);
                double now = clock.Elapsed.TotalSeconds;

                if (now >= nextCheck)
                {
                    nextCheck = now + 1;
                    bool hide = IsFullscreenInUse(window);
                    if (hide != hidden) ShowWindow(window, (hidden = hide) ? 0 : 4);
                    if (!hidden) SetWindowPos(window, -1, 0, 0, 0, 0, 0x13); // stay topmost

                    int w = GetSystemMetrics(0), h = GetSystemMetrics(1);
                    if (w != width || h != height)
                    {
                        var info = new BitmapInfo { HeaderSize = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 };
                        var next = CreateDIBSection(dc, info, 0, out var bits, 0, 0);
                        if (next == 0) throw new Win32Exception();
                        var previous = SelectObject(dc, next);
                        if (bitmap == 0) original = previous; else DeleteObject(bitmap);
                        canvas = new PixelCanvas((uint*)bits, w, h);
                        (bitmap, width, height) = (next, w, h);
                    }
                }

                double step = Math.Min(now - last, 0.1);
                last = now;

                if (!hidden && canvas is not null)
                {
                    var settings = _settings;
                    engine.Render(canvas, _effect, (float)step, settings.Density, settings.Speed, settings.Opacity, _glow);

                    var size = new Size { Width = width, Height = height };
                    var blend = new Blend { Alpha = 255, Format = 1 };
                    if (!UpdateLayeredWindow(window, 0, 0, size, dc, default, 0, blend, 2))
                        nextCheck = 0; // can fail during display changes; retry after rechecking
                }

                if (hidden) token.WaitHandle.WaitOne(500);
                else timer.Wait(Math.Max(1, 33 - (clock.Elapsed.TotalSeconds - now) * 1000));
            }
        }
        finally
        {
            if (bitmap != 0) { SelectObject(dc, original); DeleteObject(bitmap); }
            if (dc != 0) DeleteDC(dc);
            if (window != 0) DestroyWindow(window);
        }
    }

    private static bool IsFullscreenInUse(IntPtr own)
    {
        // 3 = exclusive Direct3D, 4 = presentation mode
        if (SHQueryUserNotificationState(out int state) == 0 && state is 3 or 4) return true;
        var front = GetForegroundWindow();
        if (front == 0 || front == own || front == GetShellWindow() || IsZoomed(front)) return false;
        var name = new char[32];
        if (new string(name, 0, GetClassNameW(front, name, name.Length)) is "WorkerW" or "Progman") return false;
        return GetWindowRect(front, out var r) && r.Left <= 0 && r.Top <= 0
            && r.Right >= GetSystemMetrics(0) && r.Bottom >= GetSystemMetrics(1);
    }
}

public sealed record OverlaySettings(double Density = 1, double Speed = 1, double Opacity = 0.6);
