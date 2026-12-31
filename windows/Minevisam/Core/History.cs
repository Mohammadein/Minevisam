using System.Text.Encodings.Web;
using System.Text.Json;

namespace Minevisam.Core;

/// <summary>What was said, newest first; only in the app's folder on this computer. Any thread.</summary>
public static class History
{
    /// <param name="Translation">"" until there is one.</param>
    public sealed record Said(DateTime Time, string Text, string Translation = "");

    /// <summary>What was written last with the voice, as it stands in the text; kept in memory only, also while no history is kept.</summary>
    private static volatile string _last = "";
    public static void Wrote(string t) { if (t.Length > 0) _last = t; }

    /// <summary>The same, or after a restart the newest of the history.</summary>
    public static string Newest => _last is { Length: > 0 } t ? t : Read().FirstOrDefault()?.Text ?? "";

    private const int Most = 300;
    private static readonly Lock Gate = new();
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static string FilePath => Path.Combine(Settings.Folder, "history.jsonl");

    public static List<Said> Read()
    {
        lock (Gate)
        {
            var all = new List<Said>();
            try
            {
                foreach (var l in File.Exists(FilePath) ? File.ReadAllLines(FilePath) : [])
                    try { if (JsonSerializer.Deserialize<Said>(l, Json) is { Text: not null } s) all.Add(s.Translation == null ? s with { Translation = "" } : s); } catch (JsonException) { }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            all.Reverse();
            return all;
        }
    }

    public static void Write(IEnumerable<Said> said)
    {
        lock (Gate)
        {
            var all = said.ToList();
            // what the user deletes is forgotten everywhere
            if (!all.Any(s => s.Text == _last || s.Translation == _last)) _last = "";
            try
            {
                var lines = all.Take(Most).Reverse().Select(s => JsonSerializer.Serialize(s, Json)).ToArray();
                if (lines.Length == 0) { File.Delete(FilePath); return; }
                Directory.CreateDirectory(Settings.Folder);
                File.WriteAllLines(FilePath + ".new", lines);
                File.Move(FilePath + ".new", FilePath, true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    public static void Add(string text, string translation = "")
    {
        lock (Gate) Write(Read().Prepend(new Said(DateTime.Now, text, translation)));
    }

    /// <summary>The reader has corrected it; a translation of the old text goes.</summary>
    public static void Corrected(string old, string text, string translation = "")
    {
        lock (Gate)
        {
            var current = _last == old;
            var all = Read();
            var i = all.FindIndex(s => s.Text == old);
            if (i >= 0)
            {
                all[i] = all[i] with { Text = text, Translation = translation };
                Write(all);
            }
            if (current) _last = text;
        }
    }

    /// <summary>Keeps the translation beside the text, if that is there.</summary>
    public static void Translated(string text, string translation)
    {
        lock (Gate)
        {
            var all = Read();
            var i = all.FindIndex(s => s.Text == text);
            if (i < 0) return;
            all[i] = all[i] with { Translation = translation };
            Write(all);
        }
    }
}
