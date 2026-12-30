using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Reflection;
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
    /// <summary>When the field was left; null in a field.</summary>
    private DateTime? _left;

    /// <summary>Tests: a WAV file instead of the microphone.</summary>
    internal string? Wav;
    internal event Action? Finished;
    internal string Left = "";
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
        (_bubble.English, _bubble.Translates) = (_s.Language == "en", _s.Translate);
        _bubble.Held += OpenMenu;
        (_bubble.HasMenu, _bubble.Greets) = (_s.Menu, _s.Greets);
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
        void Add(string text, Action act, bool on = false) => ((Forms.ToolStripMenuItem)menu.Items.Add(text, null, (_, _) => act())).Checked = on;
        Add(Lang.T("شروع / پایان", "Start / stop"), Toggle);
        menu.Items.Add(new Forms.ToolStripSeparator());
        if (_now == null)
        {
            Add(Lang.T("فارسی حرف می‌زنم", "Speak Persian"), () => Speak("fa", false), _s.Language == "fa");
            Add(Lang.T("انگلیسی حرف می‌زنم", "Speak English"), () => Speak("en", false), _s.Language == "en");
            Add(Lang.T("ترجمه کن و بنویس", "Write the translation"), () => { _s.Translate = !_s.Translate; _s.Save(); Changed(); _window?.Again(); }, _s.Translate);
            menu.Items.Add(new Forms.ToolStripSeparator());
        }
        // the menu of the button opens over the app the user is in
        var front = Native.GetForegroundWindow();
        if (!Native.IsShell(front) && !Native.IsOurs(front) && FocusWatcher.App(front) is { Length: > 0 } name)
        {
            var hidden = _s.HiddenApps.Contains(name);
            Add(Lang.T("توی این برنامه نباشه", "Hide in this app"), () => { if (hidden) _s.HiddenApps.Remove(name); else _s.HiddenApps.Add(name); _s.Save(); ShowOrHide(); }, hidden);
        }
        Add(Lang.T("یه ساعت دکمه رو نشون نده", "Hide the button for an hour"), () => { _snoozed = DateTime.Now.AddHours(1); ShowOrHide(); });
        Add(Lang.T("باز کردن برنامه و تنظیمات", "Open the app and settings"), OpenSettings);
        Add(Lang.T("درباره و مجوزها", "About and licenses"), AboutWindow.Open);
        menu.Items.Add(new Forms.ToolStripSeparator());
        Add(Lang.T("خروج", "Quit"), Shutdown);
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
        var field = _focus.Field == FieldKind.Text || (_focus.Field != FieldKind.Password && FocusWatcher.IsChatApp(w));
        if (w != _focus.Window) _focus.Look();
        // the focus passes through other things on its way between fields: wait an instant
        if (field) _left = null;
        else if (_left == null) { _left = DateTime.Now; Task.Delay(130).ContinueWith(_ => Dispatcher.BeginInvoke(ShowOrHide)); }
        _bubble.Want(_s.AlwaysShow || field || DateTime.Now - _left < TimeSpan.FromMilliseconds(120));
    }

    // ------------------------------------------------------------------ dictation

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

        _unload?.Stop();
        var target = Native.GetForegroundWindow();
        var typist = page != null || NoTyping || Native.IsShell(target) ? null : new Typist(target, _s.LiveTyping, _bubble.Covers, () => _focus.Field == FieldKind.Password);
        IAudioSource source = Wav == null ? new Recorder() : new WavSource(Wav);
        // only the button translates: on the app's own page the words are there to be read, and translated with a click
        var other = page == null && _s.Translate ? new Translating(_s.Language == "en") : null;
        var d = new Dictation(source, Listen, _s.Speech(other == null ? _s.Style : _s.MarkedStyle));
        if (source is WavSource wav) wav.Ended += d.Stop;
        d.Sound += Voice.Hear;
        d.Text += (final, partial) =>
        {
            Dispatcher.BeginInvoke(() => { _lastWord = DateTime.Now; if (_now == d) _shown.Text(final, partial); });
            if (other == null) typist?.Show(final, partial); else if (typist != null) typist.Show(other.Write(final, false), "");
        };
        d.Done += (final, error) =>
        {
            var whole = other?.Write(final, true) ?? final;
            var left = typist == null ? Typist.Plain(whole) : typist.Finish(whole);
            typist?.Dispose();
            if (other is { Failed: true }) left = other.Rest;
            Dispatcher.BeginInvoke(() => End(page == null ? left : "", Typist.Plain(final), other, error));
        };
        Voice.Start();
        if (_s.Hush && Wav == null) _hush.Start();
        try { d.Start(); }
        catch (Exception e)
        {
            Log(e);
            typist?.Dispose();
            source.Dispose();
            _hush.Stop();
            _shown.Note(Lang.T("به میکروفون دسترسی ندارم. ببین وصله و اجازه داره یا نه.", "I cannot use the microphone. Check that it is connected and allowed."), 6);
            return;
        }
        _now = d;
        _lastWord = DateTime.Now;
        _shown.Recording(true);
    }

    private void End(string left, string text, Translating? other, Exception? error)
    {
        _now = null;
        _hush.Stop();
        if (_s.History && text.Length > 0) History.Add(text, other?.Text ?? "");
        _shown.Recording(false);
        Left = left;
        if (left.Length > 0 && Wav == null)
        {
            try { Clipboard.SetText(Typist.Lines(left)); _bubble.Note(
                other is { Failed: true } ? Lang.T("نتونستم ترجمه کنم. حرف خودت رو کپی کردم.", "I could not translate it. Your own words are copied.")
                : other != null ? Lang.T("ترجمه کپی شد؛ با Ctrl+V بچسبونش.", "The translation is copied; paste it with Ctrl+V.")
                : Lang.T("متن کپی شد؛ با Ctrl+V بچسبونش.", "The text is copied; paste it with Ctrl+V."), 5); }
            catch (Exception e) { Log(e); }
        }
        if (error != null) { Log(error); _shown.Note(Lang.T("یه مشکلی پیش اومد. دوباره امتحان کن.", "Something went wrong. Try again."), 5); }
        else if (text.Length == 0) _shown.Note(Lang.T("چیزی نشنیدم. دوباره بزن.", "I heard nothing. Tap again."));
        Rest();
        Finished?.Invoke();
    }

    /// <summary>Gives the model's memory back when it is not used for a while (it loads again in a fraction of a second).</summary>
    private void Rest()
    {
        _unload ??= new DispatcherTimer(TimeSpan.FromMinutes(5), DispatcherPriority.Background, (_, _) =>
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
