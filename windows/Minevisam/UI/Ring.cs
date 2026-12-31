using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Minevisam.Core;
using Path = System.Windows.Shapes.Path;

namespace Minevisam.UI;

/// <summary>A window next to the floating button: it never takes the focus, and goes with a click elsewhere, with Escape, or by itself.</summary>
internal abstract class Beside : Window
{
    private const int Escape = 0x1B;
    private readonly DispatcherTimer _watch = new() { Interval = TimeSpan.FromMilliseconds(30) };
    private readonly double _wait;
    private double _until;
    private bool _gone;
    /// <summary>The mouse button that opened it is still down.</summary>
    protected bool Held;
    public event Action? Gone;

    protected Beside(double wait, bool held)
    {
        (_wait, Held) = (wait, held);
        (WindowStyle, AllowsTransparency, Background, Topmost) = (WindowStyle.None, true, Brushes.Transparent, true);
        (ShowInTaskbar, ShowActivated, Focusable, ResizeMode, WindowStartupLocation) = (false, false, false, ResizeMode.NoResize, WindowStartupLocation.Manual);
        FontFamily = (FontFamily)Application.Current.FindResource("Vazir");
        Title = App.Name;
        SourceInitialized += (_, _) => Quiet(this);
        _watch.Tick += (_, _) => Watch();
    }

    /// <summary>Clicks on it do not take the focus from the app the user writes in.</summary>
    internal static void Quiet(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        Native.SetWindowLongPtr(h, Native.GWL_EXSTYLE, (IntPtr)((long)Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE) | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW));
        HwndSource.FromHwnd(h)!.AddHook((IntPtr _, int m, IntPtr _, IntPtr _, ref bool handled) =>
        {
            if (m != 0x21) return 0; // WM_MOUSEACTIVATE: take the click, not the focus
            handled = true;
            return 3;
        });
    }

    protected void Appear()
    {
        foreach (var k in new[] { 1, 2, 4, Escape }) Native.GetAsyncKeyState(k); // forgets what was before
        Show();
        Stay();
        _watch.Start();
    }

    protected void Stay() => _until = Voice.Now + _wait;

    /// <summary>Asked now and then: it is of no use any more.</summary>
    protected Func<bool>? Useless;

    /// <summary>Whether a screen point (pixels) is on it. Any thread.</summary>
    public bool Covers(int x, int y) => _box.Contains(x, y);
    private Rect _box;

    /// <summary>At this place, in WPF units.</summary>
    /// <param name="air">Around what is seen.</param>
    protected void Put(FrameworkElement content, Point at, double air)
    {
        Content = content;
        content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        (Width, Height, Left, Top) = (content.DesiredSize.Width, content.DesiredSize.Height, at.X, at.Y);
        Motion.Come(content, OpacityProperty, 0, 1, 0, 0.2, Motion.Out);
        Appear();
        _box = new Rect(PointToScreen(new Point(air, air)), PointToScreen(new Point(Width - air, Height - air)));
    }

    /// <summary>In a dark card over the button, or under it; never out of the screen.</summary>
    /// <param name="middle">Of the button; <paramref name="room"/> is around it, in WPF units.</param>
    /// <param name="off">Half of the button's height, and some air.</param>
    protected void Card(FrameworkElement inner, double wide, Point middle, double off, Rect room, double round = 20, bool under = false)
    {
        const double shade = 12;
        var card = new Border
        {
            Width = wide, Margin = new Thickness(shade), CornerRadius = new CornerRadius(round), Background = Line.Frozen(Color.FromRgb(0x0E, 0x15, 0x12)), BorderBrush = Line.Frozen(Color.FromArgb(0x38, 255, 255, 255)), BorderThickness = new Thickness(1), Child = inner,
            Effect = new DropShadowEffect { BlurRadius = 13, ShadowDepth = 3, Direction = 270, Opacity = 0.38, Color = Color.FromRgb(6, 14, 10) }, FlowDirection = Lang.Flow,
        };
        Content = card;
        card.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        (Width, Height) = (card.DesiredSize.Width, card.DesiredSize.Height);
        var up = under ? room.Bottom < Height + off : -room.Top >= Height + off || -room.Top > room.Bottom;
        Left = middle.X + Math.Clamp(-Width / 2, room.Left - shade, Math.Max(room.Left - shade, room.Right - Width + shade));
        Top = middle.Y + (up ? -off - Height + shade : off - shade);
        var size = new ScaleTransform();
        (card.RenderTransform, card.RenderTransformOrigin) = (size, new Point(0.5, up ? 1 : 0));
        Motion.Come(card, OpacityProperty, 0, 1, 0, 0.2, Motion.Out);
        Motion.Come(size, ScaleTransform.ScaleXProperty, 0.92, 1, 0, 0.2, Motion.Out);
        Motion.Come(size, ScaleTransform.ScaleYProperty, 0.92, 1, 0, 0.2, Motion.Out);
        Appear();
        _box = new Rect(PointToScreen(new Point(shade, shade)), PointToScreen(new Point(Width - shade, Height - shade)));
    }

    /// <summary>Whether the mouse is on something that can be chosen.</summary>
    protected abstract bool Over { get; }

    private void Watch()
    {
        bool Pressed(int k) => (Native.GetAsyncKeyState(k) & 0x8001) != 0; // now, or since it was last asked
        var elsewhere = Pressed(1) | Pressed(2) | Pressed(4);
        if (Held) return;
        if (Useless?.Invoke() == true) { Leave(); return; }
        if (Over) { Stay(); return; }
        if (elsewhere || Pressed(Escape) || Voice.Now > _until) Leave();
    }

    public void Leave()
    {
        if (_gone) return;
        _gone = true;
        _watch.Stop();
        Gone?.Invoke();
        IsHitTestVisible = false;
        var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(90));
        a.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, a);
    }
}

