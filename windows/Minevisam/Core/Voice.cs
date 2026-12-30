using System.Diagnostics;

namespace Minevisam.Core;

/// <summary>How loud the voice was in the last seconds, for the line that shows it. Filled by the audio thread.</summary>
public sealed class Voice
{
    private const int Size = 64, Part = 400; // 25 ms
    private const double QuietPeak = -42, Range = 26;

    private readonly double[] _times = new double[Size], _levels = new double[Size];
    private readonly Lock _lock = new();
    private int _n;
    private double _smooth, _peak = QuietPeak;

    /// <summary>In seconds.</summary>
    public static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

    /// <summary>When recording ended, 0 while it goes on.</summary>
    public double Stopped { get; private set; }

    public void Start()
    {
        lock (_lock) (_n, _smooth, _peak, Stopped) = (0, 0, QuietPeak + 8, 0);
    }

    public void Stop()
    {
        lock (_lock)
        {
            if (Stopped != 0) return;
            Stopped = Now;
            while (_n > 0 && _times[(_n - 1) % Size] >= Stopped) _n--;
            Add(Stopped + 0.08, 0);
        }
    }

    /// <summary>The newest sound, 16 kHz.</summary>
    public void Hear(float[] x)
    {
        lock (_lock)
        {
            if (Stopped != 0) return;
            var now = Now;
            for (var from = 0; from < x.Length; from += Part)
            {
                var part = x.AsSpan(from, Math.Min(Part, x.Length - from));
                double sum = 0;
                foreach (var v in part) sum += v * v;
                var db = 10 * Math.Log10(sum / part.Length + 1e-9);
                // the loudest of the last seconds fills the height, so nobody has to shout
                _peak = Math.Max(Math.Max(db, _peak - 0.05), QuietPeak);
                var level = Math.Clamp((db - _peak + Range) / Range, 0, 1);
                _smooth += (level - _smooth) * (level > _smooth ? 0.39 : 0.19);
                Add(now + from / 16000.0, _smooth);
            }
        }
    }

    private void Add(double t, double v)
    {
        (_times[_n % Size], _levels[_n % Size]) = (t, v);
        _n++;
    }

    /// <summary>0..1</summary>
    public double At(double t)
    {
        lock (_lock)
        {
            var i = _n - 1;
            if (i < 0) return 0;
            if (t >= _times[i % Size]) return _levels[i % Size];
            for (; i > 0 && i > _n - Size + 1; i--)
            {
                int b = i % Size, a = (i - 1) % Size;
                if (t < _times[a]) continue;
                var gap = _times[b] - _times[a];
                return gap <= 0 ? _levels[b] : _levels[a] + (_levels[b] - _levels[a]) * (t - _times[a]) / gap;
            }
            return 0;
        }
    }
}
