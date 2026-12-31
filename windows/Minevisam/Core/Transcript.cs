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
        /// <summary>Words that may be wrong, for the reader to look at; see <see cref="Check"/>.</summary>
        public List<Doubt> Doubts { get; internal set; } = [];
        /// <summary>How much of the file is read for the second time, to find them; -1: it is not.</summary>
        public double Checking { get; internal set; } = -1;
        internal bool Checked;
        /// <summary>It was read to its end for the second time; without Doubts there is nothing to look at.</summary>
        public bool Compared { get; internal set; }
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
    /// <summary>Files are read for the second time. The microphone and other files go first.</summary>
    public bool Checking => Items.Exists(i => i.Checking >= 0);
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
        Leave();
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
        var speech = s.FileSpeech();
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

    /// <summary>The text of a file, also of one that was not read to its end.</summary>
    /// <param name="told">How far it is, and the text if it has changed.</param>
    private (string Text, Exception? Error) Hear(string path, Speech speech, Func<bool> stop, Action<double, string?> told)
    {
        var text = new StringBuilder();
        void Give(Update u, double at)
        {
            text.Length -= Math.Min(u.Back, text.Length);
            text.Append(u.Commit);
            told(at, u.Changed ? text.ToString() : null);
        }
        try
        {
            using var session = open(speech);
            Sound.Read(path, stop, (x, at) => Give(session.Push(x), at));
            Give(session.Finish(), 1);
        }
        catch (Exception e) { return (text.ToString(), e); }
        return (text.ToString(), null);
    }

    private void Read(Item i)
    {
        var (text, error) = Hear(i.Path, i.Speech!, () => i.Stop, (at, t) => _main.BeginInvoke(() => { if (i.Done) return; i.Progress = at; if (t != null) i.Final = t; Tell(); }));
        Done(i, text, error);
    }

    // ------------------------------------------------------------------ doubtful words

    /// <summary>Goes up when nobody wants the second readings any more.</summary>
    private volatile int _round;
    private bool _checker;
    /// <summary>Too little memory for two models.</summary>
    internal static readonly bool Small = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes < 3L << 30;

    private static bool Fits(Item i) => i.Done && !i.Checked && i.Checking < 0 && i.Speech?.Language == "fa" && i.Message.Length == 0 && i.Text.Length > 0;

    /// <summary>Reads the files that are done once more, with the other model. Where the two do not agree, one of them is wrong.</summary>
    public void Check()
    {
        foreach (var i in Items.Where(Fits)) i.Checking = 0;
        Again();
        Tell();
    }

    /// <summary>No colours, and no work for them.</summary>
    public void Unmark()
    {
        Leave();
        foreach (var i in Items) (i.Doubts, i.Checked, i.Compared) = ([], false, false);
        Tell();
    }

    private void Leave()
    {
        _round++;
        _checker = false;
        foreach (var i in Items.Where(i => i.Checking >= 0)) (i.Checking, i.Checked) = (-1, false);
        if (!Busy) Rest();
    }

    private static void Rest()
    {
        Priority(ProcessPriorityClass.Normal);
        Native.StayAwake(false);
    }

    private void Again()
    {
        if (Busy || _checker || Items.Find(i => i.Checking >= 0) is not { } i) return;
        if (Small) { Leave(); return; } // the texts are complete without it
        (_checker, i.Checked) = (true, true);
        Native.StayAwake(true);
        var mine = _round;
        var shown = i.Text;
        new Thread(() =>
        {
            Priority(ProcessPriorityClass.BelowNormal);
            var (text, error) = Hear(i.Path, i.Speech! with { Model = "en-fa" }, () =>
            {
                if (_round == mine && taken())
                {
                    // whoever speaks does not wait for it
                    Priority(ProcessPriorityClass.Normal);
                    while (_round == mine && taken()) Thread.Sleep(200);
                    if (_round == mine) Priority(ProcessPriorityClass.BelowNormal);
                }
                while (_round == mine && Busy) Thread.Sleep(200);
                return _round != mine;
            }, (at, _) => _main.BeginInvoke(() => { if (_round == mine) { i.Checking = at; Tell(); } }));
            List<Doubt>? found = null;
            if (error == null && _round == mine) try { found = Doubt.Compare(shown, Typist.Plain(text)); } catch (InvalidOperationException e) { App.Log(e); }
            _main.BeginInvoke(() =>
            {
                if (_round != mine) return;
                (_checker, i.Checking) = (false, -1);
                // the places count in the text as it is read
                if (found != null && i.Text == shown) (i.Final, i.Doubts, i.Compared) = (shown, found, true);
                Again();
                if (!Busy && !Checking) { Rest(); ended(); }
                Tell();
            });
        }) { IsBackground = true, Name = "check", Priority = ThreadPriority.BelowNormal }.Start();
    }

    /// <summary>The reader has decided what stands there. Gives the way back.</summary>
    public Action Settle(Item i, Doubt d, string word)
    {
        var (old, doubts, translated) = (i.Text, i.Doubts, i.Translated);
        var (text, left) = Doubt.Settle(old, doubts, d, word);
        (i.Final, i.Doubts) = (text, left);
        if (text != old)
        {
            translated?.Cancel();
            i.Translated = null;
            History.Corrected(old, text);
        }
        Tell();
        return () =>
        {
            if (i.Text != text || i.Doubts != left) return; // not over a later decision
            (i.Final, i.Doubts) = (old, doubts);
            if (text != old)
            {
                i.Translated?.Cancel();
                i.Translated = translated is { Done: true } ? translated : null;
                History.Corrected(text, old, i.Translated?.Translation ?? "");
            }
            Tell();
        };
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

    public void StopAll()
    {
        Leave();
        foreach (var i in Items.OrderBy(i => i.Step).ToList()) Stop(i);
        Tell();
    }

    public void Clear()
    {
        if (Busy) return;
        Leave();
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
        if (s.Doubts && Fits(i)) i.Checking = 0;
        if (Items.Exists(x => !x.Done)) { Next(); return; }
        // a recording with nothing in it is no text to keep; the page says why
        if (i.Path.Length == 0 && i.Text.Length == 0) { Items.Remove(i); Message = why; }
        _d = null;
        voice.Stop();
        State = Kind.Idle;
        if (!Checking) Rest();
        Again();
        ended();
        Tell();
    }
}
