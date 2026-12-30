using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

namespace Minevisam.Core;

/// <summary>Between Persian and English, on this computer itself. Any thread.</summary>
public static class Translation
{
    private const string Dll = "minevisam_core";
    [DllImport(Dll)] private static extern IntPtr bn_translator_load([MarshalAs(UnmanagedType.LPUTF8Str)] string model, [MarshalAs(UnmanagedType.LPUTF8Str)] string lexicon, [MarshalAs(UnmanagedType.LPUTF8Str)] string pieces, int toPersian, byte[] err, nuint n);
    [DllImport(Dll)] private static extern IntPtr bn_translate(IntPtr t, [MarshalAs(UnmanagedType.LPUTF8Str)] string s, uint threads);
    [DllImport(Dll)] private static extern void bn_text_free(IntPtr p);
    [DllImport(Dll)] private static extern void bn_translator_free(IntPtr t);

    private static readonly Lock Gate = new();
    private static readonly Timer Rest = new(_ => Release());
    private static IntPtr _at;
    private static bool _toPersian;

    /// <summary>Lines stay lines. The model (about 20 MB) is loaded when it is needed, and goes a minute after its last use.</summary>
    public static string Of(string s, bool toPersian)
    {
        lock (Gate)
        {
            Rest.Change(Timeout.Infinite, Timeout.Infinite);
            try
            {
                if (_at == 0 || _toPersian != toPersian)
                {
                    Release();
                    var err = new byte[512];
                    string Model(string kind) => Path.Combine(AppContext.BaseDirectory, "models", (toPersian ? "enfa." : "faen.") + kind);
                    _at = bn_translator_load(Model("model"), Model("lex"), Model("spm"), toPersian ? 1 : 0, err, (nuint)err.Length);
                    if (_at == 0) throw new InvalidOperationException(Engine.Text(err));
                    _toPersian = toPersian;
                }
                var p = bn_translate(_at, s, (uint)Math.Clamp(Environment.ProcessorCount / 2, 1, 4));
                if (p == 0) throw new InvalidOperationException("translation error");
                try { return Marshal.PtrToStringUTF8(p)!; } finally { bn_text_free(p); }
            }
            finally { Rest.Change(60_000, Timeout.Infinite); }
        }
    }

    private static void Release()
    {
        lock (Gate)
        {
            if (_at != 0) bn_translator_free(_at);
            _at = 0;
        }
    }
}

/// <summary>One text and its translation, which comes paragraph by paragraph. The window's thread.</summary>
/// <param name="before">A translation made earlier.</param>
public sealed class Translated(string text, string before = "")
{
    public string Text => text;
    public List<string> From { get; } = Papers.Paragraphs(text);
    public List<string> To { get; private set; } = before.Length == 0 ? [] : [.. before.Split('\n')];
    public bool Working { get; private set; }
    public bool Failed { get; private set; }
    public bool Done => To.Count > 0 && !Working && !Failed;
    public string Translation => string.Join('\n', To);
    private volatile bool _stop;

    public void Start(Action changed)
    {
        if (Working || Done) return;
        (Working, Failed, _stop) = (true, false, false);
        var (main, rest, toPersian, keep) = (Dispatcher.CurrentDispatcher, From.Skip(To.Count).ToArray(), !Papers.IsPersian(text), Settings.Load().History);
        changed();
        Task.Run(() =>
        {
            Exception? error = null;
            try
            {
                foreach (var p in rest)
                {
                    if (_stop) return;
                    var t = Core.Translation.Of(p, toPersian);
                    main.BeginInvoke(() => { if (_stop) return; To.Add(t); changed(); });
                }
            }
            catch (Exception e) { App.Log(e); error = e; }
            main.BeginInvoke(() =>
            {
                if (_stop) return;
                (Working, Failed) = (false, error != null);
                if (!Failed && keep) History.Translated(text, Translation);
                changed();
            });
        });
    }

    /// <summary>Nobody looks at it any more.</summary>
    public void Cancel()
    {
        _stop = true;
        if (Working) (Working, To) = (false, []);
    }
}

/// <summary>Every sentence of a recording in the other language, once it is complete: nothing that is written changes under the reader's eyes. One worker thread.</summary>
public sealed class Translating
{
    private readonly Func<string, string> _translate;
    private readonly List<(string From, string To)> _done = [];

    public Translating(bool toPersian) : this(s => Translation.Of(s, toPersian)) => Task.Run(() => { try { Translation.Of("", toPersian); } catch (Exception e) { App.Log(e); } }); // ready before the first sentence is
    internal Translating(Func<string, string> translate) => _translate = translate;

    /// <summary>Some of it is not translated.</summary>
    public bool Failed { get; private set; }
    /// <summary>What there is of the translation.</summary>
    public string Text => Typist.Plain(string.Join(' ', _done.Select(d => d.To)));
    /// <summary>What is not translated, in the speaker's own words.</summary>
    public string Rest => Typist.Plain(string.Join(' ', _done.SkipWhile(d => d.To.Length > 0).Select(d => d.From)));

    /// <summary>The translation of all complete sentences; at the end (<paramref name="last"/>) also of what has no end.</summary>
    public string Write(string final, bool last)
    {
        var now = Sentences(final, last);
        var same = now.Zip(_done).TakeWhile(p => p.First == p.Second.From).Count();
        _done.RemoveRange(same, _done.Count - same);
        foreach (var s in now.Skip(same))
        {
            var t = "";
            if (s[0] == '\n') t = s;
            else if (!Failed) try { t = _translate(s); } catch (Exception e) { App.Log(e); Failed = true; }
            _done.Add((s, t));
        }
        return string.Join(' ', _done.Select(d => d.To));
    }

    /// <summary>New lines are on their own.</summary>
    internal static List<string> Sentences(string t, bool last)
    {
        var all = new List<string>();
        var now = new List<string>();
        void End() { if (now.Count > 0) all.Add(string.Join(' ', now)); now.Clear(); }
        foreach (var w in Typist.Words(t))
        {
            if (w[0] == '\n') { End(); all.Add(w); continue; }
            now.Add(w);
            // somebody who never ends a sentence still sees something
            if (w.TrimEnd('»', '"', ')') is { Length: > 0 } x && ".!?؟…".Contains(x[^1]) || now.Count >= 45) End();
        }
        if (last) End();
        return all;
    }
}
