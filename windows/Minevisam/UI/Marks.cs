using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using static Minevisam.UI.Lang;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>A thin yellow line under a doubtful word, in the app the user writes in. A window of its own: the text of other apps cannot be coloured.</summary>
internal sealed class Mark : Window
{
    internal static readonly Brush Yellow = Line.Frozen(Color.FromRgb(0xF5, 0xB3, 0x2E));
    private readonly Border _line = new() { Height = 2.5, CornerRadius = new CornerRadius(1.25), Background = Yellow, VerticalAlignment = VerticalAlignment.Bottom };
    private Rect _at = Rect.Empty;

    public Mark(string name, Action click)
    {
        (WindowStyle, AllowsTransparency, Background, Topmost) = (WindowStyle.None, true, Brushes.Transparent, true);
        (ShowInTaskbar, ShowActivated, Focusable, ResizeMode, WindowStartupLocation) = (false, false, false, ResizeMode.NoResize, WindowStartupLocation.Manual);
        (Width, Height, Left, Top, Title, Opacity) = (1, 1, -9000, -9000, App.Name, 0);
        // all of the word can be clicked, not only the line; what is fully clear lets the mouse through
        Content = new Grid { Background = Line.Frozen(Color.FromArgb(1, 0, 0, 0)), Cursor = System.Windows.Input.Cursors.Hand, Children = { _line } };
        AutomationProperties.SetName(this, name);
        SourceInitialized += (_, _) => Beside.Quiet(this);
        MouseLeftButtonUp += (_, _) => { if (IsHitTestVisible) click(); };
        Show();
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
    }

    /// <summary>Under this part of the text, in pixels.</summary>
    public void Move(Rect word)
    {
        if (word == _at) return;
        _at = word;
        // the line is just under the letters, not on them
        // twice: on a screen with another scale Windows changes the size after the first
        for (var i = 0; i < 2; i++) Native.SetWindowPos(new WindowInteropHelper(this).Handle, -1, (int)word.X, (int)word.Y, (int)Math.Ceiling(word.Width), (int)Math.Ceiling(word.Height) + 2, 0x0010);
    }

    public void Leave()
    {
        IsHitTestVisible = false;
        var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(250));
        a.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, a);
    }
}

/// <summary>What can be put in the place of a word, right under it.</summary>
internal sealed class Choice : Beside
{
    private readonly StackPanel _all = new() { Orientation = Orientation.Horizontal };

    public Choice(Point middle, double off, Rect room, string now, string other, Action<bool> chosen) : base(8, false)
    {
        void Add(string text, string name, bool change)
        {
            var b = new Button
            {
                Style = (Style)FindResource("Phrase"), Focusable = false, MinHeight = 0, Padding = new Thickness(13, 5, 13, 7),
                Content = new TextBlock { Text = text, FontSize = 14, FontWeight = change ? FontWeights.SemiBold : FontWeights.Normal, Opacity = change ? 1 : 0.75, MaxWidth = 220, TextTrimming = TextTrimming.CharacterEllipsis },
            };
            AutomationProperties.SetName(b, name);
            b.Click += (_, _) => { if (IsHitTestVisible) { chosen(change); Leave(); } };
            _all.Children.Add(b);
        }
        Add(other, T($"بشه {other}", $"Change to {other}"), true);
        _all.Children.Add(new Border { Width = 1, Background = Line.Frozen(Color.FromArgb(0x30, 255, 255, 255)), Margin = new Thickness(0, 6, 0, 6) });
        Add(T("✓ همین درسته", "✓ It is right"), T($"{now} درسته", $"{now} is right"), false);
        Card(_all, double.NaN, middle, off, room, 12, true);
    }

    protected override bool Over => _all.IsMouseOver;
}

/// <summary>The lines under the doubtful words of what was just written. They go by themselves, and as soon as the user goes on.</summary>
internal sealed class Marks
{
    private const double Seconds = 9;
    private readonly Fixes _fixes;
    private readonly Func<string, string, bool> _put;
    private readonly Func<bool> _useless;
    private readonly DispatcherTimer _watch = new() { Interval = TimeSpan.FromMilliseconds(60) };
    private readonly Dictionary<Doubt, List<Mark>> _marks = [];
    private volatile TextPatternRange?[] _places;
    private volatile Rect[] _boxes = [];
    private Choice? _choice;
    private double _until = Voice.Now + Seconds;
    private volatile bool _gone, _busy;
    private int _round;
    public event Action? Gone;

