using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>How the microphone stands at one moment. Lengths are in the microphone's own units, 28 high; the plain one stands still.</summary>
internal readonly record struct Pose()
{
    /// <summary>Where the eyes look, from the middle.</summary>
    public double LookX { get; init; }
    public double LookY { get; init; }
    /// <summary>How open each eye is: 1 is normal, a bit more is surprised.</summary>
    public double Left { get; init; } = 1;
    public double Right { get; init; } = 1;
    /// <summary>The eyes smile, as two arcs.</summary>
    public double Glad { get; init; }
    /// <summary>The size of the smile; then how far it opens to a grin, how round it is for a yawn, and how crooked.</summary>
    public double Smile { get; init; } = 1;
    public double Grin { get; init; }
    public double Mouth { get; init; }
    public double Smirk { get; init; }
    /// <summary>The arms, the cradle's own ends: 0 is down, 1 is up; then how far the hands are from there.</summary>
    public double LeftArm { get; init; }
    public double RightArm { get; init; }
    public double LeftX { get; init; }
    public double RightX { get; init; }
    public double HandsY { get; init; }
    public double Rise { get; init; }
    /// <summary>Around the foot, in degrees.</summary>
    public double Lean { get; init; }
    public double Tall { get; init; } = 1;
}

/// <summary>What the microphone does by itself while nobody touches the button; as in design/MASCOT.md, Act.kt and mascot.js.</summary>
/// <param name="Time">Seconds.</param>
/// <param name="At">The pose, for the way through it, 0 to 1.</param>
internal sealed record Act(string Name, double Time, Func<double, Pose> At)
{
    public static readonly Pose Still = new();

    /// <summary>Waves one hand; the eyes go to the hand and then to the reader.</summary>
    public static readonly Act Wave = new("Wave", 2.0, t =>
    {
        var up = During(t, 0, 1, 0.18);
        var swing = up * Swing(t, 0.16, 0.84, 3) * Smooth((t - 0.12) / 0.1);
        var look = up * (1 - Smooth((t - 0.45) / 0.12));
        var o = Blink(t, 0.66);
        return new() { LookX = 1.5 * look, LookY = -1.3 * look, Left = o, Right = o, Smile = 1 + 0.25 * up, Grin = 0.75 * During(t, 0.1, 0.9, 0.12), RightArm = up, RightX = 2.6 * swing, HandsY = 0.5 * Math.Abs(swing), Lean = 3 * up };
    });

