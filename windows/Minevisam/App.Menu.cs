using System.Windows;
using Minevisam.Core;
using Minevisam.UI;
using static Minevisam.UI.Lang;

namespace Minevisam;

/// <summary>What the menu around the floating button does.</summary>
public partial class App
{
    /// <summary>The window whose text was translated, the translation, and what it was before.</summary>
    private (IntPtr Window, string New, string Old)? _undo;
    /// <summary>One thing with the field at a time.</summary>
    private bool _working;
    private Window? _sharing;

    private void OpenMenu()
    {
        if (_now != null) return;
        var window = Native.GetForegroundWindow();
        var fa = _s.Language == "fa";
        var all = new List<Ring.Entry>();
        if (_s.MenuCopy) all.Add(new(T("کپی متن", "Copy the text"), Ring.CopyShape, "", () => WithText(window, (t, _) => OnMain(() => { if (Take(t)) _bubble.Say(T("کپی شد", "Copied")); }))));
        if (_s.MenuAgain) all.Add(new(T("دوباره نوشتن آخرین متن", "Write the last text again"), Ring.AgainShape, "", () => WriteAgain(window)));
        if (_s.MenuPhrases) all.Add(new(T("عبارت‌های پرکاربرد", "Phrases I use a lot"), Ring.StarShape, "", () => ShowPhrases(window)));
        if (_s.MenuLanguage) all.Add(new(fa ? T("تغییر زبان گفتار به انگلیسی", "Switch the speech to English") : T("تغییر زبان گفتار به فارسی", "Switch the speech to Persian"), "", fa ? "EN" : "فا", () => Speak(fa ? "en" : "fa", true)));
        if (_s.MenuTranslate) all.Add(_undo is { } u && u.Window == window
            ? new(T("برگردوندن متن قبل از ترجمه", "Bring back the text before the translation"), Ring.UndoShape, "", () => UndoTranslation(window))
            : new(T("ترجمهٔ متن", "Translate the text"), Ring.TranslateShape, "", () => TranslateText(window)));
        if (_s.MenuShare) all.Add(new(T("اشتراک‌گذاری متن", "Share the text"), Ring.ShareShape, "", () => WithText(window, (t, _) => OnMain(() => ShareText(t)))));
        _bubble.Open(all);
    }

    private void OnMain(Action a) => Dispatcher.BeginInvoke(a);

    private bool Take(string t)
    {
        try { Clipboard.SetText(t.ReplaceLineEndings()); return true; }
        catch (System.Runtime.InteropServices.COMException) { _bubble.Note(T("کپی نشد. دوباره بزن.", "Not copied. Try again.")); return false; } // another app holds the clipboard
    }

    /// <summary>What is in the field now; <paramref name="use"/> is called on a worker thread, and only if there is something.</summary>
    private void WithText(IntPtr window, Action<string, IntPtr> use)
    {
        if (_working) return;
        if (_focus.Field == FieldKind.Password) { _bubble.Note(T("به جای رمز دست نمی‌زنم.", "I do not touch passwords.")); return; }
        var chat = FocusWatcher.IsChatApp(window);
        if (Native.IsShell(window) || (_focus.Field != FieldKind.Text && !chat)) { _bubble.Note(T("اول بزن روی یه جای نوشتن.", "Click a text field first.")); return; }
        _working = true;
        Task.Run(() =>
        {
            try
            {
                var t = Core.Field.Read(window, chat, f => Dispatcher.Invoke(f));
                if (t == null) OnMain(() => _bubble.Note(T("این برنامه متنش رو بهم نشون نمی‌ده.", "This app does not show me its text.")));
                else if (string.IsNullOrWhiteSpace(t)) OnMain(() => _bubble.Note(T("هنوز چیزی اینجا ننوشتی.", "There is no text here yet.")));
                else use(t, window);
            }
            catch (Exception e) { Log(e); OnMain(() => _bubble.Note(T("یه مشکلی پیش اومد. دوباره امتحان کن.", "Something went wrong. Try again."))); }
            finally { _working = false; }
        });
    }

