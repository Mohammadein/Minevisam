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
    private static string Label => Lang.T("بزن و حرف بزن", "Tap and speak");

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

    private bool Step(double dt)
    {
        var live = _state != TalkState.Idle;
        var moving = _open.Step(live ? 1 : 0, dt);
        InvalidateVisual();
        return live || moving;
    }

    protected override void OnRender(DrawingContext d)
    {
        double w = ActualWidth, h = ActualHeight, m = _open.X;
        if (w < 1) return;
        d.DrawRoundedRectangle(Fill, null, new Rect(0, 0, w, h), h / 2, h / 2);
        if (IsKeyboardFocused && InputByKeys) d.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromRgb(0x1F, 0xA3, 0x5B)), 3), new Rect(1.5, 1.5, w - 3, h - 3), h / 2 - 1.5, h / 2 - 1.5);
        var from = w / 2 - 39; // at rest, a short line in the middle
        // from the side where reading starts
        double At(double x) => Lang.En ? x : w - x;
        Line.Draw(d, 1, At(Line.Mix(from + 78, w - 26, m)), At(Line.Mix(from, 62, m)), h / 2, h * 0.34, Line.Mix(3.5, 7, m), 3.5, _state == TalkState.Idle ? null : Voice, 0.55 * (1 - m));
        Line.Stop(d, At(36), h / 2, 18, m * 2 - 1);
    }

    private static bool InputByKeys => System.Windows.Input.InputManager.Current.MostRecentInputDevice is System.Windows.Input.KeyboardDevice;
}
