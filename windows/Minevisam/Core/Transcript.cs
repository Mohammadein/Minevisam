using System.Diagnostics;
using System.Text;
using System.Windows.Threading;
using static Minevisam.UI.Lang;

namespace Minevisam.Core;

/// <summary>The text of files, several at the same time, or of what the computer plays. All of it on the window's thread.</summary>
/// <param name="taken">The microphone is in use.</param>
/// <param name="ended">To give the model's memory back after a while.</param>
public sealed class Transcript(Settings s, Func<Speech, Engine.Session> open, Voice voice, Func<bool> taken, Action ended)
{
    public enum Kind { Idle, Device, Files }
    public enum Step { Waiting, Working, Stopping, Done }

    /// <summary>One file; or, without one, what the computer plays.</summary>
    public sealed class Item(string path, string? name = null, Speech? speech = null)
    {
        public string Path => path;
        public string Name { get; } = name ?? System.IO.Path.GetFileName(path);
        internal Speech? Speech => speech;
        public Step Step { get; internal set; }
        /// <summary>How much of the file is read; -1: not known.</summary>
        public double Progress { get; internal set; } = -1;
        public string Final { get; internal set; } = "";
        public string Partial { get; internal set; } = "";
        /// <summary>Why it has no text, or not all of it.</summary>
        public string Message { get; internal set; } = "";
        public Translated? Translated { get; internal set; }
        internal volatile bool Stop;
        public bool Done => Step == Step.Done;
        public string Text => Typist.Plain(Final);
    }

    public Kind State { get; internal set; }
    public List<Item> Items { get; internal set; } = [];
    /// <summary>What is wrong with all of it.</summary>
    public string Message { get; private set; } = "";
    public Voice Voice => voice;
    public bool Busy => State != Kind.Idle;
    /// <summary>Something can be done with these already.</summary>
    public List<Item> Written => Items.FindAll(i => i.Done && i.Text.Length > 0);
    public event Action? Changed;
    internal void Tell() => Changed?.Invoke();

    /// <summary>How many files are read at the same time: about twice as fast as one after the other, and the computer stays usable.</summary>
    public static int AtOnce { get; } = (int)Math.Clamp(Math.Min(Environment.ProcessorCount / 2, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (2L << 30)), 1, 6);

    private readonly Dispatcher _main = Dispatcher.CurrentDispatcher;
    private Dictation? _d;
    private volatile bool _silent;
    private DateTime _began, _lastText;
    private DispatcherTimer? _watch;

    private bool Begin(Kind k)
    {
        if (Busy) return false;
        if (taken()) { Message = T("اول باید نوشتن با صدا تموم بشه.", "Voice typing has to finish first."); Tell(); return false; }
        (State, Message) = (k, "");
        Native.StayAwake(true);
        return true;
    }

