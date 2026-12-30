using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Minevisam.Core;

/// <summary>What the computer plays, from the default speakers or headphones; follows when another device becomes the default.</summary>
public sealed unsafe class Loopback : IAudioSource
{
    [DllImport("ole32.dll")] private static extern int CoCreateInstance(in Guid c, nint outer, uint where, in Guid i, out nint o);
    [DllImport("ole32.dll")] private static extern void CoTaskMemFree(nint p);

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct Format { public ushort Tag, Channels; public uint Rate, Bytes; public ushort Align, Bits, Extra; }

    private const int Rate = 16000;
    private readonly ManualResetEventSlim _stop = new();
    private Thread? _thread;

    public void Start(Action<float[]> onBlock)
    {
        var ready = new TaskCompletionSource();
        _thread = new Thread(() => Run(onBlock, ready)) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "loopback" };
        _thread.Start();
        ready.Task.GetAwaiter().GetResult();
    }

    private void Run(Action<float[]> onBlock, TaskCompletionSource ready)
    {
        Com devices = default;
        Open? now = null;
        try
        {
            Com.Check(CoCreateInstance(new("BCDE0395-E52F-467C-8E3D-C4579291692E"), 0, 1, new("A95664D2-9614-4F35-A746-DE8DB63617E6"), out var p));
            devices = new(p);
            now = new Open(devices);
            ready.SetResult();
            var t = Stopwatch.StartNew();
            var look = 0L;
            long given = 0;
            var part = new List<float>();
            while (true)
            {
                var last = _stop.Wait(50);
                try
                {
                    if (now == null || t.ElapsedMilliseconds > look && now.Id != Default(devices)) { now?.Dispose(); now = null; now = new Open(devices); }
                    if (t.ElapsedMilliseconds > look) look = t.ElapsedMilliseconds + 2000;
                    now.Read(part);
                }
                catch (Exception e) when (e is COMException or ArgumentException or InvalidOperationException) { now?.Dispose(); now = null; } // unplugged: perhaps another comes
                // nothing is given while nothing plays: that is silence
                var missing = t.ElapsedMilliseconds * Rate / 1000 - given - part.Count - Rate / 5;
                if (missing > 0) part.AddRange(new float[missing]);
                if (part.Count >= Rate / 10 || last && part.Count > 0) { given += part.Count; onBlock([.. part]); part.Clear(); }
                if (last) return;
            }
        }
        catch (Exception e) { ready.TrySetException(e); }
        finally { now?.Dispose(); devices.Dispose(); }
    }

    private static string Default(Com devices) { using var d = devices.Get(4, 0, 0); return Name(d); }

    private static string Name(Com device)
    {
        var s = device.Get(5).P;
        try { return Marshal.PtrToStringUni(s)!; } finally { CoTaskMemFree(s); }
    }

    /// <summary>One device, being listened to.</summary>
    private sealed class Open : IDisposable
    {
        public readonly string Id;
        private readonly Com _client, _capture;

        public Open(Com devices)
        {
            using var device = devices.Get(4, 0, 0);
            Id = Name(device);
            Guid client = new("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), capture = new("C8ADBD64-E71E-48A0-A4DE-185C395CD317");
            nint c;
            device.Call(3, (nint)(&client), 23, 0, (nint)(&c));
            _client = new(c);
            var f = new Format { Tag = 3, Channels = 1, Rate = Rate, Bytes = Rate * 4, Align = 4, Bits = 32 };
            // shared; loopback, and Windows converts to our format
            const uint how = 0x00020000 | 0x80000000 | 0x08000000;
            Com.Check(((delegate* unmanaged<nint, int, uint, long, long, Format*, Guid*, int>)(*(void***)c)[3])(c, 0, how, 5_000_000, 0, &f, null));
            _capture = _client.Get(14, (nint)(&capture));
            _client.Call(10);
        }

        public void Read(List<float> to)
        {
            while (true)
            {
                uint n;
                _capture.Call(5, (nint)(&n));
                if (n == 0) return;
                nint data; uint flags;
                _capture.Call(3, (nint)(&data), (nint)(&n), (nint)(&flags), 0, 0);
                to.AddRange((flags & 2) != 0 ? new float[n] : new ReadOnlySpan<float>((void*)data, (int)n).ToArray());
                _capture.Call(4, (nint)n);
            }
        }

        public void Dispose() { _capture.Dispose(); _client.Dispose(); }
    }

    public void Stop() { _stop.Set(); _thread?.Join(1000); }
    public void Dispose() => Stop();
}
