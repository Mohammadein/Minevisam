using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Reflection;
using System.Windows.Automation.Text;
using Minevisam.Core;
using Minevisam.UI;
using Forms = System.Windows.Forms;

namespace Minevisam;

public partial class App : Application
{
    private Settings _s = null!;
    private Bubble _bubble = null!;
    private FocusWatcher _focus = null!;
    private Shortcut _keys = null!;
    private Forms.NotifyIcon _tray = null!;
    private SettingsWindow? _window;
    private Mutex? _single;
    private EventWaitHandle? _show;

    private readonly object _engineLock = new();
    /// <summary>By the names of the models: files in Persian use another one than speaking does.</summary>
    private readonly Dictionary<string, Engine> _engines = [];
    private DispatcherTimer? _unload;

    private Dictation? _now;
    /// <summary>Where the recording that is going on is shown.</summary>
    private ITalk _shown = null!;
    internal readonly Voice Voice = new();
    internal Transcript Transcript = null!;
    private DateTime _lastWord;
    private DateTime _snoozed;
    private readonly DispatcherTimer _watch = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private double _looked;
    /// <summary>The window where the last click was on text.</summary>
    private IntPtr _clicked;
    /// <summary>When the field was left; null in a field.</summary>
    private DateTime? _left;

    /// <summary>Tests: a WAV file instead of the microphone.</summary>
    internal string? Wav;
    internal event Action? Finished;
    internal string Left = "";
    /// <summary>Under the doubtful words of what was just written.</summary>
    private volatile Marks? _marks;
    internal bool NoTyping;
    private readonly Hush _hush = new();
    /// <summary>The app's name, from app-name.txt.</summary>
    public static string Title { get; } = typeof(App).Assembly.GetCustomAttribute<AssemblyProductAttribute>()!.Product;

    /// <summary>The same, as the app's language writes it.</summary>
    public static string Name => Lang.T(Title, "Minevisam");

