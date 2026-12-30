using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;

namespace Minevisam.Core;

/// <summary>Texts as a Word file or a PDF.</summary>
public static partial class Papers
{
    /// <summary>One text, with a title where there are several.</summary>
    public sealed record Part(string Title, string Text);

    private static IEnumerable<(string Text, bool Title)> All(IEnumerable<Part> parts) =>
        parts.SelectMany(p => (p.Title.Length > 0 ? new[] { (p.Title, true) } : []).Concat(Paragraphs(p.Text).Select(t => (t, false))));

    /// <summary>Long speech has no paragraphs of its own: a new one begins after a sentence, once there is enough.</summary>
    public static List<string> Paragraphs(string t)
    {
        var all = new List<string>();
        foreach (var part in t.Split('\n'))
        {
            var p = new StringBuilder();
            foreach (var w in part.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                if (p.Length > 0) p.Append(' ');
                p.Append(w);
                if (p.Length >= 350 && ".!?؟…".Contains(w[^1]) || p.Length >= 900) { all.Add(p.ToString()); p.Clear(); }
            }
            if (p.Length > 0) all.Add(p.ToString());
        }
        return all;
    }

    public static bool IsPersian(string t) => t.Count(c => c is >= '\u0600' and <= '\u06ff') * 2 >= t.Count(char.IsLetter);

    // ------------------------------------------------------------------ Word

    public static void Word(IReadOnlyList<Part> parts, Stream to)
    {
        using var z = new ZipArchive(to, ZipArchiveMode.Create, true);
        void Put(string name, string xml)
        {
            using var w = new StreamWriter(z.CreateEntry(name).Open(), new UTF8Encoding(false));
            w.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" + xml);
        }
        const string W = "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"", pack = "http://schemas.openxmlformats.org/package/2006",
            doc = "http://schemas.openxmlformats.org/officeDocument/2006/relationships", kind = "application/vnd.openxmlformats-officedocument.wordprocessingml";
        Put("[Content_Types].xml", $"<Types xmlns=\"{pack}/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            $"<Override PartName=\"/word/document.xml\" ContentType=\"{kind}.document.main+xml\"/><Override PartName=\"/word/styles.xml\" ContentType=\"{kind}.styles+xml\"/></Types>");
        Put("_rels/.rels", $"<Relationships xmlns=\"{pack}/relationships\"><Relationship Id=\"rId1\" Type=\"{doc}/officeDocument\" Target=\"word/document.xml\"/></Relationships>");
        Put("word/_rels/document.xml.rels", $"<Relationships xmlns=\"{pack}/relationships\"><Relationship Id=\"rId1\" Type=\"{doc}/styles\" Target=\"styles.xml\"/></Relationships>");
        Put("word/styles.xml", $"<w:styles {W}><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\" w:cs=\"Tahoma\"/><w:sz w:val=\"24\"/><w:szCs w:val=\"24\"/><w:lang w:val=\"en-US\" w:bidi=\"fa-IR\"/></w:rPr></w:rPrDefault>" +
            "<w:pPrDefault><w:pPr><w:spacing w:after=\"200\" w:line=\"360\" w:lineRule=\"auto\"/></w:pPr></w:pPrDefault></w:docDefaults><w:style w:type=\"paragraph\" w:default=\"1\" w:styleId=\"Normal\"><w:name w:val=\"Normal\"/></w:style></w:styles>");
        var body = new StringBuilder();
        foreach (var (p, title) in All(parts))
        {
            var rtl = IsPersian(p);
            var bold = title ? "<w:b/><w:bCs/><w:sz w:val=\"30\"/><w:szCs w:val=\"30\"/>" : "";
            body.Append("<w:p><w:pPr>").Append(title ? "<w:keepNext/>" : "").Append(rtl ? "<w:bidi/>" : "").Append("</w:pPr>");
            foreach (var (t, right) in Runs(p, rtl)) body.Append("<w:r><w:rPr>").Append(bold).Append(right ? "<w:rtl/>" : "").Append("</w:rPr>").Append("<w:t xml:space=\"preserve\">").Append(Escape(t)).Append("</w:t></w:r>");
            body.Append("</w:p>");
        }
        Put("word/document.xml", $"<w:document {W}><w:body>{body}<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"1440\" w:right=\"1440\" w:bottom=\"1440\" w:left=\"1440\" w:header=\"708\" w:footer=\"708\" w:gutter=\"0\"/>" +
            (IsPersian(string.Join(' ', parts.Select(p => p.Text))) ? "<w:bidi/>" : "") + "</w:sectPr></w:body></w:document>");
    }

    [GeneratedRegex(@"[A-Za-z][A-Za-z0-9'’.@/_-]*(?: +[A-Za-z][A-Za-z0-9'’.@/_-]*)*")] private static partial Regex Latin();