    private void TranslateText(IntPtr window) => WithText(window, (t, w) =>
    {
        string now;
        try { now = Translation.Of(t, !Papers.IsPersian(t)); }
        catch (Exception e) { Log(e); now = ""; }
        if (string.IsNullOrWhiteSpace(now)) { OnMain(() => _bubble.Note(T("نتونستم ترجمه‌اش کنم. متنت دست نخورده.", "I could not translate it. Your text is as it was."))); return; }
        if (_s.History) History.Add(t.Trim(), now);
        var ok = Core.Field.MayReplace(w, t) && Core.Field.Replace(w, now);
        OnMain(() =>
        {
            if (ok) { _undo = (w, now, t); _bubble.Say(T("ترجمه شد", "Translated")); }
            else if (Take(now)) _bubble.Note(T("نشد متن رو اینجا عوض کنم. ترجمه رو کپی کردم.", "I could not change the text here. The translation is copied."), 5);
        });
    });

    private void UndoTranslation(IntPtr window)
    {
        if (_undo is not { } u) return;
        _undo = null;
        WithText(window, (t, w) =>
        {
            // it was changed since: then it is their text, and the old one is only copied
            var ok = Core.Field.Same(t, u.New) && Core.Field.Replace(w, u.Old);
            OnMain(() =>
            {
                if (ok) _bubble.Say(T("برگشت", "Undone"));
                else if (Take(u.Old)) _bubble.Note(T("متن عوض شده بود، برای همین قبلی رو کپی کردم.", "The text had changed, so the earlier one is copied."), 5);
            });
        });
    }

    /// <summary>Writes one of the user's phrases at the caret; nothing is sent.</summary>
    private void ShowPhrases(IntPtr window)
    {
        var all = _s.AllPhrases.Where(p => p.Length > 0).ToArray();
        if (all.Length == 0) { OpenSettings(); _window!.Open(SettingsWindow.Page.Phrases); return; }
        _bubble.List(all, t => WriteThere(window, t, T("عبارتت کپی شد", "Your phrase is copied")));
    }

    /// <summary>What was said last, once more.</summary>
    private void WriteAgain(IntPtr window)
    {
        var t = History.Newest;
        if (t.Length == 0) _bubble.Note(T("هنوز چیزی نگفتی که دوباره بنویسمش.", "You have not said anything yet."));
        else WriteThere(window, t, T("کپی شد · Ctrl+V", "Copied · Ctrl+V"));
    }

    /// <summary>Writes it at the caret, or copies it where there is none.</summary>
    private void WriteThere(IntPtr window, string t, string copied)
    {
        if (_focus.Field == FieldKind.Password) { _bubble.Note(T("به جای رمز دست نمی‌زنم.", "I do not touch passwords.")); return; }
        var here = !Native.IsShell(window) && Takes(window);
        Task.Run(() =>
        {
            var ok = here && Native.GetForegroundWindow() == window && Typist.WaitForModifiers();
            if (ok) Typist.Send(window, 0, t.ReplaceLineEndings("\n") + " ");
            else OnMain(() => Tell(t, copied));
        });
    }

    /// <summary>In Windows' own window for it, which has to belong to one of ours.</summary>
    private void ShareText(string t)
    {
        _sharing?.Close();
        var w = _sharing = new Window
        {
            WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = System.Windows.Media.Brushes.Transparent, ShowInTaskbar = false, Topmost = true, Width = 2, Height = 2,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = _bubble.Left + _bubble.Width / 2, Top = _bubble.Top, Title = Name,
        };
        w.Closed += (_, _) => { if (_sharing == w) _sharing = null; };
        try
        {
            w.Show();
            w.Activate();
            Share.Open(new System.Windows.Interop.WindowInteropHelper(w).Handle, t, T("متن از می‌نویسم", "Text from Minevisam"));
        }
        catch (Exception e)
        {
            Log(e);
            w.Close();
            if (Take(t)) _bubble.Note(T("پنجرهٔ اشتراک‌گذاری باز نشد. متن رو کپی کردم.", "The share window did not open. The text is copied."), 5);
        }
    }
}
