using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>Shows one recording: the floating button, or the app's own page.</summary>
internal interface ITalk
{
    void Recording(bool on);
    /// <summary>The recording is over, the last words are being worked out.</summary>
    void Finishing();
    void Text(string final, string partial);
    /// <summary>A short message.</summary>
    void Note(string text, double seconds = 3.5);
}

/// <summary>What is drawn in the floating button: a microphone, opening into the voice.</summary>
public sealed class BubbleFace : FrameworkElement
{
    internal double Open, Shown = 1, Gear;
    /// <summary>Of the microphone, while it comes in.</summary>
    internal double Size = 1, There = 1;
    /// <summary>The microphone changes its shape; else it only fades.</summary>
    internal bool Moves = true;
    /// <summary>No microphone, only the line; Rip and Seen as in <see cref="Line.Draw"/>.</summary>
    internal bool Slim;
    internal double Rip = 9, Seen = 1;
    internal Pose Pose = Act.Still;
    internal Voice? Voice;

    public BubbleFace() => (FlowDirection, IsHitTestVisible) = (FlowDirection.LeftToRight, false);

    protected override void OnRender(DrawingContext d)
    {
        if (Shown <= 0) return;
        double w = ActualWidth, h = ActualHeight, a = w - 44;
        d.PushOpacity(Shown);
        if (Slim)
        {
            // at rest all of the small pill; while speaking it leaves the place of the square free
            double k = Math.Clamp(Open, 0, 1), pad = Math.Min(9, w * 0.14);
            Line.Draw(d, 1, Line.Mix(pad, 15, k), Line.Mix(w - pad, w - 38, k), h / 2, Line.Mix(h * 0.34, 13, k), Line.Mix(2.5, 4, k), Line.Mix(2.2, 3, k), Voice, 0.55 * (1 - k), rip: Rip, seen: Seen);
            Line.Stop(d, w - 21, h / 2, 11, Open * 2 - 1);
            d.Pop();
            return;
        }
        // the microphone becomes the line, which grows out of its place
        double m = Math.Clamp(Open, 0, 1), c = w - 22;
        double end = Line.Mix(c, Math.Min(a, 17), m), start = Line.Mix(c, Math.Max(a, 17), m);
        d.PushOpacity(Act.Smooth((m - 0.5) / 0.35));
        Line.Draw(d, 1, end, start, h / 2, 14, 4, 3, Voice);
        d.Pop();
        if (!Moves) Line.Mic(d, c, h / 2, 1, 1 - m * 2.5, Pose);
        else if (m > 0.001) Line.Melt(d, c, h / 2, start, end, m);
        else Line.Mic(d, c, h / 2, Size, There, Pose, Gear);
        Line.Stop(d, w - 23, h / 2, 12, Open * 2 - 1);
        d.Pop();
    }
}

/// <summary>The small floating button. Never takes the focus from the app the user writes in.</summary>
public partial class Bubble : Window, ITalk
{
    private const double Round = 46;
    // the small line at rest, and under the mouse
    private const double Long = 66, Thin = 20, Longer = 84, Thicker = 30, Listening = 34;

    public event Action? Clicked;
    /// <summary>The mouse came to it; a mouse button went down on it.</summary>
    public event Action? Near, Pressed;
    public event Action? MenuAsked;
    /// <summary>Pressed for a while, in one place.</summary>
    public event Action? Held;
    /// <summary>Dragged to a new place (centre).</summary>
    public event Action<double, double>? Moved;

    private readonly Voice _voice;
    private readonly Spring _gear = new(0, 240, 22), _open = new(0, 170, 24), _wide = new(Round, 320, 31), _high = new(Round, 320, 31), _saying = new(0, 300, 34), _touched = new(0, 300, 34);
    private readonly Frames _frames;
    private bool _recording, _wanted;
    private Native.POINT _from;
    private Point _at;
    private bool _down, _dragged;
    private DispatcherTimer? _note;
    private readonly DispatcherTimer _hold = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private bool _brief, _english;
    private string IdleName => (_translates ? Lang.T("نوشتن ترجمهٔ حرف‌هات.", "Write the translation of what you say.") : Lang.T("نوشتن با صدا.", "Write by voice.")) + (HasMenu ? Lang.T(" برای منو نگهش دار.", " Hold for the menu.") : "");