    public static readonly Act[] All =
    [
        // looks to one side, to the other, and blinks
        new("Look", 2.2, t =>
        {
            var x = -1.9 * During(t, 0.06, 0.4, 0.07) + 1.9 * During(t, 0.4, 0.76, 0.07);
            var o = Blink(t, 0.07) * Blink(t, 0.4) * Blink(t, 0.85);
            return new() { LookX = x, LookY = -0.5 * Math.Abs(x) / 1.9, Left = o, Right = o, Smile = 1 - 0.35 * Math.Abs(x) / 1.9 };
        }),
        Wave,
        // waves both, glad to see somebody
        new("WaveBoth", 2.0, t =>
        {
            var up = During(t, 0, 1, 0.15);
            var swing = up * Swing(t, 0.14, 0.86, 4) * Smooth((t - 0.1) / 0.1);
            return new() { Glad = During(t, 0.1, 0.9, 0.08), Smile = 1 + 0.4 * up, Grin = During(t, 0.08, 0.92, 0.1), LeftArm = up, RightArm = up, LeftX = -2.4 * swing, RightX = 2.4 * swing, HandsY = 0.5 * Math.Abs(swing), Rise = 1.2 * up * Math.Abs(swing) };
        }),
        // stretches, with a yawn
        new("Yawn", 2.8, t =>
        {
            var s = During(t, 0.08, 0.8, 0.24);
            var o = (1 - 0.88 * During(t, 0.12, 0.74, 0.14)) * Blink(t, 0.86);
            return new() { Left = o, Right = o, Mouth = During(t, 0.16, 0.7, 0.16), LeftArm = s, RightArm = s, LeftX = 2.6 * s, RightX = -2.6 * s, HandsY = -4.2 * s, Tall = 1 + 0.1 * s, Lean = 4 * s * Swing(t, 0.3, 0.7, 1) };
        }),
        // two small hops
        new("Hop", 1.5, t =>
        {
            double Hop(double a) => (t - a) / 0.26 is >= 0 and <= 1 and var u ? 4 * u * (1 - u) : 0;
            var h = Math.Max(Hop(0.16), Hop(0.52));
            var low = Math.Max(Math.Max(During(t, 0.02, 0.18, 0.08), During(t, 0.4, 0.54, 0.06)), During(t, 0.77, 0.95, 0.08));
            return new() { LookY = -h, Left = 1 + 0.2 * h, Right = 1 + 0.2 * h, Smile = 1 + 0.2 * h, Grin = h, LeftArm = 0.75 * h, RightArm = 0.75 * h, Rise = 4 * h, Tall = 1 + 0.05 * h - 0.13 * low };
        }),
        // sways from side to side, one hand up and then the other
        new("Dance", 2.6, t =>
        {
            var s = During(t, 0, 1, 0.12) * Swing(t, 0.04, 0.96, 3);
            return new() { LookX = s, Glad = During(t, 0.08, 0.92, 0.06), Smile = 1 + 0.3 * During(t, 0.08, 0.92, 0.1), Grin = 0.7 * Math.Abs(s), LeftArm = Smooth(-s), RightArm = Smooth(s), Lean = 10 * s, Rise = 0.9 * Math.Abs(s) };
        }),
        // leans over and winks
        new("Wink", 1.5, t =>
        {
            var on = During(t, 0.04, 0.94, 0.18);
            return new() { LookX = 0.7 * on, Right = 1 - 0.88 * During(t, 0.36, 0.66, 0.07), Left = 1 + 0.12 * on, Smile = 1 + 0.15 * on, Smirk = on, RightArm = 0.55 * on, Lean = 9 * on };
        }),
        // nods off, and wakes with a start
        new("Doze", 3.2, t =>
        {
            var sleepy = Smooth(t / 0.4) * (1 - Smooth((t - 0.66) / 0.03));
            var awake = During(t, 0.67, 0.94, 0.06);
            var o = (1 - 0.88 * sleepy + 0.3 * awake) * Blink(t, 0.9);
            return new() { LookX = 1.9 * During(t, 0.76, 0.88, 0.03), LookY = 1.6 * sleepy, Left = o, Right = o, Smile = 1 - 0.75 * sleepy, Mouth = 0.6 * During(t, 0.67, 0.84, 0.04), LeftArm = 0.35 * awake, RightArm = 0.35 * awake, Lean = -11 * sleepy, Tall = 1 - 0.05 * sleepy, Rise = 2 * During(t, 0.66, 0.76, 0.05) };
        }),
    ];

    internal static double Smooth(double t) => Math.Clamp(t, 0, 1) is var x ? x * x * (3 - 2 * x) : 0;
    /// <summary>1 between a and b, and on the way there and back for <paramref name="ramp"/> inside them.</summary>
    private static double During(double t, double a, double b, double ramp) => Smooth((t - a) / ramp) * Smooth((b - t) / ramp);
    /// <summary>So many whole swings from a to b.</summary>
    private static double Swing(double t, double a, double b, int times) => t <= a || t >= b ? 0 : Math.Sin((t - a) / (b - a) * times * 2 * Math.PI);
    /// <summary>Shut for a moment around <paramref name="at"/>.</summary>
    private static double Blink(double t, double at) => 1 - 0.88 * (1 - Math.Min(1, Math.Abs(t - at) / 0.045));
}

/// <summary>Lets a microphone do something by itself, now and then: first after some seconds, then after others. Nothing is drawn or computed in between.</summary>
/// <param name="changed">Draws it again.</param>
/// <param name="may">Asked before each time.</param>
internal sealed class Performer
{
    /// <summary>After so many without a touch, about ten minutes, it moves less often: nobody is looking.</summary>
    private const int Lively = 20;
    private readonly DispatcherTimer _begin = new(DispatcherPriority.Background), _step = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly double _first, _least, _most;
    private readonly Action _changed;
    private readonly Queue<Act> _next = new();
    private int _acts;
    private Act? _act;
    private double _from;

    public Pose Pose { get; private set; } = Act.Still;

    public Performer(double first, double least, double most, Action changed, Func<bool> may)
    {
        (_first, _least, _most, _changed) = (first, least, most, changed);
        _begin.Tick += (_, _) => { if (!Saving && may()) Play(); else Rest(); };
        _step.Tick += (_, _) =>
        {
            var t = (Voice.Now - _from) / _act!.Time;
            if (t >= 1) { Rest(); return; }
            Set(_act.At(t));
        };
    }

    private void Set(Pose p)
    {
        if (p == Pose) return; // it also stands still in between
        Pose = p;
        _changed();
    }

