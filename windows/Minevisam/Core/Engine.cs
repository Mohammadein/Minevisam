using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace Minevisam.Core;

/// <param name="Back">Letters to take off the end of the final text, before Commit is added.</param>
public readonly record struct Update(int Back, string Commit, string Partial, bool Changed);

/// <summary>What the recognizer has to know: taken from the settings when a recording begins.</summary>
public sealed record Speech(string Model, string Language, bool Saving, bool English, string Words, string Style);

/// <summary>The recognizer (minevisam_core.dll): a loaded model, for any number of recordings at the same time.</summary>
public sealed class Engine : IDisposable
{
    private const string Dll = "minevisam_core";
    [DllImport(Dll)] private static extern IntPtr bn_load([MarshalAs(UnmanagedType.LPUTF8Str)] string asr, [MarshalAs(UnmanagedType.LPUTF8Str)] string vad, uint threads, byte[] err, nuint n);
    [DllImport(Dll)] private static extern void bn_free(IntPtr e);
    [DllImport(Dll)] private static extern IntPtr bn_session_new(IntPtr e, [MarshalAs(UnmanagedType.LPUTF8Str)] string lang, int lowCpu, int english, [MarshalAs(UnmanagedType.LPUTF8Str)] string words, [MarshalAs(UnmanagedType.LPUTF8Str)] string style, byte[] err, nuint n);
    [DllImport(Dll)] private static extern IntPtr bn_session_push(IntPtr s, float[] pcm, nuint n);
    [DllImport(Dll)] private static extern IntPtr bn_session_finish(IntPtr s);
    [DllImport(Dll)] private static extern void bn_session_free(IntPtr s);
    [DllImport(Dll)] private static extern int bn_full_speed(int on);
    [DllImport(Dll)] private static extern IntPtr bn_english_list();

    /// <summary>The English words it knows by itself.</summary>
    public static IReadOnlyList<Known> English => _english ??= Known.Read(Marshal.PtrToStringUTF8(bn_english_list()) ?? "");
    private static IReadOnlyList<Known>? _english;

    private readonly IntPtr _e;
    private readonly Lock _gate = new();
    private int _open;
    private bool _left;
    public string Model { get; }

    public Engine(string model)
    {
        Model = model;
        var dir = Path.Combine(AppContext.BaseDirectory, "models");
        var err = new byte[512];
        var threads = (uint)Math.Clamp(Environment.ProcessorCount / 2, 1, 4);
        _e = bn_load(Path.Combine(dir, model + ".tzf"), Path.Combine(dir, "silero_vad.onnx"), threads, err, (nuint)err.Length);
        if (_e == IntPtr.Zero) throw new InvalidOperationException(Text(err));
    }

    public static void FullSpeed(bool on) => bn_full_speed(on ? 1 : 0);

    public Session Start(Speech x)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_left, this);
            var err = new byte[512];
            var s = bn_session_new(_e, x.Language, x.Saving ? 1 : 0, x.English ? 1 : 0, x.Words, x.Style, err, (nuint)err.Length);
            if (s == IntPtr.Zero) throw new InvalidOperationException(Text(err));
            _open++;
            return new Session(this, s);
        }
    }

    internal static string Text(byte[] b) => Encoding.UTF8.GetString(b, 0, Math.Max(0, Array.IndexOf(b, (byte)0)));

    /// <summary>The memory is given back as soon as the last recording is over.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_left) return;
            _left = true;
            if (_open == 0) bn_free(_e);
        }
    }

    private void Closed() { lock (_gate) if (--_open == 0 && _left) bn_free(_e); }

    public sealed class Session(Engine e, IntPtr s) : IDisposable
    {
        private IntPtr _s = s;
        public Update Push(float[] pcm) => Read(bn_session_push(_s, pcm, (nuint)pcm.Length));
        public Update Finish() => Read(bn_session_finish(_s));

        private static Update Read(IntPtr p)
        {
            var json = Marshal.PtrToStringUTF8(p) ?? throw new InvalidOperationException("engine error");
            using var d = JsonDocument.Parse(json);
            var r = d.RootElement;
            return new Update(r.GetProperty("b").GetInt32(), r.GetProperty("c").GetString()!, r.GetProperty("p").GetString()!, r.GetProperty("changed").GetBoolean());
        }

        public void Dispose()
        {
            var s = Interlocked.Exchange(ref _s, IntPtr.Zero);
            if (s == IntPtr.Zero) return;
            bn_session_free(s);
            e.Closed();
        }
    }
}
