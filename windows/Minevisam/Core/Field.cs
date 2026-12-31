using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace Minevisam.Core;

/// <summary>All of the text in the field the user is in. Not on the window's thread: other apps may take their time to answer.</summary>
internal static class Field
{
    /// <summary>Longer texts are not a message but a document: their translation is copied, and nothing is replaced.</summary>
    private const int Most = 4000;
    private static readonly string[] Terminals = ["WindowsTerminal", "cmd", "powershell", "pwsh", "conhost", "OpenConsole", "mintty", "putty"];
    /// <summary>They take text, and do not call it a field.</summary>
    public static bool IsTerminal(IntPtr window) => Terminals.Contains(FocusWatcher.App(window), StringComparer.OrdinalIgnoreCase);
    /// <summary>Where "select all" means a whole document or sheet.</summary>
    private static readonly HashSet<string> Documents = ["WINWORD", "EXCEL", "POWERPNT", "soffice", "soffice.bin", "wordpad", "devenv", "Code", "idea64", "studio64", .. Terminals];

    [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();

    /// <summary>What the app tells of it; null: nothing.</summary>
    public static string? Read(AutomationElement? e)
    {
        try
        {
            if (e == null || e.Current.IsPassword) return null;
            var value = e.TryGetCurrentPattern(ValuePattern.Pattern, out var v) ? ((ValuePattern)v).Current.Value : null;
            var text = e.TryGetCurrentPattern(TextPattern.Pattern, out var t) ? ((TextPattern)t).DocumentRange.GetText(100_000) : null;
            // both, in browsers: only the value knows an empty field from its hint, and only the text keeps all of its lines
            if (value is { Length: > 0 } && text != null && !Same(value, text)) text = value;
            if (value == "" && e.Current.ControlType == ControlType.Edit) text = "";
            return (text ?? value)?.ReplaceLineEndings("\n");
        }
        catch (Exception x) when (x is ElementNotAvailableException or InvalidOperationException or COMException or TimeoutException) { return null; }
    }

    /// <summary>The same words, whatever the app made of the spaces and lines.</summary>
    public static bool Same(string a, string b)
    {
        static string Bare(string s) => string.Concat(s.Where(c => !char.IsWhiteSpace(c) && c is not ('\u200b' or '\ufeff' or '\u200e' or '\u200f')));
        return Bare(a) == Bare(b);
    }

    /// <summary>What is in the field in front now; null if there is no way to know.</summary>
    /// <param name="keys">May ask the app with Ctrl+A and Ctrl+C, when it tells nothing: only where the user surely writes.</param>
    public static string? Read(IntPtr window, bool keys, Func<Func<string>, string> onMain)
    {
        AutomationElement? e = null;
        try { e = AutomationElement.FocusedElement; } catch (Exception x) when (x is ElementNotAvailableException or COMException or InvalidOperationException or TimeoutException) { }
        if (Read(e) is { } t) return t;
        if (!keys || Native.GetForegroundWindow() != window) return null;
        string Clip() { try { return System.Windows.Clipboard.ContainsText() ? System.Windows.Clipboard.GetText() : ""; } catch (COMException) { return ""; } }
        var before = onMain(Clip);
        var n = GetClipboardSequenceNumber();
        Typist.Press(0x11, 0x41);
        Typist.Press(0x11, 0x43);
        for (var i = 0; i < 25 && GetClipboardSequenceNumber() == n; i++) Thread.Sleep(20);
        var got = GetClipboardSequenceNumber() == n ? "" : onMain(Clip);
        Typist.Press(0x23); // End: nothing is selected any more
        // what the user had copied is still there
        if (got.Length > 0 && before.Length > 0) onMain(() => { try { System.Windows.Clipboard.SetText(before); } catch (COMException) { } return ""; });
        return got.ReplaceLineEndings("\n");
    }

    // ------------------------------------------------------------------ where words are on the screen

    /// <summary>The places of the <paramref name="doubts"/> in the field in front, which has <paramref name="tail"/> just before the caret; null for those the app does not tell.</summary>
    public static TextPatternRange?[] Find(string tail, IReadOnlyList<Doubt> doubts)
    {
        var none = new TextPatternRange?[doubts.Count];
        try { return Find(AutomationElement.FocusedElement, tail, doubts); }
        catch (Exception x) when (Silent(x)) { return none; }
    }

    /// <summary>What other apps answer when they do not answer.</summary>
    private static bool Silent(Exception x) => x is ElementNotAvailableException or InvalidOperationException or COMException or TimeoutException or ArgumentException or NotImplementedException or NotSupportedException;

    internal static TextPatternRange?[] Find(AutomationElement? e, string tail, IReadOnlyList<Doubt> doubts)
    {
        var all = new TextPatternRange?[doubts.Count];
        if (e == null || e.Current.IsPassword || !e.TryGetCurrentPattern(TextPattern.Pattern, out var p)) return all;
        var text = (TextPattern)p;
        var before = text.DocumentRange;
        if (text.GetSelection() is not [var caret, ..]) return all;
        before.MoveEndpointByRange(TextPatternRangeEndpoint.End, caret, TextPatternRangeEndpoint.End);
        for (var i = 0; i < all.Length; i++)
        {
            var d = doubts[i];
            try { all[i] = Find(before, tail[d.Start..d.End], tail[d.Start..]); }
            catch (Exception x) when (Silent(x)) { }
        }
        return all;
    }

    /// <summary>The last place of <paramref name="word"/> from where on there is <paramref name="rest"/>.</summary>
    private static TextPatternRange? Find(TextPatternRange before, string word, string rest)
    {
        var left = before.Clone();
        for (var i = 0; i < 25; i++)
        {
            if (left.FindText(word, true, false) is not { } found) return null;
            var after = before.Clone();
            after.MoveEndpointByRange(TextPatternRangeEndpoint.Start, found, TextPatternRangeEndpoint.Start);
            var there = after.GetText(rest.Length * 2 + 100);
            if (Same(there, rest)) return Same(found.GetText(word.Length * 2 + 20), word) ? found : null;
            if (there.Length > rest.Length * 2 + 50) return null;
            left.MoveEndpointByRange(TextPatternRangeEndpoint.End, found, TextPatternRangeEndpoint.Start);
        }
        return null;
    }

    /// <summary>Where it is seen now, in pixels, a part for each line; none: out of sight, or the app does not tell.</summary>
    public static System.Windows.Rect[] Seen(TextPatternRange? r)
    {
        try { return [.. (r?.GetBoundingRectangles() ?? []).Where(b => b is { Width: >= 3, Height: >= 6 and < 250 } && !b.IsEmpty && double.IsFinite(b.X + b.Y))]; }
        catch (Exception x) when (Silent(x)) { return []; }
    }

    /// <summary>Whether all of the field may be replaced.</summary>
    public static bool MayReplace(IntPtr window, string old) => old.Length <= Most && !Documents.Contains(FocusWatcher.App(window));

    /// <summary>Puts <paramref name="text"/> in the place of all there is; false: the app did not take it.</summary>
    public static bool Replace(IntPtr window, string text)
    {
        if (Native.GetForegroundWindow() != window || !Typist.WaitForModifiers()) return false;
        Typist.Press(0x11, 0x41);
        Typist.Send(window, 0, text);
        // some apps take a moment, some do not tell
        for (var i = 0; i < 8; i++)
        {
            Thread.Sleep(80);
            string? now = null;
            try { now = Read(AutomationElement.FocusedElement); } catch (Exception x) when (x is ElementNotAvailableException or COMException or InvalidOperationException or TimeoutException) { }
            if (now == null || Same(now, text)) return true;
        }
        return false;
    }
}