    /// <summary>Word has to be told which parts are Latin; the marks around them belong to the Persian.</summary>
    public static List<(string Text, bool Right)> Runs(string p, bool rtl)
    {
        if (!rtl) return [(p, false)];
        var all = new List<(string, bool)>();
        var at = 0;
        foreach (Match m in Latin().Matches(p))
        {
            if (m.Index > at) all.Add((p[at..m.Index], true));
            all.Add((p[m.Index..(at = m.Index + m.Value.TrimEnd('.', '-', '\'', '’', '/').Length)], false));
        }
        if (at < p.Length) all.Add((p[at..], true));
        return all;
    }

    /// <summary>Without the few signs XML does not allow.</summary>
    private static string Escape(string t) => string.Concat(t.Where(c => c >= ' ')).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    // ------------------------------------------------------------------ PDF

    private const double Wide = 595, High = 842, Edge = 62, Step = 23, Size = 12.5;

    private sealed class Font(GlyphTypeface face, int number)
    {
        public readonly GlyphTypeface Face = face;
        public readonly int Number = number;
        /// <summary>The glyphs that are used, and the letters they stand for.</summary>
        public readonly SortedDictionary<ushort, string> Used = [];
    }

    /// <summary>WPF shapes the text (joined letters, right to left); its glyphs go into the file as they are, with the font.</summary>
    public static void Pdf(IReadOnlyList<Part> parts, Stream to)
    {
        Typeface Face(FontWeight w) => new(new FontFamily(new Uri("pack://application:,,,/"), "./Assets/#Vazirmatn"), FontStyles.Normal, w, FontStretches.Normal);
        var (face, bold) = (Face(FontWeights.Normal), Face(FontWeights.Bold));
        var fonts = new List<Font>();
        var pages = new List<StringBuilder>();
        var y = High;
        foreach (var (p, title) in All(parts))
        {
            // some room between the texts, and no title alone at the bottom
            if (title && pages.Count > 0) { y += 14; if (y > High - Edge - 80) y = High; }
            var rtl = IsPersian(p);
            var f = new FormattedText(p, CultureInfo.GetCultureInfo(rtl ? "fa-IR" : "en-US"), rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, title ? bold : face, title ? 15 : Size, Brushes.Black, null, TextFormattingMode.Ideal, 1) { MaxTextWidth = Wide - 2 * Edge, LineHeight = Step };
            var g = new DrawingGroup();
            using (var c = g.Open()) c.DrawText(f, new Point(Edge, 0));
            foreach (var line in Glyphs(g, Matrix.Identity).GroupBy(r => (int)(r.At.Y / Step)).OrderBy(l => l.Key))
            {
                if (y + Step > High - Edge) { pages.Add(new()); y = Edge; }
                foreach (var (run, at) in line) Draw(run, at.X, y + at.Y - line.Key * Step, pages[^1], fonts);
                y += Step;
            }
            y += 9;
        }
        if (pages.Count == 0) pages.Add(new());
        Write(pages, fonts, to);
    }

    private static IEnumerable<(GlyphRun Run, Point At)> Glyphs(DrawingGroup g, Matrix m)
    {
        if (g.Transform != null) m = g.Transform.Value * m;
        foreach (var d in g.Children)
            if (d is GlyphRunDrawing r) yield return (r.GlyphRun, m.Transform(r.GlyphRun.BaselineOrigin));
            else if (d is DrawingGroup inner) foreach (var x in Glyphs(inner, m)) yield return x;
    }

    private static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    private static void Draw(GlyphRun r, double x, double y, StringBuilder page, List<Font> fonts)
    {
        var font = fonts.Find(f => f.Face.Equals(r.GlyphTypeface));
        if (font == null) fonts.Add(font = new Font(r.GlyphTypeface, fonts.Count + 1));
        var right = (r.BidiLevel & 1) != 0;
        var n = r.GlyphIndices.Count;

        // which letters each glyph stands for
        if (r.Characters != null)
            for (var i = 0; i < r.Characters.Count;)
            {
                var from = r.ClusterMap?[i] ?? (ushort)i;
                var k = i + 1;
                while (k < r.Characters.Count && (r.ClusterMap?[k] ?? k) == from) k++;
                if (from < n) font.Used.TryAdd(r.GlyphIndices[from], string.Concat(r.Characters.Skip(i).Take(k - i)));
                i = k;
            }

        page.Append($"BT /F{font.Number} {N(r.FontRenderingEmSize)} Tf\n");
        for (var i = 0; i < n; i++)
        {
            var o = r.GlyphOffsets?.Count > i ? r.GlyphOffsets[i] : default;
            if (right) x -= r.AdvanceWidths[i];
            var gid = r.GlyphIndices[i];
            font.Used.TryAdd(gid, "");
            page.Append($"1 0 0 1 {N(right ? x - o.X : x + o.X)} {N(High - y + o.Y)} Tm <{gid:X4}> Tj\n");
            if (!right) x += r.AdvanceWidths[i];
        }
        page.Append("ET\n");
    }

