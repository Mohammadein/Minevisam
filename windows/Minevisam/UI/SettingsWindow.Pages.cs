using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using static Minevisam.UI.Lang;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>What is set once: a short list, and behind it a page for each subject. And what was said before.</summary>
public partial class SettingsWindow
{
    internal enum Page { All, Speech, Button, Menu, Phrases, Writing, Apps, History, Text, Help, Topic, Sound }

    private Page _page;
    private int _most = 30;

    internal void ShowMore(bool on)
    {
        if (on) Open(Page.All); else { Turn(MorePage, Home); More.Focus(); }
    }

    private void GoBack()
    {
        switch (_page)
        {
            case Page.All: ShowMore(false); break;
            case Page.History: Turn(MorePage, Home); Before.Focus(); break;
            case Page.Sound: Turn(MorePage, Home); FromSound.Focus(); break;
            case Page.Text: Open(_one != null ? Page.Sound : Page.History); break;
            case Page.Apps: Open(Page.Button); break;
            case Page.Help: Turn(MorePage, Home); HelpRow.Focus(); break;
            case Page.Topic: Open(Page.Help); break;
            default: Open(Page.All); break;
        }
    }

    internal void Open(Page p)
    {
        _page = p;
        _most = 30;
        Fill();
        Turn(Home, MorePage);
        MorePage.ScrollToTop();
        MoreBack.Focus();
    }

    private void Fill()
    {
        Rows.Children.Clear();
        _top = null;
        MoreTitle.Text = _page switch
        {
            Page.Speech => T("گفتار", "Speech"),
            Page.Button => T("دکمهٔ شناور", "Floating button"),
            Page.Menu => T("منوی دکمهٔ شناور", "Menu of the floating button"),
            Page.Phrases => T("عبارت‌های پرکاربرد", "Phrases I use a lot"),
            Page.Help => T("راهنما", "Help"),
            Page.Topic => _topic.Title,
            Page.Writing => T("نوشتن", "Writing"),
            Page.Apps => T("توی این برنامه‌ها نباشه", "Hide in these apps"),
            Page.Sound => T("صدا و فایل به متن", "Sound and files to text"),
            Page.Text when _one != null => _one.Name,
            Page.Text => When((_past ??= Core.History.Read().FirstOrDefault() ?? new(DateTime.Now, "")).Time),
            Page.History => T("سابقهٔ گفته‌ها", "What I said"),
            _ => T("تنظیمات", "Settings"),
        };
        switch (_page)
        {
            case Page.Speech: Speech(); break;
            case Page.Button: Floating(); break;
            case Page.Menu: Around(); break;
            case Page.Writing: Writing(); break;
            case Page.Phrases: Often(); break;
            case Page.Help: Topics(); break;
            case Page.Topic: OneTopic(); break;
            case Page.Apps: Apps(); break;
            case Page.History: Past(); break;
            case Page.Text: Whole(); break;
            case Page.Sound: Sounds(); break;
            default: All(); break;
        }
    }

    // ------------------------------------------------------------------ rows

    /// <param name="icon">Of design/icons; "": none.</param>
    private void Go(string icon, string name, Action act, string value = "")
    {
        var b = new Button { Style = (Style)FindResource("Row"), Content = name, Tag = value };
        Glyph.SetKind(b, icon);
        b.Click += (_, _) => act();
        Rows.Children.Add(b);
    }

    private void Flag(string icon, string name, bool on, Action<bool> set)
    {
        var c = new CheckBox { Content = name, IsChecked = on };
        Glyph.SetKind(c, icon);
        c.Click += (_, _) => { set(c.IsChecked == true); Save(); };
        Rows.Children.Add(c);
    }

    private void Pick<V>(string icon, string name, (V Value, string Name)[] all, V now, Action<V> set)
    {
        var i = Array.FindIndex(all, a => Equals(a.Value, now));
        Go(icon, name, () => Ask(name, all.Select(a => a.Name).ToArray(), i, k =>
        {
            set(all[k].Value);
            Dispatcher.BeginInvoke(Fill);
            return null;
        }), i < 0 ? "" : all[i].Name);
    }

