using System.Numerics;

namespace Atmosphere.Core;

public record Glow(uint Color, float Alpha);
public record AudioFeatures(float Energy, float Bass, int Beats, int Bpm, string Mood, DateTime At);

/// Works on samples in memory only; nothing is stored.
public sealed class AudioAnalyzer(int sampleRate)
{
    private const int N = 1024;
    private readonly float[] _window = new float[N];
    private readonly Complex[] _fft = new Complex[N];
    private readonly Queue<float> _history = new();
    private readonly Queue<double> _gaps = new();
    private int _fill, _beats, _bpm;
    private double _time, _lastBeat;
    private float _energy, _bass;
    private volatile AudioFeatures? _latest;

    public AudioFeatures? Latest => _latest;

    public void Push(float sample)
    {
        _window[_fill++] = sample;
        if (_fill < N) return;
        _fill = 0;
        _time += (double)N / sampleRate;

        float sum = 0;
        for (int i = 0; i < N; i++)
        {
            sum += _window[i] * _window[i];
            _fft[i] = _window[i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (N - 1)));
        }
        Fft(_fft);
        double low = 0;
        for (int i = 1; i <= Math.Max(2, 160 * N / sampleRate); i++) low += _fft[i].Magnitude;
        float bass = (float)(low / N);
        float average = _history.Count > 0 ? _history.Average() : 0;

        // a beat is a bass jump above the last second's average
        if (_history.Count > 20 && bass > 0.01f && bass > average * 1.5f && _time - _lastBeat > 0.3)
        {
            double gap = _time - _lastBeat;
            _lastBeat = _time;
            _beats++;
            if (gap < 1.2) _gaps.Enqueue(gap);
            if (_gaps.Count > 12) _gaps.Dequeue();
            if (_gaps.Count >= 4) _bpm = (int)Math.Round(60 / _gaps.Order().ElementAt(_gaps.Count / 2));
        }
        _history.Enqueue(bass);
        if (_history.Count > sampleRate / N) _history.Dequeue();

        _energy += (MathF.Sqrt(sum / N) - _energy) * 0.05f;
        _bass += (bass - _bass) * 0.05f;
        string mood = _energy < 0.08f ? "Calm" : _energy > 0.2f && _bpm >= 118 ? "Energetic" : "Upbeat";
        _latest = new(_energy, _bass, _beats, _bpm, mood, DateTime.UtcNow);
    }

    private static void Fft(Complex[] x)
    {
        for (int i = 1, j = 0; i < x.Length; i++)
        {
            int bit = x.Length >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j |= bit;
            if (i < j) (x[i], x[j]) = (x[j], x[i]);
        }
        for (int size = 2; size <= x.Length; size <<= 1)
        {
            var step = Complex.FromPolarCoordinates(1, -2 * Math.PI / size);
            for (int start = 0; start < x.Length; start += size)
            {
                Complex w = 1;
                for (int k = start; k < start + size / 2; k++, w *= step)
                {
                    var odd = x[k + size / 2] * w;
                    (x[k], x[k + size / 2]) = (x[k] + odd, x[k] - odd);
                }
            }
        }
    }
}