    internal FieldKind Field => _focus.Field;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var test = Array.IndexOf(e.Args, "--selftest") is var k and >= 0 && k + 2 < e.Args.Length ? e.Args[(k + 1)..] : null;
        if (test == null)
        {
            _single = new Mutex(true, "Minevisam.Single", out var first);
            _show = new EventWaitHandle(false, EventResetMode.AutoReset, "Minevisam.Show");
            if (!first) { _show.Set(); Shutdown(); return; } // already running: that one opens its window
            ThreadPool.RegisterWaitForSingleObject(_show, (_, _) => Dispatcher.BeginInvoke(OpenSettings), null, -1, false);
        }
        else Settings.Folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "minevisam-selftest");
        var home = test == null ? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) : Path.GetTempPath();
        foreach (var name in new[] { "Minevisim", "Benevis" }) Settings.TakeOver(Path.Combine(home, test == null ? name : name + "-selftest")); // its earlier names
        DispatcherUnhandledException += (_, a) => { Log(a.Exception); a.Handled = true; };

        _s = Settings.Load();
        Theme.Follow(_s.Theme);
        Lang.Set(_s.AppLanguage);
        _bubble = new Bubble(Voice);
        _shown = _bubble;
        _bubble.Clicked += Toggle;
        _bubble.Near += Ready;
        _bubble.Pressed += () => { if (_now != null || Wav != null || Transcript.Busy) return; Ready(); var e = _early = new Early(); Task.Delay(900).ContinueWith(_ => { if (Interlocked.CompareExchange(ref _early, null, e) == e) e.Dispose(); }); };
        (_bubble.English, _bubble.Translates) = (_s.Language == "en", _s.Translate);
        _bubble.Held += OpenMenu;
        (_bubble.HasMenu, _bubble.Greets) = (_s.Menu, _s.Greets);
        _bubble.Shape(_s.Slim, _s.SlimMoves);
        _bubble.MenuAsked += () => _tray.ContextMenuStrip!.Show(Forms.Cursor.Position);
        _bubble.Moved += (x, y) => { (_s.X, _s.Y) = (x, y); _s.Save(); };
        _bubble.Look(_s.Scale, _s.Opacity);
        _bubble.Place(_s.X, _s.Y);

        var handle = new WindowInteropHelper(_bubble).EnsureHandle();
        _keys = new Shortcut(handle);
        HwndSource.FromHwnd(handle)!.AddHook((IntPtr _, int m, IntPtr w, IntPtr _, ref bool done) =>
        {
            if (m == Native.WM_HOTKEY && Shortcut.IsOurs(w)) { done = true; Toggle(); }
            return 0;
        });
        Transcript = new Transcript(_s, Listen, Voice, () => _now != null, Rest);
        MakeTray();
        _focus = new FocusWatcher();
        _focus.Changed += () => Dispatcher.BeginInvoke(ShowOrHide);
        _watch.Tick += (_, _) => { ShowOrHide(); Silence(); };
        _watch.Start();

        Task.Delay(4000).ContinueWith(_ => Dispatcher.BeginInvoke(Ready)); // also from the disk the first time is the slowest
        if (test != null) { new SelfTest(this, test[0], test[1]).Run(); return; }
        if (!_keys.Set(_s.Shortcut)) _bubble.Note(Lang.T("میان‌بر رو یه برنامهٔ دیگه گرفته؛ توی برنامه عوضش کن.", "Another app has the shortcut; change it in the app."), 6);
        if (!_s.Welcomed || !e.Args.Contains("--background")) OpenSettings();
        if (!_s.Welcomed)
        {
            var later = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) }; // when the page has come
            later.Tick += (_, _) => { later.Stop(); _window?.OfferHelp(); };
            later.Start();
        }
        _s.Welcomed = true;
        _s.Save();
    }

    private void MakeTray()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Opening += (_, e) => { Fill(menu); e.Cancel = false; };
        using var icon = GetResourceStream(new Uri("pack://application:,,,/Assets/minevisam.ico")).Stream;
        _tray = new Forms.NotifyIcon { Icon = new System.Drawing.Icon(icon, Forms.SystemInformation.SmallIconSize), Text = Name, ContextMenuStrip = menu, Visible = true };
        _tray.MouseClick += (_, a) => { if (a.Button == Forms.MouseButtons.Left) OpenSettings(); };
    }

    /// <summary>Each time it opens: the languages may have changed.</summary>
    private void Fill(Forms.ContextMenuStrip menu)
    {
        menu.Items.Clear();
        menu.RightToLeft = Lang.En ? Forms.RightToLeft.No : Forms.RightToLeft.Yes;
        // Windows shows the tick in the place of the picture
        void Add(string icon, string text, Action act, bool on = false) => ((Forms.ToolStripMenuItem)menu.Items.Add(text, on ? null : Glyph.Picture(icon, menu.ImageScalingSize.Width, System.Windows.Media.Color.FromRgb(0x20, 0x26, 0x23)), (_, _) => act())).Checked = on;
        Add("speak", Lang.T("شروع / پایان", "Start / stop"), Toggle);
        menu.Items.Add(new Forms.ToolStripSeparator());
        if (_now == null)
        {
            Add("speech", Lang.T("فارسی حرف می‌زنم", "Speak Persian"), () => Speak("fa", false), _s.Language == "fa");
            Add("speech", Lang.T("انگلیسی حرف می‌زنم", "Speak English"), () => Speak("en", false), _s.Language == "en");
            Add("translate", Lang.T("ترجمه کن و بنویس", "Write the translation"), () => { _s.Translate = !_s.Translate; _s.Save(); Changed(); _window?.Again(); }, _s.Translate);
            menu.Items.Add(new Forms.ToolStripSeparator());
        }
        // the menu of the button opens over the app the user is in
        var front = Native.GetForegroundWindow();
        if (!Native.IsShell(front) && !Native.IsOurs(front) && FocusWatcher.App(front) is { Length: > 0 } name)
        {
            var hidden = _s.HiddenApps.Contains(name);
            Add("hide", Lang.T("توی این برنامه نباشه", "Hide in this app"), () => { if (hidden) _s.HiddenApps.Remove(name); else _s.HiddenApps.Add(name); _s.Save(); ShowOrHide(); }, hidden);
        }
        Add("timer", Lang.T("یه ساعت دکمه رو نشون نده", "Hide the button for an hour"), () => { _snoozed = DateTime.Now.AddHours(1); ShowOrHide(); });
        Add("settings", Lang.T("باز کردن برنامه و تنظیمات", "Open the app and settings"), OpenSettings);
        Add("about", Lang.T("درباره و مجوزها", "About and licenses"), AboutWindow.Open);
        menu.Items.Add(new Forms.ToolStripSeparator());
        Add("close", Lang.T("خروج", "Quit"), Shutdown);
    }

    internal void OpenSettings() => OpenSettings(null);

    private void OpenSettings(Point? at)
    {
        _snoozed = default;
        if (_window == null)
        {
            _window = new SettingsWindow(_s, Voice, Transcript, k => _keys.Set(k), Changed, () => Toggle(_window), Translate);
            if (at is { } p) (_window.WindowStartupLocation, _window.Left, _window.Top) = (WindowStartupLocation.Manual, p.X, p.Y);
            _window.Closed += (s, _) =>
            {
                if (_shown == s) Finish(); // nobody would see that it still listens
                _window = null;
            };
        }
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    /// <summary>Something was set in the window.</summary>
    private void Changed()
    {
        (_bubble.English, _bubble.Translates) = (_s.Language == "en", _s.Translate);
        _bubble.Look(_s.Scale, _s.Opacity);
        (_bubble.HasMenu, _bubble.Greets) = (_s.Menu, _s.Greets);
        _bubble.Shape(_s.Slim, _s.SlimMoves);
        Theme.Set(_s.Theme);
        ShowOrHide();
    }

    /// <summary>Another language for the app itself.</summary>
    private void Translate()
    {
        var at = _window is { } w ? new Point(w.Left, w.Top) : (Point?)null;
        _window?.Close();
        AboutWindow.Shut();
        Lang.Set(_s.AppLanguage);
        _tray.Text = Name;
        OpenSettings(at);
        _window!.ShowMore(true);
    }

    /// <summary>Another language for the speech.</summary>
    private void Speak(string language, bool tell)
    {
        _s.Language = language;
        _s.Save();
        _bubble.English = language == "en";
        _window?.Fit();
        if (tell) _bubble.Say(!_s.Translate ? language == "en" ? "English" : "فارسی" : language == "en" ? Lang.T("انگلیسی ← فارسی", "English → Persian") : Lang.T("فارسی ← انگلیسی", "Persian → English"));
    }

    private void ShowOrHide()
    {
        if (NoTyping) return; // the self-test shows it itself
        if (DateTime.Now < _snoozed) { _bubble.Want(false); return; }
        var w = Native.GetForegroundWindow();
        if (_s.HiddenApps.Contains(FocusWatcher.App(w))) { _bubble.Want(false); return; }
        var field = _focus.Field == FieldKind.Text;
        // not every app tells that its field has the focus again
        // apps that tell nothing: a caret, or a click where the mouse is over text
        if ((Native.GetAsyncKeyState(1) & 0x8001) != 0 && !Native.OverOurs()) _clicked = Native.OverText() ? w : 0;
        if (_focus.Field == FieldKind.None && _focus.Vague && _focus.Window == w && !Native.IsShell(w) && !Native.IsOurs(w)) field = Native.HasCaret(w) || _clicked == w;
        if (w != _focus.Window || (_focus.Field != FieldKind.Text && !Native.IsShell(w) && Voice.Now - _looked > 0.6)) { _looked = Voice.Now; _focus.Look(); }
        // the focus passes through other things on its way between fields: wait an instant
        if (field) _left = null;
        else if (_left == null) { _left = DateTime.Now; Task.Delay(130).ContinueWith(_ => Dispatcher.BeginInvoke(ShowOrHide)); }
        _bubble.Want(_s.AlwaysShow || field || DateTime.Now - _left < TimeSpan.FromMilliseconds(120));
    }

    // ------------------------------------------------------------------ dictation

    /// <summary>The microphone, on since the button was pressed; given up if it was not a click.</summary>
    private Early? _early;

    /// <summary>The mouse is on the button: the model is read now, and not only when somebody speaks already.</summary>
    private void Ready()
    {
        if (_now != null || Transcript.Busy) return;
        var model = _s.Speech("").Model;
        Task.Run(() =>
        {
            try { lock (_engineLock) if (!_engines.ContainsKey(model)) _engines[model] = new Engine(model); }
            catch (Exception e) { Log(e); }
        });
        Rest();
    }

    /// <summary>A recording, on the model it needs.</summary>
    private Engine.Session Listen(Speech speech)
    {
        lock (_engineLock)
        {
            if (!_engines.TryGetValue(speech.Model, out var e)) _engines[speech.Model] = e = new Engine(speech.Model);
            return e.Start(speech);
        }
    }

    /// <summary>Stops, or starts writing where the user is.</summary>
    internal void Toggle()
    {
        // the app's own page has a place for the words
        var page = _window is { IsActive: true } && _focus.Field == FieldKind.None ? _window : null;
        Toggle(page);
    }

    private void Finish()
    {
        if (_now == null) return;
        Voice.Stop();
        _shown.Finishing();
        _now.Stop();
    }

    private void Toggle(ITalk? page)
    {
        if (_now != null) { Finish(); return; }
        if (Transcript.Busy) { (page ?? _bubble).Note(Lang.T("اول باید «صدا و فایل به متن» تموم بشه.", "“Sound and files to text” has to finish first."), 4); return; }
        _shown = page ?? _bubble;
        if (page == null && _focus.Field == FieldKind.Password) { _bubble.Note(Lang.T("جای رمز نمی‌نویسم.", "I do not write where passwords go.")); return; }

        _bubble.PutAway();
        _marks?.Leave();
        _unload?.Stop();
        var target = Native.GetForegroundWindow();
        var typist = page != null || NoTyping || Native.IsShell(target) ? null : new Typist(target, _s.LiveTyping, (x, y) => _bubble.Covers(x, y) || _bubble.CardCovers(x, y) || _marks?.Covers(x, y) == true, new Place(this, target).Closed, Shortcut.IsPressed);
        // nobody knows whether these windows take text: it is typed, and copied as well
        var vague = typist != null && !Takes(target) && Unsure(target);
        IAudioSource source = Wav == null ? Interlocked.Exchange(ref _early, null) ?? new Early() : new WavSource(Wav);
        // only the button translates: on the app's own page the words are there to be read, and translated with a click
        var other = page == null && _s.Translate ? new Translating(_s.Language == "en") : null;
        var speech = _s.Speech(other == null ? _s.Style : _s.MarkedStyle);
        var d = new Dictation(source, Listen, speech);
        var heard = typist != null && other == null && _s.LiveDoubts && _s.Language == "fa" && !Transcript.Small ? new Heard() : null;
        if (source is WavSource wav) wav.Ended += d.Stop;
        d.Sound += Voice.Hear;
        if (heard != null) d.Sound += heard.Add;
        d.Text += (final, partial) =>
        {
            Dispatcher.BeginInvoke(() => { _lastWord = DateTime.Now; if (_now == d) _shown.Text(final, partial); });
            if (other == null) typist?.Show(final, partial); else if (typist != null) typist.Show(other.Write(final, false), "");
        };
        d.Done += (final, error) =>
        {
            var whole = other?.Write(final, true) ?? final;
            var left = typist == null ? Typist.Plain(whole) : typist.Finish(whole);
            if (other is { Failed: true }) left = other.Rest;
            var check = heard is { Whole: true } && error == null && left.Length == 0 && typist!.Tail.Length > 0;
            if (!check) typist?.Dispose();
            var all = Typist.Plain(whole);
            var copied = vague && left.Length == 0 ? all : null;
            Dispatcher.BeginInvoke(() =>
            {
                End(page == null ? copied ?? left : "", Typist.Plain(final), other, error, copied != null ? Lost.Maybe : left != all ? Lost.Rest : Lost.All);
                if (check) Recheck(heard!.All, speech, typist!, all, copied != null);
            });
        };
        Voice.Start();
        if (_s.Hush && Wav == null) _hush.Start();
        _now = d;
        _lastWord = DateTime.Now;
        _shown.Recording(true);
        d.StartSoon();
    }

    // ------------------------------------------------------------------ where it is written

    private bool Takes(IntPtr window) => _focus.Field == FieldKind.Text || (_focus.Vague && FocusWatcher.IsChatApp(window)) || Native.HasCaret(window) || Core.Field.IsTerminal(window);

    /// <summary>What has the focus tells nothing about itself.</summary>
    private bool Unsure(IntPtr window) => _focus.Vague || _focus.Window != window;

    /// <summary>Whether there is a place for text where the user is. The focus passes through other things for an instant, as when an app offers words to choose from.</summary>
    private sealed class Place(App app, IntPtr window)
    {
        private double _since = double.NegativeInfinity;

        public bool Closed()
        {
            if (app._focus.Field == FieldKind.Password) return true;
            if (app.Takes(window) || app.Unsure(window)) { _since = double.PositiveInfinity; return false; }
            if (double.IsPositiveInfinity(_since)) _since = Voice.Now;
            return Voice.Now - _since > 0.7;
        }
    }

    private enum Lost { All, Rest, Maybe }

    private void End(string left, string text, Translating? other, Exception? error, Lost lost)
    {
        _now = null;
        _hush.Stop();
        if (_s.History && text.Length > 0) History.Add(text, other?.Text ?? "");
        History.Wrote(other is { Failed: false, Text.Length: > 0 } ? other.Text : text);
        _shown.Recording(false);
        Left = left;
        if (left.Length > 0 && Wav == null)
            Tell(left, other is { Failed: true } ? Lang.T("ترجمه نشد؛ حرف خودت کپی شد", "Not translated; your words are copied")
                : other != null ? Lang.T("ترجمه کپی شد · Ctrl+V", "Translation copied · Ctrl+V")
                : lost switch { Lost.All => Lang.T("کپی شد · Ctrl+V", "Copied · Ctrl+V"), Lost.Rest => Lang.T("بقیه‌اش کپی شد · Ctrl+V", "The rest is copied · Ctrl+V"), _ => Lang.T("کپی هم شد · Ctrl+V", "Copied, too · Ctrl+V") }, lost == Lost.Maybe);
        if (error is NoMicrophone) { Log(error); _shown.Note(Lang.T("به میکروفون دسترسی ندارم. ببین وصله و اجازه داره یا نه.", "I cannot use the microphone. Check that it is connected and allowed."), 6); }
        else if (error != null) { Log(error); _shown.Note(Lang.T("یه مشکلی پیش اومد. دوباره امتحان کن.", "Something went wrong. Try again."), 5); }
        else if (text.Length == 0) _shown.Note(Lang.T("چیزی نشنیدم. دوباره بزن.", "I heard nothing. Tap again."));
        Rest();
        Finished?.Invoke();
    }

    /// <summary>Copies what found no place, and says so beside the button.</summary>
    /// <param name="maybe">It may be written there, too.</param>
    private void Tell(string text, string title, bool maybe = false)
    {
        bool Copy() { try { Clipboard.SetText(Typist.Lines(text)); return true; } catch (System.Runtime.InteropServices.COMException e) { Log(e); return false; } }
        void Say() => _bubble.Put((middle, off, room) => new Told(middle, off, room, title, maybe ? Lang.T("اگه اینجا نوشته نشد، Ctrl+V بزن.", "If it is not written here, press Ctrl+V.") : Lang.T("هر جا خواستی Ctrl+V بزن.", "Press Ctrl+V where you want it."), text, null));
        if (Copy()) Say();
        else _bubble.Put((middle, off, room) => new Told(middle, off, room, Lang.T("کپی نشد", "Not copied"), Lang.T("یه برنامهٔ دیگه جلوش رو گرفته.", "Another app is in the way."), text, () => { if (!Copy()) return false; Dispatcher.BeginInvoke(Say); return true; }));
    }

    // ------------------------------------------------------------------ doubtful words of what was just said

    /// <summary>The sound of a recording, in memory only, and only until it is read once more.</summary>
    private sealed class Heard
    {
        private const int Most = 120 * 16000;
        private int _n;
        public List<float[]> All { get; } = [];
        /// <summary>It was not too long.</summary>
        public bool Whole => _n <= Most;
        public void Add(float[] x) { if ((_n += x.Length) <= Most) All.Add(x); else All.Clear(); }
    }

    /// <summary>Tests.</summary>
    internal Engine.Session Hear(Speech s) => Listen(s);

    /// <summary>Tests: how long it took.</summary>
    internal double Rechecked;

    /// <summary>Reads what was just said with the other model, too. Where the two do not agree, the word gets a yellow line.</summary>
    private void Recheck(List<float[]> sound, Speech speech, Typist typist, string whole, bool copied)
    {
        // later nobody looks at it any more
        const double late = 6;
        var from = Voice.Now;
        new Thread(() =>
        {
            Fixes? f = null;
            var at = 0;
            TextPatternRange?[] places = [];
            try
            {
                var found = Doubts(sound, speech, whole, () => _now != null || Voice.Now - from > late || !typist.Untouched);
                // only the end of the text can still be changed, if the user did something in the middle
                var tail = typist.Tail;
                at = whole.Length - tail.Length;
                if (found.Count > 0 && whole.EndsWith(tail, StringComparison.Ordinal)) f = new Fixes(tail, found.Where(d => d.Start >= at).Select(d => d with { Start = d.Start - at, End = d.End - at }));
                if (f is { Count: > 0 }) places = Core.Field.Find(tail, f.All);
                if (places.Any(p => Core.Field.Seen(p).Length == 0)) places = []; // all of them, or it would seem that there are no more
            }
            catch (Exception e) { Log(e); }
            Dispatcher.BeginInvoke(() =>
            {
                if (f is not { Count: > 0 } || _now != null || !typist.Untouched || copied) { typist.Dispose(); return; }
                var before = whole[..at];
                bool Put(string old, string now)
                {
                    if (!typist.Rewrite(now)) return false;
                    History.Corrected(before + old, before + now);
                    return true;
                }
                bool Useless() => _now != null || !typist.Untouched;
                if (places.Length > 0)
                {
                    var m = _marks = new Marks(f, places, Put, Useless);
                    m.Gone += () => { typist.Dispose(); if (_marks == m) _marks = null; };
                    return;
                }
                // the app does not tell where its words are
                var opened = false;
                _bubble.Put((middle, _, _) =>
                {
                    var n = new Count(middle, _bubble.Edge, f.Count, () =>
                    {
                        opened = true;
                        _bubble.Put((middle, off, room) =>
                        {
                            var c = new DoubtCard(middle, off, room, f, Put, Useless);
                            c.Gone += typist.Dispose;
                            return c;
                        });
                    }, Useless);
                    n.Gone += () => { if (!opened) typist.Dispose(); };
                    return n;
                });
            });
        }) { IsBackground = true, Name = "recheck", Priority = ThreadPriority.BelowNormal }.Start();
    }

    /// <summary>The doubtful words of <paramref name="shown"/>; none if it is stopped.</summary>
    internal List<Doubt> Doubts(List<float[]> sound, Speech speech, string shown, Func<bool> stop)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var text = new System.Text.StringBuilder();
        void Give(Update u) { text.Length -= Math.Min(u.Back, text.Length); text.Append(u.Commit); }
        using (var s = Listen(speech with { Model = speech.Model == "fa" ? "en-fa" : "fa", Style = speech.Style + " file", Saving = false }))
        {
            var part = new List<float>();
            foreach (var x in sound)
            {
                part.AddRange(x);
                if (part.Count < 16000) continue;
                if (stop()) return [];
                Give(s.Push([.. part]));
                part.Clear();
            }
            Give(s.Push([.. part]));
            if (stop()) return [];
            Give(s.Finish());
        }
        Rechecked = clock.Elapsed.TotalSeconds;
        return Doubt.Compare(shown, Typist.Plain(text.ToString()));
    }

    /// <summary>Gives the model's memory back when it is not used for a while (it loads again in a fraction of a second).</summary>
    private void Rest()
    {
        _unload ??= new DispatcherTimer(TimeSpan.FromMinutes(20), DispatcherPriority.Background, (_, _) =>
        {
            _unload!.Stop();
            if (_now == null && !Transcript.Busy) lock (_engineLock) { foreach (var e in _engines.Values) e.Dispose(); _engines.Clear(); }
        }, Dispatcher);
        _unload.Stop();
        _unload.Start();
    }

    private void Silence()
    {
        if (_now != null && _s.StopAfterSilence > 0 && DateTime.Now - _lastWord > TimeSpan.FromSeconds(_s.StopAfterSilence)) Finish();
    }

    internal static void Log(Exception e)
    {
        try
        {
            System.IO.Directory.CreateDirectory(Settings.Folder);
            System.IO.File.AppendAllText(System.IO.Path.Combine(Settings.Folder, "errors.log"), $"{DateTime.Now:s} {e}\n");
        }
        catch { }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _now?.Stop();
        _hush.Stop();
        _hush.Wait();
        _keys?.Dispose();
        if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
        base.OnExit(e);
        Environment.Exit(e.ApplicationExitCode); // do not wait for UI Automation's threads
    }
}
