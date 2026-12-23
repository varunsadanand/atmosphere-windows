using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Atmosphere.Core;
using NAudio.Wave;
using Windows.Media.Control;

namespace Atmosphere.Desktop.Media;

/// Listens to the default output device (WASAPI loopback).
public sealed class LoopbackListener : IDisposable
{
    private WasapiLoopbackCapture? _capture;
    private AudioAnalyzer? _analyzer;

    public AudioFeatures? Latest => _analyzer?.Latest;

    public void Start()
    {
        Stop();
        var capture = new WasapiLoopbackCapture();
        var format = capture.WaveFormat;
        if (format.BitsPerSample != 32)
        {
            capture.Dispose();
            throw new NotSupportedException("The output device does not provide 32-bit audio.");
        }
        var analyzer = new AudioAnalyzer(format.SampleRate);
        int channels = format.Channels;
        capture.DataAvailable += (_, e) =>
        {
            var samples = MemoryMarshal.Cast<byte, float>(e.Buffer.AsSpan(0, e.BytesRecorded));
            for (int i = 0; i + channels <= samples.Length; i += channels)
            {
                float mono = 0;
                for (int c = 0; c < channels; c++) mono += samples[i + c];
                analyzer.Push(mono / channels);
            }
        };
        capture.StartRecording();
        (_capture, _analyzer) = (capture, analyzer);
    }

    public void Stop()
    {
        _capture?.Dispose();
        (_capture, _analyzer) = (null, null);
    }

    public void Dispose() => Stop();
}

public record Artwork(ImageSource Image, Palette Colors);
public record MediaState(bool HasSession, bool Playing, Artwork? Art);

/// Reads only artwork and play state. Titles and artists are never read.
public sealed class NowPlaying
{
    private readonly Dictionary<string, Artwork> _cache = new();
    private GlobalSystemMediaTransportControlsSessionManager? _manager;

    public async Task<MediaState> ReadAsync()
    {
        try
        {
            _manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var session = _manager.GetCurrentSession();
            if (session is null) return new(false, false, null);
            bool playing = session.GetPlaybackInfo().PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var thumbnail = (await session.TryGetMediaPropertiesAsync()).Thumbnail;
            if (thumbnail is null) return new(true, playing, null);

            using var source = await thumbnail.OpenReadAsync();
            using var copy = new MemoryStream();
            using (var stream = source.AsStreamForRead()) await stream.CopyToAsync(copy);
            var bytes = copy.ToArray();
            var key = Convert.ToHexString(SHA256.HashData(bytes));
            if (!_cache.TryGetValue(key, out var art))
            {
                art = await Task.Run(() => Process(bytes));
                if (_cache.Count >= 20) _cache.Clear();
                _cache[key] = art;
            }
            return new(true, playing, art);
        }
        catch (Exception) { return new(false, false, null); }
    }

    private static Artwork Process(byte[] bytes)
    {
        BitmapSource Decode(int width)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = width;
            image.StreamSource = new MemoryStream(bytes);
            image.EndInit();
            image.Freeze();
            return image;
        }
        var small = new FormatConvertedBitmap(Decode(48), PixelFormats.Bgra32, null, 0);
        var pixels = new byte[small.PixelWidth * small.PixelHeight * 4];
        small.CopyPixels(pixels, small.PixelWidth * 4, 0);
        return new(Decode(480), PaletteExtractor.Extract(pixels));
    }
}
