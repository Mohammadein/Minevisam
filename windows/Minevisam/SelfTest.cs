using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Minevisam;

/// <summary>
/// Minevisam.exe --selftest speech.wav outFolder: "speaks" the file without a visible window, and writes what was
/// recognized and pictures of the UI to the folder. A folder that ends with .external: types into a test page instead.
/// </summary>
internal sealed class SelfTest(App app, string wav, string folder)
{
    public void Run()
    {
        Directory.CreateDirectory(folder);
        app.Wav = wav;
        if (folder.EndsWith(".external")) { External(); return; }
        Quiet();
    }

    /// <summary>Recognizes without typing anywhere or taking the focus.</summary>
    private void Quiet()
    {
        app.NoTyping = true;
        if (Environment.GetEnvironmentVariable("MINEVISAM_QUEUE") is { Length: > 0 } files) { Queue(Directory.GetFiles(files)); return; }
        if (Environment.GetEnvironmentVariable("MINEVISAM_DOUBTS") is { Length: > 0 } doubtful) { Doubts(doubtful); return; }
        if (Environment.GetEnvironmentVariable("MINEVISAM_TRAY") is { Length: > 0 }) { Opened(); return; }
        if (Environment.GetEnvironmentVariable("MINEVISAM_HOLD") is { Length: > 0 }) { Held(); return; }
        if (Environment.GetEnvironmentVariable("MINEVISAM_LIVE") is { Length: > 0 } live) { Live(live); return; }
        File.WriteAllText(Path.Combine(folder, "checks.txt"), Checks());
        T Hidden<T>(T w) where T : Window
        {
            (w.ShowActivated, w.ShowInTaskbar, w.WindowStartupLocation, w.Left) = (false, false, WindowStartupLocation.Manual, -5000);
            w.Show();
            return w;
        }
        var s = Core.Settings.Load();
        s.Words = "figma = فیگما\nGitHub = گیت‌هاب";
        s.AllPhrases = ["سلام، چطوری؟ خوبی؟", "The meeting is at ten tomorrow.", "", "", ""];
        var bubble = app.Windows.OfType<UI.Bubble>().First();
        bubble.Left = -5000;
        if (folder.EndsWith(".cost")) { Cost(bubble); return; }
        UI.Theme.Apply(false);
        var w = Hidden(new UI.SettingsWindow(s, app.Voice, app.Transcript, (_, _) => true, () => { }, () => { }, () => { }));
        foreach (var ms in new[] { 300, 700, 1200, 1900, 2150, 2500 }) After(ms, () => Picture(w, $"home-arrives-{ms}.png"));
        // what somebody new sees, once
        After(2650, w.OfferHelp);
        After(3400, () => { Picture(w, "welcome.png"); w.CloseSheet(); });
        var about = Hidden(new UI.AboutWindow());
        Strips();
        Rings(bubble);
        void Pictures(string theme, Action then) => After(theme == "light" ? 3700 : 700, () =>
        {
            Picture(w, $"home-{theme}.png");
            Picture(about, $"about-{theme}.png");
            Tray($"tray-{theme}.png");
            Picture(bubble, $"button-{theme}.png");
            foreach (var back in new[] { "#7FB9A0", "#808890", "#0B141A" }) Picture(bubble, $"button-{theme}-on-{back[1..]}.png", back);
            then();
        });
        bubble.Want(true);
        Pictures("light", () =>
        {
            UI.Theme.Apply(true);
            Pictures("dark", () =>
            {
                app.Finished += () =>
                {
                    File.WriteAllText(Path.Combine(folder, "text.txt"), app.Left);
                    w.Recording(false);
                    bubble.Note("چیزی نشنیدم. دوباره بزن.");
                    After(900, () => { Picture(w, "home-said-dark.png"); Picture(bubble, "button-message.png"); w.TranslateSaid(); });
                    After(1500, () => { Picture(w, "home-translated-dark.png"); w.Lang.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); });
                    After(2200, () => { Picture(w, "home-language-dark.png"); w.CloseSheet(); w.ShowWords(true); });
                    After(2900, () => { Picture(w, "words-dark.png"); foreach (var q in new[] { "ددلا", "کوبرنتیز" }) { w.Search.Text = q; w.UpdateLayout(); w.SearchUp(); w.UpdateLayout(); w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Input); Picture(w, q == "ددلا" ? "words-search.png" : "words-none.png"); } w.ShowWords(false); w.ShowMore(true); bubble.English = true; bubble.Say("English"); });
                    After(3700, () => { Picture(w, "settings-dark.png"); Picture(bubble, "button-switched.png"); Pages(w, "dark"); });
                    After(18500, () =>
                    {
                        Picture(bubble, "button-english.png");
                        bubble.Translates = true;
                        After(500, () => { Picture(bubble, "button-translate-english.png"); bubble.English = false; });
                        After(900, () => { Picture(bubble, "button-translate.png"); bubble.Recording(true); });
                        After(1900, () => { Picture(bubble, "button-translate-recording.png"); bubble.Recording(false); });
                        UI.Lang.Set("en");
                        UI.Theme.Apply(false);
                        var e = Hidden(new UI.SettingsWindow(s, app.Voice, app.Transcript, (_, _) => true, () => { }, () => { }, () => { }));
                        var a = Hidden(new UI.AboutWindow());
                        e.Text("The meeting is at ten tomorrow.", "");
                        e.Recording(false);
                        After(3600, () => { Picture(e, "home-english.png"); Picture(a, "about-english.png"); e.ShowMore(true); });
                        After(4300, () => { Picture(e, "settings-english.png"); Pages(e, "english"); });
                        After(2600, () => New(bubble, e));
                        After(19000, app.Shutdown);
                    });
                };
                app.Toggle();
                w.Recording(true);
                foreach (var i in new[] { 1, 2, 3 }) After(60 * i, () => Picture(bubble, $"button-opening-{i}.png"));
                After(1500, () =>
                {
                    w.Text("فردا ساعت ده جلسه داریم، ", "deadline");
                    w.UpdateLayout();
                    Picture(w, "home-recording-dark.png");
                    Picture(bubble, "button-recording.png");
                });
            });
        });
        After(120000, () => app.Shutdown(3));
    }

    /// <summary>The time of the processor for each act of the microphone, and for as long with nothing going on. A folder that ends with .cost.</summary>
    private void Cost(UI.Bubble bubble)
    {
        var me = System.Diagnostics.Process.GetCurrentProcess();
        double Used() { me.Refresh(); return me.TotalProcessorTime.TotalMilliseconds; }
        bubble.Want(true);
        var at = 25000; // when everything is loaded
        foreach (var act in UI.Act.All)
        {
            double a = 0, b = 0;
            After(at, () => a = Used());
            After(at + 4000, () => { b = Used(); bubble.Perform(act); });
            After(at + 8000, () => File.AppendAllText(Path.Combine(folder, "cost.txt"), $"still {b - a:0} ms, act {Used() - b:0} ms, {me.WorkingSet64 >> 20} MB\n"));
            at += 8200;
        }
        After(at + 500, app.Shutdown);
    }

    /// <summary>Every act of the microphone, and its changes of shape, moment by moment.</summary>
    private void Strips()
    {
        void Strip(string name, int rows, int wide, Action<DrawingContext, int, double> draw)
        {
            var v = new DrawingVisual();
            using (var d = v.RenderOpen())
                for (var y = 0; y < rows; y++)
                    for (var i = 0; i < 12; i++)
                    {
                        d.PushTransform(new MatrixTransform(2, 0, 0, 2, 24 + i * wide * 2, 48 + y * 96));
                        draw(d, y, i / 11.0);
                        d.Pop();
                    }
            var b = new RenderTargetBitmap(12 * wide * 2, rows * 96, 96, 96, PixelFormats.Pbgra32);
            b.Render(v);
            var e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(b));
            using var f = File.Create(Path.Combine(folder, name));
            e.Save(f);
        }
        var dark = UI.Line.Frozen(Color.FromRgb(0x0E, 0x15, 0x12));
        Strip("acts.png", UI.Act.All.Length, 48, (d, y, t) => { d.DrawEllipse(dark, null, new Point(12, 0), 22, 22); UI.Line.Mic(d, 12, 0, 1, 1, UI.Act.All[y].At(t)); });
        Strip("shape-wheel.png", 1, 48, (d, _, t) => { d.DrawEllipse(dark, null, new Point(12, 0), 22, 22); UI.Line.Mic(d, 12, 0, 1, 1, UI.Act.Still, t); });
        Strip("shape-line.png", 1, 110, (d, _, t) => { d.DrawRoundedRectangle(dark, null, new Rect(-10, -22, 104, 44), 22, 22); UI.Line.Melt(d, 72, 0, UI.Line.Mix(72, 77, t), UI.Line.Mix(72, 2, t), t); });
    }

    /// <summary>The small line, how the button comes, the cards beside it, and the user's own shortcut.</summary>
    private void New(UI.Bubble bubble, UI.SettingsWindow e)
    {
        const string back = "#E7EAEE";
        (bubble.Translates, bubble.English) = (false, false);
        bubble.Want(false);
        After(1100, () => bubble.Want(true));
        foreach (var ms in new[] { 60, 200, 330, 400, 480, 900, 1900 }) After(1100 + ms, () => Picture(bubble, $"comes-{ms}.png", back));
        After(3200, () => { bubble.Want(false); bubble.Shape(true, true); });
        After(3700, () => bubble.Want(true));
        foreach (var ms in new[] { 80, 250, 500, 900, 1500 }) After(3700 + ms, () => Picture(bubble, $"line-comes-{ms}.png", back));
        foreach (var ms in new[] { 7200, 7450, 7700, 8000 }) After(3700 + ms, () => Picture(bubble, $"line-wave-{ms}.png", back));
        After(5400, () => bubble.Recording(true));
        After(6400, () => { Picture(bubble, "line-recording.png", back); bubble.Recording(false); });
        After(7000, () => bubble.Note("چیزی نشنیدم. دوباره بزن."));
        After(7700, () => Picture(bubble, "line-message.png", back));
        UI.Lang.Set("fa");
        var room = new Rect(-900, -900, 1800, 946);
        var told = new UI.Told(new Point(-5000, 700), 31, room, "کپی شد · Ctrl+V", "هر جا خواستی Ctrl+V بزن.", "فردا ساعت ده جلسه داریم، لطفاً فایل رو برای همه بفرست و بهشون بگو که presentation رو هم بیارن؛ اگه کسی نمی‌رسه، زودتر خبر بده.", null);
        var not = new UI.Told(new Point(-4500, 700), 31, room, "کپی نشد", "یه برنامهٔ دیگه جلوش رو گرفته.", "فردا ساعت ده جلسه داریم", () => true);
        const string said = "سلام، فردا یه میتین دارم و باید presentation رو آماده کنم. آخر هفته هم نتفلیکست ببینیم؟";
        Core.Doubt Place(string x, string other) => new(said.IndexOf(x), said.IndexOf(x) + x.Length, other);
        var ask = new UI.DoubtCard(new Point(-4000, 700), 31, room, new Core.Fixes(said, [Place("میتین", "میتینگ"), Place("نتفلیکست", "Netflix")]), (_, _) => true, () => false);
        var choice = new UI.Choice(new Point(-4000, 300), 16, new Rect(-900, -300, 1800, 946), "میتین", "میتینگ", _ => { });
        var number = new UI.Count(new Point(-3500, 300), new Size(33, 10), 2, () => { }, () => false);
        var mark = new UI.Mark("", () => { });
        mark.Move(new Rect(-6000, 300, 70, 28));
        After(1000, () => { Picture(choice, "mark-choice.png", back); Picture(number, "mark-count.png", back); Picture(mark, "mark-line.png", back); choice.Leave(); number.Leave(); mark.Leave(); });
        After(500, () => { Picture(told, "card-copied.png", back); Picture(not, "card-not-copied.png", back); Picture(ask, "card-doubts.png", back); told.Leave(); not.Leave(); ask.Leave(); });
        UI.Lang.Set("en");
        After(12500, () => { e.ShowMore(false); e.AskKeys(true); });
        After(13200, () => { e.Catch("Ctrl+C"); e.UpdateLayout(); Picture(e, "keys-not.png"); e.Catch("Ctrl+Alt+Oem3"); e.UpdateLayout(); Picture(e, "keys.png"); e.CloseSheet(); });
    }

    /// <summary>What is said into the button, clip by clip: how long the second reading takes.</summary>
    private async void Live(string from)
    {
        var r = new System.Text.StringBuilder();
        double sound = 0, time = 0;
        int n = 0, words = 0, places = 0;
        foreach (var path in Directory.GetFiles(from, "*.wav"))
        {
            var all = new List<float[]>();
            var speech = new Core.Speech("en-fa", "fa", false, true, "", "lines");
            var text = new System.Text.StringBuilder();
            var found = await Task.Run(() =>
            {
                void Give(Core.Update u) { text.Length -= Math.Min(u.Back, text.Length); text.Append(u.Commit); }
                using (var s = app.Hear(speech)) { Core.Sound.Read(path, () => false, (x, _) => { all.Add([.. x]); Give(s.Push(x)); }); Give(s.Finish()); }
                return app.Doubts(all, speech, Core.Typist.Plain(text.ToString()), () => false);
            });
            var shown = Core.Typist.Plain(text.ToString());
            var secs = all.Sum(x => x.Length) / 16000.0;
            if (n++ > 0) (sound, time) = (sound + secs, time + app.Rechecked); else r.AppendLine("the first one, with loading:");
            words += shown.Split(' ').Length;
            places += found.Count;
            r.AppendLine($"{secs:0.0} s of sound, {app.Rechecked:0.00} s: {shown} | {string.Join(" / ", found.Select(d => $"{shown[d.Start..d.End]} -> {d.Other}"))}");
        }
        r.AppendLine($"{n} clips, {sound:0} s of sound, {time / Math.Max(1, n - 1):0.00} s each, {words} words, {places} doubts");
        File.WriteAllText(Path.Combine(folder, "live.txt"), r.ToString());
        app.Shutdown();
    }

    /// <summary>The menu around the button, in the middle, at a side and in a corner; and the phrases.</summary>
    private void Rings(UI.Bubble bubble)
    {
        void None() { }
        UI.Ring.Entry[] all = [new("a", UI.Ring.CopyShape, "", None), new("b", UI.Ring.AgainShape, "", None), new("f", UI.Ring.StarShape, "", None), new("c", "", "EN", None), new("d", UI.Ring.TranslateShape, "", None), new("e", UI.Ring.ShareShape, "", None)];
        foreach (var (name, room, n) in new[] { ("middle", new Rect(-900, -900, 1800, 946), 6), ("three", new Rect(-900, -900, 1800, 946), 3), ("side", new Rect(-1800, -500, 1830, 1000), 6), ("corner", new Rect(-1800, -900, 1830, 930), 6), ("top", new Rect(-30, -30, 1800, 1000), 6) })
        {
            var r = new UI.Ring(new Point(-5000, 300), 1, room, all[..n], false);
            After(400, () => { Picture(r, $"menu-{name}.png", "#E7EAEE"); r.Leave(); });
        }
        var l = new UI.PhraseList(new Point(-5000, 600), 31, new Rect(-900, -900, 1800, 946), ["سلام، چطوری؟ خوبی؟", "چند دقیقه دیگه بهت زنگ می‌زنم.", "آدرس: تهران، خیابان آزادی، نرسیده به میدان، کوچهٔ سوم، پلاک ۱۲، واحد ۴، زنگ دوم", "Thanks, see you tomorrow!", "دمت گرم"], _ => { });
        After(500, () => { Picture(l, "phrases-list.png", "#E7EAEE"); l.Leave(); });
        After(900, () => bubble.Open(all));
        foreach (var ms in new[] { 80, 180, 450 }) After(900 + ms, () => Picture(bubble, $"button-wheel-{ms}.png"));
        After(1500, () => bubble.Beside.Item1?.Leave());
        After(2300, () => { Picture(bubble, "button-after-menu.png"); bubble.Perform(UI.Act.Wave); });
        After(3200, () => Picture(bubble, "button-waves.png"));
    }

    /// <summary>Every page of the settings, one after the other.</summary>
    private void Pages(UI.SettingsWindow w, string name)
    {
        UI.SettingsWindow.TestApps = () => [("Telegram", "Telegram Desktop"), ("notepad", "Notepad"), ("bank", "همراه بانک")];
        var ms = 0;
        foreach (var p in Enum.GetValues<UI.SettingsWindow.Page>())
        {
            After(ms += 100, () => { if (p == UI.SettingsWindow.Page.Topic) w.Topic("menu"); else w.Open(p); });
            After(ms += 600, () => Picture(w, $"settings-{p}-{name}.png".ToLowerInvariant()));
        }
        // the menu as it is switched
        After(ms += 50, () => w.Open(UI.SettingsWindow.Page.Menu));
        foreach (var (off, file) in new[] { (1, "one"), (3, "three"), (6, "all") })
        {
            After(ms += 500, () => w.Turn(off));
            After(ms += 700, () => Picture(w, $"settings-menu-off-{file}-{name}.png"));
        }
        After(ms += 100, () => w.Turn(0));
        // the last page, in its other states
        var t = app.Transcript;
        const string text = "امروز دربارهٔ برنامه‌ریزی روزانه حرف می‌زنیم. اولین قدم این است که کارهای مهم را از کارهای فوری جدا کنیم. بعضی کارها deadline دارند. ";
        var long5 = string.Concat(Enumerable.Repeat(text, 5));
        Core.Transcript.Item One(string path, string said, Core.Transcript.Step step = Core.Transcript.Step.Done, double at = -1, string more = "", string why = "") => new(path, path.Length == 0 ? UI.Lang.T("صدای کامپیوتر، ۱۴:۰۵", "The computer's sound, 14:05") : null) { Final = said, Partial = more, Message = why, Step = step, Progress = at };
        void Show(Core.Transcript.Kind state, params Core.Transcript.Item[] items)
        {
            After(ms += 50, () => { (t.State, t.Items) = (state, [.. items]); w.Open(UI.SettingsWindow.Page.Sound); });
        }
        void Shot(string file) => After(ms += 400, () => Picture(w, $"{file}-{name}.png"));
        const Core.Transcript.Step working = Core.Transcript.Step.Working;
        var heard = One("", long5, working, more: " بعد باید");
        Show(Core.Transcript.Kind.Device, heard);
        After(ms += 50, () => w.Full(heard)); Shot("text-sound");
        var one = One("Voice 12.ogg", long5, working, 0.35);
        Show(Core.Transcript.Kind.Files, one);
        After(ms += 50, () => w.Full(one)); Shot("text-file");
        var stopped = One("Voice 12.ogg", long5, why: UI.Lang.T("تا همین‌جا نوشتم، بقیه‌اش نه.", "Written down to here, not the rest."));
        Show(Core.Transcript.Kind.Idle, stopped);
        After(ms += 50, () => w.Full(stopped)); Shot("text-done");
        After(ms += 50, () => w.Full(stopped, true)); ms += 1200; Shot("text-translated");
        var doubtful = One("Voice 12.ogg", "امروز کلی کار دارم که باید انجام بدم. اول باید برم دانشگاه، بعدش باید یه سری خرید انجام بدم و وقتی برگشتم خونه، می‌خوام چند ساعت روی پروژه‌ام کار کنم. " + long5);
        Core.Doubt Place(string x, string other) => new(doubtful.Text.IndexOf(x), doubtful.Text.IndexOf(x) + x.Length, other);
        doubtful.Checking = 0.4;
        Show(Core.Transcript.Kind.Idle, doubtful); Shot("files-checking");
        After(ms += 50, () => (doubtful.Checking, doubtful.Doubts) = (-1, [Place("یه سری خرید", "یه سر خرید"), Place("پروژه‌ام", "پروشم"), Place("کارهای مهم", "کارای محرم")]));
        After(ms += 50, () => w.Full(doubtful)); Shot("text-doubts");
        After(ms += 50, () => w.AskAbout(doubtful.Doubts[0])); Shot("text-doubt");
        After(ms += 50, () => w.Own(doubtful, doubtful.Doubts[0], "یه سری خرید")); Shot("text-doubt-own");
        After(ms += 50, w.CloseSheet); ms += 300;
        Show(Core.Transcript.Kind.Files, One("Voice 12.ogg", text), One("جلسهٔ دوشنبهٔ تیم طراحی.mp4", long5, working, 0.62), One("Podcast.mp3", text, working, 0.08), One("Lecture 4.m4a", "", Core.Transcript.Step.Waiting)); Shot("files");
        Show(Core.Transcript.Kind.Idle, One("Voice 12.ogg", text), One("جلسهٔ دوشنبه.mp4", long5), One("mute.mp4", "", why: UI.Lang.T("این فایل صدا نداره.", "There is no sound in this file."))); Shot("files-done");
        After(ms += 50, t.Clear);
    }

    /// <summary>The files of a folder read by both models, and what is done with the doubts; also its cases.json, from accuracy-trial.</summary>
    private async void Doubts(string from)
    {
        var t = app.Transcript;
        var r = new System.Text.StringBuilder();
        void Same(string what, string want, string got) => r.AppendLine($"{(want == got ? "ok" : "WRONG")} {what}: {got}");
        if (File.Exists(Path.Combine(from, "cases.json")))
        {
            using var cases = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(from, "cases.json")));
            foreach (var c in cases.RootElement.EnumerateArray())
            {
                var want = string.Join(" / ", c.GetProperty("doubts").EnumerateArray().Select(d => $"{d.GetProperty("start")} {d.GetProperty("end")} {d.GetProperty("other").GetString()}"));
                Same(c.GetProperty("clip").GetString()!, want, string.Join(" / ", Core.Doubt.Compare(c.GetProperty("shown").GetString()!, c.GetProperty("other").GetString()!).Select(d => $"{d.Start} {d.End} {d.Other}")));
            }
        }
        var files = Directory.GetFiles(from, "*.wav");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        t.Files(files);
        while (t.Busy) await Task.Delay(20);
        r.AppendLine($"read in {clock.Elapsed.TotalSeconds:0.0} s, {Environment.WorkingSet >> 20} MB");
        clock.Restart();
        t.Check();
        while (t.Checking) await Task.Delay(20);
        r.AppendLine($"read again in {clock.Elapsed.TotalSeconds:0.0} s, {Environment.WorkingSet >> 20} MB, {t.Items.Sum(i => i.Text.Split(' ').Length)} words, {t.Items.Sum(i => i.Doubts.Count)} doubts");
        foreach (var i in t.Items) r.AppendLine($"{i.Name}: {string.Join(" / ", i.Doubts.Select(d => $"{i.Text[d.Start..d.End]} -> {d.Other}"))}");
        // all of them changed, and taken back
        foreach (var i in t.Items.Where(i => i.Doubts.Count > 0))
        {
            var (old, all) = (i.Text, i.Doubts);
            var back = new Stack<Action>();
            while (i.Doubts.Count > 0) back.Push(t.Settle(i, i.Doubts[^((i.Doubts.Count + 1) / 2)], i.Doubts[^((i.Doubts.Count + 1) / 2)].Other));
            var (changed, kept) = (i.Text, Core.History.Read().Any(h => h.Text == i.Text));
            while (back.Count > 0) back.Pop()();
            Same($"{i.Name} changed and back", "True True True True", $"{changed != old} {kept} {i.Text == old && i.Doubts == all} {Core.History.Read().Any(h => h.Text == old)}");
        }
        t.Unmark();
        Same("no colours", "0", $"{t.Items.Sum(i => i.Doubts.Count)}");
        t.Check();
        await Task.Delay(300);
        t.Files(files[..1]); // it goes first
        while (t.Busy) await Task.Delay(20);
        r.AppendLine($"{t.Items.Count(i => i.Checking >= 0)} still to be read again after another file");
        t.Unmark();
        Same("given up", "False", $"{t.Checking}");
        await Task.Delay(1500);
        t.Clear();
        Same("cleared", "0 Idle", $"{t.Items.Count} {t.State}");
        File.WriteAllText(Path.Combine(folder, "doubts.txt"), r.ToString());
        app.Shutdown();
    }

    /// <summary>Several files at the same time; then some of them are stopped.</summary>
    private async void Queue(string[] files)
    {
        var t = app.Transcript;
        var r = new System.Text.StringBuilder($"{Core.Transcript.AtOnce} at once\n");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var most = 0;
        async Task Over(string what)
        {
            while (t.Busy) { most = Math.Max(most, t.Items.Count(i => i.Step == Core.Transcript.Step.Working)); await Task.Delay(20); }
            r.AppendLine($"--- {what}, {clock.Elapsed.TotalSeconds:0.0} s, at most {most} together {t.Message}");
            foreach (var i in t.Items) r.AppendLine($"{i.Name} | {i.Message} | {i.Text.Length} | {i.Text[..Math.Min(70, i.Text.Length)]}");
            t.Clear();
            most = 0;
        }
        async Task Half(Core.Transcript.Item i) { while (i.Final.Length < 40 && !i.Done) await Task.Delay(10); clock.Restart(); }
        var big = files.OrderByDescending(f => new FileInfo(f).Length).First();
        t.Files(files);
        await Over("all");
        clock.Restart();
        t.Files(Enumerable.Repeat(big, 8));
        await Over("the longest eight times");
        t.Files([big, files[0]]);
        t.Files([files[1]]); // while it works
        await Half(t.Items[0]); t.Stop(t.Items[0]);
        await Over("stopped the first");
        t.Files(Enumerable.Repeat(big, 8));
        t.Stop(t.Items[7]); // it waits
        await Half(t.Items[0]); t.StopAll();
        await Over("stopped all");
        t.Files([big]);
        await Half(t.Items[0]); t.Stop(t.Items[0]);
        await Over("stopped a single one");
        r.AppendLine($"cleared: {t.Items.Count} {t.State}");
        // a long one, in its page, translated
        var x = new Core.Translated(string.Concat(Enumerable.Repeat("فردا ساعت ده جلسه داریم، لطفاً فایل را برای همه بفرست. ", 200)));
        clock.Restart();
        x.Start(() => { });
        while (x.Working) await Task.Delay(5);
        r.AppendLine($"translated {x.Text.Length} letters in {clock.ElapsedMilliseconds} ms, {x.From.Count} paragraphs to {x.To.Count}, done: {x.Done}");
        File.WriteAllText(Path.Combine(folder, "queue.txt"), r.ToString());
        app.Shutdown();
    }

    /// <summary>Checks that need no window; the results as text.</summary>
    private string Checks()
    {
        var r = new System.Text.StringBuilder();
        void Same(string what, string want, string got) => r.AppendLine($"{(want == got ? "ok" : "WRONG")} {what}: {got.Replace("\n", "|")}");
        Same("new lines", "سلام\nخوبی؟\n\nبله", Core.Typist.Plain(" سلام \n خوبی؟ \n\n بله "));
        Core.History.Write([]);
        for (var i = 1; i <= 305; i++) Core.History.Add($"گفتهٔ {i}\nخط دو");
        var all = Core.History.Read();
        Same("history", "300 گفتهٔ 305\nخط دو", $"{all.Count} {all[0].Text}");
        var t = DateTime.Now;
        Core.History.Write([new(t, "فردا ساعت ده جلسه داریم، لطفاً فایل را برای همه بفرست."), new(t.AddHours(-2), "نان\nپنیر\nشیر"), new(t.AddDays(-1), "The meeting is at ten tomorrow.")]);
        var s = new Core.Settings { Marks = true, Digits = "fa", Punctuation = false };
        s.PersianWords = ["effort"]; s.Words = "figma = فیگما";
        Same("words", "figma = فیگما\n-effort", s.Speech(s.Style).Words);
        Same("known words", "update", string.Join(' ', Core.Known.Search(Core.Engine.English, "آپدیت").Take(1).Select(k => k.English)));
        Same("known and not Persian", "False", $"{Core.Known.Search(Core.Engine.English, "سلام").Any()}");
        Same("style", "nopunct lines marks fa", s.Style);
        s.Language = "en";
        Same("style in English", "nopunct lines marks", s.Style);
        // the menu of the button: everything on the screen, and nothing on top of another
        foreach (var slim in new[] { false, true }) foreach (var n in new[] { 1, 2, 3, 4, 5, 6 })
        {
            var bad = 0;
            foreach (var x in new[] { 30, 60, 100, 960, 1820, 1860, 1890 }) foreach (var y in new[] { 30, 60, 100, 500, 940, 980, 1010 })
            {
                var room = new Rect(-x, -y, 1920, 1040);
                var p = UI.Ring.Places(n, room, false, slim);
                if (p.Any(q => q.X - 21 < room.Left || q.X + 21 > room.Right || q.Y - 21 < room.Top || q.Y + 21 > room.Bottom)) bad++;
                if (p.Any(q => ((Vector)q).Length < 60) || p.SelectMany((q, i) => p.Skip(i + 1).Select(o => (q - o).Length)).Any(d => d < 44)) bad++;
            }
            Same($"menu of {n}", "0", $"{bad}");
        }
        var fix = new Core.Fixes("یک دو سه چهار", [new(3, 5, "دوازده"), new(6, 8, "سی")]);
        fix.Swap(0); fix.Swap(1);
        var both = fix.Text;
        fix.Swap(0);
        Same("words swapped", "یک دوازده سی چهار / یک دو سی چهار / سه", $"{both} / {fix.Text} / {fix.Row(1).Other}");
        Same("keys that may be taken", "True True True True False False False False", string.Join(' ', new[] { "Ctrl+Shift+Space", "F8", "Ctrl+Alt+Oem3", "Shift+Win+B", "Ctrl+C", "A", "Alt+F4", "Shift+A" }.Select(Core.Shortcut.Free)));
        Same("keys", "(6, 32) (0, 119) (3, 192) (3, 53)", string.Join(' ', new[] { "Ctrl+Shift+Space", "F8", "Ctrl+Alt+Oem3", Core.Shortcut.Write(System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Alt, System.Windows.Input.Key.D5) }.Select(Core.Shortcut.Read)));
        s.AllPhrases = ["a", "", "c", "", ""];
        Same("phrases", "a||c||", string.Join('|', new Core.Settings { Phrases = [.. s.Phrases, "more"] }.AllPhrases));
        Same("phrases of an old version", "||||", string.Join('|', new Core.Settings().AllPhrases));
        Same("same words", "True False", $"{Core.Field.Same("سلام\r\nخوبی؟ ", "سلام\nخوبی؟")} {Core.Field.Same("a b", "a c")}");
        try { Same("share", "Title", Core.Share.Try("متن", "Title")); } catch (Exception e) { r.AppendLine("WRONG share: " + e); }
        Same("icons of the help", "", string.Join(' ', UI.Help.All.Where(h => h.Icon == "help").Select(h => h.Id)));
        Same("help", "0", $"{UI.Help.All.Count(h => h.Title.Length == 0 || h.Paragraphs.Length == 0)}");
        // only looks: nothing is paused
        try { var n = 0; Task.Run(() => Core.Hush.Sessions((_, k) => { if (k is < 0 or > 5) throw new InvalidDataException(); n++; })).Wait(); r.AppendLine($"ok media controls answer, {n} players"); }
        catch (Exception e) { r.AppendLine("WRONG media controls: " + e); }

        // Word and PDF
        const string line = "این پروژه تا دوشنبه deadline داره و باید نسخهٔ جدید GitHub Actions را هم امتحان کنیم؛ ساعت ۱۰:۳۰ جلسه است. ";
        var text = string.Concat(Enumerable.Repeat(line, 40)) + "\nThe meeting is at ten tomorrow & it is <short>.\nلا اله الا الله، می‌نویسم (آزمایش) ۱۲٫۵٪.";
        using (var f = File.Create(Path.Combine(folder, "matn.docx"))) Core.Papers.Word([new("ویس اول.ogg", text), new("Meeting 2.mp4", line)], f);
        using (var f = File.Create(Path.Combine(folder, "matn.pdf"))) Core.Papers.Pdf([new("ویس اول.ogg", text), new("Meeting 2.mp4", line)], f);
        Same("runs", "سلام /pull request/، بله ۱۲ /v2/.", string.Join('/', Core.Papers.Runs("سلام pull request، بله ۱۲ v2.", true).Select(x => x.Text)));

        // translation: whole sentences only, each once
        var asked = 0;
        var other = new Core.Translating(x => { asked++; return $"[{x}]"; });
        Same("nothing yet", "", other.Write(" سلام", false));
        Same("a sentence", "[سلام، خوبی؟]", other.Write(" سلام، خوبی؟ فردا", false));
        Same("the end", "[سلام، خوبی؟] [فردا بیا.] \n [بله]", other.Write(" سلام، خوبی؟ فردا بیا. \n بله", true));
        Same("asked", "3", $"{asked}");
        var broken = new Core.Translating(x => x.StartsWith('د') ? throw new IOException("a test") : "One.");
        broken.Write(" یک. دو. سه.", true);
        Same("left over", "True دو. سه.", $"{broken.Failed} {broken.Rest}");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        foreach (var (x, to) in new[] { ("سلام، فردا ساعت ده جلسه داریم؛ لطفاً فایل را برای همه بفرست.", false), ("این پروژه تا دوشنبه deadline داره.\nساعت ۱۰:۳۰ منتظرتم.", false), ("The meeting is at ten tomorrow.\nPlease send me the file.", true) })
            r.AppendLine($"translated: {Core.Translation.Of(x, to).Replace("\n", " | ")}   {watch.ElapsedMilliseconds} ms");
        Core.History.Write([]);
        var seen = new List<string> { Core.History.Newest };
        Core.History.Wrote("فردا میتین دارم"); seen.Add($"{Core.History.Read().Count}");
        Core.History.Corrected("فردا میتین دارم", "فردا میتینگ دارم"); Core.History.Wrote(""); seen.Add(Core.History.Newest);
        Core.History.Add("یک"); Core.History.Wrote("یک"); Core.History.Add("دو", "two"); Core.History.Wrote("two"); seen.Add(Core.History.Newest);
        Core.History.Write(Core.History.Read().Skip(1)); seen.Add(Core.History.Newest);
        Core.History.Write([]); seen.Add(Core.History.Newest);
        Same("the last text", "|0|فردا میتینگ دارم|two|یک|", string.Join('|', seen));
        Core.History.Add("سلام.");
        Core.History.Translated("سلام.", "Hello.");
        Same("history with a translation", "Hello.", Core.History.Read()[0].Translation);
        Core.History.Write(Core.History.Read().Skip(1).Select((x, i) => i == 0 ? x with { Translation = "We have a meeting tomorrow at ten, please send the file to everyone." } : x));

        // files of several types, one after the other
        if (Environment.GetEnvironmentVariable("MINEVISAM_MEDIA") is { Length: > 0 } media)
        {
            using var engine = new Core.Engine("en-fa");
            foreach (var path in Directory.GetFiles(media))
            {
                var (n, last, got, time) = (0, 0.0, new System.Text.StringBuilder(), System.Diagnostics.Stopwatch.StartNew());
                void Give(Core.Update u) { got.Length -= Math.Min(u.Back, got.Length); got.Append(u.Commit); }
                try
                {
                    using var session = engine.Start(new("en-fa", "fa", false, true, "", "file"));
                    Core.Sound.Read(path, () => false, (x, at) => { n += x.Length; last = at; Give(session.Push(x)); });
                    Give(session.Finish());
                    r.AppendLine($"file {Path.GetFileName(path)}: {n / 16000.0:0.00} s of sound, to {last:0.00}, in {time.Elapsed.TotalSeconds:0.0} s: {got}");
                }
                catch (Exception e) { r.AppendLine($"file {Path.GetFileName(path)}: {e.GetType().Name} {e.HResult:X8} {e.Message}"); }
            }
        }
        // only counts: what the computer plays is not kept or read
        try
        {
            var n = 0;
            using (var l = new Core.Loopback()) { l.Start(x => Interlocked.Add(ref n, x.Length)); Thread.Sleep(3000); }
            r.AppendLine($"{(n is > 44000 and < 51000 ? "ok" : "WRONG")} the computer's sound: {n} samples in 3 s");
        }
        catch (Exception e) { r.AppendLine("WRONG the computer's sound: " + e); }
        return r.ToString();
    }

    /// <summary>Types into another app's window whose title starts with "minevisam-test" (and into nothing else).</summary>
    private void External()
    {
        var wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        var seen = 0;
        wait.Tick += (_, _) =>
        {
            if (!Core.Native.Title(Core.Native.GetForegroundWindow()).StartsWith("minevisam-test")) { Core.Native.BringTestWindow("minevisam-test"); return; }
            if (++seen < 5) return;
            wait.Stop();
            File.WriteAllText(Path.Combine(folder, "field.txt"), $"{app.Field}, button visible: {app.Windows.OfType<UI.Bubble>().First().IsVisible}");
            app.Finished += () => After(500, () =>
            {
                File.WriteAllText(Path.Combine(folder, "left.txt"), $"not typed: [{app.Left}]\nin front: {Core.Native.Title(Core.Native.GetForegroundWindow())}");
                app.Shutdown();
            });
            app.Toggle();
        };
        wait.Start();
        After(90000, () => app.Shutdown(3));
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);

    /// <summary>The shortcut to hold, with a key that no keyboard has: held for 3 s, and then only tapped.</summary>
    private void Held()
    {
        var r = new System.Text.StringBuilder();
        var clock = new System.Diagnostics.Stopwatch();
        Core.Hold.TestMark = 0x4D4E;
        r.AppendLine($"set: {app.Keys.Set(true, "F24")}");
        void Key(bool down) => keybd_event(0x87, 0, down ? 0u : 2, 0x4D4E);
        app.Finished += () => { r.AppendLine($"done {clock.ElapsedMilliseconds} ms after it was let go: [{app.Left}]"); File.WriteAllText(Path.Combine(folder, "held.txt"), r.ToString()); };
        app.Windows.OfType<UI.Bubble>().First().Left = -5000;
        After(5000, () => Key(true));
        for (var i = 1; i < 90; i++) After(5000 + 33 * i, () => Key(true));
        After(8000, () => { r.AppendLine($"listens while held: {app.Listens}"); Key(false); clock.Restart(); });
        After(12000, () => Key(true));
        After(12150, () => { r.AppendLine($"listens while tapped: {app.Listens}"); Key(false); clock.Restart(); });
        After(16000, () => { r.AppendLine($"still listens: {app.Listens}"); File.WriteAllText(Path.Combine(folder, "held.txt"), r.ToString()); app.Shutdown(); });
    }

    private static void After(int ms, Action a)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_, _) => { timer.Stop(); a(); };
        timer.Start();
    }

    /// <summary>The menu beside the clock, really opened: only for a desktop of its own, as it takes the focus.</summary>
    private void Opened()
    {
        var r = new System.Text.StringBuilder();
        var other = new Window { Width = 700, Height = 700, Left = 50, Top = 50, Title = "other" };
        other.Show();
        other.Activate();
        var front = new System.Windows.Interop.WindowInteropHelper(other).Handle;
        System.Windows.Controls.ContextMenu? Menu() => app.TrayOpen;
        void See(string what) => r.AppendLine($"{what}: open={Menu()?.IsOpen == true} front is {(Core.Native.GetForegroundWindow() == front ? "other" : Core.Native.IsOurs(Core.Native.GetForegroundWindow()) ? "menu" : "?")} keys={System.Windows.Input.Keyboard.FocusedElement?.GetType().Name}");
        void Click(int k) => ((System.Windows.Automation.Provider.IInvokeProvider)new System.Windows.Automation.Peers.MenuItemAutomationPeer(Menu()!.Items.OfType<System.Windows.Controls.MenuItem>().ElementAt(k)).GetPattern(System.Windows.Automation.Peers.PatternInterface.Invoke)!).Invoke();
        string Value(int k) => Menu()!.Items.OfType<System.Windows.Controls.MenuItem>().ElementAt(k).InputGestureText;
        Core.History.Write([new(DateTime.Now, "سلام")]);
        UI.Theme.Apply(true);
        After(600, () => { See("before"); app.ShowTray(); });
        After(1500, () => { See("opened"); Drawn(Menu()!, "tray-open.png"); r.Append(Value(2)); Click(2); });
        After(1900, () => { r.AppendLine(" -> " + Value(2)); See("after a switch"); Click(2); });
        After(2300, () => { r.AppendLine("back: " + Value(2)); Core.Native.SetForegroundWindow(front); });
        After(2900, () => { See("somewhere else"); app.ShowTray(); });
        After(3600, () => { See("again"); Click(4); });
        After(4600, () => { See("sound and files"); r.AppendLine("page: " + string.Join(' ', app.Windows.OfType<UI.SettingsWindow>().Select(w => w.MoreTitle.Text))); File.WriteAllText(Path.Combine(folder, "tray.txt"), r.ToString()); app.Shutdown(); });
    }

    /// <summary>The menu beside the clock, without opening it.</summary>
    private void Tray(string name)
    {
        var m = app.TrayMenu(0);
        m.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        m.Arrange(new Rect(m.DesiredSize));
        m.UpdateLayout();
        m.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
        Drawn(m, name);
    }

    private void Drawn(FrameworkElement m, string name)
    {
        var b = new RenderTargetBitmap((int)(m.ActualWidth * 2), (int)(m.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        b.Render(m);
        var e = new PngBitmapEncoder { Frames = { BitmapFrame.Create(b) } };
        using var f = File.Create(Path.Combine(folder, name));
        e.Save(f);
    }

    private void Picture(Window w, string name, string back = "#FFFFFF")
    {
        var b = new RenderTargetBitmap((int)(w.ActualWidth * 2), (int)(w.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        if (w.Background == Brushes.Transparent)
        {
            var d = new DrawingVisual();
            using (var c = d.RenderOpen()) c.DrawRectangle((Brush)new BrushConverter().ConvertFromString(back)!, null, new Rect(0, 0, w.ActualWidth, w.ActualHeight));
            b.Render(d);
        }
        b.Render(w);
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(b));
        using var f = File.Create(Path.Combine(folder, name));
        e.Save(f);
    }
}
