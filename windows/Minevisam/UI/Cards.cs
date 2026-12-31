using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using static Minevisam.UI.Lang;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>Says that the words found no place where the user is, and are on the clipboard; small, with the first of the words, so that nobody thinks they are lost.</summary>
internal sealed class Told : Beside
{
    private readonly StackPanel _all = new() { Margin = new Thickness(14, 7, 14, 8), MaxWidth = 210 };

    /// <param name="again">Tries once more to copy it, if it could not be done; else null.</param>
    public Told(Point middle, double off, Rect room, string title, string how, string text, Func<bool>? again) : base(again == null ? 4 : 40, false)
    {
        _all.Children.Add(Words(title, 12.5, 1, FontWeights.SemiBold));
        var persian = Papers.IsPersian(text);
        // only the beginning: enough to see that it is not lost
        var said = Words(text.ReplaceLineEndings(" "), 11.5, 0.7);
        (said.TextWrapping, said.TextTrimming, said.FlowDirection) = (TextWrapping.NoWrap, TextTrimming.CharacterEllipsis, persian ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
        said.TextAlignment = persian == !En ? TextAlignment.Left : TextAlignment.Right;
        _all.Children.Add(said);
        if (again != null)
        {
            var b = new Button { Style = (Style)FindResource("Phrase"), Focusable = false, MinHeight = 0, Padding = new Thickness(14, 5, 14, 7), Margin = new Thickness(-14, 5, -14, -8), Content = new TextBlock { Text = T("دوباره کپی کن", "Copy again"), FontSize = 12.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center } };
            b.Click += (_, _) => { if (IsHitTestVisible && again()) Leave(); };
            _all.Children.Add(b);
        }
        AutomationProperties.SetName(this, title + ". " + how);
        AutomationProperties.SetLiveSetting(_all, AutomationLiveSetting.Polite);
        Card(_all, double.NaN, middle, off, room, 14);
    }

    internal static TextBlock Words(string t, double size, double opacity, FontWeight? weight = null) =>
        new() { Text = t, FontSize = size, LineHeight = Math.Round(size * 1.6), Foreground = Brushes.White, Opacity = opacity, FontWeight = weight ?? FontWeights.Normal, TextWrapping = TextWrapping.Wrap };

    protected override bool Over => _all.IsMouseOver;
}

/// <summary>Opened from <see cref="Count"/>. What was just written has words that the other model heard differently: a click on one puts the other word there, another click takes it back.</summary>
internal sealed class DoubtCard : Beside
{
    private static readonly Brush Colour = Line.Frozen(Color.FromRgb(0xF2, 0xB6, 0x5C));
    private readonly StackPanel _rows = new() { Margin = new Thickness(0, 12, 0, 6) };

    /// <param name="put">Writes the text as it is now. Not on the window's thread; false: it could not.</param>
    /// <param name="useless">The user has gone on.</param>
    public DoubtCard(Point middle, double off, Rect room, Fixes f, Func<string, string, bool> put, Func<bool> useless) : base(10, false)
    {
        _rows.Children.Add(new StackPanel { Margin = new Thickness(18, 0, 18, 6), Children = { Told.Words(T("این کلمه‌ها درستن؟", "Are these words right?"), 16, 1, FontWeights.Bold), Told.Words(T("اگه نه، بزن روش تا عوض بشه.", "If not, click one to change it."), 14, 0.72) } });
        for (var i = 0; i < f.Count; i++)
        {
            var k = i;
            _rows.Children.Add(new Border { Height = 1, Background = Line.Frozen(Color.FromArgb(0x24, 255, 255, 255)), Margin = new Thickness(18, 0, 18, 0) });
            var b = new Button { Style = (Style)FindResource("Phrase"), Focusable = false };
            Fill(b, f, k);
            b.Click += (_, _) =>
            {
                if (!IsHitTestVisible) return;
                var (old, now) = f.Swap(k);
                _rows.IsEnabled = false;
                Task.Run(() =>
                {
                    var ok = put(old, now);
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (!ok) { Leave(); return; }
                        _rows.IsEnabled = true;
                        for (var n = 0; n < f.Count; n++) Fill((Button)_rows.Children[n * 2 + 2], f, n);
                        Stay();
                    });
                });
            };
            _rows.Children.Add(b);
        }
        Useless = () => _rows.IsEnabled && useless();
        AutomationProperties.SetName(this, T("این کلمه‌ها درستن؟", "Are these words right?"));
        Card(_rows, 330, middle, off, room);
    }

    private static void Fill(Button b, Fixes f, int k)
    {
        var (before, now, after, other) = f.Row(k);
        var here = new TextBlock { FontSize = 15, LineHeight = 25, FlowDirection = FlowDirection.RightToLeft, TextAlignment = En ? TextAlignment.Right : TextAlignment.Left, TextWrapping = TextWrapping.Wrap };
        here.Inlines.Add(new Run(before) { Foreground = Line.Frozen(Color.FromArgb(0xB8, 255, 255, 255)) });
        here.Inlines.Add(new Run(now) { Foreground = Colour, FontWeight = FontWeights.SemiBold });
        here.Inlines.Add(new Run(after) { Foreground = Line.Frozen(Color.FromArgb(0xB8, 255, 255, 255)) });
        var instead = new TextBlock { FontSize = 17, LineHeight = 28, FlowDirection = FlowDirection.RightToLeft, TextAlignment = here.TextAlignment, TextWrapping = TextWrapping.Wrap };
        instead.Inlines.Add(new Run(T("بشه: ", "to: ")) { FontSize = 14, Foreground = Line.Frozen(Color.FromArgb(0xB8, 255, 255, 255)) });
        instead.Inlines.Add(new Run(other) { FontWeight = FontWeights.Bold });
        b.Content = new StackPanel { Children = { here, instead } };
        AutomationProperties.SetName(b, T($"{now}، بشه {other}", $"{now}, change to {other}"));
    }

    protected override bool Over => _rows.IsMouseOver;
}

/// <summary>How many doubtful words there are, on the edge of the button, where the app does not tell the places of its words. A click shows them.</summary>
internal sealed class Count : Beside
{
    private const double Size = 21, Air = 5;
    private readonly Border _dot;

    /// <param name="edge">From the middle of the button to its side and to its top.</param>
    public Count(Point middle, Size edge, int n, Action open, Func<bool> useless) : base(8, false)
    {
        var t = n.ToString();
        _dot = new Border
        {
            Width = Size, Height = Size, CornerRadius = new CornerRadius(Size / 2), Background = Mark.Yellow, BorderBrush = Line.Frozen(Color.FromRgb(0x0E, 0x15, 0x12)), BorderThickness = new Thickness(1.5), Cursor = System.Windows.Input.Cursors.Hand, Margin = new Thickness(Air),
            Child = new TextBlock { Text = En ? t : string.Concat(t.Select(c => (char)(c - '0' + '۰'))), FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Line.Frozen(Color.FromRgb(0x0E, 0x15, 0x12)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        _dot.MouseLeftButtonUp += (_, _) => { if (IsHitTestVisible) open(); };
        Useless = useless;
        AutomationProperties.SetName(this, T($"به {t} کلمه شک دارم. بزن تا ببینی.", $"I am not sure of {t} words. Click to see them."));
        Put(_dot, new Point(middle.X + edge.Width - Size / 2 - Air, middle.Y - edge.Height - Size / 2 - Air), Air);
    }

    protected override bool Over => _dot.IsMouseOver;
}