/// <summary>Up to six small buttons in an arc around the floating button. The mouse that holds the button may slide to one of them, or let go and click.</summary>
internal sealed class Ring : Beside
{
    /// <param name="Word">Shown instead of a shape.</param>
    /// <param name="Name">Read out, and shown when the mouse rests on it.</param>
    internal sealed record Entry(string Name, string Shape, string Word, Action Act);

    // as in the phone's Menu.kt
    private const double Radius = 62, Size = 48, Face = 42, Room = 6;
    internal const string CopyShape = "M11,8.5h6.5a2,2 0 0 1 2,2v7a2,2 0 0 1 -2,2h-6.500a2,2 0 0 1 -2,-2v-7a2,2 0 0 1 2,-2z M5.500,15v-8.500a2,2 0 0 1 2,-2h7.500",
        TranslateShape = "M11.500,20l4.500,-11.500l4.500,11.500 M13,16.200h6 M6.500,8v8.500 M3.200,5.200c0.900,-1.500 2.100,-1.500 3.300,-0.700c1.200,0.800 2.400,0.800 3.300,-0.700",
        UndoShape = "M8.500,5l-4.500,4.500l4.500,4.500 M4.500,9.500h9.500a5,5 0 0 1 0,10h-5",
        ShareShape = "M8.400,10.700l7.200,-4 M8.400,13.300l7.200,4 M3.500,12a2.500,2.500 0 1 1 5,0a2.500,2.500 0 1 1 -5,0z M15.500,5.500a2.500,2.500 0 1 1 5,0a2.500,2.500 0 1 1 -5,0z M15.500,18.500a2.500,2.500 0 1 1 5,0a2.500,2.500 0 1 1 -5,0z",
        AgainShape = "M9 5H7.5a2 2 0 0 0 -2 2v11.5a2 2 0 0 0 2 2h9a2 2 0 0 0 2 -2V7a2 2 0 0 0 -2 -2H15M10.2 3.2h3.6a1.2 1.2 0 0 1 1.2 1.2v1.2a1.2 1.2 0 0 1 -1.2 1.2h-3.6a1.2 1.2 0 0 1 -1.2 -1.2v-1.2a1.2 1.2 0 0 1 1.2 -1.2zM12 10.2v6.3M9.3 14L12 16.7L14.7 14",
        StarShape = "M12,3.600l2.600,5.300l5.800,0.850l-4.200,4.100l1,5.800l-5.200,-2.750l-5.200,2.750l1,-5.800l-4.200,-4.100l5.800,-0.850z";

    private static readonly Brush Dark = Line.Frozen(Color.FromRgb(0x0E, 0x15, 0x12)), Edge = Line.Frozen(Color.FromArgb(0x38, 255, 255, 255));
    private readonly List<Disc> _discs = [];
    private readonly double _scale;
    private Disc? _chosen;

