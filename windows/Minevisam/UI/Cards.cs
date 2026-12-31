using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using static Minevisam.UI.Lang;
using Minevisam.Core;

namespace Minevisam.UI;

/// <summary>Says that the words found no place where the user is, and are on the clipboard; with the words, so that nobody thinks they are lost.</summary>
internal sealed class Told : Beside
{
    private readonly StackPanel _all = new() { Margin = new Thickness(20, 14, 20, 16) };

    /// <param name="again">Tries once more to copy it, if it could not be done; else null.</param>
    public Told(Point middle, double off, Rect room, string title, string how, string text, Func<bool>? again) : base(again == null ? 7 : 40, false)
    {
        _all.Children.Add(Words(title, 17, 1, FontWeights.Bold));
        _all.Children.Add(Words(how, 14, 0.72));
        var persian = Papers.IsPersian(text);
        var said = Words(text.ReplaceLineEndings(" "), 15, 1);
        (said.MaxHeight, said.TextTrimming, said.FlowDirection) = (72, TextTrimming.CharacterEllipsis, persian ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
        said.TextAlignment = persian == !En ? TextAlignment.Left : TextAlignment.Right;
        _all.Children.Add(new Border { Child = said, Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(14, 8, 14, 8), CornerRadius = new CornerRadius(12), Background = Line.Frozen(Color.FromArgb(0x1C, 255, 255, 255)) });
        if (again != null)
        {
            var b = new Button { Style = (Style)FindResource("Phrase"), Focusable = false, Margin = new Thickness(-20, 8, -20, -16), Content = new TextBlock { Text = T("دوباره کپی کن", "Copy again"), FontSize = 16, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center } };
            b.Click += (_, _) => { if (IsHitTestVisible && again()) Leave(); };
            _all.Children.Add(b);
        }
        AutomationProperties.SetName(this, title + ". " + how);
        AutomationProperties.SetLiveSetting(_all, AutomationLiveSetting.Polite);
        Card(_all, 320, middle, off, room);
    }

    internal static TextBlock Words(string t, double size, double opacity, FontWeight? weight = null) =>
        new() { Text = t, FontSize = size, LineHeight = Math.Round(size * 1.6), Foreground = Brushes.White, Opacity = opacity, FontWeight = weight ?? FontWeights.Normal, TextWrapping = TextWrapping.Wrap };

    protected override bool Over => _all.IsMouseOver;
}

/// <summary>What was just written has words that the other model heard differently: a click on one puts the other word there, another click takes it back.</summary>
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
