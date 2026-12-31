namespace Minevisam.Core;

/// <summary>A text with a few doubtful words, each of which can be swapped with what the other model heard, and back.</summary>
public sealed class Fixes
{
    /// <summary>More of them beside a button would be a list to work through.</summary>
    public const int Most = 3;
    private readonly List<Doubt> _all;
    public string Text { get; private set; }
    public int Count => _all.Count;
    public IReadOnlyList<Doubt> All => _all;

    /// <summary>The reader has decided about it.</summary>
    public void Drop(int k) => _all.RemoveAt(k);

    public Fixes(string text, IEnumerable<Doubt> all) => (Text, _all) = (text, [.. all.Take(Most)]);

    /// <summary>The words around it, itself, and what can be put there.</summary>
    public (string Before, string Now, string After, string Other) Row(int k)
    {
        const int near = 18;
        var d = _all[k];
        var from = d.Start <= near ? 0 : Text.LastIndexOf(' ', d.Start - near) + 1;
        var to = d.End + near >= Text.Length ? -1 : Text.IndexOf(' ', d.End + near);
        if (to < 0) to = Text.Length;
        static string One(string s) => s.Replace('\n', ' ');
        return ((from > 0 ? "…" : "") + One(Text[from..d.Start]), Text[d.Start..d.End], One(Text[d.End..to]) + (to < Text.Length ? "…" : ""), d.Other);
    }

    public (string Old, string Now) Swap(int k)
    {
        var (old, d) = (Text, _all[k]);
        var by = d.Other.Length - (d.End - d.Start);
        Text = old[..d.Start] + d.Other + old[d.End..];
        for (var i = k + 1; i < _all.Count; i++) _all[i] = _all[i] with { Start = _all[i].Start + by, End = _all[i].End + by };
        _all[k] = new Doubt(d.Start, d.End + by, old[d.Start..d.End]);
        return (old, Text);
    }
}
