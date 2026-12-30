using System.Runtime.InteropServices;
using System.Text.Json;

namespace Minevisam.Core;

/// <summary>A place in a text where the two models heard different things: from Start to End it is shown, Other is what the second one heard.</summary>
public sealed record Doubt(int Start, int End, string Other)
{
    [DllImport("minevisam_core")] private static extern IntPtr bn_doubts([MarshalAs(UnmanagedType.LPUTF8Str)] string shown, [MarshalAs(UnmanagedType.LPUTF8Str)] string other);
    [DllImport("minevisam_core")] private static extern void bn_text_free(IntPtr p);

    /// <summary>The places of <paramref name="shown"/> where <paramref name="other"/>, the same recording by the other model, has something else.</summary>
    public static List<Doubt> Compare(string shown, string other)
    {
        var p = bn_doubts(shown, other);
        if (p == IntPtr.Zero) throw new InvalidOperationException("comparison error");
        try
        {
            using var d = JsonDocument.Parse(Marshal.PtrToStringUTF8(p)!);
            return [.. d.RootElement.EnumerateArray().Select(e => new Doubt(e.GetProperty("s").GetInt32(), e.GetProperty("e").GetInt32(), e.GetProperty("o").GetString()!))];
        }
        finally { bn_text_free(p); }
    }

    /// <summary>The reader has decided about <paramref name="d"/>: the text with <paramref name="word"/> there, and the doubts that are left, in their new places.</summary>
    public static (string Text, List<Doubt> Left) Settle(string text, List<Doubt> all, Doubt d, string word)
    {
        var by = word.Length - (d.End - d.Start);
        return (text[..d.Start] + word + text[d.End..], [.. all.Where(x => x != d).Select(x => x.Start >= d.End ? x with { Start = x.Start + by, End = x.End + by } : x)]);
    }

    /// <summary>Those of each of the parts, which stand in the text one after the other; At: where in that part.</summary>
    public static List<List<(int At, Doubt Doubt)>> Of(string text, List<string> parts, List<Doubt> all)
    {
        var at = 0;
        return [.. parts.Select(p =>
        {
            var from = text.IndexOf(p, at, StringComparison.Ordinal);
            if (from < 0) return new List<(int, Doubt)>();
            at = from + p.Length;
            return [.. all.Where(d => d.Start >= from && d.End <= at).Select(d => (d.Start - from, d))];
        })];
    }
}
