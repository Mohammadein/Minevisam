using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Minevisam.Core;
using Minevisam.UI;
using Forms = System.Windows.Forms;
using static Minevisam.UI.Lang;

namespace Minevisam;

/// <summary>The icon beside the clock and its menu, which a right click on the floating button opens, too.</summary>
public partial class App
{
    /// <summary>The window the user was in last: a click beside the clock takes them out of it.</summary>
    private IntPtr _front;
    private ContextMenu? _menu;

    /// <summary>Tests.</summary>
    internal ContextMenu? TrayOpen => _menu;

    private void MakeTray()
    {
        using var icon = GetResourceStream(new Uri("pack://application:,,,/Assets/minevisam.ico")).Stream;
        _tray = new Forms.NotifyIcon { Icon = new System.Drawing.Icon(icon, Forms.SystemInformation.SmallIconSize), Text = Name, Visible = true };
        _tray.MouseClick += (_, a) => { if (a.Button == Forms.MouseButtons.Left) OpenSettings(); };
        _tray.MouseUp += (_, a) => { if (a.Button == Forms.MouseButtons.Right) ShowTray(); };
    }

    internal void ShowTray()
    {
        if (_menu != null) _menu.IsOpen = false;
        var m = _menu = TrayMenu(_front);
        m.Opened += (_, _) =>
        {
            // for the keyboard, and to hear when the user goes somewhere else
            if (PresentationSource.FromVisual(m) is HwndSource h)
            {
                h.AddHook((IntPtr _, int msg, IntPtr w, IntPtr _, ref bool _) => { if (msg == 0x0006 && (w & 0xFFFF) == 0) OnMain(() => m.IsOpen = false); return 0; }); // WM_ACTIVATE
                Native.SetForegroundWindow(h.Handle);
            }
            m.Focus();
        };
        // a click on the desktop or in another app, should Windows not have let the menu be in front
        foreach (var k in new[] { 1, 2, 4 }) Native.GetAsyncKeyState(k); // forgets what was before
        var watch = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        watch.Tick += (_, _) => { if (new[] { 1, 2, 4 }.Any(k => (Native.GetAsyncKeyState(k) & 0x8001) != 0) && !Native.OverOurs()) m.IsOpen = false; };
        watch.Start();
        m.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { m.IsOpen = false; e.Handled = true; } };
        m.Closed += (_, _) => { watch.Stop(); if (_menu == m) _menu = null; };
        m.Placement = PlacementMode.MousePoint;
        m.IsOpen = true;
    }

    /// <summary>Made each time it opens.</summary>
    internal ContextMenu TrayMenu(IntPtr front)
    {
        var m = new ContextMenu { Style = (Style)FindResource("Tray"), FlowDirection = Flow };
        void Line() => m.Items.Add(new Separator { Style = (Style)FindResource("TrayLine") });
        MenuItem Add(string icon, string text, Action act, string value = "", bool stay = false)
        {
            var i = new MenuItem { Style = (Style)FindResource("TrayItem"), Header = text, InputGestureText = value, StaysOpenOnClick = stay };
            Glyph.SetKind(i, icon);
            i.Click += (_, _) => { if (!stay) m.IsOpen = false; act(); };
            m.Items.Add(i);
            return i;
        }
        // one that is clicked for its other state, and shows it
        void Turn(string icon, string text, Func<string> now, Action other)
        {
            MenuItem i = null!;
            i = Add(icon, text, () => { other(); _s.Save(); Changed(); _window?.Again(); i.InputGestureText = now(); }, now(), true);
        }

        if (_now != null) Add("stop", T("پایان", "Stop"), Finish, _s.Shortcut);
        else Add("speak", T("شروع نوشتن", "Start writing"), () => Back(front, Toggle), _s.Shortcut);
        if (History.Newest is { Length: > 0 } last) Add("copy", T("کپی آخرین متن", "Copy the last text"), () => { if (Take(last)) _bubble.Say(T("کپی شد", "Copied")); });
        Line();
        if (_now == null)
        {
            Turn("speech", T("زبان گفتار", "Speech language"), () => _s.Language == "en" ? "English" : "فارسی", () => _s.Language = _s.Language == "en" ? "fa" : "en");
            Turn("translate", T("ترجمه کن و بنویس", "Write the translation"), () => _s.Translate ? T("روشن", "On") : T("خاموش", "Off"), () => _s.Translate = !_s.Translate);
            Line();
        }
        Add("files", T("صدا و فایل به متن", "Sound and files to text"), () => OpenAt(SettingsWindow.Page.Sound));
        Add("history", T("سابقهٔ گفته‌ها", "What I said"), () => OpenAt(SettingsWindow.Page.History));
        Line();
        Turn("shape", T("شکل دکمه", "Shape of the button"), () => _s.Slim ? T("خط کوچیک", "Small line") : T("دایره", "Circle"), () => _s.Slim = !_s.Slim);
        if (!Native.IsShell(front) && !Native.IsOurs(front) && FocusWatcher.App(front) is { Length: > 0 } name)
        {
            var hidden = _s.HiddenApps.Contains(name);
            Add(hidden ? "show" : "hide", hidden ? T($"دکمه توی \u2068{name}\u2069 هم باشه", $"Show the button in {name}") : T($"دکمه توی \u2068{name}\u2069 نباشه", $"Hide the button in {name}"),
                () => { if (hidden) _s.HiddenApps.Remove(name); else _s.HiddenApps.Add(name); _s.Save(); ShowOrHide(); });
        }
        if (DateTime.Now < _snoozed) Add("timer", T("دکمه رو دوباره نشون بده", "Show the button again"), () => { _snoozed = default; ShowOrHide(); });
        else Add("timer", T("یه ساعت دکمه رو نشون نده", "Hide the button for an hour"), () => { _snoozed = DateTime.Now.AddHours(1); ShowOrHide(); });
        Line();
        Add("settings", T("برنامه و تنظیمات", "App and settings"), OpenSettings);
        Add("close", T("خروج", "Quit"), Shutdown);
        return m;
    }

    private void OpenAt(SettingsWindow.Page p) { OpenSettings(); _window!.Open(p); }

    /// <summary>To where the user was before the menu; then <paramref name="act"/>, once the field there has the focus again.</summary>
    private void Back(IntPtr window, Action act)
    {
        if (window != 0) Native.SetForegroundWindow(window);
        _focus.Look();
        Task.Delay(300).ContinueWith(_ => OnMain(act));
    }

    /// <summary>In the user's browser: the app itself does not go online.</summary>
    internal static bool Browse(string address)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(address) { UseShellExecute = true })?.Dispose(); return true; }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }
}
