using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using static Minevisam.UI.Lang;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>The text of what the computer plays, or of a file; to copy, or to keep as Word or PDF.</summary>
public partial class SettingsWindow
{
    private readonly Transcript _t;
    /// <summary>What was said before and is shown in full.</summary>
    private History.Said? _past;

    private const string CopyShape = "M9,7 h5.500 a1.700,1.700 0 0 1 1.700,1.700 v5.800 a1.700,1.700 0 0 1 -1.700,1.700 h-5.500 a1.700,1.700 0 0 1 -1.700,-1.700 v-5.800 a1.700,1.700 0 0 1 1.700,-1.700 z M4.500,12.500 v-7 a1.700,1.700 0 0 1 1.700,-1.700 h6.300 M20,20";
    private const string StarShape = "M10,3 L12.200,7.400 L17,8.100 L13.500,11.500 L14.300,16.300 L10,14 L5.700,16.300 L6.500,11.500 L3,8.100 L7.800,7.400 Z M20,20";
    private const string PageShape = "M11.500,3 H6.500 a1.700,1.700 0 0 0 -1.700,1.700 v10.600 a1.700,1.700 0 0 0 1.700,1.700 h7 a1.700,1.700 0 0 0 1.700,-1.700 V6.700 z M11.500,3 v3.700 h3.700 M8,10.800 h4 M8,13.400 h2.800 M20,20";

    private const string StopShape = "M8.500,6 h7 a2.500,2.500 0 0 1 2.500,2.500 v7 a2.500,2.500 0 0 1 -2.500,2.500 h-7 a2.500,2.500 0 0 1 -2.500,-2.500 v-7 a2.500,2.500 0 0 1 2.500,-2.500 z";

    private const string TranslateShape = "M9.500,17 L13.300,7 L17.100,17 M10.800,13.800 H15.800 M5.200,6.500 V14 M2.400,4.200 C3.200,2.900 4.200,2.900 5.200,3.600 C6.200,4.300 7.200,4.300 8,3 M20,20";
    private const string SaveShape = "M10,3.500 V12.500 M6.200,9 L10,12.800 L13.800,9 M4,16.500 H16 M20,20";
    private const string PlusShape = "M10,4.500 V15.500 M4.500,10 H15.500 M20,20";
    private const string SoundShape = "M4,8 V12 M8,5 V15 M12,7 V13 M16,9 V11 M20,20";

    /// <summary>The one shown in full; null: one said before (<see cref="_past"/>).</summary>
    private Transcript.Item? _one;
    private Action _update = () => { };
    private DispatcherTimer? _soon;

    private void TakeFiles()
    {
        AllowDrop = true;
        string[] Dropped(DragEventArgs e) => _t.State == Transcript.Kind.Device ? [] : e.Data.GetData(DataFormats.FileDrop) is string[] f ? [.. f.Where(File.Exists)] : [];
        DragOver += (_, e) => { e.Effects = Dropped(e).Length > 0 ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        Drop += (_, e) => { if (Dropped(e) is { Length: > 0 } f) { CloseSheet(); WordsPage.Visibility = Visibility.Collapsed; Open(Page.Sound); Give(f); } };
        _t.Changed += Follow;
        Closed += (_, _) => { _t.Changed -= Follow; if (_t.State == Transcript.Kind.Device) _t.StopAll(); };
    }

    /// <summary>A single one is shown in full at once.</summary>
    private void Give(string[] files)
    {
        var alone = files.Length == 1 && _t.Items.Count == 0;
        _t.Files(files);
        if (alone && _t.Items.Count > 0) Full(_t.Items[0]);
    }

    internal void Full(Transcript.Item i, bool translate = false)
    {
        (_one, _past) = (i, null);
        Open(Page.Text);
        if (translate) TranslateOne();
    }

    /// <summary>It comes in hundreds a second, with fast computers and several files.</summary>
    private void Follow()
    {
        if (_soon == null)
        {
            _soon = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(80) };
            _soon.Tick += (_, _) => { _soon.Stop(); Look(); };
        }
        _soon.Start();
    }