    /// <summary>Every one of them comes once, in another order each time, before one comes again.</summary>
    private Act Turn()
    {
        if (_next.Count == 0)
        {
            var all = Act.All.ToArray();
            Random.Shared.Shuffle(all);
            if (all[0] == _act) Array.Reverse(all);
            foreach (var a in all) _next.Enqueue(a);
        }
        return _next.Dequeue();
    }

    public void Play(Act? a = null)
    {
        Stop();
        _acts++;
        _act = a ?? Turn();
        _from = Voice.Now;
        _step.Start();
    }

    /// <summary>Stands still.</summary>
    public void Stop()
    {
        _begin.Stop();
        _step.Stop();
        Set(Act.Still);
    }

    /// <summary>Stands still, and waits for the next time; <paramref name="anew"/>: as if it had just come.</summary>
    public void Rest(bool anew = false)
    {
        Stop();
        if (anew) _acts = 0;
        if (Line.Calm) return;
        _begin.Interval = TimeSpan.FromSeconds(_acts == 0 ? _first : (_least + Random.Shared.NextDouble() * (_most - _least)) * (_acts < Lively ? 1 : 4));
        _begin.Start();
    }

    [StructLayout(LayoutKind.Sequential)] private struct Power { public byte Line, Battery, Percent, Saver; public int Left, Full; }
    [DllImport("kernel32.dll")] private static extern bool GetSystemPowerStatus(out Power p);
    /// <summary>Windows' battery saver is on.</summary>
    private static bool Saving => GetSystemPowerStatus(out var p) && p.Saver == 1;
}

/// <summary>The microphone on the first page, on its dark disc as in the floating button. A click: it does the next thing.</summary>
public sealed class Buddy : FrameworkElement
{
    private readonly Performer _performer;
    private readonly ScaleTransform _size = new();
    /// <summary>It moves by itself (a setting).</summary>
    internal bool Greets { get; set { field = value; Follow(); } }
    /// <summary>Tests: at this moment.</summary>
    internal Pose? Posed { get; set { field = value; InvalidateVisual(); } }

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(Buddy), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    public Buddy()
    {
        FlowDirection = FlowDirection.LeftToRight;
        (RenderTransform, RenderTransformOrigin) = (_size, new Point(0.5, 0.5));
        _performer = new Performer(12, 10, 20, InvalidateVisual, () => IsVisible && Window.GetWindow(this) is { IsActive: true });
        IsVisibleChanged += (_, _) => Follow();
        Unloaded += (_, _) => _performer.Stop();
        MouseLeftButtonUp += (_, _) => { if (Greets && !Line.Calm) _performer.Play(); };
    }

    private void Follow() { if (IsVisible && Greets) _performer.Rest(true); else _performer.Stop(); }

    /// <summary>Comes after so many seconds, and waves.</summary>
    internal void Arrive(double after)
    {
        if (Line.Calm) return;
        Motion.Come(this, OpacityProperty, 0, 1, after, 0.4, Motion.Ease);
        Motion.Come(_size, ScaleTransform.ScaleXProperty, 0.7, 1, after, 0.4, Motion.Ease);
        Motion.Come(_size, ScaleTransform.ScaleYProperty, 0.7, 1, after, 0.4, Motion.Ease);
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(after + 0.6) };
        t.Tick += (_, _) => { t.Stop(); if (IsVisible && Greets) _performer.Play(Act.Wave); };
        t.Start();
    }

    protected override void OnRender(DrawingContext d)
    {
        var s = ActualWidth / 44;
        d.DrawEllipse(Fill, null, new Point(22 * s, 22 * s), 22 * s, 22 * s);
        Line.Mic(d, 22 * s, 22 * s, s, 1, Posed ?? _performer.Pose);
    }
}

/// <summary>Movements shared with the website and the phone (web-app/MOTION.md).</summary>
internal static class Motion
{
    public static readonly KeySpline Out = new(0.23, 1, 0.32, 1), Ease = new(0.32, 0.72, 0, 1), Pen = new(0.45, 0.1, 0.35, 1);

    /// <summary>From one value to another, after so many seconds; until then it has the first one.</summary>
    public static void Come(IAnimatable x, DependencyProperty p, double from, double to, double after, double time, KeySpline curve)
    {
        if (Line.Calm) return;
        var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(after + time) };
        a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(after))));
        a.KeyFrames.Add(new SplineDoubleKeyFrame(to, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(after + time)), curve));
        x.BeginAnimation(p, a);
    }
}
