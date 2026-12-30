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
    private static readonly Pen RedPen = Round(RedBrush, 2.6), GladPen = Round(GreenBrush, 1.4), LipPen = Round(GreenBrush, 1.3);
    private static readonly Geometry Foot = Frozen(Geometry.Parse("M0,7.6 V12.4 M-4.6,12.6 H4.6"));
    private static T Frozen<T>(T x) where T : Freezable { x.Freeze(); return x; }
    private static Pen Round(Brush b, double width) => Frozen(new Pen(b, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round });

    private static Geometry Shaped(Point from, bool filled, Action<StreamGeometryContext> draw)
    {
        var g = new StreamGeometry();
        using (var c = g.Open()) { c.BeginFigure(from, filled, filled); draw(c); }
        return Frozen(g);
    }

    /// <summary>
    /// The microphone of the floating button, 28 high: white with green eyes and a green smile, red below; as in design/mascot.js.
    /// </summary>
    /// <param name="g">How far it has become a wheel, while the menu is open; the face stays.</param>
    public static void Mic(DrawingContext d, double cx, double cy, double size, double alpha, Pose p, double g = 0)
    {
        if (alpha <= 0) return;
        g = Math.Clamp(g, 0, 1);
        var at = new Matrix();
        at.ScaleAt(2 - p.Tall, p.Tall, 0, 12.6);
        at.RotateAt(p.Lean, 0, 12.6);
        at.Scale(size, size);
        at.Translate(cx, cy - p.Rise * size);
        d.PushOpacity(Math.Min(1, alpha));
        d.PushTransform(new MatrixTransform(at));
        // each arm is the cradle's own end: it reaches up and out, and swings from the elbow
        var l = new Point(-Mix(9.6, 13.2, p.LeftArm) + p.LeftX, Mix(-3, -10.5, p.LeftArm) + p.HandsY * p.LeftArm);
        var r = new Point(Mix(9.6, 13.2, p.RightArm) + p.RightX, Mix(-3, -10.5, p.RightArm) + p.HandsY * p.RightArm);
        if (g < 1)
        {
            d.PushOpacity(1 - g);
            d.PushTransform(new ScaleTransform(1 - 0.5 * g, 1 - 0.5 * g)); // the red goes behind the wheel
            d.DrawGeometry(null, RedPen, Shaped(l, false, c =>
            {
                c.QuadraticBezierTo(new Point(-Mix(9.6, 11.2, p.LeftArm), Mix(-2.6, -3, p.LeftArm)), new Point(-9.6, -2), true, true);
                c.ArcTo(new Point(9.6, -2), new Size(9.6, 9.6), 0, false, SweepDirection.Counterclockwise, true, true);
                c.QuadraticBezierTo(new Point(Mix(9.6, 11.2, p.RightArm), Mix(-2.6, -3, p.RightArm)), r, true, true);
            }));
            d.DrawGeometry(null, RedPen, Foot);
            d.Pop();
            d.Pop();
        }
        if (g > 0) d.DrawGeometry(Brushes.White, null, Wheel(g)); else d.DrawRoundedRectangle(Brushes.White, null, new Rect(-6.6, -14, 13.2, 18.6), 6.6, 6.6);
        foreach (var (up, hand) in new[] { (p.LeftArm, l), (p.RightArm, r) })
            if (up > 0.3) { var k = Mix(1.3, 2.3, Act.Smooth(up * 2 - 0.6)); d.DrawEllipse(RedBrush, null, hand, k, k); }
        foreach (var side in new[] { -1, 1 })
        {
            double ex = side * 2.75 + p.LookX * 0.8, ey = Mix(-6.4, -2.2, g) + p.LookY, open = Math.Max(side < 0 ? p.Left : p.Right, 0.24); // a shut eye is still a line
            if (p.Glad < 1) { d.PushOpacity(1 - p.Glad); d.DrawEllipse(GreenBrush, null, new Point(ex, ey), 1.95, 1.95 * open); d.Pop(); }
            if (p.Glad <= 0) continue;
            d.PushOpacity(p.Glad);
            d.DrawGeometry(null, GladPen, Shaped(new Point(ex - 2, ey - 0.05), false, c => c.ArcTo(new Point(ex + 2, ey - 0.05), new Size(2.15, 2.1), 0, false, SweepDirection.Clockwise, true, true)));
            d.Pop();
        }
        d.DrawGeometry(GreenBrush, LipPen, Mouth(p, 4.6 * g));
        d.Pop();
        d.Pop();
    }

    /// <summary>One shape for all of it: a smile has its two lips in one place, a grin opens them, a yawn makes them round.</summary>
    private static Geometry Mouth(Pose p, double lower)
    {
        double m = p.Mouth, x = p.LookX * 0.4, y = Mix(-2, -0.7, m) + p.LookY * 0.3 + lower;
        double w = Mix(2.5 * (0.72 + 0.28 * p.Smile) + 0.3 * p.Grin, 1.35, m), k = w * Mix(0.55, 1, m);
        double up = Mix(Mix(1.75 * p.Smile, 0.5, p.Grin), -2.1, m), low = Mix(Mix(1.75 * p.Smile, 3.9, p.Grin), 2.1, m), l = y + 0.3 * p.Smirk, r = y - 1.1 * p.Smirk;
        return Shaped(new Point(x - w, l), true, c =>
        {
            c.BezierTo(new Point(x - k, l + up), new Point(x + k, r + up), new Point(x + w, r), true, true);
            c.BezierTo(new Point(x + k, r + low), new Point(x - k, l + low), new Point(x - w, l), true, true);
        });
    }

    /// <summary>From the capsule of the microphone (0) to a wheel with eight teeth (1).</summary>
    private static Geometry Wheel(double g)
    {
        var all = new Point[144];
        for (var i = 0; i < all.Length; i++)
        {
            double a = i * 2 * Math.PI / all.Length, dx = Math.Abs(Math.Cos(a)), dy = Math.Abs(Math.Sin(a)), flat = 6.6 / Math.Max(dx, 0.001);
            var capsule = flat * dy <= 2.7 ? flat : 2.7 * dy + Math.Sqrt(6.6 * 6.6 - 2.7 * 2.7 * dx * dx);
            var tooth = 11.4 + 1.7 * Math.Clamp(Math.Sin(8 * a + Math.PI / 2 + (1 - g) * 2.4) * 2.2, -1, 1); // it turns into its place
            var r = Mix(capsule, tooth, g);
            all[i] = new Point(r * Math.Cos(a), r * Math.Sin(a) - 4.7 * (1 - g));
        }
        return Shaped(all[0], true, c => c.PolyLineTo(all, true, true));
    }

    /// <summary>
    /// The microphone on its way (<paramref name="m"/> 0 to 1) to the line that shows the voice, from <paramref name="start"/> to
    /// <paramref name="end"/>: the eyes run into its green end, the body becomes the white middle, and the cradle rolls out into the red
    /// end. <see cref="Draw"/> draws the line itself.
    /// </summary>
    public static void Melt(DrawingContext d, double cx, double cy, double start, double end, double m)
    {
        double go = Act.Smooth(m / 0.85), alpha = 1 - Act.Smooth((m - 0.6) / 0.35);
        if (alpha <= 0) return;
        double On(double u) => start + (end - start) * u;
        d.PushOpacity(alpha);
        var cradle = Enumerable.Range(0, 25).Select(i =>
        {
            var t = i / 24.0;
            var u = end < start ? Mix(1, 0.62, t) : Mix(0.62, 1, t);
            return new Point(Mix(cx - 9.6 * Math.Cos(Math.PI * t), On(u), go), cy + Mix(-2 + 9.6 * Math.Sin(Math.PI * t), 0, go));
        }).ToArray();
        d.DrawGeometry(null, Round(RedBrush, Mix(2.6, 4, go)), Shaped(cradle[0], false, c => c.PolyLineTo(cradle, true, true)));
        var foot = 1 - go * 2.2;
        if (foot > 0)
        {
            d.PushOpacity(foot);
            d.DrawLine(RedPen, new Point(cx, cy + 7.6), new Point(cx, cy + 7.6 + 4.8 * foot));
            d.DrawLine(RedPen, new Point(cx - 4.6 * foot, cy + 7.6 + 5 * foot), new Point(cx + 4.6 * foot, cy + 7.6 + 5 * foot));
            d.Pop();
        }
        double half = Mix(6.6, 2, go);
        d.DrawRoundedRectangle(Brushes.White, null, new Rect(
            new Point(Mix(cx - 6.6, Math.Min(On(0.28), On(0.68)), go), cy + Mix(-14, -2, go)), new Point(Mix(cx + 6.6, Math.Max(On(0.28), On(0.68)), go), cy + Mix(4.6, 2, go))), half, half);
        var far = end < start ? 1 : -1; // the eye that is nearer to the green end
        var y = cy + Mix(-6.4, 0, go);
        Point a = new(Mix(cx + far * 2.75, On(0.03), go), y), b = new(Mix(cx - far * 2.75, On(0.24), go), y);
        d.DrawEllipse(GreenBrush, null, a, 1.95, 1.95);
        d.DrawEllipse(GreenBrush, null, b, 1.95, 1.95);
        d.PushOpacity(Act.Smooth(go * 2 - 0.7));
        d.DrawLine(Round(GreenBrush, 3.9), a, b);
        d.Pop();
        if (go < 1 / 3.0)
        {
            d.PushOpacity(1 - go * 3);
            d.PushTransform(new TranslateTransform(cx, cy));
            d.DrawGeometry(GreenBrush, LipPen, Mouth(Act.Still, 0));
            d.Pop();
            d.Pop();
        }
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
