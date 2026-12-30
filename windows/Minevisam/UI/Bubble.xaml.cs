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
    internal double Open, Shown = 1;
    internal Voice? Voice;

    public BubbleFace() => (FlowDirection, IsHitTestVisible) = (FlowDirection.LeftToRight, false);

    protected override void OnRender(DrawingContext d)
    {
        if (Shown <= 0) return;
        double w = ActualWidth, h = ActualHeight, a = w - 44;
        d.PushOpacity(Shown);
        // the microphone goes, and the line grows out of its place
        double m = Math.Clamp(Open, 0, 1), c = w - 22;
        d.PushOpacity(Math.Min(1, m * 2));
        Line.Draw(d, 1, Line.Mix(c, Math.Min(a, 17), m), Line.Mix(c, Math.Max(a, 17), m), h / 2, 14, 4, 3, Voice);
        d.Pop();
        Line.Mic(d, c, h / 2, 1 - 0.4 * m, 1 - m * 2.2);
        Line.Stop(d, w - 23, h / 2, 12, Open * 2 - 1);
        d.Pop();
    }
}

/// <summary>The small floating button. Never takes the focus from the app the user writes in.</summary>
public partial class Bubble : Window, ITalk
{
    private const double Round = 46;

    public event Action? Clicked;
    public event Action? MenuAsked;
    /// <summary>Pressed for a while, in one place.</summary>
    public event Action? Held;
    /// <summary>Dragged to a new place (centre).</summary>
    public event Action<double, double>? Moved;

    private readonly Voice _voice;
    private readonly Spring _open = new(0, 260, 27), _wide = new(Round, 320, 31), _saying = new(0, 300, 34), _touched = new(0, 300, 34);
    private readonly Frames _frames;
    private bool _recording, _wanted;
    private Native.POINT _from;
    private Point _at;
    private bool _down, _dragged;
    private DispatcherTimer? _note;
    private readonly DispatcherTimer _hold = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private bool _brief, _english;
    private string IdleName => _translates ? Lang.T("نوشتن ترجمهٔ حرف‌هات. برای عوض کردن زبان نگهش دار.", "Write the translation of what you say. Hold to switch the speech language.") : Lang.T("نوشتن با صدا. برای عوض کردن زبان نگهش دار.", "Write by voice. Hold to switch the speech language.");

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
        AutomationProperties.SetName(this, IdleName);
        _hold.Tick += (_, _) => Hold();
        Pill.MouseLeftButtonDown += Down;
        Pill.MouseEnter += (_, _) => _frames.Wake();
        Pill.MouseLeave += (_, _) => _frames.Wake();
        Pill.MouseMove += Drag;
        Pill.MouseLeftButtonUp += Up;
        Pill.MouseRightButtonUp += (_, _) => MenuAsked?.Invoke();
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
        Native.GetCursorPos(out _from);
        _at = new Point(Left, Top);
        (_down, _dragged) = (true, false);
        Pill.CaptureMouse();
        _hold.Start();
    }

    private void Drag(object s, MouseEventArgs e)
    {
        if (!_down) return;
        Native.GetCursorPos(out var p);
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
        _down = false;
        Pill.ReleaseMouseCapture();
        Held?.Invoke();
    }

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
        var on = _wanted || _recording || _note != null;
        if (on && !IsVisible)
        {
            Show();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
            Dispatcher.BeginInvoke(Box, DispatcherPriority.Loaded);
        }
        else if (!on && IsVisible && !_down && _open.X < 0.01 && _saying.X < 0.01) { Hide(); _box = Rect.Empty; }
    }

    public void Recording(bool on)
    {
        _recording = on;
        if (on) { _note?.Stop(); _note = null; }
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
        Refresh();
        _frames.Wake();
    }

    private void EndNote()
    {
        if (_note == null) return;
        _note?.Stop();
        _note = null;
        AutomationProperties.SetName(this, IdleName);
        _frames.Wake();
    }

    private bool Step(double dt)
    {
        var note = _note != null;
        var width = note ? Math.Min((Width - 30) / Size.ScaleX, Words.DesiredSize.Width + 34) : _recording ? 138 : Round;
        var moving = _open.Step(_recording ? 1 : 0, dt) | _wide.Step(width, dt) | _saying.Step(note ? 1 : 0, dt) | _touched.Step(_down || Pill.IsMouseOver ? 1 : 0, dt);
        Pill.Width = _wide.X;
        // it widens from its centre, but not out of the screen
        double half = (_wide.X / 2 + 6) * Size.ScaleX, centre = Left + Width / 2, l = SystemParameters.VirtualScreenLeft, r = l + SystemParameters.VirtualScreenWidth;
        Shift.X = _wide.X <= Round + 1 || centre < l || centre > r ? 0 : (Math.Max(0, l + half - centre) + Math.Min(0, r - half - centre)) / Size.ScaleX;
        Words.Opacity = Math.Clamp(_saying.X, 0, 1);
        // see-through only while nothing happens; the microphone stays clear on any background
        Disc.Opacity = Line.Mix(_opacity, 1, Math.Clamp(Math.Max(Math.Max(_open.X, _saying.X), _touched.X), 0, 1));
        Pill.Opacity = Line.Mix(Disc.Opacity, 1, 0.6);
        MarkAt.X = Shift.X + _wide.X / 2 - Round / 2;
        (Face.Open, Face.Shown, Face.Voice) = (_open.X, 1 - Words.Opacity, _recording ? _voice : null);
        Face.InvalidateVisual();
        Mark.Opacity = _translates ? Face.Shown : 0;
        MarkText.Text = _english ? "EN→FA" : "FA→EN";
        Badge.Opacity = _english && !_translates ? Math.Clamp(1 - _open.X * 2.5, 0, 1) * Face.Shown * Pill.Opacity : 0;
        if (!moving) Refresh();
        if (!moving || _recording) Box();
        return moving || _recording;
    }
}