    internal void Look()
    {
        if (!MorePage.IsVisible) return;
        if (_page == Page.Text && _one != null && !_t.Items.Contains(_one)) Open(Page.Sound); // a recording with nothing in it: why, is told there
        else if (_page == Page.Sound || _page == Page.Text) _update();
    }

    /// <summary>The page is made again: something of it was set elsewhere.</summary>
    internal void Again() { if (MorePage.IsVisible) Fill(); }

    private TextBlock Quiet(double size = 14)
    {
        var t = new TextBlock { FontSize = size, LineHeight = size * 1.62, TextWrapping = TextWrapping.Wrap };
        t.SetResourceReference(TextBlock.ForegroundProperty, "Mut");
        return t;
    }

    /// <summary>How it is coming along; "": it is all there.</summary>
    private static string How(Transcript.Item i) =>
        i.Step == Transcript.Step.Stopping ? T("یه لحظه…", "One moment…")
        : i.Message.Length > 0 ? i.Message
        : i.Checking >= 0 ? T("متن آماده‌ست. دارم دنبال کلمه‌های مشکوک می‌گردم… ", "The text is ready. Looking for doubtful words… ") + Percent(i.Checking)
        : i.Done ? i.Doubts.Count > 0 ? T($"{Digits($"{i.Doubts.Count}")} تا کلمهٔ مشکوک", $"Doubtful words: {i.Doubts.Count}") : i.Compared ? T("کلمهٔ مشکوکی نیست.", "No doubtful words.") : ""
        : i.Step == Transcript.Step.Waiting ? T("توی صفه", "Waiting")
        : i.Path.Length == 0 ? T("حالا ویدیو یا صدا رو پخش کن. می‌تونی بری توی یه برنامهٔ دیگه؛ من به نوشتن ادامه می‌دم.", "Now play the video or the sound. You can go to another app; the text goes on.")
        : i.Progress >= 0 ? Percent(i.Progress) + T(" نوشته شده", " written") : T("دارم می‌نویسم…", "Writing…");

    private static string Percent(double x) => Digits($"{(int)(x * 100)}") + T("\u200F٪", "%");

    // ------------------------------------------------------------------ all of them

