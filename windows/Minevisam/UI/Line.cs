using System.Windows;
using System.Windows.Media;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>A value that moves like a weight on a spring, from the speed it has now.</summary>
internal sealed class Spring(double x, double stiffness, double damping)
{
    public double X = x, V;

    /// <summary>True while it moves.</summary>
    public bool Step(double to, double dt)
    {
        if (Line.Calm) { Jump(to); return false; }
        for (var i = 0; i < 4; i++)
        {
            V += (stiffness * (to - X) - damping * V) * dt / 4;
            X += V * dt / 4;
        }
        if (Math.Abs(to - X) < 0.002 && Math.Abs(V) < 0.02) Jump(to);
        return X != to;
    }

    public void Jump(double to) => (X, V) = (to, 0);
}

/// <summary>Calls back for every frame, but only while something moves.</summary>
internal sealed class Frames(Func<double, bool> step)
{
    private bool _on;
    private double _last;

    public void Wake()
    {
        if (_on) return;
        _on = true;
        _last = 0;
        CompositionTarget.Rendering += Tick;
    }

    private void Tick(object? s, EventArgs e)
    {
        var now = Voice.Now;
        var dt = _last == 0 ? 0.016 : Math.Clamp(now - _last, 0.0005, 0.032);
        _last = now;
        if (step(dt)) return;
        CompositionTarget.Rendering -= Tick;
        _on = false;
    }
}

/// <summary>
/// The app's one line, green to red: the end of the logo's «می» at m = 0, the voice at m = 1. The voice enters at the
/// right and runs to the left, as writing does. Elements that draw it must be left-to-right.
/// </summary>
internal static class Line
{
    private const int N = 120;
    private const string Shape = "M356,4 C326.2,4 302,-20.2 302,-50 C302,-79.8 326.2,-104 356,-104 C385.8,-104 410,-79.8 410,-50 C410,-20.2 385.8,4 356,4 C324.7,4 293.3,4 262,4 C224.3,4 188,23.8 188,58 C188,78 202.5,94.8 222,100 C244,105.9 258,127 258,150 C258,195 212.6,224 164,224 C106.8,224 63.1,174.8 58,116";
    private static readonly Color Green = Color.FromRgb(0x1F, 0xA3, 0x5B), Red = Color.FromRgb(0xE0, 0x39, 0x3E);
    private static readonly Point[] Mark = new Point[N];
    private static readonly double[] Envelope = new double[N];
    private static readonly Brush[] Colors = new Brush[N];
    private static readonly Brush RedBrush = Frozen(Red);
    private static readonly Dictionary<double, Pen[]> Pens = [];

    /// <summary>The user has turned Windows' animations off.</summary>
    public static bool Calm => !SystemParameters.ClientAreaAnimation;

    static Line()
    {
        var path = PathGeometry.CreateFromGeometry(Geometry.Parse(Shape));
        for (var i = 0; i < N; i++)
        {
            var u = i / (N - 1.0);
            path.GetPointAtFractionLength(u, out var p, out _);
            Mark[i] = new Point((p.X - 235) / 510, (p.Y - 110) / 510);
            Envelope[i] = Math.Pow(Math.Max(0, Math.Sin(Math.PI * u)), 0.8);
            var a = u < 0.5 ? Math.Clamp((u - 0.12) / 0.2, 0, 1) : 1 - Math.Clamp((u - 0.66) / 0.22, 0, 1);
            var c = u < 0.5 ? Green : Red;
            byte Part(byte x) => (byte)Mix(x, 255, a);
            Colors[i] = Frozen(Color.FromRgb(Part(c.R), Part(c.G), Part(c.B)));
        }
    }

    public static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    public static double Mix(double a, double b, double t) => a + (b - a) * t;

