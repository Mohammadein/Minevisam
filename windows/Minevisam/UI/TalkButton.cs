using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Minevisam.Core;

namespace Minevisam.UI;

public enum TalkState { Idle, Recording, Finishing }

/// <summary>The wide button with the line in it.</summary>
public sealed class TalkButton : Button
{
    private readonly Spring _open = new(0, 220, 28);
    private readonly Frames _frames;
    private readonly ScaleTransform _press = new();
    private TalkState _state;
    private static string Label => Lang.T("بزن روش و حرف بزن", "Click it and speak");

    public Voice? Voice { get; set; }

    public TalkState State
    {
        get => _state;
        set
        {
            _state = value;
            AutomationProperties.SetName(this, value switch { TalkState.Idle => Label, TalkState.Recording => Lang.T("تموم شد، بنویس", "Done, write it"), _ => Lang.T("یه لحظه", "One moment") });
            _frames.Wake();
        }
    }

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(TalkButton), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    public TalkButton()
    {
        FlowDirection = FlowDirection.LeftToRight;
        Template = null;
        FocusVisualStyle = null;
        Cursor = System.Windows.Input.Cursors.Hand;
        RenderTransformOrigin = new Point(0.5, 0.5);
        RenderTransform = _press;
        _frames = new Frames(Step);
        State = TalkState.Idle;
        IsKeyboardFocusedChanged += (_, _) => InvalidateVisual();
    }

    protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsPressedChanged(e);
        var a = new System.Windows.Media.Animation.DoubleAnimation(IsPressed && !Line.Calm ? 0.98 : 1, TimeSpan.FromMilliseconds(140)) { EasingFunction = new System.Windows.Media.Animation.QuadraticEase() };
        _press.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        _press.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }

    private double _unfolds = double.NaN;

    /// <summary>Not there until so many seconds; then it opens from the round mark in its middle, and its wave is drawn.</summary>
    internal void Unfold(double after)
    {
        if (Line.Calm) return;
        _unfolds = Voice.Now + after;
        _frames.Wake();
    }

    private bool Step(double dt)
    {
        var live = _state != TalkState.Idle;
        var moving = _open.Step(live ? 1 : 0, dt);
        InvalidateVisual();
        if (live || Voice.Now - _unfolds > 1.3) _unfolds = double.NaN;
        return live || moving || !double.IsNaN(_unfolds);
    }

    protected override void OnRender(DrawingContext d)
    {
        double w = ActualWidth, h = ActualHeight, m = _open.X;
        if (w < 1) return;
        var u = double.IsNaN(_unfolds) ? 1 : (Voice.Now - _unfolds) / 0.8;
        if (u < 0) return;
        if (u < 1)
        {
            var half = Line.Mix(h / 2, w / 2, Motion.Ease.GetSplineProgress(u));
            d.PushClip(new RectangleGeometry(new Rect(w / 2 - half, 0, half * 2, h), h / 2, h / 2));
            d.PushOpacity(Math.Min(1, u / 0.18));
        }
        d.DrawRoundedRectangle(Fill, null, new Rect(0, 0, w, h), h / 2, h / 2);
        if (IsKeyboardFocused && InputByKeys) d.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromRgb(0x1F, 0xA3, 0x5B)), 3), new Rect(1.5, 1.5, w - 3, h - 3), h / 2 - 1.5, h / 2 - 1.5);
        // at rest, a short line, and beside it what to do
        var words = new FormattedText(Label, System.Globalization.CultureInfo.CurrentUICulture, Lang.Flow, new Typeface((FontFamily)FindResource("Vazir"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 17, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var from = (w - 78 - 14 - words.Width) / 2;
        var edge = Lang.En ? from : w - from - 78; // the left end of the line
        // from the side where reading starts
        double At(double x) => Lang.En ? x : w - x;
        // the wave is drawn from the side where reading begins
        var wave = double.IsNaN(_unfolds) ? 1 : 1 - Math.Pow(1 - Math.Clamp((Voice.Now - _unfolds - 0.35) / 0.9, 0, 1), 3);
        if (wave < 1) d.PushClip(new RectangleGeometry(new Rect(Lang.En ? edge - 6 : edge + 84 - 90 * wave, 0, 90 * wave, h)));
        Line.Draw(d, 1, At(Line.Mix(from + 78, w - 26, m)), At(Line.Mix(from, 62, m)), h / 2, h * 0.34, Line.Mix(3.5, 7, m), 3.5, _state == TalkState.Idle ? null : Voice, 0.55 * (1 - m));
        if (wave < 1) d.Pop();
        var seen = Math.Clamp(1 - m * 2.5, 0, 1) * (double.IsNaN(_unfolds) ? 1 : Math.Clamp((Voice.Now - _unfolds - 0.5) / 0.5, 0, 1));
        if (seen > 0)
        {
            d.PushOpacity(seen);
            // a text from right to left is drawn from its right end
            d.DrawText(words, new Point(Lang.En ? from + 92 : w - from - 92, (h - words.Height) / 2));
            d.Pop();
        }
        Line.Stop(d, At(36), h / 2, 18, m * 2 - 1);
        if (u < 1) { d.Pop(); d.Pop(); }
    }

    private static bool InputByKeys => System.Windows.Input.InputManager.Current.MostRecentInputDevice is System.Windows.Input.KeyboardDevice;
}
