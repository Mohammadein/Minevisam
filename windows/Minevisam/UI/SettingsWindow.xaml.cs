using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using static Minevisam.UI.Lang;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>A place to talk, and the settings.</summary>
public partial class SettingsWindow : AppWindow, ITalk
{
    private static (string Code, string Name)[] Languages => [("fa", T("فارسی", "Persian")), ("en", T("انگلیسی", "English"))];
    /// <summary>Each in its own language, for whoever cannot read the other.</summary>
    private static readonly (string Code, string Name)[] AppLanguages = [("fa", "فارسی"), ("en", "English")];
    private readonly Settings _s;
    private readonly Action _changed;
    private List<Word> _words;
    private readonly Action _translate;
    private DispatcherTimer? _note, _undo;
    private string _text = "";
    /// <summary>Of what was said here.</summary>
    private Translated? _other;
    private readonly Button _translateIt;

    /// <param name="setShortcut">Applies a shortcut; false if another app has it.</param>
    /// <param name="talk">Starts or stops writing into this window.</param>
    /// <param name="translate">The language of the app was changed: this window has to be made again.</param>
    public SettingsWindow(Settings s, Voice voice, Transcript transcript, Func<bool, string, bool> setShortcut, Action changed, Action talk, Action translate)
    {
        InitializeComponent();
        (_s, _changed, _words, _t) = (s, changed, Word.Read(s.Words), transcript);
        TakeFiles();
        MaxHeight = SystemParameters.WorkArea.Height;
        Talk.Voice = voice;
        Talk.Click += (_, _) => talk();
        _translate = translate;
        English.IsChecked = s.English;
        Fit();
        Idle();
        Loaded += (_, _) => Arrive();

        English.Click += (_, _) => { s.English = English.IsChecked == true; Save(); };
        this.Lang.Click += (_, _) => Ask(T("به چه زبانی حرف می‌زنی؟", "Which language do you speak?"), Languages.Select(l => l.Name).ToArray(), Array.FindIndex(Languages, l => l.Code == s.Language), i =>
        {
            s.Language = Languages[i].Code;
            return null;
        });
        _setShortcut = setShortcut;
        Keys.Click += (_, _) => AskKeys(false);
        HoldKeys.Click += (_, _) => AskKeys(true);
        Deactivated += (_, _) => { if (_catching) CloseSheet(); }; // the keys belong to another app now
        Shade.MouseLeftButtonUp += (_, _) => CloseSheet();
        More.Click += (_, _) => ShowMore(true);
        FromSound.Click += (_, _) => Open(Page.Sound);
        Before.Click += (_, _) => Open(Page.History);
        HelpRow.Click += (_, _) => Open(Page.Help);
        MoreBack.Click += (_, _) => GoBack();
        Copy.Click += (_, _) =>
        {
            try { Clipboard.SetText(Typist.Lines(_text)); CopyLook(true); }
            catch (System.Runtime.InteropServices.COMException) { Note(T("کپی نشد. دوباره بزن.", "Not copied. Try again."), 3); } // another app holds the clipboard
        };
        CopyLook(false);
        _translateIt = Tool(T("ترجمه", "Translate"), TranslateShape, () =>
        {
            var t = _other is { Failed: true } ? _other : _other = new Translated(_text);
            t.Start(() =>
            {
                if (_other != t) return;
                Below(Under, t);
                _translateIt!.Visibility = Seen(t.Failed);
            });
        });
        _translateIt.Margin = new Thickness(0);
        Tools.Children.Add(_translateIt);

        WordsRow.Click += (_, _) => ShowWords(true);
        Back.Click += (_, _) => ShowWords(false);
        Add.Content = Beside("add", T("اضافه کن", "Add"));
        AutomationProperties.SetName(Add, T("اضافه کن", "Add"));
        Add.Click += (_, _) => AddWord();
        Search.TextChanged += (_, _) => { _most = 30; Find(); };
        MorePage.ScrollChanged += (_, _) => Scrolled();
        Search.GotKeyboardFocus += (_, _) => Dispatcher.BeginInvoke(SearchUp);
        foreach (var t in new[] { Heard, Written }) t.KeyDown += (_, e) => { if (e.Key == Key.Enter) AddWord(); };
        PreviewKeyDown += (_, e) =>
        {
            if (_catching && Caught(e)) return;
            if (e.Key != Key.Escape) return;
            if (Over.IsVisible) CloseSheet(); else if (WordsPage.IsVisible) ShowWords(false); else if (MorePage.IsVisible) GoBack(); else return;
            e.Handled = true;
        };
    }

