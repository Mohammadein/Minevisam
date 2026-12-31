namespace Minevisam.Core;

/// <summary>An English word the app knows by itself: how it is written, and how it sounds in Persian letters.</summary>
public sealed record Known(string English, string[] Spellings)
{
    private readonly string[] _keys = [Plain(English), .. Spellings.Select(Plain)];

    /// <summary>From the engine's lines: English, tab, spellings with commas.</summary>
    public static IReadOnlyList<Known> Read(string lines) =>
        [.. lines.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r').Split('\t')).Where(l => l.Length == 2).Select(l => new Known(l[0], l[1].Split(',')))];

    /// <summary>Those that fit what is typed into the search, the best first.</summary>
    public static IEnumerable<Known> Search(IEnumerable<Known> all, string t)
    {
        var key = Plain(t);
        return key.Length == 0 ? all : all.Select(w => (Word: w, Fit: w.Fits(key))).Where(w => w.Fit < 3).OrderBy(w => w.Fit).Select(w => w.Word);
    }

    private int Fits(string key) => _keys.Contains(key) ? 0 : _keys.Any(k => k.StartsWith(key, StringComparison.Ordinal)) ? 1 : _keys.Any(k => k.Contains(key, StringComparison.Ordinal)) ? 2 : 3;

    /// <summary>Without what makes no difference in a search.</summary>
    private static string Plain(string s) =>
        string.Concat(s.ToLowerInvariant().Where(c => c is not (' ' or '\u200c' or '-'))).Replace('آ', 'ا').Replace('ي', 'ی').Replace('ئ', 'ی').Replace('ك', 'ک');
}