    private static void Write(List<StringBuilder> pages, List<Font> fonts, Stream to)
    {
        var at = new List<long>();
        long pos = 0;
        void Raw(byte[] b) { to.Write(b); pos += b.Length; }
        void Say(string s) => Raw(Encoding.Latin1.GetBytes(s));
        void Object(string s) { at.Add(pos); Say($"{at.Count} 0 obj\n{s}\nendobj\n"); }
        void Data(byte[] b, string more = "")
        {
            var m = new MemoryStream();
            using (var z = new ZLibStream(m, CompressionLevel.Optimal, true)) z.Write(b);
            at.Add(pos);
            Say($"{at.Count} 0 obj\n<</Length {m.Length}/Filter/FlateDecode{more}>>\nstream\n");
            Raw(m.ToArray());
            Say("\nendstream\nendobj\n");
        }
        // 1 catalog, 2 pages, five for each font, two for each page
        int FontAt(int i) => 3 + 5 * i;
        int PageAt(int i) => FontAt(fonts.Count) + 2 * i;
        Raw([.. "%PDF-1.7\n%"u8, 0xE2, 0xE3, 0xCF, 0xD3, (byte)'\n']);
        Object("<</Type/Catalog/Pages 2 0 R>>");
        Object($"<</Type/Pages/Count {pages.Count}/Kids[{string.Join(' ', pages.Select((_, i) => $"{PageAt(i)} 0 R"))}]/MediaBox[0 0 {N(Wide)} {N(High)}]/Resources<</Font<<{string.Concat(fonts.Select((f, i) => $"/F{f.Number} {FontAt(i)} 0 R"))}>>>>>>");
        foreach (var (f, i) in fonts.Select((f, i) => (f, i)))
        {
            var k = FontAt(i);
            var t = f.Face;
            string M(double v) => N(Math.Round(v * 1000));
            var name = $"AAAAA{(char)('A' + i)}+" + string.Concat((t.Win32FamilyNames.Values.FirstOrDefault() ?? "Font").Where(char.IsAsciiLetterOrDigit));
            Object($"<</Type/Font/Subtype/Type0/BaseFont/{name}/Encoding/Identity-H/DescendantFonts[{k + 1} 0 R]/ToUnicode {k + 4} 0 R>>");
            Object($"<</Type/Font/Subtype/CIDFontType2/BaseFont/{name}/CIDSystemInfo<</Registry(Adobe)/Ordering(Identity)/Supplement 0>>/CIDToGIDMap/Identity/FontDescriptor {k + 2} 0 R/W[{string.Join(' ', f.Used.Keys.Select(g => $"{g}[{M(t.AdvanceWidths[g])}]"))}]>>");
            Object($"<</Type/FontDescriptor/FontName/{name}/Flags 4/FontBBox[-1000 -600 2500 1300]/ItalicAngle 0/Ascent {M(t.Baseline)}/Descent {M(t.Baseline - t.Height)}/CapHeight {M(t.CapsHeight)}/StemV 80/FontFile2 {k + 3} 0 R>>");
            var file = new MemoryStream();
            using (var s = t.GetFontStream()) s.CopyTo(file);
            Data(file.ToArray(), $"/Length1 {file.Length}");
            var map = new StringBuilder("/CIDInit /ProcSet findresource begin 12 dict begin begincmap /CIDSystemInfo <</Registry(Adobe)/Ordering(UCS)/Supplement 0>> def /CMapName /Adobe-Identity-UCS def /CMapType 2 def\n1 begincodespacerange <0000> <FFFF> endcodespacerange\n");
            foreach (var part in f.Used.Where(u => u.Value.Length > 0).Chunk(100))
                map.Append($"{part.Length} beginbfchar\n").Append(string.Concat(part.Select(u => $"<{u.Key:X4}> <{Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(u.Value))}>\n"))).Append("endbfchar\n");
            Data(Encoding.Latin1.GetBytes(map.Append("endcmap CMapName currentdict /CMap defineresource pop end end").ToString()));
        }
        for (var i = 0; i < pages.Count; i++)
        {
            Object($"<</Type/Page/Parent 2 0 R/Contents {PageAt(i) + 1} 0 R>>");
            Data(Encoding.Latin1.GetBytes(pages[i].ToString()));
        }
        var table = pos;
        Say($"xref\n0 {at.Count + 1}\n0000000000 65535 f \n" + string.Concat(at.Select(a => $"{a:D10} 00000 n \n")) + $"trailer\n<</Size {at.Count + 1}/Root 1 0 R>>\nstartxref\n{table}\n%%EOF\n");
    }
}