    private void Sounds()
    {
        var intro = Quiet(15);
        intro.Text = T("ویدیو، پادکست یا ویس بده تا متنش رو برات بنویسم. همه‌اش هم روی کامپیوتر خودت.", "Writes down a video, a podcast or a voice message, all on this computer.");
        intro.Margin = new Thickness(0, 0, 0, 14);
        var status = Quiet(15);
        status.Margin = new Thickness(0, 0, 0, 12);
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        Rows.Children.Add(intro);
        Rows.Children.Add(status);
        Pick("speech", T("زبان گفتار", "Speech language"), Languages, _s.Language, v => _s.Language = v);
        UIElement? note = null;
        if (_s.Language == "fa")
        {
            Flag("doubt", T("کلمه‌های مشکوک رو رنگی کن", "Colour doubtful words"), _s.Doubts, v => { _s.Doubts = v; if (v) _t.Check(); else _t.Unmark(); });
            Note(T("هر فایل فارسی رو یه بار دیگه با یه مدل دیگه هم می‌خونم. جاهایی که دو تا مدل یه چیز نشنیدن رنگی می‌شن تا خودت نگاه کنی. متن زودتر آماده‌ست، ولی کار کامپیوتر حدوداً دو برابر می‌شه.",
                "Each file in Persian is read once more by another model. Where the two did not hear the same, the words get a colour, for you to look at. The text is ready before that, but the computer has about twice as much to do."));
            note = Rows.Children[^1];
        }

        void Listen() { if (_t.Device() is { } i) Full(i); }
        var go = new Button { Style = (Style)FindResource("Go"), Content = Beside("folder", T("انتخاب فایل‌ها", "Choose files")), Margin = new Thickness(0, 8, 0, 0) };
        go.Click += (_, _) => Choose();
        var begin = new StackPanel { Children = { go, Plain("sound", T("نوشتن صدای خود کامپیوتر", "Write down the computer's own sound"), Listen) } };
        Rows.Children.Add(begin);

        var sound = Tool(T("صدای کامپیوتر", "Computer's sound"), SoundShape, Listen);
        var stop = Tool(T("توقف همه", "Stop all"), StopShape, _t.StopAll);
        var copy = Tool(T("کپی همه", "Copy all"), CopyShape, () => Take(Whole(Parts(_t.Written))));
        var save = Tool(T("ذخیرهٔ همه", "Save all"), SaveShape, () => Save(Parts(_t.Written), Dated(DateTime.Now)));
        var add = Tool(T("اضافه کردن فایل", "Add files"), PlusShape, Choose);
        var tools = new WrapPanel { Margin = new Thickness(0, 14, 0, 6), Children = { add, sound, stop, copy, save } };
        var cards = new StackPanel();
        var tip = Quiet();
        tip.Text = T("هر چند تا فایل خواستی با هم انتخاب کن، یا با موس بکش و همین‌جا ول کن؛ چند تاشون هم‌زمان نوشته می‌شن.", "Choose as many files as you like, or drag them here; several are written down at the same time.");
        tip.Margin = new Thickness(0, 14, 0, 0);
        var clear = Plain("delete", T("پاک کردن لیست", "Clear the list"), _t.Clear);
        foreach (var v in new UIElement[] { tools, cards, tip, clear }) Rows.Children.Add(v);

        _update = () =>
        {
            var some = _t.Items.Count > 0;
            int work = _t.Items.Count(i => i.Step is Transcript.Step.Working or Transcript.Step.Stopping), behind = _t.Items.Count(i => i.Step == Transcript.Step.Waiting);
            status.Text = _t.Message.Length > 0 ? _t.Message : _t.State == Transcript.Kind.Files && _t.Items.Count > 1
                ? T($"{Digits($"{work}")} تا داره نوشته می‌شه", $"{work} being written") + (behind > 0 ? T($"، {Digits($"{behind}")} تا توی صفه", $", {behind} waiting") : "") + T(". می‌تونی بری سراغ کارهای دیگه‌ات.", ". You can do other things meanwhile.") : "";
            status.Visibility = Seen(status.Text.Length > 0);
            intro.Visibility = begin.Visibility = tip.Visibility = Seen(!some);
            tools.Visibility = Seen(some);
            if (note != null) note.Visibility = Seen(!some);
            sound.Visibility = Seen(!_t.Busy);
            add.Visibility = Seen(_t.State != Transcript.Kind.Device);
            stop.Visibility = Seen(_t.Busy && work + behind > 1);
            copy.Visibility = save.Visibility = Seen(_t.Items.Count(i => i.Done && i.Final.Length > 0) > 1);
            clear.Visibility = Seen(some && !_t.Busy);
            while (cards.Children.Count > _t.Items.Count) cards.Children.RemoveAt(cards.Children.Count - 1);
            for (var k = 0; k < _t.Items.Count; k++)
            {
                if (cards.Children.Count == k) cards.Children.Add(new Card(this));
                ((Card)cards.Children[k]).Show(_t.Items[k]);
            }
        };
        _update();
    }