    /// <summary>Tests: as a click on «ترجمه».</summary>
    internal void TranslateSaid() => _translateIt.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

    private static string KeyName(string k) => k is "—" or "" ? T("بدون میان‌بر", "No shortcut") : "\u2066" + string.Join(" + ", k.Split('+').Select(KeyLabel)) + "\u2069";

    private static string KeyLabel(string k) => k switch
    {
        "Return" => "Enter", "Back" => "Backspace", "Next" or "PageDown" => "Page Down", "Prior" or "PageUp" => "Page Up", "Left" => "←", "Right" => "→", "Up" => "↑", "Down" => "↓",
        "Oem3" or "OemTilde" => "`", "OemMinus" => "-", "OemPlus" => "=", "OemComma" => ",", "OemPeriod" => ".", "Oem2" or "OemQuestion" => "/", "Oem1" or "OemSemicolon" => ";", "Oem7" or "OemQuotes" => "'",
        "OemOpenBrackets" or "Oem4" => "[", "Oem6" or "OemCloseBrackets" => "]", "Oem5" or "OemPipe" => "\\", ['N', 'u', 'm', 'P', 'a', 'd', var c] => "Num " + c,
        _ => k,
    };

    // ------------------------------------------------------------------ the user's own shortcut

    private readonly Func<bool, string, bool> _setShortcut;
    private bool _toHold; // which of the two is asked for
    private bool _catching;
    private string _caught = "";
    private TextBlock? _caughtText;
    private Button? _keepKeys;

