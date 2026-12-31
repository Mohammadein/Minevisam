using System.Runtime.InteropServices;

namespace Minevisam.Core;

public interface IAudioSource : IDisposable
{
    /// <summary>16 kHz mono blocks of about 100 ms, on a background thread.</summary>
    void Start(Action<float[]> onBlock);
    void Stop();
}

/// <summary>The default microphone, through waveIn (Windows converts to 16 kHz mono itself).</summary>
public sealed class Recorder : IAudioSource
{
    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WAVEFORMATEX { public ushort Tag, Channels; public uint Rate, Bytes; public ushort Align, Bits, Extra; }

    [StructLayout(LayoutKind.Sequential)]
    private struct WAVEHDR { public IntPtr Data; public uint Length, Recorded; public IntPtr User; public uint Flags, Loops; public IntPtr Next, Reserved; }

    [DllImport("winmm.dll")] private static extern int waveInOpen(out IntPtr h, int dev, ref WAVEFORMATEX f, IntPtr cb, IntPtr inst, uint flags);
    [DllImport("winmm.dll")] private static extern int waveInPrepareHeader(IntPtr h, IntPtr hdr, int n);
    [DllImport("winmm.dll")] private static extern int waveInUnprepareHeader(IntPtr h, IntPtr hdr, int n);
    [DllImport("winmm.dll")] private static extern int waveInAddBuffer(IntPtr h, IntPtr hdr, int n);
    [DllImport("winmm.dll")] private static extern int waveInStart(IntPtr h);
    [DllImport("winmm.dll")] private static extern int waveInStop(IntPtr h);
    [DllImport("winmm.dll")] private static extern int waveInReset(IntPtr h);
    [DllImport("winmm.dll")] private static extern int waveInClose(IntPtr h);

    private const int Rate = 16000, Block = Rate / 10 * 2, Count = 8;
    private const uint CALLBACK_EVENT = 0x50000, WHDR_DONE = 1;
    private static readonly int HdrSize = Marshal.SizeOf<WAVEHDR>();

    private readonly AutoResetEvent _ready = new(false);
    private readonly IntPtr[] _hdr = new IntPtr[Count];
    private IntPtr _h;
    private Thread? _thread;
    private volatile bool _stop;

    public void Start(Action<float[]> onBlock)
    {
        var f = new WAVEFORMATEX { Tag = 1, Channels = 1, Rate = Rate, Bytes = Rate * 2, Align = 2, Bits = 16 };
        var r = waveInOpen(out _h, -1, ref f, _ready.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, CALLBACK_EVENT);
        if (r != 0) { _h = IntPtr.Zero; throw new InvalidOperationException($"waveIn {r}"); }
        for (var i = 0; i < Count; i++)
        {
            _hdr[i] = Marshal.AllocHGlobal(HdrSize + Block);
            Marshal.StructureToPtr(new WAVEHDR { Data = _hdr[i] + HdrSize, Length = Block }, _hdr[i], false);
            waveInPrepareHeader(_h, _hdr[i], HdrSize);
            waveInAddBuffer(_h, _hdr[i], HdrSize);
        }
        waveInStart(_h);
        _thread = new Thread(() => Loop(onBlock)) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "mic" };
        _thread.Start();
    }

    private void Loop(Action<float[]> onBlock)
    {
        var next = 0;
        while (true)
        {
            var stopping = _stop;
            if (!stopping) _ready.WaitOne(200);
            // buffers come back in the order they were given
            for (var i = 0; i < Count; i++)
            {
                var p = _hdr[next];
                var h = Marshal.PtrToStructure<WAVEHDR>(p);
                if ((h.Flags & WHDR_DONE) == 0) break;
                if (h.Recorded > 0) onBlock(Samples(h));
                next = (next + 1) % Count;
                if (stopping) { h.Flags &= ~WHDR_DONE; Marshal.StructureToPtr(h, p, false); }
                else waveInAddBuffer(_h, p, HdrSize);
            }
            if (stopping) return;
        }
    }

    private static float[] Samples(WAVEHDR h)
    {
        var n = (int)h.Recorded / 2;
        var s = new short[n];
        Marshal.Copy(h.Data, s, 0, n);
        return Array.ConvertAll(s, v => v / 32768f);
    }

    public void Stop()
    {
        if (_h == IntPtr.Zero) return;
        waveInStop(_h);  // gives back the block being filled
        _stop = true;
        _ready.Set();
        _thread?.Join(1000);
        waveInReset(_h);
        foreach (var p in _hdr)
        {
            if (p == IntPtr.Zero) continue;
            waveInUnprepareHeader(_h, p, HdrSize);
            Marshal.FreeHGlobal(p);
        }
        Array.Clear(_hdr);
        waveInClose(_h);
        _h = IntPtr.Zero;
    }

    public void Dispose() { Stop(); _ready.Dispose(); }
}

/// <summary>The microphone, turned on at once: it takes about a third of a second until it hears. What it hears before <see cref="Start"/> is kept.</summary>
public sealed class Early : IAudioSource
{
    private readonly Recorder _mic = new();
    private readonly Lock _gate = new(), _keep = new();
    private readonly List<float[]> _before = [];
    private readonly Task _on;
    private Action<float[]>? _to;
    private bool _over;

    public Early() => _on = Task.Run(() => { lock (_gate) if (!_over) _mic.Start(Give); });

    private void Give(float[] x)
    {
        lock (_keep) if (_to == null) _before.Add(x); else _to(x);
    }

    public void Start(Action<float[]> onBlock)
    {
        _on.GetAwaiter().GetResult();
        lock (_keep) { _to = onBlock; _before.ForEach(onBlock); _before.Clear(); }
    }

    public void Stop() { lock (_gate) if (!_over) { _over = true; _mic.Dispose(); } }
    public void Dispose() => Stop();
}

/// <summary>A WAV file played at real speed instead of the microphone, for tests.</summary>
public sealed class WavSource(string path) : IAudioSource
{
    private volatile bool _stop;
    private Thread? _thread;
    public event Action? Ended;

    public void Start(Action<float[]> onBlock)
    {
        var x = Read(path);
        _thread = new Thread(() =>
        {
            var t = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0, k = 1; i < x.Length && !_stop; i += 1600, k++)
            {
                onBlock(x[i..Math.Min(i + 1600, x.Length)]);
                var wait = k * 100 - (int)t.ElapsedMilliseconds;
                if (wait > 0) Thread.Sleep(wait);
            }
            if (!_stop) Ended?.Invoke();
        }) { IsBackground = true };
        _thread.Start();
    }

    private static float[] Read(string path)
    {
        var b = File.ReadAllBytes(path);
        var bits = 16;
        for (var i = 12; i + 8 <= b.Length;)
        {
            var n = BitConverter.ToInt32(b, i + 4);
            var id = System.Text.Encoding.ASCII.GetString(b, i, 4);
            if (id == "fmt ") bits = BitConverter.ToInt16(b, i + 22);
            if (id == "data")
            {
                var d = b.AsSpan(i + 8, Math.Min(n, b.Length - i - 8));
                return bits == 32 ? MemoryMarshal.Cast<byte, float>(d).ToArray()
                                  : Array.ConvertAll(MemoryMarshal.Cast<byte, short>(d).ToArray(), v => v / 32768f);
            }
            i += 8 + n + (n & 1);
        }
        throw new InvalidDataException("wav");
    }

    public void Stop() { _stop = true; if (Thread.CurrentThread != _thread) _thread?.Join(1000); }
    public void Dispose() => Stop();
}