    /// <summary>Holding it opens a menu; without one it is a click like any other.</summary>
    public bool HasMenu { get; set { field = value; if (_note == null && !_recording) AutomationProperties.SetName(this, IdleName); } } = true;

    // what the microphone does by itself: first after 30 seconds without a touch
    private readonly Performer _performer;
    /// <summary>It does.</summary>
    public bool Greets { get; set { if (field == value) return; field = value; Rest(true); } }
    private bool Alone => IsVisible && !_slim && !_recording && _note == null && _menu == null && _list == null && _card == null;
    private void Rest(bool anew = false) { if (Greets && Alone) _performer.Rest(anew); else _performer.Stop(); }

    private bool _slim, _slimMoves;
    private readonly DispatcherTimer _ripple = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(7) };
    private double _rip = double.NegativeInfinity, _came = double.NegativeInfinity, _gone = double.NegativeInfinity;

    /// <summary>A small line in the place of the circle; <paramref name="moves"/>: it is drawn when it comes, and a wave runs along it now and then.</summary>
    public void Shape(bool slim, bool moves)
    {
        if (_slim == slim && _slimMoves == moves) return;
        (_slim, _slimMoves) = (slim, moves);
        Rest(true);
        Ripples();
        _frames.Wake();
    }

    private void Ripples() { if (IsVisible && _slim && _slimMoves && !Line.Calm) _ripple.Start(); else _ripple.Stop(); }

    private void Come()
    {
        Rest(true);
        Ripples();
        var moves = !Line.Calm && (_slim ? _slimMoves : Greets);
        BeginAnimation(OpacityProperty, moves ? null : new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
        if (!moves) { _came = double.NegativeInfinity; return; }
        _came = Voice.Now;
        Step(0); // nothing of its full looks is seen before
        _frames.Wake();
        // somebody it has not seen for a while gets a wave of the hand; not at every other field
        if (!_slim && _came - _gone > 60) _performer.Play(Act.Wave, 1.3);
    }

    /// <summary>English is spoken.</summary>
    public bool English { set { _english = value; _frames.Wake(); } }

    /// <summary>What is said is written in the other language: seen also while speaking, so that nobody sends a translation without knowing.</summary>
    public bool Translates { set { _translates = value; _frames.Wake(); } }
    private bool _translates;

    private double _opacity = 0.5;

    /// <summary>Its size (1 is normal), and how much it covers while nothing happens.</summary>
    public void Look(double scale, double opacity)
    {
        Size.ScaleX = Size.ScaleY = scale;
        _opacity = opacity;
        _frames.Wake();
    }

    public Bubble(Voice voice)
    {
        _voice = voice;
        InitializeComponent();
        _frames = new Frames(Step);
        _performer = new Performer(30, 20, 45, () => _frames.Wake(), () => Alone && !_down && !Pill.IsMouseOver);
        AutomationProperties.SetName(this, IdleName);
        _hold.Tick += (_, _) => Hold();
        _ripple.Tick += (_, _) => { if (_recording || _note != null || _open.X > 0) return; _rip = Voice.Now; _frames.Wake(); };
        Pill.MouseLeftButtonDown += Down;
        Pill.MouseEnter += (_, _) => { _frames.Wake(); Near?.Invoke(); };
        Pill.MouseLeave += (_, _) => _frames.Wake();
        Pill.MouseMove += Drag;
        Pill.MouseLeftButtonUp += Up;
        Pill.MouseRightButtonUp += (_, _) => { _menu?.Leave(); _list?.Leave(); MenuAsked?.Invoke(); };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var h = new WindowInteropHelper(this).Handle;
        Native.SetWindowLongPtr(h, Native.GWL_EXSTYLE, (IntPtr)((long)Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE) | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW));
        HwndSource.FromHwnd(h)!.AddHook((IntPtr _, int m, IntPtr _, IntPtr _, ref bool handled) =>
        {
            if (m != 0x21) return 0; // WM_MOUSEACTIVATE: take the click, not the focus
            handled = true;
            return 3;
        });
    }

    // ------------------------------------------------------------------ place

    public void Place(double? x, double? y)
    {
        var a = SystemParameters.WorkArea;
        double cx = x ?? a.Left + a.Width / 2, cy = y ?? a.Bottom - 46;
        double l = SystemParameters.VirtualScreenLeft, t = SystemParameters.VirtualScreenTop;
        cx = Math.Clamp(cx, l + 30, l + SystemParameters.VirtualScreenWidth - 30);
        cy = Math.Clamp(cy, t + 30, t + SystemParameters.VirtualScreenHeight - 30);
        (Left, Top) = (cx - Width / 2, cy - Height / 2);
    }

    /// <summary>Whether a screen point (pixels) is on the button. Any thread.</summary>
    public bool Covers(int x, int y) => _box.Contains(x, y);
    private Rect _box;

    private void Down(object s, MouseButtonEventArgs e)
    {
        // with the menu open, a click on the wheel closes it, and is not the start of a recording
        if (_menu != null || _list != null || Voice.Now - _left < 0.3) { _menu?.Leave(); _list?.Leave(); return; }
        _card?.Leave();
        Rest(true);
        Native.GetCursorPos(out _from);
        _at = new Point(Left, Top);
        (_down, _dragged) = (true, false);
        Pill.CaptureMouse();
        if (!_recording) Pressed?.Invoke();
        if (HasMenu) _hold.Start();
    }

    private void Drag(object s, MouseEventArgs e)
    {
        if (!_down) return;
        Native.GetCursorPos(out var p);
        if (_menu != null) { _menu.Slide(p); return; }
        var dpi = VisualTreeHelper.GetDpi(this);
        double dx = (p.X - _from.X) / dpi.DpiScaleX, dy = (p.Y - _from.Y) / dpi.DpiScaleY;
        if (!_dragged && Math.Abs(dx) + Math.Abs(dy) < 6) return;
        _dragged = true;
        _hold.Stop();
        (Left, Top) = (_at.X + dx, _at.Y + dy);
    }

    private void Hold()
    {
        _hold.Stop();
        if (!_down || _recording) return;
        EndNote();
        Held?.Invoke();
    }

    // ------------------------------------------------------------------ the menu around it, and the list beside it

    private Ring? _menu;
    private PhraseList? _list;
    private double _left;

    /// <summary>The middle of the button, and what its screen has around it, in WPF units.</summary>
    private (Point Middle, Rect Room) Around()
    {
        var middle = new Point(Left + Width / 2 + Shift.X * Size.ScaleX, Top + Height / 2);
        var p = Pill.PointToScreen(new Point(Pill.ActualWidth / 2, Pill.ActualHeight / 2));
        var a = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)p.X, (int)p.Y)).WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        return (middle, new Rect((a.Left - p.X) / dpi.DpiScaleX, (a.Top - p.Y) / dpi.DpiScaleY, a.Width / dpi.DpiScaleX, a.Height / dpi.DpiScaleY));
    }

    /// <summary>The menu opens; the mouse that holds the button may slide to one of its parts.</summary>
    internal void Open(IReadOnlyList<Ring.Entry> all)
    {
        if (all.Count == 0) return;
        _menu?.Leave();
        var (middle, room) = Around();
        _menu = new Ring(middle, Size.ScaleX, room, all, _down, _slim);
        _menu.Gone += () => { (_menu, _left) = (null, Voice.Now); Rest(); _frames.Wake(); };
        Rest();
        _frames.Wake();
    }

    /// <summary>One of these texts is to be chosen.</summary>
    internal void List(IReadOnlyList<string> all, Action<string> act)
    {
        _list?.Leave();
        var (middle, room) = Around();
        _list = new PhraseList(middle, Off, room, all, act);
        _list.Gone += () => { (_list, _left) = (null, Voice.Now); Rest(); _frames.Wake(); };
        Rest();
        _frames.Wake();
    }

    /// <summary>Half of the button's height, and some air.</summary>
    private double Off => (Round / 2 + 8) * Size.ScaleX;
    private Beside? _card;

    /// <summary>A card beside the button, which stays while the card does.</summary>
    /// <param name="make">With the middle of the button, the distance from it, and the room around it.</param>
    internal void Put(Func<Point, double, Rect, Beside> make)
    {
        _card?.Leave();
        if (!IsVisible) { Show(); Come(); Dispatcher.BeginInvoke(Box, DispatcherPriority.Loaded); }
        var (middle, room) = Around();
        var c = _card = make(middle, Off, room);
        c.Gone += () => { if (_card == c) _card = null; Rest(); _frames.Wake(); };
        Rest();
        _frames.Wake();
    }

    /// <summary>From its middle to its side and to its top, as it is at rest.</summary>
    internal Size Edge => new((_slim ? Long : Round) / 2 * Size.ScaleX, (_slim ? Thin : Round) / 2 * Size.ScaleX);

    internal void PutAway() => _card?.Leave();
    internal bool CardCovers(int x, int y) => _card is { } c && c.Covers(x, y);

    /// <summary>Tests.</summary>
    internal (Ring?, PhraseList?) Beside => (_menu, _list);
    internal void Perform(Act a) => _performer.Play(a);

    /// <summary>Tells for a moment what holding did; a click records already.</summary>
    public void Say(string text)
    {
        Note(text, 1.1);
        _brief = true;
    }

    private void Up(object s, MouseButtonEventArgs e)
    {
        _hold.Stop();
        if (!_down) return;
        _down = false;
        Pill.ReleaseMouseCapture();
        if (_menu != null) { _menu.Lift(); return; }
        if (_dragged) Moved?.Invoke(Left + Width / 2, Top + Height / 2);
        else if (_note != null && !_brief) EndNote();
        else { EndNote(); Clicked?.Invoke(); }
        Box();
    }

    private void Box()
    {
        if (!IsVisible) { _box = Rect.Empty; return; }
        var a = Pill.PointToScreen(new Point(0, 0));
        var b = Pill.PointToScreen(new Point(Pill.ActualWidth, Pill.ActualHeight));
        _box = new Rect(a, b);
    }

    // ------------------------------------------------------------------ looks

    /// <summary>Shown when there is something to write in; stays while recording.</summary>
    public void Want(bool on)
    {
        _wanted = on;
        Refresh();
    }

    private void Refresh()
    {
        var on = _wanted || _recording || _note != null || _card != null;
        if (on && !IsVisible)
        {
            Show();
            Come();
            Dispatcher.BeginInvoke(Box, DispatcherPriority.Loaded);
        }
        else if (!on && IsVisible && !_down && _open.X < 0.01 && _saying.X < 0.01) { _menu?.Leave(); _list?.Leave(); Hide(); _box = Rect.Empty; _performer.Stop(); _ripple.Stop(); _gone = Voice.Now; }
    }

    public void Recording(bool on)
    {
        _recording = on;
        if (on) { _note?.Stop(); _note = null; _menu?.Leave(); _list?.Leave(); _card?.Leave(); }
        Rest(true);
        AutomationProperties.SetName(this, on ? Lang.T("تموم شد، بنویس", "Done, write it") : IdleName);
        Refresh();
        _frames.Wake();
    }

    public void Finishing() => AutomationProperties.SetName(this, Lang.T("یه لحظه", "One moment"));

    /// <summary>The words appear where the user writes; the button shows only the voice.</summary>
    public void Text(string final, string partial) { }

    public void Note(string text, double seconds = 3.5)
    {
        _note?.Stop();
        _brief = false;
        Words.Text = text;
        Words.FlowDirection = text.Any(c => c is >= '\u0600' and <= '\u06ff') ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Words.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        AutomationProperties.SetName(this, text);
        _note = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        _note.Tick += (_, _) => EndNote();
        _note.Start();
        Rest();
        Refresh();
        _frames.Wake();
    }

    private void EndNote()
    {
        if (_note == null) return;
        _note?.Stop();
        _note = null;
        AutomationProperties.SetName(this, IdleName);
        Rest();
        _frames.Wake();
    }

    private bool Step(double dt)
    {
        var note = _note != null;
        var near = _down || Pill.IsMouseOver || _menu != null || _list != null || _card is not (null or Count);
        var width = note ? Math.Min((Width - 30) / Size.ScaleX, Words.DesiredSize.Width + 34) : _recording ? 138 : !_slim ? Round : near ? Longer : Long;
        var height = note || !_slim ? Round : _recording ? Listening : near ? Thicker : Thin;
        var moving = _gear.Step(_menu != null || _list != null ? 1 : 0, dt) | _open.Step(_recording ? 1 : 0, dt) | _wide.Step(width, dt) | _high.Step(height, dt) | _saying.Step(note ? 1 : 0, dt) | _touched.Step(_down || Pill.IsMouseOver ? 1 : 0, dt);
        // the place for the mouse is never smaller than the button is seen
        (Pill.Width, Pill.Height) = (_wide.X, _slim ? Math.Max(_high.X, 26) : _high.X);
        (Face.Width, Face.Height) = (Math.Max(0, _wide.X - 2), Math.Max(0, _high.X - 2));
        (Disc.Height, Disc.CornerRadius) = (_high.X, new CornerRadius(_high.X / 2));
        // it widens from its centre, but not out of the screen
        double half = (_wide.X / 2 + 6) * Size.ScaleX, centre = Left + Width / 2, l = SystemParameters.VirtualScreenLeft, r = l + SystemParameters.VirtualScreenWidth;
        Shift.X = !_slim && _wide.X <= Round + 1 || centre < l || centre > r ? 0 : (Math.Max(0, l + half - centre) + Math.Min(0, r - half - centre)) / Size.ScaleX;
        Words.Opacity = Math.Clamp(_saying.X, 0, 1);
        // see-through only while nothing happens; the microphone stays clear on any background
        Disc.Opacity = Line.Mix(_slim ? Math.Max(_opacity, 0.75) : _opacity, 1, Math.Clamp(Math.Max(Math.Max(_open.X, _saying.X), Math.Max(_touched.X, _gear.X)), 0, 1));
        Pill.Opacity = Line.Mix(Disc.Opacity, 1, 0.6);
        // it comes in: the disc fades in, and suddenly the microphone is there; the line opens from its middle and is drawn
        double t = Voice.Now - _came, unfold = _slim ? Motion.Ease.GetSplineProgress(Math.Clamp(t / 0.6, 0, 1)) : 1;
        if (_recording || note) (t, unfold) = (9, 1);
        Disc.Width = Math.Max(_high.X, _wide.X * unfold);
        Disc.Opacity *= 1 - Math.Pow(1 - Math.Clamp(t / (_slim ? 0.15 : 0.32), 0, 1), 2);
        var pop = Math.Clamp((t - 0.26) / 0.46, 0, 1);
        (Face.Size, Face.There) = (Line.Mix(0.35, 1, Motion.Pop.GetSplineProgress(pop)), Math.Min(1, pop / 0.3));
        (Face.Slim, Face.Moves, Face.Rip, Face.Seen) = (_slim, Greets, (Voice.Now - _rip) * 1.1 - 0.2, 1 - Math.Pow(1 - Math.Clamp((t - 0.25) / 0.9, 0, 1), 3));
        moving |= t < (_slim ? 1.2 : 0.75) || Voice.Now - _rip < 1.45;
        MarkAt.X = Shift.X + _wide.X / 2 - Round / 2;
        (Face.Open, Face.Shown, Face.Voice, Face.Pose, Face.Gear) = (_open.X, 1 - Words.Opacity, _recording ? _voice : null, _performer.Pose, Greets ? _gear.X : 0);
        Face.InvalidateVisual();
        // the small line has room for them only when it is larger; while speaking they are always seen
        var room = _slim ? Math.Clamp((_high.X - Thin) / (Thicker - Thin), 0, 1) : Face.There;
        Mark.Opacity = _translates ? Face.Shown * room : 0;
        MarkText.Text = _english ? "EN→FA" : "FA→EN";
        Badge.Opacity = _english && !_translates ? Math.Clamp(1 - _open.X * 2.5, 0, 1) * Face.Shown * Pill.Opacity * room : 0;
        if (!moving) Refresh();
        if (!moving || _recording) Box();
        return moving || _recording;
    }
}