    /// <summary>Null: it did not begin.</summary>
    public Item? Device()
    {
        if (!Begin(Kind.Device)) return null;
        var i = new Item("", T("صدای کامپیوتر، ", "The computer's sound, ") + UI.SettingsWindow.Digits($"{DateTime.Now:HH:mm}")) { Step = Step.Working };
        Items.Add(i);
        _silent = true;
        _began = _lastText = DateTime.Now;
        var d = new Dictation(new Loopback(), open, s.Speech(s.PlainStyle));
        d.Sound += x => { if (_silent && Array.Exists(x, v => v != 0)) _silent = false; voice.Hear(x); };
        d.Text += (f, p) => _main.BeginInvoke(() => { (i.Final, i.Partial, _lastText) = (f, p, DateTime.Now); Tell(); });
        d.Done += (f, e) => Done(i, f, e);
        voice.Start();
        try { d.Start(); }
        catch (Exception e) { App.Log(e); d.Stop(); Finished(i, T("به بلندگو یا هدفون دسترسی ندارم. ببین وصله یا نه.", "I cannot reach the speakers or headphones. Check that they are connected.")); return null; }
        _d = d;
        _watch ??= new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) => Watch(), _main);
        _watch.Start();
        Tell();
        return i;
    }

    private void Watch()
    {
        if (State != Kind.Device || Items.LastOrDefault() is not { Step: Step.Working } i) { _watch!.Stop(); return; }
        var hint = _silent && DateTime.Now - _began > TimeSpan.FromSeconds(12) ? T("هنوز صدایی نیومده. یه چیزی پخش کن.", "No sound yet. Play something.") : "";
        if (hint != i.Message) { i.Message = hint; Tell(); }
        if (DateTime.Now - _lastText > TimeSpan.FromMinutes(5)) Stop(i); // forgotten
    }

    /// <summary>They join those that are there already.</summary>
    public void Files(IEnumerable<string> paths)
    {
        var speech = s.Speech(s.PlainStyle + " file");
        var all = paths.Select(p => new Item(p, null, speech)).ToList();
        if (all.Count == 0 || State != Kind.Files && !Begin(Kind.Files)) return;
        Items.AddRange(all);
        Priority(ProcessPriorityClass.BelowNormal); // what the user does goes first
        Next();
    }

    private static void Priority(ProcessPriorityClass c) { try { using var p = Process.GetCurrentProcess(); p.PriorityClass = c; } catch (System.ComponentModel.Win32Exception) { } }

    private void Next()
    {
        var room = AtOnce - Items.Count(i => i.Step is Step.Working or Step.Stopping);
        foreach (var i in Items.Where(i => i.Step == Step.Waiting).Take(Math.Max(0, room)).ToList())
        {
            i.Step = Step.Working;
            new Thread(() => Read(i)) { IsBackground = true, Name = "file" }.Start();
        }
        Tell();
    }

    private void Read(Item i)
    {
        var text = new StringBuilder();
        Exception? error = null;
        void Give(Update u, double at)
        {
            text.Length -= Math.Min(u.Back, text.Length);
            text.Append(u.Commit);
            var t = u.Changed ? text.ToString() : null;
            _main.BeginInvoke(() => { if (i.Done) return; i.Progress = at; if (t != null) i.Final = t; Tell(); });
        }
        try
        {
            using var session = open(i.Speech!);
            Sound.Read(i.Path, () => i.Stop, (x, at) => Give(session.Push(x), at));
            Give(session.Finish(), 1);
        }
        catch (Exception e) { error = e; }
        Done(i, text.ToString(), error);
    }

    /// <summary>What is there so far stays.</summary>
    public void Stop(Item i)
    {
        if (i.Step == Step.Waiting) (i.Step, i.Message) = (Step.Done, T("این یکی رو ننوشتم.", "Not written down."));
        else if (i.Step == Step.Working)
        {
            (i.Step, i.Stop) = (Step.Stopping, true);
            if (i.Path.Length == 0) { voice.Stop(); _d?.Stop(); }
        }
        else return;
        Tell();
    }

    public void StopAll() { foreach (var i in Items.OrderBy(i => i.Step).ToList()) Stop(i); }

    public void Clear()
    {
        if (Busy) return;
        foreach (var i in Items) i.Translated?.Cancel();
        (Items, Message) = ([], "");
        Tell();
    }

    private void Done(Item i, string final, Exception? error)
    {
        var t = Typist.Plain(final);
        if (error is not (null or Sound.Nothing)) App.Log(error);
        _main.BeginInvoke(() =>
        {
            if (s.History && t.Length > 0) History.Add(t);
            i.Final = final;
            Finished(i, error is Sound.Nothing ? T("این فایل صدا نداره.", "There is no sound in this file.")
                : error != null && t.Length == 0 ? T("نتونستم این رو بخونم. شاید این نوع فایل رو بلد نیستم.", "I could not read this. Its type may not be supported.")
                : error != null ? T("وسط کار یه مشکلی پیش اومد. متن تا همین‌جا مونده.", "Something went wrong on the way. The text so far is here.")
                : i.Stop && i.Path.Length > 0 ? t.Length == 0 ? T("قبل از این‌که چیزی بنویسم متوقفش کردی.", "You stopped it before anything was written.") : T("تا همین‌جا نوشتم، بقیه‌اش نه.", "Written down to here, not the rest.")
                : t.Length == 0 ? T("حرفی نشنیدم.", "I heard no words.") : "");
        });
    }

    private void Finished(Item i, string why)
    {
        (i.Step, i.Partial, i.Message) = (Step.Done, "", why);
        if (Items.Exists(x => !x.Done)) { Next(); return; }
        // a recording with nothing in it is no text to keep; the page says why
        if (i.Path.Length == 0 && i.Text.Length == 0) { Items.Remove(i); Message = why; }
        _d = null;
        voice.Stop();
        State = Kind.Idle;
        Priority(ProcessPriorityClass.Normal);
        Native.StayAwake(false);
        ended();
        Tell();
    }
}
