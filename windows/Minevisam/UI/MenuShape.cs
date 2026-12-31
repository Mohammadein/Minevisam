using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>The floating button with its menu open, as the settings have it now: it changes with every switch.</summary>
internal sealed class MenuShape : Canvas
{
    private const double Wide = 260, High = 160, Below = 32;

    private sealed class Part(Ring.Disc disc, Func<bool> on)
    {
        public readonly Ring.Disc Disc = disc;
        public readonly Func<bool> On = on;
        public readonly Spring X = new(0, 260, 26), Y = new(0, 260, 26), Here = new(0, 300, 30);
        public readonly TranslateTransform At = new();
        public readonly ScaleTransform Size = new();
    }

    private readonly Settings _s;
    private readonly List<Part> _all = [];
    private readonly Border _pill = new() { Background = Line.Frozen(Color.FromRgb(0x0E, 0x15, 0x12)), BorderBrush = Line.Frozen(Color.FromArgb(0x38, 255, 255, 255)), BorderThickness = new Thickness(1),
        Effect = new DropShadowEffect { BlurRadius = 11, ShadowDepth = 3, Direction = 270, Opacity = 0.38, Color = Color.FromRgb(6, 14, 10) } };
    private readonly BubbleFace _face = new();
    private readonly Spring _gear = new(0, 240, 22), _wide = new(0, 320, 31), _high = new(0, 320, 31);
    private readonly Frames _frames;
    private bool _fresh = true;

    public MenuShape(Settings s)
    {
        _s = s;
        (Width, Height, FlowDirection, IsHitTestVisible) = (Wide, High, FlowDirection.LeftToRight, false);
        void Add(string shape, string word, Func<bool> on)
        {
            var p = new Part(new Ring.Disc(new("", shape, word, () => { }), 1), on);
            (p.Disc.RenderTransform, p.Disc.RenderTransformOrigin) = (new TransformGroup { Children = { p.Size, p.At } }, new Point(0.5, 0.5));
            SetLeft(p.Disc, Wide / 2 - p.Disc.Width / 2);
            SetTop(p.Disc, High - Below - p.Disc.Height / 2);
            Children.Add(p.Disc);
            _all.Add(p);
        }
        Add(Ring.CopyShape, "", () => s.MenuCopy);
        Add(Ring.AgainShape, "", () => s.MenuAgain);
        Add(Ring.StarShape, "", () => s.MenuPhrases);
        Add("", s.Language == "fa" ? "EN" : "فا", () => s.MenuLanguage);
        Add(Ring.TranslateShape, "", () => s.MenuTranslate);
        Add(Ring.ShareShape, "", () => s.MenuShare);
        _pill.Child = _face;
        Children.Add(_pill);
        _frames = new Frames(Step);
        Step(0);
        Unloaded += (_, _) => _gone = true;
        Loaded += (_, _) => _gone = false;
    }

    private bool _gone;

    /// <summary>A switch was turned.</summary>
    public void Changed() => _frames.Wake();

    private bool Step(double dt)
    {
        if (_gone) return false;
        var shown = _all.Where(p => p.On()).ToList();
        var places = shown.Count == 0 ? [] : Ring.Places(shown.Count, new Rect(-Wide / 2, Below - High, Wide, High), Lang.En, _s.Slim);
        bool open = shown.Count > 0, moving = false;
        void Go(Spring x, double to) { if (_fresh) x.Jump(to); else moving |= x.Step(to, dt); }
        // as Bubble has it while its menu is open
        Go(_gear, open && _s.Greets && !_s.Slim ? 1 : 0);
        Go(_wide, !_s.Slim ? 46 : open ? 84 : 66);
        Go(_high, !_s.Slim ? 46 : open ? 30 : 20);
        foreach (var p in _all)
        {
            var i = shown.IndexOf(p);
            if (i >= 0)
            {
                // it comes out of the button, and returns to it
                if (!_fresh && p.Here.X < 0.02) { p.X.Jump(places[i].X * 0.5); p.Y.Jump(places[i].Y * 0.5); }
                Go(p.X, places[i].X);
                Go(p.Y, places[i].Y);
            }
            Go(p.Here, i >= 0 ? 1 : 0);
            var here = Math.Clamp(p.Here.X, 0, 1);
            var way = i >= 0 ? 1 : 0.5 + 0.5 * here;
            (p.At.X, p.At.Y, p.Disc.Opacity) = (p.X.X * way, p.Y.X * way, here);
            p.Size.ScaleX = p.Size.ScaleY = 0.6 + 0.4 * here;
        }
        (_pill.Width, _pill.Height, _pill.CornerRadius) = (_wide.X, _high.X, new CornerRadius(_high.X / 2));
        (_face.Width, _face.Height, _face.Slim, _face.Gear) = (Math.Max(0, _wide.X - 2), Math.Max(0, _high.X - 2), _s.Slim, _gear.X);
        SetLeft(_pill, Wide / 2 - _wide.X / 2);
        SetTop(_pill, High - Below - _high.X / 2);
        _face.InvalidateVisual();
        _fresh = false;
        return moving;
    }
}