    /// <summary>The user presses the keys, sees them, and keeps them.</summary>
    internal void AskKeys(bool toHold)
    {
        _toHold = toHold;
        SheetTitle.Text = toHold ? T("میان‌بر «نگه دار و بگو»", "Hold to talk") : T("میان‌بر «بزن و بگو»", "Press to talk");
        SheetError.Visibility = Visibility.Collapsed;
        Choices.Children.Clear();
        // or the old ones would start a recording here
        _setShortcut(false, "—");
        _setShortcut(true, "—");
        (_catching, _caught) = (true, "");
        var how = Quiet(15);
        (how.Text, how.TextWrapping) = ((toHold ? T("تا وقتی نگهش داری می‌نویسم؛ ولش که کنی، تموم می‌شه.", "It writes while you hold it, and stops when you let go.") : T("یه بار بزن تا شروع بشه، دوباره بزن تا تموم بشه.", "Press it to start, and again to stop."))
            + " " + T("کلیدهایی رو که می‌خوای با هم فشار بده؛ مثلاً Ctrl و Alt و یه حرف.", "Press the keys you want together: Ctrl, Alt and a letter, for one."), TextWrapping.Wrap);
        var first = toHold ? Settings.ToHold : "Ctrl+Shift+Space";
        _caughtText = new TextBlock { Text = KeyName(toHold ? _s.HoldShortcut : _s.Shortcut), FontSize = 21, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 22, 0, 22) };
        AutomationProperties.SetLiveSetting(_caughtText, AutomationLiveSetting.Assertive);
        var box = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Margin = new Thickness(0, 12, 0, 12), Focusable = true, FocusVisualStyle = null, Child = _caughtText };
        box.SetResourceReference(Border.BorderBrushProperty, "Off");
        AutomationProperties.SetName(box, T("کلیدهای میان‌بر", "Keys of the shortcut"));
        _keepKeys = new Button { Style = (Style)FindResource("Go"), Content = T("همین خوبه", "Use these"), Margin = new Thickness(0, 0, 0, 8), IsEnabled = false, Opacity = 0.45 };
        _keepKeys.Click += (_, _) => Keep(_caught);
        var buttons = new WrapPanel();
        foreach (var (name, keys) in new[] { (T("همون ", "Back to ") + first.Replace("+", " + "), first), (T("بدون میان‌بر", "No shortcut"), "—") })
        {
            var b = new Button { Style = (Style)FindResource("Outlined"), Content = name, Margin = new Thickness(0, 0, 8, 8) };
            b.Click += (_, _) => Keep(keys);
            buttons.Children.Add(b);
        }
        foreach (var v in new UIElement[] { how, box, _keepKeys, buttons }) Choices.Children.Add(v);
        Lift(1);
    }

    private void Wrong(string? t) => (SheetError.Text, SheetError.Visibility) = (t ?? "", Seen(t != null));

    private void Keep(string keys)
    {
        if (keys != "—" && keys == (_toHold ? _s.Shortcut : _s.HoldShortcut)) { Wrong(T("این رو برای اون یکی میان‌بر گذاشتی. یکی دیگه انتخاب کن.", "Your other shortcut uses these. Choose others.")); return; }
        if (!_setShortcut(_toHold, keys)) { _setShortcut(_toHold, "—"); Wrong(T("این میان‌بر دست یه برنامهٔ دیگه‌ست. یکی دیگه رو امتحان کن.", "Another app uses this shortcut. Try another one.")); return; }
        if (_toHold) _s.HoldShortcut = keys; else _s.Shortcut = keys;
        Save();
        CloseSheet();
    }

    /// <summary>False: the key is for the page.</summary>
    private bool Caught(KeyEventArgs e)
    {
        var k = e.Key == Key.System ? e.SystemKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
        var held = Keyboard.Modifiers;
        // to go through the buttons, press one, and close
        if (held is ModifierKeys.None or ModifierKeys.Shift && k is Key.Tab or Key.Escape || held == ModifierKeys.None && k is Key.Return or Key.Space or Key.Up or Key.Down) return false;
        e.Handled = true;
        if (Shortcut.OnlyHeld(k)) return true;
        Catch(Shortcut.Write(held, k));
        return true;
    }

    internal void Catch(string keys)
    {
        var free = Shortcut.Free(keys);
        (_caught, _caughtText!.Text) = (keys, KeyName(keys));
        (_keepKeys!.IsEnabled, _keepKeys.Opacity) = (free, free ? 1 : 0.45);
        Wrong(free ? null : T("این یکی جای دیگه لازم می‌شه. دو تا از Ctrl و Alt و Shift رو با یه کلید بزن، یا یکی از F1 تا F12.", "This one is needed elsewhere. Use two of Ctrl, Alt and Shift with a key, or one of F1 to F12."));
    }
    private void Save() { _s.Save(); Fit(); _changed(); }

    /// <summary>Brings the values up to date.</summary>
    internal void Fit()
    {
        Mic.Greets = _s.Greets;
        this.Lang.Tag = Languages.FirstOrDefault(l => l.Code == _s.Language, Languages[0]).Name;
        Keys.Tag = KeyName(_s.Shortcut);
        HoldKeys.Tag = KeyName(_s.HoldShortcut);
        WordsRow.Tag = En ? _words.Count.ToString() : string.Concat(_words.Count.ToString().Select(c => (char)(c - '0' + '۰')));
        English.Visibility = EnglishNote.Visibility = WordsRow.Visibility = _s.Language == "fa" ? Visibility.Visible : Visibility.Collapsed;
    }

    // ------------------------------------------------------------------ talking

    private void CopyLook(bool copied)
    {
        CopyText.Text = copied ? T("کپی شد", "Copied") : T("کپی متن", "Copy text");
        CopyIcon.Data = Geometry.Parse(copied ? "M4,10.500 L8,14.500 L16,6 M20,20" : "M9,7 h5.500 a1.700,1.700 0 0 1 1.700,1.700 v5.800 a1.700,1.700 0 0 1 -1.700,1.700 h-5.500 a1.700,1.700 0 0 1 -1.700,-1.700 v-5.800 a1.700,1.700 0 0 1 1.700,-1.700 z M4.500,12.500 v-7 a1.700,1.700 0 0 1 1.700,-1.700 h6.300 M20,20");
    }

    public void Recording(bool on)
    {
        _note?.Stop();
        Talk.State = on ? TalkState.Recording : TalkState.Idle;
        CopyLook(false);
        Tools.Visibility = !on && _text.Length > 0 ? Visibility.Visible : Visibility.Hidden; // keeps its place, so that nothing jumps
        _other?.Cancel();
        _other = null;
        Below(Under, null);
        _translateIt.Visibility = Visibility.Visible;
        if (on) { _text = ""; Put("", "Fg"); Said.Inlines.Add(Caret()); }
        else Idle();
    }

    public void Finishing() => Talk.State = TalkState.Finishing;

    public void Text(string final, string partial)
    {
        _text = Typist.Plain(final + partial);
        var sure = Math.Min(Typist.Plain(final).Length, _text.Length);
        Put(_text[..sure], "Fg");
        var rest = new Run(_text[sure..]);
        var c = ((SolidColorBrush)FindResource("Fg")).Color;
        rest.Foreground = Line.Frozen(Color.FromArgb(0x8C, c.R, c.G, c.B)); // may still change
        Said.Inlines.Add(rest);
        if (Talk.State != TalkState.Idle) Said.Inlines.Add(Caret());
        Said.FlowDirection = IsPersian(_text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }

    public void Note(string text, double seconds)
    {
        Put(text, "Mut");
        _note?.Stop();
        _note = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        _note.Tick += (_, _) => { _note.Stop(); Idle(); };
        _note.Start();
    }

    private static bool IsPersian(string t) => t.Length == 0 || t.Any(c => c is >= '\u0600' and <= '\u06ff');

    private void Put(string t, string color)
    {
        Front.Visibility = Visibility.Collapsed;
        Said.Inlines.Clear();
        Said.Inlines.Add(new Run(t));
        Said.SetResourceReference(ForegroundProperty, color);
        Said.FlowDirection = IsPersian(t) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }

    /// <summary>What was said; or the headline and the microphone, when nothing was.</summary>
    private void Idle()
    {
        Put(_text, "Fg");
        Front.Visibility = Seen(_text.Length == 0);
    }

    /// <summary>The first look: what is on the page comes as if it were written (web-app/MOTION.md).</summary>
    private void Arrive()
    {
        if (Line.Calm || !Home.IsVisible) return;
        Head.Write();
        Talk.Unfold(Headline.Written);
        Mic.Arrive(Headline.Written);
        Come(HomeRows.Children.OfType<FrameworkElement>().SkipWhile(x => x != this.Lang), 0.35, 0.9, 0.05, 0.6);
    }

    private static readonly double[] Steps = [0.05, 0.09, 0.13, 0.16, 0.19, 0.21, 0.23, 0.24];

    /// <summary>Row by row: its line is drawn from where reading begins, and what is on it slides into its place.</summary>
    private static void Come(IEnumerable<FrameworkElement> rows, double after, double line, double then, double time)
    {
        if (Line.Calm) return;
        var i = 0;
        foreach (var r in rows.Where(r => r.Visibility == Visibility.Visible))
        {
            var d = after + Steps[Math.Min(i++, Steps.Length - 1)];
            FrameworkElement body = r;
            (r as Control)?.ApplyTemplate();
            if (r is Control { Template: { } look } c && look.FindName("Line", c) is FrameworkElement rule)
            {
                body = (FrameworkElement)look.FindName("Body", c);
                var s = new ScaleTransform();
                rule.RenderTransform = s;
                Motion.Come(s, ScaleTransform.ScaleXProperty, 0, 1, d, line, Motion.Out);
            }
            var x = new TranslateTransform();
            body.RenderTransform = x;
            Motion.Come(x, TranslateTransform.XProperty, -18, 0, d + then, time, Motion.Out);
            Motion.Come(body, OpacityProperty, 0, 1, d + then, time, Motion.Out);
        }
    }

    private static InlineUIContainer Caret()
    {
        var r = new Rectangle { Width = 2, Height = 28, Margin = new Thickness(3, 0, 0, -6) };
        r.SetResourceReference(Shape.FillProperty, "Fg");
        if (!Line.Calm)
        {
            var blink = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(1.1), RepeatBehavior = RepeatBehavior.Forever };
            blink.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromPercent(0)));
            blink.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromPercent(0.5)));
            r.BeginAnimation(OpacityProperty, blink);
        }
        return new InlineUIContainer(r);
    }

    // ------------------------------------------------------------------ the sheet with choices

    /// <param name="choose">Returns what is wrong with a choice, or null.</param>
    private void Ask(string title, string[] choices, int now, Func<int, string?> choose)
    {
        SheetTitle.Text = title;
        SheetError.Visibility = Visibility.Collapsed;
        Choices.Children.Clear();
        for (var i = 0; i < choices.Length; i++)
        {
            var k = i;
            var c = new RadioButton { Style = (Style)FindResource("Choice"), Content = choices[i], IsChecked = i == now };
            c.Click += (_, _) =>
            {
                if (choose(k) is { } wrong)
                {
                    (SheetError.Text, SheetError.Visibility) = (wrong, Visibility.Visible);
                    if (now >= 0) ((RadioButton)Choices.Children[now]).IsChecked = true;
                    return;
                }
                Save();
                CloseSheet();
            };
            Choices.Children.Add(c);
        }
        Lift(Math.Max(0, now));
    }

    /// <summary>A question with a yes and a no.</summary>
    private void Confirm(string title, string yes, string no, Action act)
    {
        Ask(title, (yes, "Go", act), (no, "Outlined", () => { }));
        Lift(1);
    }

    private void Ask(string title, params (string, string, Action)[] choices)
    {
        SheetTitle.Text = title;
        SheetError.Visibility = Visibility.Collapsed;
        Choices.Children.Clear();
        foreach (var (text, style, a) in choices)
        {
            var b = new Button { Style = (Style)FindResource(style), Content = text, Margin = new Thickness(0, 8, 0, 4) };
            b.Click += (_, _) => { CloseSheet(); a(); };
            Choices.Children.Add(b);
        }
    }

    private void Lift(int focus)
    {
        Over.Visibility = Visibility.Visible;
        Home.IsEnabled = MorePage.IsEnabled = false;
        Over.UpdateLayout();
        Shade.BeginAnimation(OpacityProperty, new DoubleAnimation(1, Ms(220)));
        Slide.BeginAnimation(TranslateTransform.YProperty, Ease(Sheet.ActualHeight, 0, 320));
        Choices.Children[focus].Focus();
    }

    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(Line.Calm ? 1 : ms);

    private static DoubleAnimationUsingKeyFrames Ease(double from, double to, int ms)
    {
        var a = new DoubleAnimationUsingKeyFrames { Duration = Ms(ms) };
        a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromPercent(0)));
        a.KeyFrames.Add(new SplineDoubleKeyFrame(to, KeyTime.FromPercent(1), new KeySpline(0.32, 0.72, 0, 1)));
        return a;
    }

    internal void CloseSheet()
    {
        if (_catching) { _catching = false; _setShortcut(false, _s.Shortcut); _setShortcut(true, _s.HoldShortcut); }
        if (Home.IsEnabled) return;
        Home.IsEnabled = MorePage.IsEnabled = true;
        Shade.BeginAnimation(OpacityProperty, new DoubleAnimation(0, Ms(220)));
        var a = Ease(0, Sheet.ActualHeight, 260);
        a.Completed += (_, _) => { if (Home.IsEnabled) Over.Visibility = Visibility.Collapsed; };
        Slide.BeginAnimation(TranslateTransform.YProperty, a);
    }

    // ------------------------------------------------------------------ the user's words

    /// <summary>What is heard ("" for a word that is only expected), and what is written.</summary>
    private sealed record Word(string Heard, string Written)
    {
        /// <summary>The recognizer's format: lines «English = فارسی», or only a word.</summary>
        public static List<Word> Read(string s) => s.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.IndexOf('=') is var i and >= 0 ? new Word(l[(i + 1)..].Trim(), l[..i].Trim()) : new Word("", l)).Where(w => w.Written.Length > 0).ToList();

        public override string ToString() => Heard.Length == 0 ? Written : $"{Written} = {Heard}";
    }

    /// <summary>One page in place of another.</summary>
    private void Turn(UIElement from, UIElement to)
    {
        // the window keeps its size
        SizeToContent = SizeToContent.Manual;
        (from.Visibility, to.Visibility) = (Visibility.Collapsed, Visibility.Visible);
        if (!Line.Calm) to.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ms(220)));
        if (to == MorePage) Come(Rows.Children.OfType<FrameworkElement>(), 0, 0.5, 0, 0.38);
    }

    internal void ShowWords(bool on)
    {
        if (on) Turn(Home, WordsPage); else Turn(WordsPage, Home);
        if (!on) { WordsRow.Focus(); return; }
        // those that stay Persian come first, but do not jump while one is clicked
        _known = [.. Core.Engine.English.OrderBy(w => !_s.PersianWords.Contains(w.English))];
        KnownNote.Text = _s.English ? T("این‌ها رو وسط فارسی به انگلیسی می‌نویسم. هر کدوم رو خاموش کنی، از این به بعد فارسی نوشته می‌شه.", "These are written in English inside Persian. Turn one off, and it is written in Persian letters from now on.")
            : T("الان همهٔ این‌ها فارسی نوشته می‌شن، چون «کلمه‌های انگلیسی وسط فارسی» توی صفحهٔ اول خاموشه.", "All of these are written in Persian now, because “English words inside Persian” is off on the first page.");
        KnownList.Children.Clear();
        _switches.Clear();
        Search.Text = "";
        _most = 30;
        Find();
        List();
        WordsScroll.ScrollToTop();
        Heard.Focus();
    }

    private List<Known> _known = [];
    /// <summary>Kept, or their switches would slide with every letter that is typed.</summary>
    private readonly Dictionary<string, CheckBox> _switches = [];

    internal void SearchUp()
    {
        if (Search.Text.Length > 0) WordsScroll.ScrollToVerticalOffset(Search.TranslatePoint(new Point(0, -12), (UIElement)WordsScroll.Content).Y);
    }

    /// <summary>The default words that fit the search.</summary>
    private void Find()
    {
        var t = Search.Text.Trim();
        var found = Known.Search(_known, t).ToList();
        KnownList.Children.Clear();
        KnownList.MinHeight = t.Length == 0 ? 0 : WordsScroll.ActualHeight; // the search stays where it is
        foreach (var w in found.Take(_most))
        {
            if (_switches.TryGetValue(w.English, out var there)) { KnownList.Children.Add(there); continue; }
            var spelling = new TextBlock { Text = w.Spellings[0] };
            spelling.SetResourceReference(TextBlock.ForegroundProperty, "Mut");
            var c = new CheckBox { Style = (Style)FindResource(typeof(CheckBox)), IsChecked = !_s.PersianWords.Contains(w.English), Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { new TextBlock { Text = w.English, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 10, 0) }, spelling } } };
            AutomationProperties.SetName(c, w.English);
            c.Click += (_, _) => { if (c.IsChecked == true) _s.PersianWords.Remove(w.English); else _s.PersianWords.Add(w.English); Save(); };
            _switches[w.English] = c;
            KnownList.Children.Add(c);
        }
        if (found.Count > _most) KnownList.Children.Add(Plain("add", T("بیشتر", "More"), () => { _most += 60; Find(); }));
        if (found.Count == 0 && t.Length > 0)
        {
            var none = new TextBlock { Text = T($"«{t}» توی لیست نیست. می‌تونی خودت اضافه‌اش کنی.", $"“{t}” is not in the list. You can add it yourself."), FontSize = 14, LineHeight = 23, TextWrapping = TextWrapping.Wrap };
            none.SetResourceReference(TextBlock.ForegroundProperty, "Mut");
            KnownList.Children.Add(none);
            KnownList.Children.Add(Plain("add", T("اضافه‌اش کن", "Add it"), () =>
            {
                // into the fields above
                var latin = t.Any(char.IsAsciiLetter);
                (latin ? Written : Heard).Text = t;
                WordsScroll.ScrollToTop();
                (latin ? Heard : Written).Focus();
            }));
        }
        if (Search.IsKeyboardFocused) Dispatcher.BeginInvoke(SearchUp, DispatcherPriority.Loaded);
    }

    private void SaveWords()
    {
        _s.Words = string.Join('\n', _words);
        Save();
        List();
    }

    private void AddWord()
    {
        static string Clean(string s) => string.Join(' ', s.Split(['=', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries));
        var w = new Word(Clean(Heard.Text), Clean(Written.Text));
        if (w.Written.Length == 0) { Written.Focus(); return; }
        _words.Insert(0, w);
        SaveWords();
        Heard.Text = Written.Text = "";
        Heard.Focus();
    }

    private void List()
    {
        WordList.Children.Clear();
        foreach (var w in _words)
        {
            var cross = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,0 L10,10 M10,0 L0,10"), StrokeThickness = 1.7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            cross.SetResourceReference(Shape.StrokeProperty, "Mut");
            var delete = new Button { Style = (Style)FindResource("Bare"), Tag = "22", Width = 44, Height = 44, Content = cross, Margin = new Thickness(0, 0, -12, 0) };
            AutomationProperties.SetName(delete, T("حذف ", "Remove ") + w.Written);
            delete.Click += (_, _) => Delete(w);
            var heard = new TextBlock { Text = w.Heard, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            heard.SetResourceReference(TextBlock.ForegroundProperty, "Mut");
            var row = new DockPanel { Height = 55 };
            DockPanel.SetDock(delete, Dock.Right);
            row.Children.Add(delete);
            row.Children.Add(new TextBlock { Text = w.Written, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            row.Children.Add(heard);
            var line = new Border { Child = row, BorderThickness = new Thickness(0, 1, 0, 0) };
            line.SetResourceReference(Border.BorderBrushProperty, "Rule");
            WordList.Children.Add(line);
        }
    }

    /// <summary>At once, with five seconds to take it back.</summary>
    private void Delete(Word w)
    {
        var at = _words.IndexOf(w);
        _words.RemoveAt(at);
        SaveWords();
        Offer(T("حذف شد", "Removed"), () => { _words.Insert(Math.Min(at, _words.Count), w); SaveWords(); });
    }

    /// <summary>What was just done, with five seconds to take it back.</summary>
    private void Offer(string text, Action? back = null, string? act = null)
    {
        void Gone() { _undo?.Stop(); Undo.Visibility = Visibility.Collapsed; TakeBack.Click -= _takeBack; }
        Gone();
        UndoText.Text = text;
        TakeBack.Content = act ?? T("برگردان", "Undo");
        TakeBack.Visibility = back == null ? Visibility.Collapsed : Visibility.Visible;
        _takeBack = (_, _) => { back?.Invoke(); Gone(); };
        TakeBack.Click += _takeBack;
        Undo.Visibility = Visibility.Visible;
        _undo = new DispatcherTimer { Interval = TimeSpan.FromSeconds(back == null ? 2 : 5) };
        _undo.Tick += (_, _) => Gone();
        _undo.Start();
    }

    private RoutedEventHandler? _takeBack;
}