    /// <param name="middle">Of the button, in WPF units.</param>
    /// <param name="room">What the screen has around that point: negative to the left and up.</param>
    public Ring(Point middle, double scale, Rect room, IReadOnlyList<Entry> all, bool held, bool slim = false) : base(5, held)
    {
        _scale = scale;
        var places = Places(all.Count, new Rect(room.X / scale, room.Y / scale, room.Width / scale, room.Height / scale), Lang.En, slim);
        var side = (places.Max(p => ((Vector)p).Length) + Size / 2 + Room) * 2 * scale;
        (Width, Height, Left, Top) = (side, side, middle.X - side / 2, middle.Y - side / 2);
        var canvas = new Canvas { FlowDirection = FlowDirection.LeftToRight };
        for (var i = 0; i < all.Count; i++)
        {
            var (e, p) = (all[i], places[i]);
            var d = new Disc(e, scale);
            d.MouseLeftButtonUp += (_, _) => Choose(d);
            Canvas.SetLeft(d, side / 2 + (p.X - Size / 2) * scale);
            Canvas.SetTop(d, side / 2 + (p.Y - Size / 2) * scale);
            d.Come(-p.X * scale * 0.5, -p.Y * scale * 0.5, i * 0.025);
            canvas.Children.Add(d);
            _discs.Add(d);
        }
        Content = canvas;
        Appear();
    }

    /// <summary>
    /// In an arc over the button if the screen has the room, else turned as little as possible; and in a corner, where only a quarter of
    /// the circle is on the screen, wider. From the side where reading begins, or from the top when they stand at the side of it.
    /// </summary>
    /// <param name="slim">Around the small line, which is wider than the circle while the menu is open.</param>
    internal static Point[] Places(int n, Rect room, bool leftToRight, bool slim = false)
    {
        Point[]? last = null;
        foreach (var radius in new[] { Radius, 72, 84, 104, 124, 146 })
        {
            if (radius < 84 && (n > 5 || slim != (radius == 72))) continue;
            double step = radius > Radius ? 2 * Math.Asin(24 / radius) * 180 / Math.PI : n < 4 ? 58 : n == 4 ? 48 : 45, half = step * (n - 1) / 2;
            Point[] At(double turn) => [.. Enumerable.Range(0, n).Select(i => (turn - half + i * step) * Math.PI / 180).Select(a => new Point(radius * Math.Sin(a), -radius * Math.Cos(a)))];
            bool Fits(double turn) => At(turn).All(p => p.X - Face / 2 >= room.Left && p.X + Face / 2 <= room.Right && p.Y - Face / 2 >= room.Top && p.Y + Face / 2 <= room.Bottom);
            var inward = room.Left + room.Right < 0 ? -1 : 1; // to where there is more of the screen
            var turn = Enumerable.Range(0, 91).SelectMany(i => new[] { i * 2.0 * inward, -i * 2.0 * inward }).Cast<double?>().FirstOrDefault(t => Fits(t!.Value));
            var all = At(turn ?? 0);
            last ??= all;
            if (turn is not { } to) continue;
            var (a, b) = (all[0], all[^1]);
            return (Math.Abs(to) is > 50 and < 130 ? a.Y > b.Y : leftToRight ? a.X > b.X : a.X < b.X) ? [.. all.Reverse()] : all;
        }
        return last!;
    }

    protected override bool Over => _discs.Any(d => d.IsMouseOver);

    private void Choose(Disc d)
    {
        if (!IsHitTestVisible) return;
        Leave();
        d.Entry.Act();
    }

    /// <summary>The mouse that still holds the floating button, on the screen in pixels.</summary>
    public void Slide(Native.POINT p)
    {
        var now = _discs.FirstOrDefault(d => (d.PointFromScreen(new Point(p.X, p.Y)) - new Point(Size / 2 * _scale, Size / 2 * _scale)).Length < (Size / 2 + 3) * _scale);
        if (now == _chosen) return;
        _chosen = now;
        foreach (var d in _discs) d.Lit = d == now;
    }

    /// <summary>It was let go.</summary>
    public void Lift()
    {
        Held = false;
        Stay();
        if (_chosen is { } d) Choose(d);
    }

    /// <summary>Tests: the names, by which one is chosen.</summary>
    internal void Press(int i) => Choose(_discs[i]);

    internal sealed class Disc : Grid
    {
        public readonly Entry Entry;
        private readonly Ellipse _face;
        private bool _lit;
        public bool Lit { set { _lit = value; Paint(); } }