    private static Pen[] PensOf(double width)
    {
        width = Math.Round(width, 1);
        if (Pens.TryGetValue(width, out var p)) return p;
        p = Array.ConvertAll(Colors, c =>
        {
            var pen = new Pen(c, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            return pen;
        });
        return Pens[width] = p;
    }

    /// <param name="x0">Where the line ends (left).</param>
    /// <param name="x1">Where it starts (right).</param>
    /// <param name="voice">Null when at rest, with the height <paramref name="rest"/>.</param>
    /// <param name="mark">Size of the «می» around (<paramref name="markX"/>, <paramref name="cy"/>), 0 for none.</param>
    public static void Draw(DrawingContext d, double m, double x0, double x1, double cy, double height, double waves, double stroke,
        Voice? voice = null, double rest = 0, double mark = 0, double markX = 0)
    {
        var now = Voice.Now;
        var phase = voice == null ? 1.2 : Calm ? 0 : now * 7.5 % (2 * Math.PI);
        var end = voice?.Stopped ?? 0;
        var bump = end != 0 ? (now - end) * 1.9 % 1.3 - 0.15 : 0;
        var pens = PensOf(stroke);
        var before = new Point();
        for (var i = 0; i < N; i++)
        {
            var u = i / (N - 1.0);
            var a = rest;
            if (voice != null)
            {
                a = voice.At(now - u * 0.45);
                if (end != 0) a += 0.3 * Math.Exp(-(u - bump) * (u - bump) * 90);
            }
            var p = new Point(Mix(x1, x0, u), cy - Envelope[i] * a * height * Math.Sin(u * waves * 2 * Math.PI - phase));
            if (mark > 0) p = new Point(Mix(markX + Mark[i].X * mark, p.X, m), Mix(cy + Mark[i].Y * mark, p.Y, m));
            if (i > 0) d.DrawLine(pens[i], before, p);
            before = p;
        }
        if (mark <= 0 || m >= 0.4) return;
        d.PushOpacity(1 - Math.Max(0, m) * 2.5);
        foreach (var dot in (double[])[208, 134]) d.DrawEllipse(RedBrush, null, new Point(markX + (dot - 235) / 510 * mark, cy + 202.0 / 510 * mark), 1.75 * mark / 30, 1.75 * mark / 30);
        d.Pop();
    }

    private static readonly Brush GreenBrush = Frozen(Green);
    private static readonly Pen RedPen = Frozen(new Pen(RedBrush, 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
    private static readonly Geometry Cradle = Frozen(Geometry.Parse("M-9.6,-3 V-2 A9.6,9.6 0 0 0 9.6,-2 V-3 M0,7.6 V12.4 M-4.6,12.6 H4.6"));
    private static readonly Geometry Face = Frozen(Geometry.Parse("M-6.6,-7.4 V-2 A6.6,6.6 0 0 0 6.6,-2 V-7.4 A6.6,6.6 0 0 0 -6.6,-7.4 Z"));
    private static T Frozen<T>(T x) where T : Freezable { x.Freeze(); return x; }

    /// <summary>The microphone of the floating button, 28 high: white with two green eyes, red below.</summary>
    public static void Mic(DrawingContext d, double cx, double cy, double size, double alpha)
    {
        if (alpha <= 0) return;
        d.PushOpacity(Math.Min(1, alpha));
        d.PushTransform(new MatrixTransform(size, 0, 0, size, cx, cy));
        d.DrawGeometry(null, RedPen, Cradle);
        d.DrawGeometry(Brushes.White, null, Face);
        d.DrawEllipse(GreenBrush, null, new Point(-2.7, -5.8), 1.6, 1.6);
        d.DrawEllipse(GreenBrush, null, new Point(2.7, -5.8), 1.6, 1.6);
        d.Pop();
        d.Pop();
    }

    /// <summary>The white stop square, growing in as <paramref name="show"/> goes from 0 to 1.</summary>
    public static void Stop(DrawingContext d, double cx, double cy, double size, double show)
    {
        if (show <= 0) return;
        show = Math.Min(1, show);
        var k = size * (0.6 + 0.4 * show);
        d.PushOpacity(show);
        d.DrawRoundedRectangle(Brushes.White, null, new Rect(cx - k / 2, cy - k / 2, k, k), k * 0.24, k * 0.24);
        d.Pop();
    }
}

/// <summary>The app's icon where it is small: only the «می».</summary>
internal sealed class SmallIcon : FrameworkElement
{
    private static readonly Brush Back = Line.Frozen(Color.FromRgb(0x0E, 0x15, 0x12));
    public SmallIcon() => FlowDirection = FlowDirection.LeftToRight;

    protected override void OnRender(DrawingContext d)
    {
        var s = ActualWidth;
        d.DrawRoundedRectangle(Back, null, new Rect(0, 0, s, s), s * 0.22, s * 0.22);
        Line.Draw(d, 0, 0, 0, s / 2, 0, 0, s * 0.075, mark: s * 0.78, markX: s / 2);
    }
}