    /// <param name="places">Of the doubts of <paramref name="f"/>, from <see cref="Field.Find(string, IReadOnlyList{Doubt})"/>.</param>
    /// <param name="put">Writes the text as it is now. Not on the window's thread; false: it could not.</param>
    /// <param name="useless">The user has gone on.</param>
    public Marks(Fixes f, TextPatternRange?[] places, Func<string, string, bool> put, Func<bool> useless)
    {
        (_fixes, _places, _put, _useless) = (f, places, put, useless);
        _watch.Tick += (_, _) => Watch();
        _watch.Start();
        // the text moves when the page is scrolled or the window is dragged; other apps may take their time to answer
        var ui = Dispatcher.CurrentDispatcher;
        new Thread(() =>
        {
            while (!_gone)
            {
                if (!_busy)
                {
                    var (all, round) = (_places, _round);
                    var seen = all.Select(Field.Seen).ToArray();
                    ui.Invoke(() => { if (round == _round && !_busy) Show(seen); });
                }
                Thread.Sleep(70);
            }
        }) { IsBackground = true, Name = "marks" }.Start();
    }

    /// <summary>Whether a screen point (pixels) is on one of the words, or on what can be chosen. Any thread.</summary>
    public bool Covers(int x, int y) => _boxes.Any(b => b.Contains(x, y)) || _choice?.Covers(x, y) == true;

    private void Show(Rect[][] seen)
    {
        if (_gone) return;
        for (var i = 0; i < seen.Length && i < _fixes.Count; i++)
        {
            var d = _fixes.All[i];
            if (!_marks.TryGetValue(d, out var there)) _marks[d] = there = [];
            var word = _fixes.Text[d.Start..d.End];
            while (there.Count < seen[i].Length) there.Add(new Mark(T($"به «{word}» شک دارم", $"Not sure of “{word}”"), () => Ask(d)));
            while (there.Count > seen[i].Length) { there[^1].Leave(); there.RemoveAt(there.Count - 1); }
            for (var k = 0; k < there.Count; k++) there[k].Move(seen[i][k]);
        }
        _boxes = [.. seen.SelectMany(s => s).Select(b => new Rect(b.X, b.Y, b.Width, b.Height + 3))];
    }

    private void Ask(Doubt d)
    {
        if (_gone || _busy || !_marks.TryGetValue(d, out var there) || there.Count == 0) return;
        _choice?.Leave();
        var m = there[0];
        var dpi = VisualTreeHelper.GetDpi(m);
        var p = m.PointToScreen(new Point(m.ActualWidth / 2, m.ActualHeight / 2));
        var a = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)p.X, (int)p.Y)).WorkingArea;
        var room = new Rect((a.Left - p.X) / dpi.DpiScaleX, (a.Top - p.Y) / dpi.DpiScaleY, a.Width / dpi.DpiScaleX, a.Height / dpi.DpiScaleY);
        var c = _choice = new Choice(new Point(m.Left + m.ActualWidth / 2, m.Top + m.ActualHeight / 2), m.ActualHeight / 2 + 4, room, _fixes.Text[d.Start..d.End], d.Other, change => Settle(d, change));
        c.Gone += () => { if (_choice == c) _choice = null; _until = Math.Max(_until, Voice.Now + 4); };
    }

    private void Settle(Doubt d, bool change)
    {
        var k = _fixes.All.ToList().IndexOf(d);
        if (k < 0 || _gone || _busy) return;
        _busy = true;
        _round++;
        _boxes = [];
        foreach (var m in _marks.Values.SelectMany(m => m)) m.Leave();
        _marks.Clear();
        var (old, now) = change ? _fixes.Swap(k) : ("", "");
        _fixes.Drop(k);
        var ui = Dispatcher.CurrentDispatcher;
        Task.Run(() =>
        {
            var ok = !change || _put(old, now);
            var places = new TextPatternRange?[_fixes.Count];
            // the app takes a moment to show what was written
            for (var i = 0; ok && _fixes.Count > 0 && i < 8 && places.All(p => p == null); i++) { if (change) Thread.Sleep(80); places = Field.Find(_fixes.Text, _fixes.All); }
            ui.BeginInvoke(() =>
            {
                if (places.All(p => p == null)) { Leave(); return; }
                (_places, _busy, _until) = (places, false, Voice.Now + Seconds);
            });
        });
    }

    private void Watch()
    {
        if (_busy) return;
        if (_useless()) { Leave(); return; }
        if (_choice != null || _marks.Values.Any(l => l.Any(m => m.IsMouseOver))) { _until = Math.Max(_until, Voice.Now + 2); return; }
        if (Voice.Now > _until) Leave();
    }

    public void Leave()
    {
        if (_gone) return;
        _gone = true;
        _watch.Stop();
        _choice?.Leave();
        _boxes = [];
        foreach (var m in _marks.Values.SelectMany(m => m)) m.Leave();
        _marks.Clear();
        Gone?.Invoke();
    }

    /// <summary>Tests.</summary>
    internal IEnumerable<Mark> All => _marks.Values.SelectMany(m => m);
    internal Choice? Asked => _choice;
    internal void Click(int k) => Ask(_fixes.All[k]);
}
