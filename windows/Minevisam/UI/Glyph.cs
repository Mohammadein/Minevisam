using System.Text.Json;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Minevisam.UI;

/// <summary>A small picture beside a text, from design/icons/icons.json: the same in both apps and on the website. Without a name it takes no room.</summary>
public sealed class Glyph : FrameworkElement
{
    private const double Side = 22, Air = 12;
    private static readonly Lazy<Dictionary<string, Geometry>> All = new(() =>
    {
        using var file = Application.GetResourceStream(new Uri("pack://application:,,,/icons.json")).Stream;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(file)!.ToDictionary(p => p.Key, p => { var g = Geometry.Parse(p.Value); g.Freeze(); return g; });
    });

    /// <summary>Of a row or a button: which one belongs to it.</summary>
    public static readonly DependencyProperty KindProperty = DependencyProperty.RegisterAttached("Kind", typeof(string), typeof(Glyph), new PropertyMetadata(""));
    public static string GetKind(DependencyObject o) => (string)o.GetValue(KindProperty);
    public static void SetKind(DependencyObject o, string v) => o.SetValue(KindProperty, v);

    public static readonly DependencyProperty NameOfProperty = DependencyProperty.Register(nameof(NameOf), typeof(string), typeof(Glyph), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));
    public string NameOf { get => (string)GetValue(NameOfProperty); set => SetValue(NameOfProperty, value); }

    /// <summary>In the colour of the text beside it.</summary>
    public static readonly DependencyProperty InkProperty = TextElement.ForegroundProperty.AddOwner(typeof(Glyph), new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public Glyph()
    {
        FlowDirection = FlowDirection.LeftToRight; // never mirrored
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
    }

    protected override Size MeasureOverride(Size room) => NameOf is { Length: > 0 } ? new Size(Side + Air, Side) : default;

    protected override void OnRender(DrawingContext d)
    {
        if (NameOf is not { Length: > 0 } name) return;
        // the air is on the side of the text
        d.PushTransform(new TranslateTransform(Lang.En ? 0 : Air, (ActualHeight - Side) / 2));
        Draw(d, name, Side, (Brush)GetValue(InkProperty));
        d.Pop();
    }

    private static void Draw(DrawingContext d, string name, double side, Brush ink)
    {
        d.PushTransform(new ScaleTransform(side / 24, side / 24));
        d.DrawGeometry(null, new Pen(ink, 1.8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, All.Value[name]);
        d.Pop();
    }

    internal static bool Has(string name) => All.Value.ContainsKey(name);

    /// <summary>For the menus of Windows.</summary>
    internal static System.Drawing.Bitmap Picture(string name, int side, Color ink)
    {
        var v = new DrawingVisual();
        using (var d = v.RenderOpen()) Draw(d, name, side, new SolidColorBrush(ink));
        var b = new RenderTargetBitmap(side, side, 96, 96, PixelFormats.Pbgra32);
        b.Render(v);
        var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(b) } };
        using var s = new MemoryStream();
        png.Save(s);
        using var read = new System.Drawing.Bitmap(s);
        return new System.Drawing.Bitmap(read);
    }
}
