using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static Atmosphere.Rendering.Native;

namespace Atmosphere.Rendering;

/// Click-through snow window on the primary monitor, rendered on its own thread.
public sealed class SnowOverlay : IDisposable
{
    private Thread? _thread;
    private CancellationTokenSource? _stop;
    private volatile SnowSettings _settings = new();

    public SnowSettings Settings { get => _settings; set => _settings = value; }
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
        }) { IsBackground = true, Name = "Snow overlay" };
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
        uint* pixels = null;
        int width = 0, height = 0;
        var field = new SnowField(Random.Shared);
        var drawn = new List<int>();
        var clock = Stopwatch.StartNew();
        double last = 0, nextCheck = 0;
        bool hidden = false;

        try
        {
            window = CreateWindowExW(exStyle, "STATIC", "Atmosphere overlay", popup, 0, 0, 1, 1, 0, 0, 0, 0);
            if (window == 0) throw new Win32Exception();
            dc = CreateCompatibleDC(0);
            ShowWindow(window, 4); // show without activating

            while (!token.IsCancellationRequested)
            {
                while (PeekMessageW(out var msg, 0, 0, 0, 1)) DispatchMessageW(msg);
                double now = clock.Elapsed.TotalSeconds;

                if (now >= nextCheck)
                {
                    nextCheck = now + 1;
                    // 2 = fullscreen app, 3 = fullscreen Direct3D, 4 = presentation
                    bool hide = SHQueryUserNotificationState(out int state) == 0 && state is 2 or 3 or 4;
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
                        pixels = (uint*)bits;
                        (bitmap, width, height) = (next, w, h);
                        drawn.Clear();
                    }
                }

                double step = Math.Min(now - last, 0.1);
                last = now;

                if (!hidden)
                {
                    var settings = _settings;
                    field.Update(step, width, height, settings);
                    foreach (int i in drawn) pixels[i] = 0; // erase only what we drew
                    drawn.Clear();
                    foreach (var f in field.Flakes) Draw(pixels, width, height, f, settings.Opacity, drawn);

                    var size = new Size { Width = width, Height = height };
                    var blend = new Blend { Alpha = 255, Format = 1 };
                    if (!UpdateLayeredWindow(window, 0, 0, size, dc, default, 0, blend, 2))
                        nextCheck = 0; // can fail during display changes; retry after rechecking
                }

                token.WaitHandle.WaitOne(hidden ? 500 : 33); // about 30 fps
            }
        }
        finally
        {
            if (bitmap != 0) { SelectObject(dc, original); DeleteObject(bitmap); }
            if (dc != 0) DeleteDC(dc);
            if (window != 0) DestroyWindow(window);
        }
    }

    private static unsafe void Draw(uint* pixels, int width, int height, in Flake f, double opacity, List<int> drawn)
    {
        for (int y = (int)(f.Y - 2); y <= (int)(f.Y + 2); y++)
        for (int x = (int)(f.X - 2); x <= (int)(f.X + 2); x++)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) continue;
            float dx = x + 0.5f - f.X, dy = y + 0.5f - f.Y;
            float cover = Math.Clamp(f.Radius + 0.5f - MathF.Sqrt(dx * dx + dy * dy), 0, 1);
            uint a = (uint)(Math.Clamp(cover * f.Alpha * opacity, 0, 1) * 255);
            if (a == 0) continue;
            int i = y * width + x;
            if (a > pixels[i] >> 24) pixels[i] = a * 0x01010101u; // premultiplied white
            drawn.Add(i);
        }
    }
}
