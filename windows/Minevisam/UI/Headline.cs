using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>
/// «You talk, I write», with the logo as its last word: <see cref="Write"/> writes it as a pen goes, and then come the dots. As on the
/// website and on the phone.
/// </summary>
public sealed class Headline : FrameworkElement
{
    // the pen's way through «می‌نویسم», as in the phone's res/values/logo.xml
    private const string Way = "M872.0 0.0C852.1 0.0 836.0 -16.1 836.0 -36.0C836.0 -55.9 852.1 -72.0 872.0 -72.0C891.9 -72.0 908.0 -55.9 908.0 -36.0C908.0 -16.1 891.9 -0.0 872.0 0.0C850.0 0.0 828.0 -0.0 806.0 0.0C770.0 0.0 806.0 -70.0 770.0 -70.0C734.1 -70.0 767.9 -0.0 732.0 0.0C684.0 0.0 742.0 -92.0 694.0 -92.0C646.2 -92.0 701.8 -0.0 654.0 0.0C633.3 0.0 612.7 -0.0 592.0 0.0C569.9 0.0 552.0 -17.9 552.0 -40.0C552.0 -62.1 569.9 -80.0 592.0 -80.0C614.1 -80.0 632.0 -62.1 632.0 -40.0C632.0 11.6 611.4 64.0 566.0 64.0C519.9 64.0 479.0 33.9 486.0 -6.0C492.1 -40.8 486.4 -78.0 458.0 -78.0C417.5 -78.0 464.5 -0.0 424.0 0.0C394.2 0.0 420.8 -58.0 391.0 -58.0C361.2 -58.0 387.8 -0.0 358.0 0.0C320.7 0.0 362.3 -72.0 325.0 -72.0C287.7 -72.0 329.3 -0.0 292.0 0.0C262.2 0.0 288.8 -58.0 259.0 -58.0C229.2 -58.0 253.8 -0.0 224.0 0.0C208.0 0.0 192.0 -0.0 176.0 0.0C155.0 0.0 138.0 -17.0 138.0 -38.0C138.0 -59.0 155.0 -76.0 176.0 -76.0C197.0 -76.0 214.0 -59.0 214.0 -38.0C214.0 -16.6 195.7 -0.0 174.0 0.0C146.0 0.0 122.0 20.7 122.0 48.0C122.0 76.7 122.0 105.3 122.0 134.0";
    private const double Font = 33, Lines = 48, Baseline = 34, Logo = 172 / 815.0, Gap = 12;
    private static readonly Color Green = Color.FromRgb(0x1F, 0xA3, 0x5B), Red = Color.FromRgb(0xE0, 0x39, 0x3E), White = Colors.White, Clear = Color.FromArgb(0, 255, 255, 255);
    private static readonly PathGeometry Whole = PathGeometry.CreateFromGeometry(Geometry.Parse(Way));
    private static readonly Point[] Points = [.. Enumerable.Range(0, 700).Select(i => { Whole.GetPointAtFractionLength(i / 699.0, out var p, out _); return p; })];
    private static readonly Pen[] Light = [Pen(25, (Green, 0.47), (Red, 0.546)), Pen(16.5, (Clear, 0.203), (White, 0.247), (White, 0.47), (Clear, 0.546))], Dark = [Pen(25, (Green, 0.203), (White, 0.247), (White, 0.47), (Red, 0.546))];

    private readonly Frames _frames;
    private double _from = double.NaN;