        public Disc(Entry e, double scale)
        {
            Entry = e;
            Width = Height = Size * scale;
            Cursor = System.Windows.Input.Cursors.Hand;
            var tip = new ToolTip { Content = e.Name, FlowDirection = Lang.Flow, FontFamily = (FontFamily)Application.Current.FindResource("Vazir") };
            ToolTip = tip;
            ToolTipService.SetInitialShowDelay(this, 350);
            _face = new Ellipse { Width = (Face + 2) * scale, Height = (Face + 2) * scale, Stroke = Edge, StrokeThickness = scale, Effect = new DropShadowEffect { BlurRadius = 7, ShadowDepth = 1.5, Direction = 270, Opacity = 0.38, Color = Color.FromRgb(6, 14, 10) } };
            Children.Add(_face);
            if (e.Word.Length > 0) Children.Add(new TextBlock { Text = e.Word, Foreground = Brushes.White, FontSize = 15 * scale, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false });
            else Children.Add(new Path
            {
                // all shapes are on a square of 24, and shown on one of 20
                Stroke = Brushes.White, StrokeThickness = 2 * scale * 20 / 24,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
                Width = 20 * scale, Height = 20 * scale, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            }.Of(e.Shape, scale * 20 / 24));
            MouseEnter += (_, _) => Paint();
            MouseLeave += (_, _) => Paint();
            Paint();
            AutomationProperties.SetName(this, e.Name);
        }

        private void Paint() => _face.Fill = _lit || IsMouseOver ? (Brush)Application.Current.FindResource("On") : Dark;

        public void Come(double x, double y, double after)
        {
            var (size, move) = (new ScaleTransform(), new TranslateTransform());
            (RenderTransform, RenderTransformOrigin) = (new TransformGroup { Children = { size, move } }, new Point(0.5, 0.5));
            Motion.Come(this, OpacityProperty, 0, 1, after, 0.22, Motion.Out);
            Motion.Come(size, ScaleTransform.ScaleXProperty, 0.6, 1, after, 0.22, Motion.Out);
            Motion.Come(size, ScaleTransform.ScaleYProperty, 0.6, 1, after, 0.22, Motion.Out);
            Motion.Come(move, TranslateTransform.XProperty, x, 0, after, 0.22, Motion.Out);
            Motion.Come(move, TranslateTransform.YProperty, y, 0, after, 0.22, Motion.Out);
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);
        private sealed class Peer(Disc d) : FrameworkElementAutomationPeer(d), System.Windows.Automation.Provider.IInvokeProvider
        {
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
            public override object GetPattern(PatternInterface p) => p == PatternInterface.Invoke ? this : base.GetPattern(p);
            public void Invoke() => d.Dispatcher.BeginInvoke(() => ((Ring)GetWindow(d)).Choose(d));
        }
    }
}

internal static class Shapes
{
    /// <summary>A shape drawn on a square of 24, smaller or larger.</summary>
    public static Path Of(this Path p, string shape, double by)
    {
        var g = Geometry.Parse(shape).Clone();
        g.Transform = new ScaleTransform(by, by);
        p.Data = g;
        return p;
    }
}

/// <summary>The user's phrases, next to the floating button.</summary>
internal sealed class PhraseList : Beside
{
    private readonly StackPanel _rows = new() { Margin = new Thickness(0, 6, 0, 6) };

    /// <param name="middle">Of the button; <paramref name="room"/> is around it, in WPF units.</param>
    /// <param name="off">Half of the button's height, and some air.</param>
    public PhraseList(Point middle, double off, Rect room, IReadOnlyList<string> all, Action<string> act) : base(12, false)
    {
        foreach (var t in all)
        {
            if (_rows.Children.Count > 0) _rows.Children.Add(new Border { Height = 1, Background = Line.Frozen(Color.FromArgb(0x24, 255, 255, 255)), Margin = new Thickness(18, 0, 18, 0) });
            var persian = Papers.IsPersian(t);
            var b = new Button
            {
                Style = (Style)FindResource("Phrase"), Focusable = false,
                Content = new TextBlock { Text = t.ReplaceLineEndings(" "), FontSize = 15, LineHeight = 24, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 48, FlowDirection = persian ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, TextAlignment = persian == !Lang.En ? TextAlignment.Left : TextAlignment.Right },
            };
            AutomationProperties.SetName(b, t);
            b.Click += (_, _) => { if (!IsHitTestVisible) return; Leave(); act(t); };
            _rows.Children.Add(b);
        }
        Card(_rows, 300, middle, off, room);
    }

    protected override bool Over => _rows.IsMouseOver;
}