    private void Choose()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Filter = $"{T("صدا و ویدیو", "Audio and video")}|*.mp3;*.m4a;*.aac;*.wav;*.wma;*.flac;*.ogg;*.oga;*.opus;*.amr;*.3gp;*.mp4;*.m4v;*.mov;*.mkv;*.webm;*.avi;*.wmv|{T("همهٔ فایل‌ها", "All files")}|*.*" };
        if (d.ShowDialog(this) == true) Give(d.FileNames);
    }

    /// <summary>How much is done, 0..1.</summary>
    private sealed class Bar : Grid
    {
        private readonly Border _done = new() { CornerRadius = new CornerRadius(2) };

        public Bar()
        {
            Height = 4;
            var all = new Border { CornerRadius = new CornerRadius(2) };
            all.SetResourceReference(Border.BackgroundProperty, "Rule");
            _done.SetResourceReference(Border.BackgroundProperty, "On");
            SetColumnSpan(all, 2);
            for (var i = 0; i < 2; i++) ColumnDefinitions.Add(new ColumnDefinition());
            foreach (var v in new[] { all, _done }) Children.Add(v);
        }

        public double At
        {
            set
            {
                Visibility = Seen(value >= 0);
                var x = Math.Clamp(value, 0, 1);
                ColumnDefinitions[0].Width = new GridLength(x, GridUnitType.Star);
                ColumnDefinitions[1].Width = new GridLength(1 - x, GridUnitType.Star);
            }
        }
    }

    /// <summary>One file: how far it is, the last words, and what can be done with it. A click shows all of it.</summary>
    private sealed class Card : Border
    {
        private Transcript.Item _item = null!;
        private readonly TextBlock _name = new() { FontSize = 16, FontWeight = FontWeights.Bold, TextTrimming = TextTrimming.CharacterEllipsis }, _how, _words = new() { FontSize = 15, LineHeight = 25, TextWrapping = TextWrapping.Wrap, MaxHeight = 75, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 8, 0, 0) };
        private readonly Bar _bar = new() { Margin = new Thickness(0, 8, 0, 2) };
        private readonly Button _stop, _open;
        private readonly Button[] _written;
        private readonly WrapPanel _tools = new() { Margin = new Thickness(18, 12, 10, 8) };

        public Card(SettingsWindow w)
        {
            _how = w.Quiet();
            _name.SetResourceReference(TextBlock.ForegroundProperty, "Fg");
            _words.SetResourceReference(TextBlock.ForegroundProperty, "Fg");
            _stop = w.Tool(T("توقف", "Stop"), StopShape, () => w._t.Stop(_item));
            _written =
            [
                w.Tool(T("کپی", "Copy"), CopyShape, () => w.Take(_item.Text)),
                w.Tool(T("ذخیره", "Save"), SaveShape, () => w.Save(Parts([_item]), NameOf(_item))),
                w.Tool(T("ترجمه", "Translate"), TranslateShape, () => w.Full(_item, true)),
            ];
            _tools.Children.Add(_stop);
            foreach (var b in _written) _tools.Children.Add(b);
            _open = new Button { Style = (Style)w.FindResource("Bare"), Tag = "20", Padding = new Thickness(18, 14, 18, 0), HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = new StackPanel { Children = { _name, _how, _bar, _words } } };
            _open.Click += (_, _) => w.Full(_item);
            (BorderThickness, CornerRadius, Margin) = (new Thickness(1), new CornerRadius(20), new Thickness(0, 0, 0, 12));
            SetResourceReference(BorderBrushProperty, "Off");
            Child = new StackPanel { Children = { _open, _tools } };
        }

        public void Show(Transcript.Item i)
        {
            _item = i;
            if (_name.Text != i.Name) { _name.Text = i.Name; Turn(_name, i.Name); AutomationProperties.SetName(_open, i.Name); }
            _how.Text = i.Translated is { Working: true } ? T("دارم ترجمه می‌کنم…", "Translating…") : How(i) is { Length: > 0 } h ? h : i.Translated is { Done: true } ? T("نوشته و ترجمه شد", "Written and translated") : T("نوشته شد", "Written");
            _bar.At = i.Done ? -1 : i.Progress;
            // the end of it while it grows, and then how it begins
            var some = i.Final + i.Partial;
            var t = Typist.Plain(i.Done ? some[..Math.Min(400, some.Length)] : some[Math.Max(0, some.Length - 400)..]).Replace('\n', ' ');
            if (!i.Done && t.Length > 130) { t = t[^130..]; t = "…" + t[(t.IndexOf(' ') + 1)..]; }
            if (_words.Text != t) { _words.Text = t; Turn(_words, t); }
            _words.Visibility = Seen(t.Length > 0);
            _stop.Visibility = Seen(i.Step is Transcript.Step.Waiting or Transcript.Step.Working);
            foreach (var b in _written) b.Visibility = Seen(i.Done && t.Length > 0);
        }
    }

    // ------------------------------------------------------------------ one in full

    private void TranslateOne()
    {
        var t = _one != null ? _one.Translated ??= new Translated(_one.Text) : _others ??= new Translated(_past!.Text);
        t.Start(() => { if (MorePage.IsVisible) Follow(); });
    }

    /// <summary>Of the text said before.</summary>
    private Translated? _others;

    private void Whole()
    {
        if (_one == null) _past ??= Core.History.Read().FirstOrDefault() ?? new(DateTime.Now, "");
        var (one, past) = (_one, _past);
        _others = past is { Translation.Length: > 0 } ? new Translated(past.Text, past.Translation) : null;
        Translated? Other() => one != null ? one.Translated : _others;
        string All() => one?.Text ?? past!.Text;
        IReadOnlyList<Papers.Part> Both() => Parts("", All(), Other());
        var name = one != null ? NameOf(one) : Dated(past!.Time);

        var status = Quiet(15);
        status.Margin = new Thickness(0, 0, 0, 12);
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        var bar = new Bar { Margin = new Thickness(0, 0, 0, 16) };
        var talk = new TalkButton { Height = 64, Voice = _t.Voice, State = TalkState.Recording, Margin = new Thickness(0, 0, 0, 16) };
        talk.SetResourceReference(TalkButton.FillProperty, "Pill");
        talk.Click += (_, _) => { if (one != null) _t.Stop(one); };
        var stop = Tool(T("توقف", "Stop"), StopShape, () => { if (one != null) _t.Stop(one); });
        var translate = Tool(T("ترجمه", "Translate"), TranslateShape, TranslateOne);
        var copyOther = Tool(T("کپی ترجمه", "Copy translation"), CopyShape, () => Take(Other()!.Translation));
        var tools = new WrapPanel
        {
            Margin = new Thickness(0, 0, 0, 10),
            Children = { Tool(T("کپی", "Copy"), CopyShape, () => Take(All())), translate, copyOther, Tool("Word", PageShape, () => Keep(Both(), name, "docx")), Tool("PDF", PageShape, () => Keep(Both(), name, "pdf")) },
        };
        var caution = Quiet();
        caution.Text = T("ترجمه ممکنه اشتباه داشته باشه؛ جاهای مهم رو با متن اصلی مقایسه کن.", "Translations can contain mistakes: compare what matters with the original.");
        caution.Margin = new Thickness(0, 0, 0, 14);
        var body = new StackPanel();
        foreach (var v in new UIElement[] { status, bar, talk, stop, tools, caution, body }) Rows.Children.Add(v);

        _update = () =>
        {
            var t = Other();
            var live = one is { Done: false };
            var text = All();
            status.Text = t is { Working: true } ? T("دارم ترجمه می‌کنم… ", "Translating… ") + Percent((double)t.To.Count / t.From.Count)
                : t is { Failed: true } ? T("نتونستم ترجمه‌اش کنم. دوباره امتحان کن.", "I could not translate it. Try again.") : one is { Doubts.Count: > 0, Done: true } ? How(one) + T(". بزن روی کلمهٔ رنگی و درستش رو انتخاب کن.", ". Click a coloured word and choose the right one.") : one != null ? How(one) : "";
            status.Visibility = Seen(status.Text.Length > 0);
            bar.At = t is { Working: true } ? (double)t.To.Count / t.From.Count : live ? one!.Progress : -1;
            talk.Visibility = Seen(live && one!.Path.Length == 0);
            if (one is { Step: Transcript.Step.Stopping }) talk.State = TalkState.Finishing;
            stop.Visibility = Seen(live && one!.Path.Length > 0 && one.Step != Transcript.Step.Stopping);
            tools.Visibility = Seen(!live && text.Length > 0);
            translate.Visibility = Seen(t is null or { Failed: true });
            copyOther.Visibility = Seen(t is { Done: true });
            caution.Visibility = Seen(t is { To.Count: > 0 });
            var atEnd = MorePage.ScrollableHeight - MorePage.VerticalOffset < 80;
            var whole = live ? Typist.Plain(one!.Final + one.Partial) : text;
            Write(body, text, whole.Length > text.Length ? whole[text.Length..] : "", t?.To ?? [], live || one == null ? [] : one.Doubts);
            if (atEnd && live) MorePage.ScrollToEnd();
        };
        _update();
    }

    /// <summary>A text, and its translation if there is one.</summary>
    private static IReadOnlyList<Papers.Part> Parts(string title, string text, Translated? t) =>
        [new(title, text), .. t is { Done: true } ? new Papers.Part[] { new(title.Length > 0 ? T("ترجمهٔ ", "Translation of ") + title : T("ترجمه", "Translation"), t.Translation) } : []];

    /// <summary>The names go along when there are several.</summary>
    private static IReadOnlyList<Papers.Part> Parts(List<Transcript.Item> all) => [.. all.SelectMany(i => Parts(all.Count > 1 ? i.Name : "", i.Text, i.Translated))];

    private static string Whole(IReadOnlyList<Papers.Part> parts) => parts.Count == 1 ? parts[0].Text : string.Join("\n\n", parts.Select(p => p.Title + "\n" + p.Text));

    private static string NameOf(Transcript.Item i) => i.Path.Length > 0 ? System.IO.Path.GetFileNameWithoutExtension(i.Path) : Dated(DateTime.Now);

    private void Save(IReadOnlyList<Papers.Part> parts, string name) => Ask(T("ذخیره", "Save"), ["Word", "PDF"], -1, k =>
    {
        Dispatcher.BeginInvoke(() => Keep(parts, name, k == 0 ? "docx" : "pdf"));
        return null;
    });

    /// <summary>A translation beside its green line.</summary>
    private static Border Translation(string t)
    {
        var text = new TextBlock { Text = t, FontSize = 16.5, LineHeight = 29, TextWrapping = TextWrapping.Wrap };
        text.SetResourceReference(TextBlock.ForegroundProperty, "Fg");
        var b = new Border { BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(13, 0, 0, 0), Child = text, FlowDirection = Papers.IsPersian(t) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight };
        b.SetResourceReference(Border.BorderBrushProperty, "On");
        return b;
    }

    /// <summary>The translation of a short text, under it.</summary>
    private void Below(StackPanel to, Translated? t)
    {
        to.Children.Clear();
        if (t == null) return;
        if (t.To.Count > 0) to.Children.Add(Translation(t.Translation));
        var how = Quiet();
        how.Text = t.Failed ? T("نتونستم ترجمه‌اش کنم. دوباره امتحان کن.", "I could not translate it. Try again.") : t.Done ? T("ترجمه‌ست؛ ممکنه اشتباه داشته باشه.", "A translation; it may contain mistakes.") : T("دارم ترجمه می‌کنم…", "Translating…");
        how.VerticalAlignment = VerticalAlignment.Center;
        AutomationProperties.SetLiveSetting(how, AutomationLiveSetting.Polite);
        var line = new DockPanel { MinHeight = 44, Margin = new Thickness(0, 4, 0, 4) };
        if (t.Done)
        {
            var copy = Tool(T("کپی ترجمه", "Copy translation"), CopyShape, () => Take(t.Translation));
            copy.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(copy, Dock.Right);
            line.Children.Add(copy);
        }
        line.Children.Add(how);
        to.Children.Add(line);
    }

    private static Visibility Seen(bool v) => v ? Visibility.Visible : Visibility.Collapsed;

    private static void Turn(TextBlock v, string text)
    {
        v.FlowDirection = Papers.IsPersian(text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        v.TextAlignment = v.FlowDirection == Flow ? TextAlignment.Left : TextAlignment.Right;
    }

    private Button Tool(string name, string shape, Action act)
    {
        var icon = new System.Windows.Shapes.Path { Data = Geometry.Parse(shape), Width = shape == StopShape ? 24 : 20, Height = shape == StopShape ? 24 : 20, StrokeThickness = 1.7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, FlowDirection = FlowDirection.LeftToRight, Margin = new Thickness(0, 0, 8, 0) };
        icon.SetResourceReference(shape == StopShape ? Shape.FillProperty : Shape.StrokeProperty, "Fg");
        var b = new Button { Style = (Style)FindResource("Outlined"), Margin = new Thickness(0, 0, 8, 8), MinWidth = 112, Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { icon, new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center } } } };
        AutomationProperties.SetName(b, name);
        b.Click += (_, _) => act();
        return b;
    }

    /// <summary>One block for each paragraph (long texts stay light), with its translation under it.</summary>
    private void Write(StackPanel to, string final, string partial, List<string> other, List<Doubt> doubts)
    {
        var all = Papers.Paragraphs(final);
        if (all.Count == 0 && partial.Trim().Length > 0) all.Add("");
        var places = Doubt.Of(final, all, doubts);
        var there = to.Children;
        while (there.Count > all.Count) there.RemoveAt(there.Count - 1);
        for (var i = 0; i < all.Count; i++)
        {
            if (there.Count == i)
            {
                var n = new TextBlock { FontSize = 17, LineHeight = 31, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) };
                n.SetResourceReference(TextBlock.ForegroundProperty, "Fg");
                there.Add(new StackPanel { Children = { n } });
            }
            var both = (StackPanel)there[i];
            var v = (TextBlock)both.Children[0];
            var more = i == all.Count - 1 ? partial : "";
            // sentence by sentence, by the floating button: not in the same paragraphs
            var its = other.Count <= all.Count ? i < other.Count ? other[i] : "" : i == all.Count - 1 ? string.Join('\n', other) : "";
            if (!Equals(both.Tag, its))
            {
                both.Tag = its;
                if (both.Children.Count > 1) both.Children.RemoveAt(1);
                if (its.Length > 0) { var b = Translation(its); b.Margin = new Thickness(0, 0, 0, 20); both.Children.Add(b); }
            }
            var tag = all[i] + "\n" + more + string.Concat(places[i].Select(p => $"\n{p.At} {p.Doubt}"));
            if (Equals(v.Tag, tag)) continue;
            v.Tag = tag;
            v.Inlines.Clear();
            var at = 0;
            foreach (var (from, d) in places[i])
            {
                v.Inlines.Add(new Run(all[i][at..from]));
                at = from + d.End - d.Start;
                v.Inlines.Add(Doubtful(all[i][from..at], d));
            }
            v.Inlines.Add(new Run(all[i][at..]));
            if (more.Length > 0)
            {
                var c = ((SolidColorBrush)FindResource("Fg")).Color;
                v.Inlines.Add(new Run(more) { Foreground = Line.Frozen(Color.FromArgb(0x8C, c.R, c.G, c.B)) });
            }
            Turn(v, all[i] + more);
        }
    }

    // ------------------------------------------------------------------ doubtful words

    private Hyperlink Doubtful(string word, Doubt d)
    {
        var h = new Hyperlink(new Run(word)) { FocusVisualStyle = null };
        h.SetResourceReference(TextElement.ForegroundProperty, "Doubt");
        // a dotted line too: not everybody sees the colour
        h.TextDecorations = [new TextDecoration(TextDecorationLocation.Underline, new Pen((Brush)FindResource("Doubt"), 1.8) { DashStyle = new DashStyle([0, 2.2], 0), DashCap = PenLineCap.Round }, 5, TextDecorationUnit.Pixel, TextDecorationUnit.Pixel)];
        AutomationProperties.SetName(h, word + T("، کلمهٔ مشکوک", ", doubtful"));
        h.Click += (_, _) => AskAbout(d);
        // with the keyboard
        h.GotKeyboardFocus += (_, _) => { if (InputManager.Current.MostRecentInputDevice is KeyboardDevice) h.SetResourceReference(TextElement.BackgroundProperty, "Rule"); };
        h.LostKeyboardFocus += (_, _) => h.Background = null;
        return h;
    }

    /// <summary>What stands there, and what the other model heard: neither is said to be the right one.</summary>
    internal void AskAbout(Doubt d)
    {
        if (_one is not { } i || !i.Doubts.Contains(d)) return;
        var word = i.Text[d.Start..d.End];
        SheetTitle.Text = T("کدوم درسته؟", "Which one is right?");
        SheetError.Visibility = Visibility.Collapsed;
        Choices.Children.Clear();
        Choices.Children.Add(Around(i.Text, d));
        foreach (var (w, what) in new[] { (word, T("همین که نوشته شده", "As it is written")), (d.Other, T("حدس دوم", "Second guess")) })
        {
            var said = new TextBlock { Text = w, FontSize = 21, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
            var how = Quiet(15);
            (how.Text, how.VerticalAlignment, how.Margin) = (what, VerticalAlignment.Center, new Thickness(12, 0, 0, 0));
            DockPanel.SetDock(how, Dock.Right);
            var b = new Button { Style = (Style)FindResource("Bare"), Padding = new Thickness(0, 14, 0, 14), HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = new DockPanel { Children = { how, said } } };
            AutomationProperties.SetName(b, w + T("، ", ", ") + what);
            b.Click += (_, _) => Decide(i, d, w);
            var line = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Child = b };
            line.SetResourceReference(Border.BorderBrushProperty, "Rule");
            Choices.Children.Add(line);
        }
        Choices.Children.Add(Plain("writing", T("خودم می‌نویسم", "I'll write it"), () => Own(i, d, word)));
        Lift(1);
        ((Border)Choices.Children[1]).Child.Focus();
    }

    /// <summary>The words before and after it.</summary>
    private TextBlock Around(string t, Doubt d)
    {
        var from = d.Start <= 40 ? 0 : t.LastIndexOf(' ', d.Start - 40) + 1;
        var to = d.End + 40 >= t.Length ? -1 : t.IndexOf(' ', d.End + 40);
        if (to < 0) to = t.Length;
        string One(string s) => s.Replace('\n', ' ');
        var v = Quiet(15);
        var its = new Run(t[d.Start..d.End]);
        its.SetResourceReference(TextElement.ForegroundProperty, "Doubt");
        v.Inlines.Add(new Run((from > 0 ? "…" : "") + One(t[from..d.Start])));
        v.Inlines.Add(its);
        v.Inlines.Add(new Run(One(t[d.End..to]) + (to < t.Length ? "…" : "")));
        v.Margin = new Thickness(0, 0, 0, 12);
        Turn(v, t[from..to]);
        return v;
    }

    internal void Own(Transcript.Item i, Doubt d, string word)
    {
        SheetTitle.Text = T("درستش رو بنویس", "Write it as it should be");
        Choices.Children.Clear();
        var box = new TextBox { Text = word, FlowDirection = Papers.IsPersian(word) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(box, T("درستش", "The right words"));
        void Put() { if (string.Join(' ', box.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) is { Length: > 0 } w) Decide(i, d, w); }
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) Put(); };
        var go = new Button { Style = (Style)FindResource("Go"), Content = T("بذار جاش", "Put it in"), Margin = new Thickness(0, 8, 0, 8) };
        go.Click += (_, _) => Put();
        foreach (var v in new UIElement[] { Around(i.Text, d), box, go }) Choices.Children.Add(v);
        box.Focus();
        box.SelectAll();
    }

    private void Decide(Transcript.Item i, Doubt d, string word)
    {
        CloseSheet();
        if (!i.Doubts.Contains(d)) return;
        var same = i.Text[d.Start..d.End] == word;
        var back = _t.Settle(i, d, word);
        if (!same) Offer(T("عوض شد", "Changed"), back);
    }

    private void Take(string text)
    {
        try { Clipboard.SetText(Typist.Lines(text)); Offer(T("کپی شد", "Copied")); }
        catch (System.Runtime.InteropServices.COMException) { Offer(T("کپی نشد. دوباره بزن.", "Not copied. Try again.")); }
    }

    private static string Dated(DateTime t)
    {
        var c = new PersianCalendar();
        return T("متن", "Text") + " " + (En ? t.ToString("yyyy-MM-dd HH.mm", CultureInfo.InvariantCulture) : $"{c.GetYear(t)}-{c.GetMonth(t):00}-{c.GetDayOfMonth(t):00} {t.Hour:00}.{t.Minute:00}");
    }

    private void Keep(IReadOnlyList<Papers.Part> parts, string name, string kind)
    {
        if (parts.Count == 0) return;
        var d = new Microsoft.Win32.SaveFileDialog { FileName = $"{name}.{kind}", DefaultExt = kind, Filter = kind == "pdf" ? "PDF|*.pdf" : "Word|*.docx" };
        if (d.ShowDialog(this) != true) return;
        try
        {
            using (var f = File.Create(d.FileName)) if (kind == "pdf") Papers.Pdf(parts, f); else Papers.Word(parts, f);
            Offer(T("ذخیره شد", "Saved"), () => System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{d.FileName}\""), T("نشونم بده", "Show"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { App.Log(e); Offer(T("ذخیره نشد. شاید فایل توی یه برنامهٔ دیگه بازه.", "Not saved. The file may be open in another app.")); }
    }
}