    public static readonly DependencyProperty InkProperty = DependencyProperty.Register(nameof(Ink), typeof(Brush), typeof(Headline), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public Brush Ink { get => (Brush)GetValue(InkProperty); set => SetValue(InkProperty, value); }

    /// <summary>When everything on it is written, in seconds; then the button comes.</summary>
    internal static double Written => Lang.En ? 0.95 : 1.85;

    public Headline()
    {
        (FlowDirection, HorizontalAlignment) = (FlowDirection.LeftToRight, HorizontalAlignment.Left);
        AutomationProperties.SetName(this, Lang.T("تو حرف بزن، من می‌نویسم", "You talk, I write."));
        _frames = new Frames(_ => { InvalidateVisual(); return Voice.Now - _from < 2; });
    }

    /// <summary>Writes it now.</summary>
    internal void Write()
    {
        if (Line.Calm) return;
        _from = Voice.Now;
        _frames.Wake();
    }

    private static Pen Pen(double width, params (Color Color, double At)[] colors)
    {
        var b = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(910, 0), EndPoint = new Point(122, 0), GradientStops = new GradientStopCollection(colors.Select(c => new GradientStop(c.Color, c.At))) };
        var p = new Pen(b, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        p.Freeze();
        return p;
    }

    private FormattedText Words(string t) => new(t, CultureInfo.InvariantCulture, Lang.Flow, new Typeface((FontFamily)FindResource("Vazir"), FontStyles.Normal, FontWeights.Light, FontStretches.Normal), Font, Ink, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    protected override Size MeasureOverride(Size room) => new(Lang.En ? Math.Max(Words("You talk,").Width, Words("I write.").Width) + 4 : Math.Max(Words("تو حرف بزن،").Width, Words("من").Width + Gap + 815 * Logo) + 4, 2 * Lines + 14);

    protected override void OnRender(DrawingContext d)
    {
        var t = double.IsNaN(_from) ? 100 : Voice.Now - _from;
        double w = ActualWidth;
        // where the words begin: in Persian their point is the right end
        void Say(string s, int line, double after, double time)
        {
            var f = Words(s);
            var x = Lang.En ? 0 : w;
            var u = Math.Clamp((t - after) / time, 0, 1);
            if (u <= 0) return;
            if (u < 1)
            {
                // they appear as they are written, with a soft end
                double soft = f.Width * 0.2, at = Motion.Pen.GetSplineProgress(u) * (f.Width + soft);
                var (from, to) = Lang.En ? (at - soft, at) : (w - at + soft, w - at);
                d.PushOpacityMask(new LinearGradientBrush(Colors.Black, Colors.Transparent, new Point(from, 0), new Point(to, 0)) { MappingMode = BrushMappingMode.Absolute });
            }
            d.DrawText(f, new Point(x, line * Lines + Baseline - f.Baseline));
            if (u < 1) d.Pop();
        }
        // a mask covers only what is drawn under it: the same size for both lines
        if (Lang.En) { Say("You talk,", 0, 0.05, 0.5); Say("I write.", 1, 0.4, 0.5); return; }
        Say("تو حرف بزن،", 0, 0.05, 0.5);
        Say("من", 1, 0.4, 0.3);
        var left = w - Words("من").Width - Gap - 815 * Logo;
        d.PushTransform(new MatrixTransform(Logo, 0, 0, Logo, left - 108 * Logo, Lines + Baseline));
        var done = Motion.Pen.GetSplineProgress(Math.Clamp((t - 0.55) / 1.25, 0, 1));
        if (t > 0.55)
        {
            Geometry line = Whole;
            if (done < 1)
            {
                var g = new StreamGeometry();
                using (var c = g.Open()) { c.BeginFigure(Points[0], false, false); c.PolyLineTo(Points[..Math.Max(2, (int)(done * Points.Length))], true, true); }
                line = g;
            }
            foreach (var p in Theme.IsDark ? Dark : Light) d.DrawGeometry(null, p, line);
        }
        d.PushOpacity(Math.Clamp((t - 1.7) / 0.18, 0, 1));
        void Dot(double x, double y, double r, Color c) => d.DrawEllipse(Line.Frozen(c), null, new Point(x, y), r, r);
        Dot(789, 56, 15.5, Green); Dot(751, 56, 15.5, Green); Dot(452, 62, 15.5, Red); Dot(414, 62, 15.5, Red);
        Dot(694, -136, 15.5, Theme.IsDark ? White : Green);
        if (!Theme.IsDark) Dot(694, -136, 11, White);
        d.Pop();
        d.Pop();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);
    private sealed class Peer(Headline h) : FrameworkElementAutomationPeer(h)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
    }
}