    /// <summary>Explains the row above it.</summary>
    private void Note(string text)
    {
        var t = new TextBlock { Text = text, FontSize = 14, LineHeight = 23, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) };
        t.SetResourceReference(TextBlock.ForegroundProperty, "Mut");
        Rows.Children.Add(t);
    }

    // ------------------------------------------------------------------ pages

    private void All()
    {
        Pick("language", T("زبان برنامه", "App language"), AppLanguages, En ? "en" : "fa", v =>
        {
            if (_s.AppLanguage == v) return;
            _s.AppLanguage = v;
            Dispatcher.BeginInvoke(_translate);
        });
        Pick("look", T("ظاهر", "Appearance"), [("", T("مثل ویندوز", "As Windows")), ("light", T("روشن", "Light")), ("dark", T("تیره", "Dark"))], _s.Theme, v => _s.Theme = v);
        Flag("animation", T("انیمیشن‌های میکروفون", "Microphone animations"), _s.Greets, v => _s.Greets = v);
        Note(T("میکروفون گاهی دست تکون می‌ده، خمیازه می‌کشه یا می‌رقصه. اگه حواست رو پرت می‌کنه، خاموشش کن.", "Now and then the microphone waves, yawns or dances. Turn it off if it distracts you."));
        Go("speech", T("گفتار", "Speech"), () => Open(Page.Speech));
        Go("button", T("دکمهٔ شناور", "Floating button"), () => Open(Page.Button));
        Go("menu", T("منوی دکمهٔ شناور", "Menu of the floating button"), () => Open(Page.Menu));
        Go("phrases", T("عبارت‌های پرکاربرد", "Phrases I use a lot"), () => Open(Page.Phrases));
        Go("writing", T("نوشتن", "Writing"), () => Open(Page.Writing));
        Flag("keep", T("نگه داشتن سابقهٔ گفته‌ها", "Keep a history of what I say"), _s.History, v =>
        {
            _s.History = v;
            if (!v && Core.History.Read().Count > 0) Confirm(T("حرف‌های قبلی هم پاک بشه؟", "Delete what is already kept, too?"), T("همه رو پاک کن", "Delete all"), T("نه، بمونه", "Keep them"), () => Core.History.Write([]));
        });
        Note(T("متن حرف‌هات فقط روی کامپیوتر خودت می‌مونه. صدات رو هم هیچ‌وقت نگه نمی‌دارم.", "The text of what you say stays on this computer only. Your voice is never kept."));
        Flag("start", T("با روشن شدن ویندوز باز بشه", "Start with Windows"), Settings.AutoStart, v => Settings.AutoStart = v);
        Go("play", T("دیدن انیمیشن معرفی", "Watch the opening animation"), () => Web(Help.Intro));
        Note(T("توی مرورگرت باز می‌شه و اینترنت می‌خواد.", "It opens in your browser, and needs the internet."));
        Go("about", T("درباره و مجوزها", "About and licenses"), AboutWindow.Open);
    }

    private void Speech()
    {
        Flag("punctuation", T("علامت‌گذاری خودکار", "Automatic punctuation"), _s.Punctuation, v => _s.Punctuation = v);
        Note(T("نقطه و ویرگول و علامت سؤال رو خودم می‌ذارم.", "Puts full stops, commas and question marks by itself."));
        Flag("newline", T("رفتن به خط بعد با صدا", "Say “new line”"), _s.Lines, v => _s.Lines = v);
        Note(T("بگو «خط جدید» یا «پاراگراف جدید» تا برم خط بعد.", "“New line” or “new paragraph” moves on to the next line. In Persian: «خط\u00A0جدید» and «پاراگراف\u00A0جدید»."));
        Flag("marks", T("گذاشتن علامت‌ها با صدا", "Say the marks"), _s.Marks, v => _s.Marks = v);
        Note(T("بگو «ویرگول» (یا «کاما»)، «نقطه»، «علامت سؤال» یا «علامت تعجب» تا خود علامت رو بذارم.", "“Comma”, “full stop”, “question mark” and “exclamation mark” are written as marks."));
        Pick("digits", T("شکل عددها", "Digits"), [("", T("خودکار", "Automatic")), ("fa", "۱۲۳"), ("latin", "123")], _s.Digits, v => _s.Digits = v);
        Pick("timer", T("اگه ساکت بودی، خاموش بشه بعد از", "Turn off after silence"), [(10, T("۱۰ ثانیه", "10 seconds")), (30, T("۳۰ ثانیه", "30 seconds")), (60, T("۱ دقیقه", "1 minute")), (300, T("۵ دقیقه", "5 minutes"))], _s.StopAfterSilence, v => _s.StopAfterSilence = v);
        Flag("saving", T("کم‌مصرف", "Save power"), _s.Saving, v => _s.Saving = v);
        Note(T("کار کمتری از کامپیوتر می‌کشه، ولی متن یه کم دیرتر از حرفت میاد. برای لپ‌تاپی که روی باتریه خوبه.", "Less work for the computer, but the text follows your voice a little later. Good for a laptop on battery."));
        Flag("model", T("مدل مخصوص فارسی", "Persian-only model"), _s.Accurate, v => _s.Accurate = v);
        Note(T("مدل عادی هم فارسی بلده هم انگلیسی، و بیشتر وقت‌ها همون خوبه. این یکی فقط فارسی بلده. توی آزمایش ما یه کم کمتر اشتباه می‌کرد، برای همین فایل‌های فارسی همیشه با این نوشته می‌شن. این تنظیم برای وقتیه که خودت حرف می‌زنی: اگه خوب نوشته نمی‌شه، روشنش کن ببین بهتر می‌شه یا نه. وقتی انگلیسی حرف می‌زنی، همیشه مدل عادی کار می‌کنه.",
            "The normal model knows both Persian and English, and is right for most uses. This one knows only Persian. In our test it made slightly fewer mistakes, so files in Persian always use it. This setting is for when you speak yourself: if that is not written well, turn it on and compare. While the speech language is English, the normal model is always used."));
    }

    private void Floating()
    {
        Flag("translate", T("ترجمه با دکمهٔ شناور", "Translate with the floating button"), _s.Translate, v => _s.Translate = v);
        Note(T("فارسی حرف بزن، انگلیسیش نوشته می‌شه؛ انگلیسی حرف بزنی، فارسیش. هر جمله که تموم شد می‌نویسمش. تا وقتی روشنه، روی دکمه FA→EN یا EN→FA می‌بینی. حرف خودت هم توی سابقه می‌مونه. ترجمه ممکنه اشتباه داشته باشه، قبل از فرستادن یه نگاه بهش بنداز.",
            "Speak Persian, and it is written in English; speak English, and it is written in Persian, each sentence once it is complete. While this is on, the button shows FA→EN or EN→FA. Your own words stay in the history. Translations can contain mistakes: have a look before you send them."));
        Pick("show", T("کی دیده بشه", "When to show it"), [(false, T("موقع نوشتن", "While writing")), (true, T("همیشه", "Always"))], _s.AlwaysShow, v => _s.AlwaysShow = v);
        Pick("shape", T("شکل دکمه", "Shape"), [(false, T("دایره", "Circle")), (true, T("خط کوچیک", "Small line"))], _s.Slim, v => _s.Slim = v);
        if (_s.Slim) Flag("line", T("انیمیشن خط", "Animation of the line"), _s.SlimMoves, v => _s.SlimMoves = v);
        else Note(T("«خط کوچیک» جای کمتری می‌گیره. موس رو ببری روش بزرگ‌تر می‌شه، و مثل دایره کار می‌کنه.", "The small line takes less room. It grows under the mouse, and works like the circle."));
        Pick("size", T("اندازه", "Size"), [(0.85, T("کوچیک", "Small")), (1.0, T("معمولی", "Normal")), (1.25, T("بزرگ", "Large"))], _s.Scale, v => _s.Scale = v);
        Pick("opacity", T("پررنگی دکمه", "Opacity"), [(1.0, T("کامل", "Full")), (0.75, T("یه کم شفاف", "Slightly see-through")), (0.5, T("شفاف", "See-through"))], _s.Opacity, v => _s.Opacity = v);
        Go("hide", T("توی این برنامه‌ها نباشه", "Hide in these apps"), () => Open(Page.Apps), _s.HiddenApps.Count == 0 ? T("هیچ‌کدام", "None") : Digits(_s.HiddenApps.Count.ToString()));
        Note(T("راه سریع‌تر: توی همون برنامه روی دکمه راست‌کلیک کن و «توی این برنامه نباشه» رو بزن. میان‌بر هنوز کار می‌کنه.", "Quicker: right-click the button while in that app, and choose “Hide in this app”. The shortcut still works there."));
    }

    /// <summary>Stays in sight while the rows under it are scrolled.</summary>
    private Grid? _top;

    /// <summary>What opens around the button when it is held, with its picture above the switches.</summary>
    private void Around()
    {
        var shape = new MenuShape(_s) { HorizontalAlignment = HorizontalAlignment.Center };
        var says = new TextBlock { FontSize = 14, LineHeight = 23, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        says.SetResourceReference(TextBlock.ForegroundProperty, "Mut");
        void Tell() => says.Text = _s.Menu ? T("دکمه رو که نگه داری، منو این شکلی باز می‌شه.", "Hold the button, and the menu opens like this.") : T("همه رو خاموش کردی. دکمه رو نگه داری، چیزی باز نمی‌شه.", "All of them are off: nothing opens when you hold the button.");
        Tell();
        var card = new Border { CornerRadius = new CornerRadius(20), Padding = new Thickness(16, 6, 16, 12), Margin = new Thickness(0, 0, 0, 14), Child = new StackPanel { Children = { shape, says } } };
        card.SetResourceReference(Border.BackgroundProperty, "Rule");
        _top = new Grid { Children = { card }, RenderTransform = new TranslateTransform() };
        _top.SetResourceReference(Panel.BackgroundProperty, "Bg");
        Panel.SetZIndex(_top, 1);
        Rows.Children.Add(_top);
        void Part(string icon, string name, bool on, Action<bool> set) => Flag(icon, name, on, v => { set(v); shape.Changed(); Tell(); });
        Part("copy", T("کپی متن", "Copy the text"), _s.MenuCopy, v => _s.MenuCopy = v);
        Part("again", T("دوباره نوشتن آخرین متن", "Write the last text again"), _s.MenuAgain, v => _s.MenuAgain = v);
        Note(T("آخرین چیزی که گفتی، همون‌جا که داری می‌نویسی دوباره نوشته می‌شه.", "What you said last is written once more, where you are writing now."));
        Part("phrases", T("عبارت‌های پرکاربرد", "Phrases I use a lot"), _s.MenuPhrases, v => _s.MenuPhrases = v);
        Part("speech", T("تغییر زبان گفتار", "Switch the speech language"), _s.MenuLanguage, v => _s.MenuLanguage = v);
        Part("translate", T("ترجمهٔ متن", "Translate the text"), _s.MenuTranslate, v => _s.MenuTranslate = v);
        Part("share", T("اشتراک‌گذاری متن", "Share the text"), _s.MenuShare, v => _s.MenuShare = v);
        Note(T("کپی، ترجمه و اشتراک‌گذاری با متنی کار می‌کنن که توی کادر نوشته شده.", "Copy, translate and share work with the text that is in the field."));
    }

    /// <summary>Tests: so many of the menu are off, from the last one on.</summary>
    internal void Turn(int off)
    {
        var all = Rows.Children.OfType<CheckBox>().ToList();
        for (var i = 0; i < all.Count; i++) if (all[i].IsChecked != i < all.Count - off) { all[i].IsChecked = i < all.Count - off; all[i].RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); }
    }

    private void Scrolled()
    {
        if (_top?.RenderTransform is not TranslateTransform at) return;
        var from = _top.TranslatePoint(new Point(0, -at.Y), (UIElement)MorePage.Content).Y;
        at.Y = MorePage.ViewportHeight > _top.ActualHeight * 1.7 ? Math.Max(0, MorePage.VerticalOffset - from) : 0;
    }

    private void Writing()
    {
        Flag("live", T("هم‌زمان با حرف زدن بنویسه", "While I speak"), _s.LiveTyping, v => _s.LiveTyping = v);
        Note(T("کلمه‌ها همون موقع میان و شاید یه کم عوض بشن. اگه خاموش باشه، هر جمله وقتی تموم شد نوشته می‌شه.", "Words appear at once, and may still change a little. When off, each sentence is written once it is complete."));
        Flag("doubt", T("نشون دادن کلمه‌های مشکوک", "Show doubtful words"), _s.LiveDoubts, v => _s.LiveDoubts = v);
        Note(T("حرفت که تموم شد، یه بار دیگه هم گوشش می‌دم. اگه به کلمه‌ای شک کنم، زیرش یه خط زرد می‌کشم؛ بزن روش تا پیشنهادم رو ببینی. اگه نزنی، خودش می‌ره. فقط برای فارسیه و متنت رو معطل نمی‌کنه.", "When you have finished, I listen to it once more. Words I am not sure of get a thin yellow line. Click one to see what else it could be; else the line goes away by itself. For Persian only; your text does not wait for it."));
        Flag("music", T("قطع شدن آهنگ موقع حرف زدن", "Pause music"), _s.Hush, v => _s.Hush = v);
        Note(T("تا وقتی حرف می‌زنی آهنگ یا ویدیو وایمیسته، بعدش خودش ادامه پیدا می‌کنه.", "Music or a video stops while you speak, and goes on afterwards."));
    }

    private void Often()
    {
        Note(T("چیزهایی رو که زیاد می‌گی اینجا بنویس، تا ۵ تا. بعد دکمهٔ شناور رو نگه دار، ستاره رو بزن و یکی رو انتخاب کن؛ همون‌جا که داری می‌نویسی میاد.", "Write what you say often here, up to 5. Then hold the floating button, click the star and choose one; it is written where you are."));
        var all = _s.AllPhrases;
        string[] examples = [T("سلام، چطوری؟ خوبی؟", "Hi, how are you?"), T("چند دقیقه دیگه بهت زنگ می‌زنم.", "I'll call you back in a minute."), "", "", ""];
        for (var i = 0; i < all.Length; i++)
        {
            var k = i;
            var n = Digits($"{i + 1}");
            var number = new TextBlock { Text = n, Width = 24, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            number.SetResourceReference(TextBlock.ForegroundProperty, "Mut");
            var field = new TextBox { Text = all[i], Tag = examples[i], TextWrapping = TextWrapping.Wrap, Height = double.NaN, MinHeight = 48, MaxHeight = 96, Padding = new Thickness(0, 9, 0, 9), VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
            void Way() => field.FlowDirection = field.Text.Length == 0 ? Flow : IsPersian(field.Text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            Way();
            AutomationProperties.SetName(field, T("عبارت ", "Phrase ") + n);
            field.TextChanged += (_, _) => { Way(); all[k] = field.Text.Trim(); _s.AllPhrases = all; _s.Save(); };
            Rows.Children.Add(new DockPanel { Margin = new Thickness(0, 0, 0, 10), Children = { number, field } });
        }
        Note(T("از «سابقهٔ گفته‌ها» هم می‌تونی با زدن ستاره، یه گفته رو بیاری اینجا.", "In “What I said”, the star brings something you said here, too."));
    }

    /// <summary>Makes it one of the phrases of the button, or takes it back from them.</summary>
    private void Star(string t)
    {
        var was = _s.AllPhrases;
        void Put(int i, string now, string said)
        {
            var all = was.ToArray();
            all[i] = now;
            _s.AllPhrases = all;
            _s.Save();
            Dispatcher.BeginInvoke(Fill);
            Offer(said, () => { _s.AllPhrases = was; _s.Save(); if (_page == Page.History) Fill(); });
        }
        int at = Array.IndexOf(was, t), free = Array.IndexOf(was, "");
        var added = T("شد عبارت پرکاربرد", "Added to your phrases");
        if (at >= 0) Put(at, "", T("از عبارت‌های پرکاربرد برداشته شد", "Removed from your phrases"));
        else if (free >= 0) Put(free, t, added);
        else Ask(T("هر ۵ تا جا پره. جای کدوم بذارمش؟", "All 5 places are taken. Which one should it replace?"), [.. was.Select(p => p.ReplaceLineEndings(" ") is { Length: > 45 } p2 ? p2[..45] + "…" : p.ReplaceLineEndings(" "))], -1, i => { Put(i, t, added); return null; });
    }

    // ------------------------------------------------------------------ help

    private Help _topic = new("", "", []);

    private void Topics()
    {
        void Some(bool first) { foreach (var t in Help.All.Where(t => t.First == first)) Go(t.Icon, t.Title, () => { _topic = t; Open(Page.Topic); }); }
        Rows.Children.Add(MenuPicture(T("مهم‌ترینش همین دکمه‌ست: بزن روش و حرف بزن. نگهش دار تا منوی دورش باز بشه.", "The button matters most: click it and speak. Hold it, and the menu around it opens.")));
        Some(true);
        Note("");
        Note(T("بقیهٔ کارهایی که بلدم", "What else I can do"));
        Some(false);
        // also for videos that are newer than this app
        Go("play", T("ویدیوهای راهنما توی سایت", "Help videos on the website"), () => Web(Help.Site));
    }

    internal void Topic(string id) { _topic = Help.All.First(t => t.Id == id); Open(Page.Topic); }

    private void OneTopic()
    {
        foreach (var p in _topic.Paragraphs) Rows.Children.Add(new TextBlock { Text = p, FontSize = 16, LineHeight = 28, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        Rows.Children.Add(Plain("play", T("ویدیوش رو ببین", "Watch the video"), () => Web(_topic.Address)));
        Note("");
        Note(T("ویدیوها توی سایت باز می‌شن و برای دیدنشون اینترنت لازمه.", "The videos open on the website, and need the internet."));
    }

    /// <summary>To somebody new, once.</summary>
    internal void OfferHelp()
    {
        if (Home.IsVisible && Home.IsEnabled && Talk.State == TalkState.Idle)
        {
            Ask(T("همه‌چیز توی دکمهٔ شناوره", "It is all in the floating button"),
                (T("ویدیوی معرفی رو ببین", "Watch the video"), "Go", () => Web(Help.Intro)),
                (T("راهنما رو نشونم بده", "Show me the help"), "Outlined", () => Open(Page.Help)),
                (T("بعداً", "Later"), "Outlined", () => { }));
            Choices.Children.Insert(0, MenuPicture(T("بزن روش و حرف بزن؛ همون‌جا می‌نویسم. نگهش دار تا منوی دورش باز بشه.", "Click it and speak: it writes right there. Hold it, and the menu around it opens.")));
            var web = new TextBlock { Text = T("ویدیو توی سایت باز می‌شه و اینترنت می‌خواد.", "The video opens on the website, and needs the internet."), FontSize = 13.5, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
            web.SetResourceReference(TextBlock.ForegroundProperty, "Mut");
            Choices.Children.Insert(2, web);
            Lift(1);
        }
    }

    private void Web(string address) { if (!App.Browse(address)) Offer(T("مرورگر باز نشد.", "The browser did not open.")); }

    /// <summary>The button with its menu open, as the settings have it, and what to do with it.</summary>
    private Border MenuPicture(string text)
    {
        var says = new TextBlock { Text = text, FontSize = 15, LineHeight = 25, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        var card = new Border { CornerRadius = new CornerRadius(20), Padding = new Thickness(16, 6, 16, 14), Margin = new Thickness(0, 0, 0, 12), Child = new StackPanel { Children = { new MenuShape(_s) { HorizontalAlignment = HorizontalAlignment.Center }, says } } };
        card.SetResourceReference(Border.BackgroundProperty, "Rule");
        return card;
    }

    private async void Apps()
    {
        Note(T("هر برنامه‌ای رو که اینجا روشن کنی، دکمه دیگه توش پیداش نمی‌شه. برنامه‌هایی که الان بازن اینجا هستن.", "The button does not show in the apps you turn on here. The apps that are open now are listed."));
        var hidden = _s.HiddenApps.ToArray();
        var all = await Task.Run(() => OpenApps(hidden));
        if (_page != Page.Apps || Rows.Children.Count != 1) return;
        foreach (var (id, name) in all) Flag("", name, hidden.Contains(id), v => { _s.HiddenApps.Remove(id); if (v) _s.HiddenApps.Add(id); });
    }

    /// <summary>Tests: made-up names in place of what the user has open.</summary>
    internal static Func<IEnumerable<(string, string)>>? TestApps;

    private static List<(string Id, string Name)> OpenApps(string[] hidden)
    {
        var all = hidden.ToDictionary(h => h, h => h);
        if (TestApps != null) foreach (var (id, name) in TestApps()) all[id] = name;
        else foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                try
                {
                    // the frame of store apps belongs to all of them together
                    if (p.MainWindowHandle == 0 || p.Id == Environment.ProcessId || p.ProcessName is "explorer" or "ApplicationFrameHost" or "TextInputHost") continue;
                    var name = p.ProcessName;
                    all[name] = name;
                    if (p.MainModule?.FileVersionInfo.FileDescription is { Length: > 0 } d) all[name] = d.Trim();
                }
                catch { } // it is gone, or runs as administrator
            }
        }
        return all.Select(a => (a.Key, a.Value)).OrderBy(a => !hidden.Contains(a.Key)).ThenBy(a => a.Value, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    // ------------------------------------------------------------------ what was said

    internal static string Digits(string s) => En ? s : string.Concat(s.Select(c => char.IsAsciiDigit(c) ? (char)(c - '0' + '۰') : c));

    private static readonly string[] Months = ["فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"];

    private static string When(DateTime t)
    {
        if (En) return t.ToString("d MMMM, HH:mm", CultureInfo.InvariantCulture);
        var c = new PersianCalendar();
        return Digits($"{c.GetDayOfMonth(t)} {Months[c.GetMonth(t) - 1]}، {t:HH:mm}");
    }

    private void Past()
    {
        var all = Core.History.Read();
        Note(!_s.History ? T("این بخش خاموشه و حرف‌های تازه‌ات اینجا نمی‌مونه. از تنظیمات می‌تونی روشنش کنی.", "The history is off: nothing new is kept. You can turn it on in the settings.")
            : all.Count == 0 ? T("هنوز چیزی اینجا نیست. هر چی بگی اینجا می‌مونه، فقط هم روی کامپیوتر خودت.", "Nothing yet. What you say is kept here, on this computer only.")
            : T("این‌ها فقط روی کامپیوتر خودته. اگه نخواستی، از تنظیمات خاموشش کن.", "On this computer only. You can turn it off in the settings."));
        foreach (var s in all.Take(_most)) Rows.Children.Add(Entry(s));
        if (all.Count > _most) Rows.Children.Add(Plain("add", T("بیشتر", "More"), () => { _most += 30; Fill(); }));
        if (all.Count > 0) Rows.Children.Add(Plain("delete", T("پاک کردن همه", "Delete all"), () =>
            Confirm(T("همه‌اش پاک بشه؟ دیگه نمی‌شه برشون گردوند.", "Delete everything you said? This cannot be undone."), T("همه رو پاک کن", "Delete all"), T("نه", "No"), () => { Core.History.Write([]); Fill(); })));
    }

    /// <summary>A picture and the text beside it, for a button.</summary>
    private static StackPanel Beside(string icon, string text) =>
        new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { new Glyph { NameOf = icon }, new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center } } };

    private Button Plain(string icon, string text, Action act)
    {
        var b = new Button { Style = (Style)FindResource("Outlined"), Content = Beside(icon, text), Margin = new Thickness(0, 12, 0, 0) };
        AutomationProperties.SetName(b, text);
        b.Click += (_, _) => act();
        return b;
    }

    private Border Entry(History.Said s)
    {
        Button Small(string shape, string name, string color, Action act)
        {
            var p = new System.Windows.Shapes.Path { Data = Geometry.Parse(shape), FlowDirection = FlowDirection.LeftToRight, StrokeThickness = 1.7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            p.SetResourceReference(Shape.StrokeProperty, color);
            var b = new Button { Style = (Style)FindResource("Bare"), Tag = "22", Width = 44, Height = 44, Content = p };
            AutomationProperties.SetName(b, name);
            b.Click += (_, _) => act();
            DockPanel.SetDock(b, Dock.Right);
            return b;
        }
        var delete = Small("M0,0 L10,10 M10,0 L0,10", T("پاک کردن", "Delete"), "Mut", () =>
        {
            var gone = Core.History.Read().Find(x => x.Time == s.Time) ?? s; // it may have a translation since
            Core.History.Write(Core.History.Read().Where(x => x.Time != s.Time));
            Fill();
            Offer(T("پاک شد", "Deleted"), () => { Core.History.Write(Core.History.Read().Append(gone).OrderByDescending(x => x.Time)); if (_page == Page.History) Fill(); });
        });
        delete.Margin = new Thickness(0, 0, -14, 0);
        var copy = Small(CopyShape, T("کپی", "Copy"), "Fg", () => Take(s.Text));
        var open = Small(PageShape, T("باز کردن، و Word و PDF", "Open, and Word and PDF"), "Fg", () => { (_one, _past) = (null, Core.History.Read().Find(x => x.Time == s.Time) ?? s); Open(Page.Text); });
        var often = _s.AllPhrases.Contains(s.Text.Trim());
        var star = Small(StarShape, often ? T("دیگه عبارت پرکاربرد نباشه", "Remove from my phrases") : T("بشه عبارت پرکاربرد", "Add to my phrases"), often ? "Done" : "Fg", () => Star(s.Text.Trim()));
        if (often) ((Shape)star.Content).SetResourceReference(Shape.FillProperty, "Done");
        star.ToolTip = AutomationProperties.GetName(star);
        var under = new StackPanel();
        Button? translate = null;
        translate = Small(TranslateShape, T("ترجمه", "Translate"), "Fg", () => { var t = new Translated(s.Text); t.Start(() => { Below(under, t); translate!.Visibility = Seen(t.Failed); }); });
        if (s.Translation.Length > 0) { Below(under, new Translated(s.Text, s.Translation)); translate.Visibility = Visibility.Collapsed; }
        var when = new TextBlock { Text = When(s.Time), FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center };
        when.SetResourceReference(TextBlock.ForegroundProperty, "Mut");
        var flow = IsPersian(s.Text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var text = new TextBlock
        {
            Text = s.Text, FontSize = 16, LineHeight = 27, TextWrapping = TextWrapping.Wrap, FlowDirection = flow, MaxHeight = 27 * 5, TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = flow == Flow ? TextAlignment.Left : TextAlignment.Right, // at the side where the page begins
        };
        var line = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 10, 0, 0), Child = new StackPanel { Children = { text, new DockPanel { Children = { delete, star, copy, translate, open, when } }, under } } };
        line.SetResourceReference(Border.BorderBrushProperty, "Rule");
        return line;
    }
}
